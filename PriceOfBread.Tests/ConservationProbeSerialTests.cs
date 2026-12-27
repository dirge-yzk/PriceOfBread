using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2346) c368sm：保存の見張り（<see cref="Simulation.ConservationProbe"/>）が真の時は、並列の口が必ず逐次へ落ちることの番人。
/// 見張りはどのサブステップで保存量が動いたかを順に読むので、並列だと読む順が崩れる。(2342) の変異（条件の !ConservationProbe を外す）が緑のまま残ったので足した。
/// 条件の場所＝MultiNationSim の日次（par・月末の締めも par を受ける）・発見の段（DiscParallel）・BilateralMarket の清算の下ごしらえ（PrepParallel）・Diplomacy の組（PairParallel）。
/// 本体の数え（ParallelCloseCount・ParallelDiscCount・ParallelDiscPriceCount・ParallelPrepCount・ParallelPairCount）を対照として読む。
/// 何もしない番人にしない：見張り偽の同じ盤で 5 つの数えがどれも増えることを先に確かめる。
/// 静的な旗なので他のどの試験とも並べない collection に置き、finally で必ず戻す。
/// 突然変異：4 か所の !ConservationProbe を 1 つずつ外す→その口の数えが増えて赤。
/// </summary>
[Collection("Instruments")]
public class ConservationProbeSerialTests
{
    private const int Quarters = 2;

    private sealed record Counts(long Close, long Disc, long DiscPrice, long Prep, long Pair);

    private static Counts Run(bool probe)
    {
        bool probe0 = Simulation.ConservationProbe;
        try
        {
            Simulation.ConservationProbe = probe;
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], seed: 1789);
            sim.StartWarmup();
            long c0 = MultiNationSim.ParallelCloseCount, d0 = MultiNationSim.ParallelDiscCount, p0 = MultiNationSim.ParallelDiscPriceCount;
            long r0 = InternationalMarket.ParallelPrepCount, e0 = sim.Diplomacy.ParallelPairCount;
            for (int q = 0; q < Quarters; q++) sim.StepQuarter();
            return new Counts(MultiNationSim.ParallelCloseCount - c0, MultiNationSim.ParallelDiscCount - d0, MultiNationSim.ParallelDiscPriceCount - p0,
                              InternationalMarket.ParallelPrepCount - r0, sim.Diplomacy.ParallelPairCount - e0);
        }
        finally { Simulation.ConservationProbe = probe0; }
    }

    [Fact]
    public void 保存の見張りが真の時は並列の口が逐次へ落ちる()
    {
        var control = Run(false);
        Assert.True(control.Close >= Quarters * 3, $"前提が崩れた：見張り偽の並列の締めが {control.Close} 回（{Quarters * 3} 未満）");
        Assert.True(control.Disc > 0 && control.DiscPrice > 0, $"前提が崩れた：見張り偽の並列の発見の判定 {control.Disc}・値段の歩み {control.DiscPrice}");
        Assert.True(control.Prep > 0, $"前提が崩れた：見張り偽の並列の清算の下ごしらえが {control.Prep} 回");
        Assert.True(control.Pair > 0, $"前提が崩れた：見張り偽の並列の外交の組が {control.Pair} 回");
        var probe = Run(true);
        Assert.True(probe.Close == 0, $"見張り真で並列の締め（日次の par）を {probe.Close} 回通った");
        Assert.True(probe.Disc == 0 && probe.DiscPrice == 0, $"見張り真で並列の発見の判定 {probe.Disc}・値段の歩み {probe.DiscPrice} 回通った");
        Assert.True(probe.Prep == 0, $"見張り真で並列の清算の下ごしらえを {probe.Prep} 回通った");
        Assert.True(probe.Pair == 0, $"見張り真で並列の外交の組を {probe.Pair} 回通った");
    }
}
