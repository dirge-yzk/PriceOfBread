using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1222) c123k3 K03：医療の min から識字の項を外した形の番人（旗と係数は (1227) c124kb で物理で消した＝識字の錠の復活を禁じる）。事前登録 measurements/m1222_20261119_prereg_k3.txt。
/// 盤面は試験の中で置く（仏の 1 国・全ての POP の識字と医者の役務の消費 HealthFill を置き、社会保障と支払い率を置く）＝人口の段を 1 回呼び、その段が書いた医療の値（World.DiagHealthcare）を読む。
/// (2385) c377hc：医療の値＝0.5×医者の役務の充足だけ。社会保障の項と〈充足÷0.5〉の頭打ちを消した形の番人も兼ねる。事前登録 measurements/m2385_20261229_prereg_hc.txt の [5]（G1＝T4・G2＝T6・G3＝T7）。
/// 期待値は手で書いた数（0.5×0.3＝0.15・1.2×0.5×0.3＝0.18）＝本体の式と係数を読まない。
/// 突然変異で赤：識字の項を min に戻す（T1）・社会保障の項を戻す（T1・T2・T4〜T7）・支払い率を掛ける（T4）・括弧へ社会保障を足す（T4）・重み 0.5 を 1.0 に（T1〜T7）・重み 1.2 の項を消す（T5・T6）。</summary>
public class HealthcareLiteracyGateTests
{
    private static (double Healthcare, double Capacity, double Base) Board(double literacy, double socialSecurity, double healthFill, double? hours = null, double funding = 1.0)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        var w = sim.World;
        foreach (var p in w.AllPops()) { p.Literacy = literacy; p.HealthFill = healthFill; }
        w.SocialSecurity = socialSecurity;
        if (hours is { } h) w.WorkHoursValue = h;
        w.FiscalFundingRatio = new Share(funding);
        Assert.True(w.AllPops().Count(p => p.Size > 1e-9) >= 3, "前提：仏に人の居る POP が 3 つ以上");
        w.DiagHealthcare = double.NaN;   // 人口の段が書かなければ NaN のまま＝下の Assert で赤
        sim.DemographicStep();
        return (w.DiagHealthcare, w.DiagCapacity, w.DiagCapacityBaseline);
    }

    /// <summary>(2385) 識字は 0.05＝錠の値 0.05÷0.6＝0.083 が期待 0.15 より低い盤（旧の 0.1 では錠の値 0.167 が期待より高く、錠が戻っても緑になる）。</summary>
    [Fact]
    public void T1_識字の低い社会でも医療は医者の役務の充足で決まる_識字の錠の復活を禁じる()
    {
        var on = Board(0.05, 1.0, 0.3);
        Assert.Equal(0.15, on.Healthcare, 1e-12);   // 0.5×0.3。識字の錠が戻れば 0.083 で赤
        Assert.Equal(Board(0.9, 1.0, 0.3).Healthcare, on.Healthcare, 1e-12);   // 識字だけが違う盤面で医療が同じ＝識字は医療に読まれない
    }

    [Fact]
    public void T2_識字の高い社会でも同じ値()
    {
        var on = Board(0.9, 1.0, 0.3);
        Assert.Equal(0.15, on.Healthcare, 1e-12);
    }

    [Fact]
    public void T3_社会保障が0でも医療は医者の役務の半分()
    {
        var on = Board(0.9, 0.0, 0.3);
        Assert.Equal(0.15, on.Healthcare, 1e-12);   // 0.5×0.3
    }

    /// <summary>(2385) T4＝門 G1：社会保障の法と国庫の支払い率は、医療の値も扶養力も動かさない（充足 0.3 で医療の値 0.15・扶養力は社会保障 0 の盤と同じ）。
    /// 旧の T4（社会保障で扶養力が上がる向き）は規則ごと置き換えた＝扶養力が医療で上がる向きは T5・T6 が持つ。1 行目は旧の式でも緑の対照、下の 4 行は旧の式で 0.333・0.167・0.6・0.5 になって赤。</summary>
    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(1.0 / 3, 1.0)]
    [InlineData(1.0 / 3, 0.5)]
    [InlineData(1.0, 1.0)]
    [InlineData(1.0, 0.5)]
    public void T4_社会保障と支払い率は医療の値も扶養力も動かさない(double socialSecurity, double funding)
    {
        var none = Board(0.9, 0.0, 0.3, hours: 12); var law = Board(0.9, socialSecurity, 0.3, hours: 12, funding: funding);
        Assert.Equal(0.15, law.Healthcare, 1e-12);
        Assert.True(none.Capacity > 0); Assert.Equal(1.0, law.Capacity / none.Capacity, 1e-12);
    }

    /// <summary>(2373) T5：医者の役務の充足は、医療の値（重み 1.2）の中で 1 度だけ扶養力へ入る。労働時間 12 時間（健康の倍 1）の盤で充足だけを 0 から変えた扶養力の差÷掛ける前の扶養力を、手で掛けた数と比べる。
    /// どの行も 1.2×（0.5×充足）＝社会保障 0 と 1 で同じ数（(2385) で下の 2 行を 0.72→0.18・1.20→0.60）。突然変異：括弧へ充足の項を足し直す→赤／重み 1.2 の項を消す→赤／社会保障の項を戻す→下の 2 行が赤。</summary>
    [Theory]
    [InlineData(0.0, 0.3, 0.18)]
    [InlineData(0.0, 1.0, 0.60)]
    [InlineData(1.0, 0.3, 0.18)]
    [InlineData(1.0, 1.0, 0.60)]
    public void T5_医者の役務は医療の値の中で1度だけ扶養力へ入る(double socialSecurity, double healthFill, double want)
    {
        var none = Board(0.9, socialSecurity, 0.0, hours: 12); var with = Board(0.9, socialSecurity, healthFill, hours: 12);
        Assert.True(none.Base > 0); Assert.Equal(none.Base, with.Base);   // 前提：掛ける前の扶養力は充足で動かない
        Assert.Equal(want, (with.Capacity - none.Capacity) / none.Base, 1e-9);
    }

    /// <summary>(2385) T6＝門 G2：社会保障のある国（段 1/3）でも、医者の役務の充足が 0.3→0.6 に増えたぶん扶養力が上がる＝差÷掛ける前の扶養力 1.2×0.5×0.3＝0.18。
    /// 旧の式では医療の値が社会保障の 0.333 で決まり、医者が増えても差が 0 だった。</summary>
    [Fact]
    public void T6_社会保障のある国でも医者の役務が増えたぶん扶養力が上がる()
    {
        var few = Board(0.9, 1.0 / 3, 0.3, hours: 12); var many = Board(0.9, 1.0 / 3, 0.6, hours: 12);
        Assert.True(few.Base > 0); Assert.Equal(few.Base, many.Base);
        Assert.Equal(0.18, (many.Capacity - few.Capacity) / few.Base, 1e-9);
    }

    /// <summary>(2385) T7＝門 G3：社会保障の最上段でも、医者の役務が無ければ医療の値は 0、必要を満たせば 0.5（旧の式では 1.0）。</summary>
    [Fact]
    public void T7_医療の値の両端は医者の役務の充足だけで決まる()
    {
        Assert.Equal(0.0, Board(0.9, 1.0, 0.0).Healthcare, 1e-12);
        Assert.Equal(0.5, Board(0.9, 1.0, 1.0).Healthcare, 1e-12);
    }
}
