using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/shipshare：国の船を、国の中の全ての港で一緒に使う（設計 root1229_shipshare.md 版 2・事前登録 measurements/fx_shipshare_20261229_prereg.txt の S1〜S19。S8＝SeaLandFreightTests の H1）。
/// 盤：イギリスとフランス（イギリスの港とフランスの港は陸でつながらない）・関税も口銭も運賃も 0・着値＝売り値。荷の時間は km に依らず、重さ 1 が片端で (5,000÷4,430＋1.1)÷2＝1.11433 か月（5,000 km・設備 0 の値）。
/// 線 fx/shipbuy3 から後：国をまたぐ荷は、両端のどちらの国の船でも運べる（両方に在れば半分ずつ・片方だけならその国が両端の分 2×1.11433 を引く）。船の足りない盤は、相手の国の船を 0 に置いて、足りない国が両端の分を引く形にした。
/// 量は重さで数える（個数×財の重さ）。期待は手の数か、その場の手の式。Transport の関数の値を期待に使わない。</summary>
[Collection("Instruments")]
public class ShipShareTests
{
    private const double Use = (5000 / 4430.0 + 1.1) / 2;   // 重さ 1 が片端で取る時間
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

    private sealed class Bd
    {
        public SeaLandFreightTests.Bd B = null!; public World Uk = null!, Fr = null!; public Region[] U = [], F = [];
        public Coefficients C => B.Sim.Coef;
        public double[] Px = [];
        public void Sell(int g, Region r, double price, double weight) { var m = r.Markets[g]; m.Price = price * Px[g] / B.Fx(r); m.Stock = weight / Catalog.TransportWeight(g); m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 1e15; }
        public void Buy(int g, Region r, double weight, double price = 2.0, bool awake = true) { var m = r.Markets[g]; m.Price = price * Px[g] / B.Fx(r); m.Stock = 0; m.TargetStock = weight / Catalog.TransportWeight(g); m.LastDemand = 1e-13; m.LastProduced = 0; m.PrevImport = awake ? 1 : 0; }
        public double Out(int g, Region r) => r.Markets[g].LastExport * Catalog.TransportWeight(g);
        public double In(int g, Region r) => r.Markets[g].LastImport * Catalog.TransportWeight(g);
        /// <summary>市場と借りを空に戻す（潜在量・律速率・船は残す）。</summary>
        public void Reset()
        {
            foreach (var r in B.Node)
            {
                foreach (var m in r.Markets) { m.Stock = m.TargetStock = m.LastDemand = m.LastProduced = m.LastExport = m.LastImport = m.PrevImport = m.LastShortage = 0; m.ClearFailLp = 0; }
                foreach (var p in r.Pops) p.Debt = default;
            }
        }
        public void Step(bool first = true, int k = 2) => B.Sim.Market.Step(B.Sim.Nations, C, firstClearingOfQuarter: first, clearingOfQuarter: k);
    }

    private static Region[] Ports(World w, bool colonies = false) => w.Regions.Where(r => r.IsPort && (colonies || r.Tier != RegionTier.Colonial) && Climate.CityCoord(r.Name) != default && (colonies || r.MerchantPop is not null)).ToArray();

    private static Bd Make(double ukShips, double frShips, bool realKm = false, double scale = 0)
    {
        var b = SeaLandFreightTests.Make(); var d = new Bd { B = b, Uk = b.Sim.Nations[0].World, Fr = b.Sim.Nations[1].World, Px = b.Sim.Market.Price.ToArray() };
        d.U = Ports(d.Uk); d.F = Ports(d.Fr); Assert.True(d.U.Length >= 3 && d.F.Length >= 2, "盤の前提：港の数");
        foreach (var c in b.Sim.Nations.Select(n => n.World.Coef).Append(b.Sim.Coef))
        {
            c.TransportWeightMarginScale = scale; c.CornLawImportPenalty = 0;
            c.ShipSailKmPerMonth = realKm ? 4430 : double.PositiveInfinity; c.ShipSteamKmPerMonth = realKm ? 11500 : double.PositiveInfinity; c.ShipSailPortMonths = realKm ? 1.1 : 2 * Use; c.ShipSteamPortMonths = 0.35;
        }
        foreach (var w in new[] { d.Uk, d.Fr }) { b.Manual.Add(w); w.ShipSteamShare = new Share(0); foreach (var r in w.Regions) { r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; r.LastTradeThrottle = 1; } }
        d.Uk.ShipCapacity = ukShips; d.Fr.ShipCapacity = frShips; d.Reset(); return d;
    }

    /// <summary>重さ 1 の普通の財を、清算の順（値段÷重さの大きい順）で。</summary>
    private static int[] Goods(Bd d) => d.Uk.Region.Goods.Where(x => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain && Catalog.TransportWeight(x.Id) == 1.0
        && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0).OrderByDescending(x => Catalog.RefPrices[x.Id]).ThenBy(x => x.Id).Select(x => x.Id).ToArray();

    /// <summary>同じ国の、陸でつながらない港の組（国内の海の荷）。</summary>
    private static (Region A, Region B) Overseas(Bd d)
    {
        foreach (var w in new[] { d.Uk, d.Fr })
        {
            var ps = Ports(w, colonies: true).Where(r => !r.LastPortFrozen && r.Pops.Any(p => p.Size > 1)).ToArray();
            foreach (var a in ps) foreach (var b in ps)
                {
                    var ca = Climate.CityCoord(a.Name); var cb = Climate.CityCoord(b.Name);
                    if (!ReferenceEquals(a, b) && b.MerchantPop is { Size: > 1 } && double.IsInfinity(PathGraph.LandDistanceKm(ca.Lat, ca.Lon, cb.Lat, cb.Lon))) return (a, b);
                }
        }
        throw new Xunit.Sdk.XunitException("盤の前提：陸でつながらない国内の港の組が無い");
    }

