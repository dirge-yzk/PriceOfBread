using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1654) c196dr I1：計器 discstale_s（発見の判定の段の頭で、州の解禁の表が自国の配列でない州と印の国を数える）。
/// 盤面は試験の中で置く（3 国・全ての州を自国の配列へ向けた後に、割譲の直後の州・消えた国の配列の州・null の州を手で置く）。
/// 呼びは本物の口（<see cref="MultiNationSim.ForEachDiscoveryStep"/> の頭）を通す。期待値は手で数えた値と、別の実装の印（試験の側の DiscoveredFollowsOwnerTests.StaleReaders・(1659) までエンジンの DiscStaleReaders）の数。
/// 事前登録 measurements/m1654_20261206_prereg_dr.txt [6]・[7] I1。
/// </summary>
[Collection("Instruments")]
public class DiscStaleInstrumentTests
{
    [Fact]
    public void I1_置いた盤面で印の国と州を数え別の実装の印と一致する()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ds_" + System.Guid.NewGuid().ToString("N"));
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var ws = sim.Nations.Select(x => x.World).ToArray();
        foreach (var w in ws) foreach (var r in w.Regions) r.Discovered = w.Discovered;   // 月の決算の後と同じ
        string[] lines;
        int readers;
        try
        {
            Instruments.SelectTables("discstale_s"); Instruments.Configure(dir, "*");
            Instruments.Phase(sim, 1789UL, "open");
            sim.ForEachDiscoveryStep(_ => { });   // 呼び 1：きれいな盤面
            Assert.True(ws[2].Regions.Count >= 2 && ws[1].Regions.Count >= 3, "前提が崩れた：州が足りない");
            ws[2].Regions[1].Discovered = ws[0].Discovered;                      // 割譲の直後と同じ（国 2 の州が国 0 の配列）
            ws[1].Regions[1].Discovered = new bool[ws[1].Discovered.Length];     // 消えた国の配列（どの生きた国も持たない）
            ws[1].Regions[2].Discovered = null;                                  // 植民の直後と同じ（null）
            readers = DiscoveredFollowsOwnerTests.StaleReaders(sim)?.Count(b => b) ?? 0;
            sim.ForEachDiscoveryStep(_ => { });   // 呼び 2：置いた盤面
            Instruments.Close(sim);
            lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "discstale_s1789.tsv"));
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
        try { System.IO.Directory.Delete(dir, true); } catch { }
        var head = lines[0].Split('\t');
        int C(string name) { int i = System.Array.IndexOf(head, name); Assert.True(i >= 0, $"列 {name} が無い"); return i; }
        var q = lines.Skip(1).Select(l => l.Split('\t')).Where(c => c[0] == "Q").ToArray();
        var rr = lines.Skip(1).Select(l => l.Split('\t')).Where(c => c[0] == "R").ToArray();
        Assert.Equal(2, q.Length);
        Assert.Equal(new[] { "1", "3", "0", "0", "0", "0", "0" }, new[] { q[0][C("call")], q[0][C("nations")], q[0][C("staleNations")], q[0][C("staleRegions")], q[0][C("deadRegions")], q[0][C("nullRegions")], q[0][C("sharedNations")] });
        Assert.Equal(new[] { "2", "3", "2", "1", "1", "1", "0" }, new[] { q[1][C("call")], q[1][C("nations")], q[1][C("staleNations")], q[1][C("staleRegions")], q[1][C("deadRegions")], q[1][C("nullRegions")], q[1][C("sharedNations")] });
        Assert.Equal(2, readers);   // 別の実装（試験の側の印の述語）の数と同じ
        Assert.Equal(readers.ToString(), q[1][C("staleNations")]);
        Assert.Equal(2, rr.Length);
        Assert.Contains(rr, c => c[C("region")] == ws[2].Regions[1].Name && c[C("pointsTo")] != "dead" && c[C("call")] == "2");
        Assert.Contains(rr, c => c[C("region")] == ws[1].Regions[1].Name && c[C("pointsTo")] == "dead");
    }
}
