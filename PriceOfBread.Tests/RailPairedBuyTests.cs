using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1473) 線 c159pr 旗 RailPairedBuy（Transport.BuyToward の線路の枝で、線路の財と機関車を対で買う）の機構の試験。事前登録 measurements/m1473_20261130_prereg_pr.txt。
/// 盤面は試験の中で置く：単独の仏（seed 1789・外交の凍結・1 四半期回した後）・州の線路の道（旗 RailByRegion は焼き込み済み）・自国は機関車を未発見（G5 だけ発見済み）・世界の和は発見済み。
/// 国の全ての州の線路の財と機関車の在庫 0・線路 0・投資家の貯蓄 0。買い手の州 A（港でない・投資家と商人が別の POP・座標あり・産出あり）の線路の財と機関車の生産者の産出を 0
/// （代金は A の商人へ＝A の投資家の貯蓄の減り＝払った額）・A の投資家の貯蓄 1e9・船の容量 1e18（船の枝は買わない）・燃料 0。本番の Transport.Step を通る。
/// 期待は手で書いた式（x・値段・TransportCapPerUnit・地形の表）で作る（エンジンの BuyPaired・NationalSource を呼ばない）。
/// 突然変異（使い捨ての木・measurements/m1473_20261130_mut/）：M0 旗を読まない・M1 min→max・M2 x＝0・M3 財ごと・M4 余りを消費・M5 門を自国の発見・M6 機関車を半分・M7 国の中を見ない・M8 需要を x・M9 計器の残り 0・M10 貯蓄を 2 倍に見る。
/// </summary>
public class RailPairedBuyTests
{
    private const double X = 1e-3;
    private static readonly int LocoRow = Discovery.LocomotiveRow;

    private sealed record Bd(World W, Coefficients C, Region A, Region B);

    private static bool HasCoord(Region r) { var cc = Climate.CityCoord(r.Name); return cc.Lat != 0 || cc.Lon != 0; }

    private static double Km(Region a, Region b)
    {
        var ca = Climate.CityCoord(a.Name); var cb = Climate.CityCoord(b.Name);
        return PathGraph.LandDistanceKm(ca.Lat, ca.Lon, cb.Lat, cb.Lon);
    }

