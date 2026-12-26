using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>感染源でいる年数（EpidemicContagiousYears）は、国内で起きた国も他国からうつった国も同じ＝感染源になる年の末がその回数。飛び火は年の末に 1 回だけ（最初の四半期の末には回らない）。
/// 盤面：4 国（A と B は経度 0 と 10・C と D は届かない）。国内の発生は 0。本編の日の歩で回し、年の末の前の日に窓が開いているかを数える。</summary>
public class EpidemicSourceYearsTests
{
    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim(MultiNationShared.FourNations(), seed: 1789, coef: new Coefficients { WarDeclareTension = 1e9 });
        var c = sim.Coef; c.EpidemicTransmitRange = 1500; c.EpidemicTradeTransmit = 0; c.EpidemicWarTransmit = 0; c.EpidemicTransmitChance = 1e6;
        double[] lon = [0, 10, 90, 150];
        for (int i = 0; i < 4; i++) { var w = sim.Nations[i].World; w.Latitude = 0; w.Longitude = lon[i]; w.Coef.EpidemicChance = 0; }
        return sim;
    }

    private static void Days(MultiNationSim sim, int n) { for (int d = 0; d < n; d++) sim.StepDay(); }

    [Fact]
    public void 感染源になる年の末は国内で起きた国もうつった国も3回()
    {
        const int Year = Calendar.DaysPerQuarter * Calendar.QuartersPerYear;
        var sim = Board(); sim.Coef.EpidemicTransmitChance = 0;
        World a = sim.Nations[0].World, b = sim.Nations[1].World, far = sim.Nations[2].World;
        Days(sim, Calendar.DaysPerMonth);
        Assert.True(a.TriggerEpidemic(a.Coef, 1.0), "前提：A で起きる（1 月の決算の位置）");
        int na = 0, nb = 0;
        Days(sim, Year - Calendar.DaysPerMonth - 1);
        Assert.Equal(0, b.EpidemicActiveYears);   // 前提：年の末まではうつらない
        for (int y = 0; y < 5; y++)
        {
            if (a.EpidemicActiveYears > 0) na++;
            if (b.EpidemicActiveYears > 0) nb++;
            sim.Coef.EpidemicTransmitChance = y == 0 ? 1e6 : 0;   // B へうつるのは最初の年の末の 1 回だけ
            Days(sim, 1);
            if (y == 0) Assert.True(b.EpidemicActiveYears > 0, "前提：最初の年の末に B へうつる");
            Days(sim, Year - 1);
        }
        Assert.Equal((3, 3), (na, nb));
        Assert.Equal(0, far.EpidemicActiveYears);
    }

    [Fact]
    public void 最初の四半期の末には飛び火しない()
    {
        var sim = Board();
        World a = sim.Nations[0].World, b = sim.Nations[1].World;
        a.EpidemicActiveYears = 3;
        for (int q = 0; q < 3; q++) { Days(sim, Calendar.DaysPerQuarter); Assert.Equal((3, 0), (a.EpidemicActiveYears, b.EpidemicActiveYears)); }
        Days(sim, Calendar.DaysPerQuarter);
        Assert.Equal((2, 3), (a.EpidemicActiveYears, b.EpidemicActiveYears));
    }
}
