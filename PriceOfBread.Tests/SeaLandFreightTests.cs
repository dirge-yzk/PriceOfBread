using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2378) c375lf 船の容量は海の荷だけを縛り、陸の荷は値段だけで減る。事前登録 measurements/m2378_20261229_prereg_lf.txt の門 A〜G。
/// 盤：イギリスとフランス（海峡は陸の道でつながらない）・1 財・ほかの財は動かない。海の荷の時間は重さと同じ（SeaBoard.Weight）で、海の残りは国ごとに 1 つ＝Bd.Ships に重さで置く（線 fx/shipshare。前は州ごとの容量だった）。関税・口銭・運賃・港湾料・危険は 0 で、着値＝売り値×(1＋重さの率×距離)。
/// 着値を手の数（1.2 など）に置くために、道の距離だけを空の清算の後の道の表から読む。買い手の欲しい量は在庫の目標で置く（値段に依らない）。期待は全て手の数。</summary>
[Collection("Instruments")]
public class SeaLandFreightTests
{
    private const int Uk = 0, Fr = 1;

    internal sealed class Bd
    {
        public MultiNationSim Sim = null!; public int G; public double W, Unit, SeaAll; public List<Region> Node = [];
        /// <summary>国の海の残り（重さ・置いていない国は SeaAll）。清算の直前に、国の船をこの数に置く。Manual の国は、試験が船と潜在量を自分で置く。</summary>
        public readonly Dictionary<World, double> Sea = []; public readonly HashSet<World> Manual = [];
        /// <summary>州 r の国の船（その国の全ての港が同じ 1 つの残りを使う）。</summary>
        public void Ships(Region r, double weight) => Sea[Nation(r)] = weight;
        /// <summary>州 r の国だけが船を持ち、両端の分で重さ weight まで運べる（ほかの国の船は 0）＝国をまたぐ荷も国内の荷も、ちょうど weight で尽きる。</summary>
        public void Only(Region r, double weight) { foreach (var n in Sim.Nations) Sea[n.World] = 0; Ships(r, 2 * weight); }
        public void Place()
        {
            foreach (var n in Sim.Nations)
            {
                var w = n.World; if (Manual.Contains(w)) continue;
                foreach (var r in w.Regions) { r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; }
                w.ShipCapacity = Sea.GetValueOrDefault(w, SeaAll); w.ShipSteamShare = new Share(0.0);
            }
        }
        public World Nation(Region r) => Sim.Nations.First(n => n.World.Regions.Contains(r)).World;
        public Market M(Region r) => r.Markets[G];
        public double Fx(Region r) => Nation(r).FxRate;
        public double F(Region seller, Region buyer, bool viaLand)   // 着値の倍（道の距離から）
        {
            double km = InternationalMarket.RouteKm(Sim.Market, Node.IndexOf(seller), Node.IndexOf(buyer), out bool land);
            if (viaLand && !land) { var a = Climate.CityCoord(seller.Name); var b = Climate.CityCoord(buyer.Name); km = PathGraph.LandDistanceKm(a.Lat, a.Lon, b.Lat, b.Lon) * 12.0; }
            else Assert.True(land == viaLand, $"盤の前提：{seller.Name}→{buyer.Name} の道が {(land ? "陸" : "海")}");
            Assert.True(double.IsFinite(km), $"盤の前提：{seller.Name}→{buyer.Name} がつながらない");
            return 1.0 + Sim.Coef.TransportWeightMarginScale * W / Catalog.RefPrices[G] * km / 10_000.0;
        }
        /// <summary>売り手：着値 landed（買い手 buyer へ・道 viaLand）になる売り値と、出せる量 avail。</summary>
        public double Sell(Region s, Region buyer, double landed, double avail, bool viaLand)
        {
            var m = M(s); double f = F(s, buyer, viaLand);
            m.Price = landed / f * Unit / Fx(s); m.Stock = avail; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 1e15; return f;
        }
        /// <summary>買い手：値段 lp・欲しい量 x（値段に依らない）。</summary>
        public void Buy(Region b, double lp, double x) { var m = M(b); m.Price = lp * Unit / Fx(b); m.Stock = 0; m.TargetStock = x; m.LastDemand = 1e-13; m.LastProduced = 0; m.PrevImport = 1; }
        public void Step(bool first = true) { Place(); Sim.Market.Step(Sim.Nations, Sim.Coef, firstClearingOfQuarter: first); }
        /// <summary>1 単位の払い（金建て・Unit で割った数）×着値の倍＝成約の値段。</summary>
        public double Paid(Region b, double f) => b.MerchantPop!.Debt.Value * Fx(b) / M(b).LastImport * f / Unit;
        public double SeaPot(Region r) => r.LastTradePotential / W;
        public double LandPot(Region r) => r.LastLandPotential / W;
    }

