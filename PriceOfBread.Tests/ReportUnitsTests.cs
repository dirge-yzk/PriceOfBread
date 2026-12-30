using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>予算表・成績表・記録の文・計器・道具の数の単位の番人（通貨・人の数・年の札・基数）。世界の結果には触れない数だけを見る。
/// 盤は為替 1 では差が見えない＝必ず為替を 1 から外して置く。期待は本体が実際に動かした額か、手の算術から作る。</summary>
[Collection("Instruments")]
public class ReportUnitsTests
{
    private static void Near(double want, double got, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * Math.Max(1.0, Math.Abs(want)), $"期待 {want:G17}・実 {got:G17}");

    private static BudgetLine Row(IReadOnlyList<BudgetLine> ls, string key) => ls.First(l => l.Key == key);

    private static World Alone(NationConfig cfg)
    {
        var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
        sim.Run(2);
        return sim.World;
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.6)]
    public void 関税の予測は自国の通貨で_清算が国庫へ入れた額と一致する(double fx)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], seed: 1789) { DiplomacyFrozen = true };
        for (int q = 0; q < 2; q++) sim.StepQuarter();
        sim.Coef.FreightRatePer10Mm = 0;   // 運賃 0＝輸入額（運賃込み）が関税の掛かる積出し価格と同じになる
        foreach (var n in sim.Nations) { n.World.Tariff = 0.2; n.World.Policy.TariffTarget = 0.2; n.World.CornLaws = ReformLevel.None; n.World.ExchangeRate = fx; }
        sim.Nations[0].World.ExchangeRate = 1.0;
        sim.Market.Step(sim.Nations, sim.Coef);
        int seen = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!(w.LastTariffRevenuePerClearing > 1e-6)) continue;
            Near(w.LastTariffRevenuePerClearing, Row(FiscalTables.Budget(w, FiscalFlows.Zero).Income, "tariff").Forecast, 1e-6);
            if (w.FxRate != 1.0) seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：為替が 1 でない国に関税の実収が無い");
        // 負の関税（輸出の補助）も同じ通貨：本体の払い＝輸出額÷為替×率（支払い率 1）
        var fr = sim.Nations[1].World; fr.LastExportValue = 1000; fr.Policy.TariffTarget = -0.1;
        Near(-0.1 * 1000 / fx, Row(FiscalTables.Budget(fr, FiscalFlows.Zero).Income, "tariff").Forecast);
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(-0.1)]   // 負の関税は基数を減らさない
    public void 行政費の予測の基数は本体と同じ税と関税と専売(double tariff)
    {
        var w = Alone(NationConfig.Britain());
        w.ExchangeRate = 0.8;
        w.TaxRate = new Share(0.1); w.Policy.IncomeTaxTarget = 0.1;
        w.ProgressiveTax = w.Policy.ProgressiveTaxTarget = 0; w.PollTax = w.Policy.PollTaxTarget = 0; w.LandTax = w.Policy.LandTaxTarget = 0;
        w.AdminSpending = w.Policy.AdminSpendingTarget = 0.5;
        double gdp = w.NominalGdpPerMonth.Value, mono = 0.03 * gdp;
        w.LastImportValue = w.LastExportValue = 0.5 * gdp * 0.8;   // 金建て。為替 0.8 で割ると 0.5×GDP
        w.Tariff = w.Policy.TariffTarget = tariff;
        w.LastTariffRevenuePerClearing = 0.5 * gdp * tariff;
        foreach (var r in w.Regions) r.StateSpent[(int)TreasuryCat.StateMonopoly] = 0;
        w.Region.StateSpent[(int)TreasuryCat.StateMonopoly] = -mono;   // 専売の益（州の台帳は支出の側が正）
        w.FiscalFundingRatio = new Share(1.0);
        WaterBoard.Stop(w);   // 行政費の見込みには上下水道も入る（下の試験）＝ここは行政だけの基数を見る
        double forecast = Row(FiscalTables.Budget(w, FiscalFlows.Zero with { StateMonopolyMonthly = mono }).Spend, "admin").Forecast;
        TaxedFiscal.Step(w, w.Coef);
        Assert.True(w.LastAdminClaimPerMonth.Value > 0 && w.LastRevenuePerMonth.Value > mono, "前提が崩れた：行政費の請求か税の歳入が立っていない");
        Near(w.LastAdminClaimPerMonth.Value, forecast, 1e-6);
    }

    /// <summary>行政費の見込みは行政費の段の目標を読み、今の段を読まない（本体の決算は今の段）。盤面＝今の段 0.2・目標 0.8 の盤と、今の段も目標も 0.8 の盤で見込みが同じ・今の段も目標も 0.2 の盤とは違う（行政の分だけを見るため上下水道は止める）。
    /// ⚠突然変異「画面に今の段を渡す」で赤。</summary>
    [Fact]
    public void 行政費の見込みは段の目標を読み今の段を読まない()
    {
        double Forecast(double now, double target)
        {
            var w = Alone(NationConfig.Britain());
            w.TaxRate = new Share(0.1); w.Policy.IncomeTaxTarget = 0.1;
            w.Policy.TariffTarget = 0;
            w.AdminSpending = now; w.Policy.AdminSpendingTarget = target;
            WaterBoard.Stop(w);
            return Row(FiscalTables.Budget(w, FiscalFlows.Zero).Spend, "admin").Forecast;
        }
        double mixed = Forecast(0.2, 0.8), both = Forecast(0.8, 0.8), low = Forecast(0.2, 0.2);
        Assert.True(both > 0 && low > 0, "前提が崩れた：行政費の見込みが立っていない");
        Near(both, mixed, 1e-9);
        Assert.True(mixed > 2.0 * low, $"目標 0.8 の見込み {mixed} が目標 0.2 の見込み {low} の 2 倍に届かない（今の段を読んでいる）");
    }

    /// <summary>行政費の請求の式は Fiscal.AdminClaim の 1 本だけ＝Display に割合の係数 AdminBudgetFrac の字が残らない（式の写しを戻すと赤）。
    /// ⚠突然変異「画面に式の写しを戻す」で赤。</summary>
    [Fact]
    public void 行政費の式の写しが画面に無い()
    {
        var root = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Display");
        var hits = System.IO.Directory.EnumerateFiles(root, "*.cs", System.IO.SearchOption.AllDirectories)
            .Where(f => System.IO.File.ReadAllText(f).Contains("AdminBudgetFrac")).ToList();
        Assert.True(hits.Count == 0, "Display に AdminBudgetFrac の字が残っている：" + string.Join(", ", hits));
    }

    /// <summary>行政費の見込みは、上下水道の予算の分だけ、水道局の無い盤より大きい（実績の行政費には水の払いが入っている）。段は目標を読み、使えるお金は見込みの歳入＋国庫の溜まりの分。
    /// ⚠突然変異「画面に水を足さない」「段の目標でなく今の段を読む」「国庫の溜まりの分を落とす」で赤。</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(0.01)]   // 財布が縛る
    public void 行政費の見込みに上下水道の予算が入る(double frac)
    {
        var w = Alone(NationConfig.Britain());
        w.Coef.AdminBudgetFrac = new Share(frac);
        w.AdminSpending = 0.1; w.Policy.AdminSpendingTarget = 0.5; w.Policy.TariffTarget = 0;
        double line = UtilityAgent.OpulenceLineOf(w);
        w.SetTreasuryRaw(2 * line + 40 * w.LastRevenuePerMonth.Value);   // 国庫は溜まりの線の 2 倍以上
        double extra = Calendar.PerYearToPerMonth(w.Coef.OpulenceSpendRatePerYear.Value * (w.Treasury.Value - line));   // 溜まりの線を超えた国庫の月の分
        Assert.True(extra > w.LastRevenuePerMonth.Value && w.LastRevenuePerMonth.Value > 0, $"前提が崩れた：国庫の溜まりの分 {extra}・先月の歳入 {w.LastRevenuePerMonth.Value}");
        var budget = FiscalTables.Budget(w, FiscalFlows.Zero);
        double spendable = new[] { "incomeTax", "progressiveTax", "pollTax", "landTax" }.Sum(k => Row(budget.Income, k).Forecast) + extra;
        double people = w.Regions.Sum(r => r.Pops.Sum(p => p.Size)), water = 0; int bound = 0;
        var served = w.Regions.Where(r => r.Producers.Any(p => p.GoodId == Catalog.InfrastructureId)).ToList();
        foreach (var r in served)
        {
            double need = w.Coef.InfraNeedPerUrban * r.Pops.Where(p => p.IsUrban).Sum(p => p.Size);
            double whole = need * r.Markets[Catalog.InfrastructureId].Price, purse = 0.5 * frac * spendable * need / (w.Coef.AdminNeedPerPop * people);
            water += Math.Min(whole, purse); if (purse < whole) bound++;
        }
        Assert.True(water > 0 && (frac > 0.1 || bound == served.Count), $"前提が崩れた：水の予算 {water}・財布が縛る州 {bound}");
        double with = Row(budget.Spend, "admin").Forecast;
        WaterBoard.Stop(w);
        Near(water, with - Row(FiscalTables.Budget(w, FiscalFlows.Zero).Spend, "admin").Forecast, 1e-9);
    }

    [Fact]
    public void 国債の利払いの予測は翌月に本体が請求する額と一致する()
    {
        var w = Alone(NationConfig.Britain());
        w.GovDebt = new MoneyStock(12.0 * w.NominalGdpPerMonth.Value); w.ForeignDebt = new MoneyStock(0);
        w.GovAvgCouponPerYear = new RatePerYear(0.03); w.GovBondRatePerYear = new RatePerYear(0.06);
        double roll = w.Coef.BondRolloverFracPerMonth.Value;
        Assert.True(roll > 0 && roll < 0.5, "前提が崩れた：借り換えの割合が半分以上か 0");
        double want = w.GovDebt.Value * ((1 - roll) * 0.03 + roll * 0.06) / 12.0;
        double forecast = Row(FiscalTables.Budget(w, FiscalFlows.Zero).Spend, "interest").Forecast;
        Near(want, forecast, 1e-12);
        w.FiscalFundingRatio = new Share(1.0);
        TaxedFiscal.Step(w, w.Coef);
        Near(w.LastInterestPerMonth.Value, forecast, 1e-12);
    }

    /// <summary>(2379) 予算の画面の国債の表：債券価格の行は国債の残高が正の国にだけ在り、残高 0 の国には無い（金利の行はどちらにも在る）。画面は未確認（表の行だけを見る）。</summary>
    [Fact]
    public void 国債の表の債券価格の行は残高が正の国にだけ在る()
    {
        var w = Alone(NationConfig.Britain());
        w.GovAvgCouponPerYear = new RatePerYear(0.03); w.GovBondRatePerYear = new RatePerYear(0.06);
        IReadOnlyList<string> Keys() => FiscalTables.DebtOf(FiscalFlows.Zero).Rows(null!, w).Select(l => l.Key).ToList();
        w.GovDebt = new MoneyStock(0);
        Assert.DoesNotContain("bondPrice", Keys());
        Assert.Contains("bondRate", Keys());
        w.GovDebt = new MoneyStock(5.0 * w.NominalGdpPerMonth.Value);
        Assert.Contains("bondPrice", Keys());
        Assert.Contains("bondRate", Keys());
        var price = FiscalTables.DebtOf(FiscalFlows.Zero).Rows(null!, w).Single(l => l.Key == "bondPrice");
        Assert.Equal(DisplayFormat.Share(0.5), price.Value);   // 手の数：利率 3%÷市場 6%＝0.5
    }

    [Fact]
    public void 国債の利払いの予測は銀本位の国の外債の上乗せを含む()
    {
        var w = Alone(NationConfig.Britain());
        w.GovDebt = new MoneyStock(12.0 * w.NominalGdpPerMonth.Value); w.ForeignDebt = new MoneyStock(0.4 * w.GovDebt.Value);
        w.GovAvgCouponPerYear = w.GovBondRatePerYear = new RatePerYear(0.05);
        w.MonetaryLaw = MonetaryStandardLaw.Silver; w.WorldSilverPrice = Catalog.RefPrices[Catalog.SilverId] / 2.0;   // 銀が半値＝金建ての外債の実質の負担は 2 倍
        double forecast = Row(FiscalTables.Budget(w, FiscalFlows.Zero).Spend, "interest").Forecast;
        Near(w.GovDebt.Value * 0.05 / 12.0 * (1.0 + 0.4), forecast, 1e-9);
        w.FiscalFundingRatio = new Share(1.0);
        TaxedFiscal.Step(w, w.Coef);
        Near(w.LastInterestPerMonth.Value, forecast, 1e-12);
    }

    [Fact]
    public void 名目GDPの世界順位は為替を掛けてそろえて比べる()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        var (big, small) = a.NominalGdpPerMonth.Value > b.NominalGdpPerMonth.Value ? (a, b) : (b, a);
        double ratio = big.NominalGdpPerMonth.Value / small.NominalGdpPerMonth.Value;
        big.ExchangeRate = small.ExchangeRate = 1.0;
        Assert.Equal(1, FiscalTables.GdpRank(sim, big)); Assert.Equal(2, FiscalTables.GdpRank(sim, small));
        small.ExchangeRate = 2.0 * ratio;   // 小さい国の通貨が 2×比 だけ高い＝そろえると 2 倍の大きさ
        Assert.Equal(2, FiscalTables.GdpRank(sim, big)); Assert.Equal(1, FiscalTables.GdpRank(sim, small));
    }

    [Fact]
    public void 成績表の貿易の比は為替で割って自国の通貨のGDPと比べる()
    {
        var w = Alone(NationConfig.Britain());
        double gdp = w.NominalGdpPerMonth.Value;
        Assert.True(gdp > 1.0, "前提が崩れた：名目 GDP が 1 以下");
        w.ExportsByGood = new double[Catalog.Goods.Length]; w.ImportsByGood = new double[Catalog.Goods.Length];
        w.ExportsByGood[0] = 0.03 * gdp; w.ImportsByGood[1] = 0.05 * gdp;   // 金建てで 0.08×GDP
        w.ExchangeRate = 1.0; Near(0.08, Instruments.TradeToGdp(w));
        w.ExchangeRate = 0.8; Near(0.10, Instruments.TradeToGdp(w));
    }

    [Fact]
    public void 国の法と率の表の貿易の比も為替で割って自国の通貨のGDPと比べる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_scatrade_" + Guid.NewGuid().ToString("N")); const ulong Seed = 1789UL;
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("scalars_s");
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], Seed, _ => new UtilityAgent(), null) { DiplomacyFrozen = true };
            Instruments.Phase(sim, Seed, "open"); sim.StartWarmup(); Instruments.Phase(sim, Seed, "warm");
            for (int q = 0; q < 4; q++) sim.StepQuarter();
            var w = sim.Nations[0].World; w.ExchangeRate = 0.8;
            Instruments.Quarter(sim, Seed, 3);
            double want = (w.ExportsByGood!.Sum() + w.ImportsByGood!.Sum()) / 0.8 / w.NominalGdpPerMonth.Value;
            Instruments.Close(sim);
            var ls = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"scalars_s{Seed}.tsv")).Select(l => l.Split('\t')).ToArray();
            int ic = Array.IndexOf(ls[0], "tradeToGdpRatio"), iN = Array.IndexOf(ls[0], "nation");
            double got = double.Parse(ls.Skip(1).Single(r => r[iN] == w.SelfPower!.Name)[ic], System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(want > 1e-6, "前提が崩れた：貿易が無い");
            Near(want, got, 1e-4 * want);   // 表の桁の丸めの分だけ緩める
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }

    [Fact]
    public void 勝利の文の賠償は現金と国債の和で勝者の通貨の額()
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var c = sim.Coef;
        c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0; c.ConcertReparationRestraint = 0; c.ColonyCaptureBudget = 0; c.TerritoryCessionScore = 1e9;
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!;
        fr.WarExhaustion = 0; uk.WarExhaustion = 1.0;   // 英が崩壊＝仏の勝ち
        uk.Nation!.SetTreasuryRaw(1000);   // 国庫は賠償より小さい＝残りは国債
        double debt0 = uk.Nation.ForeignDebt.Value;
        fr.Nation!.ExchangeRate = 0.5; uk.Nation.ExchangeRate = 1.0;   // 英の 1＝仏の 2
        sim.Diplomacy.Wars.Add(new War { A = fr, B = uk, PushA = 3e12, PushB = 1 });
        double f0 = fr.Nation.TreasuryLedger[(int)TreasuryCat.WarCost], u0 = uk.Nation.TreasuryLedger[(int)TreasuryCat.WarCost];
        double res0 = sim.Diplomacy.CumulativeFxResidual;
        sim.Diplomacy.Step(sim.Coef, month: 61);
        Assert.Empty(sim.Diplomacy.Wars);
        double got = fr.Nation.TreasuryLedger[(int)TreasuryCat.WarCost] - f0, paid = u0 - uk.Nation.TreasuryLedger[(int)TreasuryCat.WarCost];
        Assert.True(paid > 10.0, "前提が崩れた：賠償が小さすぎて文の丸めと見分けられない");
        Near(2.0 * paid, got, 1e-9);
        var said = sim.Diplomacy.Log.Select(l => Regex.Match(l, "に勝利し、.*賠償([0-9]+)（現金と国債）を得た")).Single(m => m.Success);
        double bond = uk.Nation.ForeignDebt.Value - debt0;   // 英の通貨
        Assert.True(bond > 100, "前提が崩れた：国債に回った分が無い");
        double all = got + 2.0 * bond;
        Assert.InRange(double.Parse(said.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), all - 0.51, all + 0.51);
        Near(got - paid, sim.Diplomacy.CumulativeFxResidual - res0, 1e-6);   // 為替の台帳に載るのは移した 1 回だけ（文の換算は載せない）
    }

    [Fact]
    public void 工場の比べの表の年は製法の能力の表の年と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_slotyear_" + Guid.NewGuid().ToString("N"));
        int every0 = Instruments.NgEveryYears; const ulong Seed = 1789UL;
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("slotcmp_s,prodcap_s");
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], Seed, _ => new UtilityAgent(), null) { DiplomacyFrozen = true };
            Instruments.Phase(sim, Seed, "open"); sim.StartWarmup(); Instruments.Phase(sim, Seed, "warm");
            Instruments.NgEveryYears = 3;   // 3 の倍数の年だけ＝1 年ずれると合わない
            var clear = typeof(Instruments).GetMethod("SlotcmpClear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            for (int q = 0; q < 24; q++)
            {
                if (q == 12) clear.Invoke(null, [sim.Nations[1].World]);   // 積算の無い国＝途中で生まれた国と同じ（札が 3 の倍数でない年の頭）
                sim.StepQuarter(); Instruments.Quarter(sim, Seed, q);
            }
            Instruments.Close(sim);
            string[] Years(string t)
            {
                var ls = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{t}_s{Seed}.tsv"));
                int iy = Array.IndexOf(ls[0].Split('\t'), "year");
                return ls.Skip(1).Select(l => l.Split('\t')[iy]).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            }
            var want = Years("prodcap");
            Assert.True(want.Length >= 3, "前提が崩れた：製法の能力の表に年が 3 つ無い " + string.Join("・", want));
            Assert.Equal(want, Years("slotcmp"));
        }
        finally { Instruments.NgEveryYears = every0; Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }

    [Fact]
    public void 整数と真偽の係数も数から作れる_道具の0の口で落ちない()
    {
        var fs = typeof(Coefficients).GetFields().Where(f => !f.IsStatic && !f.IsInitOnly && (f.FieldType == typeof(int) || f.FieldType == typeof(bool))).ToArray();
        Assert.True(fs.Count(f => f.FieldType == typeof(int)) > 10, "前提が崩れた：整数の係数が少ない");
        var c = new Coefficients();
        foreach (var f in fs)
        {
            f.SetValue(c, UnitValues.FromDouble(f.FieldType, 0.0));
            Assert.Equal(f.FieldType == typeof(int) ? 0 : (object)false, f.GetValue(c));
        }
        Assert.Equal(7, UnitValues.FromDouble(typeof(int), 7.9));      // POB_COEF と同じ切り捨て
        Assert.Equal(true, UnitValues.FromDouble(typeof(bool), 1.0)); Assert.Equal(false, UnitValues.FromDouble(typeof(bool), 0.5));
        Assert.Throws<ArgumentException>(() => UnitValues.FromDouble(typeof(string), 0.0));
    }
}
