using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2054) 人口の年ごとの表 popyear_s の番人。盤面は試験の中で置き、期待は計器の列でなく盤面（層の人数・FoodFill・World.DiagBirths・係数の式）から組む。
/// 突然変異：FoodFill＜1 を ≦1 にする→T2 赤・年の区切りを 1 四半期ずらす→T1 赤・越境の出を数えない→T4 赤。
/// </summary>
[Collection("Instruments")]
public class PopYearInstrumentTests
{
    private const ulong Seed = 2054UL;

    private static MultiNationSim One() => new([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    private static (string[] H, List<string[]> Rows) Read(string dir)
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "popyear_s" + Seed + ".tsv"));
        return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
    }
    private static double Col((string[] H, List<string[]> Rows) t, int row, string name) =>
        double.Parse(t.Rows[row][Array.IndexOf(t.H, name)], System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>表の書式は有効数字 10 桁（G10）＝相対 1e-8 で比べる。</summary>
    private static void Near(double expected, double actual) => Assert.True(Math.Abs(expected - actual) <= 1e-8 * Math.Max(1.0, Math.Abs(expected)), $"期待 {expected:R}・実際 {actual:R}");

    /// <summary>1 日ずつ 4 四半期（＝1 年）を回し、月の終わりごとに盤面から飢えの層と人数を足す。zero＝年末（表の行の前）に人数を 0 にする州の数。</summary>
    private sealed record Year(double Pop, double LayerMonths, double PersonMonths, double Births0, double Births1, int Empty, (string[] H, List<string[]> Rows) T);

    private static Year RunYear(bool ins, int zeroRegions)
    {
        var sim = One(); var w = sim.Nations[0].World;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_py_" + Guid.NewGuid().ToString("N"));
        if (ins) { Instruments.SelectTables("popyear_s"); Instruments.Configure(dir, "*"); }
        try
        {
            if (ins) Instruments.Phase(sim, Seed, "warm");
            double lm = 0, pm = 0, b0 = w.DiagBirths;
            for (int q = 0; q < 4; q++)
            {
                for (int d = 0; d < Calendar.DaysPerQuarter; d++)
                {
                    sim.StepDay();
                    if ((d + 1) % Calendar.DaysPerMonth == 0)
                        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.FoodFill < 1.0) { lm += 1; pm += p.Size; }
                }
                if (q == 3) for (int i = 0; i < zeroRegions; i++) foreach (var p in w.Regions[i].Pops) p.Size = 0;
                if (ins) Instruments.Quarter(sim, Seed, q);
            }
            double pop = 0; int empty = 0;
            foreach (var r in w.Regions) { double rp = 0; foreach (var p in r.Pops) rp += p.Size; pop += rp; if (rp < 1e-9) empty++; }
            if (!ins) return new Year(pop, lm, pm, b0, w.DiagBirths, empty, default);
            Instruments.Close(sim);
            return new Year(pop, lm, pm, b0, w.DiagBirths, empty, Read(dir));
        }
        finally { if (ins) { Instruments.Configure(null, null); Instruments.SelectTables(null); } }
    }

    [Fact]
    public void T1_年の人口と出生は盤面の年末の和とDiagBirthsの差に一致し_T5_人口0の州の数が一致する()
    {
        var y = RunYear(true, zeroRegions: 2);
        Assert.Single(y.T.Rows);
        Assert.Equal(4.0, Col(y.T, 0, "quarters"));
        Near(y.Pop, Col(y.T, 0, "populationK"));                                            // T1
        Near(y.Births1 - y.Births0, Col(y.T, 0, "birthsK"));                                // T3（出生）
        Assert.True(y.LayerMonths > 0, "前提が崩れた：1 年のうち飢えた層が 1 つも無い");                    // T2 の前提
        Assert.Equal(y.LayerMonths, Col(y.T, 0, "hungerLayerMonths"), 9);                              // T2
        Assert.True(Col(y.T, 0, "hungerPersonMonthsK") > 0);
        Assert.True(y.Empty >= 2, "前提が崩れた：人数を 0 にした州が数えられない");
        Assert.Equal(y.Empty, (int)Col(y.T, 0, "emptyRegions"));                                       // T5
    }

    [Fact]
    public void T2_飢えの層と人は月ごとの盤面の和に一致する()
    {
        // 層の数は毎月 厳密。人数は四半期の末の月だけ決算の後に四半期の処理が人数を動かす（計器は月の決算の終わりで読む）ので、その月は相対 1e-2 で比べる（測った差は 2e-3 以下）。
        var sim = One(); var w = sim.Nations[0].World;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_py_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("popyear_s"); Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            double prevL = 0, prevP = 0, totalL = 0; int exactMonths = 0;
            for (int d = 0; d < 2 * Calendar.DaysPerQuarter; d++)
            {
                sim.StepDay();
                if ((d + 1) % Calendar.DaysPerMonth != 0) continue;
                double l = 0, pm = 0;
                foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.FoodFill < 1.0) { l += 1; pm += p.Size; }
                var a = Instruments.PopYearAccOf(w);
                Assert.Equal(l, a.HungerLayerMonths - prevL);
                bool quarterEnd = (d + 1) % Calendar.DaysPerQuarter == 0;
                if (quarterEnd) Assert.True(Math.Abs(pm - (a.HungerPersonMonths - prevP)) <= 1e-2 * pm, $"月 {(d + 1) / 30} の人×月 {pm:R} と {a.HungerPersonMonths - prevP:R}");
                else { Assert.Equal(pm, a.HungerPersonMonths - prevP, 6); exactMonths++; }
                totalL += l; prevL = a.HungerLayerMonths; prevP = a.HungerPersonMonths;
            }
            Assert.True(totalL > 0, "前提が崩れた：飢えた層が 1 つも無い");
            Assert.Equal(4, exactMonths);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Fact]
    public void T3_飢えの死は盤面の式から組んだ期待に一致する()
    {
        var sim = One(); var w = sim.Nations[0].World; var c = w.Coef;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_py_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("popyear_s"); Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            double expect = 0;
            foreach (var r in w.Regions) foreach (var p in r.Pops)
            {
                if (p.IsSoldier) continue;
                double fill = (r.Id % 2 == 0) ? 0.4 : 1.0;
                p.FoodNeed = 0.8 * p.Size; p.FoodMet = fill * p.FoodNeed;
                if (fill < c.FamineDeathFillFloor) expect += c.FamineExcessMortality / 12.0 * Math.Pow((c.FamineDeathFillFloor - fill) / c.FamineDeathFillFloor, c.FamineExcessMortalityExponent) * p.Size;
            }
            Assert.True(expect > 0, "前提が崩れた：飢えの死の期待が 0");
            double b0 = w.DiagBirths;
            sim.Nations[0].DemographicStep();
            var a = Instruments.PopYearAccOf(w);
            Assert.Equal(expect, a.DeathsFamine, 6);
            Assert.Equal(w.DiagBirths - b0, a.Births, 6);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Fact]
    public void T4_越境の移民は入りと出が移った人数に一致する()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        var srcR = uk.Regions[0]; var dstR = fr.Regions[0];
        var sp = srcR.Pops.First(p => !p.IsSoldier && p.Size > 10);
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_py_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("popyear_s"); Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            double s0 = srcR.SumPopulation(), d0 = dstR.SumPopulation();
            sim.MoveMigrants(uk, fr, srcR, dstR, sp.ClassId, 2.0);
            double moved = dstR.SumPopulation() - d0;
            Assert.True(moved > 1e-6, $"前提が崩れた：移民が動かない（{moved}）");
            Assert.Equal(s0 - moved, srcR.SumPopulation(), 9);
            double sumIn = 0, sumOut = 0;
            foreach (var r in uk.Regions.Concat(fr.Regions)) { var m = Instruments.PopYearMovesOf(r); sumIn += m[0]; sumOut += m[1]; }
            Assert.Equal(moved, sumOut, 9);
            Assert.Equal(moved, sumIn, 9);
            Assert.Equal(moved, Instruments.PopYearMovesOf(srcR)[1], 9);
            Assert.Equal(moved, Instruments.PopYearMovesOf(dstR)[0], 9);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Fact]
    public void T7_国内の移りは入りと出が州の人数の前後の差に一致し_越境の列は0()
    {
        var sim = One(); var w = sim.Nations[0].World; var c = w.Coef;
        // 盤：州 0 の機会を低く・州 1 の機会を高くして、同じ国の州の間に機会の差を作る（他の州は 1.0 のまま）
        foreach (var r in w.Regions) RegionProductivityForTest.Set(r, 1.0);
        RegionProductivityForTest.Set(w.Regions[0], 0.3); RegionProductivityForTest.Set(w.Regions[1], 3.0);
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_py_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("popyear_s"); Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            var before = w.Regions.Select(r => r.SumPopulation()).ToArray();
            Territory.Step(w, c);
            var diff = w.Regions.Select((r, i) => r.SumPopulation() - before[i]).ToArray();
            double gain = diff.Where(d => d > 0).Sum(), loss = -diff.Where(d => d < 0).Sum();
            Assert.True(gain > 1e-6, $"前提が崩れた：国内の移りが起きない（{gain}）");
            Assert.Equal(gain, loss, 9);   // 保存（国内の移りでは人口は湧かず消えない）
            double sumIn = 0, sumOut = 0;
            for (int i = 0; i < w.Regions.Count; i++)
            {
                var m = Instruments.PopYearMovesOf(w.Regions[i]);
                Assert.Equal(0.0, m[0]); Assert.Equal(0.0, m[1]);                                   // 越境の列は 0
                Assert.Equal(diff[i], m[2] - m[3], 9);                                              // 州ごとの入り−出＝人数の差
                sumIn += m[2]; sumOut += m[3];
            }
            Assert.True(sumIn >= gain - 1e-9 && Math.Abs(sumIn - sumOut) <= 1e-9 * Math.Max(1.0, sumIn), $"入り {sumIn:R}・出 {sumOut:R}・増えた分 {gain:R}");
            // 表の列：4 四半期を閉じて行を読む（移りは最初の 1 回だけ）
            for (int q = 0; q < 4; q++) Instruments.Quarter(sim, Seed, q);
            Instruments.Close(sim);
            var t = Read(dir);
            Assert.Equal(4, t.Rows.Count);   // 年の区切りを待たず四半期ごとに 1 行（移りは行ごとに閉じて次へ持ち越さない）
            double tIn = 0, tOut = 0, tCi = 0, tCo = 0;
            for (int i = 0; i < t.Rows.Count; i++) { tIn += Col(t, i, "domesticMoveInK"); tOut += Col(t, i, "domesticMoveOutK"); tCi += Col(t, i, "crossBorderInK"); tCo += Col(t, i, "crossBorderOutK"); }
            Near(sumIn, tIn); Near(sumOut, tOut);
            Assert.Equal(0.0, tCi); Assert.Equal(0.0, tCo);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Fact]
    public void T6_表を出しても軌道はビット一致する()
    {
        var on = RunYear(true, 0); var off = RunYear(false, 0);
        Assert.Equal(off.Pop, on.Pop);
        Assert.Equal(off.Births1 - off.Births0, on.Births1 - on.Births0);
        Assert.Equal(off.LayerMonths, on.LayerMonths);
        Assert.Equal(off.PersonMonths, on.PersonMonths);
    }
}
