using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1496) c164cf 計器 clsflow_s（国×階級×四半期の出生・死・社会移動の道・押し込み・移民）。事前登録 measurements/m1496_20261201_prereg_cf.txt [3]。
/// 盤面は試験の中で置く。期待は試験が POP の Size の前後の差から自分で取る（計器の蓄えを期待に使わない）。T4 だけは手の値。
/// 突然変異：μ1 押し込みの段の札を FillJobs の札に→T2・μ2 Move の数えを 2 度に→T1・μ3 出生を隣の階級に→T4・μ4 MoveMigrants の口を外す→T5。
/// (1502) c165cg T8〜T14：道ごとの列を 1 つの道だけの盤面で個別に見る・飢えの死・徴募・兵の配り直し。事前登録 measurements/m1502_20261201_prereg_cg.txt [3]。
/// (1506) c166cu T15・T16：州の中の農村と都市の移り（PopDecision.Run）の 2 列。T14 は農民と労働者も各行の残り 0 で読む。事前登録 measurements/m1506_20261201_prereg_cu.txt [3]。
/// 突然変異（(1506)）：μ1 In と Out の札の入れ替え→T15・T16・μ2 Simulation の ClsUrbEnd の呼びを外す→T14・μ3 出し手が農村の時だけ足す→T16・μ4 ClsUrbEnd の足し込みを空に→T15・T16・T14。
/// 突然変異：μ1 forcedDest の札の入れ替え→T8・μ2 riseFrom の札の入れ替え→T10・μ3 DemoFamine の口を外す→T11・μ4 徴募の口を外す→T12・μ5 中流の転落の段の札の入れ替え→T9・μ6 配り直しを徴募の列へ→T13。</summary>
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

    // ---------------------------------------------------------------- (1502) c165cg：道ごとの列・飢え・徴募・配り直し ----------------------------------------------------------------

    private static Dictionary<Pop, double> PopSizes(World w) => w.Regions.SelectMany(r => r.Pops).ToDictionary(p => p, p => p.Size);

    private static double[] Children(World w)
    {
        var s = new double[NC];
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.Size > 0) s[(uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1] += p.AgeShare(0, 15) * p.Size;
        return s;
    }

    /// <summary>1 つの道だけの盤面：英仏を 1 四半期進め、社会移動の率を全て 0 にしてから <paramref name="keep"/> が試す道の率だけを戻す。
    /// 全ての POP の失業の移動平均を 0（職探しの道は出ない）・失業率を <paramref name="unemployment"/>（1＝空き 0・0＝空きあり）に置く。</summary>
    private static World OneRouteBoard(double unemployment, Action<Coefficients, Coefficients> keep)
    {
        var sim = Two(1789UL);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        var c = w.Coef; var d = new Coefficients();
        Assert.True(c.JobSearchRatePerQuarter.Value > 0 && c.JobSearchUsesEma > 0, "前提：職探しは失業の移動平均を読む");
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        c.JobSearchRatePerQuarter = new RatePerQuarter(0);   // 線 fx/servantjob 使用人の職探しは失業を読まず暮らしの差で出る＝失業 0 では止まらない
        c.PromotionSpeedPerQuarter = new RatePerQuarter(0); c.PettyEntryRatePerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0); c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0); c.MiddleExitRatePerQuarter = new RatePerQuarter(0);
        keep(c, d);
        foreach (var r in w.Regions) foreach (var p in r.Pops) { p.UnemploymentEma = new Share(0); p.UnemploymentRate = new Share(unemployment); }
        return w;
    }

    /// <summary>中流（ClassOf＝1・資本家と兵を除く）の 1 人あたりの稼ぎを点の半分（労働者 1.0×1.5×0.5）にする＝中流の出の条件（(2189) 旧は持ち金 0）。医者だけは 0.3＝同じ中流に 1.5 倍より多く稼ぐ席がある（FillJobs の同じ階級の段が動く）。</summary>
    private static void RuinMiddle(World w)
    {
        foreach (var r in w.Regions)
        {
            if (r.MeritFromIndex < 0) continue;
            var worker = r.Pops[r.MeritFromIndex];
            worker.EarnedPerMonth = worker.LastEarnedPerMonth = new MoneyPerMonth(1.0 * worker.Size);
            for (int i = 0; i < r.Pops.Count; i++)
                if (Meritocracy.ClassOf(r, i) == 1) r.Pops[i].EarnedPerMonth = r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth((i == r.DoctorPopIndex ? 0.3 : 0.75) * r.Pops[i].Size);
        }
    }

    private static readonly int[] OtherRouteCols =
    [
        Instruments.ClsDischargeOut, Instruments.ClsPromoOut, Instruments.ClsPettyOut, Instruments.ClsJobSearchOut, Instruments.ClsClergyJoinOut, Instruments.ClsClergyExitOut,
        Instruments.ClsMigIn, Instruments.ClsMigOut, Instruments.ClsDeathsFamine, Instruments.ClsDraftIn, Instruments.ClsDraftOut, Instruments.ClsSoldierRedist, Instruments.ClsBirths, Instruments.ClsDeaths,
    ];

    private static void AssertZero(double[] snap, System.Collections.Generic.IEnumerable<int> cols)
    {
        foreach (int k in cols) for (int c = 0; c < NC; c++) Assert.True(V(snap, c, k) == 0, $"階級 {c} 列 {k}：{V(snap, c, k):R}（この盤面では 0 のはず）");
    }

    private static double ColSum(double[] snap, int col) { double s = 0; for (int c = 0; c < NC; c++) s += V(snap, c, col); return s; }

    /// <summary>T8：中流の転落だけ・空き 0＝全て押し込み。押し込みの行き先（農民・労働者）の列は、試験が数えた受け手の階級の増えと合う。μ1（forcedDest の札の入れ替え）で赤。</summary>
    [Fact]
    public void 中流の転落の押し込みの行き先は受け手の階級の増えと合う()
    {
        var w = OneRouteBoard(1.0, (c, d) => c.MiddleExitRatePerQuarter = d.MiddleExitRatePerQuarter);
        RuinMiddle(w);
        var ch0 = Children(w);
        var (s0, s1, snap) = WithIns(() => StepMerit(w));
        var ch1 = Children(w);
        Assert.NotNull(snap);
        int sources = 0;
        for (int c = 0; c < NC; c++)
        {
            double outK = V(snap!, c, Instruments.ClsMidFallOut);
            Assert.True(Math.Abs(outK - V(snap, c, Instruments.ClsMoveOut)) <= Tol, $"階級 {c}：中流の転落の出≠全ての出（他の道が動いた）");
            Assert.True(Math.Abs(outK - (V(snap, c, Instruments.ClsMidForced) + V(snap, c, Instruments.ClsMidEmpty))) <= Tol, $"階級 {c}：出≠押し込み＋住民 0 の行き先");
            Assert.Equal(0.0, V(snap, c, Instruments.ClsMidPlacedMiddle));
            Assert.Equal(0.0, V(snap, c, Instruments.ClsMidPlacedLower));
            if (!(outK > 1e-6)) continue;
            sources++;
            Assert.Equal(0.0, V(snap, c, Instruments.ClsMoveIn));
            Assert.True(Math.Abs((s0[c] - s1[c]) - outK) <= Tol, $"階級 {c}：大きさの減り {s0[c] - s1[c]:R} ≠ midFallOutK {outK:R}");
            Assert.True(Math.Abs((ch0[c] - ch1[c]) - V(snap, c, Instruments.ClsChildMoved)) <= Tol, $"階級 {c}：0〜14 歳の減り {ch0[c] - ch1[c]:R} ≠ ageBand0to14MovedK {V(snap, c, Instruments.ClsChildMoved):R}");
            Assert.True(V(snap, c, Instruments.ClsChildMoved) > 1e-9, $"階級 {c}：対照・移った 0〜14 歳が 0");
        }
        Assert.True(sources >= 2, $"対照：中流の転落の出し手の階級が {sources}");
        double farmer = s1[PopClass.Peasant] - s0[PopClass.Peasant], worker = s1[PopClass.Worker] - s0[PopClass.Worker];
        Assert.True(Math.Abs(farmer - ColSum(snap!, Instruments.ClsForcedFarmer)) <= Tol, $"農民の増え {farmer:R} ≠ Σ forcedDestFarmerK {ColSum(snap, Instruments.ClsForcedFarmer):R}");
        Assert.True(Math.Abs(worker - ColSum(snap, Instruments.ClsForcedWorker)) <= Tol, $"労働者の増え {worker:R} ≠ Σ forcedDestWorkerK {ColSum(snap, Instruments.ClsForcedWorker):R}");
        Assert.True(Math.Max(farmer, worker) > 1e-4 && Math.Abs(farmer - worker) > 1e-4, $"対照：農民 {farmer:R}・労働者 {worker:R}（片方が正で互いに違うはず）");
        AssertZero(snap, OtherRouteCols.Concat(Enumerable.Range(Instruments.ClsRiseOut, Instruments.ClsFallEmpty - Instruments.ClsRiseOut + 1)));
    }

    /// <summary>T9：中流の転落だけ・空きあり＝FillJobs が置く。下の層と兵の POP の増え（試験が POP ごとに数える）＝1 つ下の段＋押し込み＋住民 0 の行き先。μ5（段の札の入れ替え）で赤。</summary>
    [Fact]
    public void 中流の転落のFillJobsの段は受け手の層の増えと合う()
    {
        var w = OneRouteBoard(0.0, (c, d) => c.MiddleExitRatePerQuarter = d.MiddleExitRatePerQuarter);
        RuinMiddle(w);
        var lower = new HashSet<Pop>();
        foreach (var r in w.Regions) for (int i = 0; i < r.Pops.Count; i++) if (r.Pops[i].IsSoldier || Meritocracy.ClassOf(r, i) == 0) lower.Add(r.Pops[i]);
        var p0 = PopSizes(w);
        var (_, _, snap) = WithIns(() => StepMerit(w));
        Assert.NotNull(snap);
        double lowerGain = 0;
        foreach (var kv in p0) if (lower.Contains(kv.Key)) lowerGain += kv.Key.Size - kv.Value;
        double outK = ColSum(snap!, Instruments.ClsMidFallOut), same = ColSum(snap, Instruments.ClsMidPlacedMiddle), below = ColSum(snap, Instruments.ClsMidPlacedLower);
        double pushed = ColSum(snap, Instruments.ClsMidForced) + ColSum(snap, Instruments.ClsMidEmpty);
        Assert.True(Math.Abs(outK - ColSum(snap, Instruments.ClsMoveOut)) <= Tol, "中流の転落の出≠全ての出（他の道が動いた）");
        Assert.True(Math.Abs(lowerGain - (below + pushed)) <= Tol, $"下の層と兵の増え {lowerGain:R} ≠ 1 つ下の段 {below:R}＋押し込み {pushed:R}");
        Assert.True(Math.Abs(same - (outK - lowerGain)) <= Tol, $"同じ階級の段 {same:R} ≠ 出 {outK:R}−下の層の増え {lowerGain:R}");
        Assert.True(same > 1e-4 && below > 1e-4 && Math.Abs(same - below) > 1e-4, $"対照：同じ階級の段 {same:R}・1 つ下の段 {below:R}（どちらも正で互いに違うはず）");
        AssertZero(snap, OtherRouteCols.Concat(Enumerable.Range(Instruments.ClsRiseOut, Instruments.ClsFallEmpty - Instruments.ClsRiseOut + 1)));
    }

    /// <summary>T10：資本家への昇格だけ。資本家の行の riseFrom の 3 列は、試験が数えた商人・職人・その他の階級の減りと合う。μ2（商人と職人の札の入れ替え）で赤。</summary>
    [Fact]
    public void 資本家への昇格の出どころの列は出し手の階級の減りと合う()
    {
        var w = OneRouteBoard(0.0, (c, d) => { c.CapitalRiseRatePerQuarter = d.CapitalRiseRatePerQuarter; });   // (1806) c240cr 旧＝閾値 0 で持ち金が正の全ての席を昇らせた・新＝閾値が無く持ち金が正なら昇る（同じ母集合）
        int merchant = -1, artisan = -1;
        foreach (var r in w.Regions)
        {
            if (r.MerchantPopIndex >= 0) merchant = r.Pops[r.MerchantPopIndex].ClassId;
            if (r.ArtisanPopIndex >= 0) artisan = r.Pops[r.ArtisanPopIndex].ClassId;
        }
        Assert.True(merchant >= 0 && artisan >= 0 && merchant != artisan, "前提：商人と職人の階級がある");
        var (s0, s1, snap) = WithIns(() => StepMerit(w));
        Assert.NotNull(snap);
        int cap = PopClass.Capitalist;
        double others = 0;
        for (int c = 0; c < NC; c++)
        {
            if (c == cap) continue;
            double fell = s0[c] - s1[c];
            Assert.True(Math.Abs(fell - V(snap!, c, Instruments.ClsRiseOut)) <= Tol, $"階級 {c}：大きさの減り {fell:R} ≠ riseOutK {V(snap, c, Instruments.ClsRiseOut):R}");
            Assert.True(Math.Abs(fell - V(snap, c, Instruments.ClsMoveOut)) <= Tol, $"階級 {c}：減り≠全ての出（他の道が動いた）");
            if (c != merchant && c != artisan) others += fell;
        }
        double dm = s0[merchant] - s1[merchant], da = s0[artisan] - s1[artisan];
        Assert.True(dm > 1e-6 && da > 1e-6 && Math.Abs(dm - da) > 1e-6 && others > 1e-6, $"対照：商人 {dm:R}・職人 {da:R}・その他 {others:R}（全て正・商人と職人は違うはず）");
        Assert.True(Math.Abs(V(snap!, cap, Instruments.ClsRiseFromMerchant) - dm) <= Tol, $"riseFromMerchantK {V(snap, cap, Instruments.ClsRiseFromMerchant):R} ≠ 商人の減り {dm:R}");
        Assert.True(Math.Abs(V(snap, cap, Instruments.ClsRiseFromArtisan) - da) <= Tol, $"riseFromArtisanK {V(snap, cap, Instruments.ClsRiseFromArtisan):R} ≠ 職人の減り {da:R}");
        Assert.True(Math.Abs(V(snap, cap, Instruments.ClsRiseFromMiddle) - others) <= Tol, $"riseFromMiddleK {V(snap, cap, Instruments.ClsRiseFromMiddle):R} ≠ その他の階級の減り {others:R}");
        for (int c = 0; c < NC; c++) if (c != cap) for (int k = Instruments.ClsRiseFromMiddle; k <= Instruments.ClsRiseFromArtisan; k++) Assert.Equal(0.0, V(snap, c, k));
        AssertZero(snap, OtherRouteCols.Concat(Enumerable.Range(Instruments.ClsFallOut, Instruments.ClsForcedWorker - Instruments.ClsFallOut + 1)));
    }

    /// <summary>(台帳 A179) 死んだ兵の遺産の会計の 6 列（兵士の行だけ）。段 0.06・首都の兵の 1 人の貯蓄 50 の盤で、手の数（死者×50・その 0.06・0.94）と、生き残りの差 1e-9 未満。
    /// 首都のほかの層の列は 0。受け手の居ない州と貯蓄 0 の兵は、額に数えず estateSkipK に入る。突然変異「税を引かずに全額移す」「遺産を渡さない」で赤。</summary>
    [Theory]
    [InlineData(true, 50.0)]
    [InlineData(false, 50.0)]
    [InlineData(true, 0.0)]
    public void 死んだ兵の遺産の会計は手の数と合う(bool heirs, double each)
    {
        var sim = Two(1789UL); var w = sim.Nations[0].World; var r = w.Region; var s = r.Pops[r.SoldierPopIndex];
        w.Inheritance = InheritanceLaw.Mid; r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0;
        s.SetSavings(each * s.Size); if (!heirs) foreach (var p in r.Pops) if (!p.IsSoldier) p.Size = 0;
        double n0 = s.Size, d = 0.1 * n0;
        Assert.True(n0 > 1, "前提：首都に兵が居る");
        var snap = WithIns(() =>
        {
            Instruments.ClsflowReset(w);
            w.KillPops([s], null, d, violent: false);
            Estate.Settle(w, [new Estate.Dead(r, s, n0, n0 - s.Size)]);
            return Instruments.ClsflowSnapshot(w);
        })!;
        double all = heirs ? each * d : 0.0; int c = s.ClassId;
        void Eq(double want, int col, string what) => Assert.True(Math.Abs(V(snap, c, col) - want) <= 1e-9 * 50.0 * n0, $"{what}：{V(snap, c, col):R} ≠ 手の値 {want:R}");
        Eq(all, Instruments.ClsEstDead, "死者の分"); Eq(0.06 * all, Instruments.ClsEstTax, "相続税"); Eq(0.94 * all, Instruments.ClsEstMoved, "移した額");
        Eq(d, Instruments.ClsEstDeadK, "決済に届いた死者"); Eq(heirs && each > 0 ? 0.0 : d, Instruments.ClsEstSkipK, "額に数えなかった死者");
        Assert.True(V(snap, c, Instruments.ClsEstGapMax) < 1e-12, $"生き残りの差 {V(snap, c, Instruments.ClsEstGapMax):R}");
        for (int k = 0; k < NC; k++) if (k != c) for (int col = Instruments.ClsEstDead; col <= Instruments.ClsEstSkipK; col++) Assert.Equal(0.0, V(snap, k, col));
    }

    /// <summary>(台帳 A179) 人口の段を 1 か月：決済に届いた兵の死者 estateDeadK は、別の口（DemoPop・DemoFamine）が数えた平常の死＋飢えの死と同じ。突然変異「人口の段の Estate.Settle の呼びを外す」で赤。人数は計器が層から読み直すので「飢えの分を足さない」は赤にならない（額の側の試験 SoldierEstateTests の T8 が見る）。</summary>
    [Fact]
    public void 決済に届いた兵の死者は平常の死と飢えの死の和と同じ()
    {
        var sim = Two(1789UL); var n = sim.Nations[0]; var w = n.World;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = (p.IsSoldier ? 0.4 : 1.0) * p.FoodNeed; if (p.IsSoldier) p.SetSavings(50.0 * p.Size); }
        var snap = WithIns(() => { Instruments.ClsflowReset(w); n.DemographicStep(); return Instruments.ClsflowSnapshot(w); })!;
        int c = SoldierClass(w); double normal = V(snap, c, Instruments.ClsDeaths), famine = V(snap, c, Instruments.ClsDeathsFamine), got = V(snap, c, Instruments.ClsEstDeadK);
        Assert.True(normal > 1e-6 && famine > 1e-6, $"前提：平常の死 {normal:R}・飢えの死 {famine:R}");
        Assert.True(Math.Abs(got - (normal + famine)) <= 1e-9 * Sizes(w)[c], $"決済に届いた死者 {got:R} ≠ 平常＋飢え {normal + famine:R}");
        Assert.True(V(snap, c, Instruments.ClsEstMoved) > 0, "移した額が 0");
    }

    /// <summary>T11：飢えの死は、その POP の階級の deathsFamineK だけに入る（手の値 2.5）。μ3（DemoFamine の口を外す）で赤。</summary>
    [Fact]
    public void 飢えの死はそのPOPの階級の行に入る()
    {
        var sim = Two(1789UL);
        var w = sim.Nations[0].World;
        var p = w.Regions[0].Pops.Find(x => x.ClassId == PopClass.Worker && !x.IsSoldier)!;
        Assert.True(p.Size > 3, "前提：労働者が居る");
        var snap = WithIns(() =>
        {
            Instruments.ClsflowReset(w);
            var wt = new double[p.Ages.Length]; Array.Fill(wt, 1.0);
            Instruments.DemoFamine(w, p, 2.5, wt);
            return Instruments.ClsflowSnapshot(w);
        });
        Assert.NotNull(snap);
        for (int c = 0; c < NC; c++)
            for (int k = 0; k < K; k++)
            {
                double want = c == PopClass.Worker && k == Instruments.ClsDeathsFamine ? 2.5 : 0.0;
                Assert.True(V(snap!, c, k) == want, $"階級 {c} 列 {k}：{V(snap, c, k):R}（期待 {want}）");
            }
    }

    private static int SoldierClass(World w) => w.Regions.SelectMany(r => r.Pops).First(p => p.IsSoldier).ClassId;

    /// <summary>T12：徴募（Military.Step の DrawFromPool）。兵の階級の増え＝draftInK・徴募の階級の減り＝その行の draftOutK。μ4（徴募の口を外す）で赤。</summary>
    [Fact]
    public void 徴募は兵の行の入りと出し手の階級の行の出に入る()
    {
        var sim = Two(1789UL);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        var c = w.Coef;
        Assert.False(w.WarmupFrozen);
        w.ConscriptionLaw = ConscriptionLaw.Selective;
        // (1682) 旗 SoldierToVacantSeat を焼いた＝配り直し（席を超える州の兵を空席へ）が必ず走る。徴募の口だけを見るため、どの州の兵も席の半分以下に置く（超過 0＝配り直しは動かさない）
        double natSeat = Military.EstablishmentOf(w, c, out double natMan);
        Assert.True(natSeat > 0 && natMan > 0, $"前提：定員 {natSeat}・母数 {natMan}");
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.IsSoldier) p.Size = Math.Min(p.Size * 0.5, 0.5 * natSeat * (Military.RegionManpower(r, c) / natMan));
        int sol = SoldierClass(w), ca = c.SoldierRecruitClassA, cb = c.SoldierRecruitClassB;
        Assert.True(ca != cb && ca != sol && cb != sol, "前提：徴募の階級 A・B と兵の階級が別");
        var s0 = Sizes(w);
        var snap = WithIns(() => { Instruments.ClsflowReset(w); Military.Step(w, c, atWar: false); return Instruments.ClsflowSnapshot(w); });
        var s1 = Sizes(w);
        Assert.NotNull(snap);
        double inK = s1[sol] - s0[sol], outA = s0[ca] - s1[ca], outB = s0[cb] - s1[cb];
        Assert.True(inK > 1e-4 && outA > 1e-6 && outB > 1e-6 && Math.Abs(outA - outB) > 1e-6, $"対照：兵の増え {inK:R}・A の減り {outA:R}・B の減り {outB:R}");
        Assert.True(Math.Abs(V(snap!, sol, Instruments.ClsDraftIn) - inK) <= Tol, $"draftInK {V(snap, sol, Instruments.ClsDraftIn):R} ≠ 兵の増え {inK:R}");
        Assert.True(Math.Abs(V(snap, ca, Instruments.ClsDraftOut) - outA) <= Tol, $"階級 A の draftOutK {V(snap, ca, Instruments.ClsDraftOut):R} ≠ 減り {outA:R}");
        Assert.True(Math.Abs(V(snap, cb, Instruments.ClsDraftOut) - outB) <= Tol, $"階級 B の draftOutK {V(snap, cb, Instruments.ClsDraftOut):R} ≠ 減り {outB:R}");
        Assert.True(Math.Abs(ColSum(snap, Instruments.ClsDraftIn) - ColSum(snap, Instruments.ClsDraftOut)) <= Tol, "Σ draftInK ≠ Σ draftOutK");
        Assert.Equal(3, snap.Count(v => v != 0));
    }

    /// <summary>T13：兵の配り直し（Military.MoveToVacantSeats）。出し手の兵の POP の減りの和＝兵の行の soldierRedistK・兵の階級の大きさは変わらない。μ6（配り直しを徴募の列へ）で赤。</summary>
    [Fact]
    public void 兵の配り直しは兵の行の総量にだけ入る()
    {
        var sim = Two(1789UL);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        var c = w.Coef;
        var soldiers = w.Regions.SelectMany(r => r.Pops).Where(p => p.IsSoldier && p.Size > 1e-6).ToList();
        Assert.True(soldiers.Count >= 2, "前提：兵の居る州が 2 つ以上");
        soldiers[0].Size *= 3.0;
        for (int i = 1; i < soldiers.Count; i++) soldiers[i].Size *= 0.5;
        int sol = SoldierClass(w);
        var p0 = PopSizes(w); var s0 = Sizes(w);
        var snap = WithIns(() =>
        {
            Instruments.ClsflowReset(w);
            double seatsNat = Military.EstablishmentOf(w, c, out double natManpower);
            Military.MoveToVacantSeats(w, c, seatsNat, natManpower, double.NaN);
            return Instruments.ClsflowSnapshot(w);
        });
        var s1 = Sizes(w);
        double gave = 0;
        foreach (var kv in p0) if (kv.Key.Size < kv.Value) gave += kv.Value - kv.Key.Size;
        Assert.True(gave > 1e-4, $"対照：配り直しで動いた兵 {gave:R}");
        Assert.NotNull(snap);
        Assert.True(Math.Abs(V(snap!, sol, Instruments.ClsSoldierRedist) - gave) <= Tol, $"soldierRedistK {V(snap, sol, Instruments.ClsSoldierRedist):R} ≠ 出し手の兵の減りの和 {gave:R}");
        Assert.True(Math.Abs(s1[sol] - s0[sol]) <= Tol, "兵の階級の大きさが変わった");
        Assert.Equal(1, snap.Count(v => v != 0));
    }

    /// <summary>T14：実走（英仏・4 四半期・外交を止めた 2 国）。国×四半期ごとに Σ draftInK＝Σ draftOutK。
    /// 国×階級×四半期の大きさの差（試験が数える）＝出生−死−飢えの死＋社会移動の入り−出＋移民の入り−出＋徴募の入り−出。
    /// (1506) ＋農村と都市の移りの入り−出（ruralUrbanInK−ruralUrbanOutK）＝農民と労働者も各行の残り 0（前は国×四半期の対の和 0 で読んでいた）。
    /// 表が数えない書き手のある階級は残りを対で読む：技師と研究者＝越境で、四半期ごとの 2 国の残りの和が 0。他の階級は残り 0。</summary>
    [Fact]
    public void 実走の大きさの差は列の和と合う()
    {
        const ulong seed = 1789UL; const int quarters = 4;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_clsflow_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two(seed);
        // (1602) 盤面の前提（㊴・軌道に依る前提）：表が数えない書き手（World.KillPops の暴力の死＝反乱の鎮圧・粛清・列は popclose_s の killedViolentK）が 4 四半期に走らない事に依っていた
        //   （旗 1 の軌道では仏の 3 四半期目に鎮圧の死 0.27 千人）。この試験が見るのは列の和と大きさの差の閉じ方＝鎮圧の死を 0 に置く。
        foreach (var n in sim.Nations) n.World.Coef.RevoltSuppressDeadFrac = new Share(0);
        Assert.All(sim.Nations, n => Assert.Equal(0.0, n.World.Coef.RevoltSuppressDeadFrac.Value));
        var sizes = new List<Dictionary<string, double[]>>();
        try
        {
            for (int q = 0; q < quarters; q++)
            {
                sim.StepQuarter(); Instruments.Quarter(sim, seed, q);
                sizes.Add(sim.Nations.ToDictionary(n => Instruments.NameOf(n.World), n => Sizes(n.World)));
            }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, $"clsflow_s{seed}.tsv"), Instruments.ClsflowHeaderText);
        try { System.IO.Directory.Delete(dir, true); } catch { }
        static double D(Dictionary<string, string> r, string k) => SubstInstrumentTests.D(r, k);
        double urbOutAll = 0;
        foreach (var g in rows.GroupBy(r => (r["quarter"], r["nation"])))
        {
            double inK = g.Sum(r => D(r, "draftInK")), outK = g.Sum(r => D(r, "draftOutK"));
            Assert.True(Math.Abs(inK - outK) <= 1e-6 * Math.Max(1.0, outK), $"{g.Key}：徴募の入りの和 {inK:R} ≠ 出の和 {outK:R}");
            // (1511) 農村と都市の移りは国の中で閉じる＝国×四半期の入りの和＝出の和（各行の残り 0 だけでは、入りだけの小さなずれが階級の大きさの許容に埋もれる）
            double urbIn = g.Sum(r => D(r, "ruralUrbanInK")), urbOut = g.Sum(r => D(r, "ruralUrbanOutK"));
            Assert.True(Math.Abs(urbIn - urbOut) <= 1e-6 * Math.Max(1.0, urbOut), $"{g.Key}：農村と都市の移りの入りの和 {urbIn:R} ≠ 出の和 {urbOut:R}");
            urbOutAll += urbOut;
        }
        Assert.True(urbOutAll > 1e-3, $"対照：農村と都市の移りの出の和 {urbOutAll:R}（0 なら入りの和＝出の和は何も見ていない）");
        int closed = 0;
        var cross = new Dictionary<(int Q, int Cls), double>();
        double urbAbs = 0;
        foreach (var r in rows)
        {
            int q = int.Parse(r["quarter"], System.Globalization.CultureInfo.InvariantCulture), c = int.Parse(r["classId"], System.Globalization.CultureInfo.InvariantCulture);
            if (q == 0) continue;
            double delta = sizes[q][r["nation"]][c] - sizes[q - 1][r["nation"]][c];
            double flows = D(r, "birthsK") - D(r, "deathsK") - D(r, "deathsFamineK") + D(r, "moveInK") - D(r, "moveOutK") + D(r, "migrationInK") - D(r, "migrationOutK") + D(r, "draftInK") - D(r, "draftOutK")
                + D(r, "ruralUrbanInK") - D(r, "ruralUrbanOutK");
            double rest = delta - flows;
            if (c == PopClass.Peasant || c == PopClass.Worker) urbAbs += Math.Abs(D(r, "ruralUrbanInK") - D(r, "ruralUrbanOutK"));
            if (c == PopClass.Engineer || c == PopClass.Researcher) { cross[(q, c)] = cross.GetValueOrDefault((q, c)) + rest; continue; }
            Assert.True(Math.Abs(rest) <= 1e-6 * Math.Max(1.0, sizes[q][r["nation"]][c]), $"{r["nation"]} 四半期 {q} 階級 {c}：大きさの差 {delta:R} ≠ 列の和 {flows:R}");
            closed++;
        }
        foreach (var kv in cross) Assert.True(Math.Abs(kv.Value) <= 1e-5, $"{kv.Key}：越境の階級の 2 国の残りの和 {kv.Value:R}");
        Assert.True(closed >= (quarters - 1) * 2 * 5, $"対照：照らした行が {closed}");
        Assert.True(urbAbs > 1e-3, $"対照：農民と労働者の行の農村と都市の移りの純 {urbAbs:R}（0 なら列が実走で動いていない）");
    }

    /// <summary>農村と都市の対の盤面（英の最初の対のある州）：1 人・月の現金と自給・食べ物の充足を置き、Simulation.cs と同じ並び（口→PopDecision.Run→口）で 1 回回す。
    /// 返すのは（国の階級ごとの前の大きさ・後の大きさ・蓄えの写し・農村の階級・都市の階級・都市の POP の前の大きさ）。</summary>
    private static (double[] S0, double[] S1, double[] Snap, int RuralCls, int UrbanCls, double Urban0) RunPair(double earnedR, double subR, double earnedU, double urbanFill)
    {
        var sim = Two(1789UL);
        var w = sim.Nations[0].World; var c = w.Coef;
        Assert.False(w.WarmupFrozen);
        Region? r = null; Pop? rural = null, urban = null;
        foreach (var x in w.Regions)
        {
            var (a, b) = PopDecision.MigrationPair(x);
            if (a is not null && b is not null && a.Size > 1.0 && b.Size > 1.0) { r = x; rural = a; urban = b; break; }
        }
        Assert.True(r is not null, "前提：農村と都市の対のある州が無い");
        Assert.True(rural!.ClassId != urban!.ClassId, "前提：対の 2 つの POP の階級が同じ");
        c.HousingNeedPerUrban = 0;
        Assert.Equal(0.8, c.FamineMigrationFillGate);
        rural.EarnedPerMonth = rural.LastEarnedPerMonth = new MoneyPerMonth(earnedR * rural.Size); rural.SubsistenceValuePerMonth = new MoneyPerMonth(subR * rural.Size);
        urban.EarnedPerMonth = urban.LastEarnedPerMonth = new MoneyPerMonth(earnedU * urban.Size);
        rural.FoodNeed = 0.8 * rural.Size; rural.FoodMet = 0.95 * rural.FoodNeed;
        urban.FoodNeed = 0.8 * urban.Size; urban.FoodMet = urbanFill * urban.FoodNeed;
        double u0 = urban.Size;
        var s0 = Sizes(w);
        var snap = WithIns(() =>
        {
            Instruments.ClsflowReset(w);
            Instruments.ClsUrbBegin(r!);
            PopDecision.Run(r!, c, 1.0);
            Instruments.ClsUrbEnd(w);
            return Instruments.ClsflowSnapshot(w);
        });
        Assert.NotNull(snap);
        return (s0, Sizes(w), snap!, rural.ClassId, urban.ClassId, u0);
    }

    /// <summary>T15：農村→都市だけ（都市の現金が高い・飢えの門の外）。農村の階級の減り＝その行の ruralUrbanOutK・都市の階級の増え＝その行の ruralUrbanInK・他の升は全て 0。(1506) μ1・μ4 で赤。</summary>
    [Fact]
    public void 農村から都市への移りは農村の行の出と都市の行の入りに入る()
    {
        var (s0, s1, snap, rc, uc, _) = RunPair(earnedR: 0.10, subR: 0.0, earnedU: 0.60, urbanFill: 0.95);
        double outK = s0[rc] - s1[rc], inK = s1[uc] - s0[uc];
        Assert.True(outK > 1e-6 && inK > 1e-6, $"対照：農村の減り {outK:R}・都市の増え {inK:R}");
        Assert.True(Math.Abs(V(snap, rc, Instruments.ClsRuralUrbanOut) - outK) <= Tol, $"農村の行の ruralUrbanOutK {V(snap, rc, Instruments.ClsRuralUrbanOut):R} ≠ 減り {outK:R}");
        Assert.True(Math.Abs(V(snap, uc, Instruments.ClsRuralUrbanIn) - inK) <= Tol, $"都市の行の ruralUrbanInK {V(snap, uc, Instruments.ClsRuralUrbanIn):R} ≠ 増え {inK:R}");
        Assert.True(Math.Abs(V(snap, rc, Instruments.ClsRuralUrbanOut) - V(snap, uc, Instruments.ClsRuralUrbanIn)) <= Tol, $"(1511) 出と入りが合わない：農村の行の ruralUrbanOutK {V(snap, rc, Instruments.ClsRuralUrbanOut):R} ≠ 都市の行の ruralUrbanInK {V(snap, uc, Instruments.ClsRuralUrbanIn):R}");
        Assert.Equal(2, snap.Count(v => v != 0));
    }

    /// <summary>T16：都市→農村（飢えの門の負の枝・旗 FamineGateReturnsRural 1）。動く量は手の算術（g＝2×(0.60−1.10)÷1.70・Mobility×|g|×都市の POP の前の大きさ）。
    /// 都市の階級の行の ruralUrbanOutK と農村の階級の行の ruralUrbanInK だけに入る。(1506) μ1・μ3・μ4 で赤。</summary>
    [Fact]
    public void 都市から農村への戻りは都市の行の出と農村の行の入りに入る()
    {
        var (s0, s1, snap, rc, uc, u0) = RunPair(earnedR: 0.10, subR: 1.00, earnedU: 0.60, urbanFill: 0.5);
        double outK = s0[uc] - s1[uc], inK = s1[rc] - s0[rc];
        double hand = 0.02 * (2.0 * (1.10 - 0.60) / 1.70) * u0;
        Assert.True(hand > 1e-6 && Math.Abs(outK - hand) <= 1e-9 * Math.Max(1.0, hand), $"対照：都市の減り {outK:R} ≠ 手の値 {hand:R}");
        Assert.True(Math.Abs(V(snap, uc, Instruments.ClsRuralUrbanOut) - outK) <= Tol, $"都市の行の ruralUrbanOutK {V(snap, uc, Instruments.ClsRuralUrbanOut):R} ≠ 減り {outK:R}");
        Assert.True(Math.Abs(V(snap, rc, Instruments.ClsRuralUrbanIn) - inK) <= Tol, $"農村の行の ruralUrbanInK {V(snap, rc, Instruments.ClsRuralUrbanIn):R} ≠ 増え {inK:R}");
        Assert.True(Math.Abs(V(snap, uc, Instruments.ClsRuralUrbanOut) - V(snap, rc, Instruments.ClsRuralUrbanIn)) <= Tol, $"(1511) 出と入りが合わない：都市の行の ruralUrbanOutK {V(snap, uc, Instruments.ClsRuralUrbanOut):R} ≠ 農村の行の ruralUrbanInK {V(snap, rc, Instruments.ClsRuralUrbanIn):R}");
        Assert.Equal(2, snap.Count(v => v != 0));
    }
}
