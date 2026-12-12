using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1827) 線 c246wf：清算の越境の楔 wedge＝関税＋穀物法の上乗せは、CornLawImportPenalty が負（輸入補助）なら負になりうる（係数に符号の検査は無い）。
/// その時は清算の下界の倍率 lbMul・行の門の下界 a1Lb が Math.Min(wedge, 0.0) で baseMul より小さく取られる。この道を外すと下界が真の着値を超えて、飛ばしてはいけない売り手を飛ばす。
/// 期待は手で置く：W1＝下界 ≦ 真の着値（監査の台帳）／W2＝下界を使う道と使わない道（LbOffForTest）で軌道が 1 ビットも違わない。
/// 突然変異（使い捨ての木）：BilateralMarket.cs の lbMul・a1Lb の Math.Min(wedge, 0.0) を外す→W1 か W2 が赤。
/// 既知の穴：計器 TbRow・T1Row の引数の 2 か所と、A-1 の uP＝min(unitA, lp) は、軌道の外から直接は見えない（uP の式は TradeBilateralInstrumentTests が手で固定）。</summary>
[Collection("Instruments")]
public class ClearingWedgeNonNegativeTests
{
    private static MultiNationSim Subsidy()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン"), WorldData.ByName("ロシア")], seed: 1783UL) { DiplomacyFrozen = true };
        sim.Coef.CornLawImportPenalty = -0.9;   // 負の楔（輸入補助）を作る
        sim.Coef.TransportMargin = 0.0;         // 運賃の上乗せを 0 にして、楔（−0.9）が着値を決める盤面にする（値段が自州より高くても着値が安い売り手が現れる）
        foreach (var n in sim.Nations) n.World.CornLaws = ReformLevel.Full;
        return sim;
    }

    private static List<long> Digest(MultiNationSim sim)
    {
        var d = new List<long>();
        void A(double v) => d.Add(BitConverter.DoubleToInt64Bits(v));
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            A(w.Treasury.Value); A(w.TotalMoney.Value); A(w.PriceLevel); A(w.TotalPopulation);
            foreach (var r in w.Regions) { A(r.SumPopulation()); foreach (var m in r.Markets) { A(m.Price); A(m.Stock); A(m.LastImport); A(m.LastExport); } }
        }
        return d;
    }

    [Fact]
    public void W1_負の楔でも下界は真の着値以下()
    {
        long n = 0, over = 0, nan = 0;
        InternationalMarket.LbAudit = ((delLB, del2, lp, buyer, seller) =>
        {
            n++;
            if (double.IsNaN(delLB) || double.IsNaN(del2)) nan++; else if (delLB > del2) over++;
        });
        try { var sim = Subsidy(); for (int q = 0; q < 4; q++) sim.StepQuarter(); }
        finally { InternationalMarket.LbAudit = null; }
        Assert.True(n > 2000, $"監査した充填が少ない（前提の破れ）{n}");
        Assert.Equal(0L, nan);
        Assert.Equal(0L, over);
    }

    private static (List<long> D, long Skips) Run(bool lbOff)
    {
        InternationalMarket.LbOffForTest = lbOff;
        try
        {
            var sim = Subsidy(); for (int q = 0; q < 4; q++) sim.StepQuarter();
            return (Digest(sim), sim.CostTotals()[CostLedger.ClearingSkipsLB]);
        }
        finally { InternationalMarket.LbOffForTest = false; }
    }

    [Fact]
    public void W2_負の楔でも下界を使う道は使わない道と軌道が同じ()
    {
        var off = Run(true); var on = Run(false);
        Assert.Equal(0L, off.Skips);
        Assert.True(on.Skips > 100, $"評価した件数が少ない（前提の破れ）{on.Skips}");
        Assert.Equal(off.D, on.D);
    }
}
