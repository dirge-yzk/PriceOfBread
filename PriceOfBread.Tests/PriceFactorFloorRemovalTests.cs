using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1939) 線ロ：需要の値段の因子の下の留め（旧 0.4）を係数ごと消した機構の試験。
/// 盤面は英国の開幕（単一の州）に在庫と貯蓄を置いた 1 か月。値段を 2 通りに置いて、同じ盤面の欲しい量（市場の LastDemand）の比を見る。
/// 期待は実装の式を呼ばず、試験の側の手の算術（衣料の弾力 0.6〔goods.json の literal〕と値段の比）で書く。
/// ①高い側：参照の 8 倍と 16 倍はどちらも旧の留めの下（(1÷0.4)^(1÷0.6)＝4.61 倍より上）＝旧なら比は 1・新なら (8÷16)^0.6。
/// ②安い側：参照の 1/8 と 1/16 はどちらも日用品の上の留め 2.5 より上＝上の留めが効いたままなら比は 1。
/// ③食の財：パンの値段を 10 倍にしても、主食の欲しい量の和（計器 FdDiag の Desired）は市場の必要の和（MarketNeed）のまま＝食の財は値段の冪を掛けない（(1944) c275ff の改め：(1935) の食の混ざりで旧の DesiredOld は消えた・肉 3 財は籠に入れない盤面）。
/// 計器 FdDiag（静的な旗 <see cref="Instruments.On"/> を触る）を使うので`Instruments` 収集で直列に回す。</summary>
[Collection("Instruments")]
public class PriceFactorFloorRemovalTests
{
    const double ClothingElasticity = 0.6;   // goods.json の衣料の弾力（literal）

    static Region Month(int good, double ratio, bool ins = false, bool noMeat = false)
    {
        bool saved = Instruments.On;
        Instruments.On = ins;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0;
            if (noMeat) StapleTwoTierTests.NoMeat(r);   // (1944) 肉 3 財を籠に効かせない盤面（主食の欲しい量の和＝市場の必要の和を読むため）
            foreach (var p in r.Pops) p.SetSavings(1e12);   // 予算が縛らない盤面
            foreach (var m in r.Markets) if (m is not null) m.Stock = 1e9;   // 在庫が縛らない盤面
            r.Markets[good].Price = ratio * Catalog.RefPrices[good];
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return r;
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void 高い財の欲しい量は旧の留めの下でも値段で下がる()
    {
        int g = Catalog.ClothingId;
        Assert.Equal(ClothingElasticity, Catalog.Goods[g].Elasticity);
        double d8 = Month(g, 8.0).Markets[g].LastDemand, d16 = Month(g, 16.0).Markets[g].LastDemand;
        Assert.True(d8 > 0 && d16 > 0, $"欲しい量が 0（d8={d8}・d16={d16}）＝盤面が読めていない");
        double expect = System.Math.Pow(8.0 / 16.0, ClothingElasticity);   // 0.6598…（旧の留めなら 1）
        Assert.InRange(d16 / d8, expect * (1 - 1e-9), expect * (1 + 1e-9));
    }

    [Fact]
    public void 安い財の欲しい量は上の留めで止まる()
    {
        int g = Catalog.ClothingId;
        double a = Month(g, 1.0 / 8.0).Markets[g].LastDemand, b = Month(g, 1.0 / 16.0).Markets[g].LastDemand;
        Assert.True(a > 0, $"欲しい量が 0（a={a}）");
        Assert.Equal(1.0, b / a, 12);   // 上の留めが外れたら (16÷8)^0.6＝1.516
    }

    [Fact]
    public void 食の財の欲しい量の和は値段によらず市場の必要のまま()
    {
        int g = Catalog.BreadId;
        var lo = Instruments.FdDiagOf(Month(g, 1.0, ins: true, noMeat: true))!;
        var hi = Instruments.FdDiagOf(Month(g, 10.0, ins: true, noMeat: true))!;
        Assert.True(lo.MarketNeed > 0 && hi.MarketNeed > 0, $"市場の必要が 0（{lo.MarketNeed}・{hi.MarketNeed}）");
        Assert.InRange(lo.MarketNeed / hi.MarketNeed, 1 - 1e-12, 1 + 1e-12);   // 必要は値段に依らない（盤面の対照）
        Assert.InRange(lo.Desired / lo.MarketNeed, 1 - 1e-9, 1 + 1e-9);
        Assert.InRange(hi.Desired / hi.MarketNeed, 1 - 1e-9, 1 + 1e-9);   // パンの弾力 0.3 の冪を掛けたらパンの分が 10^-0.3＝0.50 倍に下がり和が必要を割る
    }
}
