using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 社会保障を足りない分から決める線：月を進めて見る側（盤の API だけ＝旧のコードでも組める・旧では赤）。
/// 救貧法の段から、食の代金−手持ちが国庫から層へ払われる。お金は貯蓄から国庫へ動かして 0 にする（湧かせない・貨幣保存の番人が通る）。</summary>
public class WelfareNeedBehaviorTests
{
    private static (Simulation Sim, World W) Drained(SocialSecurityLaw law)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }
        w.SocialSecurityLaw = law; w.SocialSecurity = (int)law / 3.0;
        var pops = w.AllPops().ToList();
        double tot = pops.Sum(p => System.Math.Max(0, p.Savings.Value));
        World.Transfer((w, pops), (w, null, null), tot, TreasuryCat.OtherOut, fromHeld: tot);   // 貯蓄を国庫へ（お金は動くだけ）
        return (sim, w);
    }

    /// <summary>試験 1：救貧法の段で、手持ちの無い層へ食の代金が払われる（旧は 0 円）。請求と国庫の払いの両方。</summary>
    [Fact]
    public void 救貧法の段で手持ちの無い層へ払われる()
    {
        var (sim, w) = Drained(SocialSecurityLaw.PoorLaw);
        double t0 = w.TreasuryLedger[(int)TreasuryCat.Welfare];
        sim.Run(1);
        Assert.True(w.LastWelfareCostPerMonth.Value > 0, "請求が立たない");
        Assert.True(w.TreasuryLedger[(int)TreasuryCat.Welfare] - t0 < 0, "国庫から払われない");   // 台帳は支出が負
    }
}
