using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1945) c275ws 水道局の作り手の投入は財の行（上下水道）を読む。事前登録 measurements/m1945_20261216_prereg_ws.txt の T1・T2。材料の量の期待は measurements/fx_waterprice_20270102_prereg.txt の P7（壊し⑥＝鉄を鋼へ戻すと赤）。</summary>
public class SewerBureauInputsTests
{
    private static Producer Bureau()
    {
        var sim = new Simulation(new Scenario
        {
            Seed = 7, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
            FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
            EducationLaw = EducationLaw.Religious,
        }, new NullAgent());
        return sim.World.Regions[0].Producers.Single(p => p.GoodId == Catalog.InfrastructureId && p.RecipeName == "水道局");
    }

    [Fact]
    public void T1_投入は財の行の投入に労働力と高度労働力を足した並びと同じ()
    {
        var row = Catalog.Goods[Catalog.InfrastructureId].Inputs;
        Assert.True(row.Length >= 2);
        var got = Bureau().Inputs;
        Assert.Equal(row.Length + 2, got.Count);
        for (int i = 0; i < row.Length; i++) Assert.Equal(row[i], got[i]);
        Assert.Equal(Catalog.LaborId, got[row.Length].GoodId);
        Assert.Equal(Catalog.AdvLaborId, got[row.Length + 1].GoodId);
    }

    [Fact]
    public void T2_手で書いた期待の量と一致する()
    {
        var got = Bureau().Inputs;
        Assert.Equal(4, got.Count);
        Assert.Equal((Catalog.CementId, 0.4), (got[0].GoodId, got[0].QtyPerOutput));
        Assert.Equal((Catalog.IronId, 0.25), (got[1].GoodId, got[1].QtyPerOutput));   // P7 本管は鋳鉄（前は 鋼 .2）
        Assert.Equal((Catalog.LaborId, Catalog.LaborPerOutputOf(Catalog.InfrastructureId)), (got[2].GoodId, got[2].QtyPerOutput));
        Assert.Equal((Catalog.AdvLaborId, 0.2), (got[3].GoodId, got[3].QtyPerOutput));
    }
}
