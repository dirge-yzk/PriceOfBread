using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1371) c145rv 旗 SatReadersToDiscontent（(1670) c199sr で焼き込んで旗ごと消えた）：不満度 D＝Clamp01(WantWeight×Pos(R−s))（声の項を抜く・案 D1）・参加と思想は D だけを読む（闘争度を読まない）。
/// 盤面は試験の中で置く（仏 1789・全 POP の意識と識字 0.9・満足度 0.5）。期待値は手計算のリテラル（WantWeight＝0.8）で本体と同じ式から作らない。
/// (1670) 旗 0 の対照（声の項・参加の max・思想の闘争度・0.62−満足度・信任）は旗ごと消えた＝旗 1 の盤面の主張だけが残る。
/// (1385) c147wb：T6（AI の不穏が D̄）・T7（信任が D̄）を足した。突然変異 μ2（D̄ を満足へ戻す）→T6・T7 赤。
/// 突然変異 M4 声の項を戻す→T1 赤・M5 参加の max を戻す→T2a 赤・M6 思想の闘争度を戻す→T2b 赤（事前登録 m1371 の表）。</summary>
[Collection("Instruments")]
public class SatReadersToDiscontentTests
{
    private static World Board(double drop, double militancy)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(8);
        var w = sim.World; var c = w.Coef;
        Assert.Equal(0.8, c.WantWeight);   // 手計算のリテラルの前提
        c.ConsciousnessSpeed = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops) { p.Militancy = militancy; p.Consciousness = 0.9; p.Literacy = 0.9; p.Satisfaction = 0.5; p.LivingRef = 0.5 + drop; p.CoreEthnicShare = new Share(1); }
        return w;
    }

    private static List<Pop> Active(World w) { var l = new List<Pop>(); foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.Size > 1e-9) l.Add(p); return l; }

    [Fact]
    public void T1_声が届かず法の隔たりが大きい意識の高い人でR等しsならDが0()
    {
        var w = Board(0.0, 0.1); var c = w.Coef;
        var coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
        var pops = Active(w);
        Assert.True(pops.Count > 50);
        foreach (var p in pops) Assert.Equal(0.0, Politics.Discontent(w, c, p, coord, 0));
    }

    [Fact]
    public void T2a_参加が闘争度に依らない()
    {
        var wa = Board(0.1, 0.0); var wb = Board(0.1, 0.9);
        var coord = PoliticalQuantities.DriftedPolityCoord(wa.Polity, wa.Suffrage, wa.Coef);
        var pa = Active(wa); var pb = Active(wb);
        Assert.Equal(pa.Count, pb.Count);
        for (int i = 0; i < pa.Count; i++)
        {
            double a = FactionSnapshot.Participation(wa, pa[i], coord, []), b = FactionSnapshot.Participation(wb, pb[i], coord, []);
            Assert.Equal(a, b, 12);
            Assert.Equal(0.8 * 0.1, a, 12);   // D＝0.8×落差 0.1（手計算）＝闘争度 0.9 より小さい盤面
        }
    }

    [Fact]
    public void T2b_思想の更新が闘争度に依らない()
    {
        var wa = Board(0.1, 0.0); var wb = Board(0.1, 0.9);
        Ideologies.UpdateShares(wa); Ideologies.UpdateShares(wb);
        var pa = Active(wa); var pb = Active(wb);
        double diff = 0;
        for (int i = 0; i < pa.Count; i++)
            for (int k = 0; k < pa[i].IdeologyShares.Length; k++) diff += Math.Abs(pa[i].IdeologyShares[k] - pb[i].IdeologyShares[k]);
        Assert.Equal(0.0, diff, 12);
        Assert.True(pa.Count > 50, $"前提：POP が少ない {pa.Count}");
    }

    [Fact]
    public void T3_DはGに比例する()
    {
        foreach (double g in new[] { 0.05, 0.10, 0.20 })
        {
            var w = Board(g, 0.0); var c = w.Coef;
            var coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
            foreach (var p in Active(w)) Assert.Equal(0.8 * g, Politics.Discontent(w, c, p, coord, 0), 12);
        }
        var wn = Board(-0.2, 0.0);   // R＜s（成長期）＝Pos で 0
        foreach (var p in Active(wn)) Assert.Equal(0.0, Politics.Discontent(wn, wn.Coef, p, PoliticalQuantities.DriftedPolityCoord(wn.Polity, wn.Suffrage, wn.Coef), 0));
    }

    // ── (1385) c147wb 2 つ目の半分の器：AI の不穏と信任が大衆の層の不満度の平均 D̄ を読む（旗 1）。期待値は試験の中のリテラル（D＝0.8×(R−s)・D̄＝その平均） ──
    private static World BoardSR(double s, double r)
    {
        var w = Board(0.0, 0.0);
        foreach (var reg in w.Regions) foreach (var p in reg.Pops) { p.Satisfaction = s; p.LivingRef = r; }
        return w;
    }

    [Fact]
    public void T6_AIの不穏は満足が同じでDが違う2国でD平均に比例する()
    {
        var a = BoardSR(0.5, 0.6); var b = BoardSR(0.5, 0.8);   // D̄＝0.08 と 0.24（満足度 0.5 は同じ）
        Assert.Equal(NationalScore.MeanSatisfaction(a), NationalScore.MeanSatisfaction(b), 12);   // 前提：満足度は同じ
        double ua = UtilityAgent.UnrestOf(a, NationalScore.MeanSatisfaction(a)), ub = UtilityAgent.UnrestOf(b, NationalScore.MeanSatisfaction(b));
        Assert.Equal(0.8 * 0.1, ua, 9);
        Assert.Equal(0.8 * 0.3, ub, 9);
        Assert.Equal(3.0, ub / ua, 9);
    }

    private static double ConfAfterCredit(double s, double r)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        foreach (var reg in w.Regions) foreach (var p in reg.Pops) { p.Satisfaction = s; p.LivingRef = r; }
        w.Bank!.Confidence = 1.0;
        PriceOfBread.SimCore.Credit.Step(w, w.Coef);
        return w.Bank.Confidence;
    }

    [Fact]
    public void T7_信任はD平均にも満足にも従わない()
    {
        // (1663) 信頼の目標から不穏の項を消した（台帳 A058）＝D̄ と満足度を変えても同じ。
        double a = ConfAfterCredit(0.5, 0.6), b = ConfAfterCredit(0.3, 0.4), c = ConfAfterCredit(0.5, 0.8);   // D̄ が a＝b＜c
        Assert.Equal(a, b);                     // 満足度だけが違う
        Assert.Equal(a, c);                     // D̄ だけが違う（旧＝D̄ が大きいと下がった）
    }

    // ── (1398) c149sd 点火の盤面：満足度は低い（0.3）が R−s≤0（R＝s と R＜s）の POP だけの国。全ての POP の D が 0・AI の不穏 0・信任は R に依らず同じ値（(1663)）。
    //    突然変異 μ1（声の項を戻す）・μ2（UnrestOf を旧の式〈0.62−満足度〉へ）で赤。
    [Fact]
    public void T8_満足は低いがRがs以下ならDと不穏が0_旧の式なら不穏が正()
    {
        foreach (double r in new[] { 0.3, 0.2 })
        {
            var w = BoardSR(0.3, r); var c = w.Coef;
            var coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
            var pops = Active(w);
            Assert.True(pops.Count > 50, $"前提：POP が少ない {pops.Count}");
            foreach (var p in pops) Assert.Equal(0.0, Politics.Discontent(w, c, p, coord, 0));
            Assert.Equal(0.0, Politics.AvgMassDiscontent(w));
            Assert.Equal(0.0, UtilityAgent.UnrestOf(w, NationalScore.MeanSatisfaction(w)));
            Assert.Equal(0.3, NationalScore.MeanSatisfaction(w), 9);   // 前提：満足度は低い（旧の式 0.62−満足度 なら不穏は 0.32 になる盤面）
        }
        // (1663) 信任は不穏を読まない＝R＝s・R＜s で同じ値
        double c1 = ConfAfterCredit(0.3, 0.3), c1n = ConfAfterCredit(0.3, 0.2);
        Assert.Equal(c1, c1n, 12);
    }
}
