using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2245) 助走なしの盤の国債のクーポンの口（<see cref="OpeningFixture.SeedCouponFromDebt"/>）の番人。
/// 期待は手の式 0.024＋0.0108×（債務÷年の名目 GDP）＋0.012×金利（FiscalTests の本編の式と同じ数・エンジンの関数は呼ばない）。
/// 突然変異：口の中で基礎金利だけを置く→①が赤／債務の年を月の GDP で割る→①が赤。
/// </summary>
public class OpeningCouponFixtureTests
{
    private static Simulation Board(string name) => new(OpeningFixture.Named(name).ToScenario(13), new NullAgent());

    [Theory]
    [InlineData("イギリス")]
    [InlineData("フランス")]
    public void 国債のある国では置いたクーポンが手の式と9桁で一致(string name)
    {
        var w = Board(name).World;
        Assert.True(w.GovDebt.Value > 0, "前提＝国債がある");
        Assert.True(w.NominalGdpPerMonth.Value > 0, "前提＝年の名目 GDP が正");
        double debtYears = w.GovDebt.Value / (12.0 * w.NominalGdpPerMonth.Value);
        Assert.True(debtYears > 0.1, "前提＝債務の項が見分けられる");
        Assert.True(OpeningFixture.SeedCouponFromDebt(w));
        Assert.Equal(0.024 + 0.0108 * debtYears + 0.012 * w.InterestRate, w.GovAvgCouponPerYear.Value, 9);
        Assert.True(w.GovAvgCouponPerYear.Value > 0.024 + 0.012 * w.InterestRate + 1e-4, "債務の項が乗っている");
    }

    [Fact]
    public void 国債0の国は債務の項が0の値()
    {
        var w = Board("プロイセン").World;
        Assert.Equal(0.0, w.GovDebt.Value);   // 前提＝プロイセンは開幕の国債 0
        Assert.True(OpeningFixture.SeedCouponFromDebt(w));
        Assert.Equal(0.024 + 0.012 * w.InterestRate, w.GovAvgCouponPerYear.Value, 9);
    }

    [Fact]
    public void 年の名目GDPが0の盤は置かず非有限にならない()
    {
        var w = Board("フランス").World;
        Assert.True(w.NominalGdpPerMonth.Value > 0, "前提＝構築の直後は正（盤を手で 0 にする前）");
        w.PriceLevel = 0.0;   // 名目 GDP＝実質×物価＝0 の盤を手で置く
        Assert.Equal(0.0, w.NominalGdpPerMonth.Value);
        var before = w.GovAvgCouponPerYear;
        Assert.False(OpeningFixture.SeedCouponFromDebt(w));
        Assert.Equal(before.Value, w.GovAvgCouponPerYear.Value);
        Assert.True(double.IsFinite(w.GovAvgCouponPerYear.Value));
    }
}
