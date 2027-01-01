using System.Reflection;
using PriceOfBread.App;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>(2347) c368mh G5：軍事タブの弾薬と馬の必要はエンジンの充足の分母（平時の必要）と同じ数・小銃の〈予算の充足〉は必要と戦時の上乗せの 2 つの割りから出る。
/// 事前登録 measurements/m2347_20261227_prereg_mh.txt [4]。期待は手の数（(2431) 参照の値段 小銃 2.189・火砲 2.330 で出し直した）。画面は未確認（起動していない）。</summary>
public class WarConsumableScreenTests
{
    [Fact]
    public void G5_戦時の弾薬と馬の必要は平時の量で_銃の割りはエンジンと同じ()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2347UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var r = sim.Nations[0].World.Region;
        var vm = new GameViewModel(sim, 0);
        try
        {
            const double S = 1000.0;
            r.MilitaryScalePeace = S; r.MilitaryScale = 3.0 * S; r.MilitaryWarMultLast = 3.0;
            foreach (int g in new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.HorseId })
                r.Markets[g].Price = 0.01 * Catalog.RefPrices[g] * r.PriceLevel;
            r.MilitaryAffordRaw = 9.0 / 10.6412;   // 予算 9u÷見積もり 10.6412u
            typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
            ArmyNeedRow Row(int g) => vm.ArmyNeeds.Single(x => x.Key == "基本" + g);
            Assert.Equal(800.0, Row(Catalog.AmmunitionId).Cost / r.Markets[Catalog.AmmunitionId].Price, 6);   // 着手前は 2400
            Assert.Equal(100.0, Row(Catalog.HorseId).Cost / r.Markets[Catalog.HorseId].Price, 6);
            Assert.Equal(1.0 * r.Markets[Catalog.AmmunitionId].LastRation.Value, Row(Catalog.AmmunitionId).FillV, 9);   // 必要の費用は予算の内＝割り 1・値段の門 1
            Assert.Contains("予算の充足 " + Fmt.Share(2.474143 / 3.0), Row(Catalog.RifleId).Tip);
            Assert.Contains("今月の発注 " + Fmt.MilQty(2474.143), Row(Catalog.RifleId).Tip);
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2367) 値段が参照の 2.5 倍（値段の門 0.5）・戦時 3 倍・予算 3.7601×250u の盤：軍事タブの割りと発注もエンジンと同じ手の数。
    /// 望む量の費用＝平時 2.1996・上乗せ 3.121 → 弾薬の割り 1（発注は必要の 0.5 倍）・小銃の割り (1＋2×0.5)÷3＝2/3、今月の発注 S×2×0.5＝1000。割りの分母を必要の費用に戻すと発注は S×3.7601÷4.3992＝855。画面は未確認（起動していない）。</summary>
    [Fact]
    public void G5b_値段が高い月の割りと発注もエンジンと同じ()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2347UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var r = sim.Nations[0].World.Region;
        var vm = new GameViewModel(sim, 0);
        try
        {
            const double S = 1000.0;
            r.MilitaryScalePeace = S; r.MilitaryScale = 3.0 * S; r.MilitaryWarMultLast = 3.0;
            foreach (int g in new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.HorseId })
                r.Markets[g].Price = 2.5 * Catalog.RefPrices[g] * r.PriceLevel;
            r.MilitaryAffordRaw = 3.7601 / 10.6412;   // 予算÷見積もり（見積もりは値段の門の前の必要の費用のまま）
            typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
            ArmyNeedRow Row(int g) => vm.ArmyNeeds.Single(x => x.Key == "基本" + g);
            Assert.Equal(0.5 * r.Markets[Catalog.AmmunitionId].LastRation.Value, Row(Catalog.AmmunitionId).FillV, 6);
            Assert.Contains("予算の充足 " + Fmt.Share(2.0 / 3.0), Row(Catalog.RifleId).Tip);
            Assert.Contains("今月の発注 " + Fmt.MilQty(1000.0), Row(Catalog.RifleId).Tip);
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2367) 軍事タブの上位・最上位・空軍（燃料を含む）の割りも、エンジンと同じ〈望む量の費用〉で割る。盤と手の数は Tests の ArmsOrderOnceTests の T1 と同じ
    /// （値段 2.5 倍＝門 0.5・平時・武器庫は空・全ての発見済み・予算＝基本段＋q×上位＋t×最上位＋a×空軍、どれも望む量の費用）。期待は比と値段の表から手の式で作る。
    /// 割りの分母を門の前の費用へ戻すと、足りない段の割りが半分になる。画面は未確認（起動していない）。</summary>
    [Theory]
    [InlineData(0.5, 0.0, 0.0)]
    [InlineData(1.0, 0.5, 0.0)]
    [InlineData(1.0, 1.0, 0.5)]
    [InlineData(1.0, 1.0, 3.0)]
    [InlineData(1.0, 1.0, 0.5, 0.4)]   // (2449) 機体も予算も足りない月：見込み .4・燃料の割合 .5×.5＝.25
    public void G5c_上位の段と空軍の行も望む量の費用で割る(double q, double t, double a, double planes = 1e6)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2347UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region; var c = w.Coef;
        var vm = new GameViewModel(sim, 0);
        try
        {
            const double S = 1000.0, Gate = 0.5, Wear = 0.02;
            Array.Fill(w.Discovered, true); r.Discovered = w.Discovered;
            r.MilitaryScalePeace = r.MilitaryScale = S; r.MilitaryWarMultLast = 1.0;
            var goods = c.MilitaryGoods.Concat(c.MilitaryQualityGoods).Concat(c.MilitaryTier3Goods).Concat(c.MilitaryAirGoods).Append(Catalog.CrudeOilId).Distinct().ToArray();
            r.ArmsStock = goods.ToDictionary(g => g, _ => 0.0);
            foreach (int g in goods) { r.Markets[g].Price = 2.5 * Catalog.RefPrices[g] * r.PriceLevel; r.Markets[g].LastRation = new(1.0); }
            r.ArmsStock[Catalog.AutomobileId] = S; r.Markets[Catalog.MilitaryAircraftId].Stock = planes * S * 0.05; r.Markets[Catalog.MilitaryAircraftId].LastProduced = 0;   // (2449) 輜重の車両は目標どおり・軍用機は市場に planes×望む量
            double Want(int[] gs, double[] rates, double wear) => gs.Select((g, b) => Array.IndexOf(c.FleetGoodIds, g) >= 0 ? 0.0 : Gate * S * rates[b] / wear * r.Markets[g].Price).Sum();
            r.MilitaryAffordRaw = 1.0;   // 基本段の割りは 1
            r.MilitaryBudget = Want(c.MilitaryGoods, c.MilitaryRates, 1.0) + Gate * S * c.MotorFuelRate * r.Markets[Catalog.CrudeOilId].Price   // (2445) 輜重の燃料も基本段の払いに入る
                + q * Want(c.MilitaryQualityGoods, c.MilitaryQualityRates, Wear) + t * Want(c.MilitaryTier3Goods, c.MilitaryTier3Rates, Wear)
                + a * (Want(c.MilitaryAirGoods, c.MilitaryAirRates, 1.0) + Gate * Gate * S * c.AirFuelRate * r.Markets[Catalog.CrudeOilId].Price);
            typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
            ArmyNeedRow Row(string key) => vm.ArmyNeeds.Single(x => x.Key == key);
            var gun = Row("上位" + Catalog.MachineGunId); var tank = Row("最上位" + Catalog.TankId);
            Assert.Contains("予算の充足 " + Fmt.Share(q), gun.Tip);
            Assert.Contains("今月の発注 " + Fmt.MilQty(S * 0.5 / Wear * Gate * q), gun.Tip);
            Assert.Contains("予算の充足 " + Fmt.Share(t), tank.Tip);
            Assert.Contains("今月の発注 " + Fmt.MilQty(S * 0.04 / Wear * Gate * t), tank.Tip);
            Assert.Equal(Gate * Math.Min(1.0, a), Row("空軍" + Catalog.MilitaryAircraftId).FillV, 9);
            Assert.Equal(Gate * Math.Min(1.0, a) * Gate / Math.Min(Gate, planes), Row("空軍燃料" + Catalog.CrudeOilId).FillV, 9);   // 必要＝届く見込みの機体の分・買うのは予算で買える機体の分
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2445) 自動車と軍用機の発見の前は、車両と機体の在庫が在っても燃料の行が無い。同じ盤で発見だけを足すと 2 行とも出る。画面は未確認（起動していない）。</summary>
    [Fact]
    public void G5d_自動車と軍用機の発見の前は燃料の行が無い()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2347UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region;
        var vm = new GameViewModel(sim, 0);
        try
        {
            Array.Fill(w.Discovered, true); r.Discovered = w.Discovered;
            r.MilitaryScalePeace = r.MilitaryScale = 1000.0; r.MilitaryWarMultLast = 1.0; r.MilitaryAffordRaw = 1.0; r.MilitaryBudget = 1e12;
            r.ArmsStock = new() { [Catalog.AutomobileId] = 1000.0 }; r.Markets[Catalog.MilitaryAircraftId].Stock = 1e9;
            string[] FuelRows(bool found)
            {
                foreach (int g in new[] { Catalog.AutomobileId, Catalog.MilitaryAircraftId }) w.Discovered[Catalog.DiscoveryRowOf(g, "")] = found;
                typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
                return vm.ArmyNeeds.Select(x => x.Key).Where(k => k.Contains("燃料" + Catalog.CrudeOilId)).ToArray();
            }
            Assert.Empty(FuelRows(false));
            Assert.Equal(["輜重燃料" + Catalog.CrudeOilId, "空軍燃料" + Catalog.CrudeOilId], FuelRows(true));
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2449) F8：燃料の 2 行の必要はエンジンの発注と同じ車両と機体の割合。盤＝戦時 3 倍・武器庫の自動車は目標の半分・首都の軍用機は望む量の .4 倍・原油の産出 0。手の数：輜重 .05×3000×.5＝75、空軍 .045×3000×.4＝54。
    /// 車両も機体も 0 なら 2 行とも無い。画面は未確認（起動していない）。</summary>
    [Fact]
    public void G5e_燃料の必要は車両と機体の割合に比例し原油の産出を見ない()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2347UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region;
        var vm = new GameViewModel(sim, 0);
        try
        {
            Array.Fill(w.Discovered, true); r.Discovered = w.Discovered;
            r.MilitaryScalePeace = 1000.0; r.MilitaryScale = 3000.0; r.MilitaryWarMultLast = 3.0; r.MilitaryAffordRaw = 1.0; r.MilitaryBudget = 1e12;
            var plane = r.Markets[Catalog.MilitaryAircraftId]; var crude = r.Markets[Catalog.CrudeOilId];
            plane.Price = 0.01 * Catalog.RefPrices[Catalog.MilitaryAircraftId] * r.PriceLevel; plane.LastProduced = 0; crude.LastProduced = 0;
            Dictionary<string, double> Rows(double cars, double planes)
            {
                r.ArmsStock = new() { [Catalog.AutomobileId] = cars * 1000.0 }; plane.Stock = planes * 3000.0 * 0.05;
                typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
                return vm.ArmyNeeds.Where(x => x.Key.Contains("燃料" + Catalog.CrudeOilId)).ToDictionary(x => x.Key, x => x.Cost / crude.Price);
            }
            Assert.Empty(Rows(0.0, 0.0));
            var half = Rows(0.5, 0.4);
            Assert.Equal(75.0, half["輜重燃料" + Catalog.CrudeOilId], 6);
            Assert.Equal(54.0, half["空軍燃料" + Catalog.CrudeOilId], 6);
        }
        finally { vm.Shutdown(); }
    }
}
