using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1918) c269sb 補助金を〈売った量×単価〉の売上の上乗せへ替えた線の機構の試験（盤面は試験の中で置く）。
/// 事前登録 measurements/m1918_20261215_prereg_sb.txt（門の型：世界）。台帳 A075 ②・材料 invest_lines_1215_v2.txt §4。
/// 旧の規則＝民間の赤字×補助の率×r を国庫が肩代わり・国営の損は ×r だけ国庫が負い残りを民間の地代へ・on＝率 1.0・発展の補助の枝。
/// 突然変異の表は measurements/m1918_20261215_mut_sb.txt。</summary>
public class SubsidyMarkupTests
{
    private static bool LaborFactory(Producer s) => s.BuysLabor && !s.IsRgo && !Catalog.IsLaborGood(s.GoodId) && s.Inputs.Count > 0 && s.Productivity > 0
        && s.Scale > 0 && !s.Bankrupt && s.BuiltScale <= 0 && s.LandShares is null;

    /// <summary>盤面：フランスの種を 1 か月回し、席の道と規模の経済を閉じ、全ての補助の率を 0 に置く。労働を買う民間の工場を 1 つ選ぶ。</summary>
    private static (Simulation Sim, int P) Board(int seed)
    {
        var sim = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent());
        sim.Run(1);
        var c = sim.World.Coef; c.ScaleEconomyGain = 0;
        var r = sim.World.Region;
        int p = -1;
        for (int i = 0; i < r.Producers.Count; i++) if (LaborFactory(r.Producers[i])) { p = i; break; }
        Assert.True(p >= 0, "対照：労働を買う民間の工場が盤面に無い");
        foreach (var s in r.Producers) s.SubsidyRate = new Share(0.0);
        return (sim, p);
    }

    private static void Step(Simulation sim) { var w = sim.World; EconomyStep.Run(w.Region, w.Coef, 1.0, w.Bank, w); }

    private static double Mc(Producer p, Region r, World w) => EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef);

    [Fact]
    public void T1_売上0の工場への補助の支出は0()
    {
        var (sim, p) = Board(19181);
        var w = sim.World; var r = w.Region; var pr = r.Producers[p];
        pr.SubsidyRate = new Share(1.0);
        r.Markets[pr.GoodId].Price = 0.0;
        Step(sim);
        Assert.True(pr.LastCost > 0, $"対照：投入の費用 {pr.LastCost:R}（0＝旧の形でも赤字が出ない盤面）");
        Assert.Equal(0.0, pr.LastRevenue);
        Assert.Equal(0.0, r.StateSpent[(int)TreasuryCat.Subsidy]);   // 他の工場の率は 0＝州の補助の欄はこの工場だけ
    }

    [Fact]
    public void T2_付加価値は売上に率を掛けた上乗せを含む()
    {
        const double rho = 0.6;
        var (a, p) = Board(19182);
        var (b, pb) = Board(19182);
        Assert.Equal(p, pb);
        var pa = a.World.Region.Producers[p]; var pbr = b.World.Region.Producers[p];
        pa.SubsidyRate = new Share(rho);
        Step(a); Step(b);
        double rhoE = rho * a.World.FiscalFundingRatio.Value * (1.0 - World.StateProfitShare(pa));
        double r0 = pbr.LastRevenue;   // 率 0 の双子＝上乗せ前の売上
        Assert.True(r0 > 0 && rhoE > 0, $"対照：上乗せ前の売上 {r0:R}・実効の率 {rhoE:R}");
        double paid = a.World.Region.StateSpent[(int)TreasuryCat.Subsidy];
        Assert.Equal(0.0, b.World.Region.StateSpent[(int)TreasuryCat.Subsidy]);
        Assert.True(System.Math.Abs(paid - rhoE * r0) <= 1e-12 * rhoE * r0, $"補助の払い {paid:R}・ρe×売上 {rhoE * r0:R}");
        double up = pa.LastRevenue - r0;   // 付加価値＝R×(1＋ρe)−投入＝売上の側に上乗せが乗る
        Assert.True(System.Math.Abs(up - rhoE * r0) <= 1e-9 * rhoE * r0, $"売上の差 {up:R}・ρe×売上 {rhoE * r0:R}（上乗せが付加価値に入っていない）");
    }

    [Fact]
    public void T6_採算は上乗せを含む売上の単価で見る()
    {
        // 突然変異 μ8（採算に ρe を入れない）が T1〜T5 で緑だった＝同じ線で足した番人（事前登録の追記 2）。
        const double rho = 0.6;
        var (a, p) = Board(19186);
        var (b, pb) = Board(19186);
        Assert.Equal(p, pb);
        var pa = a.World.Region.Producers[p]; var pbr = b.World.Region.Producers[p];
        Assert.Equal(pa.SmoothedMargin, pbr.SmoothedMargin);
        pa.SubsidyRate = new Share(rho);
        Step(a); Step(b);
        double rhoE = rho * a.World.FiscalFundingRatio.Value * (1.0 - World.StateProfitShare(pa));
        Assert.True(rhoE > 0 && pbr.LastRevenue > 0, $"対照：実効の率 {rhoE:R}・売上 {pbr.LastRevenue:R}");
        Assert.True(pa.SmoothedMargin > pbr.SmoothedMargin, $"補助のある工場の平滑した採算 {pa.SmoothedMargin:R}・無い双子 {pbr.SmoothedMargin:R}（上乗せが採算に入っていない）");
    }

    [Fact]
    public void T3a_補助の率は値段とmcだけで決まり上乗せを含む採算を読まない()
    {
        var (sim, p) = Board(19183);
        var w = sim.World; var r = w.Region; var pr = r.Producers[p];
        int ri = w.Regions.IndexOf(r);
        Assert.Same(pr, World.FindFactory(r, pr.GoodId));
        Assert.True(World.StateProfitShare(pr) < 1.0, "前提：民間の持分がある");
        double mc = Mc(pr, r, w);
        Assert.True(mc > 0 && double.IsFinite(mc), $"前提：mc {mc:R}");
        r.Markets[pr.GoodId].Price = 0.5 * mc;
        pr.SmoothedMargin = -0.5; w.SetSubsidy(ri, pr.GoodId, true); double rNeg = pr.SubsidyRate.Value;
        pr.SmoothedMargin = 0.5; w.SetSubsidy(ri, pr.GoodId, true); double rPos = pr.SubsidyRate.Value;
        Assert.True(rNeg > 0 && rNeg < 1, $"値段＝mc の半分で率 {rNeg:R}（0 と 1 の間でない）");
        Assert.Equal(rNeg, rPos);   // 平滑した採算を読まない
        r.Markets[pr.GoodId].Price = 0.25 * mc;
        w.SetSubsidy(ri, pr.GoodId, true); double rQ = pr.SubsidyRate.Value;
        Assert.True(System.Math.Abs((1.0 - rQ) - (1.0 - rNeg) / 2) <= 1e-12, $"値段を半分にすると (1−率) が半分：{1.0 - rQ:R}・{(1.0 - rNeg) / 2:R}");
        r.Markets[pr.GoodId].Price = 2.0 * mc;
        w.SetSubsidy(ri, pr.GoodId, true);
        Assert.Equal(0.0, pr.SubsidyRate.Value);   // 黒字なら 0
        r.Markets[pr.GoodId].Price = 0.5 * mc; w.SetSubsidy(ri, pr.GoodId, true);
        w.SetSubsidy(ri, pr.GoodId, false);
        Assert.Equal(0.0, pr.SubsidyRate.Value);
    }

    [Fact]
    public void T3b_軍需のAIは値段とmcが同じなら同じ率を書く()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], seed: 1789);
        var w = sim.Nations[0].World;
        var dip = w.Diplomacy!;
        dip.Wars.Add(new War { A = sim.Nations[1].World.SelfPower!, B = w.SelfPower!, Score = 0.0 });
        Assert.True(UtilityAgent.FiscalStressOf(w) < 0.5, $"前提：財政の圧 {UtilityAgent.FiscalStressOf(w):F3}（0.5 未満）");
        Producer? pr = null; Region? rg = null; double mc = 0;
        foreach (var r in w.Regions)
            foreach (var q in r.Producers)
            {
                if (pr is not null || Catalog.FactorySpec(q.GoodId).Category != "軍需" || q.Bankrupt) continue;
                if (!ReferenceEquals(World.FindFactory(r, q.GoodId), q) || World.StateProfitShare(q) >= 1.0) continue;
                double m = Mc(q, r, w);
                if (m > 0 && double.IsFinite(m)) { pr = q; rg = r; mc = m; }
            }
        Assert.True(pr is not null, "対照：軍需の民間の工場が盤面に無い");
        double price = 0.6 * mc;
        rg!.Markets[pr!.GoodId].Price = price; pr.SmoothedMargin = -0.3;
        new UtilityAgent().DecideQuarter(w);
        double r1 = pr.SubsidyRate.Value;
        Assert.True(System.Math.Abs(r1 - 0.4) <= 1e-9, $"1 回目の率 {r1:R}（値段＝0.6×mc なら 0.4）");
        rg.Markets[pr.GoodId].Price = price; pr.SmoothedMargin = 0.5;   // 上乗せで採算が正に寄った月
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(r1, pr.SubsidyRate.Value);   // 点けて消すの往復が無い
    }

    [Fact]
    public void T4_国営の持分1の赤字は国庫が全額負い休止しない()
    {
        var (sim, p) = Board(19184);
        var w = sim.World; var r = w.Region; var c = w.Coef;
        foreach (var s in r.Producers) { s.BuiltScale = 0; s.StateTarget = 0; }
        var pr = r.Producers[p];
        pr.BuiltScale = pr.Scale; pr.StateTarget = World.StateUnits(pr, c);   // 国の取り分＝min(1, 建てた量÷Scale)＝1
        foreach (var s in r.Producers) Assert.Equal(ReferenceEquals(s, pr) ? 1.0 : 0.0, World.StateProfitShare(s));
        w.FiscalFundingRatio = new Share(0.5);
        pr.MothballFrac = new Share(0.0); pr.SmoothedMargin = -1.0;
        Assert.True(c.FactoryMothballRate > 0 && c.FactoryMothballCap.Value > 0, "前提：休止が働く係数");
        r.Markets[pr.GoodId].Price = 1e-6;
        Step(sim);
        double loss = pr.LastCost - pr.LastRevenue;
        Assert.True(loss > 0, $"対照：赤字 {loss:R}");
        double sf = r.StateSpent[(int)TreasuryCat.StateFactory];
        Assert.True(System.Math.Abs(sf - loss) <= 1e-9 * loss, $"国営の損の払い {sf:R}・赤字の全額 {loss:R}（r＝0.5 で半分なら民間へ回している）");
        Assert.Equal(0.0, pr.MothballFrac.Value);
    }

    [Fact]
    public void T5_請求は先月の補助を先月のrで割った満額で数える()
    {
        // 先月 r で払った額を〈工場の材料の欄〉に置いた双子と〈補助の欄〉に置いた双子は同じ請求＝同じ r になる（どちらも ÷先月の r の満額）。
        // 補助の欄だけを r 済みのまま請求すると請求が小さく r が上がる＝払いの和（請求×r）が払える額を超える（反証 1-1）。
        const double lastR = 0.3;
        static double Make(bool asSubsidy)
        {
            var s = new Simulation(NationConfig.France().ToScenario(19185UL), new NullAgent());
            s.Run(2);
            var w = s.World;
            w.FiscalEnabled = false;   // 借入と切り下げを閉じる＝払える額は月初の国庫と先月の歳入だけ
            double e = 10 * (System.Math.Max(0, w.Treasury.Value) + w.LastRevenuePerMonth.Value);   // 払える額の 10 倍＝r＜1 に置く
            foreach (var r in w.Regions) r.StateSpent[(int)TreasuryCat.Subsidy] = r.StateSpent[(int)TreasuryCat.FactoryBuild] = 0;
            if (asSubsidy) w.Regions[0].StateSpent[(int)TreasuryCat.Subsidy] = e;
            else w.Regions[0].StateSpent[(int)TreasuryCat.FactoryBuild] = e;   // (2445) 義務教育は今の値段で請求する＝割り戻しの相手は工場の材料
            w.FiscalFundingRatio = new Share(lastR);
            for (int d = 0; d < Calendar.DaysPerMonth; d++) s.StepDay();   // 月の終わりの精算 1 回＝その月の r
            return w.FiscalFundingRatio.Value;
        }
        double rBuild = Make(false), rSub = Make(true);
        Assert.True(rBuild > 0 && rBuild < 1, $"前提：r＜1（{rBuild:R}）");
        Assert.True(System.Math.Abs(rSub - rBuild) <= 1e-12 * rBuild, $"補助の欄の r {rSub:R}・工場の材料の欄の r {rBuild:R}（補助だけ r 済みで請求している）");
    }

    /// <summary>四半期の頭：入っている補助の率は今の値段と mc で置き直され、赤字が消えれば 0 で終わる（旧はプレイヤーが押した時の率のまま残った）。率 0 の作り手には入れない。</summary>
    [Fact]
    public void T8_入っている補助の率は四半期の頭に置き直され赤字が消えると0()
    {
        var (sim, p) = Board(19188);
        var w = sim.World; var r = w.Region; var pr = r.Producers[p];
        void Quarter() => typeof(Simulation).GetMethod("QuarterStart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim, null);
        double mc = Mc(pr, r, w);
        Assert.True(mc > 0 && World.StateProfitShare(pr) < 1.0, $"前提：mc {mc:R}・民間の持分");
        var other = r.Producers.First(s => LaborFactory(s) && s != pr && Mc(s, r, w) > 0 && s.GoodId != pr.GoodId);
        r.Markets[other.GoodId].Price = 0.5 * Mc(other, r, w);   // 赤字だが補助を入れていない作り手
        foreach (var q in w.Regions) if (q != r && World.FindFactory(q, pr.GoodId) is { } f) q.Markets[pr.GoodId].Price = 2.0 * Mc(f, q, w);   // (2431) c388rfp 軌道に依る前提の直し（Assert は同じ）：補助は〈国×財〉＝ほかの州が 1 つでも赤字なら入ったまま残る規則なので、ほかの州の黒字を盤面で置く（開幕の鉄の値段が下がり、1 州が 1% の赤字になっていた）
        mc = Mc(pr, r, w);
        pr.SubsidyRate = new Share(0.05);   // 押した時の低い率
        r.Markets[pr.GoodId].Price = 0.25 * mc;
        double mcNow = Mc(pr, r, w);
        Quarter();
        Assert.Equal(1.0 - 0.25 * mc / mcNow, pr.SubsidyRate.Value, 9);
        Assert.True(pr.SubsidyRate.Value > 0.05);
        Assert.Equal(0.0, other.SubsidyRate.Value);
        r.Markets[pr.GoodId].Price = 2.0 * Mc(pr, r, w);   // 黒字
        Quarter();
        Assert.Equal(0.0, pr.SubsidyRate.Value);
        r.Markets[pr.GoodId].Price = 0.25 * mc;            // 赤字へ戻っても自分では入らない
        Quarter();
        Assert.Equal(0.0, pr.SubsidyRate.Value);
    }

    /// <summary>複数の州を持つ国の盤と、2 つ以上の州に民間の工場がある財。率は全て 0 から始める。</summary>
    private static (MultiNationSim Sim, World W, int Good, List<(int Ri, Producer P)> Sites) NationBoard(string? category = null)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia()], seed: 1789);
        var w = sim.Nations[0].World;
        foreach (var r in w.Regions) foreach (var p in r.Producers) p.SubsidyRate = default;
        foreach (var g in Catalog.Goods)
        {
            if (g.Tier == GoodTier.Service || (category is not null && Catalog.FactorySpec(g.Id).Category != category)) continue;
            var sites = new List<(int, Producer)>();
            for (int ri = 0; ri < w.Regions.Count; ri++)
                if (World.FindFactory(w.Regions[ri], g.Id) is { } p && World.StateProfitShare(p) < 1.0 && Mc(p, w.Regions[ri], w) is > 1e-6 and < double.PositiveInfinity) sites.Add((ri, p));
            if (sites.Count >= 2) return (sim, w, g.Id, sites);
        }
        throw new System.InvalidOperationException("対照：2 つの州に民間の工場がある財が無い");
    }

    private static void SetPrice(World w, int ri, int good, double ofMc)
    {
        var r = w.Regions[ri]; var p = World.FindFactory(r, good)!;
        r.Markets[good].Price = ofMc * Mc(p, r, w);
    }

    /// <summary>置き直しの単位は釦と同じ〈国×財〉：1 つの州だけが黒字で 0 になっても、赤字へ戻れば率が戻る。全ての州が黒字なら終わる。入れていない財には入れない。</summary>
    [Fact]
    public void T9_片方の州が黒字で0になっても赤字へ戻れば率が戻り_全ての州が黒字なら終わる()
    {
        var (_, w, g, sites) = NationBoard();
        var (ra, a) = sites[0]; var (rb, b) = sites[1];
        void Price(double pa, double rest) { foreach (var (ri, _) in sites) SetPrice(w, ri, g, ri == ra ? pa : rest); }
        Price(0.5, 0.5);
        w.RefreshSubsidies();
        Assert.All(sites, s => Assert.Equal(0.0, s.P.SubsidyRate.Value));   // 入れていなければ何も起きない
        w.SetSubsidyNation(g, true);
        Assert.True(a.SubsidyRate.Value > 0.1 && b.SubsidyRate.Value > 0.1);
        Price(3.0, 0.5); w.RefreshSubsidies();
        Assert.Equal(0.0, a.SubsidyRate.Value); Assert.True(b.SubsidyRate.Value > 0.1);
        Price(0.5, 0.5); w.RefreshSubsidies();
        Assert.True(a.SubsidyRate.Value > 0.1, $"赤字へ戻った州の率 {a.SubsidyRate.Value:R}（釦は入のまま黙って抜けた）");
        Price(3.0, 3.0); w.RefreshSubsidies();
        Assert.All(sites, s => Assert.Equal(0.0, s.P.SubsidyRate.Value));
        Price(0.5, 0.5); w.RefreshSubsidies();
        Assert.All(sites, s => Assert.Equal(0.0, s.P.SubsidyRate.Value));   // 全ての州が 0 になれば終わり
    }

    /// <summary>取った州に前の国の補助が残っていても、国中へは広がらない（その州だけを置き直す）。</summary>
    [Fact]
    public void T10_取った州の補助は国中へ広がらない()
    {
        var (sim, w, g, sites) = NationBoard();
        var (ra, a) = sites[0];
        foreach (var (ri, _) in sites) SetPrice(w, ri, g, 0.5);
        w.Regions[ra].OriginPowerId = sim.Nations[1].World.SelfPower!.Id;   // 元は別の国の州
        a.SubsidyRate = new Share(0.05);
        w.RefreshSubsidies();
        Assert.True(a.SubsidyRate.Value > 0.1, "その州の率が置き直されていない");
        Assert.All(sites.Skip(1), s => Assert.Equal(0.0, s.P.SubsidyRate.Value));
        w.SetSubsidyNation(g, false); w.RefreshSubsidies();
        Assert.All(sites, s => Assert.Equal(0.0, s.P.SubsidyRate.Value));   // 切れば全て終わる
    }

    /// <summary>AI の国では、決めの直後の置き直しは 1 ビットも変えない（AI は同じ四半期の頭に同じ式で全ての州へ書いている）。</summary>
    [Fact]
    public void T11_AIの決めの直後の置き直しは何も変えない()
    {
        var (sim, w, g, sites) = NationBoard("軍需");
        w.Diplomacy!.Wars.Add(new War { A = sim.Nations[1].World.SelfPower!, B = w.SelfPower!, Score = 0.0 });
        Assert.True(UtilityAgent.FiscalStressOf(w) < 0.5, "前提：財政の圧");
        foreach (var (ri, _) in sites) SetPrice(w, ri, g, ri == sites[0].Ri ? 3.0 : 0.5);
        var idle = w.Regions.SelectMany(r => r.Producers.Where(p => World.FindFactory(r, p.GoodId) != p)).First();
        idle.SubsidyRate = new Share(0.3);   // 動詞が掴まない作り手に残った率にも触らない
        new UtilityAgent().DecideQuarter(w);
        var all = w.Regions.SelectMany(r => r.Producers).ToList();
        var before = all.Select(p => p.SubsidyRate.Value).ToList();
        Assert.Contains(sites, s => s.P.SubsidyRate.Value > 0); Assert.Equal(0.0, sites[0].P.SubsidyRate.Value);
        w.RefreshSubsidies();
        Assert.Equal(before, all.Select(p => p.SubsidyRate.Value).ToList());
    }
}
