using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(868) c72tc 輸入の払い手の試験の盤面（TradeClearingTests.月の清算は…）と cearn_s の列 importBudgetExcessMaxPerClearing（(2222) importOldRuleBudgetStartPerQuarter は消した）の番人。
/// 事前登録 measurements/m868_20261106_prereg_tc.txt [3][4][6]。期待は計器と別の出所（試験が自分で置いた額から手で計算）から作る。
/// ⚠突然変異（measurements/m868_20261106/mutation_868.txt）：M3 清算ごとの超過を四半期の和に戻す（清算の頭で清算内の払いを 0 に戻さない）→「超過は清算ごとの最大」が赤。</summary>
[Collection("Instruments")]
public class TradeClearingBoardTests(ITestOutputHelper output)
{
    private static MultiNationSim Two() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };

    [Fact]
    public void 盤面の前提を数えて記録する()
    {
        var sim = Two();
        var w = sim.Nations[0].World;
        int noIdx = w.Regions.Count(r => r.MerchantPopIndex < 0);
        int small = w.Regions.Count(r => r.MerchantPopIndex >= 0 && !(r.Pops[r.MerchantPopIndex].Size > 1e-12));
        int noLive = w.Regions.Count(r => !r.Pops.Exists(p => p.Size > 1e-12));
        output.WriteLine($"英の州 {w.Regions.Count}：商人の添字なし {noIdx}・商人の人数 ≦1e-12 {small}・人の居る POP が無い {noLive}");
        Assert.Equal(0, noLive);   // 直した盤面で旗 1 の予算が全ての州で立つ前提（人の居る POP が 1 つも無い州は輸入できない）
    }

    private static (Region r, Pop m) MerchantRegion(MultiNationSim sim)
    {
        var w = sim.Nations[0].World;
        var r = w.Regions.First(x => x.MerchantPopIndex >= 0 && x.Pops[x.MerchantPopIndex].Size > 1e-12);
        return (r, r.Pops[r.MerchantPopIndex]);
    }

    [Fact]
    public void 枠の列は渡した枠をそのまま足し_返し残しの清算だけを数える()   // (2222) 旧＝〈旧の規則の予算〉の写し（列ごと消した）。計器は本体の枠を引数で受け取る
    {
        var sim = Two();
        var (r, m) = MerchantRegion(sim);
        m.Debt = new MoneyStock(0); m.SetSavings(250);
        var a0 = new Instruments.CearnAcc();
        Instruments.CearnImportHeadInto(a0, r, double.PositiveInfinity);
        Assert.True(double.IsPositiveInfinity(a0.ImpBudget)); Assert.Equal(0, a0.BillBlocked);
        m.Debt = new MoneyStock(5); m.SetSavings(250);   // 貯蓄 250 は枠でない＝渡した 40 だけを足す
        var a1 = new Instruments.CearnAcc();
        Instruments.CearnImportHeadInto(a1, r, 40);
        Instruments.CearnImportHeadInto(a1, r, 2);
        Assert.Equal(42.0, a1.ImpBudget); Assert.Equal(2, a1.BillBlocked); Assert.Equal(0, a1.BillBlockedDust);
    }

    [Fact]
    public void 超過は清算ごとの最大_他の清算の余りで隠れない()
    {
        var sim = Two();
        var (r, m) = MerchantRegion(sim);
        m.Debt = new MoneyStock(5); m.SetSavings(100);   // 手形でない（債務 ＞0）・枠 100 を渡す
        var a = new Instruments.CearnAcc();
        Assert.True(double.IsNegativeInfinity(a.ImpExMax), "清算が無ければ未定義（行では nan）");
        Instruments.CearnImportHeadInto(a, r, 100);   // 清算 1：在庫 100
        Instruments.CearnImportPaidInto(a, 130);   // 払い 130 → 超過 +30
        Instruments.CearnImportHeadInto(a, r, 100);   // 清算 2：頭で清算 1 を畳む
        Instruments.CearnImportPaidInto(a, 40);   // 払い 40 → 超過 −60
        Instruments.CearnImportHeadInto(a, r, 100);   // 清算 3：頭で清算 2 を畳む
        Instruments.CearnImportFoldInto(a);   // 行を書く前に最後の清算（払い 0 → −100）を畳む
        Assert.Equal(30.0, a.ImpExMax);   // 清算ごとの最大（四半期の和なら 170−100＝70）
    }

    [Fact]
    public void 超過の清算内の在庫に国庫の補助を足す_手形の清算は除く()
    {
        var sim = Two();
        var (r, m) = MerchantRegion(sim);
        m.Debt = new MoneyStock(5); m.SetSavings(100);
        var a = new Instruments.CearnAcc();
        Instruments.CearnImportHeadInto(a, r, 100);
        Instruments.CearnImportSubsidyInto(a, 25);   // 清算の頭の後に国庫の補助が払い手へ入る
        Instruments.CearnImportPaidInto(a, 120);   // 払い 120 ＝ 100＋25 以内
        Instruments.CearnImportFoldInto(a);
        Assert.Equal(-5.0, a.ImpExMax);
        m.Debt = new MoneyStock(0);   // 手形の清算（予算 ∞）は畳まない
        var b = new Instruments.CearnAcc();
        Instruments.CearnImportHeadInto(b, r, double.PositiveInfinity);
        Instruments.CearnImportPaidInto(b, 1e6);
        Instruments.CearnImportFoldInto(b);
        Assert.True(double.IsNegativeInfinity(b.ImpExMax));
    }
}
