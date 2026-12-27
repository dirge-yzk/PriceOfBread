using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>税の選び方の線（fx/taxchoice）のコミット①：軍と行政の枠の元を〈取れる税の上の端〉に替え、月の請求を要る額と払えた額で数える（設計 root1227_taxchoice.md §3 ①・〈AI の推奨・確認待ち〉）。
/// 期待の値は試験が盤から手で組む（本体の関数を呼ばない）。盤は英・仏・日の開幕の後に、国債・税・国庫・戦争を試験の中で置く。
/// 直す前の木（元＝先月の歳入＋線を超えた国庫×年 60%）は T7 のほか全て赤。
/// ⚠突然変異「上の端を徴税の後に数える」→T1 赤／「行政の請求を要る額で切らない」→T3 赤／「装備の請求を予算の満額へ戻す」→T4・T5 赤／
/// 「余りから請求の満額を引く」→T5 赤／「行政の写しを支払い率の後に取る」→T6 赤／「予算表が要る額で切らない」→T8 赤。T7 は番人（直す前も緑）。</summary>
public class TaxTopBudgetTests
{
    private static void Near(double expected, double actual, double tol = 1e-9)
        => Assert.True(Math.Abs(expected - actual) <= tol * Math.Max(1e-9, Math.Abs(expected)), $"期待 {expected:G12}・実際 {actual:G12}");

