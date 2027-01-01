using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2445) c392ps 国の月初の請求は今の値段×量で出す：義務教育・健康保険・軍の燃料（輜重と空軍）。事前登録 measurements/m2445_20270101_prereg_ps.txt [3]（G1〜G11）。
/// 前は教育と保険を〈先月の払い÷先月の支払い率〉で見込み、輜重の燃料は予算の割りの外・空軍の燃料は上限の外だった。
/// 期待は盤に置いた手の数。この線が足した関数の名は呼ばない＝着手前の木でも同じ試験がビルドでき、赤になる。突然変異は scripts/instruments/c392ps/mut_ps.py。</summary>
[Collection("Instruments")]   // G9・G10 が計器の口を開け閉めする
public class StateClaimAtPriceTests
{
    const double S = ConsumableFillByNeedTests.S;
    const double Motor = 0.05, Air = 0.045, Viable = 0.25;   // 輜重と空軍の燃料の率・供給の門（手の数）

    // ===== 教育と薬 =====

    /// <summary>請求の項を全て 0 に消したフランス。兵士の層には学齢の子を置く＝数えれば必要が増える。</summary>
    static (World W, Region R) Bare()
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        w.LastInterestPerMonth = default; w.LastWelfareCostPerMonth = default; w.LastPensionCostPerMonth = default; w.LastTributeOutPerQuarter = 0; w.RecruitBudget = 0;
        foreach (var x in w.Regions)
        {
            x.MilitaryBudget = x.NavalBudget = x.AdminBudget = x.InfraBudget = x.SoldierPayBudget = 0; x.CompulsoryEduFunding = 0; x.InsuranceCoverage = 0;
            Array.Clear(x.StateSpent);
            foreach (var p in x.Producers) { p.ConstructionLeft = 0; p.LastCost = p.LastRevenue = 0; }
        }
        var r = w.Regions.First(x => x.Pops.Any(p => p.IsSoldier));
        var child = r.Pops.First(p => p.ClassId == PopClass.Peasant && !p.IsSoldier);
        foreach (var p in r.Pops) if (p.IsSoldier) { p.Ages = (double[])child.Ages.Clone(); p.Size = child.Size; }
        Assert.Equal(0.0, Claims(w));
        return (w, r);
    }

    static double Claims(World w, double regrow = 1) => Fiscal.MonthClaims(w, regrow, false, 0);

    /// <summary>教育の盤：値段・国の割合・兵士でない層の必要の和・先月に家計が買った量（2 つの階級に分ける・負なら誰も買わず欄が null）・先月の産出・在庫。先月の払いは 7。</summary>
    static void Edu(World w, Region r, double price, double fund, double need, double bought, double made, double stock = 0)
    {
        double kids = r.Pops.Where(p => !p.IsSoldier).Sum(p => p.AgeShare(5, 15) * p.Size);
        Assert.True(kids > 0 && r.Pops.Where(p => p.IsSoldier).Sum(p => p.AgeShare(5, 15) * p.Size) > 0, "前提が崩れた：学齢の子が居ない");
        w.Coef.EduPerChild = need / kids;
        var m = r.Markets[Catalog.EducationId];
        m.Price = price; m.LastProduced = made; m.Stock = stock; m.PopBought = bought < 0 ? null : new double[PopClass.Count];
        if (bought > 0) { m.PopBought![0] = 0.25 * bought; m.PopBought[3] = 0.75 * bought; }
        r.CompulsoryEduFunding = fund; r.StateSpent[(int)TreasuryCat.Education] = 7;
    }

    [Fact]
    public void G1_教育の値段が2倍なら請求も2倍()
    {
        var (w, r) = Bare();
        Edu(w, r, 2, 0.5, 30, 4, 1000);
        Assert.Equal(26.0, Claims(w), 9);   // 2×.5×(30−4)
        r.Markets[Catalog.EducationId].Price = 4;
        Assert.Equal(52.0, Claims(w), 9);
    }

    [Fact]
    public void G2_先月の産出が0なら教育の請求は0で_産出が戻れば請求も戻る()
    {
        var (w, r) = Bare();
        Edu(w, r, 2, 0.5, 30, 4, 0);
        Assert.Equal(0.0, Claims(w));
        r.Markets[Catalog.EducationId].LastProduced = 1000;
        Assert.Equal(26.0, Claims(w), 9);
    }

    [Theory]
    [InlineData(1.0, 7.0, 4.0, 3.0)]     // 欲しい量 3 が残りの 6 より小さい
    [InlineData(1.0, 24.0, 4.0, 6.0)]    // 欲しい量 20＝残りは 6 まで（売れ残りの在庫 3 は足さない）
    [InlineData(0.5, 24.0, 4.0, 6.0)]    // 欲しい量 10
    [InlineData(0.5, 24.0, -1.0, 10.0)]  // 誰も買わなかった月（欄が null）＝欲しい 12・残り 10
    [InlineData(1.0, 3.0, 4.0, 0.0)]     // 家計が必要より多く買った
    public void G3_教育の請求は欲しい量と家計の後に残る量の小さいほう(double fund, double need, double bought, double hand)
    {
        var (w, r) = Bare();
        Edu(w, r, 1, fund, need, bought, 10, stock: 3);
        Assert.Equal(hand, Claims(w), 9);
    }

    /// <summary>薬の盤：値段 3・専売 .3（行政の足り .5・漏れ .6 → .21）・流通 .1・家計が先月に買った量 50。</summary>
    static void Med(World w, Region r, double cover)
    {
        int g = w.Coef.MedicalGoodId;
        Assert.True(r.MerchantPopIndex >= 0, "前提が崩れた：商人が居ない");
        w.Coef.MerchantMargin = 0.1; w.Coef.StateMonopolyLeakMax = 0.6; r.AdminFill = 0.5;
        r.StateMonopolyMargins = new double[Catalog.Goods.Length]; r.StateMonopolyMargins[g] = 0.3;
        r.Markets[g].Price = 3; r.Markets[g].PopBought = new double[PopClass.Count]; r.Markets[g].PopBought![1] = 20; r.Markets[g].PopBought![4] = 30;
        r.InsuranceCoverage = cover;
    }

    [Fact]
    public void G4_薬の請求は値段と上乗せと割合と買った量の積で_割合を上げた最初の月から出る()
    {
        var (w, r) = Bare();
        Med(w, r, 0.4);
        Assert.Equal(78.6, Claims(w), 9);   // 50×3×1.31×.4
        r.InsuranceCoverage = 0.2;          // 先月の払いは 0 のまま
        Assert.Equal(39.3, Claims(w), 9);
        r.InsuranceCoverage = 0; r.StateSpent[(int)TreasuryCat.Welfare] = 7;
        Assert.Equal(0.0, Claims(w));
    }

    /// <summary>州の 1 か月を通した国の払いと、その月の値段と量から出る請求（割合を 0 にした時との差）が合う。</summary>
    [Theory]
    [InlineData(200.0, 1)]    // 供給が足りる月
    [InlineData(150.0, 2)]    // 一部だけ取れた月
    [InlineData(0.001, 0)]    // 供給が尽きた月＝どちらも 0
    public void G5_教育の払いは量と値段の動かない月の請求と合う(double supply, int kind)
    {
        var (r, w) = StateEduDemandTests.OneMonth(supply);
        double paid = r.StateSpent[(int)TreasuryCat.Education], claim = Diff(w, () => r.CompulsoryEduFunding = 0);
        var m = r.Markets[Catalog.EducationId];
        Assert.Equal(kind, paid <= 0 ? 0 : m.LastProduced > m.LastSold * (1 + 1e-9) ? 1 : 2);   // 前提：3 つの盤
        Assert.True(Math.Abs(claim - paid) <= 1e-9 * Math.Max(paid, 1e-9), $"請求 {claim:R}・払い {paid:R}");
    }

    [Fact]
    public void G5b_薬の払いは量と値段の動かない月の請求と合う()
    {
        var (r, w) = StateEduDemandTests.Setup(200.0);
        int g = w.Coef.MedicalGoodId;
        r.InsuranceCoverage = 0.4; r.AdminFill = 0.5; r.Markets[g].Stock = 1e9;
        r.StateMonopolyMargins = new double[Catalog.Goods.Length]; r.StateMonopolyMargins[g] = 0.3;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double paid = r.StateSpent[(int)TreasuryCat.Welfare];
        r.AdminFill = 0.5;   // 専売の届く率は月の頭の行政の足りで決まる
        double claim = Diff(w, () => r.InsuranceCoverage = 0);
        Assert.True(paid > 0, "前提が崩れた：薬が売れていない");
        Assert.True(Math.Abs(claim - paid) <= 1e-9 * paid, $"請求 {claim:R}・払い {paid:R}");
    }

    static double Diff(World w, Action off) { double a = Claims(w); off(); return a - Claims(w); }

    [Fact]
    public void G8_教育と薬の請求は先月の支払い率に依らず_工場の材料と補助だけが割り戻される()
    {
        var (w, r) = Bare();
        Edu(w, r, 2, 0.5, 30, 4, 1000); Med(w, r, 0.4);
        r.StateSpent[(int)TreasuryCat.Welfare] = 7; r.StateSpent[(int)TreasuryCat.FactoryBuild] = 8; r.StateSpent[(int)TreasuryCat.Subsidy] = 2;
        Assert.Equal(26 + 78.6 + 10, Claims(w), 9);
        Assert.Equal(26 + 78.6 + 40, Claims(w, 4), 9);   // 先月の率 .25
    }

    // ===== 軍の燃料 =====（車両と機体の割合・届いた燃料の効きは ArmyFuelShareTests）

    static World Nation()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 4242, _ => new UtilityAgent());
        sim.StepQuarter();
        return sim.Nations.Select(n => n.World).First(w => Instruments.NameOf(w) == "フランス");
    }

    /// <summary>戦時の倍率 war・陸の予算 budget×u の盤（値段 .01 倍＝値段の門 1・市場は山積み・銃と大砲の武器庫は空）。cars＝武器庫の自動車÷目標、planes＝首都の市場の軍用機÷望む量。原油の産出は先月も今月も 0。</summary>
    static (World W, Region R, double U, double Crude) Arms(double war, double budget, bool auto = true, bool plane = true, double cars = 1.0, double planes = 2.0)
    {
        var w = Nation(); var r = w.Region;
        double u = ArmsOn(w, war, budget, auto, plane, cars, planes);
        return (w, r, u, r.Markets[Catalog.CrudeOilId].Price);
    }

    /// <summary>自動車か軍用機を発見済みに置く（値段 .01 倍・市場は山積み）。</summary>
    static void Find(World w, int good)
    {
        var r = w.Region;
        w.Discovered![Catalog.DiscoveryRowOf(good, "")] = true; r.Discovered = w.Discovered;
        Assert.Equal(1.0, Discovery.GoodGate(r, good));
    }

    static double ArmsOn(World w, double war, double budget, bool auto, bool plane, double cars = 1.0, double planes = 2.0)
    {
        var r = w.Region;
        ConsumableFillByNeedTests.Arm(r, w.Coef, war, supply: 1000.0, held: 0.0);   // 中の前提：開幕は自動車が未発見
        Assert.Equal(0.0, Discovery.GoodGate(r, Catalog.MilitaryAircraftId));
        if (auto) Find(w, Catalog.AutomobileId);
        if (plane) Find(w, Catalog.MilitaryAircraftId);
        foreach (int g in new[] { Catalog.AutomobileId, Catalog.MilitaryAircraftId, Catalog.CrudeOilId })
        {
            r.Markets[g].Price = 0.01 * Catalog.RefPrices[g] * r.PriceLevel; r.Markets[g].Stock = 1e9; r.Markets[g].LastProduced = 0;
        }
        r.Markets[Catalog.MilitaryAircraftId].Stock = planes * S * war * 0.05;
        r.ArmsStock![Catalog.AutomobileId] = cars * S * 0.02 / 0.02;   // 目標＝平時の必要 .02×S÷摩耗 .02
        foreach (var (g, rate, _) in ConsumableFillByNeedTests.Land) r.Markets[g].Stock = S * rate * 1000.0;
        double u = 0.01 * r.PriceLevel * S;
        r.MilitaryBudget = r.MilitaryBudgetCeiling = budget * u; r.NavalOrder = null;
        return u;
    }

    static double ArmyPaid(Region r) => r.StateSpent[(int)TreasuryCat.Army] - r.SoldierPayBudget;

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.5)]
    public void G6a_輜重の燃料を含めた陸の払いは予算ちょうどで越えない(double cars)
    {
        var (w, r, u, _) = Arms(3.0, 9.0, cars: cars);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.True(Math.Abs(ArmyPaid(r) - 9.0 * u) <= 1e-9 * 9.0 * u, $"陸の払い {ArmyPaid(r) / u:R}・予算 9");
        Assert.InRange(r.Markets[Catalog.CrudeOilId].LastDemand / (S * 3.0 * Motor), 0.1 * cars, cars);   // 前提：燃料も予算の中で買っている
    }

    /// <summary>全ての発見が済み・武器庫は自動車だけ・値段が参照の 2.5 倍（門 .5）・平時。予算＝基本段＋輜重の燃料＋上位＋最上位＋空軍（燃料を含む）の半分、どれも望む量の費用。空軍の燃料は、門 .5 を通して買う機体の分（.5）に原油の門 .5。</summary>
    [Fact]
    public void G6b_空軍の段まで届く予算でも陸の払いは予算ちょうどで越えない()
    {
        var w = Nation(); var r = w.Region; var c = w.Coef;
        Array.Fill(w.Discovered!, true); r.Discovered = w.Discovered;
        c.ArmsWarWearScale = 0.0; r.MilitaryScalePeace = r.MilitaryScale = S; r.MilitaryWarMultLast = 1.0; r.NavalOrder = null;
        var goods = c.MilitaryGoods.Concat(c.MilitaryQualityGoods).Concat(c.MilitaryTier3Goods).Concat(c.MilitaryAirGoods).Append(Catalog.CrudeOilId).Distinct().ToArray();
        r.ArmsStock = goods.ToDictionary(g => g, _ => 0.0); r.ArmsStock[Catalog.AutomobileId] = S * 0.02 / 0.02;
        foreach (int g in goods) { r.Markets[g].Price = 2.5 * Catalog.RefPrices[g] * r.PriceLevel; r.Markets[g].Stock = 1e9; }
        double Want(int[] gs, double[] rates, double wear) => gs.Select((g, b) => Array.IndexOf(c.FleetGoodIds, g) >= 0 ? 0.0 : 0.5 * S * rates[b] / wear * r.Markets[g].Price).Sum();
        double fuel = 0.5 * S * r.Markets[Catalog.CrudeOilId].Price;
        double budget = Want(c.MilitaryGoods, c.MilitaryRates, 1.0) + Motor * fuel + Want(c.MilitaryQualityGoods, c.MilitaryQualityRates, 0.02) + Want(c.MilitaryTier3Goods, c.MilitaryTier3Rates, 0.02)
                      + 0.5 * (Want(c.MilitaryAirGoods, c.MilitaryAirRates, 1.0) + 0.5 * Air * fuel);
        r.MilitaryBudget = budget; r.MilitaryBudgetCeiling = 1e3 * budget;
        EconomyStep.Run(r, c, 1.0, w.Bank, w);
        foreach (int g in goods) if (r.Markets[g].LastDemand > 0) Assert.Equal(1.0, r.Markets[g].LastRation.Value, 12);   // 前提：市場は足りている
        Assert.True(Math.Abs(ArmyPaid(r) - budget) <= 1e-9 * budget, $"陸の払い {ArmyPaid(r):R}・予算 {budget:R}");
        Assert.Equal((0.05 * 0.125 + 0.02 * 0.25) / 0.07, r.MilitaryAirFill, 6);   // 割り .5×門 .5＝機体も化学兵器も .25 届き、燃料は機体の分にもう 1 度原油の門 .5＝飛べる機体 .125
    }

    /// <summary>上限（必要額）・見積もり（予算÷MilitaryAffordRaw）・発注の燃料の分が、どれも手の数〈.05×車両の割合＋.045×機体の割合〉と合う。先月の原油の産出が 0 でも大きくても同じ。予算は十分＝必要を全部注文する。</summary>
    [Theory]
    [InlineData(1.0, 1.0, 1.0, 0.0)]
    [InlineData(3.0, 1.0, 1.0, 0.0)]
    [InlineData(1.0, 0.5, 1.0, 1e6)]
    [InlineData(3.0, 0.5, 1.0, 0.0)]
    [InlineData(1.0, 1.0, 0.5, 0.0)]
    [InlineData(3.0, 1.0, 0.5, 1e6)]
    [InlineData(1.0, 0.0, 0.0, 1e6)]
    [InlineData(3.0, 0.0, 0.0, 1e6)]
    public void G7_上限と見積もりと発注は車両と機体の割合で同じ燃料を数える(double war, double cars, double planes, double crudeLast)
    {
        (double Need, double Est, double Order, double Price) One(bool fuel)   // 双子＝燃料の率 0
        {
            var (w, r, u, p) = Arms(war, 1e6, cars: cars, planes: planes);
            r.Markets[Catalog.CrudeOilId].LastProduced = crudeLast;
            if (!fuel) w.Coef.MotorFuelRate = w.Coef.AirFuelRate = 0;
            double need = EconomyStep.MilitaryProcurementNeed(r, w.Coef);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return (need, 1e6 * u / r.MilitaryAffordRaw, r.Markets[Catalog.CrudeOilId].LastDemand, p);
        }
        var x = One(true); var z = One(false);
        double unit = S * war * x.Price;
        Assert.Equal(Motor * cars + Air * planes, (x.Need - z.Need) / unit, 7);
        Assert.Equal(Motor * cars, (x.Est - z.Est) / unit, 7);
        Assert.Equal(Motor * cars + Air * planes, (x.Order - z.Order) / (S * war), 7);
    }

    /// <summary>発見の前は燃料が 0：武器庫に自動車・市場に軍用機が在っても（在庫だけの盤）、燃料は自動車（輜重）と軍用機（空軍）の発見の後だけ立つ。平時・予算は十分。</summary>
    [Theory]
    [InlineData(false, false, 0.0, 0.0)]
    [InlineData(true, false, Motor, 0.0)]
    [InlineData(false, true, 0.0, Air)]
    public void G11_自動車と軍用機の発見の前は軍の燃料が0(bool auto, bool plane, double motor, double air)
    {
        (double Need, double Est, double Order, double Price) One(double budget, bool fuel)
        {
            var (w, r, u, p) = Arms(1.0, budget, auto, plane);
            if (!fuel) w.Coef.MotorFuelRate = w.Coef.AirFuelRate = 0;
            double need = EconomyStep.MilitaryProcurementNeed(r, w.Coef);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return (need, budget * u / r.MilitaryAffordRaw, r.Markets[Catalog.CrudeOilId].LastDemand, p);
        }
        var none = One(1e6, false); var rich = One(1e6, true); var poor = One(0.0, true);
        Assert.Equal(motor + air, (rich.Need - none.Need) / (S * none.Price), 7);
        Assert.Equal(motor, (rich.Est - none.Est) / (S * none.Price), 7);
        Assert.Equal(motor + air, (rich.Order - poor.Order) / S, 7);   // 予算 0 の双子との差＝軍の注文
    }

    // ===== 計器 =====

    static (string[] Head, List<string[]> Rows) Table(string name, ulong seed, Action<MultiNationSim> play)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c392ps_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables(name + "_s");
        try
        {
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new NullAgent()) { DiplomacyFrozen = true };
            Instruments.Phase(sim, seed, "open");
            try { play(sim); } finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{name}_s{seed}.tsv"));
            return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    static double D(string x) => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void G9_計器の請求の項の和は本体の和と合い_教育と薬の列が出る()
    {
        var (h, rows) = Table("fiscal", 4242, sim =>
        {
            for (int q = 0; q < 2; q++)
            {
                foreach (var n in sim.Nations)
                {
                    var w = n.World;
                    w.EducationLaw = EducationLaw.Compulsory; w.EducationSpending = 1.0; w.Policy.EducationSpendingTarget = 1.0;
                    w.SocialSecurityLaw = SocialSecurityLaw.Pension; w.SocialSecurity = 1.0; w.Policy.SocialSecurityTarget = 1.0;
                    if (q == 1)   // (2453) 自然の盤の教育の請求は丸めの残り（1e-14 台）＝2 四半期目の最初の月の請求が読む先月の産出を大きく置いて、請求を立てる（FiscalClaimCopyTests と同じ置き方）
                        foreach (var r in w.Regions) { var m = r.Markets[Catalog.EducationId]; m.LastProduced = 1e6; m.PopBought = null; }
                }
                sim.StepQuarter(); Instruments.Quarter(sim, 4242, q);
            }
        });
        int C(string n) { int i = Array.IndexOf(h, n); Assert.True(i >= 0, $"列 {n} が無い"); return i; }
        int edu = C("claimEducationPerMonth"), med = C("claimMedicineSubsidyPerMonth"), tot = C("claimTotalPerMonth"), gap = C("claimItemGapPerMonth");
        Assert.True(rows.Count > 0);
        foreach (var x in rows) Assert.True(Math.Abs(D(x[gap])) <= 1e-9 * Math.Max(1.0, D(x[tot])), $"項の和と本体の差 {x[gap]}（和 {x[tot]}）");
        Assert.True(rows.Any(x => D(x[edu]) > 1e-6 * Math.Max(1.0, D(x[tot]))) && rows.Any(x => D(x[med]) > 0), "前提が崩れた：教育の請求が差の許し幅より十分大きい行が無いか、薬の請求が 1 度も正でない");   // (2453)
    }

    /// <summary>発注の写し（armsfill_s）も燃料を割りの分母に数える。手の数：f＝.05×車両の割合×原油の参照の値段＋.02×自動車の参照の値段（未発見なら 0）、必要 N＝4.3992＋f、上乗せ X＝6.242＋2f、小銃の発注÷平時の必要＝1＋2×(9−N)÷X。</summary>
    [Theory]
    [InlineData(true, 1.0, 1e9)]
    [InlineData(true, 0.5, 1e9)]
    [InlineData(true, 1.0, 50.0)]
    [InlineData(false, 1.0, 1e9)]
    public void G10_計器の発注の写しも燃料と予算を分け合う(bool auto, double cars, double crude)
    {
        Region r = null!;
        var (h, rows) = Table("armsfill", 4242, sim =>
        {
            sim.StepQuarter();
            var w = sim.Nations.Select(n => n.World).First(x => Instruments.NameOf(x) == "フランス"); r = w.Region;
            Instruments.PriceStep(w, 1.0, 1.0, 0.0, 0.0, 0.0, early: true);   // 計器の値段の門が読む〈締めの物価〉を、発注の時の州の物価にそろえる
            ArmsOn(w, 3.0, 9.0, auto, plane: false, cars: cars); r.Markets[Catalog.CrudeOilId].Stock = crude;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            Instruments.Quarter(sim, 4242, 100);
        });
        var row = rows.Single(x => x[0] == "q100" && x[2] == "フランス");
        double f = auto ? Motor * cars * Catalog.RefPrices[Catalog.CrudeOilId] + 0.02 * Catalog.RefPrices[Catalog.AutomobileId] : 0.0, need = 4.3992 + f, extra = 6.242 + 2 * f, hand = 1 + 2 * (9 - need) / extra;
        Assert.Equal(hand, r.ArmsStock![Catalog.RifleId] / S, 4);                       // エンジン（武器庫は空から＝中身がその月の納入）
        Assert.Equal(r.ArmsStock[Catalog.RifleId] / S, D(row[Array.IndexOf(h, "rifleOrderQty")]) / S, 9);
        // (2449) 寄与の和の写しも、届いた燃料で動く車両だけを数える（原油 50 の盤は注文の一部しか届かない）
        if (crude < 1e3) Assert.InRange(r.Markets[Catalog.CrudeOilId].LastRation.Value, 0.05, 0.9);
        Assert.Equal(r.MilitaryEquipFill, D(row[Array.IndexOf(h, "fillContribQtyTotal")]) / D(row[Array.IndexOf(h, "wantQtyTotal")]), 8);
    }
}
