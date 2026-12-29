using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 water_s：短い実走で世界が変わらず、行の数え方が盤面と合う。</summary>
[Collection("Instruments")]
public class WaterInstrumentTests
{
    private static MultiNationSim New() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);

    [Fact]
    public void 実走で行が出て世界は変わらない()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_water_" + Guid.NewGuid().ToString("N"));
        var bare = New(); for (int q = 0; q < 8; q++) bare.StepQuarter();
        Instruments.Configure(dir, "*"); Instruments.SelectTables("water_s");
        var sim = New(); double paidAll = 0;
        try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        Assert.Equal(Of(bare), Of(sim));
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "water_s1789.tsv"), Instruments.WaterHeaderText);
        double D(System.Collections.Generic.IReadOnlyDictionary<string, string> r, string k) => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(6, rows.Count);   // 3 国×2 年
        foreach (var r in rows)
        {
            Assert.Equal(12.0, D(r, "monthsCount")); Assert.Equal(0.0, D(r, "overPaidRegionMonthsCount")); Assert.Equal(0.0, D(r, "badRegionMonthsCount"));
            Assert.True(D(r, "needQty") > 0 && D(r, "orderQty") <= D(r, "needQty") * (1 + 1e-9) && D(r, "soldQty") <= D(r, "orderQty") * (1 + 1e-9), "必要≧注文≧売れた量 でない");
            Assert.True(D(r, "purseBoundRegionMonthsCount") <= D(r, "regionMonthsCount") && D(r, "paidSum") <= D(r, "budgetSum") * (1 + 1e-9));
            Assert.True(D(r, "cementWaterMadeQty") <= D(r, "cementWaterDemandQty") * (1 + 1e-9)); paidAll += D(r, "paidSum");
        }
        Assert.True(paidAll > 0, "前提が崩れた：水を 1 度も買っていない");
        static (double, double)[] Of(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value)).ToArray();
    }
}
