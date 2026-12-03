using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1563) c176lk 0 の⑰〈関数の式の固定〉：清算の買い手の値段の量の 1 本の入口 InternationalMarket.BuyPriceQty（xPrice の 2 式と capskip の X_lp）を、
/// 試験の中で組んだ 1 行の写し（計器 InstrumentsCapskip・InstrumentsTradeskip と試験 CapSkipSellerPotentialTests.XLp の写しと同じ字）とビットで比べる。旗 TradeBuyFillsStockGap の 0 と 1。
/// 計器の写しそのもの（InstrumentsTradeskip.Repick の xPrice・InstrumentsBuyShadow.T1AccDeal の ysh）は呼ばない＝この 2 か所の写しのずれを拾う番人は無い（Capskip の写しのずれは CapSkipSellerPotentialTests の T3 が拾う）。
/// 盤面＝ClearingScopeTests.Board（買い手 1 州）。買い手の市場の欄は試験の中で置く。domQ は LastProduced と、それと違う値（A-1 の側の a1Q の代わり）の 2 つで比べる。
/// ⚠突然変異（事前登録 measurements/m1563_20261203_prereg_lk3.txt §7）：μ1 目標−在庫の項を消す・μ2 輸入も引く・μ6 domQ の代わりに LastProduced → 旗 1 の件が赤。</summary>
public class BuyPriceQtyCopyTests
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void 買い手の値段の量の入口は試験の中の写しの式と同じ値を返す(double gap)
    {
        var (sim, g, _, buyers) = ClearingScopeTests.Board(1, c => c.TradeBuyFillsStockGap = gap, nBuyers: 1);
        foreach (var n in sim.Nations) n.World.Coef.TradeBuyFillsStockGap = gap;
        Assert.Single(buyers);
        var buyer = buyers[0];
        var m = buyer.Markets[g];
        m.LastDemand = 500.0; m.TargetStock = 300.0; m.Stock = 120.0; m.LastProduced = 40.0; m.LastImport = 70.0;
        var bw = sim.Nations.First(n => n.World.Regions.Contains(buyer)).World;
        bool gapOn = bw.Coef.TradeBuyFillsStockGap > 0;
        Assert.Equal(gap > 0, gapOn);
        double eps = bw.Coef.PriceElasticity;
        double ratio = bw.Region.GoodOf(g)!.RefPrice * buyer.PriceLevel / m.Price;
        Assert.True(double.IsFinite(ratio) && ratio > 0, $"試験の前提：買い手の rpT÷lp が有限の正（{ratio}）");
        double pow = Math.Pow(ratio, 2.0 * eps);
        int checkedRows = 0;
        foreach (double domQ in new[] { m.LastProduced, 17.0 })
        {
            double copy = gapOn ? m.TargetStock + m.LastDemand * pow - domQ - m.Stock : m.LastDemand * pow - (domQ + m.LastImport);
            double eng = InternationalMarket.BuyPriceQty(m, pow, domQ, gapOn);
            Assert.True(BitConverter.DoubleToInt64Bits(copy) == BitConverter.DoubleToInt64Bits(eng), $"旗 {gap}・domQ {domQ}：エンジン {eng:R} ≠ 写し {copy:R}");
            // 旗 1 と旗 0 の差は 目標−在庫＋輸入（旗 1 は輸入を引かず在庫を引く）＝空の比べにしない。
            double diff = InternationalMarket.BuyPriceQty(m, pow, domQ, true) - InternationalMarket.BuyPriceQty(m, pow, domQ, false);
            Assert.True(Math.Abs(diff - (m.TargetStock - m.Stock + m.LastImport)) <= 1e-9 * (1 + Math.Abs(m.LastDemand * pow)), $"旗 1−旗 0＝{diff:R}（目標−在庫＋輸入＝{m.TargetStock - m.Stock + m.LastImport}）");
            checkedRows++;
        }
        Assert.Equal(2, checkedRows);
    }
}
