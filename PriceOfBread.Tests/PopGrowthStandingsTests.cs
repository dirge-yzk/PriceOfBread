using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2230) c344sc 成績表の人口の伸び＝総人口÷(開幕の人口＋併合の持ち込み人口)。期待は手の数（エンジンの式を呼ばない）。
/// 旧は分子だけから併合の人口を引き、併合後に増えた分が残った（開幕 100・併合 50・今 300 で 2.5）。</summary>
public class PopGrowthStandingsTests
{
    [Fact]
    public void 併合した州が増えても元の人口は分母に入り2倍は2倍と出る()
        => Assert.Equal(2.0, SelfPlayMatch.PopGrowthRatio(300, 100, 50), 12);   // 旧の式なら (300-50)/100=2.5

    [Fact]
    public void 併合の無い国は総人口を開幕の人口で割った値()
        => Assert.Equal(1.5, SelfPlayMatch.PopGrowthRatio(150, 100, 0), 12);

    [Fact]
    public void 併合しただけでは伸びない()
        => Assert.Equal(1.0, SelfPlayMatch.PopGrowthRatio(150, 100, 50), 12);

    [Fact]
    public void 開幕の人口が無い国は0()
    {
        Assert.Equal(0.0, SelfPlayMatch.PopGrowthRatio(300, 0, 50));
        Assert.Equal(0.0, SelfPlayMatch.PopGrowthRatio(300, 1e-12, 0));
    }

    [Fact]
    public void 成績表の口は州の持ち込み人口の和を分母へ足す()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World;
        double total = w.TotalPopulation;
        double init = total / 1.2;
        Assert.Equal(total / init, SelfPlayMatch.PopGrowthOf(w, init) , 12);   // 持ち込み 0
        w.Regions[0].AnnexBaggage = 0.1 * init;
        w.Regions[1].AnnexBaggage = 0.15 * init;
        double expected = total / (init + 0.25 * init);                          // 手の式
        Assert.Equal(expected, SelfPlayMatch.PopGrowthOf(w, init), 12);
        Assert.Equal(0.0, SelfPlayMatch.PopGrowthOf(w, 0));
    }

    [Fact]
    public void 成績表の組み立ては旧の引き算の式を持たず切り出した口を呼ぶ()
    {
        string src = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "SelfPlay.cs"));
        Assert.DoesNotContain("TotalPopulation - baggage", src);
        Assert.Contains("double growth = PopGrowthOf(w, p0);", src);
    }
}
