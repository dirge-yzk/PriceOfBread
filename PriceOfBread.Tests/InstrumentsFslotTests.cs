using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1586) 線 c180fm：計器 fslot_s（工場の器の読みの材料）の番人。事前登録 measurements/m1586_20261204_prereg_fm.txt。
/// T1＝netMean が gross−hurdle の月平均。T2＝builtUnits が ConsRegionPaid の和。T3＝slotsIfPlaced が手で置いた頭数×Productivity×l÷λ0。
/// T4＝表を選ばないと積算が走らない。T5＝対照：全表の走りで正の行数が出て、行ごとに net＝gross−hurdle。
/// </summary>
[Collection("Instruments")]
public class InstrumentsFslotTests
{
    private const ulong Seed = 1789UL;

    private static MultiNationSim Board(string dir)
    {
        Instruments.Configure(dir, "*");
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], Seed, _ => new UtilityAgent(), null);
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        Instruments.Phase(sim, Seed, "open");
        sim.StartWarmup();
        Instruments.Phase(sim, Seed, "warm");
        return sim;
    }
    private static string TmpDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fslot_" + Guid.NewGuid().ToString("N"));
    private static int Col(string name) => Array.IndexOf(Instruments.FslotHeaderText.Split('\t'), name);
    private static double Num(string[] cells, string name) => double.Parse(cells[Col(name) - 5], System.Globalization.CultureInfo.InvariantCulture);   // FslotCells は先頭の 5 列（year quarter nation region months）を含まない

    [Fact]
    public void T1_T2_積算は手で呼んだ値の月平均と和()
    {
        string dir = TmpDir();
        try
        {
            var sim = Board(dir);
            var w = sim.Nations[0].World; var r = w.Regions[0];
            Instruments.SelectTables(null);
            Instruments.ConsTerms(w, r, 0.50, 0.1, 1.0, 0.20, 0.30, 1.0, 1.0, 4.0, 10.0);
            Instruments.ConsTerms(w, r, 0.30, 0.1, 1.0, 0.40, -0.10, 1.0, 1.0, 2.0, 14.0);
            Instruments.ConsRegionPaid(w, r, 1.5, 9.0);
            Instruments.ConsRegionPaid(w, r, 2.5, 9.0);
            var c = Instruments.FslotCells(w, r);
            Assert.Equal(0.40, Num(c, "grossMean"), 12);
            Assert.Equal(0.30, Num(c, "hurdleMean"), 12);
            Assert.Equal(0.10, Num(c, "netMean"), 12);     // 本体の netReturn（0.30 と −0.10）の月平均 0.10 とも一致
            Assert.Equal(((0.30) + (-0.10)) / 2, Num(c, "netMean"), 12);
            Assert.Equal(3.0, Num(c, "desiredUnitsMean"), 12);
            Assert.Equal(12.0, Num(c, "bundleCostMean"), 12);
            Assert.Equal(4.0, Num(c, "builtUnits"), 12);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T3_置きの席は手で置いた頭数と生産性とlと労働の生産性で決まる()
    {
        string dir = TmpDir();
        try
        {
            var sim = Board(dir);
            var w = sim.Nations[0].World;
            var r = w.Regions.First(x => x.Producers.Any(FactoryEquipment.Eligible) && x.Producers.Any(p => p.GoodId == Catalog.LaborId && p.RecipeName.Length == 0));
            foreach (var p in r.Producers) p.HeadsLastMonth = 0;
            var f = r.Producers.First(FactoryEquipment.Eligible);
            f.HeadsLastMonth = 123; f.Productivity = 14;
            var lab = r.Producers.First(p => p.GoodId == Catalog.LaborId && p.RecipeName.Length == 0); lab.Productivity = 7;
            double l = f.Inputs.Where(i => i.GoodId == Catalog.LaborId).Sum(i => i.QtyPerOutput);
            Assert.True(l > 0);
            var c = Instruments.FslotCells(w, r);
            Assert.Equal(123.0 * 14 * l / 7, Num(c, "slotsIfPlaced"), 9);
            Assert.Equal(123.0, Num(c, "headsSum"), 9);
            f.Productivity = 28;   // 生産性を倍にすれば席も倍（実効の l で割る誤りではここで区別できない＝l を変える対照は下）
            Assert.Equal(123.0 * 28 * l / 7, Num(Instruments.FslotCells(w, r), "slotsIfPlaced"), 9);
            // 電化で実効の l が減る盤面を模す：Inputs の l を半分にして置きを読むと半分＝計器は Inputs の l をそのまま読む
            var idx = f.Inputs.FindIndex(i => i.GoodId == Catalog.LaborId);
            f.Inputs[idx] = f.Inputs[idx] with { QtyPerOutput = f.Inputs[idx].QtyPerOutput / 2 };
            double lHalved = l - f.Inputs[idx].QtyPerOutput;   // 半分にした 1 本の分だけ l が減る
            Assert.Equal(123.0 * 28 * lHalved / 7, Num(Instruments.FslotCells(w, r), "slotsIfPlaced"), 9);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T4_表を選ばないと積算が走らない()
    {
        string dir = TmpDir();
        try
        {
            var sim = Board(dir);
            var w = sim.Nations[0].World; var r = w.Regions[0];
            Instruments.SelectTables("nation_s");
            Instruments.ConsTerms(w, r, 0.5, 0.1, 1.0, 0.2, 0.3, 1.0, 1.0, 4.0, 10.0);
            Instruments.ConsRegionPaid(w, r, 1.5, 9.0);
            var c = Instruments.FslotCells(w, r);
            Assert.Equal("nan", c[0]);
            Assert.Equal(0.0, Num(c, "builtUnits"));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void T5_対照_全表の走りで行が出て行ごとにnetがgrossひくhurdle()
    {
        string dir = TmpDir();
        try
        {
            var sim = Board(dir);
            int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = 1;
            try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); } }
            finally { Instruments.Close(sim); Instruments.NgEveryYears = every0; }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"fslot_s{Seed}.tsv"));
            Assert.Equal(Instruments.FslotHeaderText, lines[0]);
            Assert.True(lines.Length > 20, "行数 " + lines.Length);
            var h = lines[0].Split('\t'); int gi = Array.IndexOf(h, "grossMean"), hi = Array.IndexOf(h, "hurdleMean"), ni = Array.IndexOf(h, "netMean"), mi = Array.IndexOf(h, "months");
            int checkedRows = 0;
            foreach (var ln in lines.Skip(1))
            {
                var f = ln.Split('\t'); Assert.Equal(h.Length, f.Length);
                if (f[mi] == "0") continue;
                double g = double.Parse(f[gi], System.Globalization.CultureInfo.InvariantCulture), hu = double.Parse(f[hi], System.Globalization.CultureInfo.InvariantCulture), n = double.Parse(f[ni], System.Globalization.CultureInfo.InvariantCulture);
                Assert.Equal(g - hu, n, 1e-6); checkedRows++;   // (1668) c199rp 小数 6 桁へ丸めて比べる形は丸めの境（0.4592775）で 3e-10 の差を赤にした＝同じ尺度の差の許しへ
            }
            Assert.True(checkedRows > 10, "調べた行 " + checkedRows);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    private static double D(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    private static void Near(double expect, double actual, string what)
        => Assert.True(Math.Abs(expect - actual) <= 1e-7 * Math.Max(1e-12, Math.Max(Math.Abs(expect), Math.Abs(actual))) + 1e-12, $"{what}: cons_s {expect} fslot_s {actual}");

    [Fact]
    public void T6_対照_fslot_sは本体の値のcons_sと行ごとに一致する()
    {
        string dir = TmpDir();
        try
        {
            var sim = Board(dir);
            int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = 1;
            try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); } }
            finally { Instruments.Close(sim); Instruments.NgEveryYears = every0; }
            var cl = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"cons_s{Seed}.tsv"));
            var fl = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"fslot_s{Seed}.tsv"));
            var ch = cl[0].Split('	'); var fh = fl[0].Split('	');
            int C(string n) { int i = Array.IndexOf(ch, n); Assert.True(i >= 0, "cons_s に列が無い " + n); return i; }
            int F(string n) { int i = Array.IndexOf(fh, n); Assert.True(i >= 0, "fslot_s に列が無い " + n); return i; }
            string Key(string y, string q, string nat, string reg) => y + "|" + q + "|" + nat + "|" + reg;
            var fs = new Dictionary<string, string[]>();
            foreach (var ln in fl.Skip(1)) { var f = ln.Split('	'); Assert.True(fs.TryAdd(Key(f[F("year")], f[F("quarter")], f[F("nation")], f[F("region")]), f), "fslot_s の鍵が重複"); }
            int rowsWithMonths = 0, rowsBuilt = 0, rowsShort = 0, consKeys = 0;
            var seenF = new HashSet<string>();
            foreach (var ln in cl.Skip(1))
            {
                var c = ln.Split('	');
                if (c[C("activeFlag")] != "1") continue;       // 去った州の行は本体の別の積算（fslot_s は国を移った州を古い積算で出さない）
                var key = Key(c[C("year")], c[C("quarter")], c[C("nation")], c[C("region")]);
                consKeys++;
                double builtPm = D(c[C("builtUnitsPerMonth")]), plannedPm = D(c[C("plannedUnitsPerMonth")]);
                if (!double.IsNaN(builtPm) && !double.IsNaN(plannedPm))
                {
                    Assert.True(builtPm <= plannedPm * (1 + 1e-9) + 1e-12, $"built が planned を超える {key} {builtPm} {plannedPm}");
                    if (builtPm < plannedPm * (1 - 1e-6) - 1e-12) rowsShort++;
                }
                int tm = int.Parse(c[C("termMonthsCount")]);
                if (tm == 0) continue;
                Assert.True(fs.TryGetValue(key, out var f), "cons_s に月があるのに fslot_s の行が無い " + key);
                seenF.Add(key); rowsWithMonths++;
                Assert.Equal(tm, int.Parse(f![F("months")]));
                Near(D(c[C("gainWithTechMean")]), D(f[F("grossMean")]), key + " grossMean");
                Near(D(c[C("hurdleMean")]), D(f[F("hurdleMean")]), key + " hurdleMean");
                Near(D(c[C("netReturnMean")]), D(f[F("netMean")]), key + " netMean");
                Near(D(c[C("desiredUnitsMean")]), D(f[F("desiredUnitsMean")]), key + " desiredUnitsMean");
                Near(D(c[C("unitMoneyMean")]), D(f[F("bundleCostMean")]), key + " bundleCostMean");
                // 月あたり×国の月数＝四半期の和（単位の換算）
                double built = D(f[F("builtUnits")]);
                Near(builtPm * D(c[C("monthsCount")]), built, key + " builtUnits");
                if (built > 0) rowsBuilt++;
            }
            foreach (var kv in fs) if (kv.Value[F("months")] != "0") Assert.Contains(kv.Key, seenF);   // fslot_s に月がある行には cons_s の行がある
            Assert.True(rowsWithMonths > 30, "突き合わせた行 " + rowsWithMonths + "（cons の行 " + consKeys + "）");
            Assert.True(rowsBuilt > 5, "built>0 の行 " + rowsBuilt);
            Assert.True(rowsShort > 0, "built＜planned の行が 1 つも無い（built の代わりに planned を渡す誤りを拾えない）");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }
}
