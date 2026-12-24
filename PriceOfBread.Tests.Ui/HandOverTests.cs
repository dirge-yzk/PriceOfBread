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
        p0.PendingInvade = (p1, null);
        sim.Nations[1].World.SetFactoryTarget(Catalog.SteelId, 3);
        SimFactory.HandOver(sim, 0, 1);
        Assert.Empty(w0.GoodFactoryTarget);
        Assert.Null(p0.PendingInvade);
        Assert.False(p0.IsPlayer); Assert.True(p1.IsPlayer);
        Assert.Equal(3, sim.Nations[1].World.FactoryTargetOf(Catalog.SteelId));   // 移る先の国の物は触らない
    }
}
