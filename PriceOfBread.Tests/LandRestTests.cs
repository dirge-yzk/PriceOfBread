using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Bd = PriceOfBread.Tests.SeaLandFreightTests.Bd;

namespace PriceOfBread.Tests;

/// <summary>(2425) c387lr 陸の荷の残り（0 の 477 の ①②④）。事前登録 measurements/m2425_20270101_prereg_lr.txt の門。期待は手の数（scripts/instruments/c387lr/paper_lr.py）で、エンジンの関数から作らない。
/// L＝陸へ替えた荷を欲しい量と予算から 2 度引かない・T＝港の氷が解けた四半期に休眠の行を起こす（T5＝(2432) 2 四半期続けて凍る港）・R＝海の危険と主食の封鎖は海の道の着値だけに掛かる・G＝多国の世界。盤は SeaLandFreightTests の物（着値＝売り値×(1＋重さの率×距離)）。
/// 枝 fx/shipbuy5：海の残りは州ごとでなく国の船（両端のどちらの国の船でも運ぶ）。盤の海の置き方を国の船へ直した。〈買い手の側だけ海が開いている〉は国をまたがない荷に無い＝L2 は消し、L7 は成約の途中で国の船が尽きる盤にした。海の荷の潜在量はどの四半期も 1 倍（休眠の倍は陸だけ）＝T は内陸の陸の脚で倍を見る。</summary>
[Collection("Instruments")]
public class LandRestTests
{
    private const int First = 0, Fr = 1;

    private static void Eq(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want}・実際 {got}");
    private static long Bits(double v) => BitConverter.DoubleToInt64Bits(v);
    private static List<Region> Ports(Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && XY(r)).ToList();
    private static bool XY(Region r) { var c = Climate.CityCoord(r.Name); return c.Lat != 0 || c.Lon != 0; }
    private static double Road(Region a, Region b) { var x = Climate.CityCoord(a.Name); var y = Climate.CityCoord(b.Name); return PathGraph.LandDistanceKm(x.Lat, x.Lon, y.Lat, y.Lon); }
    private static bool ByLand(Bd b, Region s, Region t) { InternationalMarket.RouteKm(b.Sim.Market, b.Node.IndexOf(s), b.Node.IndexOf(t), out bool land); return land; }

    // ───────── L 陸へ替えた荷を 2 度引かない ─────────

    /// <summary>海の道が選ばれ、陸でもつながるフランスの港の 3 州（甲・乙→買い手）。</summary>
    private static (Bd B, Region S1, Region S2, Region T) Three()
    {
        var b = SeaLandFreightTests.Make(); var ps = Ports(b, Fr);
        foreach (var t in ps)
        {
            var ok = ps.Where(s => !ReferenceEquals(s, t) && !ByLand(b, s, t) && double.IsFinite(Road(s, t))).ToList();
            if (ok.Count >= 2) return (b, ok[0], ok[1], t);
        }
        throw new Xunit.Sdk.XunitException("盤の前提：海の方が安く陸でもつながる 2 人の売り手が無い");
    }
    /// <summary>甲の海の着値 sea1、乙の海の着値は甲の陸の着値の 1.1 倍（甲の荷が着いた後に初めて控えられる）。買い手の値段は乙の陸の着値の 1.05 倍。戻り値＝甲の陸の着値と買い手の値段。</summary>
    private static (double Land1, double Lp) Sellers(Bd b, Region s1, Region s2, Region t, double q1, double q2, double want)
    {
        double land1 = 1.2 * b.F(s1, t, true) / b.F(s1, t, false), sea2 = 1.1 * land1, land2 = sea2 * b.F(s2, t, true) / b.F(s2, t, false), lp = 1.05 * land2;
        Assert.True(land1 > 1.2 * 1.001 && land2 > sea2 * 1.001, "盤の前提：陸の着値が海より高い");
        b.Sell(s1, t, 1.2, q1, false); b.Sell(s2, t, sea2, q2, false); b.Buy(t, lp, want); return (land1, lp);
    }

