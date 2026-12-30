using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>海の残りの無い売り手が、海の潜在量を残すこと（(1277) の T1〜T6 を (2378) c375lf の〈外した荷〉の規則へ書き直した・盤は同じ）。
/// 規則：海が使えずに外した売り手のうち、海の着値が〈選んだ最良の着値と買い手の値段の小さい方〉より安い物へ、欲しい量まで安い順に立てる。船の無い国の荷も潜在量が立つので、船の目標に入る。
/// 盤面＝フランス・ポルトガル・イギリス（イギリスは陸でつながらない）。売り手＝フランスの港（A が最安）と、最後の 1 人だけポルトガルの港。買い手＝イギリスの港 1 つ。他の財は動かない。閉じる盤ではフランスとイギリスの船が 0（海の荷は両端のどちらの国の船でも運べるので、フランスとイギリスの間だけが閉じ、ポルトガルの売り手は自国の船で運べる）。
/// 期待値は試験の中で市場の欄から組む。⚠突然変異（事前登録 m2378 の表）：最良と比べない・締めを外す・買い手の側を縮めない、ほかは SeaLandFreightTests。</summary>
[Collection("Instruments")]
public class CapSkipSellerPotentialTests
{
    private sealed record Bd(MultiNationSim Sim, int G, List<Region> Sellers, Region Buyer, World Fr, World Uk);

    /// <summary>売り手 n 州（価格 0.5・0.6…×世界の値段・在庫は厚い）：初めの n−1 人はフランスの港、最後の 1 人はポルトガルの港。買い手はイギリスの 1 州。closed＝フランスとイギリスの船 0（ポルトガルの船は余る）。</summary>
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
        var fr = sim.Nations[0].World; if (closed) fr.ShipCapacity = sim.Nations[2].World.ShipCapacity = 0;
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
        Assert.Equal(1.0, b1.Buyer.LastTradePotential / (x * wg), 9); Assert.Equal(b1.Buyer.Markets[b1.G].LastImport / x, b1.Buyer.LastTradeThrottle, 9); Assert.InRange(b1.Buyer.LastTradeThrottle, 0.1, 0.9);   // 買い手の側は、ポルトガルの船で届いた分＋まだ欲しい分＝欲しい量ちょうど（安い売り手の通らなかった荷を重ねて数えない。高い売り手からは、払いが割らない所で止まる）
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
            Assert.Equal(1.0, (qb![Instruments.CkCutBuyer] + qb[Instruments.CkSeaW]) / b.Buyer.LastTradePotential, 9);   // 買い手の側＝届いた分＋まだ欲しい分
            Assert.True(qb[Instruments.CkSeaW] > 0 && qb[Instruments.CkLandW] == 0, "成約は海の道だけの盤");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>買い手の国の船だけを、欲しい量の 1/4 の重さに置く（売り手の 2 国は船 0）。</summary>
    private static Bd MakeBuyerCapped() { var b = Make(2); b.Uk.ShipCapacity = 0.25 * XLp(b) * Catalog.TransportWeight(b.G); b.Sim.Nations[1].World.ShipCapacity = 0; return b; }