    [Fact]
    public void S1_前の荷が0の港も国の船を使える()
    {
        var d = Make(230, 0); int g = Goods(d)[0]; var (a, b) = (d.U[0], d.U[1]); a.LastTradePotential = 100;   // 前の四半期の荷は港 A だけ
        d.Sell(g, b, 1.2, 1e6); d.Buy(g, d.F[0], 100); d.Step();
        Near(100, d.Out(g, b), "港 B から通った重さ（国の船 230÷2.22867＝103 の内）"); Assert.Equal(1.0, b.LastTradeThrottle); Assert.Equal(1.0, a.LastTradeThrottle);
    }

    [Fact]
    public void S2_国内の荷は両端の時間の和を1度で引く()
    {
        var d = Make(100, 100); int g = Goods(d)[0]; var (a, b) = Overseas(d);
        d.Sell(g, a, 1.2, 1e6); d.Buy(g, b, 1000); d.Step();
        Near(44.870, d.In(g, b), "通った重さ（設計の数）", 1e-5); Near(100 / (2 * Use), d.In(g, b), "通った重さ");
        foreach (var r in new[] { a, b }) { Near(1000, r.LastTradePotential, "望んだ重さ（通らなかった荷も両端に）"); Near(44.870 / 1000, r.LastTradeThrottle, "律速率", 1e-5); }
        var e = Make(a.LastTradePotential > 0 && d.Uk.Regions.Contains(a) ? 100 : 1e9, d.Uk.Regions.Contains(a) ? 1e9 : 100); (a, b) = Overseas(e); e.Sell(g, a, 1.2, 1e6); e.Buy(g, b, 1000); e.Step(); Near(44.870, e.In(g, b), "国内の荷は、ほかの国の余った船では運ばない", 1e-5);
    }

    /// <summary>S3：イギリス 100・フランス 50 の船で、国をまたぐ荷。両方に残る間は端ごとに半分ずつ、フランスが尽きた後はイギリスが両端の分を運ぶ：通るのは 150÷2.22867＝67.305。どちらの国の残りも 0。引いた和＝通った重さ×両端の時間。</summary>
    [Fact]
    public void S3_国をまたぐ荷は両端のどちらの国の船でも運べる() => With(() =>
    {
        foreach (var (uk, fr) in new[] { (100.0, 50.0), (50, 100), (150, 0), (0, 150) })
        {
            var d = Make(uk, fr); int g = Goods(d)[0]; var (a, b) = (d.U[0], d.F[0]); Awake(d);
            d.Sell(g, a, 1.2, 1e6); d.Buy(g, b, 1000); d.Step(); Near(67.305, d.In(g, b), $"通った重さ（{uk}・{fr}）", 1e-5); Near(150 / (2 * Use), d.In(g, b), "通った重さ");
            foreach (var r in new[] { a, b }) { Near(1000, r.LastTradePotential, "望んだ重さ"); Near(0.067305, r.LastTradeThrottle, "律速率", 1e-5); }
            double[] ku = Instruments.CapskipPeek(d.Uk)!, kf = Instruments.CapskipPeek(d.Fr)!; Near(uk, ku[Instruments.CkUsedAll], "イギリスの使った時間"); Near(fr, kf[Instruments.CkUsedAll], "フランスの使った時間");
            foreach (var k in new[] { ku, kf }) Assert.True(k[Instruments.CkLeftErr] <= 1e-9 && k[Instruments.CkCapOver] <= 1e-9 && k[Instruments.CkSeaHaulErr] <= 1e-9 && k[Instruments.CkOneFleet] == 0 && k[Instruments.CkNoRoom] == 0, "計器の突き合わせ");
        }
        // 前の財 50 が残した船を、後の財がイギリスの中で使う：150÷2.22867−50＝17.305。船が両方に余れば、端ごとの時間（イギリスの港は設備 100＝待ちなし）
        var gs = Goods(Make(1, 1)); var e = Make(100, 50); var (x, y) = Overseas(e); Assert.Contains(x, e.Uk.Regions);
        e.Sell(gs[0], e.U[0], 1.2, 1e6); e.Buy(gs[0], e.F[0], 50); e.Sell(gs[^1], x, 1.2, 1e6); e.Buy(gs[^1], y, 1000); e.Step(); Near(50, e.In(gs[0], e.F[0]), "前の財"); Near(17.305, e.In(gs[^1], y), "後の財の国内の荷", 1e-4);
        var h = Make(1e9, 1e9); Awake(h); h.U[0].LastTradePotential = 100; h.U[0].PortCapacity = 100; h.Sell(gs[0], h.U[0], 1.2, 1e6); h.Buy(gs[0], h.F[0], 100); h.Step();
        Near(100, h.In(gs[0], h.F[0]), "船が余る"); Near(0, Instruments.CapskipPeek(h.Uk)![Instruments.CkUsedAll], "待ちの無い端"); Near(100 * Use, Instruments.CapskipPeek(h.Fr)![Instruments.CkUsedAll], "待つ端");
    });

    /// <summary>S17：相手の国に船が無くても、自分の国の船が在れば荷は全部通り、両側の律速率はちょうど 1。船の無い国の船の目標は、自分の端の分（100×1.11433）で立つ。</summary>
    [Theory]
    [InlineData(1e9, 0)]
    [InlineData(0, 1e9)]
    public void S17_片方の国の船だけでも荷は全部通る(double uk, double fr)
    {
        var d = Make(uk, fr); int g = Goods(d)[0]; var (a, b) = (d.U[0], d.F[0]); d.Sell(g, a, 1.2, 1e6); d.Buy(g, b, 100); d.Step();
        Near(100, d.In(g, b), "通った重さ"); foreach (var r in new[] { a, b }) { Near(100, r.LastTradePotential, "望んだ重さ"); Assert.Equal(1.0, r.LastTradeThrottle); }
        Near(111.433, Transport.Target(uk > 0 ? d.Fr : d.Uk, d.C), "船の無い国の船の目標", 1e-5);
    }

