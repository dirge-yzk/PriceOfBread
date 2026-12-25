using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2280) c354pm 画面の兵の目標と総動員時の兵数が読む本体の口 Military.SeatsTotal＝州ごとの WarSeat の和（B125・B199）。
/// 期待は試験が自分で組む：州の母数（RegionManpower）・平時の席と器（EstablishmentOf の出力）から、州ごとに max(席, min(器の按分, 割合×母数)) を手で足す（WarSeat と SeatsTotal を呼ばない）。
/// 突然変異：M1＝器の頭打ちを外す（min を落とす）→T1 が赤。M2＝皆兵の倍 2.5 を戻す→T3 が赤。M3＝母数を頭数の全部へ戻す→T1・T2 が赤。</summary>
public class WarSeatTotalTests
{
    private static World Board(ConscriptionLaw law, double envelopeScale)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2280UL);
        sim.StepQuarter();   // 歳入と賃金を立てる（器が 0 のままでは比べにならない）
        var w = sim.Nations[0].World;
        w.ConscriptionLaw = law;
        w.Mobilized = true;
        w.Coef.MilitaryEnvelopeShare = new Share(w.Coef.MilitaryEnvelopeShare.Value * envelopeScale);
        return w;
    }

    /// <summary>試験が自分で組む国の和（平時の席の州按分と器の州按分から）。</summary>
    private static double Hand(World w, double frac, out double manSum)
    {
        double seatNat = Military.EstablishmentOf(w, w.Coef, out double natMan, null, out double econNat);
        double total = 0; manSum = 0;
        foreach (var r in w.Regions)
        {
            double m = Military.RegionManpower(r, w.Coef);
            if (!(m > 0)) continue;
            manSum += m;
            double seat = natMan > 1e-9 ? seatNat * (m / natMan) : 0;
            double econ = natMan > 1e-9 ? econNat * (m / natMan) : 0;
            double want = frac * m;
            total += System.Math.Max(seat, econ < want ? econ : want);
        }
        return total;
    }

    [Fact]
    public void T1_器が割合かける母数より小さい交戦国は器の和になる_上限が効く()
    {
        var w = Board(ConscriptionLaw.Selective, 1e-4);
        double frac = w.Coef.MobilizationConscriptFrac.Value;
        double hand = Hand(w, frac, out double man);
        double got = Military.SeatsTotal(w, w.Coef, true, frac, out _, out double manTotal, out _);
        Assert.Equal(man, manTotal, man * 1e-12);
        Assert.Equal(hand, got, hand * 1e-9);
        Assert.True(got < frac * man * 0.99, "前提：器が割合×母数より小さい盤＝頭打ちが効く（" + got + " < " + frac * man + "）");
    }

    [Fact]
    public void T2_器が大きい国は割合かける母数の和になる()
    {
        var w = Board(ConscriptionLaw.Selective, 1e4);
        double frac = w.Coef.MobilizationConscriptFrac.Value;
        double hand = Hand(w, frac, out double man);
        double got = Military.SeatsTotal(w, w.Coef, true, frac, out double seatNat, out _, out _);
        Assert.Equal(hand, got, hand * 1e-9);
        Assert.True(got >= frac * man * 0.999999 || got >= seatNat, "前提：割合の項が席を超える盤");
        Assert.Equal(frac * man, got, frac * man * 1e-9);
    }

    [Theory]
    [InlineData(1e-4)]
    [InlineData(1e4)]
    public void T3_皆兵と選抜で倍率の差が無い(double envelopeScale)
    {
        var sel = Board(ConscriptionLaw.Selective, envelopeScale);
        var uni = Board(ConscriptionLaw.Universal, envelopeScale);
        double f = sel.Coef.MobilizationConscriptFrac.Value;
        double a = Military.SeatsTotal(sel, sel.Coef, true, f, out _, out _, out _);
        double b = Military.SeatsTotal(uni, uni.Coef, true, f, out _, out _, out _);
        Assert.Equal(a, b, a * 1e-9);   // 割合を同じに渡せば同じ目標（法の倍率は掛けない）
    }

    [Fact]
    public void T4_平時は席の州按分の和で_戦時の目標は席を下回らない()
    {
        var w = Board(ConscriptionLaw.Selective, 1e-4);
        double peace = Military.SeatsTotal(w, w.Coef, false, 0.22, out double sustain, out _, out _);
        Assert.Equal(sustain, peace, System.Math.Max(1e-9, sustain * 1e-9));
        double war = Military.SeatsTotal(w, w.Coef, true, 0.22, out _, out _, out _);
        Assert.True(war >= peace * (1 - 1e-12));
    }
}
