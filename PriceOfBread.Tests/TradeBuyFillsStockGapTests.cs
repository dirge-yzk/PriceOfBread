using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1516) c168lk 旗 TradeBuyFillsStockGap の単体の機構の試験（2 回目・(1501) c165lk の試験の写し・事前登録 measurements/m1501_20261201_prereg_lk.txt と追記 D〔measurements/m1516_20261202_prereg_lk2.txt〕の L1・L2）。
/// 2 回目の盤面＝m1515（旗 TargetStockByDemand 1＝目標＝TargetStockBuffer×需要）＝買い手の目標は試験の中で需要に比例させて置く（L1a・L1b）。L2 は値の式（MarketFlow）が目標を置く。
/// ★(1577) c178tb：旗 TradeBuyFillsStockGap は焼き込んだ（旧の式の側は消えた）。この試験は新の式の機構の番人。
/// 旧：清算の買いの値段の量 xPrice＝需要×(rpT÷unitA)^2ε−(産出の見込み＋この清算の輸入)＝在庫の目標の項が無い（目標−在庫は xNeed にだけあり min で捨てられる）。
/// 新：xPrice＝目標−在庫＋需要×(rpT÷unitA)^2ε−産出の見込み（在庫はこの清算で着いた量を含む＝輸入を 2 度引かない）。
/// 盤面＝ClearingScopeTests.Board（英仏の世界・英の港の州が売り手・買い手は 1 州・他の財は動かない）。期待値は試験の中で市場の欄から組む（エンジンの関数を呼ばない）。
/// ⚠突然変異（事前登録の表）：μ1 目標−在庫の項を消す → L1a・L1b・L2（上界）赤／μ2 輸入も引く（2 度引き）→ L1b 赤／μ3 旧の側（A-1 0）だけ旧の式 → L1a の A-1 0 の行・L1b の A-1 0 の行が赤。</summary>
public class TradeBuyFillsStockGapTests
{
    private sealed record Bd(MultiNationSim Sim, int G, List<Region> Sellers, Region Buyer, World Bw);

