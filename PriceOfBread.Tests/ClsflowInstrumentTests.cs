using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1496) c164cf 計器 clsflow_s（国×階級×四半期の出生・死・社会移動の道・押し込み・移民）。事前登録 measurements/m1496_20261201_prereg_cf.txt [3]。
/// 盤面は試験の中で置く。期待は試験が POP の Size の前後の差から自分で取る（計器の蓄えを期待に使わない）。T4 だけは手の値。
/// 突然変異：μ1 押し込みの段の札を FillJobs の札に→T2・μ2 Move の数えを 2 度に→T1・μ3 出生を隣の階級に→T4・μ4 MoveMigrants の口を外す→T5。</summary>
[Collection("Instruments")]
public class ClsflowInstrumentTests
{
    private const int NC = PopClass.Count, K = Instruments.ClsCols;
    private const double Tol = 1e-6;

    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    private static double[] Sizes(World w)
    {
        var s = new double[NC];
        foreach (var r in w.Regions) foreach (var p in r.Pops) s[(uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1] += p.Size;
        return s;
    }

    private static double V(double[] snap, int cls, int col) => snap[cls * K + col];
    private static double Sum(double[] snap, int cls, int lo, int hi) { double s = 0; for (int k = lo; k <= hi; k++) s += V(snap, cls, k); return s; }

    private static T WithIns<T>(Func<T> body)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_clsflow_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try { return body(); }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>社会移動だけを 1 回回し、（前の大きさ・後の大きさ・蓄えの写し）を返す。</summary>
    private static (double[] S0, double[] S1, double[]? Snap) StepMerit(World w)
    {
        Assert.False(w.WarmupFrozen);
        Instruments.ClsflowReset(w);
        var s0 = Sizes(w);
        Meritocracy.Step(w, w.Coef);
        return (s0, Sizes(w), Instruments.ClsflowSnapshot(w));
    }

    /// <summary>T1：社会移動の保存。階級ごとの Δ大きさ＝入り−出・入りの和＝出の和・出＝道ごとの和・転落の出＝段ごとの和。μ2（数えを 2 度）で赤。</summary>
    [Fact]
    public void 社会移動の入りと出は階級の大きさの差と合う()
    {
        var sim = Two(1789UL);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        Assert.True(w.Coef.JobSearchRatePerQuarter.Value > 0, "前提：職探しの率が正（転落は RouteViaPool を通る）");
        var (s0, s1, snap) = WithIns(() => StepMerit(w));
        Assert.NotNull(snap);
        double sumIn = 0, sumOut = 0; int moved = 0;
        for (int c = 0; c < NC; c++)
        {
            double inK = V(snap!, c, Instruments.ClsMoveIn), outK = V(snap, c, Instruments.ClsMoveOut);
            Assert.True(Math.Abs((s1[c] - s0[c]) - (inK - outK)) <= Tol, $"階級 {c}：Δ大きさ {s1[c] - s0[c]:R} ≠ 入り−出 {inK - outK:R}");
            double routes = Sum(snap, c, Instruments.ClsDischargeOut, Instruments.ClsRiseOut) + V(snap, c, Instruments.ClsFallOut) + V(snap, c, Instruments.ClsMidFallOut);
            Assert.True(Math.Abs(outK - routes) <= Tol, $"階級 {c}：出 {outK:R} ≠ 道ごとの和 {routes:R}（札の無い移りがある）");
            Assert.True(Math.Abs(V(snap, c, Instruments.ClsFallOut) - Sum(snap, c, Instruments.ClsFallPlacedUpper, Instruments.ClsFallEmpty)) <= Tol, $"階級 {c}：上の層の転落の出≠段ごとの和");
            Assert.True(Math.Abs(V(snap, c, Instruments.ClsMidFallOut) - Sum(snap, c, Instruments.ClsMidPlacedMiddle, Instruments.ClsMidEmpty)) <= Tol, $"階級 {c}：中流の転落の出≠段ごとの和");
            Assert.True(V(snap, c, Instruments.ClsChildMoved) <= outK + Tol && V(snap, c, Instruments.ClsChildMoved) >= -Tol, $"階級 {c}：移った 0〜14 歳が出の外");
            sumIn += inK; sumOut += outK; if (outK > Tol) moved++;
        }
        Assert.True(Math.Abs(sumIn - sumOut) <= Tol, $"入りの和 {sumIn:R} ≠ 出の和 {sumOut:R}");
        Assert.True(moved >= 2, $"対照：出のある階級が {moved}（2 以上のはず）");
    }

    /// <summary>資本家の転落だけを読む盤面：全ての州で資本家の貯蓄を 0（転落の線の下）・他の POP の失業率を <paramref name="unemployment"/> に置く。
    /// 資本家への昇格を止め（率 0）、職人の席の門を開ける（小営業の入口の率 0）＝資本家の大きさの減りは転落だけ。返り値＝（資本家の減り・蓄えの写し）。</summary>
    private static (double Fell, double[] Snap) CapitalistFall(double unemployment)
    {
        var sim = Two(1789UL);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        w.Coef.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        w.Coef.PettyEntryRatePerQuarter = new RatePerQuarter(0);
        int withCap = 0;
        foreach (var r in w.Regions)
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (i == r.InvestorPopIndex) { p.SetSavings(0); p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0); if (p.Size > 1e-6) withCap++; }
                else { p.UnemploymentRate = new Share(unemployment); p.UnemploymentEma = new Share(unemployment); }
            }
        Assert.True(withCap > 0, "前提：資本家の居る州がある");
        var (s0, s1, snap) = WithIns(() => StepMerit(w));
        Assert.NotNull(snap);
        return (s0[PopClass.Capitalist] - s1[PopClass.Capitalist], snap!);
    }

    /// <summary>T2：受け手の空きが 0（失業率 1）＝FillJobs は 1 人も置けず、席を読まない押し込みだけが働く。μ1（押し込みの札を FillJobs の札に）で赤。</summary>
    [Fact]
    public void 空きが無い盤面の資本家の転落は全て押し込みに数える()
    {
        var (fell, snap) = CapitalistFall(1.0);
        int cap = PopClass.Capitalist;
        Assert.True(fell > 1e-4, $"前提：資本家が転落で減る（{fell:R}）");
        Assert.True(Math.Abs(V(snap, cap, Instruments.ClsFallOut) - fell) <= Tol, $"転落の出 {V(snap, cap, Instruments.ClsFallOut):R} ≠ 資本家の減り {fell:R}");
        Assert.Equal(0.0, V(snap, cap, Instruments.ClsFallPlacedUpper));
        Assert.Equal(0.0, V(snap, cap, Instruments.ClsFallPlacedMiddle));
        double forced = V(snap, cap, Instruments.ClsFallForcedMiddle) + V(snap, cap, Instruments.ClsFallForcedLower) + V(snap, cap, Instruments.ClsFallEmpty);
        Assert.True(Math.Abs(forced - fell) <= Tol, $"押し込みと住民 0 の行き先の和 {forced:R} ≠ 資本家の減り {fell:R}");
        Assert.True(V(snap, cap, Instruments.ClsFallForcedMiddle) > 1e-4, "中流への押し込みが 0");
    }

    /// <summary>T3：空きがある（失業率 0）＝FillJobs が置き、押し込みは T2 より小さい。段ごとの和は資本家の減りと合う。</summary>
    [Fact]
    public void 空きがある盤面の資本家の転落はFillJobsに数える()
    {
        var (fell, snap) = CapitalistFall(0.0);
        var (_, snapNoRoom) = CapitalistFall(1.0);
        int cap = PopClass.Capitalist;
        double placed = V(snap, cap, Instruments.ClsFallPlacedUpper) + V(snap, cap, Instruments.ClsFallPlacedMiddle);
        double forced = V(snap, cap, Instruments.ClsFallForcedMiddle) + V(snap, cap, Instruments.ClsFallForcedLower);
        double forcedNoRoom = V(snapNoRoom, cap, Instruments.ClsFallForcedMiddle) + V(snapNoRoom, cap, Instruments.ClsFallForcedLower);
        Assert.True(placed > 1e-4, $"FillJobs で置いた人数が 0（{placed:R}）");
        Assert.True(Math.Abs(placed + forced + V(snap, cap, Instruments.ClsFallEmpty) - fell) <= Tol, "段ごとの和≠資本家の減り");
        Assert.True(forced < forcedNoRoom - 1e-4, $"押し込み {forced:R} が空きの無い盤面 {forcedNoRoom:R} より小さくない");
    }

    /// <summary>T4：出生と死は、その POP の階級の行だけに入る（手の値 3 と 1）。μ3（隣の階級に足す）で赤。</summary>
    [Fact]
    public void 出生と死はそのPOPの階級の行に入る()
    {
        var sim = Two(1789UL);
        var w = sim.Nations[0].World;
        var p = w.Regions[0].Pops.Find(x => x.ClassId == PopClass.Worker && !x.IsSoldier)!;
        Assert.True(p.Size > 3, "前提：労働者が居る");
        var snap = WithIns(() =>
        {
            Instruments.ClsflowReset(w);
            var mortW = new double[p.Ages.Length]; Array.Fill(mortW, 1.0);
            Instruments.DemoPop(w, p, p.Size, 3.0, 1.0, mortW);
            return Instruments.ClsflowSnapshot(w);
        });
        Assert.NotNull(snap);
        for (int c = 0; c < NC; c++)
            for (int k = 0; k < K; k++)
            {
                double want = c == PopClass.Worker && k == Instruments.ClsBirths ? 3.0 : c == PopClass.Worker && k == Instruments.ClsDeaths ? 1.0 : 0.0;
                Assert.True(V(snap!, c, k) == want, $"階級 {c} 列 {k}：{V(snap, c, k):R}（期待 {want}）");
            }
    }

    /// <summary>T5：越境の移民は出し手の国の労働者の行（出）と受け手の国の労働者の行（入り）にだけ入る。期待は POP の Size の前後の差。μ4（口を外す）で赤。</summary>
    [Fact]
    public void 越境の移民は出し手と受け手の国の行に入る()
    {
        var sim = Two(1789UL);
        World uk = sim.Nations[0].World, fr = sim.Nations[1].World;
        var sp = uk.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        var dp = fr.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        double s0 = sp.Size, d0 = dp.Size, flow = 0.1 * sp.Size;
        var (su, sf) = WithIns(() =>
        {
            Instruments.ClsflowReset(uk); Instruments.ClsflowReset(fr);
            sim.MoveMigrants(uk, fr, uk.Regions[0], fr.Regions[0], PopClass.Worker, flow);
            return (Instruments.ClsflowSnapshot(uk), Instruments.ClsflowSnapshot(fr));
        });
        double outK = s0 - sp.Size, inK = dp.Size - d0;
        Assert.True(outK > 1e-6 && inK > 1e-6, $"前提：移民が動く（出 {outK:R}・入り {inK:R}）");
        Assert.NotNull(su); Assert.NotNull(sf);
        Assert.True(Math.Abs(V(su!, PopClass.Worker, Instruments.ClsMigOut) - outK) <= 1e-9, "出し手の国の migrationOutK ≠ 出し手の POP の減り");
        Assert.True(Math.Abs(V(sf!, PopClass.Worker, Instruments.ClsMigIn) - inK) <= 1e-9, "受け手の国の migrationInK ≠ 受け手の POP の増え");
        Assert.Equal(1, su.Count(v => v != 0));
        Assert.Equal(1, sf.Count(v => v != 0));
    }

    /// <summary>T6：Instruments.On が偽なら蓄えは空のままで、社会移動の後の全ての POP の大きさは On の時とビットで同じ。</summary>
    [Fact]
    public void Onが偽なら積まずエンジンの値も同じ()
    {
        long[] Bits(World w) => w.Regions.SelectMany(r => r.Pops).Select(p => BitConverter.DoubleToInt64Bits(p.Size)).ToArray();
        var a = Two(1789UL); a.StepQuarter();
        var wa = a.Nations[0].World;
        Assert.False(Instruments.On);
        Instruments.ClsflowReset(wa);
        Meritocracy.Step(wa, wa.Coef);
        a.MoveMigrants(wa, a.Nations[1].World, wa.Regions[0], a.Nations[1].World.Regions[0], PopClass.Worker, 1.0);
        Assert.Null(Instruments.ClsflowSnapshot(wa));
        Assert.Null(Instruments.ClsflowSnapshot(a.Nations[1].World));

        var b = Two(1789UL); b.StepQuarter();
        var wb = b.Nations[0].World;
        var snap = WithIns(() =>
        {
            Instruments.ClsflowReset(wb);
            Meritocracy.Step(wb, wb.Coef);
            b.MoveMigrants(wb, b.Nations[1].World, wb.Regions[0], b.Nations[1].World.Regions[0], PopClass.Worker, 1.0);
            return Instruments.ClsflowSnapshot(wb);
        });
        Assert.NotNull(snap);
        Assert.True(snap!.Any(v => v != 0), "対照：On の時は積む");
        Assert.Equal(Bits(wa), Bits(wb));
        Assert.Equal(Bits(a.Nations[1].World), Bits(b.Nations[1].World));
    }

    /// <summary>T7：実走（英仏・4 四半期）。見出し・鍵の一意・最後の四半期の sizeK＝試験が数えた国の合計・出生と社会移動の列が実走で正。</summary>
    [Fact]
    public void 実走の表は国と階級と四半期で一意で大きさが合う()
    {
        const ulong seed = 1789UL; const int quarters = 4;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_clsflow_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two(seed);
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, seed, q); } }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, $"clsflow_s{seed}.tsv"), Instruments.ClsflowHeaderText);
        try { System.IO.Directory.Delete(dir, true); } catch { }
        var keys = rows.Select(r => (r["quarter"], r["nation"], r["classId"])).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.True(rows.Count >= quarters * 2 * 3, $"対照：行が {rows.Count}");
        string lastQ = (quarters - 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        int checkedRows = 0;
        foreach (var n in sim.Nations)
        {
            var size = Sizes(n.World);
            foreach (var r in rows.Where(r => r["quarter"] == lastQ && r["nation"] == Instruments.NameOf(n.World)))
            {
                int c = int.Parse(r["classId"], System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(Math.Abs(SubstInstrumentTests.D(r, "sizeK") - size[c]) <= 1e-6 * Math.Max(1.0, size[c]), $"{r["nation"]} 階級 {c}：sizeK が国の合計と違う");
                checkedRows++;
            }
        }
        Assert.True(checkedRows >= 6, $"対照：最後の四半期の行が {checkedRows}");
        Assert.True(rows.Sum(r => SubstInstrumentTests.D(r, "birthsK")) > 0, "実走で出生が 0（DemoPop の口が繋がっていない）");
        Assert.True(rows.Sum(r => SubstInstrumentTests.D(r, "deathsK")) > 0, "実走で死が 0");
        Assert.True(rows.Sum(r => SubstInstrumentTests.D(r, "moveOutK")) > 0, "実走で社会移動の出が 0（Meritocracy の口が繋がっていない）");
        foreach (var g in rows.GroupBy(r => (r["quarter"], r["nation"])))
        {
            double inK = g.Sum(r => SubstInstrumentTests.D(r, "moveInK")), outK = g.Sum(r => SubstInstrumentTests.D(r, "moveOutK"));
            Assert.True(Math.Abs(inK - outK) <= 1e-6 * Math.Max(1.0, outK), $"{g.Key}：社会移動の入りの和 {inK:R} ≠ 出の和 {outK:R}");
        }
    }
}
