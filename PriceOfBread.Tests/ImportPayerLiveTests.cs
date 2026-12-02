using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(863) c71ip 輸入の払い手（旗 ImportPayerLive は (1539) で旗ごと削除・払い手は常に商人の POP があればその 1 POP＝今の形）の番人。
/// 盤面＝ジェノヴァとトスカーナ（TradeClearingTests と同じ）で、買い手の州を 1 つだけ立てる（ほかの州は需要 0・在庫が目標どおり）＝払いの出所をその州に閉じる。
/// 人の居ない商人（人数 0）がその 1 POP として払う。計器の清算の頭は州の状態と人の居る POP の予算を自分で数える。
/// ⚠突然変異は (1539) の mutation.txt。</summary>
[Collection("Instruments")]
public class ImportPayerLiveTests
{
    private static (MultiNationSim sim, int good, Region buyer, Pop merchant) Make()
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        sim.Coef.ClearingIdleSearchQuarters = 1;
        var gd = sim.Nations[0].World.Region.Goods
            .First(g => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain
                        && Array.IndexOf(sim.Coef.MilitaryExportGoods, g.Id) < 0);
        double wp = sim.Market.Price[gd.Id];
        var all = new List<Region>();
        foreach (var n in sim.Nations)
        {
            n.World.Tariff = 0;
            n.World.RailCapacity = 1e9; foreach (var rgT in n.World.Regions) rgT.RailTrack = 0; n.World.ShipCapacity = 1e9;   // (1097) 旗 RailByRegion＝1：鉄道は州の線路＝準備に州の線路の行を足した（旗 0 の欄の書きは残す・★(743) ①）・この盤面は線路 0（買い手の州の他の POP の貯蓄が動かないことを確かめる＝線路の運賃を立てない＝旗 0 の未発見の盤面と同じ）
            foreach (var r in n.World.Regions) all.Add(r);
        }
        var ports = all.Where(r => r.IsPort).ToList();
        Assert.True(ports.Count >= 2, "前提が崩れた：港州が 2 つ要る");
        var seller = ports[0];
        var buyer = all.First(r => !ReferenceEquals(r, seller) && r.MerchantPopIndex >= 0 && r.MerchantPopIndex < r.Pops.Count
                                   && r.Pops.Count(p => p.Size > 1e-6 && !ReferenceEquals(p, r.Pops[r.MerchantPopIndex])) >= 2);
        foreach (var r in all)
        {
            var m = r.Markets[gd.Id];
            m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0;
            if (ReferenceEquals(r, seller)) { m.Price = 0.5 * wp; m.Stock = 5000; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 10; }
            else if (ReferenceEquals(r, buyer)) { m.Price = 2.0 * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; }
            else { m.Price = wp; m.Stock = 0; m.TargetStock = 0; }
        }
        foreach (var r in all) foreach (var p in r.Pops) { p.Debt = new MoneyStock(0); if (p.Size > 1e-6) p.SetSavings(Math.Max(p.Savings.Value, 1e4)); }
        var mer = buyer.Pops[buyer.MerchantPopIndex];
        mer.Size = 0; mer.SetSavings(1e7);   // 人の居ない商人（階級が絶えた）＝在庫は大きい・債務 0
        return (sim, gd.Id, buyer, mer);
    }

    private static Dictionary<Pop, double> Snap(MultiNationSim sim)
    {
        var d = new Dictionary<Pop, double>(ReferenceEqualityComparer.Instance);
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Pops) d[p] = p.Savings.Value;
        return d;
    }
    private static double HouseholdLoans(MultiNationSim sim) => sim.Nations.Sum(n => n.World.Bank!.HouseholdLoans.Value);

    [Fact]
    public void 旗0は人の居ない商人が1POPとして払う_今の形()
    {
        var (sim, g, buyer, mer) = Make();
        var before = Snap(sim);
        sim.Market.Step(sim.Nations, sim.Coef);
        Assert.True(buyer.Markets[g].LastImport > 1e-9, "前提が崩れた：買い手の州が輸入していない");
        Assert.True(mer.Savings.Value < before[mer], "旗 0 で人の居ない商人が払っていない（今の形が変わった）");
        foreach (var p in buyer.Pops) if (!ReferenceEquals(p, mer)) Assert.Equal(before[p], p.Savings.Value);   // 商人以外は払わない
    }

    [Fact]
    public void 計器の清算の頭は州の状態と人の居るPOPの予算を自分で数える()
    {
        bool saved = Instruments.On;
        Instruments.On = true;
        try
        {
            var (sim, g, buyer, mer) = Make();
            double live0 = buyer.Pops.Where(p => p.Size > 1e-12).Sum(p => Math.Max(0, p.Savings.Value));
            var a0 = Instruments.CearnAccOf(buyer);
            int k0 = a0?.ImpKind ?? 0; double b0 = a0?.ImpBudget ?? 0;
            sim.Market.Step(sim.Nations, sim.Coef);
            var a = Instruments.CearnAccOf(buyer);
            Assert.NotNull(a);
            Assert.Equal(2, a!.ImpKind);                                                         // 商人の POP の人数 ≦1e-12
            Assert.True(Math.Abs(a.ImpBudget - b0 - live0) <= 1e-9 * Math.Max(1, live0), $"予算 {a.ImpBudget - b0} ≠ 人の居る POP の在庫の和 {live0}");
            mer.Size = 1.0; mer.Debt = new MoneyStock(0);
            sim.Market.Step(sim.Nations, sim.Coef);
            Assert.Equal(1, a.ImpKind);
            Assert.True(double.IsPositiveInfinity(a.ImpBudget), "債務 0 の人の居る商人の予算が ∞ でない");
        }
        finally { Instruments.On = saved; }
    }
}
