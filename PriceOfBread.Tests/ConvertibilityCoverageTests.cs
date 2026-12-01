using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1507) c166fb：金本位の国の兌換の目標は、正貨のカバー率（基礎貨幣÷広義の貨幣）が帯 lo〜hi のどこにあるかで決まる（旗 ConvertibilityCoverageBand は焼き込んで消した＝常にこの形）。
/// lo＝GoldCoverMin×GoldRejoinCoverMargin・hi＝lo×(1＋GoldCoverCreditRestraint)。期待値は試験が手で書く（エンジンの関数を呼ばない・寄る 1 歩は x＋k(t−x)）。
/// 突然変異（measurements/m1507_20261201/mutation.txt の μ2）：兌換の目標を 1.0 に戻す（旧の旗 0）→ 赤。</summary>
[Collection("Instruments")]   // UpdatePriceLevel は計器の口を通る＝静的な状態の並列を避けるだけ
public class ConvertibilityCoverageTests
{
    /// <summary>盤面を試験の中で置く：カバー率 cover を盤面から読み、帯の下端 lo を cover÷1.2 に置く（＝cover は lo と hi の間）。返すのは 1 回の更新の後の世界と、手で計算した帯の中の位置。</summary>
    private static (World W, double Full) Step(bool gold, double conv0)
    {
        var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1 }, new NullAgent());
        var w = sim.World; var c = w.Coef;
        Assert.True(w.MonetaryEnabled);
        double broad = w.BroadMoney.Value, baseM = w.BaseMoney.Value;
        Assert.True(broad > 1e-9 && baseM > 0, $"前提が崩れた：広義の貨幣 {broad:R}・基礎貨幣 {baseM:R}");
        double cover = baseM / broad;
        c.GoldRejoinCoverMargin = cover / (1.2 * c.GoldCoverMin.Value);
        double lo = c.GoldCoverMin.Value * c.GoldRejoinCoverMargin, hi = lo * (1.0 + c.GoldCoverCreditRestraint);
        Assert.True(lo < cover && cover < hi, $"前提が崩れた：カバー率 {cover:R} が帯 {lo:R}〜{hi:R} の中に無い");
        double full = (cover - lo) / (hi - lo);
        Assert.True(full > 0.05 && full < 0.95, $"前提が崩れた：帯の中の位置 {full:R} が端に寄りすぎ（目標 1.0 や 0.0 と見分けられない）");
        w.OnGoldStandard = gold; w.Convertibility = conv0;
        w.UpdatePriceLevel(c);
        return (w, full);
    }

    private static void AssertRel(double expected, double actual, string what)
        => Assert.True(Math.Abs(actual - expected) <= 1e-12 * Math.Abs(expected), $"{what}：期待 {expected:R}・実際 {actual:R}");

    [Fact]
    public void 金本位でカバー率が帯の中なら_兌換の目標は帯の中の位置_1歩だけ寄る()
    {
        // 完全な兌換（1.0）から：目標＝帯の中の位置（＜1）＝崩れる速さで 1 歩だけ下がる。
        var (a, fa) = Step(true, 1.0);
        double drop = a.Coef.ConvertibilityDropSpeed.Value, rise = a.Coef.ConvertibilityRiseSpeed.Value;
        Assert.True(drop > 0 && drop < 1 && rise > 0 && rise < 1 && Math.Abs(drop - rise) > 1e-6, "前提が崩れた：2 つの速さが見分けられない");
        AssertRel(1.0 + drop * (fa - 1.0), a.Convertibility, "兌換 1.0 から帯の中の位置へ下がる 1 歩");
        Assert.True(a.Convertibility < 1.0 - 0.01, $"兌換が 1.0 から動いていない（{a.Convertibility:R}）＝目標が 1.0 のまま");
        // 不換（0.0）から：同じ目標へ、確立の速さで 1 歩だけ上がる（目標は 1.0 でなく帯の中の位置）。
        var (b, fb) = Step(true, 0.0);
        AssertRel(rise * fb, b.Convertibility, "兌換 0.0 から帯の中の位置へ上がる 1 歩");
        Assert.True(Math.Abs(b.Convertibility - rise) > 1e-3 * rise, "目標 1.0 への 1 歩と見分けられない");
        // 対照：加入していない国の目標は 0（カバー率を読まない）。
        var (n, _) = Step(false, 1.0);
        AssertRel(1.0 - drop, n.Convertibility, "加入していない国の兌換 1.0 から 0 へ下がる 1 歩");
    }
}
