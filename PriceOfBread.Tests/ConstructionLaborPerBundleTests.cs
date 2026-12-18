using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2053) c301cw 資本家の建設の工賃を〈建設の量×1 束の労働の量 Lb〉で立てる（台帳 A115 の跳ねの直し・事前登録 measurements/m2053_20261218_prereg_cw.txt §4）。
/// Lb＝工賃の割合×束の参照の費用÷労働力の参照の値段。予算の割り＝予算÷(束の単価＋Lb×今の賃金)。旧の〈工賃の額÷賃金〉は賃金が 0 に近づくと量が逆数で膨らんだ。
/// 盤面：英国の資本の州・同じ仕込みで投資家の貯蓄 S と 0 の月を 1 回ずつ回し、労働力と建造物の需要の差を読む（差＝資本家の建設の分）。
/// 期待値は試験の中で参照の値段と係数から自分で組む（エンジンの BundleRef・BundleCost を呼ばない）。
/// </summary>
public class ConstructionLaborPerBundleTests
{
    private static Simulation Make(ulong seed = 41)
    {
        var sc = NationConfig.Britain().ToScenario(seed, sharedWorld: true);
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, new Coefficients());
        return new Simulation(sc, new NullAgent());
    }

    private static Region CapitalRegion(World w) => w.Regions.First(r => r.CapitalEnabled && r.InvestorPopIndex >= 0);

    /// <summary>材料の値段を参照の <paramref name="matMult"/> 倍、労働力の値段を <paramref name="wage"/> に置き、貯蓄 <paramref name="savings"/> の月の（労働力の需要・建造物の需要・予算）。</summary>
    private static (double Labor, double Building, double Budget, Coefficients C) Month(double savings, double wage, double matMult)
    {
        var sim = Make();
        var w = sim.World; var r = CapitalRegion(w); var c = w.Coef;
        r.Markets[Catalog.BuildingId].Price = Catalog.RefPrices[Catalog.BuildingId] * matMult;
        r.Markets[c.MachineGoodId].Price = Catalog.RefPrices[c.MachineGoodId] * matMult;
        r.Markets[Catalog.LaborId].Price = wage;
        r.Pops[r.InvestorPopIndex].SetSavings(savings);
        double budget = c.IndInvestmentFrac.Close(savings);
        var ex = Record.Exception(() => EconomyStep.Run(r, c, 1.0, w.Bank, w));
        Assert.Null(ex);
        return (r.Markets[Catalog.LaborId].LastDemand, r.Markets[Catalog.BuildingId].LastDemand, budget, c);
    }

    /// <summary>同じ盤で貯蓄 S と 0 の差＝（建設の量・建設の労働の需要・予算・係数）。</summary>
    private static (double Built, double LaborUnits, double Budget, Coefficients C) Diff(double savings, double wage, double matMult)
    {
        var on = Month(savings, wage, matMult); var off = Month(0.0, wage, matMult);
        double construction = (on.Building - off.Building) / on.C.ConsBuilding;
        double labor = on.Labor - off.Labor;
        Assert.True(construction > 0, $"対照：建設の量が正でない（{construction}）");
        Assert.True(labor > 0 && double.IsFinite(labor), $"対照：建設の労働の需要が正で有限でない（{labor}）");
        return (construction, labor, on.Budget, on.C);
    }

    private static double LbByHand(Coefficients c)
        => c.ConstructionLaborWageFrac * (c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId]) / Catalog.RefPrices[Catalog.LaborId];

    private static double CostByHand(Coefficients c, double matMult)
        => c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] * matMult + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId] * matMult;

    private static void Near(double expect, double got, string what)
        => Assert.True(Math.Abs(got - expect) <= 1e-9 * Math.Max(1e-300, Math.Abs(expect)), $"{what}：期待 {expect:R}・実際 {got:R}（比 {got / expect:R}）");

    const double SmallSavings = 1.0;    // 予算（貯蓄の 5%）が望みより小さく縛る量

    /// <summary>盤 1：賃金 1e-9・材料は参照の 3 倍。労働の需要÷建設の量＝Lb（賃金にも今の束の単価にも依らない）。旧の式では 1÷賃金で 5e8 倍。</summary>
    [Fact]
    public void 賃金が1e9でも建設の労働は建設の量かけるLbで有限()
    {
        var d = Diff(SmallSavings, 1e-9, 3.0);
        double lb = LbByHand(d.C);
        Assert.True(lb > 0 && double.IsFinite(lb));
        Near(lb, d.LaborUnits / d.Built, "労働の需要÷建設の量");
        Assert.True(d.LaborUnits <= lb * d.Budget / CostByHand(d.C, 3.0) * (1 + 1e-9), $"労働の需要 {d.LaborUnits} が Lb×予算÷束の単価を超えた");
    }

    /// <summary>盤 2：全て参照の値段。労働の需要÷建設の量＝旧の式〈工賃の割合×束の単価÷賃金〉、建設の量＝旧の割り〈予算÷(束の単価×(1＋工賃の割合))〉（Lb の定義の検算）。</summary>
    [Fact]
    public void 参照の値段では新旧の建設の量と工賃が一致する()
    {
        double wRef = Catalog.RefPrices[Catalog.LaborId];
        var d = Diff(SmallSavings, wRef, 1.0);
        double cost = CostByHand(d.C, 1.0);
        Near(d.C.ConstructionLaborWageFrac * cost / wRef, d.LaborUnits / d.Built, "労働の需要÷建設の量（旧の式）");
        Near(d.Budget / (cost * (1.0 + d.C.ConstructionLaborWageFrac)), d.Built, "建設の量（旧の割り）");
    }

    /// <summary>盤 3：予算が縛る時、建設の量×(束の単価＋Lb×賃金)＝予算（賃金 1e-9・参照・参照の 10 倍）。旧の (1＋工賃の割合) の割りは賃金が参照から外れると赤。</summary>
    [Theory]
    [InlineData(1e-9)]
    [InlineData(1.0)]
    [InlineData(10.0)]
    public void 予算は束の単価と今の賃金の工賃で割る(double wageOverRef)
    {
        double w = wageOverRef < 1e-6 ? wageOverRef : Catalog.RefPrices[Catalog.LaborId] * wageOverRef;
        var d = Diff(SmallSavings, w, 1.0);
        Near(d.Budget, d.Built * (CostByHand(d.C, 1.0) + LbByHand(d.C) * w), "建設の量×(束の単価＋Lb×賃金)");
    }
}