    [Fact]
    public void L1_陸へ替えて着いた荷は欲しい量から1度だけ引く()
    {
        var (b, s1, s2, t) = Three(); b.Ships(t, 0);
        Sellers(b, s1, s2, t, 50, 50, 100); b.Step();
        Eq(50, b.M(s1).LastExport, "甲の陸の成約"); Eq(50, b.M(s2).LastExport, "乙の陸の成約"); Assert.Equal(0.0, t.LastPortThroughput);
        Eq(50, b.SeaPot(s1), "甲の海の潜在量"); Eq(50, b.SeaPot(s2), "乙の海の潜在量（甲の荷が着いた後に控えた荷）"); Eq(100, b.SeaPot(t), "買い手の海の潜在量");
        Eq(100, b.LandPot(t), "買い手の陸の潜在量");
    }

    [Fact]
    public void L3_陸でつながらない盤の通らなかった量は欲しい量まで()
    {
        var b = SeaLandFreightTests.Make(); var uk = Ports(b, First); var t = Ports(b, Fr)[0]; b.Ships(t, 0); b.Ships(uk[0], 0);
        b.Sell(uk[0], t, 1.2, 50, false); b.Sell(uk[1], t, 1.65, 50, false); b.Buy(t, 3.0, 100); b.Step();
        Eq(0, b.M(t).LastImport, "成約"); Eq(50, b.SeaPot(uk[0]), "甲"); Eq(50, b.SeaPot(uk[1]), "乙"); Eq(100, b.SeaPot(t), "買い手");
    }

