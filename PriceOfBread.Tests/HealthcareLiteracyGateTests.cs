using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1222) c123k3 K03：医療の min から識字の項を外した形の番人（旗と係数は (1227) c124kb で物理で消した＝識字の錠の復活を禁じる）。事前登録 measurements/m1222_20261119_prereg_k3.txt。
/// 盤面は試験の中で置く（仏の 1 国・全ての POP の識字と医者の役務の消費 HealthFill を置き、社会保障と支払い率を置く）＝人口の段を 1 回呼び、その段が書いた医療の値（World.DiagHealthcare）を読む。
/// 期待値は手で書いた数（識字 0.1÷0.6＝1/6・医者の役務 0.3÷0.5＝0.6・0.5×0.3＝0.15）＝本体の式から作らない。
/// 突然変異で赤：M1 識字の項を min に戻す（T1 が赤）・M2 医者の役務の門も一緒に外す（T1 が赤）・M3 下の支え（0.5×医者の役務の max）を外す（T3 が赤）。</summary>
public class HealthcareLiteracyGateTests
{
    private static (double Healthcare, double Capacity, double Base) Board(double literacy, double socialSecurity, double healthFill, double? hours = null)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        var w = sim.World;
        foreach (var p in w.AllPops()) { p.Literacy = literacy; p.HealthFill = healthFill; }
        w.SocialSecurity = socialSecurity;
        if (hours is { } h) w.WorkHoursValue = h;
        w.FiscalFundingRatio = new Share(1.0);
        Assert.True(w.AllPops().Count(p => p.Size > 1e-9) >= 3, "前提：仏に人の居る POP が 3 つ以上");
        w.DiagHealthcare = double.NaN;   // 人口の段が書かなければ NaN のまま＝下の Assert で赤
        sim.DemographicStep();
        return (w.DiagHealthcare, w.DiagCapacity, w.DiagCapacityBaseline);
    }

    [Fact]
    public void T1_識字の低い社会でも医療は医者の役務の門まで上がる_識字の錠の復活を禁じる()
    {
        var on = Board(0.1, 1.0, 0.3);
        Assert.Equal(0.6, on.Healthcare, 1e-12);   // min(1, 0.3/0.5)＝医者の役務の門。識字 0.1÷0.6＝1/6 の錠が戻れば赤
        Assert.Equal(Board(0.9, 1.0, 0.3).Healthcare, on.Healthcare, 1e-12);   // 識字だけが違う盤面で医療が同じ＝識字は医療に読まれない
    }

    [Fact]
    public void T2_識字の高い社会でも同じ値()
    {
        var on = Board(0.9, 1.0, 0.3);
        Assert.Equal(0.6, on.Healthcare, 1e-12);
    }

    [Fact]
    public void T3_社会保障が0なら医者の役務の半分が下から支える()
    {
        var on = Board(0.9, 0.0, 0.3);
        Assert.Equal(0.15, on.Healthcare, 1e-12);   // max(0, 0.5×0.3)
    }

    /// <summary>(1234) T4：扶養力の向き。同じ盤面で社会保障だけを 0 から 1 へ変えると、医療が上がり、扶養力（DiagCapacity）も上がる（HealthcareCapacityBonus が正）。
    /// 識字・医者の役務は固定＝識字の錠の有無に関わらず、(1227) kb で消えた T1 の扶養力の向きの主張を別の形で持つ。突然変異 M4：HealthcareCapacityBonus＝0 で赤。</summary>
    [Fact]
    public void T4_社会保障だけを上げると医療と扶養力が上がる_扶養力の向き()
    {
        var lo = Board(0.9, 0.0, 0.3);
        var hi = Board(0.9, 1.0, 0.3);
        Assert.True(hi.Healthcare > lo.Healthcare + 0.1, $"社会保障 0→1 で医療が上がらない（{lo.Healthcare}→{hi.Healthcare}）");
        Assert.True(hi.Capacity > lo.Capacity, $"医療が上がったのに扶養力が上がらない（{lo.Capacity}→{hi.Capacity}）");
    }

    /// <summary>(2373) T5：医者の役務の充足は、医療の値（重み 1.2）の中で 1 度だけ扶養力へ入る。労働時間 12 時間（健康の倍 1）の盤で充足だけを 0 から変えた扶養力の差÷掛ける前の扶養力を、手で掛けた数と比べる。
    /// 社会保障 0＝1.2×（0.5×充足）・社会保障 1＝1.2×min(1, 充足÷0.5)（残す項の番）。突然変異：括弧へ充足の項を足し直す→赤／重み 1.2 の項を消す→赤／医療の値から社会保障を外す→下の 2 行が赤。</summary>
    [Theory]
    [InlineData(0.0, 0.3, 0.18)]
    [InlineData(0.0, 1.0, 0.60)]
    [InlineData(1.0, 0.3, 0.72)]
    [InlineData(1.0, 1.0, 1.20)]
    public void T5_医者の役務は医療の値の中で1度だけ扶養力へ入る(double socialSecurity, double healthFill, double want)
    {
        var none = Board(0.9, socialSecurity, 0.0, hours: 12); var with = Board(0.9, socialSecurity, healthFill, hours: 12);
        Assert.True(none.Base > 0); Assert.Equal(none.Base, with.Base);   // 前提：掛ける前の扶養力は充足で動かない
        Assert.Equal(want, (with.Capacity - none.Capacity) / none.Base, 1e-9);
    }
}
