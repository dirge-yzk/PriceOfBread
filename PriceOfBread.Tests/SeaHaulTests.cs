using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/seahaul：海の荷に距離と港の待ちを持たせる（設計 root1229_seahaul.md 版 2 の段 3・事前登録 measurements/fx_seahaul_20261229_prereg.txt の H1〜H26）。
/// 期待は設計の値（帆船 4,430 km/月・港 1.1 か月、汽船 11,500 km/月・港 0.35 か月・石炭 0.31、1 隻の積む重さ 6・乗組 0.013 は線 fx/portprice）から手で書いた数か、その場の手の式。Transport の関数の値を期待に使わない。
/// 盤：イギリスとフランス（陸でつながらない）・1 財・重さで数える。海の km は道の表で置き換えられないので、清算の盤では〈速さ〉を（実の km÷置きたい km）倍して、置きたい km の時間にする。</summary>
[Collection("Instruments")]
public class SeaHaulTests
{
    private const double VSail = 4430, VSteam = 11500, PSail = 1.1, PSteam = 0.35, Load = 6, CoalQ = 0.31, Crew = 0.013;
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");
    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);
    private static Region[] Ports(World w) => w.Regions.Where(r => { var c = Climate.CityCoord(r.Name); return r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && (c.Lat != 0 || c.Lon != 0); }).ToArray();

    [Fact]
    public void 値は設計のとおり()
    {
        var c = new Coefficients();
        Assert.Equal((VSail, VSteam, PSail, PSteam, CoalQ, Load, Crew), (c.ShipSailKmPerMonth, c.ShipSteamKmPerMonth, c.ShipSailPortMonths, c.ShipSteamPortMonths, c.ShipSteamCoalPerMonth, c.ShipLoadPerUnit, c.ShipCrewPerLoad));
        Assert.Equal(30.0, c.TransportCapPerUnit);   // 線路は前のまま
    }

    // ───────── 国の盤（清算なし） ─────────

    /// <summary>フランス 1 国。荷は全て 0・設備 0・帆船だけ・船 0。</summary>
    private static World Nation()
    {
        var w = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0].World;
        foreach (var r in w.Regions) { r.LastTradePotential = 0; r.LastSeaHaul = 0; r.LastLandPotential = 0; r.PortCapacity = 0; r.LastPortFrozen = false; }
        w.ShipCapacity = 0; w.ShipSteamShare = new Share(0);
        Assert.True(w.Regions.Count >= 4); return w;
    }
    /// <summary>重さ weight の荷 1 本を、km 離れた 2 州の間に置く（潜在量は両端に全部・運びは半分ずつ）。</summary>
    private static void Cargo(Region a, Region b, double weight, double km) { foreach (var r in new[] { a, b }) { r.LastTradePotential += weight; r.LastSeaHaul += weight * km / 2; } }

    /// <summary>H4：荷が 2,000 km だけの国の汽船 1 隻は帆船 2.961 隻分、8,000 km だけなら 2.779 隻分（遠いほど港の待ちの差が薄まる）。荷の無い国は港の月の比。</summary>
    [Theory]
    [InlineData(2000, 2.961)]
    [InlineData(8000, 2.779)]
    public void H4_汽船の倍は荷の遠さから出る(double km, double want)
    {
        var w = Nation(); var c = w.Coef; Near(1.1 / 0.35, Transport.SeaWorkOf(w, c).SteamMult(c), "荷の無い国");
        Cargo(w.Regions[0], w.Regions[1], 100, km);
        Near((km / VSail + PSail) / (km / VSteam + PSteam), Transport.SeaWorkOf(w, c).SteamMult(c), $"{km} km"); Near(want, Transport.SeaWorkOf(w, c).SteamMult(c), "設計の数", 5e-4);
    }

    /// <summary>H5：港の設備 20 は、潜在量 50 の州の港の分の時間を 27.5 から 16.5 へ、潜在量 5 の州では 0 へ減らす。荷の無い州の待ちの割合は、設備が在れば 0・無ければ 1。</summary>
    [Fact]
    public void H5_港の設備は待つ荷を減らす()
    {
        var w = Nation(); var c = w.Coef; var a = w.Regions[0];
        a.LastTradePotential = 50; Near(27.5, Transport.SailTime(a, c), "設備 0"); Near(1.0, Transport.WaitShare(a), "設備 0 の待ち");
        a.PortCapacity = 20; Near(16.5, Transport.SailTime(a, c), "設備 20"); Near(0.6, Transport.WaitShare(a), "設備 20 の待ち"); Near(16.5, Transport.Target(w, c), "目標も同じ量");
        a.LastTradePotential = 5; Assert.Equal(0.0, Transport.SailTime(a, c)); Assert.Equal(0.0, Transport.WaitShare(a));
        a.LastTradePotential = 0; Assert.Equal(0.0, Transport.WaitShare(a)); a.PortCapacity = 0; Assert.Equal(1.0, Transport.WaitShare(a));
    }

    /// <summary>H6：汽船は海の上でだけ石炭を焚く。荷の重さが同じで道が 2,000 km から 8,000 km になると、海にいる割合は 0.332 から 0.665、同じ隻数の石炭は 2.00 倍。</summary>
    [Fact]
    public void H6_汽船の石炭は海にいる割合に比例する()
    {
        double Coal(double km)
        {
            var w = Nation(); var c = w.Coef; Cargo(w.Regions[0], w.Regions[1], 100, km); w.ShipCapacity = 1000 * Load; w.ShipSteamShare = new Share(1.0);
            foreach (var r in w.Regions) { r.Markets[Catalog.CrudeOilId].LastProduced = 0; int i = r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex; if (i >= 0) r.Pops[i].SetSavings(1e9); }
            double Q() => w.Regions.Sum(r => r.Markets[Catalog.CoalId].LastDemand);
            double q0 = Q(); typeof(Transport).GetMethod("BuyShipFuel", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [w, c]); return Q() - q0;
        }
        double a = Coal(2000), b = Coal(8000);
        Near(1000 * CoalQ * (2000 / VSteam) / (2000 / VSteam + 0.35), a, "2,000 km の石炭", 1e-6); Near(1000 * CoalQ * 0.332, a, "設計の数", 2e-3); Near(1000 * CoalQ * 0.665, b, "設計の数", 2e-3); Near(2.00, b / a, "比", 5e-3);
    }

    /// <summary>H21：設備が全ての州の潜在量と同じなら港で待たない＝汽船の倍は速さの比 2.596 だけ。港の月をいくつに替えても、倍も買いの費用の比も動かない。</summary>
    [Fact]
    public void H21_待ちが無ければ港の月は何にも効かない()
    {
        (double Mult, double Ratio) Run(double sail, double steam)
        {
            var w = Nation(); var c = w.Coef; c.ShipSailPortMonths = sail; c.ShipSteamPortMonths = steam; Cargo(w.Regions[0], w.Regions[1], 100, 5000); foreach (var r in w.Regions) r.PortCapacity = r.LastTradePotential;
            w.Discovered[Catalog.DiscoveryRowOf(Catalog.SteamshipId, "")] = true; foreach (var r in w.Regions) { r.Discovered = w.Discovered; r.Markets[Catalog.CrudeOilId].LastProduced = 0; r.Markets[Catalog.CoalId].Price = 0.5; r.Markets[Catalog.SteamshipId].Stock = 1; r.Markets[Catalog.LaborId].Price = 0.5; }
            var v = Transport.ViewShips(w, c); return (v.SteamMult, v.Cost(c, Catalog.SteamshipId, 2.0) / v.Cost(c, Catalog.SailingShipId, 1.0));
        }
        var a = Run(PSail, PSteam); var b = Run(9, 0.1);
        Near(VSteam / VSail, a.Mult, "汽船の倍"); Near(2.596, a.Mult, "設計の数", 5e-4); Assert.Equal(Bits(a.Mult), Bits(b.Mult)); Assert.Equal(Bits(a.Ratio), Bits(b.Ratio));
        double men = Load * Crew * 0.5 / 0.02; Near((2.0 + men + CoalQ * 0.5 / 0.02) / (1.0 + men) / (VSteam / VSail), a.Ratio, "買いの費用の比＝(値段＋一生の乗組＋一生の石炭)÷(帆船の値段＋一生の乗組)÷倍（海にいる割合 1）");
    }

    /// <summary>H18：州の並びを逆にしても、目標・船の力・取り分の和・土地の損得の船の費用は全ビット同じ（汽船の混ざった船隊・設備の在る州と無い州）。</summary>
    [Fact]
    public void H18_州の並びを逆にしても全ビット同じ()
    {
        var w = Nation(); var c = w.Coef; int k = 0; foreach (var r in w.Regions) { k++; r.LastTradePotential = 1000 + 37 * k; r.LastSeaHaul = 1_000_003.0 * k; r.PortCapacity = 100 * (k % 5) * (k % 5); }
        w.ShipCapacity = 30000; w.ShipSteamShare = new Share(0.3);
        long[] Read() => [Bits(Transport.Target(w, c)), Bits(Transport.ShipPower(w, c)), Bits(Transport.ShareBasis(w, c).TotalTime), Bits(Diplomacy.LandRatesOf(w, c).ShipPerBurden)];
        var a = Read(); w.Regions.Reverse(); Assert.Equal(a, Read()); Assert.All(a, x => Assert.True(BitConverter.Int64BitsToDouble(x) > 0));
    }

    /// <summary>H22：港の得が大きくても、減った後の設備が潜在量を超える港へは投資家も国庫も払わない（もう待ちが無い）。減った後に 1 足りなければ両方が払う。得が 0 の国は、待ちが在っても払わない。</summary>
    [Theory]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    public void H22_待ちの残っていない港へは投資家も国庫も払わない(double shortBy, bool pays)
    {
        var w = Nation(); var c = w.Coef; w.WarmupFrozen = false; w.Discovered[Discovery.SteamRow] = true; w.FiscalCapacityPerMonth = new MoneyPerMonth(100);
        var r = w.Regions.First(x => x.IsPort && x.InvestorPopIndex >= 0); r.LastPortThroughput = 1000; r.LastTradePotential = 500; r.PortCapacity = (500 - shortBy) / 0.992; r.Pops[r.InvestorPopIndex].SetSavings(1e6); SeaBoard.PortsPay(c);
        var v = Transport.ViewPorts(w, c, false); Near(1000, v.Throughput, "取扱高の和"); var bill = Transport.PortBillOf(w, r, c, v, new Share(1.0));
        Assert.Equal(pays, bill.Investor > 0); Assert.Equal(pays, w.PortStateRequest(r, v) > 0); Near(pays ? 1 : 0, bill.Units, "足したい設備", 1e-9);
        c.ShipSailPortMonths = 0; v = Transport.ViewPorts(w, c, false); Assert.Equal(0.0, w.PortStateRequest(r, v)); Assert.Equal(0.0, Transport.PortBillOf(w, r, c, v, new Share(1.0)).Investor);
    }

    /// <summary>H23：国の荷の km だけを 2 倍にし、船も目標に合わせて増やすと、国の無い土地の船の見込みは変わらない（見込みは船腹そのものでなく、今の船が運べる重さで読む）。帆船だけの国では着手の前と同じ〈重さ×月の減り×値段÷30〉。</summary>
    [Fact]
    public void H23_土地の損得の船の見込みは国の荷の遠さに依らない()
    {
        double Rate(double km, double fill, out double cap)
        {
            var w = Nation(); var c = w.Coef; Cargo(w.Regions[0], w.Regions[1], 1000, km); w.CostPriceLevel = 1.7;
            cap = w.ShipCapacity = fill * 2000 * (km / VSail + PSail) / 2; return Diplomacy.LandRatesOf(w, c).ShipPerBurden;   // 目標＝荷 1,000 の片道の時間
        }
        double a = Rate(5000, 0.8, out double ca), b = Rate(10000, 0.8, out double cb);
        Near(0.8 * 2000 * 0.02 * Catalog.RefPrices[Catalog.SailingShipId] / 30 * 1.7, a, "0.8×潜在量の和 2,000×0.02×値段÷30×物価"); Near(a, b, "km 2 倍"); Assert.True(cb > 1.3 * ca, "前提：船腹は増えている");
    }

    /// <summary>汽船の混ざった船隊の見込み：今の船が運べる重さを重さ 30 の帆船の隻数で数え、混ざった 1 隻の費用（代金の減り＋海の上の石炭）を、混ざった 1 隻の働きで割る。本体と計器の両方が手の数に合う。</summary>
    [Fact]
    public void H23b_汽船の混ざった船隊の見込みは手の数と計器に合う()
    {
        var w = Nation(); var c = w.Coef; Cargo(w.Regions[0], w.Regions[1], 1000, 6000); w.CostPriceLevel = 1.3; w.ShipCapacity = 900; w.ShipSteamShare = new Share(0.25); w.Region.Markets[Catalog.CrudeOilId].LastProduced = 0;
        double sail = 6000 / VSail + PSail, steam = 6000 / VSteam + PSteam, m = sail / steam, mix = 0.75 + 0.25 * m, sea = 6000 / VSteam / steam;
        double carry = 900 * mix / (sail / 2), per = 0.75 * 0.02 * Catalog.RefPrices[Catalog.SailingShipId] + 0.25 * (0.02 * Catalog.RefPrices[Catalog.SteamshipId] + CoalQ * sea * Catalog.RefPrices[Catalog.CoalId]);
        double want = carry / 30 * per / mix * 1.3;
        Near(want, Diplomacy.LandRatesOf(w, c).ShipPerBurden, "本体");
        Near(want, (double)typeof(Instruments).GetMethod("LandShipBill", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [w, c])!, "計器");
    }

    /// <summary>H26：買った汽船 1 隻は船腹（積める重さ）へ 6 だけ足し、働きの倍は割合の側で効く。足りない分は船の力で数えるので、汽船は帆船の 1/倍 の隻数で足りる。</summary>
    [Fact]
    public void H26_汽船は帆船と同じ重さを積み_倍の分だけ少ない隻数で足りる()
    {
        double Units(bool steam, out World w)
        {
            w = Nation(); var c = w.Coef; Cargo(w.Regions[0], w.Regions[1], 1e4, 5000); foreach (var r in w.Regions) r.IsPort = true;
            w.Discovered[Catalog.DiscoveryRowOf(Catalog.SteamshipId, "")] = true;
            foreach (var r in w.Regions)
            {
                r.Discovered = w.Discovered; r.Markets[Catalog.SailingShipId].Stock = steam ? 0 : 1e6; r.Markets[Catalog.SteamshipId].Stock = steam ? 1e6 : 0; r.Markets[Catalog.SailingShipId].Price = r.Markets[Catalog.SteamshipId].Price = 1;
                r.Markets[Catalog.CrudeOilId].LastProduced = 0; foreach (int i in new[] { r.MerchantPopIndex, r.InvestorPopIndex }) if (i >= 0) r.Pops[i].SetSavings(1e9);
            }
            int g = steam ? Catalog.SteamshipId : Catalog.SailingShipId; double s0 = 0; foreach (var r in w.Regions) s0 += r.Markets[g].Stock; SeaBoard.Month(w, c); double s1 = 0; foreach (var r in w.Regions) s1 += r.Markets[g].Stock; return s0 - s1;
        }
        double t = 1e4 * (5000 / VSail + PSail), m = (5000 / VSail + PSail) / (5000 / VSteam + PSteam);
        double a = Units(false, out var wa), b = Units(true, out var wb);
        Near(0.15 * t / Load, a, "帆船の隻数（目標の 15%）", 1e-6); Near(0.15 * t / Load / m, b, "汽船の隻数", 1e-6);
        Near(a * Load, wa.ShipCapacity, "帆船の船腹", 1e-6); Near(b * Load, wb.ShipCapacity, "汽船の船腹", 1e-6); Assert.Equal(1.0, wb.ShipSteamShare.Value);
    }

    /// <summary>H15：開幕の解きの次の月に、船腹は目標のまま動かない（買い切れる盤）。</summary>
    [Fact]
    public void H15_開幕の解きの次の月に船腹が動かない()
    {
        var n = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0]; var w = n.World; var c = w.Coef;
        foreach (var r in w.Regions)
        {
            r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; r.Markets[Catalog.SteamshipId].Stock = 0;
            foreach (int i in new[] { r.MerchantPopIndex, r.InvestorPopIndex }) if (i >= 0) r.Pops[i].SetSavings(1e9);
        }
        Cargo(w.Regions[0], w.Regions[1], 1000, 7000); w.Regions[0].PortCapacity = 400;
        n.SolveOpeningTransport(); double want = 1000 * 7000 / VSail + (600 + 1000) * PSail / 2;
        Near(want, w.ShipCapacity, "開幕の船腹＝荷の時間の和"); foreach (var r in w.Regions) r.Markets[Catalog.SailingShipId].Stock = Math.Max(r.Markets[Catalog.SailingShipId].Stock, 100); SeaBoard.Month(w, c); Near(want, w.ShipCapacity, "次の月");
    }

    // ───────── 清算の盤 ─────────

    /// <summary>売り手（イギリスの港 s）→買い手（フランスの港 t）。既定の港の月・道の時間は km の荷と同じになるように速さを合わせる。船は手で置く（capS と capT＝両端の国の船の力・帆船の時間）。</summary>
    private static (SeaLandFreightTests.Bd B, Region S, Region T, double Real) Lane(double km, double capS, double capT, double builtS = 0, double builtT = 0)
    {
        var b = SeaLandFreightTests.Make(); var c = b.Sim.Coef; var uk = b.Sim.Nations[0].World; var fr = b.Sim.Nations[1].World; var s = Ports(uk)[0]; var t = Ports(fr)[0];
        double real = SeaKm(b, s, t); foreach (var x in b.Sim.Nations.Select(n => n.World.Coef).Append(c)) { x.ShipSailKmPerMonth = VSail * real / km; x.ShipSteamKmPerMonth = VSteam * real / km; x.ShipSailPortMonths = PSail; x.ShipSteamPortMonths = PSteam; }
        b.Manual.Add(uk); b.Manual.Add(fr); foreach (var r in b.Node) { r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; }
        foreach (var (r, w, cap, built) in new[] { (s, uk, capS, builtS), (t, fr, capT, builtT) }) { r.LastTradePotential = 100; r.PortCapacity = built; w.ShipCapacity = cap; w.ShipSteamShare = new Share(0); }
        return (b, s, t, real);
    }
    private static double SeaKm(SeaLandFreightTests.Bd b, Region s, Region t)
    {
        double km = InternationalMarket.RouteKm(b.Sim.Market, b.Node.IndexOf(s), b.Node.IndexOf(t), out bool land); Assert.False(land); Assert.True(km > 0 && double.IsFinite(km)); return km;   // 両端が港＝陸の脚 0＝道の km が海の km
    }
    private static void Trade(SeaLandFreightTests.Bd b, Region s, Region t, double weight) { b.Sell(s, t, 1.2, 1e7, viaLand: false); b.Buy(t, 2.0, weight / b.W); b.Step(); }

    /// <summary>H1・H2：重さ 100 の荷は、8,000 km なら両端の州に帆船の時間 145.3 ずつ、2,000 km なら 77.6 ずつ（比 1.873）。陸の欄は 0。</summary>
    [Theory]
    [InlineData(8000, 145.3)]
    [InlineData(2000, 77.6)]
    public void H1_H2_荷の時間は遠さと港の待ちの両端に半分ずつ(double km, double want)
    {
        var (b, s, t, real) = Lane(km, 1e9, 1e9); Trade(b, s, t, 100); var c = b.Sim.Coef;
        foreach (var r in new[] { s, t })
        {
            Near(100, r.LastTradePotential, "海の潜在量"); Near(100 * real / 2, r.LastSeaHaul, "海の運び（km の半分）"); Assert.Equal(0.0, r.LastLandPotential); Assert.Equal(0.0, r.LastLandHaul);
            Near(100 * (km / VSail + PSail) / 2, Transport.SailTime(r, c), "時間"); Near(want, Transport.SailTime(r, c), "設計の数", 1e-3);
        }
    }

    /// <summary>H3：両端の海の残りが 100 なら、8,000 km の荷は重さ 68.8、2,000 km の荷は 128.9 だけ通る。</summary>
    [Theory]
    [InlineData(8000, 68.8)]
    [InlineData(2000, 128.9)]
    public void H3_遠い荷ほど同じ船で少なく通る(double km, double want)
    {
        var (b, s, t, _) = Lane(km, 100, 100); Trade(b, s, t, 1e5);
        double got = b.M(t).LastImport * b.W; Near(100 / ((km / VSail + PSail) / 2), got, "通った重さ"); Near(want, got, "設計の数", 1e-3);
        Near(1e5, t.LastTradePotential, "買い手の潜在量（通らなかった荷も）", 1e-6); Near(1e5, s.LastTradePotential, "売り手の潜在量", 1e-6);
        Near(100 / (1e5 * (km / VSail + PSail) / 2), t.LastTradeThrottle, "律速率＝通った時間 100÷望んだ時間", 1e-6);
    }

    /// <summary>H24：売り手の港の設備は待ちの 6 割を消し、買い手の港は設備なし。1 件の荷は端ごとに違う時間を引き、通る重さは小さい側で決まる。</summary>
    [Fact]
    public void H24_両端の設備が違えば端ごとに違う時間を引く()
    {
        double useS = (5000 / VSail + PSail * 0.4) / 2, useT = (5000 / VSail + PSail) / 2;
        foreach (var (capS, capT) in new[] { (100.0, 1e6), (1e6, 100.0), (100.0, 120.0) })
        {
            var (b, s, t, _) = Lane(5000, capS, capT, builtS: 60); Trade(b, s, t, 1e5);
            Near(Math.Min(capS / useS, capT / useT), b.M(t).LastImport * b.W, $"通った重さ（残り {capS} と {capT}）");
        }
        Assert.True(120 / useT < 100 / useS, "前提：3 つ目の盤は、残りの多い買い手の側で決まる");
    }

    /// <summary>H20：船腹が目標と同じ国では、設備の在る港も無い港も律速率 1（設備は船の力に足されず、待ちの側だけで効く）。船腹が 0.8 倍なら、安い売り手の港（重さ 100・時間 T1）が先に全部通って 1、残り 0.8×(T1＋T2)−T1 が次の港（重さ 300・時間 T2）を通る。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.8)]
    public void H20_船腹が目標と同じならどの港も律速率1で足りなければ後の港だけが下がる(double fill)
    {
        var (b, s, t, _) = Lane(5000, 1, 1); var uk = b.Nation(s); var fr = b.Nation(t); var s2 = Ports(uk)[1]; var c = b.Sim.Coef; double km2 = SeaKm(b, s2, t);
        void Place() { b.Sell(s, t, 1.2, 100 / b.W, viaLand: false); b.Sell(s2, t, 1.21, 300 / b.W, viaLand: false); b.Buy(t, 2.0, 400 / b.W); }
        uk.ShipCapacity = fr.ShipCapacity = 1e9; s2.LastTradePotential = 1; Place(); b.Step(); Near(100, s.LastTradePotential, "前提"); Near(300, s2.LastTradePotential, "前提"); Assert.True(km2 > 0);
        s.PortCapacity = 70;   // s は待ちの 7 割が消える・s2 は設備なし
        uk.ShipCapacity = fill * (Transport.SailTime(s, c) + Transport.SailTime(s2, c)); double t0 = 100 * (5000 / VSail + PSail * 0.3) / 2; Near(t0, Transport.SailTime(s, c), "設備の在る港の時間");
        foreach (var r in b.Node) { var m = b.M(r); m.LastExport = m.LastImport = 0; } foreach (var p in t.Pops) p.Debt = default;
        double t2 = 300 * (km2 / c.ShipSailKmPerMonth + PSail) / 2, late = (fill * (t0 + t2) - t0) / t2;
        Place(); b.Step(); Assert.Equal(1.0, s.LastTradeThrottle); Near(late, s2.LastTradeThrottle, "設備の無い港"); Near(100 + 300 * late, b.M(t).LastImport * b.W, "通った重さ"); Assert.True(fill == 1 || late < 0.8, "前提：足りない分は後の港が全部かぶる");
    }

    /// <summary>H25：船の無い国の通らなかった荷も、同じ km で海の運びに立つ（両端）。立たなければ、遠い国の船の目標が港の分だけになる。</summary>
    [Fact]
    public void H25_通らなかった荷も海の運びに立つ()
    {
        var (b, s, t, real) = Lane(6000, 0, 0); Trade(b, s, t, 100); Assert.Equal(0.0, b.M(t).LastImport);
        foreach (var r in new[] { s, t }) { Near(100, r.LastTradePotential, "潜在量"); Near(100 * real / 2, r.LastSeaHaul, "海の運び"); }
        Near(100 * (6000 / VSail + PSail) / 2, Transport.Target(b.Nation(s), b.Sim.Coef), "目標");
    }

    /// <summary>H25b：順番待ちの行（前の月の輸入も不足も無い行）は 4 四半期に 1 回だけ探し、その荷は実の量（1 倍）で立つ（線 fx/freightcost・旧は 4 倍）。両端の海の運び÷潜在量は km の半分のまま（船が無くて通らなかった荷も、通った荷も）。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(1e9)]
    public void H25b_順番待ちの行の荷は運びも潜在量も実の量で立つ(double ships)
    {
        int turns = 0;
        for (int q = 1; q <= 4; q++)
        {
            var (b, s, t, real) = Lane(6000, ships, ships); b.Sim.Coef.ClearingIdleSearchQuarters = 4; ClearingScopeTests.SetCalendar(b.Sim, 1800, q);
            b.Sell(s, t, 1.2, 1e7, viaLand: false); b.Buy(t, 2.0, 100 / b.W); b.M(t).PrevImport = 0; b.M(t).LastShortage = 0; t.LastTradeThrottle = 1.0; b.Step();
            Assert.False(s.LastPortFrozen || t.LastPortFrozen, "前提：港が凍らない");
            if (!(t.LastTradePotential > 0)) continue;   // 番でない四半期
            turns++; Near(ships > 0 ? 100 : 0, b.M(t).LastImport * b.W, "通った重さ");
            foreach (var r in new[] { s, t }) { Near(100, r.LastTradePotential, "潜在量は 1 倍"); Near(real / 2, r.LastSeaHaul / r.LastTradePotential, "海の運び÷潜在量＝km の半分"); }
        }
        Assert.Equal(1, turns);
    }

    /// <summary>H27：海の残りを割って掛けると、丸めの塵が残る船腹が在る（重さでは開いて見え、この荷の時間では 1e-12 単位も運べない大きさ）。その船腹でも、残りを使い切った後の荷は通らなかった荷として立つ：どちらの側も、自分の国の海が尽きた時だけ（線 fx/freightcost・買い手の側は (2378) の決まり 1d・盤 B4 と同じ）＝相手の国の海だけが尽きた側は通った分だけ。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void H27_海の残りに丸めの塵が出る船腹でも通らなかった荷が立つ(bool buyerEnd)
    {
        const double km = 20000, weight = 1e5; int hit = 0;
        var (b0, s0, t0, _) = Lane(km, 1, 1); double w = b0.W, use = Transport.SailTimeOf(w, SeaKm(b0, s0, t0), 1.0, b0.Sim.Coef); Near(w * (km / VSail + PSail) / 2, use, "前提：1 単位の時間");
        for (int i = 0; i < 100_000 && hit < 3; i++)
        {
            double cap = w * (4000 + 0.37 * i), q = cap / use, dust = cap - q * use;
            if (!(dust > 1e-12 * Math.Max(1e-9, w) && dust / use <= 1e-12)) continue;   // 塵の出る船腹だけ
            hit++; var (b, s, t, _) = Lane(km, buyerEnd ? 1e12 : cap, buyerEnd ? cap : 1e12); Trade(b, s, t, weight);
            Near(q, b.M(t).LastImport, "通った量"); Assert.True(q * w < 0.5 * weight, "前提：船が足りない");
            Near(buyerEnd ? q * w : weight, s.LastTradePotential, $"売り手の潜在量（船腹 {cap:R}・{(buyerEnd ? "通った荷だけ" : "通らなかった荷も")}）", 1e-6);
            Near(buyerEnd ? weight : q * w, t.LastTradePotential, $"買い手の潜在量（船腹 {cap:R}・{(buyerEnd ? "通らなかった荷も" : "通った荷だけ")}）", buyerEnd ? 1e-6 : 1e-9);
        }
        Assert.Equal(3, hit);
    }

    /// <summary>H19：帆船 100 だけの国と、同じ仕事ができる汽船だけの国（荷 5,000 km なら船腹 35.2）は、同じ額の運賃を受け取る。船腹の比で配れば約 3 分の 1 になる。</summary>
    [Fact]
    public void H19_同じ仕事の帆船と汽船は同じ運賃を受け取る()
    {
        var (b, s, t, _) = Lane(5000, 1e6, 1e6); var uk = b.Nation(s); var fr = b.Nation(t); b.Sim.Coef.FreightRatePer10Mm = 0.10;
        foreach (var r in new[] { s, t }) r.LastSeaHaul = 100 * SeaKm(b, s, t) / 2;
        double m = (5000 / VSail + PSail) / (5000 / VSteam + PSteam); uk.ShipCapacity = 100; fr.ShipCapacity = 100 / m; fr.ShipSteamShare = new Share(1.0); Near(35.2, fr.ShipCapacity, "設計の数", 1e-3);
        var u = uk.Regions.First(r => r != s && r.MerchantPop is { Size: > 0 }).MerchantPop!; var v = fr.Regions.First(r => r != t && r.MerchantPop is { Size: > 0 }).MerchantPop!; u.SetSavings(0); v.SetSavings(0);
        Trade(b, s, t, 50);
        double Pool(World w, Pop p) => p.Savings.Value / p.Size * w.Regions.Where(r => r.MerchantPop is not null).Sum(r => r.MerchantPop!.Size) * w.FxRate;   // 国の受け取り（金建て）
        Assert.True(Pool(uk, u) > 0, "前提：運賃が立っていない"); Near(1.0, Pool(fr, v) / Pool(uk, u), "汽船の国÷帆船の国");
    }
}
