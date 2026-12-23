using System.Collections.Generic;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1976) c283mg 線⑥ 1 回目：越境移民の移しを段の頭の値で決める（名簿 287）・招聘の人数を払えた予算で決める（名簿 289）・
/// 招聘の予約の 0 戻しを助走の門の外へ。事前登録 measurements/m1976_20261217_prereg_mg.txt。盤面は試験の中で置く。
/// 突然変異：m1 人数に率を掛けない→G1・m1b 支度金に率を掛ける→G1・m2 0 戻しを門の内側へ→G2・m3 移しを計画の順で→G3a・G3b。</summary>
public class CrossBorderStageHeadTests
{
    static MultiNationSim Six(Coefficients? coef = null)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("アメリカ"),
                                      WorldData.ByName("プロイセン"), WorldData.ByName("ロシア"), WorldData.ByName("スペイン")], seed: 1789,
                                     coef: coef ?? new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        return sim;
    }

    static double Spec(Region r)
    {
        double s = 0;
        foreach (var cls in new[] { PopClass.Engineer, PopClass.Researcher }) { var p = r.PopOf(cls); if (p is not null) s += p.Size; }
        return s;
    }

    static (double Pop, double Money) Totals(MultiNationSim sim)
    {
        double pop = 0, money = 0;
        foreach (var n in sim.Nations) { foreach (var r in n.World.Regions) pop += r.SumPopulation(); money += n.World.BaseMoney.Value; }
        return (pop, money);
    }

    // ---------------------------------------------------------------- G1 ----------------------------------------------------------------
    const double Budget = 10.0;   // 予算で縛られる小ささ（1 人あたりの基礎費 100 以上＝0.1 千人以下・送り手の枠は 2%×数百千人）

    /// <summary>受け手＝ロシア。技師の居る州 1 つにだけ空席・予約は Budget・支払い率 r を置いて RecruitSpecialists を 1 回。返すのは着いた量・国庫の減り・保存の差。</summary>
    static (double Moved, double Paid, double DPop, double DMoney, double Pop0, double Money0) RecruitAt(double r)
    {
        var sim = Six(); sim.StepQuarter();
        foreach (var n in sim.Nations) n.World.RecruitBudget = 0;
        var dst = sim.Nations[4].World; var c = sim.Coef;
        foreach (var x in dst.Regions) x.Markets[Catalog.AdvLaborId].LastShortage = 0;
        Region? a = null;
        foreach (var x in dst.Regions) if (x.PopOf(PopClass.Engineer) is not null && double.IsFinite(Territory.Opportunity(x, c))) { a = x; break; }
        Assert.True(a is not null, "前提が崩れた：技師の居る機会が有限の州が無い");
        a!.Markets[Catalog.AdvLaborId].LastShortage = 5.0;
        dst.RecruitBudget = Budget; dst.FiscalFundingRatio = new Share(r);
        double s0 = Spec(a), t0 = dst.Treasury.Value; var (p0, m0) = Totals(sim);
        typeof(MultiNationSim).GetMethod("RecruitSpecialists", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);
        var (p1, m1) = Totals(sim);
        return (Spec(a) - s0, t0 - dst.Treasury.Value, p1 - p0, m1 - m0, p0, m0);
    }

    /// <summary>G1：人数は払えた予算（予約×支払い率）に比例（r＝0 で 0 人・0.5 で半分）。支度金は perHead×moved の満額＝国庫の減り＝r×予約（予算で縛られる盤面）。
    /// 旧（人数は予約の予算・支度金にだけ率）では moved(0.5)＝moved(1)・moved(0)＞0＝赤。</summary>
    [Fact]
    public void G1_招聘の人数は払えた予算に比例し支度金は満額()
    {
        var one = RecruitAt(1.0); var half = RecruitAt(0.5); var zero = RecruitAt(0.0);
        Assert.True(one.Moved > 1e-6, $"対照：率 1 で招聘が起きていない（{one.Moved}）");
        Assert.True(System.Math.Abs(one.Paid - Budget) <= 1e-9 * Budget, $"対照：率 1 で国庫の減り {one.Paid} が予約 {Budget} と違う＝予算で縛られる盤面でない");
        Assert.True(System.Math.Abs(half.Moved / one.Moved - 0.5) <= 1e-9, $"率 0.5 の人数の比 {half.Moved / one.Moved} が 0.5 でない");
        Assert.True(System.Math.Abs(half.Paid - 0.5 * Budget) <= 1e-9 * Budget, $"率 0.5 の支度金 {half.Paid} が 0.5×予約 {0.5 * Budget} でない（満額でない）");
        Assert.Equal(0.0, zero.Moved);
        Assert.Equal(0.0, zero.Paid);
        foreach (var (lab, x) in new[] { ("1", one), ("0.5", half), ("0", zero) })
        {
            Assert.True(System.Math.Abs(x.DPop) <= 1e-9 * x.Pop0, $"率 {lab}：世界の人口が {x.DPop} 動いた");
            Assert.True(System.Math.Abs(x.DMoney) <= 1e-9 * System.Math.Max(1.0, System.Math.Abs(x.Money0)), $"率 {lab}：世界の基礎貨幣が {x.DMoney} 動いた");
        }
    }

    // ---------------------------------------------------------------- G2 ----------------------------------------------------------------
    /// <summary>G2：助走を 20 四半期回した後、予約は全ての国で 0（旧＝助走の間に溜まる）。最初の四半期は締めの日の前に 1 四半期分だけあり、締めの後に 0。月の駆動を通る。</summary>
    [Fact]
    public void G2_助走の間に招聘の予約が溜まらない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("ロシア")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.WarmupEconomy(20);
        int budgeted = 0;
        foreach (var n in sim.Nations)
        {
            Assert.True(n.World.RecruitBudget == 0, $"助走の後に {n.World.Region.Name} の予約が {n.World.RecruitBudget}（0 でない＝助走の間に溜まった）");
            if (n.World.EngineerInviteBudget() > 0) budgeted++;
        }
        Assert.True(sim.Coef.EngineerInviteToRecruit.Value > 0 && budgeted >= 1, $"対照：近代化の予算が正の国が {budgeted}・招聘の割合 {sim.Coef.EngineerInviteToRecruit.Value}");
        for (int d = 0; d < Calendar.DaysPerQuarter - 1; d++) sim.StepDay();
        int held = 0;
        foreach (var n in sim.Nations) if (n.World.RecruitBudget > 0) held++;
        Assert.True(held >= 1, "対照：最初の四半期の締めの前に予約のある国が無い");
        sim.StepDay();
        foreach (var n in sim.Nations) Assert.True(n.World.RecruitBudget == 0, $"最初の四半期の締めの後に {n.World.Region.Name} の予約が {n.World.RecruitBudget}");
    }

    // ---------------------------------------------------------------- G3a ----------------------------------------------------------------
    /// <summary>試験が自分で数える：輪でない層ごとに、その層の送り出しが全て、その層への受け入れより先か。返すのは破れた層の数と調べた層の数。</summary>
    static (int Bad, int Checked) DepartFirstViolations(int[] s, int[] d, int[] order, HashSet<int> skip)
    {
        var pos = new int[order.Length];
        for (int k = 0; k < order.Length; k++) pos[order[k]] = k;
        var lastOut = new Dictionary<int, int>(); var firstIn = new Dictionary<int, int>();
        for (int e = 0; e < s.Length; e++)
        {
            if (s[e] < 0 || d[e] < 0) continue;
            lastOut[s[e]] = System.Math.Max(lastOut.GetValueOrDefault(s[e], -1), pos[e]);
            firstIn[d[e]] = System.Math.Min(firstIn.GetValueOrDefault(d[e], int.MaxValue), pos[e]);
        }
        int bad = 0, chk = 0;
        foreach (var (node, lo) in lastOut)
        {
            if (skip.Contains(node) || !firstIn.TryGetValue(node, out int fi)) continue;
            chk++;
            if (lo > fi) bad++;
        }
        return (bad, chk);
    }

    /// <summary>G3a：鎖 A(0)→P(1)→C(2)・Q(5)→A(0)・X(3)→Y(4)・輪 U(6)⇄V(7)。中継の層（P・A）の送り出しが受け入れより先・輪の数 2・中継が無い計画は順が恒等。</summary>
    [Fact]
    public void G3a_受けて送る層は送り出しを受け入れより先に移す()
    {
        int[] s = [0, 1, 3, 5, 6, 7, -1];
        int[] d = [1, 2, 4, 0, 7, 6, -1];
        var order = MultiNationSim.DepartBeforeArrive(s, d, 8, out int stuck);
        Assert.Equal(s.Length, order.Length);
        var seen = new HashSet<int>(order); Assert.Equal(s.Length, seen.Count);   // 順は行の並べ替え（欠けも重なりも無い）
        var (bad, chk) = DepartFirstViolations(s, d, order, [6, 7]);
        Assert.True(chk >= 2, $"対照：受けて送る層を {chk} しか調べていない");
        Assert.True(bad == 0, $"受けて送る層 {bad} 個で、受け入れが送り出しより先");
        Assert.Equal(2, stuck);
        // 中継の層が無い計画（行き先はどれも送り手でない）＝順は恒等
        int[] s2 = [0, 1, 0, 2]; int[] d2 = [3, 4, 5, 3];
        Assert.Equal(Enumerable.Range(0, s2.Length).ToArray(), MultiNationSim.DepartBeforeArrive(s2, d2, 6, out int stuck2));
        Assert.Equal(0, stuck2);
    }

    // ---------------------------------------------------------------- G3b ----------------------------------------------------------------
    static readonly Coefficients G3Coef = new() { CrossBorderOppGapThreshold = 0.0 };   // 盤面：既定 0.5 では計画に受けて送る層が無い（送り手 2）・0.0 で中継 4・輪 0（腕の前に固定）

    /// <summary>6 国を 1 四半期温め、国ごとに違う識字を農民と労働者に置く（国の元の並びの番号 i で 0.05＋0.15i）。</summary>
    static MultiNationSim G3Board()
    {
        var sim = Six(G3Coef); sim.StepQuarter();
        for (int i = 0; i < sim.Nations.Count; i++)
            foreach (var r in sim.Nations[i].World.Regions)
                foreach (var p in r.Pops)
                    if (!p.IsSoldier && (p.ClassId == PopClass.Peasant || p.ClassId == PopClass.Worker)) p.Literacy = 0.05 + 0.15 * i;
        return sim;
    }

    static List<(string Key, double Size, double Lit, double Sav)> Snap(MultiNationSim sim)
    {
        var o = new List<(string, double, double, double)>();
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Pops)
                    if (!p.IsSoldier && (p.ClassId == PopClass.Peasant || p.ClassId == PopClass.Worker))
                        o.Add(($"{n.World.Region.Name}/{r.Name}/{p.ClassId}", p.Size, p.Literacy, p.Savings.Value));
        o.Sort((x, y) => string.CompareOrdinal(x.Item1, y.Item1));
        return o;
    }

    static bool Near(double a, double b) => System.Math.Abs(a - b) <= 1e-9 * System.Math.Max(1e-3, System.Math.Max(System.Math.Abs(a), System.Math.Abs(b)));

    /// <summary>G3b：越境の段を国の逆順で回しても（Nations の並びを逆にして同じ段を 1 回）、全ての農民と労働者の層の人数・識字・貯蓄が同じ。
    /// 対照：計画の中に受けて送る層が 1 つ以上・輪 0（試験が計画から自分で数える）。旧（計画の順で移す＝先に着いた人が送り出しに混ざる）では赤。</summary>
    [Fact]
    public void G3b_越境の段は国の逆順でも同じ()
    {
        var fwd = G3Board(); var rev = G3Board();
        // 対照：計画の受けて送る層と輪（試験の側の数え方＝鍵は州と階級・行き先も送り手である層を残し、送り手でない行き先しか持たない層を順に外す）
        var plan = fwd.PlanCrossBorder();
        var outs = new Dictionary<(Region, int), HashSet<(Region, int)>>();
        foreach (var e in plan) if (e.Flow > 1e-9 && e.SrcR.PopOf(e.Cls) is not null && e.DstR.PopOf(e.Cls) is not null)
            { if (!outs.TryGetValue((e.SrcR, e.Cls), out var set)) outs[(e.SrcR, e.Cls)] = set = []; set.Add((e.DstR, e.Cls)); }
        int relays;
        var relaySet = new HashSet<(Region, int)>();
        foreach (var (k, set) in outs) foreach (var t in set) if (outs.ContainsKey(t)) relaySet.Add(t);
        relays = relaySet.Count;
        var live = new HashSet<(Region, int)>(outs.Keys);
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var k in new List<(Region, int)>(live))
            {
                bool hasLiveDst = false;
                foreach (var t in outs[k]) if (live.Contains(t)) { hasLiveDst = true; break; }
                if (!hasLiveDst) { live.Remove(k); changed = true; }
            }
        }
        Assert.True(relays >= 1, $"対照：計画に受けて送る層が無い（送り手の層 {outs.Count}）＝番人が何も検査していない");
        Assert.True(live.Count == 0, $"対照：計画に輪（とその上流）の層が {live.Count} ある＝この盤面では順だけで段の頭の値にならない");
        var (p0, m0) = Totals(fwd);
        fwd.MigrateBetweenNations();
        rev.Nations.Reverse(); rev.MigrateBetweenNations(); rev.Nations.Reverse();
        var (p1, m1) = Totals(fwd);
        Assert.True(System.Math.Abs(p1 - p0) <= 1e-9 * p0, $"世界の人口が {p1 - p0} 動いた");
        Assert.True(System.Math.Abs(m1 - m0) <= 1e-9 * System.Math.Max(1.0, System.Math.Abs(m0)), $"世界の基礎貨幣が {m1 - m0} 動いた");
        var a = Snap(fwd); var b = Snap(rev);
        Assert.Equal(a.Count, b.Count);
        int diff = 0; string first = "";
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].Key, b[i].Key);
            if (!(Near(a[i].Size, b[i].Size) && Near(a[i].Lit, b[i].Lit) && Near(a[i].Sav, b[i].Sav)))
            { if (diff == 0) first = $"{a[i].Key} 人数 {a[i].Size}/{b[i].Size} 識字 {a[i].Lit}/{b[i].Lit} 貯蓄 {a[i].Sav}/{b[i].Sav}"; diff++; }
        }
        Assert.True(a.Count >= 100, $"対照：比べた層が {a.Count}（100 未満）");
        Assert.True(diff == 0, $"国の逆順で {diff} 層が違う（受けて送る層 {relays}）：最初 {first}");
    }
}
