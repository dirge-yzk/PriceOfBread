using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2185) c335tf 税の時の段 1 の後半。1 人ぶんの請求（税の満額×届き・領主の取り分・十分の一税・払える率）を Fiscal.ClaimPop の 1 本にした＝徴税の環（Step）と予算表の見込み（ForecastTax）が同じ式を呼ぶ。
/// T1＝ソースの走査（SimCore で PayRate・TitheClaim を呼ぶ所は 1 か所ずつ）。T2＝同じ払い手の全ての請求が同じ払える率で縮む（保つ物の番人・期待値は試験が自分で書く）。
/// ⚠突然変異：ForecastTax に PayRate の呼びを足す→T1 赤。所得だけ別の払える率→T2 赤。
/// 支出の側（利払い・福祉・年金の請求）も同じ形：T3＝福祉と年金の費用の係数を読む所は本体・画面・Runner・App の全体で 1 か所ずつ。T4＝画面の予測の 3 行＝本体がその月に書いた請求。
/// ⚠突然変異：画面へ福祉の式を書き写す→T3 赤。画面の福祉に係数を掛け足す・画面の利払いを新しい国債の金利で組む・銀の割増を落とす・画面の年金が今の法を読む→T4 赤。</summary>
public class FiscalClaimSingleSourceTests
{
    [Fact]
    public void SimCoreでPayRateとTitheClaimを呼ぶ所は1か所ずつ()
    {
        string dir = Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        int pay = 0, tithe = 0, files = 0;
        foreach (var f in Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories))
        {
            if (f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
            files++;
            foreach (var line in File.ReadAllLines(f))
            {
                var t = line.TrimStart();
                if (t.StartsWith("//") || t.StartsWith("///")) continue;
                if (t.Contains("static double PayRate(") || t.Contains("static double TitheClaim(")) continue;
                pay += Regex.Matches(line, @"(?<![A-Za-z0-9_])PayRate\(").Count;
                tithe += Regex.Matches(line, @"(?<![A-Za-z0-9_])TitheClaim\(").Count;
            }
        }
        Assert.True(files > 100, $"前提が崩れた：走査したファイルが少ない（{files}）");
        Assert.Equal(1, pay);
        Assert.Equal(1, tithe);
    }

