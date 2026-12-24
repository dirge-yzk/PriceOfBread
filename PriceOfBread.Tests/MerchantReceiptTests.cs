using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>下見の腕 arms11/flow：国内の売り上げのうち商人の取り分＝売り上げ×先月の荷÷(先月の荷＋その月に作った量)。誰も作らなかった月は全額。
/// 期待は盤に置いた荷と、市場の公の欄（作った量・売れた量・値段）からの手の算術で、本体の関数から作らない。</summary>
public class MerchantReceiptTests
{
    private const int Y = Catalog.FurnitureId;

    private static (Region R, Producer Maker, Pop Mer) Board()
    {
        var d = Catalog.Goods[Y];
        var good = new Good { Id = Y, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = 1.0, Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable };
        var mk = new Market[Catalog.Goods.Length]; for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, TargetStock = 1 };
        var maker = new Producer { GoodId = Y, Productivity = 0.05, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 1, RentShare = default, Output = 5, IsRgo = true };
        var mer = new Pop { ClassId = 4, ClassName = "商人", IsUrban = true, Size = 10, Savings = new MoneyStock(1e5) };
        var r = new Region { Id = 0, Name = "盤", Goods = [good], Producers = [maker], Markets = mk, MerchantPopIndex = 2,
            Pops = [new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) }, new Pop { ClassId = 3, ClassName = "資本家", IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) }, mer] };
        return (r, maker, mer);
    }

    /// <summary>月ごとの荷（0・小さい・大きい）と、作る月・作らない月・作り手が消えた月を通す。商人の側と作り手の側を別々に手の数と比べ、和が売り上げになる事も見る。</summary>
    [Fact]
    public void 商人と作り手の受け取りは荷と作った量の比で分かれ和は売り上げ()
    {
        var (r, maker, mer) = Board(); var c = new Coefficients { MerchantMargin = 0 }; var m = r.Markets[Y];
        double[] cargo = [0, 0, 40, 0, 0, 3, 200, 3, 0, 0, 15, 15, 0, 0]; var idler = new Producer { GoodId = Y, LaborPopIndex = 0, OwnerPopIndex = 1, IsRgo = true }; int both = 0, noCargo = 0, idle = 0, gone = 0;
        for (int t = 0; t < cargo.Length * 3; t++)
        {
            double q = cargo[t % cargo.Length];
            if (t < 38) r.Producers[0] = t % 5 == 4 ? idler : maker; else r.Producers.Clear();   // 作る月・作り手は居るが作らない月・作り手の居ない月
            m.Stock += q; m.LastImport = q;   // 先月の清算で着いた荷
            EconomyStep.Run(r, c);
            double made = m.LastProduced, rev = m.LastSold * m.Price, want = made > 0 ? rev * q / (q + made) : rev;
            Assert.Equal(want, mer.EarnedPerMonth.Value, 9);
            if (r.Producers.Count > 0) Assert.Equal(rev - want, r.Producers[0].LastRevenue, 9);
            if (!(rev > 0)) continue;
            if (made > 0 && q > 0) both++; else if (made > 0) noCargo++; else if (r.Producers.Count > 0) idle++; else gone++;
        }
        Assert.True(both >= 10 && noCargo >= 10 && idle >= 3 && gone >= 2, $"対照の件数 {both}・{noCargo}・{idle}・{gone}");
    }

    /// <summary>売れた量が荷と作った量の和より少ない月も多い月も同じ割り（旧＝作り手が先に全量売れ、商人の上限は先月の荷）。手の盤 4 つ。</summary>
    [Theory]
    [InlineData(10, 10, 0.5)]
    [InlineData(5, 15, 0.25)]
    [InlineData(0, 10, 0)]
    [InlineData(10, 1e-9, 0.9999999999)]
    public void 割りの手の数(double cargo, double made, double want) => Assert.Equal(want, EconomyStep.CargoShare(cargo, made), 12);
}
