using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>為替の目標の偏りは政策金利を直接は読まない＝機構の試験（(1450) c156fx が近道の重みを 0 にし、(1464) c158fb が項と欄を消した・旗も係数も無い）。
/// 盤面は試験の中で置く（イギリスの単国・不換に置き直す）。本番の World.UpdatePriceLevel（物価と為替の段）を通す。
/// T1＝金利だけが違う 2 つの盤面（貿易の流れ 0）の為替が同じ（偏りに金利の項を戻すと赤＝scripts/instruments/c158fb/mut.py の μ3）。
/// T2＝外の側からの流入（World.Transfer の既定の外＝CumulativeTradeFlow）で自国通貨が上がる＝長い道の終わりが残る。
/// T3＝CapitalMarket の資本の流れ（GiveGold の流入・TakeGold の流出）が CumulativeTradeFlow を通って為替を動かす＝金利→収益→資本の流れの道の終わり。
/// 道の始まり（金利→資本の収益→資本の流れ）は CapitalReturnPolicyRateTests。
/// 期待値は盤面どうしの比べ（同じ・上・下）で書く＝係数の値をこの試験から読まない。事前登録 measurements/m1450_20261129_prereg_fx.txt・m1464_20261130_prereg_fb.txt。</summary>
public class FxPolicyRateTests
{
    /// <summary>不換のイギリス：初回の呼びで趨勢の基準と貿易の流れの起点を取り、2 回目で為替の段を 1 回通す（以後の四半期の tradeBal は試験が置いた流れだけ）。</summary>
    private static World BuildFiat()
    {
        var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1 }, new NullAgent());
        var w = sim.World;
        Assert.True(w.MonetaryEnabled);
        w.OnGoldStandard = false; w.Convertibility = 0;
        w.UpdatePriceLevel(w.Coef);   // 初回＝趨勢の基準と流れの起点だけ（為替の段は通らない）
        w.UpdatePriceLevel(w.Coef);   // 2 回目＝流れ 0 の為替の段
        Assert.Equal(0.0, w.Convertibility);
        return w;
    }

    /// <summary>1 四半期の物価と為替の段を通す（不換のまま・為替が有限で正）。</summary>
    private static void Step(World w)
    {
        w.UpdatePriceLevel(w.Coef);
        Assert.Equal(0.0, w.Convertibility);
        Assert.True(double.IsFinite(w.ExchangeRate) && w.ExchangeRate > 0, $"為替が壊れた（{w.ExchangeRate}）");
    }

    [Fact]
    public void T1_不換の国で金利だけが違う二つの盤面の為替は同じ()
    {
        var lo = BuildFiat(); var hi = BuildFiat();
        Assert.Equal(lo.ExchangeRate, hi.ExchangeRate);   // 置く前は同じ盤面
        lo.InterestRate = 0.05; hi.InterestRate = 0.45;      // 政策の幅の下と上（SelfPlay の緩和と引締めの目標の外側）
        double flo = lo.CumulativeTradeFlow.Value, fhi = hi.CumulativeTradeFlow.Value;
        lo.UpdatePriceLevel(lo.Coef); hi.UpdatePriceLevel(hi.Coef);
        // 対照：この四半期の貿易の流れは 0（偏りは貿易の項から何も受けない＝クランプの端に張り付いていない）
        Assert.Equal(flo, lo.CumulativeTradeFlow.Value); Assert.Equal(fhi, hi.CumulativeTradeFlow.Value);
        Assert.Equal(0.0, lo.Convertibility); Assert.Equal(0.0, hi.Convertibility);
        Assert.Equal(lo.PriceLevel, hi.PriceLevel);         // 物価の段は金利を読まない
        Assert.True(lo.ExchangeRate == hi.ExchangeRate,
            $"金利だけが違う盤面で為替が違う（金利 0.05→{lo.ExchangeRate:R}・0.45→{hi.ExchangeRate:R}）＝政策金利の近道が為替の目標に残っている");
    }

    [Fact]
    public void T2_外の側からの流入で自国通貨が上がり流出で下がる()
    {
        var a = BuildFiat(); var b = BuildFiat(); var z = BuildFiat();
        double nominal = a.GdpPerMonth.Value * a.PriceLevel;
        Assert.True(nominal > 1.0, $"名目 GDP が床 1 の下（{nominal}）");
        double amt = nominal * 0.01;   // 偏りの貿易の項がクランプ ±0.2 の内に収まる大きさ（名目の月の 1%）
        double inA = World.Transfer((null, null), (a, null, null), amt, TreasuryCat.OtherIn, toCat: TreasuryCat.OtherIn);   // 外の側（既定の外）→国庫＝黒字
        double outB = World.Transfer((b, null), (null, null, null), amt, TreasuryCat.OtherOut);   // 国庫→外の側＝赤字
        Assert.True(inA > 0 && outB > 0, $"移らない（流入 {inA}・流出 {outB}）");
        Step(a); Step(b); Step(z);
        Assert.True(a.ExchangeRate > z.ExchangeRate, $"黒字で通貨が上がらない（黒字 {a.ExchangeRate:R}・流れ 0 {z.ExchangeRate:R}）");
        Assert.True(b.ExchangeRate < z.ExchangeRate, $"赤字で通貨が下がらない（赤字 {b.ExchangeRate:R}・流れ 0 {z.ExchangeRate:R}）");
    }

    [Fact]
    public void T3_資本の流れがCumulativeTradeFlowを通って為替を動かす()
    {
        var inn = BuildFiat(); var outw = BuildFiat(); var z = BuildFiat();
        double amt = inn.GdpPerMonth.Value * inn.PriceLevel * 0.01;
        double inv = CapitalMarket.InvestorSavings(outw);
        Assert.True(inv > amt, $"投資家の貯蓄が足りない（{inv}・要る {amt}）");
        double fIn0 = inn.CumulativeTradeFlow.Value, fOut0 = outw.CumulativeTradeFlow.Value;
        double gave = CapitalMarket.GiveGold(inn, amt);   // 外資の流入（外の側→投資家）
        var take = typeof(CapitalMarket).GetMethod("TakeGold", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(take);
        double took = (double)take!.Invoke(null, [outw, amt, "", 0])!;   // 資本の流出・配当の送金（投資家→外の側）
        Assert.True(gave > 0 && took > 0, $"移らない（流入 {gave}・流出 {took}）");
        // 道の中ほど：資本の流れが対外の収支の累積に書かれる
        Assert.True(inn.CumulativeTradeFlow.Value > fIn0, $"資本の流入が CumulativeTradeFlow に書かれない（{fIn0} → {inn.CumulativeTradeFlow.Value}）");
        Assert.True(outw.CumulativeTradeFlow.Value < fOut0, $"資本の流出が CumulativeTradeFlow に書かれない（{fOut0} → {outw.CumulativeTradeFlow.Value}）");
        Step(inn); Step(outw); Step(z);
        Assert.True(inn.ExchangeRate > z.ExchangeRate, $"資本の流入で通貨が上がらない（流入 {inn.ExchangeRate:R}・流れ 0 {z.ExchangeRate:R}）");
        Assert.True(outw.ExchangeRate < z.ExchangeRate, $"資本の流出で通貨が下がらない（流出 {outw.ExchangeRate:R}・流れ 0 {z.ExchangeRate:R}）");
    }
}
