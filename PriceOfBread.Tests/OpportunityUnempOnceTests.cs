using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2008) c289mu：移民の機会の値（<see cref="Territory.Opportunity"/>）は失業を 1 回だけ数える（思想⑨・00一覧 2 の 80）。
/// 失業は州の稼ぎ（WagePremium）と食の充足（StayValue・MoveValue）で数える。旧の形は失業の率 (1−失業÷人口) を近道でもう 1 度掛けていた。
/// (2198) c338md：不満度の道は消した（台帳 A138＝移住は不満度を読まない）＝U2 と U4（不満度の項で機会が下がる・越境に届く）は規則ごと消し、U1 は部品の積の一致だけを見る。
/// 稼ぎの項（WagePremium＝国の平均で割った州の稼ぎ）は国の中の相対だけを運ぶ＝国全体の失業は国をまたぐ比べに届かない（埋めるのは国をまたぐ移民の作り直し・台帳 A090）。
/// 盤面は試験の中で置く・期待値は試験の中で部品から組む（エンジンの機会の関数を期待値に使わない）。
/// ⚠突然変異 M1〈(1−失業÷人口) を戻す〉で U1・U1b が赤・M3〈稼ぎの項を外す〉で U1・U3 が赤・M4〈NeedFill を 1 に固定〉で U1・U5 が赤・M5〈失業のある層だけ NeedFill を 1 に固定〉で U5 が赤・M6〈失業の無い層だけ固定〉では U5 は緑＝失業のある層の充足は両方の道ごと U5 が固定する（(2019) c291uf・(2033) c295u5）。道そのものを切る突然変異（(2040) c297u6）：MB〈月初の RemainingBudget を貯蓄から取らず 0〉で U1・U5 が赤・MS〈精算で稼ぎを足さない〉と MS2〈精算で貯蓄を動かさない〉は貨幣保存の例外で赤（道の証拠にならない・measurements/m2040_20261218_mut_MS*.txt）。</summary>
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

    /// <summary>試験の中で組む機会＝生産性×稼ぎ×土地×住居（失業の率も不満度も掛けない）。</summary>
    private static double Expected(Region r, Coefficients c)
    {
        double wage = System.Math.Max(Floor, 1.0 + c.OpportunityWageWeight * (r.WagePremium - 1.0));
        double hous = System.Math.Max(Floor, 1.0 - c.HousingMigrationFriction * (1.0 - r.HousingFill));
        return r.ProductivityBonus * wage * Territory.LandFactor(r, r.SumRuralPopulation(), c) * hous;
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

    /// <summary>U1：最も人口の多い州の工場と採掘を全て止めて 3 か月進めた盤面で、失業も不満度も上がり、それでも
    /// 機会は部品の積（失業の率も不満度も掛けない）に一致する。対照の盤面（止めない）でも同じ一致。</summary>
    [Fact]
    public void U1_失業の衝撃の後も機会は部品の積で失業も不満度も掛けない()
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
        // (2102) c314lb 事前登録 8.：前提〈ub−ua が 0.03 以上〉を〈L_c が 0.03 以上〉かつ〈ub が ua より大きい〉へ（盤の値を見る前に決めた読み方）。
        //   L_c＝対照 a の同じ州で、止めた作り手（労働の財でない作り手）が最後の月に受け取った労働力（Output×労働の投入の量×その労働の財の配り率）の和÷州の労働力の作った量の和。
        double lcGot = 0, lcMade = 0;
        foreach (var pr in ra.Producers)
            if (!Catalog.IsLaborGood(pr.GoodId)) foreach (var inp in pr.Inputs) if (Catalog.IsLaborGood(inp.GoodId)) lcGot += pr.Output * inp.QtyPerOutput * ra.Markets[inp.GoodId].LastRation.Value;
        foreach (var g in ra.Goods) if (Catalog.IsLaborGood(g.Id)) lcMade += ra.Markets[g.Id].LastProduced;
        double lc = lcMade > 0 ? lcGot / lcMade : 0;
        Assert.True(lc >= 0.03, $"前提が崩れた：止めた作り手の労働力の割合 L_c {lc:G4} が小さい（対照 {ua:G4}・止めた {ub:G4}）");
        Assert.True(ub > ua, $"前提が崩れた：失業が上がらない（対照 {ua:G4}・止めた {ub:G4}）");
        Assert.True(AvgDiscontent(rb, cb) > AvgDiscontent(ra, ca), "前提が崩れた：稼ぎ→充足→不満度の道が動かない");
        foreach (var (r, c, tag) in new[] { (ra, ca, "対照"), (rb, cb, "止めた") })
        {
            double got = Territory.Opportunity(r, c), exp = Expected(r, c);
            Assert.True(exp > 0 && System.Math.Abs(got - exp) <= 1e-12 * exp,
                $"{tag}：機会 {got:G10} ≠ 部品の積 {exp:G10}（比 {got / exp:G6}・1−失業 {1 - UnempShare(r):G6}）＝失業か不満度を掛けている");
        }
    }

    /// <summary>U5（(2033) c295u5・0 の 149′）：労働の層の稼ぎが 1 か月分落ちた盤面で、精算の後の貯蓄→翌月の買い→充足が下がる（稼ぎ→買い→充足の単体の機構）。
    /// 盤面は事前登録（measurements/m2033_20261218_prereg_u5.txt）で固定（貯蓄の倍 1 だけは後の直しで、試験が赤になった後に選んだ＝事前登録の値は 2）：最大の州の工場と採掘を 3 つの盤面で同じに止め（失業のある層を作る）、労働の層（生産者の LaborPopIndex が指す平民の層）の貯蓄を月の稼ぎの 1 倍へ置く（差額は投資家へ＝貨幣保存）。
    /// b だけ稼ぎの 90% 分を貯蓄から投資家へ移す。a（対照）・b（落とす）・c（落とさない）を 1 か月進めて、b で失業の率が正の労働の層の充足を比べる。
    /// 穴の名乗り：盤面は精算（Pop.SettleMonth）を通らない（貯蓄を SetSavings で直に置く）＝稼ぎ→貯蓄の道は U5 が見ない。見るのは貯蓄→月初の予算→買い→充足の道（MB で赤）。
    /// 盤面の由来：前の線（c292ue）で結果の後に選んだ盤面を写し、腕の前に固定して同じ結果を再現した（結果の後に選んだ事実は消えない）。</summary>
    [Fact]
    public void U5_労働の層の稼ぎが落ちると精算後の貯蓄を通って翌月の充足が下がる()
    {
        var a = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var b = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var c0 = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        a.Run(8); b.Run(8); c0.Run(8);
        var chain = new System.Collections.Generic.HashSet<int>();   // 食の連鎖＝栄養が正の財とその農の投入（鉱物と鉄は止める側）＝残す。他の工場と採掘は 3 つの盤面で同じに止める
        var todo = new System.Collections.Generic.Stack<int>();
        foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && chain.Add(g.Id)) todo.Push(g.Id);
        while (todo.Count > 0) foreach (var inp in Catalog.Goods[todo.Pop()].Inputs) if (!Catalog.IsMineral(inp.GoodId) && inp.GoodId != Catalog.IronId && chain.Add(inp.GoodId)) todo.Push(inp.GoodId);
        int big = 0; { double best = -1; for (int i = 0; i < a.World.Regions.Count; i++) { double q = a.World.Regions[i].SumPopulation(); if (q > best) { best = q; big = i; } } }
        foreach (var s in new[] { a, b, c0 })
            foreach (var pr in s.World.Regions[big].Producers)
                if (!Catalog.IsLaborGood(pr.GoodId) && !chain.Contains(pr.GoodId)) { pr.Capacity = 0; pr.Scale = 0; pr.BuiltScale = 0; pr.Bankrupt = true; }
        for (int d = 0; d < Calendar.DaysPerMonth; d++) { a.StepDay(); b.StepDay(); c0.StepDay(); }
        var labor = new System.Collections.Generic.HashSet<(int, int)>();
        for (int ri = 0; ri < b.World.Regions.Count; ri++)
            foreach (var pr in b.World.Regions[ri].Producers)
                if (Catalog.IsLaborGood(pr.GoodId) && pr.LaborPopIndex >= 0 && pr.LaborPopIndex < b.World.Regions[ri].Pops.Count && b.World.Regions[ri].Pops[pr.LaborPopIndex].IsCommoner
                    && !(b.World.Regions[ri].Pops[pr.LaborPopIndex].SubsistenceShare > 0))   // (2104) c315ss ㊴ 母集合：主食を自分の畑で作って食べる農家の層（自給の割合＞0）は稼ぎ→買い→充足の道の外（主食は市場を通らない）
                    labor.Add((ri, pr.LaborPopIndex));
        // 線 fx/investset：2.0 → 1.0。工場を儲けから建てる世界では、工場労働者の 1 人の稼ぎがこの盤で 3.5 倍（0.38→1.33）になり、稼ぎの 90% を引いても残りの 1.1 か月分で棚の物を買い切れた（充足の差 0.105→0.015）
        // ＝〈落とすと予算が縛る〉という盤の前提が消えた。貯蓄を月の稼ぎの 1 倍へ置き、落とした側の予算が縛る盤に戻す。Assert の文と閾値は同じ。
        const double bufM = 1.0;   // 労働の層の貯蓄を月の稼ぎの 1 倍へ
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
            double moved = System.Math.Min(lp.Savings.Value, 0.9 * old);   // 引いた分は同じ州の投資家へ（貨幣保存）
            lp.SetSavings(lp.Savings.Value - moved); inv.SetSavings(inv.Savings.Value + moved);
            cut++;
        }
        Assert.True(cut >= 4, $"前提が崩れた：稼ぎを落とした労働の層 {cut}（下限 4）");
        for (int d = 0; d < Calendar.DaysPerMonth; d++) { a.StepDay(); b.StepDay(); c0.StepDay(); }
        var jobless = new System.Collections.Generic.HashSet<(int, int)>();   // 失業のある労働の層（落とした盤面 b で失業の率が正）
        foreach (var (ri, pi) in labor) if (b.World.Regions[ri].Pops[pi].UnemploymentRate.Value > 0) jobless.Add((ri, pi));
        Assert.True(jobless.Count >= 2, $"前提が崩れた：失業のある労働の層 {jobless.Count}（下限 2）");
        double Fill(Simulation s, bool isLabor, System.Collections.Generic.HashSet<(int, int)> set)
        {
            double v = 0, w = 0;
            for (int ri = 0; ri < s.World.Regions.Count; ri++)
                for (int pi = 0; pi < s.World.Regions[ri].Pops.Count; pi++)
                {
                    var p = s.World.Regions[ri].Pops[pi];
                    if (!p.IsCommoner || pi == s.World.Regions[ri].InvestorPopIndex || labor.Contains((ri, pi)) != isLabor || (set is not null && !set.Contains((ri, pi)))) continue;
                    v += p.Size * p.NeedFill; w += p.Size;
                }
            return w > 1e-9 ? v / w : 1.0;
        }
        double laborA = Fill(a, true, jobless), laborB = Fill(b, true, jobless), laborC = Fill(c0, true, jobless);
        double othA = Fill(a, false, null), othB = Fill(b, false, null);
        Assert.True(laborA - laborB >= 0.02, $"失業のある労働の層の充足が稼ぎの落ちで下がらない（対照 {laborA:G6}・落とした {laborB:G6}）＝稼ぎ→貯蓄→買い→充足の道が死んでいる");
        Assert.True(laborA - laborB > System.Math.Abs(othA - othB), $"他の層の充足の差 {System.Math.Abs(othA - othB):G6} が労働の層の差 {laborA - laborB:G6} 以上＝稼ぎの道でなく物価と品不足の道が主");
        Assert.Equal(laborA, laborC);   // 対照：落とさない盤面は a とビットで一致（同じ種で同じ道）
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