    /// <summary>空の盤。海の残りは全ての国で seaAll（重さ）。</summary>
    internal static Bd Make(double seaAll = 1e12, string first = "イギリス")
    {
        var sim = new MultiNationSim([WorldData.ByName(first), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        var c = sim.Coef;
        c.ClearingIdleSearchQuarters = 1; c.TransportMargin = 0; c.FreightRatePer10Mm = 0; c.PortFeeRate = 0; c.RiskLambda = 0; c.BlockadeStapleBias = 0; c.TransportWeightMarginScale = 40.0;
        for (int i = 0; i < c.TerrainHorseCost.Length; i++) c.TerrainHorseCost[i] = 1.0;
        c.TerrainWaterMajorCost = 1.0; c.TerrainWaterMinorCost = 1.0;
        Assert.Equal(12.0, c.LandSeaCostRatio);
        var gd = sim.Nations[0].World.Region.Goods.First(x => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain
            && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0);
        var b = new Bd { Sim = sim, G = gd.Id, W = Catalog.TransportWeight(gd.Id), Unit = sim.Market.Price[gd.Id], SeaAll = seaAll };
        SeaBoard.Weight(sim);
        sim.Diplomacy.Wars.Clear();
        foreach (var n in sim.Nations)
        {
            n.World.Tariff = 0;
            foreach (var r in n.World.Regions)
            {
                b.Node.Add(r); r.RailTrack = 0; r.LastTradePotential = 0; r.LastLandPotential = 0; r.LastLandHaul = 0;
                foreach (var m in r.Markets) { m.LastDemand = 0; m.TargetStock = 0; m.LastProduced = 0; m.Stock = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.LastShortage = 0; }
                foreach (var p in r.Pops) p.Debt = default;
            }
        }
        ClearingScopeTests.SetCalendar(sim, 1800, 2);   // 春＝港が凍らない
        b.Step();   // 空の清算（道の表だけを作る）
        return b;
    }

    /// <summary>海へ出られない州にする（港への道の名を消す）＝陸の道だけの売り手か買い手。</summary>
    private static Region LandOnly(Region r) { Assert.False(r.IsPort); r.NearestPortName = ""; r.TransitPortName = ""; r.TransitPort2Name = ""; return r; }
    private static List<Region> Ports(Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Coord(r)).ToList();
    private static List<Region> Inland(Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => !r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Coord(r)).ToList();
    private static bool Coord(Region r) { var c = Climate.CityCoord(r.Name); return c.Lat != 0 || c.Lon != 0; }
    private static void Eq(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want}・実際 {got}");

    // ───────── A 容量は海の荷だけを縛る ─────────

    [Fact]
    public void A1_陸の道だけの2州は船の数に依らず同じ量を成約する()
    {
        double Run(double ship)
        {
            var b = Make(0.0); foreach (var n in b.Sim.Nations) b.Ships(n.World.Region, ship);
            var inl = Inland(b, Fr); var s = LandOnly(inl[0]); var t = LandOnly(inl[1]); b.Step();
            b.Sell(s, t, 1.2, 500, viaLand: true); b.Buy(t, 2.0, 70); b.Step();
            Assert.Equal(0.0, s.LastTradePotential); Assert.Equal(0.0, t.LastTradePotential);
            return b.M(t).LastImport;
        }
        double q0 = Run(0), q1 = Run(1000);
        Eq(70, q0, "船 0 の成約"); Assert.Equal(BitConverter.DoubleToInt64Bits(q0), BitConverter.DoubleToInt64Bits(q1));
    }

    [Fact]
    public void A2_海の成約は運べる国の海の容量で止まり続く財は0()
    {
        foreach (bool buyerBound in new[] { true, false })
        {
            var b = Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0];
            b.Only(buyerBound ? t : s, 100);
            b.Sell(s, t, 1.2, 1e6, viaLand: false); b.Buy(t, 2.0, 5e5);
            // 続く財（重さあたりの値段が低い＝後に清算する財）も同じ 2 州で欲しがる
            int g2 = Next(b); Other(b, g2, s, t);
            b.Step();
            Eq(100 / b.W, b.M(t).LastImport, "海の成約（国の船 100÷重さ）");
            Assert.Equal(0.0, t.Markets[g2].LastImport);
            Eq(Math.Min(1.0, 100 / (buyerBound ? t : s).LastTradePotential), (buyerBound ? t : s).LastTradeThrottle, "律速率＝通った 100÷望んだ重さ");
            Assert.True((buyerBound ? t : s).LastTradeThrottle < 0.01, "欲しい量が容量より多いのに律速率が 1 に近い");
        }
        var free = Make(); { var s = Ports(free, Uk)[0]; var t = Ports(free, Fr)[0]; int g2 = Next(free); Other(free, g2, s, t); free.Step(); Assert.True(t.Markets[g2].LastImport > 1.0, "対照：容量が余れば続く財も成約する"); }
    }

    private static int Next(Bd b)
    {
        double D(int g) => Catalog.RefPrices[g] / Catalog.TransportWeight(g);
        return b.Sim.Nations[0].World.Region.Goods.First(x => x.Id != b.G && !x.NonTradeable && !x.IsColonial && x.Tier != GoodTier.Staple && !x.GrainChain && D(x.Id) < D(b.G)
            && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0).Id;
    }
    private static void Other(Bd b, int g, Region s, Region t)
    {
        double u = b.Sim.Market.Price[g];
        var ms = s.Markets[g]; ms.Price = 0.01 * u / b.Fx(s); ms.Stock = 1e6; ms.LastProduced = 1e15;
        var mt = t.Markets[g]; mt.Price = 50 * u / b.Fx(t); mt.TargetStock = 300; mt.LastDemand = 1e-13; mt.PrevImport = 1;
    }

    [Fact]
    public void A3_間に挟んだ陸の成約は海の残りを減らさない()
    {
        // 買い手の港 t：財 G を陸の売り手 l から大きく買い（重さは容量 100 をはるかに超える）、続く財を海の売り手から買う
        var b = Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step();
        b.Only(t, 100); int g2 = Next(b);
        b.Sell(l, t, 1.2, 1e6, viaLand: true); b.Buy(t, 2.0, 9000); Other(b, g2, s, t); b.Step();
        Eq(9000, b.M(t).LastImport, "陸の成約");
        Eq(Math.Min(300, 100 / Catalog.TransportWeight(g2)), t.Markets[g2].LastImport, "海の成約（容量 100 が丸ごと残っている）");
    }

    // ───────── B 候補の入れ替えと値段 ─────────

    [Fact]
    public void B1_陸が最良で海が二番目_両端の船が0なら海の着値は値段を下げない()
    {
        foreach (bool open in new[] { false, true })
        {
            var b = Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step();
            if (!open) b.Only(t, 0);
            double f = b.Sell(l, t, 1.2, 1e4, viaLand: true); b.Sell(s, t, 1.25, 1e4, viaLand: false); b.Buy(t, 2.0, 10); b.Step();
            Eq(10, b.M(l).LastExport, "陸の成約"); Eq(0, b.M(s).LastExport, "海の成約");
            Eq(open ? 1.25 : 2.0, b.Paid(t, f), "成約の値段");
            Eq(0, b.SeaPot(t), "買い手の海の潜在量（陸の方が安い）"); Eq(0, b.SeaPot(s), "海の売り手の海の潜在量");
            Eq(10, b.LandPot(t), "買い手の陸の潜在量"); Eq(10, b.LandPot(l), "売り手の陸の潜在量");
        }
    }

    [Fact]
    public void B2_海が最良で両端の船が0なら陸で成約し海の潜在量は両側に1度ずつ()
    {
        var b = Make(); var uk = Ports(b, Uk); var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step(); b.Only(t, 0);
        b.Sell(uk[0], t, 1.2, 100, false); b.Sell(uk[1], t, 1.25, 100, false); double f = b.Sell(l, t, 1.4, 100, true); b.Buy(t, 2.0, 10); b.Step();
        Eq(10, b.M(l).LastExport, "陸の成約"); Eq(2.0, b.Paid(t, f), "成約の値段");
        Eq(10, b.SeaPot(uk[0]), "一番安い海の売り手"); Eq(10, b.SeaPot(t), "買い手"); Eq(0, b.SeaPot(uk[1]), "二番目の海の売り手");
    }

    [Fact]
    public void B3_途中で船が尽きると海の候補をまとめて外し残りは陸で成約する()
    {
        var b = Make(); var uk = Ports(b, Uk); var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step(); b.Only(t, 4 * b.W);
        double f1 = b.Sell(uk[0], t, 1.2, 100, false); b.Sell(uk[1], t, 1.25, 100, false); double f2 = b.Sell(l, t, 1.4, 100, true); b.Buy(t, 2.0, 10); b.Step();
        Eq(4, b.M(uk[0]).LastExport, "海の成約"); Eq(6, b.M(l).LastExport, "陸の成約"); Eq(0, b.M(uk[1]).LastExport, "二番目の海の売り手の成約");
        double debt = t.MerchantPop!.Debt.Value * b.Fx(t) / b.Unit;
        Eq(4 * 1.25 / f1 + 6 * 2.0 / f2, debt, "払い（海 4 単位は二番目の着値 1.25・陸 6 単位は買い手の値段 2.0）");
        Eq(10, b.SeaPot(uk[0]), "一番安い海の売り手（通った 4＋通らなかった 6）"); Eq(10, b.SeaPot(t), "買い手"); Eq(0, b.SeaPot(uk[1]), "二番目の海の売り手");
        Eq(6, b.LandPot(t), "買い手の陸の潜在量（港の州＝海の荷は陸を通らない）");
    }

    /// <summary>B3 の続き：尽きた後に残る海の候補は、陸が最良になった時の二番目にもならない（海 1.2・陸 1.22・海 1.25）。最良の 1 つだけを外す実装なら、陸の値段が使えない海の 1.25 に下がる。</summary>
    [Fact]
    public void B3b_船が尽きた後は残りの海の候補が陸の値段を下げない()
    {
        var b = Make(); var uk = Ports(b, Uk); var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step(); b.Only(t, 4 * b.W);
        double f1 = b.Sell(uk[0], t, 1.2, 100, false); b.Sell(uk[1], t, 1.25, 100, false); double f2 = b.Sell(l, t, 1.22, 100, true); b.Buy(t, 2.0, 10); b.Step();
        Eq(4, b.M(uk[0]).LastExport, "海の成約"); Eq(6, b.M(l).LastExport, "陸の成約");
        Eq(4 * 1.22 / f1 + 6 * 2.0 / f2, t.MerchantPop!.Debt.Value * b.Fx(t) / b.Unit, "払い（海 4 単位は二番目の陸 1.22・陸 6 単位は買い手の値段 2.0）");
        Eq(10, b.SeaPot(uk[0]), "一番安い海の売り手"); Eq(0, b.SeaPot(uk[1]), "陸より高い海の売り手");
    }

    [Fact]
    public void B4_船の無い国の中の売り手は外れ_外国の船で運べる海の着値が値段を決める()
    {
        var b = Make(); var uk = Ports(b, Uk); var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step(); b.Ships(t, 0);
        var x = b.Node.First(r => r.IsPort && b.Nation(r) == b.Nation(t) && !r.LastPortFrozen && double.IsInfinity(PathGraph.LandDistanceKm(Climate.CityCoord(r.Name).Lat, Climate.CityCoord(r.Name).Lon, Climate.CityCoord(t.Name).Lat, Climate.CityCoord(t.Name).Lon)));   // x＝買い手と同じ国の、陸でつながらない港（国の船が 0＝運べない）
        b.Sell(x, t, 1.1, 100, false); double f = b.Sell(l, t, 1.2, 100, true); b.Sell(uk[0], t, 1.25, 100, false); b.Buy(t, 2.0, 10); b.Step();
        Eq(10, b.M(l).LastExport, "陸の成約"); Eq(1.25, b.Paid(t, f), "成約の値段");
        Eq(10, b.SeaPot(x), "船の無い国の中の売り手"); Eq(10, b.SeaPot(t), "買い手（海で運びたかった 10）"); Eq(0, b.SeaPot(uk[0]), "使えたが選ばれない売り手");
    }

    /// <summary>海の道が選ばれ、陸でもつながるフランスの港の組（海の着値＜陸の着値）。</summary>
    internal static (Region S, Region T) SeaPairWithLand(Bd b)
    {
        var ps = Ports(b, Fr);
        foreach (var s in ps) foreach (var t in ps)
            {
                if (ReferenceEquals(s, t)) continue;
                InternationalMarket.RouteKm(b.Sim.Market, b.Node.IndexOf(s), b.Node.IndexOf(t), out bool land);
                var a = Climate.CityCoord(s.Name); var c = Climate.CityCoord(t.Name);
                if (!land && double.IsFinite(PathGraph.LandDistanceKm(a.Lat, a.Lon, c.Lat, c.Lon))) return (s, t);
            }
        throw new Xunit.Sdk.XunitException("盤の前提：海の方が安く陸でもつながる港の組が無い");
    }

    [Fact]
    public void B5_海が使えなくても陸でつながる相手とは陸の着値で成約する()
    {
        foreach (bool first in new[] { true, false })   // 月の清算でも同じ
        {
            var b = Make(); var (s, t) = SeaPairWithLand(b); b.Ships(s, 0);
            double fSea = b.F(s, t, false), fLand = b.F(s, t, true); Assert.True(fLand > fSea * 1.01, "盤の前提：陸の着値が海より高い");
            b.Sell(s, t, 1.2, 100, false); b.Buy(t, 1.2 * fLand / fSea * 1.5, 10); b.Step(first);
            Eq(10, b.M(t).LastImport, "陸の成約"); Eq(1.2 * fLand / fSea * 1.5, b.Paid(t, fLand), "成約の値段（ほかの候補なし＝買い手の値段）");
            Assert.Equal(0.0, t.LastPortThroughput);   // 港を通らない＝陸の道として払い、記す
            Assert.Equal(s.Name, t.LastLandPartnerName);
            if (first) { Eq(10, b.SeaPot(s), "売り手の海の潜在量"); Eq(10, b.SeaPot(t), "買い手の海の潜在量（同じ国＝買い手の海も使えない）"); Eq(10, b.LandPot(s), "売り手の陸の潜在量"); }
            else { foreach (var r in new[] { s, t }) Eq(5, b.SeaPot(r), "2 回目の清算の海の潜在量（前の 0 と 10 の平均）"); Eq(0, b.LandPot(s), "月の清算は陸の潜在量を書かない"); }
        }
        var c = Make(); { var s = Ports(c, Uk)[0]; var t = Ports(c, Fr)[0]; c.Only(s, 0); c.Sell(s, t, 1.2, 100, false); c.Buy(t, 5.0, 10); c.Step(); Eq(0, c.M(t).LastImport, "陸でつながらない相手"); Eq(10, c.SeaPot(s), "同・売り手の海の潜在量"); }
    }

    // ───────── C 海の通らなかった量 ─────────

    [Fact]
    public void C1_同じ在庫を買い手の行の数だけ数えない()
    {
        var b = Make(); var s = Ports(b, Uk)[0]; var ts = Ports(b, Fr).Take(3).ToList(); Assert.Equal(3, ts.Count); b.Only(s, 0);
        b.Sell(s, ts[0], 1.2, 100, false); foreach (var t in ts) b.Buy(t, 9.0, 100); b.Step();
        foreach (var t in ts) Eq(0, b.M(t).LastImport, "成約");
        Eq(100, b.SeaPot(s), "売り手の海の潜在量（300 でない）");
    }

    [Fact]
    public void C2_後から海で売れた分は通らなかった量から引く()
    {
        var b = Make(); var s = Ports(b, Uk)[0]; b.Ships(s, 0);   // 売り手＝船の無いイギリスの港・甲＝同じ国の、陸でつながらない港（運べない）・乙＝フランスの港（フランスの船で運べる）
        var far = b.Node.First(r => r.IsPort && b.Nation(r) == b.Nation(s) && !r.LastPortFrozen && r.MerchantPop is not null && double.IsInfinity(PathGraph.LandDistanceKm(Climate.CityCoord(r.Name).Lat, Climate.CityCoord(r.Name).Lon, Climate.CityCoord(s.Name).Lat, Climate.CityCoord(s.Name).Lon))); List<Region> ts = [far, Ports(b, Fr)[0]];
        b.Sell(s, ts[1], 1.2, 100, false); b.Buy(ts[0], 9.0, 100); b.Buy(ts[1], 8.0, 100); b.Step();   // 甲の行が先（値段の高い順）
        Eq(0, b.M(ts[0]).LastImport, "甲"); Eq(100, b.M(ts[1]).LastImport, "乙");
        Eq(100, b.SeaPot(s), "売り手の海の潜在量（200 でない）"); Eq(100, b.SeaPot(ts[0]), "甲の海の潜在量"); Eq(100, b.SeaPot(ts[1]), "乙の海の潜在量");
    }

    [Fact]
    public void C3_陸の方が安ければ海の潜在量は立たない()
    {
        foreach (bool buyerToo in new[] { false, true })
        {
            var b = Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step(); b.Ships(s, 0); if (buyerToo) b.Ships(t, 0);
            b.Sell(l, t, 1.2, 100, true); b.Sell(s, t, 1.5, 100, false); b.Buy(t, 2.0, 50); b.Step();
            Eq(50, b.M(l).LastExport, "陸の成約"); Eq(0, b.SeaPot(s), "売り手"); Eq(0, b.SeaPot(t), "買い手");
        }
    }

    [Fact]
    public void C4_両端の海が0なら両端に1度ずつ立つ()
    {
        var b = Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; b.Ships(s, 0); b.Ships(t, 0);
        b.Sell(s, t, 1.2, 100, false); b.Buy(t, 2.0, 50); b.Step();
        Eq(50, b.SeaPot(s), "売り手"); Eq(50, b.SeaPot(t), "買い手"); Eq(0, b.LandPot(s) + b.LandPot(t), "陸の潜在量（通らなかった荷は陸の脚を通らない）");
        Assert.Equal(0.0, t.LastTradeThrottle);
    }

    [Fact]
    public void C5_薄い在庫は安い順に欲しい量まで積む()
    {
        var b = Make(); var uk = Ports(b, Uk); var t = Ports(b, Fr)[0]; var l = LandOnly(Inland(b, Fr)[0]); b.Step(); b.Only(uk[0], 0);
        b.Sell(uk[0], t, 1.1, 10, false); b.Sell(uk[1], t, 1.15, 40, false); b.Sell(l, t, 1.4, 100, true); b.Buy(t, 2.0, 30); b.Step();
        Eq(30, b.M(l).LastExport, "陸の成約"); Eq(10, b.SeaPot(uk[0]), "1.1 の売り手"); Eq(20, b.SeaPot(uk[1]), "1.15 の売り手"); Eq(30, b.SeaPot(t), "買い手");
    }

    /// <summary>買い手の予算が 5 単位分しか無ければ、海の使えない売り手が 3 つ居ても、通らなかった量は両側とも 5（同じ予算を売り手の数だけ数えない）。</summary>
    [Fact]
    public void C6_同じ予算を売り手の数だけ数えない()
    {
        var b = Make(); var uk = Ports(b, Uk).Take(3).ToList(); var t = Ports(b, Fr)[0]; b.Ships(t, 0); Assert.Equal(3, uk.Count);
        for (int i = 0; i < 3; i++) { b.Ships(uk[i], 0); b.Sell(uk[i], t, 1.2 + 0.05 * i, 100, false); }
        b.Buy(t, 2.0, 100);
        double unit = b.M(uk[0]).Price * b.Fx(uk[0]) / b.Fx(t); var p = t.MerchantPop!;   // 返し残しのある商人＝予算は貯蓄で払えた分
        p.SetSavings(5 * unit); p.Debt = new MoneyStock(1e12 * unit);
        b.Step();
        Eq(0, b.M(t).LastImport, "成約");
        Eq(5, uk.Sum(b.SeaPot), "売り手の側の和（15 でない）"); Eq(5, b.SeaPot(uk[0]), "一番安い売り手"); Eq(5, b.SeaPot(t), "買い手の側（15 でない）");
    }

    /// <summary>(2383)〔例外 崖の決まり 3 A146〕交戦中の組の売り手は、海の残りの判定より前に飛ばす（BilateralMarket.cs の敵の組の行）：買い手の海の残りが 0 で、海の着値（1.2）が買い手の値段（2.0）より安く、陸の道が無い盤。
    /// 買えるはずの無い荷を海の通らなかった量に立てない＝交戦中は両側の潜在量が 0。対照＝同じ盤で戦争だけ外すと両側とも 50（買い手の欲しい量・売り手の国の船も 0 に置く）。突然変異「飛ばしを海の残りの判定の後ろへ」で、交戦中も 50 が立って赤。</summary>
    [Fact]
    public void C7_交戦中の売り手は海の残りの判定より前に飛ばし_通らなかった量を立てない()
    {
        foreach (bool war in new[] { true, false })
        {
            var b = Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; b.Ships(t, 0); b.Ships(s, 0);
            if (war) b.Sim.Diplomacy.Wars.Add(new War { A = b.Sim.Nations[Uk].World.SelfPower!, B = b.Sim.Nations[Fr].World.SelfPower! });
            b.Sell(s, t, 1.2, 100, false); b.Buy(t, 2.0, 50); b.Step();
            Eq(0, b.M(t).LastImport, war ? "交戦中の成約" : "平時の成約（買い手の海は 0）");
            Eq(war ? 0 : 50, b.SeaPot(s), war ? "売り手の海の潜在量（交戦中）" : "売り手の海の潜在量（対照）");
            Eq(war ? 0 : 50, b.SeaPot(t), war ? "買い手の海の潜在量（交戦中）" : "買い手の海の潜在量（対照）");
        }
    }

    // ───────── H 冬に凍る港 ─────────

    /// <summary>海の着値は通り、陸の着値は通らない買い手の値段（売り値の倍）。道の距離は凍らない四半期の道の表から読む。</summary>
    private static double SeaOnly(Bd b, Region s, Region t) { double sea = b.F(s, t, false), land = b.F(s, t, true); Assert.True(land > sea * 1.1, $"盤の前提：陸の着値 {land}・海の着値 {sea}"); return (sea + land) / 2; }
    private static void Want(Bd b, Region s, Region t, double x, double mult)
    {
        foreach (var r in b.Node) { var m0 = b.M(r); m0.Stock = 0; m0.TargetStock = 0; m0.LastDemand = 0; m0.LastProduced = 0; m0.LastExport = 0; m0.LastImport = 0; m0.PrevImport = 0; }
        var ms = b.M(s); ms.Price = b.Unit / b.Fx(s); ms.Stock = 1e9; ms.LastProduced = 1e15;
        var mt = b.M(t); mt.Price = mult * b.Unit / b.Fx(t); mt.TargetStock = x; mt.LastDemand = 1e-13; mt.PrevImport = 1;
    }

    [Fact]
    public void H1_凍った港は海の潜在量を残し国の船は凍らない港が全部使い春はどの港も全部を使える()
    {
        var b = Make(1e12, "ロシア"); var w = b.Sim.Nations[Uk].World; var t = Ports(b, Fr)[0];
        ClearingScopeTests.SetCalendar(b.Sim, 1800, 1); b.Step();
        var ice = Ports(b, Uk).First(r => r.LastPortFrozen); var open = Ports(b, Uk).First(r => !r.LastPortFrozen); Assert.False(t.LastPortFrozen);
        ClearingScopeTests.SetCalendar(b.Sim, 1800, 2); b.Step(); double pIce = SeaOnly(b, ice, t), pOpen = SeaOnly(b, open, t); ClearingScopeTests.SetCalendar(b.Sim, 1801, 1);
        b.Manual.Add(w); foreach (var r in w.Regions) { r.LastTradePotential = 0; r.LastSeaHaul = 0; }
        ice.LastSeaHaul = 11;
        ice.LastTradePotential = 300; open.LastTradePotential = 100; w.ShipCapacity = 160; b.Ships(t, 0);   // 両端の分で 80
        Want(b, open, t, 100 / b.W, pOpen); b.Step();   // 冬
        Assert.True(ice.LastPortFrozen); Eq(80 / b.W, b.M(t).LastImport, "冬の海の成約（80 ぶんの船が全部、凍らない港へ）");
        Eq(300, ice.LastTradePotential, "凍った港の海の潜在量（前の値）"); Eq(11, ice.LastSeaHaul, "凍った港の海の運び（前の値）"); Assert.Equal(1.0, ice.LastTradeThrottle);
        Eq(100, open.LastTradePotential, "凍らない港の海の潜在量"); Eq(0.8, open.LastTradeThrottle, "凍らない港の律速率");
        Eq(400, Transport.Target(w, w.Coef), "冬の後の船の目標");
        ClearingScopeTests.SetCalendar(b.Sim, 1801, 2); Want(b, ice, t, 1000 / b.W, pIce); b.Step();   // 春の最初の清算
        Assert.False(ice.LastPortFrozen); Eq(80 / b.W, b.M(t).LastImport, "春の海の成約（国の船の全部）"); Eq(1000, ice.LastTradePotential, "春の海の潜在量");
    }

    [Fact]
    public void H2_助走では凍った港の海の荷が通らなかった荷として立ち_ふだんの冬は前の値が残る()
    {
        foreach (bool warm in new[] { true, false })
        {
            var b = Make(1e12, "ロシア"); var t = Ports(b, Fr)[0]; var ice = Ports(b, Uk).First(r => r.Name == "サンクトペテルブルク"); double p = SeaOnly(b, ice, t);   // 盤は春で作ってある
            ClearingScopeTests.SetCalendar(b.Sim, 1801, 1); foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = warm; b.Step();
            Assert.True(ice.LastPortFrozen); b.Manual.Add(b.Sim.Nations[Uk].World); ice.LastTradePotential = 7 * b.W; ice.LastSeaHaul = 11;
            Want(b, ice, t, 10, p); b.Step();
            Eq(0, b.M(t).LastImport, "成約"); Eq(warm ? 10 : 7, b.SeaPot(ice), "凍った港の海の潜在量"); Assert.Equal(1.0, ice.LastTradeThrottle);
            Eq(0, b.SeaPot(t), "凍っていない買い手の海の潜在量（助走でも立たない。ふだんの冬は海の道が無い）"); if (warm) Assert.True(ice.LastSeaHaul > 10 * b.W * 100, "助走の凍った港の海の運び"); else Eq(11, ice.LastSeaHaul, "凍った港の海の運び（前の値）");
        }
    }

    /// <summary>助走の冬：片方の港だけが凍った荷は、凍った側だけに立つ。凍っていない側は、国の船が余っても 0 でも、潜在量 0・海の運び 0・律速率ちょうど 1・船の目標 0（船を増やしてもこの荷は運べない）。
    /// どちらも凍らずに両国の船が尽きた荷は、同じ行に凍った荷が混ざっていても、両側に自分の分だけ立つ。</summary>
    [Theory]
    [InlineData(true, 1e9)]
    [InlineData(true, 0)]
    [InlineData(false, 1e9)]
    [InlineData(false, 0)]
    public void H2b_助走の凍った港の荷は凍った側だけに立つ(bool iceSells, double ships)
    {
        (Bd B, Region Ice, Region Fr, Region Open) Board()
        {
            var b = Make(1e12, "ロシア"); foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = true; ClearingScopeTests.SetCalendar(b.Sim, 1801, 1); b.Step();
            var ice = Ports(b, Uk).First(r => r.Name == "サンクトペテルブルク"); var fr = Ports(b, Fr)[0]; var open = Ports(b, Uk).First(r => !r.LastPortFrozen); Assert.True(ice.LastPortFrozen && !fr.LastPortFrozen, "盤の前提：片方だけが凍る");
            foreach (var n in b.Sim.Nations) { b.Manual.Add(n.World); n.World.ShipCapacity = ships; n.World.ShipSteamShare = new Share(0); foreach (var r in n.World.Regions) { r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; } }
            return (b, ice, fr, open);
        }
        {
            var (b, ice, fr, _) = Board(); var (s, t) = iceSells ? (ice, fr) : (fr, ice);
            double p = SeaOnly(b, s, t); Want(b, s, t, 10, p); b.Step();
            Eq(0, b.M(t).LastImport, "成約"); Eq(10, b.SeaPot(ice), "凍った側の海の潜在量"); Assert.True(ice.LastSeaHaul > 0, "凍った側の海の運び");
            Assert.Equal((0.0, 0.0, 1.0), (fr.LastTradePotential, fr.LastSeaHaul, fr.LastTradeThrottle)); Assert.Equal(0.0, Transport.Target(b.Nation(fr), b.Sim.Coef)); Assert.True(Transport.Target(b.Nation(ice), b.Sim.Coef) > 0, "凍った側の国の船の目標");
        }
        if (!iceSells || ships > 0) return;
        {   // 1 つの行に、凍った売り手の 4（安い）と、凍らない売り手の 6（どちらの国にも船が無い）
            var (b, ice, fr, open) = Board(); double pi = SeaOnly(b, ice, fr), po = SeaOnly(b, open, fr);
            Want(b, ice, fr, 10, 1); var mi = b.M(ice); var mo = b.M(open); var mt = b.M(fr);
            double sea = b.F(ice, fr, false), seaO = b.F(open, fr, false), lp = 1.02 * b.Unit; mt.Price = lp / b.Fx(fr);   // 着値：凍った売り手 1.00・凍らない売り手 1.01・買い手 1.02（陸の着値はどちらも届かない）
            mi.Price = b.Unit / sea / b.Fx(ice); mi.Stock = 4; mo.Price = 1.01 * b.Unit / seaO / b.Fx(open); mo.Stock = 1e9; mo.LastProduced = 1e15; b.Step();
            Eq(0, mt.LastImport, "成約"); Eq(4, b.SeaPot(ice), "凍った売り手"); Eq(6, b.SeaPot(open), "凍らない売り手"); Eq(6, b.SeaPot(fr), "買い手（凍った売り手の 4 は入らない）");
            Assert.Equal((1.0, 0.0, 0.0), (ice.LastTradeThrottle, open.LastTradeThrottle, fr.LastTradeThrottle));
        }
    }

    [Fact]
    public void H3_冬で止めた助走の後の船は凍る港の荷を含む目標で解かれる()
    {
        var sim = World5(1789); sim.StartWarmup(null, 2); var w = sim.Nations.First(n => n.World.Regions.Any(r => r.Name == "サンクトペテルブルク")).World;
        double ice = w.Regions.Where(r => r.LastPortFrozen).Sum(r => r.LastTradePotential), all = w.Regions.Sum(r => Math.Max(0, r.LastTradePotential));
        Assert.True(ice > 0.01 * all && all > 0, $"凍る港の州の海の潜在量 {ice}・全ての州 {all}");
        Assert.All(w.Regions.Where(r => r.LastPortFrozen), r => Assert.Equal(0.0, r.LastPortThroughput));
        Eq(1.0, w.ShipCapacity / SeaBoard.SailTime(w), "開幕の船腹÷目標（帆船だけ＝時間の和）");
    }

    /// <summary>助走の冬：どちらの港も凍った国内の荷は、両側に 1 度ずつ立つ（春の荷の両端）。</summary>
    [Fact]
    public void H2c_助走でどちらの港も凍った荷は両側に立つ()
    {
        var b = Make(1e12, "ロシア"); foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = true; ClearingScopeTests.SetCalendar(b.Sim, 1801, 1); b.Step();
        var ice = Ports(b, Uk).Where(r => r.LastPortFrozen).ToList(); Assert.True(ice.Count >= 2, "盤の前提：凍る港が 2 つ"); var (s, t) = (ice[0], ice[1]);
        double p = SeaOnly(b, s, t); Want(b, s, t, 10, p); b.Step();
        Eq(0, b.M(t).LastImport, "成約"); Eq(10, b.SeaPot(s), "売り手"); Eq(10, b.SeaPot(t), "買い手");
    }

    /// <summary>7 国の本物の荷・助走の冬・船は使い切れない数：凍った港の荷が立っていても、凍っていない州は全て律速率ちょうど 1（通らなかった荷 0）で、国の船の目標は通った荷の分だけ。</summary>
    [Fact]
    public void H3b_本物の荷でも凍った港の荷は相手の国の船の目標に入らない()
    {
        var sim = World5(1789); sim.StartWarmup(null, 2);
        foreach (var n in sim.Nations) { n.World.WarmupFrozen = true; n.World.ShipCapacity = 1e15; }
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true); var all = sim.Nations.SelectMany(n => n.World.Regions).ToList(); var ice = all.Where(r => r.LastPortFrozen).ToList();
        Assert.True(ice.Sum(r => r.LastTradePotential) > 0 && all.Except(ice).Sum(r => r.LastTradePotential) > 0, "対照：凍った港の荷と、通った荷が在る");
        Assert.All(all, r => Assert.Equal(1.0, r.LastTradeThrottle)); Assert.All(ice, r => Assert.Equal(0.0, r.LastPortThroughput));
    }

