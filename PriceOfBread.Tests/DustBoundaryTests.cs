using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;
// (2086) c309ds 塵の桁の境界の機構の盤（線 塵・設計 D:/PoB_work/spare_1205/root1219_constr.md 1-4）。
// 買う口 InternationalMarket.Procure と船の買い Transport.ShipWantPerRegion・BuyToward・国の中の買い ProcureNationalFrom は、
// 塵の桁（1e-9 以下）の量も 0 に削らず、正なら買って容量に足す・払いは買った量×値段（大きさで削らない）。
// 盤面は試験の中で置き、期待の値は盤に置いた数（在庫・貯蓄・値段）から書く（エンジンの出力から作らない）。
// 旧の形（1e-9 の境界）では D1〜D5 が全て赤・突然変異ごとの赤は measurements/m2086_20261219_prereg_ds.txt の表。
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
        Assert.True(c.TransportDecay > 0 && c.TransportCapPerUnit > 0, "前提：減耗と 1 単位の容量が正");
        int regs = w.Regions.Count(r => r.InvestorPopIndex >= 0);
        Assert.True(regs > 0, "前提：投資家の居る州が無い");
        double cap = 1e-10 * c.TransportCapPerUnit / c.TransportDecay;   // 沈んだ分÷1 単位の容量 ≈ 1e-10
        double units = (cap - cap * (1 - c.TransportDecay)) / c.TransportCapPerUnit;   // 盤の数から手で書く（減耗の率×容量÷1 単位の容量）
        double per = Transport.ShipWantPerRegion(w, c, cap, cap);
        Assert.True(units > 0 && units < 1e-9, $"前提：1 単位の数 {units} が塵でない");
        Assert.True(per > 0, $"州ごとの 1 単位の数 {per}");
        double expect = units / regs;
        Assert.True(System.Math.Abs(per - expect) <= 1e-6 * expect, $"州ごとの 1 単位の数 {per} ≠ {expect}");
    }

    /// <summary>D4：月の歩で船の買い手の貯蓄が塵なら、買えた塵の量も容量に足す（:189 と :123）。</summary>
    [Fact]
    public void D4_買えた量が塵でも容量に足す()
    {
        // 1 国だけの Simulation は交易の潜在量が無く船の目標が 0＝世界（NullAgent・種 1789）を 2 四半期回した盤で、目標が正の最初の国を読む
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        sim.Run(2);
        var w = sim.Nations.Select(n => n.World).First(x => Transport.Target(x, x.Coef) > 0 && x.Regions.Any(r => r.InvestorPopIndex >= 0)); var c = w.Coef;
        w.ShipCapacity = 0;
        Assert.True(Transport.Target(w, c) > 0, "前提：船の目標が 0");
        int buyers = 0;
        foreach (var r in w.Regions)
        {
            foreach (int gi in c.ShipGoodIds) { var m = r.Markets[gi]; m.Stock = 1e6; m.Price = 1.0; }
            if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(1e-12);
            if (r.InvestorPopIndex >= 0) { r.Pops[r.InvestorPopIndex].SetSavings(1e-12); buyers++; }
        }
        Assert.True(buyers > 0, "前提：投資家の居る州が無い");
        Transport.Step(w, c);
        Assert.True(w.ShipCapacity > 0, $"容量 {w.ShipCapacity}");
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
}
