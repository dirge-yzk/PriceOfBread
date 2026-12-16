using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1946) c275fw 計器 clsflow_s の拡張（助走の行・国境の付け替えの列）と流れの速さの物差し。事前登録 measurements/m1946_20261216_prereg_fw.txt [3]。
/// F1 助走の蓄えは本番の蓄えへ持ち越されない・F2 助走の行は phase=1・quarter=-1 で別の行・F3 付け替えの列（出し手と受け手）・
/// F4 10 倍の物差し（関数は値を置いた盤面で赤・実走は〈注意〉＝件数を出すだけ）・F5 5 年の窓の打ち消し（同上）。
/// 突然変異：M1 助走を本番の器へ書く→F1・M2 phase を常に 0→F2・M3 xfer の from と to の取り違え→F3・M4 10 倍を 1 倍→F4・M6 打ち消しの abs の取り違え→F5。</summary>
[Collection("Instruments")]
public class ClsflowFlowSpeedTests
{
    private const int NC = PopClass.Count, K = Instruments.ClsCols;
    private readonly ITestOutputHelper _out;
    public ClsflowFlowSpeedTests(ITestOutputHelper o) { _out = o; }

    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    private static double ColSum(double[] snap, int col) { double s = 0; for (int c = 0; c < NC; c++) s += snap[c * K + col]; return s; }
    private static double PopK(World w) => w.Regions.Sum(r => r.Pops.Sum(p => p.Size));

