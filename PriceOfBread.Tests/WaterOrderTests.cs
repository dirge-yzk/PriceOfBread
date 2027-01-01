using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>水道局は国の先月の注文の分までしか計画せず、残った水は翌月へ持ち越さない（線 fx/waterorder・設計 root0102_waterorder 版 2・事前登録 measurements/fx_waterorder_20270101_prereg.txt の W1〜W8・〈AI の推奨・確認待ち〉）。
/// 値段の歩は線 fx/waterprice（measurements/fx_waterprice_20270102_prereg.txt）で替わった＝W3c・W4・W4b・W4c の期待はその後の規則（値段は〈能力×採算＝注文〉で止まる・計画は注文×先月の届き）の数。
/// 期待は盤に置いた手の数（必要 100・能力はその何倍か・月 15% の追従）。壊しの表＝scripts/instruments/fxwaterorder/mut_waterorder.py。</summary>
public class WaterOrderTests
{
    private const int Water = Catalog.InfrastructureId;
    private static void Near(double want, double got, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * Math.Abs(want), $"期待 {want:G17}・実 {got:G17}");

    /// <summary>1 つの作り手だけの州。<paramref name="hires"/>＝人を市場で雇う作り手（水道局・工場）。</summary>
    private static Region Board(int good, double capacity, double cost, double price, bool hires)
    {
        var markets = new Market[Catalog.Goods.Length];
        for (int i = 0; i < markets.Length; i++) markets[i] = new Market { Price = 1.0 };
        markets[good].Price = price;
        var d = Catalog.Goods[good];
        return new Region
        {
            Id = 0, Name = "盤", Markets = markets,
            Goods = [new Good { Id = good, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = Catalog.RefPrices[good], Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable }],
            Pops = [new Pop { ClassId = 7, ClassName = "作り手", IsUrban = true, Size = capacity }],
            Producers = [new Producer { GoodId = good, Productivity = 1, Capacity = capacity, MarginalCost = cost, LaborPopIndex = 0, OwnerPopIndex = 0, BuysLabor = hires }],
        };
    }

    /// <summary><paramref name="Full"/>＝注文を見ない時の目標（能力×届き×採算）・<paramref name="Asked"/>＝何単位分の材料を注文したか（計画と、再開の分）。</summary>
    private readonly record struct Month(double LastOrder, double Order, double Full, double Plan, double Asked, double Sold);

