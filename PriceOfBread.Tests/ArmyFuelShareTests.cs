using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2449) c393fue 軍の燃料は、武器庫の自動車と届く見込みの軍用機の割合に比例し、原油を掘る国かどうかを見ない。届いた燃料の分だけ車両と機体が働く。
/// 事前登録 measurements/m2449_20270102_prereg_fue.txt [3]（F1〜F6・F9・追記 2 の F10。F7 と F8 は StateClaimAtPriceTests の G6・G7・G10 と画面の WarConsumableScreenTests の G5c・G5e）。
/// 前は、先月の原油の産出が必要の 1/4 を越える月だけ全量を買い（車両と機体の数を見ない）、越えない国は燃料なしで飛べ、輜重の燃料は届かなくても何も変わらなかった。
/// 期待は盤に置いた手の数。この線が足した関数の名は呼ばない＝着手前の木でも同じ試験がビルドできる。突然変異は scripts/instruments/c393fue/mut_fue.py。</summary>
public class ArmyFuelShareTests
{
    const double S = 1000.0, Motor = 0.05, Air = 0.045, CarRate = 0.02, PlaneRate = 0.05, ChemRate = 0.02, Spoil = 0.995;   // 手の数（傷みは月の頭に .5%）
    const double Land = 2.3;   // 小銃 1.0・弾薬 .8・大砲 .4・馬 .1（汽船は未発見）

    /// <summary>1783 年のフランスに置く盤（値段 .01 倍の門は 1−2.6e-10＝数は小数 8 桁で比べる）：平時の規模 S・戦時の倍率 War・陸の予算 Budget×u（負なら使い切れない額）・値段は参照の .01 倍（値段の門 1）。Cars＝武器庫の自動車÷目標、Planes＝首都の市場の軍用機÷望む量、
    /// Crude＝市場の原油（州の掘り手は止める・1783 年はほかに買い手が居ない）、CrudeLast・PlaneLast＝先月の産出。銃と大砲の武器庫は Held×目標・市場は山積み。</summary>
    sealed class Board
    {
        public double War = 1, Budget = -1, Cars = 1, Planes = 2, Crude = 1e9, CrudeLast, PlaneLast, Held = 1, PlanePrice = 0.01, CarMarket = 1e9;
        public bool Auto = true, Plane = true, Chem, Fuel = true;
    }

