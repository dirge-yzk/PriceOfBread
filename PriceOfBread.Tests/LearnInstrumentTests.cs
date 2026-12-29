using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 learn_s（段 0・学費の無い木）：計器を点けても世界は同じビットで進み、学びの列は 0、入りと出の列は 0 でない。</summary>
[Collection("Instruments")]
public class LearnInstrumentTests
{
    private static MultiNationSim New() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);

    [Fact]
    public void 実走で世界は変わらず入りの列が出る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_learn_" + System.Guid.NewGuid().ToString("N"));
        var bare = New(); for (int q = 0; q < 8; q++) bare.StepQuarter();
        Instruments.Configure(dir, "*"); Instruments.SelectTables("learn_s");
        var sim = New();
        try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        Assert.Equal(Of(bare), Of(sim));
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "learn_s1789.tsv"), Instruments.LearnHeaderText);
        double S(params string[] ks) => rows.Sum(r => ks.Sum(k => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture)));
        string[] J = ["eng", "tea", "bur", "doc"];
        double entered = S([.. J.Select(j => j + "InWorkerK")]), all = S([.. J.Select(j => j + "AllInWorkerK")]);
        Assert.True(rows.Count > 50 && entered > 0 && all >= entered * (1 - 1e-9) && S([.. J.Select(j => j + "ExitK")]) > 0, $"行 {rows.Count}・入り {entered}・全ての道 {all}");
        Assert.Equal(0, S("studyWantM1", "studyOrderM2", "studyBoughtM3", "studyPaid", "studyGapQty", "studyLostQty", "engInArtisanK")); Assert.True(S("eduDemandM1") > 0 && S("engToWorkerK") > 0);
        Assert.All(rows, r => Assert.Equal("3", r["months"]));
        static (double, double)[] Of(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value)).ToArray();
    }
}
