using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using static PriceOfBread.Tests.EnemyTradeTests;

namespace PriceOfBread.Tests;

/// <summary>線 fx/trade：国の交易の率（交戦の相手の比重を失う・下限 0.1）を清算から消した。交戦国でも、敵でない相手との荷・国内の州どうしの荷・潜在量は平時とビットで同じ。盤は EnemyTradeTests。</summary>
public class TradeRateRemovedTests
{
    [Theory]
    [InlineData(C, A)]
    [InlineData(A, C)]
    [InlineData(C, D)]
    [InlineData(B, D)]   // 同じ側の宗主と従属国
    [InlineData(B, F)]
    [InlineData(A, E)]
    public void 敵でない組の成約は平時と同じ(int seller, int buyer)
    {
        double calm = One(seller, buyer, null), war = One(seller, buyer, Coalition);
        Assert.True(calm > 1.0, "対照：平時に成約が無い");
        Assert.Equal(calm, war);   // ビットで同じ＝国の交易の率が量にも潜在量にも残っていない
    }

    [Fact]
    public void 交戦国の国内の州どうしの成約は平時とビットで同じ()
    {
        (double Q, double Pot) Home(bool war)
        {
            var b = Make(); if (war) b.War(A, B);
            var r2 = b.Sim.Nations[0].World.Regions.First(r => r.IsPort && r.Tier != RegionTier.Colonial && !ReferenceEquals(r, b.Port[A]));
            var m = r2.Markets[b.G]; m.Price = 0.4 * b.Wp; m.Stock = 1000; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 2000;
            b.Buy(A); b.Step();
            return (b.M(A).LastImport, b.Port[A].LastTradePotential);
        }
        var calm = Home(false); var w = Home(true);
        Assert.True(calm.Q > 1.0, "対照：平時の国内の成約が無い");
        Assert.Equal(calm.Q, w.Q); Assert.Equal(calm.Pot, w.Pot);
    }
}
