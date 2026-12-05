using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1644) c193pt：Ideologies.IdealPointInto（呼び手の入れ物へ書く口）が IdealPoint の旧の式と 1 ビットも違わないことの試験。
/// 期待値は試験の中に写した旧の式（足す順 k・tot の和・割り）から作る＝IdealPoint 自身を期待値にしない。
/// 突然変異は measurements/m1644_20261205_mutation.txt（足す順を逆にする・tot の割りを外す・Clear を外す）。</summary>
public class IdealPointSpanTests
{
    private static double[] Reference(double[] shares)
    {
        var coords = (double[][])typeof(Ideologies).GetField("IdeologyCoord", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        var pt = new double[4];
        double tot = 0;
        for (int k = 0; k < Ideologies.Count; k++)
        {
            double s = shares[k];
            if (s <= 0) continue;
            var co = coords[k];
            for (int i = 0; i < 4; i++) pt[i] += s * co[i];
            tot += s;
        }
        if (tot > 1e-9) for (int i = 0; i < 4; i++) pt[i] /= tot;
        return pt;
    }

    public static TheoryData<string, double[]> Cases()
    {
        var d = new TheoryData<string, double[]>();
        d.Add("全て0", new double[Ideologies.Count]);
        for (int k = 0; k < Ideologies.Count; k++)
        {
            var one = new double[Ideologies.Count]; one[k] = 1; d.Add("1つだけ" + k, one);
            var tiny = new double[Ideologies.Count]; tiny[k] = 1e-10; d.Add("合計1e-10の" + k, tiny);
        }
        var tiny2 = new double[Ideologies.Count]; tiny2[0] = 5e-11; tiny2[3] = 5e-11; d.Add("合計1e-10の2つ", tiny2);
        var neg = new double[Ideologies.Count]; neg[1] = -0.3; neg[2] = 0.7; d.Add("負を含む", neg);
        var rnd = new Random(1644);
        for (int r = 0; r < 20; r++)
        {
            var s = new double[Ideologies.Count]; double sum = 0;
            for (int k = 0; k < s.Length; k++) { s[k] = rnd.NextDouble() < 0.2 ? 0 : rnd.NextDouble(); sum += s[k]; }
            if (sum > 0) for (int k = 0; k < s.Length; k++) s[k] /= sum;
            d.Add("普通の分布" + r, s);
        }
        return d;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void 新しい口と旧の式はビットが一致する(string name, double[] shares)
    {
        var want = Reference(shares);
        Span<double> got = stackalloc double[4];
        got.Fill(123.0);                                   // 入れ物は汚れていても書き直される
        Ideologies.IdealPointInto(shares, got);
        var old = Ideologies.IdealPoint(shares);
        for (int i = 0; i < 4; i++)
        {
            Assert.True(BitConverter.DoubleToInt64Bits(want[i]) == BitConverter.DoubleToInt64Bits(got[i]), $"{name} 軸{i} 新 {got[i]:R} 旧式 {want[i]:R}");
            Assert.True(BitConverter.DoubleToInt64Bits(want[i]) == BitConverter.DoubleToInt64Bits(old[i]), $"{name} 軸{i} 配列の口 {old[i]:R} 旧式 {want[i]:R}");
        }
    }

    [Fact]
    public void 割り当ては配列の口より小さい()
    {
        var sh = new double[Ideologies.Count]; sh[2] = 0.6; sh[5] = 0.4;
        Span<double> buf = stackalloc double[4];
        Ideologies.IdealPointInto(sh, buf); Ideologies.IdealPoint(sh);   // 暖機
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        for (int n = 0; n < 1000; n++) Ideologies.IdealPointInto(sh, buf);
        long a1 = GC.GetAllocatedBytesForCurrentThread();
        for (int n = 0; n < 1000; n++) Ideologies.IdealPoint(sh);
        long a2 = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(0, a1 - a0);
        Assert.True(a2 - a1 >= 1000 * 32, $"配列の口の割り当て {a2 - a1}");
    }
}