    /// <summary>水道局の月を回す：値段の歩→計画→材料の注文→届いた分だけ作る→国が買う。残った水は消える。能力＝100×<paramref name="ratio"/>。値段は費用の 1.3 倍から始める。</summary>
    private static List<Month> Run(double ratio, int months, Func<int, double> cost, Func<int, double> need, Func<int, double, double> fill, Func<int, double>? budget = null)
    {
        var c = new Coefficients(); var log = new List<Month>();
        var r = Board(Water, 100 * ratio, cost(0), 1.3 * cost(0), true); var m = r.Markets[Water]; var s = r.Producers[0];
        m.LastDemand = m.LastProduced = s.Output = need(0); s.LastInputFill = 1;
        for (int t = 0; t < months; t++)
        {
            s.MarginalCost = cost(t);
            MarketFlow.StepDay(r, c, 30);
            double last = m.LastDemand, full = s.LastInputFill;
            s.Output = EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out double profit);
            s.DesiredOutput = EconomyStep.WantedOutput(s, r, profit);
            full *= s.Capacity * profit;
            double asked = s.Output + Math.Max(0, c.ReignitionDemandFrac.Value * s.DesiredOutput - s.Output);
            s.LastInputFill = asked > 0 ? fill(t, asked) : 1;
            double order = Math.Min(need(t), (budget?.Invoke(t) ?? 1e18) / m.Price), made = s.Output * s.LastInputFill;
            log.Add(new(last, order, full, s.Output, asked, Math.Min(order, made)));
            m.LastDemand = order; m.LastProduced = made;
        }
        return log;
    }

    /// <summary>上がりも月 15% ずつなら、その月の計画はここまで（前の月の計画から目標へ 15%）。</summary>
    private static double Crept(List<Month> log, int t) => log[t - 1].Plan + 0.15 * (log[t].Full - log[t - 1].Plan);

    [Theory]
    [InlineData(150)]
    [InlineData(3000)]
    public void W1_費用が5分の1へ落ちても_計画と材料の注文は先月の国の注文まで(double ratio)
    {
        var log = Run(ratio, 120, t => t < 12 ? 1.0 : 0.2, _ => 100, (_, _) => 1);
        Assert.True(log.Max(x => x.Full) >= 20 * 100, "前提が崩れた：注文を見なければ何十倍も作る月が無い");
        Assert.All(log, x => Assert.True(x.Plan <= x.LastOrder, $"計画 {x.Plan} が先月の注文 {x.LastOrder} を超えた"));
        Assert.All(log, x => Assert.True(x.Asked <= x.LastOrder, $"材料の注文 {x.Asked} が先月の注文 {x.LastOrder} を超えた"));
        Assert.All(log.Skip(12), x => Near(100, x.Sold));   // 安くなった後も、国の注文の全量が届く
    }

    [Fact]
    public void W1b_費用が5倍に上がった月は_月15パーセントずつしか減らない()
    {
        var log = Run(150, 20, t => t < 12 ? 1.0 : 5.0, _ => 100, (_, _) => 1);
        Assert.Equal(0, log[12].Full);   // 前提：採算が消えた
        Near(85, log[12].Plan); Near(85 * .85, log[13].Plan);
    }

    [Fact]
    public void W2_材料が届かない間の再開の注文は国の注文の3分まで_届けば2か月で全量へ戻る()
    {
        var log = Run(3000, 80, _ => 1.0, _ => 100, (t, _) => t is >= 12 and < 60 ? 0 : 1);
        Near(3, log[59].Asked, 1e-6);   // 能力の 3% なら 9,000
        Assert.Equal(0, log[59].Sold);
        Near(100, log[61].Plan); Near(100, log[61].Sold);
    }

    [Fact]
    public void W3_都市の必要が5倍になった次の月に_計画は新しい注文と同じ()
    {
        var log = Run(150, 20, _ => 1.0, t => t < 12 ? 100 : 500, (_, _) => 1);
        Near(100, log[12].Plan); Near(500, log[13].Plan);
    }

    /// <summary>上がりは待たない。能力が必要の 6 倍しか無い州は、値段が 1 か月に上がる分だけ売り手が出す量が増える：手で書いた日ごとの歩（費用 .5・値段 .5417 から・注文 500）で 1 か月目 345.70・2 か月目 435.22。月 15% ずつの追従なら 1 か月目は 136.9。</summary>
    [Fact]
    public void W3c_能力の余りが少ない州の計画は_15パーセントずつでなく値段が呼んだ量まで上がる()
    {
        var log = Run(6, 40, _ => 0.5, t => t < 12 ? 100 : 500, (_, _) => 1);
        Near(136.855, Crept(log, 13), 1e-4);
        Near(345.70245408518934, log[13].Plan); Near(435.21991897214133, log[14].Plan);
        Near(500, log[39].Plan, 1e-3);
    }

    [Fact]
    public void W3b_都市の必要が5分の1になった次の月に_計画は新しい注文まで下がる()
    {
        var log = Run(150, 20, _ => 1.0, t => t < 12 ? 100 : 20, (_, _) => 1);
        Near(100, log[12].Plan); Near(20, log[13].Plan);
    }

    /// <summary>途切れた月に値段は費用まで下がって止まる（帯の中の前の歩は費用の下まで下がり、参照の 1.67 倍の費用では戻りに 2 か月かかった）。戻った次の月に全量。
    /// 能力 3 倍の州は、値段が 1 か月に上がる分だけ：手で書いた日ごとの歩（費用 .5・値段 .5 から・注文 100）で 1 か月目 87.70・2 か月目 97.90。月 15% ずつの追従なら 1 か月目は 3 割へも届かない。</summary>
    [Theory]
    [InlineData(150, 0.5, 100, 100)]
    [InlineData(150, 1.0, 100, 100)]
    [InlineData(3, 0.5, 87.6963776675253, 97.89992922037611)]
    public void W4_国の予算が1年途切れて戻ると_計画は次の月に値段が呼んだ量へ戻る(double ratio, double cost, double first, double second)
    {
        var log = Run(ratio, 40, _ => cost, _ => 100, (_, _) => 1, t => t is >= 12 and < 24 ? 0 : 1e9);
        if (ratio < 10) Assert.InRange(Crept(log, 25), 1, 30);   // 前提：15% ずつでは届かない
        Assert.All(log.Skip(13).Take(11), x => { Assert.Equal(0, x.Order); Assert.Equal(0, x.Plan); Assert.Equal(0, x.Asked); });
        Near(100, log[24].Order); Assert.Equal(0, log[24].Plan);   // 注文が 0 から立つ月は 1 か月遅れる
        Near(first, log[25].Plan); Near(second, log[26].Plan);
    }

    /// <summary>値段は〈能力×採算＝注文〉で止まる＝計画は注文×先月の届き（台帳 A116 の例外は、ほかの作り手と同じ 1 回）。届きが水道局の注文で動かない州では、作る量は注文×届き×届き＝16（設計 root0102_waterprice §3 の盤）。</summary>
    [Fact]
    public void W4b_材料が4割しか届かない州の計画は_注文の4割()
    {
        var log = Run(150, 80, _ => 1.0, _ => 100, (_, _) => 0.4);
        Assert.All(log.Skip(70), x => { Near(40, x.Plan, 1e-3); Near(16, x.Sold, 1e-3); });
    }

    /// <summary>計画は先月に作った量でなく注文を読む：材料が 1 か月だけ来なくても、次に届いた月の翌月には注文の全量。</summary>
    [Fact]
    public void W4c_材料が1か月だけ来なくても_届いた次の月に計画は注文の全量へ戻る()
    {
        var log = Run(150, 30, _ => 1.0, _ => 100, (t, _) => t == 12 ? 0 : 1);
        Assert.Equal(0, log[12].Sold); Near(85, log[13].Plan); Near(100, log[14].Plan);
    }

    /// <summary>本体の 1 か月（goods.json を読む世界）：残っていた水は消え、計画も作りたい量も先月の国の注文まで。能力はその何倍も在る。</summary>
    [Fact]
    public void W5_本体の1か月でも_残った水は消え_計画は先月の注文まで()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent()); var w = sim.World; sim.Run(2);
        int seen = 0;
        foreach (var r in w.Regions)
        {
            var s = r.Producers.FirstOrDefault(p => p.GoodId == Water); if (s is null) continue;
            var m = r.Markets[Water]; m.Price = 100 * (s.MarginalCost * w.CostPriceLevel + s.Inputs.Sum(x => x.QtyPerOutput * r.Markets[x.GoodId].Price));
            m.LastDemand = 0.01; m.Stock = 500; s.LastInputFill = 1; s.Output = 7;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            if (!(s.Capacity > 1)) continue;
            Near(0.01, s.Output); Near(0.01, s.DesiredOutput);
            Assert.InRange(m.Stock, 0, 0.01);   // 月の末に残るのは、この月に作って売れなかった分まで
            seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：能力の余る水道局が無い");
    }

    /// <summary>教師・医者・官僚・使用人（自分が働く）と発電所（役務でない）は、注文が能力より桁違いに小さくても前と同じ計画：100＋.15×(1000×.8−100)＝205。</summary>
    [Fact]
    public void W6_ほかの役務と発電所の計画は_注文で止まらない()
    {
        foreach (var (good, hires) in new[] { (Catalog.EducationId, false), (Catalog.HealthcareId, false), (Catalog.AdminId, false), (Catalog.DomesticServiceId, false), (Catalog.ElectricityId, true) })
        {
            var r = Board(good, 1000, 0.3, 10, hires); var s = r.Producers[0];
            r.Markets[good].LastDemand = 1; s.LastInputFill = 0.8; s.Output = 100;
            Near(205, EconomyStep.SupplyTargetAt(s, r, new Coefficients(), null, 1.0, out double profit), 1e-12);
            Near(1000, EconomyStep.WantedOutput(s, r, profit), 1e-12);
        }
        var all = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent()).World.Regions.SelectMany(r => r.Producers).Where(EconomyStep.MakesToOrder).Select(p => p.RecipeName).Distinct();
        Assert.Equal(["水道局"], all);
    }

    /// <summary>工場 5 つ（技師 8 人ずつ・計画は動かない）と水道局（1 単位に技師 .2 人）が、州の技師 60 人を同じ比で分ける。材料が安くなっても水道局の技師の注文は 20 人のまま＝工場の届きは 60÷(40＋20)＝1。</summary>
    [Fact]
    public void W7_材料が安くなった月に_水道局は工場の技師を奪わない()
    {
        const double factories = 5 * 8, engineers = 60;
        double worst = 1;
        var log = Run(150, 60, t => t < 12 ? 1.0 : 0.2, _ => 100, (_, asked) => { double f = Math.Min(1, engineers / (factories + 0.2 * asked)); worst = Math.Min(worst, f); return f; });
        Assert.True(log.Max(x => x.Full) >= 20 * 100, "前提が崩れた：注文を見なければ何十倍も作る月が無い");
        Near(1, worst);
    }

    /// <summary>疫病の表の右端の 3 列。起こりの倍率：甲は都市 30 人・衛生 .4＋.3×.5＝.55、乙は都市 10 人・衛生 .9＋.3＝1 で止まる → (30×(1−.4×.55)＋10×(1−.4))÷40＝.735。</summary>
    [Fact]
    public void W8_疫病の表は_当たった州の水と石鹸の充足と国の起こりの倍率を書く()
    {
        static Region R(string name, double urban, double rural, double water, double soap) => new()
        {
            Name = name, Markets = [], Pops = [new Pop { ClassId = 7, IsUrban = true, Size = urban }, new Pop { ClassId = 5, Size = rural }], InfraFill = water, SoapFill = soap,
        };
        Region a = R("甲", 30, 70, 0.4, 0.5), b = R("乙", 10, 40, 0.9, 1.0);
        var w = new World([a, b], new Coefficients());
        string[] head = Instruments.EpiHeaderText.Split('\t'), row = ("0\t1789\t" + Instruments.EpiRow(w, a, 0, 0.3, 0.3, 0.27, 100, 2)).Split('\t');
        Assert.Equal(head.Length, row.Length);
        double At(string name) => double.Parse(row[Array.IndexOf(head, name)], System.Globalization.CultureInfo.InvariantCulture);
        Near(2, At("deadK")); Near(0.4, At("infraFillShare")); Near(0.5, At("soapFillShare"));
        Near(0.735, At("nationOnsetMulShare"));
        Near(w.EpidemicOnsetRisk(w.Coef) / w.UrbanShare, At("nationOnsetMulShare"));   // 本体の起こりの式との突き合わせ
    }
}
