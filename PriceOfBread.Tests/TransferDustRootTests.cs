using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2098) c312dr 塵の根の線：お金を移す口の小さな額の崖（World.Transfer の受け手の重みの和・Pop.Take の払い手の保有の和・Pop.Distribute の配りの和・
/// PaySales の売上の分け・MintGold の鋳造の払いの分け）を〈0 より大〉へそろえた形と、World.Transfer の不変条件の例外（換算した額が有限でない）の番人。
/// 事前登録 measurements/m2098_20261220_prereg_dr.txt の 5.（盤）と 6.（突然変異の表）。期待の値は盤に置いた数から手で書く（エンジンの式を写さない）。
/// 縮めた組（倍率 1e-289）は境界を 1e-12 に置く突然変異を赤にするため（最も小さい値 1e-300 は非正規化数の上）。</summary>
[Collection("Instruments")]
public class TransferDustRootTests
{
    private static World Gt() => new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true }.Nations[0].World;
    private static void Rel(double want, double got, double tol, string msg) => Assert.True(Math.Abs(got - want) <= tol * Math.Abs(want), $"{msg}: 期待 {want:R} 実際 {got:R}");

    /// <summary>M1（World.cs:549・額の重み）：払い手（貯蓄 2e-9）から重み 3e-11・1e-11 の 2 人へ 4e-11。旧の 1e-9 の境界では受け手不在と読んで 0。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1e-289)]
    public void M1_受け手の重みの和が塵でも額の比で配る(double k)
    {
        var w = Gt();
        var payer = new Pop { Size = 1, Savings = new MoneyStock(2e-9 * k) };
        var a = new Pop { Size = 1, Savings = new MoneyStock(0) }; var b = new Pop { Size = 1, Savings = new MoneyStock(0) };
        double moved = World.Transfer((w, [payer]), (w, [a, b], [3e-11 * k, 1e-11 * k]), 4e-11 * k);
        Rel(4e-11 * k, moved, 1e-9, "動いた額");
        Rel(4e-11 * k, 2e-9 * k - payer.Savings.Value, 1e-9, "払い手の減り");
        Rel(3e-11 * k, a.Savings.Value, 1e-9, "受け手 a");
        Rel(1e-11 * k, b.Savings.Value, 1e-9, "受け手 b");
    }

    /// <summary>M2（Model.cs:203）：払い手 2 人（貯蓄 5e-10・3e-10＝保有の和 8e-10）から受け手 1 人（頭数 1）へ 6e-10。保有の比で −3.75e-10・−2.25e-10。旧の保有の床 1e-9 では 0。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1e-289)]
    public void M2_払い手の保有の和が塵でも保有の比で取る(double k)
    {
        var w = Gt();
        var p = new Pop { Size = 1, Savings = new MoneyStock(5e-10 * k) }; var q = new Pop { Size = 1, Savings = new MoneyStock(3e-10 * k) };
        var c = new Pop { Size = 1, Savings = new MoneyStock(0) };
        double moved = World.Transfer((w, [p, q]), (w, [c], null), 6e-10 * k);
        Rel(6e-10 * k, moved, 1e-9, "動いた額");
        Rel(3.75e-10 * k, 5e-10 * k - p.Savings.Value, 1e-9, "払い手 p の減り");
        Rel(2.25e-10 * k, 3e-10 * k - q.Savings.Value, 1e-9, "払い手 q の減り");
        Rel(6e-10 * k, c.Savings.Value, 1e-9, "受け手の増え");
    }

    /// <summary>M3（Model.cs:174）：重みの和 8e-10 でも配り切る（a ＋0.25・b ＋0.75・返り値 0）。旧の 1e-9 の境界では額を返して配らない。</summary>
    [Fact]
    public void M3_配りの和が塵でも配り切る()
    {
        var a = new Pop { Size = 1, Savings = new MoneyStock(0) }; var b = new Pop { Size = 1, Savings = new MoneyStock(0) };
        Assert.Equal(0.0, Pop.Distribute([a, b], 1.0, [2e-10, 6e-10]));
        Rel(0.25, a.Savings.Value, 1e-12, "a");
        Rel(0.75, b.Savings.Value, 1e-12, "b");
    }

    /// <summary>M5（Model.cs:174・非正規化数）：重み 5e-324×2（和 1e-323）でも 1e10 を配り切り、非有限を出さない。</summary>
    [Fact]
    public void M5_非正規化の重みでも配り切り非有限を出さない()
    {
        var a = new Pop { Size = 1, Savings = new MoneyStock(0) }; var b = new Pop { Size = 1, Savings = new MoneyStock(0) };
        Assert.True(double.Epsilon > 0 && double.Epsilon < 1e-320);   // 前提：重みは非正規化数
        Assert.Equal(0.0, Pop.Distribute([a, b], 1e10, [double.Epsilon, double.Epsilon]));
        Assert.True(double.IsFinite(a.Savings.Value) && double.IsFinite(b.Savings.Value), $"非有限（{a.Savings.Value}・{b.Savings.Value}）");
        Rel(1e10, a.Savings.Value + b.Savings.Value, 1e-12, "配った額の和");
    }

    /// <summary>盤：仏の 1 国の首都の州に財 g の新しい作り手 2 人（作った量 out0・out1・地代の割合 0.25・国の取り分 0）。その州のその財のほかの売り手の作った量は 0。
    /// 持ち主と働き手は商人と重ならない別の層。受け手と商人の貯蓄 0。</summary>
    private static (Simulation Sim, World W, Region R, Producer A, Producer B, Pop Merchant) SalesBoard(int g, double out0, double out1)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        var w = sim.World; var r = w.Region;
        int mi = r.MerchantPopIndex;
        Assert.True(mi >= 0 && mi < r.Pops.Count, "前提：首都の州に商人の層");
        int oi = Enumerable.Range(0, r.Pops.Count).First(i => i != mi);
        int li = Enumerable.Range(0, r.Pops.Count).First(i => i != mi && i != oi);
        foreach (var p in r.Producers) if (p.GoodId == g) p.Output = 0;
        var pa = new Producer { GoodId = g, OwnerPopIndex = oi, LaborPopIndex = li, Output = out0, RentShare = new Share(0.25), LastRevenue = 0, LastCost = 0 };
        var pb = new Producer { GoodId = g, OwnerPopIndex = oi, LaborPopIndex = li, Output = out1, RentShare = new Share(0.25), LastRevenue = 0, LastCost = 0 };
        r.Producers.Add(pa); r.Producers.Add(pb);
        Assert.Equal(0.0, r.Producers.Where(p => p.GoodId == g && !ReferenceEquals(p, pa) && !ReferenceEquals(p, pb)).Sum(p => p.Output));   // 前提：ほかの売り手の作った量 0
        Assert.True(pa.LandShares is null && pb.LandShares is null && !pa.IsRgo && !pb.IsRgo, "前提：地代は持ち主へ（土地の持ち分なし）");
        Assert.Equal(0.0, World.StateProfitShare(pa)); Assert.Equal(0.0, World.StateProfitShare(pb));   // 前提：国の取り分 0
        Assert.True(oi != mi && li != mi, "前提：商人の層は持ち主とも働き手とも重ならない");
        r.Pops[oi].SetSavings(0); r.Pops[li].SetSavings(0); r.Pops[mi].SetSavings(0);
        Assert.Equal(0.0, pa.LastRevenue + pa.LastCost + pb.LastRevenue + pb.LastCost);   // 前提：作り手の帳は 0
        return (sim, w, r, pa, pb, r.Pops[mi]);
    }

    /// <summary>M4（InternationalMarket.cs:63）：州の売り手の作った量 4e-10・1e-10（和 5e-10）でも売上 1.0 を作った量の比で作り手へ（帳の売上 0.8・0.2）・商人は受けない。
    /// 旧の 1e-9 の境界では商人が全てを受ける。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1e-289)]
    public void M4_作った量の和が塵でも売上を作り手へ分ける(double k)
    {
        var (_, w, r, pa, pb, mer) = SalesBoard(Catalog.FlourId, 4e-10 * k, 1e-10 * k);
        var buyer = w.Regions.First(x => !ReferenceEquals(x, r)).Pops.First(p => p.Size > 1e-6);
        Assert.DoesNotContain(buyer, r.Pops);   // 前提：買い手は受け手にならない
        buyer.SetSavings(2 * k);
        var s0 = r.Pops.Select(p => p.Savings.Value).ToArray();
        InternationalMarket.PaySales((w, [buyer]), r, Catalog.FlourId, 1.0 * k, w);
        Rel(0.8 * k, pa.LastRevenue, 1e-9, "作り手 a の帳の売上");
        Rel(0.2 * k, pb.LastRevenue, 1e-9, "作り手 b の帳の売上");
        Assert.Equal(0.0, mer.Savings.Value);   // 商人は受けない
        Rel(1.0 * k, r.Pops.Select((p, i) => p.Savings.Value - s0[i]).Sum(), 1e-9, "州の POP の受けの和");
        Rel(1.0 * k, 2 * k - buyer.Savings.Value, 1e-9, "買い手の減り");
    }

    /// <summary>M6（Simulation.cs:2319・鋳造）：銀本位の首都の州の銀の作り手 2 人の作った量 3e-13・1e-13（和 4e-13）・輸入 0＝鋳造の払いは全て作り手へ（帳の売上の比 3：1）・商人は受けない。
    /// 旧の 1e-12 の境界では全てを商人へ。値段は平価の下＝自由鋳造の床の枝（準備の不足の予算 0）。</summary>
    [Fact]
    public void M6_鋳造の作った量が塵でも作り手へ払う()
    {
        var (sim, w, r, pa, pb, mer) = SalesBoard(Catalog.SilverId, 3e-13, 1e-13);
        w.Coef.MintReserveTargetWeight = 0.0;   // 準備の不足の予算 0＝市場買いは立たない
        w.Coef.MintParitySells = 0.0;
        w.MonetaryLaw = MonetaryStandardLaw.Silver;
        w.GoldReserveQty = 0;                   // 隔離：銀本位で金の準備を投げ売る道を閉じる
        foreach (var other in w.Regions)
            if (!ReferenceEquals(other, r) && other.GoodOf(Catalog.SilverId) is not null) other.Markets[Catalog.SilverId].Stock = 0;
        Assert.True(r.GoodOf(Catalog.SilverId) is not null, "前提：首都の州に銀の市場");
        var m = r.Markets[Catalog.SilverId];
        double parity = Catalog.RefPrices[Catalog.SilverId];
        m.Price = parity * 0.5; m.Stock = 1000; m.PrevImport = 0; m.LastImport = 0; m.LastProduced = 1;
        Assert.True(m.Stock * w.Coef.MintFloorBuyRatePerMonth.Value > 1e-12, "前提：買う量が 1e-12 を越える");
        double res0 = w.SilverReserveQty;
        Mint(sim);
        double qty = w.SilverReserveQty - res0;
        Assert.True(qty > 1e-12, $"鋳造が立っていない（{qty}）");
        Rel(3.0, pa.LastRevenue / pb.LastRevenue, 1e-9, "帳の売上の比");
        Rel(qty * parity, pa.LastRevenue + pb.LastRevenue, 1e-9, "帳の売上の和＝鋳造の払い（買った量×平価）");
        Assert.Equal(0.0, mer.Savings.Value);   // 商人は受けない
    }

    private static void Mint(Simulation sim)
    {
        var mint = typeof(Simulation).GetMethod("MintGold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(mint);
        mint!.Invoke(sim, null);
    }

    /// <summary>G1（World.cs:563・受け手が POP）：払い手の国の換算の率が +∞＝受け手の通貨の額が有限でない＝不変条件の例外（黙って額が消えない）。</summary>
    [Fact]
    public void G1_換算した額が有限でなければ例外_受け手がPOP()
    {
        var (uk, fr) = Two();
        uk.ExchangeRate = double.PositiveInfinity;
        Assert.True(double.IsPositiveInfinity(uk.FxRate) && fr.FxRate > 0 && double.IsFinite(fr.FxRate), "前提：英の率だけ +∞");
        var payer = new Pop { Size = 1, Savings = new MoneyStock(10) }; var recv = new Pop { Size = 1, Savings = new MoneyStock(0) };
        Assert.Throws<InvariantViolationException>(() => World.Transfer((uk, [payer]), (fr, [recv], null), 1.0));
    }

    /// <summary>G2（World.cs:563・受け手が国庫）：同じ盤で受け手が国庫でも同じ例外（申し送り 4）。</summary>
    [Fact]
    public void G2_換算した額が有限でなければ例外_受け手が国庫()
    {
        var (uk, fr) = Two();
        uk.ExchangeRate = double.PositiveInfinity;
        var payer = new Pop { Size = 1, Savings = new MoneyStock(10) };
        Assert.Throws<InvariantViolationException>(() => World.Transfer((uk, [payer]), (fr, null, null), 1.0));
    }

    private static (World, World) Two()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        return (sim.Nations[0].World, sim.Nations[1].World);
    }
}
