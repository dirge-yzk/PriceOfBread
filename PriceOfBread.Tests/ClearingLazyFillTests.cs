using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1812) 線 c241sp：清算の着値の充填の後回し（高速化・ビット恒等）。事前登録 measurements/m1812_20261212_prereg_sp.txt の L1〜L3。
/// 期待は旧の形（LazyFillOff＝後回しを切った道）の軌道の写しから取る＝同じ出所の式で作らない。
/// L1＝需要を上げて 1 行で最良が尽きて選び直す盤面／L2＝売り手の値段を全部同じにした盤面（下界と着値が並ぶ）／L3＝種 5 つ×毎州の値段を揺らした盤面。
/// 突然変異（使い捨ての木）：後回しの条件 > を >=（μ1）・選び直しで後回しを充填しない（μ2）・二番目の条件を外す（μ3）。</summary>
[Collection("Instruments")]
public class ClearingLazyFillTests
{
    private static MultiNationSim Four(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン"), WorldData.ByName("ロシア")], seed: seed) { DiplomacyFrozen = true };

    private static List<long> Digest(MultiNationSim sim)
    {
        var d = new List<long>();
        void A(double v) => d.Add(BitConverter.DoubleToInt64Bits(v));
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            A(w.Treasury.Value); A(w.TotalMoney.Value); A(w.GdpPerMonth.Value); A(w.PriceLevel); A(w.TotalPopulation);
            foreach (var r in w.Regions) { A(r.SumPopulation()); A(r.SumSavings().Value); A(r.LastTradePotential); A(r.LastTradeThrottle); A(r.LastLandPotential); A(r.LastLandHaul); foreach (var m in r.Markets) { A(m.Price); A(m.Stock); A(m.LastImport); A(m.LastExport); } }
        }
        return d;
    }

    private static (List<long> D, long Fills, long Eval, double Imports) Run(bool lazyOff, ulong seed, int quarters, Action<MultiNationSim, int> mut)
    {
        InternationalMarket.LazyFillOff = lazyOff;
        try
        {
            var sim = Four(seed);
            for (int q = 0; q < quarters; q++) { mut(sim, q); sim.StepQuarter(); }
            var cost = sim.CostTotals();
            double imp = 0;
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets) imp += m.LastImport;
            return (Digest(sim), cost[CostLedger.ClearingFills], cost[CostLedger.ClearingSkipsLB], imp);
        }
        finally { InternationalMarket.LazyFillOff = false; }
    }

    private static void Same(Action<MultiNationSim, int> mut, ulong seed, int quarters, out long fillsOn, out long fillsOff)
    {
        var off = Run(true, seed, quarters, mut);
        var on = Run(false, seed, quarters, mut);
        Assert.Equal(off.D, on.D);                      // 軌道の写しが 1 ビットも違わない
        Assert.Equal(off.Eval, on.Eval);                // 下界を評価した売り手は同じ（訪問集合は同じ）
        Assert.True(off.Imports > 0, $"輸入が無い（前提の破れ）{off.Imports}");
        fillsOn = on.Fills; fillsOff = off.Fills;
    }

    [Fact]
    public void L1_需要を上げて最良が尽きる盤面で後回しの有無の軌道が同じで充填は減る()
    {
        Same((sim, q) =>
        {
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets) { m.LastDemand *= 30; m.TargetStock *= 30; }
        }, 1783UL, 4, out long on, out long off);
        Assert.True(off > 1000, $"充填が少ない（前提の破れ）{off}");
        Assert.True(on < off, $"後回しが働いていない on={on} off={off}");
    }

    [Fact]
    public void L2_売り手の値段を揃えた盤面で同点の割りが同じ()
    {
        Same((sim, q) =>
        {
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets) m.Price = 10.0;
        }, 1784UL, 3, out long on, out long off);
        Assert.True(off > 1000, $"充填が少ない（前提の破れ）{off}");
        Assert.True(on <= off);
    }

    [Fact]
    public void L3_種と値段の揺らぎの多数の盤面で後回しの有無の軌道が同じ()
    {
        long sumOn = 0, sumOff = 0; int boards = 0;
        foreach (ulong seed in new ulong[] { 1783, 1785, 1790, 1801, 1812 })
        {
            Same((sim, q) =>
            {
                ulong s = seed * 2654435761UL + 12345UL + (ulong)q * 977UL;   // 呼びごとに同じ初期値＝旧と新の腕で同じ揺らぎ
                foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets)
                {
                    s = s * 6364136223846793005UL + 1442695040888963407UL;
                    double u = (s >> 11) / (double)(1UL << 53);
                    m.Price *= 0.6 + 0.8 * u;
                }
            }, seed, 3, out long on, out long off);
            sumOn += on; sumOff += off; boards++;
        }
        Assert.Equal(5, boards);
        Assert.True(sumOff > 5000, $"充填が少ない（前提の破れ）{sumOff}");
        Assert.True(sumOn < sumOff, $"後回しが働いていない on={sumOn} off={sumOff}");
    }
}
