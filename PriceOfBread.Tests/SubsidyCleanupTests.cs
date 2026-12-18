using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1923) c270sm 補助金の後始末の機構の試験（事前登録 measurements/m1923_20261215_prereg_sm.txt・門の型：単体）。
/// 盤面は試験の中で置き、期待は手計算で作る（直す側の関数を呼び返さない）。突然変異の表は measurements/m1923_20261215_mut_sm.txt。
/// G1＝2 の 67（組合の交渉の州の平均も上乗せの後の売上で数える）・G2＝2 の 68（案 A：上乗せ＝率×r×売上・国の分は地代の今の割りで国庫へ戻る）。</summary>
public class SubsidyCleanupTests
{
    /// <summary>露の盤面（SbBargainTests と同じ置き方を写す）：土地の持ち分のデータ無し・20 か月回す。</summary>
    private static Simulation WarmRussia()
    {
        var cfg = NationConfig.Russia().ShallowClone(); cfg.LandOwnership = null;
        var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
        sim.Run(20);
        return sim;
    }

    /// <summary>州の大衆の束の全員を結束 1 の運動体 1 つに入れ、闘争度 0.5・失業 0 に置く（β＞0 の盤面）。</summary>
    private static void Organize(World w)
    {
        var r = w.Region;
        double mass = 0;
        foreach (var p in r.Pops) { if (PolicyPreferences.BlocOf(p) == 2) mass += p.Size; p.Militancy = 0.5; p.UnemploymentRate = new Share(0); }
        w.Factions.Clear();
        w.Factions.Add(new FactionState { Region = r, Bloc = 2, Ideo = 0, Size = mass, AvgMilitancy = 0.5, Cohesion = 1.0 });
    }

    [Fact]
    public void G1_組合の州の平均は上乗せの後の売上で数え唯一の工場の超過は0()
    {
        var sim = WarmRussia(); var w = sim.World; var r = w.Region;
        Organize(w);
        w.LaborUnion = LaborUnionLaw.Tolerated; w.Suffrage = Suffrage.Universal;
        const double rho = 0.6, pay = 0.5;
        w.FiscalFundingRatio = new Share(pay);
        int np = r.Producers.Count;
        foreach (var s in r.Producers) s.SubsidyRate = new Share(0.0);
        var picks = new List<int>(); var seen = new HashSet<int>();
        for (int i = 0; i < np && picks.Count < 2; i++)
        {
            var p = r.Producers[i];
            if (p.BuysLabor && !p.IsRgo && seen.Add(p.GoodId)) picks.Add(i);
        }
        Assert.True(picks.Count == 2, "対照：財の違う工場が 2 つ無い");
        var produced = new double[Catalog.Goods.Length]; var revenue = new double[Catalog.Goods.Length]; var cnt = new int[Catalog.Goods.Length]; var inCost = new double[np]; var made = new double[np];   // (2061) c303lb 作り手ごとのその月に作った量（Prepare の比の分子・計画と同じ 1.0）
        // 工場 0：売上 100・投入 20・頭数 4・補助の率 0.6／工場 1：売上 60・投入 10・頭数 1・補助なし
        double[] rev = [100, 60], ic = [20, 10], hd = [4, 1];
        for (int k = 0; k < 2; k++)
        {
            var p = r.Producers[picks[k]]; int gi = p.GoodId;
            p.Output = 1.0; p.HeadsLastMonth = hd[k]; produced[gi] = 1.0; made[picks[k]] = 1.0; cnt[gi] = 1; revenue[gi] = rev[k]; inCost[picks[k]] = ic[k];
        }
        var f0 = r.Producers[picks[0]];
        f0.SubsidyRate = new Share(rho);
        var awake = new byte[np]; System.Array.Fill(awake, (byte)1);
        awake[picks[0]] = 0; awake[picks[1]] = 0;
        // ① 平均＝Σ(売上×(1＋ρ×r)−投入)÷Σ頭数＝(100＋30−20＋60−10)÷5＝32（上乗せを数えない旧の形は (80＋50)÷5＝26）
        var c = UnionBargaining.Prepare(w, r, np, awake, made, produced, cnt, revenue, inCost);
        Assert.True(c.Any);
        Assert.True(System.Math.Abs(c.AvgVaPerHead - 32.0) <= 1e-9, $"州の平均 {c.AvgVaPerHead:R}（32＝上乗せの後・26＝上乗せの前）");
        // ② 工場 0 だけが起きている州：平均＝その工場の付加価値÷頭数＝超過 0＝上乗せの分が地代から賃金へ移らない
        awake[picks[1]] = 1;
        var c1 = UnionBargaining.Prepare(w, r, np, awake, made, produced, cnt, revenue, inCost);
        double r0 = 100.0, mk = rho * pay * r0;
        double va0 = r0 + mk - 20.0;   // 工場の環が Transfer に渡す付加価値（上乗せの後）
        var o = UnionBargaining.Transfer(ref c1, w, r, f0, 0, va0, 1e9);
        Assert.True(o.Eligible, "対照：工場が交渉の対象でない");
        Assert.True(o.Beta > 0, $"対照：β {o.Beta:R}（0 なら移しが出ない盤面＝試験が空振りする）");
        Assert.True(System.Math.Abs(o.Excess) <= 1e-9 * va0, $"唯一の工場の超過 {o.Excess:R}（上乗せの分 {mk:R} が平均の外にある）");
        Assert.Equal(0.0, o.Transfer);
        // 対照：補助の無い双子の州（率 0）でも超過 0＝②は上乗せの有無に依らない
        f0.SubsidyRate = new Share(0.0);
        var cz = UnionBargaining.Prepare(w, r, np, awake, made, produced, cnt, revenue, inCost);
        var oz = UnionBargaining.Transfer(ref cz, w, r, f0, 0, r0 - 20.0, 1e9);
        Assert.Equal(0.0, oz.Transfer);
    }

