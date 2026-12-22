using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2210) c340lb 労働の基準＝世界の定数（標準の人口・動力 0・子の労働 0 の働き手）の門。盤面は試験の中で置き、期待は手の数。事前登録 measurements/m2210_20261223_prereg_lb.txt の [4]。
/// 読む量＝人力の労働の作り手の 能力÷頭数÷生産性（＝働き手÷基準）。突然変異＝measurements/m2210_20261223_mutants.txt。
/// 手の数（11 層の標準の人口・女の参加 0.4・老いの割引 0.75）：15〜64 歳の男 0.29648・女 0.29648、65 歳以上の男 0.02497・女 0.02497 の和から、手作業 0.3908573・技師（大人の女 2%）0.5910548・重みに差が無い半々 0.4412905。</summary>
public class LaborBaseTests
{
    private const double Hand = 0.3908573, HandHalfPower = 0.4160739, Even = 0.4412905, Engineer = 0.59105482, Kids = 0.1034;

    private static (World W, Region R) Board(System.Action<Coefficients>? set = null)
    {
        var w = new Simulation(NationConfig.France().ToScenario(71), new NullAgent()).World;
        set?.Invoke(w.Coef);
        return (w, w.Region);
    }

    /// <summary>1 か月：動力の割合（人力 1 に対する蒸気機関の産出で置く）と子の労働（0 か 1）を置いて回す。</summary>
    private static void Month(World w, Region r, double power = 0.0, double kids = 0.0)
    {
        r.WomenWageRetention = 0.0; r.FemaleParticipation = w.Coef.FemalePartBase; r.ChildLaborLegal = kids;
        foreach (var p in r.Pops) { p.EducationFill = 0.0; p.MilitiaShare = default; }
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.LaborId) continue;
            s.LastInputFill = 1.0;
            s.Output = s.RecipeName.Length == 0 ? 1.0 - power : s.RecipeName == "蒸気機関" ? power : 0.0;
        }
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
    }

    private static Producer Seller(Region r, int good)
        => r.Producers.Single(s => s.GoodId == good && !s.Bankrupt && (good == Catalog.AdvLaborId || EconomyStep.IsHumanLaborSupply(s)));

    private static Pop PopOf(Region r, int good) => r.Pops[Seller(r, good).LaborPopIndex];

    /// <summary>1 人あたりの能力の比＝能力÷頭数÷生産性。</summary>
    private static double PerHead(Region r, int good)
    {
        var s = Seller(r, good);
        Assert.True(s.HeadsLastMonth > 0, $"盤面の前提：{Catalog.Goods[good].Name} の作り手の頭数が正（{s.HeadsLastMonth}）");
        return s.Capacity / s.HeadsLastMonth / s.Productivity;
    }

    private static void Standard(Region r)
    {
        PopOf(r, Catalog.LaborId).Ages = Pop.StdAges(); PopOf(r, Catalog.FarmLaborId).Ages = Pop.StdAges();
    }

    private static void Near(double want, double got, double tol, string what) => Assert.True(System.Math.Abs(got - want) <= tol, $"{what}：{got} は {want} のはず");

    [Fact]
    public void B1_最初の月の動力だけが違う2つの層は次の月に同じ構成なら同じ能力()
    {
        var (wa, a) = Board(); var (wb, b) = Board();
        Month(wa, a, power: 0.5); Month(wb, b, power: 0.0);
        double first = PerHead(a, Catalog.LaborId) / PerHead(b, Catalog.LaborId);
        Standard(a); Standard(b);
        Month(wa, a); Month(wb, b);
        Near(PerHead(b, Catalog.LaborId), PerHead(a, Catalog.LaborId), 1e-12, $"次の月の 1 人あたりの能力（最初の月の比 {first}）");
    }

    [Fact]
    public void B2_標準の人口で1_子の労働と工場の動力の分だけ上がる()
    {
        var (w, r) = Board();
        Month(w, r);   // 最初の月は開幕の構成（兵士を抜かれた後）
        Standard(r);
        Month(w, r);
        Near(1.0, PerHead(r, Catalog.LaborId), 1e-9, "工場労働者・動力 0・子の労働 0");
        Near(1.0, PerHead(r, Catalog.FarmLaborId), 1e-9, "農民・動力 0・子の労働 0");
        Month(w, r, kids: 1.0);
        Near((Hand + Kids * 0.35) / Hand, PerHead(r, Catalog.LaborId), 1e-6, "工場労働者・子の労働 1");   // 1.0925914
        Near((Hand + Kids * 0.35) / Hand, PerHead(r, Catalog.FarmLaborId), 1e-6, "農民・子の労働 1");
        Month(w, r, power: 0.5);
        Near(HandHalfPower / Hand, PerHead(r, Catalog.LaborId), 1e-6, "工場労働者・動力 0.5");   // 1.0645161
        Near(1.0, PerHead(r, Catalog.FarmLaborId), 1e-9, "農民・動力 0.5（動力を読まない）");
        Near(1.0, PerHead(r, Catalog.AdvLaborId), 1e-12, "開幕の構成のままの技師・動力 0.5（動力を読まない）");
    }

    [Fact]
    public void B3_開幕の技師はちょうど1_男女半々なら07466()
    {
        var (w, r) = Board();
        Month(w, r);   // 開幕の技師のまま（Simulation が置く大人の女の割合＝0.02）
        Near(1.0, PerHead(r, Catalog.AdvLaborId), 1e-12, "開幕の技師");
        PopOf(r, Catalog.AdvLaborId).Ages = Pop.StdAges();
        Month(w, r);
        Near(Even / Engineer, PerHead(r, Catalog.AdvLaborId), 1e-6, "大人が男女半々の技師");
    }

    [Fact]
    public void B4_働き盛りの男の3割を失うと能力は手の比だけ下がる()
    {
        var (w, r) = Board();
        Standard(r); Month(w, r);
        foreach (int good in new[] { Catalog.LaborId, Catalog.FarmLaborId })
        {
            var a = Pop.StdAges();
            double lost = 0;
            for (int band = 5; band <= 7; band++) { double d = 0.3 * a[2 * band]; a[2 * band] -= d; lost += d; }   // 21〜50 歳の男（11 層）
            Near(0.05799, lost, 1e-12, "盤面の前提：失う男の割合 0.3×0.19330");
            for (int i = 0; i < a.Length; i++) a[i] /= 1.0 - lost;
            PopOf(r, good).Ages = a;
        }
        Month(w, r);
        double want = (Hand - 0.05799) / (1.0 - 0.05799) / Hand;   // 0.9040603
        Near(want, PerHead(r, Catalog.LaborId), 1e-6, "工場労働者");
        Near(want, PerHead(r, Catalog.FarmLaborId), 1e-6, "農民");
    }

    [Fact]
    public void B5_最初の月に働き手が0の層も標準の構成になれば1へ戻る()
    {
        var (w, r) = Board();
        var infants = new double[Pop.StdAges().Length]; infants[0] = infants[1] = 0.5;   // 全員 1 歳未満
        PopOf(r, Catalog.LaborId).Ages = infants;
        Month(w, r);
        Assert.Equal(0.0, Seller(r, Catalog.LaborId).Capacity);
        Standard(r);
        Month(w, r);
        Near(1.0, PerHead(r, Catalog.LaborId), 1e-9, "働き手 0 の月の次の月");
    }

    [Fact]
    public void B6_重みと参加を替えた世界でも標準の人口で1()
    {
        var (w, r) = Board(c => { c.FemaleHandLaborWeight = 1.0; c.OldLaborFactor = 0.5; c.FemalePartBase = 0.3; });
        Month(w, r);
        Standard(r);
        Month(w, r);
        Near(1.0, PerHead(r, Catalog.LaborId), 1e-9, "工場労働者");
        Near(1.0, PerHead(r, Catalog.FarmLaborId), 1e-9, "農民");
    }
}