    // ───────── D 陸の潜在量と陸の運び ─────────

    [Fact]
    public void D_海の荷の内陸の端は陸を通り港の端は通らない_運びは実のkm()
    {
        foreach (bool port in new[] { false, true })
        {
            var b = Make(); var s = Ports(b, Uk)[0]; var inl = Inland(b, Fr); var l = LandOnly(inl[0]); var t = port ? Ports(b, Fr)[0] : inl.Skip(1).First(r => r.PortLandKm > 1.0);
            b.Step(); double legKm = port ? 0 : t.PortLandKm;
            b.Sell(s, t, 1.2, 50, false); b.Sell(l, t, 1.4, 1000, true); b.Buy(t, 2.0, 80); b.Step();
            Eq(50, b.SeaPot(t), "買い手の海"); Eq(port ? 30 : 80, b.LandPot(t), "買い手の陸"); Eq(50, b.SeaPot(s), "売り手の港の海"); Eq(0, b.LandPot(s), "売り手の港の陸"); Eq(30, b.LandPot(l), "陸の売り手");
            var a = Climate.CityCoord(l.Name); var c = Climate.CityCoord(t.Name); double road = PathGraph.LandDistanceKm(a.Lat, a.Lon, c.Lat, c.Lon);
            Eq(30 * road / 2, l.LastLandHaul / b.W, "陸の売り手の運び（道の km の半分）"); Eq(30 * road / 2 + 50 * legKm, t.LastLandHaul / b.W, "買い手の運び（道の半分＋使った港まで）"); Eq(0, s.LastLandHaul, "港の端の運び");
        }
    }

