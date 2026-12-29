using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;
// (2086) c309ds 塵の桁の境界の機構の盤（線 塵・設計 D:/PoB_work/spare_1205/root1219_constr.md 1-4）。
// 買う口 InternationalMarket.Procure と船の買い Transport.ShipWant・PlanShips・BuyShips・国の中の買い ProcureNationalFrom は、
// 塵の桁（1e-9 以下）の量も 0 に削らず、正なら買って容量に足す・払いは買った量×値段（大きさで削らない）。
// 盤面は試験の中で置き、期待の値は盤に置いた数（在庫・貯蓄・値段）から書く（エンジンの出力から作らない）。
// 旧の形（1e-9 の境界）では D1〜D6 が全て赤・突然変異ごとの赤は measurements/m2100_20261220_prereg_ds.txt の表（(2100) c313ds＝線 塵の 3 回目で写した・D4 にお金の側を足した）。
public class DustBoundaryTests
{
    const int G = Catalog.CoalId;
    private static Simulation Board() { var s = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()); s.Run(2); return s; }

    /// <summary>国の全ての貯蓄と国庫を 0 にし、買い手（買う州でない州の POP＝売りの受け手にならない）だけに貯蓄 s0 を置く。</summary>
    private static Pop OnlyBuyer(World w, Region market, double s0)
    {
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.SetSavings(0);
        w.SetTreasuryRaw(0);
        var other = w.Regions.FirstOrDefault(r => !ReferenceEquals(r, market) && r.Pops.Count > 0);
        Assert.True(other is not null, "前提：買う州でない州が無い");
        var buyer = other!.Pops.OrderByDescending(p => p.Size).First();
        buyer.SetSavings(s0);
        return buyer;
    }

    /// <summary>国の貯蓄の和＋国庫（買い手を除く）＝売りの受け取りの和（盤は買い手の外を 0 に置いた）。</summary>
    private static double Received(World w, Pop buyer)
    {
        double t = w.Treasury.Value;
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!ReferenceEquals(p, buyer)) t += p.Savings.Value;
        return t;
    }

    /// <summary>D1：在庫が塵（1e-10）でも、値段が正で買い手の貯蓄が足りれば在庫を買い切る（在庫の確かめ :119 と買えた量の確かめ :123）。
    /// お金：買い手の貯蓄の減り＝売りの受け取り＝買った量×値段。</summary>
    [Fact]
    public void D1_在庫が塵でも買える()
    {
        var s = Board(); var w = s.World; var r = w.Region; var m = r.Markets[G];
        const double price = 1.0, stock = 1e-10, s0 = 1e-9;
        var buyer = OnlyBuyer(w, r, s0);
        m.Price = price; m.Stock = stock; double sold0 = m.LastSold;
        Assert.True(s0 >= stock * price, "前提：買い手の貯蓄が在庫の代金に足りない");
        double got = InternationalMarket.Procure(w, r, G, 1.0, buyer);
        Assert.Equal(stock, got);
        Assert.Equal(0.0, m.Stock);
        Assert.True(m.LastSold > sold0, $"販売 {sold0}→{m.LastSold}");
        double spent = s0 - buyer.Savings.Value, recv = Received(w, buyer), pay = stock * price;
        Assert.True(System.Math.Abs(spent - pay) <= 1e-9 * pay, $"買い手の貯蓄の減り {spent:R} ≠ 買った量×値段 {pay:R}");
        Assert.True(System.Math.Abs(recv - pay) <= 1e-9 * pay, $"売りの受け取り {recv:R} ≠ 買った量×値段 {pay:R}");
    }

    /// <summary>D2：買い手の貯蓄が塵（1e-12）なら、払える分（貯蓄÷値段）だけ買う＝0 に削らない（:123）。
    /// お金：買い手の貯蓄の減り＝売りの受け取り＝買った量×値段＝貯蓄の全て。</summary>
    [Fact]
    public void D2_貯蓄が塵なら払える分だけ買う()
    {
        var s = Board(); var w = s.World; var r = w.Region; var m = r.Markets[G];
        const double price = 1.0, s0 = 1e-12;
        var buyer = OnlyBuyer(w, r, s0);
        m.Price = price; m.Stock = 20.0;
        double got = InternationalMarket.Procure(w, r, G, 5.0, buyer);
        Assert.Equal(s0 / price, got);
        Assert.True(m.Stock < 20.0, $"在庫 {m.Stock}");
        double spent = s0 - buyer.Savings.Value, recv = Received(w, buyer), pay = got * price;
        Assert.True(System.Math.Abs(spent - pay) <= 1e-9 * pay, $"買い手の貯蓄の減り {spent:R} ≠ 買った量×値段 {pay:R}");
        Assert.True(System.Math.Abs(recv - pay) <= 1e-9 * pay, $"売りの受け取り {recv:R} ≠ 買った量×値段 {pay:R}");
    }

    /// <summary>D3：船の買いの 1 単位の数が塵（約 1e-10）でも 0 にしない（:131）。容量が不動点（目標）ちょうどの国の保ちの買い＝沈んだ分÷1 単位の容量÷投資家の居る州の数。</summary>
    [Fact]
    public void D3_船の1単位の数が塵でも0にしない()
    {
        var s = Board(); var w = s.World; var c = w.Coef;
        Assert.True(c.TransportDecay > 0 && c.ShipLoadPerUnit > 0, "前提：減耗と 1 単位の容量が正");
        int regs = w.Regions.Count(r => r.InvestorPopIndex >= 0);
        Assert.True(regs > 0, "前提：投資家の居る州が無い");
        double cap = 1e-10 * c.ShipLoadPerUnit / c.TransportDecay;   // 沈んだ分÷1 単位の容量 ≈ 1e-10
        double units = (cap - cap * (1 - c.TransportDecay)) / c.ShipLoadPerUnit;   // 盤の数から手で書く（減耗の率×容量÷1 単位の容量）
        double per = Transport.ShipWant(w, c, cap, cap);
        Assert.True(units > 0 && units < 1e-9, $"前提：1 単位の数 {units} が塵でない");
        Assert.True(per > 0, $"国の 1 単位の数 {per}");
        double expect = units;   // 国で 1 つの量（州の数で割らない）
        Assert.True(System.Math.Abs(per - expect) <= 1e-6 * expect, $"国の 1 単位の数 {per} ≠ {expect}");
    }

    /// <summary>D4：月の歩で船の買い手の貯蓄が塵なら、買えた塵の量も容量に足す（:189 と :123）。
    /// (2100) お金の側を足した：船の買い手は州の商人（Transport.cs:183）。売り手の出来高が 0 なら払いは商人そのものへ回り（InternationalMarket.cs:102）払い手と受け手が同じ＝貯蓄で払いが見えない。
    /// そこで盤に足す：国の全ての貯蓄と国庫を 0 に置き、船の財の作り手の出来高を 1 に置く（払いは作り手の層〔持ち主・働き手・地代の枠〕と国庫へ）。
    /// お金：商人（買い手）の貯蓄の減りの和＝商人の外の受け取りの和＝買った量の和×値段（相対 1e-9）。</summary>
    [Fact]
    public void D4_買えた量が塵でも容量に足す()
    {
        // 1 国だけの Simulation は交易の潜在量が無く船の目標が 0＝世界（NullAgent・種 1789）を 2 四半期回した盤で、目標が正の最初の国を読む
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        sim.Run(2);
        var w = sim.Nations.Select(n => n.World).First(x => Transport.Target(x, x.Coef) > 0 && x.Regions.Any(r => r.InvestorPopIndex >= 0)); var c = w.Coef;
        w.ShipCapacity = 0;
        Assert.True(Transport.Target(w, c) > 0, "前提：船の目標が 0");
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.SetSavings(0);   // (2100) お金の盤：受け取りを塵の桁で読めるように
        w.SetTreasuryRaw(0);
        int buyers = 0, sellersAll = 0;
        var merchants = new System.Collections.Generic.List<Pop>();
        foreach (var r in w.Regions)
        {
            r.IsPort = true;   // 港までの陸の運賃を消す（運賃は ShipBuyNationTests の S5 が見る）
            foreach (int gi in c.ShipGoodIds) { var m = r.Markets[gi]; m.Stock = r.InvestorPopIndex >= 0 ? 1e6 : 0; m.Price = 1.0; }   // 船は投資家の居る州にだけ在る（その州は売り手が居ることを下で確かめる）
            foreach (var pr in r.Producers) if (r.InvestorPopIndex < 0 && System.Array.IndexOf(c.ShipGoodIds, pr.GoodId) >= 0) pr.Capacity = 0;
            if (r.MerchantPopIndex >= 0) { r.Pops[r.MerchantPopIndex].SetSavings(1e-12); merchants.Add(r.Pops[r.MerchantPopIndex]); }
            if (r.InvestorPopIndex >= 0) { r.Pops[r.InvestorPopIndex].SetSavings(1e-12); buyers++; }
            if (r.InvestorPopIndex < 0) continue;
            // (2100) 前提：買い手（商人）は受け手にならない＝船の財の売り手が居て、その持ち主・働き手・聖職者・投資家の層は商人でない
            Assert.True(r.MerchantPopIndex >= 0, $"前提：{r.Name} に商人の層が無い");
            int sellers = 0;
            foreach (var pr in r.Producers)
            {
                if (System.Array.IndexOf(c.ShipGoodIds, pr.GoodId) < 0) continue;
                Assert.True(pr.OwnerPopIndex >= 0 && pr.OwnerPopIndex < r.Pops.Count && pr.LaborPopIndex >= 0 && pr.LaborPopIndex < r.Pops.Count, $"前提：{r.Name} の売り手の層の番号");
                Assert.True(pr.OwnerPopIndex != r.MerchantPopIndex && pr.LaborPopIndex != r.MerchantPopIndex && r.ClergyPopIndex != r.MerchantPopIndex && r.InvestorPopIndex != r.MerchantPopIndex, $"前提：{r.Name} で商人が受け手の層に重なる");
                Assert.False(pr.IsRgo, $"前提：{r.Name} の船の作り手が原料の作り手（不在地主の道）");
                pr.Output = 1.0; pr.LastInputFill = 1.0; sellers++;   // (2102) c314lb 出来高＝作った量（売上の分けの読み手 MadeOutput＝Output×LastInputFill）を 1 に置く
            }
            Assert.True(sellers > 0, $"前提：{r.Name} に船の財の売り手が居ない");
            sellersAll += sellers;
        }
        Assert.True(buyers > 0, "前提：投資家の居る州が無い");
        Assert.True(sellersAll >= buyers, $"前提：売り手の数の和 {sellersAll} が投資家の居る州の数 {buyers} より少ない");   // (2100) 対照の件数（追記1）
        Assert.False(Transport.RailBuyGate(w), "前提：鉄道の買い（投資家が払う別の道）が開いている");   // (2100) この月の払いは船の買いだけ
        Assert.True(w.ShipSteamShare.Value == 0, "前提：汽船の割合が正（燃料の買いの道が開く）");
        double per0 = Transport.ShipWant(w, c, Transport.Target(w, c), 0.0);   // (2100) 追記4：国の欲しい量（月の初めの容量 0）
        Assert.True(per0 >= 1e-12, $"前提：州ごとの欲しい量 {per0:R} が買い手の貯蓄 1e-12÷値段 1 より小さい");
        var sav0 = w.Regions.SelectMany(r => r.Pops).ToDictionary(p => p, p => p.Savings.Value);
        double tr0 = w.Treasury.Value;
        SeaBoard.Month(w, c);
        Assert.True(w.ShipCapacity > 0, $"容量 {w.ShipCapacity}");
        // (2100) 追記1：買った量の和は船の容量の増え÷1 単位の容量（帆船の倍率 1）で読む＝在庫 1e6 から 1e-12 の減りは double で表せない（試験のバグ・観測の量の取り違え）
        Assert.True(w.ShipSteamShare.Value == 0, $"前提：月の後の汽船の割合 {w.ShipSteamShare.Value}（汽船を買った＝倍率が 1 でない）");
        double pay = w.ShipCapacity / c.ShipLoadPerUnit * 1.0;   // 買った量の和×値段（値段は盤で 1・月の初めの容量 0）
        double spent = 0, recv = w.Treasury.Value - tr0;
        foreach (var kv in sav0) { double d = kv.Key.Savings.Value - kv.Value; if (merchants.Contains(kv.Key)) spent -= d; else recv += d; }
        Assert.True(pay > 0, $"買った量の和 {pay:R}");
        Assert.True(System.Math.Abs(spent - pay) <= 1e-9 * pay, $"商人の貯蓄の減りの和 {spent:R} ≠ 買った量×値段 {pay:R}");
        Assert.True(System.Math.Abs(recv - pay) <= 1e-9 * pay, $"商人の外の受け取りの和 {recv:R} ≠ 買った量×値段 {pay:R}");
        double payBoard = merchants.Count * 1e-12;   // 盤の数から＝払い手は国の全ての商人・1 人の貯蓄 1e-12・値段 1＝貯蓄の和で払える分だけ買う
        Assert.True(System.Math.Abs(pay - payBoard) <= 1e-9 * payBoard, $"買った量×値段 {pay:R} ≠ 商人の数×1 人の貯蓄 {payBoard:R}");
    }

    /// <summary>D5：国の中の買い（線路の足りない分）で売り手の州の在庫が塵（1e-10）でも、買えた量を返す（:322）。運賃の率 0 の源を盤で置く。
    /// お金：買い手の貯蓄の減り＝売りの受け取り＝買った量×値段。</summary>
    [Fact]
    public void D5_国の中の買いの塵も返す()
    {
        var s = Board(); var w = s.World; var src = w.Region; var m = src.Markets[G];
        const double price = 1.0, stock = 1e-10, s0 = 2e-9;
        var buyer = OnlyBuyer(w, src, s0);
        m.Price = price; m.Stock = stock;
        var ns = new Transport.NationalSrc(src, price, 0.0, 1.0, 1.0, 1.0, 1.0);
        Assert.True(System.Math.Min(1.0, s0 / price) > 1e-9, "前提：買いの量が :319 の境界を超えない");
        double got = Transport.ProcureNationalFrom(w, G, 1.0, buyer, ns);
        Assert.Equal(stock, got);
        Assert.Equal(0.0, m.Stock);
        double spent = s0 - buyer.Savings.Value, recv = Received(w, buyer), pay = stock * price;
        Assert.True(System.Math.Abs(spent - pay) <= 1e-9 * pay, $"買い手の貯蓄の減り {spent:R} ≠ 買った量×値段 {pay:R}");
        Assert.True(System.Math.Abs(recv - pay) <= 1e-9 * pay, $"売りの受け取り {recv:R} ≠ 買った量×値段 {pay:R}");
    }

    /// <summary>D6：(2100) 追記4。値段が塵（1e-10）でも正なら、在庫を買い切る（:119 の値段の側＝0 避けだけを残す）。
    /// お金：買い手の貯蓄の減り＝売りの受け取り＝買った量×値段。</summary>
    [Fact]
    public void D6_値段が塵でも買える()
    {
        var s = Board(); var w = s.World; var r = w.Region; var m = r.Markets[G];
        const double price = 1e-10, stock = 2.0, want = 5.0, s0 = 1e-9;
        var buyer = OnlyBuyer(w, r, s0);
        m.Price = price; m.Stock = stock; double sold0 = m.LastSold;
        Assert.True(s0 >= stock * price && want >= stock, "前提：買い手の貯蓄か欲しい量が在庫に足りない");
        double got = InternationalMarket.Procure(w, r, G, want, buyer);
        Assert.Equal(stock, got);
        Assert.Equal(0.0, m.Stock);
        Assert.True(m.LastSold > sold0, $"販売 {sold0}→{m.LastSold}");
        double spent = s0 - buyer.Savings.Value, recv = Received(w, buyer), pay = stock * price;
        Assert.True(System.Math.Abs(spent - pay) <= 1e-9 * pay, $"買い手の貯蓄の減り {spent:R} ≠ 買った量×値段 {pay:R}");
        Assert.True(System.Math.Abs(recv - pay) <= 1e-9 * pay, $"売りの受け取り {recv:R} ≠ 買った量×値段 {pay:R}");
    }
}
