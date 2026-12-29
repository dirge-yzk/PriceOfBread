using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 svcprice_s・losswho_s（段 0）：短い実走で世界が変わらず、行の数え方が盤面と合う。</summary>
[Collection("Instruments")]
public class ServicePriceInstrumentTests
{
    private static MultiNationSim New() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);
    private static double D(IReadOnlyDictionary<string, string> r, string k) => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);
    private static string Dir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_svcprice_" + System.Guid.NewGuid().ToString("N"));

    [Fact]
    public void 実走で行が出て世界は変わらない()
    {
        string dir = Dir();
        var bare = New(); for (int q = 0; q < 8; q++) bare.StepQuarter();
        Instruments.Configure(dir, "*"); Instruments.SelectTables("svcprice_s,losswho_s");
        var sim = New();
        try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        Assert.Equal(Of(bare), Of(sim));
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "svcprice_s1789.tsv"), Instruments.SvcHeaderText);
        Assert.True(rows.Count > 100, $"行 {rows.Count}");
        Assert.All(rows, r => { Assert.Equal(0.0, D(r, "badMonths")); Assert.Equal(0.0, D(r, "crossMonths")); Assert.True(D(r, "months") <= 12 && D(r, "liveMonths") <= D(r, "months")); Assert.True(D(r, "priceOverCostMin") <= D(r, "priceOverCostMax")); Assert.Equal(0.0, D(r, "eduOverMonths")); Assert.InRange(D(r, "fillDemand"), 0, D(r, "demand") * (1 + 1e-9)); Assert.InRange(D(r, "sold"), 0, D(r, "demand") * (1 + 1e-6) + 1e-6); });
        // 最後の年の末の値段は、盤面の値段と同じ
        var region = sim.Nations[0].World.Region; string edu = Catalog.Goods[Catalog.EducationId].Name;
        Assert.Equal(region.Markets[Catalog.EducationId].Price, D(rows.Last(r => r["region"] == region.Name && r["good"] == edu), "priceEnd"), 1e-6 * region.Markets[Catalog.EducationId].Price);
        static (double, double)[] Of(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value)).ToArray();
    }

    /// <summary>手で置いた 1 か月：埋めた額は層ごと、作り手の損は財ごとに出る。費用の 2 倍の値段は〈高い月〉、在庫の厚い月は往復に数えない。</summary>
    [Fact]
    public void 手で置いた月の損の持ち主と値段の比が合う()
    {
        string dir = Dir(); var sim = New(); var w = sim.Nations[0].World; var r = w.Region;
        Instruments.Configure(dir, "*"); Instruments.SelectTables("svcprice_s,losswho_s");
        try
        {
            foreach (var s in r.Producers) { s.LastRevenue = 0; s.LastCost = 0; }
            var water = r.Producers.First(s => s.GoodId == Catalog.InfrastructureId); water.LastCost = 7; water.LastRevenue = 2; water.Capacity = 1e6; water.LastInputFill = 0.4; water.Output = 60;
            double cost = water.MarginalCost * w.CostPriceLevel + water.Inputs.Sum(i => i.QtyPerOutput * r.Markets[i.GoodId].Price);
            var m = r.Markets[Catalog.InfrastructureId]; m.LastDemand = 10; m.LastSold = 4; m.Stock = 0; m.Price = 3 * cost; r.Markets[Catalog.EducationId].LastDemand = 1; r.Markets[Catalog.EducationId].Price = 1e-7;
            Instruments.SvcMonth(w, r);
            m.Stock = 100; m.Price = 9 * cost; Instruments.SvcMonth(w, r);   // 上がったのに、能力 100 万の売り手が全員作る値段＝またいだ月
            foreach (double d in new[] { 0, 30.0, 14.0 }) { m.LastDemand = d; Instruments.SvcMonth(w, r); }   // 注文が消えた月・0 から戻った月・半分未満へ落ちた月
            Instruments.LossWho(w, r, r.Pops[r.InvestorPopIndex], 4);
            foreach (var (claim, budget, paid) in new[] { (5.0, 2.0, 2.0), (1, 2, 1), (5, 0, 0), (5, 2, 2.1) }) Instruments.SvcEdu(w, r, claim, budget, paid);
            Instruments.Quarter(sim, 1789UL, 3);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var row = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "svcprice_s1789.tsv"), Instruments.SvcHeaderText).Where(x => x["region"] == r.Name).ToList();
        var wa = row.Single(x => x["good"] == Catalog.Goods[Catalog.InfrastructureId].Name);
        Assert.Equal(1.0, D(wa, "liveMonths")); Assert.Equal(3.0, D(wa, "priceOverCostMin"), 1e-6); Assert.Equal(3.0, D(wa, "priceOverCostMax"), 1e-6); Assert.Equal(4.0, D(wa, "highMonths")); Assert.Equal(1.0, D(wa, "crossMonths")); Assert.Equal(25.0, D(wa, "waterLoss"), 1e-6);
        Assert.Equal(2.0, D(wa, "halfMonths")); Assert.Equal(1.0, D(wa, "twiceMonths")); Assert.Equal(16.0, D(wa, "sold"), 1e-9); Assert.Equal(5 * w.Coef.InfraNeedPerUrban * r.Pops.Where(p => p.IsUrban).Sum(p => p.Size), D(wa, "waterNeed"), 1e-6);
        Assert.Equal(20.0, D(wa, "overPlanDemand"), 1e-9); Assert.Equal(25.6, D(wa, "fillDemand"), 1e-9); Assert.Equal(0.0, D(wa, "tinyPriceMonths"));   // 計画 60＞欲しい量 10 の 5 倍・届き 0.4
        var ed = row.Single(x => x["good"] == Catalog.Goods[Catalog.EducationId].Name);
        Assert.Equal(5.0, D(ed, "tinyPriceMonths")); Assert.Equal(4.0, D(ed, "eduMonths")); Assert.Equal(3.0, D(ed, "eduFundedMonths")); Assert.Equal(3.0, D(ed, "eduBoundMonths")); Assert.Equal(2.0, D(ed, "eduBoundFundedMonths")); Assert.Equal(1.0, D(ed, "eduOverMonths"));
        var loss = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "losswho_s1789.tsv"), Instruments.LossHeaderText);
        Assert.Equal(4.0, D(loss.Single(x => x["kind"] == "pop"), "amount"), 1e-9);
        Assert.Equal(25.0, D(loss.Single(x => x["kind"] == "good"), "amount"), 1e-9);
        Assert.Equal(Catalog.Goods[Catalog.InfrastructureId].Name, loss.Single(x => x["kind"] == "good")["key"]);
    }

    /// <summary>材料が一部しか届かない時は、採算が満ちる値段（費用の 1.5 倍）に段が 1 つ在る。値段がそこで止まった月は〈またいだ月〉でない。その先まで上がった月は数える。</summary>
    [Fact]
    public void 段の上で止まった月は数えず_その先まで上がった月は数える()
    {
        string dir = Dir(); var sim = New(); var w = sim.Nations[0].World; var r = w.Region;
        Instruments.Configure(dir, "*"); Instruments.SelectTables("svcprice_s,losswho_s");
        try
        {
            var water = r.Producers.First(s => s.GoodId == Catalog.InfrastructureId); water.Capacity = 15; water.LastInputFill = 0.4; water.Output = 6;
            double cost = water.MarginalCost * w.CostPriceLevel + water.Inputs.Sum(i => i.QtyPerOutput * r.Markets[i.GoodId].Price);
            var m = r.Markets[Catalog.InfrastructureId]; m.LastDemand = 10; m.Stock = 0; m.LastProduced = 0;
            foreach (double x in new[] { 1.4, 1.5 + 1e-12, 1.6, 1.5 - 1e-12, 1.4 }) { m.Price = x * cost; Instruments.SvcMonth(w, r); }
            m.Price = 9 * cost; Instruments.SvcMonth(sim.Nations[1].World, r);   // 欲しい量 10：手前は 15×0.4 まで・満ちれば 15。段を丸めの分だけ外した値も、段の上と見る
            Instruments.Quarter(sim, 1789UL, 3);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var row = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "svcprice_s1789.tsv"), Instruments.SvcHeaderText).Single(x => x["region"] == r.Name && x["good"] == Catalog.Goods[Catalog.InfrastructureId].Name);
        Assert.Equal(2.0, D(row, "crossMonths"));   // 1.6 へ上がった月と、1.4 へ下がった月。持ち主が替わった月（最後）は数えない
    }
}
