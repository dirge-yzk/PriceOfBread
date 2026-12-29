using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>財の値段の歩み（<see cref="MarketFlow.GoodsStep"/>＝国内の値段と清算の先読みが呼ぶ 1 本）の単体の試験。
/// 設計＝買い手が荷の着いた後の値段を先読みして買う量を決める線（T1・T2・T9・T15・T16）。値段は基準（参照×物価）の倍、量は需要 1 か月分で書く。</summary>
public class GoodsStepTests
{
    internal readonly record struct Case(double P, double D, double Q, double S, double X);

    /// <summary>T1 の格子：値段 0.05〜60 倍・在庫 0〜5 か月分・産出と輸出の有り無し。</summary>
    internal static List<Case> Grid()
    {
        var l = new List<Case>();
        foreach (double p in new[] { 0.05, 0.2, 0.6, 0.95, 1.0, 1.5, 3.0, 4.0, 6.0, 9.5, 10.5, 20.0, 35.0, 60.0 })
            foreach (double s in new[] { 0.0, 0.01, 0.4, 1.0, 2.0, 5.0 })
                foreach (double q in new[] { 0.0, 0.4, 1.0 })
                    foreach (double x in new[] { 0.0, 0.7 })
                        l.Add(new Case(p, 7.0, 7.0 * q, 7.0 * s, 7.0 * x));
        return l;
    }

