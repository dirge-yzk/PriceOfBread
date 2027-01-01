using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2453) c394ins 計器 pxbread_s（助走の月のパンの州ごとの産出・需要・足りない量）：州の行の和が pxgoods_s の国の行と合い、試合の月の行は書かない。
/// 事前登録 measurements/m2453_20270102_prereg_c394ins.txt [3] T4。</summary>
[Collection("Instruments")]
public class PxBreadTableTests
{
    [Fact]
    public void 助走の月の州のパンの行の和は国の行と合う()
    {
        const ulong seed = 1789;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c394ins_pxbread_" + Guid.NewGuid().ToString("N"));
        try
        {
            var sim = new MultiNationSim([.. WorldData.Nations()], seed, _ => new UtilityAgent());
            Instruments.Configure(dir, "イギリス"); Instruments.SelectTables("pxgoods_s,pxbread_s");
            int regions;
            try
            {
                Instruments.Phase(sim, seed, "open");
                sim.StartWarmup(null, 4);
                Instruments.Phase(sim, seed, "warm");
                regions = sim.Nations.Select(n => n.World).First(x => Instruments.NameOf(x) == "イギリス").Regions.Count;
                sim.StepQuarter(); Instruments.Quarter(sim, seed, 0);
            }
            finally { Instruments.Close(sim); }
            (string[] Head, System.Collections.Generic.List<string[]> Rows) Read(string name)
            {
                var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{name}_s{seed}.tsv"));
                return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
            }
            static double D(string x) => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            var (bh, br) = Read("pxbread");
            var (gh, gr) = Read("pxgoods");
            Assert.Equal("time\tnation\tyear\tregion\tproducedQty\tdemandQty\tshortageQty", string.Join('\t', bh));
            Assert.All(br, x => Assert.Equal(bh.Length, x.Length));
            Assert.All(br, x => Assert.StartsWith("w", x[0]));
            int G(string n) => Array.IndexOf(gh, n);
            var nat = gr.Where(x => x[G("goodName")] == Catalog.Goods[Catalog.BreadId].Name && x[0].StartsWith("w")).ToList();
            Assert.True(nat.Count > 0, "前提が崩れた：助走のパンの国の行が無い");
            Assert.Equal(nat.Count * regions, br.Count);
            Assert.True(br.Any(x => D(x[4]) > 0), "前提が崩れた：パンを作る州が無い");
            foreach (var x in nat)
            {
                var part = br.Where(y => y[0] == x[0]).ToList();
                foreach (var (col, i) in new[] { ("lastProducedQty", 4), ("lastDemandQty", 5), ("lastShortageQty", 6) })
                {
                    double want = D(x[G(col)]), got = part.Sum(y => D(y[i]));
                    Assert.True(Math.Abs(got - want) <= 1e-8 * Math.Max(1.0, Math.Abs(want)), $"{x[0]} {col}：国の行 {want}・州の和 {got}");
                }
            }
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
