using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国内の資本の逃避の仕組みを消した後の、国際金融の段（<see cref="CapitalMarket.Step"/>）の番人：切り下げの累計は投資家の貯蓄を国の外へ動かさない。
/// 残る道（外国の投資家の引き揚げ・配当・新規の投資）は両建てのまま、お金の和と〈対外資産の和＝外資の残高の和〉を保つ。
/// 盤面＝英仏普の 3 国。期待は盤面に置いた数と手の数から作る（信用だけは Step が World に書いた値を読む）。
/// 突然変異：消した逃避の塊を戻す／受け取った配当を対外資産に足す／引き揚げで対外資産を減らさない／引き揚げを消す／戻しを国の輪の中で配る。</summary>
public class DevaluationKeepsSavingsHomeTests
{
    private const double FlightRate = 0.15, DivRate = 0.02;
    private static readonly string[] Names = ["イギリス", "フランス", "プロイセン"];

    private static Coefficients Coef(double flight, double dividend, double newFlow) => new()
    {
        CapitalFlightRatePerQuarter = new RatePerQuarter(flight), CapitalDividendRatePerQuarter = new RatePerQuarter(dividend),
        CapitalDividendFromHostRent = 0, CapitalDemandScale = newFlow,
    };

    /// <summary>試験の側の読み：投資家（兵でない近代の上層）の正の貯蓄の和。</summary>
    private static double Savings(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!p.IsSoldier && p.IsModernElite) s += Math.Max(0, p.Savings.Value);
        return s;
    }

    /// <summary><paramref name="order"/> の順に並べた 3 国。返りの World は英・仏・普の順。外資の残高＝投資家の貯蓄×fciShare・同じ額（金建て）を 3 国が等しく外に持つ。</summary>
    private static (MultiNationSim Sim, World[] W) Board(Coefficients coef, double[] fx, double[] fciShare, int[]? order = null)
    {
        order ??= [0, 1, 2];
        var sim = new MultiNationSim(order.Select(k => OpeningFixture.Named(Names[k])).ToArray(), 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        var w = new World[3];
        for (int k = 0; k < 3; k++) w[order[k]] = sim.Nations[k].World;
        double gold = 0;
        for (int i = 0; i < 3; i++)
        {
            w[i].ExchangeRate = fx[i]; w[i].ForeignIntPaidThisQuarter = 0; w[i].CumulativeDevaluation = 0;
            Assert.True(w[i].NominalGdpPerMonth.Value > 0 && Savings(w[i]) > 1, $"前提が崩れた：{Names[i]} の名目 GDP か投資家の貯蓄が無い");
            w[i].ForeignCapitalIn = new MoneyStock(fciShare[i] * Savings(w[i]));
            gold += w[i].ForeignCapitalIn.Value * fx[i];
        }
        for (int i = 0; i < 3; i++) w[i].CapitalAbroad = new MoneyStock(gold / 3 / fx[i]);
        return (sim, w);
    }

    private static void Devalue(World[] w) { foreach (var x in w) x.CumulativeDevaluation = x.NominalGdpPerMonth.Value * 1000.0; }

    private static List<long> Bits(World[] all)
    {
        var b = new List<long>();
        foreach (var w in all)
        {
            foreach (var r in w.Regions) foreach (var p in r.Pops) b.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value));
            foreach (var v in new[] { w.ForeignCapitalIn, w.CapitalAbroad, w.BaseMoney, w.CumulativeTradeFlow, w.Treasury }) b.Add(BitConverter.DoubleToInt64Bits(v.Value));
        }
        return b;
    }

    private static void Near(double expect, double actual, double scale, string what)
        => Assert.True(Math.Abs(expect - actual) <= 1e-9 * Math.Max(1.0, Math.Abs(scale)), $"{what}：手の数 {expect:R}・実際 {actual:R}");

    [Fact]
    public void 切り下げの累計が大きくても外資の無い国の投資家の貯蓄は国の外へ動かない()
    {
        var coef = Coef(FlightRate, DivRate, 0);
        var (sim, w) = Board(coef, [1.0, 1.0, 1.0], [0, 0, 0]);
        Devalue(w);
        var before = Bits(w);
        CapitalMarket.Step(sim.Nations, coef);
        Assert.True(before.SequenceEqual(Bits(w)), "外資も新規の流れも無い盤面で、切り下げの累計だけで投資家の貯蓄か請求権が動いた");
        for (int i = 0; i < 3; i++) { Assert.Equal(0.0, w[i].CapitalAbroad.Value); Assert.Equal(0.0, w[i].ForeignCapitalIn.Value); }
    }

    [Fact]
    public void 切り下げの累計が0でも月のGDPの千倍でも段の結果はビットで同じ()
    {
        var res = new List<long>[2]; var start = new List<long>();
        for (int k = 0; k < 2; k++)
        {
            var coef = Coef(FlightRate, DivRate, new Coefficients().CapitalDemandScale);   // 引き揚げ・配当・新規の流れは全て動く
            var (sim, w) = Board(coef, [1.0, 0.5, 0.8], [0.2, 0.5, 0.3]);
            if (k == 1) Devalue(w); else start = Bits(w);
            CapitalMarket.Step(sim.Nations, coef);
            res[k] = Bits(w);
        }
        Assert.False(start.SequenceEqual(res[0]), "対照：段が何も動かしていない");
        Assert.True(res[0].SequenceEqual(res[1]), "切り下げの累計が国際金融の段の結果を変えた");
    }

    [Fact]
    public void 新規の流れを止めて40四半期回すと請求権の和は1度も増えない()
    {
        var coef = Coef(FlightRate, DivRate, 0);
        var (sim, w) = Board(coef, [1.0, 1.0, 1.0], [0.2, 0.5, 0.3]);
        Devalue(w);
        double inPrev = w.Sum(x => x.ForeignCapitalIn.Value), abPrev = w.Sum(x => x.CapitalAbroad.Value), in0 = inPrev;
        for (int q = 0; q < 40; q++)
        {
            CapitalMarket.Step(sim.Nations, coef);
            double inn = w.Sum(x => x.ForeignCapitalIn.Value), ab = w.Sum(x => x.CapitalAbroad.Value);
            Assert.True(inn <= inPrev * (1 + 1e-12), $"{q} 期：新規の投資が無いのに外資の残高の和が増えた {inPrev:R}→{inn:R}");
            Assert.True(ab <= abPrev * (1 + 1e-12), $"{q} 期：新規の投資が無いのに対外資産の和が増えた {abPrev:R}→{ab:R}");
            Near(inn, ab, in0, $"{q} 期：対外資産の和＝外資の残高の和");
            inPrev = inn; abPrev = ab;
        }
        Assert.True(inPrev < in0, "対照：引き揚げが 1 度も起きていない");
    }

    [Fact]
    public void 信用が9割の国からの引き揚げは残高の1分5厘で両建てのまま()
    {
        var coef = Coef(FlightRate, 0, 0);
        var (sim, w) = Board(coef, [1.0, 1.0, 1.0], [0, 0.5, 0.3]);
        Devalue(w);
        foreach (var x in w)
        {   // 信用＝債務の項 1 × 為替の項 1 × 国債の金利の項（1−重み×金利の上乗せ）＝0.9
            x.GovDebt = default; x.Convertibility = 1.0;
            x.GovBondRatePerYear = new RatePerYear(coef.BondBaseRatePerYear.Value + 0.1 / coef.BondYieldFlightWeight);
        }
        double[] fci = w.Select(x => x.ForeignCapitalIn.Value).ToArray(), sav = w.Select(Savings).ToArray(), ab = w.Select(x => x.CapitalAbroad.Value).ToArray(), bm = w.Select(x => x.BaseMoney.Value).ToArray();
        var guards = Array.ConvertAll(w, x => new MoneyConservation(x));
        double[] cr = w.Select(x => CapitalMarket.CreditOf(x, coef).Rating).ToArray();   // (2379) Step の前の盤で読む
        CapitalMarket.Step(sim.Nations, coef);
        double total = fci.Sum(), scale = sav.Sum();
        for (int i = 0; i < 3; i++)
        {
            Assert.True(Math.Abs(cr[i] - 0.9) < 1e-12, $"前提が崩れた：{Names[i]} の信用 {cr[i]:R}");
            Near(fci[i] * (1 - 0.015), w[i].ForeignCapitalIn.Value, scale, $"{Names[i]} の外資の残高");
            Near(ab[i] * (1 - 0.015), w[i].CapitalAbroad.Value, scale, $"{Names[i]} の対外資産");
            Near(sav[i] - 0.015 * fci[i] + 0.015 * total / 3, Savings(w[i]), scale, $"{Names[i]} の投資家の貯蓄");
            guards[i].Check(w[i]);
        }
        Assert.True(0.015 * total > 1e-6 * scale, "対照：引き揚げが許しの幅に埋もれる");
        Near(w.Sum(x => x.ForeignCapitalIn.Value), w.Sum(x => x.CapitalAbroad.Value), scale, "対外資産の和＝外資の残高の和");
        Near(bm.Sum(), w.Sum(x => x.BaseMoney.Value), bm.Sum(), "世界の基礎貨幣の和");
    }

    /// <summary>払いは四半期の頭の自分の貯蓄だけで決まる：仏は請求が貯蓄を超え、自分も対外資産を持つ＝戻しを国の輪の中で配ると、受け取った分まで払って手の数から外れる。</summary>
    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(0, 2, 1)]
    [InlineData(1, 0, 2)]
    [InlineData(1, 2, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(2, 1, 0)]
    public void 貯蓄が請求に足りない国があっても引き揚げと配当は国の並びに依らない(int a, int b, int c)
    {
        double[] fx = [1.0, 0.5, 0.8];
        var coef = Coef(FlightRate, DivRate, 0);
        var (sim, w) = Board(coef, fx, [0.2, 100.0, 0.3], [a, b, c]);
        double[] sav = w.Select(Savings).ToArray(), fci = w.Select(x => x.ForeignCapitalIn.Value).ToArray(), ab = w.Select(x => x.CapitalAbroad.Value).ToArray();
        double[] cr = w.Select(x => CapitalMarket.CreditOf(x, coef).Rating).ToArray();   // (2379) Step の前の盤で読む
        CapitalMarket.Step(sim.Nations, coef);

        double[] drop = new double[3], paid = new double[3];
        double dropGold = 0, paidGold = 0, abGold = 0;
        for (int i = 0; i < 3; i++)
        {
            double back = FlightRate * (1 - cr[i]) * fci[i], div = DivRate * (fci[i] - back);
            paid[i] = Math.Min(sav[i], back + div);
            drop[i] = back + (div - (paid[i] - Math.Min(sav[i], back)));   // 引き揚げの全額＋払えなかった配当の分だけ請求権が落ちる
            Assert.True(i == 1 ? back + div > 1.5 * sav[i] : back + div < 0.5 * sav[i], $"前提が崩れた：{Names[i]} の請求 {back + div:R}・貯蓄 {sav[i]:R}");
            dropGold += drop[i] * fx[i]; paidGold += paid[i] * fx[i]; abGold += ab[i] * fx[i];
        }
        for (int i = 0; i < 3; i++)
        {
            double share = ab[i] * fx[i] / abGold;
            Near(fci[i] - drop[i], w[i].ForeignCapitalIn.Value, fci[i], $"{Names[i]} の外資の残高");
            Near(ab[i] - dropGold * share / fx[i], w[i].CapitalAbroad.Value, ab[i], $"{Names[i]} の対外資産");
            Near(sav[i] - paid[i] + paidGold * share / fx[i], Savings(w[i]), sav[i], $"{Names[i]} の投資家の貯蓄");
        }
    }

    [Fact]
    public void 新規の投資は両建て_対外資産の増えと外資の残高の増えの和が金建てで同じ()
    {
        double[] fx = [1.0, 0.5, 0.8];
        var coef = Coef(0, 0, new Coefficients().CapitalDemandScale);
        var (sim, w) = Board(coef, fx, [0, 0, 0]);
        Devalue(w);
        double[] sav = w.Select(Savings).ToArray();
        var guards = Array.ConvertAll(w, x => new MoneyConservation(x));
        CapitalMarket.Step(sim.Nations, coef);
        double outGold = 0, inGold = 0;
        for (int i = 0; i < 3; i++)
        {
            double o = w[i].CapitalAbroad.Value, n = w[i].ForeignCapitalIn.Value;
            Assert.True(o == 0 || n == 0, $"{Names[i]}：同じ四半期に出し手と受け手の両方");
            Near(sav[i] - o + n, Savings(w[i]), sav[i], $"{Names[i]} の投資家の貯蓄の動き＝請求権の動き");
            outGold += o * fx[i]; inGold += n * fx[i];
            guards[i].Check(w[i]);
        }
        Assert.True(outGold > 0, "前提が崩れた：新規の投資が 1 つも立たない");
        Assert.True(Math.Abs(outGold - inGold) <= 1e-9 * outGold, $"対外資産の増え {outGold:R} ≠ 外資の残高の増え {inGold:R}（金建て）");
    }
}
