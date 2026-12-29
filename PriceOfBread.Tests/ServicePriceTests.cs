using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>役務（教育・医療・行政・上下水道・家事奉仕）の値段に上下の端が無く、買い手と作り手だけが止める事の番人。設計 D:/PoB_work/spare_1205/root1228_serviceprice.md 版 3 §7〈AI の推奨・確認待ち〉。
/// 期待値は紙の盤の手の数（需要の式と〈採算は費用で 0・費用の 1.5 倍で 1〉を逆に解いた値）で、本体の式を呼ばない。</summary>
public class ServicePriceTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public ServicePriceTests(Xunit.Abstractions.ITestOutputHelper o) { _out = o; }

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
            Producers = [.. makers.Select((k, i) => new Producer { GoodId = good, Productivity = k.Each, Capacity = k.Heads * k.Each, MarginalCost = k.Cost, LaborPopIndex = i, OwnerPopIndex = i, BuysLabor = good == Catalog.InfrastructureId })]   // 水道局だけは人を市場で買う工場,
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

    /// <summary>計算量の台帳：役務の 1 日ずつの歩は、役務と労働の行に数える（財の行は 1 日の単価が違う）。</summary>
    [Fact]
    public void 役務の日ごとの歩は_財の行でなく役務と労働の行に数える()
    {
        var r = Board(Catalog.AdminId, new Maker(1, 1, 1e9)); var m = r.Markets[Catalog.AdminId]; m.LastDemand = 300; m.LastProduced = 100;
        var cost = new long[CostLedger.Count];
        MarketFlow.StepDay(r, new Coefficients(), 30, cost);
        Assert.Equal(30, cost[CostLedger.PriceDailyRunsSvc]);
        Assert.Equal(0, cost[CostLedger.PriceDailyRuns]);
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
            double d = Math.Min(need, budget / m.Price), q = Math.Min(d, s.Output);
            m.LastDemand = d; m.LastProduced = s.Output;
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
            double got = s.Output * s.LastInputFill;   // 残った水は翌月に売れない
            m.LastDemand = 100; m.LastProduced = got;
            if (t >= 480) { made += got / 12000; plan += s.Output / 12000; }
        }
        return (made, plan, m.Price / cost);
    }

    /// <summary>材料が一部しか届かない州でも、手の空いた作り手は欲しい量まで計画する＝作る量は届きの割合だけ減る。届きを売り手の側で読まないと、計画も届きの割合で縮んで 2 乗へ落ちる（届き 0.4 で 0.18）。計画は注文の量ちょうどで、
    /// 届かない分を多めに計画して埋める事はしない。値段は採算が満ちる 1.5 倍を超えない。</summary>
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
        Near(1, plan, 1e-6);
        Near(fill, made, 1e-6);
        Near(1 + 0.5 / (ratio * fill), price, 1e-3);
    }

    /// <summary>手の数が足りない時：能力 200 の全員が計画し（採算が満ちる費用の 1.5 倍）、届いた 4 割だけ作る。値段はそこから上がらない＝足りないのは材料。</summary>
    [Fact]
    public void 材料の不足を手の空きで埋め切れない州の値段は_採算が満ちる所で止まる()
    {
        var (made, _, price) = ShortOfMaterial(2, _ => 0.4);
        Near(1.5, price, 1e-6);
        Near(2 * 0.4 * 0.4, made, 1e-3);
    }

    /// <summary>届く材料の量が決まっている盤（毎月 40 だけ）：作る量は 40、計画は欲しい量のまま。注文が届きの悪さにつられて膨らみ続ける事も無い。</summary>
    [Fact]
    public void 材料の量が決まっている州では_注文は膨らまず_届いた分を全部作る()
    {
        var (made, plan, _) = ShortOfMaterial(3000, planned => 40 / Math.Max(planned, 1e-9));
        Near(0.40, made, 0.01);
        Near(1, plan, 1e-6);
    }

    /// <summary>水道局の 1 か月（盤の決まりを 1 か所に）：値段の歩→計画→材料の注文→届いた分だけ作る→国が買う。残った水は消える。<paramref name="Order"/>＝国の注文・<paramref name="Asked"/>＝何単位分の材料を注文したか（計画と、止まった時の再開の分）。</summary>
    private readonly record struct Month(double PriceOverCost, double LastOrder, double Order, double Plan, double Asked, double Sold);

    private static List<Month> Water(double ratio, int months, Func<int, double> cost, Func<int, double> need, Func<int, double> fill, Func<int, double>? budget = null)
    {
        int g = Catalog.InfrastructureId; var c = new Coefficients(); var log = new List<Month>();
        var r = Board(g, new Maker(100 * ratio, 1, cost(0))); var m = r.Markets[g]; var s = r.Producers[0];
        m.Price = cost(0) * (1 + 0.5 / ratio); m.LastDemand = m.LastProduced = s.Output = need(0); s.LastInputFill = 1;
        for (int t = 0; t < months; t++)
        {
            s.MarginalCost = cost(t);
            MarketFlow.StepDay(r, c, 30);
            double last = m.LastDemand;
            s.Output = EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out double profit);
            s.DesiredOutput = EconomyStep.WantedOutput(s, r, profit);
            double asked = s.Output + Math.Max(0, c.ReignitionDemandFrac.Value * s.DesiredOutput - s.Output);
            s.LastInputFill = asked > 0 ? fill(t) : 1;
            double order = Math.Min(need(t), (budget?.Invoke(t) ?? 1e18) / m.Price), made = s.Output * s.LastInputFill;
            log.Add(new(m.Price / cost(t), last, order, s.Output, asked, Math.Min(order, made)));
            m.LastDemand = order; m.LastProduced = made;
        }
        return log;
    }

    /// <summary>材料が急に安くなった月：値段は 1 か月に 38% しか下がらないので、能力の余る水道局は全員で作れば儲かる。それでも国が注文した量しか作らず、材料もその分しか注文しない＝値段は費用で止まる。
    /// 作った量と注文がちょうど同じ月は、最後の 1 日の歩（1.6%）の分だけ費用の下で止まりうる＝その次の月の計画が 1 か月だけ 85% になる。それより下へは落ちない（注文を見ない計画では費用の 1 万分の 1 まで落ちる）。</summary>
    [Theory]
    [InlineData(300)]
    [InlineData(3000)]
    public void 費用が5分の1へ落ちても_水道局は国の注文より多く計画せず_値段は費用で止まる(double ratio)
    {
        var log = Water(ratio, 120, t => t < 12 ? 1.0 : 0.2, _ => 100, _ => 1);
        Assert.All(log, x => Assert.True(x.Plan <= x.LastOrder * (1 + 1e-9), $"計画 {x.Plan} が先月の注文 {x.LastOrder} を超えた"));
        Assert.All(log, x => Assert.True(x.Asked <= x.LastOrder * (1 + 1e-9), $"材料の注文 {x.Asked} が先月の注文 {x.LastOrder} を超えた"));
        Assert.True(log.Min(x => x.PriceOverCost) > 1 - 0.016, $"値段が費用を割った（{log.Min(x => x.PriceOverCost)}）");
        Assert.True(log[12].PriceOverCost > 2, "前提が崩れた：値段が費用の上に取り残されていない");
        Near(1, log[^1].PriceOverCost, 0.01);
        Assert.All(log, x => Assert.InRange(x.Sold, 85 - 1e-6, 100 + 1e-6));
        Assert.All(log.Skip(24), x => Near(100, x.Sold, 1e-3));
    }

    /// <summary>工場 5 つ（製品 1 に労働力 .5・技師 .02）と水道局（労働力 .5・技師 .2・能力は国の注文の 150 倍）が同じ技師を買う 1 州を、本体の 1 か月（EconomyStep.Run）と値段の歩で回す。動く値段は水だけ＝ほかは据え置き、工場の品は毎月よその州が全部買う。
    /// 60 か月目に水の費用が 2.6 から 1.0 へ落ちる（値段は 1 か月に 38% までしか下がらない＝水道局は全員で作れば儲かる月。1.6 への落ちは 1 か月で追いつくので、何も試さない）。<paramref name="left"/>＝その月に残っていた水（国の注文の何か月分か）。
    /// 注文を見ずに計画すると、水道局が技師を全部取り、ほかの工場が一斉に止まって、工場労働者が失業する（設計 D:/PoB_work/spare_1205/root1229_watersurge.md §1・§5〈AI の推奨・確認待ち〉）。
    /// ⚠突然変異 3 つを 1 つずつ入れて回した：計画を注文で切らない→届き .22・作った量 .22 倍・失業 .68・計画 23 倍（2 行とも赤）／作りたい量を注文で切らない→届き .71・作った量 .71 倍（2 行とも赤）／水の傷みを月 .005 へ戻す→残り水 5 か月分の行が、残り 5.0 か月分・作った水 .51 倍で赤（残り水 0 の行は緑のまま）。</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void 水の費用が急に落ちても_同じ州の工場は技師を取られず_作り続ける(double left)
    {
        const int g = Catalog.InfrastructureId, L = Catalog.LaborId, A = Catalog.AdvLaborId, shock = 60;
        int[] made = [Catalog.LumberId, Catalog.FurnitureId, Catalog.ClothingId, Catalog.CementId, Catalog.SteelId];
        static Pop P(int cls, string name, double n) => new() { ClassId = cls, ClassName = name, IsUrban = true, Size = n, Savings = new MoneyStock(1e9) };
        var c = new Coefficients();
        var markets = Enumerable.Range(0, Catalog.Goods.Length).Select(_ => new Market { Price = 1.0, TargetStock = 1 }).ToArray();
        foreach (int f in made) { markets[f].Price = 10; markets[f].LastDemand = 100; }
        var works = new Producer { GoodId = g, RecipeName = "水道局", BuysLabor = true, LaborPopIndex = 0, OwnerPopIndex = 2, Inputs = [new Input(L, 0.5), new Input(A, 0.2)] };
        Pop[] pops = [P(2, "労働者", 340), P(4, "技師", 10), .. made.Select((_, i) => P(3, "資本家" + i, 10))];
        double order = c.InfraNeedPerUrban * pops.Sum(p => p.Size);
        works.Productivity = 150 * order / pops[0].Size;
        var hands = new Producer { GoodId = L, Productivity = 1, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, Output = 340 };
        var engineers = new Producer { GoodId = A, Productivity = 5, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, Output = 15 };
        var factories = made.Select((f, i) => new Producer { GoodId = f, Productivity = 10, MarginalCost = 0.1, LaborPopIndex = 2 + i, OwnerPopIndex = 2 + i, Output = 100, Inputs = [new Input(L, 0.5), new Input(A, 0.02)] }).ToArray();
        var r = new Region
        {
            Id = 0, Name = "盤", Discovered = [.. Enumerable.Repeat(true, 4096)], Markets = markets, Pops = [.. pops], Producers = [hands, engineers, .. factories, works], InfraBudget = 1e9,
            Goods = [.. made.Append(L).Append(A).Append(g).Select(id => { var x = Real(id); x.BaseNeed = 0; return x; })],
        };
        var all = r.Goods;
        double hold = 0.5 * 1.0 + 0.2 * 1.0; var m = markets[g];
        works.Output = m.LastDemand = m.LastProduced = order; m.Price = 2.6;
        double Need() => 0.2 * order + 0.02 * factories.Sum(s => s.Output);
        double Shops() => made.Sum(f => markets[f].LastProduced);
        double before = 0, fill = 1, shops = 1, jobless = 0, over = 0, water = 1, stock = 0;
        for (int t = 0; t < shock + 12; t++)
        {
            if (t == 36) engineers.Productivity *= 1.2 * Need() / markets[A].LastProduced;   // 技師を足りの 1.2 倍へ
            if (t == shock)
            {
                before = Shops(); m.Stock += left * order;
                Assert.InRange(markets[A].LastProduced / Need(), 1.1, 1.3);   // 前提：技師は足りの 1.2 倍前後
                Assert.InRange(works.Capacity / m.LastDemand, 140, 160);
                Assert.InRange(pops[0].UnemploymentRate.Value, 0, 0.3); Assert.Equal(1, markets[A].LastRation.Value, 9); Near(order, m.LastSold, 0.02);
            }
            works.MarginalCost = (t < shock ? 2.6 : 1.0) - hold;
            r.Goods = [all[^1]]; r.LiveDirty = true; MarketFlow.StepDay(r, c, 30); r.Goods = all; r.LiveDirty = true;   // 値段の歩は水だけ
            if (t == shock && left == 0) Assert.True(m.Price > 1.5 * 1.0, "前提が崩れた：値段が費用の上に取り残されていない");
            double last = m.LastDemand;
            EconomyStep.Run(r, c);
            if (t >= shock)
            {
                fill = Math.Min(fill, markets[A].LastRation.Value); shops = Math.Min(shops, Shops() / before); jobless = Math.Max(jobless, pops[0].UnemploymentRate.Value);
                over = Math.Max(over, works.Output / last); if (t > shock + 2) water = Math.Min(water, m.LastProduced / order); stock = Math.Max(stock, m.Stock / order);
            }
            foreach (int f in made) { markets[f].Stock = 0; markets[f].LastDemand = 100; }
        }
        string log = $"技師の届き {fill:F3}・工場の作った量 {shops:F3} 倍・失業 {jobless:F3}・計画÷先月の注文 {over:F3}・作った水÷注文 {water:F3}・残った水 {stock:F3} か月分";
        _out.WriteLine($"[記録] 工場 5 つと水道局（残り水 {left} か月分）：{log}");
        Assert.True(fill >= 0.8 && shops >= 0.75 && jobless <= 0.5 && over <= 5 && water >= 0.85 && stock <= 1, log);   // 今の本体は 1.000・1.000 倍・.059・1.000・1.000・0
    }

    /// <summary>止まっている水道局の再開の注文も、国の注文の 3% まで（能力の 3% なら、能力 3,000 倍で必要の 90 倍の鋼を注文する）。材料が届いた次の月には、注文の全量へ戻る。</summary>
    [Fact]
    public void 材料が全く届かない間の再開の注文は国の注文の3分まで_届けばすぐ戻る()
    {
        var log = Water(3000, 80, _ => 1.0, _ => 100, t => t is >= 12 and < 60 ? 0 : 1);
        Near(3, log[59].Asked, 1e-6);
        Assert.Equal(0, log[59].Sold);
        Assert.True(log[60].Sold > 0 || log[60].Asked > 0);
        Near(100, log[62].Sold, 1e-3);
    }

    /// <summary>費用が 5 倍に上がった月：値段が追いつくまで採算は無いが、作る量は月 15% ずつしか減らない＝いちばん悪い月でも注文の 2 割近くは届く（0.85 の 10 乗）。すぐ止める形なら 0 の月が出て赤。</summary>
    [Fact]
    public void 費用が5倍に上がっても_水は止まらず_10か月で戻る()
    {
        var log = Water(300, 60, t => t < 12 ? 1.0 : 5.0, _ => 100, _ => 1);
        Assert.True(log.Min(x => x.PriceOverCost) < 0.5, "前提が崩れた：値段が費用を割る月が無い");
        Assert.True(log.Min(x => x.Sold) > 100 * Math.Pow(0.85, 10) * (1 - 1e-9), $"水が止まった（{log.Min(x => x.Sold)}）");
        Assert.All(log.Skip(22), x => Assert.True(x.Sold >= 90));
    }

    /// <summary>国の予算が月 15% ずつ痩せて（黒字 0 の国の予算の動き・基線で最も多い）1 年途切れ、戻る。痩せる間も値段は費用の 0.8 倍を割らず、注文が 0 の間は何も作らない。戻って 2 か月で計画は注文の全量に届く。
    /// 1 か月で届かないのは、途切れた月に作った水が売れずに値段が 38% 下がったため。上がりを月 15% ずつに戻すと、半年経っても注文に届かず赤。</summary>
    [Fact]
    public void 予算が痩せて途切れた後_戻って2か月で計画は注文の全量に届く()
    {
        const double full = 120;
        var log = Water(300, 72, _ => 1.0, _ => 100, _ => 1, t => t < 12 || t >= 48 ? full : t < 36 ? full * Math.Pow(0.85, t - 11) : 0);
        Assert.InRange(log[35].Order, 1e-9, 10);   // 前提：痩せ切っている
        Assert.True(log.Take(36).Min(x => x.PriceOverCost) > 0.8, $"痩せる間に値段が費用を割り込んだ（{log.Take(36).Min(x => x.PriceOverCost)}）");
        Assert.All(log.Skip(36).Take(12), x => Assert.Equal(0, x.Order));
        Assert.All(log.Skip(37).Take(11), x => Assert.Equal(0, x.Plan));
        Assert.True(log[48].Order > 50, "前提が崩れた：戻った月に注文が立っていない");
        Near(log[50].LastOrder, log[50].Plan, 1e-6);
        Assert.All(log.Skip(52), x => Near(100, x.Sold, 1e-3));
    }

    /// <summary>都市が 5 倍に育った月の次の月に、計画は新しい注文の全量に届く。5 分の 1 へ縮んだ月の次の月に、計画は新しい注文まで下がる。</summary>
    [Theory]
    [InlineData(5.0)]
    [InlineData(0.2)]
    public void 注文が変わった次の月に_計画は新しい注文と同じ(double k)
    {
        var log = Water(300, 40, _ => 1.0, t => t < 12 ? 100 : 100 * k, _ => 1);
        Near(100 * k, log[13].Plan, 1e-6);
        Near(100, log[11].Plan, 1e-6);
    }

    /// <summary>注文までしか計画しないのは水道局だけ。教師（自分が働く）と発電所（役務でない）は、欲しい量が能力より桁違いに小さくても、計画は能力×届き×採算×在庫の調整へ月 15% ずつ寄る。</summary>
    [Fact]
    public void 教師と発電所の計画は_注文で止まらない()
    {
        var c = new Coefficients();
        foreach (var (good, buys) in new[] { (Catalog.EducationId, false), (Catalog.HealthcareId, false), (Catalog.AdminId, false), (Catalog.DomesticServiceId, false), (Catalog.ElectricityId, true) })
        {
            var r = Board(good, new Maker(1000, 1, 0.3)); var s = r.Producers[0]; s.BuysLabor = buys; var m = r.Markets[good];
            m.Price = 10; m.LastDemand = 1; s.LastInputFill = 0.8; s.Output = 100;
            Assert.False(EconomyStep.MakesToOrder(s));
            Assert.Equal(100 + c.SupplyAdjustSpeed * (1000 * 0.8 - 100), EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out double profit), 9);
            Assert.Equal(1000, EconomyStep.WantedOutput(s, r, profit), 9);
        }
        int regions = 0;   // 全ての国の全ての州で、当たる作り手は水道局 1 つだけ（2 つ在れば、それぞれが注文の全量を計画する）
        foreach (var n in new MultiNationSim(WorldData.Nations(), 1789UL) { DiplomacyFrozen = true }.Nations)
            foreach (var r in n.World.Regions)
            {
                var all = r.Producers.Where(EconomyStep.MakesToOrder).Select(p => p.RecipeName).ToArray();
                Assert.True(all.Length <= 1 && all.All(x => x == "水道局"), $"{r.Name}：{string.Join("・", all)}"); regions += all.Length;
            }
        Assert.True(regions > 300, $"前提が崩れた：水道局の在る州が {regions}");
    }

    /// <summary>本体の 1 か月を通す：残っていた水は消え（翌月へ持ち越さない）、計画も作りたい量も先月の国の注文まで。能力はその何倍も在る。</summary>
    [Fact]
    public void 本体の1か月でも_残った水は消え_計画は先月の注文まで()
    {
        int g = Catalog.InfrastructureId; var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent()); var w = sim.World; sim.Run(2);
        int seen = 0;
        foreach (var r in w.Regions)
        {
            var s = r.Producers.FirstOrDefault(p => p.GoodId == g); if (s is null) continue;
            var m = r.Markets[g]; m.Price = 100 * (s.MarginalCost * w.CostPriceLevel + s.Inputs.Sum(x => x.QtyPerOutput * r.Markets[x.GoodId].Price));
            m.LastDemand = 0.01; m.Stock = 500; s.LastInputFill = 1; s.Output = 7;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            if (!(s.Capacity > 1)) continue;
            Assert.Equal(0.01, s.Output, 12);
            Assert.Equal(0.01, s.DesiredOutput, 12);
            Assert.InRange(m.Stock, 0, 0.01);
            seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：能力の余る水道局が無い");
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
