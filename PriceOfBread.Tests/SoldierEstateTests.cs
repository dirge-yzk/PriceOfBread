using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>死んだ兵の遺産を、同じ州の募集元の 2 階級へ渡す・疫病の死にも相続税を掛ける（設計 D:/PoB_work/spare_1205/root1225_soldierestate.md 版 2 §5-1・台帳 A179・形と数と門は〈AI の推奨・確認待ち〉）。
/// 盤面＝フランス（種 13）の開幕。食は試験が全員に満たして置く。期待は試験の手の数で、エンジンの遺産の式を呼ばない。</summary>
public class SoldierEstateTests
{
    const double Per = 50.0;

    static Simulation Board(InheritanceLaw law = InheritanceLaw.None)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent()); var w = sim.World;
        w.Inheritance = law;
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }   // 国庫へ届く割合 1
        Feed(w); Money(w, Per, 0.0);
        return sim;
    }

    static void Feed(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }

    /// <summary>兵の 1 人の貯蓄と、ほかの層の 1 人の貯蓄を置く。</summary>
    static void Money(World w, double soldier, double civil) { foreach (var r in w.Regions) foreach (var p in r.Pops) p.SetSavings((p.IsSoldier ? soldier : civil) * p.Size); }

    static Pop Soldier(Region r) => r.Pops[r.SoldierPopIndex];
    static bool InPool(World w, Pop p) => !p.IsSoldier && (p.ClassId == w.Coef.SoldierRecruitClassA || p.ClassId == w.Coef.SoldierRecruitClassB);
    static IEnumerable<Region> Garrisons(World w) { foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0 && Soldier(r).Size > 1e-6) yield return r; }
    static double Sum(World w, System.Func<Pop, double> f) { double s = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) s += f(p); return s; }

    static void Near(double want, double got, double tol, string what) => Assert.True(System.Math.Abs(got - want) <= tol, $"{what}：{got:R} ≠ 手の値 {want:R}（許し {tol:R}）");

    /// <summary>人口の段を 1 か月回し、州ごとの死んだ兵の人数を返す（1 人は居る）。</summary>
    static Dictionary<Region, double> Month(Simulation sim)
    {
        var w = sim.World; var s0 = new Dictionary<Region, double>(); foreach (var r in Garrisons(w)) s0[r] = Soldier(r).Size;
        sim.DemographicStep();
        var dead = new Dictionary<Region, double>(); double all = 0;
        foreach (var (r, n) in s0) { dead[r] = n - Soldier(r).Size; all += dead[r]; }
        Assert.True(s0.Count > 1 && all > 1e-6, $"前提：兵の居る州 {s0.Count}・死んだ兵 {all:R}");
        return dead;
    }

    /// <summary>死んだ兵の 1 人の分 <paramref name="each"/>（0 から始めた募集元の層の欄）が、死んだ後の人数の比で募集元の 2 階級へ入ったか。</summary>
    static void HeirsGot(World w, Dictionary<Region, double> dead, double each, System.Func<Pop, double> f, string what)
    {
        bool two = false;
        foreach (var (r, d) in dead)
        {
            double pool = 0; int n = 0; foreach (var p in r.Pops) if (InPool(w, p)) { pool += p.Size; if (p.Size > 1) n++; }
            if (n > 1) two = true;
            foreach (var p in r.Pops)
                if (!p.IsSoldier) Near(InPool(w, p) ? d * each * (p.Size / pool) : 0.0, f(p), 1e-9 * d * each, $"{what}・{r.Name}・{p.ClassName}");
        }
        Assert.True(two, "前提：募集元の 2 階級とも居る州がある");
    }

    static void SurvivorsKeep(World w, double each, System.Func<Pop, double> f, string what)
    {
        foreach (var r in Garrisons(w)) Near(each, f(Soldier(r)) / Soldier(r).Size, 1e-9 * each, $"{what}・{r.Name} の残った兵の 1 人の分");
    }

    [Fact]
    public void T1_段なしなら死んだ兵の貯蓄は全て募集元の二階級へ人数の比で渡る()
    {
        var sim = Board(); var w = sim.World; double all0 = Sum(w, p => p.Savings.Value), tre0 = w.Treasury.Value;
        var dead = Month(sim);
        SurvivorsKeep(w, Per, p => p.Savings.Value, "貯蓄");
        HeirsGot(w, dead, Per, p => p.Savings.Value, "貯蓄");
        Near(all0, Sum(w, p => p.Savings.Value), 1e-12 * all0, "国の貯蓄の和");
        Assert.Equal(tre0, w.Treasury.Value);
    }

    [Theory]
    [InlineData(InheritanceLaw.Mid, 0.06)]
    [InlineData(InheritanceLaw.All, 1.0)]
    public void T2_相続税を先に引いた残りが募集元へ渡る(InheritanceLaw law, double rate)
    {
        var sim = Board(law); var w = sim.World; double tre0 = w.Treasury.Value;
        var dead = Month(sim); double d = 0; foreach (var x in dead.Values) d += x;
        SurvivorsKeep(w, Per, p => p.Savings.Value, "貯蓄");
        Near(rate * Per * d, w.Treasury.Value - tre0, 1e-9 * System.Math.Max(System.Math.Abs(tre0), Per * d), "国庫の増え");
        Near(rate * Per * d, w.LastEstateDutyPerMonth, 1e-9 * Per * d, "相続税の月の額");
        if (rate < 1) { HeirsGot(w, dead, (1 - rate) * Per, p => p.Savings.Value, "貯蓄"); return; }
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!p.IsSoldier) Assert.Equal(0.0, p.Savings.Value);   // 全て取る段＝残りはちょうど 0（負も正も不可）
    }

    [Theory]
    [InlineData(InheritanceLaw.None)]
    [InlineData(InheritanceLaw.All)]
    public void T3_死んだ兵の債務と国債も募集元へ渡り銀行の与信と国の借金は動かない(InheritanceLaw law)
    {
        const double Owe = 7.0, Bond = 3.0;
        var sim = Board(law); var w = sim.World;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { p.Debt = new MoneyStock(p.IsSoldier ? Owe * p.Size : 0); p.BondHoldings = new MoneyStock(p.IsSoldier ? Bond * p.Size : 0); }
        double owe0 = Sum(w, p => p.Debt.Value), bond0 = Sum(w, p => p.BondHoldings.Value), gov0 = w.GovDebt.Value, loans0 = w.Bank!.Loans.Value;
        w.Bank.HouseholdLoans = new MoneyStock(owe0);
        var dead = Month(sim);
        SurvivorsKeep(w, Owe, p => p.Debt.Value, "債務"); SurvivorsKeep(w, Bond, p => p.BondHoldings.Value, "国債");
        HeirsGot(w, dead, Owe, p => p.Debt.Value, "債務"); HeirsGot(w, dead, Bond, p => p.BondHoldings.Value, "国債");
        Assert.Equal(owe0, w.Bank.HouseholdLoans.Value); Assert.Equal(loans0, w.Bank.Loans.Value); Assert.Equal(gov0, w.GovDebt.Value);
        Near(owe0, Sum(w, p => p.Debt.Value), 1e-12 * owe0, "債務の和"); Near(bond0, Sum(w, p => p.BondHoldings.Value), 1e-12 * bond0, "国債の和");
    }

    /// <summary>首都の募集元の 2 階級を <paramref name="pool"/> 人にし、残りの兵でない層はそのままか 0 人にする。</summary>
    static (Simulation Sim, World W, Region R) Alone(double pool, bool others)
    {
        var sim = Board(); var w = sim.World; var r = w.Region;
        foreach (var p in r.Pops) if (InPool(w, p)) p.Size = pool; else if (!p.IsSoldier && !others) p.Size = 0;
        Feed(w); Money(w, Per, 0.0);
        Assert.True(Soldier(r).Size > 1, "前提：首都に兵が居る");
        return (sim, w, r);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-13)]
    public void T4_募集元の居ない州では兵でない生きた層へ人数の比で渡る(double pool)
    {
        var (sim, w, r) = Alone(pool, others: true); var s = Soldier(r); double n0 = s.Size, all0 = Sum(w, p => p.Savings.Value);
        s.Debt = new MoneyStock(7.0 * n0); s.BondHoldings = new MoneyStock(3.0 * n0);
        sim.DemographicStep();
        double d = n0 - s.Size, live = 0; int heirs = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier && p.Size > 1e-12) { live += p.Size; heirs++; }
        Assert.True(d > 1e-6 && heirs >= 3, $"前提：死んだ兵 {d:R}・受け手 {heirs}");
        Near(Per, s.Savings.Value / s.Size, 1e-9 * Per, "残った兵の 1 人の貯蓄");
        foreach (var p in r.Pops)
        {
            if (p.IsSoldier) continue;
            if (!(p.Size > 1e-12)) { Assert.Equal(0.0, p.Savings.Value); Assert.Equal(0.0, p.Debt.Value); Assert.Equal(0.0, p.BondHoldings.Value); continue; }   // 居ない層は 1 も受けない
            double share = d * (p.Size / live);
            Near(Per * share, p.Savings.Value, 1e-9 * Per * d, p.ClassName + "の貯蓄"); Near(7.0 * share, p.Debt.Value, 1e-8 * d, p.ClassName + "の債務"); Near(3.0 * share, p.BondHoldings.Value, 1e-8 * d, p.ClassName + "の国債");
        }
        Near(all0, Sum(w, p => p.Savings.Value), 1e-12 * all0, "国の貯蓄の和");
    }

    [Fact]
    public void T4b_兵しか居ない州では動かない()
    {
        var (sim, w, r) = Alone(0.0, others: false); var s = Soldier(r); double n0 = s.Size, sav0 = s.Savings.Value; s.Debt = new MoneyStock(7.0); s.BondHoldings = new MoneyStock(3.0);
        sim.DemographicStep();
        Assert.True(s.Size < n0, "前提：兵が死ぬ");
        Assert.Equal(sav0, s.Savings.Value); Assert.Equal(7.0, s.Debt.Value); Assert.Equal(3.0, s.BondHoldings.Value);
    }

    /// <summary>受け手が 3 層以上で、1 層がごく小さい（1.5e-12 人・ほかは 10 万人ずつ）盤。引き算の丸めがその層へ落ちると国債が負になり、保有台帳の確かめが例外を投げる。</summary>
    [Fact]
    public void T4c_ごく小さい受け手の国債は負にならない()
    {
        var (_, w, r) = Alone(0.0, others: true); var s = Soldier(r); int big = 0, got = 0;
        Pop? speck = null; foreach (var p in r.Pops) if (!p.IsSoldier && p.Size > 1) speck = p;   // 並びの最後の層
        foreach (var p in r.Pops) if (!p.IsSoldier && p.Size > 1 && !ReferenceEquals(p, speck)) p.Size = 1e5 + 1000.0 * ++big;
        Assert.True(speck is not null && big >= 3, "前提：受け手が 3 層以上"); speck!.Size = 1.5e-12;
        for (int k = 1; k <= 200; k++)
        {
            foreach (var p in r.Pops) p.BondHoldings = new MoneyStock(p.IsSoldier ? k / 7.0 : 0.0);
            double n0 = s.Size, d = 0.01 * n0; s.Size = n0 - d;
            Estate.Settle(w, [new Estate.Dead(r, s, n0, d)]);
            foreach (var p in r.Pops) { Assert.True(p.BondHoldings.Value >= 0, $"{k} 回目：{p.ClassName} の国債が負 {p.BondHoldings.Value:R}"); if (!p.IsSoldier && p.BondHoldings.Value > 0) got++; }
        }
        Assert.True(got >= 200 * big, $"前提：国債が受け手へ渡っている（{got}）");
    }

    [Fact]
    public void T5_疫病の死にも相続税が掛かり段なしなら何も動かない()
    {
        foreach (bool taxed in new[] { true, false })
        {
            var sim = Board(taxed ? InheritanceLaw.High : InheritanceLaw.None); var w = sim.World; var r = w.Region;
            double Each(Pop p) => 10.0 * (p.ClassId + 1);   // 層ごとに違う 1 人の貯蓄
            foreach (var p in r.Pops) p.SetSavings(Each(p) * p.Size);
            var n0 = new Dictionary<Pop, double>(); var sav0 = new Dictionary<Pop, double>(); foreach (var p in r.Pops) { n0[p] = p.Size; sav0[p] = p.Savings.Value; }
            double tre0 = w.Treasury.Value, duty0 = w.LastEstateDutyPerMonth, want = 0;
            double dead = w.ApplyEpidemicDeaths(r, w.Coef, 1.0, 1.0); int kinds = 0;
            foreach (var p in r.Pops) { double d = n0[p] - p.Size; if (d > 0) kinds++; want += d * Each(p); Near(taxed ? 0.20 * d * Each(p) : 0.0, sav0[p] - p.Savings.Value, taxed ? 1e-9 * sav0[p] : 0.0, p.ClassName + "の払い"); }
            Assert.True(dead > 0.1 && kinds >= 2, $"前提：疫病の死 {dead:R}・死んだ層 {kinds}");
            if (taxed) { Near(0.20 * want, w.Treasury.Value - tre0, 1e-9 * System.Math.Max(want, System.Math.Abs(tre0)), "国庫の増え"); Near(0.20 * want, w.LastEstateDutyPerMonth - duty0, 1e-9 * want, "相続税の月の額"); }
            else { Assert.Equal(tre0, w.Treasury.Value); Assert.Equal(duty0, w.LastEstateDutyPerMonth); }
        }
    }

    /// <summary>疫病の年次の抽選は月の決算の頭・平常の死はその月の終わり。相続税の月の額は両方の和で、国庫の台帳の増えと合う（0 へ戻す行が人口の段にあると疫病の分が消える）。</summary>
    [Fact]
    public void T5b_同じ月の疫病と平常の死の相続税はどちらも月の額に入る()
    {
        (double Duty, double Booked) Arm(bool epidemic)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent()); var w = sim.World; w.Inheritance = InheritanceLaw.High; w.Coef.EpidemicChance = epidemic ? 1e6 : 0.0;   // 貯蓄は開幕の値のまま（月の決算が保存を確かめる）
            double led0 = w.TreasuryLedger[(int)TreasuryCat.OtherIn];
            for (int d = 0; d < 30; d++) sim.StepDay();
            Assert.Equal(epidemic, w.EpidemicActiveYears > 0);   // 前提：抽選が月の決算の中で走った
            return (w.LastEstateDutyPerMonth, w.TreasuryLedger[(int)TreasuryCat.OtherIn] - led0);
        }
        var with = Arm(true); var none = Arm(false);
        Assert.True(none.Duty > 0, "前提：平常の死の相続税がある");
        Near(none.Booked, none.Duty, 1e-9 * none.Booked, "疫病の無い月の額");
        Near(with.Booked, with.Duty, 1e-9 * with.Booked, "疫病のある月の額");
        Assert.True(with.Duty > 1.5 * none.Duty, $"疫病の死の相続税が入っていない（有 {with.Duty:R}・無 {none.Duty:R}）");
    }

    /// <summary>キニーネの無い遠征。兵の貯蓄だけが違う双子の盤（0 と Per×人数）の差を取る＝同じ関数の中の糧食と船の買い物が消える。</summary>
    [Fact]
    public void T6_遠征の病死でも相続税を引いた残りが募集元へ渡る()
    {
        const double Rate = 0.20;
        (Dictionary<string, double> Heir, Dictionary<string, double> Dead, double Duty) Arm(double per)
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL, coef: new Coefficients()) { DiplomacyFrozen = true };
            sim.StepQuarter();
            var w = sim.Nations[0].World; var me = w.SelfPower!; w.Inheritance = InheritanceLaw.High;
            foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; foreach (var p in r.Pops) if (p.IsSoldier) p.SetSavings(per * p.Size); }
            var target = sim.Diplomacy.Powers.Find(p => p.Nation is null && p.RequiresQuinine && p.ColonyList.Count > 0 && sim.Diplomacy.Suzerain(p) is null);
            Assert.NotNull(target);
            me.LandSurplus = 1e12; me.Military = 1e9; target!.Military = 1.0; w.FiscalFundingRatio = new Share(1.0);
            var m = w.Region.Markets; foreach (int g in new[] { Catalog.SailingShipId, Catalog.SteamshipId, Catalog.CannedFoodId }) m[g].Stock = 1e6;
            m[Catalog.QuinineId].Stock = 0.0;
            var home = new List<Region>(Garrisons(w)); var n0 = new Dictionary<Region, double>(); foreach (var r in home) n0[r] = Soldier(r).Size;
            Assert.True(w.CanInvade(target, out string why), $"前提が崩れた：侵攻できない（{why}）");
            double duty0 = w.LastEstateDutyPerMonth;
            Assert.True(w.Invade(target), "前提が崩れた：侵攻しない");
            var heir = new Dictionary<string, double>(); var dead = new Dictionary<string, double>();
            foreach (var r in home)
            {
                var s = Soldier(r); dead[r.Name] = n0[r] - s.Size;
                Near(per, s.Savings.Value / s.Size, 1e-9 * Per, r.Name + " の残った兵の 1 人の貯蓄");
                double a = 0; foreach (var p in r.Pops) if (InPool(w, p)) a += p.Savings.Value; heir[r.Name] = a;
            }
            return (heir, dead, w.LastEstateDutyPerMonth - duty0);
        }
        var poor = Arm(0.0); var rich = Arm(Per); double all = 0;
        foreach (var (name, d) in rich.Dead)
        {
            Assert.Equal(poor.Dead[name], d); all += d;
            Near(d * Per * (1 - Rate), rich.Heir[name] - poor.Heir[name], 1e-9 * System.Math.Max(d * Per, System.Math.Abs(rich.Heir[name])), name + " の募集元の貯蓄の差");
        }
        Assert.True(all > 0.01, $"前提：遠征で兵が死ぬ（{all:R}）");
        Assert.Equal(0.0, poor.Duty); Near(all * Per * Rate, rich.Duty, 1e-9 * all * Per, "遠征の相続税");
    }

    /// <summary>対照：戦死は内戦と同じ処理のまま（台帳 A178・ver2.0 の後の一括の回）。</summary>
    [Fact]
    public void T7_戦死ではお金は動かない()
    {
        var sim = Board(InheritanceLaw.High); var w = sim.World; var s = Soldier(w.Region); s.Debt = new MoneyStock(7.0); s.BondHoldings = new MoneyStock(3.0);
        double n0 = s.Size, sav0 = s.Savings.Value, tre0 = w.Treasury.Value;
        Assert.True(w.KillPops([s], null, 0.1 * n0, violent: true) > 0 && s.Size < n0, "前提：戦死がある");
        Assert.Equal(sav0, s.Savings.Value); Assert.Equal(7.0, s.Debt.Value); Assert.Equal(3.0, s.BondHoldings.Value); Assert.Equal(tre0, w.Treasury.Value);
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!p.IsSoldier) Assert.Equal(0.0, p.Savings.Value);
    }

    [Fact]
    public void T8_飢えで死んだ兵の貯蓄も募集元へ渡る()
    {
        var fed = Board(); var dFed = Month(fed);
        var sim = Board(); var w = sim.World; foreach (var r in Garrisons(w)) Soldier(r).FoodMet = 0.4 * Soldier(r).FoodNeed;
        var dead = Month(sim);
        Assert.True(dead[w.Region] > 1.05 * dFed[fed.World.Region], $"前提：飢えで多く死ぬ（{dFed[fed.World.Region]:R}→{dead[w.Region]:R}）");
        SurvivorsKeep(w, Per, p => p.Savings.Value, "貯蓄"); HeirsGot(w, dead, Per, p => p.Savings.Value, "貯蓄");
    }

    /// <summary>兵の層が丸ごと死んだ州では、貯蓄・債務・国債の全部が渡り、兵の層にはちょうど 0 が残る（割り算の丸めの残りも負も不可）。</summary>
    [Fact]
    public void T8b_兵の層が丸ごと死んだら全部が渡る()
    {
        for (int k = 1; k <= 40; k++)
        {
            var sim = Board(); var w = sim.World; var r = w.Region; var s = Soldier(r); double sav0 = k * k / 7.0, owe0 = k / 3.0, bond0 = k / 11.0;
            w.Coef.FamineExcessMortality = 1e9; s.FoodMet = 0;   // この州の兵だけが飢えの床より下
            s.SetSavings(sav0); s.Debt = new MoneyStock(owe0); s.BondHoldings = new MoneyStock(bond0);   // 人数で割り切れない額
            sim.DemographicStep();
            Assert.Equal(0.0, s.Size);
            Assert.Equal(0.0, s.Savings.Value); Assert.Equal(0.0, s.Debt.Value); Assert.Equal(0.0, s.BondHoldings.Value);
            double sav = 0, owe = 0, bond = 0; foreach (var p in r.Pops) if (InPool(w, p)) { sav += p.Savings.Value; owe += p.Debt.Value; bond += p.BondHoldings.Value; }
            Near(sav0, sav, 1e-12 * sav0, "募集元の貯蓄"); Near(owe0, owe, 1e-12 * owe0, "募集元の債務"); Near(bond0, bond, 1e-12 * bond0, "募集元の国債");
        }
    }

    /// <summary>兵に毎月同じ額の余りを渡し、死んだ分だけ農民から補充して 60 年。出口（死）があるので 1 人の貯蓄の伸びは細る。
    /// 半分＝年 4% の死なら 20 年ごとに e^(−0.8)＝0.45 倍・40 年で 0.20 倍になる事から余裕を取った数（走らせる前に固定・設計 §5-1）。</summary>
    [Fact]
    public void T9_毎月の余りが同じなら兵の一人の貯蓄の伸びは細る()
    {
        var sim = Board(); var w = sim.World; var c = w.Coef; Money(w, 0.0, 0.0);
        var size = new Dictionary<Region, double>(); foreach (var r in Garrisons(w)) size[r] = Soldier(r).Size;
        Pop Farmer(Region r) { foreach (var p in r.Pops) if (!p.IsSoldier && p.ClassId == c.SoldierRecruitClassA && p.Size > 1) return p; throw new System.InvalidOperationException("農民が居ない"); }
        double Mean() { double s = 0, n = 0; foreach (var r in size.Keys) { s += Soldier(r).Savings.Value; n += Soldier(r).Size; } return s / n; }
        var at = new double[4];
        for (int m = 0; m < 720; m++)
        {
            Feed(w);
            foreach (var (r, n) in size) Soldier(r).SetSavings(Soldier(r).Savings.Value + n);   // 1 人に月 1
            sim.DemographicStep();
            foreach (var (r, n) in size) { double gap = n - Soldier(r).Size; if (gap > 0) Military.MoveCohort(Farmer(r), Soldier(r), gap, c); }
            if ((m + 1) % 240 == 0) at[(m + 1) / 240] = Mean();
        }
        double first = at[1] - at[0], last = at[3] - at[2];
        Assert.True(first > 0, "前提：積もる");
        Assert.True(last < 0.5 * first, $"41〜60 年目の伸び {last:R} が 1〜20 年目の伸び {first:R} の半分より小さくない（比 {last / first:F3}）");
    }
}