    static World Nation()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 4242, _ => new UtilityAgent());
        sim.StepQuarter();
        return sim.Nations.Select(n => n.World).First(w => Instruments.NameOf(w) == "フランス");
    }

    static World Put(Board b)
    {
        var w = Nation(); var r = w.Region; var c = w.Coef;
        ConsumableFillByNeedTests.Arm(r, c, b.War, supply: 1000.0, held: b.Held);
        foreach (var (g, rate, _) in ConsumableFillByNeedTests.Land) r.Markets[g].Stock = S * rate * 1000.0;
        foreach (var (g, found) in new[] { (Catalog.AutomobileId, b.Auto), (Catalog.MilitaryAircraftId, b.Plane), (Catalog.ChemicalWeaponId, b.Chem) })
        {
            int row = Catalog.DiscoveryRowOf(g, "");
            if (found && row >= 0) w.Discovered![row] = true;
        }
        r.Discovered = w.Discovered;
        Assert.Equal(b.Auto ? 1.0 : 0.0, Discovery.GoodGate(r, Catalog.AutomobileId)); Assert.Equal(b.Plane ? 1.0 : 0.0, Discovery.GoodGate(r, Catalog.MilitaryAircraftId));
        foreach (int g in new[] { Catalog.AutomobileId, Catalog.MilitaryAircraftId, Catalog.ChemicalWeaponId, Catalog.CrudeOilId })
        {
            var m = r.Markets[g];
            m.Price = 0.01 * Catalog.RefPrices[g] * r.PriceLevel; m.LastProduced = 0; m.Stock = 0;
        }
        r.Markets[Catalog.AutomobileId].Stock = b.CarMarket;
        var p = r.Markets[Catalog.MilitaryAircraftId];
        p.Price = b.PlanePrice * Catalog.RefPrices[Catalog.MilitaryAircraftId] * r.PriceLevel; p.Stock = b.Planes * S * b.War * PlaneRate; p.LastProduced = b.PlaneLast;
        if (b.Chem) r.Markets[Catalog.ChemicalWeaponId].Stock = 1e9;
        foreach (var pr in r.Producers) if (pr.GoodId == Catalog.CrudeOilId) pr.Productivity = pr.Output = 0;   // この月は掘らない＝市場の原油は置いた分だけ
        r.Markets[Catalog.CrudeOilId].Stock = b.Crude; r.Markets[Catalog.CrudeOilId].LastProduced = b.CrudeLast;
        r.ArmsStock![Catalog.AutomobileId] = b.Cars * S * CarRate / 0.02;
        if (b.Budget >= 0) r.MilitaryBudget = r.MilitaryBudgetCeiling = b.Budget * 0.01 * r.PriceLevel * S;
        r.NavalOrder = null;
        if (!b.Fuel) c.MotorFuelRate = c.AirFuelRate = 0;
        return w;
    }

    static Region Run(World w) { EconomyStep.Run(w.Region, w.Coef, 1.0, w.Bank, w); return w.Region; }
    static Region Run(Board b) => Run(Put(b));
    static Market Crude(Region r) => r.Markets[Catalog.CrudeOilId];
    static double ArmyPaid(Region r) => r.StateSpent[(int)TreasuryCat.Army] - r.SoldierPayBudget;
    static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    // ===== (2453) 計器 equipden_s の自動車の持ち分と、武器庫が null の国 =====

    /// <summary>equipden_s の耐久品の持ち分は、自動車だけ届いた燃料で動く分まで。手の数：耐久品の平時の必要は小銃 S×1.0・大砲 S×.4・自動車 S×.02。
    /// 燃料が足りれば 3 財とも持ち分 1（和 1420）、半分なら自動車だけが半分（1410）。消耗品の got（弾薬 .8＋馬 .1）はどちらも 900 のまま。
    /// ⚠突然変異：持ち分の min を外す→赤（半分の盤が 1420・got が 890）。</summary>
    [Theory]
    [InlineData(1.0, 1420.0)]
    [InlineData(0.5, 1410.0)]
    public void E1_計器の装備の持ち分の自動車は届いた燃料の分まで(double fuel, double held)
    {
        var w = Put(new Board { War = 3, Plane = false, Crude = S * 3 * Motor * fuel / Spoil });
        var r = Run(w);
        string[] hdr = Instruments.EquipDenHeaderText.Split('\t'), row = Instruments.EquipDenRow(w, 0)!.Split('\t');
        double Col(string name) => double.Parse(row[Array.IndexOf(hdr, name)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(fuel, Crude(r).LastRation.Value, 6);
        Assert.Equal(held, Col("durableHeldPeaceQty"), 3);
        Assert.Equal(held * 3, Col("durableHeldOldQty"), 2);
        Assert.Equal(900.0, Col("consumedGotQty"), 3);
        Assert.Equal(r.MilitaryEquipFill, Col("equipFillPeaceShare"), 8);
    }

    /// <summary>武器庫が一度も開いていない国（null）は開幕の軍＝車両が目標どおりと読み、原油を平時の規模×率で注文する。
    /// ⚠突然変異：ArmsOnHand の武器庫 null の枝を 0 にする→赤。</summary>
    [Fact]
    public void E2_武器庫が無い国の燃料の注文は車両が揃っている時と同じ()
    {
        var w = Put(new Board { Plane = false });
        w.Region.ArmsStock = null;
        var r = Run(w);
        Assert.Equal(1.0, Crude(r).LastDemand / (S * Motor), 8);
    }

    // ===== F1 空軍の燃料は機体の割合 =====

    [Theory]
    [InlineData(0.0, 0.0, 0.0)]
    [InlineData(0.5, 0.5, 0.5 * Spoil)]
    [InlineData(2.0, 1.0, 1.0)]
    public void F1_空軍の燃料の注文と払いは機体の割合(double planes, double order, double used)
    {
        foreach (double crudeLast in new[] { 0.0, 1e6 })   // 原油を掘る国でも掘らない国でも同じ
        {
            var r = Run(new Board { Cars = 0, Planes = planes, CrudeLast = crudeLast }); var z = Run(new Board { Cars = 0, Planes = planes, CrudeLast = crudeLast, Fuel = false });
            Assert.Equal(order, Crude(r).LastDemand / (S * Air), 8);
            Assert.Equal(used, (ArmyPaid(r) - ArmyPaid(z)) / (S * Air * Crude(r).Price), 6);
            Assert.Equal(used, r.MilitaryAirFill, 8);
        }
    }

    [Fact]
    public void F1b_値段が高くて半分しか買わない機体には燃料も半分()
    {
        var b = new Board { Cars = 0, PlanePrice = 2.5 };   // 値段の門 .5
        var w = Put(b); double need = EconomyStep.MilitaryProcurementNeed(w.Region, w.Coef); var r = Run(w);
        b.Fuel = false; var z = Put(b);
        Assert.Equal(0.5, (need - EconomyStep.MilitaryProcurementNeed(z.Region, z.Coef)) / (S * Air * Crude(z.Region).Price), 6);   // 月初の必要額の燃料の分も同じ
        Assert.Equal(0.5, r.Markets[Catalog.MilitaryAircraftId].LastDemand / (S * PlaneRate), 8);
        Assert.Equal(0.5, Crude(r).LastDemand / (S * Air), 8);
        Assert.Equal(0.5, r.MilitaryAirFill, 8);
    }

    /// <summary>先月の産出から全量を見込んだが、今月は在庫の半分しか届かない：注文は全量・使うのと払うのは届いた機体の分・残りは売り手の在庫に残る。</summary>
    [Fact]
    public void F1c_機体が見込みより少なければ燃料の残りは払わず市場に残る()
    {
        var b = new Board { Cars = 0, Planes = 0.5, PlaneLast = 1e6, Crude = 1000.0 };
        var r = Run(b); b.Fuel = false; var z = Run(b);
        double use = S * Air * 0.5 * Spoil;
        Assert.Equal(1.0, Crude(r).LastDemand / (S * Air), 8);
        Assert.Equal(use, (ArmyPaid(r) - ArmyPaid(z)) / Crude(r).Price, 6);
        Assert.Equal(1000.0 * Spoil - use, Crude(r).Stock, 6);
        Assert.Equal(use, Crude(r).LastSold, 6);
        Assert.Equal(0.5 * Spoil, r.MilitaryAirFill, 8);
    }

    /// <summary>在庫は 0 でも、先月の産出（毎月作って毎月売り切る国）から見込みが立つ。</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void F1d_在庫が無くても先月の産出の分だけ注文が立つ(double made)
    {
        var r = Run(new Board { Cars = 0, Planes = 0, PlaneLast = made * S * PlaneRate });
        Assert.Equal(made, Crude(r).LastDemand / (S * Air), 8);
        Assert.Equal(0.0, r.MilitaryAirFill);   // 今月は 1 機も届かない
    }

    // ===== F10 機体の不足と予算の不足が重なる月 =====

    /// <summary>空軍に残る予算＝k×(機体と化学兵器の全量の費用)＋f×(燃料の全量の費用)。燃料は、予算で買える機体と届く見込みの機体の少ない方の分＝2 つの不足を掛け合わせない。見込みの方が少なければ、残りの予算は機体の注文へ回る。どの盤も注文の費用は予算ちょうど。</summary>
    [Theory]
    [InlineData(0.6, 0.5, 0.5, false, 0.5)]
    [InlineData(0.6, 0.1, 0.1, false, 0.1)]
    [InlineData(0.6, 0.5, 0.5, true, 0.5)]
    [InlineData(0.5, 0.8, 0.5, false, 0.5 * Spoil)]
    public void F10_機体と予算がどちらも足りない月も届く機体の分の燃料を買う(double planes, double k, double f, bool chem, double fill)
    {
        double Ref(int g) => Catalog.RefPrices[g];
        double land = ConsumableFillByNeedTests.Land.Sum(x => x.Rate * Ref(x.Id)) + CarRate * Ref(Catalog.AutomobileId);   // 基本段の必要の費用（平時）
        double arms = PlaneRate * Ref(Catalog.MilitaryAircraftId) + (chem ? ChemRate * Ref(Catalog.ChemicalWeaponId) : 0), fuel = Air * Ref(Catalog.CrudeOilId), left = k * arms + f * fuel;
        var r = Run(new Board { Cars = 0, Planes = planes, Chem = chem, Budget = land + left });
        double plane = r.Markets[Catalog.MilitaryAircraftId].LastDemand / (S * PlaneRate), oil = Crude(r).LastDemand / (S * Air), gas = r.Markets[Catalog.ChemicalWeaponId].LastDemand / (S * ChemRate);
        Assert.Equal(k, plane, 6); Assert.Equal(f, oil, 6); Assert.Equal(chem ? k : 0.0, gas, 6);
        Assert.Equal(1.0, (plane * PlaneRate * Ref(Catalog.MilitaryAircraftId) + gas * ChemRate * Ref(Catalog.ChemicalWeaponId) + oil * fuel) / left, 6);
        Assert.Equal(fill, r.MilitaryAirFill, 6);
    }

    // ===== F2 輜重の燃料は武器庫の自動車の割合 =====

    [Theory]
    [InlineData(1.0, 0.0, 0.0)]
    [InlineData(1.0, 0.5, 0.5)]
    [InlineData(1.0, 1.0, 1.0)]
    [InlineData(1.0, 2.0, 1.0)]
    [InlineData(3.0, 0.5, 1.5)]
    [InlineData(3.0, 1.0, 3.0)]
    public void F2_輜重の燃料の注文は武器庫の自動車の割合(double war, double cars, double order)
    {
        foreach (double crudeLast in new[] { 0.0, 1e6 })
            Assert.Equal(order, Crude(Run(new Board { War = war, Planes = 0, Cars = cars, CrudeLast = crudeLast })).LastDemand / (S * Motor), 8);
    }

    // ===== F3 原油の無い国 =====

    [Theory]
    [InlineData(false, 0.0)]
    [InlineData(true, ChemRate / (PlaneRate + ChemRate))]   // F3b 化学兵器は飛行機の燃料を要らない
    public void F3_原油が市場に無ければ注文だけが立ち車両と機体は動かない(bool chem, double air)
    {
        var r = Run(new Board { Crude = 0, Chem = chem });
        Assert.Equal(0.0, Crude(r).LastProduced);
        Assert.Equal(Motor + Air, Crude(r).LastDemand / S, 8);
        Assert.Equal(Land / (Land + CarRate), r.MilitaryEquipFill, 8);
        Assert.Equal(air, r.MilitaryAirFill, 8);
        var full = Run(new Board { Chem = chem });   // 同じ盤で原油だけを置く
        Assert.Equal(1.0, full.MilitaryEquipFill, 8);
        Assert.Equal(1.0, full.MilitaryAirFill, 8);
    }

    // ===== F4 届いた燃料の効き =====

    /// <summary>輜重だけが原油を買う盤に、注文の半分だけを置く。銃と大砲の武器庫は半分（充足の重みの残りが 1 でない）＝全ての装備に掛ける形は数が合わない。</summary>
    [Fact]
    public void F4_燃料が半分なら自動車の寄与だけが半分()
    {
        var half = Run(new Board { Planes = 0, Held = 0.5, Crude = 0.5 * S * Motor / Spoil }); var full = Run(new Board { Planes = 0, Held = 0.5 });
        Assert.Equal(0.5, Crude(half).LastRation.Value, 8);
        Assert.Equal(0.5 * CarRate / (Land + CarRate), full.MilitaryEquipFill - half.MilitaryEquipFill, 8);
        foreach (int g in new[] { Catalog.RifleId, Catalog.ArtilleryId, Catalog.AutomobileId }) Assert.Equal(Bits(full.ArmsStock![g]), Bits(half.ArmsStock![g]));
        foreach (int g in new[] { Catalog.AmmunitionId, Catalog.HorseId }) Assert.Equal(Bits(full.Markets[g].LastSold), Bits(half.Markets[g].LastSold));
    }

    [Fact]
    public void F4a_空軍の燃料が半分なら飛べる機体も半分()
    {
        var r = Run(new Board { Cars = 0, CarMarket = 0, Chem = true, Crude = 0.5 * S * Air / Spoil });
        Assert.Equal((0.5 * PlaneRate + ChemRate) / (PlaneRate + ChemRate), r.MilitaryAirFill, 8);
    }

    /// <summary>月の頭に 1 台も無く、月の中に .02（目標比）が届いた：燃料を買っていないので動かない。次の月はその .02 の分の燃料が立ち、動く。</summary>
    [Fact]
    public void F4b_月の中に届いた車両は燃料の立つ次の月から動く()
    {
        var w = Put(new Board { Planes = 0, Cars = 0 });
        var r = Run(w);
        Assert.Equal(0.02, r.ArmsStock![Catalog.AutomobileId] / S, 8);   // 前提：車両は届いた
        Assert.Equal(0.0, Crude(r).LastDemand);
        Assert.Equal(Land / (Land + CarRate), r.MilitaryEquipFill, 8);
        Run(w);
        Assert.Equal(0.02 * Motor, Crude(r).LastDemand / S, 8);
        Assert.Equal((Land + 0.02 * CarRate) / (Land + CarRate), r.MilitaryEquipFill, 8);
    }

    // ===== F5 車両の無い国の銃 =====

    [Fact]
    public void F5_車両も機体も無い国の銃と大砲は燃料に予算を食われない()
    {
        var b = new Board { War = 3, Budget = 9, Cars = 0, Planes = 0, CrudeLast = 1e6, Held = 0 };
        var r = Run(b); b.Fuel = false; var z = Run(b);
        Assert.InRange(r.ArmsStock![Catalog.RifleId] / S, 1.5, 2.9);   // 前提：予算が縛っている（足りれば 3）
        foreach (int g in new[] { Catalog.RifleId, Catalog.ArtilleryId }) Assert.Equal(Bits(z.ArmsStock![g]), Bits(r.ArmsStock![g]));
        Assert.Equal(Bits(ArmyPaid(z)), Bits(ArmyPaid(r)));
    }

    // ===== F6 0 から戻れる =====

    [Fact]
    public void F6_空軍の充足が0の月の次に機体と原油を置けば戻る()
    {
        var w = Put(new Board { Cars = 0, Planes = 0, Crude = 0 });
        var r = Run(w);
        Assert.Equal(0.0, r.MilitaryAirFill);
        r.Markets[Catalog.MilitaryAircraftId].Stock = 1e6; Crude(r).Stock = 1e6; r.ArmsStock![Catalog.AutomobileId] = 0;
        Run(w);
        Assert.Equal(1.0, Crude(r).LastDemand / (S * Air), 8);
        Assert.Equal(1.0, r.MilitaryAirFill, 8);
    }

    // ===== F9 発見の前 =====

    /// <summary>発見の前は、車両と機体の在庫と原油の産出が在っても、燃料の率 0 の双子とビットまで同じ（着手前の木でも緑＝守る性質）。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(3.0)]
    public void F9_発見の前は燃料の率0の双子とビットまで同じ(double war)
    {
        var b = new Board { War = war, Budget = 4, Auto = false, Plane = false, CrudeLast = 1e6, Held = 0.3 };
        var r = Run(b); b.Fuel = false; var z = Run(b);
        Assert.Equal(0.0, Crude(r).LastDemand);
        Assert.Equal(Bits(z.MilitaryEquipFill), Bits(r.MilitaryEquipFill)); Assert.Equal(Bits(z.MilitaryAirFill), Bits(r.MilitaryAirFill));
        Assert.Equal(Bits(z.MilitaryAffordRaw), Bits(r.MilitaryAffordRaw)); Assert.Equal(Bits(ArmyPaid(z)), Bits(ArmyPaid(r)));
        foreach (var (g, x) in z.ArmsStock!) Assert.Equal(Bits(x), Bits(r.ArmsStock![g]));
        foreach (int g in Enumerable.Range(0, r.Markets.Length)) Assert.Equal(Bits(z.Markets[g].Stock), Bits(r.Markets[g].Stock));
    }
}
