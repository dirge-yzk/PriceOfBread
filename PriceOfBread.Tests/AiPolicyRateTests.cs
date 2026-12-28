using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2374) c374rs AI の政策金利の目標は、金融の過熱度の境で跳ばず、過熱度に比例して動く（事前登録 measurements/m2374_20261228_prereg_rs.txt の G1〜G4）。
/// 期待は全て手の数。直線は（過熱度 0.525・目標 0.27）と（0.7・0.385）を通る＝傾き 0.6571428…・過熱度 0 で −0.075。
/// 盤＝英を 1 四半期走らせた世界に、落ち込み・過熱度・貸しの残高・金利だけを置く。</summary>
public class AiPolicyRateTests(ITestOutputHelper output)
{
    private static World Board(double heat, double drawdown = 0, double? loans = null, double rate = 0.20)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        Assert.True(w.Bank is not null && w.GdpTrend > 1, "前提が崩れた：銀行が無いか、産出の平滑が立っていない");
        typeof(World).GetProperty("GdpPeak")!.SetValue(w, w.GdpTrend / (1 - drawdown));
        Assert.True(Math.Abs(w.GdpDrawdown.Value - drawdown) < 1e-12, $"前提が崩れた：落ち込み {w.GdpDrawdown.Value}");
        w.OnGoldStandard = false;   // 金本位の国は準備の比から決める＝AI の目標を使わない
        w.InterestRate = rate;
        w.Bank!.Heat = heat;
        if (loans is { } l) w.Bank.Loans = new MoneyStock(l);
        return w;
    }

    private static double Target(World w)
    {
        UtilityAgent.Apply(w, UtilityAgent.Stance.Modernize);
        return w.Policy.InterestRateTarget;
    }

    /// <summary>G1：目標は手の数と一致する。貸しの残高が 1 でも 1e9 でも同じ（読むのは上限に対する比）。
    /// ⚠突然変異：段の式へ戻す・傾きを半分にする・過熱度の代わりに貸し残高を読む・0.5 で切る で赤。</summary>
    [Theory]
    [InlineData(0.3, 0.1221429)]
    [InlineData(0.525, 0.27)]
    [InlineData(0.6, 0.3192857)]
    [InlineData(0.7, 0.385)]
    [InlineData(0.9, 0.5164286)]
    [InlineData(1.1, 0.6478571)]
    public void 目標は過熱度に比例し貸しの額は読まない(double heat, double expect)
    {
        foreach (double loans in new[] { 1.0, 1e9 })
        {
            double t = Target(Board(heat, loans: loans));
            Assert.True(Math.Abs(t - expect) <= 1e-6, $"過熱度 {heat}・貸し {loans}：目標 {t} が手の数 {expect} と違う");
        }
    }

    /// <summary>G1g：貸しがほとんど無い国では効く目標が 0 に当たり、金利は 12% だけ 0 へ寄る（0.20→0.176）。</summary>
    [Fact]
    public void 貸しがほとんど無い国の金利は0へ寄る()
    {
        var w = Board(0.05, rate: 0.20);
        Assert.Equal(0.12, w.Coef.PolicyBaseSpeed);   // 手の数の前提
        Target(w);
        Government.Step(w, w.Coef);
        Assert.True(Math.Abs(w.InterestRate - 0.176) <= 1e-9, $"金利 {w.InterestRate} が手の数 0.176 と違う");
    }

    /// <summary>G2：旧の段の境（0.525 と 0.7）の両側で目標はほとんど同じ。過熱度が上がれば必ず上がる。⚠突然変異：段の式へ戻す・0.5 で切る で赤。</summary>
    [Fact]
    public void 境の両側で目標は跳ばず過熱度とともに上がる()
    {
        var w = Board(0);
        double At(double h) { w.Bank!.Heat = h; return Target(w); }
        foreach (double edge in new[] { 0.525, 0.7 })
        {
            double d = At(edge + 1e-6) - At(edge - 1e-6);
            Assert.True(d > 0 && d < 1e-5, $"過熱度 {edge} の両側で目標が {d} 動く");
        }
        for (int i = 1; i <= 30; i++)
            Assert.True(At(i * 0.05) > At((i - 1) * 0.05) + 0.01, $"過熱度 {(i - 1) * 0.05:F2}→{i * 0.05:F2} で目標が上がらない（{At((i - 1) * 0.05)}→{At(i * 0.05)}）");
    }

    /// <summary>G3：産出の落ち込みが 0.08 を超える間は過熱度によらず 0.05、超えなければ過熱度の式。⚠突然変異：不況の枝を外す で赤。</summary>
    [Theory]
    [InlineData(0.09, 0.3, 0.05)]
    [InlineData(0.09, 0.9, 0.05)]
    [InlineData(0.07, 0.3, 0.1221429)]
    [InlineData(0.07, 0.9, 0.5164286)]
    public void 不況の間は緩和の金利で不況でなければ過熱度の式(double drawdown, double heat, double expect)
    {
        double t = Target(Board(heat, drawdown));
        Assert.True(Math.Abs(t - expect) <= 1e-6, $"落ち込み {drawdown}・過熱度 {heat}：目標 {t} が手の数 {expect} と違う");
    }

    /// <summary>G4：輪の番。信頼と貸しの上限を止めた銀行で、AI の決め→政策の寄り→貸しの 90 日を 40 四半期回す。後ろの 20 四半期の効く目標（5% 刻み）の動きは 1 刻み以内で、
    /// 金利の平均は手の釣り合い〈過熱度＝信頼×(1−1.5×金利)・金利＝−0.075＋0.6571428×過熱度〉の ±0.03（信頼 0.9 で 0.2737・0.8 で 0.2520）。
    /// 段の式は信頼 0.9 と 0.8 で釣り合いを持たず、0.20 と 0.30 の間を行き来する。⚠突然変異：段の式へ戻す・貸し残高を読む で赤。</summary>
    [Theory]
    [InlineData(0.9, 1.0, 0.0, 0.2737)]
    [InlineData(0.9, 0.3, 0.45, 0.2737)]
    [InlineData(0.8, 1.0, 0.0, 0.2520)]
    [InlineData(0.8, 0.3, 0.45, 0.2520)]
    public void 信頼と上限が動かない銀行では金利の目標が1刻みの内に収まる(double conf, double heat0, double rate0, double balance)
    {
        var w = Board(heat0, rate: rate0);
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        inv.LastEarnedPerMonth = new MoneyPerMonth(1e30);   // 返せる額が効かない所得＝上限は準備（基礎貨幣は輪の中で動かない）
        w.Explain = new ExplainLedger();
        w.Bank!.Confidence = conf;
        Credit.Step(w, w.Coef);
        double cap = w.Explain.Get("CreditTarget")[0].Delta;
        Assert.True(cap > 0, $"前提が崩れた：貸しの上限 {cap}");
        double d = heat0 * cap - w.Bank.Loans.Value;
        Assert.True(d > 0, $"前提が崩れた：置く貸しが今の貸しより少ない（差 {d}）");
        w.Bank.Loans += new MoneyStock(d); inv.SetSavings(inv.Savings.Value + d);   // 貸しと預けの対＝基礎貨幣（上限）は動かず、回収は預けで足りる
        w.Bank.Heat = heat0; w.InterestRate = rate0;

        var puts = new List<double>(); var rates = new List<double>(); var heats = new List<double>();
        for (int q = 0; q < 40; q++)
        {
            puts.Add(Math.Round(Math.Clamp(Target(w), 0, 1) / 0.05, MidpointRounding.AwayFromZero) * 0.05);
            Government.Step(w, w.Coef);
            for (int day = 0; day < 90; day++) { w.Bank.Confidence = conf; Credit.Step(w, w.Coef); }
            rates.Add(w.InterestRate); heats.Add(w.Bank.Heat);
        }
        output.WriteLine($"信頼 {conf}・始め {heat0}/{rate0}：効く目標 {string.Join(" ", puts.Select(x => x.ToString("F2")))}");
        output.WriteLine($"  金利 {string.Join(" ", rates.Select(x => x.ToString("F3")))}");
        output.WriteLine($"  過熱度 {string.Join(" ", heats.Select(x => x.ToString("F3")))}");
        Assert.True(Math.Abs(w.Explain.Get("CreditTarget")[0].Delta - cap) <= 0.03 * cap, $"前提が崩れた：貸しの上限が動いた（{cap}→{w.Explain.Get("CreditTarget")[0].Delta}）");
        var last = puts.Skip(20).ToArray();
        Assert.True(last.Max() - last.Min() <= 0.05 + 1e-9, $"後ろの 20 四半期の効く目標が {last.Min():F2}〜{last.Max():F2} で行き来する");
        double mean = rates.Skip(20).Average();
        Assert.True(Math.Abs(mean - balance) <= 0.03, $"金利の平均 {mean} が手の釣り合い {balance} から離れた");
    }
}
