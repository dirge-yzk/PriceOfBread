using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>兵の給与の食の分は、その兵が居る州の、払う月の食の値段で決まり、食を買う前に渡る。
/// 盤面＝1 四半期の後のフランス。募集の 2 階級の賃金と自給を 0 にする（給与＝食の分だけ）・兵の貯えを 0 にする（買えるのは今月の給与の分だけ）。値段と在庫は月の決算の直前に置く。</summary>
public class SoldierFoodPriceTests
{
    static Pop Soldier(Region r) => r.Pops[r.SoldierPopIndex];
    static Pop Rich(Region r) => r.Pops[r.InvestorPopIndex];   // 盤面で動かすお金の受け手（お金は消さない＝月の終わりの保存の確かめが働いたまま）

    static (Simulation Sim, World W, Coefficients C) Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1);
        var w = sim.World; var c = w.Coef;
        c.MilitaryEnvelopeShare = new Share(1e9); c.MilitaryCadrePayRatio = 0; c.MaxSoldierFraction = new Share(1e-12);   // 器は十分・幹部の給与 0・兵は増えない
        return (sim, w, c);
    }

    /// <summary>月の決算の直前まで進め、州 i の 1 人の食の費用を cost(i) に置き、兵の貯えを 0 にして締める。戻り値＝州ごとの（兵の数・1 人の受け取り・今月の食の充足）。</summary>
    static (double Size, double Pay, double Fill)[] CloseMonth(Simulation sim, World w, Coefficients c, System.Func<int, double> cost, System.Action? last = null)
    {
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();
        for (int i = 0; i < w.Regions.Count; i++)
        {
            var r = w.Regions[i]; RecruitWageLaborPriceTests.PlaceFood(r, c, cost(i), 0.0);
            r.Markets[Catalog.LaborId].Price = r.Markets[Catalog.FarmLaborId].Price = 0;   // 賃金 0
            if (r.SoldierPopIndex >= 0) { Rich(r).SetSavings((Rich(r).Savings + Soldier(r).Savings).Value); Soldier(r).SetSavings(0); }
        }
        last?.Invoke();
        var size = w.Regions.Select(r => r.SoldierPopIndex >= 0 ? Soldier(r).Size : 0).ToArray();
        sim.StepDayClose(); w.FlushLog();
        return w.Regions.Select((r, i) => size[i] > 0 ? (size[i], Soldier(r).EarnedPerMonth.Value / size[i], Soldier(r).FoodMet / Soldier(r).FoodNeed) : (0, 0, double.NaN)).ToArray();
    }

    static void Fed((double Size, double Pay, double Fill)[] m, string when)
    {
        int n = 0;
        for (int i = 0; i < m.Length; i++) if (m[i].Size > 0) { n++; Assert.True(m[i].Fill > 0.999, $"{when}：州 {i} の兵の食の充足 {m[i].Fill:R}"); }
        Assert.True(n >= 3, $"前提：兵の居る州 {n}");
    }

    [Fact]
    public void 食の値段の違う州の兵は_それぞれ自分の州の値段で必要な食を買える()
    {
        var (sim, w, c) = Board();
        double Cost(int i) => i == 0 ? 0.2 : 3.0 * i;
        var m = CloseMonth(sim, w, c, Cost);
        Assert.Equal(1.0, w.FiscalFundingRatio.Value);
        double sum = 0;
        for (int i = 0; i < m.Length; i++)
            if (m[i].Size > 0) { Assert.True(System.Math.Abs(m[i].Pay - Cost(i)) <= 1e-9 * Cost(i), $"州 {i} の兵 1 人の給与 {m[i].Pay:R} ≠ 食の費用 {Cost(i):R}"); sum += m[i].Size * Cost(i); }
        Assert.True(System.Math.Abs(w.LastSoldierPayPerMonth.Value - sum) <= 1e-9 * sum, "国の請求＝州ごとの必要の和");
        Fed(m, "給与の月");
    }

    [Fact]
    public void 食の値段が1か月で2倍になっても_その月も次の月も飢えない()
    {
        var (sim, w, c) = Board();
        Fed(CloseMonth(sim, w, c, _ => 0.5), "前の月");
        Fed(CloseMonth(sim, w, c, _ => 1.0), "値上がりの月");
        Fed(CloseMonth(sim, w, c, _ => 1.0), "次の月");
    }

    [Fact]
    public void 国庫が足りない時は全ての州の兵が同じ率で減る()
    {
        var (sim, w, c) = Board();
        w.FiscalEnabled = false;   // 借りも切り下げもしない＝払える額で止まる
        double Cost(int i) => 0.2 + 3.0 * i;
        var m = CloseMonth(sim, w, c, Cost, () =>
        {
            double claim = 0; for (int i = 0; i < w.Regions.Count; i++) if (w.Regions[i].SoldierPopIndex >= 0) claim += Soldier(w.Regions[i]).Size * Cost(i);
            Rich(w.Region).SetSavings(Rich(w.Region).Savings.Value + w.Treasury.Value); w.SetTreasuryRaw(0); w.LastRevenuePerMonth = new MoneyPerMonth(0.5 * claim);
        });
        double rate = w.FiscalFundingRatio.Value; Assert.True(rate > 0.01 && rate < 0.6, $"前提：国庫が足りない（率 {rate:R}）");
        for (int i = 0; i < m.Length; i++)
            if (m[i].Size > 0) Assert.True(System.Math.Abs(m[i].Pay - rate * Cost(i)) <= 1e-9 * Cost(i), $"州 {i}：{m[i].Pay:R} ≠ 率 {rate:R}×{Cost(i):R}");
    }

    [Fact]
    public void 兵が0の州は給与も請求も0で数が壊れない()
    {
        var (sim, w, c) = Board(); int zero = -1;
        for (int i = 1; i < w.Regions.Count && zero < 0; i++) if (w.Regions[i].SoldierPopIndex >= 0) zero = i;
        var m = CloseMonth(sim, w, c, i => 1.0 + i, () => { var s = Soldier(w.Regions[zero]); Military.MoveCohort(s, w.Regions[zero].Pops.First(p => !p.IsSoldier && p.ClassId == c.SoldierRecruitClassA), s.Size, c); s.Size = 0; });
        var e = Soldier(w.Regions[zero]);
        Assert.Equal(0.0, w.Regions[zero].SoldierPayBudget);
        Assert.Equal(0.0, e.EarnedPerMonth.Value); Assert.True(System.Math.Abs(e.Savings.Value) <= 1e-12, $"貯え {e.Savings.Value:R}（人を移した時の丸めの塵だけ）");
        double sum = 0; for (int i = 0; i < m.Length; i++) sum += m[i].Size * (1.0 + i);
        Assert.True(sum > 0 && System.Math.Abs(w.LastSoldierPayPerMonth.Value - sum) <= 1e-9 * sum, "請求＝兵の居る州の和");
        Assert.True(double.IsFinite(Military.RecruitWage(w.Regions[zero], c)), "単価が数でない");
    }

    [Fact]
    public void 請求が数える1人の食の必要は_月の経済が兵に数えた必要と同じ()
    {
        var (sim, w, c) = Board();
        var m = CloseMonth(sim, w, c, _ => 0.5); int n = 0;
        for (int i = 0; i < m.Length; i++)
        {
            if (!(m[i].Size > 0)) continue;
            EconomyStep.CheapFoodUnit(w.Regions[i], c, out double need); n++;
            Assert.True(System.Math.Abs(Soldier(w.Regions[i]).FoodNeed / m[i].Size - need) <= 1e-9, $"州 {i}：月の経済の必要 {Soldier(w.Regions[i]).FoodNeed / m[i].Size:R}・請求の必要 {need:R}");
        }
        Assert.True(n >= 3, $"前提：兵の居る州 {n}");
    }
}
