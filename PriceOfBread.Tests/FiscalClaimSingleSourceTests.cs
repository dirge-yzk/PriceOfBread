using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2185) c335tf 税の時の段 1 の後半。1 人ぶんの請求（税の満額×届き・領主の取り分・十分の一税・払える率）を Fiscal.ClaimPop の 1 本にした＝徴収（Collect）と予算表の見込み（ForecastTax）が同じ請求の表（TaxBook）を読む。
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
            var a = Fiscal.AssessPop(w, c, p, p.EarnedPerMonth.Value, scan.ScopeInc is null ? null : scan.ScopeInc[i], w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax);
            double tax = a.Total * scan.RuleMul[i], cut = 0;
            if (scan.RuleLord[i] is { } lp && !ReferenceEquals(lp, p) && a.Total * scan.RuleCut[i] > 1e-12) cut = a.Total * scan.RuleCut[i];
            double tithe = Politics.IsMassPop(p) && p.EarnedPerMonth.Value > 0 ? titheRate * p.EarnedPerMonth.Value : 0;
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
        TaxedFiscal.Step(w, c);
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
        TaxedFiscal.Step(w2, w2.Coef);
        double sold = w2.TreasuryLedger[(int)TreasuryCat.OtherIn] - oi0;
        Assert.InRange(sold, expSale - Near(expSale), expSale + Near(expSale));
    }

    /// <summary>試験 12：予算表の社会保障と年金は、今の法でなく目標の段で、本体（Simulation）が書く請求と同じ Fiscal.Relief 1 本から出る（薬代の肩代わりは別に足す）。
    /// ⚠突然変異：予算表へ別の式を書く→赤。段の丸め（5% の刻み）は Government.SocialSecurityTargetLaw のまま。</summary>
    [Theory]
    [InlineData(0.1, 0)]
    [InlineData(1.0 / 3.0, 1)]
    [InlineData(0.48, 2)]
    [InlineData(1.0, 3)]
    public void 予算表の社会保障と年金は目標の段の給付の請求と同じ1本(double target, int stage)
    {
        foreach (var now in new[] { SocialSecurityLaw.PoorLaw, SocialSecurityLaw.Pension })
        {
            var w = Board(); var c = w.Coef;
            foreach (var rg in w.Regions) { rg.Rule = [1.0, 0.0, 0.0, 0.0]; rg.AdminFill = 1.0; rg.Markets[Catalog.MedicineId].PopBought = null; }
            foreach (var p in w.AllPops()) p.SetSavings(0);   // 手持ちが無い＝請求が立つ
            w.SocialSecurityLaw = now; w.SocialSecurity = (int)now / 3.0; w.Policy.SocialSecurityTarget = target;
            Assert.Equal(stage, LawCatalog.In(LawSlot.Welfare).First().Target(w));
            var plan = Fiscal.Relief(w, c, (SocialSecurityLaw)stage);
            Assert.True(plan.WelfareClaim > 0, "前提が崩れた：請求が立たない盤");
            var spend = FiscalTables.Budget(w, FiscalFlows.Zero).Spend;
            double Row(string key) => spend.Single(l => l.Key == key).Forecast;
            Assert.Equal(plan.WelfareClaim, Row("welfare"), 6);
            Assert.Equal(plan.PensionClaim, Row("pension"), 6);
            // 薬代の肩代わりが予測に入る（実績の区分に入っているのに旧の予測には無かった）。額＝買った量×値段×(1＋専売＋流通)×最大の割合×段÷3（州ごとに違う量と値段と上乗せ）
            double hand = 0; int j = 0;
            foreach (var rg in w.Regions)
            {
                var mk = rg.Markets[Catalog.MedicineId]; j++;
                mk.PopBought = new double[8]; mk.PopBought[0] = 1000 * j; mk.PopBought[3] = 50; mk.Price = 1.0 + 0.25 * j;
                var (mono, dist, _, _) = EconomyStep.BuyerWedge(rg, c, Catalog.MedicineId, false);
                hand += (1000 * j + 50) * (1.0 + 0.25 * j) * (1 + mono + dist) * c.InsuranceCoverageMax.Value * stage / 3.0;
            }
            double med = FiscalTables.Budget(w, FiscalFlows.Zero).Spend.Single(l => l.Key == "welfare").Forecast - Fiscal.Relief(w, c, (SocialSecurityLaw)stage).WelfareClaim;
            Assert.True(stage == 0 ? med == 0 : hand > 0 && System.Math.Abs(med - hand) <= 1e-9 * hand, $"薬代の肩代わり {med}・手の計算 {hand}");
        }
    }

    /// <summary>予算表の薬代の式は、本体が国庫から払う額と同じ：州の計算を 1 回回し、国庫の社会保障の台帳（給付はこの関数の外＝入らない）と、買った量から予算表が出す額を比べる。支払い率は 1 と置く。
    /// ⚠突然変異：FiscalTables の薬代から専売と流通の上乗せを外す→赤（専売の対象に置く＝上乗せが 0 でない盤）。</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void 予算表の薬代は本体が国庫から払う額と同じ(int stage)
    {
        var w = Board(); var c = w.Coef;
        foreach (var rg in w.Regions) { rg.Rule = [1.0, 0.0, 0.0, 0.0]; rg.AdminFill = 1.0; rg.InsuranceCoverage = c.InsuranceCoverageMax.Value * stage / 3.0; rg.Markets[Catalog.MedicineId].Stock += 1e6; }
        foreach (var p in w.AllPops()) p.SetSavings(1e6 * p.Size);   // 薬を買える手持ち・給付は 0 円
        w.SocialSecurityLaw = (SocialSecurityLaw)stage; w.SocialSecurity = stage / 3.0; w.Policy.SocialSecurityTarget = stage / 3.0;
        var price = w.Regions.Select(r => r.Markets[Catalog.MedicineId].Price).ToArray();
        double before = w.TreasuryLedger[(int)TreasuryCat.Welfare];
        double spent0 = w.Regions.Sum(r => r.StateSpent[(int)TreasuryCat.Welfare]);
        foreach (var rg in w.Regions) EconomyStep.Run(rg, c, world: w);
        double paid = w.Regions.Sum(r => r.StateSpent[(int)TreasuryCat.Welfare]) - spent0;
        for (int i = 0; i < price.Length; i++) w.Regions[i].Markets[Catalog.MedicineId].Price = price[i];   // 清算の値段で比べる
        double forecast = FiscalTables.Budget(w, FiscalFlows.Zero).Spend.Single(l => l.Key == "welfare").Forecast - Fiscal.Relief(w, c, (SocialSecurityLaw)stage).WelfareClaim;
        Assert.True(paid > 0, "前提が崩れた：薬が売れない・肩代わりが立たない盤");
        Assert.True(w.Regions.Any(r => { var (m, d, _, _) = EconomyStep.BuyerWedge(r, c, Catalog.MedicineId, false); return m + d > 1e-6; }), "前提が崩れた：上乗せが 0 の盤");
        Assert.True(System.Math.Abs(forecast - paid) <= 1e-9 * paid, $"予算表の薬代 {forecast}・本体の払い {paid}");
    }
}
