using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>財ごとの表 nationgood_s と建設の州の表 cons_s は、止める線が読む年（1829・1849・1913 年）にも出る。cons_s は初めの 160 四半期の後、書かない四半期の積みを次に書く四半期へ持ち越さない。
/// ⚠突然変異：書かない四半期に積みを空にしない→②赤／年の条件を外す→①②赤。</summary>
[Collection("Instruments")]
public class LineYearTablesTests
{
    [Fact]
    public void 財ごとの表は10年おきと止める線の年に出る()
        => Assert.Equal([1820, 1829, 1830, 1840, 1849, 1850, 1910, 1913], Enumerable.Range(1820, 31).Concat(Enumerable.Range(1910, 5)).Where(Instruments.NgYear));

    [Fact]
    public void 建設の表は160四半期の後も止める線の年に出て間の四半期の払いを混ぜない()
    {
        // 同じ世界を 2 回：全ての四半期を書く走り（番号 0〜7）と、途中から番号が 160 を超える走り。後ろの 2 四半期だけ 1829 年の札にする
        string[] Run(int skipFrom)
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ly_" + Guid.NewGuid().ToString("N"));
            try
            {
                Instruments.Configure(dir, "*"); Instruments.SelectTables("cons_s,nation_s");
                try
                {
                    var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], 1789UL, _ => new UtilityAgent()) { DiplomacyFrozen = true };
                    Instruments.Phase(sim, 1789UL, "open"); sim.StartWarmup(); Instruments.Phase(sim, 1789UL, "warm");
                    for (int q = 0; q < 8; q++)
                    {
                        sim.StepQuarter(); int real = sim.Nations[0].World.Year;
                        if (q >= 6) foreach (var n in sim.Nations) n.World.Year = 1829;
                        Instruments.Quarter(sim, 1789UL, q >= skipFrom ? Instruments.ConsMaxQuarter + 1 + q : q);
                        foreach (var n in sim.Nations) n.World.Year = real;
                    }
                    Instruments.Close(sim);
                }
                finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
                return System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "cons_s1789.tsv"));
            }
            finally { if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true); }
        }
        string[] all = Run(99), skip = Run(3);
        int year = Array.IndexOf(all[0].Split('\t'), "year"), paid = Array.IndexOf(all[0].Split('\t'), "paidPerMonth"), quarter = Array.IndexOf(all[0].Split('\t'), "quarter");
        List<string> Of(string[] t, Func<string[], bool> pick) => t.Skip(1).Select(l => l.Split('\t')).Where(pick).Select(c => string.Join('\t', c.Skip(1))).ToList();   // 四半期の番号を除いて比べる
        Assert.Equal(0, quarter);
        var late = Of(all, c => c[year] == "1829");
        Assert.True(late.Count > 0 && all.Skip(1).Select(l => l.Split('\t')).Any(c => int.Parse(c[0]) is >= 3 and < 6 && double.TryParse(c[paid], System.Globalization.CultureInfo.InvariantCulture, out double v) && v > 0), "前提が崩れた：飛ばす四半期に建設の払いが無い");
        Assert.Equal(late, Of(skip, c => c[year] == "1829"));
        Assert.Equal(Of(all, c => int.Parse(c[0]) < 3), Of(skip, c => int.Parse(c[0]) < 3));
        Assert.DoesNotContain(skip.Skip(1).Select(l => l.Split('\t')), c => int.Parse(c[0]) > Instruments.ConsMaxQuarter && c[year] != "1829");
    }
}
