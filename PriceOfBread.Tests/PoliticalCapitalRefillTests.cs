using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1874) c258pc：政治資本の回復の式を PoliticalQuantities.PoliticalCapitalRefill の 1 本にした（式は同じ）。盤面を試験の中で置く（議会の統制 0＝実行度 1）。
/// 期待値は試験の中で手で書いた式（上限÷40×実行度 1・負や非有限の上限は回復 0）＝エンジンの PoliticalCapitalRefill を呼ばない。
/// 突然変異 M1（負の切り捨てを外す）→ (b)(c) が赤。M2（Step の回復を 0 固定）→ (a) が赤。</summary>
public class PoliticalCapitalRefillTests
{
    private static (World w, Coefficients c) 盤面(double max, double spent)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        var w = sim.World; var c = w.Coef;
        w.ParliamentControl = 0;   // 実効統制 0＝実行度は最大（1）
        w.PoliticalCapitalMax = max; w.MandateSpent = spent; w.MandateSpentNew = 0;
        return (w, c);
    }

    [Fact]
    public void 正の上限なら在庫は上限割る40だけ減る()
    {
        var (w, c) = 盤面(0.8, 0.8);
        Assert.Equal(40.0, c.MandateRefillQuarters);
        Assert.Equal(1.0, PoliticalQuantities.PoliticalCapitalRate(w), 12);
        Politics.Step(w, c);
        Assert.Equal(0.8 - 0.8 / 40.0, w.MandateSpent, 12);
    }

    [Fact]
    public void 負の上限なら回復は0で在庫は増えない()
    {
        var (w, c) = 盤面(-0.8, 0.5);
        Politics.Step(w, c);
        Assert.Equal(0.5, w.MandateSpent, 12);
    }

    [Fact]
    public void 上限が非有限なら回復は0で在庫は非有限にならない()
    {
        var (w, c) = 盤面(double.NaN, 0.5);
        Politics.Step(w, c);
        Assert.Equal(0.5, w.MandateSpent, 12);
    }

    [Fact]
    public void 在庫が回復より小さければ0で止まる()
    {
        var (w, c) = 盤面(0.8, 0.005);
        Politics.Step(w, c);
        Assert.Equal(0.0, w.MandateSpent, 12);
    }
}
