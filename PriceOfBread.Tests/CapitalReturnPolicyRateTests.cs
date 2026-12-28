using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1464) c158fb：政策金利の長い道（金利→資本の収益→資本の流れ→CumulativeTradeFlow→為替）の機構の試験。
/// (1450) c156fx が為替の目標の偏りから金利の近道を消した後、金利が為替へ届く道はこの道だけ＝道の始まり（CapitalMarket.Step の収益の金利の項）を固定する。
/// 盤面は試験の中で置く：同じ設定の 2 国（イギリスの双子・同じ種）を並べ、政策金利だけを変える。本番の CapitalMarket.Step を通す。
/// C1＝金利の高い国の収益が高く、外資が高い国へ入り低い国から出る。C2＝対照（金利が同じなら収益が同じで新しい流れは 0）。
/// C3＝道の終わりまで（不換の双子で、Step の後の物価と為替の段を通すと金利の高い国の通貨が高い）。
//// 期待値は 2 国の比べ（上・下・同じ）で書く＝係数の値をこの試験から読まない。収益は説明台帳の CapitalReturn の項の和で読む（項の名は読まない）。
/// (1478) c160lw 注：C1・C2 の収益の Assert が固定するのは説明台帳の写し（CapitalMarket.cs の exCap.Add の 2 行）＝本体の ret[i] そのものではない。
/// 本体の ret を読むのは流れの Assert（外資の流入・対外の資産・貯蓄・CumulativeTradeFlow）と C3 の為替＝μ1・μ2 はこちらでも赤になる。写しだけが本体とずれた時は収益の Assert では見えない。
/// 事前登録 measurements/m1464_20261130_prereg_fb.txt。突然変異（scripts/instruments/c158fb/mut.py）：μ1 金利の項を消す・μ2 符号を逆に。</summary>
public class CapitalReturnPolicyRateTests
{
    private const double RateHigh = 0.45, RateLow = 0.05;   // 政策の幅の上と下（FxPolicyRateTests の T1 と同じ 2 点）

