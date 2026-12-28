using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>役務（教育・医療・行政・上下水道・家事奉仕）の値段に上下の端が無く、買い手と作り手だけが止める事の番人。設計 D:/PoB_work/spare_1205/root1228_serviceprice.md 版 3 §7〈AI の推奨・確認待ち〉。
/// 期待値は紙の盤の手の数（需要の式と〈採算は費用で 0・費用の 1.5 倍で 1〉を逆に解いた値）で、本体の式を呼ばない。</summary>
public class ServicePriceTests
{
    /// <summary>作り手 1 つの盤：人数・1 人が作る量・費用。投入を持たない（費用は自分の手間賃だけ）。</summary>
    internal readonly record struct Maker(double Heads, double Each, double Cost);

    private static Good Real(int id)
    {
        var d = Catalog.Goods[id];
        return new Good { Id = id, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = Catalog.RefPrices[id], Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable };
    }

    private static Region Board(int good, params Maker[] makers)
    {
        var markets = new Market[Catalog.Goods.Length];
        for (int i = 0; i < markets.Length; i++) markets[i] = new Market { Price = 1.0 };
        markets[good].Price = 0.6;
        return new Region
        {
            Id = 0, Name = "テスト", Goods = [Real(good)], Markets = markets,
            Pops = [.. makers.Select((k, i) => new Pop { ClassId = 7, ClassName = "作り手" + i, IsUrban = true, Size = k.Heads })],
            Producers = [.. makers.Select((k, i) => new Producer { GoodId = good, Productivity = k.Each, Capacity = k.Heads * k.Each, MarginalCost = k.Cost, LaborPopIndex = i, OwnerPopIndex = i })],
        };
    }

    /// <summary>買い手の式 <paramref name="demand"/> と、毎月決まった量 <paramref name="made"/> しか作れない売り手で <paramref name="months"/> か月。戻り＝終わりの値段。</summary>
    private static double Settle(int good, Func<double, double> demand, double made, int months, params Maker[] makers)
    {
        var r = Board(good, makers); var m = r.Markets[good]; var c = new Coefficients();
        for (int t = 0; t < months; t++) { m.LastDemand = demand(m.Price); m.LastProduced = made; MarketFlow.StepDay(r, c, 30); }
        return m.Price;
    }

    private static double Family(double p, double most) => 100 * Math.Min(most, Math.Pow(0.6 / p, 0.8));
    private static void Near(double want, double got, double rel = 1e-3) => Assert.InRange(got, want * (1 - rel), want * (1 + rel));

    [Fact]
    public void 教師が足りない州の授業料は_家が買う量が教える量まで減る所で止まる()
        => Near(0.6 * Math.Pow(5, 1.25), Settle(Catalog.EducationId, p => Family(p, 1), 20, 120, new Maker(4, 5, 0.3)));   // 7.48 倍。帯が在れば 2.36 倍

    [Fact]
    public void 専門職へ入る人の学費の注文が在れば_授業料はその分だけ高い所で止まる()
        => Near(0.6 * Math.Pow(10, 1.25), Settle(Catalog.EducationId, p => Family(p, 1) + 10, 20, 120, new Maker(4, 5, 0.3)));   // 家が買えるのは 20−10

    [Fact]
    public void 官僚が足りない州の行政の値段は_国の予算を使い切る所で止まる()
        => Near(180.0 / 20, Settle(Catalog.AdminId, p => Math.Min(100, 180 / p), 20, 120, new Maker(4, 5, 0.3)));   // 15 倍

    [Fact]
    public void 医者が一人も居ない州の値段は_買い手のお金を1人の作る量で割った所で止まる()
        => Near(40 / 0.004, Settle(Catalog.HealthcareId, p => 40 / p, 0, 200, new Maker(0, 4, 0.36)));

    [Fact]
    public void 使用人が一人も居ない州の値段も同じ所で止まる_1人の出来は家事奉仕の出来を掛けた量()
        => Near(40 / (0.001 * 1.5 * 0.30), Settle(Catalog.DomesticServiceId, p => 40 / p, 0, 200, new Maker(0, 1.5, 0.36)));

