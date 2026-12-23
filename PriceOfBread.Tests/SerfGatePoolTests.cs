using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1512) 線 c167sm：失業プールの経路（Meritocracy.RouteViaPool）は農奴解放の梯子で流れを絞らない＝旧の入れ子の旗は (2023) で旗ごと消した。
/// 事前登録 measurements/m1512_20261202_prereg_sm.txt の [3]。盤面＝英仏の英（1 四半期の後）の首都（SoldierVacancyFromZeroTests と同じ置き方）。
/// 期待値は門を消した盤面に、試験が手で梯子を掛けた流れを渡して作る（門の式を通らない）。
/// </summary>
public class SerfGatePoolTests
{
    const ulong Seed = 1789UL;

    static readonly System.Reflection.MethodInfo RouteViaPoolM =
        typeof(Meritocracy).GetMethod("RouteViaPool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    /// <summary>同じ種の新しい盤面で、農民から級 0 の職へ flow を送る。戻り値＝農民の減り。</summary>
    static double FarmLoss(ReformLevel serf, double flowShare)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region; var c = w.Coef;
        w.SerfEmancipation = serf;
        Pop? s = null, farm = null;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i];
            if (p.IsSoldier) { s ??= p; continue; }
            if (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB)
                p.LastEarnedPerMonth = new MoneyPerMonth(3.0 * p.Size * p.AgeShare(16, 60));
            if (Meritocracy.ClassOf(r, i) != 0 || p.Closed) continue;
            p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(0); p.UnemploymentRate = new Share(0);
            p.SubsistenceValuePerMonth = new MoneyPerMonth(0);   // (2114) c317hj 前提の置き換え：自給の値も 0（所得＝現金＋自給の値の下でも〈所得 0〉の盤のまま・追記 4 (a)）
            if (p.ClassId == c.SoldierRecruitClassA && p.Size > 1) farm ??= p;
        }
        Assert.True(s is not null && farm is not null, "前提：首都に兵士と農民");
        Assert.False(farm!.IsUrban, "前提：送り手の農民が農村でない");
        s!.UnemploymentRate = new Share(0); s.Size = 0; s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(0);
        double f0 = farm.Size, flow = flowShare * f0;
        object[] args = [r, w, 0.5, 1.0, farm, 0, flow, 1.0, 1.0, c, 2.0 * 0.01 * f0, false];
        RouteViaPoolM.Invoke(null, args);
        return f0 - farm.Size;
    }

    [Fact]
    public void P2_プールの流れは農奴解放なしでも絞られない()
    {
        double free = FarmLoss(ReformLevel.Full, 0.01);
        double serf = FarmLoss(ReformLevel.None, 0.01);
        Assert.True(free > 1e-9, $"前提：人が動かない（{free:R}）");
        Assert.True(Math.Abs(serf - free) <= 1e-9 * free, $"農奴解放なしで流れが変わった（{serf:R}・全面 {free:R}）");
    }
}
