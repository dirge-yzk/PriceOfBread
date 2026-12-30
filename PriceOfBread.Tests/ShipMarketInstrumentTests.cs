using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/shipmarket の計器：capskip_s の右端の 7 列（外国から来た船の道。その右に線 fx/freightcost の 5 列）と trnation_s の右端の 9 列（商船の払いと帆船の値段の底）。期待は手の数。</summary>
[Collection("Instruments")]
public class ShipMarketInstrumentTests
{
    private const int Sail = Catalog.SailingShipId;
    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");
    private static void With(string tables, Action body)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_smk_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, tables);
        try { body(); } finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>フランスの港 t（10 隻）と内陸 i（5 隻）が帆船を買う。安い方から：フランスの別の港の 2 隻（国内＝数えない）、イギリスの港の 13 隻。軍艦 3 隻もイギリスから。
    /// 値段の高い内陸が先に買う＝内陸は国内の 2 隻と外国の 3 隻、t は外国の 10 隻。</summary>
    [Fact]
    public void I1_外国から来た船を道と行き先で分けて数える() => With("capskip_s", () =>
    {
        var b = SeaLandFreightTests.Make(); b.Sim.Coef.TransportWeightMarginScale = 0;   // 着値＝売り値
        World uk = b.Sim.Nations[0].World, fr = b.Sim.Nations[1].World;
        foreach (var w in new[] { uk, fr }) { w.WarmupFrozen = false; if (Instruments.CapskipPeek(w) is { } old) Array.Clear(old); }
        Region Port(World w, int k) => w.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ElementAt(k);
        var inland = fr.Regions.First(r => !r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && r.PortLandKm > 0 && Climate.CityCoord(r.Name) != default);
        var (s, t, home) = (Port(uk, 0), Port(fr, 0), Port(fr, 1));
        double px = b.Sim.Market.Price[Sail], pw = b.Sim.Market.Price[Catalog.WarshipId];
        void Sell(Region r, int g, double price, double q) { var m = r.Markets[g]; m.Price = price / b.Fx(r); m.Stock = q; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 1e15; }
        void Buy(Region r, int g, double price, double q) { var m = r.Markets[g]; m.Price = price / b.Fx(r); m.Stock = 0; m.TargetStock = q; m.LastDemand = 1e-13; m.LastProduced = 0; m.PrevImport = 1; }
        Sell(home, Sail, 1.1 * px, 2); Sell(s, Sail, 1.2 * px, 100); Sell(s, Catalog.WarshipId, 1.2 * pw, 100);
        Buy(inland, Sail, 2.1 * px, 5); Buy(t, Sail, 2.0 * px, 10); Buy(t, Catalog.WarshipId, 2.0 * pw, 3);
        b.Step();
        Near(5, inland.Markets[Sail].LastImport, "内陸の買い"); Near(10, t.Markets[Sail].LastImport, "港の買い"); Near(3, t.Markets[Catalog.WarshipId].LastImport, "軍艦の買い");
        double[] f = Instruments.CapskipPeek(fr)!, u = Instruments.CapskipPeek(uk)!;
        Near(13, f[Instruments.CkShipSea], "海で来た商船"); Near(3, f[Instruments.CkShipInland], "その内の内陸行き"); Assert.Equal(0.0, f[Instruments.CkShipLand]); Near(3, f[Instruments.CkNaval], "外国の軍艦");
        Assert.Equal((0.0, 0.0), (f[Instruments.CkSpentSea], f[Instruments.CkSpentLand])); Assert.Equal((0.0, 0.0), (u[Instruments.CkShipSea], u[Instruments.CkNaval]));
        Assert.Equal((0.0, 0.0), (u[Instruments.CkShipPot], f[Instruments.CkShipPot]));   // 船は海を自分で走る＝海の潜在量に立たない
        var head = Instruments.CapskipHeaderText.Split('\t'); Assert.Equal(3 + Instruments.CkLen, head.Length);
        Assert.Equal(new[] { "merchantShipSeaQty", "merchantShipLandQty", "merchantShipSeaInlandQty", "navalShipForeignQty", "shipSeaSpentSeaQty", "shipSeaSpentLandQty", "shipSeaPotentialWeight" }, head[(3 + Instruments.CkShipSea)..(3 + Instruments.CkCapAll)]);
        Assert.Equal("shipSeaPotentialWeight", head[3 + Instruments.CkShipPot]); Assert.Equal("navalShipForeignQty", head[3 + Instruments.CkNaval]);
    });

    /// <summary>2 か月：1 か月目は全ての州で値段 1。2 か月目、内陸の甲だけ 0.05・港の乙だけ 5。甲の 1 か月目は注文 5・売れる在庫 20＝比 0.25。</summary>
    [Fact]
    public void I2_帆船の値段の底と_落ちる前の月の注文と在庫の比() => With("*", () =>
    {
        var (_, w, c, b, _, inland) = ShipBuyNationTests.Board(); w.ShipCapacity = 1e9;   // 船は足りている＝商船は買わない
        var (x, y) = (inland[0], b[0]); int nIn = w.Regions.Count(r => !r.IsPort), nPort = w.Regions.Count - nIn;
        x.Markets[Sail].Stock = 18; x.Markets[Sail].LastSold = 2; x.Markets[Sail].LastDemand = 5;
        SeaBoard.Month(w, c); x.Markets[Sail].Price = 0.05; y.Markets[Sail].Price = 5; SeaBoard.Month(w, c);
        var v = Instruments.ShipPriceCols(w).Split('\t').Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(new[] { 0.0, 2 * nIn, 1, 0, 2 * nPort, 0, 1, 1, 0.25 }, v);
        Assert.Equal(new[] { "shipPaidPerYear", "sailInlandRegionMonths", "sailInlandLowRegionMonths", "sailInlandHighRegionMonths", "sailPortRegionMonths", "sailPortLowRegionMonths", "sailPortHighRegionMonths", "sailFellRegionMonths", "sailFellOrderPerStockSum" }, Instruments.TrNatHeader.Split('\t')[^14..^5]);
    });

    /// <summary>船の財の市場が無い世界（食だけの 2 州）でも、全ての表を出した走りが止まらず、州×月を 1 つも数えない。船の市場の在る盤で数えることは I2 が見る。</summary>
    [Fact]
    public void I3_船の市場が無い州は数えない() => With("*", () =>
    {
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine, Coef = new Coefficients() }, new NullAgent());
        Assert.All(sim.World.Regions, r => Assert.True(r.Markets.Length <= Sail, "前提：船の市場が無い"));
        sim.Run(1);
        Assert.NotNull(Instruments.ShipBuyOf(sim.World));   // 前提：この走りで月の数えが動いている
        Assert.Equal(string.Join('\t', Enumerable.Repeat("0", 9)), Instruments.ShipPriceCols(sim.World));
    });
}