    /// <summary>2 四半期を進めた国（国債を消し、行政と軍の段を目標ごと置く）。<paramref name="player"/>＝プレイヤーの国として置く。</summary>
    private static (MultiNationSim Sim, World W) Board(bool player, double adminLevel)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789, agentFactory: _ => new NullAgent());
        sim.Nations[0].World.SelfPower!.IsPlayer = player;
        sim.Run(2);
        var w = sim.Nations[0].World;
        ClearDebt(w); SetAdmin(w, adminLevel);
        return (sim, w);
    }

    private static (Simulation Sim, World W) Single(NationConfig cfg, double adminLevel)
    {
        var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
        sim.Run(2);
        ClearDebt(sim.World); SetAdmin(sim.World, adminLevel);
        return (sim, sim.World);
    }

    private static void ClearDebt(World w)
    {
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.BondHoldings = new MoneyStock(0);
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0); w.LastInterestPerMonth = new MoneyPerMonth(0);
    }

    private static void SetAdmin(World w, double level) { w.AdminSpending = level; w.Policy.AdminSpendingTarget = level; }

    /// <summary>1 か月（四半期の初めの日から月の決算まで）。</summary>
    private static void Month(MultiNationSim sim) { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }
    private static void Month(Simulation sim) { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }

    /// <summary>月の決算の直前まで進める（値段は決算と同じ日の物）。</summary>
    private static void UpToSettle(Simulation sim)
    {
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();
    }

    /// <summary>手で組む行政の要る額（人の数×1 人の必要×今の値段×距離の割増）。</summary>
    private static double HandAdminNeed(World w, Region r)
    {
        if (r.BureaucratPopIndex < 0) return 0;
        double pop = 0; foreach (var p in r.Pops) pop += p.Size;
        return pop * w.Coef.AdminNeedPerPop * r.Markets[Catalog.AdminId].Price * Fiscal.AdminDistanceMul(w, r);
    }

    /// <summary>手で組む、州が先月に払った装備（陸＋海の支出のうち兵の給与でない分）。</summary>
    private static double HandEquipPaid(Region r)
        => r.StateSpent[(int)TreasuryCat.Army] + r.StateSpent[(int)TreasuryCat.Navy] - (r.SoldierPopIndex >= 0 ? r.SoldierPayBudget : 0);

    private static void HalveTaxes(World w)
    {
        w.TaxRate = new Share(0.5 * w.TaxRate.Value); w.ProgressiveTax *= 0.5; w.PollTax *= 0.5; w.LandTax *= 0.5;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void T1_税の率を半分にしても軍の枠と行政の請求は変わらない(bool player)
    {
        (double Rev, double Env, double Admin) Twin(bool half)
        {
            var (sim, w) = Board(player, 0.02);   // 行政は枠の側が効く段（要る額より小さい）
            w.TaxRate = new Share(0.2); w.PollTax = 0.3; w.LandTax = 0.2;   // 重い税＝払い切れない層が居る（徴税の後に数えると上の端が動く）
            if (half) HalveTaxes(w);
            Fiscal.Step(w, w.Coef);
            double rev = w.LastRevenuePerMonth.Value, env = Military.EnvelopeOf(w, w.Coef);
            Month(sim);
            return (rev, env, w.LastAdminClaimPerMonth.Value);
        }
        var full = Twin(false); var halved = Twin(true);
        Assert.True(halved.Rev < 0.9 * full.Rev, $"前提が崩れた：税の率を半分にしても歳入が減らない（{full.Rev:G6}→{halved.Rev:G6}）");
        Assert.True(full.Env > 0 && full.Admin > 0, "前提が崩れた：軍の枠か行政の請求が 0");
        Near(full.Env, halved.Env);
        Near(full.Admin, halved.Admin, 1e-6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void T2_国庫を10倍にしても軍の枠と行政の請求は変わらない(bool player)
    {
        (double Env, double Admin) Twin(double months)
        {
            var (sim, w) = Board(player, 0.02);
            Fiscal.Step(w, w.Coef);
            w.RebaseTreasury(months * w.LastRevenuePerMonth.Value); sim.RebaselineInvariants();
            double env = Military.EnvelopeOf(w, w.Coef);
            Month(sim);
            double admin = 0; foreach (var r in w.Regions) admin += r.AdminBudget / w.FiscalFundingRatio.Value;
            return (env, admin);
        }
        var a = Twin(20); var b = Twin(200);
        Assert.True(a.Env > 0 && a.Admin > 0, "前提が崩れた：軍の枠か行政の請求が 0");
        Near(a.Env, b.Env);
        Near(a.Admin, b.Admin, 1e-6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void T3_行政の請求は要る額を超えない(bool player)
    {
        var (sim, w) = Board(player, 1.0);
        w.Coef.AdminNeedPerPop *= 0.1;   // 要る量が小さい盤＝枠の側では要る額を超える
        Month(sim);
        Assert.True(w.LastAdminClaimPerMonth.Value > 0, "前提が崩れた：行政の請求が 0");
        int n = 0; double need = 0;
        foreach (var r in w.Regions)
        {
            double hand = HandAdminNeed(w, r); need += hand;
            if (!(hand > 0)) continue;
            n++;
            // 値段と人口は決算の後の物（決算の中で少し動く）＝1 割の幅で見る。直す前は何倍も超える
            Assert.True(r.AdminBudget / w.FiscalFundingRatio.Value <= hand * 1.1, $"州 {r.Name} の行政の請求 {r.AdminBudget:G6} が要る額 {hand:G6} を超えた");
        }
        Assert.True(n > 0 && w.LastAdminClaimPerMonth.Value <= need * 1.1, $"国の行政の請求 {w.LastAdminClaimPerMonth.Value:G6} が要る額 {need:G6} を超えた");
    }

    [Fact]
    public void T4_弾が届かない盤で国庫が5か月分あれば支払い率は1で借りも切り下げもしない()
    {
        var sim = new MultiNationSim([NationConfig.Japan(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
        sim.Run(2);
        sim.Diplomacy.Wars.Clear();
        var w = sim.Nations[0].World; var c = w.Coef;
        ClearDebt(w); SetAdmin(w, 0.02);
        w.Mobilized = true; w.Policy.MilitarySpendingTarget = 1.0; w.SetMilitarySpending(new Share(1.0), w.NavalSpendShare);
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! });
        c.MilitaryUpkeepScale *= 50;   // 要る弾と銃が作れる量よりずっと多い
        void NoArms()
        {
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            {
                foreach (int g in c.MilitaryGoods) r.Markets[g].Stock = r.Markets[g].PrevStock = 0;
                foreach (var p in r.Producers) if (c.MilitaryGoods.Contains(p.GoodId)) p.Scale = 0;
            }
        }
        NoArms(); Month(sim);
        var before = (double[])w.TreasuryLedger.Clone();
        NoArms(); Month(sim);
        double paid = 0; for (int i = (int)TreasuryCat.Army; i < (int)TreasuryCat.Count; i++) paid += Math.Max(0, before[i] - w.TreasuryLedger[i]);
        double budget = 0, equip = 0; foreach (var r in w.Regions) { budget += (r.MilitaryBudget + r.NavalBudget) / w.FiscalFundingRatio.Value; equip += HandEquipPaid(r); }
        Assert.True(paid > 0 && budget > 0 && equip < 0.2 * budget, $"前提が崩れた：払った装備 {equip:G6}・予算 {budget:G6}（弾が届いている）");
        w.RebaseTreasury(5 * paid); sim.RebaselineInvariants();
        NoArms(); Month(sim);
        Assert.Equal(1.0, w.FiscalFundingRatio.Value);
        Assert.Equal(0.0, w.TreasuryLedger[(int)TreasuryCat.Borrow]);
        Assert.Equal(0.0, w.TreasuryLedger[(int)TreasuryCat.Devalue]);
    }

    /// <summary>利払いを歳入の倍に置き、借入と切り下げを閉じた月＝支払い率が 1 を割る。返り値＝支払い率。</summary>
    private static double ShortMonth(Simulation sim, World w)
    {
        w.RebaseTreasury(0); sim.RebaselineInvariants(); w.BorrowCooldownMonths = 99; w.Convertibility = 1.0;
        w.LastInterestPerMonth = 2.0 * w.LastRevenuePerMonth;
        sim.StepDayClose();
        return w.FiscalFundingRatio.Value;
    }

    /// <summary>2 つ目の盤＝行政の要る量を 20 倍に置く（官僚の作る量が足りず、行政の予算が払えた分より大きい）。</summary>
    [Theory]
    [InlineData(0.02, 1.0)]
    [InlineData(1.0, 20.0)]
    public void T5_余りから引く装備と行政_次の月の請求の装備と行政は同じ払った額(double adminLevel, double adminNeed)
    {
        var (sim, w) = Single(NationConfig.Britain(), adminLevel);
        w.Coef.MilitaryUpkeepScale *= 5; w.Coef.AdminNeedPerPop *= adminNeed;   // 予算が払えた分より大きい
        w.RebaseTreasury(100 * w.LastRevenuePerMonth.Value); sim.RebaselineInvariants();
        UpToSettle(sim);
        w.FiscalCapacityPerMonth = new MoneyPerMonth(0);   // 前の値が無い＝この月の余りがそのまま入る
        sim.StepDayClose();
        Assert.Equal(1.0, w.FiscalFundingRatio.Value);
        double paid = 0, budget = 0; foreach (var r in w.Regions) { paid += HandEquipPaid(r); budget += r.MilitaryBudget + r.NavalBudget; }
        Assert.True(paid > 0 && paid < 0.95 * budget, $"前提が崩れた：払った装備 {paid:G6}・予算 {budget:G6}");
        double adminPaid = w.Regions.Sum(r => r.StateSpent[(int)TreasuryCat.Admin]), adminBudget = w.Regions.Sum(r => r.AdminBudget + r.InfraBudget);   // 行政と水道は同じ支出の欄
        if (adminNeed > 1) Assert.True(adminPaid > 0 && adminPaid < 0.8 * adminBudget, $"前提が崩れた：払った行政 {adminPaid:G6}・予算 {adminBudget:G6}");
        // 余り＝歳入−利払い−払った行政と水道−払った装備−国営の損益（利は負）
        double surplus = (w.LastRevenuePerMonth - w.LastInterestPerMonth).Value - adminPaid - paid - w.Regions.Sum(r => r.StateSpent[(int)TreasuryCat.StateFactory]);
        Assert.True(surplus > 0, "前提が崩れた：余りが 0");
        Near(surplus, w.FiscalCapacityPerMonth.Value, 1e-6);

        // 次の月：支払い率＝歳入÷請求。請求からほかの項を引いた残りが装備の分
        UpToSettle(sim);
        double other = 0; var last = new double[w.Regions.Count]; var lastAdmin = new double[w.Regions.Count];
        for (int i = 0; i < w.Regions.Count; i++)
        {
            var r = w.Regions[i]; last[i] = HandEquipPaid(r); lastAdmin[i] = r.StateSpent[(int)TreasuryCat.Admin];
            foreach (var cat in new[] { TreasuryCat.Education, TreasuryCat.Welfare, TreasuryCat.FactoryBuild, TreasuryCat.Subsidy }) other += Math.Max(0, r.StateSpent[(int)cat]);
        }
        other += InternationalMarket.ExportSubsidyClaim(w) + w.LastColonialUpkeepPerMonth.Value;
        double rev = w.LastRevenuePerMonth.Value, rate = ShortMonth(sim, w);
        Assert.InRange(rate, 0.05, 0.6);
        double expect = 0;
        for (int i = 0; i < w.Regions.Count; i++)
        {
            var r = w.Regions[i];
            other += r.SoldierPayBudget / rate;
            expect += Math.Min((r.AdminBudget + r.InfraBudget) / rate, lastAdmin[i]);
            expect += Math.Min((r.MilitaryBudget + r.NavalBudget) / rate, last[i]);
        }
        other += 2.0 * rev + w.LastWelfareCostPerMonth.Value + w.LastPensionCostPerMonth.Value;
        Assert.True(expect > 0.01 * rev, "前提が崩れた：装備と行政の請求が小さすぎて残りから読めない");
        Near(expect, rev / rate - other, 1e-6);
    }

    [Theory]
    [InlineData(-0.5)]   // 利
    [InlineData(0.2)]    // 損
    public void T9_国営の損益は余りに入る(double lossOfRevenue)
    {
        double Surplus(double loss)
        {
            var (_, w) = Single(NationConfig.Britain(), 0.02);
            foreach (var r in w.Regions) Array.Clear(r.StateSpent);
            double x = loss * w.LastRevenuePerMonth.Value; w.Regions[0].StateSpent[(int)TreasuryCat.StateFactory] = x;
            w.FiscalCapacityPerMonth = new MoneyPerMonth(0); Fiscal.Step(w, w.Coef);
            return w.FiscalCapacityPerMonth.Value + x;
        }
        double at0 = Surplus(0); Assert.True(at0 > 0, "前提が崩れた：余りが 0");
        Near(at0, Surplus(lossOfRevenue));
    }

    [Fact]
    public void T6_支払い率が1を割る月も行政の請求の写しは率を掛ける前の額()
    {
        var (sim, w) = Single(NationConfig.Britain(), 0.5);
        UpToSettle(sim);
        double rate = ShortMonth(sim, w);
        Assert.InRange(rate, 0.05, 0.6);
        double claim = 0; foreach (var r in w.Regions) claim += r.AdminBudget / rate;
        Assert.True(claim > 0, "前提が崩れた：行政の請求が 0");
        Near(claim, w.LastAdminClaimPerMonth.Value);
    }

    [Fact]
    public void T7_行政の値段が3倍なら買える量が減る()
    {
        double Fill(double k)
        {
            var (sim, w) = Single(NationConfig.Britain(), 0.05);
            UpToSettle(sim);
            foreach (var r in w.Regions) r.Markets[Catalog.AdminId].Price *= k;
            sim.StepDayClose();
            return w.Region.AdminFill;
        }
        double at1 = Fill(1), at3 = Fill(3);
        Assert.True(at1 > 0 && at3 < 0.9 * at1, $"行政の充足 {at1:G6}→{at3:G6}");
    }

    [Theory]
    [InlineData(0.05)]   // 枠の側が効く
    [InlineData(1.0)]    // 要る額の側が効く
    public void T8_予算表の行政費と軍事費の予測は本体が請求する額と一致する(double adminLevel)
    {
        var (sim, w) = Single(NationConfig.Britain(), adminLevel);
        UpToSettle(sim);
        w.Policy.MilitarySpendingTarget = w.MilitarySpending.Value;
        var spend = FiscalTables.Budget(w, FiscalFlows.Zero).Spend;
        double admin = spend.First(l => l.Key == "admin").Forecast, mil = spend.First(l => l.Key == "military").Forecast;
        sim.StepDayClose();
        Assert.True(admin > 0 && mil > 0, "前提が崩れた：予測が 0");
        Near(w.LastAdminClaimPerMonth.Value, admin, 1e-6);
        Near((w.LastSoldierPayPerMonth + w.LastMilitaryClaimPerMonth).Value, mil, 0.01);   // 装備の要る量は先月の決算が置いた兵の数で読む＝1 か月の兵の動きの分だけずれる
    }
}
