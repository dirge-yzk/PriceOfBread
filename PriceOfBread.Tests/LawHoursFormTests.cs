using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>労働時間の法の比（1 週の出来の式）の番人。事前登録 measurements/m2340_20261227_prereg_hl.txt [5] の ①②。期待は史料の表と手の数。</summary>
public class LawHoursFormTests
{
    /// <summary>1 時間あたりの平均の効き（49 時間を 1）。史料＝英の軍需工場の測りの 8 点（D:/PoB_work/spare_1205/root1222_timebudget.md §1）。⚠突然変異：8 乗を 2 乗に→赤。</summary>
    [Theory]
    [InlineData(40, 1.01)] [InlineData(49, 1.00)] [InlineData(52, 0.99)] [InlineData(56, 0.97)] [InlineData(60, 0.93)] [InlineData(63, 0.89)] [InlineData(66, 0.84)] [InlineData(70, 0.77)]
    public void 平均の効きは史料の8点と合う(double hours, double source)
    {
        double got = LaborSupply.WeekOutput(hours) / hours / (LaborSupply.WeekOutput(49) / 49);
        Assert.True(System.Math.Abs(got - source) <= 0.01, $"週 {hours} 時間：式 {got}・史料 {source}");
    }

    /// <summary>法の比。無制限と 12 時間は週 63 時間を超える所まで許す＝縛らないのでちょうど 1。⚠突然変異：min を max に→赤。</summary>
    [Fact]
    public void 法の比は手の数と合い_無制限と12時間はちょうど1()
    {
        Assert.Equal(1.0, LaborSupply.LawHoursOutput(WorkHours.Unlimited));
        Assert.Equal(1.0, LaborSupply.LawHoursOutput(WorkHours.Twelve));
        Assert.Equal(0.99247, LaborSupply.LawHoursOutput(WorkHours.Ten), 5);
        Assert.Equal(0.85685, LaborSupply.LawHoursOutput(WorkHours.Eight), 5);
    }
}
