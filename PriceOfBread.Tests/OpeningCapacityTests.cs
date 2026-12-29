using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>開幕の元の人口の番人（fx/opencap・設計 D:/PoB_work/spare_1205/root1229_openingcapacity.md 版 2 §10〈AI の推奨・確認待ち〉・事前登録 measurements/opencap_20261229_prereg.txt [3]）。
/// 助走の終わりに 1 回だけ、州の 元の人口＝今の人口÷条件 を置く（<see cref="Simulation.PlaceOpeningAnchor"/>）。条件＝扶養力の式から土台を除いた物で、食だけは足りている（1）と置く。
/// 期待は手の数で、本体の式の関数 CapacityOf を呼ばない（T8b の条件は試験の中で式から作る）。
/// 突然変異（scripts/instruments/fxopencap/mut_opencap.py）で赤：書き込みを消す（T1・T2）・割る数から労働時間を抜く（T1・T2）・衛生の中立を替える（T3）・割る数に食の充足を入れる（T4）・耕地も割る（T5）・全ての州に書く（T6）・
/// 構築の側で書く（T7）・前の元の人口を割り続ける（T8）・呼び出しを消す／助走の始めに呼ぶ（T8b）・計器の欄を読む（T8c）・州が移る時に書き直す（T9）・守りの行を消す（T10）。</summary>
public class OpeningCapacityTests
{
    private const string Clean = "消毒の診療";

