using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>清算の買い手の先読み（(fx/overbuy)・<see cref="MarketFlow.Ahead"/>）：買う量は〈その荷が着いた後、売る月の値段が払いを割らない在庫まで〉と必要の側の小さい方。
/// 盤は SeaLandFreightTests の空の盤（海と陸の 2 国・関税も運賃も港の料金も 0）。値段は基準（参照×物価）の倍、量は需要 1 か月分で書く。着値の倍は距離の係数で、欲しい払いになるように置く。
/// 期待の量は手の数（30 日を 1 回で歩かせた式の写しの値）か、本物の歩みを二分した止まる在庫。</summary>
[Collection("Instruments")]
public class OverbuyAheadTests
{
    private const int Uk = 0, Fr = 1;
    private static List<Region> Ports(SeaLandFreightTests.Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();
    private static double Rp(SeaLandFreightTests.Bd b, Region r) => r.Goods.First(x => x.Id == b.G).RefPrice * r.PriceLevel;
    private static double Price(SeaLandFreightTests.Bd b, Region r) => b.M(r).Price / Rp(b, r);

    /// <summary>買い手の盤：値段 lp・需要 d・在庫 have・産出 q（どれも需要の倍）。</summary>
    private static void Buyer(SeaLandFreightTests.Bd b, Region t, double lp, double d, double have = 0, double q = 0)
    {
        var m = b.M(t); m.Price = lp * Rp(b, t); m.LastDemand = d; m.TargetStock = d; m.Stock = have * d; m.LastProduced = q * d; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 1; m.LastShortage = 0;
        t.MerchantPop!.SetSavings(1e12); t.MerchantPop!.Debt = default;
    }
    /// <summary>売り手の盤：売り値（買い手の州の基準の倍・買い手の通貨）と出せる量。needSide が偽なら売り手の側の量が 0（需要が大きい）。</summary>
    private static void Seller(SeaLandFreightTests.Bd b, Region s, Region t, double price, double avail, bool sells = true)
    {
        var m = b.M(s); m.Price = price * Rp(b, t) * b.Fx(t) / b.Fx(s); m.Stock = avail; m.TargetStock = 0; m.LastDemand = sells ? 0 : 1e18; m.LastProduced = sells ? 1e15 : 0; m.LastExport = 0; m.LastImport = 0;
    }
    /// <summary>着値の倍が f になる距離の係数（盤の係数 40 の時の倍 f40 から）。</summary>
    private static void Factor(SeaLandFreightTests.Bd b, Region s, Region t, double f) { b.Sim.Coef.TransportWeightMarginScale = 40.0; double f40 = b.F(s, t, false); b.Sim.Coef.TransportWeightMarginScale = 40.0 * (f - 1) / (f40 - 1); }
    private static double Pay(SeaLandFreightTests.Bd b, Region t) => t.MerchantPop!.Debt.Value / b.M(t).LastImport / Rp(b, t);

    /// <summary>1 か月後の値段（基準の倍）＝国内の値段の歩みを 30 日ぶん 1 回。(2399) 期待の側は試験の写し（OldGoodsWalk.Month）で歩く＝エンジンの歩みが壊れると、エンジンを通す本体の側と食い違って赤になる（以前は期待もエンジンを呼び、一緒に動いて緑のままになりえた）。</summary>
    private static double Next(double p, double s, double q = 0, double x = 0) => OldGoodsWalk.Month(p, s, q, x);

    /// <summary>(2399) 対照：試験の写しの歩み（Next）とエンジンの歩み（MarketFlow.GoodsStep）は、値段・在庫・産出・輸出の盤の数点で 1e-9 倍以内で同じ。⚠突然変異：MarketFlow.GoodsK の Flow を 1.2 倍にする → 赤。係数の既定（FlowAdjustSpeed）を変えても、写しが同じ既定を読んで一緒に動くので、この対照では見えない。乱数の広い盤での対照は GoodsStepTests の T16。</summary>
    [Fact]
    public void T0_期待の歩みの写しはエンジンの歩みと同じ値()
    {
        var k = new MarketFlow.GoodsK(new Coefficients()); int n = 0;
        foreach (var (p, s, q, x) in new[] { (4.0, 0.0, 0.0, 0.0), (20.0, 0.0, 0.9, 0.0), (8.0, 0.4, 0.0, 0.0), (12.0, 1.0, 0.5, 0.3), (1.0, 2.0, 0.0, 0.0), (0.4, 0.0, 1.0, 0.7), (60.0, 5.0, 0.0, 0.0) })
        {
            double eng = MarketFlow.GoodsStep(k, p, 1, q, s, x, 1, Calendar.DaysPerMonth, out _), copy = Next(p, s, q, x);
            Assert.True(Math.Abs(copy / eng - 1) <= 1e-9, $"値段 {p}・在庫 {s}・産出 {q}・輸出 {x}：写し {copy:R}・エンジン {eng:R}"); n++;
        }
        Assert.Equal(7, n);
    }
    /// <summary>本物の歩みを 50 回二分した、止まる在庫（need で払い以上なら need）。</summary>
    internal static double Star(double p, double pay, double have, double need, double q = 0, double x = 0)
    {
        if (Next(p, need, q, x) >= pay) return need; if (Next(p, have, q, x) <= pay) return have;
        double a = have, b = need; for (int i = 0; i < 50; i++) { double m = (a + b) / 2; if (Next(p, m, q, x) >= pay) a = m; else b = m; } return a;
    }
    private static double Need(double unit, double q = 0) => 1 + 1 / Math.Sqrt(unit) - q;

    /// <summary>売り手 1 人の盤。ask＝売り手の言い値（無ければ安い：0.5 か払いの半分）。〈先読みの止まる所〉を見る試験は、下げる余地の無い言い値 NearTop（払いの 0.999 倍）を置く（(2448)）。</summary>
    private static (SeaLandFreightTests.Bd B, Region S, Region T) One(double lp, double pay, double d = 1000, double have = 0, double q = 0, double ask = double.NaN)
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0];
        Factor(b, s, t, lp / pay); Seller(b, s, t, double.IsNaN(ask) ? Math.Min(0.5, pay * 0.5) : ask, 1e9); Buyer(b, t, lp, d, have, q);
        return (b, s, t);
    }

    /// <summary>T2：〈売る月の値段〉は、清算の直後に走る 1 か月分の歩（Simulation.StepGoodsPrices）が書いた市場の値段と同じ（試験の側に値段の歩みの回数を書かない）。国内の値段の刻み 30・15・0（旬と同じ）の 3 通り。
    /// 需要の目標の欄 TargetStock には古い値を置く（先読みは次の月に使われる値＝需要×1 か月で読む）。⚠突然変異：刻みを読まず 10 日を 3 回 → 赤（値段 4・在庫 0・産出 0 は 30 日の 1 回で 26.6・10 日の 3 回で 21.8）・目標に古い欄を使う → 赤。</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(15)]
    [InlineData(0)]
    public void T2_先の値段は国内の値段を1か月回した値と同じ(int span)
    {
        var grid = GoodsStepTests.Grid(); var ahead = new double[grid.Count]; int at = 0;
        var got = GoodsStepTests.OnBoard(grid, (sim, r) =>
        {
            var k = new MarketFlow.GoodsK(sim.World.Coef); var a = new MarketFlow.Ahead();
            foreach (var g in r.Goods.Where(g => g.Tier != GoodTier.Service && g.RefPrice > 0))
            {
                if (at >= grid.Count) break;
                var m = r.Markets[g.Id]; m.TargetStock = 3 * m.LastDemand + 1; double rp = g.RefPrice * r.PriceLevel;
                a.Begin(k, m, rp); ahead[at++] = a.PriceAt(m.Stock) / rp;
            }
            sim.StepGoodsPrices();
        }, c => c.PriceOnlyStepDays = span);
        Assert.Equal(grid.Count, at);
        for (int i = 0; i < grid.Count; i++) Assert.True(Math.Abs(ahead[i] / got[i] - 1) <= 1e-9, $"刻み {span}・{grid[i]}：先読み {ahead[i]:R}・本物 {got[i]:R}");
        if (span == 30) { int j = grid.FindIndex(k => k.P == 4.0 && k.S == 0 && k.Q == 0 && k.X == 0); Assert.InRange(got[j], 26.5, 26.7); }
    }

    /// <summary>T3：品薄で高い州（値段 20・在庫 0・産出 0）へ払い 17 で買う。前の式は 1.05 か月分を買い、売る月の値段は払いの 0.29 倍に崩れた。売り手の言い値が高ければ（下げる余地が無い）約 0.08 か月分で止まり、売る月の値段が払いを割らない。
    /// (2448) 売り手の言い値が安ければ、荷が着いて値が下がる分まで単価が 5.54（払い 4.71）へ下がり、その単価の必要の側 1.425 か月分が着く（紙の台本の数・許し 3%）。</summary>
    [Fact]
    public void T3_値段を崩す所まで買わない()
    {
        var (b, _, t) = One(20, 17, ask: 17 * 0.999); b.Step(); double q = b.M(t).LastImport / 1000;
        Assert.InRange(q, 0.06, 0.10); Assert.InRange(Pay(b, t), 16.97, 17.01);
        Assert.True(Price(b, t) >= 17 * 0.97, $"売る月の値段 {Price(b, t)} が払い 17 の 0.97 倍を割った");
        (b, _, t) = One(20, 17); b.Step(); Assert.InRange(Pay(b, t) / 4.7094, 0.97, 1.03); Assert.InRange(b.M(t).LastImport / 1000 / 1.4248, 0.99, 1.01); Assert.InRange(Price(b, t) / Pay(b, t), 0.97, 1.031);
    }

    /// <summary>T4：同じ高い州でも、払いが安ければ必要の側（目標＋需要×√(基準÷着値)）で止まる。売り手 2 人で着値の単価 3.45・払い 3 ＝1.54 か月分（前の式は 1.29）。</summary>
    [Fact]
    public void T4_払いが安ければ必要の側まで買う()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var s2 = Ports(b, Uk)[1]; var t = Ports(b, Fr)[0];
        Factor(b, s, t, 3.45 / 3.0); double f2 = b.F(s2, t, false);
        Seller(b, s, t, 2.9, 1e9); Seller(b, s2, t, 3.45 / f2, 1e9);   // 最良の着値 3.335・次善 3.45（次善の売り値は最良の着値より安い＝走査が打ち切る前に見つかる）
        Buyer(b, t, 20, 1000); b.Step();
        Assert.InRange(Pay(b, t), 2.999, 3.001); Assert.InRange(b.M(t).LastImport / 1000, 1.538, 1.539);
        Assert.Equal(0.0, b.M(s2).LastExport);
    }

    /// <summary>T5：普通の値段の商い（値段 1・払い 0.85・在庫 0）は細らない＝2.0 か月分（目標 1＋需要）。⚠突然変異：止める値段を払いでなく着値の単価にする → 1 か月分に落ちて赤。</summary>
    [Fact]
    public void T5_普通の値段の商いは細らない()
    {
        var (b, _, t) = One(1, 0.85); b.Step();
        Assert.InRange(Pay(b, t), 0.8499, 0.8501); Assert.InRange(b.M(t).LastImport / 1000, 1.999, 2.02);
    }

    /// <summary>T6：荷が無くても国内の産出（需要の 0.9）で売る月の値段が払いを割る（6.4＜17）なら買わない。(2448) 言い値の払いが 6.4 より安ければ、そこまで下げて買う＝買わないのは言い値でも買えない時（言い値 7 なら買わず・0.5 なら買う）。</summary>
    [Fact]
    public void T6_荷が無くても値が崩れるなら買わない()
    {
        Assert.InRange(Next(20, 0, 0.9), 6.0, 7.0);
        foreach (double ask in new[] { 17 * 0.999, 7.0 })
        {
            var (b, _, t) = One(20, 17, q: 0.9, ask: ask); b.Step(); Assert.Equal(0.0, b.M(t).LastImport);
            Assert.True(b.M(t).ClearFailLp > 0, "成約の無い行の印（月の清算で見直さない）");
        }
        var (c, _, u) = One(20, 17, q: 0.9); c.Step(); double got = c.M(u).LastImport / 1000, pay = Pay(c, u); Assert.InRange(pay, 0.5, Next(20, 0, 0.9)); Assert.InRange(Next(20, got, 0.9) / pay, 0.97, 1.031);
    }

    /// <summary>T7：T3 の値段の盤に関税と運賃を置き（港の料金・物価・為替は T18）、払い（全部込み）で買った荷を、次の月末の値段で需要の 1 か月分まで（傷み 3% の後）売る。売り上げは手形の額の 0.95 倍以上（この盤だけの線）。
    /// (2448) 売り手の言い値は着値の 0.98 倍（下げる余地が小さい）＝荷が 1 か月分より少ない盤。安い言い値の盤は荷が 1 か月分を超え、1 か月では売り切れない（T5 の普通の商いと同じ）ので、この比では見ない。⚠突然変異：先読みの払いから関税か運賃を落とす → 買い過ぎて赤。</summary>
    [Fact]
    public void T7_着いた荷は次の月に損を出さずに売れる()
    {
        var b = SeaLandFreightTests.Make(); var c = b.Sim.Coef; var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; const double d = 1000;
        c.FreightRatePer10Mm = 2.0; b.Nation(t).Tariff = 0.3;
        foreach (double f in new[] { 1.4, 1.6, 2.0 })
        {
            double ask = 0.98 * 20 / (f + 0.3);
            c.TransportWeightMarginScale = 40.0; Factor(b, s, t, f); Seller(b, s, t, ask, 1e9); Buyer(b, t, 20, d); b.Step();
            var m = b.M(t); double debt = t.MerchantPop!.Debt.Value / Rp(b, t), q = m.LastImport; Assert.True(q > 0.01 * d, $"倍 {f}：買わない盤");
            Assert.True(debt / q > 1.1 * 20 / (f + 0.31), $"倍 {f}：関税と運賃が払いに入っていない盤");
            double sales = Math.Min(d, 0.97 * m.Stock) * Price(b, t);
            Assert.True(sales >= 0.95 * debt, $"倍 {f}：売り上げ {sales}・手形 {debt}（比 {sales / debt}）");
        }
    }

    /// <summary>T8：先読みで止まる行は 1 回の成約で終わる。買った量の足し引きの丸めの分だけ小さな成約が続かない。需要は 1（25 通り）と 150 万（400 通り）の在庫（在庫＋買う量が、丸めで止まる在庫の隣の数へ落ちる組を含む大きさ・数）。
    /// (2448) 切られた行は言い値の所でもう 1 回解く＝解いた回は 2。⚠突然変異：切られた成約の後に売り手を外さない・止まる在庫を成約ごとに求め直す → 赤。</summary>
    [Fact]
    public void T8_先読みで止まる行の成約は1回()
    {
        var (b, s, t) = One(20, 17, ask: 17 * 0.999); var mk = b.Sim.Market;
        foreach (double d in new[] { 1.0, 1.5e6 })
            for (int i = 1; i <= (d > 1 ? 400 : 25); i++)
            {
                Seller(b, s, t, 17 * 0.999, 1e12); Buyer(b, t, 20, d, have: 0.022 + 0.00003 * 0.7310585786300049 * i); long n0 = mk.DealCount, k0 = mk.Cost[CostLedger.ClearingAheadSolves];
                b.Step(); Assert.InRange(b.M(t).Stock / d, 0.06, 0.10);
                Assert.Equal(1, mk.DealCount - n0); Assert.Equal(2, mk.Cost[CostLedger.ClearingAheadSolves] - k0);
            }
    }

    /// <summary>T10：海が使えずに通らなかった量も、成約と同じ先読みで読む。値段 20・外した荷の払い 12 ＝約 0.13 か月分だけ立つ（自分の値段の必要の側なら 1.22）。</summary>
    [Fact]
    public void T10_通らなかった量も売る月の値段で止まる()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; b.Cap[s] = 0; b.Cap[t] = 0;
        Factor(b, s, t, 1.2); Seller(b, s, t, 12, 1e9); Buyer(b, t, 20, 1000); b.Step();
        Assert.Equal(0.0, b.M(t).LastImport); Assert.InRange(b.SeaPot(t) / 1000, 0.11, 0.15); Assert.Equal(b.SeaPot(t), b.SeaPot(s), 6);
    }

    /// <summary>T18 と T19 の盤：買い手の国の物価 1.7・為替 0.6・両端の港に持ち主が居て料金は端ごとに 5%・関税 20%・運賃は売り手 far まで far の割合。返す値＝売り手 r までの運賃の割合。</summary>
    private static Func<Region, double> Costly(SeaLandFreightTests.Bd b, Region t, Region farS, double far)
    {
        var c = b.Sim.Coef; double Km(Region r) => InternationalMarket.RouteKm(b.Sim.Market, b.Node.IndexOf(r), b.Node.IndexOf(t), out _);
        b.Nation(t).ExchangeRate = 0.6; t.PriceLevel = 1.7; b.Nation(t).Tariff = 0.2; c.PortFeeRate = 0.05; c.FreightRatePer10Mm = far * Diplomacy.DistanceNormKm / Km(farS);
        foreach (var r in b.Node.Where(r => r.IsPort)) r.InvestorPopIndex = r.Pops.FindIndex(p => p.Size > 1e-9 && !ReferenceEquals(p, r.MerchantPop));
        var fr = b.Node.Where(r => r.IsPort && b.Nation(r) != b.Nation(t)).ToDictionary(r => r, r => c.FreightRatePer10Mm * Km(r) / Diplomacy.DistanceNormKm); return r => fr[r];
    }

    /// <summary>T18：物価・為替・関税・運賃・両端の港の料金が 1 や 0 でない盤でも、払い（買い手の通貨・全部込み）を売る月の値段が割らない所で止まる。値段 8・払いは手の数（着値の倍で割った売り値×（1＋関税＋運賃＋港の料金 2 つ））。
    /// (2448) 売り手の言い値は着値 7.9（下げる余地が無い）＝払いは言い値の払い。⚠突然変異：先読みの基準の値段から物価を落とす・払いを金建てのまま渡す・払いから港の料金を落とす → 赤。</summary>
    [Fact]
    public void T18_物価と為替と港の料金を入れても払いで止まる()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; double f = 1.35, fr = Costly(b, t, s, 0.1)(s);
        Factor(b, s, t, f); Seller(b, s, t, 7.9 / (f + 0.2), 1e9); Buyer(b, t, 8, 1000); b.Step();
        double pay = 7.9 / (f + 0.2) * (1 + 0.2 + fr + 0.1), got = b.M(t).LastImport / 1000, lo = Star(8, pay * 1.031, 0, Need(8)), hi = Star(8, pay * 0.97, 0, Need(8));
        Assert.InRange(Pay(b, t) / pay, 1 - 1e-9, 1 + 1e-9); Assert.InRange(pay, 6.5, 7.5); Assert.True(hi < 0.4, $"盤の前提：先読みで止まる盤でない（{hi}）");
        Assert.InRange(got, lo, hi);
    }

    /// <summary>T19：海が使えずに通らなかった量は、外した荷のうち一番安い払い（関税・運賃・港の料金・物価・為替を込めた）で止まる。払いの違う売り手 2 人（近い 6.8・遠い方は 1.15 倍より高い）を、売り値の順を入れ替えて 2 通り。
    /// ⚠突然変異：一番高い払いで読む・払いから関税と運賃を落とす → 赤。</summary>
    [Theory]
    [InlineData(0.97)]
    [InlineData(1.03)]
    public void T19_通らなかった量は一番安い払いで止まる(double farPrice)
    {
        var b = SeaLandFreightTests.Make(); var t = Ports(b, Fr)[0]; var by = Ports(b, Uk).OrderBy(r => b.F(r, t, false)).ToList(); var near = by[0]; var far = by[^1];
        var fr = Costly(b, t, far, 3.0); b.Sim.Coef.TransportWeightMarginScale = 0; b.Cap[t] = 0;
        double p = 6.8 / (1.3 + fr(near)), payFar = farPrice * p * (1.3 + fr(far)); Assert.True(payFar > 1.15 * 6.8, $"盤の前提：払いが分かれない（{payFar}）");
        Seller(b, near, t, p, 1e9); Seller(b, far, t, farPrice * p, 1e9); Buyer(b, t, 8, 1000); b.Step();
        double lo = Star(8, 6.8 * 1.031, 0, Need(8)), hi = Star(8, 6.8 * 0.97, 0, Need(8)), hiFar = Star(8, payFar * 0.97, 0, Need(8));
        Assert.True(hiFar < lo, "盤の前提：止まる所が分かれない"); Assert.Equal(0.0, b.M(t).LastImport); Assert.InRange(b.SeaPot(t) / 1000, lo, hi);
    }

    /// <summary>T13：近い売り手（残りが少し）から買った後、着値は高いが払いの安い遠い売り手へ移る。止まる在庫は安い方の払いで決まる＝前の売り手の止まる在庫を上の端に使わない。(2448) 遠い売り手は言い値（着値 11.4）まで下げる。</summary>
    [Fact]
    public void T13_次の売り手の払いが下がれば止まる在庫は増える()
    {
        var b = SeaLandFreightTests.Make(); var t = Ports(b, Fr)[0];
        var far = Ports(b, Uk).OrderBy(r => b.F(r, t, false)).ToList(); var s1 = far[0]; var s2 = far[^1];
        Factor(b, s2, t, 1.9); double f1 = b.F(s1, t, false), f2 = b.F(s2, t, false), pay1 = 11.4 / f1, pay2 = 11.4 / f2;
        Assert.True(pay2 < 0.9 * pay1, $"盤の前提：払いが下がらない（{pay1} → {pay2}）");
        Seller(b, s1, t, 11.14 / f1, 10); Seller(b, s2, t, 11.4 / f2, 1e9); Buyer(b, t, 12, 1000); b.Step();
        double stop1 = Star(12, pay1, 0, Need(11.4)), lo = Star(12, pay2 * 1.031, 0, Need(11.4)), hi = Star(12, pay2 * 0.97, 0, Need(11.4)), got = b.M(t).Stock / 1000;
        Assert.Equal(10.0, b.M(s1).LastExport, 9); Assert.InRange(got, lo, hi); Assert.True(got > 1.2 * stop1, $"{got} は前の売り手の止まる所 {stop1} のまま");
    }

    /// <summary>T14：売り手の側の量が 0 の売り手には先読みを求めない（港 5 つのうち売れるのは最後の 1 人）＝行で 1 回だけ解く。⚠突然変異：決まり直しごとに求める → 赤。</summary>
    [Fact]
    public void T14_売れない売り手には先読みを求めない()
    {
        var b = SeaLandFreightTests.Make(); var t = Ports(b, Fr)[0]; var ss = b.Node.Where(r => r.IsPort && !ReferenceEquals(r, t) && Climate.CityCoord(r.Name) != default && b.Nation(r) != b.Nation(t)).ToList();
        Assert.True(ss.Count >= 5, $"売り手 {ss.Count}"); Factor(b, ss[0], t, 1.2);
        for (int i = 0; i < ss.Count; i++) Seller(b, ss[i], t, 0.1 + 0.05 * i, 1e9, sells: i == ss.Count - 1);
        Buyer(b, t, 20, 1000); long s0 = b.Sim.Market.Cost[CostLedger.ClearingAheadSolves], p0 = b.Sim.Market.Cost[CostLedger.ClearingAheadSteps]; b.Step();
        Assert.True(b.M(ss[^1]).LastExport > 0, "売れる売り手から買っていない");
        Assert.Equal(1, b.Sim.Market.Cost[CostLedger.ClearingAheadSolves] - s0); Assert.InRange(b.Sim.Market.Cost[CostLedger.ClearingAheadSteps] - p0, 1, 30 * MarketFlow.Ahead.MaxTry);
    }

    /// <summary>T17：同じ売り手・同じ単価のまま、海が尽きて陸の道へ替わると払いが下がる。止まる在庫は陸の払いで求め直す（鍵が〈売り手と単価〉なら海の払いのまま止まる）。(2448) 売り手の言い値は陸の着値 11.95（下げる余地が無い）。安い言い値の盤は SellerPriceDownTests の N12b。</summary>
    [Fact]
    public void T17_海から陸へ替わったら止まる在庫を求め直す()
    {
        var b = SeaLandFreightTests.Make(); var (s, t) = SeaLandFreightTests.SeaPairWithLand(b);
        Factor(b, s, t, 1.2); double fs = b.F(s, t, false), fl = b.F(s, t, true), pay1 = 12 / fs, pay2 = 12 / fl;
        Assert.True(pay2 < 0.95 * pay1, $"盤の前提：陸の払いが下がらない（{pay1} → {pay2}）");
        b.Cap[t] = 50 * b.W; Seller(b, s, t, 11.95 / fl, 1e9); Buyer(b, t, 12, 1000); b.Step();
        double lo = Star(12, pay2 * 1.031, 0, Need(12)), hi = Star(12, pay2 * 0.97, 0, Need(12)), sea = Star(12, pay1 * 0.97, 0, Need(12)), got = b.M(t).Stock / 1000;
        Assert.True(lo > sea, $"盤の前提：海と陸の止まる所が分かれない（{sea}・{lo}）"); Assert.InRange(got, lo, hi);
    }

    /// <summary>T9：先の値段は、在庫を増やしても上がらない（探す手の前提）。T1 の格子に、30 日の道と 1 日ずつの道が切り替わる所（値段 3〜8・在庫 0〜0.02）と、止まった値段の近道を通る所（値段 20 超・産出 0・在庫 0 とごくわずか）を足す。</summary>
    [Fact]
    public void T9_先の値段は在庫で上がらない()
    {
        int n = 0; var stocks = new List<double> { 0, 1e-12, 1e-9, 1e-6, 1e-4 }; for (int i = 1; i <= 20; i++) stocks.Add(0.001 * i); for (double v = 0.03; v < 6; v *= 1.15) stocks.Add(v);
        var prices = new List<double> { 0.05, 0.2, 0.6, 0.95, 1, 1.5, 20, 22, 26, 35, 60, 90 }; for (double v = 2; v < 12; v *= 1.05) prices.Add(v);
        foreach (double p in prices) foreach (double q in new[] { 0.0, 0.3, 0.9, 1.2 }) foreach (double x in new[] { 0.0, 0.7 })
                {
                    double last = double.MaxValue;
                    foreach (double s in stocks) { double v = Next(p, s, q, x); Assert.True(v <= last * (1 + 1e-9), $"値段 {p}・産出 {q}・輸出 {x}：在庫 {s} で {last}→{v} へ上がった"); last = v; n++; }
                }
        Assert.True(n > 10_000);
    }

    /// <summary>T15：探す手の止まる所は、先の値段が払いの 0.97〜1.06 倍か、必要の側か今の在庫の端。真の止まる在庫（二分 50 回）とのずれは 0.5 か月分以内。
    /// 盤＝値段 1.2〜80 倍・産出 4・在庫 3・払い 5。同じ行の中で払いを上げ下げしても同じ約束を守る。⚠突然変異：見当をそのまま答えにする → 赤。</summary>
    [Fact]
    public void T15_探す手は払いを割らない所で止まる()
    {
        var k = new MarketFlow.GoodsK(new Coefficients()); var a = new MarketFlow.Ahead(); int n = 0, off = 0; double worst = 0;
        var m = new Market { LastDemand = 1 };
        for (int i = 0; 1.2 * Math.Pow(1.075, i) <= 80; i++)
            foreach (double q in new[] { 0, 0.3, 0.6, 0.9 }) foreach (double have in new[] { 0, 0.2, 0.6 })
                {
                    double p = 1.2 * Math.Pow(1.075, i); m.Price = p; m.LastProduced = q; a.Begin(k, m, 1.0);
                    foreach (double r in new[] { 0.6, 0.95, 0.4, 0.85, 0.75 })
                    {
                        double pay = p * r, need = Math.Max(0, Need(pay * 1.15, q)); if (need <= have) continue;
                        double s = a.StockAt(have, need, pay), f = Next(p, s, q) / pay, z = Star(p, pay, have, need, q); n++;
                        bool ok = f is >= 0.97 and <= 1.0305 || (s >= need && f >= 0.97) || (s <= have && f <= 1.0305); if (!ok) { off++; Assert.InRange(f, 0.97, 1.09); }
                        worst = Math.Max(worst, Math.Abs(s - z));
                    }
                }
        Assert.True(n > 3000, $"盤 {n}"); Assert.True(off <= 40, $"許す幅の外 {off}/{n}"); Assert.True(worst <= 0.5, $"量のずれ {worst}");
    }
}
