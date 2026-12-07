using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1685) 線 c203cl：旗 <see cref="Coefficients.CollapseLoserFullWeary"/> の単体の機構の試験（A060 の C）。
/// 崩壊の講和（崩壊の書き換えの負け手がいて講和の口に入った戦争）で負けた側の厭戦は、その月の歩の後に満額の崩壊 1.0 に置かれ、そこから月の減衰（×0.97）に入る。
/// 勝ち手・崩壊でない講和（決定的・列強の調停・接触なしの白紙）の厭戦は旗に依らない。
/// 盤面は試験の中で置く（仏英〔C5 は西を足す〕・外交の AI は止める・塹壕と上陸の門・条約港・会議の削り・植民地の奪取・本国の割譲を外す）。
/// 負け手（英）の革命の圧力を正にして崩壊の線を下げ（RadicalPower を強制力より大きく）、英の厭戦 0.7（＜1）で崩壊させる＝置く前の値が 1 でない盤面。
/// 旗は既定（new Coefficients()）を読む＝旗の既定を 0 にした突然変異で C1・C4・C5 が赤（事前登録 measurements/m1685_20261207_prereg_cl.txt [3][4]）。
/// 期待値はリテラルと試験の中の式（0.97 を掛け続けて 0.5 以下になる最小の月）だけ（本体の関数を呼ばない）。</summary>
public class CollapseLoserFullWearyTests
{
    private const double Big = 1e18;

