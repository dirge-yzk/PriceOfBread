using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>共有の走行の番人（<see cref="SharedRunGuard"/>）の指紋の対照。</summary>
public class SharedRunGuardTests
{
    /// <summary>人口だけの書き換えも、和の変わらない層の間の移し替えも指紋に出る・元の値を書き戻せば同じ指紋に戻る。突然変異「指紋から層の人口を外す」「層ごとを国の和へ替える」で赤。</summary>
    [Fact]
    public void 人口だけを書き換えると指紋が変わり_書き戻すと戻る()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia()], seed: 1789);
        ulong before = SharedRunGuard.Fingerprint(sim);
        var w = sim.Nations[1].World;
        var ps = w.Regions[0].Pops.Where(x => x.Size > 0).Take(2).ToArray();
        double a = ps[0].Size, b = ps[1].Size, total = w.TotalPopulation;
        ps[0].Size = a * 2;
        Assert.NotEqual(before, SharedRunGuard.Fingerprint(sim));
        ps[0].Size = a / 2; ps[1].Size = b + a / 2;
        Assert.Equal(total, w.TotalPopulation, 6);   // 前提：和は変わらない
        Assert.NotEqual(before, SharedRunGuard.Fingerprint(sim));
        ps[0].Size = a; ps[1].Size = b;
        Assert.Equal(before, SharedRunGuard.Fingerprint(sim));
    }
}