    /// <summary>助走 2 四半期→本番 1 四半期を回し、助走直後の蓄え（助走・本番）と表の行を返す。</summary>
    private static (double[][] Warm, double[][] Live, List<Dictionary<string, string>> Rows, double[] Pop) RunWarm(ulong seed)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_clsfw_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two(seed);
        double[][] warm, live; double[] pop;
        try
        {
            sim.StartWarmup(quartersOverride: 2);
            warm = sim.Nations.Select(n => Instruments.ClsflowWarmSnapshot(n.World) ?? new double[NC * K]).ToArray();
            live = sim.Nations.Select(n => Instruments.ClsflowSnapshot(n.World) ?? new double[NC * K]).ToArray();
            pop = sim.Nations.Select(n => PopK(n.World)).ToArray();
            sim.StepQuarter(); Instruments.Quarter(sim, seed, 0);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, $"clsflow_s{seed}.tsv"), Instruments.ClsflowHeaderText);
        try { System.IO.Directory.Delete(dir, true); } catch { }
        return (warm, live, rows, pop);
    }

    [Fact]
    public void F1_助走の蓄えは助走の器にあり本番の器へ持ち越されない()
    {
        var (warm, live, rows, _) = RunWarm(1789UL);
        double warmTotal = warm.Sum(a => a.Sum(Math.Abs));
        Assert.True(warmTotal > 0, "助走の蓄えが空（助走中の口が繋がっていない）");
        Assert.True(live.All(a => a.All(v => v == 0)), "助走の直後の本番の器が空でない（助走の分が本番へ混ざった）");
        Assert.True(rows.Count(r => r["phase"] == "1") > 0, "助走の行が 0");
        // 助走の行の和＝助走の蓄えの和（別の出所：表の列の和と器の和）
        double fromRows = rows.Where(r => r["phase"] == "1").Sum(r => Instruments.ClsflowHeaderText.Split('\t').Skip(6).Take(K).Sum(h => Math.Abs(SubstInstrumentTests.D(r, h))));
        Assert.True(Math.Abs(fromRows - warmTotal) <= 1e-6 * Math.Max(1, warmTotal), $"助走の行の和 {fromRows:R} ≠ 助走の器の和 {warmTotal:R}");
    }

    [Fact]
    public void F2_助走の行は別の行で印が立ち_本番の行は印が0で鍵が一意()
    {
        var (_, _, rows, _) = RunWarm(1790UL);
        Assert.EndsWith("\tphase", Instruments.ClsflowHeaderText);
        var warmRows = rows.Where(r => r["phase"] == "1").ToList(); var liveRows = rows.Where(r => r["phase"] == "0").ToList();
        Assert.True(warmRows.Count >= 4, $"対照：助走の行が {warmRows.Count}");
        Assert.True(liveRows.Count >= 4, $"対照：本番の行が {liveRows.Count}");
        Assert.Equal(rows.Count, warmRows.Count + liveRows.Count);
        Assert.All(warmRows, r => Assert.Equal("-1", r["quarter"]));
        Assert.All(liveRows, r => Assert.Equal("0", r["quarter"]));
        var keys = rows.Select(r => (r["quarter"], r["nation"], r["classId"])).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.Equal(rows.Count, warmRows.Count + liveRows.Count);
        Assert.Equal(0, rows.Count - rows.Count(r => r["phase"] == "0" || r["phase"] == "1"));
    }

    [Fact]
    public void F3_付け替えの列は出し手の国の出と受け手の国の入りに同じ人数が立つ()
    {
        var sim = Two(1791UL);
        var uk = sim.Nations.First(n => Instruments.NameOf(n.World) == "イギリス").World; var fr = sim.Nations.First(n => Instruments.NameOf(n.World) == "フランス").World;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_clsfw_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var r = uk.Regions.First(x => x.Id != 0 && x.Tier == RegionTier.Core);
            double want = r.Pops.Sum(p => p.Size);   // 別の出所：移す前の州の POP の合計
            Instruments.ClsflowReset(uk); Instruments.ClsflowReset(fr);
            Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
            var su = Instruments.ClsflowSnapshot(uk)!; var sf = Instruments.ClsflowSnapshot(fr)!;
            Assert.True(want > 0);
            Assert.Equal(want, ColSum(su, Instruments.ClsXferOut), 6);
            Assert.Equal(want, ColSum(sf, Instruments.ClsXferIn), 6);
            Assert.Equal(0, ColSum(su, Instruments.ClsXferIn), 9);
            Assert.Equal(0, ColSum(sf, Instruments.ClsXferOut), 9);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void F4_10倍の物差しは値を置いた盤面で超えた流れの名を返す()
    {
        var snap = new double[NC * K];
        double pop = 1000;   // 千人
        snap[0 * K + Instruments.ClsBirths] = 55;           // 年 5.5%＝極端ちょうど（10 倍の内）
        snap[0 * K + Instruments.ClsRuralUrbanOut] = 40;    // 年 4%＝極端 1.2% の 3 倍（10 倍の内）
        Assert.Empty(Instruments.ClsOverTenfold(snap, pop, 1.0));
        snap[1 * K + Instruments.ClsRuralUrbanOut] = 100;   // 計 14%＞12%
        snap[2 * K + Instruments.ClsDeaths] = 900;          // 90%＞80%
        var over = Instruments.ClsOverTenfold(snap, pop, 1.0);
        Assert.Equal(new[] { "農村と都市の移り（総量）", "死亡" }, over.ToArray());
        // 四半期の蓄えは 4 倍して年に直す：四半期 4% は年 16% で越える
        var q = new double[NC * K]; q[Instruments.ClsRuralUrbanOut] = 40;
        Assert.Equal(new[] { "農村と都市の移り（総量）" }, Instruments.ClsOverTenfold(q, pop, 4.0).ToArray());
        Assert.Empty(Instruments.ClsOverTenfold(q, 0, 4.0));
    }

    [Fact]
    public void F4_注意_助走の後の最初の四半期の流れを年に直して10倍を越える名を出す()
    {
        var (_, _, rows, pop) = RunWarm(1792UL);
        // 本番の最初の四半期の行（phase=0）を国ごとに足して年に直す（注意：件数を出すだけ・赤にしない）
        var names = Instruments.ClsExtremes;
        int over = 0;
        foreach (var g in rows.Where(r => r["phase"] == "0").GroupBy(r => r["nation"]))
        {
            double sizeK = g.Sum(r => SubstInstrumentTests.D(r, "sizeK"));
            var hdr = Instruments.ClsflowHeaderText.Split('\t');
            var snap = new double[NC * K];
            foreach (var r in g) { int c = int.Parse(r["classId"], System.Globalization.CultureInfo.InvariantCulture); for (int k = 0; k < K; k++) snap[c * K + k] = SubstInstrumentTests.D(r, hdr[6 + k]); }
            var o = Instruments.ClsOverTenfold(snap, sizeK, 4.0);
            over += o.Count;
            _out.WriteLine($"[注意] {g.Key}：10 倍を越える流れ {o.Count} 件 {string.Join("・", o)}");
        }
        Assert.True(names.Length == 5 && pop.Length == 2);
    }

    [Fact]
    public void F5_5年の窓の打ち消しは値を置いた盤面で行って戻る量を返す()
    {
        Assert.Equal(0.0, Instruments.ClsWindowCancel(new double[] { 1, 1, 1, 1, 1 }), 12);       // 一方向＝打ち消しなし
        Assert.Equal(10.0, Instruments.ClsWindowCancel(new double[] { 5, -5, 0, 0, 0 }), 12);      // 行って戻る
        Assert.Equal(12.0, Instruments.ClsWindowCancel(new double[] { -3, 3, -3, 3, -3 }), 12);     // 和が負でも同じ（|Σ| の絶対値）
        Assert.Equal(12.0, Instruments.ClsWindowCancel(new double[] { 3, -3, 3, -3, 3 }), 12);     // Σ|x|=15・|Σ|=3 → 12
    }

    [Fact]
    public void F5_注意_助走の純と最初の一年の純の打ち消しを出す()
    {
        var (warm, _, _, _) = RunWarm(1793UL);
        for (int i = 0; i < warm.Length; i++)
        {
            double net = ColSum(warm[i], Instruments.ClsRuralUrbanOut) - ColSum(warm[i], Instruments.ClsRuralUrbanIn);
            _out.WriteLine($"[注意] 国 {i}：助走の農村と都市の出入りの差 {net:G6}（千人）");
        }
        Assert.Equal(2, warm.Length);
    }
}
