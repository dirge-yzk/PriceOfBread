using System;
using System.Linq;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2225) c343rc 技師の招聘（旧の近代化投資の残り物・台帳 A140）の画面と遊ぶ道具の機構の試験。段は 0・5・10・15・20%・押した後の率・格子の外の値はどの段も光らせない・命令は最寄りの段へ丸める・予測の額は枠×0.05。
/// 期待は手の数（0.05 の倍数・枠×0.05÷3）から作り、直す側の関数から写さない。</summary>
public class EngineerInviteLeverTests
{
    private static World Board()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        return sim.Nations[0].World;
    }

    private static BudgetLine Row(World w) => FiscalTables.Budget(w, FiscalFlows.Zero).Spend.First(l => l.Key == "engineerInvite");

    [Fact]
    public void 段の名は0_5_10_15_20パーセントで_押した後の率は0から0_20の5点()
    {
        var w = Board();
        var st = Row(w).Stage;
        Assert.Equal(new[] { "0%", "5%", "10%", "15%", "20%" }, st.Labels.ToArray());
        double[] want = [0.0, 0.05, 0.10, 0.15, 0.20];
        for (int k = 0; k < 5; k++)
        {
            w.EngineerInviteFrac = 0.33;   // 押す前は別の値
            Row(w).Stage.Select(k);
            Assert.Equal(want[k], w.EngineerInviteFrac, 12);
            Assert.Equal(k, Row(w).Stage.Current);   // 押した後の段が光る
        }
    }

    [Theory]
    [InlineData(0.08)]
    [InlineData(0.5)]
    [InlineData(0.13)]
    public void 格子に乗らない率はどの段も光らせず_名に値を添える(double frac)
    {
        var w = Board();
        w.EngineerInviteFrac = frac;
        var row = Row(w);
        Assert.Equal(-1, row.Stage.Current);
        Assert.Equal("技師の招聘 " + DisplayFormat.Share(frac), row.Name);
    }

    [Fact]
    public void 格子の上の率は光り_名に値を添えない()
    {
        var w = Board();
        w.EngineerInviteFrac = 0.10;
        Assert.Equal(2, Row(w).Stage.Current);
        Assert.Equal("技師の招聘", Row(w).Name);
    }

    [Theory]
    [InlineData("0.08", 0.10)]
    [InlineData("0.13", 0.15)]
    [InlineData("1e30", 0.20)]
    [InlineData("-1", 0.0)]
    [InlineData("0.05", 0.05)]
    public void 命令は最寄りの段へ丸め_上は0_20(string raw, double expect)
    {
        var w = Board();
        string r = PlayHarness.ApplyKeyValue(w, $"EngineerInviteFrac={raw}");
        Assert.Equal(expect, w.EngineerInviteFrac, 12);
        Assert.DoesNotContain("⚠", r);
        Assert.Equal(expect != double.Parse(raw, System.Globalization.CultureInfo.InvariantCulture), r.Contains("丸めた"));
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("abc")]
    public void 数でない値は置かない(string raw)
    {
        var w = Board();
        w.EngineerInviteFrac = 0.10;
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, $"EngineerInviteFrac={raw}"));
        Assert.Equal(0.10, w.EngineerInviteFrac, 12);
    }

    [Fact]
    public void AIの置く率は段の外でも削られず_最上の段より上でも欄に残る()
    {
        var w = Board();
        w.EngineerInviteFrac = 0.37;   // AI の値（上限を足さない）＝欄は書いたまま・画面は光らせないだけ
        Assert.Equal(0.37, w.EngineerInviteFrac, 12);
        Assert.Equal(-1, Row(w).Stage.Current);
        Assert.True(w.EngineerInviteBudget() > 0, "前提：国庫が正で予算が立つ");
    }

    [Fact]
    public void 予測の額は枠かける0_05の月割りで_配分と同じ額が積まれる()
    {
        var w = Board();
        w.EngineerInviteFrac = 0.10;
        double budget = w.EngineerInviteBudget();
        Assert.True(budget > 0, "前提：国庫が正で予算が立つ");
        var row = Row(w);
        Assert.Equal(budget * 0.05 / 3.0, row.Forecast, 9);   // 手の数：枠×0.05・四半期→月は 3 で割る（枠の全額＝20 倍ではない）
        Assert.NotEqual(budget / 3.0, row.Forecast, 6);
        double before = w.RecruitBudget;
        w.ApplyEngineerInvite();
        Assert.Equal(row.Forecast * 3.0, w.RecruitBudget - before, 6);   // 払う側が積む額と同じ
    }
}
