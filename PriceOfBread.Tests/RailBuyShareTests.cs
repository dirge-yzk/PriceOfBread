using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 鉄道の国内の買い（Transport.BuyRail）の分け方の機構の試験（B83・B181）。州の並びの順に依らない・自州の在庫は自州が先・足りない在庫は注文の比で分ける・安い州が尽きたら次に安い州へ進む。
/// 盤面は試験の中で置く：単独の仏・世界は機関車を発見済み・線路 0・線路の財と機関車の在庫 0・値段 1・貯蓄 0・船の容量 1e18（船の枝は買わない）・燃料 0。
/// 期待は盤に置いた数（在庫・欲しい量・値段・距離と地形の表）から手で組む。欲しい量は、買い手の州の全てに在庫を 1e7 ずつ置いた対照の盤から読む。
/// </summary>
public class RailBuyShareTests
{
    private const double Tol = 1e-9;

    private static bool HasCoord(Region r) { var cc = Climate.CityCoord(r.Name); return cc.Lat != 0 || cc.Lon != 0; }
    private static double Km(Region a, Region b)
    {
        var ca = Climate.CityCoord(a.Name); var cb = Climate.CityCoord(b.Name);
        return PathGraph.LandDistanceKm(ca.Lat, ca.Lon, cb.Lat, cb.Lon);
    }
    private static double HorseK(Coefficients c, Region x)
    {
        int ti = (int)x.Terrain;
        double h = ti < c.TerrainHorseCost.Length ? c.TerrainHorseCost[ti] : 1.0;
        if (x.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) h = c.TerrainWaterMajorCost;
        else if (x.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0) h = c.TerrainWaterMinorCost;
        return h * c.LandSeaCostRatio;
    }
    /// <summary>線路 0 の盤の着値（売り手の値段×(1＋運賃の率)）。</summary>
    private static double Landed(Coefficients c, Region to, Region from, double price)
        => price * (1.0 + c.FreightRatePer10Mm * (Km(to, from) * 0.5 * (HorseK(c, to) + HorseK(c, from))) / Diplomacy.DistanceNormKm);

    private static double Terr(Coefficients c, Region a)
    {
        int ti = (int)a.Terrain;
        double t = ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0;
        return t > 0 ? t : 1.0;
    }
    /// <summary>州が敷いた線路から読む、買った対の量。</summary>
    private static double Pairs(Coefficients c, Region r) => r.RailTrack * Terr(c, r) / c.TransportCapPerUnit / 2;

