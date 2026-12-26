using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>切り下げ（住民の貯蓄からの取り立て）で得た金で外国の持ち主へ払った利子を、不履行の累計に数える。国内の持ち主への分は数えない（金は国の中に残る）。
/// 盤面＝不換のフランス・国債の利払いの請求が毎月の月初の広義の貨幣の 0.3 倍・借入を閉じる・兌換 0（取り立ての余地が全部開く）。外国の盤は国債の全部を外国が持つ。
/// 直す前の外国の盤は、取り立てた金で〈払えた〉と数えて 6 か月で不履行 0 のまま、国の貨幣が 0.20 倍へ抜けた。</summary>
[Collection("Instruments")]
public class ForeignInterestArrearsTests
{
    private const double Ample = 1e18;

    private static World France(out Simulation sim, bool foreign)
    {
        var cfg = OpeningFixture.Named("フランス");
        cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;
        sim = new Simulation(cfg.ToScenario(19), new NullAgent());
        var w = sim.World;
        Assert.False(w.OnGoldStandard, "前提が崩れた：不換のフランスが金本位");
        Assert.True(w.GovDebt.Value > 0, "前提が崩れた：国債が無い");
        w.WarmupFrozen = false;
        if (foreign) { foreach (var (_, p) in w.AllPopsWithRegion()) p.BondHoldings = default; w.ForeignDebt = w.GovDebt; }
        else { w.ForeignDebt = default; Fiscal.SeedBondHoldings(w); }
        return w;
    }

    /// <summary>6 か月まで進める。返り値＝最初の不履行の月（無ければ 0）・その月までに一番低かった払えた率（不履行の月を含む）・累計の跡・切り下げの累計の増分・貨幣の比。</summary>
    private static (int At, double MinRate, List<double> Arrears, double Devalued, double Money) Run(bool foreign)
    {
        var w = France(out var sim, foreign);
        double d0 = w.CumulativeDevaluation, m0 = w.TotalMoney.Value, min = 1; int at = 0; var trace = new List<double>();
        for (int m = 1; m <= 6; m++)
        {
            w.GovAvgCouponPerYear = new RatePerYear(0.3 * 12.0 * w.BroadMoney.Value / Math.Max(1.0, w.GovDebt.Value));
            w.BorrowCooldownMonths = 99; w.Convertibility = 0;
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            if (at == 0) min = Math.Min(min, w.FiscalFundingRatio.Value);
            trace.Add(w.InsolvencyMonths);
            if (at == 0 && w.SovereignDefaultCount > 0) at = m;
        }
        return (at, min, trace, w.CumulativeDevaluation - d0, w.TotalMoney.Value / m0);
    }

    [Fact]
    public void 国債の全部を外国が持つ国は取り立てで払い続けず3か月目に踏み倒す()
    {
        var (at, min, arrears, devalued, money) = Run(foreign: true);
        string s = $"不履行の月 {at}・一番低い払えた率 {min:F3}・累計 {string.Join(" ", arrears.Select(a => a.ToString("F3")))}・貨幣の比 {money:F3}";
        Assert.True(devalued > 0, "前提が崩れた：取り立てが起きない " + s);
        Assert.True(at == 3, "取り立てた金で外国へ払った利子を不履行の累計に数えない：" + s);
    }

    [Fact]
    public void 国債の全部を国内が持つ国は取り立てで払い不履行しない()
    {
        var (at, _, arrears, devalued, money) = Run(foreign: false);
        string s = $"不履行の月 {at}・累計 {string.Join(" ", arrears.Select(a => a.ToString("F3")))}・貨幣の比 {money:F3}";
        Assert.True(devalued > 0, "前提が崩れた：取り立てが起きない " + s);
        Assert.True(at == 0, "国内の持ち主へ取り立てで払った利子を不履行に数えた：" + s);
        Assert.All(arrears, a => Assert.True(a < 1e-9, s));   // 払えた率の丸めの端だけ
        Assert.True(money > 0.9, "国内へ払った金が国の外へ出た：" + s);
    }

    [Fact]
    public void 取り立てで払った利子の割合は自前の金を超えた分だけ()
    {
        static double Of(double interest, double payRate, double ownMoney) => Fiscal.SqueezedInterest(new MoneyPerMonth(interest), payRate, new MoneyPerMonth(ownMoney));
        Assert.Equal(0.6, Of(interest: 100, payRate: 1.0, ownMoney: 40), 12);
        Assert.Equal(0.1, Of(100, 0.5, 40), 12);      // 払えた 50 のうち自前が 40
        Assert.Equal(0.0, Of(100, 1.0, 120));         // 利子は自前で足りる＝取り立てはほかの請求の分
        Assert.Equal(0.0, Of(100, 0.25, 40));         // 払えない分をほかの請求と同じ率で分けた月＝払った利子は自前で足りる
        Assert.Equal(0.0, Of(0, 1.0, 0));
    }

    /// <summary>決算を 1 か月ずつ踏み、本体の累計と計器 arrears_s の月の量を手の数と並べる（利払いは上限の外・取り立てで払った利子の割合 0.4・不換）。</summary>
    [Fact]
    public void 累計と計器は払えなかった割合に外国の分だけを足す()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_fia_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            foreach (var (share, rate, inLimit, want) in new[] { (0.25, 1.0, false, 0.1), (0.25, 0.9, false, 0.2), (1.0, 1.0, false, 0.4), (0.0, 1.0, false, 0.0), (1.0, 1.0, true, 0.0) })
            {
                var w = France(out _, foreign: false);
                foreach (var (_, p) in w.AllPopsWithRegion()) p.BondHoldings *= 1.0 - share;
                w.ForeignDebt = w.GovDebt * share;
                w.Coef.MaxInterestShareOfRevenue = new Share(inLimit ? 1.0 : 0.0);
                w.LastInterestPerMonth = default; w.LastRevenuePerMonth = new MoneyPerMonth(1.0);
                w.InsolvencyMonths = 0; w.FiscalFundingRatio = new Share(rate);
                int before = Instruments.ArrearsPeek(w)?.Count ?? 0;
                Fiscal.Step(w, w.Coef, rate < 1 ? -Ample : 0, 0, 0, squeezedInterest: 0.4);
                string at = $"外国の割合 {share}・払えた率 {rate}・上限の内 {inLimit}";
                Assert.True(Math.Abs(w.InsolvencyMonths - want) < 1e-12, $"{at}：累計 {w.InsolvencyMonths}・手の数 {want}");
                if (inLimit) continue;   // 計器の上限の内か外かは前の月に自分で見た利払いと歳入で決まる＝1 か月目の盤では本体と並ばない（ArrearsUnderLimitPrevMonthTests が見る）
                var rows = Instruments.ArrearsPeek(w)!;
                Assert.Equal(before + (want > 0 ? 1 : 0), rows.Count);
                if (!(want > 0)) continue;
                var h = Instruments.ArrearsHeaderText.Split('\t')[1..]; var v = rows[^1].Split('\t');
                double Col(string n) => double.Parse(v[Array.IndexOf(h, n)], System.Globalization.CultureInfo.InvariantCulture);
                Assert.Equal(1.0, Col("owes"));
                Assert.Equal(want, Col("arrNewMonth"), 12); Assert.Equal(want, Col("cumNew"), 12);
            }
        }
        finally { Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch { } }
    }
}
