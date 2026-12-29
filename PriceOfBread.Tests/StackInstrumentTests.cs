using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 stack_s・stackart_s（段 0）：段 0 で点ける表を全部点けても世界が変わらず、扶養力の中身と、手で置いた月の数え方が盤面と合う。</summary>
[Collection("Instruments")]
public class StackInstrumentTests
{
    private const string Tables = "svcprice_s,losswho_s,nation_s,fiscal_s,subst_s,factory_s,nationgood_s,stack_s,stackart_s,water_s,pop_s,clsflow_s,epi_s";
    private static MultiNationSim New() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);
    private static double D(IReadOnlyDictionary<string, string> r, string k) => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);
    private static string Dir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_stack_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void 段0の表を全部点けても世界は変わらず_扶養力の項の積が扶養力に戻る()
    {
        string dir = Dir();
        var bare = New(); for (int q = 0; q < 8; q++) bare.StepQuarter();
        Instruments.Configure(dir, "*"); Instruments.SelectTables(Tables);
        var sim = New();
        try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        Assert.Equal(Of(bare), Of(sim));
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "stack_s1789.tsv"), Instruments.StackHeaderText);
        Assert.Equal(6, rows.Count);   // 3 国×2 年
        foreach (var r in rows)
        {
            Assert.InRange(D(r, "monthsCount"), 11, 12);
            double k = D(r, "capacityBaselineMeanK") * (1 + D(r, "healthTermMean") + D(r, "urbanTermMean") + D(r, "foodTermMean") + D(r, "sanitationTermMean")) * D(r, "workHoursFactorMean");
            Assert.InRange(k / D(r, "capacityMeanK"), 0.98, 1.02);   // 月の平均どうしの積なので、ぴったりではない
            Assert.True(D(r, "sanitationTermMean") <= 0 && D(r, "urbanTermMean") < 0 && D(r, "foodTermMean") <= 0 && D(r, "healthTermMean") >= 0 && D(r, "popMeanK") > 0);
            Assert.True(D(r, "waterPriceOrderSum") > 0 && D(r, "waterCostOrderSum") > 0 && D(r, "taxLandSum") + D(r, "taxIncomeSum") + D(r, "taxPollSum") + D(r, "taxProgressiveSum") > 0);
            Assert.True(D(r, "careMadeQty") > 0 && D(r, "germKnownMonthsCount") == 0 && D(r, "healthTermAbsMaxBeforeGerm") == 0 && D(r, "carePriceOverCostMaxAfterGerm") == 0); Assert.InRange(D(r, "doctorUseShareMax"), 0.999, 1.001);
            Assert.True(D(r, "eduHomeShortQty") + D(r, "eduStateShortQty") <= D(r, "eduOrderQty") * (1 + 1e-9));
        }
        var art = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "stackart_s1789.tsv"), Instruments.StackArtHeaderText);
        Assert.True(art.Count >= 6 && art.Any(r => D(r, "artisanMadeQty") > 0) && art.All(r => D(r, "marketSoldQty") >= 0));
        Assert.Equal(6, SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "water_s1789.tsv"), Instruments.WaterHeaderText).Count);
        static (double, double)[] Of(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value)).ToArray();
    }

    /// <summary>手で置いた 3 か月：水の値段と費用は注文の重みで足す。国の注文だけが余り、家の足りない量が無い月だけを〈席の開かない月〉に数え、値段が費用の 2 倍を超えた分は別に数える。</summary>
    [Fact]
    public void 手で置いた月の足りない量と扶養力の項が合う()
    {
        string dir = Dir(); var sim = New(); var w = sim.Nations[0].World; var r = w.Region;
        Instruments.Configure(dir, "*"); Instruments.SelectTables("stack_s,stackart_s");
        double water, edu, health, sanit, urban;
        try
        {
            foreach (var x in w.Regions) foreach (var k in x.Markets) { k.LastDemand = 0; k.LastSold = 0; k.LastShortage = 0; }
            water = Cost(Catalog.InfrastructureId); edu = Cost(Catalog.EducationId); Assert.True(water > 0 && edu > 0, "前提が崩れた：作り手の費用が 0");
            var m = r.Markets[Catalog.InfrastructureId]; var e = r.Markets[Catalog.EducationId];
            m.LastDemand = 10; m.Price = 3 * water; e.LastDemand = 10; e.LastSold = 4; e.LastShortage = 6; e.Price = 9 * edu; Instruments.StackRegion(w, r);   // 足りないのは家だけ
            m.LastDemand = 30; m.Price = water; e.LastShortage = 0; Instruments.StackRegion(w, r);   // 足りないのは国だけ・高い
            m.LastDemand = 0; e.Price = edu; Instruments.StackRegion(w, r);   // 足りないのは国だけ・高くない
            urban = w.UrbanShare; health = .48; sanit = w.Coef.SanitationCapacityWeight * urban * (.25 - 1);
            double raw = 1000 * (1 + health - w.Coef.UrbanCapacityPenalty * urban + w.Coef.FoodCapacityWeight * (w.FoodFill - 1) + sanit);
            Instruments.StackPeople(w, raw * 1.1, 1000, .48, .8, .25);
            Instruments.Quarter(sim, 1789UL, 3);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var row = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "stack_s1789.tsv"), Instruments.StackHeaderText).Single();
        Assert.Equal(40.0, D(row, "waterOrderQty"), 1e-9); Assert.Equal(60 * water, D(row, "waterPriceOrderSum"), 1e-6 * water * 60); Assert.Equal(40 * water, D(row, "waterCostOrderSum"), 1e-6 * water * 40);
        Assert.Equal(3.0, D(row, "eduRegionMonthsCount")); Assert.Equal(6.0, D(row, "eduHomeShortQty"), 1e-9); Assert.Equal(12.0, D(row, "eduStateShortQty"), 1e-9); Assert.Equal(2.0, D(row, "eduHiddenRegionMonthsCount")); Assert.Equal(1.0, D(row, "eduHiddenHighRegionMonthsCount"));
        Assert.Equal(1.1, D(row, "workHoursFactorMean"), 1e-9); Assert.Equal(health, D(row, "healthTermMean"), 1e-8); Assert.Equal(sanit, D(row, "sanitationTermMean"), 1e-8); Assert.Equal(1000.0, D(row, "capacityBaselineMeanK"), 1e-6); Assert.Equal(.8, D(row, "doctorCareMean"), 1e-9);
        double Cost(int g) => r.Producers.Where(s => s.GoodId == g && s.LaborPopIndex >= 0).Select(s => s.MarginalCost * w.CostPriceLevel + s.Inputs.Sum(i => i.QtyPerOutput * r.Markets[i.GoodId].Price)).Where(c => c > 0).Min();
    }

    /// <summary>診療の 5 列：知る前の月だけ医療の項の最大を取り、知った後だけ値段÷費用を取る。費用は門の開いた作り方だけ・能力の和は全ての作り方を足す（2 度数えると 1 を超える）。</summary>
    [Fact]
    public void 診療の列が手で置いた月と合う()
    {
        string dir = Dir(); var sim = New(); var w = sim.Nations[0].World; var r = w.Region; int germ = Catalog.DiscoveryRowNamed("細菌学");
        Instruments.Configure(dir, "*"); Instruments.SelectTables("stack_s"); double cost;
        try
        {
            r.Discovered = w.Discovered; var m = r.Markets[Catalog.HealthcareId]; var doc = r.Pops[r.DoctorPopIndex]; doc.Size = 10;
            var old = r.Producers.Single(p => p.GoodId == Catalog.HealthcareId && p.RecipeName == ""); var clean = r.Producers.Single(p => p.RecipeName == "消毒の診療");
            r.Markets[Catalog.MedicineId].Price = 2; r.Markets[Catalog.SoapId].Price = 40; cost = .3 * w.CostPriceLevel + .1 * 2 + .05 * 40;
            m.LastProduced = 7; m.Price = 1e6; old.Capacity = 40; clean.Capacity = 0; Instruments.StackCare(w, r); Instruments.StackPeople(w, 1000, 1000, 1e-9, .8, 1);
            w.Discovered[germ] = true; m.LastProduced = 5; m.Price = 3 * cost; old.Capacity = 20; clean.Capacity = 40; Instruments.StackCare(w, r); Instruments.StackPeople(w, 1000, 1000, .3, .8, 1);
            Instruments.Quarter(sim, 1789UL, 3);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var row = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "stack_s1789.tsv"), Instruments.StackHeaderText).Single();
        Assert.Equal(1.0, D(row, "germKnownMonthsCount")); Assert.Equal(1e-9, D(row, "healthTermAbsMaxBeforeGerm"), 1e-15); Assert.Equal(12.0, D(row, "careMadeQty"), 1e-9);
        Assert.Equal(3.0, D(row, "carePriceOverCostMaxAfterGerm"), 1e-8); Assert.Equal(1.5, D(row, "doctorUseShareMax"), 1e-9);
    }
}
