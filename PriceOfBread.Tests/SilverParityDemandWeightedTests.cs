using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(807)(827)(834) 旗 <see cref="Coefficients.SilverParityDemandWeighted"/>（銀の平価の注入の対数平均の 1 州の票）。0＝等しい 1 票（今の形）／正＝A′（薄い側の額・参照価格建て・点火の値 2）。
/// (834) で値 1 の w1（金鉱の需要だけの票）の枝を消した＝値 1 も A′。
/// 機構の試験＝手の盤面（票と平均の純関数）。四半期を回した実盤面で計器 silverwt_s の自走査とエンジンの注入を突き合わせる試験は (1554) で表を消したので外した。
/// ⚠突然変異（measurements/m834_20261104_unit_mutations.txt）＝min を max に・銀の辺を無視→手の値の A′ と実盤面の旗 2 が赤／正の値の分岐を等重みへ倒す→実盤面の旗 2 と値 1 の試験が赤／
///   積のガードを外す→手の値の A′ が赤。</summary>
public class SilverParityDemandWeightedTests
{
    /// <summary>★(827) 旗 2（A′）の票＝薄い側の額（参照価格建て）。参照価格が 2 辺で違う行（refAg 2・refAu 0.5）で、参照価格を外す・銀の辺を無視する・max にする突然変異を拾う。
    /// 積が非有限・非正の辺は 0（積に掛けるガード）。</summary>
    [Fact]
    public void 旗2の票は参照価格建ての薄い側の額で_非有限と非正の積は票なし()
    {
        Assert.Equal(3.0, MultiNationSim.SilverMinRefWeight(3.0, 5.0, 1.0, 1.0));
        Assert.Equal(3.0, MultiNationSim.SilverMinRefWeight(5.0, 3.0, 1.0, 1.0));
        Assert.Equal(4.0, MultiNationSim.SilverMinRefWeight(4.0, 4.0, 1.0, 1.0));
        Assert.Equal(2.5, MultiNationSim.SilverMinRefWeight(3.0, 5.0, 2.0, 0.5));   // min(6, 2.5)：参照価格を外すと 3・max なら 6
        Assert.Equal(2.0, MultiNationSim.SilverMinRefWeight(1.0, 5.0, 2.0, 0.5));   // min(2, 2.5)：銀の辺を無視すると 2.5
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(0.0, 5.0, 1.0, 1.0));
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(-1.0, 5.0, 1.0, 1.0));
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(-1.0, -2.0, 1.0, 1.0));
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(double.NaN, 5.0, 1.0, 1.0));
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(5.0, double.PositiveInfinity, 1.0, 1.0));
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(5.0, 3.0, 1.0, double.NaN));
        Assert.Equal(0.0, MultiNationSim.SilverMinRefWeight(1e308, 1.0, 10.0, 1.0));   // 銀の辺の積が inf＝票なし（辺の値が有限でも）
    }

    // 手の盤面：比の対数 ln(2)・ln(8)・ln(32) の 3 州。等重みは (2·8·32)^(1/3) = 8。
    static readonly double[] Lns = [Math.Log(2.0), Math.Log(8.0), Math.Log(32.0)];

    /// <summary>(834) A′ の票（エンジンの純関数 SilverMinRefWeight）で畳む。州ごとに（銀の需要, 金鉱の需要, 銀の参照価格, 金鉱の参照価格）。</summary>
    static (double lnSum, double wLn, double wSum) FoldMinRef(double[] lns, (double ag, double au, double refAg, double refAu)[] d)
    {
        double lnSum = 0, wLn = 0, wSum = 0;
        for (int i = 0; i < lns.Length; i++)
        {
            double w = MultiNationSim.SilverMinRefWeight(d[i].ag, d[i].au, d[i].refAg, d[i].refAu);
            lnSum += lns[i]; wLn += w * lns[i]; wSum += w;
        }
        return (lnSum, wLn, wSum);
    }

    /// <summary>★(834) 旗 0 は州の数で割る（需要に関係ない）。旗が正は A′ の票の和で割る＝銀の側の片側（銀の需要 0・金鉱の需要あり）と金鉱の側の片側の州は票を持たず、
    /// 平均は残る州の比になる。票の無い州の比がどれほど離れていても旗が正の平均は動かない（等重みは動く）。全て等しい票は等重みと同じ。</summary>
    [Fact]
    public void 旗0は州の数で割り_旗が正は薄い側の額で割る()
    {
        var (l0, w0, s0) = FoldMinRef(Lns, [(5.0, 5.0, 1.0, 1.0), (0.0, 9.0, 1.0, 1.0), (1.0, 1.0, 1.0, 1.0)]);
        Assert.Equal(8.0, MultiNationSim.SilverMeanRatio(false, l0, 3, w0, s0), 12);   // 等重み＝票に関係なく幾何平均
        Assert.Equal(0.0, MultiNationSim.SilverMeanRatio(false, 0, 0, 0, 0));          // 州が無ければ 0＝比が不正
        var (le, we, se) = FoldMinRef(Lns, [(7.0, 7.0, 1.0, 1.0), (7.0, 7.0, 1.0, 1.0), (7.0, 7.0, 1.0, 1.0)]);
        Assert.Equal(MultiNationSim.SilverMeanRatio(false, le, 3, we, se), MultiNationSim.SilverMeanRatio(true, le, 3, we, se), 12);
        // 州 0＝銀の側の片側・州 2＝金鉱の側の片側＝票なし。州 1 だけが票を持つ＝平均は州 1 の比 8 そのもの。
        var (l1, w1, s1) = FoldMinRef(Lns, [(0.0, 9.0, 1.0, 1.0), (4.0, 4.0, 1.0, 1.0), (9.0, 0.0, 1.0, 1.0)]);
        Assert.Equal(8.0, MultiNationSim.SilverMeanRatio(true, l1, 3, w1, s1), 12);
        // 票 min(1,5)=1 と min(3,3)=3 の 2 州（比 2 と 8）＝ exp((1·ln2 + 3·ln8)/4) = 2^(10/4)
        var (l2, w2, s2) = FoldMinRef(Lns, [(1.0, 5.0, 1.0, 1.0), (3.0, 3.0, 1.0, 1.0), (0.0, 0.0, 1.0, 1.0)]);
        Assert.Equal(Math.Pow(2.0, 2.5), MultiNationSim.SilverMeanRatio(true, l2, 3, w2, s2), 12);
        double[] far = [Math.Log(2.0), Math.Log(8.0), Math.Log(1e9)];
        var (lf, wf, sf) = FoldMinRef(far, [(0.0, 100.0, 1.0, 1.0), (4.0, 4.0, 1.0, 1.0), (100.0, 0.0, 1.0, 1.0)]);
        Assert.Equal(8.0, MultiNationSim.SilverMeanRatio(true, lf, 3, wf, sf), 12);
        Assert.NotEqual(8.0, MultiNationSim.SilverMeanRatio(false, lf, 3, wf, sf), 6);
    }

    /// <summary>★(834) 全ての州が片側・NaN・負・積が inf のとき A′ の票の和は 0＝平均は 0（比が不正＝旧の統計へ倒れる）。</summary>
    [Fact]
    public void 薄い側の票の和が正でなければ0を返し比が不正の扱いへ倒れる()
    {
        var (l0, w0, s0) = FoldMinRef(Lns, [(0.0, 1.0, 1.0, 1.0), (double.NaN, 1.0, 1.0, 1.0), (1e308, 1.0, 10.0, 1.0)]);
        Assert.Equal(0.0, s0);
        Assert.Equal(0.0, MultiNationSim.SilverMeanRatio(true, l0, 3, w0, s0));
        var (l1, w1, s1) = FoldMinRef(Lns, [(-1.0, 5.0, 1.0, 1.0), (5.0, -2.0, 1.0, 1.0), (5.0, double.PositiveInfinity, 1.0, 1.0)]);
        Assert.Equal(0.0, s1);
        Assert.Equal(0.0, MultiNationSim.SilverMeanRatio(true, l1, 3, w1, s1));
        Assert.Equal(0.0, MultiNationSim.SilverMeanRatio(true, 0, 0, 0, 0));
    }
}
