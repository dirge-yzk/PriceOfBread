using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 商船の注文（Transport.PlanShips）と買い（Transport.BuyShips）：国の欲しい船を 1 つの数で出し、財と州の市場の注文に割り、州の月で届いた分を国の商人の全員で払う。事前登録 measurements/fx_shipmarket_20261230_prereg.txt・設計の表 A2〜A9・A12〜A15。
/// 盤面は試験の中で置く：フランス 1 国・助走なし・船の財の在庫と流れと造船所の能力は全ての州で 0・投資家は選んだ港の州だけ・貯蓄を持つ商人も選んだ港の州だけ。欲しい量は船の容量 0 と目標で決まる（目標 2000×0.15÷30＝10 隻）。
/// 期待は盤に置いた数と設計の式から手で書く（Transport の関数から作らない）。月は SeaBoard.Month（商船だけが市場に来る月）。
/// </summary>
public class ShipBuyNationTests
{
    private const int Sail = Catalog.SailingShipId, Steam = Catalog.SteamshipId, Coal = Catalog.CoalId;
    private const double Cap = 30.0, SteamCap = 75.0, Want = 10.0;   // 盤の係数と同じかを Board が確かめる

    /// <summary>投資家の居る港 buyers 州（番号の小さい順の頭）と、残りの港 rest・内陸の州 inland。want＝国の欲しい帆船の隻数。</summary>
    internal static (Simulation N, World W, Coefficients C, Region[] Buyers, Region[] Others, Region[] Inland) Board(int buyers = 2, bool steamKnown = false, double want = Want)
    {
        var n = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0];
        var w = n.World; var c = w.Coef;
        SeaBoard.WeightCoal(c);   // 重さの盤：帆船 1 隻の船の力 30・汽船 75・汽船 1 隻の月の石炭 0.12（船の力 1 あたり 0.0016）
        Assert.Equal(Cap, c.ShipLoadPerUnit); Assert.Equal(0.15, c.TransportBuildRate); Assert.Equal(0.02, c.TransportDecay);
        w.ShipCapacity = 0; w.ShipSteamShare = new Share(0);
        w.Discovered[Catalog.DiscoveryRowOf(Steam, "")] = steamKnown;
        foreach (var r in w.Regions)
        {
            r.Discovered = w.Discovered;
            foreach (int g in new[] { Sail, Steam }) { var m = r.Markets[g]; m.Stock = 0; m.LastProduced = 0; m.LastImport = 0; m.LastDemand = 0; m.Price = 1.0; }
            foreach (var p in r.Producers) if (p.GoodId is Sail or Steam) p.Capacity = 0;
            r.Markets[Coal].Price = 0.5; r.Markets[Coal].Stock = 0; r.Markets[Catalog.CrudeOilId].LastProduced = 0;   // 燃料は石炭だけ
            SeaBoard.Pot(r, 0); r.LastLandPotential = 0; r.RailTrack = 0;
        }
        var ports = w.Regions.Where(r => r.IsPort && r.InvestorPopIndex >= 0 && r.MerchantPopIndex >= 0).OrderBy(r => r.Id).ToArray();
        Assert.True(ports.Length >= buyers + 2, $"前提：商人と投資家の居る港の州が足りない（{ports.Length}）");
        var b = ports[..buyers]; var rest = ports[buyers..];
        var inland = w.Regions.Where(r => !r.IsPort && r.PortLandKm > 0).OrderBy(r => r.Id).ToArray();
        foreach (var r in w.Regions)
        {
            if (!b.Contains(r)) { if (r.MerchantPopIndex < 0 && r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].SetSavings(0); r.InvestorPopIndex = -1; }
            if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(b.Contains(r) ? 1e9 : 0);
        }
        SeaBoard.Pot(b[0], want * Cap / 0.15);
        return (n, w, c, b, rest, inland);
    }

    internal static void Put(Region r, int g, double stock, double price) { r.Markets[g].Stock = stock; r.Markets[g].Price = price; }
    /// <summary>州の造船所の能力と、前の月の材料の届き。</summary>
    private static void Yard(Region r, int g, double capacity, double fill)
    {
        var y = r.Producers.Where(p => p.GoodId == g && Discovery.Gate(r, p) > 0).ToArray(); Assert.True(y.Length > 0, $"前提：{r.Name} に造船所の行が無い");
        foreach (var p in y) p.Capacity = 0; y[0].Capacity = capacity; y[0].LastInputFill = fill;
    }
    private static double Merchant(Region r) => r.Pops[r.MerchantPopIndex].Savings.Value;
    private static double Money(World w) { double t = w.Treasury.Value; foreach (var r in w.Regions) foreach (var p in r.Pops) t += p.Savings.Value; return t; }
    internal static void Near(double expect, double actual, string what, double tol = 1e-9)
        => Assert.True(Math.Abs(actual - expect) <= tol * Math.Max(1.0, Math.Abs(expect)), $"{what}：{actual:R}（期待 {expect:R}）");
    private static double Ask(Transport.ShipOrders? o, Coefficients c, Region r, int g) => o?.Of(r) is { } q ? q[Array.IndexOf(c.ShipGoodIds, g)] : 0.0;
    private static Transport.ShipOrders Plan(World w, Coefficients c) { var o = Transport.PlanShips(w, c, w.ShipCapacity); Assert.NotNull(o); return o!; }

    /// <summary>S1：在庫が 1 つの州にだけあれば、国の欲しい量 10 の全部がその州の注文になり、国の商人が貯蓄の比（1：1）で払い、売り上げは売り手の州へ入る。</summary>
    [Fact]
    public void S1_在庫の在る州で欲しい量が全部買える()
    {
        var (_, w, c, b, _, _) = Board();
        var (a, s) = (b[0], b[1]);
        Put(s, Sail, 100, 1.0);
        double m0 = Money(w), sa0 = a.SumSavings().Value, ss0 = s.SumSavings().Value + w.Treasury.Value;
        SeaBoard.Month(w, c);
        Near(Want * Cap, w.ShipCapacity, "船の容量");
        Near(100 - Want, s.Markets[Sail].Stock, "売り手の州の在庫");
        Near(-Want / 2, a.SumSavings().Value - sa0, "ほかの州の商人の払い", 1e-6);
        Near(Want / 2, s.SumSavings().Value + w.Treasury.Value - ss0, "売り手の州と国庫の受け取り（自分の割り前の代金を除く）", 1e-6);
        Near(m0, Money(w), "お金の和", 1e-12);
        Near(Want, s.Markets[Sail].LastDemand, "売り手の州の需要（1 度だけ）"); Near(Want, s.Markets[Sail].LastSold, "売り手の州の売れた量");
        Assert.Equal(0.0, a.Markets[Sail].LastDemand);
    }

    /// <summary>A2・A3：在庫 30・10・0 の 3 州。欲しい 20 → 15・5・0。欲しい 80 → 60・20・0（見込みを超えた分も同じ比）。</summary>
    [Theory]
    [InlineData(20, 15, 5)]
    [InlineData(80, 60, 20)]
    public void A2_A3_州への割りは在庫と作れる量の比(double want, double qa, double qb)
    {
        var (_, w, c, b, _, _) = Board(3, want: want);
        Put(b[0], Sail, 30, 1.0); Put(b[1], Sail, 10, 3.0);   // 値段は割りに効かない
        var o = Plan(w, c);
        Near(qa, Ask(o, c, b[0], Sail), "在庫 30 の州"); Near(qb, Ask(o, c, b[1], Sail), "在庫 10 の州"); Assert.Equal(0.0, Ask(o, c, b[2], Sail));
        Near(want * Cap, o.Asked, "注文の和（船の力）");
    }

    /// <summary>A4：在庫も造船所も無い国は、投資家が居て海へ出る港の在る州へ均等（8 隻を 4 州へ 2 ずつ）＝外国から買う合図。</summary>
    [Fact]
    public void A4_作る所の無い国は投資家の居る港の州へ均等()
    {
        var (_, w, c, b, rest, _) = Board(4, want: 8);
        var o = Plan(w, c);
        foreach (var r in b) Near(2, Ask(o, c, r, Sail), r.Name);
        Assert.Equal(4, o.Rows.Count); Assert.Equal(0.0, Ask(o, c, rest[0], Sail));
    }

    /// <summary>A5・A6：帆船の見込み 30・汽船 4（汽船が安い・1 隻＝帆船 2.5）。欲しい 20 → 汽船 4（帆船 10 隻分）・帆船 10。欲しい 60 → 残り 20 を 10：30 で上乗せ＝汽船 6・帆船 45。汽船の〈作れる量〉40 は財の分けに効かない。</summary>
    [Theory]
    [InlineData(20, 4, 10)]
    [InlineData(60, 6, 45)]
    public void A5_A6_財の割りは見込みを安い順に使い切り_残りは見込みの比(double want, double steam, double sail)
    {
        var (_, w, c, b, _, _) = Board(2, steamKnown: true, want: want);
        foreach (var r in w.Regions) r.Markets[Sail].Price = 1000.0;
        Put(b[0], Sail, 18, 1000.0); b[1].Markets[Sail].LastProduced = 12; Yard(b[1], Sail, 12, 1.0);   // 見込み 18＋12＝30（在庫 18 と、先月に作って売り切れた 12）
        Put(b[1], Steam, 4, 1.0); Yard(b[1], Steam, 40, 1.0);
        var o = Plan(w, c);
        Near(steam, Ask(o, c, b[0], Steam) + Ask(o, c, b[1], Steam), "汽船"); Near(sail, Ask(o, c, b[0], Sail) + Ask(o, c, b[1], Sail), "帆船");
        Near(sail * 18 / 30, Ask(o, c, b[0], Sail), "帆船・在庫 18 の州");
    }

    /// <summary>A7・A8：払いは国の商人の貯蓄の比。900 と 100 が代金 10 を 9 と 1。貯蓄 0 の商人が居ても、国の欲しい量は減らない。</summary>
    [Fact]
    public void A7_A8_払いは国の商人の貯蓄の比で_貯蓄の無い州の割り前は消えない()
    {
        var (_, w, c, b, rest, _) = Board();
        b[0].Pops[b[0].MerchantPopIndex].SetSavings(900); b[1].Pops[b[1].MerchantPopIndex].SetSavings(100);
        Put(rest[0], Sail, 100, 1.0);
        SeaBoard.Month(w, c);
        Near(891, Merchant(b[0]), "貯蓄 900 の商人", 1e-6); Near(99, Merchant(b[1]), "貯蓄 100 の商人", 1e-6);
        var (_, w2, c2, b2, rest2, _) = Board();
        b2[0].Pops[b2[0].MerchantPopIndex].SetSavings(0); Put(rest2[0], Sail, 100, 1.0);
        SeaBoard.Month(w2, c2);
        Near(Want * Cap, w2.ShipCapacity, "船の容量（1 人の貯蓄が 0）"); Near(0, Merchant(b2[0]), "貯蓄 0 の商人");
    }

    /// <summary>A9：貯蓄の和 4・値段 1・欲しい 10 → 注文も買いも 4。払えない注文は需要に記さない。内陸の売り手では、港までの陸の運賃も代金に数える。</summary>
    [Fact]
    public void A9_注文は国の商人の貯蓄の和で縮む()
    {
        var (_, w, c, b, rest, _) = Board();
        b[0].Pops[b[0].MerchantPopIndex].SetSavings(1); b[1].Pops[b[1].MerchantPopIndex].SetSavings(3);
        Put(rest[0], Sail, 70, 1.0); Put(rest[1], Sail, 30, 1.0);
        var o = SeaBoard.Month(w, c)!;
        Near(2.8, Ask(o, c, rest[0], Sail), "注文・在庫 70 の州"); Near(1.2, rest[1].Markets[Sail].LastDemand, "需要・在庫 30 の州"); Near(4 * Cap, w.ShipCapacity, "船の容量"); Near(300, o.Want, "欲しい量（縮める前）"); Near(120, o.Asked, "注文（縮めた後）");
        var (_, w2, c2, b2, _, inland2) = Board();
        double fr = HorseRate(inland2[0], c2); Assert.True(fr > 0.001);
        foreach (var r in b2) r.Pops[r.MerchantPopIndex].SetSavings(3 * (1 + fr)); Put(inland2[0], Sail, 100, 1.0);   // 和＝6 隻分の代金と運賃
        Near(6, Ask(Plan(w2, c2), c2, inland2[0], Sail), "内陸の州への注文");
    }

    /// <summary>A13：止まった造船所にも注文が立つ。甲＝能力 60×届き 0.6、乙＝能力 150×0.7（どちらも在庫も先月の作りも 0）。欲しい 30 → 36：105 ＝ 7.66・22.34。</summary>
    [Fact]
    public void A13_止まった造船所にも作れる量の比で注文が立つ()
    {
        var (_, w, c, b, _, _) = Board(want: 30);
        Yard(b[0], Sail, 60, 0.6); Yard(b[1], Sail, 150, 0.7);
        var o = Plan(w, c);
        Near(30 * 36.0 / 141, Ask(o, c, b[0], Sail), "甲"); Near(30 * 105.0 / 141, Ask(o, c, b[1], Sail), "乙");
    }

    /// <summary>A14：材料の届かない大きな造船所（600×0.02）は、注文を吸い取らない。甲 60×0.6。欲しい 48 → 36・12。</summary>
    [Fact]
    public void A14_材料の届かない造船所は注文を吸い取らない()
    {
        var (_, w, c, b, _, _) = Board(want: 48);
        Yard(b[0], Sail, 60, 0.6); Yard(b[1], Sail, 600, 0.02);
        var o = Plan(w, c);
        Near(36, Ask(o, c, b[0], Sail), "甲"); Near(12, Ask(o, c, b[1], Sail), "乙");
    }

    /// <summary>A15：造船所の無い港の在庫 200 にも注文が立つ。甲 60×0.6。欲しい 23.6 → 3.6・20。</summary>
    [Fact]
    public void A15_造船所の無い港の在庫にも注文が立つ()
    {
        var (_, w, c, b, _, _) = Board(want: 23.6);
        Yard(b[0], Sail, 60, 0.6); Put(b[1], Sail, 200, 1.0);
        var o = Plan(w, c);
        Near(3.6, Ask(o, c, b[0], Sail), "造船所の州"); Near(20, Ask(o, c, b[1], Sail), "在庫だけの州");
    }

    /// <summary>S3：汽船の船の力 1 あたり（値段÷75＋燃料）が帆船（値段÷30）より安ければ汽船を、高ければ帆船を注文する。</summary>
    [Fact]
    public void S3_船の力あたりで安い財から注文する()
    {
        double fuel = 0.0016 * 0.5 / 0.02;   // 石炭 0.5
        foreach (double sailPx in new[] { 30 * (1.0 / 75 + fuel) * 1.1, 30 * (1.0 / 75 + fuel) * 0.9 })
        {
            var (_, w, c, b, _, _) = Board(steamKnown: true);
            Put(b[0], Sail, 100, sailPx); Put(b[1], Steam, 100, 1.0);
            SeaBoard.Month(w, c);
            bool steam = sailPx > 30 * (1.0 / 75 + fuel);
            Near(steam ? Want * Cap / 2.5 : Want * Cap, w.ShipCapacity, "船腹（汽船なら 4 隻×30）");
            Near(steam ? 100 - Want * Cap / SteamCap : 100, b[1].Markets[Steam].Stock, "汽船の在庫");
            Near(steam ? 100 : 100 - Want, b[0].Markets[Sail].Stock, "帆船の在庫");
            Assert.Equal(steam ? 1.0 : 0.0, w.ShipSteamShare.Value);
        }
    }

    /// <summary>A12：在庫と貯蓄が足りず、帆船と汽船が混ざる盤で、州の並びを逆にしても結果は全ビット同じ。</summary>
    [Fact]
    public void A12_州の並びを逆にしても全ビット同じ()
    {
        SortedDictionary<string, long> Run(bool reverse)
        {
            var (_, w, c, b, rest, inland) = Board(buyers: 3, steamKnown: true, want: 30);
            Put(b[0], Sail, 1.7, 3.1); Put(b[2], Sail, 2.3, 2.9); Put(rest[0], Sail, 0.9, 2.9); Put(rest[1], Steam, 0.7, 2.7); Put(inland[0], Sail, 1.1, 2.3);
            b[0].Pops[b[0].MerchantPopIndex].SetSavings(14.3); b[1].Pops[b[1].MerchantPopIndex].SetSavings(17.7); b[2].Pops[b[2].MerchantPopIndex].SetSavings(9.1);
            foreach (var r in w.Regions) r.Markets[Coal].Price = (r.Id + 1) / 13.0 * (r.Id % 4 == 1 ? 1000.0 : 1.0);   // 桁をばらす＝足す順を変えると平均の最後の桁が変わる並び
            if (reverse) w.Regions.Reverse();
            double fuel = Transport.ShipFuelCost(w, c);   // 国で 1 つの燃料の費用（州ごとに違う石炭の値段の平均）
            SeaBoard.Month(w, c);
            var d = new SortedDictionary<string, long>(StringComparer.Ordinal);
            void Add(string k, double v) => d.Add(k, BitConverter.DoubleToInt64Bits(v));
            Add("燃料の費用", fuel); Add("容量", w.ShipCapacity); Add("汽船の割合", w.ShipSteamShare.Value); Add("国庫", w.Treasury.Value);
            foreach (var r in w.Regions)
            {
                foreach (int g in new[] { Sail, Steam, Coal }) { Add($"{r.Name} 在庫 {g}", r.Markets[g].Stock); Add($"{r.Name} 需要 {g}", r.Markets[g].LastDemand); }
                for (int p = 0; p < r.Pops.Count; p++) Add($"{r.Name} 貯蓄 {p}", r.Pops[p].Savings.Value);
            }
            Assert.True(w.ShipSteamShare.Value > 0 && w.ShipSteamShare.Value < 1, "前提：帆船と汽船の両方を買っている");
            Assert.True(rest[0].Markets[Sail].LastShortage > 0, "前提：在庫が注文に足りない州がある");
            Assert.True(inland[0].Markets[Sail].LastSold > 0, "前提：内陸の州からも買っている");
            return d;
        }
        var x = Run(false); var y = Run(true);
        Assert.Equal(x.Keys, y.Keys);
        foreach (var kv in x) Assert.True(kv.Value == y[kv.Key], $"{kv.Key}：{BitConverter.Int64BitsToDouble(kv.Value):R} と {BitConverter.Int64BitsToDouble(y[kv.Key]):R}");
    }

    /// <summary>試験が自分で書く、線路の無い内陸の州から港までの運賃の率（荷の値段×0.10×距離×陸の倍率÷1 万 km）。</summary>
    private static double HorseRate(Region s, Coefficients c)
    {
        double horse = s.Terrain == Terrain.WaterMajor ? c.TerrainWaterMajorCost : s.Terrain == Terrain.WaterMinor ? c.TerrainWaterMinorCost : c.TerrainHorseCost[(int)s.Terrain];
        return c.FreightRatePer10Mm * s.PortLandKm * horse * c.LandSeaCostRatio / Diplomacy.DistanceNormKm;
    }

    /// <summary>S5：内陸の州の船は、港までの陸の運賃が乗る。払いの和＝売り上げ＋運賃・お金の和は動かない・運賃は国の商人へ（投資家だけの州が払い手の盤で見る）。</summary>
    [Fact]
    public void S5_払いの和は売り上げと港までの運賃の和()
    {
        var (_, w, c, b, rest, inland) = Board();
        var s = inland[0]; const double px = 2.0;
        Put(s, Sail, 100, px);
        double fr = HorseRate(s, c); Assert.True(fr > 0.001, $"前提：運賃の率 {fr} が小さすぎる");
        foreach (var r in b) { r.Pops[r.InvestorPopIndex].SetSavings(1e6); r.MerchantPopIndex = -1; }   // 商人の居ない州は投資家が払う（運賃の受け手の商人と分ける。ほかの州の商人は貯蓄 0＝払わない）
        double m0 = Money(w), p0 = b.Sum(r => r.Pops[r.InvestorPopIndex].Savings.Value), h0 = rest.Sum(Merchant), i0 = s.SumSavings().Value + w.Treasury.Value;
        SeaBoard.Month(w, c);
        double paid = p0 - b.Sum(r => r.Pops[r.InvestorPopIndex].Savings.Value), haul = rest.Sum(Merchant) - h0;
        Near(Want * Cap, w.ShipCapacity, "船の容量");
        Near(Want * px * (1 + fr), paid, "払いの和", 1e-6);
        Near(m0, Money(w), "お金の和", 1e-12);
        Assert.True(haul > 0 && haul <= Want * px * fr * (1 + 1e-6), $"他の州の商人の受け取り {haul:R}（運賃 {Want * px * fr:R}）");
        Assert.True(s.SumSavings().Value + w.Treasury.Value - i0 >= Want * px * (1 - 1e-6), "売り手の州と国庫の受け取りが売り上げに足りない");
        // 財の選びの費用にも運賃が乗る：内陸の帆船と、船の力あたりで運賃の 0.5 倍・1.5 倍だけ高い港の汽船
        foreach (double k in new[] { 0.5, 1.5 })
        {
            var (_, w2, c2, _, rest2, in2) = Board(steamKnown: true);
            Put(in2[0], Sail, 100, px); Put(rest2[0], Steam, 100, SteamCap * (px * (1 + k * fr) / Cap - 0.0016 * 0.5 / 0.02));
            Assert.True(rest2[0].Markets[Steam].Price > 0, "前提：汽船の値段が正");
            SeaBoard.Month(w2, c2);
            Near(k < 1 ? 100 : 100 - Want, in2[0].Markets[Sail].Stock, $"内陸の州の帆船の在庫（港の汽船が運賃の {k} 倍だけ高い）");
        }
    }

    /// <summary>S5 の線路の側：売り手が線路のある内陸の州なら、港までの陸の倍率が（1−敷けた割合）×馬＋敷けた割合×鉄道に下がり、運賃の内の鉄道の分は売り手の州の投資家へ入る（残りは国の商人へ）。
    /// 線路 0 の同じ盤との差で見る＝売り上げの受け取りは両方で同じ。運賃は注文を割った時の線路（月の減りの前）で読む。</summary>
    [Fact]
    public void S5b_線路のある内陸の州は運賃が下がり_鉄道の分は売り手の州の投資家へ入る()
    {
        const double px = 200.0, laid = 0.5;
        (World W, Coefficients C, Region S) Rail(double phi)
        {
            var (_, w, c, _, _, inland) = Board();
            var s = inland.First(r => r.MerchantPopIndex >= 0 && r.Pops.Any(p => p.ClassId == PopClass.Capitalist && p.Size > 1e-9));
            s.InvestorPopIndex = s.Pops.FindIndex(p => p.ClassId == PopClass.Capitalist);
            Assert.NotEqual(s.InvestorPopIndex, s.MerchantPopIndex);
            foreach (var r in w.Regions) if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(1e5);
            w.Discovered[Discovery.LocomotiveRow] = false; Assert.False(Transport.RailBuyGate(w), "前提：この月に線路を買い足さない");
            s.LastLandPotential = 1000;   // 国の線路の目標 1000
            s.RailTrack = phi * 1000 * Transport.RailNeedShare(w, Transport.RailNeedBasis(w, c), s);
            Assert.True(phi == 0 || s.RailTrack > 0, "前提：線路が敷けていない");
            return (w, c, s);
        }
        double Rate(Region s, Coefficients c, double phi, out double railPart)
        {
            double horse = c.TerrainHorseCost[(int)s.Terrain], rail = c.TerrainRailCost[(int)s.Terrain] * 0.25;
            if (s.Terrain == Terrain.WaterMajor) { horse = c.TerrainWaterMajorCost; rail = horse * 0.25; }
            else if (s.Terrain == Terrain.WaterMinor) { horse = c.TerrainWaterMinorCost; rail = horse * 0.25; }
            double k = (1 - phi) * horse + phi * rail;
            railPart = phi * rail / k;
            return c.FreightRatePer10Mm * s.PortLandKm * k * c.LandSeaCostRatio / Diplomacy.DistanceNormKm;
        }
        (double Investor, double Merchants) Gain(double phi)
        {
            var (w, c, s) = Rail(phi);
            Assert.Equal(0.25, c.RailCostFraction);
            Put(s, Sail, 100, px);
            double Merchants() => w.Regions.Where(r => r.MerchantPopIndex >= 0).Sum(Merchant);
            double i0 = s.Pops[s.InvestorPopIndex].Savings.Value, h0 = Merchants(), m0 = Money(w);
            SeaBoard.Month(w, c);
            Near(Want * Cap, w.ShipCapacity, "船の容量");
            Near(m0, Money(w), "お金の和", 1e-12);
            return (s.Pops[s.InvestorPopIndex].Savings.Value - i0, Merchants() - h0);
        }
        var (_, c0, s0) = Rail(laid);
        double fr0 = Rate(s0, c0, 0, out _), fr = Rate(s0, c0, laid, out double part), due = Want * px * fr * part;
        Assert.True(due > 0.01 && 1.1 * fr < fr0, $"前提：鉄道の分 {due}・運賃の率 {fr}（線路なし {fr0}）");
        var a = Gain(0); var b = Gain(laid);
        Near(due, b.Investor - a.Investor, "売り手の州の投資家が受け取った鉄道の分", 1e-6);
        Near(-due, b.Merchants - a.Merchants, "国の商人の和から出た鉄道の分", 1e-6);
    }

    /// <summary>燃料の選びは、次に買う州ごとの量で決まる：原油の産出が全ての州で 1 だけある盤で、汽船の無い船隊（量 1 と読む）は安い原油で足りる＝汽船が安い。
    /// 汽船だけの大きな船隊（州ごとの量が 6 より多い＝原油の必要量 量÷1.5 の 1/4 が産出 1 を超える）は石炭を焚く＝帆船が安い。</summary>
    [Fact]
    public void S7b_燃料の選びは次に買う州ごとの量で決まる()
    {
        const double fleet = 1e6;   // 船の力＝目標（沈んだ分 2% だけを買う＝667 単位）
        foreach (bool steamFleet in new[] { false, true })
        {
            var (_, w, c, b, rest, _) = Board(steamKnown: true);
            Assert.True(0.0016 * 0.98 * fleet / w.Regions.Count > 6, "前提：汽船だけの船隊の州ごとの燃料の量が小さすぎる");
            foreach (var r in w.Regions) { r.Markets[Catalog.CrudeOilId].LastProduced = 1; r.Markets[Catalog.CrudeOilId].Price = 0.1; }
            w.ShipCapacity = steamFleet ? fleet / 2.5 : fleet; w.ShipSteamShare = new Share(steamFleet ? 1 : 0); SeaBoard.Pot(b[0], fleet);
            Put(rest[0], Steam, 1e4, 1.0); Put(rest[1], Sail, 1e4, 1.0);   // 1 容量あたり：帆船 0.0333・汽船は原油なら 0.0133＋0.0053・石炭なら 0.0133＋0.04
            SeaBoard.Month(w, c);
            double units = 0.02 * fleet / Cap;
            Near(steamFleet ? 1e4 : 1e4 - units * Cap / SteamCap, rest[0].Markets[Steam].Stock, $"汽船の在庫（汽船の船隊 {steamFleet}）", 1e-9);
            Near(steamFleet ? 1e4 - units : 1e4, rest[1].Markets[Sail].Stock, $"帆船の在庫（汽船の船隊 {steamFleet}）", 1e-9);
        }
    }

    /// <summary>S6：国中で船の在庫が 0・先月の作りだけがある（汽船 1 隻＝75・帆船 1 隻＝30）。欲しい 300 の内 105 を見込みに割り当て、残り 195 も 75：30 ＝ 汽船も帆船も 1＋195÷105 隻。汽船の作りも無ければ帆船だけ 10 隻。
    /// 州は、作れる量が 0（能力を置かない）なので投資家の居る港の 2 州へ均等。在庫が無いので買えない。</summary>
    [Fact]
    public void S6_在庫が無くても先月の作りで財を割る()
    {
        foreach (bool flow in new[] { true, false })
        {
            var (_, w, c, b, rest, _) = Board(steamKnown: true);
            foreach (var r in w.Regions) r.Markets[Sail].Price = 100.0;
            rest[0].Markets[Sail].LastProduced = 1;
            if (flow) rest[1].Markets[Steam].LastProduced = 1;
            SeaBoard.Month(w, c);
            Assert.Equal(0.0, w.ShipCapacity);
            foreach (var r in b)
            {
                Near(flow ? (1 + 195.0 / 105) / 2 : 0, r.Markets[Steam].LastDemand, $"{r.Name} の汽船の需要");
                Near(flow ? (1 + 195.0 / 105) / 2 : Want / 2, r.Markets[Sail].LastDemand, $"{r.Name} の帆船の需要");
            }
        }
    }

    /// <summary>S7：石炭の値段だけが違う 2 州に同じ値段・同じ数の汽船。石炭の値段を入れ替えても 2 隻ずつ＝炭鉱の州の汽船だけが安く見えない。</summary>
    [Fact]
    public void S7_割りは売り手の州の石炭の値段に依らない()
    {
        foreach (bool swap in new[] { false, true })
        {
            var (_, w, c, b, rest, _) = Board(steamKnown: true);
            Put(rest[0], Steam, 3, 1.0); Put(rest[1], Steam, 3, 1.0);
            rest[0].Markets[Coal].Price = swap ? 0.1 : 2.0; rest[1].Markets[Coal].Price = swap ? 2.0 : 0.1;
            SeaBoard.Month(w, c);
            Near(1, rest[0].Markets[Steam].Stock, "番号の小さい州の在庫"); Near(1, rest[1].Markets[Steam].Stock, "番号の大きい州の在庫");
        }
    }

    /// <summary>S9：海へ出る港の無い州には注文が立たず、開幕の船の在庫も置かない。国の合計は残りの州へ。次の月の歩で容量は動かない。</summary>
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
        SeaBoard.Month(w, c);
        Near(2000, w.ShipCapacity, "次の月の容量");
        Near(50, x.Markets[Sail].Stock, "港の無い州の在庫（注文が立たない）");
    }
}