    /// <summary>国の州のうち、互いに陸の道でつながり、投資家が居る州（並びは国の州の並び）。</summary>
    private static (World W, Coefficients C, Region[] L) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef;
        foreach (var r in w.Regions) r.LastTradePotential = c.TransportTargetPerPop * w.TotalPopulation / System.Math.Max(1, w.Regions.Count);
        c.ShipFuelRate = 0; w.ShipCapacity = 1e18;
        w.WorldDiscovered![Discovery.LocomotiveRow] = true;
        foreach (var r in w.Regions)
        {
            foreach (int g in Goods(c)) { r.Markets[g].Stock = 0; r.Markets[g].Price = 1.0; }
            r.RailTrack = 0;
            if (r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].SetSavings(0);
        }
        var hub = w.Regions.First(r => HasCoord(r) && r.InvestorPopIndex >= 0 && r.OutputRefValue() > 0);
        var l = w.Regions.Where(r => HasCoord(r) && r.InvestorPopIndex >= 0 && r.OutputRefValue() > 0 && double.IsFinite(Km(hub, r))).ToArray();
        Assert.True(l.Length >= 4, $"前提：陸でつながる投資家の州が 4 つに足りない（{l.Length}）");
        return (w, c, l);
    }
    private static int[] Goods(Coefficients c) => [c.RailGoodId, c.LocoGoodId];
    private static void Put(Coefficients c, Region r, double rail, double loco, double price = 1.0)
    {
        r.Markets[c.RailGoodId].Stock = rail; r.Markets[c.LocoGoodId].Stock = loco;
        foreach (int g in Goods(c)) r.Markets[g].Price = price;
    }
    private static void Rich(params Region[] rs) { foreach (var r in rs) r.Pops[r.InvestorPopIndex].SetSavings(1e9); }

    /// <summary>州ごとの欲しい対の量（自州に在庫 1e7 と貯蓄 1e9 を置いた対照の盤）。</summary>
    private static readonly System.Lazy<System.Collections.Generic.Dictionary<string, double>> Want = new(() =>
    {
        var (w, c, l) = Board();
        foreach (var r in l) Put(c, r, 1e7, 1e7);
        Rich(l);
        Transport.Step(w, c);
        var d = l.ToDictionary(r => r.Name, r => Pairs(c, r));
        Assert.All(d.Values, v => Assert.True(v > 1e-6, $"前提：欲しい量 {v:R}"));
        return d;
    });

    private static double Money(World w) { double t = w.Treasury.Value; foreach (var r in w.Regions) foreach (var p in r.Pops) t += p.Savings.Value; return t; }

    /// <summary>月の歩を 1 回。番人：お金の和は動かない・国の在庫の減り＝線路になった量（2 財とも）。</summary>
    private static void Step(World w, Coefficients c)
    {
        double m0 = Money(w); var s0 = Goods(c).Select(g => w.Regions.Sum(r => r.Markets[g].Stock)).ToArray();
        Transport.Step(w, c);
        Assert.True(System.Math.Abs(Money(w) - m0) <= 1e-9 * m0, $"お金の和 {m0:R}→{Money(w):R}");
        double laid = w.Regions.Sum(r => Pairs(c, r));
        for (int k = 0; k < 2; k++)
        {
            double used = s0[k] - w.Regions.Sum(r => r.Markets[Goods(c)[k]].Stock);
            Assert.True(System.Math.Abs(used - laid) <= 1e-9 * System.Math.Max(1.0, s0[k]), $"財 {k} の在庫の減り {used:R}・線路になった対 {laid:R}");
        }
    }
    private static void Near(double expect, double actual, string what)
        => Assert.True(System.Math.Abs(actual - expect) <= Tol * System.Math.Max(1e-3, System.Math.Abs(expect)), $"{what}：{actual:R}（期待 {expect:R}）");

    [Fact]
    public void 州の並びを逆にしても_買えた量は州ごとに同じ()
    {
        System.Collections.Generic.Dictionary<string, double> Run(bool reverse)
        {
            var (w, c, l) = Board();
            double tot = Want.Value.Values.Sum();
            // 在庫は 3 つの州に散らし、和は国の欲しい量の半分より少ない（財ごとに偏りが違う）
            Put(c, l[0], 0.05 * tot, 0.20 * tot, 1.3); Put(c, l[1], 0.25 * tot, 0.02 * tot, 0.9); Put(c, l[^1], 0.10 * tot, 0.15 * tot, 1.1);
            Rich(l);
            if (reverse) w.Regions.Reverse();
            Step(w, c);
            return l.ToDictionary(r => r.Name, r => Pairs(c, r));
        }
        var a = Run(false); var b = Run(true);
        Assert.True(a.Values.Sum() > 0, "前提：誰も買っていない");
        Assert.True(a.Count(kv => kv.Value < Want.Value[kv.Key] * 0.999) >= 2, "前提：足りない州が 2 つに届かない＝取り合いが起きていない");
        foreach (var kv in a) Near(kv.Value, b[kv.Key], $"{kv.Key} の買えた対（並びを逆にした盤）");
    }

    [Fact]
    public void 足りない在庫は欲しい量の比で分ける()
    {
        var (w, c, l) = Board();
        var seller = l[^1]; var buyers = l[..^1];
        double tot = buyers.Sum(r => Want.Value[r.Name]), s = 0.4 * tot;
        Put(c, seller, s, 10 * s);
        Rich(buyers);
        Step(w, c);
        foreach (var r in buyers) Near(0.4 * Want.Value[r.Name], Pairs(c, r), $"{r.Name} の買えた対（欲しい量の 4 割）");
    }

    [Fact]
    public void 自州の在庫は自州が先に使う()
    {
        var (w, c, l) = Board();
        var first = l[0]; var last = l[^1];
        double wl = Want.Value[last.Name];
        Put(c, last, wl, wl);
        Rich(first, last);
        Step(w, c);
        Near(wl, Pairs(c, last), $"在庫を持つ {last.Name} の買えた対");
        Assert.True(Pairs(c, first) <= Tol * wl, $"並びが前の {first.Name} が先に取った（{Pairs(c, first):R}）");
    }

    [Fact]
    public void 最も安い州の在庫がわずかでも_次に安い州から欲しい量まで買う()
    {
        var (w, c, l) = Board();
        var a = l[0]; var near = l[1]; var next = l[2];
        double want = Want.Value[a.Name], few = 0.01 * want;
        Put(c, near, few, few, 1.0); Put(c, next, 100 * want, 100 * want, 50.0);
        double u1 = Landed(c, a, near, 1.0), u2 = Landed(c, a, next, 50.0);
        Assert.True(u1 < u2, $"前提：着値 {u1:R}・{u2:R}");
        Rich(a);
        var inv = a.Pops[a.InvestorPopIndex]; double pay = 2 * (few * u1 + (want - few) * u2);
        inv.SetSavings(2 * pay);
        var d0 = Goods(c).Select(g => w.Regions.Sum(r => r.Markets[g].LastDemand)).ToArray();
        double s0 = inv.Savings.Value;
        Step(w, c);
        Near(want, Pairs(c, a), $"{a.Name} の買えた対");
        Assert.True(near.Markets[c.RailGoodId].Stock <= Tol * few, $"安い州の残り {near.Markets[c.RailGoodId].Stock:R}");
        Assert.True(System.Math.Abs((s0 - inv.Savings.Value) / pay - 1) <= 0.05, $"払い {s0 - inv.Savings.Value:R}・買った量×着値 {pay:R}");   // 5%＝売り上げのうち国の配当や商人の受け取りが A の投資家へ戻る分の幅
        for (int k = 0; k < 2; k++) Near(want, w.Regions.Sum(r => r.Markets[Goods(c)[k]].LastDemand) - d0[k], $"財 {k} の国の需要の増え");
    }

    [Fact]
    public void お金が足りるなら_国の在庫と欲しい量の小さい方まで全て線路になる()
    {
        double tot = Want.Value.Values.Sum();
        foreach (var (rail, loco) in new[] { (0.7, 0.5), (0.3, 0.9), (1.5, 2.0) })   // 国の欲しい量に対する 2 財の在庫の和の比
        {
            var (w, c, l) = Board();
            int n = l.Length;
            double sum = n * (n + 1) / 2.0;
            for (int i = 0; i < n; i++) Put(c, l[i], rail * tot * (i + 1) / sum, loco * tot * (n - i) / sum, 1.0 + 0.1 * i);   // 線路の財は後ろの州・機関車は前の州に多い
            Rich(l);
            Step(w, c);
            Near(System.Math.Min(1.0, System.Math.Min(rail, loco)) * tot, l.Sum(r => Pairs(c, r)), $"線路になった対の和（線路の財 {rail}・機関車 {loco}）");
        }
    }

    /// <summary>貯蓄が縛る盤（州ごとに 3〜6 割にばらす）でも、結果は州の並びに依らない。同じ在庫で貯蓄が縛らない盤より買えた量が少ない（＝貯蓄が縛っている）事を前提で確かめる。</summary>
    [Fact]
    public void 貯蓄がばらばらに縛る盤でも_州の並びを逆にしても買えた量は同じ()
    {
        double tot = Want.Value.Values.Sum();
        System.Collections.Generic.Dictionary<string, double> Run(bool reverse, bool rich)
        {
            var (w, c, l) = Board();
            Put(c, l[0], 0.05 * tot, 0.20 * tot, 1.3); Put(c, l[1], 0.25 * tot, 0.02 * tot, 0.9); Put(c, l[^1], 0.10 * tot, 0.15 * tot, 1.1);
            if (rich) Rich(l);
            else for (int i = 0; i < l.Length; i++) l[i].Pops[l[i].InvestorPopIndex].SetSavings((0.3 + 0.1 * (i % 4)) * 2 * Want.Value[l[i].Name]);   // 値段 1 の 2 財を欲しい量だけ買う額の 3・4・5・6 割
            if (reverse) w.Regions.Reverse();
            Step(w, c);
            return l.ToDictionary(r => r.Name, r => Pairs(c, r));
        }
        var a = Run(false, false); var b = Run(true, false); var free = Run(false, true);
        Assert.True(a.Values.Sum() > 0 && a.Values.Sum() < 0.99 * free.Values.Sum(), $"前提：貯蓄が縛っていない（{a.Values.Sum():R}・縛らない盤 {free.Values.Sum():R}）");
        foreach (var kv in a) Near(kv.Value, b[kv.Key], $"{kv.Key} の買えた対（並びを逆にした盤）");
    }

    /// <summary>貯蓄は月の初めの額で読む：売り手の州の投資家は、この月の売り上げの受け取りを同じ月の線路に使わない。期待＝月の初めの貯蓄÷2 財の着値の和。</summary>
    [Fact]
    public void 売り上げの受け取りは同じ月の買いに使わない()
    {
        var (w, c, l) = Board();
        var a = l[0]; var s = l[1];   // 売り手は並びの後ろ（並びの順に買う形なら、前の州の代金を受けてから買う）
        double ws = Want.Value[s.Name], wa = Want.Value[a.Name];
        Put(c, s, 100 * (ws + wa), 100 * (ws + wa));
        var si = s.Pops[s.InvestorPopIndex];
        si.SetSavings(0.3 * ws * 2); a.Pops[a.InvestorPopIndex].SetSavings(0.5 * wa * 2 * Landed(c, a, s, 1.0));
        Step(w, c);
        Assert.True(si.Savings.Value > 1e-3 * ws, $"前提：売り手の州の投資家が売り上げを受け取っていない（{si.Savings.Value:R}）");
        Near(0.3 * ws, Pairs(c, s), $"売り手の {s.Name} の買えた対（欲しい量の 3 割）");
        Near(0.5 * wa, Pairs(c, a), $"買い手の {a.Name} の買えた対（欲しい量の 5 割）");
    }

    /// <summary>計器 trrail_s の買えた量（州ごと）の和は、国の在庫の減りに等しく、州ごとの線路の増えと合う。</summary>
    [Collection("Instruments")]
    public class Meter
    {
        [Fact]
        public void 計器の州ごとの買えた量の和は国の在庫の減りに等しい()
        {
            double tot = Want.Value.Values.Sum();
            bool saved = Instruments.On;
            try
            {
                var (w, c, l) = Board();
                Put(c, l[0], 0.1 * tot, 0.3 * tot); Put(c, l[1], 0.3 * tot, 0.05 * tot);
                Rich(l);
                var s0 = Goods(c).Select(g => w.Regions.Sum(r => r.Markets[g].Stock)).ToArray();
                foreach (var r in w.Regions) Instruments.RailOf(r).Clear();
                Instruments.On = true;
                Transport.Step(w, c);
                var used = Goods(c).Select((g, k) => s0[k] - w.Regions.Sum(r => r.Markets[g].Stock)).ToArray();
                Assert.True(used[0] > 0, "前提：誰も買っていない");
                Near(used[0], w.Regions.Sum(r => Instruments.RailOf(r).GotRail), "線路の財");
                Near(used[1], w.Regions.Sum(r => Instruments.RailOf(r).GotLoco), "機関車");
                foreach (var r in l) { var a = Instruments.RailOf(r); Near(2 * Pairs(c, r), a.GotRail + a.GotLoco, $"{r.Name} の買えた量"); Assert.Equal(0L, a.G2Viol); }
            }
            finally { Instruments.On = saved; }
        }
    }
}
