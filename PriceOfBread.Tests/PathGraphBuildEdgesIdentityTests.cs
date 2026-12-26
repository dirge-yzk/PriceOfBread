using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>高速化のフェーズA（c188ca）：PathGraph.BuildEdges の距離と横切りの判定の使い回しが、辺の表を 1 ビットも変えないことの番人。
/// 期待はリテラル（変更の前の木 f0dca3e69 で取った辺の件数・km のビットの XOR と和・辺の並びのハッシュ）。
/// 2026-12-25（B46・4 地点の座標）：件数 1084→1086 と 3 つの値を取り直した。高速化の前の BuildEdges（1fee5e574 を逆に当てた物）でも同じ値＝高速化がビットを変えない事は新しい地点の表でも同じ。</summary>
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
        Assert.Equal(1086, f.Count);
        Assert.Equal(28227019211828057L, f.Xor);
        Assert.Equal(-5305050233548414915L, f.Sum);
        Assert.Equal(-5088690582586248156L, f.OrderHash);
    }
}