    /// <summary>S18：前の財 60・後の財 60 で、両国の船の和が 100 ぶん。前の財は全部、後の財は 40 だけ通り、律速率が下がるのは後の財の両州だけ。</summary>
    [Fact]
    public void S18_足りない船は前の財から使い後の財の両端だけが切られる()
    {
        var d = Make(130 * Use, 70 * Use); var gs = Goods(d); d.Sell(gs[0], d.U[0], 1.2, 1e6); d.Buy(gs[0], d.F[0], 60); d.Sell(gs[^1], d.U[1], 1.2, 1e6); d.Buy(gs[^1], d.F[1], 60); d.Step();
        Near(60, d.In(gs[0], d.F[0]), "前の財"); Near(40, d.In(gs[^1], d.F[1]), "後の財"); Assert.Equal((1.0, 1.0), (d.U[0].LastTradeThrottle, d.F[0].LastTradeThrottle));
        foreach (var r in new[] { d.U[1], d.F[1] }) { Near(60, r.LastTradePotential, "望んだ重さ"); Near(40 / 60.0, r.LastTradeThrottle, "律速率"); }
    }

    /// <summary>S27：買い手の国の船が成約の途中で尽きたら、買い手の国の中の売り手（どちらの端も尽きた国）は海の候補から外れて通らなかった荷に立つ。売り手の国の船が残る安い売り手は、残りを全部運ぶ。
    /// フランスの港が 100 欲しい：安いイギリスの品は 60、高いフランスの別の港は十分。フランスの船 50 は 44.870 で尽き、イギリスの船が残りの 15.130 を運ぶ。後の 40 はフランスの中の荷＝船が無い。</summary>
    [Fact]
    public void S27_買い手の国の船が尽きたら国内の売り手だけが外れる()
    {
        var d = Make(1e9, 50, scale: 40); int g = Goods(d)[0]; d.B.G = g; d.B.W = 1; d.B.Unit = d.Px[g]; bool Apart(Region p, Region q) { var cp = Climate.CityCoord(p.Name); var cq = Climate.CityCoord(q.Name); return double.IsInfinity(PathGraph.LandDistanceKm(cp.Lat, cp.Lon, cq.Lat, cq.Lon)); }
        var ps = Ports(d.Fr, colonies: true).Where(r => !r.LastPortFrozen && r.Pops.Any(p => p.Size > 1)).ToArray(); var t = ps.First(r => r.MerchantPop is { Size: > 1 } && ps.Any(q => Apart(q, r))); var f = ps.First(r => Apart(r, t)); var a = d.U[0];
        d.B.Sell(a, t, 1.2, 60, viaLand: false); d.B.Sell(f, t, 1.21, 1e6, viaLand: false); d.Buy(g, t, 100); d.Step();
        Near(60, d.Out(g, a), "イギリスの品"); Assert.Equal(0.0, d.Out(g, f)); Near(60, a.LastTradePotential, "イギリスの荷"); Near(40, f.LastTradePotential, "フランスの別の港の、通らなかった荷"); Near(100, t.LastTradePotential, "買い手の望んだ重さ");
        Assert.Equal((1.0, 0.0), (a.LastTradeThrottle, f.LastTradeThrottle)); Near(0.6, t.LastTradeThrottle, "買い手の律速率");
    }

    /// <summary>S28：海の荷の運賃は、運んだ船の国の船主が受け取る。前の財（高い）はイギリスの中の荷 100＝イギリスの船をちょうど使い切る。後の財（安い）はイギリスからフランスへの 100＝全部フランスの船。どちらの国も、自分の船が運んだ荷の運賃（この盤では、買い手として払った額と同じ）だけを受け取る。
    /// 両方の国が運ぶ盤（S3 の 100・50）では 2 対 1。船が在っても動かなければ 0。口銭 0.5 は、売り手が 1 人の盤で払い（買い手の値段÷着値の倍×(1＋運賃)）が買い手の値段を超えないための置き。</summary>
    [Fact]
    public void S28_海の運賃は運んだ国の船主が受け取る() => With(() =>
    {
        var d = Make(200 * Use, 1e9); foreach (var c in Coefs(d)) { c.FreightRatePer10Mm = 0.1; c.TransportMargin = 0.5; } var gs = Goods(d); var (x, y) = Overseas(d); Assert.Contains(x, d.Uk.Regions); Awake(d);
        d.Sell(gs[0], x, 1.2, 1e6); d.Buy(gs[0], y, 100); d.Sell(gs[^1], d.U[0], 1.2, 1e6); d.Buy(gs[^1], d.F[0], 100); d.Step(); Near(100, d.In(gs[0], y), "前の財"); Near(100, d.In(gs[^1], d.F[0]), "後の財");
        var (pu, ru, su) = Instruments.FreightPeek(d.B.Sim.Market, d.Uk); var (pf, rf, sf) = Instruments.FreightPeek(d.B.Sim.Market, d.Fr); Assert.True(pu > 2 * pf && pf > 0, $"前提：前の財の運賃が高い（{pu}・{pf}）"); Near(pu, ru, "イギリス"); Near(pf, rf, "フランス"); Assert.Equal((ru, rf), (su, sf));
        var e = Make(100, 50); foreach (var c in Coefs(e)) { c.FreightRatePer10Mm = 0.1; c.TransportMargin = 0.5; } Awake(e); e.Sell(gs[0], e.U[0], 1.2, 1e6); e.Buy(gs[0], e.F[0], 1000); e.Step(); double paid = Instruments.FreightPeek(e.B.Sim.Market, e.Fr).Paid;
        Near(paid * 2 / 3, Instruments.FreightPeek(e.B.Sim.Market, e.Uk).Received, "イギリス 2/3"); Near(paid / 3, Instruments.FreightPeek(e.B.Sim.Market, e.Fr).Received, "フランス 1/3");
        var h = Make(1e9, 1e9); foreach (var c in Coefs(h)) { c.FreightRatePer10Mm = 0.1; c.TransportMargin = 0.5; } Awake(h); (x, y) = Overseas(h); h.Sell(gs[0], x, 1.2, 1e6); h.Buy(gs[0], y, 100); h.Step(); var own = Instruments.FreightPeek(h.B.Sim.Market, h.Uk);
        Assert.True(own.Paid > 0); Near(own.Paid, own.Received, "国内の荷はその国の船主へ"); Assert.Equal(0.0, Instruments.FreightPeek(h.B.Sim.Market, h.Fr).Received);
    }, "*");

