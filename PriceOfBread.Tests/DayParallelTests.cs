using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1997) c287hc：日ごとの並列（<see cref="MultiNationSim.ParallelDays"/>・環境変数 POB_PAR）を真と偽で回しても、状態の指紋と出来事の記録が 1 ビットも変わらないことの番人。
/// 盤面＝英・仏・普の 3 国・種 1789・助走の後 2 四半期。指紋は保存される欄の全木（StateDigest・深さ 2）。
/// 欄は静的＝他のどの試験とも並べない collection に置き、finally で戻す。何もしない番人にしないよう、並列の締めの数え（ParallelCloseCount）が真の時だけ増えることを対照に置く。
/// 突然変異 M1：MultiNationSim.StepDay が欄を読まず常に並列にする → 偽の側の数えが 0 でなく赤。
/// </summary>
[Collection("Instruments")]
public class DayParallelTests
{
    private const int Quarters = 2;

    private static (SortedDictionary<string, ulong> Digest, List<string> Log, long ParallelCloses) RunOnce(bool parallel)
    {
        bool par0 = MultiNationSim.ParallelDays;
        try
        {
            MultiNationSim.ParallelDays = parallel;
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], seed: 1789);
            sim.StartWarmup();
            long c0 = MultiNationSim.ParallelCloseCount;
            for (int q = 0; q < Quarters; q++) sim.StepQuarter();
            long closes = MultiNationSim.ParallelCloseCount - c0;
            return (StateDigest.Digest(sim, 2), [.. sim.Diplomacy.Log], closes);
        }
        finally { MultiNationSim.ParallelDays = par0; }
    }

    [Fact]
    public void 日ごとの並列を切っても状態の指紋と記録が同じで並列の締めは真の時だけ数える()
    {
        var par = RunOnce(true);
        var seq = RunOnce(false);
        Assert.True(seq.ParallelCloses == 0, $"並列を切った側で並列の締めを {seq.ParallelCloses} 回通った＝欄を読んでいない");
        Assert.True(par.ParallelCloses >= Quarters * 3, $"前提が崩れた：並列の側の並列の締めが {par.ParallelCloses} 回（{Quarters * 3} 未満）");
        Assert.True(seq.Digest.Count >= 20, $"前提が崩れた：比べた群が {seq.Digest.Count}（20 未満）");
        var diff = seq.Digest.Keys.Union(par.Digest.Keys).Where(k => !seq.Digest.TryGetValue(k, out var x) || !par.Digest.TryGetValue(k, out var y) || x != y).ToList();
        Assert.True(diff.Count == 0, $"状態の指紋が違う群 {diff.Count}：{string.Join(",", diff.Take(12))}");
        Assert.True(seq.Log.SequenceEqual(par.Log), $"出来事の記録が違う（{seq.Log.Count} と {par.Log.Count} 行）");
    }
}
