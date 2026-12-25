using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2185) c335tf 税の時の段 1 の後半。1 人ぶんの請求（税の満額×届き・領主の取り分・十分の一税・払える率）を Fiscal.ClaimPop の 1 本にした＝徴税の環（Step）と予算表の見込み（ForecastTax）が同じ式を呼ぶ。
/// T1＝ソースの走査（SimCore で PayRate・TitheClaim を呼ぶ所は 1 か所ずつ）。T2＝同じ払い手の全ての請求が同じ払える率で縮む（保つ物の番人・期待値は試験が自分で書く）。
/// ⚠突然変異：ForecastTax に PayRate の呼びを足す→T1 赤。所得だけ別の払える率→T2 赤。tithe に払える率を 2 度掛ける（tithe *= rp*rp）→T2 の聖職者の受けが赤（(2255) 実測）。公売の (1.0 - rp) を 1.0 にする→T2 の公売の額が赤（(2255) 実測）。
/// 支出の側（利払い・福祉・年金の請求）も同じ形：T3＝福祉と年金の費用の係数を読む所は本体・画面・Runner・App の全体で 1 か所ずつ。T4＝予算表の社会保障と年金は、今の法でなく目標の段に従う（利払いは ReportUnitsTests・物価は RealPayTests が見る）。
/// ⚠突然変異：画面へ福祉の式を書き写す→T3 赤。画面の年金が今の法を読む・画面の福祉が丸める前の目標を読む・先月の請求を今の段で割って目標の段を掛ける・本体の福祉の受け手の条件を変える→T4 赤。</summary>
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
        double expTreasury = 0, expCut = 0, expLand = 0, expTithe = 0, expSale = 0, clergyOut = 0, clergyIn = 0; int drained = 0, tithed = 0, cutters = 0;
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
            expTreasury += tax * rp; expCut += cut * rp; expTithe += tithe * rp; if (a.Land > 0) expSale += a.Land * scan.RuleMul[i] * (1.0 - rp); if (p.ClassId == PopClass.Clergy) clergyOut += (tax + cut) * rp; if (scan.RuleLord[i] is { ClassId: PopClass.Clergy }) clergyIn += cut * rp; expLand += a.Land * scan.RuleMul[i] * rp;
        }
        Assert.True(drained > 0 && tithed > 0 && cutters > 0, $"前提が崩れた：払い切れない層 {drained}・十分の一税の層 {tithed}・領主の取り分の層 {cutters}");
        Assert.True(expLand > 0 && expSale > 0 && expTithe > 0, $"前提が崩れた：地税の期待 {expLand}・公売へ回る額 {expSale}・十分の一税 {expTithe} が正でない");   // (2255) 0 の 213：定義域の前提
        w.SerfEmancipation = ReformLevel.None;   // 公売は開かない＝聖職者の受けだけを見る（公売の買い手に聖職者がいると受けの数が動く）
        var sav0 = pops.Select(p => p.Savings.Value).ToArray();
        double t0 = w.TreasuryLedger[(int)TreasuryCat.Tax];
        Fiscal.Step(w, c);
        double clergyGot = 0;
        for (int i = 0; i < pops.Count; i++) if (pops[i].ClassId == PopClass.Clergy) clergyGot += pops[i].Savings.Value - sav0[i];
        double gotTreasury = w.TreasuryLedger[(int)TreasuryCat.Tax] - t0;
        double Near(double e) => System.Math.Max(1e-9, 1e-9 * System.Math.Abs(e));
        Assert.InRange(gotTreasury, expTreasury - Near(expTreasury), expTreasury + Near(expTreasury));
        Assert.InRange(w.LastRuleCut, expCut - Near(expCut), expCut + Near(expCut));
        double land = w.LastTaxLandPerMonth.Value;
        Assert.InRange(land, expLand - Near(expLand), expLand + Near(expLand));
        // (2255) 0 の 213：聖職者の受け＝Σ 十分の一税×払える率（聖職者自身の払い＝(税＋領主の取り分)×払える率を引く。領主の受けは聖職者にない＝clergyIn 0）。設計 root1221_taxtiming.md:455
        double expClergy = expTithe - clergyOut;
        Assert.True(clergyIn == 0, "前提が崩れた：聖職者が領主の取り分を受ける盤");
        Assert.InRange(clergyGot, expClergy - Near(expClergy), expClergy + Near(expClergy));
        // 公売へ回る額＝Σ 地税×m×(1−払える率)：同じ盤を公売の開く法（SerfEmancipation≠None）で 1 か月進め、買い手が国庫へ払った額（区分 OtherIn の増え）が、買い手の財布と売る地代で縛られず、期待と合う
        var w2 = Board(); w2.SerfEmancipation = ReformLevel.Limited;
        double oi0 = w2.TreasuryLedger[(int)TreasuryCat.OtherIn];
        Fiscal.Step(w2, w2.Coef);
        double sold = w2.TreasuryLedger[(int)TreasuryCat.OtherIn] - oi0;
        Assert.InRange(sold, expSale - Near(expSale), expSale + Near(expSale));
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
                    foreach (var n in names)   // 値を入れるだけの行（後ろが代入）は数えない
                        foreach (Match _ in Regex.Matches(lines[i], @"\.\s*" + n + @"\b(?!\s*=(?!=))")) hits[n].Add($"{Path.GetFileName(f)}:{i + 1}");
            }
        Assert.True(files > 150, $"前提が崩れた：走査したファイルが少ない（{files}）");
        foreach (var n in names)
            Assert.True(hits[n].Count == 1, $"{n} を読む所が {hits[n].Count} か所（{string.Join("・", hits[n])}）。請求の式は Fiscal の WelfareClaim か PensionClaim の 1 本を呼ぶ");
    }

    /// <summary>今の法と目標が違う盤で、予算表の社会保障と年金は目標の段で決まる。期待＝手で書いた段と、係数×物価×段÷3×人数。その段が立った国で本体が書く請求とも同じ。</summary>
    [Theory]
    [InlineData(0.1, 0)]         // 段の間の目標は、本体と同じ丸めで段に落ちる
    [InlineData(1.0 / 3.0, 1)]
    [InlineData(0.48, 2)]        // 5% の刻みへ丸めてから段にする＝1 度に丸めると 1
    [InlineData(0.9, 3)]
    [InlineData(1.0, 3)]
    public void 予算表の社会保障と年金は今の法でなく目標の段に従う(double target, int stage)
    {
        const double Price = 2.0, WelfareRate = 1e-6, PensionRate = 2e-6;   // 歳入の割合の枠に届かない小ささ
        foreach (var now in new[] { SocialSecurityLaw.PoorLaw, SocialSecurityLaw.Pension })
        {
            var w = Board(); var c = w.Coef;
            c.WelfareCostRatePerMonth = WelfareRate; c.PensionCostRatePerMonth = PensionRate;
            w.CostPriceLevel = Price; w.FiscalCapacityPerMonth = new MoneyPerMonth(1e9);
            w.SocialSecurityLaw = now; w.SocialSecurity = (int)now / 3.0; w.Policy.SocialSecurityTarget = target;
            // (2284) 0 の 343 年金の受け手は手で置いた年齢の層から手の数で書く（本体と同じ AgeShare を期待に呼ばない）。11 層の割り付け：層 9＝61〜71 歳・層 10＝71 歳以上（どちらも 60 歳以上）に 1 割か 3 割、
            // 層 8＝51〜61 歳に 2 割（60 歳の線をまたぐ＝この層の 10 分の 1〔60〜61 歳の 1 年分〕だけが受け手）、残りは層 5（21〜31 歳）。受け手の割合＝s＋0.2×0.1。
            Assert.Equal(11, AgeLayout.OfLength(w.AllPops().First().Ages.Length).Bands);
            double old = 0; int k = 0;
            foreach (var p in w.AllPops())
            {
                double s = (k++ % 2) == 0 ? 0.1 : 0.3;
                p.Ages = new double[p.Ages.Length];
                p.Ages[2 * 9] = p.Ages[2 * 9 + 1] = s / 4; p.Ages[2 * 10] = p.Ages[2 * 10 + 1] = s / 4;   // 層 9・10 に半分ずつ（男女も半分ずつ）
                p.Ages[2 * 8] = p.Ages[2 * 8 + 1] = 0.1;
                p.Ages[2 * 5] = p.Ages[2 * 5 + 1] = (1 - s - 0.2) / 2;
                old += p.Size * (s + 0.2 * 0.1);
            }
            double mass = w.AllPops().Where(p => !p.Closed && !p.IsModernElite).Sum(p => p.Size);
            Assert.True(mass > 0 && old > 0, "前提が崩れた：受け手が居ない");
            var spend = FiscalTables.Budget(w, FiscalFlows.Zero).Spend;
            double Row(string key) => spend.Single(l => l.Key == key).Forecast;
            void Near(double want, double got, string what) => Assert.True(System.Math.Abs(got - want) <= 1e-9 * want, $"{what}：{got:R}（期待 {want:R}・今の法 {now}・目標 {target}）");
            Near(WelfareRate * Price * stage / 3.0 * mass, Row("welfare"), "予算表の社会保障");
            Near(stage == 3 ? PensionRate * Price * old : 0, Row("pension"), "予算表の年金");
            Assert.Equal(stage, LawCatalog.In(LawSlot.Welfare).First().Target(w));

            w.SocialSecurityLaw = (SocialSecurityLaw)stage; w.SocialSecurity = stage / 3.0;
            Fiscal.Step(w, c);
            Near(w.LastWelfareCostPerMonth.Value, Row("welfare"), "本体の社会保障の請求と予算表");
            Near(w.LastPensionCostPerMonth.Value, Row("pension"), "本体の年金の請求と予算表");
        }
    }
}
