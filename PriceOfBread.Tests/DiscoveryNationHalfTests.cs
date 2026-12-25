using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1783) 発見の自国の項 s÷(s＋h) の半分点 h＝1÷その月の国の数（係数 DiscoveryOwnHalfShare 0.005 から置き換えた・2 の 51）の機構の番人。
/// 事前登録 measurements/m1783_20261211_prereg_dh.txt の門 G1・G2・G4（G3 の端は DiscoveryWorldShareTests の T3）。
/// 盤面は試験の中で置く（多国の盤面を 1 四半期回し、時計は開けて S＝1・〈N 国が同じ技師を持つ世界〉は見え方の世界の和を自国の技師の N 倍にして置く）。
/// 期待は試験の側で数える（自国の技師は試験の側で生産者をたどって数え、国の数は試験の側で sim.Nations を数える）。</summary>
public class DiscoveryNationHalfTests
{
    private static readonly System.Lazy<MultiNationSim> Shared = new(() =>
    {
        var sim = new MultiNationSim(WorldData.Nations(), 7, _ => new UtilityAgent());
        sim.StepQuarter();
        return SharedRunGuard.Register("DiscoveryNationHalfTests.Shared", sim);
    });

    private static World Uk(MultiNationSim sim)
        => sim.Nations.Find(n => n.World.SelfPower?.BaseName == "イギリス")?.World ?? throw new Xunit.Sdk.XunitException("イギリス が居ない");

    /// <summary>試験の側で数えた 1 国の財ごとの技師（門の開いた作り手の 産出×高度労働の投入量・DiscoveryWorldShareTests.HandEngWorld の 1 国の版）。</summary>
    private static double[] HandEngOf(World w)
    {
        var t = new double[Catalog.Goods.Length];
        foreach (var rg in w.Regions)
            foreach (var p in rg.Producers)
            {
                if (p.GoodId < 0 || p.GoodId >= t.Length || !(Discovery.Gate(rg, p) > 0)) continue;
                double o = p.MadeOutput, u = 0;   // (2102) c314lb 手の式の読み手を作った量へ（Discovery.EngineerUse・LaborUse と同じ・事前登録 8.）
                if (o > 0)
                    foreach (var inp in p.Inputs)
                        if (inp.GoodId == Catalog.AdvLaborId) { u = inp.QtyPerOutput > 0 ? o * inp.QtyPerOutput : 0; break; }
                t[p.GoodId] += u;
            }
        return t;
    }

    /// <summary>英と同じ技師を持つ国が <paramref name="copies"/> 国ある世界（世界の和＝英の技師×copies）・国の数 <paramref name="nations"/>・時計 S＝1 の技術の項。</summary>
    private static Discovery.Terms[] TechAt(World w, double copies, int? nations)
    {
        var eng = HandEngOf(w);
        var ew = new double[eng.Length];
        for (int g = 0; g < eng.Length; g++) ew[g] = eng[g] * copies;
        var view = DiscoveryPremise.OpenClock(w.LastDiscoveryView) with { EngWorld = ew, NationCount = nations };
        return Discovery.Evaluate(w, view, w.Coef, includeKnown: true);
    }

    private static bool Judged(int row)
    {
        var d = Catalog.Discoveries[row];
        return !Discovery.IsSpread(d.Field) && d.Decade > Catalog.DiscoveryBaseDecade;
    }

    /// <summary>G1 縛り：N 国が同じ技師を持つ世界（s＝1/N）・国の数 N では自国の項が 0.5＝技術の項が 70×0.5＝35（N＝2・10・61）。
    /// 対照：旧の h 0.005 なら N＝61 で 70×0.0164÷(0.0164＋0.005)≈53.6。⚠壊し方 μ1＝h を 0.005 に戻す・μ5＝見え方の国の数を読まない（h＝0）→ 35 を超えて赤。</summary>
    [Fact]
    public void 国の数と同じ数の国が同じ技師を持つと自国の項は半分()
    {
        var sim = Shared.Value;
        var uk = Uk(sim);
        int compared = 0;
        int[] nationCounts = { 2, 10, 61 };   // 国の数（財の番号ではない）
        foreach (int n in nationCounts)
        {
            var t = TechAt(uk, n, n);
            for (int row = 0; row < t.Length; row++)
            {
                if (!Judged(row) || !(t[row].Tech > 0)) continue;
                double want = Discovery.TermMax * 0.5;
                Assert.True(System.Math.Abs(t[row].Tech - want) <= 1e-9 * want, $"N＝{n} {Catalog.Discoveries[row].Name}：技術の項 {t[row].Tech} ≠ 70×0.5");
                compared++;
            }
        }
        Assert.True(compared >= 15, $"技術の項が正の行が少なすぎる（{compared}）＝検査が空回りしている");
    }

