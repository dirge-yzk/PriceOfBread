using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>海の残りの無い売り手が、海の潜在量を残すこと（(1277) の T1〜T6 を (2378) c375lf の〈外した荷〉の規則へ書き直した・盤は同じ）。
/// 規則：海が使えずに外した売り手のうち、海の着値が〈選んだ最良の着値と買い手の値段の小さい方〉より安い物へ、欲しい量まで安い順に立てる。船の無い国の荷も潜在量が立つので、船の目標に入る。
/// 盤面＝フランス・ポルトガル・イギリス（イギリスは陸でつながらない）。売り手＝フランスの港（A が最安）と、最後の 1 人だけポルトガルの港。買い手＝イギリスの港 1 つ。他の財は動かない。閉じる盤ではフランスの船が 0（線 fx/shipshare で、海の残りは国ごとに 1 つになった。前は同じ国の中の取り分 0 で閉じていた）。
/// 期待値は試験の中で市場の欄から組む。⚠突然変異（事前登録 m2378 の表）：最良と比べない・締めを外す・買い手の側へ書く、ほかは SeaLandFreightTests。</summary>
[Collection("Instruments")]
public class CapSkipSellerPotentialTests
{
    private sealed record Bd(MultiNationSim Sim, int G, List<Region> Sellers, Region Buyer, World Fr, World Uk);

