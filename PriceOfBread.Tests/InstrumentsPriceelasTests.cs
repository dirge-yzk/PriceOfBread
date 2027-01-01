using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2254) c349pi 計器 priceelas_s・pebudget_s の番人（事前登録 measurements/m2254_20261224_prereg_pi.txt）。盤面は試験の中で置き、期待は手の数（エンジンの関数・計器の列から作らない）。
/// 弾力＝縛られた行 1・縛られない非食は財の弾力・留めに当たる行 0・食は混ざり t·p·(1−s)／持ち寄りの和÷月初の予算の区分／清算の行の数え／往復と上がり続け（24 か月の窓）／供給に対する倍の区分。</summary>
[Collection("Instruments")]
public class InstrumentsPriceelasTests
{
    private static string TempDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pe_" + Guid.NewGuid().ToString("N"));
    private static void Done(string dir) { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.PcEveryYears = 10; try { System.IO.Directory.Delete(dir, true); } catch { } }
    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1, Math.Abs(want)), $"{what}：期待 {want}・実際 {got}");
    private static MultiNationSim NewSim()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83);
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        return sim;
    }
    private static void OneMonth(MultiNationSim sim) { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }
    private static int O(int g) => g * Instruments.PeLen;
    private const double Rich = 1e6;   // 手元の額が籠の費用よりずっと大きい（費用が手元に届かない）盤の値

    private static Good NonFood() => new Good { Id = 7, Name = "手の盤の日用品", Tier = GoodTier.Daily, RefPrice = 2.0, Elasticity = 0.8 };   // 手で置く財（基準 2・弾力 0.8・日用品＝留め 2.5）

    [Fact]
    public void 盤1_弾力は縛られた行1_縛られない非食は財の弾力_留めに当たる行は0_食は混ざりの微分()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; var c = w.Coef;
            var gd = NonFood(); int g = gd.Id; double e = gd.Elasticity, elasMax = gd.Tier == GoodTier.Daily ? c.DemandElasticityMaxDaily : c.PriceFactorMax;
            Instruments.PeHead(r, 0, 100);
            // 縛られた行（欲しい 10・買えた 6・買い値 2）＝額 12・弾力 1
            Instruments.PeRow(w, r, c, gd, 0, 6, 10, 2.0, false, false);
            // 縛られない行で買い値が基準＝(基準÷買い値)^e＝1＜留め：額 5×基準・弾力 e
            double p0 = gd.RefPrice; Instruments.PeRow(w, r, c, gd, 0, 5, 5, p0, false, false);
            // 縛られない行で買い値が低い（(基準÷買い値)^e が留め以上）＝留めに当たる行は弾力 0
            double pLow = p0 * 0.5 / Math.Pow(elasMax, 1.0 / e); Assert.True(Math.Pow(p0 / pLow, e) >= elasMax);
            Instruments.PeRow(w, r, c, gd, 0, 3, 3, pLow, false, false);
            var a = Instruments.PeRegPeek(r)!.Value.A;
            Is(3, a[O(g) + Instruments.PeHhRows], "行の数"); Is(1, a[O(g) + Instruments.PeHhBound], "縛られた行の数");
            Is(12 + 5 * p0 + 3 * pLow, a[O(g) + Instruments.PeHhVal], "額の和");
            Is(12 * 1.0 + 5 * p0 * e + 3 * pLow * 0.0, a[O(g) + Instruments.PeHhElasW], "弾力の重み＝縛られた 12×1＋縛られない 5×基準×e＋留めの行 0");
            // (2258) 授業（基準 2・弾力 0.8）：基準の 0.8 倍の安い行は (1/0.8)^0.8＝1.195 で必要の量（因子 1）に当たる＝弾力 0（留めを 1.4 と読むと 0.8 になる）。基準の 2 倍の高い行は弾力 0.8
            var ed = new Good { Id = Catalog.EducationId, Name = "手の盤の授業", Tier = GoodTier.Service, RefPrice = 2.0, Elasticity = 0.8 }; int eo = O(ed.Id);
            Instruments.PeRow(w, r, c, ed, 0, 7, 7, 1.6, false, false);
            Is(7 * 1.6, a[eo + Instruments.PeHhVal], "安い授業の額"); Is(0, a[eo + Instruments.PeHhElasW], "安い授業の行の弾力の重み");
            Instruments.PeRow(w, r, c, ed, 0, 7, 7, 4.0, false, false);
            Is(7 * 4.0 * 0.8, a[eo + Instruments.PeHhElasW], "高い授業の行の弾力の重み＝額×0.8");
            // 食：t=2・基準の値段 1・1.2・1.5・必要の重み 1 から割合を手で作り、PeFood が t を割合から復元して t·p·(1−s) を書く
            var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
            var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length];
            double[] p3 = [1.0, 1.2, 1.5]; double t = 2.0, sw = 0; var wt = new double[3];
            for (int j = 0; j < 3; j++) { ee[order[j].Id] = 1; bp[order[j].Id] = p3[j]; wt[j] = Math.Exp(-(p3[j] - 1.0) * t); sw += wt[j]; }
            double qty = 4.0; var q = new double[3]; for (int j = 0; j < 3; j++) q[j] = qty * wt[j] / sw;
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, Rich, false, false);
            var fe = Instruments.PeFoodEpsPeek(r)!;
            for (int j = 0; j < 3; j++) Is(t * p3[j] * (1.0 - wt[j] / sw), fe[0 * r.Markets.Length + order[j].Id], $"食 {j} の弾力＝t·p·(1−s)", 1e-6);
            // 食の縛られた層（解いた層＝量＝必要・費用＝手元・籠が 3 財）は手元を止めた式（値は盤 11＝手の式で −1.941・2.077・3.315）。1 ではない
            double unit1 = 0; for (int j = 0; j < 3; j++) unit1 += wt[j] / sw * p3[j];
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, qty * unit1, true, false);
            double[] pinned = [-1.941, 2.077, 3.315];
            for (int j = 0; j < 3; j++) Is(pinned[j], fe[order[j].Id], $"縛られた食 {j} は手元を止めた式", 2e-3);
            // 食の行：縛られない行は混ざりの値・縛られた行は 1
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, Rich, false, false);
            int fg = order[1].Id; double want = t * 1.2 * (1.0 - wt[1] / sw);
            double w0 = Instruments.PeRegPeek(r)!.Value.A[O(fg) + Instruments.PeHhElasW];
            Instruments.PeRow(w, r, c, order[1], 0, 1, 1, 1.2, true, false);
            double w1 = Instruments.PeRegPeek(r)!.Value.A[O(fg) + Instruments.PeHhElasW] - w0;
            Is(1.2 * want, w1, "食の縛られない行の弾力の重み＝額×混ざりの微分", 1e-6);
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤2_持ち寄りの和は層ごとに数え_予算の1倍と1点5倍の層が区分に1つずつ()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("pebudget_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; var c = w.Coef;
            var idx = Enumerable.Range(0, r.Pops.Count).Where(i => r.Pops[i].Size > 0).Take(2).ToList(); Assert.True(idx.Count == 2, "前提：人の居る層が 2 つ");
            var gd = NonFood();
            foreach (int i in idx) Instruments.PeHead(r, i, 10);
            Instruments.PeRow(w, r, c, gd, idx[0], 10, 10, 1.0, false, false);   // 持ち寄り 10＝1.0 倍
            Instruments.PeRow(w, r, c, gd, idx[1], 15, 15, 1.0, false, false);   // 持ち寄り 15＝1.5 倍
            Instruments.PeClose(w, r);
            var bud = Instruments.PeRegPeek(r)!.Value.Bud;
            Is(2, bud[0], "層の月数"); Is(20, bud[1], "月初の予算の和"); Is(25, bud[2], "持ち寄りの和");
            for (int k = 0; k < 5; k++) Is(k is 1 or 2 ? 1 : 0, bud[3 + k], $"区分 {k} の層の数");
            Is(10, bud[8 + 1], "1.0 倍の層の予算"); Is(10, bud[8 + 2], "1.5 倍の層の予算");
            Assert.Equal(1, Instruments.PeRatioBucket(1.0)); Assert.Equal(2, Instruments.PeRatioBucket(1.5)); Assert.Equal(0, Instruments.PeRatioBucket(0.3)); Assert.Equal(3, Instruments.PeRatioBucket(1.9)); Assert.Equal(4, Instruments.PeRatioBucket(3.0));
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤3_清算の行は売り手の居る行_品不足の行_手取りのある行_組の数が手の数と合う()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[1].World; int g = 3;
            Instruments.PeRowExit(w, g, Instruments.TsExit.Dealt, true, 0.0, 3);
            Instruments.PeRowExit(w, g, Instruments.TsExit.PriceHigh, false, 0.0, 1);
            Instruments.PeRowExit(w, g, Instruments.TsExit.CapMid, false, 2.0, 4);
            Instruments.PeRowExit(w, g, Instruments.TsExit.Budget, false, 0.0, 2);
            Instruments.PeRowExit(w, g, Instruments.TsExit.YZero, false, 5.0, 0);
            Instruments.PeRowExit(w, g, Instruments.TsExit.Dealt, true, 0.0, 0);   // 売れる量 0 の売り手を外した後に取引できた行＝手取りがある＝yZero に数えない
            var a = Instruments.PeClearPeek(w)!; int o = g * Instruments.PcL;
            Is(1, a[o + 5], "売れる量 0 の売り手だけの行（YZero で手取りなし）");
            Is(6, a[o], "行"); Is(4, a[o + 1], "売り手の居た行（取引 2・枠切れ・予算）"); Is(2, a[o + 2], "品不足の行"); Is(2, a[o + 3], "手取りのある行"); Is(10, a[o + 4], "組の数");
        }
        finally { Done(dir); }
    }

    private static double Feed(World w, Region r, int g, Func<int, double> lnP, int months)
    {
        double last2 = 0;
        for (int k = 0; k < months; k++)
        {
            double price = Math.Exp(lnP(k));
            Instruments.PeMarket(w, r, g, price, 1.0, 0.0, 2.0, false);
            if (k >= months - 2) last2 += price;   // 窓（24 か月）が満ちた後の評価は 24 回目以降＝最後の 2 回（25 回呼ぶ）
        }
        return last2;
    }

    [Fact]
    public void 盤4_往復は幅が1を越え向きが2回以上替わる列だけ_上がり続けは下がらない列だけ()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0];
            double osc = Feed(w, r, 10, k => (k % 2 == 0 ? -0.6 : 0.6), 25);          // 幅 1.2・向きが毎月替わる
            double rise = Feed(w, r, 11, k => 1.2 * Math.Min(k, 23) / 23.0, 25);          // 幅 1.2・下がらない
            Feed(w, r, 12, k => (k % 2 == 0 ? -0.4 : 0.4), 25);                           // 幅 0.8 の往復
            Feed(w, r, 13, k => k < 12 ? 1.2 * k / 11.0 : 1.2 - 0.6 * (k - 11) / 12.0, 25);   // 上がって下がる＝向きの替わり 1 回
            var a = Instruments.PeRegPeek(r)!.Value.A;
            Is(osc, a[O(10) + Instruments.PeOsc], "往復の列の oscVal＝窓が満ちた後の 2 回の需要の額（需要 1×値段）"); Is(0, a[O(10) + Instruments.PeRise], "往復の列は上がり続けでない");
            Is(0, a[O(11) + Instruments.PeOsc], "一方へ上がる列は往復でない"); Is(rise, a[O(11) + Instruments.PeRise], "上がり続けの額");
            Is(0, a[O(12) + Instruments.PeOsc], "幅 0.8 の往復は数えない"); Is(0, a[O(12) + Instruments.PeRise], "幅 0.8 は上がり続けでもない");
            Is(0, a[O(13) + Instruments.PeOsc], "向きの替わりが 1 回の列は往復でない"); Is(0, a[O(13) + Instruments.PeRise], "下がった月のある列は上がり続けでない");
            var (wd, ch, nd) = Instruments.PeWindow(new float[] { 0f, 1.2f, 0.6f });
            Is(1.2, wd, "幅", 1e-6); Assert.Equal(1, ch); Assert.False(nd);
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤5_需要の供給に対する倍の区分は手の数と合い_2回目の注文は数えない()
    {
        string dir = TempDir();
        try
        {
            Assert.Equal(0, Instruments.PeSupplyBucket(0.5, 1)); Assert.Equal(1, Instruments.PeSupplyBucket(1.5, 1)); Assert.Equal(2, Instruments.PeSupplyBucket(5, 1));
            Assert.Equal(3, Instruments.PeSupplyBucket(20, 1)); Assert.Equal(4, Instruments.PeSupplyBucket(1, 0)); Assert.Equal(-1, Instruments.PeSupplyBucket(0, 1));
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; int g = 5;
            Instruments.PeMarket(w, r, g, 2.0, 3.0, 1.0, 1.0, true);    // 2 回目＝数えない
            var a = Instruments.PeRegPeek(r)?.A;
            Is(0, a is null ? 0 : a[O(g) + Instruments.PeDemMoney], "2 回目の呼びは額を足さない");
            Instruments.PeMarket(w, r, g, 2.0, 3.0, 1.0, 1.0, false);   // 需要 4・値段 2・供給 1＝倍 4＝区分 2（2〜10）・額 8
            a = Instruments.PeRegPeek(r)!.Value.A;
            Is(8, a[O(g) + Instruments.PeDemMoney], "1 回目の額 4×2"); Is(8, a[O(g) + Instruments.PeBk + 2], "2〜10 倍の区分に 8"); Is(2, a[O(g) + Instruments.PeOthVal], "家計の外の需要の額 1×2");
        }
        finally { Done(dir); }
    }

    private static double Traj(MultiNationSim sim) { double s = 0; foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Pops) s += p.Size + p.Savings.Value; return s; }

    [Fact]
    public void 盤6_計器を切った走りと表を選ばない走りでは積算が出ず軌道はビットで同じ()
    {
        string d1 = TempDir(), d2 = TempDir();
        try
        {
            var s0 = NewSim(); OneMonth(s0); OneMonth(s0); double off = Traj(s0);
            bool any0 = s0.Nations.Any(n => n.World.Regions.Any(r => Instruments.PeRegPeek(r) is not null));
            Instruments.Configure(d1, "*"); Instruments.SelectTables("priceelas_s,pebudget_s");
            var s1 = NewSim(); OneMonth(s1); OneMonth(s1); double on = Traj(s1);
            bool any1 = s1.Nations.Any(n => n.World.Regions.Any(r => Instruments.PeRegPeek(r) is { } p && p.A.Any(x => x != 0)));
            Instruments.SelectTables(null); Instruments.Configure(null, null);
            Instruments.Configure(d2, "*"); Instruments.SelectTables("lux_s");
            var s2 = NewSim(); OneMonth(s2); OneMonth(s2); double other = Traj(s2);
            bool any2 = s2.Nations.Any(n => n.World.Regions.Any(r => Instruments.PeRegPeek(r) is not null));
            Assert.False(any0); Assert.True(any1, "表を選べば積算が溜まる"); Assert.False(any2, "別の表だけを選べば溜まらない");
            Assert.Equal(off, on); Assert.Equal(off, other);
        }
        finally { Done(d1); Done(d2); }
    }

    [Fact]
    public void 盤7_実盤の短い走りで表が出て_列数は見出しと合い_清算の行と手取りは同じ清算の別の書き手tradeskipと合う()
    {
        string dir = TempDir(); int ng0 = Instruments.NgEveryYears;
        try
        {
            Instruments.PcEveryYears = 1; Instruments.NgEveryYears = 1;
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s,pebudget_s,tradeskip_s");
            var sim = NewSim(); int nc = (int)Instruments.TsCol.Count, np = Instruments.PcL;
            // 別の書き手 tradeskip_s は年の第 4 四半期の最初の清算だけを数える。priceelas_s は年の全ての清算を足す＝母集合が違う。
            // 合わせるには、その清算の日（tradeskip の蓄えが閉じた日）の前後で priceelas の清算の積算（PeClearPeek）の差を取る＝同じ清算の同じ行だけ。
            var prev = sim.Nations.Select(n => new double[Catalog.Goods.Length * np]).ToArray(); var diff = new double[sim.Nations.Count][]; bool wasEnded = false;
            for (int m = 0; m < 12; m++) for (int d = 0; d < Calendar.DaysPerMonth; d++)
            {
                sim.StepDay();
                var ts = Instruments.TsSnapshot(sim.Market); bool ended = ts is not null && ts.Ended;
                var cur = sim.Nations.Select(n => Instruments.PeClearPeek(n.World)?.ToArray() ?? new double[Catalog.Goods.Length * np]).ToArray();
                if (ended && !wasEnded) diff = cur.Select((c, i) => c.Select((x, k) => x - prev[i][k]).ToArray()).ToArray();
                wasEnded = ended; prev = cur;
            }
            Assert.NotNull(diff[0]);
            Instruments.Quarter(sim, 83UL, 3); Instruments.Close(sim);
            var fp = System.IO.Directory.GetFiles(dir, "priceelas_s*.tsv"); Assert.Single(fp);
            var fb = System.IO.Directory.GetFiles(dir, "pebudget_s*.tsv"); Assert.Single(fb);
            var ft = System.IO.Directory.GetFiles(dir, "tradeskip_s*.tsv"); Assert.Single(ft);
            var lp = System.IO.File.ReadAllLines(fp[0]); var lb = System.IO.File.ReadAllLines(fb[0]); var lt = System.IO.File.ReadAllLines(ft[0]);
            Assert.Equal(Instruments.PeHeaderText, lp[0]); Assert.Equal(Instruments.PebHeaderText, lb[0]);
            int cp = lp[0].Split('\t').Length, cb = lb[0].Split('\t').Length;
            Assert.True(lp.Length > 5 && lp.Skip(1).All(l => l.Split('\t').Length == cp)); Assert.True(lb.Length > 1 && lb.Skip(1).All(l => l.Split('\t').Length == cb));
            var h = lp[0].Split('\t'); int Col(string n) => Array.IndexOf(h, n);
            double Sum(string n) => lp.Skip(1).Where(l => l.Split('\t')[0] != "warm").Sum(l => double.Parse(l.Split('\t')[Col(n)], System.Globalization.CultureInfo.InvariantCulture));
            Assert.True(Sum("hhVal") > 0, "家計の額が溜まる"); Assert.True(Sum("clearRows") > 0, "清算の行が数えられる"); Assert.True(Sum("dealtRows") > 0, "手取りのある行がある");
            Assert.True(Sum("shortRows") > 0, "品不足の行が数えられる（清算の後に読む）"); Assert.Equal(24, cp);
            foreach (var l in lp.Skip(1)) { var x = l.Split('\t'); if (x[0] == "warm") continue; double hv = double.Parse(x[Col("hhVal")], System.Globalization.CultureInfo.InvariantCulture), he = double.Parse(x[Col("hhElasW")], System.Globalization.CultureInfo.InvariantCulture); Assert.True(double.IsFinite(he), $"弾力の重みが非有限：{l}"); Assert.True(Math.Abs(he) <= hv * 1e3 + 1e-9, $"弾力の重みの大きさが額の 1000 倍を超える（食の混ざりの t が桁違い）：{l}");   // (2398) 食の縛られた層は財ごとの値（安い財は負）＝負を許し大きさだけ見る
                double sr = double.Parse(x[Col("shortRows")], System.Globalization.CultureInfo.InvariantCulture), cr = double.Parse(x[Col("clearRows")], System.Globalization.CultureInfo.InvariantCulture); Assert.True(sr <= cr, $"品不足の行が清算の行より多い：{l}"); }   // (2398) 盤 7 を直した時に消えた不等式 shortRows≦clearRows を戻す
            Assert.DoesNotContain(lp.Skip(1), l => l.StartsWith("warm\t"));   // この盤は助走を持たない＝助走の行は出ない（助走の月の持ち方は盤8）
            // 同じ清算の突き合わせ（国×財ごと・tradeskip の表の字から読む）
            var th = lt[0].Split('\t'); int TC(string n) { int k = Array.IndexOf(th, n); Assert.True(k >= 0, "tradeskip の列が無い " + n); return k; }
            var tsRows = lt.Skip(1).Select(l => l.Split('\t')).Where(x => x[TC("nation")] != "ALL").ToDictionary(x => (x[TC("nation")], x[TC("good")]));
            double D(string[] x, string n) => double.Parse(x[TC(n)], System.Globalization.CultureInfo.InvariantCulture);
            double sScan = 0, sDealt = 0, sYz = 0, sXy = 0;
            for (int i = 0; i < sim.Nations.Count; i++) for (int g = 0; g < Catalog.Goods.Length; g++)
            {
                double dRows = diff[i][g * np], dSeller = diff[i][g * np + 1], dDealt = diff[i][g * np + 3], dYz = diff[i][g * np + 5];
                string key = Catalog.Goods[g].Name, nat = Instruments.NameOf(sim.Nations[i].World);
                if (!tsRows.TryGetValue((nat, key), out var x)) { Assert.True(dRows == 0, $"tradeskip に行が無い {nat}・{key} なのに清算の行 {dRows}"); continue; }
                Assert.True(dRows == D(x, "rowScan"), $"{nat}・{key}：同じ清算の行の数 priceelas {dRows}・tradeskip の走査した行 {D(x, "rowScan")}");   // 等式＝どちらも〈売り手を探す所まで来た行〉
                Assert.True(dDealt == D(x, "rowDealtCross") + D(x, "rowDealtDomOnly"), $"{nat}・{key}：手取りのある行 {dDealt} ≠ 越境の成約 {D(x, "rowDealtCross")}＋国内だけ {D(x, "rowDealtDomOnly")}");
                // yZeroRows は等式にできない：xpEndYZero は越境の売り手の組の数で重みづけ・国内だけの売り手の行は 0。取れるのは一方向＝xpEndYZero＞0 なら yZeroRows＞0・yZeroRows≦成約なしの行
                Assert.True(dYz <= D(x, "rowNoDeal"), $"{nat}・{key}：売れる量 0 の行 {dYz} ＞ 成約なしの行 {D(x, "rowNoDeal")}");
                Assert.True(!(D(x, "xpEndYZero") > 0) || dYz > 0, $"{nat}・{key}：xpEndYZero {D(x, "xpEndYZero")} ＞ 0 なのに yZeroRows が 0");
                Assert.True(dSeller + dYz <= dRows && dDealt <= dSeller, $"{nat}・{key}：行の内訳が行の数を超える");
                sScan += dRows; sDealt += dDealt; sYz += dYz; sXy += D(x, "xpEndYZero");
            }
            Assert.True(sScan > 500 && sDealt > 0 && sYz > 0 && sXy > 0, $"対照：突き合わせの母集合が空でない（行 {sScan}・手取り {sDealt}・yZero {sYz}・xpEndYZero {sXy}）");
        }
        finally { Instruments.NgEveryYears = ng0; Done(dir); }
    }

    [Fact]
    public void 盤8_助走の月は本体の積算へ足さず_最後の1月だけを別に持つ()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; int g = 5;
            w.WarmupFrozen = true;   // 助走は World.Tick を進めない＝月の替わりは PeClose の印で見分ける（本物の助走と同じ呼びの並び）
            Instruments.PeMarket(w, r, g, 2.0, 1.0, 0.0, 1.0, false);   // 1 月目：需要 1・供給 1・額 2＝区分 0
            Instruments.PeClose(w, r);
            Instruments.PeMarket(w, r, g, 3.0, 4.0, 0.0, 1.0, false);   // 2 月目：前の月を捨てる・需要 4・供給 1・額 12＝区分 2
            Instruments.PeMarket(w, r, g, 1.0, 1.0, 0.0, 0.0, false);   // 同じ月の別の財相当の呼び：足す・供給 0＝区分 4・額 1
            var (a, _, wm) = Instruments.PeRegPeek(r)!.Value;
            Is(0, a[O(g) + Instruments.PeDemMoney], "助走の月は本体の額に足さない");
            Is(0, wm[g * 5 + 0], "前の月は捨てた"); Is(12, wm[g * 5 + 2], "最後の月の 2〜10 倍の区分"); Is(1, wm[g * 5 + 4], "最後の月の供給 0 の区分");
            Instruments.PeClose(w, r);
            Instruments.PeMarket(w, r, g, 2.0, 1.5, 0.0, 1.0, false);   // 3 月目：需要 1.5・供給 1・額 3＝区分 1（和の 15 や 12+1+3 でなく 3）
            var wm3 = Instruments.PeRegPeek(r)!.Value.W;
            Is(3, wm3[g * 5 + 1], "3 月目の 1〜2 倍の区分"); Is(0, wm3[g * 5 + 2], "2 月目は捨てた"); Is(0, wm3[g * 5 + 4], "2 月目の供給 0 も捨てた");
            w.WarmupFrozen = false;
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤9_助走を実際に通すと_warmの欄は助走の月を足し続けない_四半期の末ごとに減る欄がある()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var snaps = new List<double[]>();
            sim.WarmupEconomy(3, () => snaps.Add(sim.Nations.SelectMany(n => n.World.Regions).SelectMany(r => Instruments.PeRegPeek(r) is { } p ? p.W : new double[5]).ToArray()));
            Assert.Equal(3, snaps.Count); Assert.True(snaps[0].Sum() > 0, "助走の最初の四半期の最後の月の需要の額が溜まる");
            // 旧（助走の間 Tick が進まず捨てない）は全ての月の和＝州×財の欄が四半期ごとに必ず増えるだけ（減る欄は 0 件）。最後の 1 月だけなら、月ごとに動く欄が減る
            for (int s = 1; s < 3; s++)
            {
                int down = 0; for (int k = 0; k < snaps[s].Length; k++) if (snaps[s][k] < snaps[s - 1][k] * (1 - 1e-9)) down++;
                Assert.True(down > 0, $"四半期 {s + 1} の末に、前の四半期の末より減った欄が無い＝助走の月を足し続けている");
            }
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤10_食の縛られた層は縛られない行でも手元を止めた財ごとの値_縛られない層は混ざりの微分()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; var c = w.Coef;
            var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
            var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length];
            double[] p3 = [1.0, 1.2, 1.5]; double t = 2.0, sw = 0; var wt = new double[3];
            for (int j = 0; j < 3; j++) { ee[order[j].Id] = 1; bp[order[j].Id] = p3[j]; wt[j] = Math.Exp(-(p3[j] - 1.0) * t); sw += wt[j]; }
            double qty = 4.0; var q = new double[3]; for (int j = 0; j < 3; j++) q[j] = qty * wt[j] / sw;
            int fg = order[1].Id; double val = 1.2 * 2.0;
            // (2398) 層が予算に縛られた（買える量＜必要・籠が 3 財）＝その行が自分では縛られなくても、弾力は手元を止めた財ごとの値（食 1＝盤 11 の 2.077）。混ざりの微分 t·p·(1−s)＝1.2×2×0.6711 は入れない
            // (2403) 解けた層（量＝必要・費用＝手元）なら重みは盤 11 の値。解き切れなかった層は角＝額は hhCornerVal へ入り重みは 0（旧はここも 2.077 を入れていた＝書き換え）
            // (2446) 解き切れない層はエンジンと同じ手の解き（CornerBoard＝ニュートン法 4 回・残れば量を手元÷費用へ縮める）
            double unitP = 0; for (int j = 0; j < 3; j++) unitP += wt[j] / sw * p3[j];
            var (cq, cqty, cneed, cbf, cp) = CornerBoard(1.001, false);
            Assert.Equal(p3, cp); Assert.True(cqty < cneed, "前提：解き切れず量＜必要");
            double cunit = 0; for (int j = 0; j < 3; j++) cunit += cq[j] / cneed * cp[j];
            Is(cbf, cqty * cunit, "前提：量×費用＝手元", 1e-12);
            Instruments.PeFood(r, 0, 3, cq, 0, ee, bp, order, cneed, cbf, true, false);
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.2, true, false);
            var a = Instruments.PeRegPeek(r)!.Value.A;
            Is(0, a[O(fg) + Instruments.PeHhElasW], "解けなかった層（角）の重み＝0"); Is(val, a[O(fg) + Instruments.PeCorner], "額は角の列へ");
            System.Array.Clear(a);
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, qty * unitP, true, false);
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.2, true, false);
            Is(val * 2.077, a[O(fg) + Instruments.PeHhElasW], "縛られた層の縛られない行の弾力の重み＝額×手元を止めた値 2.077", 2e-3); Is(0, a[O(fg) + Instruments.PeHhBound], "行は縛られていない");
            Is(0, a[O(fg) + Instruments.PeFoodNoT], "t が作れない額に数えない");
            // 縛られない層は混ざりの微分（1 ではない）
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, Rich, false, false);
            double before = a[O(fg) + Instruments.PeHhElasW];
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.2, true, false);
            double want = t * 1.2 * (1.0 - wt[1] / sw); Assert.True(Math.Abs(want - 1.0) > 0.05, "前提：混ざりの微分は 1 と違う");
            Is(val * want, a[O(fg) + Instruments.PeHhElasW] - before, "縛られない層の行の弾力の重み＝額×混ざりの微分", 1e-6);
        }
        finally { Done(dir); }
    }

    /// <summary>(2394) c379pf 盤 11〜13 の手の盤：3 財・値段 1・1.2・1.5・t＝2 の混ざりの割合（足して必要 4）と籠の 1 単位の値段（手の式）。</summary>
    private static (Good[] Order, double[] Ee, double[] Bp, double[] Q, double[] Wt, double Sw, double Unit, double Need) MixBoard()
    {
        var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
        var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length];
        double[] p3 = [1.0, 1.2, 1.5]; double t = 2.0, sw = 0; var wt = new double[3];
        for (int j = 0; j < 3; j++) { ee[order[j].Id] = 1; bp[order[j].Id] = p3[j]; wt[j] = Math.Exp(-(p3[j] - 1.0) * t); sw += wt[j]; }
        double need = 4.0, unit = 0; var q = new double[3]; for (int j = 0; j < 3; j++) { q[j] = need * wt[j] / sw; unit += wt[j] / sw * p3[j]; }
        return (order, ee, bp, q, wt, sw, unit, need);
    }

    [Fact]
    public void 盤11_量は必要でも籠の費用が手元に届いた層は縛られた側_手元を止めた財ごとの値()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var r = sim.Nations[0].World.Regions[0];
            var (order, ee, bp, q, _, _, unit, need) = MixBoard();
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, need * unit, true, false);   // 量＝必要・費用＝手元（解いた後の姿）
            var fe = Instruments.PeFoodEpsPeek(r)!;
            double[] want = [-1.941, 2.077, 3.315];   // 手の数（t＝2・値段 1・1.2・1.5・盤の式 ε_j＝p_j[t(1−s_j)＋(p_j−P)s_j(1−t(p_j−P))÷V]）
            for (int j = 0; j < 3; j++) Is(want[j], fe[order[j].Id], $"費用＝手元の層の食 {j}＝手元を止めた値", 2e-3);
            Assert.True(fe[order[0].Id] < 0 && fe[order[1].Id] > 1 && fe[order[2].Id] > fe[order[1].Id], "前提：1 ではなく財ごとに違う（最も安い財は負）");
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤12_費用が手元より1パーセント小さい層は縛られず混ざりの微分_量が必要より小さい層は手元を止めた値_1財だけの層は1()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var r = sim.Nations[0].World.Regions[0];
            var (order, ee, bp, q, wt, sw, unit, need) = MixBoard();
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, need * unit / 0.99, false, false);   // 費用が手元より 1% 小さい
            var fe = Instruments.PeFoodEpsPeek(r)!; double[] p3 = [1.0, 1.2, 1.5];
            for (int j = 0; j < 3; j++) Is(2.0 * p3[j] * (1.0 - wt[j] / sw), fe[order[j].Id], $"手元より費用が小さい層の食 {j}＝t·p·(1−s)", 1e-6);
            Assert.True(Math.Abs(fe[order[2].Id] - 1.0) > 0.05 && Math.Abs(fe[order[1].Id] - 1.0) > 0.05, "前提：混ざりの微分は 1 と違う");
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, need * unit * 0.9, true, false);   // 解き切れず量＜必要になる層（手元が渡した割合の籠の費用の 0.9 倍・籠が 3 財）も手元を止めた値
            double[] want = [-1.941, 2.077, 3.315];
            for (int j = 0; j < 3; j++) Is(want[j], fe[order[j].Id], $"量＜必要で 3 財の層の食 {j}＝手元を止めた値", 2e-3);
            var q1 = new double[3]; q1[0] = need * 0.9;   // 最も安い 1 財だけを買う層（量＜必要・割合が 1 つ）は 1 のまま
            Instruments.PeFood(r, 0, 3, q1, 0, ee, bp, order, need, q1[0] * bp[order[0].Id], false, true);   // 最も安い籠にも届かない層＝手元はその量の代金
            for (int j = 0; j < 3; j++) Is(1.0, fe[order[j].Id], $"最も安い 1 財だけの層の食 {j}＝1");
        }
        finally { Done(dir); }
    }

    /// <summary>(2398) 手元を止めた弾力の差分：籠の 1 単位の費用＝target（量＝必要）になる t を二分法で解き（割合 ∝ e·exp(−t p)）、財 j の値段を ±δ（相対）動かして −p_j·d ln q_j/d p_j を中心差分で返す。</summary>
    private static double DiffElas(double[] p, double[] e, double target, int j)
    {
        double[] Share(double[] pp)
        {
            double pm = pp.Min(), lo = -400, hi = 1e6;
            double[] sh(double t) { var w = new double[pp.Length]; double sw = 0; for (int k = 0; k < pp.Length; k++) { w[k] = e[k] * Math.Exp(-t * (pp[k] - pm)); sw += w[k]; } for (int k = 0; k < w.Length; k++) w[k] /= sw; return w; }
            double cost(double t) { var w = sh(t); double c = 0; for (int k = 0; k < pp.Length; k++) c += w[k] * pp[k]; return c; }
            for (int it = 0; it < 200; it++) { double mid = 0.5 * (lo + hi); if (cost(mid) > target) lo = mid; else hi = mid; }
            return sh(0.5 * (lo + hi));
        }
        double d = 1e-6 * p[j]; var up = (double[])p.Clone(); var dn = (double[])p.Clone(); up[j] += d; dn[j] -= d;
        return -p[j] * (Math.Log(Share(up)[j]) - Math.Log(Share(dn)[j])) / (2 * d);
    }

    [Fact]
    public void 盤14_手元を止めた財ごとの値は二分法の差分と合う_盤11の手の盤と別の値段でも()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var r = sim.Nations[0].World.Regions[0];
            foreach (var (pv, tv) in new[] { (new[] { 1.0, 1.2, 1.5 }, 2.0), (new[] { 0.8, 1.0, 2.5 }, 0.7), (new[] { 1.0, 1.1, 1.3 }, 5.0) })
            {
                var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
                var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length]; var wt = new double[3]; double sw = 0, unit = 0, need = 3.0;
                double[] ev = [1.0, 0.7, 1.4];
                for (int j = 0; j < 3; j++) { ee[order[j].Id] = ev[j]; bp[order[j].Id] = pv[j]; wt[j] = ev[j] * Math.Exp(-(pv[j] - pv[0]) * tv); sw += wt[j]; }
                var q = new double[3]; for (int j = 0; j < 3; j++) { q[j] = need * wt[j] / sw; unit += wt[j] / sw * pv[j]; }
                Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, need * unit, true, false);
                var fe = Instruments.PeFoodEpsPeek(r)!;
                for (int j = 0; j < 3; j++) Is(DiffElas(pv, ev, unit, j), fe[order[j].Id], $"値段 {pv[0]}・{pv[1]}・{pv[2]}（t＝{tv}）の食 {j}", 1e-4);
            }
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤15_値段が全て同じ層は手元が余れば縛られず額はtが作れない側へ_手元が費用に等しければ縛られた側()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; var c = w.Coef;
            var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
            var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length];
            for (int j = 0; j < 3; j++) { ee[order[j].Id] = 1; bp[order[j].Id] = 1.5; }
            double need = 3.0; double[] q = [1.0, 1.0, 1.0]; double bf = need * 1.5; int fg = order[1].Id;
            // 手元が余る層（B0＞bf・費用＝bf）：縛られていない＝弾力の重み 0・額は t が作れない額へ
            Instruments.PeHead(r, 0, bf * 1.2);
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, true, false);
            var a = Instruments.PeRegPeek(r)!.Value.A; double e0 = a[O(fg) + Instruments.PeHhElasW], n0 = a[O(fg) + Instruments.PeFoodNoT];
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.5, true, false);
            Is(0, a[O(fg) + Instruments.PeHhElasW] - e0, "手元が余る同じ値段の層の弾力の重み＝0"); Is(3.0, a[O(fg) + Instruments.PeFoodNoT] - n0, "額は t が作れない額へ（2×1.5）");
            // B0＝bf の層：縛られた側のまま＝1
            Instruments.PeHead(r, 0, bf);
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, true, false);
            e0 = a[O(fg) + Instruments.PeHhElasW]; n0 = a[O(fg) + Instruments.PeFoodNoT];
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.5, true, false);
            Is(3.0, a[O(fg) + Instruments.PeHhElasW] - e0, "B0＝bf の同じ値段の層の弾力の重み＝額×1"); Is(0, a[O(fg) + Instruments.PeFoodNoT] - n0, "t が作れない額に数えない");
            // 値段が全て同じで量＜必要の層：縛られた側（1）。手元は買えた量の代金
            double got = need * 0.9, bfShort = got * 1.5;
            Assert.True(bfShort < need * 1.5, "前提：最も安い籠にも届かない（量＜必要・量×費用＝手元）");
            Instruments.PeHead(r, 0, bf * 1.2);
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bfShort, false, true);
            Is(1.0, Instruments.PeFoodEpsPeek(r)![fg], "量＜必要の同じ値段の層は 1");
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤22_3財のうち2財が同じ値段の解いた層は財ごとに二分法の差分と合い_高い1財は手の式と合う()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var r = sim.Nations[0].World.Regions[0];
            var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
            var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length];
            // 安い 2 財が同じ値段 1・高い 1 財が 1.5。e は、割合の大きい 2 財（計器が t を作る組）が値段の違う組になる値
            double[] pv = [1.0, 1.0, 1.5], ev = [1.0, 0.4, 1.4]; double t = 2.0, need = 3.0, sw = 0, unit = 0; var wt = new double[3];
            for (int j = 0; j < 3; j++) { ee[order[j].Id] = ev[j]; bp[order[j].Id] = pv[j]; wt[j] = ev[j] * Math.Exp(-(pv[j] - pv[0]) * t); sw += wt[j]; }
            var q = new double[3]; for (int j = 0; j < 3; j++) { q[j] = need * wt[j] / sw; unit += wt[j] / sw * pv[j]; }
            Assert.True(wt[2] > wt[1], "前提：割合の大きい 2 財は値段が違う");
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, need * unit, true, false);
            var fe = Instruments.PeFoodEpsPeek(r)!;
            for (int j = 0; j < 3; j++) Is(DiffElas(pv, ev, unit, j), fe[order[j].Id], $"同じ値段の組のある籠の食 {j}", 1e-4);
            // 手の式：値段が 2 通りなら、手元を止めた高い財の割合は (手元÷必要−a)÷(b−a)＝弾力は b÷(b−a)（t と e に依らない）
            Is(pv[2] / (pv[2] - pv[0]), fe[order[2].Id], "高い 1 財＝b÷(b−a)");
            Assert.True(Math.Abs(fe[order[0].Id] - fe[order[1].Id]) > 0.05, "前提：同じ値段の 2 財は割合が違えば値も違う");
        }
        finally { Done(dir); }
    }

    /// <summary>(2403) 角の盤の手の解き：値段 1・1.2・1.5（e＝1）・必要 4・手元 bf＝必要×最も安い値段×rho。エンジンと同じ形（初めの t から c(t)＝bf÷必要 をニュートン法 4 回・残れば量を手元÷費用で縮める）を試験の中で書く。exact＝二分法で解き切った割合。</summary>
    private static (double[] Q, double Qty, double Need, double Bf, double[] P) CornerBoard(double rho, bool exact)
    {
        double[] p = [1.0, 1.2, 1.5]; double need = 4.0, bf = need * p[0] * rho, target = bf / need;
        double[] Mix(double t) { var w = new double[3]; double sw = 0; for (int j = 0; j < 3; j++) { w[j] = Math.Exp(-t * (p[j] - p[0])); sw += w[j]; } for (int j = 0; j < 3; j++) w[j] /= sw; return w; }
        double Cost(double t) { var s = Mix(t); double c = 0; for (int j = 0; j < 3; j++) c += s[j] * p[j]; return c; }
        double tt;
        if (exact) { double lo = 0, hi = 1e4; for (int it = 0; it < 300; it++) { double mid = 0.5 * (lo + hi); if (Cost(mid) > target) lo = mid; else hi = mid; } tt = 0.5 * (lo + hi); }
        else
        {
            tt = 1.0; double c = Cost(tt), tLo = tt;
            for (int it = 0; it < 4; it++)
            {
                var s = Mix(tt); double v = 0; for (int j = 0; j < 3; j++) v += s[j] * (p[j] - c) * (p[j] - c);
                if (c > target) tLo = tt;
                double tn = tt + (c - target) / v; tt = tn > tLo ? tn : tLo; c = Cost(tt);
            }
        }
        var sh = Mix(tt); double cc = Cost(tt); double qty = need;
        if (need * cc > bf) qty = bf / cc;
        var q = new double[3]; for (int j = 0; j < 3; j++) q[j] = need * sh[j];
        return (q, qty, need, bf, p);
    }

    private static (Good[] Order, double[] Ee, double[] Bp) CornerGoods(double[] p)
    {
        var order = new[] { new Good { Id = 0 }, new Good { Id = 1 }, new Good { Id = 2 } };
        var ee = new double[Catalog.Goods.Length]; var bp = new double[Catalog.Goods.Length];
        for (int j = 0; j < 3; j++) { ee[order[j].Id] = 1; bp[order[j].Id] = p[j]; }
        return (order, ee, bp);
    }

    [Fact]
    public void 盤16_手元が最も安い籠に近く割合が解けなかった層は額が角の列へ入り弾力の重みは0_離れた層は差分と合う()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; var c = w.Coef;
            foreach (var (rho, corner) in new[] { (1.0001, true), (1.001, true), (1.01, true), (1.1, false) })
            {
                var (q, qty, need, bf, p) = CornerBoard(rho, false); var (order, ee, bp) = CornerGoods(p);
                Instruments.PeHead(r, 0, bf * 1.5);
                Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, true, false);
                var fe = Instruments.PeFoodEpsPeek(r)!; var a = Instruments.PeRegPeek(r)!.Value.A;
                for (int j = 0; j < 3; j++)
                {
                    int g = order[j].Id; double e0 = a[O(g) + Instruments.PeHhElasW], k0 = a[O(g) + Instruments.PeCorner], n0 = a[O(g) + Instruments.PeFoodNoT], v0 = a[O(g) + Instruments.PeHhVal];
                    Instruments.PeRow(w, r, c, order[j], 0, 1, 1, p[j], true, false);
                    double val = p[j], diff = DiffElas(p, [1, 1, 1], bf / need, j);
                    Is(val, a[O(g) + Instruments.PeHhVal] - v0, $"ρ＝{rho} 財 {j}：額は hhVal へ入る");
                    Is(0, a[O(g) + Instruments.PeFoodNoT] - n0, $"ρ＝{rho} 財 {j}：t が作れない額には数えない");
                    if (corner)
                    {
                        Is(val, a[O(g) + Instruments.PeCorner] - k0, $"ρ＝{rho} 財 {j}：角の額は hhCornerVal へ入る");
                        Is(0, a[O(g) + Instruments.PeHhElasW] - e0, $"ρ＝{rho} 財 {j}：角の額は弾力の重みへ入らない");
                        if (j == 2) Assert.True(Math.Abs(fe[g] - diff) > 0.01 * Math.Abs(diff), $"前提：ρ＝{rho} の式の値 {fe[g]} は差分 {diff} から 1% 以上離れる");
                    }
                    else
                    {
                        Is(0, a[O(g) + Instruments.PeCorner] - k0, $"ρ＝{rho} 財 {j}：角でない層は角の列へ入らない");
                        Is(val * diff, a[O(g) + Instruments.PeHhElasW] - e0, $"ρ＝{rho} 財 {j}：離れた層の重み＝額×二分法の差分", 1e-4);
                    }
                }
            }
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤17_角の額は二重に数えない_解け切った層は手元が最も安い籠に近くても角へ入らない()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0]; var c = w.Coef;
            int fg = 1; var a0 = new double[0];
            // 角の層（ρ＝1.001・解けなかった）の 3 財の行＋縛られない層（Rich）の行＋手元が余る同じ値段の層の行を、同じ財（Id 1）へ足す
            var (q, qty, need, bf, p) = CornerBoard(1.001, false); var (order, ee, bp) = CornerGoods(p);
            Instruments.PeHead(r, 0, bf * 1.5); Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, true, false);
            var a = Instruments.PeRegPeek(r)!.Value.A; Instruments.PeRow(w, r, c, order[fg], 0, 1, 1, p[fg], true, false);
            double valA = p[fg];
            var qe = new double[3]; for (int j = 0; j < 3; j++) qe[j] = need * (j == 0 ? 0.5 : j == 1 ? 0.3 : 0.2);
            Instruments.PeHead(r, 0, Rich); Instruments.PeFood(r, 0, 3, qe, 0, ee, bp, order, need, Rich, false, false);
            double e1 = a[O(fg) + Instruments.PeHhElasW]; Instruments.PeRow(w, r, c, order[fg], 0, 2, 2, p[fg], true, false); double valB = 2 * p[fg], gotB = a[O(fg) + Instruments.PeHhElasW] - e1;
            var flatP = new double[] { 1.5, 1.5, 1.5 }; var (o2, e2, b2) = CornerGoods(flatP); double[] qf = [1, 1, 1];
            Instruments.PeHead(r, 0, 4.5 * 1.2); Instruments.PeFood(r, 0, 3, qf, 0, e2, b2, o2, 3, 4.5, true, false);
            Instruments.PeRow(w, r, c, o2[fg], 0, 2, 2, 1.5, true, false); double valC = 3.0;
            Is(valA + valB + valC, a[O(fg) + Instruments.PeHhVal], "額の合計");
            Is(valA, a[O(fg) + Instruments.PeCorner], "角の額は角の層だけ");
            Is(valC, a[O(fg) + Instruments.PeFoodNoT], "t が作れない額は同じ値段の層だけ");
            Is(0, a[O(fg) + Instruments.PeRise], "角の列は上がり続けの列と別の番号"); Is(0, a[O(fg) + Instruments.PeOsc], "角の列は往復の列と別の番号"); Assert.Equal(Instruments.PeLen - 1, Instruments.PeCorner);   // 右端
            Is(gotB, a[O(fg) + Instruments.PeHhElasW], "弾力の重みは縛られない層の行だけ（角の額と t が作れない額は入らない）");
            Assert.True(Math.Abs(gotB) > 0.1, "前提：縛られない層の行の重みは 0 でない");
            Is(valA + valC + valB, a[O(fg) + Instruments.PeCorner] + a[O(fg) + Instruments.PeFoodNoT] + valB, "角＋t が作れない額＋重みの側の額＝hhVal");
            // 解け切った割合（二分法）なら ρ＝1.0001 でも角ではない（見分けは ρ ではなく解け残り）
            var (qx, qtyx, needx, bfx, px) = CornerBoard(1.0001, true); var (ox, ex, bx) = CornerGoods(px);
            Assert.True(1.0 - qtyx / needx < 1e-9, "前提：二分法の層は解け切っている");
            Instruments.PeHead(r, 0, bfx * 1.5); Instruments.PeFood(r, 0, 3, qx, 0, ex, bx, ox, needx, bfx, true, false);
            double k0 = a[O(fg) + Instruments.PeCorner], e0 = a[O(fg) + Instruments.PeHhElasW];
            Instruments.PeRow(w, r, c, ox[fg], 0, 1, 1, px[fg], true, false);
            Is(0, a[O(fg) + Instruments.PeCorner] - k0, "解け切った層は ρ＝1.0001 でも角の列へ入らない");
            Is(px[fg] * DiffElas(px, [1, 1, 1], bfx / needx, fg), a[O(fg) + Instruments.PeHhElasW] - e0, "解け切った層の重み＝差分", 1e-4);
        }
        finally { Done(dir); }
    }

    private static readonly System.Reflection.MethodInfo HeadM = typeof(EconomyStep).GetMethod("StapleTwoTierHead", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
    private static readonly System.Reflection.MethodInfo BillM = typeof(EconomyStep).GetMethod("StapleBill", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
    private static readonly Type ScratchT = typeof(EconomyStep).GetNestedType("Scratch", System.Reflection.BindingFlags.NonPublic)!;
    private static T Fld<T>(object o, string name) => (T)ScratchT.GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!.GetValue(o)!;

    [Fact]
    public void 盤13_解きを通す_最も安い籠は買えるが望む籠に届かない手元の層は財ごとの値で差分と合う()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            bool saved = Instruments.On; Instruments.On = true;
            try
            {
                var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
                w.Coef.MerchantMargin = 0; var r = w.Region; r.StateMonopolyMargins = null;
                int[] foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];
                double[] px = [2.0, 1.5, 0.5, 0.6, 0.7, 3.0, 2.5, 4.0];
                for (int j = 0; j < foods.Length; j++) { r.Markets[foods[j]].Price = px[j]; r.Markets[foods[j]].Stock = 1e9; r.Markets[foods[j]].TargetStock = 100; }
                foreach (var p in r.Pops) { p.RemainingBudget = 0; p.LastEarnedPerMonth = new MoneyPerMonth(0); }
                int i = Enumerable.Range(0, r.Pops.Count).First(k => r.Pops[k].Size > 1e-3);
                double need = 1.10 * r.Pops[i].Size;   // 自給率 0 の POP の市場の必要（主食 5 財の BaseNeed の和）
                double b = 0.6 * need;   // 最も安い籠（0.5×必要）は買え、望む籠（P＝0.6 は 0.6 を超える）には届かない
                r.Pops[i].RemainingBudget = b; r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(0.55 * b); r.Pops[i].SubsistenceShare = 0.0;   // 稼ぎ（流れ L）が混ざりの P を決める。0.55＝望む籠の費用が手元 bf をわずかに超え、ニュートン法が収まって〈量＝必要・費用＝bf〉になる（量＜必要で終わる盤＝稼ぎ 0.7 倍以上では区別が付かない）
                int ng = r.Markets.Length; var gate = Enumerable.Repeat(1.0, ng).ToArray(); var order = r.Goods.ToArray();
                var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
                ScratchT.GetField("SsHh")!.SetValue(sc, 1.0);
                object?[] bill = [r, w.Coef, sc, gate, new double[ng], order.Length, ng, 0.0, 0.0];
                int bn = (int)BillM.Invoke(null, bill)!;
                // 翌月の食の代金を残す分があるので、籠を選ぶ手元 bf は月初の予算 b より小さい（bf が b と等しい盤では区別が付かない）
                double keep = 0.05 * b; Fld<double[]>(sc, "FoodKeep")[i] = keep;   // 翌月の食の代金の残し分（本物は稼ぎの落ちた月に StapleBill の後の段が書く＝ここでは手で置く）
                double cheap = Fld<double>(sc, "F2CheapUnit");
                double bf = Math.Max(Math.Min(b, need * cheap), b - keep);
                Assert.True(keep > 0 && bf < b * (1 - 1e-3), $"前提：手元 bf {bf:R} が月初の予算 {b:R} より小さい（残す分 {keep:R}）");
                Assert.True(bf > need * px.Min(), $"前提：bf {bf:R} は最も安い籠 {need * px.Min():R} を買える");
                object?[] args = [r, sc, bn, bill[7], bill[8], order, order.Length, new long[CostLedger.Count], 0];
                HeadM.Invoke(null, args);
                var q1 = Fld<double[]>(sc, "F2Q1"); var bpv = Fld<double[]>(sc, "F2Bp"); var od = Fld<Good[]>(sc, "F2Order"); double qty = 0, cost = 0;
                for (int j = 0; j < bn; j++) { qty += q1[i * bn + j]; cost += q1[i * bn + j] * bpv[od[j].Id]; }
                Assert.True(Math.Abs(qty / need - 1) < 1e-9 && Math.Abs(cost / bf - 1) < 1e-9, $"前提：解いた後の姿＝量 {qty:R}≒必要 {need:R}・費用 {cost:R}≒手元 {bf:R}（量だけを見る判定は混ざりの微分に分かれる）");
                var fe = Instruments.PeFoodEpsPeek(r)!; int gc = r.Markets.Length;
                var basket = Fld<Good[]>(sc, "F2Order"); Assert.True(bn >= 5, $"前提：籠の財が 5 以上（{bn}）");
                // 期待は試験の中で作る：解いた手元 bf を止め、財ごとに値段を ±δ 動かして混ざり（割合 ∝ e·exp(−t p)）の t を二分法で解き直した差分（エンジンと計器の関数は呼ばない）
                var pb = new double[bn]; var eb = new double[bn]; var e2 = Fld<double[]>(sc, "F2E");
                for (int j = 0; j < bn; j++) { pb[j] = bpv[basket[j].Id]; eb[j] = e2[basket[j].Id]; }
                int distinct = 0; for (int j = 0; j < bn; j++) if (Math.Abs(fe[i * gc + basket[j].Id] - 1.0) > 0.05) distinct++;
                Assert.True(distinct >= 2, $"前提：1 でない財が 2 以上（{distinct}）");
                for (int j = 0; j < bn; j++) Is(DiffElas(pb, eb, bf / need, j), fe[i * gc + basket[j].Id], $"手元に届かない層の籠の食 {basket[j].Id} の弾力＝差分", 1e-4);
            }
            finally { Instruments.On = saved; }
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤18_解いた層は費用が手元より丸めで下でも縛られた側_同じ数で解いていない印なら混ざりの微分()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var r = sim.Nations[0].World.Regions[0];
            var (order, ee, bp, q, wt, sw, unit, need) = MixBoard();
            double bf = need * unit * (1.0 + 1e-6);   // 手元が費用より 1e-6（相対）大きい＝旧の相対の幅 1e-9 の外
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, true, false);
            var fe = Instruments.PeFoodEpsPeek(r)!; double[] want = [-1.941, 2.077, 3.315];
            for (int j = 0; j < 3; j++) Is(want[j], fe[order[j].Id], $"解いた層の食 {j}＝手元を止めた値", 2e-3);
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, false, false);
            double[] p3 = [1.0, 1.2, 1.5];
            for (int j = 0; j < 3; j++) Is(2.0 * p3[j] * (1.0 - wt[j] / sw), fe[order[j].Id], $"解いていない層の食 {j}＝t·p·(1−s)", 1e-6);
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤21_エンジンを通す_手元の大きい層は混ざりの微分_最も安い籠にも届かない層は1()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            bool saved = Instruments.On; Instruments.On = true;
            try
            {
                var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
                w.Coef.MerchantMargin = 0; var r = w.Region; r.StateMonopolyMargins = null;
                int[] foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];
                double[] px = [2.0, 1.5, 0.5, 0.6, 0.7, 3.0, 2.5, 4.0];
                for (int j = 0; j < foods.Length; j++) { r.Markets[foods[j]].Price = px[j]; r.Markets[foods[j]].Stock = 1e9; r.Markets[foods[j]].TargetStock = 100; }
                foreach (var p in r.Pops) { p.RemainingBudget = 0; p.LastEarnedPerMonth = new MoneyPerMonth(0); }
                var two = Enumerable.Range(0, r.Pops.Count).Where(k => r.Pops[k].Size > 1e-3).Take(2).ToArray();
                Assert.Equal(2, two.Length);
                int rich = two[0], poor = two[1];
                double needR = 1.10 * r.Pops[rich].Size, needP = 1.10 * r.Pops[poor].Size;
                r.Pops[rich].RemainingBudget = 20 * needR; r.Pops[rich].LastEarnedPerMonth = new MoneyPerMonth(2 * needR); r.Pops[rich].SubsistenceShare = 0.0;
                r.Pops[poor].RemainingBudget = 0.3 * needP; r.Pops[poor].LastEarnedPerMonth = new MoneyPerMonth(0.3 * needP); r.Pops[poor].SubsistenceShare = 0.0;   // 最も安い籠（0.5×必要）にも届かない
                int ng = r.Markets.Length; var gate = Enumerable.Repeat(1.0, ng).ToArray(); var order = r.Goods.ToArray();
                var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
                ScratchT.GetField("SsHh")!.SetValue(sc, 1.0);
                object?[] bill = [r, w.Coef, sc, gate, new double[ng], order.Length, ng, 0.0, 0.0];
                int bn = (int)BillM.Invoke(null, bill)!;
                object?[] args = [r, sc, bn, bill[7], bill[8], order, order.Length, new long[CostLedger.Count], 0];
                HeadM.Invoke(null, args);
                var q1 = Fld<double[]>(sc, "F2Q1"); var bpv = Fld<double[]>(sc, "F2Bp"); var basket = Fld<Good[]>(sc, "F2Order"); var ev = Fld<double[]>(sc, "F2E");
                var fe = Instruments.PeFoodEpsPeek(r)!; int gc = r.Markets.Length;
                Assert.True(bn >= 5, $"前提：籠の財が 5 以上（{bn}）");
                // 手元の大きい層：解いていない（費用が手元よりずっと小さい）。期待は t を止めた混ざりの中心差分（t は割合の 2 財から手の式で作る）
                var pb = new double[bn]; var eb = new double[bn]; var s = new double[bn]; double sum = 0, cost = 0;
                for (int j = 0; j < bn; j++) { pb[j] = bpv[basket[j].Id]; eb[j] = ev[basket[j].Id]; s[j] = q1[rich * bn + j]; sum += s[j]; cost += s[j] * pb[j]; }
                Assert.True(cost < 20 * needR * 0.5 && Math.Abs(sum / needR - 1) < 1e-9, $"前提：手元の大きい層は籠を解かない（費用 {cost:R}）");
                for (int j = 0; j < bn; j++) s[j] /= sum;
                int a = 0, z = 0; for (int j = 1; j < bn; j++) { if (pb[j] > pb[z]) z = j; if (pb[j] < pb[a]) a = j; }
                double t = Math.Log(s[a] / eb[a] / (s[z] / eb[z])) / (pb[z] - pb[a]);
                double LnShare(double[] pp, int j) { double sw = 0; for (int k = 0; k < bn; k++) sw += eb[k] * Math.Exp(-t * pp[k]); return Math.Log(eb[j] * Math.Exp(-t * pp[j]) / sw); }
                int notOne = 0;
                for (int j = 0; j < bn; j++)
                {
                    double d = 1e-6 * pb[j]; var up = (double[])pb.Clone(); var dn = (double[])pb.Clone(); up[j] += d; dn[j] -= d;
                    double want = -pb[j] * (LnShare(up, j) - LnShare(dn, j)) / (2 * d);
                    Is(want, fe[rich * gc + basket[j].Id], $"手元の大きい層の食 {basket[j].Id}＝混ざりの微分", 1e-5);
                    if (Math.Abs(want - 1.0) > 0.05) notOne++;
                }
                Assert.True(notOne >= 2, $"前提：混ざりの微分が 1 でない財が 2 以上（{notOne}）");
                // 最も安い籠にも届かない層：最も安い財だけ＝1
                double q2 = 0; for (int j = 0; j < bn; j++) q2 += q1[poor * bn + j];
                Assert.True(q2 < needP * (1 - 1e-3), $"前提：量 {q2:R} が必要 {needP:R} より小さい");
                for (int j = 0; j < bn; j++) Is(1.0, fe[poor * gc + basket[j].Id], $"最も安い籠にも届かない層の食 {basket[j].Id}＝1");
            }
            finally { Instruments.On = saved; }
        }
        finally { Done(dir); }
    }

    /// <summary>(2439) 手の解きの層（値段 p・e＝1・必要 4）：手元 bf＝必要×最も安い値段×(1＋開き×f)。解き切った t* の k 倍から、エンジンと同じ形のニュートン法 4 回で止める。解いた層（solved）。</summary>
    private static (double[] Q, double Need, double Bf) SolvedLayer(double[] p, double f, double k)
    {
        double need = 4.0, pMin = p.Min(), target = pMin * (1.0 + (p.Max() / pMin - 1.0) * f), bf = need * target;
        double[] Mix(double t) { var w = new double[p.Length]; double sw = 0; for (int j = 0; j < p.Length; j++) { w[j] = Math.Exp(-t * (p[j] - pMin)); sw += w[j]; } for (int j = 0; j < p.Length; j++) w[j] /= sw; return w; }
        double Cost(double t) { var s = Mix(t); double c = 0; for (int j = 0; j < p.Length; j++) c += s[j] * p[j]; return c; }
        double lo = 0, hi = 1e6; for (int it = 0; it < 200; it++) { double mid = 0.5 * (lo + hi); if (Cost(mid) > target) lo = mid; else hi = mid; }
        double tt = k * 0.5 * (lo + hi), c = Cost(tt), tLo = tt;
        Assert.True(c > target, "前提：初めの t では籠の費用が手元を超える（解く層）");
        for (int it = 0; it < 4; it++)
        {
            var s = Mix(tt); double v = 0; for (int j = 0; j < p.Length; j++) v += s[j] * (p[j] - c) * (p[j] - c);
            if (c > target) tLo = tt;
            double tn = tt + (c - target) / v; tt = tn > tLo ? tn : tLo; c = Cost(tt);
        }
        var sh = Mix(tt);
        var q = new double[p.Length]; for (int j = 0; j < p.Length; j++) q[j] = need * sh[j];
        return (q, need, bf);
    }

    /// <summary>手の層を PeFood→PeRow へ通し、角の列へ入ったか（3 財で同じ）と、財ごとの式の値と二分法の差分の相対のずれの最大を返す。</summary>
    private static (bool Corner, double Err) JudgeLayer(World w, Region r, double[] p, double f, double k)
    {
        var (q, need, bf) = SolvedLayer(p, f, k); var (order, ee, bp) = CornerGoods(p);
        Instruments.PeHead(r, 0, bf * 1.5);
        Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, need, bf, true, false);
        var fe = Instruments.PeFoodEpsPeek(r)!; var a = Instruments.PeRegPeek(r)!.Value.A;
        double err = 0; int corner = 0;
        for (int j = 0; j < 3; j++)
        {
            int g = order[j].Id; double k0 = a[O(g) + Instruments.PeCorner];
            Instruments.PeRow(w, r, w.Coef, order[j], 0, 1, 1, p[j], true, false);
            if (a[O(g) + Instruments.PeCorner] > k0) corner++;
            double diff = DiffElas(p, [1, 1, 1], bf / need, j);
            err = Math.Max(err, Math.Abs(fe[g] - diff) / Math.Abs(diff));
        }
        Assert.True(corner == 0 || corner == 3, "角は層の印＝3 財で同じ");
        return (corner == 3, err);
    }

    [Fact]
    public void 盤19_値段の開き1_2_10_50パーセントの籠で_角でないと判じた層の弾力は差分と1パーセント以内_角の層は離れる物がある()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0];
            double[][] baskets = [[1.0, 1.005, 1.01], [1.0, 1.01, 1.02], [1.0, 1.05, 1.1], [1.0, 1.2, 1.5]];
            foreach (var p in baskets)
            {
                int plain = 0, corner = 0; double worstPlain = 0, worstCorner = 0;
                foreach (double f in new[] { 0.002, 0.01, 0.03, 0.08, 0.15, 0.3 })
                    foreach (double k in new[] { 0.05, 0.2, 0.4, 0.6, 0.8, 0.95 })
                    {
                        var (isCorner, err) = JudgeLayer(w, r, p, f, k);
                        if (isCorner) { corner++; worstCorner = Math.Max(worstCorner, err); } else { plain++; worstPlain = Math.Max(worstPlain, err); }
                    }
                Assert.True(worstPlain <= 0.01, $"値段 {p[0]}・{p[1]}・{p[2]}：角でないと判じた層のずれの最大 {worstPlain:R}");
                Assert.True(plain >= 20 && corner >= 4, $"値段 {p[0]}・{p[1]}・{p[2]}：前提＝両側の層がある（角でない {plain}・角 {corner}）");
                Assert.True(worstCorner > 0.1, $"値段 {p[0]}・{p[1]}・{p[2]}：角の層に差分から離れる物がある（最大 {worstCorner:R}）");
            }
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 盤20_次の1歩の割合が許しの手前の層は角でなく_許しを超えた層は角()
    {
        string dir = TempDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s");
            var sim = NewSim(); var w = sim.Nations[0].World; var r = w.Regions[0];
            double[] p = [1.0, 1.2, 1.5];
            // 次の 1 歩の割合＝|籠の費用−手元÷必要|÷割合の分散÷t を手の式で出し、許し 2.5e-3 の両側（1/10 と 10 倍の内）にある 2 層を置く
            foreach (var (f, k, lo, hi, want) in new[] { (0.002, 0.6, 2.5e-4, 2.5e-3, false), (0.01, 0.4, 2.5e-3, 2.5e-2, true) })
            {
                var (q, need, bf) = SolvedLayer(p, f, k);
                double c = 0, v = 0; for (int j = 0; j < 3; j++) c += q[j] / need * p[j]; for (int j = 0; j < 3; j++) v += q[j] / need * (p[j] - c) * (p[j] - c);
                double t = Math.Log(q[0] / q[1]) / (p[1] - p[0]), m = Math.Abs(c - bf / need) / v / t;
                Assert.True(m > lo && m < hi, $"前提：f＝{f}・k＝{k} の層の割合 {m:R} が {lo}〜{hi}");
                Assert.Equal(want, JudgeLayer(w, r, p, f, k).Corner);
            }
        }
        finally { Done(dir); }
    }
}
