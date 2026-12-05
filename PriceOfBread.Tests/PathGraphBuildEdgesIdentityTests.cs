using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>高速化のフェーズA（c188ca）：PathGraph.BuildEdges の距離と横切りの判定の使い回しが、辺の表を 1 ビットも変えないことの番人。
/// 期待はリテラル（変更の前の木 f0dca3e69 で取った辺の件数・km のビットの XOR と和・辺の並びのハッシュ）。</summary>
public class PathGraphBuildEdgesIdentityTests
{
    internal static (int Count, long Xor, long Sum, long OrderHash) Fingerprint()
    {
        long x = 0, s = 0, h = 17;
        foreach (var e in PathGraph.Edges)
        {
            long bits = System.BitConverter.DoubleToInt64Bits(e.Km);
            x ^= bits; unchecked { s += bits; h = h * 1000003 + e.A * 7919 + e.B; }
        }
        return (PathGraph.Edges.Length, x, s, h);
    }

    [Fact]
    public void 辺の表が変更の前の木と同じビット()
    {
        var f = Fingerprint();
        Assert.Equal(1084, f.Count);
        Assert.Equal(59619694248790258L, f.Xor);
        Assert.Equal(3779315020387256660L, f.Sum);
        Assert.Equal(4104154320975868146L, f.OrderHash);
    }
}
