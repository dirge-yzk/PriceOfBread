using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1737) 線 c219tl：技術水準の生産性の括弧（World.TechProductivity の (1＋min(TL,2)＋0.3×max(0,TL−2))）と旗 TechProductivityBracketOff・
/// 逓減の定数 2 つ・投資の技術の梃子（IndTechLeverage）・計器 Hdroom の写しを消した線の番人＝機構と不変条件。事前登録 measurements/m1737_20261209_prereg_tl.txt §4。
/// 台帳 A016・作者 2026-10-16「これらは既に経済側に機能しているので、それを集計してバフ/デバフを与えるのは全て二重計上」。
/// 期待値は手計算の数のリテラルか、同じ盤面の 2 つのシミュの比べ（実装の関数から期待値を作らない）。</summary>
public class TechBracketRemovalTests
{
    private const ulong Seed = 41;

    private static Simulation Britain() => new(NationConfig.Britain().ToScenario(Seed), new NullAgent());

    /// <summary>工場・農・鉱山の作り手＝人力（労働力・農業労働・高度労働）と役務の外。</summary>
    private static bool Physical(Producer p)
        => p.GoodId != Catalog.LaborId && p.GoodId != Catalog.FarmLaborId && p.GoodId != Catalog.AdvLaborId
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service;

    /// <summary>全ての州で EconomyStep.Run を 1 回（Simulation の月次と同じ呼び口＝倍は TechProductivity）。</summary>
    private static void RunAllRegions(World w)
    {
        foreach (var r in w.Regions) EconomyStep.Run(r, w.Coef, w.TechProductivity(r), w.Bank, w);
    }

    // ---- T3 陽性の対照：労働時間と罷業は残る -------------------------------------------------------------------------
    [Fact]
    public void T3_労働時間と罷業は能力を下げる_陽性の対照()
    {
        var w = Britain().World; var r = w.Region;
        var c = w.Coef;
        c.LaborFatigueExp = 1.0; c.LaborFatiguePenalty = 0.03; c.StrikeProductionHit = 0;
        w.LaborUnion = LaborUnionLaw.Illegal;
        w.WorkHoursValue = 14.0; Assert.Equal(0.94, w.TechProductivity(r), 12);          // 1×(1−0.03×2)
        w.WorkHoursValue = 12.0; Assert.Equal(12.0 / 14.0, w.TechProductivity(r), 12);   // (12÷14)^1×1
        w.WorkHoursValue = 14.0;
        c.StrikeProductionHit = 0.5; c.StrikeMilitancyThreshold = 0.0;
        foreach (var p in r.Pops) p.Militancy = 0.8;
        w.LaborUnion = LaborUnionLaw.Tolerated;
        Assert.Equal(0.564, w.TechProductivity(r), 12);                                  // 0.94×(1−0.8×0.5)

        // 同じ種の 2 つのシミュで罷業のありとなし（闘争度は両方に置く）：罷業ありの作り手の能力が下がる
        var on = Britain(); on.Run(1);
        var off = Britain(); off.Run(1);
        foreach (var s in new[] { on, off })
        {
            s.World.LaborUnion = LaborUnionLaw.Tolerated; s.World.Coef.StrikeMilitancyThreshold = 0.0;
            foreach (var rr in s.World.Regions) foreach (var p in rr.Pops) p.Militancy = 0.8;
        }
        on.World.Coef.StrikeProductionHit = 0.5; off.World.Coef.StrikeProductionHit = 0;
        RunAllRegions(on.World); RunAllRegions(off.World);
        double sumOn = 0, sumOff = 0; int lower = 0;
        for (int i = 0; i < on.World.Regions.Count; i++)
        {
            var pa = on.World.Regions[i].Producers; var pb = off.World.Regions[i].Producers;
            for (int k = 0; k < pa.Count; k++)
            {
                if (!Physical(pa[k])) continue;
                sumOn += pa[k].Capacity; sumOff += pb[k].Capacity;
                if (pa[k].Capacity < pb[k].Capacity * (1 - 1e-9)) lower++;
            }
        }
        Assert.True(lower >= 1 && sumOn < sumOff * (1 - 1e-9), $"罷業で能力が下がらない（下がった作り手 {lower}・和 {sumOn} 対 {sumOff}）");
    }

    // ---- T4 計器 Hdroom の収益の持ち分は本体と一致する -----------------------------------------------------------------
    [Fact]
    public void T4_計器の収益の持ち分は本体と一致する()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789);
        int positive = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; var c = w.Coef;
            c.IndProductivityGain = 1.2; c.IndProductivityScale = 2.5; c.IndCapitalCost = 0.7;
            int i = 0;
            foreach (var r in w.Regions) { r.Industrialization = 0.3 * (i++ % 4); r.OldVintageCapital = 0; r.StrandedVintage = 0; }
            var h = Instruments.HdroomCount(w, c);
            double engine = w.ModernizeReturnShare();
            Assert.True(h.Eligible >= 1, $"前提：適格の州がある（{h.Eligible}）");
            Assert.True(Math.Abs(h.ShareW - engine) <= 1e-12, $"計器 {h.ShareW} と本体 {engine} が違う");
            if (engine > 0) positive++;
        }
        Assert.True(positive >= 1, "持ち分が正の国が無い（一致が 0＝0 の空振り）");
    }

    // ---- T5 2 国で保存され非有限が無い -----------------------------------------------------------------------------------
    [Fact]
    public void T5_二国でお金と人口が保存され非有限が無い()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789);
        sim.StartWarmup();
        var checks = sim.Nations.Select(n => (n.World, Money: new MoneyConservation(n.World), Pop: new PopulationConservation(n.World))).ToList();
        var ex = Record.Exception(() => { sim.StepQuarter(); sim.StepQuarter(); });
        Assert.Null(ex);
        int nonFinite = 0, producers = 0;
        foreach (var (w, money, pop) in checks)
        {
            money.Check(w); pop.Check(w);
            foreach (var r in w.Regions)
            {
                double m = w.TechProductivity(r);
                if (!double.IsFinite(m) || m < 0) nonFinite++;
                foreach (var p in r.Producers) { producers++; if (!double.IsFinite(p.Capacity) || p.Capacity < 0) nonFinite++; }
            }
        }
        Assert.Equal(0, nonFinite);
        Assert.True(producers > 100, $"調べた作り手が少ない（{producers}）");
    }
}