    [Fact]
    public void D2_借りた外国の港を使う州の陸の脚はその港までのkm()
    {
        var b = Make(); var s = Ports(b, Uk)[0]; var t = Inland(b, Fr).First(r => r.PortLandKm > 1.0);
        var other = Ports(b, Uk)[1]; t.TransitPortName = other.Name; t.TransitLandKm = 321.0; b.Step();
        Assert.Equal(other.Name, t.LastTransitPortName);
        b.Sell(s, t, 1.2, 50, false); b.Buy(t, 2.0, 50); b.Step();
        Eq(50 * 321.0, t.LastLandHaul / b.W, "使った港（借りた外国の港）までの km");
    }

    // ───────── E 目標 ─────────

    [Fact]
    public void E_船の目標は海の荷だけ_線路の目標は陸の荷だけ()
    {
        var w = Make().Sim.Nations[Fr].World; var c = w.Coef;
        foreach (var r in w.Regions) { r.LastTradePotential = 0; r.LastLandPotential = 0; }
        w.Regions[0].LastTradePotential = 150; w.Regions[1].LastTradePotential = 50; w.Regions[2].LastTradePotential = -7;
        w.Regions[0].LastLandPotential = 30; w.Regions[2].LastLandPotential = 50; w.Regions[1].LastLandPotential = -9;
        Assert.Equal(200.0, Transport.Target(w, c), 9); Assert.Equal(80.0, Transport.RailTarget(w), 9);
        foreach (var r in w.Regions) r.LastTradePotential = 0;
        Assert.Equal(0.0, Transport.Target(w, c)); Assert.Equal(80.0, Transport.RailTarget(w), 9);   // 陸の荷だけの国
    }

