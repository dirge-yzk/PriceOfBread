using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1549) 計器 <c>migration_s</c> の routeKm と <c>xmig_s</c> の routeKm・greatCircleKm の番人。
/// routeKm は清算と同じ PairKmCore を、四半期の最初の清算の写し（<see cref="Instruments.RpSnapOf"/>）で引いた値＝その四半期の写しの Get と一致し、清算に入っていない州は nan。
/// 旧の表 RouteKm（Pick は地形と線路の充足を読まず港は国を問わず最寄り）は消えた。その表だけを見る試験（自己整合・港の網羅・海路の部品）は表と一緒に消した。
/// 陸路は貿易の経路の表 <c>trroute_s</c> の realLandKm と、PathGraph の陸の行列（最寄りの節点＋接ぎ足し）で突き合わせる。
/// <c>xmig_s</c> の組の量の和 ＝ <c>region_s</c> の越境の出の和 ＝ 入の和・国の名前は region_s と合う。
/// routeKm は換算の km（陸×地形×線路の比・海の道）＝大圏を下回る行がありうる＝〈大圏以上〉は検査しない（(1555) 列の意味の改め）。
/// 何もしない番人は必ず緑になる＝陸直行の行・有限の routeKm の行・xmig_s の行・越境の国の数、を対照の下限にしてある。
/// </summary>
[Collection("Instruments")]
public class RouteKmTests
{

    /// <summary>四半期ごとの清算の写し（Region の名前→写しの添え字・名前が重なる州は外す）。</summary>
    sealed class SnapBox
    {
        public readonly Instruments.RpSnap S; public readonly Dictionary<string, int> ByName = new();
        public SnapBox(Instruments.RpSnap s)
        {
            S = s; var dup = new HashSet<string>();
            foreach (var kv in s.Idx) { if (ByName.ContainsKey(kv.Key.Name)) dup.Add(kv.Key.Name); else ByName[kv.Key.Name] = kv.Value; }
            foreach (var d in dup) ByName.Remove(d);
        }
    }

    static void Near(double expect, double actual, double rel = 1e-9) => Assert.True(Math.Abs(expect - actual) <= rel * Math.Max(1.0, Math.Abs(expect)), $"期待 {expect}・実際 {actual}");


    // ---------------------------------------------------------------- 計器（migration_s・xmig_s）と貿易の経路の表との突き合わせ ----------------------------------------------------------------

