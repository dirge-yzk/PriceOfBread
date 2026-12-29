using System;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2401) 税の時の段 2：請求の表は月に 1 回・徴収は支払い率の後で給付と州の月の前・給付と贅沢の割り当てが同じ表を読む。
/// 盤＝フランス 1 国の月の締めをそのまま 1 か月（本体の順）。受け手の職人の層 1 つだけに稼ぎを置き、税は所得税 10% だけ。州の月の頭の手持ち・稼ぎ・税は計器の積算（lux_s）、給付の中身は relief_s の積算で読む。額の単位 u は盤ごとの手の数。
/// ここの試験は、本体の新しい口を呼ばない（着手前の木でもそのまま組める＝何もしない実装で赤になる事を確かめる）。</summary>
[Collection("Instruments")]
public class TaxMonthTests
{
    private const double Near = 1e-6;
    private const int LuxEarned = 1, LuxTax = 2, LuxSavings = 19, RfBill = 1, RfHeld = 2, RfShort = 3, RfPoor = 4, RfUnemp = 5;

    private static void Is(double want, double got, string what, double tol = Near) => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want}・実際 {got}");

    private sealed class Board : IDisposable
    {
        public readonly Simulation Sim; public readonly World W; public readonly Region R; public readonly Pop P;
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "pob_taxmonth_" + Guid.NewGuid().ToString("N"));

        public Board(SocialSecurityLaw law = SocialSecurityLaw.PoorLaw, double discount = 0)
        {
            Sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); Sim.Run(1); Month();   // 四半期の 1 か月目まで進める＝この後の 2 か月は四半期の頭（議会と政府が税の率を動かす所）を挟まない
            Instruments.Configure(_dir, "*"); Instruments.SelectTables("lux_s,relief_s");   // 計器の積算はここから
            W = Sim.World; var c = W.Coef;
            W.TaxRate = new Share(0.1); W.ProgressiveTax = 0; W.PollTax = 0; W.LandTax = 0; c.TitheRate = default; c.TaxConsentWeight = 0;
            c.PrivilegeTaxDiscount = new Share(discount);   // 0＝国庫への届きが行政の充足に依らない（充足は州の月が書き直す）・領主の取り分も 0
            W.Policy.IncomeTaxTarget = 0.1; W.Policy.ProgressiveTaxTarget = 0; W.Policy.PollTaxTarget = 0; W.Policy.LandTaxTarget = 0;
            W.SocialSecurityLaw = law; W.SocialSecurity = (int)law / 3.0; W.Policy.SocialSecurityTarget = (int)law / 3.0;
            foreach (var r in W.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }
            foreach (var p in W.AllPops()) { p.EarnedPerMonth = default; p.LastEarnedPerMonth = default; p.LandRentPerMonth = default; p.LandTaxBasisAdjPerMonth = default; }
            // 手持ちを国庫へ集め、1 人 1000 を配り直す（お金の保存の検査を通る置き方）＝給付が立つのは、試験が手持ちを薄くした層だけ
            var pops = W.AllPops().ToList(); double held = pops.Sum(p => Math.Max(0, p.Savings.Value));
            World.Transfer((W, pops), (W, null, null), held, TreasuryCat.OtherOut, fromHeld: held);
            World.Transfer((null, null), (W, pops, pops.Select(p => p.Size).ToList()), 1000 * pops.Sum(p => p.Size), TreasuryCat.Devalue, outside: World.Outside.Fiat);
            R = W.Regions.First(r => r.Pops.Count(p => p.ClassId == PopClass.Artisan) == 1 && r.Pops.Count(p => p.ClassId == PopClass.Noble && p.Size > 1e-6) == 1 && r.Pops.First(p => p.ClassId == PopClass.Artisan).Size > 1);
            P = R.Pops.First(p => p.ClassId == PopClass.Artisan); P.UnemploymentRate = default; P.Debt = default;
            // 食の値段は 1 つだけ＝代金は手持ちの並びに依らない
            foreach (var r in W.Regions)
            {
                foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Stock = 0; r.Markets[g.Id].LastProduced = 0; }
                r.Markets[r.Goods.First(g => g.Tier == GoodTier.Staple && g.BaseNeed > 0).Id].LastProduced = 1e12;
            }
        }

        /// <summary>層の手持ちを <paramref name="sav"/> にする（差は国庫と動かす）。</summary>
        public void Hold(Pop p, double sav)
        {
            double had = p.Savings.Value;
            if (sav < had) World.Transfer((W, [p]), (W, null, null), had - sav, TreasuryCat.OtherIn); else if (sav > had) World.Transfer((W, null), (W, [p], [1.0]), sav - had, TreasuryCat.OtherOut);
        }
        public void Earn(Pop p, double now, double last) { p.EarnedPerMonth = new MoneyPerMonth(now); p.LastEarnedPerMonth = new MoneyPerMonth(last); }
        public void Month() { for (int d = 0; d < Calendar.DaysPerMonth; d++) Sim.StepDay(); }
        public double Lux(Pop p, int col) => Instruments.LuxRaw(R)![p.ClassId, col];
        public double Relief(int col) => Instruments.ReliefRaw(R)!.Value.V[P.ClassId, col];
        public void Dispose() { Instruments.SelectTables(null); Instruments.Configure(null, null); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    }

    /// <summary>食の代金の 95 分の 1 を u とする：同じ種の盤で 1 か月回して、月の頭の代金を読む。</summary>
    private static double FoodUnit(SocialSecurityLaw law) { using var b = new Board(law); b.Hold(b.P, 0); b.Month(); double bill = b.Relief(RfBill); Assert.True(bill > 1e-3, "前提が崩れた：食の代金が立たない"); return bill / 95; }

    /// <summary>T1：貯蓄 100・先月の稼ぎ 100・税 10・食 95・救貧法 → 給付 5・州の月の頭の手持ち 95（＝食の代金ちょうど）。
    /// ⚠突然変異：給付の計画が貯蓄をそのまま読む→給付 0・手持ち 90／徴収を計画の前へ動かす（計画の式はそのまま）→税を 2 度引いて給付 15。</summary>
    [Fact]
    public void T1_給付はこれから取る税を引いた手持ちで決まり税の後に食の代金ちょうどが残る()
    {
        double u = FoodUnit(SocialSecurityLaw.PoorLaw);
        using var b = new Board(); b.Hold(b.P, 100 * u); b.Earn(b.P, 100 * u, 100 * u);
        b.Month();
        Is(1, b.W.FiscalFundingRatio.Value, "前提：支払い率"); Is(95, b.Relief(RfBill) / u, "前提：食の代金");
        Is(5, b.Relief(RfPoor) / u, "給付の請求"); Is(95, b.Lux(b.P, LuxSavings) / u, "州の月の頭の手持ち");
        Is(5 * u, b.W.LastWelfareCostPerMonth.Value, "国の給付の請求", 1e-6);
    }

    /// <summary>T11：同じ盤を失業保険の段で（1 人ずつ数える人 0）。計器 relief_s は計画と同じ、税を引いた後の手持ちを読む＝手持ち 90・足りない分 5・救貧法の列 5・失業保険の列 0。
    /// ⚠突然変異：計器が貯蓄をそのまま読む→足りない分 0・救貧法 0・失業保険 5。</summary>
    [Fact]
    public void T11_給付の表の内訳は税を引いた後の手持ちで組む()
    {
        double u = FoodUnit(SocialSecurityLaw.Unemployment);
        using var b = new Board(SocialSecurityLaw.Unemployment); b.Hold(b.P, 100 * u); b.Earn(b.P, 100 * u, 100 * u); b.P.UnemploymentRate = default;
        b.Month();
        Is(95, b.Relief(RfBill) / u, "前提：食の代金"); Is(90, b.Relief(RfHeld) / u, "手持ち"); Is(5, b.Relief(RfShort) / u, "足りない分");
        Is(5, b.Relief(RfPoor) / u, "救貧法の列"); Is(0, b.Relief(RfUnemp) / u, "失業保険の列");
    }

    /// <summary>T2（番人）：払える額＝国庫 20＋歳入の見込み 100 だけ。見込みは先月の直接税 31 を含むので、今月の直接税 31 を国庫の側でもう 1 度数えない → 請求 140 の支払い率 120÷140。
    /// 利払いの請求 X を 2 通りに置いて、支払い率 r＝払える額÷(ほかの請求＋X) から払える額とほかの請求を戻す。⚠突然変異：徴収を請求の前へ→払える額 151・支払い率 1。</summary>
    [Fact]
    public void T2_払える額に今月の直接税は入らない()
    {
        const double v = 100;
        double Rate(double x)
        {
            using var b = new Board(); var w = b.W;
            b.Earn(b.P, 310 * v, 310 * v);   // 所得税 31v（層の手持ちは厚い）
            Assert.True(b.P.Savings.Value > 31 * v, "前提：税が払える");
            w.MonetaryLaw = MonetaryStandardLaw.Gold; w.Policy.MonetaryTarget = (int)MonetaryStandardLaw.Gold; w.OnGoldStandard = true; w.Convertibility = 1.0; w.Coef.ConvertibilityDropSpeed = new FractionPerQuarter(0);   // 切り下げの口を閉じる
            w.BorrowCooldownMonths = 99;   // 借入の口を閉じる
            World.Transfer((w, null), (null, null, null), w.Treasury.Value - 20 * v); w.LastRevenuePerMonth = new MoneyPerMonth(100 * v); w.LastInterestPerMonth = new MoneyPerMonth(x);
            double dev = w.CumulativeDevaluation, debt = w.GovDebt.Value;
            b.Month();
            Is(31 * v, w.LastTaxIncomePerMonth.Value, "前提：今月の直接税"); Assert.Equal(dev, w.CumulativeDevaluation); Assert.True(w.GovDebt.Value >= debt, "前提：借入も返済も無い月");
            return w.FiscalFundingRatio.Value;
        }
        double r1 = Rate(1000 * v), r2 = Rate(3000 * v), payable = 2000 * v / (1 / r2 - 1 / r1), other = payable / r1 - 1000 * v;
        Is(120, payable / v, "払える額", 1e-6); Assert.True(other >= 0 && other < 139 * v, $"前提：利払いのほかの請求 {other / v}");
        Is(120.0 / 140, Rate(140 * v - other), "請求 140 の支払い率");
    }

    /// <summary>T3（0 の 438・取る時の門）：月の頭の手持ちは、一番新しい稼ぎの税を引いた後の額：稼ぎ 50 → 5・20 → 2・0 → 0。着手前の木は同じ額を州の月の後に取る＝額の側は前から同じで、赤になるのは月の頭の手持ち（1000）だけ。
    /// ⚠突然変異：請求の表の元を先月の欄（1 つ前の月の稼ぎ）へ戻す→10。</summary>
    [Fact]
    public void T3_取る額は一番新しい稼ぎに従い州の月の前に取る()
    {
        foreach (var (now, tax) in new[] { (50.0, 5.0), (20.0, 2.0), (0.0, 0.0) })
        {
            using var b = new Board(); double s0 = b.P.Savings.Value, u = s0 / 1000;
            b.Earn(b.P, now * u, 100 * u); b.Month();
            Is(tax * u, b.W.LastTaxIncomePerMonth.Value, $"稼ぎ {now} の所得税"); Is(1000 - tax, b.Lux(b.P, LuxSavings) / u, $"稼ぎ {now} の月の頭の手持ち");
        }
    }

    /// <summary>T3b（0 の 438・2 か月の盤）：州の月が作った稼ぎの税は、次の州の月が始まる前に取り終わる＝2 か月目の頭の手持ちは、1 か月目の終わりの手持ち−1 か月目の稼ぎの 1 割。着手前は次の州の月の後（稼ぎが次の額に替わった後）に取る＝差 0。
    /// ⚠突然変異：徴収を州の月の後へ戻す→差 0／請求の表の元を先月の欄へ戻す→1 か月目に置いた稼ぎ 100 の 10。</summary>
    [Fact]
    public void T3b_州の月が作った稼ぎの税は次の州の月の前に取り終わる()
    {
        using var b = new Board(); double u = b.P.Savings.Value / 1000;
        b.Earn(b.P, 100 * u, 100 * u); b.Month();
        double earned = b.P.EarnedPerMonth.Value, end = b.P.Savings.Value, head1 = b.Lux(b.P, LuxSavings);
        Assert.True(earned > 0.1 * u && Math.Abs(earned - 100 * u) > 1 * u, $"前提：州の月が作った稼ぎ {earned / u} は、置いた 100 と違う");
        b.Month(); Is(0.1 * earned / u, (end - (b.Lux(b.P, LuxSavings) - head1)) / u, "2 か月目の頭までに取った税");
    }

    /// <summary>T4：贅沢の割り当てが引く税は、同じ月に取った税＝一番新しい稼ぎ 50 の 5（1 つ前の月の稼ぎ 100 の 10 ではない）。⚠突然変異：割り当てへ渡す表だけ先月の欄で作る→10。</summary>
    [Fact]
    public void T4_贅沢の割り当てが引く税は同じ月に取った税()
    {
        using var b = new Board(); double u = b.P.Savings.Value / 1000;
        b.Earn(b.P, 50 * u, 100 * u); b.Month();
        Is(50, b.Lux(b.P, LuxEarned) / u, "割り当てが読む稼ぎ"); Is(5, b.Lux(b.P, LuxTax) / u, "割り当てが引く税"); Is(5 * u, b.W.LastTaxIncomePerMonth.Value, "取った税");
    }

    /// <summary>T5（番人）：12 か月の徴収（国庫＋領主）の和＝月ごとに試験が手の式で数えた請求の和（払える率 1）。税は所得税 10% と土地税 20%・支配の配り 0.5／0.4・行政は本体が決めるまま。
    /// ⚠突然変異：財政の後半でも取る→2 倍。</summary>
    [Fact]
    public void T5_1か月に1回だけ取る()
    {
        using var b = new Board(discount: 0.3); var w = b.W; w.LandTax = 0.2; w.Policy.LandTaxTarget = 0.2; const double deliver = 0.7;
        double got = 0, want = 0;
        for (int m = 0; m < 12; m++)
        {
            double inc = 0, land = 0;   // 月の頭の盤で数える、率を掛ける前の元（率は四半期の頭に政府が動かす＝月の後に読む）
            foreach (var r in w.Regions)
            {
                r.Rule = [0.5, 0.4, 0.1, 0.0]; var lord = r.Pops.FirstOrDefault(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9);
                double state = 0.5 * (deliver + (1 - deliver) * r.AdminFill) + 0.4 * deliver, cut = (0.4 + 0.5 * (1 - r.AdminFill)) * (1 - deliver);
                foreach (var p in r.Pops)
                {
                    if (p.IsCriminal) continue;
                    double share = (state + (lord is not null && !ReferenceEquals(lord, p) ? cut : 0)) * Privileges.TaxAssessment(w, w.Coef, p);
                    inc += Math.Max(0, p.EarnedPerMonth.Value) * share; land += Math.Max(0, p.LandRentPerMonth.Value + p.LandTaxBasisAdjPerMonth.Value) * share;
                }
            }
            double t0 = w.TreasuryLedger[(int)TreasuryCat.Tax]; b.Month(); got += w.TreasuryLedger[(int)TreasuryCat.Tax] - t0 + w.LastRuleCut; want += w.TaxRate.Value * inc + w.LandTax * land;
        }
        Assert.True(want > 1, $"前提が崩れた：請求の和 {want}"); Is(1, got / want, "取った額÷請求", 1e-9);
    }

    /// <summary>T7（番人）：領主の取り分 27（所得税 100×(0.4＋0.5)×0.3・行政 0）は、領主の手持ちに 1 回・稼ぎの欄（翌月の税の元）に 1 回入る。
    /// 月の終わりの手持ち−月の初めの手持ち＝稼ぎの欄−払い（ほかの出入りは額に比べて小さい盤）。⚠突然変異：徴収の時に稼ぎへ記帳する→州の月が欄を 0 に戻し、稼ぎに残らない／州の環の中で記帳する→月の精算がもう 1 度手持ちへ足す（どちらも差が 27 開く）。</summary>
    [Fact]
    public void T7_領主の取り分は手持ちに1回稼ぎの欄に1回入る()
    {
        using var b = new Board(discount: 0.3); var lord = b.R.Pops.First(p => p.ClassId == PopClass.Noble && p.Size > 1e-6);
        foreach (var p in b.W.AllPops()) p.BondHoldings = default; b.W.GovDebt = default; b.W.ForeignDebt = default;
        b.R.Rule = [0.5, 0.4, 0.1, 0.0]; b.R.AdminFill = 0;
        double u = b.P.Savings.Value / 1000; b.Earn(b.P, 1000 * u, 1000 * u);
        double s0 = lord.Savings.Value; b.Month();
        Is(27 * u, b.W.LastRuleCut, "領主の取り分");
        double gap = lord.Savings.Value - s0 - (lord.EarnedPerMonth.Value - lord.PaidPerMonth.Value);
        Assert.True(lord.EarnedPerMonth.Value >= 27 * u, $"稼ぎの欄 {lord.EarnedPerMonth.Value / u}");
        Assert.True(Math.Abs(gap) <= 0.05 * 27 * u, $"手持ちの増え−（稼ぎ−払い）＝{gap / u}（取り分 27）");
    }

    /// <summary>T10：画面の見込み（今の率を渡した ForecastTax）は、次の月の頭に取る額と同じ（所得・累進・人頭・土地の 4 つとも）。⚠突然変異：見込みだけ 1 つ前の月の稼ぎを読む→赤／見込みが人頭税を落とす→赤。</summary>
    [Fact]
    public void T10_画面の見込みは次の月の頭に取る額と同じ()
    {
        using var b = new Board(); var w = b.W; w.LandTax = 0.2; w.Policy.LandTaxTarget = 0.2; w.ProgressiveTax = 0.1; w.Policy.ProgressiveTaxTarget = 0.1; w.PollTax = 0.1; w.Policy.PollTaxTarget = 0.1;
        double u = b.P.Savings.Value / 1000; b.Earn(b.P, 50 * u, 100 * u); b.Earn(w.AllPops().First(p => p.IsModernElite && !p.IsSoldier && p.Size > 1e-6), 40 * u, 80 * u); b.P.LandRentPerMonth = new MoneyPerMonth(30 * u);
        for (int m = 0; m < 2; m++)
        {
            var f = Fiscal.ForecastTax(w, w.Coef, w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax); b.Month();
            Assert.True(f.Income > 0 && f.Progressive > 0 && f.Poll > 0 && f.Land > 0, $"前提：見込みが立つ {f}");
            Is(1, w.LastTaxProgressivePerMonth.Value / f.Progressive, $"{m + 1} か月目の累進税", 1e-9); Is(1, w.LastTaxPollPerMonth.Value / f.Poll, $"{m + 1} か月目の人頭税", 1e-9);
            Is(1, w.LastTaxIncomePerMonth.Value / f.Income, $"{m + 1} か月目の所得税", 1e-9); Is(1, w.LastTaxLandPerMonth.Value / f.Land, $"{m + 1} か月目の土地税", 1e-9);
        }
    }

    /// <summary>T9（番人）：国の無い土地の値踏みは、月の別の所で走る＝先月の欄 LastEarnedPerMonth だけで決まる（農民 1 人の先月の稼ぎ 2 → 税 0.2）。⚠突然変異：今の欄を渡す→0.5。</summary>
    [Fact]
    public void T9_戦争の値踏みは先月の稼ぎの欄だけで決まる()
    {
        using var b = new Board();
        foreach (var p in b.W.AllPops()) b.Earn(p, 5 * p.Size, 2 * p.Size);
        Is(0.2, Diplomacy.LandRatesOf(b.W, b.W.Coef).TaxPerK, "農民 1 人の税", 1e-9);
    }
}