    // ───────── F 機関車の必要性 ─────────

    private static void Terr(Region r, Terrain t) => typeof(Region).GetProperty(nameof(Region.Terrain))!.SetValue(r, t);
    private static World Costs(params (Terrain T, double Pot, double Km, bool Port)[] rs)
    {
        var w = Make().Sim.Nations[Fr].World; var c = w.Coef;
        foreach (var r in w.Regions) { r.LastTradePotential = 1e6; r.LastLandPotential = 0; r.LastLandHaul = 0; }   // 海の潜在量は読まない
        for (int i = 0; i < rs.Length; i++) { var r = w.Regions[i]; Terr(r, rs[i].T); r.IsPort = rs[i].Port; r.LastLandPotential = rs[i].Pot; r.LastLandHaul = rs[i].Pot * rs[i].Km; }
        c.TransportMargin = 0.18; c.TerrainWaterMajorCost = 0.15; c.TerrainWaterMinorCost = 0.4; Assert.Equal(0.25, c.RailCostFraction); Assert.Equal(0.02, c.TransportDecay); Assert.Equal(30.0, c.TransportCapPerUnit);
        return w;
    }
    // 資本 0.004＝0.02×(線路 6＋機関車 6)÷(2×30)
    private static double Need(World w)
    {
        var (h, r) = Discovery.LandFreightCosts(w, 6.0, 6.0);
        double s = h > 0 && r > 0 && h / r > 1 ? Math.Log(h / r) : 0;
        return 70 * s / (s + 0.4);
    }