    private static MultiNationSim Make(double? flag, params string[] names)
    {
        var sim = new MultiNationSim(Array.ConvertAll(names, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var c = sim.Coef;
        if (flag is { } f) c.CollapseLoserFullWeary = f;
        c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0;
        c.TreatyPortWinnerDistanceKm = 0;          // 条約港の倍率（遠い勝者）を外す
        c.ConcertReparationRestraint = 0;          // 会議の削りを外す
        c.ColonyCaptureBudget = 0;                 // 植民地の奪取は見ない
        c.TerritoryCessionScore = 1e9;             // 本国の割譲は見ない
        foreach (var n in sim.Nations) n.World.SelfPower!.WarExhaustion = 0;
        return sim;
    }

    /// <summary>英の革命の圧力を 1 に（挑戦＞強制力）＝崩壊の線 1−0.4×1＝0.6。</summary>
    private static void LowCut(Power p) => p.Nation!.RadicalPower = 1e30;

    private static (MultiNationSim sim, War war, Power fr, Power uk) Board(double? flag, double ukExh, double pushFr, double pushUk)
    {
        var sim = Make(flag, "フランス", "イギリス");
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!;
        LowCut(uk);
        uk.WarExhaustion = ukExh;
        var war = new War { A = fr, B = uk, PushA = pushFr, PushB = pushUk, Score = 0 };
        sim.Diplomacy.Wars.Add(war);
        return (sim, war, fr, uk);
    }

    private static void Step(MultiNationSim sim) => sim.Diplomacy.Step(sim.Coef, month: 61);   // 四半期の AI・調停が走らない月

    /// <summary>前提：崩壊の講和で英が負けた（戦争が終わり、記録は仏の勝ち・英の厭戦は崩壊の線 0.6 以上で 1 未満から始めた）。</summary>
    private static void CollapsePeaceHappened(MultiNationSim sim, War war, Power fr, Power uk, int e0)
    {
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        Assert.Equal(e0 + 1, sim.Diplomacy.EndedWars.Count);
        var rec = sim.Diplomacy.EndedWars[^1];
        Assert.Equal(fr.Id, rec.AId); Assert.Equal(uk.Id, rec.BId);
        Assert.Equal(WarVerdict.AWon, rec.Verdict);
        Assert.True(Math.Abs(rec.Score) < 1.0, $"前提が崩れた：決定的の線に届いた（{rec.Score:G6}）＝崩壊の書き換えの点でない");
    }

    [Fact]
    public void C1_崩壊の線を越えた負け手は講和の後の厭戦が満額の1()
    {
        var (sim, war, fr, uk) = Board(null, 0.7, 3 * Big, 2 * Big);
        int e0 = sim.Diplomacy.EndedWars.Count;
        Step(sim);
        CollapsePeaceHappened(sim, war, fr, uk, e0);
        Assert.Equal(1.0, uk.WarExhaustion);
    }

    [Fact]
    public void C1z_旗0では崩壊の負け手の厭戦は講和で1にならない()
    {
        var (sim, war, fr, uk) = Board(0, 0.7, 3 * Big, 2 * Big);
        int e0 = sim.Diplomacy.EndedWars.Count;
        Step(sim);
        CollapsePeaceHappened(sim, war, fr, uk, e0);
        Assert.True(uk.WarExhaustion >= 0.6 && uk.WarExhaustion < 0.99, $"旗 0 の負け手の厭戦が講和の前の積み（0.7＋その月の項）でない（{uk.WarExhaustion:G17}）");
    }

    [Fact]
    public void C2_勝ち手の厭戦は旗に依らない()
    {
        double Run(double flag)
        {
            var (sim, war, fr, uk) = Board(flag, 0.7, 3 * Big, 2 * Big);
            fr.WarExhaustion = 0.2;   // 勝ち手にも 0 でない値（置けば見える）
            int e0 = sim.Diplomacy.EndedWars.Count;
            Step(sim);
            CollapsePeaceHappened(sim, war, fr, uk, e0);
            return fr.WarExhaustion;
        }
        double off = Run(0), on = Run(1);
        Assert.True(off < 0.6, $"前提が崩れた：旗 0 の勝ち手の厭戦が崩壊の線の付近（{off:G6}）＝置いても見えない");   // 前提は旗 0 の側だけ（旗 1 の側の値は下の一致で読む）
        Assert.Equal(off, on);
    }

    public enum NotCollapse { Decisive, Forced, NoContactBlank }

    [Theory]
    [InlineData(NotCollapse.Decisive)]
    [InlineData(NotCollapse.Forced)]
    [InlineData(NotCollapse.NoContactBlank)]
    public void C3_崩壊でない講和では負け手の厭戦は旗に依らない(NotCollapse kind)
    {
        double Run(double flag)
        {
            var (sim, war, fr, uk) = kind switch
            {
                NotCollapse.Decisive => Board(flag, 0.3, 3 * Big, 2 * Big),
                NotCollapse.Forced => Board(flag, 0.3, 3 * Big, 2 * Big),
                _ => Board(flag, 0.7, 0, 0),
            };
            if (kind == NotCollapse.Decisive) war.Score = 1.4;                 // 決定的の線の上から（崩壊の側はいない）
            if (kind == NotCollapse.Forced) { war.Score = 0.5; war.ForcedPeace = true; }   // 列強の調停（崩壊の側はいない）
            if (kind == NotCollapse.NoContactBlank) { fr.Nation!.MilitaryReadiness = 0; uk.Nation!.MilitaryReadiness = 0; }   // 押し＝0＝接触なしの白紙
            int e0 = sim.Diplomacy.EndedWars.Count;
            Step(sim);
            Assert.DoesNotContain(war, sim.Diplomacy.Wars);
            Assert.Equal(e0 + 1, sim.Diplomacy.EndedWars.Count);
            var rec = sim.Diplomacy.EndedWars[^1];
            if (kind == NotCollapse.Decisive) Assert.True(rec.Score >= 1.0, $"前提が崩れた：決定的でない（{rec.Score:G6}）");
            if (kind == NotCollapse.Forced) Assert.True(rec.Score > 0, $"前提が崩れた：点の符号の負け手が英でない（{rec.Score:G6}）");
            if (kind == NotCollapse.NoContactBlank) { Assert.True(war.PushA + war.PushB == 0, $"前提が崩れた：押しが立った（{war.PushA:G6}/{war.PushB:G6}）"); Assert.Equal(WarVerdict.Blank, rec.Verdict); }
            return uk.WarExhaustion;
        }
        double off = Run(0), on = Run(1);
        // 前提は旗 0 の側だけ（旗 1 の側の値は下の一致で読む）：置けば見える値（1 未満）・決定的と調停では英は崩壊の線 0.6 の下（崩壊の側はいない）
        Assert.True(off < (kind == NotCollapse.NoContactBlank ? 0.99 : 0.6), $"前提が崩れた：旗 0 の負け手の厭戦（{off:G6}）");
        Assert.Equal(off, on);
    }

    /// <summary>講和の月の後、外交の月を歩いて英の厭戦が開戦の門 0.5 以下になるまでの月（交戦がない月の減衰だけ）。</summary>
    private static int MonthsToGate(double? flag)
    {
        var (sim, war, fr, uk) = Board(flag, 0.7, 3 * Big, 2 * Big);
        int e0 = sim.Diplomacy.EndedWars.Count;
        Step(sim);
        CollapsePeaceHappened(sim, war, fr, uk, e0);
        for (int k = 1; k <= 120; k++)
        {
            Step(sim);
            Assert.Empty(sim.Diplomacy.Wars);   // 前提：途中で戦争が無い（減衰だけが動く）
            if (uk.WarExhaustion <= 0.5) return k;
        }
        return int.MaxValue;
    }

    [Fact]
    public void C4_講和の後に門0_5を割るまでの月は満額からの式の月で旗0より長い()
    {
        Assert.Equal(0.97, new Coefficients().WarWearinessKeepPerMonth);   // 前提：月の減衰の残存率（式のリテラルと同じ値）
        Assert.Equal(0.5, new Coefficients().WarWearyThreshold);           // 前提：開戦の門
        int want = 0; for (double e = 1.0; e > 0.5; e *= 0.97) want++;     // 満額 1.0 から 0.97 を掛け続けて 0.5 以下になる最小の月（＝23）
        Assert.Equal(23, want);
        int got = MonthsToGate(null), got0 = MonthsToGate(0);
        Assert.Equal(want, got);
        Assert.True(got > got0, $"満額からの月 {got} が旗 0 の月 {got0} より長くない");
    }

    [Fact]
    public void C5_束の負け手も満額の1になり勝ち手は旗に依らない()
    {
        (double uk, double fr, double es) Run(double? flag)
        {
            var sim = Make(flag, "フランス", "イギリス", "スペイン");
            var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!; var es = sim.Nations[2].World.SelfPower!;
            LowCut(uk);
            uk.WarExhaustion = 0.7; fr.WarExhaustion = 0.2; es.WarExhaustion = 0.2;
            var w1 = new War { A = fr, B = uk, PushA = 3 * Big, PushB = 2 * Big };
            var w2 = new War { A = uk, B = es, PushA = 2 * Big, PushB = 3 * Big };
            sim.Diplomacy.Wars.Add(w1); sim.Diplomacy.Wars.Add(w2);
            int e0 = sim.Diplomacy.EndedWars.Count;
            Step(sim);
            Assert.Empty(sim.Diplomacy.Wars);                          // 前提：2 本とも同じ月に終わった
            Assert.Equal(e0 + 2, sim.Diplomacy.EndedWars.Count);
            Assert.True(w1.Score > 0 && w2.Score < 0, $"前提が崩れた：英が 2 本とも負け手でない（{w1.Score:G6}/{w2.Score:G6}）");
            Assert.True(Math.Abs(w1.Score) >= 0.25 && Math.Abs(w2.Score) >= 0.25, "前提が崩れた：白紙の点＝束に入らない");
            return (uk.WarExhaustion, fr.WarExhaustion, es.WarExhaustion);
        }
        var on = Run(null); var off = Run(0);
        Assert.Equal(1.0, on.uk);
        Assert.True(off.uk < 0.99, $"前提が崩れた：旗 0 の英の厭戦が 1 の付近（{off.uk:G6}）");
        Assert.Equal(off.fr, on.fr);
        Assert.Equal(off.es, on.es);
    }

    /// <summary>(1688) 0 の 54：同じ月の他の戦争の崩壊の判定と負け手決めは、置く前の厭戦で読む。英が仏との戦争（英が負け手・先に終わる）と西との戦争（英と西が共に崩壊の線を越え、負け手は厭戦の高い方）に同じ月に入る。
    /// 英 0.7・西 0.8＝置く前なら西が負け手（英が勝つ＝2 本目の点は英＝A の側が正）。仏との戦争で英を満額 1.0 に置く行を講和の口へ動かすと、2 本目の判定が英 1.0＞西 0.8 に変わり英が負け手へ替わる。</summary>
    [Fact]
    public void C6_同じ月の他の戦争の負け手決めは置く前の厭戦で読む()
    {
        var sim = Make(null, "フランス", "イギリス", "スペイン");
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!; var es = sim.Nations[2].World.SelfPower!;
        LowCut(uk); LowCut(es);
        uk.WarExhaustion = 0.7; es.WarExhaustion = 0.8; fr.WarExhaustion = 0.2;
        var w1 = new War { A = fr, B = uk, PushA = 3 * Big, PushB = 2 * Big };   // 先に処理される（添字が大きい）：英が負け手
        var w2 = new War { A = uk, B = es, PushA = 2 * Big, PushB = 2 * Big };   // 英と西の両方が崩壊の線を越える：負け手は厭戦の高い方
        sim.Diplomacy.Wars.Add(w2); sim.Diplomacy.Wars.Add(w1);   // 歩は添字の降順＝w1（添字 1）が先に終わり、w2（添字 0）が後から判定される
        int e0 = sim.Diplomacy.EndedWars.Count;
        Step(sim);
        Assert.Empty(sim.Diplomacy.Wars);                          // 前提：2 本とも同じ月に終わった
        Assert.Equal(e0 + 2, sim.Diplomacy.EndedWars.Count);
        Assert.True(w1.Score > 0, $"前提が崩れた：先に終わる戦争の負け手が英でないの負け手が英でない（{w1.Score:G6}）");
        Assert.True(es.WarExhaustion >= 0.99, $"前提：西も崩壊の負け手として満額（{es.WarExhaustion:G6}）");
        Assert.True(w2.Score > 0, $"2 本目の負け手が西でない＝置く前の英の厭戦 0.7 でなく置いた後の 1.0 を読んだ（{w2.Score:G6}）");
    }
}
