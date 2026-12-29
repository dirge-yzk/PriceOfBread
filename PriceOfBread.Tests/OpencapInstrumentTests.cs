using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 opencap_s（開幕の扶養力の線の段 0・測りの枝だけ）：点けても世界は変わらず、置く前と後の元の人口と条件が盤面と合う。元の人口が条件と合わない盤では、ずれが出る。</summary>
[Collection("Instruments")]
public class OpencapInstrumentTests
{
    private static MultiNationSim New() => new([WorldData.ByName("ポルトガル"), WorldData.ByName("スペイン")], seed: 1789UL);
    private static double D(IReadOnlyDictionary<string, string> r, string k) => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);
    private static double Anchors(World w) => w.Regions.Sum(r => r.AnchorPopulation);
    private static List<Dictionary<string, string>> Rows(string dir) => SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "opencap_s1789.tsv"), Instruments.OpencapHeaderText);
    private static string Dir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_opencap_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void 点けても世界は変わらず_置く前と後の元の人口と条件が盤面と合う()
    {
        var bare = New(); bare.StartWarmup();
        string dir = Dir(); Instruments.Configure(dir, "*"); Instruments.SelectTables("opencap_s");
        var sim = New(); double[] built = [.. sim.Nations.Select(n => Anchors(n.World))];
        try { Instruments.Phase(sim, 1789UL, "open"); sim.StartWarmup(); Instruments.Phase(sim, 1789UL, "warm"); }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        Assert.Equal(Of(bare), Of(sim));
        var rows = Rows(dir); Assert.Equal(2, rows.Count);
        for (int i = 0; i < 2; i++)
        {
            var r = rows[i]; var w = sim.Nations[i].World; double home = w.Regions.Where(x => x.AnchorPopulation > 0).Sum(x => x.SumPopulation());
            Assert.Equal(1.0, D(r, "anchorBeforeK") / built[i], 1e-8); Assert.Equal(1.0, D(r, "anchorAfterK") / Anchors(w), 1e-8); Assert.Equal(1.0, D(r, "anchorRegionPopK") / home, 1e-8);
            Assert.Equal(1.0, D(r, "livingShare") * D(r, "anchorAfterK") / D(r, "anchorRegionPopK"), 1e-8);
            Assert.InRange(D(r, "livingShare"), 0.5, 0.97); Assert.InRange(Math.Abs(D(r, "residualShare")), 0, 1e-12);
            Assert.Equal((double)w.Regions.Count, D(r, "regionsCount")); Assert.Equal((double)w.Regions.Count(x => x.AnchorPopulation > 0), D(r, "anchorRegionsCount"));
        }
        Assert.True(D(rows[0], "anchorRegionsCount") < D(rows[0], "regionsCount") && D(rows[0], "anchorRegionPopK") < D(rows[0], "popK"), "前提が崩れた：ポルトガルに植民地の州が無い");
        static (double, double)[] Of(MultiNationSim s) => [.. s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops.Select(p => (p.Size, r.AnchorPopulation)))];
    }

    /// <summary>助走の終わりに置いた後、1 国目の元の人口だけを 1.1 倍へ壊した盤：ずれは 1 国目だけ .1。元の人口を全部 0 にした 2 国目は 0（割らない）。</summary>
    [Fact]
    public void 条件と合わない元の人口はずれに出る()
    {
        string dir = Dir(); Instruments.Configure(dir, "*"); Instruments.SelectTables("opencap_s"); var sim = New();
        try
        {
            Instruments.Phase(sim, 1789UL, "open"); sim.StartWarmup();
            foreach (var r in sim.Nations[0].World.Regions) r.AnchorPopulation *= 1.1;
            foreach (var r in sim.Nations[1].World.Regions) r.AnchorPopulation = 0;
            Instruments.OpencapAfter(sim, Instruments.OpencapBefore(sim)!); Instruments.Phase(sim, 1789UL, "warm");
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var rows = Rows(dir); Assert.Equal(0.1, D(rows[0], "residualShare"), 1e-9);
        Assert.Equal(0.0, D(rows[1], "residualShare")); Assert.Equal(0.0, D(rows[1], "anchorRegionPopK"));
        Instruments.SelectTables("nation_s"); try { Assert.Null(Instruments.OpencapBefore(sim)); } finally { Instruments.SelectTables(null); }
    }
}
