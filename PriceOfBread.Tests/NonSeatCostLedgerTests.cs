using PriceOfBread.SimCore;
using Xunit;
using M = PriceOfBread.Tests.StateBuildMarginalTests;

namespace PriceOfBread.Tests;

/// <summary>(1986) c285cl 0 の 136〈器の外の作り手の集めと公の口の周を計算量の台帳の件数の行に出す〉の機構の番人（事前登録 measurements/m1986_20261217_prereg_cl.txt C1）。
/// 盤面は試験の中で置き（StateBuildMarginalTests.Board）、期待の件数は州の作り手を試験が自分で数える（述語は SelfPlay の NonSeatLaborWeighs を呼ばず、労働の財でない・席の道でない・倒産かつ席になる工場でない・POP の番号が州の中、と別に書く）。</summary>
public class NonSeatCostLedgerTests
{
    private static long Weighs(World w, Region rg, int popIndex)
    {
        long n = 0;
        foreach (var q in rg.Producers)
        {
            if (popIndex >= 0 && q.LaborPopIndex != popIndex) continue;
            if (q.LaborPopIndex < 0 || q.LaborPopIndex >= rg.Pops.Count) continue;
            if (Catalog.IsLaborGood(q.GoodId)) continue;
            if (FactoryEquipment.SeatUnits(q, w.Coef, rg.SlotsPlaced)) continue;
            if (q.Bankrupt && FactoryEquipment.Eligible(q)) continue;
            n++;
        }
        return n;
    }

    /// <summary>C1a：公の口 FacilityBuildScore（集めの配列なし）の 1 回の呼びで、組に足した件数＝候補の POP の器の外の作り手の数・周で見た件数＝州の作り手の数。2 回呼ぶと 2 倍。</summary>
    [Fact]
    public void C1a_公の口の呼びは周で見た作り手と組に足した作り手を台帳へ出す()
    {
        var bd = M.Board(2.7, 2.7);
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        long wantAdd = Weighs(w, rg, b.LaborPopIndex);
        Assert.True(wantAdd >= 2, "前提：同じ POP に器の外の作り手が 2 以上 " + wantAdd);
        Assert.True(rg.Producers.Count > wantAdd, "前提：別の POP の作り手も居る（周で見た数と足した数が違う）");
        long a0 = w.Cost[CostLedger.NonSeatPoolAdds], s0 = w.Cost[CostLedger.NonSeatPoolScans];
        UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.Equal(wantAdd, w.Cost[CostLedger.NonSeatPoolAdds] - a0);
        Assert.Equal((long)rg.Producers.Count, w.Cost[CostLedger.NonSeatPoolScans] - s0);
        UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.Equal(2 * wantAdd, w.Cost[CostLedger.NonSeatPoolAdds] - a0);
        Assert.Equal(2L * rg.Producers.Count, w.Cost[CostLedger.NonSeatPoolScans] - s0);
    }

    /// <summary>C1b：四半期の DecideQuarter（TryBuildFacility の州ごとの集め BuildSignalCells）で、台帳の増え＝全ての州の器の外の作り手の数と作り手の数の和（州ごとに 1 周）。</summary>
    [Fact]
    public void C1b_州ごとの集めは州の作り手の数と器の外の作り手の数を台帳へ出す()
    {
        var bd = M.Board(2.7, 2.7);
        var w = bd.W;
        long wantAdd = 0, wantScan = 0;
        foreach (var rg in w.Regions) { wantAdd += Weighs(w, rg, -1); wantScan += rg.Producers.Count; }
        Assert.True(wantAdd > 0);
        long a0 = w.Cost[CostLedger.NonSeatPoolAdds], s0 = w.Cost[CostLedger.NonSeatPoolScans];
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(wantAdd, w.Cost[CostLedger.NonSeatPoolAdds] - a0);
        Assert.Equal(wantScan, w.Cost[CostLedger.NonSeatPoolScans] - s0);
    }

    /// <summary>C1c：新しい 2 行は台帳の 3 つの表（名前・単価・番号）が揃い、単価は正（推定に出る行）。</summary>
    [Fact]
    public void C1c_新しい行は三つの表が揃い単価が正()
    {
        Assert.Equal(CostLedger.ClearingAheadSolves + 1, CostLedger.Count);   // (fx/overbuy2) 最後の行＝買い手の先読みを解いた回（役務と労働の日次・先読みの刻みと合わせて Count 56→59）・その前の最後の行は農村と町の移りの食の代金・旧：   // (2061) c303lb ★(764)：最後の行は ProduceAtClearingScans（予言 Count 49→54・事前登録 ㉑）→ (2336) c366wf ★(764)：最後の行は ReliefPops（Count 54→55）
        Assert.Equal(CostLedger.Count, CostLedger.Names.Length);
        Assert.Equal(CostLedger.Count, CostLedger.UnitMicros.Length);
        Assert.True(CostLedger.UnitMicros[CostLedger.NonSeatPoolAdds] > 0 && CostLedger.UnitMicros[CostLedger.NonSeatPoolScans] > 0);
    }
}
