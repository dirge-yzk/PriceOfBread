using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/portprice：商船の乗組（船腹 1 に労働 月 0.013・設計 root1230_portgate.md 版 3 の §5-2・§5-3・§5-10・盤 Q1 と Q2）。
/// 盤：フランス 1 国（ShipBuyNationTests.Board＝重さの盤・1 隻の船の力 30・港 b[0] だけに荷）。乗組だけを 0.013 に戻す。期待は手の数。</summary>
[Collection("Instruments")]
public class ShipCrewTests
{
    private const int Sail = Catalog.SailingShipId, Steam = Catalog.SteamshipId, L = Catalog.LaborId;
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1e-9, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");
    private static double Money(World w) { double t = w.Treasury.Value; foreach (var r in w.Regions) foreach (var p in r.Pops) t += p.Savings.Value; return t; }

    /// <summary>荷は港 A に 3・港 B に 1 の割り。労働の値段は A 0.5・B 0.9。船腹 1,000＝乗組の労働 13（A 9.75・B 3.25）・月の代金 7.8。</summary>
    internal static (World W, Coefficients C, Region A, Region B) Board(double savings = 1e6)
    {
        var (_, w, c, b, _, _) = ShipBuyNationTests.Board(); c.ShipCrewPerLoad = 0.013; w.ShipCapacity = 1000;
        SeaBoard.Pot(b[0], 3000); SeaBoard.Pot(b[1], 1000);
        foreach (var r in w.Regions) { r.Markets[L].LastRation = new Share(1.0); r.Markets[L].Price = 0.7; }
        b[0].Markets[L].Price = 0.5; b[1].Markets[L].Price = 0.9;
        foreach (var x in b) x.Pops[x.MerchantPopIndex].SetSavings(savings / 2);
        return (w, c, b[0], b[1]);
    }

    /// <summary>Q1：労働の届いた比が A 0.5・B 1 なら、そろう割合は 1−0.75×0.5＝0.625 で、船の力もその分。全部 0.5 なら半分。船の注文は 1 隻も増えない（人の不足は目標に入れない）。乗組 0 の盤と、船の無い国は 1。</summary>
    [Fact]
    public void Q1_乗組が足りないと船の力が減り_船の注文は増えない()
    {
        var (w, c, a, b) = Board(); double full = Transport.ShipPower(w, c), want = Transport.PlanShips(w, c, w.ShipCapacity)!.Want; Assert.True(want > 0); Assert.Equal(1.0, Transport.CrewFill(w, c));
        a.Markets[L].LastRation = new Share(0.5); Near(0.625, Transport.CrewFill(w, c), "そろう割合"); Near(0.625 * full, Transport.ShipPower(w, c), "船の力");
        b.Markets[L].LastRation = new Share(0.5); Near(0.5 * full, Transport.ShipPower(w, c), "半分"); Assert.Equal(want, Transport.PlanShips(w, c, w.ShipCapacity)!.Want);
        c.ShipCrewPerLoad = 0; Assert.Equal(1.0, Transport.CrewFill(w, c)); c.ShipCrewPerLoad = 0.013; w.ShipCapacity = 0; Assert.Equal(1.0, Transport.CrewFill(w, c));
    }

    /// <summary>払い手の貯蓄 3.9 は月の代金 7.8 の半分＝そろう割合 0.5・乗組の注文も半分・船の注文に回るお金は残らない。</summary>
    [Fact]
    public void Q1b_払えない乗組は雇えず_船の代金は乗組の後()
    {
        var (w, c, a, b) = Board(3.9); Near(0.5, Transport.CrewFill(w, c), "そろう割合");
        foreach (var r in w.Regions) { r.Markets[Sail].Stock = 1; }
        var o = Transport.PlanShips(w, c, w.ShipCapacity)!; Near(4.875, o.Crew.Single(x => x.R == a).Q, "A の乗組"); Near(1.625, o.Crew.Single(x => x.R == b).Q, "B の乗組"); Assert.Equal(2, o.Crew.Count); Assert.Equal(0.0, o.Asked);
        var rich = Board(1007.8); foreach (var r in rich.W.Regions) r.Markets[Sail].Stock = 0; var p = Transport.PlanShips(rich.W, rich.C, 1000)!;
        double due = p.Rows.Sum(x => x.Q[0] * x.R.Markets[Sail].Price); Assert.True(due <= 1000 * (1 + 1e-12), $"船の代金 {due} が、乗組の後の残り 1,000 を超えた");
    }