    private static Bd Make(int nSellers)
    {
        var (sim, g, sellers, buyers) = ClearingScopeTests.Board(nSellers, nBuyers: 1);
        ClearingScopeTests.SetCalendar(sim, 1800, 1);
        Assert.Single(buyers);
        var buyer = buyers[0];
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                foreach (var mk in r.Markets) if (!ReferenceEquals(mk, r.Markets[g])) { mk.LastDemand = 0; mk.TargetStock = 0; mk.LastProduced = 0; mk.Stock = 0; }   // 他の財は売り手にも買い手にもならない
                if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(1e9);   // 予算で量が切られない
            }
        var bw = sim.Nations.First(n => n.World.Regions.Contains(buyer)).World;
        return new Bd(sim, g, sellers, buyer, bw);
    }

    /// <summary>買い手の rpT÷lp（参照価格×州の物価水準÷州の値段＝為替は約される・CapSkipSellerPotentialTests.XLp と同じ読み）。</summary>
    private static double Ratio(Bd b) { var m = b.Buyer.Markets[b.G]; return b.Bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel / m.Price; }

    private static void Clear(Bd b) => b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: true);

    /// <summary>買い手の払い（1 単位・基準の倍）＝手形÷着いた量。値段の先は本物の 1 か月の歩み（OverbuyAheadTests.Star）で、期待の在庫は〈売る月の値段が払いを割らない所〉。</summary>
    private static (double lo, double hi) Stop(Bd b, double lp, double have, double need)
    {
        var m = b.Buyer.Markets[b.G]; double rp = b.Bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel, d = m.LastDemand, pay = b.Buyer.MerchantPop!.Debt.Value / m.LastImport / rp;
        return (d * OverbuyAheadTests.Star(lp / rp, pay * 1.031, have / d, need / d), d * OverbuyAheadTests.Star(lp / rp, pay * 0.97, have / d, need / d));
    }

    /// <summary>必要の側の在庫の上の端（払いの値段で読む＝着値の単価は払いより高いので、これを越えない）。産出 0 の盤だけ。</summary>
    private static double NeedAtPay(Bd b) { var m = b.Buyer.Markets[b.G]; return m.TargetStock + m.LastDemand * Math.Pow(b.Bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel * m.LastImport / b.Buyer.MerchantPop!.Debt.Value, b.Sim.Coef.PriceElasticity); }

    /// <summary>L1a：売り手 1 つ（厚い）・買い手は産出 0・在庫 0・目標＝需要 500・値段は参照の約 8 倍。1 回の清算で、売る月の値段が払いを割らない在庫まで買う（目標まで埋めない）。
    /// 前の式（目標＋需要×(参照÷値段)^2ε）は目標を必ず超えて買い、売る月の値段が払いを割った。(2448) 売り手は言い値まで下げるので、止まる所は下げた払いで読む（この盤では、払い・先の値段・必要の側が同じ所で出会う）。</summary>
    [Fact]
    public void L1a_1回の清算で売る月の値段が払いを割らない所まで買う()
    {
        var b = Make(1);
        var m = b.Buyer.Markets[b.G];
        m.TargetStock = b.Sim.Coef.TargetStockBuffer * m.LastDemand; b.Buyer.MerchantPop!.Debt = default;
        double eps = b.Sim.Coef.PriceElasticity, r = Ratio(b), lp = m.Price, ts = m.TargetStock, d = m.LastDemand, need = ts + d * Math.Pow(r, eps);
        Assert.True(m.LastProduced == 0 && m.Stock == 0 && ts > 0 && d > 0 && r < 1, $"盤面の前提の破れ（産出 0・在庫 0・目標と需要が正・値段が参照より高い）r={r}");
        Clear(b); double needPay = NeedAtPay(b); var (lo, hi) = Stop(b, lp, 0, needPay); Assert.True(needPay > need, "払いが自分の値段より安くない");
        double pay = b.Buyer.MerchantPop!.Debt.Value / m.LastImport; Assert.True(pay < 0.9 * lp, "前提：荷が着いて値が下がる盤でない"); Assert.True(m.Price >= 0.97 * pay, $"売る月の値段 {m.Price} が払い {pay} を割った"); Assert.True(m.Stock <= needPay, "必要の側を超えた");
        Assert.InRange(m.Stock, lo * (1 - 1e-9), hi * (1 + 1e-9)); Assert.Equal(m.Stock, m.LastImport, 9);
    }

    /// <summary>L1b：売り手 2 つ。1 つ目の荷は在庫に 1 度だけ数える＝2 つ目は〈止まる在庫−着いた後の在庫〉だけ買う。1 つ目を止まる所の半分だけ売れる薄い売り手にする。
    /// 輸入を 2 度引く誤りは 2 つ目が 0 か少なすぎて赤・1 度も引かない誤りは止まる所を超えて赤。(2448) 2 人目も荷の分だけ値を下げる。止まる在庫は最後に買う売り手だけで決まるので、期待＝2 つ目だけが売れる同じ盤の在庫。</summary>
    [Fact]
    public void L1b_売り手2つで着いた量を1度だけ引く()
    {
        var one = Make(1); { var m1 = one.Buyer.Markets[one.G]; m1.TargetStock = m1.LastDemand; Clear(one); }
        double half = one.Buyer.Markets[one.G].LastImport / 2; Assert.True(half > 1, $"前提：止まる在庫の半分 {half}");
        var b = Make(2);
        var m = b.Buyer.Markets[b.G]; m.TargetStock = m.LastDemand; m.Stock = 0; b.Buyer.MerchantPop!.Debt = default; 
        var near = b.Sellers.OrderBy(x => x.Markets[b.G].Price).First(); foreach (var sr in b.Sellers) { var ms = sr.Markets[b.G]; ms.Stock = ms.TargetStock + (ReferenceEquals(sr, near) ? half : 1e6); }
        Clear(b);
        double sold = b.Sellers.Sum(sr => sr.Markets[b.G].LastExport); 
        Assert.True(Math.Abs(m.LastImport - sold) < 1e-9, "対照：買い手の輸入と売り手の輸出の和が合わない（他の買い手が居る）");
        Assert.True(b.Sellers.All(sr => sr.Markets[b.G].LastExport > 1e-9), "2 つの売り手の両方で成約していない");
        var z = Make(2); var mz = z.Buyer.Markets[z.G]; mz.TargetStock = mz.LastDemand; mz.Stock = 0; var nz = z.Sellers.OrderBy(x => x.Markets[z.G].Price).First(); foreach (var sr in z.Sellers) { var ms = sr.Markets[z.G]; ms.Stock = ms.TargetStock + (ReferenceEquals(sr, nz) ? 0 : 1e6); }
        Clear(z); Assert.InRange(m.Stock / mz.Stock, 0.95, 1.05);   // 探す手の許し 3% の分の幅
    }

    /// <summary>L2：作り手の居ない州・家計の需要（値の効き＝需要0×(rpT÷値段)^ε）・売り手 1 つ（厚い・値段は固定）で、値の式（1 か月）→締め（需要の分を使う・輸入を 0 へ）→清算（買う）を 24 か月回す。
    /// 期待：荷を買った月の次の月末の値段は、どの月も払いの 0.96 倍を割らない（先読みが当たる）・清算の後の在庫は必要の側（目標＋需要×(参照÷払い)^ε）を超えない・品薄で始まった州の値段は払いの近くまで下がって落ち着く。</summary>
    [Fact]
    public void L2_月の輪で売る月の値段は払いを割らない()
    {
        var (bought, bad, over, first, last) = Loop();
        Assert.True(bought >= 20, $"荷を買った月 {bought}/24"); Assert.Equal(0, bad); Assert.Equal(0, over);
        Assert.True(first > 5 && last < 0.5 * first, $"値段が落ち着かない（1 か月目 {first:F2}・24 か月目 {last:F2} 倍）");
    }

    /// <summary>L2 の輪。返す値＝荷を買った月・売る月の値段が払いの 0.96 倍を割った月・必要の側を超えた月・1 か月目と 24 か月目の値段（基準の倍）。</summary>
    internal static (int bought, int bad, int over, double first, double last) Loop()
    {
        var b = Make(1);
        var m = b.Buyer.Markets[b.G]; var ms = b.Sellers[0].Markets[b.G]; var mer = b.Buyer.MerchantPop!;
        double eps = b.Sim.Coef.PriceElasticity, d0 = m.LastDemand, pay = double.NaN, first = double.NaN, sell = ms.Price;
        double rp = b.Bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel;
        int bought = 0, bad = 0, over = 0;
        for (int k = 1; k <= 24; k++)
        {
            if (k == 1) MarketFlow.StepGoods(b.Buyer, b.Sim.Coef, Calendar.DaysPerMonth);   // 次の月からは Clear の終わりの歩が書く
            if (k == 1) first = m.Price / rp;
            if (m.Price < 0.96 * pay) bad++;
            m.Stock -= Math.Min(m.Stock, m.LastDemand);   // 締め：家計が需要の分を使う
            m.LastImport = 0; m.LastProduced = 0;
            m.LastDemand = d0 * Math.Pow(rp / m.Price, eps); m.TargetStock = m.LastDemand;   // 値の効き・目標は今の需要（先読みと必要の側が同じ目標）
            ms.Stock = 1e6; ms.Price = sell; ms.LastExport = 0; ms.LastImport = 0; mer.Debt = default; mer.SetSavings(1e9);
            double s = m.Stock;
            Clear(b);
            pay = double.NaN; if (m.LastImport > 1e-9) { bought++; pay = mer.Debt.Value / m.LastImport; }
            if (m.LastImport > 1e-9 && m.Stock > Math.Max(s, NeedAtPay(b)) * (1 + 1e-9) + 1e-12) over++;
        }
        return (bought, bad, over, first, m.Price / rp);
    }
}
