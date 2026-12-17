using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2008) c289mu：移民の機会の値（<see cref="Territory.Opportunity"/>）は失業を 1 回だけ数える（思想⑨・00一覧 2 の 80）。
/// 失業は稼ぎ→充足→不満度の道（暮らしの落ち込み）と食の充足（StayValue・MoveValue）で数える＝作者 2026-12-09 の最長経路。旧の形は失業の率 (1−失業÷人口) を近道でもう 1 度掛けていた。
/// 稼ぎの項（WagePremium＝国の平均で割った州の稼ぎ）は国の中の相対だけを運ぶ＝失業の衝撃をほとんど運ばない（事前登録の追記 14. の ρ_c≈0）。
/// 盤面は試験の中で置く・期待値は試験の中で部品から組む（エンジンの機会の関数を期待値に使わない）。
/// ⚠突然変異 M1〈(1−失業÷人口) を戻す〉で U1・U1b・U4 が赤・M2〈不満度の項を外す〉で U1・U2・U4 が赤・M3〈稼ぎの項を外す〉で U1・U3・U4 が赤・M4〈NeedFill を 1 に固定〉で U4 が赤・M5〈失業のある層の充足を両方の道ごと固定〉と M6〈失業の無い層の充足を固定〉では U4 は緑のまま＝U4 は失業者の稼ぎ→充足の道を工場停止の物価と品不足の道から分けていない（分けるのは U5・M5 で U5 が赤）（(2019) c291uf・前提の値は measurements/m2019_20261218）。</summary>
public class OpportunityUnempOnceTests
{
    private const double Floor = 0.1;   // Territory.OpportunityFactorFloor と同じ値（写さず試験の中に置く）

    private static double AvgDiscontent(Region r, Coefficients c)
    {
        double dis = 0, size = 0;
        foreach (var p in r.Pops)
        {
            if (!p.IsCommoner) continue;
            double s = p.NeedFill, refv = p.LivingRef < 0 ? s : p.LivingRef, want = refv - s;
            double d = want > 0 ? System.Math.Min(1.0, c.WantWeight * want) : 0;
            dis += d * p.Size; size += p.Size;
        }
        return size > 1e-9 ? dis / size : 0;
    }

    /// <summary>試験の中で組む機会＝生産性×稼ぎ×土地×押し×住居（失業の率を掛けない）。</summary>
    private static double Expected(Region r, Coefficients c)
    {
        double wage = System.Math.Max(Floor, 1.0 + c.OpportunityWageWeight * (r.WagePremium - 1.0));
        double push = System.Math.Max(Floor, 1.0 - AvgDiscontent(r, c) - c.CrimePushWeight * r.CrimeRate);
        double hous = System.Math.Max(Floor, 1.0 - c.HousingMigrationFriction * (1.0 - r.HousingFill));
        return r.ProductivityBonus * wage * Territory.LandFactor(r, r.SumRuralPopulation(), c) * push * hous;
    }

    private static double FoodFillOf(Region r)
    {
        double v = 0, w = 0;
        foreach (var p in r.Pops) { if (!p.IsCommoner) continue; v += p.Size * p.FoodFill; w += p.Size; }
        return w > 1e-9 ? v / w : 1.0;
    }

    private static double UnempShare(Region r)
    {
        double u = 0; foreach (var p in r.Pops) if (!p.IsSoldier) u += p.Size * p.UnemploymentRate.Value;
        return u / r.SumPopulation();
    }