    [Fact]
    public void F_必要性は馬の費用の和と線路の費用の和の比_短い脚の州が国を決めない()
    {
        // 大きな水路の州（潜在量 90・脚 5 km）と平地の州（10・500 km）。馬＝0.18×12÷10000×(0.15×450＋1×5000)＝0.01458＋1.08、線路＝0.25×馬＋0.004×100
        var w = Costs((Terrain.WaterMajor, 90, 5, false), (Terrain.Plain, 10, 500, false));
        var (h, r) = Discovery.LandFreightCosts(w, 6.0, 6.0);
        Assert.Equal(1.09458, h, 9); Assert.Equal(0.25 * 1.09458 + 0.4, r, 9); Assert.InRange(Need(w), 38.3, 38.5);
        // 港の州だけの国でも、陸の荷があれば正
        var p = Costs((Terrain.Plain, 10, 500, true)); var (hp, rp) = Discovery.LandFreightCosts(p, 6.0, 6.0);
        Assert.Equal(1.08, hp, 9); Assert.Equal(0.25 * 1.08 + 0.04, rp, 9); Assert.InRange(Need(p), 52.9, 53.1);   // 比 0.28704・ln 1.2481 → 70×1.2481÷1.6481
        // 比 1 以上は 0：脚 1 km なら馬 0.00216・線路 0.00054＋0.04
        Assert.Equal(0.0, Need(Costs((Terrain.Plain, 10, 1, false))));
        // 陸の荷が無い国・線路の費用が作れない国
        Assert.True(Discovery.LandFreightCosts(Costs(), 6.0, 6.0).Horse < 0); Assert.True(Discovery.LandFreightCosts(w, -1.0, 6.0).Horse < 0);
        Assert.Equal(49.5, 70 * Math.Log(1 / 0.38) / (Math.Log(1 / 0.38) + 0.4), 1);
    }