    /// <summary>1 国の盤に財を並べ（ほかの財は死んだ財）、step を回した後の値段（基準の倍）を返す。</summary>
    internal static double[] OnBoard(IReadOnlyList<Case> cases, Action<Simulation, Region> step, Action<Coefficients>? coef = null)
    {
        var res = new double[cases.Count];
        for (int o = 0; o < cases.Count;)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());   // 束ごとに新しい国＝いつも月の初めから
            var r = sim.World.Region; coef?.Invoke(sim.World.Coef);
            var goods = r.Goods.Where(g => g.Tier != GoodTier.Service && g.RefPrice > 0).ToArray();
            foreach (var m in r.Markets) { m.LastDemand = 0; m.LastProduced = 0; m.Stock = 0; m.LastExport = 0; m.LastImport = 0; m.FlowAsleep = false; }
            int n = Math.Min(goods.Length, cases.Count - o);
            for (int i = 0; i < n; i++)
            {
                var m = r.Markets[goods[i].Id]; var k = cases[o + i];
                m.LastDemand = k.D; m.LastProduced = k.Q; m.Stock = k.S; m.LastExport = k.X; m.Price = k.P * goods[i].RefPrice * r.PriceLevel;
            }
            r.LiveDirty = true;
            step(sim, r);
            for (int i = 0; i < n; i++) res[o + i] = r.Markets[goods[i].Id].Price / (goods[i].RefPrice * r.PriceLevel);
            o += n;
        }
        return res;
    }

    /// <summary>T1 と同じ引数の口：市場の欄をそのまま純関数へ渡す（値段は基準の倍）。</summary>
    private static double Pure(in MarketFlow.GoodsK k, double refAbs, Case b, int h) => MarketFlow.GoodsStep(k, b.P * refAbs, b.D, b.Q, b.S, b.X, refAbs, h, out _) / refAbs;

    /// <summary>T1：純関数の歩みは、国内の値段の歩み（StepDay）と同じビット＝同じ引数で同じ値・市場の欄の読み落としが無い。
    /// 式の中身（輸出の足しなど）を落とす突然変異は T16 が赤になる（StepDay も同じ 1 本を呼ぶので、ここでは見えない）。</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(10)]
    [InlineData(1)]
    public void T1_純関数の歩みは国内の値段の歩みとビットで同じで輸出を読む(int h)
    {
        var grid = Grid();
        var k = new MarketFlow.GoodsK(new Coefficients());
        var refs = new List<double>();
        var got = OnBoard(grid, (sim, r) => { foreach (var g in r.Goods.Where(g => g.Tier != GoodTier.Service && g.RefPrice > 0)) refs.Add(g.RefPrice * r.PriceLevel); MarketFlow.StepDay(r, sim.World.Coef, h); });
        int moved = 0, exp = 0;
        for (int i = 0; i < grid.Count; i++)
        {
            double want = Pure(k, refs[i], grid[i], h);
            Assert.True(BitConverter.DoubleToInt64Bits(want) == BitConverter.DoubleToInt64Bits(got[i]), $"h={h} {grid[i]}：純関数 {want:R} ≠ StepDay {got[i]:R}");
            if (want != grid[i].P) moved++;
            if (grid[i].X > 0 && Math.Abs(want / Pure(k, refs[i], grid[i] with { X = 0 }, h) - 1) > 1e-3) exp++;
        }
        Assert.True(moved > grid.Count * 0.9 && exp > 50, $"盤が空の比べになっている（動いた {moved}・輸出で変わった {exp}）");
    }

    private static double Old(Coefficients c, Case b, double refAbs, int h)
        => OldGoodsWalk.GoodsStep(c, -DetMath.Log(c.PriceFloorFactor), DetMath.Log(c.PriceCeilFactor), b.P * refAbs, b.D, b.Q, b.S, b.X, refAbs, h, out _) / refAbs;

    /// <summary>T16：歩みの書き直し（冪を平方根と掛け算へ・値段を対数のまま回す）は、書き直す前の式の写し（OldGoodsWalk）と 1e-12 倍以内で同じ。
    /// 値段 0.011〜99 倍・在庫 0〜16 万か月分・産出と輸出の有り無し・需要の大小の乱数の盤。係数が既定の時と、弾力 0.4・鋭さ 6・増幅 2.5 乗の時（冪の側の道）。
    /// 盤には、1 日の動きが −1 以下になる在庫の山（値段の下の端 Eps へ落とす守り）を必ず含める。
    /// ⚠突然変異：守りを外す（非数になる）・帯の 1/8 乗の平方根を 1 回減らす → 赤。</summary>
    [Theory]
    [InlineData(30, false)]
    [InlineData(10, false)]
    [InlineData(1, false)]
    [InlineData(30, true)]
    [InlineData(1, true)]
    public void T16_書き直した歩みは前の式と同じ値段を返す(int h, bool other)
    {
        var c = new Coefficients(); if (other) { c.PriceElasticity = 0.4; c.SoftBandSharpness = 6; c.PriceAmpPower = 2.5; }
        var k = new MarketFlow.GoodsK(c); var rnd = new Random(7);
        double U(double a, double b) => a + (b - a) * rnd.NextDouble(); double E(double a, double b) => Math.Exp(U(Math.Log(a), Math.Log(b)));
        double worst = 0; Case at = default; int fall = 0;
        for (int i = 0; i < 40_000; i++)
        {
            double d = E(1e-3, 1e4);
            var b = new Case(E(0.011, 99), d, d * rnd.Next(3) switch { 0 => 0.0, 1 => U(0, 2), _ => E(1, 150) }, d * rnd.Next(3) switch { 0 => 0.0, 1 => U(0, 4), _ => E(1, 160_000) }, d * rnd.Next(2) * U(0, 2));
            double refAbs = E(0.05, 200), want = Old(c, b, refAbs, h), got = Pure(k, refAbs, b, h);
            Assert.True(got > 0 && double.IsFinite(got), $"{b}：{got}");
            double e = Math.Abs(got / want - 1); if (e > worst) { worst = e; at = b; }
            if (b.S > 1000 * d && b.P > 10) fall++;
        }
        Assert.True(fall > 100, $"在庫の山の盤が {fall}");
        Assert.True(worst <= 1e-12, $"最大の差 {worst:E2}（{at}）");
    }

    /// <summary>T16 の 2 つ目：止まった値段は元の値とビットで同じ（対数へ行って戻す丸めを出さない）。需給が釣り合い値段が基準の隣の数（±3 つ）に在る市場と、供給の無い財が高い所で止まった値段の隣の数。
    /// 供給の無い財は、止まれば眠りの印（AtRest）が立つ。釣り合って動かない財には立たない。⚠突然変異：動かない時に元の値段を返さない・眠りの印を立てない → 赤。</summary>
    [Fact]
    public void T16_止まった値段は元の値とビットで同じで供給の無い財は眠る()
    {
        var k = new MarketFlow.GoodsK(new Coefficients()); var rnd = new Random(3); int still = 0;
        static double Near(double v, int ulp) { for (; ulp > 0; ulp--) v = Math.BitIncrement(v); for (; ulp < 0; ulp++) v = Math.BitDecrement(v); return v; }
        for (int i = 0; i < 2000; i++)
        {
            double refAbs = Math.Exp(rnd.NextDouble() * 8 - 3), d = Math.Exp(rnd.NextDouble() * 8), at = Near(refAbs, i % 7 - 3);
            double got = MarketFlow.GoodsStep(k, at, d, d, d, 0, refAbs, 1, out var walk);
            Assert.True(walk.Unmoved && !walk.AtRest && BitConverter.DoubleToInt64Bits(got) == BitConverter.DoubleToInt64Bits(at), $"{at:R} → {got:R}");
        }
        for (int i = 0; i < 40; i++)
        {
            double refAbs = Math.Exp(rnd.NextDouble() * 8 - 3), p = 20 * refAbs; MarketFlow.GoodsWalk walk = default;
            for (int n = 0; n < 20_000 && !walk.Unmoved; n++) p = MarketFlow.GoodsStep(k, p, 7, 0, 0, 0, refAbs, 1, out walk);
            Assert.True(walk.AtRest && p > 20 * refAbs, $"供給の無い財が止まらない・眠らない（{p / refAbs}）");
            for (int u = -3; u <= 3; u++)
            {
                double at = Near(p, u), got = MarketFlow.GoodsStep(k, at, 7, 0, 0, 0, refAbs, 1, out walk);
                if (walk.Unmoved) { still++; Assert.True(BitConverter.DoubleToInt64Bits(got) == BitConverter.DoubleToInt64Bits(at), $"{at:R} → {got:R}"); }
            }
        }
        Assert.True(still > 100, $"動かない盤が {still}");
    }
}
