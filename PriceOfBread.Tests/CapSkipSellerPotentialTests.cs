using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>海の残りの無い売り手が、海の潜在量を残すこと（(1277) の T1〜T6 を (2378) c375lf の〈外した荷〉の規則へ書き直した・盤は同じ）。
/// 規則：海が使えずに外した売り手のうち、海の着値が〈選んだ最良の着値と買い手の値段の小さい方〉より安い物へ、欲しい量まで安い順に立てる。船の取り分が 0 の州も潜在量が立つので、次の四半期に容量が開く。
/// 盤面＝英仏の世界（ClearingScopeTests.Board の作り・海峡は陸でつながらない）・英の港の州が売り手（A が最安）・仏の 1 州だけが買い手・他の財は動かない・英の州の潜在量は最後の売り手だけ 1（A の取り分 0＝海の容量 0）。
/// 期待値は試験の中で市場の欄から組む。⚠突然変異（事前登録 m2378 の表）：最良と比べない・締めを外す・買い手の側へ書く、ほかは SeaLandFreightTests。</summary>
[Collection("Instruments")]
public class CapSkipSellerPotentialTests
{
    private sealed record Bd(MultiNationSim Sim, int G, List<Region> Sellers, Region Buyer, World Uk);

    /// <summary>売り手 n 州（英の港・価格 0.5・0.6…×世界の値段）・買い手は仏の 1 州。英の州の潜在量は最後の売り手だけ 1＝他の売り手は容量 0。</summary>
    private static Bd Make(int nSellers)
    {
        var (sim, g, sellers, buyersAll) = ClearingScopeTests.Board(nSellers); SeaBoard.Weight(sim);
        ClearingScopeTests.SetCalendar(sim, 1800, 1);
        var uk = sim.Nations[0].World;
        Assert.True(sellers.All(s => uk.Regions.Contains(s)), "売り手が英の州でない（盤面の前提の破れ）");
        double wp = sim.Market.Price[g];
        var buyer = buyersAll.First(r => !uk.Regions.Contains(r));
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                foreach (var mk in r.Markets) if (!ReferenceEquals(mk, r.Markets[g])) { mk.LastDemand = 0; mk.TargetStock = 0; mk.LastProduced = 0; mk.Stock = 0; }   // 他の財は売り手にも買い手にもならない
                if (sellers.Contains(r) || ReferenceEquals(r, buyer)) continue;
                var m = r.Markets[g]; m.LastDemand = 0; m.TargetStock = 0; m.Stock = 0; m.Price = wp;   // 買い手は 1 州だけ
            }
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) { r.PortCapacity = 0; r.LastSeaHaul = 0; }   // 重さの盤（港の待ちが全部残る）
        foreach (var r in uk.Regions) r.LastTradePotential = 0;
        sellers[^1].LastTradePotential = 1.0;   // 英の船腹の取り分は最後の売り手だけ＝他の売り手の容量は 0
        return new Bd(sim, g, sellers, buyer, uk);
    }

    /// <summary>買い手の X を買い手の自分の値段で読んだ値（事前登録 [1] の X_lp・Q＝P）。為替は rpT÷lp で約される。</summary>
    private static double XLp(Bd b)
    {
        var m = b.Buyer.Markets[b.G]; var c = b.Sim.Coef; double eps = c.PriceElasticity;
        var bw = b.Sim.Nations.First(n => n.World.Regions.Contains(b.Buyer)).World;
        double ratio = bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel / m.Price;
        double xNeed = m.TargetStock + m.LastDemand * Math.Pow(ratio, eps) - m.LastProduced - m.Stock;
        double d = m.LastDemand, buyP = m.Price / (bw.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel), payTop = b.Sellers.Max(s => s.Markets[b.G].Price * b.Sim.Nations[0].World.FxRate) / (m.Price * bw.FxRate) * buyP;
        Assert.True(OverbuyAheadTests.Star(buyP, 1.5 * payTop, m.Stock / d, (m.Stock + xNeed) / d) == (m.Stock + xNeed) / d, "前提：払いの安い盤＝必要の側で止まる（先読みは切らない）");
        return Math.Max(0, xNeed);
    }

    /// <summary>州の海の容量（重さの盤＝国の船×海の潜在量の取り分）。清算の前の盤面で読む。</summary>
    private static double SeaCap(World w, Region r) => w.ShipCapacity * Transport.SeaShare(Transport.ShareBasis(w, w.Coef), r, w.Coef);

    private static void Clear(Bd b) => b.Sim.Market.StepHold(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: true);

    /// <summary>次の四半期の最初の清算の前：流れの記帳を 0 へ・買い手の在庫を 0 へ（潜在量は残す＝次の取り分の入力）。</summary>
    private static void NextQuarter(Bd b)
    {
        foreach (var n in b.Sim.Nations) foreach (var r in n.World.Regions) { var m = r.Markets[b.G]; m.LastExport = 0; m.LastImport = 0; }
        var mb = b.Buyer.Markets[b.G]; mb.Stock = 0; mb.PrevImport = 1;
        ClearingScopeTests.SetCalendar(b.Sim, 1800, 2);
    }

    [Fact]
    public void T1_容量0で飛ばした売り手の潜在量はその行の量になる()
    {
        var b1 = Make(2);
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        double leftA = b1.Sellers[0].Markets[b1.G].Stock - b1.Sellers[0].Markets[b1.G].TargetStock;
        Assert.True(x > 1e-9, $"買い手の X_lp が 0（盤面の前提の破れ）{x}");
        var a1 = b1.Sellers[0];
        Assert.Equal(0.0, SeaCap(b1.Uk, a1));   // 前提：A の容量 0
        Clear(b1);
        Assert.True(b1.Buyer.Markets[b1.G].LastImport > 1e-9, "買い手が成約していない（行が走査されていない＝盤面の前提の破れ）");
        double expect = Math.Min(leftA, x) * wg;
        Assert.True(a1.LastTradePotential > 1e-12, $"A の潜在量が 0（{a1.LastTradePotential}）");
        Assert.Equal(1.0, a1.LastTradePotential / expect, 9);
    }

    [Fact]
    public void T2_次の四半期に取り分と容量が開き成約する()
    {
        var b1 = Make(2);
        var a1 = b1.Sellers[0];
        Clear(b1); NextQuarter(b1);
        Assert.True(SeaCap(b1.Uk, a1) > 1e-9, $"次の四半期の A の容量が 0（{SeaCap(b1.Uk, a1)}）");
        Clear(b1);
        Assert.True(a1.Markets[b1.G].LastExport > 1e-9, $"次の四半期に A が売れていない（{a1.Markets[b1.G].LastExport}）");
    }

    [Fact]
    public void T4_同じ行の2人目の容量0の売り手は行の残りの量だけ()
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
            var q = Instruments.CapskipPeek(b.Uk); var qb = Instruments.CapskipPeek(b.Sim.Nations.First(n => n.World.Regions.Contains(b.Buyer)).World);
            Assert.NotNull(q); Assert.NotNull(qb);
            Assert.True(b.Sellers[0].LastTradePotential > 1e-12, "前提：A の潜在量が 0");
            Assert.Equal(1.0, q![Instruments.CkCutSeller] / b.Sellers[0].LastTradePotential, 9);
            Assert.Equal(0.0, qb![Instruments.CkCutBuyer]);   // 買い手の海は使えた
            Assert.True(qb[Instruments.CkSeaW] > 0 && qb[Instruments.CkLandW] == 0, "成約は海の道だけの盤");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>買い手の国の船腹を、買い手の容量が X_lp の 1/4 になるように置く（容量は船腹に比例）。比は同じ盤面を船腹 1 で 1 回清算して読む。</summary>
    private static Bd MakeBuyerCapped()
    {
        var p = Make(2); var bwP = p.Sim.Nations.First(n => n.World.Regions.Contains(p.Buyer)).World;
        bwP.ShipCapacity = 1.0; double x = XLp(p);
        double capAt1 = SeaCap(bwP, p.Buyer);
        Assert.True(capAt1 > 1e-12, $"買い手の容量が船腹 1 で 0（盤面の前提の破れ）{capAt1}");
        var b = Make(2); var bw = b.Sim.Nations.First(n => n.World.Regions.Contains(b.Buyer)).World;
        bw.ShipCapacity = 0.25 * x * Catalog.TransportWeight(b.G) / capAt1;
        return b;
    }

    [Fact]
    public void T5_同じ行の次の売り手の側の未充足は飛ばした売り手へ足した量を引き買い手の側は変えない()
    {
        var b1 = MakeBuyerCapped();
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        Clear(b1);
        double done1 = b1.Sellers[1].Markets[b1.G].LastExport;
        Assert.True(done1 > 1e-9 && done1 < 0.5 * x, $"B の成約が買い手の容量で絞られていない（盤面の前提の破れ）done={done1} X={x}");
        Assert.True(b1.Sellers[0].LastTradePotential > 1e-12, "旗 1 で A の潜在量が 0");
        double rowShadow = (b1.Sellers[0].LastTradePotential + b1.Sellers[1].LastTradePotential) / wg - done1;   // 売り手の側の行の和−実際の成約
        Assert.True(rowShadow <= x * (1 + 1e-9), $"売り手の側の行の和−成約が X_lp を超えた {rowShadow} > {x}");
    }

    [Fact]
    public void T6_値段の門で止まる容量0の売り手には足さない()
    {
        var b1 = Make(2);
        foreach (var bb in new[] { b1 }) { var ma = bb.Sellers[0].Markets[bb.G]; ma.Price = 20.0 * bb.Sim.Market.Price[bb.G]; }   // A の値段を買い手（8×）より上へ＝A は B の後ろに並ぶ
        var a1 = b1.Sellers[0];
        Assert.Equal(0.0, SeaCap(b1.Uk, a1));   // 前提：A の容量 0
        Clear(b1);
        Assert.True(b1.Buyer.Markets[b1.G].LastImport > 1e-9, "買い手が成約していない（行が走査されていない＝盤面の前提の破れ）");
        Assert.Equal(0.0, a1.LastTradePotential);   // 値段の門で止まる＝足さない
    }

    /// <summary>(1688) 0 の 53：買い手の潜在量には飛ばした売り手へ足した量を足さない（足すのは売り手の側だけ）。盤面（A の余り＝X_lp の半分・買い手の容量 1/4）。
    /// 期待は試験の算術だけ：買い手の潜在量＝（成約＋引く前の未充足）×重さ＝X_lp×重さ（飛ばした分の X_lp の半分×重さを足すと 1.5 倍になる）。</summary>
    [Fact]
    public void T5b_買い手の潜在量に飛ばしの足し分を足さない()
    {
        var b1 = MakeBuyerCapped();
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        var ma = b1.Sellers[0].Markets[b1.G]; ma.Stock = ma.TargetStock + x / 2;   // A の余り＝X_lp の半分＝飛ばした A へ足す量は X_lp の半分
        Clear(b1);
        double done = b1.Buyer.Markets[b1.G].LastImport;
        Assert.True(b1.Sellers[0].LastTradePotential > 1e-12, "前提：A（容量 0）へ足した量が 0");
        Assert.Equal(1.0, b1.Sellers[0].LastTradePotential / (0.5 * x * wg), 6);   // 前提：足した量は X_lp の半分
        double unmetBefore = x - done;   // 引く前の買い手の側の未充足
        Assert.True(done > 1e-9 && unmetBefore > 0.25 * x, $"前提：買い手の容量で絞られ未充足が残る盤面でない（成約 {done}・X_lp {x}）");
        Assert.Equal(1.0, b1.Buyer.LastTradePotential / (x * wg), 9);
        Assert.True(b1.Buyer.LastTradePotential < 1.25 * x * wg, "買い手の潜在量に飛ばしの足し分が入っている");
    }
}
