using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>資本移動の自由への近代エリートの反対は、対外保有（残高）を**年**の名目 GDP で割った割合に比例する（月の GDP で割ると 12 倍に出る）。上で切らない・負と非数は 0。</summary>
public class CapitalAbroadShareTests
{
    private static World Uk()
        => new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1 }, new NullAgent()).World;

    private static double Pref(World w) => PolicyPreferences.Pref(PolicyAxis.CapitalMobility, 1, PolicyPreferences.Build(w), w);

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.5)]
    [InlineData(3.0)]   // 年の GDP を超える残高＝切らない
    public void 反対は年のGDPに対する割合に比例する(double share)
    {
        var w = Uk();
        w.CapitalAbroad = new MoneyStock(share * 12.0 * w.NominalGdpPerMonth.Value);
        double want = -(1.0 + w.Coef.CapitalControlPrefScale * share), got = Pref(w);
        Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Abs(want), $"期待 {want:R}・実際 {got:R}");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    [InlineData(double.NaN)]
    public void 残高が無いか負か非数なら割合は0(double stock)
    {
        var w = Uk();
        w.CapitalAbroad = new MoneyStock(stock);
        Assert.Equal(-1.0, Pref(w));
    }
}
