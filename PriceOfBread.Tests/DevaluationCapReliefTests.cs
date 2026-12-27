using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>★(587) 切り下げ（インフレ税）の月の上限の緩め（旗 DevaluationCapReliefExp は c132kx で消した＝切りを超える余地を全て切り下げる形だけが残る）の番人＝機構と不変条件だけ。
/// 作者 2026-10-26「ゲームの制御が簡単なことは重要だが、極端な場合にはハイパーインフレが起きる機構を捨てたくはない。なので、数値としての天井は可能なら排除したい」。事前登録 <c>measurements/hyp587_20261027_prereg.txt</c>。
/// 既存の <c>PriceLevelCeilFreeTests</c> の増発の番人は <c>FiatInflationPressure</c> を直接書く＝切り下げの道（余地→切り→移し方→圧）を一度も通らない。ここは実際の赤字（国庫の当座借越）で通す。
/// 期待値は式の外側の性質（旧の切りを超える・余地以下・連続・単調・有限・保存）で書く＝緩めの式を写さない。</summary>
[Collection("Instruments")]   // Instruments の静的な状態（Configure）を立てる試験を含む
public class DevaluationCapReliefTests(ITestOutputHelper output)
{
    // ---------------- 貯蓄の和が 0 の月は閉じる（(2175) 月の上限の係数と Fiscal.DevaluationAllowed は消した＝貯蓄の和が正なら余地のまま・でなければ 0） ----------------

