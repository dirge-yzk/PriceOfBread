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
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, qty);
            var fe = Instruments.PeFoodEpsPeek(r)!;
            for (int j = 0; j < 3; j++) Is(t * p3[j] * (1.0 - wt[j] / sw), fe[0 * r.Markets.Length + order[j].Id], $"食 {j} の弾力＝t·p·(1−s)", 1e-6);
            // 食の縛られた層（qty＜必要）は 1
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty * 0.5, qty);
            for (int j = 0; j < 3; j++) Is(1.0, fe[order[j].Id], $"縛られた食 {j} は 1");
            // 食の行：縛られない行は混ざりの値・縛られた行は 1
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, qty);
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
    public void 盤7_実盤の短い走りで表が出て_列数は見出しと合い_清算の行と手取りと品不足が数えられる()
    {
        string dir = TempDir();
        try
        {
            Instruments.PcEveryYears = 1;
            Instruments.Configure(dir, "*"); Instruments.SelectTables("priceelas_s,pebudget_s");
            var sim = NewSim();
            for (int m = 0; m < 12; m++) OneMonth(sim);
            Instruments.Quarter(sim, 83UL, 3); Instruments.Close(sim);
            var fp = System.IO.Directory.GetFiles(dir, "priceelas_s*.tsv"); Assert.Single(fp);
            var fb = System.IO.Directory.GetFiles(dir, "pebudget_s*.tsv"); Assert.Single(fb);
            var lp = System.IO.File.ReadAllLines(fp[0]); var lb = System.IO.File.ReadAllLines(fb[0]);
            Assert.Equal(Instruments.PeHeaderText, lp[0]); Assert.Equal(Instruments.PebHeaderText, lb[0]);
            int cp = lp[0].Split('\t').Length, cb = lb[0].Split('\t').Length;
            Assert.True(lp.Length > 5 && lp.Skip(1).All(l => l.Split('\t').Length == cp)); Assert.True(lb.Length > 1 && lb.Skip(1).All(l => l.Split('\t').Length == cb));
            var h = lp[0].Split('\t'); int Col(string n) => Array.IndexOf(h, n);
            double Sum(string n) => lp.Skip(1).Where(l => l.Split('\t')[0] != "warm").Sum(l => double.Parse(l.Split('\t')[Col(n)], System.Globalization.CultureInfo.InvariantCulture));
            Assert.True(Sum("hhVal") > 0, "家計の額が溜まる"); Assert.True(Sum("clearRows") > 0, "清算の行が数えられる"); Assert.True(Sum("dealtRows") > 0, "手取りのある行がある " + string.Join(",", new[] { "clearRows", "sellerRows", "shortRows", "dealtRows", "pairs", "hhRows", "hhBoundRows", "oscVal" }.Select(n => n + "=" + Sum(n))));
            Assert.True(Sum("shortRows") > 0, "品不足の行が数えられる（清算の後に読む）"); Assert.Equal(23, cp);
            foreach (var l in lp.Skip(1)) { var x = l.Split('\t'); if (x[0] == "warm") continue; double V(string n) => double.Parse(x[Col(n)], System.Globalization.CultureInfo.InvariantCulture);   // 行ごと＝合計では隠れる数え違い（二重に数える・足し忘れ）を見る
                Assert.True(V("dealtRows") <= V("sellerRows") && V("sellerRows") + V("yZeroRows") <= V("clearRows") && V("shortRows") <= V("clearRows"), $"行ごとの数えの不等式：{l}"); }
            foreach (var l in lp.Skip(1)) { var x = l.Split('\t'); if (x[0] == "warm") continue; double hv = double.Parse(x[Col("hhVal")], System.Globalization.CultureInfo.InvariantCulture), he = double.Parse(x[Col("hhElasW")], System.Globalization.CultureInfo.InvariantCulture); Assert.True(double.IsFinite(he) && he >= -1e-9, $"弾力の重みが負か非有限：{l}"); Assert.True(he <= hv * 1e3 + 1e-9, $"弾力の重みが額の 1000 倍を超える（食の混ざりの t が桁違い）：{l}"); }
            Assert.DoesNotContain(lp.Skip(1), l => l.StartsWith("warm\t"));   // この盤は助走を持たない＝助走の行は出ない（助走の月の持ち方は盤8）
        }
        finally { Done(dir); }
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
    public void 盤9_助走を実際に通すと_warmの額は最後の1月の水準で_助走の月数に比例して増えない()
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
    public void 盤10_食の縛られた層は縛られない行でも弾力1_縛られない層は混ざりの微分()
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
            // 層が予算に縛られた（買える量＜必要）＝その行が自分では縛られなくても弾力は 1（混ざりの微分 t·p·(1−s) を入れない）
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty * 0.5, qty);
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.2, true, false);
            var a = Instruments.PeRegPeek(r)!.Value.A;
            Is(val * 1.0, a[O(fg) + Instruments.PeHhElasW], "縛られた層の縛られない行の弾力の重み＝額×1"); Is(0, a[O(fg) + Instruments.PeHhBound], "行は縛られていない");
            Is(0, a[O(fg) + Instruments.PeFoodNoT], "t が作れない額に数えない");
            // 縛られない層は混ざりの微分（1 ではない）
            Instruments.PeFood(r, 0, 3, q, 0, ee, bp, order, qty, qty);
            double before = a[O(fg) + Instruments.PeHhElasW];
            Instruments.PeRow(w, r, c, order[1], 0, 2, 2, 1.2, true, false);
            double want = t * 1.2 * (1.0 - wt[1] / sw); Assert.True(Math.Abs(want - 1.0) > 0.05, "前提：混ざりの微分は 1 と違う");
            Is(val * want, a[O(fg) + Instruments.PeHhElasW] - before, "縛られない層の行の弾力の重み＝額×混ざりの微分", 1e-6);
        }
        finally { Done(dir); }
    }
}
