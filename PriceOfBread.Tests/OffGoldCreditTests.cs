using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2348) c368cg：外国からの信用は 債務×為替×国債の利回り の 3 項で、兌換の度合いを直に読まない（名簿 202・台帳 A150）。
/// 盤面は試験の中で置く：同じ設定の 2 国（イギリスの双子・同じ種）を並べ、国債・利回り・為替・兌換だけを書いて本番の CapitalMarket.Step を 1 回通す。期待は手の数。
/// T1・T2・T4＝兌換 0 の国の信用（着手前の木では半分になって赤）。T4b＝お金の保存の対照。T5＝国債の金利の上乗せが外資の率に効くのは信用の 1 か所だけ（0 の 274）。
/// 事前登録 measurements/m2348_20261227_prereg_cg.txt・突然変異 scripts/instruments/m2348/mut_cg.py。</summary>
public class OffGoldCreditTests
{
    private const double Near = 1e-12;

    private static double Savings(World w)
        => w.Regions.SelectMany(r => r.Pops).Where(p => !p.IsSoldier && p.IsModernElite).Sum(p => Math.Max(0, p.Savings.Value));

    /// <summary>双子の 2 国。外資と利払いの残高は 0・政策金利は同じ・国債 0・上乗せ 0・為替 1・完全な兌換から始める（試験が要る所だけ書き替える）。</summary>
    private static (MultiNationSim Sim, World A, World B) Twins(Coefficients coef)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Britain()], 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        foreach (var w in new[] { a, b })
        {
            w.ForeignIntPaidThisQuarter = 0; w.ForeignCapitalIn = default; w.CapitalAbroad = default;
            w.GovDebt = default; w.ForeignDebt = default; w.ForeignBondClaims = default; Spread(w, 0); w.InterestRate = 0.4; w.ExchangeRate = 1.0; w.Convertibility = 1.0;
            w.Explain = new ExplainLedger();
            Assert.True(w.NominalGdpPerMonth.Value > 1 && Savings(w) > 1, "前提が崩れた：名目 GDP か投資家の貯蓄が無い");
        }
        return (sim, a, b);
    }

    /// <summary>民間の工場 20 スロット・先月の儲け 0.5（1 スロットの値段が単位）だけを置く（ほかの工場は倒産）＝工場の手取りの率が 0 でない盤。</summary>
    private static void Factory(World w) => FactorySignalTests.Put(w, new FactorySignalTests.F(20, 0, 0.5));
    private static void Debt(World w, double yearsOfGdp) => w.GovDebt = new MoneyStock(w.NominalGdpPerMonth.Value * 12 * yearsOfGdp);
    private static void Spread(World w, double perYear) => w.GovBondRatePerYear = new RatePerYear(w.Coef.BondBaseRatePerYear.Value + perYear);
    private static double Return(World w) { var t = w.Explain!.Get("CapitalReturn"); Assert.Equal(2, t.Count); return t.Sum(x => x.Delta); }
    private static double Cr(World w, Coefficients c) => CapitalMarket.CreditOf(w, c).Rating;   // (2379) 名簿 477
    private static void Is(double hand, double got, string what, double tol = Near) => Assert.True(Math.Abs(hand - got) <= tol, $"{what}：手の数 {hand:R}・実際 {got:R}");

    [Fact]
    public void T1_為替が同じなら兌換0と1の国の信用と外資の率は同じ()
    {
        var coef = new Coefficients(); var (sim, a, b) = Twins(coef);
        foreach (var w in new[] { a, b }) { Debt(w, 0.9); Spread(w, 0.04); }
        a.Convertibility = 0.0; b.Convertibility = 1.0;
        double crA = Cr(a, coef), crB = Cr(b, coef);   // (2379) Step の前の盤で純関数を読む（Step が国債や為替を動かした後の値と取り違えない）
        CapitalMarket.Step(sim.Nations, coef);
        Is(0.7 * 0.94, crA, "兌換 0 の国の信用"); Is(0.7 * 0.94, crB, "兌換 1 の国の信用");
        Assert.Equal(BitConverter.DoubleToInt64Bits(crB), BitConverter.DoubleToInt64Bits(crA));
        Assert.Equal(Return(b), Return(a));
        foreach (var w in new[] { a, b }) { Assert.Equal(0.0, w.ForeignCapitalIn.Value); Assert.Equal(0.0, w.CapitalAbroad.Value); }   // 率が同じ＝新規の流れは立たない
    }

    [Fact]
    public void T2_兌換が同じなら為替が下がった国の信用だけがその分下がる()
    {
        var coef = new Coefficients(); var (sim, a, b) = Twins(coef);
        foreach (var w in new[] { a, b }) { Debt(w, 0.9); Spread(w, 0.04); w.Convertibility = 0.0; }
        a.ExchangeRate = 0.6;
        double crA = Cr(a, coef), crB = Cr(b, coef);
        CapitalMarket.Step(sim.Nations, coef);
        Is(0.3948, crA, "為替 0.6 の国の信用"); Is(0.658, crB, "為替 1.0 の国の信用");
        Assert.True(Return(a) < Return(b), $"信用の低い国の外資の率が低くない（{Return(a):R}・{Return(b):R}）");
    }

    [Fact]
    public void T4_不換の国からの逃げは為替と国債の分だけで両建てのまま保存する()
    {
        var coef = new Coefficients { CapitalFlightRatePerQuarter = new RatePerQuarter(0.15), CapitalDividendRatePerQuarter = new RatePerQuarter(0), CapitalDividendFromHostRent = 0, CapitalDemandScale = 0 };
        var (sim, a, b) = Twins(coef);
        a.Convertibility = 0.0; a.ExchangeRate = 0.6; Spread(a, 0.04); Spread(b, 0.04);
        a.ForeignCapitalIn = new MoneyStock(0.2 * Savings(a)); b.ForeignCapitalIn = new MoneyStock(0.2 * Savings(b));
        double gold = a.ForeignCapitalIn.Value * 0.6 + b.ForeignCapitalIn.Value;
        a.CapitalAbroad = new MoneyStock(gold / 2 / 0.6); b.CapitalAbroad = new MoneyStock(gold / 2);
        double fa = a.ForeignCapitalIn.Value, fb = b.ForeignCapitalIn.Value, sav = Savings(a) * 0.6 + Savings(b);
        CapitalMarket.Step(sim.Nations, coef);
        Is(0.9346, a.ForeignCapitalIn.Value / fa, "兌換 0・為替 0.6 の国に残る外資の割合", 1e-9);   // 1−0.15×(1−0.6×0.94)
        Is(0.991, b.ForeignCapitalIn.Value / fb, "兌換 1・為替 1 の国に残る外資の割合", 1e-9);         // 1−0.15×(1−0.94)
        Is(1.0, (Savings(a) * 0.6 + Savings(b)) / sav, "金建ての投資家の貯蓄の和", 1e-9);
        Is(1.0, (a.CapitalAbroad.Value * 0.6 + b.CapitalAbroad.Value) / (a.ForeignCapitalIn.Value * 0.6 + b.ForeignCapitalIn.Value), "対外資産の和÷外資の残高の和", 1e-9);
    }

    [Fact]
    public void T4b_新規の流れは不換の受け手でも出た額と入った額が為替を通して同じ()
    {
        var coef = new Coefficients { CapitalFlightRatePerQuarter = new RatePerQuarter(0), CapitalDividendRatePerQuarter = new RatePerQuarter(0), CapitalDividendFromHostRent = 0 };
        var (sim, a, b) = Twins(coef);
        a.Convertibility = 0.0; a.ExchangeRate = 0.6; Debt(b, 2.4);   // 受け手＝兌換 0・為替 0.6（信用 0.6）・出し手＝国債÷年 GDP 2.4（信用 0.2）
        double sa = Savings(a), sb = Savings(b);
        CapitalMarket.Step(sim.Nations, coef);
        double got = a.ForeignCapitalIn.Value, sent = b.CapitalAbroad.Value;
        Assert.True(got > 1e-3 && sent > 1e-3, $"前提が崩れた：新規の流れが立たない（入り {got:R}・出 {sent:R}）");
        Assert.Equal(0.0, b.ForeignCapitalIn.Value); Assert.Equal(0.0, a.CapitalAbroad.Value);
        Is(sent, got * 0.6, "受け手の入り（金建て）＝出し手の出（金建て）", 1e-9 * sent);
        Is(got, Savings(a) - sa, "受け手の投資家の貯蓄の増え＝請求権の増え", 1e-9 * sa);
        Is(sent, sb - Savings(b), "出し手の投資家の貯蓄の減り＝請求権の増え", 1e-9 * sb);
    }

    [Fact]
    public void T5_国債の金利の上乗せが外資の率に効くのは信用の1か所だけ()
    {
        var coef = new Coefficients(); var (sim, a, b) = Twins(coef); Factory(a); Factory(b);
        double crFull = Cr(a, coef);
        CapitalMarket.Step(sim.Nations, coef);
        double full = Return(a); Is(0.264, a.Explain!.Get("CapitalReturn")[0].Delta, "工場の手取りの率（信用 1）＝12×(0.5÷20−0.003)", 1e-9); Is(1.0, crFull, "上乗せも国債も無い国の信用"); Is(0.4, a.Explain!.Get("CapitalReturn")[1].Delta, "政策金利の分（信用 1）");
        var (sim2, s, d) = Twins(coef); Factory(s); Factory(d);
        Spread(s, 0.1); Debt(d, 0.45);   // どちらも信用 0.85＝上乗せ 10%×1.5 と 国債 0.45÷3
        double crS = Cr(s, coef), crD = Cr(d, coef);
        CapitalMarket.Step(sim2.Nations, coef);
        Is(0.85, crS, "上乗せの国の信用"); Is(0.85, crD, "国債の国の信用");
        Is(Return(d), Return(s), "上乗せの国の外資の率＝同じ信用で上乗せの無い国の率（上乗せが別の道でも効けば下がる）");
        Is(0.2415, s.Explain!.Get("CapitalReturn")[0].Delta, "工場の手取りの率（信用 0.85）＝12×(0.925×0.5÷20−0.003)", 1e-9);
        Is(0.34, s.Explain!.Get("CapitalReturn")[1].Delta, "政策金利の分（信用 0.85）");
        Assert.True(Return(s) < full, $"上乗せで外資の率が下がらない（{full:R}→{Return(s):R}）");
        foreach (var w in new[] { s, d }) { Assert.True(w.ForeignCapitalIn.Value < 1e-6 && w.CapitalAbroad.Value < 1e-6, "率が同じ 2 国の間に新規の流れが立った"); }
    }
}
