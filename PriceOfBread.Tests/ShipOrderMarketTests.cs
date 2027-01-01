using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>商船の注文が州の市場に立つ側（EconomyStep.Run の引数 shipOrder と、取り置きを買う Transport.Step）の試験。設計 root1230_shipmarket.md の表 A1・A10・A11・A16。
/// 盤：フランスの港の 1 州・作り手は軍艦（帆船を材に使う）と漁（残りの帆船を使う）だけ。軍艦の計画 P は同じ盤を注文なしで 1 回回して読む（値段と前の月で決まり、注文に依らない）。
/// 在庫 1.2P（月の頭に船の傷み 0.5% を引いた後）・商船の注文 3P＝届く比は 1.2÷(1＋3)＝0.3（設計の 在庫 12・材 10・注文 30）。</summary>
public class ShipOrderMarketTests
{
    private const int Sail = Catalog.SailingShipId;
    private static void Near(double want, double got, string what, double tol = 1e-12) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1e-9, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

    private static (World W, Coefficients C, Region R, Producer Navy, Producer Fish) Port(double stock)
    {
        var (_, w, c, b, _, _) = ShipBuyNationTests.Board(); var r = b[0];
        var navy = r.Producers.First(p => p.GoodId == Catalog.WarshipId); var fish = r.Producers.First(p => p.GoodId == Catalog.FishId);
        r.Producers.RemoveAll(p => p != navy && p != fish && !Catalog.IsLaborGood(p.GoodId));   // 働き手の行は残す（どの作り手も労働力を材に使う）
        navy.Bankrupt = fish.Bankrupt = false; navy.Output = 5; navy.LastInputFill = 1; navy.Scale = Math.Max(1, navy.Scale); fish.Output = 5; fish.LastInputFill = 1; fish.Scale = Math.Max(1, fish.Scale); fish.EffFill = 0.5;
        r.Markets[Catalog.WarshipId].Price = 100; r.Markets[Catalog.FishId].Price = 1.0; r.Markets[Catalog.ArtilleryId].Stock = 1e9; r.Markets[Sail].Stock = stock; r.Markets[Sail].Price = 1.0;
        return (w, c, r, navy, fish);
    }
    private static void Run(World w, Coefficients c, Region r, double[]? order) => EconomyStep.Run(r, c, 1.0, w.Bank, w, null, order);
    private static double Money(World w) { double t = w.Treasury.Value; foreach (var r in w.Regions) foreach (var p in r.Pops) t += p.Savings.Value; return t; }

    /// <summary>A1：商船と軍艦の材は同じ比 0.3 で届き、漁には残らない。届いた分は在庫に取り置く（売れた量には入れない）。需要は 1 度だけ、品切れ＝需要−在庫。A10：取り置きを買うと在庫はちょうど 0・需要は動かない・お金の和は同じ。</summary>
    [Fact]
    public void A1_A10_商船は軍艦の材と同じ比で届き_取り置きを後で買う()
    {
        var a = Port(1e9); Run(a.W, a.C, a.R, null);
        double plan = a.Navy.Output, catchBoats = a.R.Markets[Sail].LastDemand - plan;
        Assert.True(plan > 0.1 && catchBoats > 0.01, $"前提：軍艦の計画 {plan}・漁の船 {catchBoats}"); Assert.True(a.Navy.LastInputFill > 0.5, "前提：帆船の外の材が、下の 0.3 より多く届く");
        var x = Port(1.2 * plan / 0.995); var m = x.R.Markets[Sail];
        Run(x.W, x.C, x.R, [3 * plan, 0]);
        Near(plan, x.Navy.Output, "軍艦の計画（注文に依らない）");
        Near(0.3, m.LastRation.Value, "届いた比"); Near(0.3, x.Navy.LastInputFill, "軍艦の材の届いた比");
        Near(0.9 * plan, m.Stock, "取り置き"); Near(0.3 * plan, m.LastSold, "売れた量（軍艦の材だけ）", 1e-9);
        Near(4 * plan + catchBoats, m.LastDemand, "需要"); Near(4 * plan + catchBoats - 1.2 * plan, m.LastShortage, "品切れ");
        Assert.True(x.Fish.EffFill < 0.5, $"漁の船の届き {x.Fish.EffFill}（残りが無いので下がる）");
        // 取り置きを買う
        double cap0 = x.W.ShipCapacity, demand = m.LastDemand, m0 = Money(x.W); x.W.ShipCapacity = 0; x.C.ShipSteamCoalPerMonth = 0;
        var orders = new Transport.ShipOrders([new(x.R, [3 * plan, 0], new(x.R, 0, 0, 0, 0, 0, 0), [0, 0])], [30, 75], 90 * plan, 90 * plan);
        Transport.Step(x.W, x.C, orders);
        Assert.Equal(0.0, m.Stock); Near(1.2 * plan, m.LastSold, "売れた量（商船を足した後）", 1e-9); Assert.Equal(demand, m.LastDemand);
        Near(0.9 * plan * 30, x.W.ShipCapacity, "船腹"); Near(m0, Money(x.W), "お金の和");
    }

