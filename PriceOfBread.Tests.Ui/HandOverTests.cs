using System.Linq;
using PriceOfBread.App;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>内戦の陣営替え（SimFactory.HandOver）：プレイヤーだけが置く意志は、AI になる旧国に残らない。</summary>
public class HandOverTests
{
    [Fact]
    public void 陣営を替えると元の国の全国の工場の目標と宣戦の予定が空になる()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        var w0 = sim.Nations[0].World; var p0 = w0.SelfPower!; var p1 = sim.Nations[1].World.SelfPower!;
        p0.IsPlayer = true;
        w0.SetFactoryTarget(Catalog.SteelId, 5);
        Assert.Equal(5, w0.FactoryTargetOf(Catalog.SteelId));   // 前提：目標が置かれている
        p0.PendingInvade = (p1, null, false);
        sim.Nations[1].World.SetFactoryTarget(Catalog.SteelId, 3);
        SimFactory.HandOver(sim, 0, 1);
        Assert.Empty(w0.GoodFactoryTarget);
        Assert.Null(p0.PendingInvade);
        Assert.False(p0.IsPlayer); Assert.True(p1.IsPlayer);
        Assert.Equal(3, sim.Nations[1].World.FactoryTargetOf(Catalog.SteelId));   // 移る先の国の物は触らない
    }

    /// <summary>プレイヤーだけに立つ答え待ちも旧国に残らない：最後通牒は待ちだけが消えて開戦も緊張の動きも無く、参戦の要請は断った扱い（要請元との緊張が積まれる）。</summary>
    [Fact]
    public void 陣営を替えると元の国の最後通牒と参戦の要請の待ちが片づく()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain(), NationConfig.Prussia(), NationConfig.Russia()], seed: 1789);
        var d = sim.Diplomacy; var c = sim.Nations[0].World.Coef;
        var me = sim.Nations[0].World.SelfPower!; var next = sim.Nations[1].World.SelfPower!; var caller = sim.Nations[2].World.SelfPower!; var caller2 = sim.Nations[3].World.SelfPower!;
        me.IsPlayer = true;
        me.PendingWar = next; me.PendingCallsToArms = [(caller, next, 0), (caller2, next, 0)];   // 要請は重なる
        double foe0 = d.Tension(me, next), caller0 = d.Tension(me, caller), caller20 = d.Tension(me, caller2);
        SimFactory.HandOver(sim, 0, 1);
        Assert.Null(me.PendingWar); Assert.Null(me.PendingCallsToArms);
        Assert.False(d.IsAtWar(me, next));
        Assert.Equal(foe0, d.Tension(me, next));
        Assert.Equal(c.AllyRefusalTension, d.Tension(me, caller) - caller0, 9);
        Assert.Equal(c.AllyRefusalTension, d.Tension(me, caller2) - caller20, 9);
        Assert.True(c.AllyRefusalTension > 0, "対照：断った時の緊張の係数");
    }

    /// <summary>プレイヤーが入れた補助も旧国に残らない（AI は軍需の補助しか切らない）。移る先の国の補助には触らない。</summary>
    [Fact]
    public void 陣営を替えると元の国の補助が0になる()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        var from = sim.Nations[0].World; var to = sim.Nations[1].World;
        from.SelfPower!.IsPlayer = true;
        from.Regions[0].Producers[0].SubsidyRate = new Share(0.4); to.Regions[0].Producers[0].SubsidyRate = new Share(0.3);
        SimFactory.HandOver(sim, 0, 1);
        Assert.All(from.Regions.SelectMany(r => r.Producers), p => Assert.Equal(0.0, p.SubsidyRate.Value));
        Assert.Equal(0.3, to.Regions[0].Producers[0].SubsidyRate.Value);
    }
}
