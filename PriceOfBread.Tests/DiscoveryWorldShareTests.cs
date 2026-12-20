using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1776) 発見の自国の項＝s÷(s＋h)（s＝自国の親の産業の技師 a÷同じ親の財の集合で数えた世界の和・h＝1÷その月の国の数〔(1783) 係数 DiscoveryOwnHalfShare 0.005 から置き換えた〕）の機構の番人
/// （事前登録 measurements/m1776_20261210_prereg_ow.txt の門 T1〜T4・T5 は DiscoveryClockTests の〈技術力は70かけるSかけるCで…〉）。
/// 盤面は試験の中で置く（多国の盤面を 1 四半期回し、時計は開けて S＝1）。期待は試験の側で生産者をたどって組む（本体の eng[] を使わない）。</summary>
public class DiscoveryWorldShareTests
{
    private static int Row(string name) => System.Array.FindIndex(Catalog.Discoveries, d => d.Name == name);

    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 7, _ => new UtilityAgent());
        sim.StepQuarter();
        return sim;
    }

    private static World Nation(MultiNationSim sim, string name)
        => sim.Nations.Find(n => n.World.SelfPower?.BaseName == name)?.World ?? throw new Xunit.Sdk.XunitException($"{name} が居ない");

    /// <summary>行の親の財＝行の財か置き換える財＋代表の作り手のレシピの労働でない投入（試験の側で組む）。代表は国ごとに最初に見つかる作り手・全ての国の和集合
    /// （和集合を一律に増やせば、どの国の親の財の集合も全て同じ倍率で増える）。</summary>
    private static HashSet<int>? ParentGoods(MultiNationSim sim, int row)
    {
        var d = Catalog.Discoveries[row];
        var goods = new HashSet<int> { d.Replaces >= 0 ? d.Replaces : d.Good };
        bool any = false;
        foreach (var n in sim.Nations)
        {
            Producer? rp = null;
            foreach (var rg in n.World.Regions) { foreach (var p in rg.Producers) if (p.DiscoveryRow == row) { rp = p; break; } if (rp is not null) break; }
            if (rp is null) continue;
            any = true;
            foreach (var inp in rp.Inputs)
                if (inp.GoodId != Catalog.LaborId && inp.GoodId != Catalog.AdvLaborId && inp.GoodId != Catalog.FarmLaborId) goods.Add(inp.GoodId);
        }
        return any ? goods : null;
    }

    /// <summary>試験の側で数えた財ごとの技師の世界の和（Nations の順・州の順・作り手の順・門の開いた作り手の 産出×高度労働の投入量）。</summary>
    internal static double[] HandEngWorld(MultiNationSim sim)
    {
        var t = new double[Catalog.Goods.Length];
        foreach (var n in sim.Nations)
            foreach (var rg in n.World.Regions)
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

    /// <summary>本体の巡回で世界の和を数えた見え方（時計 S＝1）。</summary>
    private static Discovery.WorldView View(MultiNationSim sim, World w)
    {
        var ew = new double[Catalog.Goods.Length];
        Discovery.WorldAdvAndLabor(sim.Nations.Select(n => n.World), out _, out _, ew);
        return DiscoveryPremise.OpenClock(w.LastDiscoveryView) with { EngWorld = ew };
    }

    private static double Tech(MultiNationSim sim, World w, int row) => Discovery.Evaluate(w, View(sim, w), w.Coef, includeKnown: true)[row].Tech;

    private static void Scale(IEnumerable<World> worlds, HashSet<int> goods, double g)
    {
        foreach (var w in worlds)
            foreach (var rg in w.Regions)
                foreach (var p in rg.Producers)
                    if (goods.Contains(p.GoodId) && p.Output > 0) p.Output *= g;
    }

    /// <summary>T1 規模：ある行の親の産業の作り手の産出だけを全ての国で一律 3 倍にしても、各国の技術の項（＝70×S×自国の項・S＝1）は変わらない（世界の割合は動かない）。
    /// ⚠壊し方 μ1＝自国の項を a÷自国の全ての労働に戻す → 親の産業の比が G÷(1＋(G−1)f) 倍に動き赤。</summary>
    [Fact]
    public void 親の産業を全ての国で一律に増やしても自国の項は変わらない()
    {
        var sim = Board();
        int compared = 0;
        foreach (var name in new[] { "ガス灯", "ルブラン法" })
        {
            int row = Row(name);
            var goods = ParentGoods(sim, row);
            Assert.NotNull(goods);
            var before = sim.Nations.Select(n => Tech(sim, n.World, row)).ToArray();
            Scale(sim.Nations.Select(n => n.World), goods!, 3.0);
            var after = sim.Nations.Select(n => Tech(sim, n.World, row)).ToArray();
            Scale(sim.Nations.Select(n => n.World), goods!, 1.0 / 3.0);
            for (int i = 0; i < before.Length; i++)
            {
                Assert.True(System.Math.Abs(after[i] - before[i]) <= 1e-9 * System.Math.Max(1.0, before[i]), $"{name} {sim.Nations[i].World.SelfPower?.BaseName}：一律 3 倍で技術の項が動いた {before[i]}→{after[i]}");
                if (before[i] > 0 && before[i] < 0.95 * Discovery.TermMax) compared++;
            }
        }
        Assert.True(compared >= 10, $"技術の項が 0 と飽和の間にある国×行が少なすぎる（{compared}）＝検査が空回りしている");
    }

    /// <summary>T2 割合：英の親の産業の産出だけを 3 倍にすると、英の技術の項が上がり、親の産業の技師を持つ他の国の技術の項は下がる。
    /// ⚠壊し方 μ2＝分母を自国の a にする（s＝1）→ 英の項が動かず赤。</summary>
    [Fact]
    public void 一国の親の産業を増やすとその国の項が上がり他の国の項が下がる()
    {
        var sim = Board();
        var uk = Nation(sim, "イギリス");
        int tried = 0;
        foreach (var name in new[] { "ガス灯", "ルブラン法", "転炉鋼", "機関車" })
        {
            int row = Row(name);
            var goods = ParentGoods(sim, row);
            if (goods is null) continue;
            var before = sim.Nations.Select(n => Tech(sim, n.World, row)).ToArray();
            int iuk = sim.Nations.FindIndex(n => ReferenceEquals(n.World, uk));
            if (!(before[iuk] > 0 && before[iuk] < 0.95 * Discovery.TermMax)) continue;
            Scale([uk], goods, 3.0);
            var after = sim.Nations.Select(n => Tech(sim, n.World, row)).ToArray();
            Scale([uk], goods, 1.0 / 3.0);
            Assert.True(after[iuk] > before[iuk] * (1 + 1e-6), $"{name}：英の親の産業を 3 倍にしても英の項が上がらない {before[iuk]}→{after[iuk]}");
            int down = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (i == iuk || !(before[i] > 0)) continue;
                Assert.True(after[i] < before[i], $"{name} {sim.Nations[i].World.SelfPower?.BaseName}：他の国の項が下がらない {before[i]}→{after[i]}");
                down++;
            }
            Assert.True(down >= 3, $"{name}：親の産業の技師を持つ他の国が少なすぎる（{down}）");
            tried++;
        }
        Assert.True(tried >= 1, "英の項が 0 と飽和の間にある行が無い＝検査が空回りしている");
    }

    /// <summary>T3 端：d≦0 の行は 1・世界の和 0 で 0・a 0 で 0・非有限の入力で非有限を出さない・世界の和 0 の見え方では d＞0 の行の技術の項は 0。
    /// ⚠壊し方 μ5＝世界の和 0 で 1 を返す → 赤。</summary>
    [Fact]
    public void 自国の項の端は_世界の和0で0_年代1780の行で1_非有限を出さない()
    {
        int gas = Row("ガス灯"), steam = Discovery.SteamRow;
        Assert.True(Catalog.Discoveries[steam].Decade <= Catalog.DiscoveryBaseDecade && Catalog.Discoveries[gas].Decade > Catalog.DiscoveryBaseDecade, "前提が崩れた（行の年代）");
        double h = 1.0 / 61;   // (1783) 半分点＝1÷国の数（開幕の 61 国）
        Assert.Equal(1.0, Discovery.OwnWorldShare(steam, 0, 0, h));
        Assert.Equal(0.0, Discovery.OwnWorldShare(gas, 5, 0, h));
        Assert.Equal(0.0, Discovery.OwnWorldShare(gas, 0, 5, h));
        Assert.True(h > 0, "前提が崩れた（半分点が正でない）");
        Assert.Equal(0.5 / (0.5 + h), Discovery.OwnWorldShare(gas, 5, 10, h), 15);   // s＝1/2
        Assert.Equal(0.5, Discovery.OwnWorldShare(gas, h, 1.0, h), 15);               // s＝h で半分
        Assert.Equal(1.0, Discovery.OwnWorldShare(gas, 5, 10, 0.0));                  // (1783) 国の数が無い見え方（h＝0）は縛らない
        foreach (var (a, wa) in new[] { (double.NaN, 1.0), (1.0, double.NaN), (double.PositiveInfinity, 1.0), (1.0, double.PositiveInfinity), (double.PositiveInfinity, double.PositiveInfinity), (-1.0, 1.0), (1.0, -1.0) })
        {
            double v = Discovery.OwnWorldShare(gas, a, wa, h);
            Assert.True(double.IsFinite(v) && v >= 0 && v <= 1, $"a={a}・Σa={wa} で {v}");
        }
        var sim = Board();
        int checkedRows = 0;
        foreach (var n in sim.Nations.Take(8))
        {
            var w = n.World;
            var view = DiscoveryPremise.OpenClock(w.LastDiscoveryView) with { EngWorld = new double[Catalog.Goods.Length] };
            var t = Discovery.Evaluate(w, view, w.Coef, includeKnown: true);
            for (int row = 0; row < t.Length; row++)
            {
                var d = Catalog.Discoveries[row];
                if (Discovery.IsSpread(d.Field) || d.Decade <= Catalog.DiscoveryBaseDecade) continue;
                Assert.Equal(0.0, t[row].Tech);
                checkedRows++;
            }
        }
        Assert.True(checkedRows > 50, $"確かめた国×行が少なすぎる（{checkedRows}）");
    }

    /// <summary>T4 決定論：本体の巡回が積む財ごとの世界の和は、試験の側で Nations の順に数えた和とビット一致し、2 回呼んでもビット一致。
    /// 国を逆の順に評価しても技術の項はビット一致（世界の和は巡回で 1 回だけ積み、国の評価は読むだけ）。</summary>
    [Fact]
    public void 世界の和は巡回の順に決定的で国の評価の順に依らない()
    {
        var sim = Board();
        var hand = HandEngWorld(sim);
        var e1 = new double[Catalog.Goods.Length]; var e2 = new double[Catalog.Goods.Length];
        Discovery.WorldAdvAndLabor(sim.Nations.Select(n => n.World), out _, out _, e1);
        Discovery.WorldAdvAndLabor(sim.Nations.Select(n => n.World), out _, out _, e2);
        int pos = 0;
        for (int g = 0; g < hand.Length; g++)
        {
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(hand[g]), System.BitConverter.DoubleToInt64Bits(e1[g]));
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(e1[g]), System.BitConverter.DoubleToInt64Bits(e2[g]));
            if (e1[g] > 0) pos++;
        }
        Assert.True(pos >= 10, $"技師の居る財が少なすぎる（{pos}）");
        var views = sim.Nations.Select(n => DiscoveryPremise.OpenClock(n.World.LastDiscoveryView) with { EngWorld = e1 }).ToArray();
        var fwd = new Discovery.Terms[sim.Nations.Count][];
        for (int i = 0; i < fwd.Length; i++) fwd[i] = Discovery.Evaluate(sim.Nations[i].World, views[i], sim.Nations[i].World.Coef, includeKnown: true);
        int compared = 0;
        for (int i = fwd.Length - 1; i >= 0; i--)
        {
            var rev = Discovery.Evaluate(sim.Nations[i].World, views[i], sim.Nations[i].World.Coef, includeKnown: true);
            for (int r = 0; r < rev.Length; r++)
            {
                Assert.Equal(System.BitConverter.DoubleToInt64Bits(fwd[i][r].Tech), System.BitConverter.DoubleToInt64Bits(rev[r].Tech));
                if (rev[r].Tech > 0) compared++;
            }
        }
        Assert.True(compared > 100, $"技術の項が正の国×行が少なすぎる（{compared}）");
    }
}
