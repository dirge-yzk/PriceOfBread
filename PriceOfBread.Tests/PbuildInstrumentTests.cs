using System.Globalization;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 pbuild_s（民間の建設の望みと、その元の工場の損益・読むだけ）の番人。期待は手の数：甲＝売上 100・費用 40・国の取り分 0.25（民間の儲け 45）、乙＝売上 30・費用 50（損 20）。</summary>
[Collection("Instruments")]
public class PbuildInstrumentTests
{
    private const int Good = Catalog.FurnitureId;

    private static Producer Fac(double scale, double state, double rev, double cost) => new()
    { GoodId = Good, BuysLabor = true, Scale = scale, BuiltScale = state, LastRevenue = rev, LastCost = cost, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Inputs = [new Input(Catalog.LaborId, 1.0)] };

    private static Region Reg(double popK, params Producer[] ps) => new()
    { Id = 0, Name = "盤", Goods = [], Markets = [], Producers = [.. ps], Pops = [new Pop { ClassId = PopClass.Capitalist, ClassName = "資本家", IsUrban = true, Size = popK }] };

    private static double Col(double[] v, string name) => v[Array.IndexOf(Instruments.PbuildHeaderText.Split('\t'), name) - 3];

    [Fact]
    public void 手の盤で_儲けと損の和と_望みが0の州の訳が合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pbuild_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("pbuild_s");
            var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World; w.WarmupFrozen = false;
            Producer a() => Fac(20, 5, 100, 40); Producer b() => Fac(5, 0, 30, 50);
            var broke = Fac(5, 0, 900, 0); broke.Bankrupt = true;
            var closed = Fac(5, 0, 900, 0);
            var labor = new Producer { GoodId = Catalog.LaborId, Scale = 1, LastRevenue = 900 };   // 工場でない
            Assert.True(FactoryEquipment.Eligible(a()), "前提：盤の財は工場"); Assert.False(FactoryEquipment.Eligible(labor), "前提：労働力は工場でない");
            Instruments.PbuildPlan(w, Reg(10, a(), b(), broke, closed, labor), [1, 1, 1, 0, 1], want: 15, est: 9, budget: 6, planned: 6);   // 予算で切れた・見込みが 6 割
            Instruments.PbuildPlan(w, Reg(3, a(), b(), b(), b()), [1, 1, 1, 1], 0, 0, 7, 0);   // 損 60＞儲け 45・お金は在る
            Instruments.PbuildPlan(w, Reg(4, b()), [1], 0, 0, 0, 0);                            // 損だけ・お金も無い
            Instruments.PbuildPlan(w, Reg(5, b()), [1], 0, 0, 2, 0);                            // 損だけ・お金は在る
            Instruments.PbuildPaid(w, 5.5);
            var v = Instruments.PbuildRaw(w)!;
            Assert.Equal(Instruments.PbuildHeaderText.Split('\t').Length - 3, v.Length);
            (string, double)[] want =
            [
                ("regionMonths", 4), ("gains", 90), ("losses", 20 + 60 + 20 + 20), ("want", 15), ("estWant", 9), ("budget", 15), ("planned", 6), ("plannedEst", 3.6), ("paid", 5.5),
                ("budgetBoundMonths", 1), ("noWantMonths", 3), ("noWantGainMonths", 1), ("noWantBudgetMonths", 2), ("noWantBudget", 9),
                ("netLossMonths", 3), ("netLossGainMonths", 1), ("gainsWhereNetLoss", 45), ("popK", 22), ("popKEst50", 10), ("popKNoWant", 12), ("popKNoWantBudget", 8), ("popKNoWantBudgetGain", 3),
                ("nFactoryMonths", 8), ("nGainMonths", 2), ("nLossMonths", 6),
            ];
            foreach (var (n, x) in want) Assert.True(Math.Abs(Col(v, n) - x) < 1e-9, $"{n}：手の数 {x}・計器 {Col(v, n)}");
            w.WarmupFrozen = true; Instruments.PbuildPlan(w, Reg(10, a()), [1], 1, 0, 1, 1); Instruments.PbuildPaid(w, 1); Assert.Equal(4, Col(v, "regionMonths")); Assert.Equal(5.5, Col(v, "paid"));   // 助走は数えない
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    /// <summary>本体の 1 か月：望み・計画・払いの列が、別の計器 fslot_s の束の数×束の費用と、投資家の払いに合う。</summary>
    [Fact]
    public void 本体の1か月で_望みは別の計器と_払いは投資家の払いと合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pbuild_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("pbuild_s,fslot_s");
            var sim = FactorySlotLinkTests.Make(0.01); var w = sim.World; w.WarmupFrozen = false; var r = FactorySlotLinkTests.Board(w);
            FactoryEquipment.PlaceSlots(r, w.Coef);
            foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.LastRevenue = 3; p.LastCost = 1; }
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var v = Instruments.PbuildRaw(w)!; var f = Instruments.FslotCells(w, r); var h = Instruments.FslotHeaderText.Split('\t');
            double F(string n) => double.Parse(f[Array.IndexOf(h, n) - 5], CultureInfo.InvariantCulture);
            double want = F("desiredUnitsMean") * F("bundleCostMean");
            Assert.True(want > 0 && Col(v, "paid") > 0, $"前提：望み {want}・払い {Col(v, "paid")}");
            Assert.True(Math.Abs(Col(v, "want") - want) <= 1e-7 * want, $"望み {Col(v, "want")}・別の計器 {want}");
            Assert.True(Col(v, "gains") > 0 && Col(v, "losses") == 0 && Col(v, "regionMonths") == 1, "儲けの列");
            Assert.True(Col(v, "paid") <= r.Pops[r.InvestorPopIndex].PaidPerMonth.Value * (1 + 1e-9) && Col(v, "planned") <= Col(v, "budget") * (1 + 1e-9), "払いは投資家の払いの内・計画は予算の内");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }
}
