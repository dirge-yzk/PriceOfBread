using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1626) 線 c189ps：Politics.Step の POP の走査をまとめる高速化（結果を 1 ビットも変えない）の番人。
/// 盤面は試験の中で置く（仏の開幕の州と POP に、POP の通し番号から決めた値を書く＝助走を回さない）。
/// 期待は変更の前の木で取ったリテラル（POP ごとの 9 欄と IdeologyShares と国の 4 値の DoubleToInt64Bits の XOR と和・Step を 2 四半期回した後）。
/// </summary>
public class PoliticsStepFusionTests
{
    private static World Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        var w = sim.World;
        w.EthnicEnabled = true;
        int i = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                i++;
                p.Consciousness = (i * 37 % 101) / 101.0;
                p.Literacy = (i * 53 % 97) / 97.0;
                p.Militancy = (i * 29 % 89) / 89.0;
                p.Satisfaction = (i * 41 % 83) / 83.0;
                p.NewsFill = (i * 19 % 79) / 79.0;
                p.CoreEthnicShare = new Share((i * 23 % 73) / 73.0);
                p.FoodNeed = 1.0 + i % 3;
                p.FoodMet = p.FoodNeed * ((i * 31 % 71) / 71.0);
                if (i % 4 != 0) p.LivingRef = (i * 17 % 67) / 67.0;
                if (i % 5 != 0) p.FoodRef = (i * 13 % 61) / 61.0;
            }
        return w;
    }

    private static (long Xor, long Sum, int Count) Snapshot(World w)
    {
        long x = 0, s = 0; int n = 0;
        void Add(double v) { long b = BitConverter.DoubleToInt64Bits(v); x ^= b; unchecked { s += b; } }
        foreach (var p in w.AllPops())
        {
            n++;
            Add(p.Consciousness); Add(p.Militancy); Add(p.MilVoice); Add(p.MilNation); Add(p.MilFamine); Add(p.LivingRef); Add(p.FoodRef);
            foreach (var v in p.IdeologyShares) Add(v);
        }
        Add(w.MeanSatisfactionPol); Add(w.DynasticMandate); Add(w.ReformistPower); Add(w.RadicalPower);
        return (x, s, n);
    }

    [Fact]
    public void Stepを2四半期回した後の全POPの欄と国の4値が変更の前の木のリテラルと全ビットで合う()
    {
        var w = Board();
        Politics.Step(w, w.Coef);
        Politics.Step(w, w.Coef);
        var (x, s, n) = Snapshot(w);
        Assert.True(n > 50, $"POP が少ない {n}");
        Assert.Equal(GoldenCount, n);
        Assert.Equal(GoldenXor, x);
        Assert.Equal(GoldenSum, s);
    }

    private const int GoldenCount = 104;
    private const long GoldenXor = 22201231709988281L;
    private const long GoldenSum = -3344643892882560757L;
}
