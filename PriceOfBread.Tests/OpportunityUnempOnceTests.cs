using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2008) c289mu：移民の機会の値（<see cref="Territory.Opportunity"/>）は失業を 1 回だけ数える（思想⑨・00一覧 2 の 80）。
/// 失業の水準は州の 1 人あたりの稼ぎ（WagePremium＝失業者の稼ぎ 0 を含む州の所得÷国の平均）で、暮らしの落ち込みは州の不満度（充足の落ち込み）で数える。
/// 旧の形は失業の率 (1−失業÷人口) をもう 1 度掛けていた。盤面は試験の中で置く・期待値は試験の中で部品から組む（エンジンの機会の関数を期待値に使わない）。
/// ⚠突然変異 M1〈(1−失業÷人口) を戻す〉で U1・U1b が赤・M2〈不満度の項を外す〉で U1・U2 が赤・M3〈稼ぎの項を外す〉で U1・U3 が赤。</summary>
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

    /// <summary>U3：失業の水準を運ぶ稼ぎの項が働く＝州の稼ぎの比（WagePremium）を 0.5 下げると、機会は稼ぎの比 max(床,1+w(P−1)) の比だけ下がる。</summary>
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
