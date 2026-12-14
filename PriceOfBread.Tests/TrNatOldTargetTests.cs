using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1886) c261ot 計器 trnation_s の右端 2 列（oldRuleShipTargetIndex・targetNewOverOldShare）。旧の規則の商船の目標を計器が自分で組む。
/// 盤面は試験の中で置く（仏 1 国・州ごとに違う律速〔0.5 を避ける＝(1−律速) と 律速 を見分ける〕・脅威は自分の分母の 3 倍・船の負担 1.5）。期待値は試験が手で組む（計器の関数を写さない）。
/// ⚠壊し方（measurements/m1886_20261214_mut_ot.txt）＝M1 脅威の項を外す（A・C 赤）・M2 混雑の平均を律速にする（A・B 赤）。
/// </summary>
public class TrNatOldTargetTests
{
    private static World Board()
    {
        var w = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0].World;
        int k = 0;
        foreach (var r in w.Regions) { k++; r.LastTradePotential = 10.0 * k; r.LastTradeThrottle = 0.1 + 0.15 * (k % 4); }
        w.Regions[1].LastTradePotential = -5.0;
        w.SecurityThreatOwnMass = 100.0; w.SecurityThreat = 300.0;
        w.ColonialShipBurden = 1.5;
        Assert.True(w.Regions.Count >= 3, "前提：州が 3 つ以上");
        Assert.True(w.TotalPopulation > 0, "前提：人口が 0");
        return w;
    }

    /// <summary>試験が手で組む旧の式。</summary>
    private static double Old(World w, double threat, double? throttleOverride = null)
    {
        double cong = 0; foreach (var r in w.Regions) cong += 1.0 - (throttleOverride ?? r.LastTradeThrottle);
        cong /= w.Regions.Count;
        double t = w.TotalPopulation * 0.08;
        if (threat > 0) t *= 1.0 + 16.6 * threat / w.SecurityThreatOwnMass;
        return t * (1.0 + 1.0 * cong);
    }

    private static string[] Cols(World? w) => Instruments.OldRuleShipTargetCols(w).Split('\t');
    private static double D(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    private static void Near(double e, double a) => Assert.True(System.Math.Abs(e - a) <= 1e-8 * System.Math.Abs(e) + 1e-12, $"期待 {e}・実際 {a}");

    [Fact]
    public void A_旧の目標が手で組んだ旧の式と一致し脅威で変わる()
    {
        var w = Board();
        Near(Old(w, w.SecurityThreat), D(Cols(w)[0]));
        double with = D(Cols(w)[0]);
        w.SecurityThreat = 0.0;
        double without = D(Cols(w)[0]);
        Near(Old(w, 0.0), without);
        Assert.True(with > 1.5 * without, $"脅威比 3 で旧の目標が大きく変わる前提：{with} / {without}");
    }

    [Fact]
    public void B_混雑の平均は1から律速を引いた向き()
    {
        var w = Board();
        foreach (var r in w.Regions) r.LastTradeThrottle = 1.0;
        double allOne = D(Cols(w)[0]);
        foreach (var r in w.Regions) r.LastTradeThrottle = 0.0;
        double allZero = D(Cols(w)[0]);
        Near(Old(w, w.SecurityThreat, 1.0), allOne);
        Near(Old(w, w.SecurityThreat, 0.0), allZero);
        Assert.True(allZero > 1.9 * allOne, $"律速 0 は律速 1 の約 2 倍：{allZero} / {allOne}");
        var w2 = Board();
        Near(Old(w2, w2.SecurityThreat), D(Cols(w2)[0]));
    }

    [Fact]
    public void C_新と旧の比と守り()
    {
        var w = Board();
        double sum = 0; foreach (var r in w.Regions) if (r.LastTradePotential > 0) sum += r.LastTradePotential;
        double now = sum * (1.0 + w.ColonialShipBurden);
        Near(now / Old(w, w.SecurityThreat), D(Cols(w)[1]));
        w.SecurityThreatOwnMass = 0.0;   // 自国の量が 0＝脅威の項は不発（分母 0 の守り）
        Near(Old(w, 0.0), D(Cols(w)[0]));
        Near(now / Old(w, 0.0), D(Cols(w)[1]));
        Assert.All(Cols(null), s => Assert.Equal("nan", s));
        foreach (var r in w.Regions) r.LastTradeThrottle = 0.3;
        w.SecurityThreatOwnMass = 100.0; w.SecurityThreat = 300.0;
        Assert.NotEqual(D(Cols(w)[0]), Old(w, 0.0));   // 脅威の項が効いている盤面
    }
}
