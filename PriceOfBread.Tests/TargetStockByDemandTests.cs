using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1510) c167tf 旗 TargetStockByDemand の単体の機構の試験（事前登録 measurements/m1510_20261202_prereg_tf.txt §2）。
/// 旧：在庫の目標＝max(床 1, TargetStockBuffer×需要)（MarketFlow）・望ましい在庫＝max(床 1, DesiredInventoryCover×需要)（EconomyStep.InventoryAdjust）＝需要 0.0001 の財でも目標は 1。
/// 新：目標＝TargetStockBuffer×需要・望ましい在庫＝DesiredInventoryCover×需要（床を外す・新しい係数も状態も 0）。
/// 盤面＝ClearingScopeTests.Board（英仏の世界・売り手 1 州・買い手 1 州）。期待値は試験の中で係数と、試験が置いた需要から組む（エンジンの関数を呼ばない）。
/// ⚠突然変異（事前登録 §3 の表）：μ1 MarketFlow の max を戻す → T1〜T5 赤／μ2 InventoryAdjust だけ旧 → T3 赤／μ3 旗 0 → T1〜T5 赤（T5 は腕の前の反証の低の直しで足した）。
public class TargetStockByDemandTests
{
    private sealed record Bd(MultiNationSim Sim, int G, Region Seller, Region Buyer, World Bw);

    private static Bd Make()
    {
        var (sim, g, sellers, buyers) = ClearingScopeTests.Board(1, nBuyers: 1);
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
        return new Bd(sim, g, sellers[0], buyer, bw);
    }

    /// <summary>需要の小さい財を並べた州（買い手の州・他の財は 0）。財ごとの需要は 0.0001〜0.01。</summary>
    private static (Bd b, List<(int g, double d)> rows) SmallRegion()
    {
        var b = Make();
        double[] ds = [0.0001, 0.001, 0.002, 0.005, 0.01];
        var goods = b.Buyer.Goods.Where(x => x.Id != b.G).Take(ds.Length).Select(x => x.Id).ToList();
        Assert.Equal(ds.Length, goods.Count);
        var rows = new List<(int, double)>();
        for (int i = 0; i < ds.Length; i++)
        {
            var m = b.Buyer.Markets[goods[i]];
            m.LastDemand = ds[i]; m.LastProduced = 0; m.Stock = 0; m.TargetStock = 0;
            rows.Add((goods[i], ds[i]));
        }
        return (b, rows);
    }

    /// <summary>T1：需要 0.0001〜0.01 の財が並ぶ小さい州で、値の式の 1 日の後の在庫の目標＝TargetStockBuffer×需要（1 より小さい）。旗 0 は床の 1 で赤。</summary>
    [Fact]
    public void T1_在庫の目標は需要に比例する()
    {
        var (b, rows) = SmallRegion();
        var c = b.Bw.Coef;
        Assert.True(c.TargetStockBuffer > 0, $"前提：TargetStockBuffer {c.TargetStockBuffer} が正");
        MarketFlow.StepGoods(b.Buyer, c, 1);
        foreach (var (g, d) in rows)
        {
            var m = b.Buyer.Markets[g];
            double expect = c.TargetStockBuffer * d;
            Assert.True(m.TargetStock == expect, $"財 {g} 需要 {d}：目標 {m.TargetStock} が TargetStockBuffer×需要 {expect} でない（旧の床なら {Math.Max(c.TargetStockFloor, expect)}）");
            Assert.True(m.TargetStock < 1, $"財 {g} 需要 {d}：目標 {m.TargetStock} が 1 以上（床が残っている）");
        }
    }

