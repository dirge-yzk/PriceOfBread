using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1250) c127bd：金本位でない月の不履行の累計は〈開いた切り下げの余地で払えなかった分〉だけ（旗 ArrearsBeyondOpenedRoom は (1682) で焼いた）。
/// T1〜T3＝英を1四半期温め、国債（年名目GDP の1倍）を置き、借入の門を閉じ（限界0）、Fiscal.Step を同じ r の月で踏む（FiscalTests の不履行の番人と同じ作り）。
/// まだ開いていない余地（Simulation が月初に deficit−余地 として渡す）は、払えない額 D＝Ample の金の法の式 D×兌換 を手で置く。
/// W1・W2＝Simulation の月を通す配線（不換のフランス・利払いで赤字・借入を閉じる＝DevaluationCapReliefTests.RunDeficit と同じ作り）。
/// 事前登録 measurements/m1250_20261120_prereg_bd.txt §3・§4。</summary>
public class ArrearsOpenedRoomTests
{
    private const double Ample = 1e18;

    private static World Board()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.TaxRate = new Share(0); w.PollTax = 0; w.LandTax = 0; w.ProgressiveTax = 0;
        w.SocialSecurity = 0; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw;
        w.Coef.ForeignBondCapacity = new Share(0);
        w.GovDebt = new MoneyStock(Calendar.PerMonthToPerYear(1.0 * w.NominalGdpPerMonth).Value); w.ForeignDebt = new MoneyStock(0);
        Fiscal.SeedBondHoldings(w);
        w.WarmupFrozen = false;
        w.Coef.MaxInterestShareOfRevenue = new Share(0);   // 借入の門が閉じている
        w.Coef.BondRepayFracPerMonth = new RatePerMonth(0);
        w.InsolvencyMonths = 0;
        return w;
    }

    /// <summary>切り下げ前の払えない額 D＝Ample の月を r で踏む。まだ開いていない余地＝D×兌換（金の法）・切り下げの後の払えない額＝D−devalued。</summary>
    private static void Month(World w, double r, double devalued = 0)
    {
        w.FiscalFundingRatio = new Share(r);
        TaxedFiscal.Step(w, w.Coef, -(Ample - devalued), devalued, Ample * w.Convertibility);
    }

    [Fact]
    public void T1_離脱の後は余地が開く前に不履行しない()
    {
        {
            var w = Board();
            Assert.True(w.MonetaryEnabled && w.MetallicStandardLaw, "前提が崩れた：英に貨幣経済か金属の本位の法が無い");
            w.OnGoldStandard = true; w.Convertibility = 1.0;
            Month(w, 0.6);   // 月 m：金本位の月の未払い 0.4（旧と同じ）→ この月に強制離脱（r＜0.7）
            Assert.False(w.OnGoldStandard, "前提が崩れた：r＝0.6 の月に兌換を止めない");
            Assert.InRange(w.InsolvencyMonths, 0.4 - 1e-12, 0.4 + 1e-12);
            Assert.Equal(0, w.SovereignDefaultCount);
            Month(w, 0.6);   // 月 m+1：兌換はまだ 1（追従は四半期の末）＝まだ開いていない余地＝払えない額の全て
            Month(w, 0.6);   // 月 m+2
            Assert.Equal(0, w.SovereignDefaultCount);
            Assert.InRange(w.InsolvencyMonths, 0.4 - 1e-12, 0.4 + 1e-12);   // 金本位でない月は 0 を積む
        }
    }

    [Fact]
    public void T1b_金本位でない月は余地で払えなかった分だけを積む()
    {
        {
            var w = Board();
            w.OnGoldStandard = false; w.Convertibility = 0.6;
            Month(w, 0.7);   // 切り下げ 0（貯蓄の不足の型）・余地＝D×0.4
            Assert.Equal(0, w.SovereignDefaultCount);
            double want = 0.12;   // (1−r)×(余地−切り下げ)÷払えない額＝0.3×0.4
            Assert.InRange(w.InsolvencyMonths, want - 1e-12, want + 1e-12);
            var v = Board();
            v.OnGoldStandard = false; v.Convertibility = 0.6;
            Month(v, 0.7, devalued: Ample * 0.4);   // 余地を全て取った月
            double want2 = 0.0;
            Assert.InRange(v.InsolvencyMonths, want2 - 1e-12, want2 + 1e-12);
        }
    }

    [Fact]
    public void T2_金本位のままの月は1から未払いを引いて積む()
    {
        int at = 0; double after1 = 0;
        var w = Board();
        w.OnGoldStandard = true; w.Convertibility = 1.0;
        for (int m = 1; m <= 8 && w.SovereignDefaultCount == 0; m++)
        {
            Month(w, 0.75);
            Assert.True(w.OnGoldStandard || w.SovereignDefaultCount > 0, "前提が崩れた：r＝0.75 の月に兌換を止めた（群 A の型にならない）");
            if (m == 1) after1 = w.InsolvencyMonths;
            if (w.SovereignDefaultCount > 0) at = m;
        }
        Assert.InRange(after1, 0.25 - 1e-12, 0.25 + 1e-12);
        Assert.Equal(4, at);   // 0.25×4＝1.0（2 進で丁度）で 4 か月目に不履行
    }

    [Fact]
    public void T3_兌換の追従()
    {
        foreach (bool on in new[] { true, false })
        {
            var w = Board();
            w.OnGoldStandard = on; w.Convertibility = on ? 0.5 : 0.9;
            w.UpdatePriceLevel(w.Coef);
            double got = w.Convertibility;
            if (on) Assert.True(got > 0.5 && got <= 0.5 + 0.05 * 0.5 + 1e-12, $"金本位の上がる側が 0.05 の速さでない：{got}");
            else Assert.InRange(got, 0.594 - 1e-12, 0.594 + 1e-12);   // 0.9＋0.34×(0−0.9)
        }
    }

    // ---------------- Simulation の月を通す配線（不換のフランス） ----------------

    /// <summary>不換のフランスで、毎月の月初に国債の平均クーポンを利払いの請求が広義の貨幣の 0.3 倍になる高さへ置き、借入を閉じ、兌換を conv に置いて months か月進める。
    /// 返り値＝不履行の累計・不履行の回数・切り下げの累計の増分。</summary>
    private static (double arrears, int defaults, double devalued, double minFunding) RunMonths(double conv, int months)
    {
        var cfg = OpeningFixture.Named("フランス");
        cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;
        var sim = new Simulation(cfg.ToScenario(19), new NullAgent());
        var w = sim.World;
        Assert.False(w.OnGoldStandard, "前提が崩れた：不換のフランスが金本位");
        w.Coef.MaxInterestShareOfRevenue = new Share(0);   // 利払いの上限の門が閉じている＝不履行の累計が数える月
        w.WarmupFrozen = false;
        double d0 = w.CumulativeDevaluation;
        double minFunding = 1.0;
        for (int m = 0; m < months; m++)
        {
            double broad = w.BroadMoney.Value;
            w.GovAvgCouponPerYear = new RatePerYear(0.3 * 12.0 * broad / Math.Max(1.0, w.GovDebt.Value));
            w.BorrowCooldownMonths = 99;
            w.Convertibility = conv;
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            minFunding = Math.Min(minFunding, w.FiscalFundingRatio.Value);
        }
        return (w.InsolvencyMonths, w.SovereignDefaultCount, w.CumulativeDevaluation - d0, minFunding);
    }

    [Fact]
    public void W1_兌換1の不換の月はSimulationを通しても積まない()
    {
        var on = RunMonths(1.0, 3);
        Assert.True(on.minFunding < 1.0, "前提が崩れた：払えない額が出ない月＝0 を積むのが自明になる・minFunding " + on.minFunding);   // (1687) 旗 0 の行が消えた後の穴（常に未払いにする実装でも緑にならない）
        Assert.Equal(0.0, on.devalued);   // 前提：兌換 1＝余地 0＝切り下げ 0
        Assert.Equal(0, on.defaults);
        Assert.Equal(0.0, on.arrears);
    }
    // W2（兌換 0 で貯蓄の上限に当たる月は旗で変わらない）は c132kx で消した：上限に当たる盤面は旗 DevaluationCapReliefExp 0 でしか作れず（貯蓄を 0 に置く盤面は貨幣保存を壊す）、指数 1 の道では上限は余地を超える月に効かない。
}
