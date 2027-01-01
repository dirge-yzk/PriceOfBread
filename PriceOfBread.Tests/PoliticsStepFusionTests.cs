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
                p.SetFill((i * 41 % 83) / 83.0);
                p.NewsFill = (i * 19 % 79) / 79.0;
                p.CoreEthnicShare = new Share((i * 23 % 73) / 73.0);
                p.FoodNeed = 1.0 + i % 3;
                p.FoodMet = p.FoodNeed * ((i * 31 % 71) / 71.0);
                if (i % 4 != 0) p.LivingRef = (i * 17 % 67) / 67.0;
                if (i % 5 != 0) p.FoodRef = (i * 13 % 61) / 61.0;
            }
        return w;
    }

    private static (long Xor, long Sum, int Count) Snapshot(World w, IReadOnlyDictionary<Pop, (double Loss, double Famine)> terms)
    {
        long x = 0, s = 0; int n = 0;
        void Add(double v) { long b = BitConverter.DoubleToInt64Bits(v); x ^= b; unchecked { s += b; } }
        foreach (var p in w.AllPops())
        {
            n++;
            var (loss, famine) = terms.TryGetValue(p, out var t) ? t : (0.0, 0.0);
            Add(p.Consciousness); Add(p.Militancy); Add(loss); Add(famine); Add(p.LivingRef); Add(p.FoodRef);
            foreach (var v in p.IdeologyShares) Add(v);
        }
        Add(w.DynasticMandate); Add(w.ReformistPower); Add(w.RadicalPower);
        return (x, s, n);
    }

    [Fact]
    public void Stepを2四半期回した後の全POPの欄と国の4値が変更の前の木のリテラルと全ビットで合う()
    {
        var w = Board();
        Politics.Step(w, w.Coef);
        var terms = MilTerms.Of(w);   // (2427) 2 回目の歩が目標に使う 2 項（消した欄が持っていた値）
        Politics.Step(w, w.Coef);
        var (x, s, n) = Snapshot(w, terms);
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

    // (1746) c222sa：天命の満足の項と MeanSatisfactionPol を消した木（満足度は需要の台帳 NeedMet÷NeedTotal で置く）で取り直した（旧 4606721093879751474・4603132852148387946・104・22201231709988281・-3344643892882560757）
    // (1746) 後半：天命に符号つきの不満度の項を足した木で取り直した（前半 4606721003981962090・4602678819172646912・104・4588346975217237433・-7948432550519374657）。
    private const long GoldenLegitimacyBits = 4607155684237431306L;   // (2341) c367pr 報道の法の効きを読める新聞の分から出す式へ替えた軌道の取り直し（PressReachTests が先に緑・旧 4607155701770095089）／前の注：(2174) c333lg 一揆の鎮圧の正統性の代価（名簿 219）を消した軌道へ取り直し（旧 4606750379023788731＝0.95203→0.99703・事前登録 m2174 追記 3）／前の注：(1752) c224xp 外圧を消した軌道へ取り直し（旧 4606721006463706859）
    private const long GoldenMandateBits = 4602691310445872360L;
    private const int GoldenCount = 104;
    private const long GoldenXor = 29044599717607704L;   // (2341) c367pr 報道の法の効きを読める新聞の分から出す式へ替えた軌道の取り直し（PressReachTests が先に緑・旧 31001302946469523）／前の注：arms13/eduin：同じ値どうしの世代の混ぜ（0.15 と 0.15）を消した丸めの差だけ（旧 31001302946469517＝混ぜを 1 行戻すと 3 本とも旧の値で緑）／前の注：(1984) c285m2 闘争度の 2 項の軌道の写しの取り直し（旧 4527026051658397536）
    private const long GoldenSum = -170092669133889152L;   // (2341) c367pr 報道の法の効きを読める新聞の分から出す式へ替えた軌道の取り直し（PressReachTests が先に緑・旧 -172234015092677547）／前の注：arms13/eduin：同上（旧 -172234015092677549）／前の注：(1984) 同上（旧 9011094949388081950）
}