    /// <summary>A16：倒産した造船所の州。足りない量が商船の注文だけでも、造船所は再開する。注文が無ければ倒産のまま。</summary>
    [Fact]
    public void A16_倒産した造船所は商船の注文の品切れで再開する()
    {
        foreach (bool order in new[] { true, false })
        {
            var (_, w, c, b, _, _) = ShipBuyNationTests.Board(); var r = b[0];
            var yard = r.Producers.First(p => p.GoodId == Sail && Discovery.Gate(r, p) > 0);
            r.Producers.Clear(); r.Producers.Add(yard); yard.Bankrupt = true; yard.Output = 0; yard.SmoothedMargin = -0.99;
            r.Markets[Sail].Stock = 0; r.Markets[Sail].Price = 1e-6;   // 採算の再開の道を閉じる
            Run(w, c, r, order ? [5, 0] : null);
            Near(order ? 5 : 0, r.Markets[Sail].LastShortage, "品切れ"); Assert.Equal(!order, yard.Bankrupt);
        }
    }

    /// <summary>月の歩（Simulation）が、国の注文を州の月の前に立て、州の月の後に買う：船の無い国の 1 か月で、州の帆船の需要に国の注文がちょうど足され、届いた比の分だけ船腹が増える。注文の無い（目標 0 の）同じ盤との差で見る。</summary>
    [Fact]
    public void 月の歩は商船の注文を市場に立ててから買う()
    {
        (double Demand, double Ration, double Ships) Month(double potential)
        {
            var sim = new Simulation(new Scenario { Seed = 71, Kind = ScenarioKind.France }, new NullAgent()); sim.Run(4); var w = sim.World; var c = w.Coef;
            foreach (var r in w.Regions) { r.IsPort = true; r.LastTradePotential = potential; r.LastSeaHaul = 0; r.PortCapacity = 0; }
            Assert.Single(w.Regions); w.ShipCapacity = 0; w.ShipSteamShare = new Share(0); w.Discovered[Catalog.DiscoveryRowOf(Catalog.SteamshipId, "")] = false;
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            var m = w.Region.Markets[Sail]; return (m.LastDemand, m.LastRation.Value, w.ShipCapacity);
        }
        const double pot = 1e4; var a = Month(0); var b = Month(pot); double want = pot * 1.1 / 2 * 0.15 / 6;   // 荷 1e4 が港で 1.1 か月待つ（片端）＝目標・その 0.15 倍を積む重さ 6 の帆船で
        Assert.True(want > 10 && b.Ration > 0, $"前提：注文 {want}・届いた比 {b.Ration}"); Assert.Equal(0.0, a.Ships);
        Near(want, b.Demand - a.Demand, "需要に足された注文", 1e-9); Near(want * b.Ration * 6, b.Ships, "船腹", 1e-9);
    }

    /// <summary>A11：漁が止まった月の値段。値段 2.0・在庫 20・作り 10 の州で 1 か月、商船の注文 5 なら約 1.61、注文 0 なら約 0.016 へ落ちる（既知の崩れは注文が在る限り起きない）。</summary>
    [Theory]
    [InlineData(5, 1.61, 0.05)]
    [InlineData(0, 0.016, 0.004)]
    public void A11_商船の注文が在れば値段は底へ落ちない(double order, double price, double tol)
    {
        var (_, w, c, b, _, _) = ShipBuyNationTests.Board(); var r = b[0]; var m = r.Markets[Sail]; r.PriceLevel = 1.0;
        m.Price = 2.0; m.Stock = 20; m.LastProduced = 10; m.LastDemand = order; m.LastSold = 0; m.LastImport = m.LastExport = 0;
        for (int d = 0; d < Calendar.DaysPerMonth; d += c.PriceFlowStepDays) MarketFlow.StepDay(r, c, c.PriceFlowStepDays);
        Assert.True(Math.Abs(m.Price - price) <= tol, $"値段 {m.Price}（期待 {price}）");
    }
}
