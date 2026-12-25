using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>為替の偏りが読む〈当期の貿易収支〉は、国の最初の四半期の締めを起点にする＝最初の締めより前の累計（建国した国の最初の四半期の貿易と資本の出入り）を 2 回目の四半期の収支に数えない。</summary>
public class FirstTradeFlowBaselineTests
{
    private static World Fiat()
    {
        var w = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1 }, new NullAgent()).World;
        Assert.True(w.MonetaryEnabled);
        w.OnGoldStandard = false; w.Convertibility = 0;
        return w;
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    public void 最初の締めより前の累計は為替を動かさない(double sign)
    {
        var a = Fiat(); var b = Fiat();
        b.CumulativeTradeFlow += new MoneyStock(sign * 5.0 * b.NominalGdpPerMonth.Value);   // 締めの前に積んだ累計
        for (int q = 0; q < 2; q++) { a.UpdatePriceLevel(a.Coef); b.UpdatePriceLevel(b.Coef); }
        Assert.Equal(0.0, b.Convertibility);
        Assert.Equal(a.PriceLevel, b.PriceLevel);
        Assert.Equal(a.ExchangeRate, b.ExchangeRate);
        // 対照：最初の締めの後の流れは 2 回目に効く（偏りの道は生きている）
        b.CumulativeTradeFlow += new MoneyStock(sign * 5.0 * b.NominalGdpPerMonth.Value);
        a.UpdatePriceLevel(a.Coef); b.UpdatePriceLevel(b.Coef);
        Assert.True(Math.Sign(b.ExchangeRate - a.ExchangeRate) == Math.Sign(sign), $"流れの後の為替 {a.ExchangeRate:R}・{b.ExchangeRate:R}");
    }
}
