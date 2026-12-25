using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using static PriceOfBread.Tests.StartWarmupShared;

namespace PriceOfBread.Tests;

/// <summary>助走（開始前の経済のならし）は、気候帯の天候を引かず、国営の工場の注文も積まない。
/// 盤面＝全ての国・既定の長さの助走（<see cref="MultiNationSim.StartWarmup"/>＝App と自己対戦の入口）。</summary>
public class PrewarmSkyOrdersTests
{
    /// <summary>助走の終わりの気候帯の天候は全ての国で 1。1783 年の目は最初の本番の四半期末に引く＝助走なしの世界の 1 回目の目と同じ（引く順と回数が変わらない）。</summary>
    [Fact]
    public void 助走は気候帯の天候を引かず最初の本番の四半期末に引く()
    {
        var sim = Build(1UL); sim.StartWarmup();
        Assert.All(sim.Nations, n => Assert.True(n.World.WeatherBandFactor == 1.0, $"{n.World.SelfPower?.BaseName} の助走の後の帯の天候 {n.World.WeatherBandFactor}"));
        var bare = Build(1UL);
        sim.StepQuarter(); bare.StepQuarter();
        Assert.Contains(sim.Nations, n => n.World.WeatherBandFactor != 1.0);
        for (int i = 0; i < bare.Nations.Count; i++) Assert.Equal(bare.Nations[i].World.WeatherBandFactor, sim.Nations[i].World.WeatherBandFactor);
    }

    /// <summary>助走は乱数で盤面を変えない＝助走の直後の盤面は種 1 と種 2 でビット単位で同じ（助走に種を読む所が増えると赤）。</summary>
    [Fact]
    public void 助走の直後の盤面は種によらない()
    {
        var a = Build(1UL); a.StartWarmup();
        var b = Build(2UL); b.StartWarmup();
        Assert.Equal(a.Nations.Count, b.Nations.Count);
        var diff = new List<string>(); int read = 0;
        for (int i = 0; i < a.Nations.Count; i++)
        {
            var x = Board(a.Nations[i].World).ToArray(); var y = Board(b.Nations[i].World).ToArray();
            Assert.Equal(x.Length, y.Length);
            read += x.Length;
            for (int k = 0; k < x.Length; k++)
                if (!x[k].V.Equals(y[k].V)) { diff.Add($"{a.Nations[i].World.SelfPower?.BaseName} {x[k].Name} {x[k].V} / {y[k].V}"); break; }
        }
        Assert.True(read > 10_000, $"比べた値が少な過ぎる（{read}）");
        Assert.True(diff.Count == 0, $"種で違う国 {diff.Count}/{a.Nations.Count}：{string.Join("・", diff.Take(5))}");
    }

    static IEnumerable<(string Name, double V)> Board(World w)
    {
        yield return ("名目の産出", w.GdpPerMonth.Value);
        yield return ("国庫", w.Treasury.Value);
        yield return ("国債", w.GovDebt.Value);
        yield return ("物価", w.PriceLevel);
        foreach (var r in w.Regions)
        {
            foreach (var m in r.Markets) yield return ("値段", m.Price);
            foreach (var p in r.Pops) { yield return ("人数", p.Size); yield return ("貯蓄", p.Savings.Value); }
            foreach (var s in r.Producers) { yield return ("規模", s.Scale); yield return ("産出", s.Output); yield return ("国営", s.BuiltScale); yield return ("注文", s.StateTarget); }
        }
    }

    /// <summary>助走の後に、今の棟を超える国営の注文が 1 つも残らない（AI の国もプレイヤーの国も注文 0 から始まる）。対照：同じ動詞は本番では注文を受ける。</summary>
    [Fact]
    public void 助走は国営の注文を積まない()
    {
        var sim = Build(1UL); sim.StartWarmup();
        var left = new List<string>();
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Producers)
                    if (p.StateTarget > n.World.StateUnitsOf(p, r)) left.Add($"{n.World.SelfPower?.BaseName} {r.Name} {Catalog.Goods[p.GoodId].Name} {p.StateTarget}");
        Assert.True(left.Count == 0, $"助走の後に残る注文 {left.Count}：{string.Join("・", left.Take(5))}");
    }

    /// <summary>助走の間は注文の動詞が何も書かずに偽を返し、助走が明ければ同じ呼びが目標を書く。</summary>
    [Fact]
    public void 助走の間の注文は書かれず本番では書かれる()
    {
        var w = Build(1UL).Nations[0].World;
        int ri = -1; Producer? p = null;
        for (int i = 0; i < w.Regions.Count && p is null; i++)
            foreach (var q in w.Regions[i].Producers)
                if (Catalog.Goods[q.GoodId].Tier != GoodTier.Service && q.ConstructionLeft <= 0 && ReferenceEquals(World.FindFactory(w.Regions[i], q.GoodId), q) && Discovery.Gate(w.Regions[i], q) > 0) { ri = i; p = q; break; }
        Assert.NotNull(p);
        int t0 = p!.StateTarget, want = System.Math.Max(t0, w.StateUnitsOf(p, w.Regions[ri])) + 1;
        w.WarmupFrozen = true;
        Assert.False(w.SetStateTarget(ri, p.GoodId, want));
        Assert.Equal(t0, p.StateTarget);
        w.WarmupFrozen = false;
        w.SetStateTarget(ri, p.GoodId, want);
        Assert.Equal(want, p.StateTarget);
    }

    /// <summary>全国の目標（<see cref="World.SetFactoryTarget"/>）の月次の道も、助走の間は州の注文を書けない。助走が明ければ同じ呼びが 1 棟だけ書く。</summary>
    [Fact]
    public void 全国の目標の道も助走では注文を書かない()
    {
        var w = Build(1UL).Nations[0].World;
        int g = -1;
        foreach (var r in w.Regions)
        {
            foreach (var q in r.Producers)
                if (Catalog.Goods[q.GoodId].Tier != GoodTier.Service && ReferenceEquals(World.FindFactory(r, q.GoodId), q) && !q.Bankrupt && Discovery.Gate(r, q) > 0) { g = q.GoodId; break; }
            if (g >= 0) break;
        }
        Assert.True(g >= 0);
        int[] Targets() => w.Regions.SelectMany(r => r.Producers).Where(q => q.GoodId == g).Select(q => q.StateTarget).ToArray();
        foreach (var q in w.Regions.SelectMany(r => r.Producers)) q.StateTarget = 0;   // 前からの注文と持分の売りを混ぜない
        foreach (var q in w.Regions.SelectMany(r => r.Producers)) q.BuiltScale = 0;
        var (st, pv) = w.NationFactoryUnits(g);
        w.SetFactoryTarget(g, st + pv + 1);
        Assert.Equal(st + pv + 1, w.FactoryTargetOf(g));
        w.WarmupFrozen = true;
        w.StepStateTargets();
        Assert.All(Targets(), t => Assert.Equal(0, t));
        w.WarmupFrozen = false;
        w.StepStateTargets();
        Assert.Equal(1, Targets().Sum());
    }
}
