using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1543) 配りの端数の番人：Pop.Distribute の取り分は重みの累計の割合の差（upTo−前の upTo）。
/// 盤面は実測（read_lk2_1202.md 追記⑬：仏の投資家 84 人・最後の重み 6.39e-14・額 11848717.834859006）と同じ形を試験の中で置く。
/// 前の 83 人の重み＝((i×7919) mod 97＋1)×24.3（紙の台本 measurements/m1543_20261202/board.py で選んだ式）。
/// ⚠突然変異：μ1〈最後の人を amount−done に戻す〉で T1・T2・T3・T4 が赤／μ2〈累計なしの amount×w÷total〉で T1・T4 が赤／
/// μ3〈income の時に EarnedPerMonth へ書かない〉で T5 が赤／μ5〈重みの数の門を消す〉で T6 が赤（measurements/m1543_20261202/mutation.txt）。
/// T1・T4 の和のビットの一致はこの盤面の性質で、式の保証ではない（紙の乱数の盤面で 1972/2000）＝μ2 はこの盤面で拾える。</summary>
public class DistributeCumShareTests
{
    const double Amount = 11848717.834859006;

    static List<double> Board()
    {
        var w = new List<double>(84);
        for (int i = 0; i < 83; i++) w.Add((double)((i * 7919) % 97 + 1) * 24.3);
        w.Add(6.39e-14);
        return w;
    }

    static List<Pop> Recipients(int n)
    {
        var pops = new List<Pop>(n);
        for (int i = 0; i < n; i++) pops.Add(new Pop { Size = 1, Savings = new MoneyStock(0) });
        return pops;
    }

    static double SumInOrder(List<Pop> pops) { double s = 0; foreach (var p in pops) s += p.Savings.Value; return s; }

    [Fact]
    public void T1_重みの小さい人が最後でも取り分は負にならず和は額とビットで一致()
    {
        var w = Board(); var pops = Recipients(w.Count);
        Assert.Equal(0.0, Pop.Distribute(pops, Amount, w));
        Assert.Equal(84, pops.Count);
        for (int i = 0; i < pops.Count; i++) Assert.True(pops[i].Savings.Value >= 0, $"取り分が負：{i} 番目 {pops[i].Savings.Value:R}");
        for (int i = 0; i < 83; i++) Assert.True(pops[i].Savings.Value > 0, $"重みの正の人が受けていない：{i} 番目");   // 対照＝配りが走った
        double s = SumInOrder(pops);   // 和のビットの一致はこの盤面の性質（式が保証するのは符号と配り切り）
        Assert.True(s == Amount, $"取り分の和が額とビットで一致しない：{s:R} と {Amount:R}");
    }

    [Fact]
    public void T2_重み0の人の取り分はちょうど0()
    {
        var w = Board(); w[40] = 0; w[^1] = 0;   // 中ほどと末尾に重み 0
        var pops = Recipients(w.Count);
        Assert.Equal(0.0, Pop.Distribute(pops, Amount, w));
        Assert.True(pops[40].Savings.Value == 0.0, $"中ほどの重み 0 の人が受けた：{pops[40].Savings.Value:R}");
        Assert.True(pops[^1].Savings.Value == 0.0, $"末尾の重み 0 の人が受けた：{pops[^1].Savings.Value:R}");
        Assert.True(pops[39].Savings.Value > 0 && pops[41].Savings.Value > 0);   // 対照＝隣の人は受けた
    }

    [Fact]
    public void T3_額が負なら全ての取り分は0以下()
    {
        var w = Board(); var pops = Recipients(w.Count);
        Assert.Equal(0.0, Pop.Distribute(pops, -Amount, w));
        for (int i = 0; i < pops.Count; i++) Assert.True(pops[i].Savings.Value <= 0, $"負の配りで取り分が正：{i} 番目 {pops[i].Savings.Value:R}");
        Assert.True(pops[0].Savings.Value < 0);   // 対照＝配りが走った
    }

    [Fact]
    public void T4_重みを渡さず人数で配っても同じ()
    {
        var w = Board();
        var byWeight = Recipients(w.Count);
        Pop.Distribute(byWeight, Amount, w);
        var bySize = new List<Pop>(w.Count);
        foreach (var x in w) bySize.Add(new Pop { Size = x, Savings = new MoneyStock(0) });
        Assert.Equal(0.0, Pop.Distribute(bySize, Amount));
        for (int i = 0; i < w.Count; i++)
        {
            Assert.True(bySize[i].Savings.Value >= 0, $"人数で配った取り分が負：{i} 番目 {bySize[i].Savings.Value:R}");
            Assert.True(bySize[i].Savings.Value == byWeight[i].Savings.Value, $"重みと人数で取り分が違う：{i} 番目");
        }
        double s = SumInOrder(bySize);   // 和のビットの一致はこの盤面の性質（T1 と同じ）
        Assert.True(s == Amount, $"人数で配った和が額とビットで一致しない：{s:R}");
    }

    [Fact]
    public void T5_所得の側では月の稼ぎにも同じ取り分が入る()
    {
        var w = Board(); var pops = Recipients(w.Count);
        Assert.Equal(0.0, Pop.Distribute(pops, Amount, w, income: true));
        for (int i = 0; i < pops.Count; i++)
            Assert.True(pops[i].EarnedPerMonth.Value == pops[i].Savings.Value, $"月の稼ぎと貯蓄の取り分が違う：{i} 番目 {pops[i].EarnedPerMonth.Value:R} と {pops[i].Savings.Value:R}");
        Assert.True(pops[0].EarnedPerMonth.Value > 0);   // 対照＝稼ぎに書いた
    }

    [Fact]
    public void T6_重みの数が受け手の数と違えば投げて貯蓄を動かさない()
    {
        var w = Board(); w.Add(24.3);   // 重みが 1 つ多い＝旧の式は末尾へ寄せ、新の式は累計が額に届かない
        var pops = Recipients(w.Count - 1);
        Assert.Throws<InvariantViolationException>(() => Pop.Distribute(pops, Amount, w));
        for (int i = 0; i < pops.Count; i++) Assert.True(pops[i].Savings.Value == 0.0, $"投げる前に貯蓄が動いた：{i} 番目");
        var same = Recipients(Board().Count);
        Assert.Equal(0.0, Pop.Distribute(same, Amount, Board()));   // 対照＝数が同じなら投げずに配る
        Assert.True(same[0].Savings.Value > 0);
    }
}
