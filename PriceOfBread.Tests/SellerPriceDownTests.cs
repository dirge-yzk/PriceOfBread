using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Bd = PriceOfBread.Tests.SeaLandFreightTests.Bd;
using PayStop = PriceOfBread.SimCore.InternationalMarket.PayStop;

namespace PriceOfBread.Tests;

/// <summary>(2448) c393sel 先読みが量を切った成約だけ、荷が着いて値が下がる分まで売り手が単価を下げる（0 の 494・<see cref="InternationalMarket.PayDown"/>）。事前登録 measurements/m2448_20270102_prereg_sel.txt の N1〜N15・P1。
/// 盤は SeaLandFreightTests の空の盤（海と陸の 2 国）。値段は買い手の州の基準（参照×物価）の倍、量は買い手の需要 1 か月分。既定の盤は着値の倍 1.32・払いの倍 1.07（関税 7%）。
/// 期待は紙の台本 scripts/instruments/c393sel/paper_sel.py の手の数か、同じ式を試験の写しの歩み（OldGoodsWalk）で二分した値（Hand）＝エンジンの関数を呼ばない。</summary>
[Collection("Instruments")]
public class SellerPriceDownTests
{
    private const double F = 1.32, C = 1.07, Plenty = 10;
    private static List<Region> Ports(Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();
    private static double Rp(Bd b, Region r) => r.Goods.First(x => x.Id == b.G).RefPrice * r.PriceLevel;
    private static double Month(double p, double s, double q) => OldGoodsWalk.Month(p, s, q, 0);

    private static void Buyer(Bd b, Region t, double lp, double d, double have = 0, double q = 0, double target = 1)
    {
        var m = b.M(t); m.Price = lp * Rp(b, t); m.LastDemand = d; m.TargetStock = target * d; m.Stock = have * d; m.LastProduced = q * d; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 1; m.LastShortage = d;
        t.MerchantPop!.SetSavings(1e15); t.MerchantPop!.Debt = default;
    }
    /// <summary>売り手：言い値 ask（買い手の基準の倍）・残り avail・売り手の側の量＝slope×単価−own（slope が無ければ限りなし）。</summary>
    private static void Seller(Bd b, Region s, Region t, double ask, double avail, double slope = 1e9, double own = 0, double d = 1)
    {
        var m = b.M(s); double k = Rp(b, s) * b.Fx(s) / (Rp(b, t) * b.Fx(t));
        m.Price = ask * Rp(b, t) * b.Fx(t) / b.Fx(s); m.Stock = avail * d; m.TargetStock = 0; m.LastProduced = slope * d * k; m.LastDemand = own * d; m.LastExport = 0; m.LastImport = 0;
    }
    /// <summary>道の分の着値の倍が f になる距離の係数。</summary>
    private static void Factor(Bd b, Region s, Region t, double f) { b.Sim.Coef.TransportWeightMarginScale = 40.0; double f40 = b.F(s, t, false); b.Sim.Coef.TransportWeightMarginScale = 40.0 * (f - 1) / (f40 - 1); }

    /// <summary>手の数：単価 top から言い値 ask×fac まで下げる成約（紙の台本の deal と同じ）。返す値＝（単価・払い・量・上の端のままの量）。</summary>
    private static (double Unit, double Pay, double Qty, double Old) Hand(double lp, double ask, double fac, double c, Func<double, double> sell, double top, double have = 0, double q = 0, double target = 1)
    {
        double Cost(double u) => u / fac * c; double NeedOf(double u) => target + 1 / Math.Sqrt(u) - q - have; double bot = ask * fac;
        double Star(double room, double pay) { if (!(room > 0) || Month(lp, have + room, q) >= pay) return Math.Max(0, room); if (Month(lp, have, q) <= pay) return 0; double a = 0, z = room; for (int i = 0; i < 60; i++) { double m = (a + z) / 2; if (Month(lp, have + m, q) >= pay) a = m; else z = m; } return a; }
        double n1 = NeedOf(top), s1 = Star(n1, Cost(top)), old = Math.Max(0, Math.Min(s1, sell(top))); if (!(s1 < n1 && s1 < sell(top))) return (top, Cost(top), old, old);
        double room = Math.Max(0, Math.Min(NeedOf(bot), sell(bot))), s = Star(room, Cost(bot)); if (room > 0 && s < room) return (bot, Cost(bot), s, old);
        double lo = bot, hi = top; for (int i = 0; i < 80; i++) { double u = (lo + hi) / 2, x = Math.Max(0, Math.Min(NeedOf(u), sell(u))); if (Month(lp, have + x, q) >= Cost(u)) lo = u; else hi = u; }
        return (lo, Cost(lo), Math.Max(0, Math.Min(NeedOf(lo), sell(lo))), old);
    }

    private static (Bd B, Region S, Region T) One(double lp, double ask, double avail = Plenty, double d = 1000, double slope = 1e9, double own = 0)
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, 0)[0]; var t = Ports(b, 1)[0]; b.Nation(t).Tariff = C - 1;
        Factor(b, s, t, F - (C - 1)); Seller(b, s, t, ask, avail, slope, own, d); Buyer(b, t, lp, d); return (b, s, t);
    }
    private static double PayOf(Bd b, Region t) => t.MerchantPop!.Debt.Value / b.M(t).LastImport / Rp(b, t);
    private static void Near(double want, double got, double tol, string what) => Assert.True(Math.Abs(got / want - 1) <= tol, $"{what}：期待 {want}・実際 {got}");

    /// <summary>N1〜N4：売り手 1 人の 4 つの止まり方。単価と量は紙の数（探す手の許し 3% の内）。次の月末の値段は払いと同じ（幅 3.1%）。
    /// ⚠突然変異：下げる枝を消す → 4 つとも赤（括弧の今の形の量 .0834）／いつも言い値まで → N2 赤／必要を上の端で読む → N3 赤／売り手の側を上の端で読む → N4 赤。</summary>
    [Theory]
    [InlineData("N1 言い値", 6, 10, 1e9, 0, 7.92, 0.4345)]
    [InlineData("N2 残り", 2, 0.5, 1e9, 0, 7.5141, 0.5)]
    [InlineData("N3 必要", 2, 10, 1e9, 0, 5.8149, 1.4147)]
    [InlineData("N4 売り手の側", 2, 10, 0.2, 0.3, 6.1670, 0.9334)]
    public void N1_N4_荷が着いて値が下がる分まで単価が下がる(string name, double ask, double avail, double slope, double own, double unit, double qty)
    {
        var (b, s, t) = One(20, ask, avail, slope: slope, own: own); b.Step(); double q = b.M(t).LastImport / 1000, pay = PayOf(b, t), u = pay * F / C;
        var h = Hand(20, ask, F, C, x => Math.Max(0, Math.Min(slope * x - own, avail)), 20); Near(unit, h.Unit, 1e-4, name + " 紙と試験の写しの単価"); Near(qty, h.Qty, 1e-3, name + " 紙と試験の写しの量"); Near(0.0834, h.Old, 1e-3, name + " 今の形の量");
        bool atAsk = ask == 6; Near(unit, u, atAsk ? 1e-9 : 0.031, name + " 単価"); Near(qty, q, atAsk ? 0.06 : avail == 0.5 ? 1e-9 : slope < 1e9 ? 0.05 : 0.01, name + " 量");
        Near(pay, b.M(t).Price / Rp(b, t), 0.031, name + " 次の月末の値段÷払い"); Near(q * 1000, b.M(s).LastExport, 1e-12, name + " 売り手の輸出");
        if (slope < 1e9) Near(slope * u - own, q, 1e-9, name + " 売り手の側の量は下げた単価の量"); else if (avail > 1 && !atAsk) Near(1 + 1 / Math.Sqrt(u), q, 1e-9, name + " 必要の側は下げた単価の量");
        Assert.True(q * u > 1.5 * h.Old * 20, $"{name} 売り手の受け取りが増えない {q * u}・{h.Old * 20}");
    }

    /// <summary>N1b（両側）：言い値が上の端の近くなら、下げる余地が無いので今の形の量のまま（.08）。</summary>
    [Fact]
    public void N1b_言い値が上の端の近くなら荷は増えない()
    {
        var (b, _, t) = One(20, 19.9 / F); b.Step(); Near(19.9, PayOf(b, t) * F / C, 0.006, "単価"); Near(Hand(20, 19.9 / F, F, C, _ => Plenty, 20).Qty, b.M(t).LastImport / 1000, 0.06, "量");
        Assert.InRange(b.M(t).LastImport / 1000, 0.075, 0.09);
    }

    /// <summary>N5：N1 の盤に着値 10 の 2 人目。1 人目は着値 10 でなく自分の言い値まで下げ（量 .2558→.4345）、2 人目の払い 8.11 は先の値段 6.42 より高い＝買わずに閉じる。⚠〈売り手 1 人の時だけ〉の条件 → 赤。</summary>
    [Fact]
    public void N5_ほかに売り手が居ても下げる()
    {
        var b = SeaLandFreightTests.Make(); var t = Ports(b, 1)[0]; b.Nation(t).Tariff = C - 1; var by = Ports(b, 0).OrderBy(r => b.F(r, t, false)).ToList(); var s = by[^1]; var s2 = by[^2]; Factor(b, s, t, F - (C - 1)); double a2 = 10 / (b.F(s2, t, false) + C - 1);
        Assert.True(a2 * C > 1.1 * 6.42, $"盤の前提：2 人目の払い {a2 * C}"); Seller(b, s, t, 6, Plenty, d: 1000); Seller(b, s2, t, a2, Plenty, d: 1000); Buyer(b, t, 20, 1000); b.Step();
        Assert.Equal(0.0, b.M(s2).LastExport); var h = Hand(20, 6, F, C, _ => Plenty, 10); Near(0.2558, h.Old, 1e-3, "今の形の量"); Near(7.92, PayOf(b, t) * F / C, 1e-9, "単価"); Near(0.4345, b.M(t).LastImport / 1000, 0.06, "量");
    }

    /// <summary>N6：先読みが切らない行（値段 1.2・言い値 .7）は今の形とビットで同じ。期待の字は着手前のコミット 0b00d5e24 の木で同じ盤を回した写し（measurements/m2448_20270102/base_n6.txt）。⚠先読みが切ったかの判定を外す → 赤。</summary>
    [Fact]
    public void N6_先読みが切らない行は1ビットも変わらない()
    {
        var (b, _, t) = One(1.2, 0.7); b.Step(); Near(1.2, PayOf(b, t) * F / C, 1e-9, "単価"); Near(1 + 1 / Math.Sqrt(1.2), b.M(t).LastImport / 1000, 1e-9, "量");
        Assert.Equal(N6Bits, $"{b.M(t).LastImport:R} {t.MerchantPop!.Debt.Value:R} {b.M(t).Price:R}");
    }
    private const string N6Bits = "1912.8709291752768 1663.4673394822607 1.0074511097796592";

    /// <summary>N7：でたらめの行 2,000。単価は言い値と上の端の間・量は今の形の量以上・量はその単価の必要の側と売り手の側と残りを越えない。⚠今の形へ戻す守りを外す → 赤。</summary>
    [Fact]
    public void N7_下げても荷は減らず単価は言い値と上の端の間()
    {
        var rnd = new Random(2448); var cn = new Coefficients(); var k = new MarketFlow.GoodsK(cn); var ahead = new MarketFlow.Ahead(); int n = 0, tries = 0, lowered = 0, kept = 0; long cnt = 0;
        double U(double a, double z) => a * Math.Pow(z / a, rnd.NextDouble());
        while (n < 2000)
        {
            Assert.True(++tries < 200_000, $"盤が足りない {n}"); double lp = U(1.2, 80), ask = lp * U(0.02, 0.95), fac = U(1.02, 3), c = 1 + 0.3 * rnd.NextDouble(); if (ask * fac >= lp) continue;
            double top = rnd.Next(2) == 0 ? lp : ask * fac * U(1, lp / (ask * fac)), q = rnd.Next(3) == 0 ? rnd.NextDouble() : 0, have = rnd.Next(3) == 0 ? 0.5 * rnd.NextDouble() : 0, slope = U(0.01, 10), own = rnd.NextDouble() * slope * top, left = U(0.02, 10), target = U(0.3, 30);
            var m = new Market { Price = lp, LastDemand = 1, TargetStock = target, Stock = have, LastProduced = q }; var ms = new Market { LastProduced = slope, LastDemand = own };
            var row = new InternationalMarket.PayRow(m, ms, 1, 1, lp, cn.PriceElasticity, fac, c - 1, 0, 0, 0, 1, 1e12, left, double.PositiveInfinity, [], [0, 0], 0, cn); ahead.Begin(k, m, 1);
            double Sell(double u) => Math.Max(0, Math.Min(slope * u - own, left)); double need = target + Math.Pow(top, -cn.PriceElasticity); if (!(need > have) || !(Sell(top) > 1e-9)) continue;
            double s0 = ahead.StockAt(have, need, top / fac * c), old = s0 - have; if (!(s0 < need && old < Sell(top))) continue;
            var why = InternationalMarket.PayDown(row, ahead, ask * fac, top, old, ref cnt, out var low); n++; if (why == PayStop.Kept) { kept++; continue; }
            Assert.True(low.Qty >= old, $"荷が減った {old}→{low.Qty}（値段 {lp}・言い値 {ask}・{why}）"); if (!(low.Qty > 1e-12)) { Assert.True(why is PayStop.NoBuy or PayStop.Sell, $"量 0 の止まり方 {why}"); continue; }
            lowered++; Assert.InRange(low.Unit, ask * fac * (1 - 1e-12), top * (1 + 1e-12)); Assert.True(low.Qty <= Math.Min(Sell(low.Unit), target + Math.Pow(low.Unit, -cn.PriceElasticity) - have) * (1 + 1e-9) + 1e-12, "量が必要の側か売り手の側を越えた");
        }
        Assert.True(lowered >= 800, $"下げた行 {lowered}"); Assert.True(kept > 0, "今の形へ戻した行が無い盤");
    }

    /// <summary>N8 の盤：値段 12。近い売り手（言い値 8）と、着値は高いが払いの安い遠い売り手。返す値＝（近い・遠い・それぞれの着値の倍と払いの倍・言い値）。</summary>
    private static (Bd B, Region T, Region Nr, Region Fa, double Fn, double Cn, double Ff, double Cf, double AskN, double AskF) NearFar(double d = 1000)
    {
        var b = SeaLandFreightTests.Make(); var t = Ports(b, 1)[0]; var by = Ports(b, 0).OrderBy(r => b.F(r, t, false)).ToList(); var nr = by[0]; var fa = by[^1]; Factor(b, fa, t, 2.6);
        double fn = b.F(nr, t, false), ff = b.F(fa, t, false), an = 10.4 / fn, af = 11.8 / ff; Seller(b, nr, t, an, Plenty, d: d); Seller(b, fa, t, af, Plenty, d: d); Buyer(b, t, 12, d); return (b, t, nr, fa, fn, 1, ff, 1, an, af);
    }
    /// <summary>N8：近い売り手が言い値で止まった後も、その売り手を外して、払いの安い遠い売り手から買い足す。⚠言い値で止まった時に行を閉じる → 赤。紙の盤（近い F 1.298・遠い F 2.95）でも同じ手の数の写しが 0.2061 と 0.6435 になる事を先に見る。</summary>
    [Fact]
    public void N8_言い値で止まった後も払いの安い遠い売り手から買う()
    {
        var p1 = Hand(12, 8, 1.298, 1.03, _ => Plenty, 11.8); Near(0.2061, p1.Qty, 2e-3, "紙の近い方"); var p2 = Hand(12, 4, 2.95, 1.17, _ => Plenty, 12, have: p1.Qty); Near(0.6435, p2.Qty, 2e-3, "紙の遠い方");
        var x = NearFar(); x.B.Step(); var h1 = Hand(12, x.AskN, x.Fn, x.Cn, _ => Plenty, 11.8); double q1 = x.B.M(x.Nr).LastExport / 1000, q2 = x.B.M(x.Fa).LastExport / 1000; var h2 = Hand(12, x.AskF, x.Ff, x.Cf, _ => Plenty, 12, have: q1);
        Assert.True(x.AskF * 1.1 < x.AskN, $"盤の前提：遠い方の払いが安くない {x.AskN}・{x.AskF}"); Near(h1.Qty, q1, 0.12, "近い方"); Near(h2.Qty, q2, 0.12, "遠い方"); Assert.True(q2 > 0.05, $"遠い方 {q2}"); Near(x.AskF, x.B.M(x.T).Price / Rp(x.B, x.T), 0.031, "次の月末の値段＝遠い方の言い値の払い");
    }

    private static long[] Bits(Bd b)
    {
        var l = new List<long>(); void A(double v) => l.Add(BitConverter.DoubleToInt64Bits(v));
        foreach (var n in b.Sim.Nations) { A(n.World.BaseMoney.Value); A(n.World.Treasury.Value); A(n.World.CumulativeTradeFlow.Value); foreach (var r in n.World.Regions) { A(r.LastTradePotential); foreach (var m in r.Markets) { A(m.Price); A(m.Stock); A(m.LastImport); A(m.LastExport); } foreach (var p in r.Pops) { A(p.Savings.Value); A(p.Debt.Value); } } }
        return [.. l];
    }
    /// <summary>N9 の盤：売り手 3 人。近い売り手（言い値 6・残りは十分）が切られて言い値で止まり、次に払いの安い遠い売り手（残り .01 か月分）から買う。その単価は 3 人目の着値で決まる＝3 人目は売り値が高く、下界が二番目の着値を越えるので、着値の計算が後回しになっている。</summary>
    private static Bd Crowd()
    {
        var b = SeaLandFreightTests.Make(); var t = Ports(b, 1)[0]; var by = Ports(b, 0).OrderBy(r => b.F(r, t, false)).ToList(); Factor(b, by[^1], t, 2.6); double fn = b.F(by[0], t, false), land = 6 * fn * 1.005, third = land * 1.01 / fn;
        Assert.True(third < 6 * fn, $"盤の前提：3 人目の売り値 {third} が最良の着値 {6 * fn} より安くない（走査が先に終わる）"); Assert.True(third * b.F(by[1], t, false) / 2.6 < 0.95 * 6, "盤の前提：遠い売り手が 3 人目の着値のまま売り切れない"); Seller(b, by[0], t, 6, Plenty, d: 1000); Seller(b, by[^1], t, land / 2.6, 0.01, d: 1000); Seller(b, by[1], t, third, Plenty, d: 1000); Buyer(b, t, 20, 1000); return b;
    }
    /// <summary>N9：着値の計算の後回しの有り無し・計器の有り無しで、世界が 1 ビットも変わらない。⚠外した後の次の売り手を、着値の計算が済んだ者だけから選ぶ → 赤。</summary>
    [Fact]
    public void N9_後回しと計器は結果を変えない()
    {
        foreach (var make in new Func<Bd>[] { () => NearFar().B, Crowd })
        {
            var a = make(); long d0 = a.Sim.Market.DealCount; a.Step(); var want = Bits(a); Assert.True(a.Sim.Market.DealCount - d0 >= 2, "成約が 2 回に届かない盤");
            InternationalMarket.LazyFillOff = true; try { var z = make(); z.Step(); Assert.Equal(want, Bits(z)); } finally { InternationalMarket.LazyFillOff = false; }
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sel_" + Guid.NewGuid().ToString("N")); bool on = Instruments.On;
            try { Instruments.Configure(dir, "*"); var z = make(); z.Step(); Assert.Equal(want, Bits(z)); Assert.NotNull(Instruments.PdSnapshot(z.Sim.Market)); }
            finally { Instruments.Configure(null, null); Instruments.On = on; try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
        }
    }

    /// <summary>N10：切られた成約は売り手 1 人に 1 回（需要 1 と 100 万倍）。⚠切られた成約の後に売り手を外さない → 赤。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1e6)]
    public void N10_成約は売り手1人に1回(double d)
    {
        foreach (var (ask, avail, slope, own) in new[] { (6.0, 10.0, 1e9, 0.0), (2, 0.5, 1e9, 0), (2, 10, 1e9, 0), (2, 10, 0.2, 0.3) })
        { var (b, s, _) = One(20, ask, avail, d, slope, own); long n0 = b.Sim.Market.DealCount; b.Step(); Assert.Equal(1, b.Sim.Market.DealCount - n0); Assert.True(b.M(s).LastExport > 0.3 * d); }
        var x = NearFar(d); long k0 = x.B.Sim.Market.DealCount; x.B.Step(); Assert.Equal(2, x.B.Sim.Market.DealCount - k0);
    }

    /// <summary>N11：成約の材料を反復ごとに求め直しても（DealConstAlwaysStale）世界が 1 ビットも変わらない（N1〜N5・N8・N9 の盤）。</summary>
    [Fact]
    public void N11_毎回決め直しても同じ()
    {
        var boards = new Func<Bd>[] { () => One(20, 6).B, () => One(20, 2, 0.5).B, () => One(20, 2).B, () => One(20, 2, 10, 1000, 0.2, 0.3).B, () => NearFar().B, Crowd };
        foreach (var make in boards)
        {
            var a = make(); a.Step(); var z = make(); bool o = InternationalMarket.DealConstAlwaysStale; InternationalMarket.DealConstAlwaysStale = true;
            try { z.Step(); } finally { InternationalMarket.DealConstAlwaysStale = o; }
            Assert.Equal(Bits(a), Bits(z));
        }
    }

    /// <summary>N12：物価 1.7・為替 .6・関税 20%・運賃・両端の港の料金 5% ずつの盤。言い値で止まり、手形は 言い値×（1＋関税＋運賃＋港の料金 2 つ）、量は〈その払いで先の値段が止まる所〉。
    /// ⚠先読みへ渡す払いから関税か港の料金を落とす → 買い過ぎて赤。</summary>
    [Fact]
    public void N12_払いは関税と運賃と港の料金を全部込めて止まる()
    {
        var b = SeaLandFreightTests.Make(); var c = b.Sim.Coef; var s = Ports(b, 0)[0]; var t = Ports(b, 1)[0]; b.Nation(t).ExchangeRate = 0.6; t.PriceLevel = 1.7; b.Nation(t).Tariff = 0.2; c.PortFeeRate = 0.05;
        c.FreightRatePer10Mm = 0.1 * Diplomacy.DistanceNormKm / InternationalMarket.RouteKm(b.Sim.Market, b.Node.IndexOf(s), b.Node.IndexOf(t), out _); foreach (var r in b.Node.Where(r => r.IsPort)) r.InvestorPopIndex = r.Pops.FindIndex(p => p.Size > 1e-9 && !ReferenceEquals(p, r.MerchantPop));
        Factor(b, s, t, 1.35); Seller(b, s, t, 5, Plenty, d: 1000); Buyer(b, t, 20, 1000); b.Step(); double pay = 5 * 1.4, q = b.M(t).LastImport / 1000; var h = Hand(20, 5, 1.55, 1.4, _ => Plenty, 20);
        Near(pay, PayOf(b, t), 1e-9, "払い"); Near(pay, h.Pay, 1e-9, "手の払い"); Near(h.Qty, q, 0.07, "量"); Near(pay, b.M(t).Price / Rp(b, t), 0.031, "次の月末の値段");
    }

    /// <summary>N12b：海が途中で尽きて陸の着値へ替わった後も、陸の払いで下げる。海の分（50）は船で量が決まる＝上の端の単価のまま。</summary>
    [Fact]
    public void N12b_海が尽きて陸へ替わった後も下げる()
    {
        var b = SeaLandFreightTests.Make(); var (s, t) = SeaLandFreightTests.SeaPairWithLand(b); Factor(b, s, t, 1.2); double fs = b.F(s, t, false), fl = b.F(s, t, true); Assert.True(fl < 4, $"盤の前提：陸の着値の倍 {fl}"); double ask = 10 / fl;
        b.Cap[t] = 50 * b.W; Seller(b, s, t, ask, Plenty, d: 1000); Buyer(b, t, 20, 1000); b.Step(); double q = b.M(t).LastImport / 1000, debt = t.MerchantPop!.Debt.Value / Rp(b, t) / 1000;
        var h = Hand(20, ask, fl, 1, _ => Plenty, 20, have: 0.05); Assert.True(h.Qty > 0.05, $"盤の前提：陸で買う量 {h.Qty}"); Near(0.05 * 20 / fs + (q - 0.05) * ask, debt, 1e-9, "手形＝海は上の端・陸は言い値"); Near(h.Qty, q - 0.05, 0.07, "陸の量");
    }

    /// <summary>N13：下げた成約でも荷は増えも消えもせず、買い手の払いは売り手・国庫・運賃・港の受け取りと同じ。4 か国の 8 四半期は、前準備の並列と逐次・計器の有り無しでビットが同じ（下げた行が在る事も数える）。</summary>
    [Fact]
    public void N13_お金と財は保存し並列でも同じ()
    {
        foreach (var make in new Func<Bd>[] { () => One(20, 6).B, () => One(20, 2).B, () => NearFar().B, Crowd })
        {
            var b = make(); double Goods() => b.Node.Sum(r => b.M(r).Stock); double Base() => b.Sim.Nations.Sum(n => n.World.BaseMoney.Value); double g0 = Goods(), m0 = Base(), x0 = b.Sim.Diplomacy.CumulativeFxResidual; b.Step();
            Assert.True(Math.Abs(Goods() - g0) <= 1e-12 * g0, "荷の和が変わった"); Assert.Equal(b.Sim.Diplomacy.CumulativeFxResidual - x0, Base() - m0, 6); Assert.Equal(b.Node.Sum(r => b.M(r).LastExport), b.Node.Sum(r => b.M(r).LastImport), 9);
        }
        var seq = World8(0, false, out _); var par = World8(1, true, out double low); Assert.True(low >= 20, $"下げた行 {low}"); Assert.Equal(seq, par);
    }
    private static List<long> World8(int prep, bool ins, out double lowered)
    {
        int mode0 = InternationalMarket.PrepMode; bool on0 = Instruments.On; string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sel_" + Guid.NewGuid().ToString("N")); lowered = 0;
        try
        {
            InternationalMarket.PrepMode = prep; Instruments.Configure(ins ? dir : null, ins ? "*" : null); if (ins) Instruments.SelectTables("paydown_s,paydownfam_s");
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン"), WorldData.ByName("ロシア")], seed: 1789) { DiplomacyFrozen = true }; var l = new List<long>();
            for (int q = 0; q < 8; q++)
            {   // 品薄の州を置く：フランスの先頭の州の需要を 30 倍
                foreach (var m in sim.Nations[1].World.Regions[0].Markets) { m.LastDemand *= 30; m.TargetStock *= 30; }
                sim.StepQuarter();
            }
            if (ins) lowered = Instruments.PdSnapshot(sim.Market)!.C.Sum(c => c[1]);
            foreach (var n in sim.Nations) { l.Add(BitConverter.DoubleToInt64Bits(n.World.TotalMoney.Value)); foreach (var r in n.World.Regions) { l.Add(BitConverter.DoubleToInt64Bits(r.SumSavings().Value)); l.Add(BitConverter.DoubleToInt64Bits(r.SumPopulation())); foreach (var m in r.Markets) { l.Add(BitConverter.DoubleToInt64Bits(m.Price)); l.Add(BitConverter.DoubleToInt64Bits(m.Stock)); } } }
            return l;
        }
        finally { InternationalMarket.PrepMode = mode0; Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0; try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }

    /// <summary>N14：需要だけが前の月の 1/80 に落ちた行（値段 21.9・需要 .077・産出 .077・目標 6.15・言い値 2）。言い値の払い 2.14 で止まり、量 3.63（今の形 0）。必要の側 6.12 までは買わない。
    /// 〈買い過ぎない〉の証しではない＝先月の需要の 47 か月分を買う事をそのまま書き留める。⚠目標を先月の需要で読む → 赤。</summary>
    [Fact]
    public void N14_需要が細った行の買いを書き留める()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, 0)[0]; var t = Ports(b, 1)[0]; b.Nation(t).Tariff = C - 1; const double d = 77; Factor(b, s, t, F - (C - 1)); Seller(b, s, t, 2, 100, d: 1000); Buyer(b, t, 21.9, d, q: 1, target: 6150 / d); b.Step();
        Near(2.14, PayOf(b, t), 1e-9, "払い"); Near(3.6311, b.M(t).LastImport / 1000, 0.07, "量"); Near(2.14, b.M(t).Price / Rp(b, t), 0.031, "次の月末の値段");
    }

    /// <summary>N15：2・3 か月目の行（覚えた売り手 1 人・ほかに払いの安い売り手 1 人）。切られた成約の後は、覚えの外へ開かずに閉じる。⚠尽きた時に全員へ開く → 赤。</summary>
    [Fact]
    public void N15_月の清算は覚えの外へ開かない()
    {
        var (b, s, t) = One(20, 6); var s2 = Ports(b, 0)[1]; double f2 = b.F(s2, t, false) + C - 1; Seller(b, s2, t, 3, Plenty, d: 1000); b.M(t).ClearPartners = [s]; long n0 = b.Sim.Market.DealCount; Assert.True(3 * f2 < 20); b.Step(first: false);
        Assert.Equal(1, b.Sim.Market.DealCount - n0); Assert.Equal(0.0, b.M(s2).LastExport); Near(0.4345, b.M(t).LastImport / 1000, 0.06, "量");
    }

    /// <summary>P1：計器の 2 表の行。N1 の盤を主食で 2 か月：1 か月目は値段 4（次の値段が基準の 3 倍に届かない＝深い飢饉でない）、2 か月目は値段 20。今の形の量・新しい量・止まり方・不足・深い飢饉からの月を手の数で見る。⚠今の形の量に下げた後の量を書く → 赤。</summary>
    [Fact]
    public void P1_計器は今の形と新しい形の量を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sel_" + Guid.NewGuid().ToString("N")); bool on = Instruments.On;
        try
        {
            var b = SeaLandFreightTests.Make(); var gd = b.Sim.Nations[1].World.Region.Goods.First(g => g.Tier == GoodTier.Staple && !g.NonTradeable && !g.IsColonial); b.G = gd.Id; b.W = Catalog.TransportWeight(gd.Id); b.Unit = b.Sim.Market.Price[gd.Id];
            var s = Ports(b, 0)[0]; var t = Ports(b, 1)[0]; b.Sim.Coef.CornLawImportPenalty = 0; b.Nation(t).Tariff = C - 1; Factor(b, s, t, F - (C - 1)); Instruments.Configure(dir, "*"); Instruments.SelectTables("paydown_s,paydownfam_s");
            Seller(b, s, t, 1.5, Plenty, d: 1000); Buyer(b, t, 4, 1000); b.Step(); Assert.True(b.M(t).Price / Rp(b, t) < 3, "盤の前提：1 か月目が深い飢饉"); var h1 = Hand(4, 1.5, F, C, _ => Plenty, 4); double q1 = b.M(t).LastImport, debt1 = t.MerchantPop!.Debt.Value;
            Seller(b, s, t, 6, Plenty, d: 1000); Buyer(b, t, 20, 1000); b.Step(); var p = Instruments.PdSnapshot(b.Sim.Market)!; var c = p.C[0]; var h2 = Hand(20, 6, F, C, _ => Plenty, 20);
            Assert.Equal(2.0, c[0]); Assert.Equal(2.0, c[1]); Near((h1.Old + h2.Old) * 1000 * Catalog.RefPrices[b.G], c[4], 0.12, "今の形の荷"); Near((q1 + b.M(t).LastImport) * Catalog.RefPrices[b.G], c[5], 1e-9, "新しい形の荷"); Assert.Equal(0.0, p.C[1][0] + p.C[2][0] + p.C[3][0]); Assert.Equal(1.0, p.DeepMonths);
            Assert.Equal(2, p.Hist[0].Sum(x => x.Value)); Assert.All(p.Hist[0], x => Assert.InRange(x.Key, -4, 3)); Assert.Equal(0.0, c[16]);
            Assert.Equal(2, p.Out.Count); Assert.Equal([-1, 0], p.Out.Select(x => x.From)); var r = p.Out[1].R; Assert.Equal((int)PayStop.Ask, r.Stop); Assert.Equal(1000.0, r.Short); Near(h2.Old * 1000, r.OldQ, 0.12, "行の今の形の量"); Near(b.M(t).LastImport, r.NewQ, 1e-9, "行の新しい量"); Assert.True(r.One);
            Near((debt1 + t.MerchantPop!.Debt.Value) / C / Rp(b, t) * Catalog.RefPrices[b.G], c[7], 1e-9, "受け取り");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on; try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }

    /// <summary>計器を付けて盤を 1 か月進め、（畳み・世界のビット）を返す。</summary>
    private static (Instruments.PdAcc? Acc, long[] World) Watched(Bd b, Action<Bd>? before = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sel_" + Guid.NewGuid().ToString("N")); bool on = Instruments.On;
        try { Instruments.Configure(dir, "*"); Instruments.SelectTables("paydown_s,paydownfam_s"); before?.Invoke(b); b.Step(); return (Instruments.PdSnapshot(b.Sim.Market), Bits(b)); }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on; try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }

    /// <summary>P2：開幕の前の助走（暦と政治を止めた月）の行は表に入らない。月の番号 0 は開幕の月。⚠助走を除く判定を外す → 赤。</summary>
    [Fact]
    public void P2_助走の月は表に入らない()
    {
        var (b, s, t) = One(20, 6); foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = true; long d0 = b.Sim.Market.DealCount;
        var w = Watched(b); Assert.Equal(1, b.Sim.Market.DealCount - d0); Assert.Null(w.Acc);
        foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = false; Seller(b, s, t, 6, Plenty, d: 1000); Buyer(b, t, 20, 1000);
        var g = Watched(b).Acc!; Assert.Equal(1.0, g.C.Sum(c => c[0])); Assert.Equal(1, g.Month);
    }

    /// <summary>P3：言い値でも買えない売り手で行を閉じる近道の漏れを数える（閉じ方は設計どおりのまま・崖を書き留める）。値段 12・近い売り手（着値 10.4）と、着値は高いが払いの安い遠い売り手。
    /// 在庫を、買う前の先の値段が近い売り手の言い値の 1.06 倍になる所へ置けば、近い方から買った後に遠い方からも買う。.95 倍の所なら、そこで閉じて遠い方から買わず、表は〈安い売り手が残っていた行 1・買えた量〉を書く。⚠残った売り手の数えを外す → 赤。</summary>
    [Theory]
    [InlineData(1.06, false)]
    [InlineData(0.95, true)]
    public void P3_買えずに閉じた行に安い売り手が残っていたかを数える(double k, bool shut)
    {
        (Bd B, Region T, Region Nr, Region Fa, double Fn, double Cn, double Ff, double Cf, double AskN, double AskF) Board(out double have)
        {
            var x = NearFar(); double lo = 0, hi = 3; for (int i = 0; i < 60; i++) { double h = (lo + hi) / 2; if (Month(12, h, 0) >= k * x.AskN) lo = h; else hi = h; }
            have = lo; x.B.M(x.T).Stock = lo * 1000; return x;
        }
        var a = Board(out double have); a.B.Step(); var x = Board(out _); var (acc, world) = Watched(x.B); Assert.Equal(Bits(a.B), world);
        double near = x.B.M(x.Nr).LastExport, far = x.B.M(x.Fa).LastExport, rf = Catalog.RefPrices[x.B.G]; var c = acc!.C[3]; Assert.Equal(1.0, c[0]);
        if (!shut) { Assert.True(near > 0 && far > 50, $"近い {near}・遠い {far}"); Assert.Equal(0.0, c[21]); return; }
        Assert.Equal(0.0, near + far); Assert.Equal(1.0, c[20]); Assert.Equal(1.0, c[21]); Near(Hand(12, x.AskF, x.Ff, x.Cf, _ => Plenty, 12, have: have).Qty * 1000 * rf, c[22], 0.12, "安い売り手から買えた量");
    }

    /// <summary>P4：先月の需要の 2 か月分を超えた行の荷と、目標が先月の需要の 2 倍を超える行。N14 の盤（目標 80 か月分）は両方 1、N1 の盤（目標 1 か月分・量 .43）は両方 0。⚠目標の比べを外す → 赤。</summary>
    [Fact]
    public void P4_二か月分を超えた荷と高い目標を分けて数える()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, 0)[0]; var t = Ports(b, 1)[0]; b.Nation(t).Tariff = C - 1; Factor(b, s, t, F - (C - 1)); Seller(b, s, t, 2, 100, d: 1000); Buyer(b, t, 21.9, 77, q: 1, target: 6150 / 77.0);
        var acc = Watched(b).Acc!; var c = acc.C[1]; double rf = Catalog.RefPrices[b.G]; Near(b.M(t).LastImport * rf, c[17], 1e-9, "超えた行の荷"); Assert.Equal(1.0, c[18]); Assert.Equal(1.0, c[19]); Near(b.M(t).LastImport * rf, acc.CrossRef, 1e-9, "国をまたぐ荷");
        var n1 = Watched(One(20, 6).B).Acc!.C[1]; Assert.Equal(1.0, n1[0]); Assert.Equal(0.0, n1[17] + n1[18] + n1[19] + n1[20]);
    }
}
