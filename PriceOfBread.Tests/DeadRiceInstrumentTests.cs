using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Bd = PriceOfBread.Tests.SeaLandFreightTests.Bd;
using DrAcc = PriceOfBread.SimCore.InternationalMarket.DrAcc;

namespace PriceOfBread.Tests;

/// <summary>調べの枝 probe/deadrice の計器（deadrice_s・deaddraw_s・deadsecond_s・deadsum_s）。盤は SeaLandFreightTests の空の盤で、財は米。値段は買い手の州の基準（参照×物価）の倍。期待は手の数。
/// 道の分の着値の倍は F−関税。売り手の側の量＝slope×単価−own。</summary>
[Collection("Instruments")]
public class DeadRiceInstrumentTests
{
    private const double F = 1.32, C = 1.07;
    private static List<Region> Ports(Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();
    private static double Rp(Bd b, Region r) => r.Goods.First(x => x.Id == b.G).RefPrice * r.PriceLevel;
    private static void Near(double want, double got, double tol, string what) => Assert.True(Math.Abs(got / want - 1) <= tol, $"{what}：期待 {want}・実際 {got}");

    private static (Bd B, Region S, Region S2, Region T) Board()
    {
        var b = SeaLandFreightTests.Make(); b.G = Catalog.RiceId; b.W = Catalog.TransportWeight(b.G); b.Unit = b.Sim.Market.Price[b.G];
        var t = Ports(b, 1)[0]; var s = Ports(b, 0)[0]; var s2 = Ports(b, 0)[1]; b.Sim.Coef.CornLawImportPenalty = 0; b.Nation(t).Tariff = C - 1;
        b.Sim.Coef.TransportWeightMarginScale = 40.0; double f40 = b.F(s, t, false); b.Sim.Coef.TransportWeightMarginScale = 40.0 * (F - (C - 1) - 1) / (f40 - 1);
        foreach (var r in b.Node) foreach (var m in r.Markets) m.PopBought = null;
        return (b, s, s2, t);
    }
    private static void Buyer(Bd b, Region t, double lp, double demand, double shortage, double target)
    {
        var m = b.M(t); m.Price = lp * Rp(b, t); m.LastDemand = demand; m.LastShortage = shortage; m.TargetStock = target; m.Stock = 0; m.LastSold = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = demand > 0 ? 1 : 0;
        t.MerchantPop!.SetSavings(1e15); t.MerchantPop!.Debt = default;
    }
    private static void Seller(Bd b, Region s, Region t, double ask, double avail, double slope, double own)
    {
        var m = b.M(s); double k = Rp(b, s) * b.Fx(s) / (Rp(b, t) * b.Fx(t));
        m.Price = ask * Rp(b, t) * b.Fx(t) / b.Fx(s); m.Stock = avail; m.TargetStock = 0; m.LastProduced = slope * k; m.LastDemand = own; m.LastShortage = 0; m.LastExport = 0; m.LastImport = 0;
    }
    /// <summary>計器を点けて清算を 1 回。fam＝その月にその州で飢えて死んだ人（千人）。</summary>
    private static DrAcc Watch(Bd b, Region? at = null, double fam = 0)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_dr_" + Guid.NewGuid().ToString("N")); bool on = Instruments.On;
        try { Instruments.Configure(dir, "*"); Instruments.SelectTables("deadrice_s,deaddraw_s,deadsecond_s,deadsum_s"); if (at is not null) Instruments.DrFamine(b.Nation(at), at, fam); b.Step(); return Instruments.DrSnapshot(b.Sim.Market)!; }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on; try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }
    private static void Eat(Region t, int good, double qty, double price) { var m = t.Markets[good]; m.PopBought = new double[4]; m.PopBought[1] = qty; m.Price = price; }

