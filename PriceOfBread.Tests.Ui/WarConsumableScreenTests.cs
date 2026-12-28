using System.Reflection;
using PriceOfBread.App;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>(2347) c368mh G5：軍事タブの弾薬と馬の必要はエンジンの充足の分母（平時の必要）と同じ数・小銃の〈予算の充足〉は必要と戦時の上乗せの 2 つの割りから出る。
/// 事前登録 measurements/m2347_20261227_prereg_mh.txt [4]。期待は手の数。画面は未確認（起動していない）。</summary>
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
            r.MilitaryAffordRaw = 9.0 / 12.121214;   // 予算 9u÷見積もり 12.121214u
            typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
            ArmyNeedRow Row(int g) => vm.ArmyNeeds.Single(x => x.Key == "基本" + g);
            Assert.Equal(800.0, Row(Catalog.AmmunitionId).Cost / r.Markets[Catalog.AmmunitionId].Price, 6);   // 着手前は 2400
            Assert.Equal(100.0, Row(Catalog.HorseId).Cost / r.Markets[Catalog.HorseId].Price, 6);
            Assert.Equal(1.0 * r.Markets[Catalog.AmmunitionId].LastRation.Value, Row(Catalog.AmmunitionId).FillV, 9);   // 必要の費用は予算の内＝割り 1・値段の門 1
            Assert.Contains("予算の充足 " + Fmt.Share(2.136437 / 3.0), Row(Catalog.RifleId).Tip);
            Assert.Contains("今月の発注 " + Fmt.MilQty(2136.437), Row(Catalog.RifleId).Tip);
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2367) 値段が参照の 2.5 倍（値段の門 0.5）・戦時 3 倍・予算 4.253438×250u の盤：軍事タブの割りと発注もエンジンと同じ手の数。
    /// 望む量の費用＝平時 2.446269・上乗せ 3.614338 → 弾薬の割り 1（発注は必要の 0.5 倍）・小銃の割り (1＋2×0.5)÷3＝2/3、今月の発注 S×2×0.5＝1000。割りの分母を必要の費用に戻すと 0.869・869。画面は未確認（起動していない）。</summary>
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
            r.MilitaryAffordRaw = 4.253438 / 12.121214;   // 予算÷見積もり（見積もりは値段の門の前の必要の費用のまま）
            typeof(GameViewModel).GetMethod("RefreshArmyNeeds", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(vm, []);
            ArmyNeedRow Row(int g) => vm.ArmyNeeds.Single(x => x.Key == "基本" + g);
            Assert.Equal(0.5 * r.Markets[Catalog.AmmunitionId].LastRation.Value, Row(Catalog.AmmunitionId).FillV, 6);
            Assert.Contains("予算の充足 " + Fmt.Share(2.0 / 3.0), Row(Catalog.RifleId).Tip);
            Assert.Contains("今月の発注 " + Fmt.MilQty(1000.0), Row(Catalog.RifleId).Tip);
        }
        finally { vm.Shutdown(); }
    }
}