    [Fact]
    public void F3_判定の点数の機関車の必要性は上の2つの和の比から出る()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true }; sim.StepQuarter();
        var w = sim.Nations[Fr].World; int loco = Array.FindIndex(Catalog.Discoveries, d => d.Replaces == Catalog.LandFreight);
        double[] px = (double[])Catalog.RefPrices.Clone();
        double N() => Discovery.Evaluate(w, new Discovery.WorldView(null, null, Discovery.WorldMarket.Flat(px)), w.Coef, includeKnown: true, realPrice: px)[loco].Need;
        foreach (var r in w.Regions) { r.LastTradePotential = 1e6; r.LastTradeThrottle = 0.01; r.LastLandPotential = 0; r.LastLandHaul = 0; }
        Assert.Equal(0.0, N());   // 海の荷がどれほど詰まっていても、陸の荷が無ければ 0
        foreach (var r in w.Regions) { r.LastLandPotential = 1; r.LastLandHaul = 1e7; }   // 脚が長ければ資本は消える＝比は線路の費用の比だけ
        double far = N(); foreach (var r in w.Regions) r.LastLandHaul = 1e3; double near = N();
        Assert.True(far > near && near > 0, $"脚が長いほど必要性が高い：{far}・{near}");
        foreach (var r in w.Regions) Terr(r, Terrain.Plain); foreach (var r in w.Regions) r.LastLandHaul = 1e12;
        Assert.InRange(N(), 54.3, 54.4);   // 平地で比 0.25＝ln 4＝1.3863 → 70×1.3863÷1.7863
    }

    // ───────── G 多国の盤 ─────────

    private static MultiNationSim World5(ulong seed)
    {
        string[] names = ["イギリス", "フランス", "プロイセン", "ロシア", "オーストリア", "スペイン", "ポルトガル"];
        return new MultiNationSim(names.Select(WorldData.ByName).ToArray(), seed: seed, agentFactory: _ => new UtilityAgent()) { DiplomacyFrozen = true };
    }
    internal static List<long> Run(ulong seed, bool lazyOff, string? tables, Action<MultiNationSim, int>? after = null, Action<MultiNationSim>? before = null)   // before＝四半期の前に船を置く（既定は奇数の四半期に 0.3 倍）
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_lf_" + Guid.NewGuid().ToString("N"));
        InternationalMarket.LazyFillOff = lazyOff; if (tables is not null) Instruments.Configure(dir, tables);
        try
        {
            var sim = World5(seed); var d = new List<long>(); void A(double v) => d.Add(BitConverter.DoubleToInt64Bits(v));
            for (int q = 0; q < 6; q++)
            {
                if (before is not null) before(sim); else foreach (var n in sim.Nations) if (q % 2 == 1) n.World.ShipCapacity *= 0.3;   // 海を足りなくする
                sim.StepQuarter(); after?.Invoke(sim, q); if (tables is not null) Instruments.Quarter(sim, seed, q);
                foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
                    { A(r.LastTradePotential); A(r.LastSeaHaul); A(r.LastLandPotential); A(r.LastLandHaul); A(r.LastTradeThrottle); foreach (var m in r.Markets) { A(m.Price); A(m.Stock); A(m.LastImport); A(m.LastExport); } }
            }
            if (tables is not null) Instruments.Close(sim);
            return d;
        }
        finally { InternationalMarket.LazyFillOff = false; if (tables is not null) { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } } }
    }

    [Fact]
    public void G1_充填の後回しと計器の有無で成約も値段も潜在量もビットで同じ()
    {
        var a = Run(1789, false, null);
        Assert.Equal(a, Run(1789, true, null));
        Assert.Equal(a, Run(1789, false, "*"));
    }

    [Fact]
    public void G2_計器が成約から足した海と陸の荷は本体の残りと潜在量に合う()
    {
        double landZero = 0, toLand = 0, cutS = 0, cutB = 0, sea = 0, land = 0; int rows = 0;
        Run(1789, false, "capskip_s", (sim, q) =>
        {
            foreach (var n in sim.Nations)
            {
                var k = Instruments.CapskipPeek(n.World); Assert.NotNull(k); rows++; string at = $"{n.World.SelfPower!.Name}・{q}";
                Assert.True(k![Instruments.CkCapOver] <= 1e-9, $"{at}：海の成約が容量を超えた {k[Instruments.CkCapOver]}");
                Assert.True(k[Instruments.CkLeftErr] <= 1e-9, $"{at}：海の残り≠容量−和 {k[Instruments.CkLeftErr]}");
                Assert.True(k[Instruments.CkLandErr] <= 1e-9, $"{at}：陸の潜在量 {k[Instruments.CkLandErr]}");
                Assert.True(k[Instruments.CkHaulErr] <= 1e-9, $"{at}：陸の運び {k[Instruments.CkHaulErr]}");
                Assert.True(k[Instruments.CkSeaShort] <= 1e-9, $"{at}：海の潜在量が海の成約より小さい {k[Instruments.CkSeaShort]}");
                Assert.Equal(0.0, k[Instruments.CkNoRoom]);
                landZero += k[Instruments.CkLandSeaZero]; toLand += k[Instruments.CkToLandW]; cutS += k[Instruments.CkCutSeller]; cutB += k[Instruments.CkCutBuyer]; sea += k[Instruments.CkSeaW]; land += k[Instruments.CkLandW];
                Eq(SeaBoard.SailTime(n.World), Transport.Target(n.World, n.World.Coef), at + "：船の目標"); Assert.Equal(0.0, n.World.ShipSteamShare.Value);
                Assert.True(k[Instruments.CkSeaHaulErr] <= 1e-9, $"{at}：海の運び {k[Instruments.CkSeaHaulErr]}");
                Eq(n.World.Regions.Sum(r => Math.Max(0, r.LastLandPotential)), Transport.RailTarget(n.World), at + "：線路の目標");
            }
        });
        Assert.True(rows == 42 && sea > 0 && land > 0, $"対照：行 {rows}・海 {sea}・陸 {land}");
        Assert.True(landZero > 0, "対照：海の残りの無い州の陸の成約が無い"); Assert.True(toLand > 0, "対照：海から陸へ替えた荷が無い"); Assert.True(cutS > 0 && cutB > 0, $"対照：通らなかった海の荷が無い {cutS}・{cutB}");
    }

    [Fact]
    public void G3_海と陸の荷の欄はセーブに載り割譲と建国で州と一緒に移る()
    {
        var sim = World5(7); sim.StepQuarter(); double k = 0;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) { r.LastTradePotential = ++k; r.LastLandPotential = 1000 + k; r.LastLandHaul = 1e6 + k; r.LastSeaHaul = 1e7 + k; }
        var bytes = new System.IO.MemoryStream(); SaveGame.Save(sim, bytes); bytes.Position = 0; var back = SaveGame.Load(bytes);
        for (int i = 0; i < sim.Nations.Count; i++) for (int j = 0; j < sim.Nations[i].World.Regions.Count; j++)
            { var a = sim.Nations[i].World.Regions[j]; var b = back.Nations[i].World.Regions[j]; Assert.Equal((a.LastTradePotential, a.LastSeaHaul, a.LastLandPotential, a.LastLandHaul), (b.LastTradePotential, b.LastSeaHaul, b.LastLandPotential, b.LastLandHaul)); }
        var from = sim.Nations[Fr].World; var x = from.Regions.First(r => r.Id != 0 && r.LastLandPotential > 0); var v = (x.LastTradePotential, x.LastSeaHaul, x.LastLandPotential, x.LastLandHaul); double before = Transport.RailTarget(from), toBefore = Transport.RailTarget(sim.Nations[Uk].World);
        Territory.TransferRegion(from, sim.Nations[Uk].World, x, Territory.Rehoming.Ceded);
        Assert.Equal(v, (x.LastTradePotential, x.LastSeaHaul, x.LastLandPotential, x.LastLandHaul));
        Eq(before - v.LastLandPotential, Transport.RailTarget(from), "渡した国の線路の目標"); Eq(toBefore + v.LastLandPotential, Transport.RailTarget(sim.Nations[Uk].World), "受けた国の線路の目標");
        var y = from.Regions.First(r => r.Id != 0); var vy = (y.LastLandPotential, y.LastLandHaul); Territory.TransferRegion(from, null, y, Territory.Rehoming.Sovereign); Assert.Equal(vy, (y.LastLandPotential, y.LastLandHaul));
    }
}
