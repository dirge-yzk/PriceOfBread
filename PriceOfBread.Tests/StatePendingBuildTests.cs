using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1634) c191fd 国営の待ち（目標＞棟）のある州でも、AI は待ちの無い財を +1 棟に選べる（旗 SlotWear の中・2 の⑯ の (d1)）の機構の番人。
/// 盤面は試験の中で置く（英国・開幕・律速を開く・全ての州の値段を参照の半分・置き済み・意志を今の棟にそろえる＝BuildSeesVacancyTests.Nation と同じ型）。
/// 1 つの州に着工できる財 A（待ちを置く）と財 B（どちらも棟が載る個体）を選ぶ。期待は手で置いた盤面のリテラル（+1・+0）。
/// 事前登録 measurements/m1634_20261205_prereg_fd.txt §4 の G1〜G5・I1。突然変異 μ0〜μ5 は measurements/m1634_20261205/mutation.txt。</summary>
[Collection("Instruments")]
public class StatePendingBuildTests
{
    private static bool Buildable(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    private static void Seat(Producer p, double seats, double fill) { p.Scale = seats; p.Capacity = seats; p.Output = seats * fill; }
    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    /// <summary>盤面：旗 SlotWear＝<paramref name="slotWear"/>。財 A に待ち（目標＝棟＋1・工事中でない）。A の値段 kA・B の値段 kB（参照の倍）。他の工事は全て 0 に置く。</summary>
    private static (World w, Region rg, int ri, Producer A, Producer B) Board(double slotWear, double kA, double kB)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.Coef.SlotWear = slotWear;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions)
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.StateTarget = World.StateUnits(p, w.Coef, true); }
        }
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).ToList();
            if (ok.Count < 2) continue;
            var a = ok[0]; var b = ok.First(p => p.GoodId != a.GoodId);
            foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
            Seat(a, 4.0, 1.0); Seat(b, 4.0, 1.0);
            a.SmoothedMargin = 0.5; b.SmoothedMargin = 0.5;
            Price(r, a.GoodId, kA); Price(r, b.GoodId, kB);
            a.StateTarget = World.StateUnits(a, w.Coef, true) + 1;   // 待ち（工事中でない）
            Assert.True(a.StateTarget > World.StateUnits(a, w.Coef, true), "前提：A に待ち");
            Assert.True(b.StateTarget == World.StateUnits(b, w.Coef, true), "前提：B に待ちが無い");
            return (w, r, w.Regions.IndexOf(r), a, b);
        }
        Assert.Fail("着工できる財を 2 つ持つ州が無い");
        return default;
    }

    private static (int A, int B) Decide((World w, Region rg, int ri, Producer A, Producer B) bd)
    {
        int a0 = bd.A.StateTarget, b0 = bd.B.StateTarget;
        new UtilityAgent().DecideQuarter(bd.w);
        return (bd.A.StateTarget - a0, bd.B.StateTarget - b0);
    }

    [Fact]
    public void G1_待ちのある州でも待ちの無い財Bを選ぶ()
    {
        var bd = Board(1.0, 0.5, 4.0);
        double sB = UtilityAgent.FacilityBuildScore(bd.w, bd.rg, bd.B).Score;
        Assert.True(double.IsFinite(sB) && sB > 0, "前提：B の点数が正 " + sB);
        var d = Decide(bd);
        Assert.Equal(0, d.A);
        Assert.Equal(1, d.B);
    }

    [Fact]
    public void G2_待ちの財A自身は点数が高くても候補に入らない()
    {
        var bd = Board(1.0, 4.0, 1.5);
        double sA = UtilityAgent.FacilityBuildScore(bd.w, bd.rg, bd.A).Score, sB = UtilityAgent.FacilityBuildScore(bd.w, bd.rg, bd.B).Score;
        Assert.True(double.IsFinite(sA) && double.IsFinite(sB) && sA > sB && sB > 0, $"前提：A {sA} > B {sB} > 0");
        var d = Decide(bd);
        Assert.Equal(0, d.A);
        Assert.Equal(1, d.B);
    }

    [Fact]
    public void G3_着工できる待ちは月の歩みで今までどおり着工する()
    {
        var bd = Board(1.0, 0.5, 4.0);
        Assert.False(bd.w.WarmupFrozen, "前提：助走の凍結の外");
        Assert.True(World.ConstructionAfford(bd.w, bd.rg) >= bd.w.Coef.FactoryStartAffordFloor, "前提：建材の門が開く");
        bd.w.StepStateTargets();
        Assert.True(bd.A.ConstructionLeft > 0, "待ちの A が着工しない");
    }

    [Fact]
    public void G4_待ちの予約とBの見込みの和が月の枠を超えればBは着工しない()
    {
        var bd = Board(1.0, 0.5, 4.0);
        double eA = UtilityAgent.NewFacilityOutlayPerMonth(bd.w, bd.rg, bd.A), eB = UtilityAgent.NewFacilityOutlayPerMonth(bd.w, bd.rg, bd.B);
        Assert.True(eA > 0 && eB > 0, $"前提：見込み eA {eA} eB {eB}");
        double cap = Math.Max(eA, eB) + 0.5 * Math.Min(eA, eB);   // 枠は A だけ・B だけなら入り、和は超える
        bd.w.LastAdminClaimPerMonth = new MoneyPerMonth(cap / (0.10 * bd.w.Coef.FiscalStressBufferMonths));
        Assert.Equal(cap, 0.10 * UtilityAgent.FiscalBufferOf(bd.w), 6);
        var d = Decide(bd);
        Assert.Equal(0, d.B);
        Assert.Equal(0, d.A);
    }

    [Fact]
    public void G5_旗0は待ちのある州を丸ごと外す()
    {
        var bd = Board(0.0, 0.5, 4.0);
        var d = Decide(bd);
        Assert.Equal(0, d.A);
        Assert.Equal(0, d.B);
    }

    private static (int Regions, int Pick, int Started, double IdleOutlay) Pend(double slotWear)
    {
        var bd = Board(slotWear, 0.5, 4.0);
        bool on0 = Instruments.On;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pend_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("aib_s");
            new UtilityAgent().DecideQuarter(bd.w);
            return Instruments.AibPendOf(bd.w);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0; }
    }

    [Fact]
    public void I1_計器は待ちのある州の選びを旗1で1つ旗0で0と数える()
    {
        var r1 = Pend(1.0);
        Assert.True(r1.Regions >= 1, "待ちのある州が数えられていない " + r1.Regions);
        Assert.Equal(1, r1.Pick);
        Assert.True(r1.IdleOutlay > 0, "工事中でない待ちの見込み " + r1.IdleOutlay);
        var r0 = Pend(0.0);
        Assert.True(r0.Regions >= 1, "対照：待ちのある州 " + r0.Regions);
        Assert.Equal(0, r0.Pick);
    }
}
