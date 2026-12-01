using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1516) c168lk 旗 TradeBuyFillsStockGap の単体の機構の試験（2 回目・(1501) c165lk の試験の写し・事前登録 measurements/m1501_20261201_prereg_lk.txt と追記 D〔measurements/m1516_20261202_prereg_lk2.txt〕の L1・L2）。
/// 2 回目の盤面＝m1515（旗 TargetStockByDemand 1＝目標＝TargetStockBuffer×需要）＝買い手の目標は試験の中で需要に比例させて置く（L1a・L1b）。L2 は値の式（MarketFlow）が目標を置く。
/// 旧：清算の買いの値段の量 xPrice＝需要×(rpT÷unitA)^2ε−(産出の見込み＋この清算の輸入)＝在庫の目標の項が無い（目標−在庫は xNeed にだけあり min で捨てられる）。
/// 新：xPrice＝目標−在庫＋需要×(rpT÷unitA)^2ε−産出の見込み（在庫はこの清算で着いた量を含む＝輸入を 2 度引かない）。
/// 盤面＝ClearingScopeTests.Board（英仏の世界・英の港の州が売り手・買い手は 1 州・他の財は動かない）。期待値は試験の中で市場の欄から組む（エンジンの関数を呼ばない）。
/// ⚠突然変異（事前登録の表）：μ1 目標−在庫の項を消す → L1a・L1b・L2（上界）赤／μ2 輸入も引く（2 度引き）→ L1b 赤／μ3 旧の側（A-1 0）だけ旧の式 → L1a の A-1 0 の行・L1b の A-1 0 の行が赤。</summary>
public class TradeBuyFillsStockGapTests
{
    private sealed record Bd(MultiNationSim Sim, int G, List<Region> Sellers, Region Buyer, World Bw);

