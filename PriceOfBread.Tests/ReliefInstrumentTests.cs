using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 計器 relief_s（月初の給付の中身・州×階級）の番人：本体の請求と払いに一致する（列 askedTimesRate は請求×支払い率で組んだ数＝払いの証拠ではない・(2343) 列 paid から改名）・軌道を変えない・見出しと列数が合う。計器の口は静的＝Collection("Instruments")。
/// ⚠突然変異：届きを掛けない→請求の和が本体と合わず赤／列 askedTimesRate を支払い率なしで積む→赤。</summary>
[Collection("Instruments")]
public class ReliefInstrumentTests
{
    /// <summary>2 国・助走の後に貯蓄を国庫へ移した（手持ち 0）・年金の段・12 か月（1 年ちょうど＝年の末の折りに合わせる）。</summary>
    private static (double[] Digest, double Claim, double AskedTimesRate, MultiNationSim Sim, int Year) Run(string? tables, string dir)
    {
        if (tables is not null) { Instruments.Configure(dir, "*"); Instruments.SelectTables(tables); }
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent());
        sim.StartWarmup();
        foreach (var n in sim.Nations)
        {
            var w = n.World; w.SocialSecurityLaw = SocialSecurityLaw.Pension; w.SocialSecurity = 1.0; w.Policy.SocialSecurityTarget = 1.0;
            var pops = w.AllPops().ToList(); double tot = pops.Sum(p => Math.Max(0, p.Savings.Value));
            World.Transfer((w, pops), (w, null, null), tot, TreasuryCat.OtherOut, fromHeld: tot);
            foreach (var p in pops) p.UnemploymentRate = new Share(0.3);
        }
        double claim = 0, askedTimesRate = 0;
        int year = sim.Nations[0].World.Year;
        for (int m = 0; m < Calendar.MonthsPerYear; m++)
        {
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            foreach (var n in sim.Nations)
            {
                double c = n.World.LastWelfareCostPerMonth.Value + n.World.LastPensionCostPerMonth.Value;
                claim += c; askedTimesRate += c * n.World.FiscalFundingRatio.Value;
            }
        }
        return ([.. sim.Nations.SelectMany(n => n.World.AllPops()).Select(p => p.Savings.Value), .. sim.Nations.Select(n => n.World.Treasury.Value)], claim, askedTimesRate, sim, year);
    }

    [Fact]
    public void 表の請求と払いの和は本体と同じで_軌道を変えず_見出しと列数が合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_relief_" + Guid.NewGuid().ToString("N"));
        try
        {
            var off = Run(null, dir);
            var on = Run("relief_s", dir);
            Assert.Equal(off.Digest, on.Digest);
            double claim = 0, askedTimesRate = 0, shortfall = 0, pension = 0; int regions = 0, months = 0; bool home = false;
            foreach (var n in on.Sim.Nations) foreach (var r in n.World.Regions)
            {
                Assert.NotNull(Instruments.ReliefRaw(r)); var (v, mo) = Instruments.ReliefRaw(r)!.Value; regions++; months = Math.Max(months, mo); double here = 0;
                for (int i = 0; i < v.GetLength(0); i++) { here += v[i, 4] + v[i, 5] + v[i, 6]; pension += v[i, 6]; askedTimesRate += v[i, 7]; shortfall += v[i, 3]; }
                claim += here; if (r.Id == 0 && here > 0) home = true;
            }
            Assert.True(on.Claim > 0 && pension > 0 && regions > 2 && months == Calendar.MonthsPerYear, $"前提が崩れた：請求 {on.Claim}・年金の行 {pension}・州 {regions}・月 {months}");
            Assert.True(home, "本国の州の請求が表に無い");
            Assert.True(Math.Abs(claim - on.Claim) <= 1e-9 * on.Claim, $"請求の和 {claim}・本体 {on.Claim}");
            Assert.True(Math.Abs(askedTimesRate - on.AskedTimesRate) <= 1e-9 * on.Claim, $"請求×支払い率の和 {askedTimesRate}・本体 {on.AskedTimesRate}");
            Assert.True(shortfall > 0);
            Instruments.Quarter(on.Sim, 1789UL, Calendar.QuartersPerYear - 1); Instruments.Close(on.Sim);   // 年の末の行
            var f = Assert.Single(System.IO.Directory.GetFiles(dir, "relief_s*.tsv")); var lines = System.IO.File.ReadAllLines(f);
            Assert.Equal(Instruments.ReliefHeaderText, lines[0]); Assert.True(lines.Length > regions);
            Assert.All(lines, l => Assert.Equal(lines[0].Split('\t').Length, l.Split('\t').Length));
            // 行の年＝積んだ 12 か月の年（年の末の折りの時には、盤の年はもう進んでいる）。⚠突然変異：ReliefFold が w.Year をそのまま書く→赤
            Assert.Equal(on.Year + 1, on.Sim.Nations[0].World.Year);
            Assert.All(lines.Skip(1), l => Assert.Equal(on.Year.ToString(System.Globalization.CultureInfo.InvariantCulture), l.Split('\t')[0]));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }
}
