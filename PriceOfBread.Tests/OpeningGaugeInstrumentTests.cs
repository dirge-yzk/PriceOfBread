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
            Assert.DoesNotContain(ml.Skip(1), l => l.Split('\t')[mT] == "d1");   // (2046) d1 の行は消した（作りの上で opened の写し）
            foreach (var t in new[] { "opened", "m1", "m2", "m3", "q0", "q1", "q2", "q3", "q4", "q5", "q6", "q7" })
            {
                var rows = ml.Skip(1).Select(l => l.Split('\t')).Where(c => c[mT] == t).ToList();
                var got = rows.Select(c => c[mN]).ToHashSet();
                Assert.True(names.IsSubsetOf(got), $"市場の表の時点 {t}：行の無い国 {string.Join(",", names.Except(got).Take(5))}");
                Assert.True(rows.Select(c => c[mG]).Distinct().Count() >= 7, $"市場の表の時点 {t}：財が 7 種に満たない");
                int mR = Array.IndexOf(mh, "region");
                var sumRows = rows.Where(c => c[mR] == "*SUM*").ToList();   // (2046) 国×財の和の行
                Assert.True(names.IsSubsetOf(sumRows.Select(c => c[mN]).ToHashSet()), $"市場の表の時点 {t}：和の行の無い国");
                Assert.True(sumRows.Count >= names.Count * 7 * 0.9, $"市場の表の時点 {t}：和の行 {sumRows.Count}");
                rows = rows.Where(c => c[mR] != "*SUM*").ToList();
                int expect = sim.Nations.Sum(n => n.World.Regions.Count) * 7;
                Assert.True(rows.Count >= expect * 0.95, $"市場の表の時点 {t}：行 {rows.Count} / 期待 {expect}");
            }
            _out.WriteLine($"国の表 {nl.Count - 1} 行・市場の表 {ml.Count - 1} 行・国 {names.Count}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    static double P(string s) => s == "nan" ? double.NaN : double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static void Near(double want, string got, string what)
    {
        double g = P(got);
        if (double.IsNaN(want)) { Assert.True(double.IsNaN(g), what + " NaN のはず：" + got); return; }
        Assert.True(Math.Abs(g - want) <= 1e-8 * Math.Max(1, Math.Abs(want)), $"{what}：期待 {want:G12}・計器 {got}");
    }

    /// <summary>(2046) c299og 足した列：q3 の行を、試験が盤面から自分で読んだ値と突き合わせる（開いた時点の予算は試験が StartWarmup の直後に控える）。
    /// ⚠突然変異 μ1（中央を最小で書く）と μ2（予算の変わりを直前の月と比べる）で赤。</summary>
    [Fact]
    public void T3_足した列がq3の行で盤面の読みと一致する()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_opening3_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("opening_s,openmk_s");
            var sim = new MultiNationSim(WorldData.Nations(), Seed, _ => new UtilityAgent());
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            var opened = sim.Nations.ToDictionary(n => Instruments.NameOf(n.World), n => new[] { n.World.ArmyUpkeep.Value, n.World.NavyUpkeep.Value, n.World.EducationSpending, n.World.AdminSpending, n.World.TaxRate.Value });
            for (int q = 0; q < 4; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); }
            var nl = ReadShared(System.IO.Path.Combine(dir, $"opening_s{Seed}.tsv"));
            var h = nl[0].Split('\t'); int Ix(string c) { int i = Array.IndexOf(h, c); Assert.True(i >= 0, "列が無い：" + c); return i; }
            int iT = Ix("time"), iN = Ix("nation");
            var q3 = nl.Skip(1).Select(l => l.Split('\t')).Where(c => c[iT] == "q3").ToDictionary(c => c[iN]);
            Assert.True(q3.Count >= 61, "前提：q3 の国の行 61");
            int medNeMin = 0, budMoved = 0, factoryNations = 0;
            foreach (var n in sim.Nations)
            {
                var w = n.World; string nm = Instruments.NameOf(w); var c = q3[nm];
                int pops = 0, landPos = 0;
                foreach (var r in w.Regions) foreach (var p in r.Pops) { pops++; if (p.LandRentPerMonth.Value + p.LandTaxBasisAdjPerMonth.Value > 0) landPos++; }
                Near(pops > 0 ? (double)landPos / pops : double.NaN, c[Ix("landTaxBaseShare")], nm + " landTaxBaseShare");
                var ratios = new List<double>(); int placed = 0;
                foreach (var r in w.Regions)
                {
                    if (!r.SlotsPlaced) continue; placed++;
                    double hd = 0, sc = 0;
                    foreach (var s in r.Producers) if (FactoryEquipment.Eligible(s) && !s.Bankrupt) { hd += s.HeadsLastMonth; sc += s.Scale; }
                    if (sc > 0) ratios.Add(hd / sc);
                }
                ratios.Sort();
                Near(placed, c[Ix("factoryRegionN")], nm + " factoryRegionN");
                double med = ratios.Count == 0 ? double.NaN : ratios.Count % 2 == 1 ? ratios[ratios.Count / 2] : (ratios[ratios.Count / 2 - 1] + ratios[ratios.Count / 2]) / 2;
                Near(med, c[Ix("factoryFillMedian")], nm + " factoryFillMedian");
                Near(ratios.Count == 0 ? double.NaN : ratios.First(), c[Ix("factoryFillMin")], nm + " factoryFillMin");
                Near(ratios.Count == 0 ? double.NaN : ratios.Last(), c[Ix("factoryFillMax")], nm + " factoryFillMax");
                if (ratios.Count > 0) factoryNations++;
                if (ratios.Count >= 2 && Math.Abs(med - ratios[0]) > 1e-6) medNeMin++;
                var ob = opened[nm]; var now = new[] { w.ArmyUpkeep.Value, w.NavyUpkeep.Value, w.EducationSpending, w.AdminSpending, w.TaxRate.Value };
                string[] cols = ["dArmyUpkeepFromOpened", "dNavyUpkeepFromOpened", "dEducationSpendingFromOpened", "dAdminSpendingFromOpened", "dTaxRateFromOpened"];
                for (int k = 0; k < 5; k++) { Near(now[k] - ob[k], c[Ix(cols[k])], nm + " " + cols[k]); if (Math.Abs(now[k] - ob[k]) > 1e-9) budMoved++; }
                double want = w.Region is { } cap ? w.Coef.NavalFuelPerGauge * (w.SelfPower?.FleetGauge ?? 0) * Math.Clamp(w.NavyUpkeep.Value, 0, 1) * Discovery.GoodGate(cap, w.Coef.ShipTier2GoodId) : 0.0;
                Near(want, c[Ix("navalFuelWant")], nm + " navalFuelWant");
            }
            Assert.True(factoryNations >= 10, $"前提：工場の席が置かれた国 {factoryNations}");
            Assert.True(medNeMin >= 1, "前提：中央と最小が違う国が 1 つ以上（中央を最小で書く突然変異を見分ける）");
            Assert.True(budMoved >= 10, $"前提：予算の割り振りが開いた時点から動いた欄 {budMoved}（直前の月との比べを見分ける）");
            int iF = Ix("famineDeathsMonth");
            foreach (var t in new[] { "m1", "m2", "m3" })
                foreach (var c in nl.Skip(1).Select(l => l.Split('\t')).Where(c => c[iT] == t)) { double f = P(c[iF]); Assert.True(double.IsNaN(f) || f >= 0, "飢えの死の月の値は NaN か 0 以上"); }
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
