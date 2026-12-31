using System;
using System.Collections.Generic;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2426) c387oh AI の政策金利の目標は、1 人あたりの産出の落ち込みに比例して下がる（事前登録 measurements/m2426_20270101_prereg_oh.txt の G2・G4）。
/// 期待は全て手の数：落ち込み 0 で 0.25・0.08 で 0.05 を通る直線（傾き −2.5）。貸しの残高・投資家の所得・国の総額の落ち込みは読まない。
/// 盤＝英を 1 四半期走らせた世界に、落ち込み・貸しの残高・投資家の所得・金利だけを置き、銀行を 1 日回してから決めさせる。</summary>
public class AiPolicyRateTests
{
    /// <summary>perHead＝1 人あたりの落ち込み・total＝総額の落ち込み（書かなければ同じ）・loanRatio＝貸し÷返せる額・incomeMul＝投資家の所得の倍。</summary>
    private static World Board(double perHead, double? total = null, double loanRatio = 0.6, double incomeMul = 1.0, double rate = 0.25)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        Assert.True(w.Bank is not null && w.GdpTrend > 1, "前提が崩れた：銀行が無いか、産出の平滑が立っていない");
        w.OnGoldStandard = false;   // 金本位の国は準備の比から決める＝AI の目標を使わない
        w.InterestRate = rate;
        double repayable = 0.05 * w.BaseMoney.Value;   // 準備の上限（基礎貨幣の約 2 倍）よりずっと小さい＝上限は返せる額
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        inv.LastEarnedPerMonth = new MoneyPerMonth(incomeMul * repayable / 60.0);   // 返せる額＝前の月の所得×60 か月
        double d = loanRatio * repayable - w.Bank!.Loans.Value;
        w.Bank.Loans += new MoneyStock(d); inv.SetSavings(inv.Savings.Value + d);
        w.Explain = new ExplainLedger();
        Credit.Step(w, w.Coef);
        Assert.Equal(incomeMul, w.Explain.Get("CreditTarget")[0].Delta / repayable, 9);   // 前提：上限は置いた所得から決まる
        Put(w, perHead, total ?? perHead);
        return w;
    }

    private static void Put(World w, double perHead, double total)
    {
        typeof(World).GetProperty("GdpPcPeak")!.SetValue(w, w.GdpPcTrend / (1 - perHead));
        typeof(World).GetProperty("GdpPeak")!.SetValue(w, w.GdpTrend / (1 - total));
        Assert.True(Math.Abs(w.GdpPcDrawdown.Value - perHead) < 1e-12 && Math.Abs(w.GdpDrawdown.Value - total) < 1e-12, $"前提が崩れた：落ち込み {w.GdpPcDrawdown.Value}／{w.GdpDrawdown.Value}");
    }

    private static double Target(World w)
    {
        UtilityAgent.Apply(w, UtilityAgent.Stance.Modernize);
        return w.Policy.InterestRateTarget;
    }

    /// <summary>G2：目標は手の数と一致する。貸しが返せる額の 0.6 倍でも 2 倍でも、投資家の所得が半分でも同じ。
    /// ⚠突然変異：過熱度の直線を戻す・傾きを 0 にする・2 段（0.25 と 0.05）にする で赤。</summary>
    [Theory]
    [InlineData(0.0, 0.25)]
    [InlineData(0.02, 0.20)]
    [InlineData(0.04, 0.15)]
    [InlineData(0.08, 0.05)]
    [InlineData(0.12, -0.05)]
    public void 目標は一人あたりの落ち込みに比例し貸しも所得も読まない(double drawdown, double expect)
    {
        foreach (double loanRatio in new[] { 0.6, 2.0 })
            foreach (double income in new[] { 1.0, 0.5 })
            {
                double t = Target(Board(drawdown, loanRatio: loanRatio, incomeMul: income));
                Assert.True(Math.Abs(t - expect) <= 1e-9, $"落ち込み {drawdown}・貸し {loanRatio}・所得 {income}：目標 {t} が手の数 {expect} と違う");
            }
    }

    /// <summary>G2：不況の境 0.08 の両側で目標は跳ばない（傾き −2.5 × 2e-6＝5e-6）。⚠突然変異：2 段にする・傾きを 0 にする で赤。</summary>
    [Fact]
    public void 不況の境の両側で目標は跳ばない()
    {
        var w = Board(0);
        double At(double d) { Put(w, d, d); return Target(w); }
        double step = At(0.08 - 1e-6) - At(0.08 + 1e-6);
        Assert.True(Math.Abs(step - 5e-6) < 1e-9, $"境の両側で目標が {step} 動く（手の数 5e-6）");
    }

    /// <summary>G2：効く金利は 0〜1 の内で目標へ 12% ずつ寄る。落ち込み 0.12 では 0 へ向かい（0.20→0.176）、落ち込みが消えれば金利 0 の盤からも上がる（0→0.03）。</summary>
    [Fact]
    public void 深い不況の金利は0へ寄り不況が終われば0からも戻る()
    {
        var w = Board(0.12, rate: 0.20);
        Assert.Equal(0.12, w.Coef.PolicyBaseSpeed);   // 手の数の前提
        Target(w);
        Government.Step(w, w.Coef);
        Assert.True(Math.Abs(w.InterestRate - 0.176) <= 1e-9, $"金利 {w.InterestRate} が手の数 0.176 と違う");
        w.InterestRate = 0; Put(w, 0, 0);
        Target(w);
        Government.Step(w, w.Coef);
        Assert.True(Math.Abs(w.InterestRate - 0.03) <= 1e-9, $"金利 {w.InterestRate} が手の数 0.03 と違う");
    }

    /// <summary>G4：総額だけが 30% 落ちた国（1 人あたりは落ちていない）の目標は 0.25 のまま。⚠突然変異：総額の落ち込みを読む・過熱度の直線を戻す で赤。</summary>
    [Fact]
    public void 総額だけの落ち込みでは目標が動かない()
    {
        double t = Target(Board(0, total: 0.30));
        Assert.True(Math.Abs(t - 0.25) <= 1e-9, $"総額だけが落ちた国の目標 {t} が 0.25 と違う");
    }

    /// <summary>G4：本物の割譲。仏が 1 人あたりの産出が国の平均以下の州（首都を除く）を全て英へ渡し、景気の追跡を 8 四半期回す。総額の落ち込みは立つが、目標は渡す前より下がらない。
    /// ⚠突然変異：総額の落ち込みを読む で赤。着手前の木では緑（総額の落ち込みが不況の境 0.08 に届かない）＝門には数えない。</summary>
    [Fact]
    public void 割譲だけでは金利の目標が下がらない()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        sim.Run(1);
        var fr = sim.Nations[0].World; var br = sim.Nations[1].World;
        static double Out(Region r) { double g = 0; foreach (var s in r.Producers) { var good = r.GoodOf(s.GoodId); if (good is null || good.Tier == GoodTier.Service) continue; g += s.Output * good.RefPrice; } return g; }
        double outSum = 0, popSum = 0; foreach (var r in fr.Regions) { outSum += Out(r); popSum += r.SumPopulation(); }
        double mean = outSum / popSum;   // 同じ数え方の国の平均（サービスを除く産出÷人口）
        var cede = new List<Region>();
        foreach (var r in fr.Regions) if (r.Id != 0 && r.SumPopulation() > 0 && Out(r) / r.SumPopulation() <= mean) cede.Add(r);
        Assert.True(cede.Count > 0, "前提が崩れた：1 人あたりが国の平均以下の州がない");
        for (int i = 0; i < 60; i++) fr.UpdateGdpCycle();   // 平滑を今の産出へ寄せ切る＝割譲の分だけ総額の落ち込みが立つ
        double before = Target(fr), perHead0 = fr.GdpPcDrawdown.Value;
        foreach (var r in cede) Territory.TransferRegion(fr, br, r, Territory.Rehoming.Ceded);
        for (int i = 0; i < 8; i++) fr.UpdateGdpCycle();
        Assert.True(fr.GdpDrawdown.Value > 0.05 && fr.GdpPcDrawdown.Value <= perHead0 + 1e-12, $"前提が崩れた：割譲で総額だけが落ちていない（総額 {fr.GdpDrawdown.Value}・1 人あたり {perHead0}→{fr.GdpPcDrawdown.Value}）");
        double after = Target(fr);
        Assert.True(after >= before - 1e-9, $"割譲だけで目標が下がった（{before}→{after}・総額の落ち込み {fr.GdpDrawdown.Value}・1 人あたり {fr.GdpPcDrawdown.Value}）");
    }
}
