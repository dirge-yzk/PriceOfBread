using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 船の買い（Transport.BuyShips）：投資家の居る州の商人が、同じ国の一番安い造船の州から船を買う機構の試験。事前登録 measurements/fx_shipbuy_20261229_prereg.txt の S1〜S9。
/// 盤面は試験の中で置く：フランス 1 国・助走なし・船の財の在庫と流れは全ての州で 0・買い手は選んだ港の州だけ・国の欲しい量は船の容量 0 と目標 2000 で 10 単位（2000×0.15÷30）。
/// 期待は盤に置いた数と設計の式から手で書く（Transport の関数から作らない）。
/// </summary>
public class ShipBuyNationTests
{
    private const int Sail = Catalog.SailingShipId, Steam = Catalog.SteamshipId, Coal = Catalog.CoalId;
    private const double Cap = 30.0, SteamCap = 75.0, Want = 10.0;   // 盤の係数と同じかを Board が確かめる

    /// <summary>買い手 buyers 州（港・番号の小さい順の頭）と、残りの港 rest・内陸の州 inland。買い手の外の州は投資家を外す。</summary>
    private static (Simulation N, World W, Coefficients C, Region[] Buyers, Region[] Others, Region[] Inland) Board(int buyers = 2, bool steamKnown = false)
    {
        var n = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0];
        var w = n.World; var c = w.Coef;
        Assert.Equal(Cap, c.TransportCapPerUnit); Assert.Equal(SteamCap, c.TransportCapPerUnit * c.ShipTier2CapMult);
        Assert.Equal(0.15, c.TransportBuildRate); Assert.Equal(0.02, c.TransportDecay); Assert.Equal(0.0016, c.ShipFuelRate);
        foreach (var r in w.Regions)
        {
            foreach (int g in new[] { Sail, Steam }) { var m = r.Markets[g]; m.Stock = 0; m.LastProduced = 0; m.LastImport = 0; m.LastDemand = 0; m.Price = 1.0; }
            r.Markets[Coal].Price = 0.5; r.Markets[Coal].Stock = 0; r.Markets[Catalog.CrudeOilId].LastProduced = 0;   // 燃料は石炭だけ
            r.LastTradePotential = 0; r.LastLandPotential = 0; r.RailTrack = 0;
        }
        w.ShipCapacity = 0; w.ShipSteamShare = new Share(0); w.ColonialShipBurden = 0;
        w.Discovered[Catalog.DiscoveryRowOf(Steam, "")] = steamKnown;
        foreach (var r in w.Regions) r.Discovered = w.Discovered;
        var ports = w.Regions.Where(r => r.IsPort && r.InvestorPopIndex >= 0 && r.MerchantPopIndex >= 0).OrderBy(r => r.Id).ToArray();
        Assert.True(ports.Length >= buyers + 2, $"前提：商人と投資家の居る港の州が足りない（{ports.Length}）");
        var b = ports[..buyers]; var rest = ports[buyers..];
        var inland = w.Regions.Where(r => !r.IsPort && r.PortLandKm > 0).OrderBy(r => r.Id).ToArray();
        foreach (var r in w.Regions) if (!b.Contains(r)) r.InvestorPopIndex = -1;
        foreach (var r in b) r.Pops[r.MerchantPopIndex].SetSavings(1e9);
        b[0].LastTradePotential = 2000;   // 国の目標 2000（負担 0）
        return (n, w, c, b, rest, inland);
    }

    private static void Put(Region r, int g, double stock, double price) { r.Markets[g].Stock = stock; r.Markets[g].Price = price; }
    private static double Merchant(Region r) => r.Pops[r.MerchantPopIndex].Savings.Value;
    private static double Money(World w) { double t = w.Treasury.Value; foreach (var r in w.Regions) foreach (var p in r.Pops) t += p.Savings.Value; return t; }
    private static void Near(double expect, double actual, string what, double tol = 1e-9)
        => Assert.True(Math.Abs(actual - expect) <= tol * Math.Max(1.0, Math.Abs(expect)), $"{what}：{actual:R}（期待 {expect:R}）");

    /// <summary>S1：在庫が他の州にだけあっても、国の欲しい量 10 の全部が買え、売り上げは売り手の州へ入る（自分の州の在庫だけなら 5）。</summary>
    [Fact]
    public void S1_他の州の在庫で欲しい量が全部買える()
    {
        var (_, w, c, b, _, _) = Board();
        var (a, s) = (b[0], b[1]);
        Put(s, Sail, 100, 1.0);
        double m0 = Money(w), sa0 = a.SumSavings().Value, ss0 = s.SumSavings().Value + w.Treasury.Value;
        Transport.Step(w, c);
        Near(Want * Cap, w.ShipCapacity, "船の容量");
        Near(100 - Want, s.Markets[Sail].Stock, "売り手の州の在庫");
        Near(-Want / 2, a.SumSavings().Value - sa0, "買い手の州の貯蓄の動き", 1e-6);
        Near(Want / 2, s.SumSavings().Value + w.Treasury.Value - ss0, "売り手の州と国庫の受け取り（自分の割り前の代金を除く）", 1e-6);
        Near(m0, Money(w), "お金の和", 1e-12);
        Near(Want, s.Markets[Sail].LastDemand, "売り手の州の需要（買えた分）");
        Assert.Equal(0.0, a.Markets[Sail].LastDemand);   // 買い切れたので買い手の州には残らない
    }

    /// <summary>S2：自分の州に在庫があっても、1 割安い他の州から先に買う。</summary>
    [Fact]
    public void S2_安い他の州から先に買う()
    {
        var (_, w, c, b, _, _) = Board();
        Put(b[0], Sail, 100, 1.0); Put(b[1], Sail, 7, 0.9);
        Transport.Step(w, c);
        Near(0, b[1].Markets[Sail].Stock, "安い州の在庫");
        Near(100 - (Want - 7), b[0].Markets[Sail].Stock, "高い州の在庫（安い州で足りない分だけ減る）");
        Near(Want * Cap, w.ShipCapacity, "船の容量");
    }

    /// <summary>S3：汽船の在庫が他の州にだけあっても、1 容量あたり（値段÷75＋燃料）が帆船（値段÷30）より安ければ汽船を買う。高ければ帆船を買う。</summary>
    [Fact]
    public void S3_他の州の汽船を一容量あたりで比べて買う()
    {
        double fuel = 0.0016 * 0.5 / 0.02;   // 石炭 0.5
        foreach (double sailPx in new[] { 30 * (1.0 / 75 + fuel) * 1.1, 30 * (1.0 / 75 + fuel) * 0.9 })
        {
            var (_, w, c, b, _, _) = Board(steamKnown: true);
            Put(b[0], Sail, 100, sailPx); Put(b[1], Steam, 100, 1.0);
            Transport.Step(w, c);
            bool steam = sailPx > 30 * (1.0 / 75 + fuel);
            Near(Want * Cap, w.ShipCapacity, "船の容量");
            Near(steam ? 100 - Want * Cap / SteamCap : 100, b[1].Markets[Steam].Stock, "汽船の在庫");
            Near(steam ? 100 : 100 - Want, b[0].Markets[Sail].Stock, "帆船の在庫");
            Assert.Equal(steam ? 1.0 : 0.0, w.ShipSteamShare.Value);
        }
    }

    /// <summary>S4：在庫と貯蓄が足りず、帆船と汽船が混ざる盤で、州の並びを逆にしても結果は全ビット同じ。</summary>
    [Fact]
    public void S4_州の並びを逆にしても全ビット同じ()
    {
        SortedDictionary<string, long> Run(bool reverse)
        {
            var (_, w, c, b, rest, _) = Board(buyers: 3, steamKnown: true);
            Put(b[0], Sail, 1.7, 3.1); Put(b[2], Sail, 2.3, 2.9); Put(rest[0], Sail, 0.9, 2.9); Put(rest[1], Steam, 0.7, 2.7);
            b[0].Pops[b[0].MerchantPopIndex].SetSavings(4.3); b[1].Pops[b[1].MerchantPopIndex].SetSavings(7.7);
            foreach (var r in w.Regions) r.Markets[Coal].Price = (r.Id + 1) / 13.0 * (r.Id % 4 == 1 ? 1000.0 : 1.0);   // 桁をばらす＝足す順を変えると平均の最後の桁が変わる並び
            if (reverse) w.Regions.Reverse();
            double fuel = Transport.ShipFuelCost(w, c);   // 国で 1 つの燃料の費用（州ごとに違う石炭の値段の平均）
            Transport.Step(w, c);
            var d = new SortedDictionary<string, long>(StringComparer.Ordinal);
            void Add(string k, double v) => d.Add(k, BitConverter.DoubleToInt64Bits(v));
            Add("燃料の費用", fuel); Add("容量", w.ShipCapacity); Add("汽船の割合", w.ShipSteamShare.Value); Add("国庫", w.Treasury.Value);
            foreach (var r in w.Regions)
            {
                foreach (int g in new[] { Sail, Steam, Coal }) { Add($"{r.Name} 在庫 {g}", r.Markets[g].Stock); Add($"{r.Name} 需要 {g}", r.Markets[g].LastDemand); }
                for (int p = 0; p < r.Pops.Count; p++) Add($"{r.Name} 貯蓄 {p}", r.Pops[p].Savings.Value);
            }
            Assert.True(w.ShipSteamShare.Value > 0 && w.ShipSteamShare.Value < 1, "前提：帆船と汽船の両方を買っている");
            Assert.True(b.Any(r => r.Markets[Sail].LastDemand + r.Markets[Steam].LastDemand > 0), "前提：買い切れない残りがある");
            return d;
        }
        var x = Run(false); var y = Run(true);
        Assert.Equal(x.Keys, y.Keys);
        foreach (var kv in x) Assert.True(kv.Value == y[kv.Key], $"{kv.Key}：{BitConverter.Int64BitsToDouble(kv.Value):R} と {BitConverter.Int64BitsToDouble(y[kv.Key]):R}");
    }

    /// <summary>S5：内陸の州の船は、港までの陸の運賃（荷の値段×0.10×距離×陸の倍率÷1 万 km）が乗る。払いの和＝売り上げ＋運賃・お金の和は動かない・運賃は国の商人へ。</summary>
    [Fact]
    public void S5_払いの和は売り上げと港までの運賃の和()
    {
        var (_, w, c, b, rest, inland) = Board();
        var s = inland[0]; const double px = 2.0;
        Put(s, Sail, 100, px);
        int ti = (int)s.Terrain;
        double horse = s.Terrain == Terrain.WaterMajor ? c.TerrainWaterMajorCost : s.Terrain == Terrain.WaterMinor ? c.TerrainWaterMinorCost : c.TerrainHorseCost[ti];   // 線路 0＝馬の費用だけ
        double fr = c.FreightRatePer10Mm * s.PortLandKm * horse * c.LandSeaCostRatio / Diplomacy.DistanceNormKm;
        Assert.True(fr > 0.001, $"前提：運賃の率 {fr} が小さすぎる");
        foreach (var r in b) { r.Pops[r.InvestorPopIndex].SetSavings(1e6); r.MerchantPopIndex = -1; }   // 払い手を投資家に（運賃の受け手の商人と分ける）
        double m0 = Money(w), p0 = b.Sum(r => r.Pops[r.InvestorPopIndex].Savings.Value), h0 = rest.Sum(Merchant), i0 = s.SumSavings().Value + w.Treasury.Value;
        Transport.Step(w, c);
        double paid = p0 - b.Sum(r => r.Pops[r.InvestorPopIndex].Savings.Value), haul = rest.Sum(Merchant) - h0;
        Near(Want * Cap, w.ShipCapacity, "船の容量");
        Near(Want * px * (1 + fr), paid, "払いの和", 1e-6);
        Near(m0, Money(w), "お金の和", 1e-12);
        Assert.True(haul > 0 && haul <= Want * px * fr * (1 + 1e-6), $"他の州の商人の受け取り {haul:R}（運賃 {Want * px * fr:R}）");
        Assert.True(s.SumSavings().Value + w.Treasury.Value - i0 >= Want * px * (1 - 1e-6), "売り手の州と国庫の受け取りが売り上げに足りない");
        // 運賃の分だけ高い港の州より後・運賃を足しても安ければ先
        foreach (double k in new[] { 0.5, 1.5 })
        {
            var (_, w2, c2, b2, rest2, in2) = Board();
            Put(in2[0], Sail, 100, px); Put(rest2[0], Sail, 100, px * (1 + k * fr));
            Transport.Step(w2, c2);
            Near(k < 1 ? 100 : 100 - Want, in2[0].Markets[Sail].Stock, $"内陸の州の在庫（港の州の値段が運賃の {k} 倍だけ高い）");
        }
    }

    /// <summary>S6：汽船の方が安く、国中で船の在庫が 0・流れだけあるとき、残りの需要は汽船だけに〈残りの容量÷75〉立つ。汽船の流れも無ければ帆船に〈残りの容量÷30〉立つ。</summary>
    [Fact]
    public void S6_残りの需要は一容量あたりで安い一つの財だけに記す()
    {
        foreach (bool flow in new[] { true, false })
        {
            var (_, w, c, b, rest, _) = Board(steamKnown: true);
            foreach (var r in w.Regions) r.Markets[Sail].Price = 100.0;
            rest[0].Markets[Sail].LastProduced = 1;
            if (flow) rest[1].Markets[Steam].LastProduced = 1;
            Transport.Step(w, c);
            Assert.Equal(0.0, w.ShipCapacity);
            foreach (var r in b)
            {
                Near(flow ? Want / 2 * Cap / SteamCap : 0, r.Markets[Steam].LastDemand, $"{r.Name} の汽船の需要");
                Near(flow ? 0 : Want / 2, r.Markets[Sail].LastDemand, $"{r.Name} の帆船の需要");
            }
        }
    }

    /// <summary>S6 の端：払える分だけを需要に記す（貯蓄 3・値段 2 なら 1.5 単位）。</summary>
    [Fact]
    public void S6b_払えない残りは需要に記さない()
    {
        var (_, w, c, b, _, _) = Board();
        foreach (var r in b) r.Markets[Sail].Price = 2.0;
        b[0].Pops[b[0].MerchantPopIndex].SetSavings(3.0);
        Transport.Step(w, c);
        Near(1.5, b[0].Markets[Sail].LastDemand, "貯蓄の足りない州の需要");
        Near(Want / 2, b[1].Markets[Sail].LastDemand, "貯蓄の足りる州の需要");
    }

    /// <summary>S7：石炭の値段だけが違う 2 州に同じ値段の汽船。売り手の順は州の番号の順のままで、石炭の値段を入れ替えても結果は同じ＝炭鉱の州の汽船だけが安く見えない。</summary>
    [Fact]
    public void S7_売り手の順は売り手の州の石炭の値段に依らない()
    {
        foreach (bool swap in new[] { false, true })
        {
            var (_, w, c, b, rest, _) = Board(steamKnown: true);
            foreach (var r in w.Regions) r.Markets[Sail].Price = 1000.0;
            Put(rest[0], Steam, 3, 1.0); Put(rest[1], Steam, 3, 1.0);
            rest[0].Markets[Coal].Price = swap ? 0.1 : 2.0; rest[1].Markets[Coal].Price = swap ? 2.0 : 0.1;
            Transport.Step(w, c);
            Near(0, rest[0].Markets[Steam].Stock, "番号の小さい州の在庫（先に売れる）");
            Near(3 - (Want * Cap / SteamCap - 3), rest[1].Markets[Steam].Stock, "番号の大きい州の在庫");
        }
    }

    /// <summary>S8：一番安い州の在庫 3 に、貯蓄 1 の買い手（1 単位）と豊かな買い手（5 単位）が来る。同じ比（3÷6）で分け、残りは次に安い州（値段 2）から買う。</summary>
    [Fact]
    public void S8_足りない在庫は同じ比で分け_残りは次に安い州から買う()
    {
        var (_, w, c, b, rest, _) = Board();
        Put(rest[0], Sail, 3, 1.0); Put(rest[1], Sail, 100, 2.0);
        var (poor, rich) = (b[0], b[1]);
        poor.Pops[poor.MerchantPopIndex].SetSavings(1.0);
        double r0 = Merchant(rich);
        Transport.Step(w, c);
        Near(0, rest[0].Markets[Sail].Stock, "安い州の在庫");
        Near(0, Merchant(poor), "貯蓄 1 の買い手の残り");
        Near(2.5 * 1.0 + 2.5 * 2.0, r0 - Merchant(rich), "豊かな買い手の払い", 1e-6);   // 5×(3÷6)＝2.5 単位を値段 1 で、残り 2.5 単位を値段 2 で
        Near(100 - 0.25 - 2.5, rest[1].Markets[Sail].Stock, "次に安い州の在庫");         // 貯蓄 1 の買い手は 0.5 単位の後、残り 0.5 で 0.25 単位
        Near((0.5 + 0.25 + 5.0) * Cap, w.ShipCapacity, "船の容量");
        Assert.Equal(0.0, rich.Markets[Sail].LastDemand);
        Near(0, poor.Markets[Sail].LastDemand, "払えない買い手の需要");
    }

    /// <summary>S9：海へ出る港の無い州には開幕の船の在庫を置かず、国の合計は残りの州へ均等に置く。次の月の歩で容量は動かず、その州の在庫は売り手に入らない。</summary>
    [Fact]
    public void S9_港の無い州を除いても開幕の合計は同じで次の月に容量が動かない()
    {
        var (n, w, c, b, _, inland) = Board(buyers: 3);
        var x = b[2]; x.IsPort = false; x.NearestPortName = ""; x.TransitPortName = ""; x.TransitPort2Name = ""; x.LastTransitPortName = "";
        Put(x, Sail, 50, 0.01);   // 国で一番安いが、船は海へ出られない
        n.SolveOpeningTransport();
        double keep = 0.02 * 2000 / Cap;   // 目標で沈む分÷1 単位の容量
        Near(2000, w.ShipCapacity, "開幕の容量");
        Near(50, x.Markets[Sail].Stock, "港の無い州の在庫（触らない）");
        foreach (var r in b[..2]) Near(keep / 2 * c.TargetStockBuffer, r.Markets[Sail].Stock, $"{r.Name} の開幕の在庫");
        Transport.Step(w, c);
        Near(2000, w.ShipCapacity, "次の月の容量");
        Near(50, x.Markets[Sail].Stock, "港の無い州の在庫（売り手に入らない）");
    }
}
