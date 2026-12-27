using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1829) c247hy 水力発電の機械の係数を一生の中ほどへ（2 の 54・台帳 A072 ①・(1789) el の火力 3 本と同じ比 0.42÷0.9）と、器の道の η を 1 回に揃える門 G1〜G3。
/// 事前登録 measurements/m1829_20261213_prereg_hy.txt。期待値は試験に手で書く（Catalog や式から作らない＝同語反復にしない）。
/// (2144) c324rs 作り方の量の 0.25 刻み（組 E）：水力 0.302→0.375・石炭火力 機械 0.149→0.125・石炭 0.42→0.5（境 0.364→0.5・事前登録 measurements/m2144_20261221_prereg_rs.txt）。
/// 突然変異：μ1 本の世界の 0.302 を 0.647 に戻す→G1・G2・μ2 小さい世界だけ 0.647 に戻す→G2・μ3 水力発電の頭数にも η を掛ける形に戻す→G3。</summary>
public class HydroMachineMidLifeTests
{
    /// <summary>単位費用＝自己費用（MarginalCost×物価水準）＋Σ 投入×州の値段（EconomyStep の採算の比べが読む 2 つの関数）。</summary>
    private static double UnitCost(Producer p, Region r, World w) => EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef);

    /// <summary>G1：石炭の値段を紙の境の上と下に置くと、並存レシピの採算の比べ（ProfitFactor）が境の上で水力を、下で石炭火力を選ぶ。
    /// 境（手で）：水力 0.375×Pm＝石炭火力 0.125×Pm＋0.5×Pc（自己費用と労働・技師の投入は 2 本で同じ）→ Pc*＝(0.375−0.125)÷0.5×Pm＝0.5×Pm（(2144) c324rs・旧 0.36429）。</summary>
    [Fact]
    public void G1_石炭の値段が境の上なら水力を下なら石炭火力を選ぶ()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;
        var r = w.Regions.First(x => x.Producers.Any(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電") && x.Producers.Any(p => p.GoodId == Catalog.ElectricityId && p.RecipeName.Length == 0));
        var hy = r.Producers.First(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電");
        var co = r.Producers.First(p => p.GoodId == Catalog.ElectricityId && p.RecipeName.Length == 0);
        Assert.True(EconomyStep.MineralSelfCost(hy, r, w.Coef, w) == EconomyStep.MineralSelfCost(co, r, w.Coef, w), "前提が崩れた（水力と石炭火力の自己費用が違う＝境の式に項が要る）");
        const double pm = 1.0, border = (0.375 - 0.125) / 0.5 * pm;   // 手の算術＝0.5（(2144) c324rs・旧 (0.302−0.149)÷0.42＝0.364286）
        r.Markets[Catalog.MachineryId].Price = pm;
        int seen = 0;
        foreach (double k in new[] { 1.1, 0.9 })
        {
            r.Markets[Catalog.CoalId].Price = border * k;
            double ch = UnitCost(hy, r, w), cc = UnitCost(co, r, w);
            double price = Math.Max(ch, cc) * 1.0001;   // 高い方の費用のすぐ上＝安い方だけが採算に乗る
            double fh = EconomyStep.ProfitFactor(hy, price, ch, EconomyStep.InputCostPerUnit(hy, r, r, w.Coef), w.Coef), fc = EconomyStep.ProfitFactor(co, price, cc, EconomyStep.InputCostPerUnit(co, r, r, w.Coef), w.Coef);
            if (k > 1) Assert.True(fh > fc, $"境の上（石炭 {border * k:F4}）で水力を選ばない：費用 水力 {ch:F4}・石炭火力 {cc:F4}・採算 {fh:F4} {fc:F4}");
            else Assert.True(fc > fh, $"境の下（石炭 {border * k:F4}）で石炭火力を選ばない：費用 水力 {ch:F4}・石炭火力 {cc:F4}・採算 {fh:F4} {fc:F4}");
            seen++;
        }
        Assert.Equal(2, seen);
    }

    /// <summary>G2：本の世界と小さい世界の水力発電の機械の投入が同じ値（手で 0.375・(2144) c324rs 旧 0.302）。</summary>
    [Fact]
    public void G2_本の世界と小さい世界の水力発電の機械は同じ値()
    {
        static double Machine(Simulation s) => s.World.Regions.SelectMany(r => r.Producers)
            .First(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電").Inputs.Single(i => i.GoodId == Catalog.MachineryId).QtyPerOutput;
        double big = Machine(new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()));
        double small = Machine(new Simulation(new Scenario { Seed = 5, Kind = ScenarioKind.FullChain }, new NullAgent()));
        Assert.Equal(0.375, big);
        Assert.Equal(0.375, small);
    }

    /// <summary>G3：席を置く前の月に書いた水力発電の頭数は η を含まない（席は設備＝能力にだけ η を 1 回掛ける）。
    /// 盤面：英の 1 州で水力発電の行を開き、取り分 1・席を置く前（SlotsPlaced 偽・工場の頭数 0）に戻して 1 四半期進める（1 か月目は席の無い道で頭数を書き・2 か月目に頭数から席を置く）。
    /// 同じ盤面を H を大きく（η≈1）した腕と η≈0.5 にした腕で回し、置いた席の比（η≈0.5÷η≈1）が 1 に近い（η が頭数にも入ると約 0.5）。</summary>
    [Fact]
    public void G3_席を置く前の水力発電の頭数はηを含まず席の比は1に近い()
    {
        static (double seats, double eta) Run(bool half)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent());
            var w = sim.World;
            var r = w.Regions.First(x => x.Producers.Any(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電" && !p.Bankrupt));
            var hy = r.Producers.First(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電" && !p.Bankrupt);
            var known = w.Discovered;   // 州の表は月ごとに国の配列を指し直す（Simulation の月の段）＝国の配列で開く
            if (hy.DiscoveryRow >= 0) known[hy.DiscoveryRow] = true;
            if (hy.OpenedByRow >= 0) known[hy.OpenedByRow] = true;
            r.SlotsPlaced = false;
            foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) p.HeadsLastMonth = 0;
            hy.Scale = 1.0; hy.Output = 35.0; hy.LaborWeight = 1.0;   // 取り分 1（席を置く前の道の割り当ての重み）・前の月の産出 35（E＝35÷0.25÷70＝2 席）
            r.Markets[Catalog.ElectricityId].Price = 100.0;   // 電力の値を投入の費用より上に＝割り当ての重み（付加価値×売れる量）が正
            r.HydroPotential = 0.75;            // H＝1 席 → η0＝1÷(1＋X)
            double x = 1.0 / r.HydroEta() - 1.0;
            r.HydroPotential = half ? 0.75 * x : 1e12;   // η＝0.5 か ≈1（手の算術：H＝X 席）
            double eta = r.HydroEta();
            sim.StepQuarter();
            Assert.True(r.SlotsPlaced, "前提が崩れた（四半期の中で席を置いていない）");
            return (hy.Scale, eta);
        }
        var (sBig, eBig) = Run(false);
        var (sHalf, eHalf) = Run(true);
        Assert.True(eBig > 0.999 && Math.Abs(eHalf - 0.5) < 1e-9, $"前提が崩れた（η {eBig} {eHalf}）");
        Assert.True(sBig > 0, "対照：H の大きい腕で席が置かれていない");
        double ratio = sHalf / sBig;
        Assert.True(ratio > 0.9 && ratio < 1.1, $"η≈0.5 の腕の席÷η≈1 の腕の席 {ratio:F4}（η が頭数にも入ると約 0.5）");
    }
}
