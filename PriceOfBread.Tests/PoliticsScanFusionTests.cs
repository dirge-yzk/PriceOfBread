using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1648) 線 c194mb：Politics.Step の POP の走査 2 回（NationalScore.MeanSatisfaction と PoliticalQuantities.MandateBase）を
/// 1 回にまとめた関数が、旧の口と DoubleToInt64Bits で同じ値を返すことの番人。盤面は試験の中で置く。
/// (1746) c222sa：満足度の値を消した＝天命の満足の項と満足度の平均の読み手が消え、残るのは未教育の割合だけ（IlliterateShare）。
/// 番人は旧の MandateBase の割合の写しと全ビットで比べる形のまま残す（満足度の 2 つの和の比べは旧の規則の番人として消した）。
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

    // 旧の MandateBase（(1648) の前の PoliticalQuantities.cs:15 の写し）の割合＝比べる基準
    private static double OldShare(World w)
    {
        double size = 0, illit = 0;
        foreach (var p in w.AllPops())
        {
            size += p.Size;
            double u = p.Size * (1.0 - p.Literacy);
            illit += u;
        }
        return size > 1e-9 ? illit / size : 1.0;
    }

    private static int Check(World w)
    {
        Assert.Equal(BitConverter.DoubleToInt64Bits(OldShare(w)), BitConverter.DoubleToInt64Bits(PoliticalQuantities.IlliterateShare(w)));
        return w.AllPops().Count();
    }

    [Fact]
    public void 普通の分布で旧の口と全ビットが一致する()
    {
        var w = Board((i, p) =>
        {
            p.Size = 100.0 + (i * 7919 % 1013) * 0.37;
            p.Literacy = (i * 53 % 97) / 97.0;
            if (i % 7 == 0) p.IsModernElite = true;
            if (i % 11 == 0) p.IsSoldier = true;
            if (i % 13 == 0) p.Closed = true;
        });
        Assert.True(Check(w) > 30);
        double s = PoliticalQuantities.IlliterateShare(w);
        Assert.True(s > 0 && s < 1, $"前提：割合が 0 と 1 の内側でない（{s}）");
    }

    [Fact]
    public void 文盲0と人口0の盤面でも旧の口と一致し読み替えの値が出る()
    {
        var w = Board((i, p) => { p.Size = 50.0 + i; p.Literacy = 1.0; });
        Assert.True(Check(w) > 30);
        Assert.Equal(0.0, PoliticalQuantities.IlliterateShare(w));
        var w0 = Board((i, p) => { p.Size = 0; p.Literacy = 0.5; });
        Assert.True(Check(w0) > 30);
        Assert.Equal(1.0, PoliticalQuantities.IlliterateShare(w0));
    }
}
