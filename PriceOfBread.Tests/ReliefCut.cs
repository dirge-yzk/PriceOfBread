using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 給付を断った盤で月を進める試験の道具。救貧法の段から給付が立つので、段を救貧法に置いても 0 円にならない。
/// 給付の計画だけを空にする（Fiscal.ReliefOffForTest）＝行政の足り具合などの盤の値には触れない（番人＝WelfareSeamTests の〈給付を断つ道具は給付のほかを動かさない〉）。</summary>
internal static class ReliefCut
{
    internal static void Month(Simulation sim)
    {
        Fiscal.ReliefOffForTest = true;
        try { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }
        finally { Fiscal.ReliefOffForTest = false; }
        Assert.Equal(0.0, (sim.World.LastWelfareCostPerMonth + sim.World.LastPensionCostPerMonth).Value);
    }

    internal static void Quarters(Simulation sim, int quarters) { for (int m = 0; m < quarters * Calendar.MonthsPerQuarter; m++) Month(sim); }
}