    /// <summary>（甲）（乙）死んだ市場（需要 0・足りない量 1000・止まった値段 1.2・古い目標 1000）へ、言い値 .7 の売り手。着値 .924。影の買い＝1000＋1000÷√1.2＝1912.87（同じ盤の生きた行が本当に買う量＝SellerPriceDownTests の N6）。世界は動かない。
    /// ほかの食＝パン 30（値段 1）と芋 10（値段 .5）：平均 .875・最安 .5。着値は平均より高い。</summary>
    [Fact]
    public void A1_死んだ市場の着値とほかの食の値段と影の買い()
    {
        var (b, s, _, t) = Board(); double rp = Rp(b, t); Buyer(b, t, 1.2, 0, 1000, 1000); Seller(b, s, t, 0.7, 10000, 1e12, 0); Eat(t, Catalog.BreadId, 30, rp); Eat(t, Catalog.PotatoId, 10, 0.5 * rp);
        var a = Watch(b); Assert.Equal(0.0, b.M(t).LastImport); Assert.Equal(0.0, b.M(s).LastExport); var x = a.Deads[(t, b.G)]; double k = x.PricedQ * rp / t.PriceLevel;
        Assert.Equal(1, x.Months); Assert.Equal(1000.0, x.Short); Near(0.7 * F, x.Sell / k, 1e-9, "着値"); Near(0.875, x.Avg / k, 1e-9, "平均"); Near(0.5, x.Min / k, 1e-9, "最安"); Near(1.2, x.Stuck / k, 1e-9, "止まった値段");
        Assert.Equal((1, 0, 0, 0), (x.CheapLp, x.CheapAvg, x.CheapMin, x.Both)); Near(1000 + 1000 / Math.Sqrt(1.2), x.Took, 1e-9, "影の買い");
        var w = a.Draws[(b.Nation(s), null, b.G)]; Near(x.Took, w.Took, 1e-12, "国の行"); Near(10000, w.Surplus, 1e-12, "余り"); Assert.Equal(0.0, w.RealOut); Assert.Equal(0.0, w.Displaced);
    }

    /// <summary>（甲）着値は安いが売る量が 0 の売り手は、買えた一番安い着値に数えない（landedRaw にだけ出る）。買えるのは高い方だけで、ほかの食（1.0）より安い＝CheapAvg と Both が立つ。</summary>
    [Fact]
    public void A2_売れない売り手の着値は買えた着値に数えない()
    {
        var (b, s, s2, t) = Board(); double rp = Rp(b, t), f2 = b.F(s2, t, false) + C - 1; Buyer(b, t, 1.2, 0, 1000, 0); Seller(b, s, t, 0.3, 10000, 0, 1); Seller(b, s2, t, 0.9 / f2, 10000, 1e12, 0); Eat(t, Catalog.BreadId, 30, rp);
        var x = Watch(b).Deads[(t, b.G)]; double k = x.PricedQ * rp / t.PriceLevel; Near(0.3 * F, x.Raw / k, 1e-9, "売る量を見ない着値"); Near(0.9, x.Sell / k, 1e-9, "買えた着値"); Assert.Equal((1, 1, 1, 1), (x.CheapLp, x.CheapAvg, x.CheapMin, x.Both)); Near(1000 / Math.Sqrt(1.2), x.Took, 1e-9, "影の買い（単価は買い手の値段）");
    }

    /// <summary>（甲）比べる相手は 3 つ。パン 30（.8）・芋 10（.8）・加工肉 10（3）：全部の平均＝(32＋30)÷50＝1.24・主食の格だけ＝.8。言い値 .7 の着値は .924＝全部の平均より安く主食より高い。払い＝.7×1.07＝.749（口銭と重さの割増を払わない）＝主食より安い。影の買いは正・売り手は 1 人なので単価は買い手の値段 1.2＝払いは 1.2÷1.32×1.07＝.9727（主食より高い）。</summary>
    [Fact]
    public void A3_主食の平均と言い値の払いを分けて数える()
    {
        var (b, s, _, t) = Board(); double rp = Rp(b, t); Buyer(b, t, 1.2, 0, 1000, 1000); Seller(b, s, t, 0.7, 10000, 1e12, 0); Eat(t, Catalog.BreadId, 30, 0.8 * rp); Eat(t, Catalog.PotatoId, 10, 0.8 * rp); Eat(t, Catalog.Goods.First(g => g.Name == "加工肉").Id, 10, 3 * rp);
        var a = Watch(b, t, 2.5); var x = a.Deads[(t, b.G)]; double k = x.PricedQ * rp / t.PriceLevel; Near(1.24, x.Avg / k, 1e-9, "全部の平均"); Near(0.8, x.Staple / x.StapleQ * x.PricedQ / k, 1e-9, "主食の平均"); Near(0.7 * C, x.Pay / k, 1e-9, "言い値の払い");
        Assert.Equal((1, 0, 1), (x.CheapAvg, x.CheapStaple, x.CheapPay)); var w = a.Sums[b.Nation(t)];
        Assert.Equal((2.5, 2.5, 0.0, 2.5, 2.5, 0.0, 0.0), (w.FamDead, w.FamAvg, w.FamStaple, w.FamPayAvg, w.FamPayStaple, w.FamSecond, w.FamNoStaple)); Assert.Equal((2.5, 2.5, 0.0, 0.0), (w.FamTook, w.FamTookAvg, w.FamTookStaple, w.FamTookPaid));
    }

