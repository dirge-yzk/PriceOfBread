using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2020) c291ns 計器 nsrate_s の 1 人あたりの付加価値 V1（Instruments.NsrateV1）が、エンジン（UtilityAgent.NonSeatValue）と同じく
/// 頭数の控えが正の枝で前の月の投入の充足 LastInputFill を掛ける。盤面は試験の中で置く（フランスの開幕・値段 2 倍・能力 10・頭数 5・充足 0.5 と 1.0）。
/// 期待はエンジンの関数の値（別の出所＝リフレクション）と、充足 0.5 の値が 1.0 の半分という形から作る。
/// 事前登録 measurements/m2020_20261218_prereg_ns.txt §3・M1＝V1 の LastInputFill を外すと赤。</summary>
[Collection("Instruments")]
public class NsrateV1FillTests
{
    private static readonly MethodInfo Engine = typeof(UtilityAgent).GetMethod("NonSeatValue", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static double EngineV(World w, Region rg, Producer p) => (double)Engine.Invoke(null, [w, rg, p])!;

    [Fact]
    public void V1_計器の1人あたりの付加価値はエンジンと同じく投入の充足を掛ける()
    {
        var w = new Simulation(new Scenario
        {
            Seed = 47, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
            FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
            EducationLaw = EducationLaw.Religious,
        }, new NullAgent()).World;
        w.WorldGoodsPrices = null;
        Assert.NotNull(Engine);
        int checkedN = 0;
        foreach (var rg in w.Regions)
        {
            rg.SlotsPlaced = true;
            foreach (var p in rg.Producers)
            {
                if (p.RecipeName == Simulation.HouseholdRecipeName || p.Bankrupt || p.ConstructionLeft > 0) continue;
                if (p.GoodId < 0 || p.GoodId >= Catalog.RefPrices.Length || p.GoodId >= rg.Markets.Length) continue;
                if (Catalog.IsLaborGood(p.GoodId) || FactoryEquipment.SeatUnits(p, w.Coef, rg.SlotsPlaced)) continue;
                rg.Markets[p.GoodId].Price = 2.0 * Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
                p.Capacity = 10.0; p.HeadsLastMonth = 5.0;
                p.LastInputFill = 1.0;
                double e1 = EngineV(w, rg, p);
                if (!(e1 > 0)) continue;
                p.LastInputFill = 0.5;
                double eHalf = EngineV(w, rg, p);
                double iHalf = Instruments.NsrateV1(w, rg, w.Coef, p);
                Assert.Equal(eHalf, iHalf);
                Assert.Equal(0.5 * e1, iHalf, 12);
                if (++checkedN >= 5) return;
            }
        }
        Assert.True(checkedN >= 1, "v が正になる器の外の作り手が盤面に無い");
    }
}
