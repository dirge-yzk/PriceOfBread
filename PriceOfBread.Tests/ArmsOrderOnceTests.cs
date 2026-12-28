using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2367) c373ao 上位の段・最上位の段・空軍とその燃料・艦も、値段を見て望む量を 1 度だけ決め、予算の割りはその望む量の費用に 1 度だけ掛ける。
/// 事前登録 measurements/m2367_20261228_prereg_ao.txt [4]（T1・T2）。基本段は WarConsumableOrderTests の G8・G9・G11〜G13、港の割りは NavalPortProcurementTests。
/// 盤：値段が参照の 2.5 倍（値段の門 0.5＝建設率の半減点）・市場は山積み・平時。期待は比と値段の表から手の式で作る（エンジンの割りと費用の関数を呼ばない）。</summary>
public class ArmsOrderOnceTests
{
    const double S = 1000.0;

    static World Nation()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 4242, _ => new UtilityAgent());
        sim.StepQuarter();
        return sim.Nations.Select(n => n.World).First(w => Instruments.NameOf(w) == "フランス");
    }

    static double Price(Region r, int g) => 2.5 * Catalog.RefPrices[g] * r.PriceLevel;

    /// <summary>望む量の費用（門 0.5）＝0.5×Σ S×比÷wear×値段。艦は陸の段に入らない。wear 0.02＝空の武器庫の目標、1.0＝月の量。</summary>
    static double Want(Region r, Coefficients c, int[] goods, double[] rates, double wear)
        => goods.Select((g, b) => Array.IndexOf(c.FleetGoodIds, g) >= 0 ? 0.0 : 0.5 * S * rates[b] / wear * Price(r, g)).Sum();

    /// <summary>全ての発見が済み・武器庫が空の盤で、陸の予算＝基本段＋q×上位＋t×最上位＋a×空軍（どれも望む量の費用）。戻り値＝発注÷必要（機関銃・戦車・飛行機・空軍の燃料）。</summary>
    static double[] Orders(double q, double t, double a)
    {
        (double Gun, double Tank, double Plane, double Crude) One(bool upper)
        {
            var w = Nation(); var r = w.Region; var c = w.Coef;
            Array.Fill(w.Discovered!, true); r.Discovered = w.Discovered;
            c.ArmsWarWearScale = 0.0;
            r.MilitaryScalePeace = r.MilitaryScale = S; r.MilitaryWarMultLast = 1.0; r.NavalOrder = null;
            var goods = c.MilitaryGoods.Concat(c.MilitaryQualityGoods).Concat(c.MilitaryTier3Goods).Concat(c.MilitaryAirGoods).Append(Catalog.CrudeOilId).Distinct().ToArray();
            r.ArmsStock = goods.ToDictionary(g => g, _ => 0.0);
            foreach (int g in goods) { r.Markets[g].Price = Price(r, g); r.Markets[g].Stock = 1e9; }
            foreach (var pr in r.Producers.Where(p => p.GoodId == Catalog.CrudeOilId)) { pr.LaborWeight = 1e6; pr.Scale = 1.0; pr.Productivity *= 20.0; pr.Output = 1000.0; }   // 原油の産出を供給の門の上へ
            double budget = Want(r, c, c.MilitaryGoods, c.MilitaryRates, 1.0);
            r.MilitaryBudgetCeiling = 1e3 * budget;   // 基本段の割りは 1
            if (upper) budget += q * Want(r, c, c.MilitaryQualityGoods, c.MilitaryQualityRates, 0.02) + t * Want(r, c, c.MilitaryTier3Goods, c.MilitaryTier3Rates, 0.02)
                               + a * (Want(r, c, c.MilitaryAirGoods, c.MilitaryAirRates, 1.0) + 0.5 * S * c.AirFuelRate * Price(r, Catalog.CrudeOilId));
            r.MilitaryBudget = budget;
            EconomyStep.Run(r, c, 1.0, w.Bank, w);
            foreach (int g in goods) if (r.Markets[g].LastDemand > 0) Assert.Equal(1.0, r.Markets[g].LastRation.Value, 12);   // 前提：市場は足りている
            Assert.True(r.Markets[Catalog.CrudeOilId].LastProduced > Colonial.OilViableProductionFrac * S * c.MotorFuelRate, "前提：原油の産出が供給の門を越える");
            return (r.ArmsStock[Catalog.MachineGunId], r.ArmsStock[Catalog.TankId], r.Markets[Catalog.MilitaryAircraftId].LastDemand, r.Markets[Catalog.CrudeOilId].LastDemand);
        }
        var x = One(true); var z = One(false);   // 双子＝基本段だけを賄う予算
        Assert.Equal(0.0, z.Gun / S, 5);         // 基本段の望む量ちょうどの予算からは、上位の段へ流れない
        var cf = new Coefficients();
        return [x.Gun / (S * 0.5 / 0.02), x.Tank / (S * 0.04 / 0.02), (x.Plane - z.Plane) / (S * 0.05), (x.Crude - z.Crude) / (S * cf.AirFuelRate)];
    }

    /// <summary>T1 手の数：段の望む量の費用の半分だけ残りが届けば 0.5×0.5＝0.25 倍（着手前は、基本段の払いを門の前の額で引くので残りが減り、割りにも値段が入る）。満額なら 0.5 倍、余っても 0.5 倍（値段の買い控えは残る）。</summary>
    [Theory]
    [InlineData(0.5, 0.0, 0.0, 0.25, 0.0, 0.0)]
    [InlineData(1.0, 0.5, 0.0, 0.5, 0.25, 0.0)]
    [InlineData(1.0, 1.0, 0.5, 0.5, 0.5, 0.25)]
    [InlineData(1.0, 1.0, 3.0, 0.5, 0.5, 0.5)]
    public void T1_上位の段と空軍も望む量の費用で割る(double q, double t, double a, double gun, double tank, double air)
    {
        var o = Orders(q, t, a);
        Assert.Equal(gun, o[0], 5); Assert.Equal(tank, o[1], 5);
        Assert.Equal(air, o[2], 5); Assert.Equal(air, o[3], 5);   // 飛行機と空軍の燃料は同じ割り
    }

    /// <summary>T2 艦：発注 2 隻・門 0.5・予算＝望む量の費用×share。手の数：買えた艦＝2×0.5×min(1, share)（着手前は share 0.5 で 0.25 隻）・払い＝予算と望む量の費用の小さいほう。</summary>
    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(1.0, 1.0)]
    [InlineData(4.0, 1.0)]
    [InlineData(0.0, 0.0)]
    public void T2_艦も望む量の費用で割る(double share, double ships)
    {
        var w = Nation(); var r = w.Region; var c = w.Coef;
        int kw = Array.IndexOf(c.FleetGoodIds, Catalog.WarshipId);
        r.Markets[Catalog.WarshipId].Price = Price(r, Catalog.WarshipId); r.Markets[Catalog.WarshipId].Stock = 1e6;
        r.NavalOrder = new double[c.FleetGoodIds.Length]; r.NavalOrder[kw] = 2.0;
        double want = 2.0 * 0.5 * Price(r, Catalog.WarshipId);
        r.NavalBudget = share * want; r.FleetUnits = null;
        EconomyStep.Run(r, c, 1.0, w.Bank, w);
        Assert.Equal(ships, r.FleetUnits?[kw] ?? 0.0, 6);
        Assert.Equal(ships, r.StateSpent[(int)TreasuryCat.Navy] / want, 6);
    }
}