    private static bool LaborFactory(Producer s) => s.BuysLabor && !s.IsRgo && !Catalog.IsLaborGood(s.GoodId) && s.Inputs.Count > 0 && s.Productivity > 0
        && s.Scale > 0 && !s.Bankrupt && s.BuiltScale <= 0 && s.LandShares is null;

    /// <summary>仏の盤面（SubsidyMarkupTests の Board と同じ置き方を写す）＋選んだ工場の国の取り分を約 0.4（BuiltScale＝0.4×Scale）・払える率 0.3。</summary>
    private static (Simulation Sim, int P) MixedBoard(int seed)
    {
        var sim = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent());
        sim.Run(1);
        var c = sim.World.Coef; c.ScaleEconomyGain = 0;
        var r = sim.World.Region;
        int p = -1;
        for (int i = 0; i < r.Producers.Count; i++) if (LaborFactory(r.Producers[i])) { p = i; break; }
        Assert.True(p >= 0, "対照：労働を買う民間の工場が盤面に無い");
        foreach (var s in r.Producers) s.SubsidyRate = new Share(0.0);
        var pr = r.Producers[p];
        foreach (var s in r.Producers) { s.BuiltScale = 0; s.StateTarget = 0; }   // 国の持分はこの工場だけ＝州の国営の欄はこの工場の地代×国の取り分だけ
        pr.BuiltScale = 0.4 * pr.Scale;
        sim.World.FiscalFundingRatio = new Share(0.3);
        return (sim, p);
    }

    private static double Earned(Region r) { double t = 0; foreach (var p in r.Pops) t += p.EarnedPerMonth.Value; return t; }

    [Fact]
    public void G2_混ざった工場の上乗せは民間の持分だけに乗り国の取り分は上乗せで動かない()
    {
        const double rho = 0.6, pay = 0.3;
        var (a, p) = MixedBoard(19231);
        var (b, pb) = MixedBoard(19231);
        Assert.Equal(p, pb);
        var ra = a.World.Region; var rb = b.World.Region;
        var pa = ra.Producers[p]; var pbr = rb.Producers[p];
        pa.SubsidyRate = new Share(rho);
        double ea0 = Earned(ra), eb0 = Earned(rb);
        Assert.Equal(ea0, eb0);
        double sf0 = World.StateProfitShare(pa);
        EconomyStep.Run(ra, a.World.Coef, 1.0, a.World.Bank, a.World);
        EconomyStep.Run(rb, b.World.Coef, 1.0, b.World.Bank, b.World);
        double r0 = pbr.LastRevenue;   // 率 0 の双子＝上乗せ前の売上
        Assert.True(r0 > 0, $"対照：売上 {r0:R}");
        Assert.True(pbr.LastRevenue > pbr.LastCost && pa.LastRevenue > pa.LastCost, "対照：付加価値が両方で正（黒字の枝）");
        // 環の中の国の取り分（環の前の席の置き直しで盤面の 0.4 から動く）は、率 0 の双子の国営の欄÷その地代から別に読む（国の持分はこの工場だけ）
        double sf = -rb.StateSpent[(int)TreasuryCat.StateFactory] / (r0 - pbr.LastCost);
        Assert.True(sf > 0.2 && sf < 0.6, $"対照：環の中の国の取り分 {sf:R}（盤面 {sf0:R}）");
        Assert.Equal(0.0, rb.StateSpent[(int)TreasuryCat.Subsidy]);
        double want = rho * pay * (1 - sf) * r0;   // 民間の持分の上乗せ＝率×r×(1−sf)×売上
        double dSub = ra.StateSpent[(int)TreasuryCat.Subsidy] - rb.StateSpent[(int)TreasuryCat.Subsidy];
        Assert.True(System.Math.Abs(dSub - want) <= 1e-9 * want, $"① 補助の欄の差 {dSub:R}・率×r×(1−sf)×売上 {want:R}（率×r×売上＝{rho * pay * r0:R} なら国の持分にも乗せている）");
        double dRev = pa.LastRevenue - r0;
        Assert.True(System.Math.Abs(dRev - want) <= 1e-9 * want, $"② 売上の差 {dRev:R}・上乗せ {want:R}（上乗せが売上に入っていない）");
        double dCost = pa.LastCost - pbr.LastCost;   // 投入は同じ＝賃金の差（労働を投入で買う工場は 0）
        Assert.True(dRev - dCost > 0, $"対照：地代の側の差 {dRev - dCost:R}");
        double dSf = ra.StateSpent[(int)TreasuryCat.StateFactory] - rb.StateSpent[(int)TreasuryCat.StateFactory];
        Assert.True(System.Math.Abs(dSf) <= 1e-9 * want, $"③ 国営の欄の差 {dSf:R}（上乗せの地代の側に国の取り分を掛けると −sf×地代の差＝{-sf * (dRev - dCost):R}）");
        // ④ 保存：国庫の正味の払い（補助の差＋国営の欄の差）＝州の人々の所得の差（賃金＋民間の地代）。所得は人の欄から別に読む。
        double dEarned = (Earned(ra) - ea0) - (Earned(rb) - eb0);
        Assert.True(System.Math.Abs(dEarned - (dSub + dSf)) <= 1e-9 * want, $"④ 人々の所得の差 {dEarned:R}・国庫の正味の払い {dSub + dSf:R}");
    }

    [Fact]
    public void G3_赤字の混ざった工場でも上乗せは民間の側だけで国の損は上乗せで動かない()
    {
        const double rho = 0.6, pay = 0.3;
        var (a, p) = MixedBoard(19233);
        var (b, pb) = MixedBoard(19233);
        Assert.Equal(p, pb);
        var ra = a.World.Region; var rb = b.World.Region;
        var pa = ra.Producers[p]; var pbr = rb.Producers[p];
        ra.Markets[pa.GoodId].Price *= 0.01; rb.Markets[pbr.GoodId].Price *= 0.01;   // 売上を投入より小さく＝上乗せの後も赤字の枝
        pa.SubsidyRate = new Share(rho);
        double ea0 = Earned(ra), eb0 = Earned(rb);
        EconomyStep.Run(ra, a.World.Coef, 1.0, a.World.Bank, a.World);
        EconomyStep.Run(rb, b.World.Coef, 1.0, b.World.Bank, b.World);
        double r0 = pbr.LastRevenue;
        Assert.True(r0 > 0, $"対照：売上 {r0:R}");
        Assert.True(pa.LastRevenue < pa.LastCost && pbr.LastRevenue < pbr.LastCost, "対照：付加価値が両方で負（赤字の枝）");
        double sf = rb.StateSpent[(int)TreasuryCat.StateFactory] / (pbr.LastCost - r0);   // 率 0 の双子：国の損＝−付加価値×sf
        Assert.True(sf > 0.2 && sf < 0.6, $"対照：環の中の国の取り分 {sf:R}");
        double want = rho * pay * (1 - sf) * r0;
        double dSub = ra.StateSpent[(int)TreasuryCat.Subsidy] - rb.StateSpent[(int)TreasuryCat.Subsidy];
        Assert.True(System.Math.Abs(dSub - want) <= 1e-9 * want, $"① 補助の欄の差 {dSub:R}・率×r×(1−sf)×売上 {want:R}");
        double dSf = ra.StateSpent[(int)TreasuryCat.StateFactory] - rb.StateSpent[(int)TreasuryCat.StateFactory];
        Assert.True(System.Math.Abs(dSf) <= 1e-9 * want, $"③ 国の損の差 {dSf:R}（上乗せに国の取り分を掛けると −sf×上乗せ＝{-sf * want:R}）");
        double dEarned = (Earned(ra) - ea0) - (Earned(rb) - eb0);
        Assert.True(System.Math.Abs(dEarned - (dSub + dSf)) <= 1e-9 * want, $"④ 人々の所得の差 {dEarned:R}・国庫の正味の払い {dSub + dSf:R}");
    }

    /// <summary>(1923) 腕の前の反証役の低 2：上乗せの前は赤字・後は黒字の中間の帯で、地代の割り 0.5 の工場でも国の損は上乗せで軽くならない（08-10 の裁定＝国営の持分は補助の対象外）。</summary>
    [Fact]
    public void G6_上乗せで黒字へ戻る中間の帯でも国の損は地代の割りに依らず上乗せで動かない()
    {
        const double rho = 1.0, pay = 1.0, alpha = 0.5;
        // 探り：同じ盤面を率 0 で 1 か月回し、値段の倍 k を二分で探す（売上÷投入≒0.8＝上乗せ≒(1−sf)×売上 で黒字へ戻る帯の中ほど・売上は値段に線形でない）
        int pq = -1;
        (double Rev, double Cost) Probe(double kk)
        {
            var (q, pp) = MixedBoard(19236); pq = pp;
            var rq = q.World.Region; var prq = rq.Producers[pp];
            prq.RentShare = new Share(alpha);
            rq.Markets[prq.GoodId].Price *= kk;
            EconomyStep.Run(rq, q.World.Coef, 1.0, q.World.Bank, q.World);
            return (prq.LastRevenue, prq.LastCost);
        }
        double lo = 0.01, hi = 1.0, k = 0.1, ratio = double.NaN;
        for (int it = 0; it < 40; it++)
        {
            k = System.Math.Sqrt(lo * hi);
            var (rv, cs) = Probe(k);
            Assert.True(rv > 0 && cs > 0, $"対照：探りの売上 {rv:R}・投入 {cs:R}");
            ratio = rv / cs;
            if (ratio > 0.75 && ratio < 0.85) break;
            if (ratio < 0.8) lo = k; else hi = k;
        }
        Assert.True(ratio > 0.75 && ratio < 0.85, $"対照：探りが帯の中ほどへ届かない（売上÷投入 {ratio:R}・k {k:R}）");
        var (a, p) = MixedBoard(19236);
        var (b, pb) = MixedBoard(19236);
        Assert.Equal(p, pb); Assert.Equal(pq, p);
        var ra = a.World.Region; var rb = b.World.Region;
        var pa = ra.Producers[p]; var pbr = rb.Producers[p];
        pa.RentShare = new Share(alpha); pbr.RentShare = new Share(alpha);
        a.World.FiscalFundingRatio = new Share(pay); b.World.FiscalFundingRatio = new Share(pay);
        ra.Markets[pa.GoodId].Price *= k; rb.Markets[pbr.GoodId].Price *= k;
        pa.SubsidyRate = new Share(rho);
        double ea0 = Earned(ra), eb0 = Earned(rb);
        EconomyStep.Run(ra, a.World.Coef, 1.0, a.World.Bank, a.World);
        EconomyStep.Run(rb, b.World.Coef, 1.0, b.World.Bank, b.World);
        double r0 = pbr.LastRevenue;
        Assert.True(r0 > 0, $"対照：売上 {r0:R}");
        Assert.True(pbr.LastRevenue < pbr.LastCost, $"対照：率 0 の双子は赤字（売上 {r0:R}・投入 {pbr.LastCost:R}）");
        Assert.True(pa.LastRevenue > pa.LastCost, $"対照：上乗せの後は黒字（売上 {pa.LastRevenue:R}・投入 {pa.LastCost:R}）＝中間の帯");
        Assert.Equal(alpha, EconomyStep.RentShareOf(pa, ra, a.World.Coef));
        double sf = rb.StateSpent[(int)TreasuryCat.StateFactory] / (pbr.LastCost - r0);   // 率 0 の双子：国の損＝−付加価値×sf
        Assert.True(sf > 0.2 && sf < 0.6, $"対照：環の中の国の取り分 {sf:R}");
        double want = rho * pay * (1 - sf) * r0;
        double dSub = ra.StateSpent[(int)TreasuryCat.Subsidy] - rb.StateSpent[(int)TreasuryCat.Subsidy];
        Assert.True(System.Math.Abs(dSub - want) <= 1e-9 * want, $"① 補助の欄の差 {dSub:R}・率×r×(1−sf)×売上 {want:R}");
        double dSf = ra.StateSpent[(int)TreasuryCat.StateFactory] - rb.StateSpent[(int)TreasuryCat.StateFactory];
        Assert.True(System.Math.Abs(dSf) <= 1e-9 * want, $"③ 国の損の差 {dSf:R}（地代の割り {alpha} にだけ国の取り分を掛けると国の損が (1−割り)×sf×|赤字|＝{(1 - alpha) * sf * (pbr.LastCost - r0):R} 軽くなる）");
        double dEarned = (Earned(ra) - ea0) - (Earned(rb) - eb0);
        Assert.True(System.Math.Abs(dEarned - (dSub + dSf)) <= 1e-9 * want, $"④ 人々の所得の差 {dEarned:R}・国庫の正味の払い {dSub + dSf:R}");
    }
}