    /// <summary>（乙）着値 .396（言い値 .3）の売り手は、買い手の値段 1.2 なら売る（1000×1.2−1000＝200）が、どの単価でも売れない 2 番目の着値 .5 まで単価が下がると売る量が 0 で外れる＝影の買いは 0。着値は安い側に数え、影の買いの側には数えず、〈2 番目の着値のせい〉に数える。
    /// 2 番目の売り手が居なければ、単価は 1.2 のままで 200 を買う。払い＝1.2÷1.32×1.07＝.9727 はパン（1）より安い。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A4_2番目の着値のせいで買えない飢えの死を分ける(bool blocked)
    {
        var (b, s, s2, t) = Board(); double f2 = b.F(s2, t, false) + C - 1; Buyer(b, t, 1.2, 0, 1000, 1000); Seller(b, s, t, 0.3, 10000, 1000, 1000); if (blocked) Seller(b, s2, t, 0.5 / f2, 10000, 0, 1); Eat(t, Catalog.BreadId, 30, Rp(b, t));
        var a = Watch(b, t, 2.5); var x = a.Deads[(t, b.G)]; var w = a.Sums[b.Nation(t)]; if (blocked) Assert.Equal(0.0, x.Took); else Near(200, x.Took, 1e-9, "影の買い");
        double got = blocked ? 0 : 2.5; Assert.Equal((2.5, 2.5, 2.5), (w.FamAvg, w.FamStaple, w.FamBoth)); Assert.Equal((got, got, got, got, 2.5 - got), (w.FamTook, w.FamTookAvg, w.FamTookStaple, w.FamTookPaid, w.FamSecond)); Assert.Equal((got, got, 2.5 - got), (x.FamTook, x.FamTookStaple, x.FamSecond));
    }

    /// <summary>（丙）生きた行：売れる売り手（言い値 .5）の単価を、どの単価でも売れない売り手（着値 .9）が決める。外せば単価は買い手の値段 1.2＝下がりは 1−.9÷1.2。売れる 2 番目なら 0。</summary>
    [Theory]
    [InlineData(0.0, true)]
    [InlineData(1e12, false)]
    public void C1_売れない売り手が2番目の値段になった荷を数える(double slope, bool zero)
    {
        var (b, s, s2, t) = Board(); double f2 = b.F(s2, t, false) + C - 1; Buyer(b, t, 1.2, 1000, 0, 1000); Seller(b, s, t, 0.5, 100000, 1e12, 0); Seller(b, s2, t, 0.9 / f2, 10000, slope, 1);
        var a = Watch(b); var x = a.Secs[b.G]!; double q = b.M(t).LastImport * Catalog.RefPrices[b.G]; Assert.True(b.M(t).LastImport > 1000); Assert.Equal(0L, a.AuditBad); Assert.True(a.AuditN >= 1); Assert.Equal(0L, x.Missing);
        Near(q, x.Ref, 1e-9, "荷"); Near(q, x.SecRef, 1e-9, "2 番目が決めた荷"); if (!zero) { Assert.Equal(0.0, x.ZeroLpRef + x.ZeroUnitRef); return; }
        Near(q, x.ZeroUnitRef, 1e-9, "今の単価で 0"); Near(q, x.ZeroLpRef, 1e-9, "どの単価でも 0"); Assert.Equal(0.0, x.CutRef); Near(0.9 / 1.2, x.Got / x.Alt, 1e-9, "単価の比");
    }
}
