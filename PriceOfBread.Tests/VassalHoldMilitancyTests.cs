using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>宗主の抑え＝宗主の陸軍力×投射×0.5×（1−属国の大衆の平均の闘争度）。闘争度の線は無い。
/// ⚠突然変異「（1−闘争度）を外す」「闘争度 0.6 の線を戻す」「再び屈服する比べを外す」で赤。</summary>
public class VassalHoldMilitancyTests
{
    /// <summary>属国の軍＝宗主の陸軍力×投射の <paramref name="share"/> 倍の盤で外交の従属の 1 段を踏み、離れたかを返す。</summary>
    private static bool Defects(double share, double militancy, double submitRatio = 1e9)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], seed: 1789, _ => new NullAgent());
        var d = sim.Diplomacy; var c = sim.Coef;
        c.AISubmitMilRatio = submitRatio;   // 既定 1e9＝再び屈服する比べを開けて抑えだけを見る
        Power s = sim.Nations[0].World.SelfPower!, v = sim.Nations[1].World.SelfPower!;
        foreach (var p in sim.Nations[1].World.AllPops()) p.Militancy = Politics.IsMassPop(p) ? militancy : 0;
        d.SetDependency(s, v);
        s.Military = 100;
        double reach = s.LandPower * d.Projection(s, v, c);
        Assert.True(reach > 1, "盤の前提：宗主の陸軍が届く");
        v.Military = reach * share;
        d.StepDependency(c, 1);
        return !d.IsDependentOf(s, v);
    }

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(0.1, 0.45)]
    [InlineData(0.4, 0.3)]
    [InlineData(0.59, 0.205)]
    [InlineData(0.61, 0.195)]
    [InlineData(0.9, 0.05)]
    public void 抑えは闘争度とともに比例で下がり線で跳ねない(double militancy, double line)
    {
        Assert.False(Defects(line - 0.002, militancy), "抑えの下で離れた");
        Assert.True(Defects(line + 0.002, militancy), "抑えの上で離れない");
    }

    [Fact]
    public void 離れてもまた屈服する軍の差なら離れない()
    {
        Assert.True(Defects(0.3, 0.5));
        Assert.False(Defects(0.3, 0.5, submitRatio: 1.0));   // 宗主の軍のほうが大きい＝離れてもまた屈服する
    }
}
