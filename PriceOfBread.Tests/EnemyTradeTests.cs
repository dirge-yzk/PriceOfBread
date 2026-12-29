using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/trade（事前の予言 D:/PoB_work/spare_1205/root1224_fx_trade.md）：戦時は敵と敵の従属国（と従属国どうし）の間で売り買いしない（台帳 A146）。同じ国の州どうし・中立国・講和の後は通る。
/// 盤面：6 国（A＝イギリス・B＝フランス・C＝スペイン・D＝ポルトガル・E＝デンマーク・F＝スウェーデン）の港の 1 州ずつ・1 財・関税 0・運べる量は余る・他の財は動かない。
/// 売り手は安い値段と厚い在庫、買い手は高い値段と空の在庫。開幕の戦争と従属は消してから、試験ごとに手で置く。</summary>
[Collection("Instruments")]
public class EnemyTradeTests
{
    internal static readonly string[] Names = ["イギリス", "フランス", "スペイン", "ポルトガル", "デンマーク", "スウェーデン"];
    internal const int A = 0, B = 1, C = 2, D = 3, E = 4, F = 5;

    internal sealed class Bd
    {
        public MultiNationSim Sim = null!; public int G; public double Wp; public Region[] Port = []; public Power[] P = [];
        public Market M(int i) => Port[i].Markets[G];
        public Diplomacy Dip => Sim.Diplomacy;
        public void War(int a, int b) => Dip.Wars.Add(new War { A = P[a], B = P[b] });
        public void Sell(int i, double mul) { var m = M(i); m.Price = mul * Wp; m.Stock = 1000; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 2000; }
        public void Buy(int i) { var m = M(i); m.Price = 8.0 * Wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; }
        public void Step(bool first = true) => Sim.Market.Step(Sim.Nations, Sim.Coef, firstClearingOfQuarter: first);
    }

    /// <summary>並び order（国の番号の順）で世界を作り、国の番号 0〜5 で引ける盤にする。</summary>
    internal static Bd Make(int[]? order = null)
    {
        order ??= [A, B, C, D, E, F];
        var sim = new MultiNationSim(order.Select(i => WorldData.ByName(Names[i])).ToArray(), seed: 1789) { DiplomacyFrozen = true };
        sim.Coef.ClearingIdleSearchQuarters = 1;
        var gd = sim.Nations[0].World.Region.Goods.First(x => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain
                                                             && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0);
        var b = new Bd { Sim = sim, G = gd.Id, Wp = sim.Market.Price[gd.Id], Port = new Region[6], P = new Power[6] };
        for (int k = 0; k < order.Length; k++)
        {
            var w = sim.Nations[k].World; int i = order[k];
            w.Tariff = 0; w.ShipCapacity = 1e9;
            b.P[i] = w.SelfPower!;
            b.Port[i] = w.Regions.First(r => r.IsPort && r.Tier != RegionTier.Colonial);
            foreach (var r in w.Regions)
            {
                r.RailTrack = 1e9; r.LastTradePotential = 0;
                foreach (var mk in r.Markets) { mk.LastDemand = 0; mk.TargetStock = 0; mk.LastProduced = 0; mk.Stock = 0; mk.LastExport = 0; mk.LastImport = 0; mk.PrevImport = 0; mk.LastShortage = 0; }
            }
        }
        foreach (var x in b.P) foreach (var y in b.P) if (x != y) b.Dip.RemoveDependency(x, y);
        b.Dip.Wars.Clear();
        ClearingScopeTests.SetCalendar(sim, 1800, 2);   // 春＝北の港（スウェーデン）が凍らない四半期
        return b;
    }

    /// <summary>売り手 s 1 国・買い手 t 1 国の盤で清算を 1 回回し、売り手の輸出を返す。</summary>
    internal static double One(int s, int t, Action<Bd>? politics, int[]? order = null)
    {
        var b = Make(order); politics?.Invoke(b);
        b.Sell(s, 0.4); b.Buy(t); b.Step();
        Assert.Equal(b.M(s).LastExport, b.M(t).LastImport, 9);
        return b.M(s).LastExport;
    }

    /// <summary>A と B が交戦・D は B の従属国・F は D の従属国・E は A の従属国・C は中立。</summary>
    internal static void Coalition(Bd b)
    {
        b.Dip.SetDependency(b.P[B], b.P[D]); b.Dip.SetDependency(b.P[D], b.P[F]); b.Dip.SetDependency(b.P[A], b.P[E]);
        b.War(A, B);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]   // 戦争の記録の両側を入れ替えても同じ
    public void 交戦の相手から買わず中立国から買う(bool swap)
    {
        var b = Make(); if (swap) b.War(B, A); else b.War(A, B);
        b.Sell(B, 0.4); b.Sell(C, 0.5); b.Buy(A); b.Step();
        Assert.Equal(0.0, b.M(B).LastExport);
        Assert.True(b.M(C).LastExport > 1.0, $"中立国から買っていない（{b.M(C).LastExport}）");
        Assert.Equal(b.M(C).LastExport, b.M(A).LastImport, 9);
    }

