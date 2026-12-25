using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>兵士の層も平常の死と飢えの死の口に入る（設計 D:/PoB_work/spare_1205/root1225_soldierdeath.md 版 2・台帳 A177・形と数と門は〈AI の推奨・確認待ち〉）。
/// 盤面＝フランス（種 13）の開幕。食は試験が全員に満たして置く。期待は試験の手の数で、エンジンの死の式を呼ばない。</summary>
public class SoldierDeathTests
{
    static Simulation Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        Feed(sim.World);
        return sim;
    }

    static void Feed(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }

    static Pop Soldier(Region r) => r.Pops[r.SoldierPopIndex];

    static Pop Farmer(World w, Region r)
    {
        foreach (var p in r.Pops) if (!p.IsSoldier && p.ClassId == w.Coef.SoldierRecruitClassA && p.Size > 1) return p;
        throw new System.InvalidOperationException("農民が居ない");
    }

    static IEnumerable<Pop> Soldiers(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.IsSoldier && p.Size > 1e-9) yield return p; }

    static double SoldierSize(World w) { double s = 0; foreach (var p in Soldiers(w)) s += p.Size; return s; }

    /// <summary>標準の年齢の構成の男女を合わせて全部男にした構成（子供から老人まで居る・女が居ないので産まない）。</summary>
    static double[] AllMale()
    {
        var a = Pop.StdAges();
        for (int b = 0; b < a.Length; b += 2) { a[b] += a[b + 1]; a[b + 1] = 0; }
        return a;
    }

    /// <summary>男だけ・最上層と 1 つ下の層に半分ずつ。</summary>
    static double[] OldMen() { var a = new double[2 * Pop.Layout.Bands]; a[^2] = 0.5; a[^4] = 0.5; return a; }

    /// <summary>人口の段を 1 か月。平常の死が正（回復期でない）を前提として確かめ、死の台帳の増え（平常＋飢え）と出生を返す。</summary>
    static (double Deaths, double Births) Month(Simulation sim)
    {
        var w = sim.World; double d0 = w.DiagDeaths, b0 = w.DiagBirths;
        sim.DemographicStep();
        double d = w.DiagDeaths - d0;
        Assert.True(d > 0, $"前提：回復期（平常の死 0）の月になった（人口 {w.TotalPopulation:R}・扶養力 {w.DiagCapacity:R}）");
        return (d, w.DiagBirths - b0);
    }

    [Fact]
    public void 兵の死の率は同じ年齢の農民と同じ()
    {
        var sim = Board(); var w = sim.World; var s = Soldier(w.Region); var f = Farmer(w, w.Region);
        s.Ages = AllMale(); f.Ages = AllMale();
        double s0 = s.Size, f0 = f.Size;
        Assert.True(s0 > 1, "前提：首都に兵が居る");
        Month(sim);
        double ds = (s0 - s.Size) / s0, df = (f0 - f.Size) / f0;
        Assert.True(df > 1e-4, $"前提：農民の 1 人あたりの減り {df:R}");
        Assert.True(System.Math.Abs(ds - df) <= 1e-12, $"兵の 1 人あたりの死 {ds:R} が同じ年齢の農民 {df:R} と違う");
    }

    [Fact]
    public void 国の死の総数は兵の年齢に依らず民の死は兵が老いるほど減る()
    {
        (double Total, double Civil, double Mil) Arm(double[] ages)
        {
            var sim = Board(); var w = sim.World;
            foreach (var p in Soldiers(w)) p.Ages = (double[])ages.Clone();
            double mil0 = SoldierSize(w), civ0 = w.TotalPopulation - mil0;
            var (d, b) = Month(sim);
            double mil = SoldierSize(w), civ = w.TotalPopulation - mil;
            return (d, b - (civ - civ0), mil0 - mil);   // 兵は産まない＝出生は全部民
        }
        var young = Arm(Pop.SoldierAges()); var old = Arm(OldMen());
        Assert.True(System.Math.Abs(old.Total / young.Total - 1) <= 1e-9, $"国の死の総数が兵の年齢で変わった（若 {young.Total:R}・老 {old.Total:R}）");
        Assert.True(old.Mil > 3 * young.Mil && young.Mil > 0, $"老いた兵が多く死なない（若 {young.Mil:R}・老 {old.Mil:R}）");
        Assert.True(old.Civil < young.Civil, $"兵が老いても民の死が減らない（若 {young.Civil:R}・老 {old.Civil:R}）");
        Assert.True(System.Math.Abs((young.Civil - old.Civil) - (old.Mil - young.Mil)) <= 1e-9 * young.Total, "民の死の減りが兵の死の増えと違う");
    }

    [Fact]
    public void 飢えた兵は同じ飢えの農民と同じだけ死ぬ()
    {
        var sim = Board(); var w = sim.World; var c = w.Coef;
        var s = Soldier(w.Region); var f = Farmer(w, w.Region); Pop? fed = null;
        foreach (var p in Soldiers(w)) if (!ReferenceEquals(p, s)) { fed = p; break; }
        Assert.True(fed is not null, "前提：ほかの州にも兵が居る");
        s.Ages = AllMale(); f.Ages = AllMale(); fed!.Ages = AllMale();
        s.FoodMet = 0.4 * s.FoodNeed; f.FoodMet = 0.4 * f.FoodNeed;
        double s0 = s.Size, f0 = f.Size, e0 = fed.Size, pop0 = w.TotalPopulation, delta0 = w.PopulationDelta;
        Month(sim);
        double ds = (s0 - s.Size) / s0, df = (f0 - f.Size) / f0, de = (e0 - fed.Size) / e0;
        double expect = Calendar.PerYearToPerMonth(c.FamineExcessMortality) * System.Math.Pow((c.FamineDeathFillFloor - 0.4) / c.FamineDeathFillFloor, c.FamineExcessMortalityExponent);
        Assert.True(expect > 1e-6, $"前提：充足 0.4 の飢えの上乗せ {expect:R}");
        Assert.True(System.Math.Abs(ds - df) <= 1e-12, $"飢えた兵の 1 人あたりの死 {ds:R} が同じ飢えの農民 {df:R} と違う");
        Assert.True(System.Math.Abs(ds - de - expect) <= 1e-9, $"飢えの上乗せ {ds - de:R} が手の式 {expect:R} と違う");
        Assert.True(System.Math.Abs((w.TotalPopulation - pop0) - (w.PopulationDelta - delta0)) <= 1e-9 * pop0, "人口の台帳が閉じない");
    }

    [Fact]
    public void 相続税は死んだ兵の貯蓄にも同じ式で掛かる()
    {
        const double Per = 50.0;
        var sim = Board(); var w = sim.World; w.Inheritance = InheritanceLaw.Mid;   // 段の率 0.06
        foreach (var r in w.Regions)
        {
            r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0;   // 国庫へ届く割合 1
            foreach (var p in r.Pops) p.SetSavings(p.IsSoldier ? Per * p.Size : 0.0);
        }
        var s = Soldier(w.Region); double s0 = s.Size, sav0 = s.Savings.Value, tre0 = w.Treasury.Value, mil0 = SoldierSize(w), all0 = w.TotalPopulation;
        Month(sim);
        double dead = s0 - s.Size, paid = sav0 - s.Savings.Value;
        Assert.True(dead > 0, "兵が死なない");
        Assert.True(System.Math.Abs(paid - 0.06 * Per * dead) <= 1e-9 * sav0, $"兵の層の払い {paid:R} が 率×1 人の貯蓄×死者 {0.06 * Per * dead:R} と違う");
        double all = 0.06 * Per * (mil0 - SoldierSize(w));
        Assert.True(System.Math.Abs((w.Treasury.Value - tre0) - all) <= 1e-9 * System.Math.Max(1.0, Per * mil0), $"国庫の増え {w.Treasury.Value - tre0:R} が兵の請求の和 {all:R} と違う");
        Assert.True(all0 > mil0, "対照：兵のほかの層が居る");
    }

    [Fact]
    public void 毎月補充しながら六十年たっても老人の軍にならない()
    {
        var sim = Board(); var w = sim.World; var c = w.Coef;
        var target = new Dictionary<Pop, (Region R, double Size)>();
        foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0 && Soldier(r) is { Size: > 1e-9 } s) target[s] = (r, s.Size);
        Assert.True(target.Count > 0, "前提：兵が居る");
        for (int m = 0; m < 720; m++)
        {
            Feed(w);
            sim.DemographicStep();
            foreach (var r in w.Regions)
            {
                if (r.SoldierPopIndex < 0 || !target.TryGetValue(Soldier(r), out var t)) continue;
                double gap = t.Size - Soldier(r).Size;
                if (gap > 0) Military.MoveCohort(Farmer(w, r), Soldier(r), gap, c);   // 死んだ分だけ 20〜40 歳の男が入る
            }
        }
        double old = 0, all = 0, want = 0;
        foreach (var (s, t) in target) { old += s.Size * s.AgeShare(60, double.PositiveInfinity); all += s.Size; want += t.Size; }
        Assert.True(System.Math.Abs(all / want - 1) <= 1e-6, $"前提：補充で兵の数が保たれる（{all:R}／{want:R}）");
        Assert.True(old / all < 0.25, $"兵の 60 歳以上が {old / all:P1}");
        Assert.True(old > 0, "対照：老いた兵も少しは居る");
    }

    [Fact]
    public void 兵は産まず人口の台帳が閉じる()
    {
        // ふつうの月と、人口を減らして回復期（平常の死 0）にした月の 2 つ
        foreach (bool recover in new[] { false, true })
        {
            var sim = Board(); var w = sim.World;
            if (recover) { foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size *= 0.05; Feed(w); }
            var before = new Dictionary<Pop, double>(); foreach (var p in Soldiers(w)) before[p] = p.Size;
            double pop0 = w.TotalPopulation, delta0 = w.PopulationDelta, d0 = w.DiagDeaths, b0 = w.DiagBirths;
            sim.DemographicStep();
            Assert.True(w.DiagBirths > b0 && (w.DiagDeaths > d0) != recover, $"前提：回復期 {recover}（出生 {w.DiagBirths - b0:R}・死 {w.DiagDeaths - d0:R}）");
            foreach (var (s, n) in before)
            {
                if (recover) Assert.Equal(n, s.Size); else Assert.True(s.Size <= n, $"兵が増えた（{n:R}→{s.Size:R}）");
                Assert.Equal(0.0, s.AgeShare(0, 15));
                for (int b = 0; b < Pop.Layout.Bands; b++) Assert.Equal(0.0, s.Ages[2 * b + 1]);
            }
            Assert.True(System.Math.Abs((w.TotalPopulation - pop0) - (w.PopulationDelta - delta0)) <= 1e-9 * pop0, "人口の台帳が閉じない");
        }
    }
}
