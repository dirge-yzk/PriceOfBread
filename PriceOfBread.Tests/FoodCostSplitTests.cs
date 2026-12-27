using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>食の代金を層へ割り振る関数（EconomyStep.SplitFoodCost・呼び手は FoodBills）：手持ち÷必要の小さい層から順に安い在庫を当てる。盤は試験の中で置き、期待の値は手の計算。
/// ⚠突然変異：並べを大きい順にする→3 層の盤が赤／物が足りない時の縮めを外す→足りない盤が赤／同じ比の層をまとめない→同じ比の試験が赤／前までの代金を引かない→和の試験が赤。</summary>
public class FoodCostSplitTests
{
    // 安い順の 3 財：値 1・2・4（財の番号は並びと違う順に置く＝番号でなく並びを読む事を見る）
    private static readonly Good[] Order = new[] { Catalog.RiceId, Catalog.BreadId, Catalog.PotatoId }.Select(id => new Good { Id = id }).ToArray();

    private static double[] Fill(double v1, double v2, double v3)
    {
        var a = new double[Catalog.Goods.Length]; a[Order[0].Id] = v1; a[Order[1].Id] = v2; a[Order[2].Id] = v3; return a;
    }

    private static double[] Split(double[] need, double[] held, double[] avail, out double plain)
    {
        var bp = Fill(1, 2, 4); var bill = (double[])need.Clone();
        plain = EconomyStep.StapleCheapFill(Order, bp, avail, Order.Length, need.Sum(), out _);
        EconomyStep.SplitFoodCost(bill, held, need.Length, Order, bp, avail, Order.Length);
        return bill;
    }

    private static void Near(double[] want, double[] got)
    {
        Assert.Equal(want.Length, got.Length);
        for (int i = 0; i < want.Length; i++) Assert.True(Math.Abs(want[i] - got[i]) <= 1e-9, $"層 {i}：手の計算 {want[i]}・関数 {got[i]}");
    }

    [Fact]
    public void 三層の盤が手の計算と合う()
    {
        // 在庫 10・10・100（値 1・2・4）。必要と手持ち：甲 10 と 40（比 4）・乙 8 と 4（比 0.5）・丙 6 と 6（比 1）→ 乙・丙・甲の順
        // 乙 8×1＝8／丙 2×1＋4×2＝10／甲 6×2＋4×4＝28。和 46＝24 を安い順に詰めた代金 10＋20＋16
        var c = Split([10, 8, 6], [40, 4, 6], Fill(10, 10, 100), out double plain);
        Near([28, 8, 10], c);
        Assert.Equal(46.0, plain, 9); Assert.Equal(plain, c.Sum(), 9);
    }

    [Fact]
    public void 物が足りない盤は先に全ての層の必要を同じ割合で縮める()
    {
        // 在庫 6・6・0・必要 24＝半分しか無い。縮めた必要：甲 5・乙 4・丙 3。乙 4×1＝4／丙 2×1＋1×2＝4／甲 5×2＝10。和 18＝在る分の代金 6＋12
        var c = Split([10, 8, 6], [40, 4, 6], Fill(6, 6, 0), out double plain);
        Near([10, 4, 4], c);
        Assert.Equal(18.0, plain, 9); Assert.Equal(plain, c.Sum(), 9);
        Near([0, 0, 0], Split([10, 8, 6], [40, 4, 6], Fill(0, 0, 0), out _));   // 物が 1 つも無ければ代金も 0
    }

    [Fact]
    public void 同じ比の層は1つにまとめて同じ単価になる()
    {
        // 甲（必要 4・手持ち 2）と乙（必要 8・手持ち 4）は比 0.5・丙は比 3。まとめて 12＝10×1＋2×2＝14 → 甲 14/3・乙 28/3。丙 2×2＝4
        Near([14.0 / 3, 28.0 / 3, 4], Split([4, 8, 2], [2, 4, 6], Fill(10, 10, 100), out _));
        // 手持ち 0 の層どうしは必要の大きさによらず同じ比 0
        var z = Split([3, 9, 5], [0, 0, 50], Fill(10, 10, 100), out _);
        Assert.Equal(z[0] / 3, z[1] / 9, 12); Assert.Equal(14.0, z[0] + z[1], 9);
        // 全ての層が同じ比なら、どの層も州の平均の単価になる
        var all = Split([4, 8, 12], [1, 2, 3], Fill(10, 10, 100), out double plain);
        Near([plain * 4 / 24, plain * 8 / 24, plain * 12 / 24], all);
    }

