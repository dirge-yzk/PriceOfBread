using TrEntry = (int nation, PriceOfBread.SimCore.Region r, double lat, double lon, double landKm, double cap, bool linked, double ownLat, double ownLon, bool seaOk);
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2229) 線 c344fr：運び賃の読み口（距離 KmScratch.Pair・Read と着値の倍 Surcharge・FareFactor）の単体の番人。恒等の線＝清算の結果は変えない。
/// 期待値は PairKmCore（既に旧の逐語の式とビット一致を確かめた口）・旧の割増の式の逐語の写し・手の数から作る。
/// 突然変異（使い捨ての木）：M1 Pair/Read の陸の ka+kb を ka だけへ → 距離の 3 つの試験の陸続きの組が赤。M2 Surcharge の重さの項を落とす → 手の数が赤。M3 Read が St へ書く → 外の読みの試験が赤。
/// </summary>
[Collection("Instruments")]
public class FreightReadTests
{
    private const double Norm = Diplomacy.DistanceNormKm;

    // 5 州の小さい盤：0 Paris 1 Berlin 2 London 3 Madrid 4 Vienna（実在の座標・陸と海の道は本物の表）
    private static readonly (double lat, double lon)[] Pl = [(48.86, 2.35), (52.52, 13.40), (51.51, -0.13), (40.42, -3.70), (48.21, 16.37)];

    private sealed class Board
    {
        public TrEntry[] Tr = []; public int[] SeaNode = [], LandNode = []; public double[] SeaHalf = [], Terr = [], Ratio = [], Graft = [];
        public bool[] Suez = [], Pan = [];
    }

    private static Board Make(bool seaOk, bool landOn, double landKm)
    {
        int n = Pl.Length; var b = new Board
        {
            Tr = new TrEntry[n], SeaNode = new int[n], LandNode = new int[n], SeaHalf = new double[n], Terr = new double[n], Ratio = new double[n], Graft = new double[n],
            Suez = [true, true, true, true, true], Pan = [true, true, true, true, true],
        };
        for (int t = 0; t < n; t++)
        {
            var (la, lo) = Pl[t];
            b.Tr[t] = (t, null!, la, lo, landKm, 1.0, true, la, lo, seaOk);
            int sn = SeaGraph.NearestSeaNode(la, lo); b.SeaNode[t] = sn;
            b.SeaHalf[t] = Geo.DistanceKm(la, lo, SeaGraph.Nodes[sn].Lat, SeaGraph.Nodes[sn].Lon);
            b.Terr[t] = 1.0 + 0.1 * t; b.Ratio[t] = 12.0;
            int nd = landOn ? PathGraph.NearestNode(la, lo) : -1; b.LandNode[t] = nd;
            b.Graft[t] = nd >= 0 ? Geo.DistanceKm(la, lo, PathGraph.Nodes[nd].Lat, PathGraph.Nodes[nd].Lon) : 0;
        }
        return b;
    }

    private static InternationalMarket.KmScratch Bind(Board b)
    {
        int n = b.Tr.Length; var ks = new InternationalMarket.KmScratch();
        ks.Alloc(n, 0.0);
        ks.Bind(new InternationalMarket(1), 1, b.Tr, n, b.SeaNode, b.SeaHalf, b.Suez, b.Pan, b.LandNode, b.Graft, b.Terr, b.Ratio);
        return ks;
    }

    private static (long pairs, long land, long inf) Compare(Board b)
    {
        var ks = Bind(b); int n = b.Tr.Length; long pairs = 0, land = 0, inf = 0;
        for (int a = 0; a < n; a++)
            for (int c = 0; c < n; c++)
            {
                double want = InternationalMarket.PairKmCore(b.Tr, b.SeaNode, b.SeaHalf, b.Suez, b.Pan, b.Terr, b.Ratio, b.LandNode, b.Graft, a, c, out bool wl);
                double r1 = ks.Read(a, c, out bool l1);                  // 表が空の読み
                double p = ks.Pair(a, c, c * n + a, out bool l2);        // 清算の中の読み
                double r2 = ks.Read(a, c, out bool l3);                  // 表が埋まった後の読み
                foreach (var (g, gl) in new[] { (r1, l1), (p, l2), (r2, l3) })
                {
                    Assert.Equal(BitConverter.DoubleToInt64Bits(want), BitConverter.DoubleToInt64Bits(g));
                    Assert.Equal(wl, gl);
                }
                pairs++; if (wl) land++; if (double.IsPositiveInfinity(want)) inf++;
            }
        return (pairs, land, inf);
    }