    private static Bd Make(double gap, double a1, int nSellers)
    {
        var (sim, g, sellers, buyers) = ClearingScopeTests.Board(nSellers, c => { c.TradeBuyFillsStockGap = gap; c.TradeBuyBySupplyCurve = a1; }, nBuyers: 1);
        foreach (var n in sim.Nations) { n.World.Coef.TradeBuyFillsStockGap = gap; n.World.Coef.TradeBuyBySupplyCurve = a1; }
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

    /// <summary>L1a：売り手 1 つ（厚い）・買い手は産出 0・在庫 0・目標＝TargetStockBuffer×需要（500）・需要 500・値段は参照の約 8 倍。1 回の清算の輸入＝入手率×(目標−前の在庫＋需要×(rpT÷lp)^2ε)。
    /// 旗 0 は 入手率×需要×(rpT÷lp)^2ε だけ（目標の分 500×入手率 が欠ける）で赤。A-1 の両側で同じ。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.0)]
    public void L1a_1回の清算で在庫の目標まで買う(double a1)
    {
        var b = Make(1.0, a1, 1);
        var m = b.Buyer.Markets[b.G];
        m.TargetStock = b.Sim.Coef.TargetStockBuffer * m.LastDemand;   // (1516) m1515 の盤面＝目標は需要に比例（Board の 50 は旧の床の盤面の字）
        double eps = b.Sim.Coef.PriceElasticity, acc = b.Bw.ExternalTradeAccess(), r = Ratio(b);
        double ts = m.TargetStock, s0 = m.Stock, d = m.LastDemand;
        Assert.True(m.LastProduced == 0 && s0 == 0 && ts > 0 && d > 0, "盤面の前提の破れ（産出 0・在庫 0・目標と需要が正）");
        Assert.True(r > 0 && r < 1, $"盤面の前提の破れ：値段が参照より高くない r={r}（xNeed が xPrice より大きい側＝新の xPrice が効く側）");
        Assert.True(acc > 0, $"入手率 0 {acc}");
        Assert.True(Math.Abs(acc - 1.0) < 1e-12, $"盤面の前提の破れ：入手率 {acc} が 1 でない（1 未満なら同じ売り手との反復で全量に寄る＝この期待値の式は入手率 1 の盤面でだけ読む・(1501) 反証役の低 3）");
        double expect = acc * (ts - s0 + d * Math.Pow(r, 2 * eps));   // 産出の見込み Q＝min(P, P̂)＝0
        double old = acc * d * Math.Pow(r, 2 * eps);
        Assert.True(expect - old > 1e-6 * expect, "前提：新と旧の期待値が分かれない盤面");
        Clear(b);
        Assert.True(Math.Abs(m.LastImport / expect - 1) < 1e-9, $"輸入 {m.LastImport} が 目標−在庫＋需要×(rpT÷lp)^2ε の {expect} と違う（旧の式なら {old}）");
        Assert.True(m.Stock >= ts * acc * (1 - 1e-9), $"清算の後の在庫 {m.Stock} が 入手率×目標 {acc * ts} に届かない");
    }

    /// <summary>L1b：売り手 2 つ（各 7 だけ売れる）・需要 10・目標＝TargetStockBuffer×需要・在庫 0。1 つ目の成約の後の X は〈目標＋需要×(rpT÷lp)^2ε−着いた後の在庫〉。
    /// 期待＝q1＋q2（q1＝min(7, 入手率×(目標＋需要の項))・q2＝min(7, 入手率×(目標＋需要の項−q1))）。輸入を 2 度引く誤り（μ2）は q2 が 0 になって赤。旗 0 は需要の分しか買わず赤。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.0)]
    public void L1b_売り手2つで着いた量を1度だけ引く(double a1)
    {
        var b = Make(1.0, a1, 2);
        var m = b.Buyer.Markets[b.G];
        m.LastDemand = 10; m.TargetStock = b.Sim.Coef.TargetStockBuffer * m.LastDemand; m.Stock = 0;   // (1516) m1515 の盤面＝目標は需要に比例（1 回目は需要 1e-6・目標 10＝旧の床の盤面）
        double eps = b.Sim.Coef.PriceElasticity, r = Ratio(b), ts = m.TargetStock, dP = m.LastDemand * Math.Pow(r, 2 * eps);   // 値段の量の需要の項（買い手の値段 lp で読む）
        foreach (var sr in b.Sellers) { var ms = sr.Markets[b.G]; ms.Stock = ms.TargetStock + 7; }
        double acc = b.Bw.ExternalTradeAccess();
        Assert.True(acc > 0.35, $"盤面の前提の破れ：入手率 {acc} が小さく 2 つ目の売り手まで届かない");
        double q1 = Math.Min(7, acc * (ts + dP)), q2 = Math.Min(7, acc * (ts + dP - q1));   // 2 つ目の X＝目標＋需要の項−着いた後の在庫 q1（輸入は在庫の側で 1 度だけ引く）
        Assert.True(Math.Abs(acc - 1.0) < 1e-12, $"盤面の前提の破れ：入手率 {acc} が 1 でない（期待の式は入手率 1 の盤面で読む）");
        Assert.True(q2 > 0.5, $"前提：2 つ目の成約が無い盤面 q2={q2}");
        Clear(b);
        double sold = b.Sellers.Sum(sr => sr.Markets[b.G].LastExport);
        Assert.True(Math.Abs(m.LastImport - sold) < 1e-9, "対照：買い手の輸入と売り手の輸出の和が合わない（他の買い手が居る）");
        Assert.True(b.Sellers.All(sr => sr.Markets[b.G].LastExport > 1e-9), "2 つの売り手の両方で成約していない");
        Assert.True(Math.Abs(m.LastImport - (q1 + q2)) < 1e-5, $"輸入 {m.LastImport} が q1＋q2＝{q1 + q2} と違う");
    }

    /// <summary>L2：作り手の居ない州・家計の需要（値の効き＝需要0×(rpT÷値段)^ε）・売り手 1 つ（厚い・値段は固定）で、値の式（MarketFlow.StepDay を 10 日×3）→締め（需要の分を使う・輸入の記帳を 0）→清算 を 24 か月回す。
    /// 期待：どの月も清算の後の在庫≧(1−入手率)×締めの後の在庫＋入手率×目標（買いが目標まで届く）・どの月も清算の後の在庫≦締めの後の在庫＋入手率×max(0, 目標＋需要×(rpT÷lp)^2ε−締めの後の在庫)（値段の量の上界＝μ1 のように xNeed まで買い進む形を拾う・事前登録の追記 A）・24 か月目の締めの後の在庫÷目標が [0.5, 2]。
    /// 旗 0 は 1 か月目の清算の後の在庫÷目標が 0.0029（measurements/m1516_20261202/paper_l2.txt の実測・値の式が 1 か月目に値段を上げ、比は 1/8 よりずっと小さい）で、24 か月とも目標に届かず赤。今の盤面に月の輪を回す道具は無い（TradeClearingBoardTests.RunIns は世界を丸ごと回す）＝最小の輪をここで組む。</summary>
    [Fact]
    public void L2_月の輪で在庫が目標へ寄る()
    {
        var (fills, over, endRatio, firstAfter) = Loop(1.0);
        Assert.Equal(0, over);   // 値段の量の上界を超えた月の数
        Assert.True(fills == 24, $"清算の後の在庫が目標に届かない月がある（届いた月 {fills}/24・1 か月目の清算の後の在庫÷目標 {firstAfter:F3}）");
        Assert.InRange(endRatio, 0.5, 2.0);
    }

    /// <summary>L2 の輪（旗を引数で受ける）。返す値＝清算の後の在庫が下界に届いた月の数・上界を超えた月の数・24 か月目の締めの後の在庫÷目標・1 か月目の清算の後の在庫÷目標。</summary>
    internal static (int fills, int over, double endRatio, double firstAfter) Loop(double gap)
    {
        var b = Make(gap, 1.0, 1);
        var m = b.Buyer.Markets[b.G]; var ms = b.Sellers[0].Markets[b.G];
        double eps = b.Sim.Coef.PriceElasticity, acc = b.Bw.ExternalTradeAccess(), d0 = m.LastDemand;
        double rp = b.Bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel;
        int fills = 0, over = 0; double endRatio = double.NaN, firstAfter = double.NaN;
        for (int k = 1; k <= 24; k++)
        {
            for (int j = 0; j < 3; j++) MarketFlow.StepDay(b.Buyer, b.Sim.Coef, 10, null, monthStart: j == 0);
            m.Stock -= Math.Min(m.Stock, m.LastDemand);   // 締め：家計が需要の分を使う
            m.LastImport = 0; m.LastProduced = 0;
            m.LastDemand = d0 * Math.Pow(rp / m.Price, eps);   // 値の効き
            ms.Stock = 1e6; ms.LastExport = 0; ms.LastImport = 0;
            endRatio = m.Stock / m.TargetStock;
            double s = m.Stock, ts = m.TargetStock;
            double ub = s + acc * Math.Max(0, ts + m.LastDemand * Math.Pow(Ratio(b), 2 * eps) - s);   // 売り手 1 つ＝unitA＝lp・産出 0＝見込み 0
            Clear(b);
            if (k == 1) firstAfter = m.Stock / ts;
            if (m.Stock >= ((1 - acc) * s + acc * ts) * (1 - 1e-9)) fills++;
            if (m.Stock > ub * (1 + 1e-9) + 1e-12) over++;
        }
        return (fills, over, endRatio, firstAfter);
    }
}
