using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>専売にできる財は、買い手が上乗せを払い、その額が丸ごと国庫へ入る（線 fx/taxchoice の直し・〈AI の推奨・確認待ち〉）。
/// 前は教育と医療だけ、上乗せが欲しい量を減らすのに誰も払わず、国庫に 1 円も入らなかった。家事奉仕と物は対照（前から払っている）。
/// ⚠突然変異：役務の道の国庫の行を外す→①②赤／買い手の払いに上乗せを入れない→①赤／上乗せを作り手の売上にも入れる→②赤（お金が湧く）。</summary>
public class ServiceMonopolyTests
{
    [Theory]
    [InlineData("教育")]
    [InlineData("医療")]
    [InlineData("家事奉仕")]
    public void 役務の専売は買い手が払いその額が国庫へ入る(string kind)
    {
        int gi = kind switch { "教育" => Catalog.EducationId, "医療" => Catalog.HealthcareId, _ => Catalog.DomesticServiceId };
        const double Price = 4.0;
        var markets = new Market[Catalog.Goods.Length];
        for (int i = 0; i < markets.Length; i++) markets[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        var good = new Good { Id = gi, Name = kind, Tier = GoodTier.Service, BaseNeed = 0.05, RefPrice = 1.0, Elasticity = 0.5, WearRatePerMonth = 0.0, NonTradeable = true };
        Pop[] pops = [new Pop { ClassId = 0, ClassName = "貴族", Size = 40, Closed = true, Literacy = 1.0 }, new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 100, Literacy = 0.5 }];
        foreach (var p in pops) { p.SetSavings(1e9); p.EarnedPerMonth = new MoneyPerMonth(p.Size); }
        var r = new Region { Id = 0, Name = "テスト", Goods = [good], Pops = [.. pops], Producers = [], Markets = markets, AdminFill = 0.5 };
        r.StateMonopolyMargins = new double[Catalog.Goods.Length]; r.StateMonopolyMargins[gi] = 0.30;
        markets[gi].Price = Price; markets[gi].Stock = 1e6;
        EconomyStep.Run(r, new Coefficients { EduPerChild = 0.3 });
        double bought = markets[gi].PopBought!.Sum(), tax = bought * Price * 0.30 * (1 - 0.6 * 0.5);   // 率 30%・漏れの上の端 0.6・行政の足り 0.5＝国庫に届くのは 21%
        Assert.True(bought > 1e-6, "前提が崩れた：誰も買っていない");
        Assert.Equal(-tax, r.StateSpent[(int)TreasuryCat.StateMonopoly], 9);
        Assert.Equal(tax, r.CumStateMonopolyRevenue, 9);
        Assert.Equal(bought * Price + tax, pops.Sum(p => p.PaidPerMonth.Value), 9);
    }

    [Fact]
    public void 梯子に在る全ての財は選ぶと国庫に入りお金は湧かず消えない()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
        sim.Run(4);
        var w = sim.Nations[0].World; var dry = new List<string>(); int seen = 0; bool edu = false, doc = false;
        double Closed() => w.BaseMoney.Value - w.CumulativeTradeFlow.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;   // 台帳に無いお金の増減が無ければ動かない（ConservationTests と同じ量）
        double Taken() => w.Regions.Sum(r => r.CumStateMonopolyRevenue);
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (World.StateMonopolyStepOf[g] < 0) continue;
            w.SetStateMonopolyTier(0); Assert.True(w.SetStateMonopolyOn(g, true));
            double before = Taken(), kept = Closed(); sim.Run(1);
            Assert.True(Math.Abs(Closed() - kept) <= 1e-4, $"{Catalog.Goods[g].Name}：お金が {Closed() - kept} 動いた");
            if (!(w.Regions.Sum(r => r.Markets[g].PopBought?.Sum() ?? 0) > 1e-9)) continue;   // 家計が買わない財（労働力・行政など）は、選んでも負担も入りも無い
            seen++; edu |= g == Catalog.EducationId; doc |= g == Catalog.HealthcareId;
            if (!(Taken() > before)) dry.Add(Catalog.Goods[g].Name);
        }
        Assert.True(edu && doc && seen > 15, $"前提が崩れた：買われた財 {seen}・教育 {edu}・医療 {doc}");
        Assert.True(dry.Count == 0, "家計が上乗せの分だけ買い控えるのに国庫に入らない財：" + string.Join("・", dry));
    }
}
