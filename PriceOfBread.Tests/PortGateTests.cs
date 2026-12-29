using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/portprice：港を建てる門（設計 root1230_portgate.md 版 3 の §3-2 と §7）。期待は盤の数から手で書く：労働 0.5・製材 0.7・帆船 1.65・国債の利回り 0・潜在量 1,000・設備 0・帆船だけ。</summary>
[Collection("Instruments")]
public class PortGateTests
{
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1e-9, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

    /// <summary>フランス 1 国の盤。どの州も同じ値段・荷は海の道の長さ 0。</summary>
    private static (MultiNationSim Sim, World W, Coefficients C, Region Port) Board(double sail = 1.65, double yield = 0)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }; var w = sim.Nations[0].World; var c = w.Coef;
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        foreach (var r in w.Regions)
        {
            r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; r.LastPortFrozen = false; r.LastPortThroughput = 0; r.LastTradeThrottle = 1.0;
            r.Markets[Catalog.LaborId].Price = 0.5; r.Markets[Catalog.LumberId].Price = 0.7; r.Markets[Catalog.SailingShipId].Price = sail; r.Markets[Catalog.SailingShipId].Stock = 1; r.Markets[Catalog.SailingShipId].LastProduced = 0;
        }
        c.FreightRatePer10Mm = 0;   // 内陸の州の船も同じ代金
        w.ShipCapacity = 100; w.ShipSteamShare = new Share(0); w.GovBondRatePerYear = new RatePerYear(yield); w.WarmupFrozen = false; w.CostPriceLevel = 1; w.FiscalFundingRatio = new Share(1.0);
        w.Discovered[Discovery.SteamRow] = true;
        var port = w.Regions.First(r => r.IsPort && r.InvestorPopIndex >= 0); port.LastTradePotential = 1000;
        return (sim, w, c, port);
    }

    /// <summary>P1：今の船（1 隻＝重さ 55・乗組なし）の得は 1.1÷2×1.65×0.02÷55＝0.00033。建設費 0.55 を持つ費用 0.55×0.008÷3＝0.00146667 に届かない＝建てない。</summary>
    [Fact]
    public void P1_今の船では港は建たない()
    {
        var (_, w, c, _) = Board(); c.ShipLoadPerUnit = 55;
        double b = Transport.PortGain(w, c), k = Transport.PortKeepCost(w, c, 0.55);
        Near(0.00033, b, "得"); Near(0.55 * 0.008 / 3, k, "持つ費用"); Assert.Equal(0.0, Transport.PortWant(0, 1000, b, k, 0.55, c));
    }

    /// <summary>得の式の外の形：足りない分ちょうどで止まる（P5・P7）・減った分をちょうど埋める（P8b）・長く続けると潜在量に着く（P8）・数でない得は隠さない。</summary>
    [Fact]
    public void P5_P7_P8_足したい設備の形()
    {
        var c = new Coefficients(); const double k = 0.55 * 0.008 / 3;
        double Want(double built, double b) => Transport.PortWant(built, 1000, b, k, 0.55, c);
        Near(28.0, Want(0, 0.0066), "P2 の形：1000×3×(0.0066−0.00146667)÷0.55", 1e-6); Near(1000, Want(0, 0.3062), "P7：率が 1 を超える"); Assert.Equal(1000.0, Want(0, 0.3062));
        Assert.Equal(0.0, Want(1100, 0.3062)); Assert.Equal(0.0, Want(0, k)); Near(8.0, Want(1000, 0.0066), "P8b：減った 8 を埋める", 1e-12);
        double built = 0; for (int q = 0; q < 3000; q++) built = c.PortDecay.Remaining(built) + Want(built, 0.0066);
        Near(1000, built, "P8：長く続ける", 1e-9);
        Assert.True(double.IsNaN(Want(0, double.NaN)));
    }

    /// <summary>P10：利回りだけ上げると得より費用が速く増え、足したい設備が減る。値段を全部 2 倍にしても同じ。</summary>
    [Fact]
    public void P10_利回りと物価()
    {
        double Want(double yield, double scale)
        {
            var (_, w, c, _) = Board(1.65 * scale, yield); c.ShipLoadPerUnit = 6; double cost = 0.55 * scale;
            foreach (var r in w.Regions) r.Markets[Catalog.LaborId].Price *= scale;
            return Transport.PortWant(0, 1000, Transport.PortGain(w, c), Transport.PortKeepCost(w, c, cost), cost, c);
        }
        double a = Want(0, 1); Assert.True(a > 0); Assert.True(Want(0.05, 1) < a); Near(a, Want(0, 2), "値段 2 倍", 1e-12);
    }

    /// <summary>混ざった船隊の得：荷 1 を帆船が (1−s)÷混ぜ、汽船が残り運ぶ。帆船の分は港 1.1 か月、汽船の分は 0.35 か月と汽船の値段。</summary>
    [Fact]
    public void 混ざった船隊の得は荷の分け方で混ぜる()
    {
        var (_, w, c, _) = Board(); c.ShipLoadPerUnit = 6; w.ShipSteamShare = new Share(0.25); foreach (var r in w.Regions) { r.Markets[Catalog.SteamshipId].Price = 5; r.Markets[Catalog.SteamshipId].Stock = 1; }
        double m = 1.1 / 0.35, x = 0.75 / (0.75 + 0.25 * m);   // 海の道 0＝倍は港の月の比
        Near(0.5 * (x * 1.1 * (1.65 * 0.02 / 6) + (1 - x) * 0.35 * (5 * 0.02 / 6)), Transport.PortGain(w, c), "得");
    }
}