    /// <summary>T5：買い手の国の船だけが足りずに在る盤。安い A の荷が途中まで通り、船が尽きた後の残りは A の通らなかった荷に立つ。行の和は欲しい量ちょうどで、高い B には立たない。買い手の側も同じ量。</summary>
    [Fact]
    public void T5_船が途中で尽きた行の通らなかった荷は両側とも欲しい量まで()
    {
        var b1 = MakeBuyerCapped();
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        Clear(b1);
        double done1 = b1.Sellers[0].Markets[b1.G].LastExport;
        Assert.True(done1 > 1e-9 && done1 < 0.5 * x, $"A の成約が船で絞られていない（盤面の前提の破れ）done={done1} X={x}");
        Assert.Equal(1.0, b1.Sellers[0].LastTradePotential / (x * wg), 9); Assert.Equal(0.0, b1.Sellers[1].LastTradePotential);
        Assert.Equal(1.0, b1.Buyer.LastTradePotential / (x * wg), 9);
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

    /// <summary>T5b：T5 の盤で、A の余りを欲しい量の半分にする。A は半分（通った分＋通らなかった分）、残りの半分は B の通らなかった荷。買い手の側は欲しい量ちょうど（売り手の側に立てた分を重ねて数えると 1 を超える）。</summary>
    [Fact]
    public void T5b_買い手の潜在量は欲しい量ちょうど()
    {
        var b1 = MakeBuyerCapped();
        double x = XLp(b1); double wg = Catalog.TransportWeight(b1.G);
        var ma = b1.Sellers[0].Markets[b1.G]; ma.Stock = ma.TargetStock + x / 2;
        Clear(b1);
        double done = b1.Buyer.Markets[b1.G].LastImport;
        Assert.True(done > 1e-9 && x - done > 0.25 * x, $"前提：船で絞られ未充足が残る盤面でない（成約 {done}・X_lp {x}）");
        foreach (var r in b1.Sellers) Assert.Equal(1.0, r.LastTradePotential / (0.5 * x * wg), 6);
        Assert.Equal(1.0, b1.Buyer.LastTradePotential / (x * wg), 9);
    }

    /// <summary>T7：予算が A の荷 5 単位分しか無い買い手（返し残しのある商人）。安い A は運べず、その予算で高い B から海で買う（B の値段は A の 1.2 倍＝5÷1.2 より少し少ない量）。予算はもう残らないので、買い手の側の通らなかった荷は 0＝荷は届いた分だけ。A の側は望まれた 5。</summary>
    [Fact]
    public void T7_予算を使い切った買い手の側には通らなかった荷が残らない()
    {
        var b = Make(2); double wg = Catalog.TransportWeight(b.G), fx = b.Uk.FxRate, unit = b.Sellers[0].Markets[b.G].Price * b.Fr.FxRate / fx; var p = b.Buyer.MerchantPop!;
        foreach (var c in b.Sim.Nations.Select(n => n.World.Coef).Append(b.Sim.Coef)) { c.FreightRatePer10Mm = 0; c.PortFeeRate = 0; }
        foreach (var q in b.Buyer.Pops) q.Debt = default; p.SetSavings(5 * unit); p.Debt = new MoneyStock(1e12 * unit);
        Clear(b); double got = b.Buyer.Markets[b.G].LastImport; Assert.True(got > 0 && got < 5, $"盤の前提：予算で止まる（{got}）");
        Assert.Equal(1.0, b.Buyer.LastTradePotential / (got * wg), 6); double a = b.Sellers[0].LastTradePotential / wg; Assert.True(a > got && a <= 5 * (1 + 1e-9), $"A の望まれた量 {a}");
    }

    /// <summary>T8：先月の相手 A だけの探しで欲しい量の全部が通らず（フランスとイギリスの船が尽きた）、全部の売り手を見直す時、ポルトガルの船で運べる B は飛ばさずに買う。</summary>
    [Fact]
    public void T8_欲しい量を立て終えた行でも船の残る国の売り手からは買う()
    {
        var b = Make(2, closed: false); Clear(b); var m = b.Buyer.Markets[b.G]; Assert.Same(b.Sellers[0], Assert.Single(m.ClearPartners!)); double want = m.TargetStock;
        m.Stock = 0; m.LastImport = 0; m.PrevImport = 1; foreach (var q in b.Buyer.Pops) q.Debt = default; b.Fr.ShipCapacity = b.Uk.ShipCapacity = 0;
        b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: false);
        Assert.Equal(0.0, b.Buyer.LastTradeThrottle < 1 ? 1.0 : 0.0); Assert.True(m.LastImport >= 0.5 * want && want > 0, $"B からの荷 {m.LastImport}"); Assert.True(b.Sellers[1].Markets[b.G].LastExport > 0);
    }
}
