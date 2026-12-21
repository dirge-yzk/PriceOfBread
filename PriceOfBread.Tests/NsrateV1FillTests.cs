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

    /// <summary>S：助け手 SteerNonSeatSet の Val もエンジンと同じ充足を読む。州の全作り手の充足を 0.5 に置き、同じ POP に相手がいる器の外の候補を率 r に置くと、
    /// エンジンの率（FacilityBuildScore.Signal）が r に戻る（相手の v も充足 0.5 で数えた L を引くため）。M2＝Val の LastInputFill を外すと相手の L がずれて赤。
    /// 期待は置いた率 r（本体の率の関数の出力と比べる＝別の出所）。</summary>
    [Fact]
    public void S_助け手SteerNonSeatSetの率は充足0_5の盤面でエンジンの率に戻る()
    {
        var w = new Simulation(new Scenario
        {
            Seed = 47, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
            FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
            EducationLaw = EducationLaw.Religious,
        }, new NullAgent()).World;
        w.WorldGoodsPrices = null;
        double h = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        int ok = 0;
        foreach (var rg in w.Regions)
        {
            rg.SlotsPlaced = true;
            foreach (var q in rg.Producers)
            {
                q.LastInputFill = 0.5;
                if (q.GoodId < 0 || q.GoodId >= Catalog.RefPrices.Length || q.GoodId >= rg.Markets.Length || Catalog.IsLaborGood(q.GoodId)) continue;
                q.Capacity = 10.0; q.HeadsLastMonth = 5.0;   // 相手の v も頭数の控えが正の枝（充足を読む枝）で数える
                rg.Markets[q.GoodId].Price = 2.0 * Catalog.RefPrices[q.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
            }
            foreach (var p in rg.Producers.ToList())
            {
                if (p.RecipeName == Simulation.HouseholdRecipeName || p.Bankrupt || p.ConstructionLeft > 0) continue;
                if (p.GoodId < 0 || p.GoodId >= Catalog.RefPrices.Length || p.GoodId >= rg.Markets.Length) continue;
                if (Catalog.IsLaborGood(p.GoodId) || FactoryEquipment.SeatUnits(p, w.Coef, rg.SlotsPlaced) || FactoryEquipment.Eligible(p)) continue;
                if (p.LaborPopIndex < 0 || p.LaborPopIndex >= rg.Pops.Count || Discovery.Gate(rg, p) <= 0) continue;
                StateBuildSignalTests.PrepNonSeat(w, rg, p);
                rg.Markets[p.GoodId].Price = 2.0 * Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
                p.Capacity = 10.0; p.HeadsLastMonth = 5.0; p.Output = 3.0; p.LastInputFill = 0.5;
                int pos = rg.Producers.Count(x => x.LaborPopIndex == p.LaborPopIndex && !ReferenceEquals(x, p) && Instruments.NsrateV1(w, rg, w.Coef, x) > 0);
                if (pos < 10) continue;   // 相手の v が率に効く候補だけ（相手の v は置く前から変わらない）
                double target = 2.0 * h;
                StateBuildSignalTests.SteerNonSeat(w, rg, p, target);
                double got = UtilityAgent.FacilityBuildScore(w, rg, p).Signal;
                Assert.Equal(target, got, 12);
                if (++ok >= 3) return;
            }
        }
        Assert.True(ok >= 1, "相手の v が正の作り手を 10 以上持つ候補が盤面に無い");
    }
}