    [Fact]
    public void 距離_陸続きの組は陸の道が勝ち口と全ビット一致()
    {
        var (pairs, land, inf) = Compare(Make(seaOk: true, landOn: true, landKm: 6000));   // 海の側の陸の継ぎ足しを大きくして陸の直行を勝たせる
        Assert.Equal(25, pairs);
        Assert.True(land >= 10, "陸が勝った組 " + land);
        Assert.Equal(0, inf);
    }

    [Fact]
    public void 距離_海だけの組は海の道で口と全ビット一致()
    {
        var (pairs, land, inf) = Compare(Make(seaOk: true, landOn: false, landKm: 50));
        Assert.Equal(25, pairs); Assert.Equal(0, land); Assert.Equal(0, inf);
    }

    [Fact]
    public void 距離_道の無い組は無限大()
    {
        var (pairs, land, inf) = Compare(Make(seaOk: false, landOn: false, landKm: 50));
        Assert.Equal(25, pairs); Assert.Equal(0, land); Assert.Equal(25, inf);
    }

    [Fact]
    public void 着値の倍は手の数どおり()
    {
        // 口銭 0.1・距離＝基準の 2 倍・重さ 0.05・危険 0.2 → 割増 0.1×3＋0.05×2＋0.2＝0.6。関税の側 0.1・封鎖 0 → 倍 1.7
        double mar = InternationalMarket.Surcharge(0.1, 0.05, 2 * Norm, 0.2);
        Assert.Equal(0.6, mar, 12);
        Assert.Equal(1.7, InternationalMarket.FareFactor(mar, 0.1, 0.0), 12);
        // 下界の形（危険 0・封鎖 0）：距離 0 でも口銭だけの倍
        Assert.Equal(1.1, InternationalMarket.FareFactor(InternationalMarket.Surcharge(0.1, 0.05, 0, 0.0), 0.0, 0.0), 12);
    }

    [Fact]
    public void 着値の倍は旧の逐語の式と格子でビット一致()
    {
        double[] margins = [0, 0.03, 0.1, 0.37], weights = [0, 0.05, 0.4], kms = [0, 1, 777.7, Norm, 2.5 * Norm, 3e5], risks = [0, 0.2, 0.9], wedges = [0, 0.1, 0.6], blocks = [0, 0.33];
        long n = 0;
        foreach (var tm in margins) foreach (var wa in weights) foreach (var km in kms) foreach (var rk in risks) foreach (var wg in wedges) foreach (var bb in blocks)
        {
            double mar = tm * (1.0 + km / Diplomacy.DistanceNormKm) + wa * (km / Diplomacy.DistanceNormKm) + rk;   // 旧の式の逐語（:937・:1021）
            double fac = 1 + mar + wg + bb;
            double got = InternationalMarket.FareFactor(InternationalMarket.Surcharge(tm, wa, km, rk), wg, bb);
            Assert.Equal(BitConverter.DoubleToInt64Bits(fac), BitConverter.DoubleToInt64Bits(got));
            double marL = tm * (1.0 + km / Diplomacy.DistanceNormKm) + wa * (km / Diplomacy.DistanceNormKm) + 0.0;   // 旧の下界（:997）
            double facL = 1 + marL + wg + 0.0;
            double gotL = InternationalMarket.FareFactor(InternationalMarket.Surcharge(tm, wa, km, 0.0), wg, 0.0);
            Assert.Equal(BitConverter.DoubleToInt64Bits(facL), BitConverter.DoubleToInt64Bits(gotL));
            n++;
        }
        Assert.Equal(4 * 3 * 6 * 3 * 3 * 2, n);
    }