    /// <summary>U1：最も人口の多い州の工場と採掘を全て止めて 3 か月進めた盤面（稼ぎ→充足→不満度の道を通る）で、失業は上がり、
    /// 機会は部品の積（失業の率を掛けない）に一致する＝下がりは稼ぎと不満度の道の 1 回分だけ。対照の盤面（止めない）でも同じ一致。</summary>
    [Fact]
    public void U1_失業の衝撃で機会の下がりは稼ぎと不満度の道の1回分だけ()
    {
        var a = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var b = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        a.Run(8); b.Run(8);
        int ri = 0; double best = -1;
        for (int i = 0; i < a.World.Regions.Count; i++) { double s = a.World.Regions[i].SumPopulation(); if (s > best) { best = s; ri = i; } }
        int closed = 0;
        foreach (var pr in b.World.Regions[ri].Producers)
            if (!Catalog.IsLaborGood(pr.GoodId)) { pr.Capacity = 0; pr.Scale = 0; pr.BuiltScale = 0; pr.Bankrupt = true; closed++; }
        Assert.True(closed > 0, "前提が崩れた：止める作り手が無い");
        for (int d = 0; d < 3 * Calendar.DaysPerMonth; d++) { a.StepDay(); b.StepDay(); }
        Region ra = a.World.Regions[ri], rb = b.World.Regions[ri];
        var ca = a.World.Coef; var cb = b.World.Coef;
        double ua = UnempShare(ra), ub = UnempShare(rb);
        Assert.True(ub - ua >= 0.03, $"前提が崩れた：失業が上がらない（対照 {ua:G4}・止めた {ub:G4}）");
        Assert.True(AvgDiscontent(rb, cb) > AvgDiscontent(ra, ca), "前提が崩れた：稼ぎ→充足→不満度の道が動かない");
        foreach (var (r, c, tag) in new[] { (ra, ca, "対照"), (rb, cb, "止めた") })
        {
            double got = Territory.Opportunity(r, c), exp = Expected(r, c);
            Assert.True(exp > 0 && System.Math.Abs(got - exp) <= 1e-12 * exp,
                $"{tag}：機会 {got:G10} ≠ 部品の積 {exp:G10}（比 {got / exp:G6}・1−失業 {1 - UnempShare(r):G6}）＝失業を 2 回数えている");
        }
        Assert.True(Territory.Opportunity(rb, cb) < Territory.Opportunity(ra, ca), "失業の衝撃で機会が下がらない（稼ぎと不満度の道が死んでいる）");
    }

