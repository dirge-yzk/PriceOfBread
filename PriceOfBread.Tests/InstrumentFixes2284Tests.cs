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

    // ---- T2（0 の 341）州の移りの控えは、表を選ばない走りで空 ----
    private static bool Has(string field, object key)
    {
        var v = typeof(Instruments).GetField(field, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null)!;
        foreach (var kv in (System.Collections.IEnumerable)v) if (ReferenceEquals(kv.GetType().GetProperty("Key")!.GetValue(kv), key)) return true;
        return false;
    }

    /// <summary>イギリスの州を意志つきでフランスへ割譲し、建設中の作り手の着工と完成も直に呼んで 2 四半期進める。選びは引数。</summary>
    private static (string Dir, World Uk, Producer Own) Scenario(string? sel)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fx2284_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables(sel);
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789UL, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        try
        {
            Instruments.Phase(sim, 1789UL, "open"); sim.StartWarmup(); Instruments.Phase(sim, 1789UL, "warm");
            var r = uk.Regions.First(x => x.Id != 0 && x.Tier == RegionTier.Core);
            var pr = r.Producers.First(x => !x.Bankrupt);
            pr.BuiltScale = 1.0 * uk.Coef.FactoryBuildScale; pr.StateTarget = 3; pr.ConstructionLeft = 5;
            var own = fr.Regions[0].Producers.First(x => !x.Bankrupt);
            Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
            Instruments.InheritParStarted(fr, fr.Regions[0], own);   // 受け手の自前の着工（着工の口を直に呼ぶ）
            Instruments.InheritParCompleted(fr, pr);
            for (int q = 0; q < 2; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); }
            return (dir, uk, own);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T2_州の移りの控えは表を選ばない走りで空_選ぶと溜まり表の字は全表の走りと同じ()
    {
        string[] stores = ["InheritAccs", "InheritRegs", "InheritOwnStarts"];
        var none = Scenario("nation_s");
        var all = Scenario(null);
        var one = Scenario("inheritintent_s");
        var par = Scenario("inheritpar_s");
        var both = Scenario("inheritintent_s,inheritpar_s");
        try
        {
            object Key(string s, (string Dir, World Uk, Producer Own) x) => s == "InheritAccs" ? x.Uk : s == "InheritRegs" ? x.Uk.Diplomacy! : x.Own;
            foreach (var s in stores)
            {
                Assert.False(Has(s, Key(s, none)), $"表を選ばない走りで {s} に控えが溜まった（入口の閉じが外れている）");
                Assert.True(Has(s, Key(s, all)), $"対照：全表の走りで {s} が溜まらない（試験の前提が崩れた）");
                Assert.True(Has(s, Key(s, one)) || s == "InheritOwnStarts", $"inheritintent_s だけの走りで {s} が溜まらない（門の条件が足りない）");
                Assert.True(Has(s, Key(s, par)), $"inheritpar_s だけの走りで {s} が溜まらない（門の条件が足りない）");
            }
            string F(string dir, string t) => System.IO.File.ReadAllText(System.IO.Path.Combine(dir, $"{t}_s1789.tsv"));
            Assert.True(F(all.Dir, "inheritintent").Split('\n').Any(l => l.StartsWith("E\t")), "対照：全表の走りの inheritintent_s に事象の行が無い");
            Assert.Equal(F(all.Dir, "inheritintent"), F(both.Dir, "inheritintent"));
            Assert.Equal(F(all.Dir, "inheritpar"), F(both.Dir, "inheritpar"));
        }
        finally { foreach (var x in new[] { none, all, one, par, both }) try { System.IO.Directory.Delete(x.Dir, true); } catch { } }
    }
}
