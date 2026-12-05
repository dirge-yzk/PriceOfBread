using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1484) c161ob：助走の中でも社会移動（Meritocracy.Step）と州の中の階級遷移（PopDecision.Run）が呼ばれていることの番人。
/// 開幕の焼き込みの機構（World.BakeRun）を消した時に、消した OpeningBakeTests の対照〈普段の助走で階級の構成が動く〉が持っていた役を継ぐ。
/// 呼び手（Simulation の四半期の歩と月の歩）を見る試験が他に無い（既にある試験は Meritocracy.Step・PopDecision.Run を直に呼ぶ）。
/// 形：同じ種の 2 つの盤面を置き、片方だけ、その機構だけが読む係数（職探しの率・階級間の再配分の速さ）を 0 にして同じ長さの助走を回す。
/// 機構が助走で呼ばれていれば階級の人数が食い違う。呼ばれていなければ 2 つは同じ＝赤。
/// 突然変異（measurements/m1484_20261201/mutation.txt）：μ3＝Simulation の Meritocracy.Step を通さない→T1 が赤・μ4＝PopDecision.Run を通さない→T2 が赤。</summary>
public class WarmupCallSiteObTests
{
    private static MultiNationSim Fresh() =>
        new([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], 1UL, _ => new UtilityAgent());

    private static double[] Sizes(MultiNationSim s) =>
        [.. s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => p.Size)];

    private static double Gap(double[] a, double[] b)
    {
        Assert.Equal(a.Length, b.Length);
        double d = 0;
        for (int i = 0; i < a.Length; i++) d += Math.Abs(a[i] - b[i]);
        return d;
    }

    private static double GapAfterWarmup(Action<Coefficients> zero)
    {
        var a = Fresh(); var b = Fresh();
        Assert.Equal(0.0, Gap(Sizes(a), Sizes(b)));   // 対照：置いた直後の 2 つは同じ
        foreach (var n in b.Nations) zero(n.World.Coef);
        a.WarmupEconomy(2); b.WarmupEconomy(2);
        Assert.All(a.Nations, n => Assert.False(n.World.WarmupFrozen));   // 助走は終わっている（歩は全て助走の中）
        return Gap(Sizes(a), Sizes(b));
    }

    [Fact]
    public void T1_助走の中で社会移動は呼ばれている_職探しの率を0にした盤面と階級の人数が食い違う()
    {
        double gap = GapAfterWarmup(c => c.JobSearchRatePerQuarter = new(0.0));
        Assert.True(gap > 0, "助走の 2 四半期で、職探しの率 0 の盤面と階級の人数が同じ＝助走の中で Meritocracy.Step が呼ばれていない");
    }

    [Fact]
    public void T2_助走の中で州の中の階級遷移は呼ばれている_再配分の速さを0にした盤面と階級の人数が食い違う()
    {
        double gap = GapAfterWarmup(c => c.Mobility = 0.0);
        Assert.True(gap > 0, "助走の 2 四半期で、再配分の速さ 0 の盤面と階級の人数が同じ＝助走の中で PopDecision.Run が呼ばれていない");
    }
}