    /// <summary>U4（腕の前の反証役の中 1・(2015) で食の作り手を残す形へ）：国の全ての州の工場と採掘だけを止め（食の連鎖の作り手は残す）て 3 か月進めた盤面（国全体の失業の衝撃＝上がり約 0.01・対照 0.0202・止めた 0.0302・食の充足は両方 1・不満度 0.0009→0.195・工場停止の物価と品不足の道も運ぶ）で、
    /// 全ての州の機会は部品の積（失業の率を掛けない）に一致し、越境の送り元の値（StayValue の人口の重みの平均）は対照より下がり、その下がりは
    /// 不満度の道で起きる＝失業の水準は直の項を外しても越境の比べに届く（稼ぎの項は国の中の相対なので運ばない）。</summary>
    [Fact]
    public void U4_国全体の失業の衝撃は不満度の道で越境の送り元の値を下げる()
    {
        var a = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var b = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        a.Run(8); b.Run(8);
        var chain = new System.Collections.Generic.HashSet<int>();   // 食の連鎖＝栄養が正の財とその農の投入（残す・鉱物と鉄は止める側）
        var todo = new System.Collections.Generic.Stack<int>();
        foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && chain.Add(g.Id)) todo.Push(g.Id);
        while (todo.Count > 0) foreach (var inp in Catalog.Goods[todo.Pop()].Inputs) if (!Catalog.IsMineral(inp.GoodId) && inp.GoodId != Catalog.IronId && chain.Add(inp.GoodId)) todo.Push(inp.GoodId);   // 採掘と鉄（工場）は残さない
        int closed = 0, kept = 0;
        foreach (var r in b.World.Regions)
            foreach (var pr in r.Producers)
            {
                if (Catalog.IsLaborGood(pr.GoodId)) continue;
                if (chain.Contains(pr.GoodId)) { kept++; continue; }
                pr.Capacity = 0; pr.Scale = 0; pr.BuiltScale = 0; pr.Bankrupt = true; closed++;
            }
        Assert.True(closed > 0, "前提が崩れた：止める作り手が無い");
        Assert.True(kept > 0, "前提が崩れた：残す食の作り手が無い");
        for (int d = 0; d < 3 * Calendar.DaysPerMonth; d++) { a.StepDay(); b.StepDay(); }
        double Mean(Simulation s, System.Func<Region, Coefficients, double> f)
        {
            double v = 0, w = 0;
            foreach (var r in s.World.Regions) { double p = r.SumPopulation(); if (p >= 1.0) { v += p * f(r, s.World.Coef); w += p; } }
            return v / w;
        }
        double uA = Mean(a, (r, c) => UnempShare(r)), uB = Mean(b, (r, c) => UnempShare(r));
        Assert.True(uB - uA >= 0.005, $"前提が崩れた：国の失業が上がらない（対照 {uA:G4}・止めた {uB:G4}）");
        double foodA = Mean(a, (r, c) => FoodFillOf(r)), foodB = Mean(b, (r, c) => FoodFillOf(r));
        Assert.True(System.Math.Abs(foodA - foodB) <= 0.02, $"前提が崩れた：食の充足の差が大きい（対照 {foodA:G6}・止めた {foodB:G6}）＝食の道の効きが混ざる");
        int checkedRegions = 0;
        foreach (var s in new[] { a, b })
            foreach (var r in s.World.Regions)
            {
                if (!(r.SumPopulation() >= 1.0)) continue;
                double got = Territory.Opportunity(r, s.World.Coef), exp = Expected(r, s.World.Coef);
                Assert.True(exp > 0 && System.Math.Abs(got - exp) <= 1e-12 * exp, $"{r.Name}：機会 {got:G10} ≠ 部品の積 {exp:G10}");
                checkedRegions++;
            }
        Assert.True(checkedRegions >= 4, $"前提が崩れた：調べた州 {checkedRegions}");
        double disA = Mean(a, (r, c) => AvgDiscontent(r, c)), disB = Mean(b, (r, c) => AvgDiscontent(r, c));
        Assert.True(disB > disA, $"前提が崩れた：稼ぎ→充足→不満度の道が動かない（対照 {disA:G6}・止めた {disB:G6}）");
        double pushA = Mean(a, (r, c) => System.Math.Max(Floor, 1.0 - AvgDiscontent(r, c) - c.CrimePushWeight * r.CrimeRate));
        double pushB = Mean(b, (r, c) => System.Math.Max(Floor, 1.0 - AvgDiscontent(r, c) - c.CrimePushWeight * r.CrimeRate));
        Assert.True(pushB < pushA, $"国全体の失業で不満度の項が下がらない（対照 {pushA:G6}・止めた {pushB:G6}）＝水準が越境の比べに届かない");
        double stayA = Mean(a, Territory.StayValue), stayB = Mean(b, Territory.StayValue);
        Assert.True(stayB < stayA, $"越境の送り元の値が下がらない（対照 {stayA:G6}・止めた {stayB:G6}）");
    }

    /// <summary>U5（(2024) c292ue・0 の 149′）：労働の層の稼ぎだけを落とした盤面で、稼ぎ→買い→充足→不満度→機会の道を測る（U4 は工場停止の物価と品不足の道と混ざる）。
    /// 稼ぎは清算の呼びの中で積まれ同じ呼びの末で精算される＝試験からは精算の後の形で置く：1 か月進めた後に労働の層（生産者の LaborPopIndex が指す層）の
    /// 稼ぎの記録 LastEarnedPerMonth を 0.1 倍にし、その月の稼ぎの 90% 分を貯蓄から同じ州の投資家の貯蓄へ移す（貨幣保存・稼ぎの行き先が投資家へ移った 1 か月と同じ）。値段・供給・他の層は同じ。労働の層の貯蓄は月の稼ぎの 2 倍へ（蓄えが厚いと買いが予算で縛られず稼ぎの道が見えない）・最大の州の工場と採掘は 3 つの盤面で同じに止める（失業のある層を作る＝差は稼ぎだけ）。失業のある労働の層で、翌 1 か月進めて a（対照）・b（落とす）・c（落とさない）を比べる。
    /// 期待値は部品（LivingRef−NeedFill と WantWeight）から試験の中で組む。</summary>
    [Fact]
    public void U5_労働の層の稼ぎだけが落ちると充足と不満度と機会が下がる()
    {
        var a = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var b = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var c0 = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        a.Run(8); b.Run(8); c0.Run(8);
        var chain = new System.Collections.Generic.HashSet<int>();   // 食の連鎖（U4 と同じ）＝残す。他の工場と採掘は 3 つの盤面で同じに止める＝失業のある層を作る（差は稼ぎだけ）
        var todo = new System.Collections.Generic.Stack<int>();
        foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && chain.Add(g.Id)) todo.Push(g.Id);
        while (todo.Count > 0) foreach (var inp in Catalog.Goods[todo.Pop()].Inputs) if (!Catalog.IsMineral(inp.GoodId) && inp.GoodId != Catalog.IronId && chain.Add(inp.GoodId)) todo.Push(inp.GoodId);
        int big = 0; { double best = -1; for (int i = 0; i < a.World.Regions.Count; i++) { double q = a.World.Regions[i].SumPopulation(); if (q > best) { best = q; big = i; } } }
        foreach (var s in new[] { a, b, c0 })
            foreach (var r in s.World.Regions.Where((_, i) => i == big))
                foreach (var pr in r.Producers)
                    if (!Catalog.IsLaborGood(pr.GoodId) && !chain.Contains(pr.GoodId)) { pr.Capacity = 0; pr.Scale = 0; pr.BuiltScale = 0; pr.Bankrupt = true; }
        for (int d = 0; d < Calendar.DaysPerMonth; d++) { a.StepDay(); b.StepDay(); c0.StepDay(); }
        var labor = new System.Collections.Generic.HashSet<(int, int)>();
        for (int ri = 0; ri < b.World.Regions.Count; ri++)
            foreach (var pr in b.World.Regions[ri].Producers)
                if (Catalog.IsLaborGood(pr.GoodId) && pr.LaborPopIndex >= 0 && pr.LaborPopIndex < b.World.Regions[ri].Pops.Count && b.World.Regions[ri].Pops[pr.LaborPopIndex].IsCommoner)
                    labor.Add((ri, pr.LaborPopIndex));
        double bufM = 2.0;   // 労働の層の貯蓄を月の稼ぎの 2 倍へ（3 か月以上の蓄えでは買いが予算で縛られず稼ぎの道が見えない＝探査の記録 measurements/m2024_20261218/probe.txt）
        foreach (var s in new[] { a, b, c0 })
            foreach (var (ri, pi) in labor)
            {
                var lp = s.World.Regions[ri].Pops[pi]; var inv = s.World.Regions[ri].Pops[s.World.Regions[ri].InvestorPopIndex];
                double old = lp.LastEarnedPerMonth.Value;
                if (inv == lp || !(old > 0)) continue;
                double mv = lp.Savings.Value - bufM * old;
                lp.SetSavings(lp.Savings.Value - mv); inv.SetSavings(inv.Savings.Value + mv);
            }
        int cut = 0;
        foreach (var (ri, pi) in labor)
        {
            var lp = b.World.Regions[ri].Pops[pi];
            double old = lp.LastEarnedPerMonth.Value;
            if (!(old > 0) || !(lp.Size > 1.0)) continue;
            var inv = b.World.Regions[ri].Pops[b.World.Regions[ri].InvestorPopIndex];
            if (inv == lp) continue;
            double moved = System.Math.Min(lp.Savings.Value, 0.9 * old);   // 引いた分は同じ州の投資家の貯蓄へ（貨幣保存＝稼ぎの行き先が労働の層から投資家へ移った盤面）
            lp.SetSavings(lp.Savings.Value - moved); inv.SetSavings(inv.Savings.Value + moved);
            lp.LastEarnedPerMonth = new MoneyPerMonth(0.1 * old);
            cut++;
        }
        Assert.True(cut >= 4, $"前提が崩れた：稼ぎを落とした労働の層 {cut}");
        for (int d = 0; d < Calendar.DaysPerMonth; d++) { a.StepDay(); b.StepDay(); c0.StepDay(); }
        double Fill(Simulation s, bool isLabor, out double size, System.Collections.Generic.HashSet<(int, int)> set = null)
        {
            double v = 0, w = 0;
            for (int ri = 0; ri < s.World.Regions.Count; ri++)
                for (int pi = 0; pi < s.World.Regions[ri].Pops.Count; pi++)
                {
                    var p = s.World.Regions[ri].Pops[pi];
                    if (!p.IsCommoner || pi == s.World.Regions[ri].InvestorPopIndex || labor.Contains((ri, pi)) != isLabor || (set is not null && !set.Contains((ri, pi)))) continue;
                    v += p.Size * p.NeedFill; w += p.Size;
                }
            size = w; return w > 1e-9 ? v / w : 1.0;
        }
        double Disc(Simulation s, System.Collections.Generic.HashSet<(int, int)> set = null)
        {
            double v = 0, w = 0;
            foreach (var (ri, pi) in set ?? labor)
            {
                var p = s.World.Regions[ri].Pops[pi]; double f = p.NeedFill, refv = p.LivingRef < 0 ? f : p.LivingRef, want = refv - f;
                v += p.Size * (want > 0 ? System.Math.Min(1.0, s.World.Coef.WantWeight * want) : 0); w += p.Size;
            }
            return v / w;
        }
        var jobless = new System.Collections.Generic.HashSet<(int, int)>();   // 失業のある労働の層（落とした盤面 b で失業の率が正）
        foreach (var (ri, pi) in labor) if (b.World.Regions[ri].Pops[pi].UnemploymentRate.Value > 0) jobless.Add((ri, pi));
        Assert.True(jobless.Count >= 2, $"前提が崩れた：失業のある労働の層 {jobless.Count}");
        double laborA = Fill(a, true, out double sizeA, jobless), laborB = Fill(b, true, out _, jobless), laborC = Fill(c0, true, out _, jobless);
        double othA = Fill(a, false, out _), othB = Fill(b, false, out _);
        Assert.True(sizeA > 0, "前提が崩れた：労働の層の人口が 0");
        Assert.True(laborA - laborB >= 0.02, $"失業のある労働の層の充足が稼ぎの落ちで下がらない（対照 {laborA:G6}・落とした {laborB:G6}）＝稼ぎ→買い→充足の道が死んでいる");
        Assert.True(laborA - laborB > System.Math.Abs(othA - othB), $"他の層の充足の差 {System.Math.Abs(othA - othB):G6} が労働の層の差 {laborA - laborB:G6} 以上＝稼ぎの道でなく物価と品不足の道が主");
        Assert.True(Disc(b, jobless) > Disc(a, jobless), $"労働の層の不満度が上がらない（対照 {Disc(a, jobless):G6}・落とした {Disc(b, jobless):G6}）");
        Assert.Equal(laborA, laborC);   // 対照：落とさない盤面は動かない（同じ種で同じ道）
        Assert.Equal(Disc(a, jobless), Disc(c0, jobless));
        double Mean(Simulation s, System.Func<Region, Coefficients, double> f) { double v = 0, w = 0; foreach (var r in s.World.Regions) { double p = r.SumPopulation(); if (p >= 1.0) { v += p * f(r, s.World.Coef); w += p; } } return v / w; }
        double pushA = Mean(a, (r, c) => System.Math.Max(Floor, 1.0 - AvgDiscontent(r, c) - c.CrimePushWeight * r.CrimeRate));
        double pushB = Mean(b, (r, c) => System.Math.Max(Floor, 1.0 - AvgDiscontent(r, c) - c.CrimePushWeight * r.CrimeRate));
        Assert.True(pushB < pushA, $"機会の押しの項が下がらない（対照 {pushA:G6}・落とした {pushB:G6}）＝不満度が機会へ届かない");
    }

    /// <summary>U1b：失業の率だけを上げ（稼ぎ・充足・不満度は同じ）、機会は動かない。</summary>
    [Fact]
    public void U1b_失業の率だけでは機会は動かない()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        sim.Run(1);
        var r = sim.World.Region; var c = sim.World.Coef;
        double o0 = Territory.Opportunity(r, c);
        int raised = 0;
        foreach (var p in r.Pops) if (p.IsCommoner) { p.UnemploymentRate = new Share(System.Math.Min(1.0, p.UnemploymentRate.Value + 0.5)); raised++; }
        Assert.True(raised > 0 && o0 > 0, $"前提が崩れた：平民 {raised}・機会 {o0}");
        Assert.True(UnempShare(r) >= 0.3, $"前提が崩れた：失業 {UnempShare(r)}");
        Assert.Equal(o0, Territory.Opportunity(r, c));
    }

    /// <summary>U2：失業 0 で充足だけが落ちた盤面（平民の参照点を充足 +0.25）で、機会は押しの比 max(床,1−D−犯罪)÷max(床,1−犯罪) だけ下がる（不満度の道が働く）。</summary>
    [Fact]
    public void U2_失業0で充足が落ちると不満度の項で機会が下がる()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        sim.Run(1);
        var r = sim.World.Region; var c = sim.World.Coef;
        foreach (var p in r.Pops) { p.UnemploymentRate = new Share(0); p.LivingRef = p.NeedFill; }
        double o0 = Territory.Opportunity(r, c);
        foreach (var p in r.Pops) if (p.IsCommoner) p.LivingRef = p.NeedFill + 0.25;
        double d = AvgDiscontent(r, c);
        Assert.True(d > 0.1, $"前提が崩れた：不満度 {d}");
        double crime = c.CrimePushWeight * r.CrimeRate;
        double ratio = System.Math.Max(Floor, 1.0 - d - crime) / System.Math.Max(Floor, 1.0 - crime);
        double o1 = Territory.Opportunity(r, c);
        Assert.True(ratio < 0.95, $"前提が崩れた：押しの比 {ratio}");
        Assert.True(System.Math.Abs(o1 - o0 * ratio) <= 1e-12 * o0, $"機会 {o1:G10} ≠ {o0:G10}×押しの比 {ratio:G6}");
    }

    /// <summary>U3：稼ぎの項が働く（国の中の相対の稼ぎ）＝州の稼ぎの比（WagePremium）を 0.5 下げると、機会は稼ぎの比 max(床,1+w(P−1)) の比だけ下がる。</summary>
    [Fact]
    public void U3_州の1人あたりの稼ぎが下がると稼ぎの項で機会が下がる()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        sim.Run(1);
        var r = sim.World.Region; var c = sim.World.Coef;
        r.WagePremium = 1.5;
        double o0 = Territory.Opportunity(r, c);
        r.WagePremium = 1.0;
        double o1 = Territory.Opportunity(r, c);
        double ratio = System.Math.Max(Floor, 1.0) / System.Math.Max(Floor, 1.0 + c.OpportunityWageWeight * 0.5);
        Assert.True(c.OpportunityWageWeight > 0 && o0 > 0, $"前提が崩れた：稼ぎの重み {c.OpportunityWageWeight}・機会 {o0}");
        Assert.True(System.Math.Abs(o1 - o0 * ratio) <= 1e-12 * o0, $"機会 {o1:G10} ≠ {o0:G10}×稼ぎの比 {ratio:G6}");
    }
}