    private static World Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.TaxRate = new Share(0.1); w.ProgressiveTax = 0.2; w.PollTax = Government.PollTaxTop; w.LandTax = 0.2;
        w.Coef.TitheRate = new Share(0.1);
        foreach (var rg in w.Regions) { rg.Rule = [0.5, 0.3, 0.1, 0.1]; rg.AdminFill = 0.6; }
        w.SocialSecurity = 0; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw;
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0);
        int k = 0;
        foreach (var rg in w.Regions) foreach (var pp in rg.Pops)
        {
            pp.BondHoldings = new MoneyStock(0);
            pp.SetSavings(System.Math.Max(pp.Savings.Value, 0) + 1e3 * pp.Size);
            if ((k++ % 3) == 0) pp.SetSavings(1e-3 * pp.Size);   // 3 人に 1 人は貯蓄が薄い＝請求が払える額を超える
        }
        w.FiscalFundingRatio = new Share(1.0);
        return w;
    }

    [Fact]
    public void 払い切れない層の国庫と領主と土地の受けは同じ払える率で縮む()
    {
        var w = Board(); var c = w.Coef;
        Assert.True(Privileges.TitheDegree(w, c) > 0 && w.AllPops().Any(p => p.ClassId == PopClass.Clergy && p.Size > 1e-9), "前提が崩れた：十分の一税が立たない");
        var scan = Fiscal.TaxScan.Of(w, c); var pops = scan.Pops;
        double titheRate = c.TitheRate.Value * Privileges.TitheDegree(w, c);
        double expTreasury = 0, expCut = 0, expLand = 0; int drained = 0, tithed = 0, cutters = 0;
        for (int i = 0; i < pops.Count; i++)
        {
            var p = pops[i]; if (p.IsCriminal) continue;
            var a = Fiscal.AssessPop(w, c, p, scan.ScopeInc is null ? null : scan.ScopeInc[i], w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax);
            double tax = a.Total * scan.RuleMul[i], cut = 0;
            if (scan.RuleLord[i] is { } lp && !ReferenceEquals(lp, p) && a.Total * scan.RuleCut[i] > 1e-12) cut = a.Total * scan.RuleCut[i];
            double tithe = Politics.IsMassPop(p) && p.LastEarnedPerMonth.Value > 0 ? titheRate * p.LastEarnedPerMonth.Value : 0;
            double claims = tax + cut + tithe;
            if (!(claims > 0)) continue;
            double held = System.Math.Max(0, p.Savings.Value);
            double rp = held >= claims ? 1.0 : held / claims;
            if (rp < 1.0 && tax > 0 && (cut > 0 || tithe > 0)) drained++;
            if (tithe > 0) tithed++;
            if (cut > 0) cutters++;
            expTreasury += tax * rp; expCut += cut * rp; expLand += a.Land * scan.RuleMul[i] * rp;
        }
        Assert.True(drained > 0 && tithed > 0 && cutters > 0, $"前提が崩れた：払い切れない層 {drained}・十分の一税の層 {tithed}・領主の取り分の層 {cutters}");
        double t0 = w.TreasuryLedger[(int)TreasuryCat.Tax];
        Fiscal.Step(w, c);
        double gotTreasury = w.TreasuryLedger[(int)TreasuryCat.Tax] - t0;
        double Near(double e) => System.Math.Max(1e-9, 1e-9 * System.Math.Abs(e));
        Assert.InRange(gotTreasury, expTreasury - Near(expTreasury), expTreasury + Near(expTreasury));
        Assert.InRange(w.LastRuleCut, expCut - Near(expCut), expCut + Near(expCut));
        double land = w.LastTaxLandPerMonth.Value;
        Assert.InRange(land, expLand - Near(expLand), expLand + Near(expLand));
    }

    [Fact]
    public void 福祉と年金の費用の係数を読む所は本体と画面と道具の全体で1か所ずつ()
    {
        string[] names = [nameof(Coefficients.WelfareCostRatePerMonth), nameof(Coefficients.PensionCostRatePerMonth), nameof(Coefficients.WelfareRevenueShare)];
        var hits = names.ToDictionary(n => n, _ => new System.Collections.Generic.List<string>());
        int files = 0;
        foreach (var proj in new[] { "PriceOfBread.SimCore", "PriceOfBread.Display", "PriceOfBread.Runner", "PriceOfBread.App" })
            foreach (var f in Directory.EnumerateFiles(Path.Combine(GoodIdGuardTests.RepoRoot(), proj), "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
                files++;
                var text = File.ReadAllText(f);
                if (!names.Any(text.Contains)) continue;
                var lines = ValueScan.Strip(text).Split('\n');
                for (int i = 0; i < lines.Length; i++)
                    foreach (var n in names)
                        foreach (Match _ in Regex.Matches(lines[i], @"\.\s*" + n + @"\b")) hits[n].Add($"{Path.GetFileName(f)}:{i + 1}");
            }
        Assert.True(files > 150, $"前提が崩れた：走査したファイルが少ない（{files}）");
        foreach (var n in names)
            Assert.True(hits[n].Count == 1, $"{n} を読む所が {hits[n].Count} か所（{string.Join("・", hits[n])}）。請求の式は Fiscal の WelfareClaim か PensionClaim の 1 本を呼ぶ");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]   // 銀本位＝対外の分に銀の値下がりの割増が付く
    [InlineData(false, true)]   // 福祉に回せる歳入が狭く、福祉と年金の請求が上の端で止まる
    public void 今の段を渡した画面の予測は本体がその月に書いた利払いと福祉と年金の請求に等しい(bool silver, bool tight)
    {
        var w = Board(); var c = w.Coef;
        w.GovDebt = new MoneyStock(1e6); w.ForeignDebt = new MoneyStock(4e5);
        w.GovAvgCouponPerYear = new RatePerYear(0.09); c.BondRolloverFracPerMonth = new RatePerMonth(0);   // 昔の高い金利で借りた国債＝新しい国債の金利と違う（月ごとの借り換えは止める＝今月と来月の利率が同じ盤）
        w.MonetaryLaw = silver ? MonetaryStandardLaw.Silver : MonetaryStandardLaw.Gold;
        w.WorldSilverPrice = Catalog.RefPrices[Catalog.SilverId] / 2;   // 銀が参照の半値＝金建ての負担は 2 倍
        w.SocialSecurityLaw = SocialSecurityLaw.Pension; w.SocialSecurity = 1.0; w.Policy.SocialSecurityTarget = 1.0;   // 目標の段＝今の段
        if (!tight) { c.WelfareCostRatePerMonth = 1e-6; c.PensionCostRatePerMonth = 2e-6; }   // 上の端に届かない小ささ＝費用の係数が請求を決める
        w.FiscalCapacityPerMonth = new MoneyPerMonth(1e3);
        Fiscal.Step(w, c);

        double room = (c.WelfareRevenueShare * w.FiscalCapacityPerMonth).Value;
        double interest = w.LastInterestPerMonth.Value, welfare = w.LastWelfareCostPerMonth.Value, pension = w.LastPensionCostPerMonth.Value;
        Assert.True(interest > 0 && welfare > 0 && pension > 0, $"前提が崩れた：請求が 0（利払い {interest}・福祉 {welfare}・年金 {pension}）");
        Assert.True(System.Math.Abs(w.GovAvgCouponPerYear.Value / w.GovBondRatePerYear.Value - 1) > 0.05, "前提が崩れた：平均の利率と新しい国債の金利が同じ");
        Assert.True(tight ? welfare == room && pension == room : welfare < 0.9 * room && pension < 0.9 * room, $"前提が崩れた：上の端 {room}・福祉 {welfare}・年金 {pension}");
        double plain = Calendar.PerYearToPerMonth(w.GovDebt.Value * w.GovAvgCouponPerYear.Value);
        Assert.True(silver ? interest > 1.05 * plain : System.Math.Abs(interest / plain - 1) < 1e-9, $"前提が崩れた：銀の割増（利払い {interest}・割増の前 {plain}）");

        double Row(string key) => FiscalTables.Budget(w, FiscalFlows.Zero).Spend.Single(l => l.Key == key).Forecast;
        foreach (var (key, claim) in new[] { ("interest", interest), ("welfare", welfare), ("pension", pension) })
        {
            double shown = Row(key);
            Assert.True(System.Math.Abs(shown - claim) <= 1e-9 * claim, $"{key}：画面の予測 {shown}・本体の請求 {claim}");
        }

        w.Policy.SocialSecurityTarget = 1.0 / 3.0;   // 目標を労災の段へ下げる＝画面の福祉も年金も目標に従う（今の法は年金のまま）
        Assert.Equal(0.0, Row("pension"));
        if (!tight) Assert.InRange(Row("welfare") * 3.0 / welfare, 1 - 1e-9, 1 + 1e-9);
    }
}