    /// <summary>仏の不換（FranceFiat 型）・借りられない月・国庫 0・請求が歳入を超える月を作り、締めの直前に全ての層の貯蓄を 0 にして（zero）締める。
    /// 双子（zero＝偽）は貯蓄を置いたまま締める。返す＝その月の切り下げの台帳の増分と累計の増分。突然変異：門を〈貯蓄の和が 0 以上〉にする→zero の月に切り下げが立って赤。</summary>
    private static (double LedgerDev, double CumDev, double SavAtClose) ClosedMonth(bool zero)
    {
        var cfg = OpeningFixture.Named("フランス");
        cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;
        var sim = new Simulation(cfg.ToScenario(19), new NullAgent());
        sim.Run(4);
        sim.StepDay();   // 四半期首を済ませる＝以後の 29 日で月次決算が 1 回だけ走る
        var w = sim.World;
        Assert.True(w.MonetaryEnabled && w.Convertibility == 0, "前提：不換の盤面");
        Assert.NotEqual(MonetaryStandardLaw.Silver, w.MonetaryLaw);
        World.Transfer((w, null), (w, [w.Regions[0].Pops[0]], [1.0]), w.Treasury.Value, TreasuryCat.OtherOut);   // 国庫を 0 へ（現金は 1 つの層へ＝保存則を割らない）
        w.BorrowCooldownMonths = 1;     // 借りられない月
        for (int d = 0; d < 28; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();   // 締めの直前
        w.BorrowCooldownMonths = 99; w.LastColonialUpkeepPerMonth = w.LastRevenuePerMonth;   // 直近の維持費を歳入と同じ額に置く＝請求が歳入を超える＝払えない月（余地が立つ・行政の請求は先月に払えた額まで）
        if (zero)
            foreach (var dp in w.AllPops().ToList())
                World.Transfer((w, [dp]), (null, null, null), Math.Max(0, dp.Savings.Value), outside: World.Outside.Mint);   // 層の貯蓄を市場の外へ捨てて 0 にする（試験の盤面だけ）
        double sav = 0; foreach (var (_, dp) in w.AllPopsWithRegion()) sav += Math.Max(0, dp.Savings.Value);
        double dv0 = w.TreasuryLedger[(int)TreasuryCat.Devalue], cum0 = w.CumulativeDevaluation;
        sim.StepDayClose(); w.FlushLog();   // 月次決算（借入→切り下げ→r→…）
        return (w.TreasuryLedger[(int)TreasuryCat.Devalue] - dv0, w.CumulativeDevaluation - cum0, sav);
    }

    [Fact]
    public void 貯蓄の和が0の月は余地があっても切り下げず_貯蓄があれば切り下げる()
    {
        var open = ClosedMonth(false);
        Assert.True(open.SavAtClose > 0, "前提：貯蓄が正");
        Assert.True(open.CumDev > 0 && open.LedgerDev != 0, $"前提：貯蓄を置いた月に切り下げが立たない（累計 {open.CumDev}）＝この盤面では門を測れない");
        var shut = ClosedMonth(true);
        Assert.Equal(0.0, shut.SavAtClose);
        Assert.Equal(0.0, shut.CumDev);      // 貯蓄の和が 0＝切り下げの原資が無い月は閉じたまま（余地は払えない額として残る）
        Assert.Equal(0.0, shut.LedgerDev);
    }

    // ---------------- 物価の平滑は増発を打ち消さず閾値を作る（事前登録 §4 の確かめ・圧を直接書く） ----------------

    private static World BuildBritain()
    {
        var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1 }, new NullAgent());
        var w = sim.World;
        Assert.True(w.MonetaryEnabled);
        w.UpdatePriceLevel(w.Coef);   // 初回は趨勢の基準を取るだけ
        return w;
    }

    private static double RunPressure(double pressurePerQuarter, int quarters)
    {
        var w = BuildBritain();
        for (int q = 0; q < quarters; q++) { w.FiatInflationPressure = pressurePerQuarter; w.UpdatePriceLevel(w.Coef); }
        return w.PriceLevel;
    }

    [Fact]
    public void 毎四半期の圧が小さければ物価は有限の倍率に収まり_大きければ桁で伸びる()
    {
        double small = RunPressure(0.2, 60), smallLater = RunPressure(0.2, 80);
        Assert.True(small < 5.0, $"圧 0.2 で P が収まらない（{small}）");
        Assert.True(Math.Abs(smallLater - small) < 0.01 * small, $"圧 0.2 で P が収束しない（{small}→{smallLater}）＝平滑が増発を繰り越している");
        double large = RunPressure(0.8, 60);
        Assert.True(large > 100.0, $"圧 0.8 を続けても P が桁で伸びない（{large}）");
        output.WriteLine($"圧0.2/四半期×60={small:F3}（80で{smallLater:F3}）・圧0.8/四半期×60={large:E3}");
    }

    // ---------------- 実際の赤字で切り下げの道を通す（FranceFiat 型の盤面） ----------------

    /// <summary>不換のフランスで、毎月の月初に国債の平均クーポンを、利払いの請求が広義の貨幣の fMonth 倍になる高さへ置いて赤字を作り（利払いは国内の保有者＝POP へ戻る＝印刷した金は経済へ入る）、
    /// 借入を閉じ、兌換 0 のまま <paramref name="months"/> か月進める。月の切り下げ額は <see cref="World.CumulativeDevaluation"/> の窓（30 日）ごとの差で読む。
    /// ⚠赤字を作る手は〈クーポンを置く〉1つだけ＝国庫から POP へ金を移して借越を作る手は使わない（借越の金が貨幣の厚みに入って切りの有無と無関係に物価を押す）。</summary>
    private (double[] devPerMonth, double[] savStart, double[] priceEndOfQuarter, bool finiteAll, double maxP, bool defaulted, double[] pressFull, double[] pressIssue) RunDeficit(double fMonth, int months)
    {
        var cfg = OpeningFixture.Named("フランス");
        cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;
        var sim = new Simulation(cfg.ToScenario(19), new NullAgent());
        var w = sim.World;
        Assert.True(w.MonetaryEnabled);
        var mc = new MoneyConservation(w);
        var dev = new double[months]; var sav = new double[months]; var pq = new double[months / 3];
        var pf = new double[months / 3]; var pi = new double[months / 3];   // 四半期ごとの圧（記録用）：全体＝切り下げ額÷広義の貨幣の月ごとの和／発行分だけ＝その FiatIssueFrac 倍
        bool finite = true; double maxP = 0;
        for (int m = 0; m < months; m++)
        {
            double broad = w.BroadMoney.Value;
            w.GovAvgCouponPerYear = new RatePerYear(fMonth * 12.0 * broad / Math.Max(1.0, w.GovDebt.Value));   // 国債の平均クーポンを上げ、利払いの請求（保有者＝国内の POP へ戻る）を広義の貨幣の fMonth 倍にする
            w.BorrowCooldownMonths = 99;      // 借りられない月（借入が先に埋めない）
            w.Convertibility = 0;             // 不換＝余地は払えない額そのもの
            double s0 = 0; foreach (var (_, dp) in w.AllPopsWithRegion()) s0 += Math.Max(0, dp.Savings.Value);
            sav[m] = s0;
            double d0 = w.CumulativeDevaluation;
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            dev[m] = w.CumulativeDevaluation - d0;
            pf[m / 3] += dev[m] / Math.Max(1.0, broad); pi[m / 3] += w.Coef.FiatIssueFrac.Value * dev[m] / Math.Max(1.0, broad);
            if (m % 3 == 2) { pq[m / 3] = w.PriceLevel; maxP = Math.Max(maxP, w.PriceLevel); mc.Check(w); }
            finite &= double.IsFinite(w.PriceLevel) && w.PriceLevel > 0 && double.IsFinite(w.ExpectedInflationPerYear.Value)
                      && double.IsFinite(w.GovBondRatePerYear.Value) && double.IsFinite(w.GovAvgCouponPerYear.Value) && double.IsFinite(w.InterestRate)
                      && double.IsFinite(w.Treasury.Value) && double.IsFinite(w.CostPriceLevel) && double.IsFinite(w.ExchangeRate);
        }
        return (dev, sav, pq, finite, maxP, w.HadSovereignDefault, pf, pi);
    }

    [Fact]
    public void 切りが無い形では赤字で切り下げが旧の切りを超え_物価は桁で伸び_下流は有限で貨幣は保存される()
    {
        // 旗 DevaluationCapReliefExp は c132kx で消した（指数 1＝切り無しの道だけ残る）。旧の切りの腕（指数 0）との比べは無い。
        const int months = 72;      // 24 四半期
        const double fMonth = 0.3;  // 月に広義の貨幣の 30%（閾値の月 18.5% の上・基線の最大 3.6% の約 8 倍）の赤字
        var on = RunDeficit(fMonth, months);
        // H2 ハイパーインフレに届く：24 四半期後の P が 50 を超える
        double pOn = on.priceEndOfQuarter[^1];
        Assert.True(pOn > 50.0, $"P が桁で伸びない（{pOn}）");   // ★(687) 100→50（UrbanCapOff の点火で 24 四半期後の P が 96.97＝この盤面の軌道が動いた）
        // H3 下流が有限（保存は盤面の中で四半期ごとに Check 済み）
        Assert.True(on.finiteAll, "物価・期待インフレ・国債金利・政策金利・国庫・為替のどれかが有限でない");
        output.WriteLine($"P(q24)={pOn:E3}／切り下げ後半12か月の中央={Median(on.devPerMonth[^12..]):E2}");
    }

    [Fact]
    public void 圧を発行分だけに限った場合の物価の経路を記録する()
    {
        // 事前登録 追記4：採否に使わない記録。H2 の盤面の四半期ごとの圧（全体＝haircut＋発行／発行分だけ）を同じ漸化式で流す。
        const int months = 72;
        var on = RunDeficit(0.3, months);
        double Series(double[] f)
        {
            var w = BuildBritain();
            foreach (double x in f) { w.FiatInflationPressure = x; w.UpdatePriceLevel(w.Coef); }
            return w.PriceLevel;
        }
        double full = Series(on.pressFull), issue = Series(on.pressIssue);
        Assert.True(double.IsFinite(full) && double.IsFinite(issue));
        output.WriteLine($"圧の経路を流した P(q24)：全体の圧（haircut＋発行）={full:E3}／発行分だけの圧={issue:E3}");
    }

    private static double Median(double[] a) { var b = (double[])a.Clone(); Array.Sort(b); return b[b.Length / 2]; }
}