    /// <summary>S29：運んだ国に受け手（商人も、ほかの人も）が 1 人も居なければ、その運賃は世界の袋へ入り、受け手の居る国が受け取る＝払った和と受け取った和が合う。</summary>
    [Fact]
    public void S29_受け手の居ない国の船が運んだ運賃は消えない() => With(() =>
    {
        var d = Make(1e9, 0); foreach (var c in Coefs(d)) { c.FreightRatePer10Mm = 0.1; c.TransportMargin = 0.5; } int g = Goods(d)[0]; Awake(d); d.Sell(g, d.U[0], 1.2, 1e6); d.Buy(g, d.F[0], 100); foreach (var r in d.Uk.Regions) foreach (var p in r.Pops) p.Size = 0; d.Step();
        var fr = Instruments.FreightPeek(d.B.Sim.Market, d.Fr); Near(100, d.In(g, d.F[0]), "通った重さ"); Assert.True(fr.Paid > 0); Near(fr.Paid, fr.Received, "受け手の居る国"); Assert.Equal(0.0, fr.Sea); Assert.Equal(0.0, Instruments.FreightPeek(d.B.Sim.Market, d.Uk).Received);
    }, "*");

    private static IEnumerable<Coefficients> Coefs(Bd d) => d.B.Sim.Nations.Select(n => n.World.Coef).Append(d.C);

