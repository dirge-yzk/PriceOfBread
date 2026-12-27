using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1737) 線 c219tl：技術水準の生産性の括弧（消した World.TechProductivity の (1＋min(TL,2)＋0.3×max(0,TL−2))）と旗 TechProductivityBracketOff・
/// 逓減の定数 2 つ・投資の技術の梃子（IndTechLeverage）・計器 Hdroom の写しを消した線の番人＝機構と不変条件。事前登録 measurements/m1737_20261209_prereg_tl.txt §4。
/// 台帳 A016・作者 2026-10-16「これらは既に経済側に機能しているので、それを集計してバフ/デバフを与えるのは全て二重計上」。
/// 期待値は手計算の数のリテラルか、同じ盤面の 2 つのシミュの比べ（実装の関数から期待値を作らない）。</summary>
public class TechBracketRemovalTests
{
    private const ulong Seed = 41;

    private static Simulation Britain() => new(NationConfig.Britain().ToScenario(Seed), new NullAgent());

    // ---- T3 実の労働時間は工場の能力を動かさない（法は工場の労働力の財だけに掛かる＝LawHoursFactoryOnlyTests）・(1849) 罷業の乗数は消した（台帳 A079） ----
    // この試験は EconomyStep.Run に 1.0 を直に渡す。Simulation の呼び所の配線は LawHoursFactoryOnlyTests の ④（本体を 1 か月）が見る。
    [Fact]
    public void T3_実の労働時間も闘争度も工場の能力を動かさない()
    {
        double[] Caps(double hours, LaborUnionLaw union, double militancy)
        {
            var w = Britain().World; var r = w.Region;
            w.WorkHoursValue = hours; w.LaborUnion = union;
            foreach (var p in r.Pops) p.Militancy = militancy;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return r.Producers.Where(FactoryEquipment.Eligible).Select(p => p.Capacity).ToArray();
        }
        var a = Caps(14.0, LaborUnionLaw.Illegal, 0.0);
        Assert.True(a.Count(x => x > 0) >= 5, "前提：能力の立つ工場が少ない");
        Assert.Equal(a, Caps(8.0, LaborUnionLaw.Illegal, 0.0));
        Assert.Equal(a, Caps(14.0, LaborUnionLaw.Tolerated, 0.8));
    }

    // T4（計器 hdroom_s の写しと本体の一致）は、写しの式ごと消えた。計器の行と式の一致は FactorySignalTests が見る。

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
                foreach (var p in r.Producers) { producers++; if (!double.IsFinite(p.Capacity) || p.Capacity < 0) nonFinite++; }
            }
        }
        Assert.Equal(0, nonFinite);
        Assert.True(producers > 100, $"調べた作り手が少ない（{producers}）");
    }
}