    /// <summary>同じ設定の 2 国。開始の盤面の繰上げを 1 回通し、対外の資本の残高を 0 に置く（旧い残高の逃避と利札を流れに混ぜない）。</summary>
    private static (MultiNationSim Sim, World A, World B) Twins(bool fiat)
    {
        var coef = new Coefficients();
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Britain()], 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        CapitalMarket.Step(sim.Nations, coef);
        foreach (var w in new[] { a, b })
        {
            w.ForeignIntPaidThisQuarter = 0; w.ForeignCapitalIn = default; w.CapitalAbroad = default;
            if (fiat)
            {
                w.OnGoldStandard = false; w.Convertibility = 0;
                w.UpdatePriceLevel(w.Coef);   // 初回＝趨勢の基準と流れの起点だけ
                w.UpdatePriceLevel(w.Coef);   // 2 回目＝流れ 0 の為替の段
            }
            w.Explain = new ExplainLedger();
        }
        // 前提：双子は同じ盤面（金利を置く前）
        Assert.Equal(a.InterestRate, b.InterestRate);
        Assert.Equal(a.ExchangeRate, b.ExchangeRate);
        Assert.Equal(a.NominalGdpPerMonth.Value, b.NominalGdpPerMonth.Value);
        Assert.Equal(CapitalMarket.InvestorSavings(a), CapitalMarket.InvestorSavings(b));
        Assert.True(a.NominalGdpPerMonth.Value > 1.0, $"前提が崩れた：名目 GDP が床の下（{a.NominalGdpPerMonth.Value}）");
        Assert.True(CapitalMarket.InvestorSavings(b) > 0, "前提が崩れた：投資家の貯蓄が 0");
        return (sim, a, b);
    }

    /// <summary>資本の収益（CapitalMarket.Step が説明台帳に書いた項の和）。</summary>
    private static double Return(World w)
    {
        var terms = w.Explain!.Get("CapitalReturn");
        Assert.True(terms.Count > 0, "前提が崩れた：CapitalReturn の項が書かれていない");
        return terms.Sum(t => t.Delta);
    }

    [Fact]
    public void C1_金利の高い国の収益が高く外資は高い国へ入り低い国から出る()
    {
        var (sim, hi, lo) = Twins(fiat: false);
        hi.InterestRate = RateHigh; lo.InterestRate = RateLow;
        double sHi = CapitalMarket.InvestorSavings(hi), sLo = CapitalMarket.InvestorSavings(lo);
        double fHi = hi.CumulativeTradeFlow.Value, fLo = lo.CumulativeTradeFlow.Value;
        double crHi = CapitalMarket.CreditOf(hi, hi.Coef).Rating, crLo = CapitalMarket.CreditOf(lo, lo.Coef).Rating;   // (2379) Step の前の盤で読む
        CapitalMarket.Step(sim.Nations, hi.Coef);
        Assert.True(crHi > 0 && crHi == crLo, $"前提が崩れた：信用が 0 か、双子で違う（{crHi}・{crLo}）");
        double rHi = Return(hi), rLo = Return(lo);
        Assert.True(rHi > rLo, $"金利の高い国の収益が高くない（金利 {RateHigh}→{rHi:R}・{RateLow}→{rLo:R}）＝収益の金利の項が無いか逆");
        // 流れ：高い国は受け手（外資の負債が立ち、投資家の貯蓄と対外の収支の累積が増える）・低い国は出し手（対外の資産が立ち、貯蓄と累積が減る）
        Assert.True(hi.ForeignCapitalIn.Value > 0, $"金利の高い国に外資が入らない（{hi.ForeignCapitalIn.Value:R}）");
        Assert.True(lo.CapitalAbroad.Value > 0, $"金利の低い国から資本が出ない（{lo.CapitalAbroad.Value:R}）");
        Assert.Equal(0.0, lo.ForeignCapitalIn.Value);
        Assert.Equal(0.0, hi.CapitalAbroad.Value);
        Assert.True(CapitalMarket.InvestorSavings(hi) > sHi, "金利の高い国の投資家の貯蓄が増えない");
        Assert.True(CapitalMarket.InvestorSavings(lo) < sLo, "金利の低い国の投資家の貯蓄が減らない");
        Assert.True(hi.CumulativeTradeFlow.Value > fHi, "資本の流入が金利の高い国の CumulativeTradeFlow に書かれない");
        Assert.True(lo.CumulativeTradeFlow.Value < fLo, "資本の流出が金利の低い国の CumulativeTradeFlow に書かれない");
    }

    [Fact]
    public void C2_金利が同じ双子は収益が同じで新しい資本の流れは0()
    {
        var (sim, a, b) = Twins(fiat: false);
        a.InterestRate = RateHigh; b.InterestRate = RateHigh;
        double fa = a.CumulativeTradeFlow.Value, fb = b.CumulativeTradeFlow.Value;
        CapitalMarket.Step(sim.Nations, a.Coef);
        Assert.True(Return(a) == Return(b), $"金利が同じ双子で収益が違う（{Return(a):R}・{Return(b):R}）");
        Assert.Equal(0.0, a.ForeignCapitalIn.Value); Assert.Equal(0.0, b.ForeignCapitalIn.Value);
        Assert.Equal(0.0, a.CapitalAbroad.Value); Assert.Equal(0.0, b.CapitalAbroad.Value);
        Assert.Equal(fa, a.CumulativeTradeFlow.Value); Assert.Equal(fb, b.CumulativeTradeFlow.Value);
    }

    [Fact]
    public void C3_不換の双子で金利の高い国の通貨が資本の流れを通って高くなる()
    {
        var (sim, hi, lo) = Twins(fiat: true);
        hi.InterestRate = RateHigh; lo.InterestRate = RateLow;
        CapitalMarket.Step(sim.Nations, hi.Coef);
        Assert.True(hi.ForeignCapitalIn.Value > 0 && lo.CapitalAbroad.Value > 0, $"前提が崩れた：資本が流れない（流入 {hi.ForeignCapitalIn.Value:R}・流出 {lo.CapitalAbroad.Value:R}）");
        hi.UpdatePriceLevel(hi.Coef); lo.UpdatePriceLevel(lo.Coef);
        Assert.Equal(0.0, hi.Convertibility); Assert.Equal(0.0, lo.Convertibility);
        Assert.True(double.IsFinite(hi.ExchangeRate) && double.IsFinite(lo.ExchangeRate) && lo.ExchangeRate > 0, $"為替が壊れた（{hi.ExchangeRate}・{lo.ExchangeRate}）");
        Assert.True(hi.ExchangeRate > lo.ExchangeRate,
            $"金利の高い国の通貨が高くない（金利 {RateHigh}→{hi.ExchangeRate:R}・{RateLow}→{lo.ExchangeRate:R}）＝金利→収益→資本の流れ→為替の道が切れている");
    }
}