    /// <summary>Q2：帆船 1.0（力 30）と汽船 2.6（力 75・石炭 3.0）。乗組なしなら船の力 1 あたり 0.0333 と 0.0747 で帆船が安い。1 隻の一生の乗組 30×0.013×0.6÷0.02＝11.7 を足すと 0.423 と 0.231 で汽船が安い。</summary>
    [Fact]
    public void Q2_乗組を足すと船の選びが替わる()
    {
        var (w, c, _, _) = Board(); w.Discovered[Catalog.DiscoveryRowOf(Steam, "")] = true; foreach (var r in w.Regions) r.Discovered = w.Discovered;
        var v = Transport.ViewShips(w, c); double crew = 30 * 0.013 * (0.75 * 0.5 + 0.25 * 0.9) / 0.02; Near(11.7, crew, "手の数"); Near(crew, v.Crew, "一生の乗組"); Near(2.5, v.SteamMult, "汽船の倍"); Near(3.0, v.Fuel, "一生の石炭");
        Near((1.0 + crew) / 30, v.Cost(c, Sail, 1.0), "帆船"); Near((2.6 + crew + 3.0) / 75, v.Cost(c, Steam, 2.6), "汽船"); Assert.True(v.Cost(c, Steam, 2.6) < v.Cost(c, Sail, 1.0));
        c.ShipCrewPerLoad = 0; v = Transport.ViewShips(w, c); Assert.True(v.Cost(c, Steam, 2.6) > v.Cost(c, Sail, 1.0));
    }

    /// <summary>州の月：乗組の注文は労働の需要にちょうど足され、届いた分は売れた量に残る（在庫へ取り置かない）。月の後の払いは 注文×配り率×値段 で、国の全員が貯蓄の比で出し、お金の和は動かない。船を 1 隻も買わない国でも払う。</summary>
    [Fact]
    public void 乗組は労働の市場で雇われ_賃金は国の商人が払う()
    {
        (double Demand, double Sold, double Ration, double Paid, double Crew) Month(double crew)
        {
            var (w, c, a, b) = Board(); c.ShipCrewPerLoad = crew; c.ShipSteamCoalPerMonth = 0; SeaBoard.Pot(a, 1e-6); SeaBoard.Pot(b, 0);   // 荷はほぼ無い＝船は買わない・乗組は全部 A
            var o = Transport.PlanShips(w, c, w.ShipCapacity); Assert.True(o is null || o.Rows.Count == 0);
            EconomyStep.Run(a, c, 1.0, w.Bank, w, null, o?.Of(a)); var m = a.Markets[L]; double demand = m.LastDemand, sold = m.LastSold, px = m.Price, m0 = Money(w), s0 = b.Pops[b.MerchantPopIndex].Savings.Value, stock = m.Stock;
            double all = 0; foreach (var r in w.Regions) { int i = r.MerchantPopIndex; if (i >= 0) all += r.Pops[i].Savings.Value; }
            Transport.Step(w, c, o); double paid = s0 - b.Pops[b.MerchantPopIndex].Savings.Value, wages = (o?.Crew.Sum(x => x.Q) ?? 0) * m.LastRation.Value * px;
            Assert.True(Math.Abs(Money(w) - m0) <= 1e-9 * m0); Assert.Equal((stock, sold, demand), (m.Stock, m.LastSold, m.LastDemand));
            Assert.True(Math.Abs(paid - wages * s0 / all) <= 1e-6 * Math.Max(1e-9, wages), $"B の商人の払い {paid}・賃金 {wages} の貯蓄の比 {s0 / all}");
            return (demand, sold, m.LastRation.Value, wages, o?.Crew.Sum(x => x.Q) ?? 0);
        }
        var none = Month(0); var with = Month(0.013); Assert.Equal((0.0, 0.0), (none.Paid, none.Crew)); Near(13, with.Crew, "乗組の注文"); Assert.True(with.Paid > 0);
        Near(13, with.Demand - none.Demand, "労働の需要に足された分", 1e-6); Assert.True(with.Sold > none.Sold || with.Ration < 1, "売れた労働が増えるか、労働が足りない");
    }

    /// <summary>乗組の注文が大きい月は、労働力を作る財の作り手（輪の財）も同じ労働を分け合う：乗組が全部の 100 万倍を注文すると、労働を材に使うどの作り手にも労働はほとんど届かない。</summary>
    [Fact]
    public void 乗組の注文が大きい月は労働を全員で分ける()
    {
        double Reach(double crew)
        {
            var (w, c, a, _) = Board(); foreach (var p in a.Producers) if (p.Inputs.Any(x => x.GoodId == L) && Discovery.Gate(a, p) > 0) { p.Bankrupt = false; p.Scale = Math.Max(1, p.Scale); p.Output = Math.Max(1, p.Output); p.LastInputFill = 1; }
            a.Markets[L].Stock = 0; EconomyStep.Run(a, c, 1.0, w.Bank, w, null, [0, 0, crew]); return a.Producers.Where(p => p.Output > 1e-6 && p.Inputs.Any(x => x.GoodId == L)).Max(p => p.LastInputFill);
        }
        Assert.True(Reach(0) > 0.1, "前提：乗組が無ければ労働は届く"); double r = Reach(1e12); Assert.True(r < 1e-3, $"乗組が 1e12 の月に労働の届いた比 {r}");
    }

