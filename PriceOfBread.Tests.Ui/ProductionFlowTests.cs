using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>生産の「財の流れ」の形（作者の指示 2026-12-05・試作）の番人：材料と加工先の表（SimCore/Display/ProductionFlow）。
/// 機構と不変条件だけを見る（見た目は --uishot が見る）。行は呼ぶ側が選んだ財で作る＝TableCatalog に載せない表なので、名前の規則はここで当てる。</summary>
public class ProductionFlowTests
{
    private static (MultiNationSim Sim, World W, IReadOnlyList<GoodLine> All) Board(int quarters)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        for (int q = 0; q < quarters; q++) sim.StepQuarter();
        var w = sim.Nations[0].World;
        var all = ProductionTables.AllLines(sim, w, ProductionStats.Collect(w), ProductionDiag.UnavailableGoods(sim, w.Coef));
        return (sim, w, all);
    }

    private static int Id(string name) => Array.FindIndex(Catalog.Goods, g => g.Name == name);

    [Fact]
    public void 列の鍵と名前は規則に合い_数の列は単位を持ち_行の鍵は表の中で重ならない()
    {
        var (sim, w, all) = Board(4);
        foreach (int g in Enumerable.Range(0, Catalog.Goods.Length))
        {
            var mats = ProductionFlow.Materials(w, g, all);
            var uses = ProductionFlow.Uses(w, g, all);
            foreach (var t in new ITable[] { ProductionFlow.MaterialTable with { Rows = (_, _) => mats }, ProductionFlow.UseTable with { Rows = (_, _) => uses } })
            {
                Assert.True(DisplayNames.IsValid(t.Name), $"表の名前が規則に合わない: {t.Key}");
                Assert.Equal(t.ColumnInfos.Count, t.ColumnInfos.Select(c => c.Key).Distinct().Count());
                foreach (var c in t.ColumnInfos)
                {
                    Assert.True(DisplayNames.IsValid(c.Name), $"{t.Key} の列の名前が規則に合わない: {c.Name}");
                    if (c.Kind == ColumnKind.Number) Assert.NotNull(c.Unit);
                }
                var data = t.Read(sim, w);
                Assert.Equal(data.Rows.Count, data.Rows.Select(r => r.Key).Distinct().Count());
            }
        }
    }

    [Fact]
    public void 材料の必要量は_自国の作り手の産出と投入の係数の積の和に一致する()
    {
        var (_, w, all) = Board(4);
        int steel = Id("鋼");
        Assert.True(steel >= 0);
        var mats = ProductionFlow.Materials(w, steel, all);
        Assert.NotEmpty(mats);
        foreach (int m in mats.Select(x => x.Good).Distinct())
        {
            double expect = 0;
            foreach (var rg in w.Regions)
                foreach (var p in rg.Producers)
                    if (p.GoodId == steel && !p.Bankrupt)
                        foreach (var inp in p.Inputs) if (inp.GoodId == m) expect += p.Output * inp.QtyPerOutput;
            Assert.Equal(expect, mats.Where(x => x.Good == m).Sum(x => x.Need), 9);
        }
    }

    [Fact]
    public void 加工先は選んだ財を材料に持つ財で_使用量は作り手の産出と投入の係数の積の和に一致する()
    {
        var (_, w, all) = Board(4);
        int coal = Id("石炭");
        var uses = ProductionFlow.Uses(w, coal, all).Where(u => !u.IsPop).ToList();
        Assert.Contains(uses, u => u.Good == Id("鋼"));
        foreach (var u in uses)
        {
            Assert.True(Catalog.Goods[u.Good].Inputs.Any(i => i.GoodId == coal)
                        || w.Regions.Any(rg => rg.Producers.Any(p => p.GoodId == u.Good && p.Inputs.Any(i => i.GoodId == coal))), $"{u.Name} は石炭を使わない");
            double expect = 0;
            foreach (var rg in w.Regions)
                foreach (var p in rg.Producers)
                    if (p.GoodId == u.Good && !p.Bankrupt)
                        foreach (var inp in p.Inputs) if (inp.GoodId == coal) expect += p.Output * inp.QtyPerOutput;
            Assert.Equal(expect, u.Use, 9);
        }
    }

    [Fact]
    public void 素材は材料を持たず_国民が買う財は加工先の先頭に国民の行を持つ()
    {
        var (_, w, all) = Board(2);
        Assert.Empty(ProductionFlow.Materials(w, Id("麦"), all));
        var bread = ProductionFlow.Uses(w, Id("パン"), all);
        Assert.True(bread.Count > 0 && bread[0].IsPop);
        Assert.Equal(-1, ProductionFlow.GoodOfKey("pop"));
        Assert.Equal(12, ProductionFlow.GoodOfKey("12-1"));
    }
}
