using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1512) 線 c167sm：失業プールの経路の農奴の門（Meritocracy.RouteViaPool・入れ子の旗 SerfGateCoversPool＝既定 0 の休眠）の機構の番人。
/// 旗 SerfMobilityGate を焼き込んだ後の形＝門が点いていれば農村発の流れに農奴解放の梯子（なし 0・限定 0.5・全面 1）を掛ける。
/// 事前登録 measurements/m1512_20261202_prereg_sm.txt の [3]。盤面＝英仏の英（1 四半期の後）の首都（SoldierVacancyFromZeroTests と同じ置き方）。
/// 期待値は門を消した盤面に、試験が手で梯子を掛けた流れを渡して作る（門の式を通らない）。
/// </summary>
public class SerfGatePoolTests
{
    const ulong Seed = 1789UL;

    static readonly System.Reflection.MethodInfo RouteViaPoolM =
        typeof(Meritocracy).GetMethod("RouteViaPool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    /// <summary>同じ種の新しい盤面で、農民から級 0 の職へ flow を送る。戻り値＝農民の減り。</summary>
    static double FarmLoss(double poolGate, ReformLevel serf, double flowShare)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region; var c = w.Coef;
        c.SoldierVacancyFromZero = 1;
        c.SerfGateCoversPool = poolGate;
        w.SerfEmancipation = serf;
        Pop? s = null, farm = null;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i];
            if (p.IsSoldier) { s ??= p; continue; }
            if (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB)
                p.LastEarnedPerMonth = new MoneyPerMonth(3.0 * p.Size * p.AgeShare(16, 60));
            if (Meritocracy.ClassOf(r, i) != 0 || p.Closed) continue;
            p.EarnedPerMonth = new MoneyPerMonth(0); p.UnemploymentRate = new Share(0);
            if (p.ClassId == c.SoldierRecruitClassA && p.Size > 1) farm ??= p;
        }
        Assert.True(s is not null && farm is not null, "前提：首都に兵士と農民");
        Assert.False(farm!.IsUrban, "前提：送り手の農民が農村でない");
        s!.UnemploymentRate = new Share(0); s.Size = 0; s.EarnedPerMonth = new MoneyPerMonth(0);
        double f0 = farm.Size, flow = flowShare * f0;
        object[] args = [r, w, 0.5, 1.0, farm, 0, flow, 1.0, 1.0, c, 2.0 * 0.01 * f0, false];
        RouteViaPoolM.Invoke(null, args);
        return f0 - farm.Size;
    }

    [Fact]
    public void P1_プールの門を点けると農村発の流れは農奴解放の梯子の分だけ絞られる()
    {
        double offFull = FarmLoss(0, ReformLevel.Full, 0.01);    // 門なし・流れ F
        double offHalf = FarmLoss(0, ReformLevel.Full, 0.005);   // 門なし・流れ 0.5×F（手で掛けた）
        Assert.True(offHalf > 1e-9, $"前提：門なしで人が動かない（{offHalf:R}）");
        Assert.True(offFull > offHalf * 1.5, $"前提：流れが結果に効かない盤面（F {offFull:R}・0.5F {offHalf:R}）");
        double limited = FarmLoss(1, ReformLevel.Limited, 0.01);
        Assert.True(Math.Abs(limited - offHalf) <= 1e-9 * offHalf, $"限定（梯子 0.5）で流れが半分にならない（{limited:R}・期待 {offHalf:R}）");
        Assert.Equal(0.0, FarmLoss(1, ReformLevel.None, 0.01));   // なし（梯子 0）＝出られない
        double full = FarmLoss(1, ReformLevel.Full, 0.01);
        Assert.True(Math.Abs(full - offFull) <= 1e-9 * offFull, $"全面（梯子 1）で流れが変わった（{full:R}・期待 {offFull:R}）");
    }

    [Fact]
    public void P2_既定ではプールの門は閉じていて農奴解放なしでも流れは絞られない()
    {
        Assert.Equal(0.0, new Coefficients().SerfGateCoversPool);
        double free = FarmLoss(0, ReformLevel.Full, 0.01);
        double serf = FarmLoss(0, ReformLevel.None, 0.01);
        Assert.True(free > 1e-9, $"前提：人が動かない（{free:R}）");
        Assert.True(Math.Abs(serf - free) <= 1e-9 * free, $"既定（門 0）なのに農奴解放なしで流れが変わった（{serf:R}・全面 {free:R}）");
    }
}
