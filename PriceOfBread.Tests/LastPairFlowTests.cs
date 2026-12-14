using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

// (1870) 前の四半期の国×国の取引額 LastPairFlow：前の表を残さない・国が消える時に詰め直す。読み手は画面の地図の海路だけ。
public class LastPairFlowTests
{
    private static double[][] Table(int n, double bias)
    {
        var q = new double[n][];
        for (int a = 0; a < n; a++) { q[a] = new double[n]; for (int b = 0; b < n; b++) q[a][b] = 10 * a + b + 1 + bias; }
        return q;
    }
    private static MultiNationSim Board(params string[] names)
        => new(names.Select(WorldData.ByName).ToArray(), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
    private static void Diffuse(MultiNationSim sim)
        => typeof(MultiNationSim).GetMethod("StepDiffusion", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(sim, null);

    [Fact]
    public void 取引の無い四半期は前の表を残さない()
    {
        var sim = Board("イギリス", "フランス");
        sim.Market.LastPairFlow = Table(2, 0);
        sim.Market.PairFlowQ = null;
        Diffuse(sim);
        Assert.Null(sim.Market.LastPairFlow);
    }

    [Fact]
    public void 伝播の重みが0の四半期も前の表を残さない()
    {
        var c = new Coefficients { DiffusionWeight = 0 };
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: c) { DiplomacyFrozen = true };
        sim.Market.LastPairFlow = Table(2, 0);
        Diffuse(sim);
        Assert.Null(sim.Market.LastPairFlow);
    }

    [Fact]
    public void 真ん中の国が消えると前の表も詰まり残る組の値は元の組と一致する()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var pw = sim.Nations[0].World;
        pw.PendingRebelRegions = [pw.Regions[1]]; pw.PendingRebelPolity = Polity.Republic;
        sim.StepQuarter();
        Assert.True(sim.Nations.Count == 3, "前提が崩れた：反乱国家が建っていない");
        int n = sim.Nations.Count;
        sim.Market.LastPairFlow = Table(n, 0.5);
        sim.Market.PairFlowQ = Table(n, 0.25);
        sim.DissolveNation(pw.SelfPower!, sim.Nations[1].World.SelfPower!, 0, 1, rebelWon: true, Polity.Republic, null);   // 中ほど（フランス）を溶かす
        var lp = sim.Market.LastPairFlow!;
        Assert.Equal(n - 1, lp.Length);
        int[] old = [0, 2];   // 詰めた後の添字 → 溶かす前の添字
        for (int a = 0; a < n - 1; a++) { Assert.Equal(n - 1, lp[a].Length); for (int b = 0; b < n - 1; b++) Assert.Equal(10 * old[a] + old[b] + 1 + 0.5, lp[a][b]); }
        Assert.Equal(n - 1, sim.Market.PairFlowQ!.Length);
    }
}