    [Fact]
    public void L4_初めから陸が安い荷は今までどおり欲しい量から引く()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, First)[0]; var t = Ports(b, Fr)[0];
        var l = b.Sim.Nations[Fr].World.Regions.First(r => !r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && XY(r)); l.NearestPortName = l.TransitPortName = l.TransitPort2Name = ""; b.Step();
        b.Ships(s, 0); b.Ships(t, 0); b.Sell(l, t, 1.1, 50, true); b.Sell(s, t, 1.65, 100, false); b.Buy(t, 3.0, 80); b.Step();
        Eq(50, b.M(l).LastExport, "陸の成約"); Eq(30, b.SeaPot(s), "海の売り手（欲しい 80−陸で着いた 50）"); Eq(30, b.SeaPot(t), "買い手");
    }

    /// <summary>予算は甲の売り値の 100 単位分。甲 50 を陸の値段で払った後も、海で欲しかった量の予算は 100−50＝50 単位分（甲の売り値で）残っていたと数える。</summary>
    [Fact]
    public void L5_陸の荷の払いは予算からも1度だけ引く()
    {
        var (b, s1, s2, t) = Three(); double k = 0.1 / Math.Max(b.F(s1, t, true) - 1, b.F(s2, t, true) - 1); b.Sim.Coef.TransportWeightMarginScale *= k;   // 陸の着値の倍を 1.1 までに縮める＝甲の 50 が予算の内に入る
        b.Ships(t, 0); Sellers(b, s1, s2, t, 50, 1e5, 1e4);
        double p1 = b.M(s1).Price * b.Fx(s1) / b.Fx(t), p2 = b.M(s2).Price * b.Fx(s2) / b.Fx(t); var m = t.MerchantPop!;
        m.SetSavings(100 * p1); m.Debt = new MoneyStock(1e12 * p1);   // 返し残しのある商人＝予算は貯蓄で払えた分
        b.Step();
        Eq(50, b.M(s1).LastExport, "甲の陸の成約"); Assert.True(b.M(s2).LastExport > 1 && b.M(t).LastImport < 100, $"盤の前提：予算が乙の陸の荷を切る {b.M(s2).LastExport}");
        double q2 = 50 * p1 / p2; Eq(50, b.SeaPot(s1), "甲の海の潜在量"); Eq(q2, b.SeaPot(s2), "乙の海の潜在量（残りの予算÷乙の売り値）"); Eq(50 + q2, b.SeaPot(t), "買い手の海の潜在量");
    }

    [Fact]
    public void L6_海で通った荷は欲しい量から引いたまま()
    {
        var (b, s1, _, t) = Three(); b.Only(t, 4 * b.W); double k = b.F(s1, t, true) / b.F(s1, t, false);
        b.Sell(s1, t, 1.2, 100, false); b.Buy(t, 1.2 * k * 1.5, 10); b.Step();
        Eq(10, b.M(s1).LastExport, "成約（海 4・陸 6）"); Eq(6, b.LandPot(t), "陸の荷"); Eq(10, b.SeaPot(s1), "売り手の海の潜在量"); Eq(10, b.SeaPot(t), "買い手の海の潜在量");
    }

    /// <summary>国の船が運べるのは 20 単位。甲（在庫 30）の 20 が海で着いて船が尽き、甲の残り 10 と乙の 70 が陸で着く。海で運びたかった荷＝通った 20＋通らない甲 10＋乙 70（甲の陸の 10 をもう 1 度引かない）。</summary>
    [Fact]
    public void L7_成約の途中で国の船が尽きて陸へ替わった荷も欲しい量から1度だけ引く()
    {
        var (b, s1, s2, t) = Three(); b.Only(t, 20 * b.W); Sellers(b, s1, s2, t, 30, 100, 100); b.Step();
        Eq(30, b.M(s1).LastExport, "甲（海 20・陸 10）"); Eq(70, b.M(s2).LastExport, "乙（陸）"); Eq(80, b.LandPot(t), "買い手の陸の荷");
        Eq(30, b.SeaPot(s1), "甲の海の潜在量（通った 20＋通らない 10）"); Eq(70, b.SeaPot(s2), "乙の海の潜在量"); Eq(100, b.SeaPot(t), "買い手の海の潜在量");
    }

    // ───────── T 氷が解けた四半期の起こし ─────────

    private static uint Fnv(string s) { uint h = 2166136261u; foreach (char ch in s) h = (h ^ ch) * 16777619u; return h; }
    /// <summary>休眠の番（設計の式を試験が自分で書く）：州の名と財の名の鍵から決まる位相が、四半期の通し番号と合う。</summary>
    private static bool InTurn(string region, int g, int year, int quarter)
    {
        uint h = Fnv(region) ^ (Fnv(Catalog.Goods[g].Name) * 0x9E3779B1u); h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12;
        return (h + (uint)(year * 4 + quarter - 1)) % 4u == 0;
    }
    private static void Aim(Bd b, int g) { b.G = g; b.W = Catalog.TransportWeight(g); b.Unit = b.Sim.Market.Price[g]; }
    private static List<int> Goods(Bd b) => b.Sim.Nations[0].World.Region.Goods.Where(x => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain
        && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0).Select(x => x.Id).ToList();
    /// <summary>眠っていた行（前の輸入 0・不足 0）が 10 単位を欲しがる盤。海の着値は通り陸の着値は通らない。道の表は凍らない四半期の物を読む。</summary>
    private static void Asleep(Bd b, Region s, Region t)
    {
        foreach (var r in b.Node) { r.LastTradePotential = 0; foreach (var m0 in r.Markets) { m0.Stock = 0; m0.TargetStock = 0; m0.LastDemand = 0; m0.LastProduced = 0; m0.LastExport = 0; m0.LastImport = 0; m0.PrevImport = 0; m0.LastShortage = 0; } }
        double sea = b.F(s, t, false), rd = Road(s, t), land = double.IsFinite(rd) ? 1.0 + b.Sim.Coef.TransportWeightMarginScale * b.W / Catalog.RefPrices[b.G] * rd * 12 / 10_000.0 : 4 * sea;
        var ms = b.M(s); ms.Price = b.Unit / b.Fx(s); ms.Stock = 1e9; ms.LastProduced = 1e15; ms.TargetStock = 0;
        var mt = b.M(t); mt.Price = Math.Min(1.5 * sea, (sea + land) / 2) * b.Unit / b.Fx(t); mt.TargetStock = 10; mt.LastDemand = 1e-13;
    }
    /// <summary>（買い手・財・年・四半期）の最初の清算の輸入と海の潜在量。買い手の港は前の四半期の清算も通る。</summary>
    private static (double Import, double Pot, double Land) Quarter(string first, string buyer, int g, int year, int quarter)
    {
        var b = SeaLandFreightTests.Make(1e12, first); var t = b.Node.First(r => r.Name == buyer); var s = Ports(b, Fr).First(r => r.Name != buyer);
        b.Sim.Coef.ClearingIdleSearchQuarters = 4; Aim(b, g); Asleep(b, s, t);
        foreach (var r in b.Node) r.LastTradeThrottle = 1;
        int py = quarter == 1 ? year - 1 : year, pq = quarter == 1 ? 4 : quarter - 1;
        double want = b.M(t).TargetStock; b.M(t).TargetStock = 0; ClearingScopeTests.SetCalendar(b.Sim, py, pq); b.Step();   // 前の四半期（欲しい量 0）
        Assert.Equal(1.0, t.LastTradeThrottle); b.M(t).TargetStock = want; b.M(t).PrevImport = 0;
        ClearingScopeTests.SetCalendar(b.Sim, year, quarter); b.Step();
        return (b.M(t).LastImport, b.SeaPot(t), b.LandPot(t));
    }
    /// <summary>冬（第 1 四半期）に凍るロシアの州（港か、港へ陸で出る内陸）で、フランスの港から海の道が選ばれる物。</summary>
    private static List<Region> IceBuyers(bool port)
    {
        var b = SeaLandFreightTests.Make(1e12, "ロシア"); var s = Ports(b, Fr)[0]; ClearingScopeTests.SetCalendar(b.Sim, 1801, 1); b.Step();
        var ice = b.Sim.Nations[First].World.Regions.Where(r => r.LastPortFrozen && r.IsPort == port && r.MerchantPop is not null && XY(r)).ToList();
        ClearingScopeTests.SetCalendar(b.Sim, 1801, 2); b.Step(); Assert.All(ice, r => Assert.False(r.LastPortFrozen, r.Name));
        return ice.Where(r => !ByLand(b, s, r)).ToList();
    }
    private static (int Off, int On) Turns(string buyer, int year, int quarter)
    {
        var gs = Goods(SeaLandFreightTests.Make(1e12, "ロシア")); return (gs.First(g => !InTurn(buyer, g, year, quarter)), gs.First(g => InTurn(buyer, g, year, quarter)));
    }

    [Fact]
    public void T1T2_港の氷が解けた四半期は番でない行も探し_潜在量の倍は1()
    {
        var ps = IceBuyers(port: true); Assert.True(ps.Count >= 2, $"盤の前提：凍る港の州 {ps.Count}");
        foreach (var r in ps.Take(3))
        {
            var (off, on) = Turns(r.Name, 1801, 2);
            var a = Quarter("ロシア", r.Name, off, 1801, 2); Eq(10, a.Import, $"{r.Name}・番でない財の春の海の成約"); Eq(10, a.Pot, $"{r.Name}・番でない財の海の潜在量");
            var c = Quarter("ロシア", r.Name, on, 1801, 2); Eq(10, c.Import, $"{r.Name}・番の財の春の海の成約"); Eq(10, c.Pot, $"{r.Name}・番の財の海の潜在量（4 倍でない）");
        }
    }

    [Fact]
    public void T3_凍る港を使う内陸の州の行も起きる()
    {
        var inl = IceBuyers(port: false); Assert.True(inl.Count >= 1, "盤の前提：凍る港を使う内陸の州が無い");
        foreach (var r in inl.Take(2))
        {
            var (off, on) = Turns(r.Name, 1801, 2); var a = Quarter("ロシア", r.Name, off, 1801, 2); var c = Quarter("ロシア", r.Name, on, 1801, 2);
            Eq(10, a.Import, $"{r.Name}・番でない財の春の成約"); Eq(10, a.Land, $"{r.Name}・番でない財の陸の脚"); Eq(10, c.Land, $"{r.Name}・番の財の春の陸の脚（4 倍でない）");
            var s = Quarter("ロシア", r.Name, Turns(r.Name, 1801, 3).On, 1801, 3); Eq(10, s.Import, $"{r.Name}・夏の番の成約"); Eq(40, s.Land, $"{r.Name}・夏の番の財の陸の脚（4 倍）"); Eq(10, s.Pot, $"{r.Name}・夏の番の財の海の潜在量");
        }
    }

    [Fact]
    public void T4_氷の解けた四半期の外では番でない行は起きず番の行は起きる()
    {
        string ice = IceBuyers(port: true)[0].Name; var (off, on) = Turns(ice, 1801, 3);
        Eq(0, Quarter("ロシア", ice, off, 1801, 3).Import, "夏の番でない行"); var c = Quarter("ロシア", ice, on, 1801, 3); Eq(10, c.Import, "夏の番の行"); Eq(10, c.Pot, "夏の番の行の海の潜在量（海の荷は 1 倍）");
        var b = SeaLandFreightTests.Make(); string open = Ports(b, First)[0].Name; var t2 = Turns(open, 1801, 2);
        Eq(0, Quarter("イギリス", open, t2.Off, 1801, 2).Import, "凍らない港の春の番でない行"); Eq(10, Quarter("イギリス", open, t2.On, 1801, 2).Pot, "凍らない港の春の番の行の海の潜在量（海の荷は 1 倍）");
    }

    /// <summary>(2432) 冬が 2 四半期続く港。欲しがる値段を陸の着値より上に置く＝行が起きれば凍った四半期も陸で 10 買える（番の財が対照）。番でない財は凍っている間は起こさず、氷が解けた最初の四半期に 1 回だけ起こす。</summary>
    [Fact]
    public void T5_2四半期続けて凍る港は凍る間は起こさず解けた四半期に1回だけ起こす()
    {
        var s = Ports(SeaLandFreightTests.Make(1e12, "ロシア"), Fr)[0];
        string buyer = IceBuyers(port: true).First(r => Climate.WinterFrozenQuarters(Climate.CityCoord(r.Name).Lat, Climate.CityCoord(r.Name).Lon) == 2 && double.IsFinite(Road(s, r))).Name;
        var b = SeaLandFreightTests.Make(1e12, "ロシア"); b.Sim.Coef.ClearingIdleSearchQuarters = 4;
        var t = b.Node.First(r => r.Name == buyer); var from = Ports(b, Fr)[0]; var gs = Goods(b);
        ClearingScopeTests.SetCalendar(b.Sim, 1801, 3); b.Step();   // 欲しがる値段は、凍らない四半期の道の表で決めておく（凍った後の表は陸の道になる）
        var want = new Dictionary<int, double>();
        double Clear(int year, int quarter, bool turn)
        {
            int g = gs.First(x => InTurn(buyer, x, year, quarter) == turn); Aim(b, g);
            foreach (var r in b.Node) { r.LastTradePotential = 0; foreach (var m0 in r.Markets) { m0.Stock = 0; m0.TargetStock = 0; m0.LastDemand = 0; m0.LastProduced = 0; m0.LastExport = 0; m0.LastImport = 0; m0.PrevImport = 0; m0.LastShortage = 0; } }
            var ms = b.M(from); ms.Price = b.Unit / b.Fx(from); ms.Stock = 1e9; ms.LastProduced = 1e15;
            var mt = b.M(t); mt.Price = want[g]; mt.TargetStock = 10; mt.LastDemand = 1e-13;
            ClearingScopeTests.SetCalendar(b.Sim, year, quarter); b.Step(); return mt.LastImport;
        }
        foreach (var (y, q, turn) in new[] { (1801, 4, false), (1801, 4, true), (1802, 1, false), (1802, 1, true), (1802, 2, false), (1802, 3, false) })
        {
            int g = gs.First(x => InTurn(buyer, x, y, q) == turn); Aim(b, g); want[g] = 1.2 * b.F(from, t, true) * b.Unit / b.Fx(t);
        }
        foreach (var r in b.Node) r.LastTradeThrottle = 1;
        foreach (var (y, q) in new[] { (1801, 4), (1802, 1) })
        {
            Eq(0, Clear(y, q, turn: false), $"{buyer}・凍る {y} 年第 {q} 四半期の番でない財"); Assert.True(t.LastPortFrozen, $"盤の前提：{y}-{q} に凍る");
            Eq(10, Clear(y, q, turn: true), $"対照：{y} 年第 {q} 四半期の番の財は陸で買える"); Eq(0, t.LastPortThroughput, "海の荷は無い");
        }
        Eq(10, Clear(1802, 2, turn: false), "解けた最初の四半期の番でない財"); Assert.False(t.LastPortFrozen); Assert.True(t.LastPortThroughput > 0, "海で着く");
        Eq(0, Clear(1802, 3, turn: false), "その次の四半期の番でない財");
    }

    // ───────── R 海の危険は海の道だけ ─────────

    /// <summary>イギリスの艦が全ての海盆に居て、フランスは艦を持たない戦争（どの海盆でも敵対 1）。売り買いはフランスの国の中＝敵の組ではない。</summary>
    private static void Hostile(MultiNationSim sim, int foe, int own)
    {
        var e = sim.Nations[foe].World.SelfPower!; var o = sim.Nations[own].World.SelfPower!;
        foreach (var p in new[] { e, o }) { p._fleetDriven = false; p.NavySkillMul = 1; Array.Fill(p.BasinPresence, ReferenceEquals(p, e) ? 1.0 : 0.0); }
        e.Military = 10; e.NavalShare = new Share(1.0);
        if (!sim.Diplomacy.Wars.Any(w => (w.A == e && w.B == o) || (w.A == o && w.B == e))) sim.Diplomacy.Wars.Add(new War { A = e, B = o });
    }
    private static int Staple(Bd b) => b.Sim.Nations[0].World.Region.Goods.First(x => x.Tier == GoodTier.Staple && !x.NonTradeable && !x.IsColonial).Id;
    /// <summary>1 人の売り手から 10 単位を買う盤。戻り値＝着値の倍（買い手の値段÷1 単位の払い）・払いのビット・港の取扱高・売り手の海の潜在量。陸の着値の倍を landF に縮める。</summary>
    private static (double F, long Bits, double Port, double Pot, double Haul) One(bool landPair, double lambda, bool staple, double cap, double landF = 1.5, double buyerCap = -1, int good = -1)
    {
        var b = SeaLandFreightTests.Make(); Region? s = null, t = null; var rs = b.Sim.Nations[Fr].World.Regions.Where(r => r.Tier != RegionTier.Colonial && r.MerchantPop is not null && XY(r) && (landPair || r.IsPort)).ToList();
        int Sea(Region r) { var c = Climate.CityCoord(r.IsPort ? r.Name : r.PortLink(2).Item1); return SeaGraph.NearestSeaNode(c.Lat, c.Lon); }
        foreach (var x in rs) foreach (var y in rs) if (s is null && !ReferenceEquals(x, y) && Sea(x) != Sea(y) && ByLand(b, x, y) == landPair && double.IsFinite(Road(x, y))) { s = x; t = y; }
        Assert.True(s is not null && t is not null, "盤の前提：組が無い"); if (staple) Aim(b, Staple(b)); if (good >= 0) Aim(b, good);
        var c = b.Sim.Coef; c.TransportWeightMarginScale *= (landF - 1) / (b.F(s!, t!, true) - 1); c.RiskLambda = lambda; c.BlockadeStapleBias = 0.5; Hostile(b.Sim, First, Fr);
        if (cap >= 0) b.Ships(s!, cap); if (buyerCap >= 0) b.Only(t!, buyerCap * b.W);
        b.Sell(s!, t!, 1.0, 100, landPair); b.Buy(t!, 4.0, 10); double p = b.M(s!).Price * b.Fx(s!); b.Step(); Eq(10, b.M(t!).LastImport, "成約");
        double paid = t!.MerchantPop!.Debt.Value * b.Fx(t) / b.M(t).LastImport; return (4.0 * b.Unit / paid, Bits(t.MerchantPop.Debt.Value), t.LastPortThroughput, b.SeaPot(s!), s!.LastLandHaul);
    }

    [Fact]
    public void R1_初めから陸の道の着値に海の危険と封鎖を掛けない()
    {
        foreach (bool staple in new[] { false, true })
        {
            var a = One(true, 0, staple, -1); var c = One(true, 20, staple, -1); Assert.Equal(0.0, c.Port);
            Eq(1.5, c.F, $"着値の倍（主食 {staple}）"); Assert.Equal(a.Bits, c.Bits);
        }
    }

    [Fact]
    public void R2_海が使えず陸へ替えた荷の着値に海の危険と封鎖を掛けない()
    {
        foreach (bool staple in new[] { false, true })
        {
            var a = One(false, 0, staple, 0); var c = One(false, 0.2, staple, 0); Assert.Equal(0.0, c.Port); Eq(10, c.Pot, "売り手の海の潜在量（危険を足しても海の方が安い）");
            Eq(1.5, c.F, $"着値の倍（主食 {staple}）"); Assert.Equal(a.Bits, c.Bits);
        }
    }

    /// <summary>買い手の海（4 単位）が成約の途中で尽き、残りの 6 単位が陸へ替わる盤。払い＝買い手の値段÷着値の倍 なので、1÷平均の倍＝0.4÷海の倍＋0.6÷陸の倍。陸の倍は手の数 1.5。</summary>
    [Fact]
    public void R5_成約の途中で陸へ替えた荷の着値にも海の危険と封鎖を掛けない()
    {
        foreach (bool staple in new[] { false, true })
        {
            var sea = One(false, 0.2, staple, -1); var mix = One(false, 0.2, staple, -1, buyerCap: 4);
            Assert.True(sea.Haul == 0 && mix.Haul > 0 && mix.Port > 0 && mix.Port < sea.Port, $"盤の前提：海と陸の両方で着く {mix}"); Assert.True(sea.F - One(false, 0, staple, -1).F > 1e-3, "盤の前提：海の着値に危険が乗る");
            Eq(1.5, 0.6 / (1 / mix.F - 0.4 / sea.F), $"陸の 6 単位の着値の倍（主食 {staple}）");
        }
    }

    [Fact]
    public void R3_海の道の着値には危険が掛かり主食はその1倍半()
    {
        double f0 = One(false, 0, false, -1).F, r1 = One(false, 0.2, false, -1).F - f0, r2 = One(false, 0.4, false, -1).F - f0; var sea = One(false, 0.2, false, -1);
        Assert.True(sea.Port > 0 && r1 > 1e-3, $"危険 {r1}"); Eq((1 - r1) * (1 - r1), 1 - r2, "危険の強さ 2 倍");
        double g0 = One(false, 0, true, -1).F, g1 = One(false, 0.2, true, -1).F - g0; Eq(1.5 * r1, g1, "主食");
    }

    /// <summary>危険を足した海の着値が陸の着値より高い組は、海が開いていても陸の道。海で運びたかった荷ではない＝売り手の海が 0 でも海の潜在量に立たない。</summary>
    [Fact]
    public void R4_危険を足した海より陸が安ければ初めから陸の道()
    {
        double calm = One(false, 0, false, -1).F; Assert.True(calm < 1.5, $"盤の前提：危険が無ければ海が安い {calm}");
        var open = One(false, 1000, false, -1); var shut = One(false, 1000, false, 0);
        Assert.Equal(0.0, open.Port); Eq(1.5, open.F, "海が開いている時の着値の倍（陸）"); Assert.True(open.Haul > 0, "陸の運び"); Eq(0, open.Pot, "売り手の海の潜在量");
        Assert.Equal(open.Bits, shut.Bits); Eq(0, shut.Pot, "売り手の海が 0 の時の海の潜在量");
    }

    /// <summary>海を自分で走る船（帆船）にも同じ決まり：危険が無ければ海、危険を足した海より陸が安ければ陸。陸の着値に危険は乗らない。</summary>
    [Fact]
    public void R6_自分で走る船も危険を足した海より陸が安ければ陸の道()
    {
        int ship = new Coefficients().ShipGoodIds[0]; Assert.Equal(0.0, Catalog.SeaWeight(ship));
        var calm = One(false, 0, false, -1, good: ship); var risk = One(false, 0.2, false, -1, good: ship); var war = One(false, 1000, false, -1, good: ship);
        Assert.True(calm.Port > 0 && calm.Haul == 0 && calm.F < 1.5, $"盤の前提：危険が無ければ海 {calm}"); Assert.True(risk.Port > 0 && risk.F > calm.F + 1e-3, $"海の着値に危険が乗る {risk}");
        Assert.Equal(0.0, war.Port); Assert.True(war.Haul > 0, "陸の運び"); Eq(1.5, war.F, "着値の倍（陸）");
    }

    // ───────── G 多国の世界 ─────────

    private static MultiNationSim World5(ulong seed)
    {
        string[] names = ["イギリス", "フランス", "プロイセン", "ロシア", "オーストリア", "スペイン", "ポルトガル"];
        return new MultiNationSim(names.Select(WorldData.ByName).ToArray(), seed: seed, agentFactory: _ => new UtilityAgent()) { DiplomacyFrozen = true };
    }
    /// <summary>戦争 2 つ（イギリスとフランス・スペインとロシア）で 6 四半期＝冬から春を 2 度渡る。</summary>
    private static List<long> Run(bool lazyOff, bool lbOff, string? tables)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_lr_" + Guid.NewGuid().ToString("N"));
        InternationalMarket.LazyFillOff = lazyOff; InternationalMarket.LbOffForTest = lbOff; if (tables is not null) Instruments.Configure(dir, tables);
        try
        {
            var sim = World5(1789); var d = new List<long>(); void A(double v) => d.Add(Bits(v)); double hot = 0;
            for (int q = 0; q < 6; q++)
            {
                foreach (var n in sim.Nations) if (q % 2 == 1) n.World.ShipCapacity *= 0.3;
                Hostile(sim, 0, 1); Hostile(sim, 5, 3); sim.StepQuarter(); if (tables is not null) Instruments.Quarter(sim, 1789, q);
                hot += sim.Diplomacy.BasinHostility(sim.Nations[1].World.SelfPower!).Sum() + sim.Diplomacy.BasinHostility(sim.Nations[3].World.SelfPower!).Sum();
                foreach (var n in sim.Nations) { A(n.World.Treasury.Value); A(n.World.TotalMoney.Value); foreach (var r in n.World.Regions)
                    { A(r.LastTradePotential); A(r.LastSeaHaul); A(r.LastLandPotential); A(r.LastLandHaul); A(r.LastTradeThrottle); foreach (var m in r.Markets) { A(m.Price); A(m.Stock); A(m.LastImport); A(m.LastExport); } } }
            }
            if (tables is not null) Instruments.Close(sim);
            Assert.True(hot > 1, $"対照：四半期の末にも敵の艦が居る {hot}"); return d;
        }
        finally { InternationalMarket.LazyFillOff = InternationalMarket.LbOffForTest = false; if (tables is not null) { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } } }
    }

    [Fact]
    public void G1_戦時に冬から春へ渡る世界で充填の後回しと下界と計器の有無で全ビット同じ()
    {
        var a = Run(false, false, null); Assert.Equal(a, Run(true, false, null)); Assert.Equal(a, Run(false, true, null)); Assert.Equal(a, Run(false, false, "*"));
    }

    [Fact]
    public void G2_戦時の世界で下界は着値を超えない()
    {
        long n = 0, bad = 0; InternationalMarket.LbAudit = (lb, del, _, _, _) => { n++; if (!(lb <= del)) bad++; };
        try { Run(false, false, null); } finally { InternationalMarket.LbAudit = null; }
        Assert.True(n > 100_000, $"対照：見た組 {n}"); Assert.Equal(0, bad);
    }

    [Fact]
    public void G3_戦時の春の清算の前後で財の量とお金の和が動かない()
    {
        var sim = World5(1789); sim.StepQuarter(); foreach (var n in sim.Nations) n.World.ShipCapacity *= 0.3; Hostile(sim, 0, 1); Hostile(sim, 5, 3); ClearingScopeTests.SetCalendar(sim, 1801, 2);
        double Money() => sim.Nations.Sum(n => n.World.Treasury.Value + n.World.Regions.Sum(r => r.Pops.Sum(p => p.Savings.Value - p.Debt.Value))) - sim.Diplomacy.CumulativeFxResidual;
        double[] Stock() => Enumerable.Range(0, Catalog.Goods.Length).Select(g => sim.Nations.Sum(n => n.World.Regions.Sum(r => r.Markets[g].Stock))).ToArray();
        double m0 = Money(); var s0 = Stock(); sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true); double m1 = Money(); var s1 = Stock();
        Assert.True(sim.Nations.Sum(n => n.World.Regions.Sum(r => r.Markets.Sum(m => m.LastImport))) > 1, "対照：成約が無い");
        Assert.True(Math.Abs(m1 - m0) <= 1e-9 * Math.Abs(m0), $"お金 {m0}→{m1}"); for (int g = 0; g < s0.Length; g++) Assert.True(Math.Abs(s1[g] - s0[g]) <= 1e-9 * Math.Max(1, Math.Abs(s0[g])), $"財 {g}：{s0[g]}→{s1[g]}");
    }
}
