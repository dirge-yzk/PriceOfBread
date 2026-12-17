using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1981) 線 c284ml（恒等）：闘争度の目標の 3 項（法の隔たり・民族・飢え）を 1 つの関数 <see cref="Politics.MilitancyTargetTerms"/> へ出した形の番人。
/// M1＝同じ盤面を 2 つ作り、一方を Step して欄 MilVoice・MilNation・MilFamine と 1 四半期後の闘争度を取り、もう一方で更新前に関数を呼ぶ。
/// 3 項が欄とビットで一致し、Toward(旧, Clamp01((声＋民族)＋飢え の順の和), 速さ) が Step の後の闘争度とビットで一致する。
/// 期待値の和の順（voice＋nation＋famine）はテストの側の書き方で、本体の呼び手の式から作らない。突然変異＝呼び手の和の順を (飢え＋民族)＋声 に替える → 赤になりうる。
/// </summary>
[Collection("Instruments")]
public class MilitancyTargetTermsTests
{
    private static World Make()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(8);
        var w = sim.World; var c = w.Coef;
        c.ConsciousnessSpeed = 0;
        w.EthnicEnabled = true;   // 民族の項（×排除の残り）も立てる＝3 項がすべて 0 でない盤面
        int k = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                p.Militancy = 0.1; p.Consciousness = 0.9; p.Literacy = 0.9;
                p.CoreEthnicShare = new Share(0.3 + 0.05 * (k++ % 8));
                p.FoodNeed = 1.0; p.FoodMet = 0.915 + 0.002 * (k % 8);   // 飢えの項が 0.03〜0.45 に散る（和が 1 で切れて順序の差が隠れない盤面）
                 p.FoodRef = 1.0;   // 飢えの項を立てる
            }
        return w;
    }

    [Fact]
    public void 闘争度の目標の3項は欄と闘争度にビットで一致する()
    {
        var wa = Make(); var wb = Make();
        var coord = PoliticalQuantities.DriftedPolityCoord(wb.Polity, wb.Suffrage, wb.Coef);
        var expect = new List<(double v, double n, double f, double mil)>();
        foreach (var r in wb.Regions)
        {
            double incl = wb.EthnicEnabled ? 1.0 - PoliticalQuantities.Clamp01(Politics.RegionAvgSuffrageInclusion(wb, r)) : 1.0;
            foreach (var p in r.Pops)
            {
                var (v, n, f) = Politics.MilitancyTargetTerms(wb, wb.Coef, p, coord, incl);
                double target = PoliticalQuantities.Clamp01(v + n + f);
                expect.Add((v, n, f, PoliticalQuantities.Toward(p.Militancy, target, wb.Coef.MilitancySpeed)));
            }
        }
        Politics.Step(wa, wa.Coef);
        int i = 0, famined = 0, voiced = 0, nationed = 0;
        foreach (var r in wa.Regions)
            foreach (var p in r.Pops)
            {
                var e = expect[i++];
                Assert.Equal(e.v, p.MilVoice);
                Assert.Equal(e.n, p.MilNation);
                Assert.Equal(e.f, p.MilFamine);
                Assert.Equal(e.mil, p.Militancy);
                if (e.f > 0) famined++;
                if (e.v > 0) voiced++;
                if (e.n > 0) nationed++;
            }
        Assert.True(i > 50);
        Assert.True(famined > 0 && voiced > 0 && nationed > 0, $"対照：飢えの項 {famined}・法の項 {voiced} が立つ盤面");
    }
}
