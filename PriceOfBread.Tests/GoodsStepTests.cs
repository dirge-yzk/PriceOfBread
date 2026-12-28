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
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region; coef?.Invoke(sim.World.Coef);
        var goods = r.Goods.Where(g => g.Tier != GoodTier.Service && g.RefPrice > 0).ToArray();
        var res = new double[cases.Count];
        for (int o = 0; o < cases.Count; o += goods.Length)
        {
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
        }
        return res;
    }

    /// <summary>T1 と同じ引数の口：市場の欄をそのまま純関数へ渡す（値段は基準の倍）。</summary>
    private static double Pure(Coefficients c, double refAbs, Case k, int h, double lnFloor, double lnCeil)
        => MarketFlow.GoodsStep(c, lnFloor, lnCeil, k.P * refAbs, k.D, k.Q, k.S, k.X, refAbs, h, out _) / refAbs;

    /// <summary>T1：純関数の歩みは、国内の値段の歩み（StepDay）と同じビット＝同じ引数で同じ値・市場の欄の読み落としが無い。
    /// ⚠突然変異：関数の側の輸出の足しを落とす → 赤（輸出の在る盤と無い盤の値段が同じになる＝下の 2 つ目の確かめ）。</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(10)]
    [InlineData(1)]
    public void T1_純関数の歩みは国内の値段の歩みとビットで同じで輸出を読む(int h)
    {
        var grid = Grid();
        var c = new Coefficients(); double lnF = -DetMath.Log(c.PriceFloorFactor), lnC = DetMath.Log(c.PriceCeilFactor);
        var refs = new List<double>();
        var got = OnBoard(grid, (sim, r) => { foreach (var g in r.Goods.Where(g => g.Tier != GoodTier.Service && g.RefPrice > 0)) refs.Add(g.RefPrice * r.PriceLevel); MarketFlow.StepDay(r, sim.World.Coef, h); });
        int moved = 0, exp = 0;
        for (int i = 0; i < grid.Count; i++)
        {
            double want = Pure(c, refs[i], grid[i], h, lnF, lnC);
            Assert.True(BitConverter.DoubleToInt64Bits(want) == BitConverter.DoubleToInt64Bits(got[i]), $"h={h} {grid[i]}：純関数 {want:R} ≠ StepDay {got[i]:R}");
            if (want != grid[i].P) moved++;
            if (grid[i].X > 0 && Math.Abs(want / Pure(c, refs[i], grid[i] with { X = 0 }, h, lnF, lnC) - 1) > 1e-3) exp++;
        }
        Assert.True(moved > grid.Count * 0.9 && exp > 50, $"盤が空の比べになっている（動いた {moved}・輸出で変わった {exp}）");
    }
}
