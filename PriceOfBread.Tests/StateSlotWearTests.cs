using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1625) c189sw 国営の席も民間と同じ率で傷める（旗 SlotWear の中・2 の⑯ の 1 回目）の機構の番人。盤面は試験の中で置き、期待は手計算のリテラル（月の傷みの率 0.003）で作る。
/// 事前登録 measurements/m1625_20261205_prereg_sw.txt の G1〜G4（G5＝FactorySlotTests.T4_旗SlotWear0…）。突然変異 μ1〜μ5 は measurements/m1625_20261205/mutation.txt。</summary>
public class StateSlotWearTests
{
    private const double Keep12 = 0.9645880999032158;   // 0.997^12（手計算・12 回の傷み）

    private static (World w, Region r, List<Producer> fac, Producer state, Producer mixed) Board12()
    {
        var sim = FactorySlotLinkTests.Make(1e12); var w = sim.World;   // B を桁違いに大きくして建設が席を足さない盤面（足すのは 1e-12 の桁）
        Assert.Equal(0.003, w.Coef.IndDepreciation);
        var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList();
        var open = fac.Where(p => p.Scale > 0).ToList();
        Assert.True(open.Count >= 4, "席を置いた工場が足りない " + open.Count);
        open[0].BuiltScale = open[0].Scale;           // 国営だけ
        open[1].BuiltScale = 0.5 * open[1].Scale;     // 国営と民間が混ざる
        return (w, r, fac, open[0], open[1]);
    }

    /// <summary>G1：12 か月 EconomyStep.Run で、国営だけの工場の BuiltScale と Scale が 0.997^12 倍。混ざった工場の BuiltScale も同じ倍率。旗 SlotWear 0（旧の (1602)）と (1606) の〈国営の席は減らない〉では B が減らない＝赤。</summary>
    [Fact]
    public void G1_12か月で国営だけの工場の国営の席と席がどちらも傷みの率で減る()
    {
        var (w, r, _, state, mixed) = Board12();
        double b0 = state.BuiltScale, s0 = state.Scale, mb0 = mixed.BuiltScale;
        Assert.True(b0 > 1e-3 && mb0 > 1e-3, $"国営の席が小さすぎる {b0} {mb0}");
        for (int m = 0; m < 12; m++) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.True(Math.Abs(state.BuiltScale / b0 - Keep12) < 1e-12, $"国営だけの工場の国営の席 {state.BuiltScale / b0}≠{Keep12}");
        Assert.True(Math.Abs(state.Scale / s0 - Keep12) < 1e-9, $"国営だけの工場の席 {state.Scale / s0}≠{Keep12}");
        Assert.True(Math.Abs(mixed.BuiltScale / mb0 - Keep12) < 1e-12, $"混ざった工場の国営の席 {mixed.BuiltScale / mb0}≠{Keep12}");
    }

    /// <summary>G2：混ざった工場（国営 0.5）の国営持分（World.StateProfitShare）は 12 か月の傷みの前後で同じ（傷みは持分を動かさない）。B だけ・Scale だけを違う率で傷める形は持分が 0.49〜0.51 へずれて赤。</summary>
    [Fact]
    public void G2_混ざった工場の国営持分は傷みの前後で同じ()
    {
        var (w, r, _, _, mixed) = Board12();
        double f0 = World.StateProfitShare(mixed), mb0 = mixed.BuiltScale;
        Assert.Equal(0.5, f0, 12);
        for (int m = 0; m < 12; m++) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.True(Math.Abs(World.StateProfitShare(mixed) - 0.5) < 1e-9, $"傷みで国営持分が動いた {World.StateProfitShare(mixed)}");
        Assert.True(mixed.BuiltScale < (1.0 - 0.03) * mb0, $"対照：国営の席が傷んでいない {mb0}→{mixed.BuiltScale}");
    }