    /// <summary>1 つの州に農民 500 と町の人 500（千人）だけが居る国。水道も石鹸も無く、1 日 14 時間働く。食の必要 200・買えた主食と作った主食は必要に対する割合で置く。耕地は国の和。</summary>
    private static Simulation Board(double bought = 1, double grown = 1, double arable = 0)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()); var w = sim.World;
        foreach (var r in w.Regions)
        {
            r.InfraFill = 0; r.SoapFill = 0; r.ArableLand = 0; r.AnchorPopulation = 0; r.LastSubsistenceOutput = 0;
            foreach (var p in r.Pops) { p.Size = 0; p.HealthFill = 0; p.FoodMet = 0; p.FoodNeed = 0; }
            foreach (var g in r.Goods.Where(g => g.Tier == GoodTier.Staple)) { var m = r.Markets[g.Id]; m.LastProduced = 0; m.PrevImport = 0; m.PrevExport = 0; }
        }
        var a = w.Regions[0];
        foreach (var p in new[] { Farmer(a), Townsman(a) }) { p.Size = 500; p.FoodNeed = 100; p.FoodMet = 100 * bought; }
        a.AnchorPopulation = 1000; a.ArableLand = arable;
        a.Markets[a.Goods.First(g => g.Tier == GoodTier.Staple).Id].LastProduced = 200 * grown;
        w.FoodFill = bought; w.FoodRatioProductionSmoothed = -1; w.WorkHoursValue = 14;
        Assert.Equal(1000.0, w.TotalPopulation); Assert.Equal(0.5, w.UrbanShare);
        return sim;
    }
    private static Pop Farmer(Region r) => r.Pops.First(p => !p.IsUrban && !p.IsSoldier);
    private static Pop Townsman(Region r) => r.Pops.First(p => p.IsUrban && !p.IsSoldier);

    /// <summary>都市 .5・衛生 0・14 時間：条件＝(1 − .12×.5 − .4×.5)×(1 − .015×2)＝.74×.97＝.7178。元の人口 1000÷.7178＝1393.1。</summary>
    [Fact]
    public void T1_元の人口は今の人口を開幕の条件で割った数()
    {
        var sim = Board(); sim.PlaceOpeningAnchor();
        Assert.Equal(1000 / 0.7178, sim.World.Regions[0].AnchorPopulation, 1e-6);
        Assert.InRange(sim.World.Regions[0].AnchorPopulation, 1393.0, 1393.2);
    }

    /// <summary>食が足り、耕地が人口を決めない国は、開幕の最初の月の純増が 0。書かない盤は年 −2.8%（月 −2.36 千人＝.006×1000×(1−1/.7178)）。</summary>
    [Fact]
    public void T2_開幕の条件のままなら最初の月の純増は0()
    {
        var sim = Board(); sim.PlaceOpeningAnchor(); sim.DemographicStep();
        Assert.Equal(1000.0, sim.World.DiagCapacity, 1e-9); Assert.Equal(1000.0, sim.World.TotalPopulation, 1e-9);
        var none = Board(); none.DemographicStep();
        Assert.Equal(717.8, none.World.DiagCapacity, 1e-9); Assert.Equal(-2.3589, none.World.TotalPopulation - 1000, 1e-3);   // 対照：書かない盤は減る
    }

    /// <summary>水道が行き渡ると扶養力が伸びる：(1 − .06)÷(1 − .06 − .20)＝.94÷.74＝1.270 倍。</summary>
    [Fact]
    public void T3_衛生が良くなれば扶養力は条件の比だけ伸びる()
    {
        var sim = Board(); sim.PlaceOpeningAnchor();
        foreach (var r in sim.World.Regions) r.InfraFill = 1;
        sim.DemographicStep();
        Assert.Equal(0.94 / 0.74, sim.World.DiagCapacity / 1000, 1e-9);
    }

    /// <summary>飢えは割り戻さない：買えた主食が必要の 8 割の国は、開幕から扶養力が人口を割る。主食を必要だけ作っていれば (.74−.5×.2)÷.74＝.865、作った量も 8 割なら土台も (1＋.8)÷2＝.9 倍で .778。</summary>
    [Theory]
    [InlineData(1.0, 0.64 / 0.74)]
    [InlineData(0.8, 0.9 * 0.64 / 0.74)]
    public void T4_食の足りない国は開幕から減る(double grown, double want)
    {
        var sim = Board(bought: 0.8, grown: grown); sim.PlaceOpeningAnchor();
        Assert.Equal(1000 / 0.7178, sim.World.Regions[0].AnchorPopulation, 1e-6);   // 割る数に食は入らない
        sim.DemographicStep();
        Assert.Equal(want, sim.World.DiagCapacity / 1000, 1e-9);
    }

    /// <summary>耕地が人口の 1.6 倍の国は、土台を耕地が決める：1600×.7178＝1148.48 のまま動かない（耕地には余裕がもう乗っている）。</summary>
    [Fact]
    public void T5_耕地が決める国の扶養力は動かない()
    {
        var before = Board(arable: 1600); before.DemographicStep();
        var after = Board(arable: 1600); after.PlaceOpeningAnchor(); Assert.True(after.World.Regions[0].AnchorPopulation > 1390); after.DemographicStep();
        Assert.Equal(1600 * 0.7178, before.World.DiagCapacity, 1e-9); Assert.Equal(before.World.DiagCapacity, after.World.DiagCapacity);
        Assert.Equal(1600.0, after.World.DiagLandAnchor);
    }

    /// <summary>植民地の格の州（元の人口 0・農民 300）は 0 のまま。条件は国の全ての人で見る：都市 500÷1300 → (1 − .52×500÷1300)×.97＝.8×.97＝.776。</summary>
    [Fact]
    public void T6_植民地の州の元の人口は0のまま()
    {
        var sim = Board(); var col = sim.World.Regions[1]; Farmer(col).Size = 300;
        sim.PlaceOpeningAnchor();
        Assert.Equal(0.0, col.AnchorPopulation); Assert.Equal(1000 / 0.776, sim.World.Regions[0].AnchorPopulation, 1e-6);
    }

    private static MultiNationSim Two(string a, string b) => new([WorldData.ByName(a), WorldData.ByName(b)], seed: 83) { DiplomacyFrozen = true };
    private static Region[] Regions(MultiNationSim sim) => [.. sim.Nations.SelectMany(n => n.World.Regions)];
    private static long[] Bits(MultiNationSim sim) => [.. Regions(sim).Select(r => BitConverter.DoubleToInt64Bits(r.AnchorPopulation))];

    [Fact]
    public void T7_助走の無い世界の元の人口は構築の時の人口()
    {
        var sim = Two("ポルトガル", "スペイン"); sim.WarmupEconomy(0); sim.StartWarmup(quartersOverride: 0);
        Assert.All(Regions(sim), r => Assert.Equal(r.Tier == RegionTier.Colonial ? 0.0 : r.SumPopulation(), r.AnchorPopulation));
        Assert.Contains(Regions(sim), r => r.AnchorPopulation > 0); Assert.Contains(Regions(sim), r => r.Tier == RegionTier.Colonial && r.SumPopulation() > 0);
    }

    /// <summary>今の人口から毎回計算する＝続けて 2 度呼んでも、助走の終わりに置かれた値とビットで同じ。</summary>
    [Fact]
    public void T8_書き込みを2度呼んでも同じ()
    {
        var sim = Two("ポルトガル", "スペイン"); sim.WarmupEconomy(1); long[] placed = Bits(sim);
        for (int k = 0; k < 2; k++) { foreach (var n in sim.Nations) n.PlaceOpeningAnchor(); Assert.Equal(placed, Bits(sim)); }
    }

    /// <summary>本物の 2 国を 2 四半期助走させた終わりの盤で、条件×元の人口の和 が、元の人口を持つ州の人口の和に合う。条件はその時の盤から、試験の中の式で作る（1783 年に効く診療は無い）。</summary>
    [Fact]
    public void T8b_助走の終わりの条件で置かれている()
    {
        var sim = Two("ポルトガル", "スペイン"); double[] built = [.. sim.Nations.Select(n => n.World.Regions.Sum(r => r.AnchorPopulation))];
        sim.WarmupEconomy(2);
        for (int i = 0; i < 2; i++)
        {
            var w = sim.Nations[i].World; double all = 0, town = 0, clean = 0, home = 0, anchor = 0;
            foreach (var r in w.Regions)
            {
                double size = r.Pops.Sum(p => p.Size); all += size; town += r.Pops.Where(p => p.IsUrban).Sum(p => p.Size); clean += size * Math.Min(1, r.InfraFill + 0.3 * r.SoapFill);
                if (r.AnchorPopulation > 0) { home += size; anchor += r.AnchorPopulation; }
            }
            Assert.Equal(14.0, w.WorkHoursValue); Assert.InRange(town / all, 0.05, 0.95); Assert.InRange(clean / all, 0, 0.9);   // 前提：引く項が効いている盤
            double living = (1 - 0.12 * (town / all) - 0.4 * (town / all) * (1 - clean / all)) * 0.97;
            Assert.Equal(1.0, anchor * living / home, 1e-9);
            Assert.True(anchor > 1.02 * built[i], $"元の人口の和 {anchor} が構築の時 {built[i]} から上がっていない");
        }
        Assert.Contains(sim.Nations[0].World.Regions, r => r.Tier == RegionTier.Colonial && r.SumPopulation() > 0 && r.AnchorPopulation == 0);
    }

    /// <summary>細菌学を知り、消毒の診療を充足 .3 で買えている国：条件に医者の効き .3×.6＝.18 が入る＝(1＋.18−.26)×.97＝.8924。計器の欄 DiagHealthcare は読まない。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(double.NaN)]
    public void T8c_医者の効きは計器の欄でなく盤から読む(double diag)
    {
        var sim = Board(); var w = sim.World; w.Discovered[Catalog.DiscoveryRowNamed("細菌学")] = true;
        foreach (var p in w.Regions[0].Pops) p.HealthFill = 0.3;
        var care = w.Regions[0].Producers.Single(p => p.GoodId == Catalog.HealthcareId && p.RecipeName == Clean); care.Output = 10; care.LastInputFill = 1;
        foreach (var p in w.Regions[0].Producers.Where(p => p.GoodId == Catalog.HealthcareId && p.RecipeName == "")) p.Output = 0;
        w.DiagHealthcare = diag; long cost = w.Cost[CostLedger.GdpScans];
        sim.PlaceOpeningAnchor();
        Assert.Equal(1000 / 0.8924, w.Regions[0].AnchorPopulation, 1e-6); Assert.Equal(cost, w.Cost[CostLedger.GdpScans]);   // 台帳へ足すのは人口の段だけ
    }

    [Fact]
    public void T9_州が持ち主を替えても元の人口は変わらない()
    {
        var sim = Two("イギリス", "フランス"); foreach (var n in sim.Nations) n.PlaceOpeningAnchor();
        World uk = sim.Nations[0].World, fr = sim.Nations[1].World; var core = uk.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core); double placed = core.AnchorPopulation;
        Assert.NotEqual(core.SumPopulation(), placed);
        Territory.TransferRegion(uk, fr, core, Territory.Rehoming.Ceded);
        Assert.Contains(core, fr.Regions); Assert.Equal(placed, core.AnchorPopulation);
    }

    /// <summary>条件が 0 以下（都市の罰 4 → 1−2−.2＜0）か数でない国は書かない＝負の数や NaN を元の人口に置かない。</summary>
    [Theory]
    [InlineData(4.0)]
    [InlineData(double.NaN)]
    public void T10_条件で割れない国は書かない(double penalty)
    {
        var sim = Board(); sim.World.Coef.UrbanCapacityPenalty = penalty; sim.PlaceOpeningAnchor();
        Assert.Equal(1000.0, sim.World.Regions[0].AnchorPopulation);
    }
}
