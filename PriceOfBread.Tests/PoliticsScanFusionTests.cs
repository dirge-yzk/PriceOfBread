using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1648) 線 c194mb：Politics.Step の POP の走査 2 回（NationalScore.MeanSatisfaction と PoliticalQuantities.MandateBase）を
/// 1 回にまとめた関数が、旧の 2 つの口と DoubleToInt64Bits で同じ値を返すことの番人。盤面は試験の中で置く。
/// </summary>
public class PoliticsScanFusionTests
{
    private static World Board(Action<int, Pop> set)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        var w = sim.World;
        int i = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops) { i++; set(i, p); }
        return w;
    }

    // 旧の MandateBase（(1648) の前の PoliticalQuantities.cs:15 の写し）＝比べる基準
    private static (double share, double sat) OldMandateBase(World w)
    {
        double size = 0, illit = 0, sat = 0;
        foreach (var p in w.AllPops())
        {
            size += p.Size;
            double u = p.Size * (1.0 - p.Literacy);
            illit += u;
            sat += u * p.Satisfaction;
        }
        return (size > 1e-9 ? illit / size : 1.0, illit > 1e-9 ? sat / illit : -1);
    }

    private static int Check(World w)
    {
        var f = PoliticalQuantities.ScanMeanSatAndMandateBase(w);
        var (share, sat) = OldMandateBase(w);
        Assert.Equal(BitConverter.DoubleToInt64Bits(NationalScore.MeanSatisfaction(w)), BitConverter.DoubleToInt64Bits(f.meanSat));
        Assert.Equal(BitConverter.DoubleToInt64Bits(share), BitConverter.DoubleToInt64Bits(f.share));
        Assert.Equal(BitConverter.DoubleToInt64Bits(sat), BitConverter.DoubleToInt64Bits(f.sat));
        return w.AllPops().Count();
    }

    [Fact]
    public void 普通の分布で旧の2つの口と全ビットが一致する()
    {
        var w = Board((i, p) =>
        {
            p.Size = 100.0 + (i * 7919 % 1013) * 0.37;
            p.Literacy = (i * 53 % 97) / 97.0;
            p.Satisfaction = (i * 41 % 83) / 83.0;
            if (i % 7 == 0) p.IsModernElite = true;
            if (i % 11 == 0) p.IsSoldier = true;
            if (i % 13 == 0) p.Closed = true;
        });
        Assert.True(Check(w) > 30);
        Assert.Contains(w.AllPops(), p => !Politics.IsMassPop(p));
        Assert.Contains(w.AllPops(), p => Politics.IsMassPop(p));
        var f = PoliticalQuantities.ScanMeanSatAndMandateBase(w);
        Assert.True(f.meanSat > 0 && f.share > 0 && f.sat >= 0);
    }

    [Fact]
    public void 文盲0と人口0の盤面でも旧の2つの口と一致し読み替えの値が出る()
    {
        var w = Board((i, p) => { p.Size = 50.0 + i; p.Literacy = 1.0; p.Satisfaction = (i * 41 % 83) / 83.0; });
        Assert.True(Check(w) > 30);
        Assert.Equal(-1.0, PoliticalQuantities.ScanMeanSatAndMandateBase(w).sat);
        var w0 = Board((i, p) => { p.Size = 0; p.Literacy = 0.5; p.Satisfaction = 0.5; });
        Assert.True(Check(w0) > 30);
        var f0 = PoliticalQuantities.ScanMeanSatAndMandateBase(w0);
        Assert.Equal(1.0, f0.share);
        Assert.Equal(0.0, f0.meanSat);
    }

    [Fact]
    public void 大衆のPOPが0人の盤面でも旧の2つの口と一致する()
    {
        var w = Board((i, p) => { p.Size = 80.0 + i; p.Literacy = (i * 53 % 97) / 97.0; p.Satisfaction = (i * 41 % 83) / 83.0; p.IsModernElite = true; });
        Assert.True(Check(w) > 30);
        Assert.Equal(0.0, PoliticalQuantities.ScanMeanSatAndMandateBase(w).meanSat);
    }
}