    /// <summary>売り手 n 州（価格 0.5・0.6…×世界の値段・在庫は厚い）：初めの n−1 人はフランスの港、最後の 1 人はポルトガルの港。買い手はイギリスの 1 州。closed＝フランスの船 0（ほかの国の船は余る）。</summary>
    private static Bd Make(int nSellers, bool closed = true)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("ポルトガル"), WorldData.ByName("イギリス")], seed: 1789) { DiplomacyFrozen = true }; SeaBoard.Weight(sim);
        sim.Coef.ClearingIdleSearchQuarters = 1; ClearingScopeTests.SetCalendar(sim, 1800, 1);
        var gd = sim.Nations[0].World.Region.Goods.First(x => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain
            && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0);
        double wp = sim.Market.Price[gd.Id];
        List<Region> Ports(int n) => sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();
        var sellers = Ports(0).Take(nSellers - 1).Append(Ports(1)[0]).ToList(); var buyer = Ports(2)[0]; Assert.Equal(nSellers, sellers.Count);
        foreach (var n in sim.Nations)
        {
            n.World.Tariff = 0; n.World.ShipCapacity = 1e9;
            foreach (var r in n.World.Regions)
            {
                r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0;   // 重さの盤（港の待ちが全部残る）
                foreach (var m in r.Markets) { m.Stock = m.TargetStock = m.LastDemand = m.LastProduced = m.LastExport = m.LastImport = m.PrevExport = m.PrevImport = m.LastShortage = 0; }   // 他の財は売り手にも買い手にもならない
                var mg = r.Markets[gd.Id]; int si = sellers.IndexOf(r); mg.Price = wp;
                if (si >= 0) { mg.Price = (0.5 + 0.1 * si) * wp; mg.Stock = 1e6; mg.TargetStock = 10; mg.LastDemand = 10; mg.LastProduced = 1e5; }
                else if (ReferenceEquals(r, buyer)) { mg.Price = 8.0 * wp; mg.TargetStock = 50; mg.LastDemand = 500; }
            }
        }
        var fr = sim.Nations[0].World; if (closed) fr.ShipCapacity = 0;
        return new Bd(sim, gd.Id, sellers, buyer, fr, sim.Nations[2].World);
    }

    /// <summary>買い手の X を買い手の自分の値段で読んだ値（事前登録 [1] の X_lp・Q＝P）。為替は rpT÷lp で約される。</summary>
    private static double XLp(Bd b)
    {
        var m = b.Buyer.Markets[b.G]; var c = b.Sim.Coef; double eps = c.PriceElasticity;
        var bw = b.Sim.Nations.First(n => n.World.Regions.Contains(b.Buyer)).World;
        double ratio = bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel / m.Price;
        double xNeed = m.TargetStock + m.LastDemand * Math.Pow(ratio, eps) - m.LastProduced - m.Stock;
        double d = m.LastDemand, buyP = m.Price / (bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel), payTop = b.Sellers.Max(s => s.Markets[b.G].Price * b.Sim.Nations.First(n => n.World.Regions.Contains(s)).World.FxRate) / (m.Price * bw.FxRate) * buyP;
        Assert.True(OverbuyAheadTests.Star(buyP, 1.5 * payTop, m.Stock / d, (m.Stock + xNeed) / d) == (m.Stock + xNeed) / d, "前提：払いの安い盤＝必要の側で止まる（先読みは切らない）");
        return Math.Max(0, xNeed);
    }

    private static void Clear(Bd b) => b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: true);

    [Fact]
    public void T1_船の無い国の売り手の潜在量はその行の量になる()
    {
        var b1 = Make(2);
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        double leftA = b1.Sellers[0].Markets[b1.G].Stock - b1.Sellers[0].Markets[b1.G].TargetStock;
        Assert.True(x > 1e-9, $"買い手の X_lp が 0（盤面の前提の破れ）{x}");
        var a1 = b1.Sellers[0];
        Clear(b1);
        Assert.Equal(0.0, a1.Markets[b1.G].LastExport); Assert.Equal(0.0, a1.LastTradeThrottle);   // A の国に船が無い＝望んだ荷が全部通らない
        Assert.True(b1.Buyer.Markets[b1.G].LastImport > 1e-9, "買い手が成約していない（行が走査されていない＝盤面の前提の破れ）");
        double expect = Math.Min(leftA, x) * wg;
        Assert.True(a1.LastTradePotential > 1e-12, $"A の潜在量が 0（{a1.LastTradePotential}）");
        Assert.Equal(1.0, a1.LastTradePotential / expect, 9);
    }

    /// <summary>T2（線 fx/shipshare で書き直した）：国に船が在れば、前の四半期の荷が 0 の州も、待たずに売れる。前は取り分 0 で、この四半期は 1 つも売れなかった。</summary>
    [Fact]
    public void T2_国に船が在れば前の荷が0の州もその四半期に売れる()
    {
        var b1 = Make(2, closed: false); var a1 = b1.Sellers[0]; b1.Fr.Regions.First(r => !ReferenceEquals(r, a1)).LastTradePotential = 1.0;   // 前の荷は別の州だけ
        Clear(b1); double got = b1.Buyer.Markets[b1.G].LastImport;
        Assert.True(got > 1); Assert.Equal(got, a1.Markets[b1.G].LastExport, 9); Assert.Equal(1.0, a1.LastTradePotential / (got * Catalog.TransportWeight(b1.G)), 9);   // 買い手の輸入は全部が一番安い A から・通らなかった荷は無い
        Assert.Equal(1.0, a1.LastTradeThrottle); Assert.Equal(0.0, b1.Sellers[1].LastTradePotential);
    }

    [Fact]
    public void T4_同じ行の2人目の船の無い売り手は行の残りの量だけ()
    {
        var b1 = Make(3);
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        foreach (var bb in new[] { b1 }) { var ma = bb.Sellers[0].Markets[bb.G]; ma.Stock = ma.TargetStock + x / 2; }   // A の余り＝X_lp の半分
        double leftA2 = b1.Sellers[1].Markets[b1.G].Stock - b1.Sellers[1].Markets[b1.G].TargetStock;
        Clear(b1);
        double qA = Math.Min(x / 2, x);
        Assert.Equal(1.0, b1.Sellers[0].LastTradePotential / (qA * wg), 9);
        Assert.Equal(1.0, b1.Sellers[1].LastTradePotential / (Math.Min(leftA2, x - qA) * wg), 9);
    }

    [Fact]
    public void T3_計器の通らなかった重さは売り手の潜在量と一致する()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ck_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var b = Make(2); foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = false;
            Clear(b);
            var q = Instruments.CapskipPeek(b.Fr); var qb = Instruments.CapskipPeek(b.Uk);
            Assert.NotNull(q); Assert.NotNull(qb);
            Assert.True(b.Sellers[0].LastTradePotential > 1e-12, "前提：A の潜在量が 0");
            Assert.Equal(1.0, q![Instruments.CkCutSeller] / b.Sellers[0].LastTradePotential, 9);
            Assert.Equal(0.0, qb![Instruments.CkCutBuyer]);   // 買い手の海は使えた
            Assert.True(qb[Instruments.CkSeaW] > 0 && qb[Instruments.CkLandW] == 0, "成約は海の道だけの盤");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>買い手の国の船を、欲しい量の 1/4 の重さに置く。</summary>
    private static Bd MakeBuyerCapped() { var b = Make(2); b.Uk.ShipCapacity = 0.25 * XLp(b) * Catalog.TransportWeight(b.G); return b; }

    [Fact]
    public void T5_同じ行の次の売り手の側の未充足は飛ばした売り手へ足した量を引き買い手の側は変えない()
    {
        var b1 = MakeBuyerCapped();
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        Clear(b1);
        double done1 = b1.Sellers[1].Markets[b1.G].LastExport;
        Assert.True(done1 > 1e-9 && done1 < 0.5 * x, $"B の成約が買い手の国の船で絞られていない（盤面の前提の破れ）done={done1} X={x}");
        Assert.True(b1.Sellers[0].LastTradePotential > 1e-12, "A の潜在量が 0");
        double rowShadow = (b1.Sellers[0].LastTradePotential + b1.Sellers[1].LastTradePotential) / wg - done1;   // 売り手の側の行の和−実際の成約
        Assert.True(rowShadow <= x * (1 + 1e-9), $"売り手の側の行の和−成約が X_lp を超えた {rowShadow} > {x}");
    }

    [Fact]
    public void T6_値段の門で止まる船の無い売り手には足さない()
    {
        var b1 = Make(2);
        foreach (var bb in new[] { b1 }) { var ma = bb.Sellers[0].Markets[bb.G]; ma.Price = 20.0 * bb.Sim.Market.Price[bb.G]; }   // A の値段を買い手（8×）より上へ＝A は B の後ろに並ぶ
        var a1 = b1.Sellers[0];
        Clear(b1);
        Assert.True(b1.Buyer.Markets[b1.G].LastImport > 1e-9, "買い手が成約していない（行が走査されていない＝盤面の前提の破れ）");
        Assert.Equal(0.0, a1.LastTradePotential);   // 値段の門で止まる＝足さない
    }

    /// <summary>(1688) 0 の 53：買い手の潜在量には飛ばした売り手へ足した量を足さない（足すのは売り手の側だけ）。盤面（A の余り＝X_lp の半分・買い手の国の船 1/4）。
    /// 期待は試験の算術だけ：買い手の潜在量＝（成約＋引く前の未充足）×重さ＝X_lp×重さ（飛ばした分の X_lp の半分×重さを足すと 1.5 倍になる）。</summary>
    [Fact]
    public void T5b_買い手の潜在量に飛ばしの足し分を足さない()
    {
        var b1 = MakeBuyerCapped();
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        var ma = b1.Sellers[0].Markets[b1.G]; ma.Stock = ma.TargetStock + x / 2;   // A の余り＝X_lp の半分＝飛ばした A へ足す量は X_lp の半分
        Clear(b1);
        double done = b1.Buyer.Markets[b1.G].LastImport;
        Assert.True(b1.Sellers[0].LastTradePotential > 1e-12, "前提：A（国の船 0）へ足した量が 0");
        Assert.Equal(1.0, b1.Sellers[0].LastTradePotential / (0.5 * x * wg), 6);   // 前提：足した量は X_lp の半分
        double unmetBefore = x - done;   // 引く前の買い手の側の未充足
        Assert.True(done > 1e-9 && unmetBefore > 0.25 * x, $"前提：買い手の国の船で絞られ未充足が残る盤面でない（成約 {done}・X_lp {x}）");
        Assert.Equal(1.0, b1.Buyer.LastTradePotential / (x * wg), 9);
        Assert.True(b1.Buyer.LastTradePotential < 1.25 * x * wg, "買い手の潜在量に飛ばしの足し分が入っている");
    }
}
