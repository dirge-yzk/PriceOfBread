using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 mr_s の式の手計算（下見の腕 arms9/gauge だけ）。盤は root1224_merchreceipt.md §5 の表＝値段 1。乙の持ち分は、荷の前の在庫が全部作り手の物の時の手計算。</summary>
public class MerchReceiptGaugeTests
{
    static double[] Split(double cargo, double made, double sold, double old, double price = 1, int makers = 1)
    {
        var o = new double[Instruments.MrN]; double av = old + cargo + made, h = av > 0 ? cargo / av : 0;
        Instruments.MrSplit(o, sold * price, cargo, made, made, price, makers, h, h); return o;
    }

    [Theory]
    // 荷・作った量・売れ・作り手の古い在庫 → 今・甲・乙
    [InlineData(10, 10, 15, 0, 5, 7.5, 7.5)]
    [InlineData(10, 10, 8, 0, 0, 4, 4)]
    [InlineData(10, 10, 30, 20, 10, 15, 7.5)]
    [InlineData(5, 5, 30, 100, 5, 15, 30.0 * 5 / 110)]
    [InlineData(0, 10, 30, 40, 0, 0, 0)]
    [InlineData(10, 0, 8, 0, 8, 8, 8)]
    [InlineData(0, 0.001, 30, 40, 0, 0, 0)]
    [InlineData(0, 0, 30, 40, 30, 30, 0)]
    public void Board(double cargo, double made, double sold, double old, double now, double kou, double otsu)
    {
        foreach (double p in new[] { 1.0, 3.0 })
        {
            var o = Split(cargo, made, sold, old, p);
            Assert.Equal(cargo * p, o[0], 9); Assert.Equal(now * p, o[1], 9); Assert.Equal(kou * p, o[2], 9); Assert.Equal(otsu * p, o[3], 9); Assert.Equal(otsu * p, o[4], 9);
            Assert.Equal(Math.Max(0, now - otsu) * p, o[5], 9); Assert.Equal(Math.Max(0, otsu - now) * p, o[6], 9); Assert.Equal(Math.Max(0, kou - otsu) * p, o[7], 9); Assert.Equal(Math.Max(0, otsu - kou) * p, o[8], 9);
            Assert.Equal(Math.Max(0, now - cargo) * p, o[13], 9); Assert.Equal(Math.Max(0, kou - cargo) * p, o[14], 9); Assert.Equal(Math.Max(0, otsu - cargo) * p, o[15], 9); Assert.Equal(sold * p, o[16], 9);
        }
    }

    [Fact]
    public void KouNeverPaysLessThanNow_AndTwoStartsAreKeptApart()
    {
        var rng = new Random(1); var o = new double[Instruments.MrN];
        for (int i = 0; i < 20000; i++)
        {
            double c = rng.Next(3) == 0 ? 0 : rng.NextDouble() * 10, m = rng.Next(4) == 0 ? 0 : rng.NextDouble() * 10, r = rng.NextDouble() * 40, h = rng.NextDouble(), k = rng.NextDouble();
            Instruments.MrSplit(o, r, c, m, m, 1, 1, h, k);
            Assert.True(o[2] >= o[1] - 1e-9); Assert.Equal(r * h, o[3], 9); Assert.Equal(r * k, o[4], 9);
            Assert.Equal(o[1] - o[3], o[5] - o[6], 9); Assert.Equal(o[2] - o[3], o[7] - o[8], 9); Assert.Equal(o[1] - o[4], o[9] - o[10], 9); Assert.Equal(o[2] - o[4], o[11] - o[12], 9);
        }
    }

    /// <summary>細かさ：2 つの財の超え 3 と不足 3 は、財×月では誤り 6、州×月（足してから差）では 0。</summary>
    [Fact]
    public void Grain_GoodsCancelOnlyAfterSumming()
    {
        var fine = new double[8]; Instruments.MrDiff(fine, 0, 10, 8, 7, 7); Instruments.MrDiff(fine, 0, 4, 8, 7, 7);
        Assert.Equal([3, 3, 2, 0, 3, 3, 2, 0], fine);
        var month = new double[8]; Instruments.MrDiff(month, 0, 14, 16, 14, 15);
        Assert.Equal([0, 0, 2, 0, 0, 1, 1, 0], month);
    }

    [Fact]
    public void Bands() => Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7, 8], new[] { (0.0, 1.0), (1, 9), (2, 8), (4, 6), (6, 4), (8, 2), (9, 1), (1, 0), (0, 0) }.Select(x => Instruments.MrBand(x.Item1, x.Item2)));
}