/// <summary>国×年の表 trnation_s の商船の 7 列と払いの列の中身を、手の数と 1 列ずつ比べる。盤は ShipBuyNationTests と同じで、値が全て違う＝列の取り違えはどれも赤になる。</summary>
[Collection("Instruments")]
public class ShipBuyColumnTests
{
    /// <summary>欲しい船の力 300。帆船 2 隻（値段 0.6・力 60・力あたり 0.02）と汽船 1 隻（値段 1・力 75・燃料込みの力あたり 0.053）。見込み 135 を先に割り、残り 165 も同じ比＝帆船 2×300÷135・汽船 1×300÷135、代金 2.2×300÷135＝4.889。
    /// 商人の貯蓄の和 3 で縮む＝注文 300×3÷4.889＝184.09。買えるのは在庫の 60＋75＝135・払い 2.2。</summary>
    [Fact]
    public void 商船の注文と買いの列が手の数と合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_shipbuy_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var (_, w, c, b, rest, _) = ShipBuyNationTests.Board(steamKnown: true);
            ShipBuyNationTests.Put(b[1], Catalog.SailingShipId, 2, 0.6); ShipBuyNationTests.Put(rest[0], Catalog.SteamshipId, 1, 1.0);
            b[0].Pops[b[0].MerchantPopIndex].SetSavings(2.0); b[1].Pops[b[1].MerchantPopIndex].SetSavings(1.0);
            SeaBoard.Month(w, c);
            var names = Instruments.TrNatHeader.Split('\t')[^25..^18];
            var vals = Instruments.ShipBuyCols(w).Split('\t').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(7, vals.Length);
            double order = 300 * 3 / (2.2 * 300 / 135);
            foreach (var (name, expect) in new[] { ("shipWantCapPerYear", 300.0), ("shipOrderCapPerYear", order), ("shipReservedCapPerYear", 135.0), ("shipShortMoneyCapPerYear", 300 - order),
                         ("shipShortStockCapPerYear", order - 135), ("shipBoughtSailCapPerYear", 60.0), ("shipBoughtSteamCapPerYear", 75.0) })
                ShipBuyNationTests.Near(expect, vals[Array.IndexOf(names, name)], name, 1e-6);
            ShipBuyNationTests.Near(2.2, double.Parse(Instruments.ShipPriceCols(w).Split('\t')[0], System.Globalization.CultureInfo.InvariantCulture), "shipPaidPerYear", 1e-6);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
