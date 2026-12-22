using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1968)(2204) 交易の率（TradeAccess）は交戦の相手の重みと覇権の封じ込めだけで下がり、交戦の分は終戦で戻る。挑発は率を動かさない（禁輸の状態は (2204) で消した・台帳 A141 の 2・A142）。
/// 事前登録 measurements/m2204_20261223_prereg_em.txt（門 E2・E3・E4。E1 は TensionPoliticsTests・E5 は RetiredNameRosterTests）。</summary>
public class EmbargoFromWarTests
{
    private static MultiNationSim Sim()
    {
        var sim = new MultiNationSim([NationConfig.Iberia(), NationConfig.Britain(), NationConfig.Prussia()], seed: 1789);
        sim.StepQuarter();
        return sim;
    }

    /// <summary>比重を手で置いた 3 国の盤：自国 0.2・相手 0.3・第三国 0.1（期待は手の数）。前提＝交戦なし・封じ込めの項なし・3 国とも率 1。</summary>
    private static (MultiNationSim Sim, Power Me, Power Foe, Power Third) HandBoard()
    {
        var sim = Sim(); var dip = sim.Diplomacy;
        var me = sim.Nations[0].World.SelfPower!; var foe = sim.Nations[1].World.SelfPower!; var third = sim.Nations[2].World.SelfPower!;
        me.TradeWeight = 0.2; foe.TradeWeight = 0.3; third.TradeWeight = 0.1;
        typeof(Diplomacy).GetField("_hegemon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(dip, null);   // この盤ではイギリスが覇権国＝封じ込めの項（別の機構）を外して、交戦の項だけを見る
        Assert.Empty(dip.Wars);
        Assert.Equal(3, dip.Powers.FindAll(p => p.Nation is not null).Count);
        foreach (var p in new[] { me, foe, third }) Assert.True(dip.TradeAccess(p) == 1.0, $"前提が崩れた：平時の {p.Name} の率が 1 でない（{dip.TradeAccess(p):G17}）");
        return (sim, me, foe, third);
    }

    /// <summary>試験が自分で組む値：交戦中の相手の重みだけ失う。</summary>
    private static double ExpectedAccess(Diplomacy dip, Power fr)
    {
        double sum = 0, lost = 0;
        foreach (var p in dip.Powers)
            if (p != fr && p.Nation is not null) { sum += p.TradeWeight; if (dip.IsAtWar(fr, p)) lost += p.TradeWeight; }
        lost = sum > 1e-9 ? lost / sum : 0;
        var f = typeof(Diplomacy).GetField("_hegemon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var g = typeof(Diplomacy).GetField("_hegemonContainLost", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        if (ReferenceEquals(f.GetValue(dip), fr)) lost += (double)g.GetValue(dip)!;   // 反覇権の封じ込めは別の機構（開戦と無関係）
        return Math.Clamp(1.0 - lost, 0.1, 1.0);
    }

    /// <summary>門 E2：開戦で両側が相手の重みの割合だけ失い、第三国は動かない。</summary>
    [Fact]
    public void 開戦で交易の率は交戦の相手の重みの割合だけ下がり第三国は動かない()
    {
        var (sim, me, foe, third) = HandBoard(); var dip = sim.Diplomacy;
        Assert.True(dip.DeclareWar(me, foe, sim.Coef));
        Assert.Single(dip.Wars);   // 前提：同盟の参戦で第三国が入っていない
        Assert.Equal(0.25, dip.TradeAccess(me), 12);          // 1 − 0.3／(0.3＋0.1)
        Assert.Equal(1.0 / 3.0, dip.TradeAccess(foe), 12);    // 1 − 0.2／(0.2＋0.1)
        Assert.Equal(1.0, dip.TradeAccess(third), 12);
    }

    /// <summary>門 E3：挑発では動かず、開戦で 1 度だけ下がり、終戦で挑発の前の値へビットで戻る（片方向の錠が無い）。</summary>
    [Fact]
    public void 挑発しても率は動かず開戦で下がり終戦で開戦の前の値へ戻る()
    {
        var (sim, me, foe, _) = HandBoard(); var c = sim.Coef; var dip = sim.Diplomacy;
        double me0 = dip.TradeAccess(me), foe0 = dip.TradeAccess(foe);
        Assert.True(dip.RaiseTension(me, foe, c));
        Assert.True(dip.TradeAccess(me) == me0 && dip.TradeAccess(foe) == foe0, $"挑発が交易の率を動かした（{dip.TradeAccess(me):G17}・{dip.TradeAccess(foe):G17}）");
        Assert.True(dip.DeclareWar(me, foe, c));
        Assert.Equal(0.25, dip.TradeAccess(me), 12);
        int wi = dip.Wars.FindIndex(w => (w.A == me && w.B == foe) || (w.A == foe && w.B == me));
        Assert.True(wi >= 0);
        typeof(Diplomacy).GetMethod("EndWar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(dip, [dip.Wars[wi], wi, c]);   // 終戦の 1 本（RemovePower の掃除を通さない）
        Assert.False(dip.IsAtWar(me, foe));
        Assert.True(dip.TradeAccess(me) == me0 && dip.TradeAccess(foe) == foe0, $"終戦の後に率が戻らない（{dip.TradeAccess(me):G17}・{dip.TradeAccess(foe):G17}）");
    }

    /// <summary>門 E4：4 四半期の全ての国の率が、交戦だけから組んだ値と同じ。</summary>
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
