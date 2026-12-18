using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2037) c296og 開幕の物差しの計器 opening_s・openmk_s（事前登録 measurements/m2037_20261218_prereg_og.txt の T1・T2）。
/// T1：2 表を点けて 1 種・8 四半期を回すと、全ての国の行が全ての時点で埋まり、市場の州行が全ての時点で埋まる。
/// T2：表を選んだ時と選ばない時で 8 四半期後の盤面（全州の市場の Stock・Price・層の Savings）がビットで一致する。
/// ⚠突然変異 μ1（opened の書きを外す）で T1 が赤・μ2（計器の中で市場の Price を 1 回書き換える）で T2 が赤。</summary>
[Collection("Instruments")]
public class OpeningGaugeInstrumentTests
{
    private readonly ITestOutputHelper _out;
    public OpeningGaugeInstrumentTests(ITestOutputHelper o) { _out = o; }
    const ulong Seed = 1789; const int Quarters = 8;

    static MultiNationSim Run(bool ins)
    {
        var sim = new MultiNationSim(WorldData.Nations(), Seed, _ => new UtilityAgent());
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        if (ins) Instruments.Phase(sim, Seed, "open");
        sim.StartWarmup();
        if (ins) Instruments.Phase(sim, Seed, "warm");
        for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); if (ins) Instruments.Quarter(sim, Seed, q); }
        return sim;
    }

    [Fact]
    public void T1_61国の行が全ての時点で埋まる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_opening_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("opening_s,openmk_s");
            var sim = Run(true);
            int nNat = sim.Nations.Count;
            Assert.True(nNat >= 61, "前提：61 国");
            var names = sim.Nations.Select(n => Instruments.NameOf(n.World)).ToHashSet();
            string pn = System.IO.Path.Combine(dir, $"opening_s{Seed}.tsv"), pm = System.IO.Path.Combine(dir, $"openmk_s{Seed}.tsv");
            var nl = ReadShared(pn); var ml = ReadShared(pm);
            var nh = nl[0].Split('\t'); int iT = Array.IndexOf(nh, "time"), iN = Array.IndexOf(nh, "nation");
            foreach (var t in new[] { "built", "opened", "m1", "m2", "m3", "q3" })
            {
                var got = nl.Skip(1).Select(l => l.Split('\t')).Where(c => c[iT] == t).Select(c => c[iN]).ToHashSet();
                Assert.True(names.IsSubsetOf(got), $"国の表の時点 {t}：行の無い国 {string.Join(",", names.Except(got).Take(5))}（{got.Count}/{names.Count}）");
            }
            var mh = ml[0].Split('\t'); int mT = Array.IndexOf(mh, "time"), mN = Array.IndexOf(mh, "nation"), mG = Array.IndexOf(mh, "good");
            foreach (var t in new[] { "opened", "d1", "m1", "m2", "m3", "q0", "q1", "q2", "q3", "q4", "q5", "q6", "q7" })
            {
                var rows = ml.Skip(1).Select(l => l.Split('\t')).Where(c => c[mT] == t).ToList();
                var got = rows.Select(c => c[mN]).ToHashSet();
                Assert.True(names.IsSubsetOf(got), $"市場の表の時点 {t}：行の無い国 {string.Join(",", names.Except(got).Take(5))}");
                Assert.True(rows.Select(c => c[mG]).Distinct().Count() >= 7, $"市場の表の時点 {t}：財が 7 種に満たない");
                int expect = sim.Nations.Sum(n => n.World.Regions.Count) * 7;
                Assert.True(rows.Count >= expect * 0.95, $"市場の表の時点 {t}：行 {rows.Count} / 期待 {expect}");
            }
            _out.WriteLine($"国の表 {nl.Count - 1} 行・市場の表 {ml.Count - 1} 行・国 {names.Count}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    static List<string> ReadShared(string p)
    {
        using var fs = new System.IO.FileStream(p, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete);
        using var sr = new System.IO.StreamReader(fs);
        var l = new List<string>(); string? s; while ((s = sr.ReadLine()) is not null) l.Add(s);
        return l;
    }

    static List<long> Fingerprint(MultiNationSim sim)
    {
        var f = new List<long>();
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                foreach (var m in r.Markets) { f.Add(BitConverter.DoubleToInt64Bits(m.Stock)); f.Add(BitConverter.DoubleToInt64Bits(m.Price)); }
                foreach (var p in r.Pops) f.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value));
            }
        return f;
    }

    [Fact]
    public void T2_表を選んだ時と選ばない時で8四半期後の盤面がビットで一致する()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_opening2_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(null, null);
            var fOff = Fingerprint(Run(false));
            Instruments.Configure(dir, "*"); Instruments.SelectTables("opening_s,openmk_s");
            var fOn = Fingerprint(Run(true));
            Assert.True(fOff.Count > 1000, "前提：比べる値が少なすぎる");
            Assert.Equal(fOff.Count, fOn.Count);
            int diff = 0; for (int i = 0; i < fOff.Count; i++) if (fOff[i] != fOn[i]) diff++;
            Assert.Equal(0, diff);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