    /// <summary>T2：作り手の居ない買い手の州で、1 回の清算の輸入が需要に比例する（需要を 10 倍にすると輸入も 10 倍）。
    /// 値段は参照の 1/9（rpT÷lp＝9＝需要の倍率の側では xNeed が xPrice より小さい＝在庫の目標の項が買いの量を決める側）・在庫 0・産出 0。
    /// 新：輸入＝入手率×min(需要×9, 目標＋需要×3)＝入手率×4×需要。旧：需要 0.09 は min(0.81, 1.27)＝0.81・需要 0.9 は min(8.1, 3.7)＝3.7＝比 4.6 で赤。</summary>
    [Fact]
    public void T2_1回の清算の輸入は需要に比例する()
    {
        double Imp(double d)
        {
            var b = Make();
            var m = b.Buyer.Markets[b.G];
            var ms = b.Seller.Markets[b.G];
            double wp = b.Sim.Market.Price[b.G];
            ms.Price = 0.005 * wp;   // 売り手は十分に安い（着値が買い手の値段を下回る）
            m.LastDemand = d; m.LastProduced = 0; m.Stock = 0; m.TargetStock = 0;
            MarketFlow.StepGoods(b.Buyer, b.Bw.Coef, 1);   // 目標は値の式が置く
            double rp = b.Bw.Region.GoodOf(b.G)!.RefPrice;
            m.Price = rp * b.Buyer.PriceLevel / 9.0;   // rpT÷lp＝9 に置き直す（1 日の値の動きを消す）
            m.Stock = 0; m.LastImport = 0;
            Assert.True(m.TargetStock > 0, $"前提：目標 {m.TargetStock} が正");
            b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: true);
            Assert.True(m.LastImport > 0, $"前提の破れ：需要 {d} の買い手に輸入が届かない（盤面の売り手と着値）");
            return m.LastImport;
        }
        double lo = Imp(0.09), hi = Imp(0.9);
        Assert.True(Math.Abs(hi / lo / 10.0 - 1) < 1e-6, $"輸入の比 {hi / lo}（需要 0.09→0.9）が 10 でない：{lo} → {hi}");
    }

    /// <summary>T3：InventoryAdjust の望ましい在庫が値の式の目標（DesiredInventoryCover×需要）から州の傷みを引いた値（(2061) c303lb）。需要 0.005・在庫 0.01（需要の 2 倍＝過剰の側）。
    /// 期待＝max(0, 1＋InventoryAdjustGain×(D−S)÷(D＋S＋1e-9))・D＝DesiredInventoryCover×需要＝値の式が置いた目標。旗 0 は D＝1（不足の側）で赤。InventoryAdjust だけ旧（μ2）も赤。</summary>
    [Fact]
    public void T3_望ましい在庫は目標から傷みを引いた値()
    {
        var b = Make();
        var c = b.Bw.Coef;
        var m = b.Buyer.Markets[b.G];
        double d = 0.005, s = 0.01;
        m.LastDemand = d; m.LastProduced = 0; m.Stock = s; m.TargetStock = 0;
        Assert.True(c.InventoryAdjustGain > 0, $"前提：InventoryAdjustGain {c.InventoryAdjustGain} が正（0 なら項が消える）");
        Assert.True(c.DesiredInventoryCover == c.TargetStockBuffer, "前提：DesiredInventoryCover と TargetStockBuffer が一致（定常でギャップ 0 の対）");
        MarketFlow.StepGoods(b.Buyer, c, 1);
        double desired = c.DesiredInventoryCover * d;
        Assert.True(m.TargetStock == desired, $"値の式の目標 {m.TargetStock} が DesiredInventoryCover×需要 {desired} でない");
        // (2061) c303lb 線 B（B9）：計画の側の望む在庫は州の傷みで持てない分を除く（望む在庫×(1−州の傷み)）。値の式の目標（上の TargetStock）は変えない＝2 つの定義に割れるのは記録（lineB.md・t1_fix4 B9）。
        double desiredInv = desired * (1.0 - EconomyStep.RegionWearRate(b.Buyer, b.G, c));
        double expect = Math.Max(0.0, 1.0 + c.InventoryAdjustGain * ((desiredInv - s) / (desiredInv + s + 1e-9)));
        double got = EconomyStep.InventoryAdjust(b.Buyer, b.G, c);
        Assert.True(Math.Abs(got - expect) < 1e-12, $"InventoryAdjust {got} が 望ましい在庫＝{desiredInv} の値 {expect} と違う（床 1 なら {Math.Max(0.0, 1.0 + c.InventoryAdjustGain * ((1.0 - s) / (1.0 + s + 1e-9)))}）");
        Assert.True(got < 1.0, $"在庫が望ましい在庫の 2 倍なのに産出目標の乗数 {got} が 1 以上");
    }

    /// <summary>T4：需要 0・産出が正・在庫が正の行で、目標は 0・値は上へ押されない（在庫の項は負＝在庫が過剰）。旗 0 は目標 1 で赤（値の判定は需給の項が勝つので旗 0 でも緑＝向きは T5 で見る）。</summary>
    [Fact]
    public void T4_需要0で産出正の行は値が上へ押されない()
    {
        var b = Make();
        var m = b.Buyer.Markets[b.G];
        m.LastDemand = 0; m.LastProduced = 0.5; m.Stock = 0.2; m.TargetStock = 0;
        double p0 = m.Price;
        MarketFlow.StepGoods(b.Buyer, b.Bw.Coef, 1);
        Assert.True(m.TargetStock == 0, $"需要 0 の行の目標 {m.TargetStock} が 0 でない");
        Assert.True(m.Price <= p0, $"需要 0・産出正の行で値が上がった {p0} → {m.Price}");
        Assert.True(double.IsFinite(m.Price) && m.Price > 0, $"値 {m.Price} が有限の正でない");
    }

    /// <summary>T5（腕の前の反証の低の直し）：需要＝産出＝0.01（需給の項＝0）・在庫 0.2（需要の 20 倍・旧の床 1 より下）の行で、値が下がる＝在庫の項が向きを決める盤面。
    /// 新：目標 0.01＜在庫＝在庫の項は負＝値は下がる。旧：目標 1＞在庫＝在庫の項は正＝値が上がる（旗 0・μ1・μ3 で赤）。</summary>
    [Fact]
    public void T5_小さい需要で在庫が過剰なら値は下がる()
    {
        var b2 = Make();
        var m2 = b2.Buyer.Markets[b2.G];
        const double d2 = 0.01;
        m2.LastDemand = d2; m2.LastProduced = d2; m2.LastImport = 0; m2.LastExport = 0; m2.Stock = 0.2; m2.TargetStock = 0;
        // 値を参照（RefPrice×物価水準）に置く＝弾力の項が需給の項を 0 から動かさない（値が参照より上だと需給の項が負になり、旧の規則でも下がる）。
        m2.Price = b2.Buyer.Goods.First(x => x.Id == b2.G).RefPrice * b2.Buyer.PriceLevel;
        double q0 = m2.Price;
        MarketFlow.StepGoods(b2.Buyer, b2.Bw.Coef, 1);
        Assert.True(m2.Price < q0, $"在庫が目標の 20 倍の行で値が下がらない {q0} → {m2.Price}");
        Assert.True(Math.Abs(m2.TargetStock - b2.Bw.Coef.TargetStockBuffer * d2) <= 1e-12, $"目標 {m2.TargetStock} が Buffer×需要でない");
    }
}