    [Theory]
    [InlineData(B, A)]   // 交戦の相手
    [InlineData(D, A)]   // 敵の従属国
    [InlineData(F, A)]   // 敵の従属国の従属国
    [InlineData(B, E)]   // 自国の従属国が敵から
    [InlineData(D, E)]   // 従属国どうし
    [InlineData(F, E)]
    [InlineData(A, F)]   // 逆向き
    public void 敵の組では成約が0(int seller, int buyer)
    {
        Assert.True(One(seller, buyer, null) > 1.0, "対照：平時に成約が無い");
        Assert.Equal(0.0, One(seller, buyer, Coalition));
    }

    [Fact]
    public void 飛ばした敵の売り手は次の中立の買い手に売る()
    {
        var b = Make(); b.War(A, B);
        b.Sell(B, 0.4); b.Buy(A); b.Buy(C); b.M(A).Price = 9.0 * b.Wp;   // A の行が先（買い手は値段の高い順）
        b.Step();
        Assert.Equal(0.0, b.M(A).LastImport);
        Assert.True(b.M(C).LastImport > 1.0, "中立の買い手が敵の売り手から買えていない（一覧から外れた）");
    }

    [Fact]
    public void 講和の次の四半期の最初の清算で成約が戻る()
    {
        var b = Make(); b.War(A, B); b.Sell(B, 0.4); b.Buy(A); b.Step();
        Assert.Equal(0.0, b.M(A).LastImport);
        b.Dip.Wars.Clear(); ClearingScopeTests.SetCalendar(b.Sim, 1800, 3); b.Step();
        Assert.True(b.M(A).LastImport > 1.0, "講和の後に成約が戻らない");
    }

    /// <summary>既定の探す間隔（前の月に輸入の無い、主食でない財の行は N 四半期に 1 回だけ売り手を探す）のままの盤。前の件は全ての行が毎四半期探す盤（N＝1）での性質で、
    /// 既定では最長 N 四半期で戻る。続く N 四半期に番はちょうど 1 回＝平時は 1 回・戦時は 0 回・講和の後は 1 回（番の四半期も平時と同じ）。</summary>
    [Fact]
    public void 講和の次の探す番で成約が戻る＿既定の間隔のまま()
    {
        int n = (int)new Coefficients().ClearingIdleSearchQuarters; Assert.True(n >= 2, "前提：既定で探す間隔がある");
        var b = Make(); b.Sim.Coef.ClearingIdleSearchQuarters = n; int q = 0;
        List<int> Turns()   // 続く n 四半期のうち A が B から買えた四半期の番（何番目か）
        {
            var got = new List<int>();
            for (int k = 0; k < n; k++, q++)
            {
                foreach (var i in new[] { A, B }) { var m = b.M(i); m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.LastShortage = 0; b.Port[i].LastTradePotential = b.Port[i].LastSeaHaul = 0; }
                b.Sell(B, 0.4); b.Buy(A); ClearingScopeTests.SetCalendar(b.Sim, 1800 + q / 4, 1 + q % 4); b.Step();
                if (b.M(A).LastImport > 1.0) got.Add(k);
            }
            return got;
        }
        var peace = Turns(); Assert.Single(peace);
        b.War(A, B); Assert.Empty(Turns());
        b.Dip.Wars.Clear(); Assert.Equal(peace, Turns());
    }

    [Fact]
    public void 四半期の途中の開戦は次の月の清算で効き中立国へ移る()
    {
        var b = Make(); b.Sell(B, 0.4); b.Sell(C, 0.5); b.M(C).Stock = 0; b.Buy(A); b.Step();
        Assert.True(b.M(B).LastExport > 1.0, "対照：開戦の前に B から買っていない");
        b.War(A, B);
        b.M(B).LastExport = 0; b.Sell(B, 0.4); b.Sell(C, 0.5); b.M(A).LastImport = 0; b.M(A).PrevImport = 1; b.M(A).Stock = 0;
        foreach (var r in b.Port) r.LastTradePotential = r.LastSeaHaul = 0;
        b.Step(first: false);
        Assert.Equal(0.0, b.M(B).LastExport);
        Assert.True(b.M(C).LastExport > 1.0, "中立国へ移っていない");
    }

    [Fact]
    public void 参戦していない宗主は敵の組にならない()
    {
        void Pol(Bd b) { b.Dip.SetDependency(b.P[B], b.P[D]); b.War(A, D); }
        Assert.Equal(0.0, One(D, A, Pol));
        Assert.True(One(B, A, Pol) > 1.0, "中立の宗主との荷まで止めている");
    }

    [Fact]
    public void 宗主と戦う従属国は宗主の敵から買える()
    {
        void Pol(Bd b) { b.Dip.SetDependency(b.P[B], b.P[D]); b.War(A, B); b.War(D, B); }
        Assert.True(One(D, A, Pol) > 1.0, "宗主と戦っている従属国を敵の側に数えた");
        Assert.Equal(0.0, One(B, A, Pol));
        Assert.Equal(0.0, One(B, D, Pol));
    }

