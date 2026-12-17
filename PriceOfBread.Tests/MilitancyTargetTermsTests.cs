using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1981) 線 c284ml（恒等）：闘争度の目標の項を 1 つの関数 <see cref="Politics.MilitancyTargetTerms"/> へ出した形の番人。(1984) 線 c285m2 で 2 項（喪失・飢え）へ書き換えた（㉜ の改め）。
/// M1＝同じ盤面を 2 つ作り、一方を Step して欄 MilLoss・MilFamine と 1 四半期後の闘争度を取り、もう一方で更新前に関数を呼ぶ。
/// 2 項が欄とビットで一致し、Toward(旧, Clamp01(喪失＋飢え), 速さ) が Step の後の闘争度とビットで一致する。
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
        w.EthnicEnabled = true;   // 民族の項（×排除の残り）も立てる
        int k = 0;
        foreach (var r in w.Regions)
        {
            if (r.Rule.Length == 4) r.Rule[2] = 0.15;   // (1984) 外国の支配の項も立てる
            foreach (var p in r.Pops)
            {
                p.Militancy = 0.1; p.Consciousness = 0.9; p.Literacy = 0.9;
                p.CoreEthnicShare = new Share(0.3 + 0.05 * (k++ % 8));
                p.FoodNeed = 1.0; p.FoodMet = 0.915 + 0.002 * (k % 8);   // 飢えの項が 0.03〜0.45 に散る（和が 1 で切れて順序の差が隠れない盤面）
                 p.FoodRef = 1.0;   // 飢えの項を立てる
            }
        }
        return w;
    }

    [Fact]
    public void 闘争度の目標の2項は欄と闘争度にビットで一致する()
    {
        var wa = Make(); var wb = Make();
        bool war = Politics.ConscriptWarNow(wb);   // (2002) Step の徴兵の項の戦時の読みを写す
        var expect = new List<(double l, double f, double mil)>();
        foreach (var r in wb.Regions)
        {
            double incl = wb.EthnicEnabled ? 1.0 - PoliticalQuantities.Clamp01(Politics.RegionAvgSuffrageInclusion(wb, r)) : 1.0;
            double fr = r.Rule.Length == 4 ? r.Rule[2] : 0, cs = Politics.RegionConscriptShare(r, war);
            foreach (var p in r.Pops)
            {
                var (l, f) = Politics.MilitancyTargetTerms(wb, wb.Coef, p, incl, fr, cs);
                double target = PoliticalQuantities.Clamp01(l + f);
                expect.Add((l, f, PoliticalQuantities.Toward(p.Militancy, target, wb.Coef.MilitancySpeed)));
            }
        }
        Politics.Step(wa, wa.Coef);
        int i = 0, famined = 0, lost = 0;
        foreach (var r in wa.Regions)
            foreach (var p in r.Pops)
            {
                var e = expect[i++];
                Assert.Equal(e.l, p.MilLoss);
                Assert.Equal(e.f, p.MilFamine);
                Assert.Equal(e.mil, p.Militancy);
                if (e.f > 0) famined++;
                if (e.l > 0) lost++;
            }
        Assert.True(i > 50);
        Assert.True(famined > 0 && lost > 0, $"対照：飢えの項 {famined}・喪失の項 {lost} が立つ盤面");
    }
}
