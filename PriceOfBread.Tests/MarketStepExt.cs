using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>清算を直に回す盤のための短い形：四半期は盤の今の暦から取る（本編の四半期の末の清算は暦が進んだ後に走るので、エンジンの口は四半期を必ず受け取る）。</summary>
internal static class MarketStepExt
{
    public static void Step(this InternationalMarket m, IReadOnlyList<Simulation> nations, Coefficients c, bool firstClearingOfQuarter = true, int clearingOfQuarter = 2)
        => m.Step(nations, c, nations[0].World.Year * Calendar.QuartersPerYear + nations[0].World.Quarter - 1, firstClearingOfQuarter, clearingOfQuarter);
}