    /// <summary>S19：港の待ちが減って空いた船の時間は、国のどの港の荷にも使える。S5 の盤（前の財の港 A は全部通り、後の財の港 B が半分切られる）で、A の待ちを無くすと（設備 100）、空いた船の時間で B の荷が全部通る。</summary>
    [Fact]
    public void S19_国の船が尽きた時はどの港の待ちを減らしても荷が通る()
    {
        double Run(double ships, double built)
        {
            var d = Make(ships, 0); var gs = Goods(d); var (a, b, t) = (d.U[0], d.U[1], d.F[0]); a.LastTradePotential = 100; a.PortCapacity = built;
            d.Sell(gs[0], a, 1.2, 1e6); d.Buy(gs[0], t, 100); d.Sell(gs[^1], b, 1.2, 1e6); d.Buy(gs[^1], t, 100); d.Step(); Assert.Equal(built, a.PortCapacity);
            if (ships > 0) Assert.Equal(1.0, a.LastTradeThrottle);
            return d.In(gs[^1], t);
        }
        Near(50, Run(300 * Use, 0), "A の設備 0"); Near(100, Run(300 * Use, 100), "A の設備 100＝A の荷は A では待たない"); Near(50, Run(250 * Use, 50), "A の設備 50・船 250＝A の荷が 150 を使う"); Near(100, Run(401 * Use, 0), "船が余る"); Assert.Equal(0.0, Run(0, 0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S4_売り手の国の船が尽きたら同じ国の売り手を全部替え_通らなかった荷に立てる(bool sameTime)
    {
        // 着値は A 1.2・B 1.21・C 1.22（A が一番安い）。sameTime＝A の品が、国の残りとちょうど同時に尽きる。着値に距離の分を入れる（40 倍の率）＝売り値だけでは並びが決まらず、B と C が成約の前に候補へ入る。
        // 距離の分が 0 の盤では、売り値の順に 1 人ずつしか候補に入らず、尽きた後に入る売り手は残りの判定で外れる＝替え忘れの壊しが見えなかった
        var d = Make(200, 0, scale: 40); int g = Goods(d)[0]; var (a, b, c, t) = (d.U[0], d.U[1], d.U[2], d.F[0]); double all = 100 / Use; d.B.G = g; d.B.W = 1; d.B.Unit = d.Px[g];
        d.B.Sell(a, t, 1.2, sameTime ? all : 50, viaLand: false); d.B.Sell(b, t, 1.21, 100, viaLand: false); d.B.Sell(c, t, 1.22, 100, viaLand: false); d.Buy(g, t, 200); d.Step();
        if (sameTime) { double w = Catalog.TransportWeight(g); Assert.Equal(1.0, w); double one = Transport.SailTimeOf(1, 0, 1, d.C); Assert.Equal(200 / (one + one), a.Markets[g].LastExport); Assert.Equal(0.0, a.Markets[g].Stock); }   // 前提：品も残りもちょうど 0
        double qa = sameTime ? all : 50, qb = all - qa;
        Near(qa, d.Out(g, a), "A"); Near(qb, d.Out(g, b), "B"); Assert.Equal(0.0, d.Out(g, c)); Near(89.740, d.In(g, t), "通った重さ", 1e-5);
        Near(qa, a.LastTradePotential, "A の望んだ重さ"); Near(100, b.LastTradePotential, "B の望んだ重さ（通った分＋通らなかった分）"); Near(sameTime ? 10.260 : 50, c.LastTradePotential, "C の望んだ重さ（行の欲しい 200 まで）", 1e-4);
        Near(200, t.LastTradePotential, "買い手の望んだ重さ（通った分＋通らなかった分）");
        Assert.Equal(1.0, a.LastTradeThrottle); Near(qb / 100, b.LastTradeThrottle, "B の律速率"); Assert.Equal(0.0, c.LastTradeThrottle); Near(0.4487, t.LastTradeThrottle, "買い手の律速率", 1e-4);
    }

    [Fact]
    public void S5_S6_後の財から切られ_切られた州だけ律速率が下がる()
    {
        var d = Make(300 * Use, 0); var gs = Goods(d); var (a, b, t) = (d.U[0], d.U[1], d.F[0]);
        d.Sell(gs[0], a, 1.2, 1e6); d.Buy(gs[0], t, 100); d.Sell(gs[^1], b, 1.2, 1e6); d.Buy(gs[^1], t, 100); d.Step();
        Near(100, d.In(gs[0], t), "前の財"); Near(50, d.In(gs[^1], t), "後の財"); Assert.Equal(1.0, a.LastTradeThrottle); Near(0.5, b.LastTradeThrottle, "B の律速率");
    }

    [Fact]
    public void S7_石炭はトウモロコシの後に切られる()
    {
        var d = Make(300 * Use, 0); var (a, b, t) = (d.U[0], d.U[1], d.F[0]); Assert.Equal((1.0, 2.5), (Catalog.TransportWeight(Catalog.MaizeId), Catalog.TransportWeight(Catalog.CoalId)));
        d.Sell(Catalog.MaizeId, a, 1.2, 1e6); d.Buy(Catalog.MaizeId, t, 100); d.Sell(Catalog.CoalId, b, 1.2, 1e6); d.Buy(Catalog.CoalId, t, 100); d.Step();
        Near(100, t.Markets[Catalog.MaizeId].LastImport, "トウモロコシ"); Near(20, t.Markets[Catalog.CoalId].LastImport, "石炭 40 の内（重さ 50）");
    }

    [Fact]
    public void S9_船の無い国の荷は全部通らず律速率はちょうど0()
    {
        var d = Make(0, 0); int g = Goods(d)[0]; var (a, t) = (d.U[0], d.F[0]); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 100); d.Step();
        Assert.Equal(0.0, d.In(g, t)); foreach (var r in new[] { a, t }) { Assert.Equal(0.0, r.LastTradeThrottle); Near(100, r.LastTradePotential, "望んだ重さ"); Assert.True(r.LastSeaHaul > 0); }
    }

    /// <summary>S9b：荷が多く、海の km も港の待ちもばらばらの盤（帆船 4,430 km/月・港 1.1 か月・道の表の km）。全部切られた州の律速率はちょうど 0（荷ごとに時間へ直して足すと、丸めで 0 を外れ、負にもなる）。</summary>
    [Fact]
    public void S9b_荷が多く距離がばらばらでも全部切られた州の律速率はちょうど0()
    {
        var d = Make(0, 0, realKm: true); var gs = Goods(d).Take(20).ToArray(); Assert.Equal(20, gs.Length); int k = 0;
        foreach (var r in d.B.Node) { r.LastTradePotential = 100; r.PortCapacity = 7.3 * (k++ % 11); }
        foreach (var g in gs) { foreach (var u in d.U) d.Sell(g, u, 1.1 + 0.013 * (k++ % 7), 10 + 3.7 * (k % 13)); foreach (var f in d.F) d.Buy(g, f, 40 + 7.7 * (k++ % 9)); }
        d.Step(); int n = 0;
        foreach (var r in d.U.Concat(d.F)) if (r.LastTradePotential != 100) { n++; Assert.Equal(0.0, r.LastTradeThrottle); Assert.True(r.LastSeaHaul > 0); }
        Assert.True(n >= 6, $"前提：荷の立った州が少ない（{n}）");
    }

    [Fact]
    public void S10_番の行の荷は1倍で立ち船が足りれば律速率はちょうど1()
    {
        int turns = 0;
        for (int q = 1; q <= 4; q++)
        {
            var d = Make(150, 1e9); d.C.ClearingIdleSearchQuarters = 4; ClearingScopeTests.SetCalendar(d.B.Sim, 1800, q); int g = Goods(d)[0]; var (a, t) = (d.U[0], d.F[0]);
            d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 100, awake: false); d.Step(); Assert.False(a.LastPortFrozen || t.LastPortFrozen);
            if (d.In(g, t) == 0) continue;
            turns++; Near(100, d.In(g, t), "通った重さ"); Near(100, a.LastTradePotential, "1 倍で数えた重さ"); Assert.Equal(1.0, a.LastTradeThrottle);
        }
        Assert.Equal(1, turns);
    }

    /// <summary>S11：買い手の港 A（前の財・全部通る）と B（後の財・半分だけ通る）。次の四半期、初めての財の行は、B は毎回・A は 4 四半期に 1 回の番だけ探す。</summary>
    [Fact]
    public void S11_切られた州の眠りの行だけが次の四半期に起きる()
    {
        int na = 0, nb = 0;
        for (int q = 1; q <= 4; q++)
        {
            var d = Make(0, 300 * Use); d.C.ClearingIdleSearchQuarters = 4; var gs = Goods(d); var (s, a, b) = (d.U[0], d.F[0], d.F[1]); ClearingScopeTests.SetCalendar(d.B.Sim, 1800, q);
            d.Sell(gs[0], s, 1.2, 1e6); d.Buy(gs[0], a, 100); d.Sell(gs[^1], s, 1.2, 1e6); d.Buy(gs[^1], b, 100); d.Step();
            Assert.Equal(1.0, a.LastTradeThrottle); Near(0.5, b.LastTradeThrottle, "B の律速率");
            d.Reset(); d.Fr.ShipCapacity = 1e9; ClearingScopeTests.SetCalendar(d.B.Sim, q == 4 ? 1801 : 1800, q % 4 + 1); int g = gs[1];
            d.Sell(g, s, 1.2, 1e6); d.Buy(g, a, 10, awake: false); d.Buy(g, b, 10, awake: false); d.Step(); if (d.In(g, a) > 0) na++; if (d.In(g, b) > 0) nb++;
        }
        Assert.Equal((1, 4), (na, nb));
    }

    [Fact]
    public void S12_四半期の2か月目も国の残りは満ちている()
    {
        var d = Make(200, 0); int g = Goods(d)[0]; var (a, t) = (d.U[0], d.F[0]); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 1000); d.Step(); double q1 = d.In(g, t); Near(89.740, q1, "1 か月目", 1e-5);
        double wait = a.LastTradePotential; d.Reset(); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 1000); d.Step(first: false); Near(q1, d.In(g, t), "2 か月目"); Assert.Equal(wait, a.LastTradePotential);
    }

    /// <summary>S13：国内の荷で、割って掛けた丸めの塵が残る船腹（両端の時間の和は重さの 2.2 倍＝重さで見ると海は開き、この荷は 1e-12 単位も運べない大きさ）でも、残りを使い切った後の荷が両端に立つ。</summary>
    [Fact]
    public void S13_国内の荷で丸めの塵が出ても通らなかった荷が両端に立つ()
    {
        var d0 = Make(1, 1); int g = Goods(d0)[0]; var one = Transport.SailTimeOf(1, 0, 1, d0.C); double use = one + one; Near(2 * Use, use, "前提：両端の和"); int hit = 0;
        for (int i = 0; i < 200_000 && hit < 3; i++)
        {
            double cap = 4000 + 0.37 * i, q = cap / use, dust = cap - q * use; if (!(dust > 1e-12 && dust / use <= 1e-12)) continue;
            hit++; var d = Make(cap, cap); var (a, b) = Overseas(d); d.Sell(g, a, 1.2, 1e9); d.Buy(g, b, 1e6); d.Step();
            Near(q, d.In(g, b), "通った量"); foreach (var r in new[] { a, b }) { Near(1e6, r.LastTradePotential, $"望んだ重さ（船腹 {cap:R}）"); Near(q / 1e6, r.LastTradeThrottle, "律速率"); }
        }
        Assert.Equal(3, hit);
    }

    [Fact]
    public void S14_州の並びを逆にしても成約も律速率も全ビット同じ()
    {
        Dictionary<string, (long, long, long, long)> Run(bool reverse)
        {
            var d = Make(300, 260, realKm: true); if (reverse) { d.Uk.Regions.Reverse(); d.Fr.Regions.Reverse(); } int k = 0; var gs = Goods(d).Take(8).ToArray();
            foreach (var r in d.B.Node) { r.LastTradePotential = 100; r.PortCapacity = 7.3 * (k++ % 11); }
            foreach (var g in gs) { foreach (var u in d.U) d.Sell(g, u, 1.1 + 0.013 * (k++ % 7), 10 + 3.7 * (k % 13)); foreach (var f in d.F) d.Buy(g, f, 40 + 7.7 * (k++ % 9), 2.0 + 0.01 * (k % 5)); }
            d.Step(); long X(double v) => BitConverter.DoubleToInt64Bits(v);
            return d.U.Concat(d.F).ToDictionary(r => r.Name, r => (X(gs.Sum(g => r.Markets[g].LastImport)), X(gs.Sum(g => r.Markets[g].LastExport)), X(r.LastTradePotential), X(r.LastTradeThrottle)));
        }
        var a = Run(false); Assert.Equal(a, Run(true)); Assert.Contains(a.Values, v => { double t = BitConverter.Int64BitsToDouble(v.Item4); return t > 0 && t < 1; });
    }

    /// <summary>S15：世界の盤（7 国・本物の荷）。船が余れば、律速率は全ての州でちょうど 1、海から陸へ替わった荷も通らなかった荷も 0。船が足りない四半期（0.3 倍）は、律速率が 0〜1 の内に収まる（切る式は無い）。</summary>
    [Fact]
    public void S15_船が余れば律速率は全てちょうど1で足りなければ0から1の内()
    {
        double sea = 0, toLand = 0, cut = 0; bool rich = true; int below = 0, rows = 0;
        void Look(MultiNationSim sim, int q)
        {
            foreach (var n in sim.Nations)
            {
                var k = Instruments.CapskipPeek(n.World)!; sea += k[Instruments.CkSeaW]; if (rich) { toLand += k[Instruments.CkToLandW]; cut += k[Instruments.CkCutBuyer] + k[Instruments.CkCutSeller] + k[Instruments.CkSpent]; }
                foreach (var r in n.World.Regions) { rows++; if (rich) Assert.Equal(1.0, r.LastTradeThrottle); else Assert.InRange(r.LastTradeThrottle, 0.0, 1.0); if (r.LastTradeThrottle < 1) below++; }
            }
        }
        SeaLandFreightTests.Run(1789, false, "capskip_s", Look, before: sim => { foreach (var n in sim.Nations) n.World.ShipCapacity = 1e15; });
        Assert.True(sea > 0 && rows > 100, "対照"); Assert.Equal((0.0, 0.0, 0), (toLand, cut, below));
        rich = false; SeaLandFreightTests.Run(1789, false, "capskip_s", Look); Assert.True(below > 0, "対照：足りない盤で切られた州が無い");
    }

    // ── 線 fx/freightcost 段 1：船と港が数える荷を実の荷にする（設計 root1230_freightcost.md 版 2・盤 F7・F8・F18〜F21・F23（S26＝船の余る国の売り手から先に買う）。期待は手の数）

    /// <summary>S20（F7）：4 四半期に 1 回だけ探す行の荷 100。海の潜在量は両端に 100、内陸の買い手の陸の脚は 4 倍の 400 のまま。計器の今までの列（通った重さ）は 4 倍のまま＝前の木と比べられる。</summary>
    [Fact]
    public void S20_番の行の荷は海では1倍_陸の脚では4倍で立つ() => With(() =>
    {
        int turns = 0;
        for (int q = 1; q <= 4; q++)
        {
            var d = Make(1e9, 1e9); d.C.ClearingIdleSearchQuarters = 4; ClearingScopeTests.SetCalendar(d.B.Sim, 1800, q); int g = Goods(d)[0]; var a = d.U[0];
            var t = d.Fr.Regions.First(r => !r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default); Awake(d);
            d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 100, awake: false); d.Step(); if (d.In(g, t) == 0) continue;
            turns++; Near(100, d.In(g, t), "通った重さ"); Near(100, a.LastTradePotential, "売り手の海"); Near(100, t.LastTradePotential, "買い手の海"); Near(400, t.LastLandPotential, "買い手の陸の脚");
            Near(400, Instruments.CapskipPeek(d.Uk)![Instruments.CkPassS], "計器の今までの列"); Assert.True(Instruments.CapskipPeek(d.Uk)![Instruments.CkSeaHaulErr] <= 1e-9, "海の運びの突き合わせ");
        }
        Assert.Equal(1, turns);
    });

    /// <summary>S21（F8）：3 回の清算の荷 60・90・120 → 平均は 60→75→90。次の四半期の最初の清算（40）は書き直す。海の運びも同じ平均（km の半分の比が動かない）。</summary>
    [Fact]
    public void S21_海の潜在量は四半期の清算の平均()
    {
        var d = Make(1e9, 1e9); int g = Goods(d)[0]; var (a, t) = (d.U[0], d.F[0]); double per = 0;
        foreach (var (k, want, mean) in new[] { (1, 60.0, 60.0), (2, 90, 75), (3, 120, 90), (1, 40, 40) })
        {
            d.Reset(); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, want); d.Step(k == 1, k); Near(want, d.In(g, t), "通った重さ");
            foreach (var r in new[] { a, t }) { Near(mean, r.LastTradePotential, $"{k} 回目までの平均"); if (per == 0) per = r.LastSeaHaul / mean; Assert.True(per > 0); Near(per, r.LastSeaHaul / r.LastTradePotential, "海の運び÷潜在量"); }
        }
    }

    /// <summary>S22（F18）：望む荷が船の 2 倍で、3 回とも同じ。2 国の目標の和は、船の力の和のちょうど 2 倍（2・3 回目の通らなかった荷を捨てると 4÷3 倍）。船が片方の国だけに在っても、目標は自分の端の分ずつ。計器の右端の 5 列も同じ盤で読む。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S22_3回とも船が半分なら目標の和は船の力の和の2倍(bool ukShips) => With(() =>
    {
        var d = Make(ukShips ? 200 * Use : 0, ukShips ? 0 : 200 * Use); int g = Goods(d)[0]; var (a, t) = (d.U[0], d.F[0]); var w = ukShips ? d.Uk : d.Fr; Awake(d);
        for (int k = 1; k <= 3; k++)
        {
            d.Reset(); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 200); d.Step(k == 1, k); Near(100, d.In(g, t), $"{k} 回目に通った重さ");
            Near(2, (Transport.Target(d.Uk, d.C) + Transport.Target(d.Fr, d.C)) / Transport.ShipPower(w, d.C), $"{k} 回目の後の目標÷船の力");
        }
        foreach (var r in new[] { a, t }) Near(200, r.LastTradePotential, "両端の望んだ荷");
        var q = Instruments.CapskipPeek(w)!; Near(600 * Use, q[Instruments.CkCapAll], "容量の和"); Near(600 * Use, q[Instruments.CkUsedAll], "使った時間の和"); Near(600 * Use, q[Instruments.CkWantAll], "望んだ時間の和");
        Near(300, q[ukShips ? Instruments.CkCutSAll : Instruments.CkCutBAll], "通らなかった重さの和"); Near(100, q[ukShips ? Instruments.CkCutSeller : Instruments.CkCutBuyer], "今までの列は最初の清算だけ"); Assert.Equal(3.0, q[Instruments.CkSpent]);
    });

    /// <summary>S23（F19）：船が無くて 1 つも届かなかった行（不足だけで起きる行）は、値段が上がらなくても、船が在れば次の月に買う。</summary>
    [Fact]
    public void S23_船の訳で届かなかった行は次の月に探し直す()
    {
        var d = Make(0, 0); int g = Goods(d)[0]; var (a, t) = (d.U[0], d.F[0]); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 100, awake: false); t.Markets[g].LastShortage = 1; d.Step();
        Assert.Equal(0.0, d.In(g, t)); Assert.Equal(0.0, t.Markets[g].ClearFailLp); d.Uk.ShipCapacity = 1e9; d.Step(first: false); Near(100, d.In(g, t), "2 か月目に通った重さ");
    }

    /// <summary>S24（F20）：先月の相手 A（出せる量 30）だけの探しで足りずに全部の売り手を見直す時、A の通らなかった荷を 2 度数えない。欲しい 200＝A 30＋B 170。1 回目は A の 100 だけなので、2 回の平均は A 65・B 85・買い手 150。</summary>
    [Fact]
    public void S24_相手を絞った探しと見直しで同じ荷を2度数えない()
    {
        var d = Make(1e9, 1e9); int g = Goods(d)[0]; var (a, b, t) = (d.U[0], d.U[1], d.F[0]); d.Sell(g, a, 1.2, 1e6); d.Buy(g, t, 100); d.Step(); Assert.Same(a, Assert.Single(t.Markets[g].ClearPartners!));
        d.Reset(); d.Uk.ShipCapacity = d.Fr.ShipCapacity = 0; d.Sell(g, a, 1.2, 30); d.Sell(g, b, 1.21, 1e6); d.Buy(g, t, 200); d.Step(first: false); Assert.Equal(0.0, d.In(g, t));
        Near(65, a.LastTradePotential, "A"); Near(85, b.LastTradePotential, "B"); Near(150, t.LastTradePotential, "買い手（100 と 200 の平均）");
    }

    /// <summary>S26（F23）：買い手 y と高い売り手 x の国（イギリス）は船 0、安い売り手 a の国（フランス）は船が余る。欲しい 100 は a の国の船で a から来る。a が 40 しか出せない盤では、残りの 60 は国内の荷＝船が無いので、x と y に通らなかった荷として立つ。</summary>
    [Theory]
    [InlineData(1e6, 100, 0)]
    [InlineData(40, 40, 60)]
    public void S26_買い手の国に船が無くても船の余る国の売り手から買える(double avail, double fromA, double fromX) => With(() =>
    {
        var d = Make(0, 1e9); int g = Goods(d)[0]; var a = d.F[0]; bool Apart(Region p, Region q) { var cp = Climate.CityCoord(p.Name); var cq = Climate.CityCoord(q.Name); return double.IsInfinity(PathGraph.LandDistanceKm(cp.Lat, cp.Lon, cq.Lat, cq.Lon)); }
        var ps = Ports(d.Uk, colonies: true).Where(r => !r.LastPortFrozen && r.Pops.Any(p => p.Size > 1)).ToArray(); var y = ps.First(r => r.MerchantPop is { Size: > 1 } && Apart(a, r) && ps.Any(s => Apart(s, r))); var x = ps.First(r => Apart(r, y));   // 3 つの港はどれも買い手と陸でつながらない
        Awake(d);
        d.Sell(g, a, 1.2, avail); d.Sell(g, x, 1.21, 1e6); d.Buy(g, y, 100); d.Step(); Near(fromA, d.In(g, y), "通った重さ"); Near(fromA, d.Out(g, a), "安い売り手から");
        Near(100, y.LastTradePotential, "買い手"); Near(fromA, a.LastTradePotential, "安い売り手"); Near(fromX, x.LastTradePotential, "高い売り手（安い売り手で足りない分だけ）");
        Assert.Equal((1.0, fromX > 0 ? 0.0 : 1.0), (a.LastTradeThrottle, x.LastTradeThrottle)); Near(fromA / 100, y.LastTradeThrottle, "買い手の律速率");
        double[] uk = Instruments.CapskipPeek(d.Uk)!, fr = Instruments.CapskipPeek(d.Fr)!; Near(2 * Use * fromA, fr[Instruments.CkUsedAll], "フランスの船が両端の分を運ぶ"); Assert.Equal(0.0, uk[Instruments.CkUsedAll]);
        Assert.Equal((0.0, 0.0), (fr[Instruments.CkCutSeller], fr[Instruments.CkCutSAll])); foreach (int k in new[] { Instruments.CkCutSeller, Instruments.CkCutBuyer, Instruments.CkCutSAll, Instruments.CkCutBAll }) Near(fromX, uk[k], "イギリスの通らなかった重さ（両側とも高い売り手の分だけ）");
        foreach (var q in new[] { uk, fr }) Assert.True(q[Instruments.CkSeaHaulErr] <= 1e-9 && q[Instruments.CkSeaShort] <= 1e-9, "海の運びと潜在量の突き合わせ");
    });

    private static void Awake(Bd d) { foreach (var w in new[] { d.Uk, d.Fr }) { w.WarmupFrozen = false; if (Instruments.CapskipPeek(w) is { } old) Array.Clear(old); } }
    private static void With(Action body, string tables = "capskip_s")
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sfc_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, tables);
        try { body(); } finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>S16：計器 capskip_s の右端の列。S7 の盤＝トウモロコシ（主食の全部と安い主食）100 と石炭（材料）100 の内 50 が通る。</summary>
    [Fact]
    public void S16_計器は通った重さと通らなかった重さを両側と財の組で分ける()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ssh_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "capskip_s");
        try
        {
            var d = Make(300 * Use, 0); foreach (var w in new[] { d.Uk, d.Fr }) { w.WarmupFrozen = false; if (Instruments.CapskipPeek(w) is { } old) Array.Clear(old); }
            var (a, b, t) = (d.U[0], d.U[1], d.F[0]); d.Sell(Catalog.MaizeId, a, 1.2, 1e6); d.Buy(Catalog.MaizeId, t, 100); d.Sell(Catalog.CoalId, b, 1.2, 1e6); d.Buy(Catalog.CoalId, t, 100); d.Step();
            double[] uk = Instruments.CapskipPeek(d.Uk)!, fr = Instruments.CapskipPeek(d.Fr)!; int S(int set, int side) => Instruments.CkSet + 4 * set + side;   // 組 0 主食・1 安い主食・2 材料／側 0 通った買い手・1 通った売り手・2 通らない買い手・3 通らない売り手
            Near(300 * Use, uk[Instruments.CkUsed], "イギリスの使った船の時間"); Assert.Equal(0.0, fr[Instruments.CkUsed]); Assert.Equal((1.0, 0.0), (uk[Instruments.CkSpent], fr[Instruments.CkSpent]));
            Near(150, uk[Instruments.CkPassS], "通った・売り手"); Near(150, fr[Instruments.CkPassB], "通った・買い手"); Assert.Equal((0.0, 0.0), (uk[Instruments.CkPassB], fr[Instruments.CkPassS]));
            foreach (int set in new[] { 0, 1 }) { Near(100, uk[S(set, 1)], "主食・通った・売り手"); Near(100, fr[S(set, 0)], "主食・通った・買い手"); Assert.Equal((0.0, 0.0), (uk[S(set, 3)], fr[S(set, 2)])); }
            Near(50, uk[S(2, 1)], "材料・通った・売り手"); Near(50, fr[S(2, 0)], "材料・通った・買い手"); Near(50, uk[S(2, 3)], "材料・通らない・売り手"); Near(50, fr[S(2, 2)], "材料・通らない・買い手"); Near(150, fr[Instruments.CkNeed + 2], "主食と材料・外国から・通った"); Near(50, fr[Instruments.CkNeed + 3], "同・通らない"); Assert.Equal((0.0, 0.0), (fr[Instruments.CkNeed], fr[Instruments.CkNeed + 1])); Near(400 * Use, fr[Instruments.CkKind], "毎月続く行の望んだ時間"); Assert.Equal((0.0, 0.0), (fr[Instruments.CkKind + 1], fr[Instruments.CkKind + 2]));
            string[] names = ["麦", "小麦粉", "パン", "米", "野菜", "ジャガイモ", "トウモロコシ"], cheap = ["野菜", "ジャガイモ", "トウモロコシ"], mat = ["石炭", "木", "鉄鉱石", "製材", "硝石", "銅鉱", "石灰石"];
            foreach (var g in d.Uk.Region.Goods) Assert.Equal((names.Contains(g.Name) ? 1 : 0) | (cheap.Contains(g.Name) ? 2 : 0) | (mat.Contains(g.Name) ? 4 : 0), Instruments.SeaLandAcc.SetOf(g));
            var head = Instruments.CapskipHeaderText.Split('\t'); Assert.Equal(3 + Instruments.CkLen, head.Length); Assert.Equal("materialCutSellerWeight", head[3 + S(2, 3)]); Assert.Equal("cheapStaplePassBuyerWeight", head[3 + S(1, 0)]); Assert.Equal("seaUsedSailTime", head[3 + Instruments.CkUsed]);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
