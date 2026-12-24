using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2250) c348ag 計器 artfam_s：職人の月初めの手持ち b・安い食の費用 cMin・稼ぎ（負のまま）・月末の貯金・充足・飢えの死が、州×月の 1 行に並ぶ（事前登録 measurements/m2250_20261224_prereg_ag.txt）。
/// 期待値は手の数：貯金 0 の州と厚い州で b と cMin の前後が分かれる／稼ぎ −4・払い 1.5・貯金 10 → 月末 4.5／充足 0.4 の飢えの死＝0.9÷12×((0.8−0.4)÷0.8)^4×人数＝0.0046875×人数。</summary>
[Collection("Instruments")]
public class ArtisanFamineInstrumentTests
{
    private static string TempDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_artfam_" + Guid.NewGuid().ToString("N"));
    private static void Done(string dir) { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1, Math.Abs(want)), $"{what}：期待 {want}・実際 {got}");

    private static (MultiNationSim Sim, List<(Region R, Pop P)> Art) Open(bool colonialToo)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83);
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        if (colonialToo)   // 開幕の植民地格の州は職人が 0 人＝入植者の移り（人口は移るだけ）で 1 つの州に職人を置く
            foreach (var r in sim.Nations.SelectMany(n => n.World.Regions).Where(r => r.Tier == RegionTier.Colonial && (uint)r.ArtisanPopIndex < (uint)r.Pops.Count && r.Pops[r.ArtisanPopIndex].Size == 0))
            {
                var from = r.Pops.Where(q => !ReferenceEquals(q, r.Pops[r.ArtisanPopIndex]) && q.Size > 10).OrderByDescending(q => q.Size).FirstOrDefault();
                if (from is null) continue;
                Pop.Blend(from, r.Pops[r.ArtisanPopIndex], 5); break;
            }
        var art = new List<(Region, Pop)>();
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            if ((uint)r.ArtisanPopIndex < (uint)r.Pops.Count && r.Pops[r.ArtisanPopIndex].Size > 1e-3 && (colonialToo || r.Tier != RegionTier.Colonial)) art.Add((r, r.Pops[r.ArtisanPopIndex]));
        return (sim, art);
    }

    private static void OneMonth(MultiNationSim sim, Action? beforeLastDay = null)
    {
        for (int d = 0; d < Calendar.DaysPerMonth; d++) { if (d == Calendar.DaysPerMonth - 1) beforeLastDay?.Invoke(); sim.StepDay(); }
    }

    [Fact]
    public void 盤1_手持ちが安い食の費用に届かない州と届く州が1行ずつ分かれ_bは月初の貯金_cMinは必要掛ける安い食の単価()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("artfam_s");
            var (sim, art) = Open(false);
            var home = art.Where(x => sim.Nations[0].World.Regions.Contains(x.R)).Take(2).ToList();
            Assert.True(home.Count == 2, "前提：職人の居る本国の州が 2 つ");
            var (ra, pa) = home[0]; var (rb, pb) = home[1];
            var w0 = sim.Nations[0].World; double pool = 0;
            foreach (var r0 in w0.Regions) foreach (var o in r0.Pops) if (!ReferenceEquals(o, pa) && !ReferenceEquals(o, pb) && o.Savings.Value > 0) { double t = 0.5 * o.Savings.Value; o.SetSavings(o.Savings.Value - t); pool += t; }
            pb.SetSavings(pb.Savings.Value + pa.Savings.Value + pool); pa.SetSavings(0);   // 同じ国の中で貯金を動かす（合計は同じ）
            double savA = 0, savB = 0;
            OneMonth(sim, () => { savA = pa.Savings.Value; savB = pb.Savings.Value; });
            var rowA = Assert.Single(Instruments.ArtfamRaw(ra)!); var rowB = Assert.Single(Instruments.ArtfamRaw(rb)!);
            Assert.True(rowA.CMin > 0 && rowB.CMin > 0, $"前提：安い食の費用が正（{rowA.CMin}・{rowB.CMin}）");
            Assert.True(rowA.B < rowA.CMin, $"貯金 0 の州は b＜cMin（b {rowA.B}・cMin {rowA.CMin}）");
            Assert.True(rowB.B >= rowB.CMin, $"厚い州は b≧cMin（b {rowB.B}・cMin {rowB.CMin}）");
            Is(savA, rowA.B, "A の b＝月初の貯金", 1e-9); Is(savB, rowB.B, "B の b＝月初の貯金", 1e-9);
            foreach (var x in new[] { rowA, rowB }) { Is(x.MNeed * x.CheapUnit, x.CMin, "cMin＝市場の必要×安い食の単価"); Assert.True(x.Size > 0 && x.Tick >= 0); }
            Assert.True(rowA.SavingsEnd != rowA.B || rowA.Earned != 0, "月末の貯金は月初の手持ちと別の欄");
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤2_赤字の月の稼ぎは0で切らず負のまま_月末の貯金は月初の貯金プラス稼ぎマイナス払い()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("artfam_s");
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World; w.WarmupFrozen = false;
            var r = w.Regions.First(x => (uint)x.ArtisanPopIndex < (uint)x.Pops.Count); var p = r.Pops[r.ArtisanPopIndex];
            Instruments.ArtfamMonth(w, r); Instruments.ArtfamHead(r, p, 5, 2, 3, 0.6);
            p.SetSavings(10); p.EarnedPerMonth = new MoneyPerMonth(-4); p.PaidPerMonth = new MoneyPerMonth(1.5);
            p.SettleMonth(); Instruments.ArtfamSettle(r);
            var row = Assert.Single(Instruments.ArtfamRaw(r)!);
            Is(-4, row.Earned, "赤字の月の稼ぎは負のまま"); Is(1.5, row.Paid, "払い"); Is(4.5, row.SavingsEnd, "月末の貯金＝10−4−1.5");
            Is(2, row.B, "b は受け取った値"); Is(3, row.CMin, "cMin は受け取った値"); Is(0.6, row.CheapUnit, "単価"); Is(5, row.MNeed, "必要");
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤3_飢えの死は充足0点4の手の式と合い_平常の死と足さず_同じ盤の人口の減りと合う()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("artfam_s");
            double Run(double fill, out double famine, out double size0)
            {
                var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()); var w = sim.World; w.WarmupFrozen = false;
                var r = w.Regions.First(x => (uint)x.ArtisanPopIndex < (uint)x.Pops.Count && x.Pops[x.ArtisanPopIndex].Size > 1e-3); var p = r.Pops[r.ArtisanPopIndex];
                foreach (var q in w.Regions) foreach (var o in q.Pops) { o.FoodNeed = 0.8 * o.Size; o.FoodMet = o.FoodNeed; }
                p.FoodMet = fill * p.FoodNeed;
                Instruments.ArtfamMonth(w, r); Instruments.ArtfamHead(r, p, 1, 1, 1, 1); p.SettleMonth(); Instruments.ArtfamSettle(r);
                size0 = p.Size; sim.DemographicStep();
                var row = Assert.Single(Instruments.ArtfamRaw(r)!); famine = row.Famine; Is(fill, row.FoodFill, "充足の列");
                return p.Size;
            }
            double sizeFed = Run(1.0, out double f1, out double s1), sizeHungry = Run(0.4, out double f2, out double s2);
            Is(s1, s2, "同じ盤");
            Is(0, f1, "満腹の月の飢えの死は 0");
            Is(0.9 / 12 * Math.Pow((0.8 - 0.4) / 0.8, 4) * s2, f2, "飢えの死＝手の式", 1e-6);
            Is(sizeFed - sizeHungry, f2, "同じ盤の職人の人口の減りの差＝飢えの死（出生が栄養に連れて動く分を含めて 2% の内・推測）", 2e-2);
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤4_計器を切った走りでは表が出ず軌道は同じ_表を選ばなくても出ない()
    {
        double Traj(string? dir, string? tables, out bool wrote)
        {
            if (dir is not null) { Instruments.Configure(dir, "*"); Instruments.SelectTables(tables); }
            var (sim, art) = Open(true);
            OneMonth(sim); OneMonth(sim);
            wrote = dir is not null && art.Any(x => Instruments.ArtfamRaw(x.R) is { Count: > 0 });
            double s = 0; foreach (var (r, p) in art) s += p.Size + p.Savings.Value; return s;
        }
        string d1 = TempDir(), d2 = TempDir();
        try
        {
            double off = Traj(null, null, out bool w0);
            double on = Traj(d1, "artfam_s", out bool w1); Instruments.SelectTables(null); Instruments.Configure(null, null);
            double other = Traj(d2, "lux_s", out bool w2);
            Assert.False(w0); Assert.True(w1, "表を選べば行が貯まる"); Assert.False(w2, "別の表だけを選べば貯まらない");
            Assert.Equal(off, on); Assert.Equal(off, other);   // 軌道はビットで同じ
        }
        finally { Done(d1); Done(d2); }
    }

    [Fact]
    public void 盤5_植民地格の州の職人も1行出て_四半期の末のファイルは見出しと列数が合う()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("artfam_s");
            var (sim, art) = Open(true);
            Assert.True(art.Any(x => x.R.Tier == RegionTier.Colonial), string.Join("|", sim.Nations.SelectMany(n => n.World.Regions).Where(r => r.Tier == RegionTier.Colonial).Select(r => r.Name + ":" + r.ArtisanPopIndex + ":" + (r.ArtisanPopIndex >= 0 ? r.Pops[r.ArtisanPopIndex].Size : -1) + ":" + r.Pops.Sum(q => q.Size))));
            for (int m = 0; m < 3; m++) OneMonth(sim);
            Assert.Contains(art, x => x.R.Tier == RegionTier.Colonial && Instruments.ArtfamRaw(x.R) is { Count: > 0 });
            Instruments.Quarter(sim, 83UL, 0); Instruments.Close(sim);
            var f = System.IO.Directory.GetFiles(dir, "artfam_s*.tsv"); Assert.Single(f);
            var lines = System.IO.File.ReadAllLines(f[0]);
            Assert.Equal(Instruments.ArtfamHeaderText, lines[0]);
            int cols = lines[0].Split('\t').Length;
            Assert.True(lines.Length > 3 && lines.Skip(1).All(l => l.Split('\t').Length == cols));
            Assert.Contains(lines.Skip(1), l => l.Split('\t')[5] == "Colonial");
            Assert.Equal(lines.Length - 1, lines.Skip(1).Select(l => l.Split('\t')[2] + "|" + l.Split('\t')[3] + "|" + l.Split('\t')[4]).Distinct().Count());
        }
        finally { Done(dir); }
    }
}
