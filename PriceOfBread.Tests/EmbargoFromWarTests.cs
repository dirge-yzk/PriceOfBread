using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1968) 開戦は禁輸を足さない：交戦の交易の重みは AtWar が数える（TradeAccess）。挑発の禁輸だけが禁輸の入口で、講和（EndWar）で消える。</summary>
public class EmbargoFromWarTests
{
    private static MultiNationSim Sim()
    {
        var sim = new MultiNationSim([NationConfig.Iberia(), NationConfig.Britain(), NationConfig.Prussia()], seed: 1789);
        sim.StepQuarter();
        return sim;
    }

    /// <summary>試験が自分で組む旧の値：交戦中の相手の重みだけ失う（平時の挑発の禁輸だけは足す）。</summary>
    private static double ExpectedAccess(Diplomacy dip, Power fr)
    {
        double sum = 0, lost = 0;
        foreach (var p in dip.Powers)
            if (p != fr && p.Nation is not null) { sum += p.TradeWeight; if (dip.IsAtWar(fr, p) || (!dip.IsAtWar(fr, p) && dip.HasEmbargo(fr, p))) lost += p.TradeWeight; }
        lost = sum > 1e-9 ? lost / sum : 0;
        var f = typeof(Diplomacy).GetField("_hegemon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var g = typeof(Diplomacy).GetField("_hegemonContainLost", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        if (ReferenceEquals(f.GetValue(dip), fr)) lost += (double)g.GetValue(dip)!;   // 反覇権の封じ込めは別の機構（開戦と無関係）
        return Math.Clamp(1.0 - lost, 0.1, 1.0);
    }

    [Fact]
    public void 挑発なしの開戦は禁輸を足さず交易アクセスは交戦の相手の重みを失う()
    {
        var sim = Sim(); var c = sim.Coef; var dip = sim.Diplomacy;
        var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
        Assert.False(dip.HasEmbargo(fr, br));
        double before = dip.TradeAccess(fr);
        Assert.True(dip.DeclareWar(fr, br, c));
        Assert.True(dip.IsAtWar(fr, br));
        Assert.False(dip.HasEmbargo(fr, br), "開戦が禁輸を足している");
        double after = dip.TradeAccess(fr);
        Assert.True(br.TradeWeight > 1e-9 && after < before, $"前提が崩れた：交戦で交易アクセスが減らない {before:G17}→{after:G17}");
        Assert.Equal(ExpectedAccess(dip, fr), after, 12);
    }

    [Fact]
    public void 挑発の禁輸は開戦をまたぎ終戦で消える()
    {
        var sim = Sim(); var c = sim.Coef; var dip = sim.Diplomacy;
        var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
        Assert.True(dip.RaiseTension(fr, br, c));
        Assert.True(dip.HasEmbargo(fr, br), "前提が崩れた：挑発が禁輸を足さない");
        Assert.True(dip.DeclareWar(fr, br, c));
        Assert.True(dip.HasEmbargo(fr, br));
        int wi = dip.Wars.FindIndex(w => (w.A == fr && w.B == br) || (w.A == br && w.B == fr));
        Assert.True(wi >= 0);
        typeof(Diplomacy).GetMethod("EndWar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(dip, [dip.Wars[wi], wi, c]);   // 終戦の 1 本（RemovePower の掃除を通さない）
        Assert.False(dip.IsAtWar(fr, br));
        Assert.False(dip.HasEmbargo(fr, br), "終戦後に禁輸が残った");
    }

    [Fact]
    public void 交戦中の毎四半期の交易アクセスは交戦だけから組んだ値と同じ()
    {
        var sim = Sim(); var c = sim.Coef; var dip = sim.Diplomacy;
        var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
        Assert.True(dip.DeclareWar(fr, br, c));
        int checkedQ = 0;
        for (int q = 0; q < 4; q++)
        {
            sim.StepQuarter();
            foreach (var pw in new[] { fr, br, sim.Nations[2].World.SelfPower! })
            {
                if (dip.TradeAccess(pw) < 1.0 - 1e-12 && dip.IsAtWar(pw, pw == fr ? br : fr)) checkedQ++;
                Assert.Equal(ExpectedAccess(dip, pw), dip.TradeAccess(pw), 12);
            }
        }
        Assert.True(checkedQ >= 2, $"対照が空：交戦中に読めた件 {checkedQ}");
    }
}
