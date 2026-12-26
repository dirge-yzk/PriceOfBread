using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 給付を断った盤で月を進める試験の道具。救貧法の段から給付が立つので、段を救貧法に置いても 0 円にならない。
/// 給付の届き＝国が直に治める割合×行政の足り具合（Region.AdminFill）。月初に AdminFill を 0 と置くと請求が 0 になり、その月の決算が今月の行政の充足を書き直す
/// ＝徴税と行政の届きは今月の本当の値を読む（月の中で書き直す前に読むのは、専売と武器の禁の漏れだけ）。</summary>
internal static class ReliefCut
{
    internal static void Month(Simulation sim)
    {
        foreach (var r in sim.World.Regions) r.AdminFill = 0;
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        Assert.Equal(0.0, (sim.World.LastWelfareCostPerMonth + sim.World.LastPensionCostPerMonth).Value);
    }

    internal static void Quarters(Simulation sim, int quarters) { for (int m = 0; m < quarters * Calendar.MonthsPerQuarter; m++) Month(sim); }
}