    private static (string[] Header, List<string[]> Rows) Table(string path)
    {
        var lines = System.IO.File.ReadAllLines(path);
        return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
    }
    private static double Col(string[] h, string[] r, string name)
    {
        int i = Array.IndexOf(h, name); Assert.True(i >= 0, "列が無い " + name);
        return r[i] switch { "nan" => double.NaN, "" => double.NaN, "inf" => double.PositiveInfinity, "-inf" => double.NegativeInfinity, var s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture) };
    }
    private static string Str(string[] h, string[] r, string name) { int i = Array.IndexOf(h, name); Assert.True(i >= 0, "列が無い " + name); return r[i]; }

    /// <summary>(1277) 越境の移民を 1 回置く（k＝0 仏→普・1 普→英・2 墺→仏・各国の最初の州の労働者の 1%）。置けたら true。</summary>
    private static bool PlaceCrossBorder(MultiNationSim sim, int k)
    {
        int[] from = [0, 1, 3], to = [1, 2, 0];   // 盤面の国の並び＝仏 0・普 1・英 2・墺 3（MultiNationSim の作りの順）
        if (sim.Nations.Count < 4) return false;
        var src = sim.Nations[from[k]].World; var dst = sim.Nations[to[k]].World;
        if (src.Regions.Count == 0 || dst.Regions.Count == 0) return false;
        var sp = src.Regions[0].PopOf(PopClass.Worker);
        if (sp is null || !(sp.Size > 1e-6)) return false;
        double em = src.LastEmigration;
        sim.MoveMigrants(src, dst, src.Regions[0], dst.Regions[0], PopClass.Worker, 0.01 * sp.Size);
        return src.LastEmigration > em;
    }

    [Fact]
    public void routeKmは写しが無い州の組と清算に入っていない州の組でnanになり_写しにある組は写しの値になる()
    {
        var a = new Region { Name = "試験の州 A" }; var b = new Region { Name = "試験の州 B" };
        Assert.Equal("nan", Instruments.RouteKmText(null, a, b));                       // 写しが無い（計器の表が選ばれていない）
        var snap = new Instruments.RpSnap();                                              // 写しはあるが州が 1 つも入っていない
        Assert.Equal("nan", Instruments.RouteKmText(snap, a, b));
        snap.Idx[a] = 0;                                                                  // 片方だけ入っている
        Assert.Equal("nan", Instruments.RouteKmText(snap, a, b));
        Assert.Equal("nan", Instruments.RouteKmText(snap, b, a));
        // 両方入っている組は写しの Get（遅延の表に値を置いて、PairKmCore の計算を通らずに確かめる）の値の文字列
        snap.Idx[b] = 1; snap.Tc = 2; snap.Km = [0, 1234.5, 1234.5, 0];
        Assert.Equal("1234.5", Instruments.RouteKmText(snap, a, b));
        Assert.Equal("1234.5", Instruments.RouteKmText(snap, b, a));
        snap.Km[1] = double.PositiveInfinity;
        Assert.Equal("inf", Instruments.RouteKmText(snap, a, b));                       // 道が無い組は inf（nan にしない）
    }

    [Fact]
    public void 陸路は貿易の経路の表と一致し_migration_sのrouteKmは表と合い_xmig_sは区域の越境の量と閉じる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_rk_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        int snap = Instruments.TrSnapEveryYears; Instruments.TrSnapEveryYears = 1;
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], 1789UL, _ => new UtilityAgent());
        try
        {
            Instruments.Phase(sim, 1789UL, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, 1789UL, "warm");
            // (880) 盤面の四半期の数 40→60（Assert の式とリテラルは不変）＝旗 0・ImportPayerLive＝1〔旗は (1570) c177ir で消えた〕・SubsistenceNoBoughtTech＝1（旗は (1281) c132kx で消えた＝旗 0 の道）の 3 つで xmig_s の行が 20 以上になる {40,60,80} の最小（事前登録 measurements/m880_20261106_prereg_id.txt [5]・数は measurements/m880_20261106/routekm880.txt）
            // ★(1277) c131pf 試験だけの直し（㊴・区分＝軌道に依る前提・(1181) の PlaceWar と同じ型）：越境の移民を試験の中で置く（4 四半期おきに 仏→普・普→英・墺→仏 の順で労働者の 1%）＝旗 CapSkipSellerPotential 1 の木で 60 四半期の自然の越境が対照に届かなかった（種 1789〜1792）。突き合わせと対照の Assert の文と閾値は変えない。
            int placed = 0; var snaps = new Dictionary<int, SnapBox>();
            try { for (int q = 0; q < 60; q++) { sim.StepQuarter(); if (q % 4 == 0 && PlaceCrossBorder(sim, q / 4 % 3)) placed++; Instruments.Quarter(sim, 1789UL, q); if (Instruments.RpSnapOf(sim.Diplomacy) is { } sq) snaps[q] = new SnapBox(sq); } }
            finally { Instruments.Close(sim); }
            string P(string f) => System.IO.Path.Combine(dir, f + "_s1789.tsv");

            // 貿易の経路の表：陸直行の行の realLandKm ＝ 表の陸路（別の経路で同じ部品を引いている）
            var (th, tr) = Table(P("trroute"));
            int landRows = 0;
            foreach (var r in tr)
            {
                if (Str(th, r, "routeCode") != "0") continue;
                var (la, lo) = Places.Coord(Str(th, r, "sellerRegion")); var (lb, lb2) = Places.Coord(Str(th, r, "buyerRegion"));
                if ((la == 0 && lo == 0) || (lb == 0 && lb2 == 0)) continue;
                int na = PathGraph.NearestNode(la, lo), nb = PathGraph.NearestNode(lb, lb2);
                if (na < 0 || nb < 0) continue;
                double land = na == nb && (la == lb && lo == lb2) ? 0 : PathGraph.LandMatrix()[na * PathGraph.Nodes.Length + nb]
                    + Geo.DistanceKm(la, lo, PathGraph.Nodes[na].Lat, PathGraph.Nodes[na].Lon) + Geo.DistanceKm(lb, lb2, PathGraph.Nodes[nb].Lat, PathGraph.Nodes[nb].Lon);
                Near(Col(th, r, "realLandKm"), land); landRows++;
            }
            Assert.True(landRows >= 1, "陸直行の行が 1 本も無い＝貿易の陸路との突き合わせが何も検査していない");

            // migration_s の routeKm
            var (mh, mr) = Table(P("migration"));
            Assert.Equal("routeKm", mh[^1]); Assert.Equal(5, mh.Length);
            int mfinite = 0, mnan = 0, mbelow = 0;
            foreach (var r in mr)
            {
                Assert.Equal(mh.Length, r.Length);
                var sn = snaps[int.Parse(Str(mh, r, "quarter"))];
                string fa = Str(mh, r, "fromRegion"), fb = Str(mh, r, "toRegion");
                double rk = Col(mh, r, "routeKm");
                if (!sn.ByName.TryGetValue(fa, out int i) || !sn.ByName.TryGetValue(fb, out int j)) { Assert.True(double.IsNaN(rk), "清算に入っていない州の routeKm が nan でない"); mnan++; continue; }
                var (ga, go) = Places.Coord(fa); var (gb, gb2) = Places.Coord(fb);
                double gc = Geo.DistanceKm(ga, go, gb, gb2);
                if (rk < gc * (1 - 1e-9)) mbelow++;
                if (double.IsFinite(rk)) { mfinite++; Near(sn.S.Get(i, j), rk); } else Assert.True(double.IsPositiveInfinity(sn.S.Get(i, j)) || double.IsNaN(sn.S.Get(i, j)));
            }
            Assert.True(mfinite >= 20, $"migration_s の有限の routeKm が {mfinite} 行");
            // (1555) routeKm は清算と同じ費用の距離（換算の km）＝大圏を下回る行がありうる。〈大圏以上〉は主張しない（行の数は記録だけ）。
            System.Console.WriteLine($"migration_s routeKm：有限 {mfinite}・nan {mnan}・大圏割れ {mbelow}");

            // xmig_s：四半期ごとに region_s の越境の列と閉じる・国の名前は region_s の別の経路と合う
            var (xh, xr) = Table(P("xmig"));
            var (rh, rr) = Table(P("region"));
            Assert.Equal(8, xh.Length);
            Assert.True(xr.Count >= 10, $"xmig_s の行が {xr.Count}＝越境の移民が起きた対照が無い");
            var nationOf = new Dictionary<(string Q, string Reg), string>();
            var outSum = new Dictionary<string, double>(); var inSum = new Dictionary<string, double>();
            foreach (var r in rr)
            {
                string q = Str(rh, r, "quarter");
                nationOf[(q, Str(rh, r, "region"))] = Str(rh, r, "nation");
                outSum[q] = outSum.GetValueOrDefault(q) + Col(rh, r, "crossBorderOutKPerQuarter");
                inSum[q] = inSum.GetValueOrDefault(q) + Col(rh, r, "crossBorderInKPerQuarter");
            }
            int xfinite = 0, xbelow = 0;
            var xSum = new Dictionary<string, double>(); var xNations = new HashSet<string>();
            foreach (var r in xr)
            {
                Assert.Equal(xh.Length, r.Length);
                string q = Str(xh, r, "quarter"); double v = Col(xh, r, "movedKPerQuarter");
                Assert.True(v > 0);
                xSum[q] = xSum.GetValueOrDefault(q) + v;
                Assert.NotEqual(Str(xh, r, "fromNation"), Str(xh, r, "toNation"));
                xNations.Add(Str(xh, r, "fromNation")); xNations.Add(Str(xh, r, "toNation"));
                Assert.Equal(nationOf[(q, Str(xh, r, "fromRegion"))], Str(xh, r, "fromNation"));
                Assert.Equal(nationOf[(q, Str(xh, r, "toRegion"))], Str(xh, r, "toNation"));
                string fa = Str(xh, r, "fromRegion"), fb = Str(xh, r, "toRegion");
                var (ga, go) = Places.Coord(fa); var (gb, gb2) = Places.Coord(fb);
                double gc = Col(xh, r, "greatCircleKm"), rk = Col(xh, r, "routeKm");
                Near(Geo.DistanceKm(ga, go, gb, gb2), gc);
                var sn = snaps[int.Parse(Str(xh, r, "quarter"))];
                if (!sn.ByName.TryGetValue(fa, out int i) || !sn.ByName.TryGetValue(fb, out int j)) { Assert.True(double.IsNaN(rk)); continue; }
                if (double.IsFinite(rk)) { xfinite++; Near(sn.S.Get(i, j), rk); if (rk < gc * (1 - 1e-9)) xbelow++; }
            }
            foreach (var q in outSum.Keys)
            {
                double o = outSum[q], x = xSum.GetValueOrDefault(q);
                Near(o, x); Near(inSum[q], x);
            }
            Assert.True(xfinite >= 5, $"xmig_s の有限の routeKm が {xfinite} 行");
            System.Console.WriteLine($"xmig_s routeKm：有限 {xfinite}・大圏割れ {xbelow}");
            Assert.True(placed >= 10, $"越境を置けた回数が {placed}（盤面の前提の破れ）");
            Assert.True(xSum.Count >= 5, "越境の移民が起きた四半期が少ない");
            Assert.True(xNations.Count >= 3, $"(982) 対照：越境の移民に関わった国が {xNations.Count}（3 未満）＝越境の突き合わせが 1 組の国の対に偏っている");
        }
        finally { Instruments.TrSnapEveryYears = snap; Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
