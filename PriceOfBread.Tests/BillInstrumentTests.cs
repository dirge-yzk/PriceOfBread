using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>〔試しの枝 arms22/bill だけ〕計器 bill_s の番人：今の数え方の列が relief_s と一致する・食べられなかった量が層の欄と一致する・軌道を変えない・見出しと列数が合う。
/// ⚠突然変異：BillTail の miss を FoodNeed にする→赤／食の払いの受け口を外す→赤。</summary>
[Collection("Instruments")]
public class BillInstrumentTests
{
    private static MultiNationSim Start()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent());
        sim.StartWarmup();
        foreach (var n in sim.Nations)
        {
            var w = n.World; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw; w.SocialSecurity = 1.0 / 3; w.Policy.SocialSecurityTarget = 1.0 / 3;
            var pops = w.AllPops().ToList(); double tot = pops.Sum(p => Math.Max(0, p.Savings.Value));
            World.Transfer((w, pops), (w, null, null), tot, TreasuryCat.OtherOut, fromHeld: tot);   // 手持ち 0 から始める＝貧しい層が出る盤
        }
        return sim;
    }

    private static void Month(MultiNationSim sim) { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }

    private static double[] Digest(MultiNationSim sim) => [.. sim.Nations.SelectMany(n => n.World.AllPops()).Select(p => p.Savings.Value), .. sim.Nations.Select(n => n.World.Treasury.Value)];

    [Fact]
    public void 今の数え方の列はrelief_sと同じで_軌道を変えず_見出しと列数が合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_bill_" + Guid.NewGuid().ToString("N"));
        try
        {
            var off = Start(); for (int m = 0; m < Calendar.MonthsPerYear; m++) Month(off);
            Instruments.Configure(dir, "*"); Instruments.SelectTables("bill_s,relief_s");
            var on = Start();
            // 毎月の末に、食べられなかった量を層の欄 FoodNeed−FoodMet から、買えた量を市場の側の帳（階級ごとの買えた量）から積み、年の積算と比べる（兵士を除く）
            double miss = 0, want = 0, paid = 0, bought = 0, ledger = 0;
            for (int m = 0; m < Calendar.MonthsPerYear; m++)
            {
                Month(on);
                foreach (var n in on.Nations) foreach (var r in n.World.Regions)
                {
                    var army = r.Pops.Where(p => p.IsSoldier).Select(p => p.ClassId).ToHashSet();
                    foreach (var g in r.Goods) if (g.Nutrition > 0 && r.Markets[g.Id].PopBought is { } pb) for (int c = 0; c < pb.Length; c++) if (!army.Contains(c)) ledger += pb[c];
                    want += r.Pops.Where(p => !p.IsSoldier).Sum(p => Math.Max(0, p.FoodNeed - p.FoodMet));
                }
            }
            foreach (var n in on.Nations) foreach (var r in n.World.Regions)
            {
                var v = Instruments.BillRaw(r)!; for (int i = 0; i < v.GetLength(0); i++) { miss += v[i, 11]; paid += v[i, 25]; bought += v[i, 26]; }
            }
            Assert.True(want > 0 && paid > 0 && ledger > want * 1e-3, $"前提が崩れた：食べられない層か買えた層が無い盤 {want}・{paid}・{ledger}");
            Assert.True(Math.Abs(miss - want) <= 1e-9 * want, $"食べられなかった量 {miss}・層の欄 {want}");
            Assert.True(Math.Abs(bought - ledger) <= 1e-9 * ledger, $"買えた食の量 {bought}・市場の帳 {ledger}");
            Assert.Equal(Digest(off), Digest(on));
            Instruments.Quarter(on, 1789UL, Calendar.QuartersPerYear - 1); Instruments.Close(on);
            var bill = System.IO.File.ReadAllLines(Assert.Single(System.IO.Directory.GetFiles(dir, "bill_s*.tsv")));
            var rel = System.IO.File.ReadAllLines(Assert.Single(System.IO.Directory.GetFiles(dir, "relief_s*.tsv")));
            Assert.Equal(Instruments.BillHeaderText, bill[0]);
            Assert.All(bill, l => Assert.Equal(bill[0].Split('\t').Length, l.Split('\t').Length));
            double Sum(string[] t, string col, string nation, string cls)
            {
                var h = t[0].Split('\t'); int c = Array.IndexOf(h, col), a = Array.IndexOf(h, "nation"), b = Array.IndexOf(h, "className"); Assert.True(c >= 0, col);
                return t.Skip(1).Select(l => l.Split('\t')).Where(x => x[a] == nation && x[b] == cls).Sum(x => double.Parse(x[c], System.Globalization.CultureInfo.InvariantCulture));
            }
            int seen = 0; double plan = 0, now = 0;
            foreach (var key in rel.Skip(1).Select(l => l.Split('\t')).Select(x => (x[1], x[5])).Distinct())
                foreach (var (cb, cr) in new[] { ("bill", "bill"), ("lack", "shortfall") })
                {
                    double x = Sum(bill, cb, key.Item1, key.Item2), y = Sum(rel, cr, key.Item1, key.Item2);
                    Assert.True(Math.Abs(x - y) <= 1e-7 * Math.Max(1, y), $"{key} {cb}：bill_s {x}・relief_s {y}");
                    if (cb == "lack" && y > 0) { seen++; now += x; plan += Sum(bill, "lackPlan", key.Item1, key.Item2); }
                }
            Assert.True(seen > 2 && plan > 0 && plan != now, $"前提が崩れた：不足の行 {seen}・今 {now}・案 {plan}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }
}