    [Fact]
    public void 人が余る州の値段は_費用の少し上で止まる_費用を割らない()
        => Near(0.35 * 1.25, Settle(Catalog.AdminId, _ => 50, 0, 120, new Maker(20, 5, 0.35)));   // 能力 100・必要 50＝採算 0.5

    /// <summary>足りないのが材料の時に、役務の値段は上がり続けない（医者の能力 50 と、家が欲しい量が合う所）。作った量だけを読むと止まらない。</summary>
    [Fact]
    public void 医者は居るが薬が無い州の値段は_医者の数で決まる所で止まる()
        => Near(0.6 * Math.Pow(2, 1.25), Settle(Catalog.HealthcareId, p => Family(p, 1.4), 0, 200, new Maker(12.5, 4, 0.36)));

    [Fact]
    public void 教師と聖職者は別々の費用で数える()
    {   // 教師 20（費用 0.3）と聖職者 30（費用 0.75）。家が買う量 50＝2 人とも全員が教える値段 1.427（聖職者は 1.125 で全員）
        Near(0.6 * Math.Pow(2, 1.25), Settle(Catalog.EducationId, p => Family(p, 1), 0, 200, new Maker(4, 5, 0.3), new Maker(15, 2, 0.75)));
        // 買い手が 35 だけなら、聖職者は半分だけ教える：採算 0.5＝費用の 1.25 倍
        Near(0.75 * 1.25, Settle(Catalog.EducationId, _ => 35, 0, 200, new Maker(4, 5, 0.3), new Maker(15, 2, 0.75)));
    }

    /// <summary>1 日の歩＝0.48×(300−100)÷400÷30。売り手は費用が高くて出せない。</summary>
    [Fact]
    public void ひと月の歩は30日ぶんの掛け算_10日を3回でも同じ()
    {
        double One(int days, int times)
        {
            var r = Board(Catalog.AdminId, new Maker(1, 1, 1e9)); var m = r.Markets[Catalog.AdminId]; m.LastDemand = 300; m.LastProduced = 100;
            for (int i = 0; i < times; i++) MarketFlow.StepDay(r, new Coefficients(), days);
            return m.Price / 0.6;
        }
        Near(1.2700, One(30, 1), 1e-4);
        Assert.Equal(One(30, 1), One(10, 3));
    }