    [Fact]
    public void 手持ちが数でない値でも戻り_和は変わらない()
    {
        // 手持ちが数でない層は同じ比が 1 つも無い＝1 層だけで 1 組。止まらずに戻る事を見る（別の糸で回し、戻らなければ赤）
        foreach (var held in new double[][] { [double.NaN, 1, 6], [1, double.NaN, double.NaN], [double.PositiveInfinity, 0, double.PositiveInfinity] })
        {
            double[]? c = null; double plain = 0;
            var th = new System.Threading.Thread(() => c = Split([10, 8, 6], held, Fill(10, 10, 100), out plain)) { IsBackground = true };
            th.Start(); Assert.True(th.Join(TimeSpan.FromSeconds(20)), "割り振りが戻らない");
            Assert.All(c!, v => Assert.True(double.IsFinite(v) && v >= 0)); Assert.Equal(46.0, c!.Sum(), 9); Assert.Equal(46.0, plain, 9);
        }
    }

    [Fact]
    public void 必要の無い層は代金が0でほかの層を動かさない()
    {
        var with = Split([10, 0, 8, 6], [40, 7, 4, 6], Fill(10, 10, 100), out _);
        Near([28, 0, 8, 10], with);
        Near([0, 0], Split([0, 0], [1, 0], Fill(10, 10, 100), out _));
    }

    [Fact]
    public void 層の並びの順に依らず_和はまとめて詰めた代金と同じで_貧しい層ほど単価が高くならない()
    {
        var rng = new Random(7); int shortBoards = 0, ties = 0;
        for (int t = 0; t < 400; t++)
        {
            int np = rng.Next(1, 13);
            var need = new double[np]; var held = new double[np];
            for (int i = 0; i < np; i++) { need[i] = rng.NextDouble() < 0.1 ? 0 : rng.NextDouble() * 100; held[i] = rng.NextDouble() < 0.3 ? 0 : need[i] * rng.NextDouble() * 5; }
            var av = Fill(rng.NextDouble() * 200, rng.NextDouble() * 200, rng.NextDouble() * 200);
            var c = Split(need, held, av, out double plain); double sum = need.Sum();
            Assert.True(Math.Abs(c.Sum() - plain) <= 1e-9 * Math.Max(1, plain), $"盤 {t}：代金の和 {c.Sum()}・まとめて詰めた代金 {plain}");
            if (av.Sum() < sum) shortBoards++;
            if (Enumerable.Range(0, np).Count(i => need[i] > 0 && held[i] == 0) > 1) ties++;
            Assert.All(c, v => Assert.True(v >= 0 && double.IsFinite(v)));
            var ord = Enumerable.Range(0, np).Where(i => need[i] > 1e-6).OrderBy(i => held[i] / need[i]).ToArray();
            for (int k = 1; k < ord.Length; k++) Assert.True(c[ord[k]] / need[ord[k]] >= c[ord[k - 1]] / need[ord[k - 1]] - 1e-6, $"盤 {t}：豊かな層の単価が貧しい層より安い");
            var perm = Enumerable.Range(0, np).OrderBy(_ => rng.Next()).ToArray();
            var c2 = Split([.. perm.Select(i => need[i])], [.. perm.Select(i => held[i])], av, out _);
            for (int k = 0; k < np; k++) Assert.True(Math.Abs(c2[k] - c[perm[k]]) <= 1e-9 * Math.Max(1, plain), $"盤 {t}：並びを替えると層の代金が変わる");
            Assert.Equal(c, Split(need, held, av, out _));   // 呼び直しは 1 ビットも違わない
        }
        Assert.True(shortBoards > 20 && ties > 20, $"前提が崩れた：物が足りない盤 {shortBoards}・同じ比の盤 {ties}");
    }
}