    [Fact]
    public void 外の読みは表と印と数えに書かず_続く清算の読みの数えが変わらない()
    {
        var b = Make(true, true, 6000); int n = b.Tr.Length;
        var ks1 = Bind(b); var ks2 = Bind(b);
        for (int a = 0; a < n; a++) for (int c = 0; c < n; c++) ks1.Read(a, c, out _);   // ks1 だけ外から全部読む
        Assert.Equal(0, ks1.NRaw); Assert.Equal(0, ks1.NComp);
        Assert.All(ks1.St, s => Assert.Equal(0, s)); Assert.All(ks1.Km, k => Assert.Equal(-1.0, k));
        for (int a = 0; a < n; a++) for (int c = 0; c < n; c++) { ks1.Pair(a, c, c * n + a, out _); ks2.Pair(a, c, c * n + a, out _); }
        for (int a = 0; a < n; a++) for (int c = 0; c < n; c++) { ks1.Pair(a, c, c * n + a, out _); ks2.Pair(a, c, c * n + a, out _); }
        Assert.Equal(ks2.NRaw, ks1.NRaw); Assert.Equal(ks2.NComp, ks1.NComp);
        Assert.Equal(n * n, ks1.NRaw); Assert.Equal(n * n, ks1.NComp);
    }

    [Fact]
    public void 清算の後の外の読みは次の清算の結果を変えない()
    {
        static (long raw, long comp, double sum) Run(bool read)
        {
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], 1789UL, _ => new UtilityAgent(), null);
            foreach (var nn in sim.Nations) nn.World.Coef.CivilWarLandslideRatio = 0;
            sim.DiplomacyFrozen = true; sim.StartWarmup();
            sim.StepQuarter();
            if (read) { for (int a = 0; a < 40; a++) for (int c = 0; c < 40; c++) _ = InternationalMarket.RouteKm(sim.Market, a, c, out _); }
            sim.StepQuarter();
            var m = sim.Market; long raw = m.Cost[CostLedger.ClearingKmRaw], comp = m.Cost[CostLedger.ClearingKmCompose];
            double sum = 0; foreach (var nn in sim.Nations) sum += nn.World.GdpPerMonth.Value;
            return (raw, comp, sum);
        }
        _ = Run(false);   // 同じ木で ThreadStatic の表を温める（先頭の走りだけ表が空＝件数が違うため）
        var x = Run(false); var y = Run(true);
        Assert.True(x.raw > 0);
        Assert.Equal(x.raw, y.raw); Assert.Equal(x.comp, y.comp);
        Assert.Equal(BitConverter.DoubleToInt64Bits(x.sum), BitConverter.DoubleToInt64Bits(y.sum));
    }

    private static (MultiNationSim sim, InternationalMarket.KmBindProbeFn probe, List<(TrEntry[] tr, int[] sn, double[] sh, bool[] su, bool[] pa, double[] te, double[] lr, int[] ln, double[] lg)> snap) WorldWithProbe()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], 1789UL, _ => new UtilityAgent(), null);
        foreach (var nn in sim.Nations) nn.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true; sim.StartWarmup();
        var snap = new List<(TrEntry[], int[], double[], bool[], bool[], double[], double[], int[], double[])>();
        InternationalMarket.KmBindProbeFn probe = (tr, tc, sn, sh, su, pa, te, lr, ln, lg) =>
            snap.Add(((TrEntry[])tr.Clone(), (int[])sn.Clone(), (double[])sh.Clone(), (bool[])su.Clone(), (bool[])pa.Clone(), (double[])te.Clone(), (double[])lr.Clone(), (int[])ln.Clone(), (double[])lg.Clone()));
        return (sim, probe, snap);
    }

    [Fact]
    public void 実際の世界で清算の後の全ての組の外の読みは清算の前に控えた盤面の口と全ビット一致()
    {
        var (sim, probe, snap) = WorldWithProbe();
        InternationalMarket.KmBindProbe = probe;
        try { sim.StepQuarter(); } finally { InternationalMarket.KmBindProbe = null; }
        Assert.NotEmpty(snap);
        var s = snap[^1]; var ks = InternationalMarket.DebugKmScratch!;
        int tc = ks.Tc; Assert.True(tc > 10);
        // 〔(2318) 試験のバグ＝軌道に依る前提・Assert と閾値と盤は同じ〕清算が引かなかった組は、商人の居ない州が輸入できなかった間だけ在った（30 組の全て）。半分の組の印を空へ戻し、外の読みが Bind の写しから自分で計算する側を必ず通す
        for (int a = 0; a < tc; a++) for (int c = 0; c < tc; c++) if (((a + c) & 1) != 0) ks.St[c * tc + a] = 0;
        long unfilled = 0, pairs = 0, land = 0;
        for (int a = 0; a < tc; a++) for (int c = 0; c < tc; c++)
        {
            if (ks.St[c * tc + a] == 0) unfilled++;   // 清算が引かなかった組（外の読みが自分で計算する側）
            double want = InternationalMarket.PairKmCore(s.tr, s.sn, s.sh, s.su, s.pa, s.te, s.lr, s.ln, s.lg, a, c, out bool wl);
            double got = InternationalMarket.RouteKm(sim.Market, a, c, out bool gl);
            Assert.Equal(BitConverter.DoubleToInt64Bits(want), BitConverter.DoubleToInt64Bits(got));
            Assert.Equal(wl, gl);
            pairs++; if (wl) land++;
        }
        Assert.True(unfilled >= 1, "St＝0 の組が無い＝この試験は Bind の写しを見ていない");
        Assert.Equal((long)tc * tc, pairs); Assert.True(land > 0);
    }

    [Fact]
    public void 古い清算や別の試合の値を読むと例外_同じ清算の内なら読める()
    {
        var (sim, probe, _) = WorldWithProbe();
        sim.StepQuarter();
        var m = sim.Market;
        _ = InternationalMarket.RouteKm(m, 0, 1, out _);   // 同じ清算の内：読める
        var other = new InternationalMarket(Catalog.Goods.Length);
        Assert.Throws<InvalidOperationException>(() => InternationalMarket.RouteKm(other, 0, 1, out _));   // 別の試合
        m.ClearingSerial++;   // 次の清算が始まった（まだ Bind していない）扱い
        try { Assert.Throws<InvalidOperationException>(() => InternationalMarket.RouteKm(m, 0, 1, out _)); }
        finally { m.ClearingSerial--; }
        _ = InternationalMarket.RouteKm(m, 0, 1, out _);
    }

    [Fact]
    public void Bindは自前の写し_元の配列を壊しても読みは変わらない()
    {
        var b = Make(true, true, 6000); int n = b.Tr.Length; var ks = Bind(b);
        var before = new double[n * n];
        for (int a = 0; a < n; a++) for (int c = 0; c < n; c++) before[a * n + c] = ks.Read(a, c, out _);
        Array.Clear(b.Tr); Array.Clear(b.SeaNode); Array.Clear(b.SeaHalf); Array.Clear(b.LandNode); Array.Clear(b.Graft); Array.Fill(b.Suez, false); Array.Fill(b.Pan, false);
        for (int a = 0; a < n; a++) for (int c = 0; c < n; c++)
            Assert.Equal(BitConverter.DoubleToInt64Bits(before[a * n + c]), BitConverter.DoubleToInt64Bits(ks.Read(a, c, out _)));
    }

    [Fact]
    public void 走査の番人_割増の式は関数だけ_呼びは3か所と陸の見積もり直し()
    {
        string path = Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "BilateralMarket.cs");
        string src = File.ReadAllText(path);
        Assert.DoesNotContain("tMargin * (1.0 +", src);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(src, @"FareFactor\(Surcharge\(tMargin").Count);
        Assert.Equal(4, System.Text.RegularExpressions.Regex.Matches(src, @"FareFactor\(Surcharge\(").Count);   // ＋陸の道で見積もり直す LandFare の 1 か所
    }
}