    /// <summary>作り手の計画（本体の式）と値段を月ごとに交互に回す。能力が必要の何倍在っても、値段は費用のすぐ上で動かず、作る量は必要に合う。
    /// 採算を月に 1 度だけ読む・釣り合う値段をまたいだまま月を終える・能力を数えない、のどれでも赤（作る量が 0 か桁違いになる）。</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(300)]
    [InlineData(3000)]
    [InlineData(1e6)]
    [InlineData(1e9)]
    public void 能力の余る上下水道は_費用のすぐ上で止まり_必要な量を作り続ける(double ratio)
    {
        const double cost = 1.374, budget = 60;
        int g = Catalog.InfrastructureId; var c = new Coefficients();
        double need = 100;
        var r = Board(g, new Maker(need * ratio, 1, cost)); var m = r.Markets[g]; var s = r.Producers[0];
        double lo = double.MaxValue, hi = 0, sold = 0, want = 0, made = 0;
        for (int t = 0; t < 600; t++)
        {
            MarketFlow.StepDay(r, c, 30);
            s.Output = EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out _);
            double d = Math.Min(need, budget / m.Price), q = Math.Min(d, m.Stock + s.Output);
            m.Stock += s.Output - q; m.LastDemand = d; m.LastProduced = s.Output;
            if (t < 480) continue;
            lo = Math.Min(lo, m.Price); hi = Math.Max(hi, m.Price); sold += q; want += d; made += s.Output;
        }
        Assert.InRange(hi / lo, 1.0, 1.05);
        Assert.InRange(hi / cost, 0.99, 1 + 0.5 / ratio + 0.001);
        Assert.InRange(sold / want, 0.9, 1.0 + 1e-9);
        Assert.InRange(made / want, 0.9, 1.1);
    }

    /// <summary>作り手の計画（本体の式）と値段を月ごとに交互に回し、計画の <paramref name="fill"/> 倍しか材料が届かない。欲しい量は 100 のまま。戻り＝終わりの 10 年の、作った量÷欲しい量・計画÷欲しい量・値段÷費用。</summary>
    private static (double Made, double Plan, double Price) ShortOfMaterial(double ratio, Func<double, double> fill)
    {
        const double cost = 1.374;
        int g = Catalog.InfrastructureId; var c = new Coefficients();
        var r = Board(g, new Maker(100 * ratio, 1, cost)); var m = r.Markets[g]; var s = r.Producers[0];
        double made = 0, plan = 0;
        for (int t = 0; t < 600; t++)
        {
            MarketFlow.StepDay(r, c, 30);
            s.Output = EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out _);
            s.LastInputFill = Math.Min(1, fill(s.Output));
            double got = s.Output * s.LastInputFill, q = Math.Min(100, m.Stock + got);
            m.Stock += got - q; m.LastDemand = 100; m.LastProduced = got;
            if (t >= 480) { made += got / 12000; plan += s.Output / 12000; }
        }
        return (made, plan, m.Price / cost);
    }

    /// <summary>材料が一部しか届かない州でも、手の空いた作り手は欲しい量まで計画する＝作る量は届きの割合だけ減る。届きを売り手の側で読まないと、計画も届きの割合で縮んで 2 乗へ落ちる（届き 0.4 で 0.18）。
    /// 1.1 は在庫の無い月の計画の上乗せ。値段は採算が満ちる 1.5 倍を超えない。</summary>
    [Theory]
    [InlineData(2, 0.8)]
    [InlineData(2, 0.6)]
    [InlineData(300, 0.8)]
    [InlineData(300, 0.4)]
    [InlineData(300, 0.2)]
    [InlineData(6000, 0.4)]
    public void 材料が一部しか届かない州の作る量は_届きの割合だけ減る_2乗では減らない(double ratio, double fill)
    {
        var (made, plan, price) = ShortOfMaterial(ratio, _ => fill);
        Near(1.1, plan, 0.01);
        Near(1.1 * fill, made, 0.01);
        Near(1 + 0.5 / (ratio * fill), price, 1e-3);
    }

    /// <summary>手の数が足りない時：能力 200 の全員が計画し（採算が満ちる費用の 1.5 倍）、届いた 4 割だけ作る。値段はそこから上がらない＝足りないのは材料。</summary>
    [Fact]
    public void 材料の不足を手の空きで埋め切れない州の値段は_採算が満ちる所で止まる()
    {
        var (made, _, price) = ShortOfMaterial(2, _ => 0.4);
        Near(1.5, price, 1e-6);
        Near(2 * 0.4 * 0.4 * 1.1, made, 0.01);
    }

    /// <summary>届く材料の量が決まっている盤（毎月 40 だけ）：作る量は 40、計画は欲しい量の 1.1 倍のまま。注文が届きの悪さにつられて膨らみ続ける事も無い。</summary>
    [Fact]
    public void 材料の量が決まっている州では_注文は膨らまず_届いた分を全部作る()
    {
        var (made, plan, _) = ShortOfMaterial(3000, planned => 40 / Math.Max(planned, 1e-9));
        Near(0.40, made, 0.01);
        Near(1.1, plan, 0.05);
    }

    /// <summary>在庫が欲しい量以上に残る間は値段は動かず、尽きたら上がる（先月の供給は、作った量だけでなく在庫も数える）。</summary>
    [Fact]
    public void 在庫が残る間は値段が動かず_尽きたら上がる()
    {
        int g = Catalog.InfrastructureId; const double cost = 1.374; var c = new Coefficients();
        var r = Board(g, new Maker(1000, 1, cost)); var m = r.Markets[g];
        m.Price = 0.5 * cost; m.Stock = 200; m.LastDemand = 100; m.LastProduced = 0;
        for (int t = 0; t < 2; t++) { MarketFlow.StepDay(r, c, 30); Assert.Equal(0.5 * cost, m.Price); m.Stock -= 100; }
        MarketFlow.StepDay(r, c, 30);
        Assert.InRange(m.Price, 0.5 * cost * 1.5, cost * 1.1);
    }

    /// <summary>国が買う役務の値段がどれほど低くても、予算が在れば必要の全量を買う。小さい見積を 0 に落とすと、需要 0・産出 0 の市場は歩が飛ばすので、値段が底で止まったまま戻らない。</summary>
    [Theory]
    [InlineData(0.1, 1e-8)]
    [InlineData(1.0, 1e-10)]
    [InlineData(100, 1e-8)]
    public void 値段が底まで落ちた小さな州の国の買いは_予算が戻れば値段も戻る(double need, double start)
    {
        int g = Catalog.InfrastructureId; var c = new Coefficients();
        var r = Board(g, new Maker(1000, 1, 1.0)); var m = r.Markets[g]; var s = r.Producers[0]; m.Price = start;
        for (int t = 0; t < 60; t++)
        {
            m.LastDemand = EconomyStep.StateProcureWant(need, m.Price, 1.0, 1000, out _); m.LastProduced = s.Output;
            MarketFlow.StepDay(r, c, 30);
            s.Output = EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out _);
        }
        Assert.InRange(m.Price, 1.0, 1.51);
    }

    /// <summary>値段の歩が読む費用は、作り手の計画と同じく、遅れて動く物価を掛けた自分の手間賃。国を渡し忘れると費用がずれ、能力の余る作り手の計画が必要の何倍かになるか 0 になる。シミュレーションの日の歩を通して確かめる。</summary>
    [Fact]
    public void 物価が動いた国でも_能力の余る役務の計画は必要の量に合う()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent()); var w = sim.World;
        sim.Run(2);
        for (int d = 0; d < 29; d++) sim.StepDay();
        w.CostPriceLevel = 1.3 * w.PriceLevel;
        int g = Catalog.InfrastructureId;
        foreach (var r in w.Regions)
        {   // 値段が釣り合う所から始める：費用のすぐ上・在庫と先月の産出は無し・能力は必要の 50 倍
            var m = r.Markets[g]; m.LastDemand = 100; m.LastProduced = 0; m.Stock = 0; m.Price = 0;
            foreach (var s in r.Producers) if (s.GoodId == g) { s.Capacity = 5000; s.LastInputFill = 1; m.Price = 1.01 * (s.MarginalCost * w.CostPriceLevel + s.Inputs.Sum(x => x.QtyPerOutput * r.Markets[x.GoodId].Price)); }
        }
        sim.StepDayOpen(); sim.StepDayDaily();   // 月の末日＝値段の歩まで。締めは回さない
        int seen = 0;
        foreach (var r in w.Regions)
        {
            var makers = r.Producers.Where(s => s.GoodId == g && s.LaborPopIndex >= 0).ToList(); if (makers.Count != 1) continue;
            var k = makers[0]; double cost = k.MarginalCost * w.CostPriceLevel + k.Inputs.Sum(x => x.QtyPerOutput * r.Markets[x.GoodId].Price);
            double plan = 5000 * Math.Clamp((r.Markets[g].Price - cost) / (0.5 * cost), 0, 1);
            Near(100, plan, 1e-6); seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：上下水道の作り手の在る州が無い");
    }

    /// <summary>材料の値段が同じ月に動いても、値段が読む費用は、作り手の計画が読む費用と同じ（役務は投入の財の後に回す）。ずれると、能力の余る作り手の計画が必要の何十倍か 0 になる。</summary>
    [Fact]
    public void 役務の値段は_投入の値段が動いた後の費用で決まる()
    {
        int g = Catalog.HealthcareId, drug = Enumerable.Range(0, Catalog.Goods.Length).First(i => i > g && Catalog.Goods[i].Tier != GoodTier.Service);   // 番号が役務より後の財＝並び順だけでは後に動く
        var r = Board(g, new Maker(1000, 100, 0.1)); var c = new Coefficients();
        r.Goods = [Real(g), Real(drug)]; r.LiveDirty = true;
        r.Producers[0].Inputs = [new Input(drug, 1.0)];
        var m = r.Markets[g]; var x = r.Markets[drug];
        x.Price = Catalog.RefPrices[drug]; x.LastDemand = 300; x.LastProduced = 100;
        double before = x.Price;
        m.LastDemand = 100;
        for (int t = 0; t < 24; t++) MarketFlow.StepDay(r, c, 30);
        Assert.True(x.Price > before * 1.2, "前提が崩れた：投入の値段が動いていない");
        x.LastDemand = 200; double then = x.Price;
        MarketFlow.StepDay(r, c, 30);
        Assert.NotEqual(then, x.Price);
        double cost = 0.1 + x.Price;
        Near(100, 1e5 * (m.Price - cost) / (0.5 * cost), 1e-6);   // 計画＝能力×採算＝必要の量
    }

    /// <summary>1 年売れなかった役務も、買い手が戻れば値段が戻る（錠にならない）。作った量はそのまま残る盤。</summary>
    [Fact]
    public void 買い手の居ない1年の後も_値段は戻る()
    {
        var r = Board(Catalog.AdminId, new Maker(10, 5, 0.35)); var m = r.Markets[Catalog.AdminId]; var c = new Coefficients();
        m.LastDemand = 0; m.LastProduced = 50;
        for (int i = 0; i < 12; i++) MarketFlow.StepDay(r, c, 30);
        Assert.InRange(m.Price, 1e-6, 0.01);
        m.LastDemand = 100; m.LastProduced = 0;
        for (int i = 0; i < 14; i++) MarketFlow.StepDay(r, c, 30);
        Assert.True(m.Price > 0.6, $"参照まで戻らない（{m.Price}）");
    }

    /// <summary>労働の帯はまだ残す（工場は払えない分まで労働を買うので、端を外すと値段が止まらない）。</summary>
    [Theory]
    [InlineData(Catalog.LaborId)]
    [InlineData(Catalog.AdvLaborId)]
    [InlineData(Catalog.FarmLaborId)]
    public void 労働の3つの財は_参照の3倍の帯の中に残る(int good)
    {
        double p = Settle(good, _ => 100, 1, 120, new Maker(1, 1, 0.1)) / Catalog.RefPrices[good];
        Assert.InRange(p, 2.0, 3.0);
    }

    /// <summary>国が払う授業：買える量は予算÷値段まで。値段は〈予算÷教える量〉で止まり、払いは予算を超えない。予算を外すと上がり続ける。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.5)]   // 払える率 0.5 の月：払う割合と予算が 1 度ずつ半分になる
    public void 国が払う学校の授業料は_予算を使い切る所で止まる(double payRate)
    {
        int g = Catalog.EducationId; var c = new Coefficients();
        var r = Board(g, new Maker(2, 5, 0.3));
        r.Pops.Add(new Pop { ClassId = PopClass.Worker, ClassName = "工場労働者", IsUrban = true, Size = 5000 });
        var m = r.Markets[g];
        double paid = 0, budget = 60 * payRate;
        for (int t = 0; t < 240; t++)
        {
            r.CompulsoryEduFunding = payRate; r.EduBudget = budget;
            EconomyStep.Run(r, c);
            paid = r.StateSpent[(int)TreasuryCat.Education];
            Assert.True(paid <= budget * (1 + 1e-9), $"{t} か月目の払い {paid} が予算 {budget} を超えた");
            MarketFlow.StepDay(r, c, 30);
        }
        Assert.True(m.LastProduced > 1, $"前提が崩れた：教師が教えていない（{m.LastProduced}）");
        Near(budget, paid, 0.01);
        Near(budget / m.LastProduced, m.Price, 0.01);
    }

    /// <summary>予算の元は〈利子・行政の請求・装備の請求を引いた残りの歳入〉だけ。国庫の溜まりを読むと、溜まりの厚い国で上の端が歳入の何倍にも開く。</summary>
    [Fact]
    public void 学校の国費は残った歳入を人口で分け_国庫の溜まりを読まない()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent());
        var w = sim.World;
        w.EducationLaw = EducationLaw.Religious; w.Policy.EducationLaw = EducationLaw.Religious; w.EducationSpending = 0.6; w.Policy.EducationSpendingTarget = 0.6;
        sim.Run(2);
        void Month(double left) { w.FiscalCapacityPerMonth = new MoneyPerMonth(left); for (int d = 0; d < 30; d++) sim.StepDay(); }
        w.SetTreasuryRaw(1e4); sim.RebaselineInvariants();
        Month(0);
        Assert.All(w.Regions, r => Assert.Equal(0.0, r.EduBudget));
        Assert.All(w.Regions, r => Assert.Equal(0.0, r.StateSpent[(int)TreasuryCat.Education]));
        Assert.Contains(w.Regions, r => r.CompulsoryEduFunding > 0);   // 前提：払う割合は立っている
        double all = w.TotalPopulation;
        Month(100);
        foreach (var r in w.Regions)
        {
            Near(r.CompulsoryEduFunding * 100 * r.SumPopulation() / all, r.EduBudget, 0.01);
            Assert.True(r.StateSpent[(int)TreasuryCat.Education] <= r.EduBudget * (1 + 1e-9));
        }
    }

    /// <summary>払い切れない月は、予算も払える率で縮む（掛け忘れると、請求を切った月も満額で買う）。</summary>
    [Fact]
    public void 払い切れない月の学校の国費は_払える率で縮む()
    {
        var cfg = OpeningFixture.Named("フランス"); cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;   // 開幕の国債と利払いを持つ盤（TreasuryLedgerTests と同じ）
        var sim = new Simulation(cfg.ToScenario(19), new NullAgent());
        var w = sim.World;
        w.EducationLaw = EducationLaw.Religious; w.Policy.EducationLaw = EducationLaw.Religious; w.EducationSpending = 0.6; w.Policy.EducationSpendingTarget = 0.6;
        sim.Run(4); sim.StepDay();
        // 国庫を空にし、行政の請求を歳入より大きくし、借入と切り下げを閉じる＝払い切れない月
        World.Transfer((w, null), (w, [w.Regions[0].Pops[0]], [1.0]), w.Treasury.Value + 3 * Math.Max(1.0, w.LastRevenuePerMonth.Value), TreasuryCat.OtherOut);
        w.AdminSpending = 3.0; w.BorrowCooldownMonths = 1;
        for (int d = 0; d < 28; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();
        w.Convertibility = 1.0; w.FiscalCapacityPerMonth = new MoneyPerMonth(100);
        double all = w.TotalPopulation;
        sim.StepDayClose(); w.FlushLog();
        double rate = w.FiscalFundingRatio.Value;
        Assert.InRange(rate, 0.01, 0.95);   // 前提：払い切れない月
        Assert.Contains(w.Regions, r => r.EduBudget > 0);
        foreach (var r in w.Regions) if (r.CompulsoryEduFunding > 0) Near(r.CompulsoryEduFunding * 100 * r.SumPopulation() / all, r.EduBudget, 0.01);   // CompulsoryEduFunding は払える率を掛けた後の値
    }

    /// <summary>値段が基準の 100 万倍の州が在っても、金は湧かず消えず（保存の検査はシミュレーションが毎日する）、数でない値は出ない。</summary>
    [Fact]
    public void 桁外れの値段の月も_払いと受け取りは合い_数でない値は出ない()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent());
        var w = sim.World; sim.Run(1);
        int[] all = [Catalog.EducationId, Catalog.HealthcareId, Catalog.AdminId, Catalog.InfrastructureId, Catalog.DomesticServiceId];
        foreach (var r in w.Regions) foreach (int g in all) r.Markets[g].Price *= 1e6;
        double held = (w.BaseMoney - w.CumulativeTradeFlow - w.CumulativeGoldMinted - w.CumulativeFiatIssued).Value;
        for (int d = 0; d < 30; d++) sim.StepDay();
        double now = (w.BaseMoney - w.CumulativeTradeFlow - w.CumulativeGoldMinted - w.CumulativeFiatIssued).Value;
        Assert.InRange(now - held, -1e-4, 1e-4);
        foreach (var r in w.Regions) foreach (var m in r.Markets) Assert.True(double.IsFinite(m.Price) && m.Price > 0 && double.IsFinite(m.LastDemand));
        foreach (var p in w.AllPops()) Assert.True(double.IsFinite(p.Savings.Value));
    }
}
