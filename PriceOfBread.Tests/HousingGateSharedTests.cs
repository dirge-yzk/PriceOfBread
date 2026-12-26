using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(805) 線 c12cm：住居の門（<see cref="PopDecision.HousingGateOpen"/>）の 1 本化の番人（工業の飽和の側は、式ごと消えた＝線 fx/investsignal）。
/// 住居の門は 2 か所が読む：<c>EconomyStep.Run</c> の都市住宅の需要（住居の市場の需要が立つか）と <c>PopDecision.MigrationValues</c> の住居の費用（HousingCost が立つか）。
/// 都市の割合ちょうど・1 ulp 下・1 ulp 上に閾値を置き、2 か所が同じ側になる。期待値は盤面の都市の割合と閾値の比べを test の中で書く（述語の関数を呼ばない）。
/// ⚠突然変異〈述語の > を >=〉〈述語の向きを <〉〈PopDecision 側だけ >=〉で赤（measurements/m805_20261103_mutation.txt）。</summary>
public class HousingGateSharedTests
{
    private static World NewWorld(double threshold, out double share)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());   // 住居の市場がある盤面（UrbanFlowRealTests と同じ）
        var w = sim.World; var r = w.Region;
        share = r.SumUrbanPopulation() / r.SumPopulation();
        w.Coef.HousingUrbanThreshold = threshold < 0 ? share : threshold;
        r.Markets[Catalog.HousingId].Price = 2.0;
        r.Markets[Catalog.HousingId].LastDemand = 0;
        r.CapitalEnabled = false;
        return w;
    }

    private static (bool econ, bool migr) Open(double thrOffset)
    {
        NewWorld(-1, out double share);
        double thr = thrOffset == 0 ? share : thrOffset < 0 ? System.Math.BitDecrement(share) : System.Math.BitIncrement(share);
        var w = NewWorld(thr, out double share2);
        Assert.Equal(share, share2);   // 前提：同じ盤面は同じ都市の割合
        var r = w.Region; var c = w.Coef;
        Assert.Equal(0.03, c.HousingNeedPerUrban);   // 前提：住居の必要量は都市 1 人あたり 0.03
        var (rural, urban) = PopDecision.MigrationPair(r);
        double cost = PopDecision.MigrationValues(r, c, rural!, urban!).HousingCost;
        EconomyStep.Run(r, c, 1.0, w.Bank, w);
        bool econ = r.Markets[Catalog.HousingId].LastDemand > 0;
        return (econ, cost > 0);
    }

    [Fact]
    public void 都市の割合が閾値ちょうどなら両方の読み手で門は閉じる()
    {
        var (econ, migr) = Open(0);
        Assert.False(share_gt(0));   // 期待：share > thr は偽（等しい）
        Assert.False(econ);
        Assert.False(migr);
    }

    [Fact]
    public void 閾値が1ulp下なら両方の読み手で門は開く()
    {
        var (econ, migr) = Open(-1);
        Assert.True(share_gt(-1));   // 期待：share > BitDecrement(share) は真
        Assert.True(econ);
        Assert.True(migr);
    }

    [Fact]
    public void 閾値が1ulp上なら両方の読み手で門は閉じる()
    {
        var (econ, migr) = Open(+1);
        Assert.False(share_gt(+1));
        Assert.False(econ);
        Assert.False(migr);
    }

    /// <summary>期待値＝盤面の都市の割合と閾値の比べを test の中で書く（述語の関数を呼ばない）。</summary>
    private static bool share_gt(int off)
    {
        NewWorld(-1, out double share);
        double thr = off == 0 ? share : off < 0 ? System.Math.BitDecrement(share) : System.Math.BitIncrement(share);
        return share > thr;
    }
}