    /// <summary>州の月の間に払い手の貯蓄が半分に減ると、賃金も働いた量も半分になり、残りの労働は州の在庫へ戻る。</summary>
    [Fact]
    public void 払えない賃金の分の労働は売れなかった事にする()
    {
        var (w, c, a, b) = Board(); c.ShipSteamCoalPerMonth = 0; var o = new Transport.ShipOrders([], [30, 75], 0, 0, [(a, 10)]); var m = a.Markets[L]; m.Stock = 0; m.LastSold = 10; foreach (var x in new[] { a, b }) x.Pops[x.MerchantPopIndex].SetSavings(1.25);
        foreach (var r in w.Regions) if (r != a && r != b) { int i = r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex; if (i >= 0) r.Pops[i].SetSavings(0); }
        a.Producers.RemoveAll(p => p.GoodId != L); double m0 = Money(w); Transport.Step(w, c, o); Near(5, m.Stock, "戻った労働", 1e-6); Near(5, m.LastSold, "売れた労働", 1e-6); Near(m0, Money(w), "お金の和");
    }

    /// <summary>開幕の港：蒸気を知る国は、得が費用を超える港だけ潜在量、投資家の居ない港は 0。知らない国の設備は触らない。その待ちで船腹を解く。</summary>
    [Fact]
    public void 開幕の港は得が超える所だけ満たす()
    {
        var (n, w, c, b, rest, _) = ShipBuyNationTests.Board(); SeaBoard.Pot(b[0], 1000); SeaBoard.Pot(b[1], 1000); SeaBoard.Pot(rest[0], 500); w.GovBondRatePerYear = new RatePerYear(0); w.Discovered[Discovery.SteamRow] = false;
        foreach (var r in w.Regions) { r.LastSeaHaul = 0; r.PortCapacity = 7; r.Markets[L].Price = 0.5; r.Markets[Catalog.LumberId].Price = 0.7; r.Markets[Sail].Price = 10; } c.ShipSteamKmPerMonth = double.PositiveInfinity; c.ShipSteamPortMonths = 0.8;
        b[1].Markets[Catalog.LumberId].Price = 1e4;   // 製材が高い港は割に合わない
        Transport.OpenPorts(w, c); Assert.All(w.Regions, r => Assert.Equal(7, r.PortCapacity));
        w.Discovered[Discovery.SteamRow] = true; n.SolveOpeningTransport(); Assert.Equal((1000.0, 0.0, 0.0), (b[0].PortCapacity, b[1].PortCapacity, rest[0].PortCapacity));
        Near(1500, w.ShipCapacity, "船腹＝待つ荷だけの時間（重さ 1 が 1 か月）");
    }

    /// <summary>計器の開幕の表：港を置いた後の待ちで目標を計るので、見込みの船腹 1,000（荷 2,000 のうち港で待つ 1,000）が、置かれた船腹と同じになる。</summary>
    [Fact]
    public void 開幕の計器の見込みは置かれた船腹と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_crew_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "*");
        try
        {
            var (n, w, _, b, _, _) = ShipBuyNationTests.Board(); foreach (var r in w.Regions) { r.LastSeaHaul = 0; r.PortCapacity = 0; r.Markets[L].Price = 0.5; r.Markets[Catalog.LumberId].Price = 0.7; r.Markets[Sail].Price = 10; }
            SeaBoard.Pot(b[0], 1000); SeaBoard.Pot(b[1], 1000); b[1].Markets[Catalog.LumberId].Price = 1e4; w.GovBondRatePerYear = new RatePerYear(0); w.Discovered[Discovery.SteamRow] = true; n.SolveOpeningTransport();
            var st = typeof(Instruments).GetMethod("S", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, [typeof(World)])!.Invoke(null, [w])!;
            var row = ((string)st.GetType().GetField("TeRow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!.GetValue(st)!).Split('\t').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(1000, b[0].PortCapacity); Near(1000, w.ShipCapacity, "船腹"); Near(1000, row[2], "計器の目標", 1e-6); Near(1000, row[3], "計器の見込み", 1e-6); Near(1000, row[4], "置かれた船腹", 1e-6);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
