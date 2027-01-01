using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>清算を直に回す盤のための短い形：四半期は盤の今の暦から取る（本編の四半期の末の清算は暦が進んだ後に走るので、エンジンの口は四半期を必ず受け取る）。</summary>
internal static class MarketStepExt
{
    public static void Step(this InternationalMarket m, IReadOnlyList<Simulation> nations, Coefficients c, bool firstClearingOfQuarter = true)
        => m.Step(nations, c, nations[0].World.Year * Calendar.QuartersPerYear + nations[0].World.Quarter - 1, firstClearingOfQuarter);

    /// <summary>(2438) 清算を 1 回回し、終わりに走る財の値段の歩が書いた 2 つの欄（値段・在庫の目標）を歩の前へ戻す。同じ盤で清算を続けて回し、清算だけを見る試験の口（値段は PriceAfterClearingTests が見る）。</summary>
    public static void StepHold(this InternationalMarket m, IReadOnlyList<Simulation> nations, Coefficients c, bool firstClearingOfQuarter = true)
    {
        var was = new List<(Market M, double Price, double Target)>();
        foreach (var n in nations) foreach (var r in n.World.Regions) foreach (var x in r.Markets) was.Add((x, x.Price, x.TargetStock));
        m.Step(nations, c, firstClearingOfQuarter);
        foreach (var (x, p, t) in was) { x.Price = p; x.TargetStock = t; }
    }
}
