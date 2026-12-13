using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1845) c251ik：清算の休眠の探しの順番の札（ClearingIdleSearchQuarters）の財の項は財の名の鍵（FNV-1a 32・州の鍵と同じ式）。
/// 財の番号を詰めても並べ替えても、同じ名の財の番の四半期は変わらない（(1843) の互換 IdleHashLegacySlot を消した後の番人）。
/// 事前登録 measurements/m1845_20261213_prereg_ik.txt の G1〜G3。</summary>
public class IdleKeyByNameTests
{
    private static Good?[] ById(IEnumerable<Good> goods, int n)
    {
        var a = new Good?[n];
        foreach (var g in goods) a[g.Id] = g;
        return a;
    }

    /// <summary>G1：財の名の並びを入れ替えた 2 つの一覧で、同じ名の財の鍵が同じ（番号に依らない）。</summary>
    [Fact]
    public void 財の鍵は財の番号に依らず名で決まる()
    {
        int n = Catalog.Goods.Length;
        var a = ById(Catalog.Goods.Select(d => new Good { Id = d.Id, Name = d.Name }), n);
        var b = ById(Catalog.Goods.Select(d => new Good { Id = n - 1 - d.Id, Name = d.Name }), n);   // 番号を逆順に並べ替えた写し
        var ka = new uint[n]; var kb = new uint[n];
        InternationalMarket.FillIdleGoodKeys(a, n, ka);
        InternationalMarket.FillIdleGoodKeys(b, n, kb);
        int compared = 0;
        foreach (var d in Catalog.Goods)
        {
            Assert.True(ka[d.Id] == kb[n - 1 - d.Id], $"財 {d.Name} の鍵が番号で変わった（{ka[d.Id]:X8} と {kb[n - 1 - d.Id]:X8}）");
            compared++;
        }
        Assert.True(compared >= 100, $"比べた財が少ない（{compared}）");
    }

    /// <summary>G2：鍵は FNV-1a 32（公開の試験の値）で、今の Catalog の全ての財で重ならない。</summary>
    [Fact]
    public void 鍵はFNV1aで財どうし重ならない()
    {
        // 期待は FNV-1a 32 の公開の試験の値（エンジンの式から作らない）
        Assert.Equal(0x811C9DC5u, InternationalMarket.IdleNameKey(""));
        Assert.Equal(0xE40C292Cu, InternationalMarket.IdleNameKey("a"));
        Assert.Equal(0xBF9CF968u, InternationalMarket.IdleNameKey("foobar"));
        int n = Catalog.Goods.Length;
        var keys = new uint[n];
        InternationalMarket.FillIdleGoodKeys(ById(Catalog.Goods.Select(d => new Good { Id = d.Id, Name = d.Name }), n), n, keys);
        Assert.Equal(n, keys.Distinct().Count());
        Assert.True(n >= 100, $"財が少ない（{n}）");
    }

    // ---- G3：清算の本物の段（ClearingScopeTests.Board の盤面） ----

    private const int N = 4;
    private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static bool SameKind(Good x, Coefficients c) => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain
        && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0;   // Board が選ぶ財と同じ条件

    /// <summary>盤面を作り、四半期 q の最初の清算を 1 回回して、名 X の財を成約した買い手の添字を返す。
    /// moved＝false：財 g（名 X）を売り買いする（Board のまま）。moved＝true：財 h に g と同じ売り買いを置き、g は売りも買いもしない形へ戻し、
    /// g と h の名を入れ替えた写しを置く（h の名＝X）＝同じ名の財が別の番号に居る盤面。</summary>
    private static HashSet<int> Traded(int idleN, int quarter, bool moved, out int gOut, out int hOut)
    {
        var (sim, g, sellers, buyers) = ClearingScopeTests.Board(3, c => c.ClearingIdleSearchQuarters = idleN);
        var w0 = sim.Nations[0].World;
        var gd = w0.Region.Goods.First(x => x.Id == g);
        var hd = w0.Region.Goods.Last(x => x.Id != g && SameKind(x, sim.Coef));
        int h = hd.Id; gOut = g; hOut = h;
        int read = g;
        if (moved)
        {
            double wpH = sim.Market.Price[h], wpG = sim.Market.Price[g];
            foreach (var n in sim.Nations)
                foreach (var r in n.World.Regions)
                {
                    var mh = r.Markets[h];
                    mh.LastDemand = 0; mh.LastProduced = 0; mh.LastExport = 0; mh.LastImport = 0; mh.PrevImport = 0; mh.PrevExport = 0; mh.LastShortage = 0;
                    int si = sellers.IndexOf(r);
                    if (si >= 0) { mh.Price = (0.5 + 0.1 * si) * wpH; mh.Stock = 1e6; mh.TargetStock = 10; mh.LastDemand = 10; mh.LastProduced = 1e5; }
                    else if (buyers.Contains(r)) { mh.Price = 8.0 * wpH; mh.Stock = 0; mh.TargetStock = 50; mh.LastDemand = 500; mh.LastProduced = 0; }
                    else { mh.Price = wpH; mh.Stock = 0; mh.TargetStock = 0; }
                    var mg = r.Markets[g];   // g は売りも買いもしない
                    mg.Price = wpG; mg.Stock = 0; mg.TargetStock = 0; mg.LastDemand = 0; mg.LastProduced = 0; mg.PrevImport = 0; mg.LastShortage = 0;
                }
            var g2 = (Good)Clone.Invoke(gd, null)!; g2.Name = hd.Name;
            var h2 = (Good)Clone.Invoke(hd, null)!; h2.Name = gd.Name;
            w0.Region.Goods = w0.Region.Goods.Select(x => x.Id == g ? g2 : x.Id == h ? h2 : x).ToList();   // 盤面の写しの一覧だけを替える（共有の物に触れない）
            read = h;
        }
        ClearingScopeTests.SetCalendar(sim, 1800, quarter);
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        var set = new HashSet<int>();
        for (int i = 0; i < buyers.Count; i++) if (buyers[i].Markets[read].LastImport > 1e-9) set.Add(i);
        return set;
    }

    /// <summary>G3：同じ名の財を別の番号へ動かしても、清算で各買い手の番の四半期が同じ。</summary>
    [Fact]
    public void 同じ名の財は番号を動かしても清算の番の四半期が同じ()
    {
        var t0A = Traded(1, 1, moved: false, out int g, out int h);
        var t0B = Traded(1, 1, moved: true, out _, out _);
        Assert.NotEqual(g, h);
        var common = new HashSet<int>(t0A); common.IntersectWith(t0B);
        Assert.True(common.Count >= 8, $"N=1 で両方の盤面で成約する買い手が少ない（{common.Count}・財 {g} と {h}）＝盤面の前提の破れ");
        int nonEmpty = 0;
        for (int q = 1; q <= N; q++)
        {
            var a = Traded(N, q, moved: false, out _, out _); a.IntersectWith(common);
            var b = Traded(N, q, moved: true, out _, out _); b.IntersectWith(common);
            Assert.True(a.SetEquals(b), $"四半期 {q}：財 {g} の番の買い手 [{string.Join(",", a.Order())}] と、同じ名で番号 {h} に置いた財の番の買い手 [{string.Join(",", b.Order())}] が違う");
            if (a.Count > 0) nonEmpty++;
        }
        Assert.True(nonEmpty >= 2, $"番が {nonEmpty} つの四半期にしか来ない＝比べが空に近い");
    }
}