    /// <summary>G3：12 か月の後も全ての器の個体で BuiltScale≦Scale（国営だけの工場を含む）。Scale だけを傷めて B を残す形は国営だけの工場で B＞Scale＝赤。</summary>
    [Fact]
    public void G3_12か月の後も国営の席は席を超えない()
    {
        var (w, r, fac, state, _) = Board12();
        for (int m = 0; m < 12; m++) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        int n = 0;
        foreach (var p in fac)
        {
            if (!(p.BuiltScale > 0)) continue;
            n++;
            Assert.True(p.BuiltScale <= p.Scale * (1 + 1e-12) + 1e-15, $"BuiltScale＞Scale {p.BuiltScale}＞{p.Scale}");
        }
        Assert.True(n >= 2, "国営の席を持つ個体（対照の件数）" + n);
        Assert.True(state.BuiltScale <= state.Scale * (1 + 1e-12), "国営だけの工場");
    }

    /// <summary>G4：目標 3・国営の席＝3 棟（u＝UnitSeats）の盤面で WearSlots を月ごとに回すと、棟（(1630) 四捨五入）は 60 か月目まで 3・61 か月目に 2（手計算：3×0.997^60＝2.50513・3×0.997^61＝2.49762）。(1630) c190gd で旧の切り上げ（134・135 か月）から書き換えた（事前登録 m1630 §7）。
    /// そこで StepStateTargets が着工し、完成の後の棟は 3・目標は 3 のまま（完成の行の max が目標を押し上げない）。国営の席が傷まない形は 61 か月目も 3＝赤・切り上げの数え（(1630) μ1）は 61 か月目も 3＝赤・完成で目標を棟＋1 にする形は目標 4＝赤。</summary>
    [Fact]
    public void G4_傷んで棟が目標を下回ると既存の目標の駆動が建て直し完成の後も目標は上がらない()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        sim.Run(1);
        int tried = 0;
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced))
        {
            int ri = w.Regions.IndexOf(r);
            if (World.ConstructionAfford(w, r) < w.Coef.FactoryStartAffordFloor) continue;
            foreach (var p in r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && p.ConstructionLeft <= 0 && Discovery.Gate(r, p) > 0).ToList())
            {
                if (!ReferenceEquals(World.FindFactory(r, p.GoodId), p)) continue;
                tried++;
                w.SetTreasuryRaw(1e9);
                double u = FactoryEquipment.UnitSeats(p, w.Coef, true);
                Assert.True(u > 1e-6, "1 棟の席 " + u);
                p.BuiltScale = 3 * u; p.Scale = 3 * u + 1.0; p.StateTarget = 3;
                Assert.Equal(3, w.StateUnitsOf(p, r));
                for (int m = 1; m <= 60; m++) FactoryEquipment.WearSlots(r, 0.003, null);
                Assert.Equal(3, w.StateUnitsOf(p, r));
                FactoryEquipment.WearSlots(r, 0.003, null);
                Assert.Equal(2, w.StateUnitsOf(p, r));
                double b135 = p.BuiltScale;
                Assert.True(Math.Abs(b135 / u - 2.49762) < 1e-4, "61 か月の国営の席（棟の単位）" + b135 / u);
                w.StepStateTargets();
                Assert.True(p.ConstructionLeft > 0, "棟が目標を下回ったのに建て直しが着工しない");
                p.ConstructionLeft = 1e-12;   // 盤面：工事の残りを 1 日で終わる量に置く（進み方の式は読まない）
                w.StepConstruction(1);
                Assert.True(p.ConstructionLeft <= 0, "工事が完成していない");
                Assert.Equal(3 * u, p.BuiltScale, 6);   // (1953) c278fb 建て直しは失った分（3u−b135）だけ＝完成で目標の席ちょうど（旧は 1 棟丸ごと b135＋u）
                Assert.Equal(3, w.StateUnitsOf(p, r));
                Assert.Equal(3, p.StateTarget);
                return;
            }
        }
        throw new Xunit.Sdk.XunitException($"着工できる州と財が無い（試した {tried}）");
    }
}