    [Fact]
    public void 内戦の両側は売り買いしない()
        => Assert.Equal(0.0, One(B, A, b => b.Dip.Wars.Add(new War { A = b.P[A], B = b.P[B], CivilWarParent = b.P[A] })));

    [Fact]
    public void 国の並び順を替えても成約の有無と量が同じ()
    {
        foreach (var (s, t) in new[] { (B, A), (D, A), (F, E), (C, A), (B, F) })
        {
            double fwd = One(s, t, Coalition), rev = One(s, t, Coalition, [F, E, D, C, B, A]);
            Assert.Equal(fwd > 0, rev > 0);
            Assert.Equal(fwd, rev, 9);
        }
    }

    [Fact]
    public void 清算の前後で財の和が同じ()
    {
        var b = Make(); Coalition(b);
        b.Sell(B, 0.4); b.Sell(C, 0.5); b.Sell(D, 0.45); foreach (int t in new[] { A, E, F }) b.Buy(t);
        double Sum() => b.Sim.Nations.Sum(n => n.World.Regions.Sum(r => r.Markets[b.G].Stock));
        double s0 = Sum(); b.Step();
        Assert.True(b.M(A).LastImport > 1.0 && b.M(F).LastImport > 1.0, "対照：成約が無い");
        Assert.Equal(s0, Sum(), 6);
    }

    // ---------------------------------------------------------------- 敵の組の表 ----------------------------------------------------------------

    /// <summary>敵の組を国の名の対で返す（両方の向きがそろっている事も見る）。</summary>
    private static HashSet<(int, int)> Pairs(Bd b)
    {
        int nn = b.Sim.Nations.Count; var tab = new bool[nn * nn]; var set = new HashSet<(int, int)>();
        bool any = b.Dip.FillEnemyPairs(b.Sim.Nations, tab);
        int Ix(int k) => Array.IndexOf(b.P, b.Sim.Nations[k].World.SelfPower!);
        for (int i = 0; i < nn; i++)
            for (int j = 0; j < nn; j++)
            {
                Assert.Equal(tab[i * nn + j], tab[j * nn + i]);
                if (tab[i * nn + j] && Ix(i) < Ix(j)) set.Add((Ix(i), Ix(j)));
            }
        Assert.Equal(any, set.Count > 0);
        for (int i = 0; i < nn; i++) Assert.False(tab[i * nn + i], "自国を敵の組に数えた");
        return set;
    }

    [Fact]
    public void 敵の組の表は国の並び順に依らない()
    {
        var want = new HashSet<(int, int)> { (A, B), (A, D), (A, F), (B, E), (D, E), (E, F) };   // 手で組んだ期待
        foreach (var order in new int[][] { [A, B, C, D, E, F], [F, E, D, C, B, A], [D, A, F, C, E, B] })
        {
            var b = Make(order); Assert.Empty(Pairs(b)); Coalition(b);
            Assert.Equal(want, Pairs(b));
        }
    }

    /// <summary>3 段の従属（F→D→B→A）で、下の D と一番上の A が交戦：F の側は D・B で止まる＝F は自分の宗主 D と敵の組にならない。</summary>
    [Fact]
    public void 味方の側は戦争の両側を含まない()
    {
        var b = Make();
        b.Dip.SetDependency(b.P[A], b.P[B]); b.Dip.SetDependency(b.P[B], b.P[D]); b.Dip.SetDependency(b.P[D], b.P[F]);
        b.War(A, D);
        var p = Pairs(b);
        Assert.DoesNotContain((D, F), p);
        Assert.Contains((A, D), p); Assert.Contains((A, F), p);
    }

    /// <summary>計器は敵の組を自分で組む：敵の組の成約 0・対照（第三国との荷・敵の居る国の国内の荷・敵の組が在った清算）は正。</summary>
    [Fact]
    public void 計器の敵の組の成約は0で対照は正()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_enemy_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var b = Make(); Coalition(b); Instruments.TrClear(b.Sim);
            b.Sell(B, 0.4); b.Sell(C, 0.5); b.Buy(A); b.Buy(D);
            var r2 = b.Sim.Nations[1].World.Regions.First(r => r.IsPort && r.Tier != RegionTier.Colonial && !ReferenceEquals(r, b.Port[B]));
            var m = r2.Markets[b.G]; m.Price = 8.0 * b.Wp; m.TargetStock = 50; m.LastDemand = 500;   // B の国内の買い手
            b.Step();
            var e = Instruments.EnemyTradePeek(b.Sim.Market);
            Assert.Equal(0, e.EnemyPair); Assert.True(e.Third > 0 && e.Home > 0 && e.Clearings == 1, $"対照が空：第三国 {e.Third}・国内 {e.Home}・清算 {e.Clearings}");
            // 計器の判定そのもの：A→E（同じ側）でなく B→A の成約を渡せば、敵の組に数える
            Instruments.TradeDeal(b.Sim.Market, b.P[A].Nation!, b.P[B].Nation!, b.Port[B], b.Port[A], 1, 1, 1, 0, default, true, 0, 0, b.G);
            Assert.Equal(1, Instruments.EnemyTradePeek(b.Sim.Market).EnemyPair);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