    private static Bd Board(bool ownKnows)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef;
        foreach (var r in w.Regions) r.LastTradePotential = w.Coef.TransportTargetPerPop * w.TotalPopulation / System.Math.Max(1, w.Regions.Count);   // (1881) c260tt 盤面の前提：目標は州の潜在量の和＝最初の四半期の清算は潜在量を書かない（0）＝RailInfraTransportTests と同じ均等の潜在量を置く
        c.ShipFuelRate = 0;
        w.ShipCapacity = 1e18;
        Assert.NotNull(w.WorldDiscovered);
        Assert.False(ReferenceEquals(w.WorldDiscovered, w.Discovered), "前提：世界の和が自国の発見と同じ配列");
        w.Discovered[LocoRow] = ownKnows;
        w.WorldDiscovered![LocoRow] = true;
        foreach (var r in w.Regions)
        {
            foreach (int gi in new[] { c.RailGoodId, c.LocoGoodId }) if (gi < r.Markets.Length) { r.Markets[gi].Stock = 0; r.Markets[gi].Price = 1.0; }
            r.RailTrack = 0;
            if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count) r.Pops[r.InvestorPopIndex].SetSavings(0);
        }
        Region? a = null;
        foreach (var r in w.Regions)
            if (!r.IsPort && r.InvestorPopIndex >= 0 && r.MerchantPopIndex >= 0 && r.MerchantPopIndex != r.InvestorPopIndex && r.Pops[r.MerchantPopIndex].Size > 1e-9 && HasCoord(r) && r.OutputRefValue() > 0) { a = r; break; }
        Assert.NotNull(a);
        foreach (var pr in a!.Producers) if (pr.GoodId == c.RailGoodId || pr.GoodId == c.LocoGoodId) pr.Output = 0;
        a.Pops[a.InvestorPopIndex].SetSavings(1e9);
        Region? b = null; double bkm = double.PositiveInfinity;
        foreach (var r in w.Regions)
        {
            if (ReferenceEquals(r, a) || !HasCoord(r) || r.Pops.Count == 0) continue;
            double km = Km(a, r);
            if (double.IsFinite(km) && km > 50 && km < bkm) { b = r; bkm = km; }
        }
        Assert.NotNull(b);
        Assert.Equal(ownKnows, w.Discovered[LocoRow]);
        Assert.True(Transport.RailTarget(w) > 0, "前提：鉄道の目標が 0");
        return new Bd(w, c, a, b!);
    }

    private static void Put(Region r, int gi, double qty, double price) { r.Markets[gi].Stock = qty; r.Markets[gi].Price = price; }

    private static double Terr(Coefficients c, Region a)
    {
        int ti = (int)a.Terrain;
        double t = ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0;
        return t > 0 ? t : 1.0;
    }

    /// <summary>対照：A に両方の財を 1e7 置いた盤面（自国の発見は試験と同じ）で A が買う線路の財の量（＝want・貯蓄は 1e9 で縛らない）。</summary>
    private static double WantOf(bool ownKnows)
    {
        var bd = Board(ownKnows);
        Put(bd.A, bd.C.RailGoodId, 1e7, 1.0); Put(bd.A, bd.C.LocoGoodId, 1e7, 1.0);
        Transport.Step(bd.W, bd.C);
        return 1e7 - bd.A.Markets[bd.C.RailGoodId].Stock;
    }
    private static readonly System.Lazy<double> WantA = new(() => WantOf(false));
    private static readonly System.Lazy<double> WantAKnown = new(() => WantOf(true));

    [Fact]
    public void G1_線路の財の在庫だけでは線路を足さず_在庫は減らず_需要は両方の財に同じ量で立つ()
    {
        var bd = Board(false); var c = bd.C; var a = bd.A;
        Put(a, c.RailGoodId, 1e7, 1.0);
        double dR0 = a.Markets[c.RailGoodId].LastDemand, dL0 = a.Markets[c.LocoGoodId].LastDemand;
        Transport.Step(bd.W, c);
        double dR = a.Markets[c.RailGoodId].LastDemand - dR0, dL = a.Markets[c.LocoGoodId].LastDemand - dL0;
        Assert.Equal(0.0, a.RailTrack);
        Assert.Equal(1e7, a.Markets[c.RailGoodId].Stock);
        Assert.True(dL > 0, $"機関車の需要が立たない（{dL:R}）");
        Assert.True(Math.Abs(dR - dL) <= 1e-12 * dL, $"需要が財で違う：線路の財 {dR:R}・機関車 {dL:R}");
    }

    [Fact]
    public void G2_両方が同じ量なら増しは買った量の和と容量の積で_在庫の減りは両方の財で同じ()
    {
        // (1485) c161tb：旗 RailPairedBuy を焼き込んだ＝〈旗 0（財ごとの道）と同じ増し〉の比べは、試験が自分で数える式〈増し＝(線路の財の減り＋機関車の減り)×TransportCapPerUnit÷地形の倍率〉へ移した。
        var bd = Board(false); var c = bd.C; var a = bd.A;
        Put(a, c.RailGoodId, 1e7, 1.0); Put(a, c.LocoGoodId, 1e7, 1.0);
        Transport.Step(bd.W, c);
        double r1 = 1e7 - a.Markets[c.RailGoodId].Stock, l1 = 1e7 - a.Markets[c.LocoGoodId].Stock, t1 = a.RailTrack;
        double expect = (r1 + l1) * c.TransportCapPerUnit / Terr(c, a);
        Assert.True(t1 > 0, $"増しが 0（{t1:R}）");
        Assert.True(Math.Abs(t1 - expect) <= 1e-8 * expect, $"増し {t1:R}・買った量の和×容量÷地形 {expect:R}");   // 許しは 1e7 の在庫からの引き算の丸め（量 1 前後に対し 1e-9 の桁）
        Assert.True(r1 > 0 && Math.Abs(r1 - l1) <= 1e-12 * r1, $"在庫の減り：線路の財 {r1:R}・機関車 {l1:R}");
    }

    /// <summary>(1915) 器の旗 RailLayTerrain の焼き込み：A の買う量は A の州の地形の線路の費用に比例する（費用だけを 2 倍にした盤面の買う量は 2 倍）。</summary>
    [Fact]
    public void G7_買う量は州の地形の線路の費用に比例する()
    {
        double Want(double mult)
        {
            var bd = Board(false); var c = bd.C; var a = bd.A;
            c.TerrainRailCost[(int)a.Terrain] *= mult;
            Put(a, c.RailGoodId, 1e7, 1.0); Put(a, c.LocoGoodId, 1e7, 1.0);
            Transport.Step(bd.W, c);
            return 1e7 - a.Markets[c.RailGoodId].Stock;
        }
        double w1 = Want(1.0), w2 = Want(2.0);
        Assert.True(w1 > 0, $"買う量が 0（{w1:R}）");
        Assert.True(Math.Abs(w2 / w1 - 2.0) <= 1e-6, $"費用 2 倍の買う量の比 {w2 / w1:R}（期待 2）");
    }

    [Fact]
    public void G3_機関車の在庫だけでは線路を足さず_在庫は減らない()
    {
        var bd = Board(false); var c = bd.C; var a = bd.A;
        Put(a, c.LocoGoodId, 1e7, 1.0);
        Transport.Step(bd.W, c);
        Assert.Equal(0.0, a.RailTrack);
        Assert.Equal(1e7, a.Markets[c.LocoGoodId].Stock);
    }

    private static void AssertG4(bool ownKnows)
    {
        double wantA = ownKnows ? WantAKnown.Value : WantA.Value;   // (1473) 前提の対照は試験と同じ自国の発見の盤面で（M5 で G5 が前提だけで赤になった）
        Assert.True(wantA > 10 * X, $"前提：A の want {wantA:R} が 10x を超えない");
        var bd = Board(ownKnows); var c = bd.C; var a = bd.A;
        Put(a, c.RailGoodId, 2 * X, 1.5); Put(a, c.LocoGoodId, X, 2.5);
        var inv = a.Pops[a.InvestorPopIndex];
        inv.SetSavings(1.0);   // 払いの読みを丸めの小さい桁で（1e9 の貯蓄では 1 ulp が払いの 1e-5）・x×4＝0.004 は縛らない
        double s0 = inv.Savings.Value;
        Transport.Step(bd.W, c);
        double want = 2 * X * c.TransportCapPerUnit / Terr(c, a);
        Assert.True(Math.Abs(a.RailTrack - want) <= 1e-12 * want, $"増し {a.RailTrack:R}・両方 x の分 {want:R}");
        Assert.True(Math.Abs(a.Markets[c.RailGoodId].Stock - X) <= 1e-12 * X, $"線路の財の余り {a.Markets[c.RailGoodId].Stock:R}（x＝{X}）");
        Assert.True(Math.Abs(a.Markets[c.LocoGoodId].Stock) <= 1e-12 * X, $"機関車の在庫 {a.Markets[c.LocoGoodId].Stock:R}");
        double paid = s0 - inv.Savings.Value, cost = X * (1.5 + 2.5);
        Assert.True(Math.Abs(paid - cost) <= 1e-9 * cost, $"払った額 {paid:R}・買った量×値段 {cost:R}");
    }

    [Fact]
    public void G4_線路の財2xと機関車xなら両方xを買い_余りxは残り_払いは量と値段の積() => AssertG4(false);

    [Fact]
    public void G4n_州に在庫が無く同じ国の他の州にあれば国の中から両方xを買う()
    {
        Assert.True(WantA.Value > 10 * X, $"前提：A の want {WantA.Value:R} が 10x を超えない");
        var bd = Board(false); var c = bd.C; var a = bd.A; var b = bd.B;
        Put(b, c.RailGoodId, 2 * X, 1.0); Put(b, c.LocoGoodId, X, 1.0);
        Transport.Step(bd.W, c);
        double want = 2 * X * c.TransportCapPerUnit / Terr(c, a);
        Assert.True(Math.Abs(a.RailTrack - want) <= 1e-12 * want, $"A（{a.Name}）の増し {a.RailTrack:R}・両方 x の分 {want:R}（売り手 {b.Name}）");
        Assert.True(Math.Abs(b.Markets[c.RailGoodId].Stock - X) <= 1e-12 * X, $"B の線路の財の余り {b.Markets[c.RailGoodId].Stock:R}");
        Assert.True(Math.Abs(b.Markets[c.LocoGoodId].Stock) <= 1e-12 * X, $"B の機関車の在庫 {b.Markets[c.LocoGoodId].Stock:R}");
        Assert.Equal(0.0, b.RailTrack);
    }

    [Fact]
    public void G5_自国が発見済みでもG4と同じ() => AssertG4(true);

    /// <summary>(1485) .cost の数え：Transport.Step の 1 回で、買いに進んだ州×財の数だけ増える。買いに進んだ州は、機関車の需要が立った州を試験が自分で数える（船の枝は容量 1e18 で入らない）。</summary>
    [Fact]
    public void 計算量の台帳の輸送の買いの巡回は買いに進んだ州と財の数だけ増える()
    {
        var bd = Board(false); var w = bd.W; var c = bd.C;
        Put(bd.A, c.RailGoodId, 1e7, 1.0); Put(bd.A, c.LocoGoodId, 1e7, 1.0);
        var d0 = new double[w.Regions.Count];
        for (int i = 0; i < d0.Length; i++) d0[i] = w.Regions[i].Markets[c.LocoGoodId].LastDemand;
        long n0 = w.Cost[CostLedger.TransportBuyScans];
        Transport.Step(w, c);
        int visited = 0;
        for (int i = 0; i < d0.Length; i++) if (w.Regions[i].Markets[c.LocoGoodId].LastDemand > d0[i]) visited++;
        Assert.True(visited >= 2, $"対照：機関車の需要が立った州が 2 つに届かない（{visited}）");
        Assert.Equal(2L * visited, w.Cost[CostLedger.TransportBuyScans] - n0);
        Assert.Equal(CostLedger.Count, CostLedger.Names.Length);
        Assert.Equal(0.0, CostLedger.UnitMicros[CostLedger.TransportBuyScans]);
    }

    [Fact]
    public void G6_計器は国の全ての州の在庫の減りから財ごとの量と対と残りを数える()
    {
        var bd = Board(false); var w = bd.W; var c = bd.C; var a = bd.A; var b = bd.B;
        Put(a, c.RailGoodId, 10, 1.0); Put(b, c.LocoGoodId, 5, 1.0);
        var rm = new Instruments.RailMonth(w, c);
        var acc = Instruments.RailOf(a); acc.Clear();
        rm.Pre(a, 1.0);
        a.Markets[c.RailGoodId].Stock -= 3; b.Markets[c.LocoGoodId].Stock -= 1;
        rm.Post(a, 4.0);
        Assert.Equal(3.0, acc.GotRail, 12);
        Assert.Equal(1.0, acc.GotLoco, 12);
        Assert.Equal(1.0, acc.Paired, 12);
        Assert.Equal(2.0, acc.UnpRail, 12);
        Assert.Equal(0.0, acc.UnpLoco, 12);
    }

    [Fact]
    public void G7_貯蓄で縛られたら両方の値段の和で割った量を両方に買う()
    {
        Assert.True(WantA.Value > 10 * X, $"前提：A の want {WantA.Value:R} が 10x を超えない");
        var bd = Board(false); var c = bd.C; var a = bd.A;
        Assert.True(WantA.Value < 100.0, $"前提：A の want {WantA.Value:R} が在庫 100 を超える");
        Put(a, c.RailGoodId, 100.0, 1.5); Put(a, c.LocoGoodId, 100.0, 2.5);
        var inv = a.Pops[a.InvestorPopIndex];
        inv.SetSavings(X * (1.5 + 2.5));   // 両方を x ずつ買える貯蓄
        Transport.Step(bd.W, c);
        double want = 2 * X * c.TransportCapPerUnit / Terr(c, a);
        Assert.True(Math.Abs(a.RailTrack - want) <= 1e-9 * want, $"増し {a.RailTrack:R}・両方 x の分 {want:R}");
        double dR = 100.0 - a.Markets[c.RailGoodId].Stock, dL = 100.0 - a.Markets[c.LocoGoodId].Stock;
        Assert.True(Math.Abs(dR - X) <= 1e-9 * X && Math.Abs(dL - X) <= 1e-9 * X, $"在庫の減り：線路の財 {dR:R}・機関車 {dL:R}（x＝{X}）");
        Assert.True(Math.Abs(inv.Savings.Value) <= 1e-9 * X, $"貯蓄の残り {inv.Savings.Value:R}");
    }

    /// <summary>(1477) 買い手の州と売り手の州の陸の倍率（線路 0＝φ 0 の盤面・馬の地形の費用×LandSeaCostRatio・水運の州は水の費用）。試験が係数の表から自分で組む（エンジンの LandMul を呼ばない）。</summary>
    private static double HorseK(Coefficients c, Region x)
    {
        int ti = (int)x.Terrain;
        double bh = ti < c.TerrainHorseCost.Length ? c.TerrainHorseCost[ti] : 1.0;
        if (x.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) bh = c.TerrainWaterMajorCost;
        else if (x.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0) bh = c.TerrainWaterMinorCost;
        return bh * c.LandSeaCostRatio;
    }

    /// <summary>(1477) G4n′：貯蓄が〈州の在庫の区分〉と〈国の中の在庫の区分〉にまたがる。A に線路の財 0.5x（値段 1.5）・B に両方 100x（値段 1.0・運賃つきの値段 U）。
    /// 貯蓄＝0.8x を両方に買う額＝1.5×0.5x＋U×0.3x＋U×0.8x（折れ目 0.5x の先の区分で尽きる）。期待は手の式（運賃の率は道の距離と地形の表から試験が組む）。</summary>
    [Fact]
    public void G4n2_貯蓄が州と国の中の2区分にまたがれば_xは貯蓄で縮み_払いは量と運賃つきの値段の積()
    {
        const double Q = 0.8 * X;
        Assert.True(WantA.Value > 10 * X, $"前提：A の want {WantA.Value:R} が 10x を超えない");
        var bd = Board(false); var c = bd.C; var a = bd.A; var b = bd.B;
        Put(a, c.RailGoodId, 0.5 * X, 1.5); Put(b, c.RailGoodId, 100 * X, 1.0); Put(b, c.LocoGoodId, 100 * X, 1.0);
        double fr = c.FreightRatePer10Mm * (Km(a, b) * 0.5 * (HorseK(c, a) + HorseK(c, b))) / Diplomacy.DistanceNormKm;
        Assert.True(fr > 0 && double.IsFinite(fr), $"前提：運賃の率 {fr:R}");
        double u = 1.0 * (1.0 + fr);
        double s0 = 1.5 * 0.5 * X + u * (Q - 0.5 * X) + u * Q;
        var inv = a.Pops[a.InvestorPopIndex];
        inv.SetSavings(s0);
        Assert.Equal(s0, inv.Savings.Value);
        Transport.Step(bd.W, c);
        double dAr = 0.5 * X - a.Markets[c.RailGoodId].Stock, dBr = 100 * X - b.Markets[c.RailGoodId].Stock, dBl = 100 * X - b.Markets[c.LocoGoodId].Stock;
        Assert.True(Math.Abs(dAr - 0.5 * X) <= 1e-9 * X, $"A の線路の財の減り {dAr:R}（州の在庫 0.5x の全部）");
        // B の在庫は、A の後の州（代金を受けた B の投資家ほか）も対で買う＝B の減りは A の分（0.3x・0.8x）以上で、機関車の減り−線路の財の減り＝A が州で買った 0.5x。
        Assert.True(dBr >= (Q - 0.5 * X) * (1 - 1e-9) && dBl >= Q * (1 - 1e-9), $"B の減り：線路の財 {dBr:R}（0.3x 以上）・機関車 {dBl:R}（0.8x 以上）");
        Assert.True(Math.Abs(dBl - dBr - 0.5 * X) <= 1e-9 * X, $"B の機関車の減り−線路の財の減り {dBl - dBr:R}（0.5x）");
        // A が買った量は A の線路から読む（線路＝両方の財の量×TransportCapPerUnit÷地形）
        double qA = a.RailTrack * Terr(c, a) / c.TransportCapPerUnit / 2;
        Assert.True(Math.Abs(qA - Q) <= 1e-9 * Q, $"A が両方に買った量 {qA:R}・貯蓄で解いた量 0.8x＝{Q:R}");
        Assert.True(qA < WantA.Value, "x が want より小さくない（貯蓄で縮んでいない）");
        double paid = s0 - inv.Savings.Value, cost = 1.5 * dAr + u * (2 * qA - dAr);
        Assert.True(Math.Abs(paid - cost) <= 1e-9 * cost, $"払った額 {paid:R}・買った量×値段（運賃つき） {cost:R}");
        Assert.True(Math.Abs(inv.Savings.Value) <= 1e-9 * s0, $"貯蓄の残り {inv.Savings.Value:R}（貯蓄 {s0:R} の全部を使う）");
    }
}
