using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2143) c324sw 席の配りの重みは前の月の比を 1 回だけ読む（root1221_window.md 問い 2・二重計上の禁止）。盤面は試験の中で置く。期待は手計算のリテラル。
/// 席が正の工場＝儲け×埋まり（産出×比÷能力・1 を超えない）、席 0 の工場＝儲け×前の月の比。事前登録 measurements/m2143_20261221_prereg_sw.txt。
/// 突然変異 M1（旧の式＝比を掛け直す）・M2（席 0 も埋まりだけ）・M3（席が正に何も掛けない）は measurements/m2143_20261221/mutation.txt。</summary>
public class SlotWeightOnceTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    /// <summary>門が開いた適格な工場が 4 つ揃う州を選び、州の適格な工場を全て儲け 0・席 0・比 1 に戻す（重み 0＝配られない）。置き済みにする（本体の呼びと同じ）。</summary>
    private static (Region r, List<Producer> ps) Four(World w)
    {
        foreach (var r in w.Regions)
        {
            var cand = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).Take(4).ToList();
            if (cand.Count == 4)
            {
                foreach (var p in r.Producers)
                    if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.SmoothedMargin = 0; p.LastInputFill = 1.0; p.HeadsLastMonth = 0; p.Capacity = 0; p.Output = 0; }
                r.SlotsPlaced = true;
                return (r, cand);
            }
        }
        throw new Xunit.Sdk.XunitException("門が開いた適格な工場が 4 つ揃う州が無い");
    }

    private static void Put(Producer p, double seats, double margin, double fill, double output, double capacity)
    { p.Scale = seats; p.SmoothedMargin = margin; p.LastInputFill = fill; p.Output = output; p.Capacity = capacity; }

    /// <summary>G1 の盤：A 席 1・比 0.5・産出 1・能力 1（埋まり 0.5）／B 席 1・比 1・産出 0.8・能力 1（埋まり 0.8）／C 席 0・比 0.4。儲けは全て 1・D は儲け 0。</summary>
    private static (Region r, List<Producer> ps) G1Board(World w)
    {
        var (r, ps) = Four(w);
        Put(ps[0], 1.0, 1.0, 0.5, 1.0, 1.0);
        Put(ps[1], 1.0, 1.0, 1.0, 0.8, 1.0);
        Put(ps[2], 0.0, 1.0, 0.4, 0.0, 0.0);
        return (r, ps);
    }

    /// <summary>G1：分けは手の算術（各工場の重み÷州の和）に一致する。新の重み 0.5・0.8・0.4（和 1.7）。旧の式なら A が 0.25（和 1.45）で外れる。</summary>
    [Fact]
    public void G1_席が正の工場は埋まりだけ_席0の工場は比を1回だけ読む()
    {
        var w = new Simulation(Fr(51), new NullAgent()).World;
        var (r, ps) = G1Board(w);
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
        Assert.True(given > 1e-9, "席が配られていない " + given);
        Assert.Equal(1.0 + given * (0.5 / 1.7), ps[0].Scale, 12);
        Assert.Equal(1.0 + given * (0.8 / 1.7), ps[1].Scale, 12);
        Assert.Equal(given * (0.4 / 1.7), ps[2].Scale, 12);
        Assert.Equal(0.0, ps[3].Scale);   // 儲け 0 は重み 0
    }

    /// <summary>G2 対照：前の月の比が全て 1 の盤では旧と新が同じ値（埋まり 0.5・0.8・席 0 は 1＝和 2.3）。比を 1 回読むか 2 回読むかの差は比が 1 未満の時だけ出る。</summary>
    [Fact]
    public void G2_比が全て1なら旧と新は同じ分け()
    {
        var w = new Simulation(Fr(52), new NullAgent()).World;
        var (r, ps) = Four(w);
        Put(ps[0], 1.0, 1.0, 1.0, 0.5, 1.0);
        Put(ps[1], 1.0, 1.0, 1.0, 0.8, 1.0);
        Put(ps[2], 0.0, 1.0, 1.0, 0.0, 0.0);
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
        Assert.True(given > 1e-9, "席が配られていない " + given);
        Assert.Equal(1.0 + given * (0.5 / 2.3), ps[0].Scale, 12);
        Assert.Equal(1.0 + given * (0.8 / 2.3), ps[1].Scale, 12);
        Assert.Equal(given * (1.0 / 2.3), ps[2].Scale, 12);
    }

    /// <summary>G3 端：儲けが NaN・席 0 で比が NaN・席が正で能力 0 の工場は重み 0（否定形の番＝0 の側へ倒す）。席は NaN にならない。</summary>
    [Fact]
    public void G3_NaNと能力0は重み0の側へ倒す()
    {
        var w = new Simulation(Fr(53), new NullAgent()).World;
        var (r, ps) = Four(w);
        Put(ps[0], 1.0, double.NaN, 1.0, 1.0, 1.0);
        Put(ps[1], 0.0, 1.0, double.NaN, 0.0, 0.0);
        Put(ps[2], 1.0, 1.0, 1.0, 1.0, 0.0);
        Put(ps[3], 0.0, 2.0, 0.5, 0.0, 0.0);
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
        Assert.True(given > 1e-9, "席が配られていない " + given);
        Assert.Equal(1.0, ps[0].Scale, 12);
        Assert.Equal(0.0, ps[1].Scale, 12);
        Assert.Equal(1.0, ps[2].Scale, 12);
        Assert.Equal(given, ps[3].Scale, 12);
    }

    /// <summary>G4 計器 slotw_s：G1 の盤で、計器が自分で組んだ旧と新の重みの和と分けが手の算術に一致し、新の分けは本体が配った分けに一致する。
    /// 旧の重み 0.25・0.8・0.4（和 1.45）・新 0.5・0.8・0.4（和 1.7）。low＝比が 0.999 未満（A と C）・zero＝席 0（C）。</summary>
    [Fact]
    public void G4_計器slotw_sは同じ盤面で旧と新を数える()
    {
        var w = new Simulation(Fr(51), new NullAgent()).World;
        var (r, ps) = G1Board(w);
        int cand = r.Producers.Count(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt);
        var v = Instruments.SlotwCells(r);
        Assert.NotNull(v);
        Assert.Equal(cand, (int)v![0]);
        Assert.True(cand >= 4, "候補が 4 未満 " + cand);
        Assert.Equal(2, (int)v[1]);   // 席が正は A と B だけ
        Assert.Equal(1.45, v[3], 12);
        Assert.Equal(1.7, v[4], 12);
        Assert.Equal(0.65 / 1.45, v[5], 12);
        Assert.Equal(0.9 / 1.7, v[6], 12);
        Assert.Equal(0.4 / 1.45, v[7], 12);
        Assert.Equal(0.4 / 1.7, v[8], 12);
        double dis = 0.5 * (Math.Abs(0.25 / 1.45 - 0.5 / 1.7) + Math.Abs(0.8 / 1.45 - 0.8 / 1.7) + Math.Abs(0.4 / 1.45 - 0.4 / 1.7));
        Assert.Equal(dis, v[9], 12);
        double[] before = [ps[0].Scale, ps[1].Scale, ps[2].Scale];
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
        Assert.Equal(0.5 / 1.7, (ps[0].Scale - before[0]) / given, 9);
        Assert.Equal(0.8 / 1.7, (ps[1].Scale - before[1]) / given, 9);
        Assert.Equal(0.4 / 1.7, (ps[2].Scale - before[2]) / given, 9);
    }

    /// <summary>G5 計器の外：置いていない州は行を出さない（null）。</summary>
    [Fact]
    public void G5_置いていない州は計器の行が無い()
    {
        var w = new Simulation(Fr(54), new NullAgent()).World;
        var (r, _) = G1Board(w);
        r.SlotsPlaced = false;
        Assert.Null(Instruments.SlotwCells(r));
    }
}
