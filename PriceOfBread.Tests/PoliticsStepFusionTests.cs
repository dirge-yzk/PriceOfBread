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

    [Fact]
    public void 聖職の和は天命の宗教媒介を通して正統性に届き_変更の前の木のリテラルと全ビットで合う()
    {
        // 既定の媒介の基準（文盲人口の 0.5%）では聖職の容量が 1.0 で飽和して和が見えない＝基準を 100 倍にして容量が 1 未満の盤面を置く。
        var w = Board();
        w.Coef.ClergyMediationPerCapita = 0.5;
        int clergy = 0; foreach (var p in w.AllPops()) if (p.ClassId == PopClass.Clergy) clergy++;
        Assert.True(clergy >= 2, $"前提：聖職の POP が複数 {clergy}");
        Politics.Step(w, w.Coef);
        Politics.Step(w, w.Coef);
        Assert.Equal(GoldenLegitimacyBits, BitConverter.DoubleToInt64Bits(w.Legitimacy));
        Assert.Equal(GoldenMandateBits, BitConverter.DoubleToInt64Bits(w.DynasticMandate));
    }

    private const long GoldenLegitimacyBits = 4606750438309385277L;   // (1743) c221xp 外圧 0.3 を消した軌道へ取り直し（旧 4606721093879751474）
    private const long GoldenMandateBits = 4603132852148387946L;
    private const int GoldenCount = 104;
    private const long GoldenXor = 85844875557607179L;   // (1743) 同上（旧 22201231709988281）
    private const long GoldenSum = -4831872956444692615L;   // (1743) 同上（旧 -3344643892882560757）
}