    /// <summary>G2 規模の不変と割合：自国の a と世界の和を一律に k 倍しても項は同じ・1 国だけ δ 増やすとその国が上がり、他の国は下がる（純関数）。
    /// ⚠壊し方 μ3＝s と h を入れ替える（h÷(h＋s)）→ 増やした国が下がり赤。</summary>
    [Fact]
    public void 自国の項は規模で動かず_一国だけ増えるとその国が上がり他が下がる()
    {
        int gas = System.Array.FindIndex(Catalog.Discoveries, d => d.Name == "ガス灯");
        double h = 1.0 / 61;
        int checkedCases = 0;
        foreach (var (a, b, sum) in new[] { (2.0, 3.0, 100.0), (0.5, 0.2, 40.0), (7.0, 1.0, 1000.0) })
        {
            double v = Discovery.OwnWorldShare(gas, a, sum, h);
            Assert.True(v > 0 && v < 1, $"前提が崩れた（項が 0 か 1：{v}）");
            foreach (double k in new[] { 3.0, 1e-3 })
                Assert.True(System.Math.Abs(Discovery.OwnWorldShare(gas, k * a, k * sum, h) - v) <= 1e-12, $"a={a}・Σa={sum} を {k} 倍で項が動いた");
            double delta = 0.5 * a;
            Assert.True(Discovery.OwnWorldShare(gas, a + delta, sum + delta, h) > v, $"a={a}：自国だけ増やしても上がらない");
            Assert.True(Discovery.OwnWorldShare(gas, b, sum + delta, h) < Discovery.OwnWorldShare(gas, b, sum, h), $"b={b}：他の国が増えても下がらない");
            checkedCases++;
        }
        Assert.Equal(3, checkedCases);
    }

    /// <summary>G4 国の数：同じ英の盤面・同じ s（世界の和＝英×2＝s 0.5）で、国の数 2 の技術の項は 70×0.5÷(0.5＋1/2)＝35、国の数 61 は 70×0.5÷(0.5＋1/61)＝国の数が少ないほど小さい。
    /// ⚠壊し方 μ2＝国の数の代わりに定数 61 を置く・μ1＝h 0.005 → 国の数 2 で 35 にならず赤。</summary>
    [Fact]
    public void 国の数が変わると半分点が変わり同じ割合の国の項が動く()
    {
        var sim = Shared.Value;
        var uk = Uk(sim);
        var t2 = TechAt(uk, 2, 2);
        var t61 = TechAt(uk, 2, 61);
        int compared = 0;
        for (int row = 0; row < t2.Length; row++)
        {
            if (!Judged(row) || !(t61[row].Tech > 0)) continue;
            double w2 = Discovery.TermMax * 0.5 / (0.5 + 1.0 / 2), w61 = Discovery.TermMax * 0.5 / (0.5 + 1.0 / 61);
            Assert.True(System.Math.Abs(t2[row].Tech - w2) <= 1e-9 * w2, $"{Catalog.Discoveries[row].Name}：国の数 2 で {t2[row].Tech} ≠ {w2}");
            Assert.True(System.Math.Abs(t61[row].Tech - w61) <= 1e-9 * w61, $"{Catalog.Discoveries[row].Name}：国の数 61 で {t61[row].Tech} ≠ {w61}");
            Assert.True(t2[row].Tech < t61[row].Tech, $"{Catalog.Discoveries[row].Name}：国の数が少ないのに項が小さくならない");
            compared++;
        }
        Assert.True(compared >= 5, $"技術の項が正の行が少なすぎる（{compared}）＝検査が空回りしている");
    }

    /// <summary>G4 配線：多国の判定は全ての国へその月の国の数を渡す（試験の側で数えた sim.Nations.Count と一致）。
    /// ⚠壊し方 μ6＝MultiNationSim が国の数を渡さない → null で赤。</summary>
    [Fact]
    public void 多国の判定は全ての国へ国の数を渡す()
    {
        var sim = Shared.Value;
        int count = 0;
        foreach (var n in sim.Nations) count++;
        Assert.True(count >= 2, "前提が崩れた（国が 1 つ）");
        foreach (var n in sim.Nations)
            Assert.Equal(count, n.World.LastDiscoveryView?.NationCount);
    }
}
