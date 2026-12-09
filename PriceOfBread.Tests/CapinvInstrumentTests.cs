using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1255) 線 c128ci：計器 capinv_s の番人。事前登録 measurements/m1255_20261120_prereg_ci.txt。
/// T1＝各行の列の数＝見出しの列の数。T4＝本国格だけを数える。(1750) c223se 送電網を消したので T2（影と本物の差）・T3（劣化のリテラル）は消した。
/// </summary>
[Collection("Instruments")]
public class CapinvInstrumentTests
{
    private const ulong Seed = 1789UL;

    private static (MultiNationSim sim, string dir) Run(int quarters)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_capinv_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("capinv_s");
        int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = 1;
        MultiNationSim sim;
        try
        {
            sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], Seed, _ => new UtilityAgent(), null);
            sim.DiplomacyFrozen = true;
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); } }
            finally { Instruments.Close(sim); }
        }
        finally { Instruments.NgEveryYears = every0; Instruments.SelectTables(null); Instruments.Configure(null, null); }
        return (sim, dir);
    }

    [Fact]
    public void T1_RowColumnCountsMatchHeader()
    {
        var (_, dir) = Run(8);
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"capinv_s{Seed}.tsv"));
        Assert.True(lines.Length >= 3, "header plus rows: " + lines.Length);
        Assert.Equal(Instruments.CapinvHeaderText, lines[0]);
        int cols = lines[0].Split('\t').Length;
        Assert.Equal(4 + Instruments.CapinvColNames.Length, cols);
        for (int i = 1; i < lines.Length; i++) Assert.Equal(cols, lines[i].Split('\t').Length);
    }

    [Fact]
    public void T4_CountsHomeRegionsOnly()
    {
        // (1750) c223se 送電網の列は送電網ごと消した＝本国格だけを数えることは工場の利潤の列で見る（試験が自分で州の利潤を足す）。
        var (sim, _) = Run(2);
        var w = sim.Nations[0].World;
        int iN = Array.IndexOf(Instruments.CapinvColNames, "homeRegionCount");
        int iProfit = Array.IndexOf(Instruments.CapinvColNames, "ownFactoryProfitPerMonth");
        var r = w.Regions.First(x => x.Tier != RegionTier.Colonial);
        double rProfit = 0;
        foreach (var s in r.Producers) { if (s.Bankrupt || !s.BuysLabor) continue; double pr = s.LastRevenue - s.LastCost; if (pr > 0) rProfit += pr; }
        var before = Instruments.CapinvRow(w);
        var tier0 = r.Tier;
        try
        {
            r.Tier = RegionTier.Colonial;
            var after = Instruments.CapinvRow(w);
            Assert.Equal(before[iN] - 1, after[iN]);
            Assert.True(Math.Abs(after[iProfit] - (before[iProfit] - rProfit)) <= 1e-9 * Math.Max(1.0, before[iProfit]), $"利潤 前 {before[iProfit]}・後 {after[iProfit]}・州 {rProfit}");
        }
        finally { r.Tier = tier0; }
    }
}
