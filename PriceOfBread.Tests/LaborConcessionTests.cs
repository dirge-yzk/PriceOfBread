using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>組合・時短・児童労働への譲歩は、大衆の闘争度に線を引かず比例で緩む（参政権の譲歩と同じ形・同じ強さ 1.0）。
/// 期待は手の数。⚠突然変異「闘争度 0.5 の線を戻す」「係数を 4 に戻す」で赤。</summary>
public class LaborConcessionTests
{
    private static World Board(double militancy)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent());
        var w = sim.World;
        foreach (var p in w.AllPops()) if (Politics.IsMassPop(p)) p.Militancy = militancy;
        return w;
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.1)]
    [InlineData(0.4)]
    [InlineData(0.5)]
    [InlineData(0.8)]
    public void 譲歩は闘争度に比例する(double m)
    {
        var w = Board(m); var e = PolicyPreferences.Build(w);
        double P(PolicyAxis a, int bloc) => PolicyPreferences.Pref(a, bloc, e, w);
        Assert.Equal(-0.5 + m, P(PolicyAxis.LaborUnion, 0), 9);
        Assert.Equal(-0.5 + m, P(PolicyAxis.LaborUnion, 1), 9);
        Assert.Equal(1.0 - m, P(PolicyAxis.ShorterHours, 1), 9);
        Assert.Equal(1.0 - m, P(PolicyAxis.ChildLabor, 1), 9);
        // 大衆の望みと、時短に関心の無い旧支配層は動かない
        Assert.Equal(1.0, P(PolicyAxis.LaborUnion, 2)); Assert.Equal(-1.0, P(PolicyAxis.ShorterHours, 2)); Assert.Equal(0.0, P(PolicyAxis.ShorterHours, 0));
    }

    [Fact]
    public void 参政権の脅しと同じ強さ()
    {
        var calm = Board(0.0); var hot = Board(0.3);
        double D(PolicyAxis a, int bloc) => PolicyPreferences.Pref(a, bloc, PolicyPreferences.Build(hot), hot) - PolicyPreferences.Pref(a, bloc, PolicyPreferences.Build(calm), calm);
        Assert.Equal(0.3, D(PolicyAxis.Suffrage, 0), 9);
        Assert.Equal(D(PolicyAxis.Suffrage, 0), D(PolicyAxis.LaborUnion, 0), 9);
        Assert.Equal(-D(PolicyAxis.Suffrage, 0), D(PolicyAxis.ShorterHours, 1), 9);
    }
}
