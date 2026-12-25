using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2284) c355sm 波353 の起票の小物（世界の結果は変えない）。期待は盤面に置いた値から手で作る。事前登録 measurements/m2284_20261225_prereg_sm.txt [3]。
/// </summary>
[Collection("Instruments")]
public class InstrumentFixes2284Tests
{
    private const ulong Seed = 2284UL;

    // ---- T1（0 の 337）遊びの箱の産地：作った量は規模をもう一度掛けない ----
    [Fact]
    public void T1_産地の作った量は規模を掛けず_作った量0の州は出ない()
    {
        var sim = new MultiNationSim([NationConfig.Britain()], Seed, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        int gid = w.Regions.SelectMany(r => r.Producers).GroupBy(p => p.GoodId).First(g => w.Regions.Count(r => r.Producers.Count(p => p.GoodId == g.Key) >= 1) >= 2).Key;
        var regs = w.Regions.Where(r => r.Producers.Any(p => p.GoodId == gid)).Take(2).ToArray();
        Assert.Equal(2, regs.Length);
        foreach (var r in w.Regions) foreach (var p in r.Producers.Where(p => p.GoodId == gid)) { p.Scale = 0; p.Output = 0; p.LastInputFill = 1.0; }
        var a = regs[0].Producers.First(p => p.GoodId == gid); var b = regs[1].Producers.First(p => p.GoodId == gid);
        a.Scale = 2.0; a.Output = 6.0; a.LastInputFill = 1.0;   // 作った量 6（規模は掛けない）
        b.Scale = 3.0; b.Output = 5.0; b.LastInputFill = 0.0;   // 材料が 0＝作った量 0＝出ない
        var sites = Metrics.GoodSites(w, gid);
        Assert.Single(sites);
        Assert.Equal(regs[0].Name, sites[0].Region);
        Assert.Equal(2.0, sites[0].Scale, 9);
        Assert.Equal(6.0, sites[0].Made, 9);   // 手の数：6（規模 2 を掛けた 12 ではない）
        b.LastInputFill = 1.0;
        var both = Metrics.GoodSites(w, gid);
        Assert.Equal(2, both.Count);
        Assert.Equal(5.0, both.Single(s => s.Region == regs[1].Name).Made, 9);   // 規模 3 の州も 15 でなく 5
    }
}
