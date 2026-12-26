using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2300) 線 c358pg：人頭税の請求を組む計器の 4 か所（InstrumentsCearn.cs の査定と空の印の 2 か所・InstrumentsLandsale.cs・InstrumentsSubst.cs）は、
/// 率に物価水準（CostPriceLevel）を掛ける。物価水準が 1 の盤では見分けがつかないので、物価 2.0・段 0.5 の手の数の盤で見る。
/// 査定（InstrumentsCearn.cs:299）は CearnInstrumentTests、Subst（:76）は SubstInstrumentTests が赤にする。ここは残りの 2 か所：
/// 空の印の側の請求（cpop_s の pollClaimPerQuarter ＝ InstrumentsCearn.cs:479）と、土地の売りの請求（landsale_s の払える割合・InstrumentsLandsale.cs:143）。
/// 突然変異：両所で `* w.CostPriceLevel` を落とすと赤。
/// </summary>
[Collection("Instruments")]
public class PollTaxInstrumentPriceTests
{
    private static double D(Dictionary<string, string> row, string col) => double.Parse(row[col], System.Globalization.CultureInfo.InvariantCulture);

    private static List<Dictionary<string, string>> Table(string path, string header)
    {
        var lines = System.IO.File.ReadAllLines(path);
        Assert.Equal(header, lines[0]);
        var h = lines[0].Split('\t');
        var res = new List<Dictionary<string, string>>();
        foreach (var l in lines.Skip(1))
        {
            var c = l.Split('\t'); Assert.Equal(h.Length, c.Length);
            var d = new Dictionary<string, string>();
            for (int i = 0; i < h.Length; i++) d[h[i]] = c[i];
            res.Add(d);
        }
        return res;
    }

    /// <summary>P1：英仏の 1 四半期。物価水準 2・人頭税の段 0.5 を置くと、cpop_s の人頭税の請求（四半期の和）は〈閉じた月数 × 率 × 2 × 四半期末の人頭税の段 × 人数〉に合う（段は 0.5 から始めるが四半期の途中で政治が動かすので、試験は末の段を読む。人数は四半期末・月ごとの増減を見て比の中央値で）。物価を落とすと比が 0.5 になる。</summary>
    [Fact]
    public void P1_空の印の側の人頭税の請求は物価水準を掛ける()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pollprice1_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 2300UL) { DiplomacyFrozen = true };
        double rate = 0; var tax = new Dictionary<string, double>();
        try
        {
            foreach (var n in sim.Nations) { n.World.PollTax = 0.5; n.World.CostPriceLevel = 2.0; rate = n.World.Coef.PollTaxRate; }
            sim.StepQuarter(); Instruments.Quarter(sim, 2300UL, 0);
            foreach (var n in sim.Nations) tax[Instruments.NameOf(n.World)] = n.World.PollTax;   // 段は四半期の途中で政治が動かすので末の値で見る
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var rows = Table(System.IO.Path.Combine(dir, "cpop_s2300.tsv"), Instruments.CpopHeaderText);
            Assert.True(rate > 0);
            var ratios = new List<double>();
            foreach (var r in rows)
            {
                if (r["group"] != "mass" || D(r, "popK") < 1 || D(r, "monthsClosed") < 1) continue;
                double want = D(r, "monthsClosed") * rate * 2.0 * tax[r["nation"]] * D(r, "popK");
                if (want > 0) ratios.Add(D(r, "pollClaimPerQuarter") / want);
            }
            Assert.True(ratios.Count >= 10, $"対照：比を取れた行が少ない（{ratios.Count}）");
            ratios.Sort();
            double med = ratios[ratios.Count / 2];
            Assert.InRange(med, 0.9, 1.1);
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>P2：土地を持つ平民 1 層の盤。請求（人頭税＋土地税）を手で組み、貯蓄をその 2 つの物価（1 と 2）の請求の真ん中に置く。物価を掛ける計器なら払える割合は 1 未満（lowRp の月）、掛けない計器なら 1（rp1 の月）。</summary>
    [Fact]
    public void P2_土地の売りの請求は人頭税に物価水準を掛ける()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pollprice2_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 2300UL) { DiplomacyFrozen = true };
        try
        {
            sim.StartWarmup(quartersOverride: 1);
            var w = sim.Nations[0].World; var c = w.Coef;
            c.PrivilegeTaxDiscount = new Share(0);
            w.LandTax = 0.1; w.PollTax = 0.5; w.CostPriceLevel = 2.0; w.ProgressiveTax = 0;
            w.WarmupFrozen = false;
            var r = w.Regions.First(x => x.Pops.Any(p => p.IsCommoner && !p.IsCriminal && p.Size > 1e-6));
            var pop = r.Pops.First(p => p.IsCommoner && !p.IsCriminal && p.Size > 1e-6);
            foreach (var p in w.Regions.SelectMany(x => x.Pops)) { p.LandRentPerMonth = new MoneyPerMonth(0); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0); p.LastEarnedPerMonth = new MoneyPerMonth(0); p.SetSavings(1e15); }
            pop.Size = 10; pop.LandRentPerMonth = new MoneyPerMonth(100);
            double mul = Instruments.LdMul(r.Rule, r.AdminFill, 0.0);
            bool lord = r.Pops.Any(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9);
            double cutFrac = lord ? Instruments.LdCutFrac(r.Rule, r.AdminFill, 0.0) : 0;
            double Claims(double price) { double full = c.PollTaxRate * price * 0.5 * 10 + 0.1 * 100; return full * mul + (lord && !(r.Pops.First(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9) == pop) ? full * cutFrac : 0); }
            double c1 = Claims(1.0), c2 = Claims(2.0);
            Assert.True(c.PollTaxRate > 0 && mul > 0 && c2 > c1 * 1.05, $"対照：物価 1 と 2 の請求が離れていない {c1} {c2}");
            pop.SetSavings(0.5 * (c1 + c2));
            Instruments.LandsaleStep(w);
            Instruments.LandsaleMonth(w);
            Instruments.Quarter(sim, 2300UL, 0);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var rows = Table(System.IO.Path.Combine(dir, "landsale_s2300.tsv"), Instruments.LandsaleHeaderText);
            var row = rows.Single();
            Assert.Equal(1.0, D(row, "scanMonths"));
            Assert.Equal(1.0, D(row, "lowRpNationMonths"));
            Assert.Equal(0.0, D(row, "rp1NationMonths"));
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
