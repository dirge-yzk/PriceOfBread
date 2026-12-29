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
    private static (double[] Digest, double Claim, double AskedTimesRate, MultiNationSim Sim, int Year, double MinRate) Run(string? tables, string dir, bool drain = false, System.Collections.Generic.Dictionary<string, double>? reachExpect = null, bool shortMoney = false)
    {
        if (tables is not null) { Instruments.Configure(dir, "*"); Instruments.SelectTables(tables); }
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent());
        sim.StartWarmup();
        foreach (var n in sim.Nations)
        {
            var w = n.World; w.SocialSecurityLaw = SocialSecurityLaw.Pension; w.SocialSecurity = 1.0; w.Policy.SocialSecurityTarget = 1.0;
            var pops = w.AllPops().ToList(); double tot = pops.Sum(p => Math.Max(0, p.Savings.Value));
            if (drain) World.Transfer((w, pops), (null, null, null), tot, TreasuryCat.OtherOut, fromHeld: tot);   // (2343) 国庫へ移さず外へ出す＝国庫が請求を賄えず支払い率が 1 を割る盤
            else World.Transfer((w, pops), (w, null, null), tot, TreasuryCat.OtherOut, fromHeld: tot);
            foreach (var p in pops) p.UnemploymentRate = new Share(0.3);
        }
        // 国の金が足りない盤：切り下げの口を閉じる＝通貨の法も目標も金（銀本位の国は、兌換 1 でも正貨の割合の分だけ切り下げの窓が開く）・兌換 1・兌換が落ちる速さ 0（危機で金本位の印が消えても 1 のまま）
        var devBefore = new System.Collections.Generic.List<(World W, double Dev)>();
        if (shortMoney) foreach (var n in sim.Nations)
        {
            var w = n.World; w.MonetaryLaw = MonetaryStandardLaw.Gold; w.Policy.MonetaryTarget = (int)MonetaryStandardLaw.Gold; w.OnGoldStandard = true;
            w.Convertibility = 1.0; w.Coef.ConvertibilityDropSpeed = new FractionPerQuarter(0); devBefore.Add((w, w.CumulativeDevaluation));
        }
        double claim = 0, askedTimesRate = 0, minRate = 1;
        int year = sim.Nations[0].World.Year;
        for (int m = 0; m < Calendar.MonthsPerYear; m++)
        {
            // (2370) 届きの期待は試験の側で足す：月の初日の前＝月初の給付の折りが読む盤（直前の月の決算が書いた行政の充足）の 支配 Rule[0]（0〜1）×行政の充足 AdminFill（0〜1）。本体の届きの関数は呼ばない
            if (reachExpect is not null)
                foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
                {
                    string key = Instruments.NameOf(n.World) + "|" + r.Name;
                    double rule = r.Rule.Length == 4 ? Math.Min(1.0, Math.Max(0.0, r.Rule[0])) : 1.0, fill = Math.Min(1.0, Math.Max(0.0, r.AdminFill));
                    reachExpect[key] = (reachExpect.TryGetValue(key, out var s0) ? s0 : 0.0) + rule * fill;
                }
            // 国の金が足りない盤：毎月の初めに、国債の利払いの請求を払える額（国庫＋先月の歳入）の 3 倍に置く（利払いが歳入を超えるので借入の門も閉じる）＝行政・水・軍の請求の大きさに頼らずに支払い率が 1 を割る。実際に払う利子は月の決算が残高から数え直すので増えない
            if (shortMoney) foreach (var n in sim.Nations) { var w = n.World; w.LastInterestPerMonth = new MoneyPerMonth(3 * (Math.Max(0, w.Treasury.Value) + w.LastRevenuePerMonth.Value)); }
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            foreach (var (w, dev) in devBefore) Assert.True(w.CumulativeDevaluation == dev, $"前提が崩れた：{m + 1} か月目に切り下げが払える額を埋めた（{Instruments.NameOf(w)}・累計 {dev} → {w.CumulativeDevaluation}）");
            foreach (var n in sim.Nations)
            {
                double c = n.World.LastWelfareCostPerMonth.Value + n.World.LastPensionCostPerMonth.Value;
                claim += c; askedTimesRate += c * n.World.FiscalFundingRatio.Value; minRate = Math.Min(minRate, n.World.FiscalFundingRatio.Value);
            }
        }
        return ([.. sim.Nations.SelectMany(n => n.World.AllPops()).Select(p => p.Savings.Value), .. sim.Nations.Select(n => n.World.Treasury.Value)], claim, askedTimesRate, sim, year, minRate);
    }

    /// <summary>(2343) 支払い率が 1 を割る盤：国庫が請求を賄えない月の askedTimesRate は、請求×支払い率で、請求そのものより小さい。支払い率を掛け忘れる突然変異が、支払い率 1 の盤では緑のまま残った（前の判定の注の〈赤〉は誤り）ので足した。</summary>
    [Fact]
    public void 支払い率が1を割る盤では請求の列は請求と支払い率の積で積まれる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_relief_" + Guid.NewGuid().ToString("N"));
        try
        {
            var on = Run("relief_s", dir, drain: true, shortMoney: true);
            double claim = 0, askedTimesRate = 0;
            foreach (var n in on.Sim.Nations) foreach (var r in n.World.Regions)
            {
                Assert.NotNull(Instruments.ReliefRaw(r)); var (v, _) = Instruments.ReliefRaw(r)!.Value;
                for (int i = 0; i < v.GetLength(0); i++) { claim += v[i, 4] + v[i, 5] + v[i, 6]; askedTimesRate += v[i, 7]; }
            }
            Assert.True(on.MinRate < 0.95 && on.Claim > 0, $"前提が崩れた：支払い率の最小 {on.MinRate}・請求 {on.Claim}");
            Assert.True(on.AskedTimesRate < 0.99 * on.Claim, $"前提が崩れた：支払い率が 1 を割る盤で請求×支払い率が請求より小さくならない（本体 {on.AskedTimesRate}・請求 {on.Claim}）");
            Assert.True(Math.Abs(askedTimesRate - on.AskedTimesRate) <= 1e-9 * on.Claim, $"請求×支払い率の和 {askedTimesRate}・本体 {on.AskedTimesRate}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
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
    /// <summary>(2364) 列 reachSum（届き）は州の届き＝中央の支配（Rule[0]）×行政の充足 AdminFill の月の和。国庫を空にした盤は行政の充足が 1 を割る州が出る＝
    /// 期待は試験の側で毎月の Rule[0]（0〜1）×AdminFill（0〜1）を月の初日の前に足した和（本体の届きの関数は呼ばない・月初の給付の折りは前の月の決算が書いた AdminFill を読む）。州ごとに差 1e-9 の両側で比べ、上の線 Rule[0]×月数は残す。
    /// ⚠突然変異：届きから行政を外す→赤／届きを 0.9 倍にする→赤。</summary>
    [Fact]
    public void 届きの列は支配だけでなく行政の充足も掛けた月の和()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_relief_" + Guid.NewGuid().ToString("N"));
        try
        {
            var expect = new System.Collections.Generic.Dictionary<string, double>();
            var on = Run("relief_s", dir, drain: true, reachExpect: expect);
            double bound = 0, got = 0; int rows = 0;
            Instruments.Quarter(on.Sim, 1789UL, Calendar.QuartersPerYear - 1); Instruments.Close(on.Sim);
            var f = Assert.Single(System.IO.Directory.GetFiles(dir, "relief_s*.tsv")); var lines = System.IO.File.ReadAllLines(f);
            var h = lines[0].Split('\t'); int iReg = Array.IndexOf(h, "region"), iNat = Array.IndexOf(h, "nation"), iMon = Array.IndexOf(h, "months"), iReach = Array.IndexOf(h, "reachSum");
            Assert.True(iReg >= 0 && iNat >= 0 && iMon >= 0 && iReach >= 0);
            var seen = new System.Collections.Generic.HashSet<string>();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t'); if (!seen.Add(c[iNat] + "|" + c[iReg])) continue;   // 州ごとに 1 度（階級の行は同じ値）
                var r = on.Sim.Nations.Where(n => Instruments.NameOf(n.World) == c[iNat]).SelectMany(n => n.World.Regions).First(rg => rg.Name == c[iReg]);
                double rule = Math.Min(1.0, Math.Max(0.0, r.Rule[0])); int months = int.Parse(c[iMon], inv); double reach = double.Parse(c[iReach], inv);
                Assert.True(reach <= rule * months + 1e-9, $"{c[iReg]} 届き {reach} は支配 {rule}×月数 {months} を超えない");
                Assert.True(expect.TryGetValue(c[iNat] + "|" + c[iReg], out var exp), $"{c[iReg]} の期待が無い");
                Assert.True(Math.Abs(reach - exp) <= 1e-9, $"{c[iReg]} 届き {reach}・手の和（支配×行政の充足の月の和）{exp}");   // 両側＝行政を外す・0.9 倍にするのどちらも赤
                bound += rule * months; got += reach; rows++;
            }
            Assert.True(rows > 2 && bound > 0, $"前提：州 {rows}・上限 {bound}");
            Assert.True(got < bound - 1e-6, $"行政の充足が 1 を割る州が無い（和 {got}・上限 {bound}）＝行政を掛けていない");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }
}
