using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1607) 線 c184fc：計器 slotcmp_s（同じ盤面で旧の式と新の式の工場の能力と産出を並べる）の番人。事前登録 measurements/m1607_20261204_prereg_fc.txt。
/// T1＝旗 0 の盤面で旧の列＝本体の Capacity（ビット）。T2＝旗 1 の盤面で新の列＝本体の Capacity（ビット）。T3＝旗 1 の盤面の旧の列を手の算術で。T4＝表を選ばないと行も積算も組まない（対照つき）。
/// </summary>
[Collection("Instruments")]
public class InstrumentsSlotcmpTests
{
    private const ulong Seed = 1789UL;
    private static string TmpDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_slotcmp_" + Guid.NewGuid().ToString("N"));
    private static double D(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    private static MultiNationSim Board(string dir)
    {
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("slotcmp_s");
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], Seed, _ => new UtilityAgent(), null);
        foreach (var n in sim.Nations) { n.World.Coef.CivilWarLandslideRatio = 0; }
        sim.DiplomacyFrozen = true;
        Instruments.Phase(sim, Seed, "open");
        sim.StartWarmup();
        Instruments.Phase(sim, Seed, "warm");
        return sim;
    }

    private static List<string[]> RunRows(out string[] header)
    {
        string dir = TmpDir();
        int every0 = Instruments.NgEveryYears;
        try
        {
            var sim = Board(dir);
            Instruments.NgEveryYears = 1;
            for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); }
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"slotcmp_s{Seed}.tsv"));
            Assert.Equal(Instruments.SlotcmpHeaderText, lines[0]);
            header = lines[0].Split('\t');
            return lines.Skip(1).Select(l => l.Split('\t')).ToList();
        }
        finally { Instruments.NgEveryYears = every0; Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T2_旗1の盤面で新の列は本体のCapacityとビットで一致する()
    {
        var rows = RunRows(out var h);
        int inw = Array.IndexOf(h, "newCapacity"), ia = Array.IndexOf(h, "actualCapacity"), isl = Array.IndexOf(h, "slotsOn");
        int n = 0;
        foreach (var f in rows)
        {
            if (f[isl] != "1") continue;
            Assert.True(D(f[inw]) == D(f[ia]), $"新の列が本体の Capacity とビットで違う：{f[inw]} 対 {f[ia]}（{f[3]} {f[4]}）");
            n++;
        }
        Assert.True(n > 50, "調べた行 " + n);
        Assert.Contains(rows, f => f[isl] == "1" && D(f[ia]) > 0);
    }

    [Fact]
    public void T3_旗1の盤面の旧の列は手の算術と一致する()
    {
        string dir = TmpDir();
        try
        {
            var sim = Board(dir);
            var w = sim.Nations[0].World;
            Region? reg = null; List<Producer>? pair = null;
            foreach (var r in w.Regions)
            {
                var g = r.Producers.Where(p => FactoryEquipment.Eligible(p) && !p.IsRgo && p.Inputs.Count > 0 && !Catalog.IsMineral(p.GoodId) && !Catalog.IsLaborGood(p.GoodId))
                    .GroupBy(p => p.LaborPopIndex).FirstOrDefault(x => x.Key >= 0 && x.Key < r.Pops.Count && x.Count() >= 2);
                if (g is not null) { reg = r; pair = g.Take(2).ToList(); break; }
            }
            Assert.NotNull(reg); var a = pair![0]; var b = pair[1]; int lp = a.LaborPopIndex;
            foreach (var p in reg!.Producers) if (p.LaborPopIndex == lp) { p.LaborWeight = 0; if (!ReferenceEquals(p, a) && !ReferenceEquals(p, b) && FactoryEquipment.Eligible(p)) p.Bankrupt = true; }
            a.Bankrupt = false; b.Bankrupt = false;
            a.Scale = 30; b.Scale = 10; a.LaborWeight = 2; b.LaborWeight = 6; a.Productivity = 4;
            reg.Pops[lp].Size = 1000;
            var sleep = new byte[reg.Producers.Count];
            var v = Instruments.SlotcmpCompute(reg, a, 2.0, 0.5, sleep, true, true, new Coefficients());
            Assert.NotNull(v);
            // 取り分 30÷40＝0.75・10÷40＝0.25 → 重みの和 2×0.75＋6×0.25＝3 → 比 1.5÷3＝0.5 → 頭数 500 → 旧の能力 1000×0.5×4×2＝4000
            Assert.Equal(0.5, v![Instruments.ScOldFrac]);
            Assert.Equal(500.0, v[Instruments.ScOldHeads]);
            Assert.Equal(4000.0, v[Instruments.ScOldCap]);
            Assert.Equal(2000.0, v[Instruments.ScOldDesired]);   // 採算の比 0.5
            Assert.Equal(2.0, v[Instruments.ScFacs]);
            Assert.Equal(7.0, Simulation.SlotLaborPerHead);
            double l = a.Inputs.First(i => i.GoodId == Catalog.LaborId && i.QtyPerOutput > 0).QtyPerOutput;
            Assert.Equal(30.0 * 7.0 / l * 2.0, v[Instruments.ScNewCap], 9);   // 新の列＝席×λ0÷l×boost
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T5_書く年はprodcap_sと同じ()
    {
        // (2269) c352fi：slotcmp_s の年の列は prodcap_s の年と同じ集合（以前は 1 年遅れて 1791 年の行が 1790 年へ動いた）。手の期待＝prodcap_s が書いた年の集合
        string dir = TmpDir();
        int every0 = Instruments.NgEveryYears;
        try
        {
            Instruments.Configure(dir, "*");
            Instruments.SelectTables("slotcmp_s,prodcap_s");
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], Seed, _ => new UtilityAgent(), null);
            foreach (var n in sim.Nations) { n.World.Coef.CivilWarLandslideRatio = 0; }
            sim.DiplomacyFrozen = true;
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            Instruments.NgEveryYears = 5;
            for (int q = 0; q < 16; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); }
            Instruments.Close(sim);
            HashSet<string> Years(string f) => System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, f)).Skip(1).Select(l => l.Split('\t')[0]).ToHashSet();
            var sc = Years($"slotcmp_s{Seed}.tsv"); var pc = Years($"prodcap_s{Seed}.tsv");
            Assert.True(pc.Count >= 2, "前提：prodcap_s が 2 つ以上の年を書かない");
            Assert.Equal(pc.OrderBy(x => x), sc.OrderBy(x => x));
        }
        finally { Instruments.NgEveryYears = every0; Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T4_表を選ばないと行も積算も組まない()
    {
        string dir = TmpDir();
        int every0 = Instruments.NgEveryYears;
        try
        {
            var sim = Board(dir);
            Instruments.NgEveryYears = 1;
            var w = sim.Nations[0].World;
            var r = w.Regions.First(x => x.Producers.Any(p => FactoryEquipment.Eligible(p) && !p.IsRgo && p.Inputs.Count > 0 && p.LaborPopIndex >= 0));
            var f = r.Producers.First(p => FactoryEquipment.Eligible(p) && !p.IsRgo && p.Inputs.Count > 0 && p.LaborPopIndex >= 0 && !Catalog.IsLaborGood(p.GoodId));
            var sleep = new byte[r.Producers.Count];
            bool Has()
            {
                var v = typeof(Instruments).GetField("SlotcmpAccs", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null)!;
                foreach (var kv in (System.Collections.IEnumerable)v) if (ReferenceEquals(kv.GetType().GetProperty("Key")!.GetValue(kv), w)) return true;
                return false;
            }
            Instruments.SelectTables("nation_s");
            Instruments.Slotcmp(w, r, f, 1.0, 1.0, sleep, true, true);
            Assert.False(Has(), "slotcmp_s を選ばないのに積算が組まれた（入口の閉じが外れている）");
            Instruments.SelectTables("slotcmp_s");
            Instruments.Slotcmp(w, r, f, 1.0, 1.0, sleep, true, true);
            Assert.True(Has(), "対照：slotcmp_s を選ぶと積算が組まれない（試験の前提が崩れた）");
        }
        finally { Instruments.NgEveryYears = every0; Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }
}
