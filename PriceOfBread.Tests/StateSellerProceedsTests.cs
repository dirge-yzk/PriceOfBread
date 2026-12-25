using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>売り手が国営だけの州の売上：人の受け手（地代の持ち主・賃金の労働）が居なくても、国の取り分は国庫へ入り、商人へは残りだけが行く。総額は保存。</summary>
[Collection("Instruments")]
public class StateSellerProceedsTests
{
    private static (World W, Region R) Board()
    {
        var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("フランス"), Seed = 2055, PoliticsEnabled = true, FiscalEnabled = true }, new NullAgent());
        sim.Run(2);
        var w = sim.World; var r = w.Regions[0];
        var p = World.FindFactory(r, Catalog.SteelId)!;
        foreach (var q in r.Producers) if (q.GoodId == Catalog.SteelId) q.Output = 0;
        p.Output = 1.0; p.LastInputFill = 1.0; p.Scale = 1.0; p.BuiltScale = 1.0;   // 席の全てが国の建てた分＝国営だけ
        Assert.Equal(1.0, World.StateProfitShare(p), 12);
        Assert.Equal(1.0, EconomyStep.RentShareOf(p, r, w.Coef), 12);
        Assert.True(p.MadeOutput > 0 && r.MerchantPopIndex >= 0, "前提：作った量が正・商人の枠がある");
        return (w, r);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]   // 商人が 1 人も居ない州
    public void 清算所の払いは国庫へ入り総額が保存する(bool merchantAlive)
    {
        var (w, r) = Board();
        if (!merchantAlive) r.Pops[r.MerchantPopIndex].Size = 0;
        double t0 = w.Treasury.Value, s0 = r.Pops.Sum(p => p.Savings.Value), b0 = w.BaseMoney.Value, led0 = w.TreasuryLedger[(int)TreasuryCat.StateFactory];
        double moved = InternationalMarket.PaySales((null, null), r, Catalog.SteelId, 1000.0, w);
        Assert.Equal(1000.0, moved, 9);
        Assert.Equal(1000.0, w.Treasury.Value - t0, 6);
        Assert.Equal(1000.0, w.TreasuryLedger[(int)TreasuryCat.StateFactory] - led0, 6);
        Assert.Equal(0.0, r.Pops.Sum(p => p.Savings.Value) - s0, 6);
        Assert.Equal(1000.0, w.BaseMoney.Value - b0, 6);
    }

    [Fact]
    public void 州を指さない払いも国営だけなら国庫へ入る()
    {
        var (w, _) = Board();
        foreach (var rr in w.Regions) foreach (var q in rr.Producers) if (q.GoodId == Catalog.SteelId && !(World.StateProfitShare(q) >= 1.0 && q.Output == 1.0)) q.Output = 0;
        var payer = w.Regions[0].Pops.First(p => p.Size > 1e-6 && p.Savings.Value > 100);
        double t0 = w.Treasury.Value, s0 = payer.Savings.Value, b0 = w.BaseMoney.Value;
        Assert.Equal(50.0, InternationalMarket.PaySales((w, [payer]), null, Catalog.SteelId, 50.0, w), 9);
        Assert.Equal(50.0, w.Treasury.Value - t0, 6);
        Assert.Equal(-50.0, payer.Savings.Value - s0, 6);
        Assert.Equal(b0, w.BaseMoney.Value, 6);
        // 対照：売り手が 1 人も居なければ動かない（払い手に残る）
        foreach (var rr in w.Regions) foreach (var q in rr.Producers) if (q.GoodId == Catalog.SteelId) q.Output = 0;
        Assert.Equal(0.0, InternationalMarket.PaySales((w, [payer]), null, Catalog.SteelId, 50.0, w));
    }

    [Fact]
    public void 商人の居ない州でPOPが払えば国庫へ入り_計器は商人へ届かない額だけを数える()
    {
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            var (w, r) = Board();
            r.Pops[r.MerchantPopIndex].Size = 0;
            var payer = r.Pops.First(p => p.Size > 1e-6 && p.Savings.Value > 100);
            double b0 = w.BaseMoney.Value, s0 = payer.Savings.Value, t0 = w.Treasury.Value;
            w.DiagPay = null;
            Assert.Equal(50.0, InternationalMarket.PaySales((w, [payer]), r, Catalog.SteelId, 50.0, w), 9);
            Assert.Equal(-50.0, payer.Savings.Value - s0, 6);
            Assert.Equal(50.0, w.Treasury.Value - t0, 6);
            Assert.Equal(b0, w.BaseMoney.Value, 6);
            Assert.True(w.DiagPay is null || w.DiagPay[PayDiag.PopEmpty + 1] < 1e-9, "国庫へ入った額を〈商人へ届かない額〉に数えた");
        }
        finally { Instruments.On = saved; }
    }
}
