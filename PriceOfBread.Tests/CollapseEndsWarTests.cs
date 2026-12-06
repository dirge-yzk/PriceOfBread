using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1667) 線 c199ce：旗 <see cref="Coefficients.CollapseEndsWar"/> の単体の機構の試験。崩壊の側（厭戦が切り目以上）がいる戦争は、
/// 上書きした戦勝点（±1.5×届き・届き＝勝ち手の累計の押しの割合）が決定的の線 1.0 に届かなくても、その月にその点で講和する。
/// 盤面は試験の中で置く（仏英〔E5・E6 は西を足す〕・外交の AI は止める・塹壕と上陸の門・条約港・会議の削り・植民地の奪取・本国の割譲を外す）。
/// 累計の押しは手で置く（1e18 の桁＝1 か月の押しの足しは相対 1e-6 未満）。期待値は試験の中の式 1.5×勝ち手の押し÷(和＋1e-12) とリテラル（本体の関数を呼ばない）。
/// 突然変異の表は measurements/m1667_20261206_prereg_ce.txt [6]・結果は measurements/m1667_20261206/mutants.tsv。</summary>
public class CollapseEndsWarTests
{
    private const double Big = 1e18;

    private static MultiNationSim Make(double flag, params string[] names)
    {
        var sim = new MultiNationSim(Array.ConvertAll(names, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var c = sim.Coef;
        c.CollapseEndsWar = flag;
        c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0;
        c.TreatyPortWinnerDistanceKm = 0;          // 条約港の倍率（遠い勝者）を外す
        c.ConcertReparationRestraint = 0;          // 会議の削りを外す
        c.ColonyCaptureBudget = 0;                 // 植民地の奪取は見ない
        c.TerritoryCessionScore = 1e9;             // 本国の割譲は見ない
        foreach (var n in sim.Nations) n.World.SelfPower!.WarExhaustion = 0;
        return sim;
    }

    private static (MultiNationSim sim, War war, Power fr, Power uk) Board(double flag, double pushFr, double pushUk, bool ukCollapses = true)
    {
        var sim = Make(flag, "フランス", "イギリス");
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!;
        if (ukCollapses) uk.WarExhaustion = 1.0; else fr.WarExhaustion = 1.0;
        var war = new War { A = fr, B = uk, PushA = pushFr, PushB = pushUk, Score = 0 };
        sim.Diplomacy.Wars.Add(war);
        return (sim, war, fr, uk);
    }

    private static void Step(MultiNationSim sim) => sim.Diplomacy.Step(sim.Coef, month: 61);   // 四半期の AI・調停が走らない月

    private static void Near(double want, double got, double rel) =>
        Assert.True(Math.Abs(want - got) <= rel * Math.Max(1.0, Math.Abs(want)), $"期待 {want:G17}・実 {got:G17}");

    private static double Led(Power p) => p.Nation!.TreasuryLedger[(int)TreasuryCat.WarCost];

    /// <summary>前提：もう一方の側の厭戦が疲れ果ての線（0.9×切り目）の付近に無い＝終わるのは崩壊の項だけ。</summary>
    private static void NotWeary(Power p) => Assert.True(p.WarExhaustion < 0.5, $"前提が崩れた：崩壊でない側の厭戦が疲れ果ての線の付近（{p.WarExhaustion:G6}）");

    [Fact]
    public void E1_片側の崩壊は届き0_4でもその月に勝ち手の勝ちで講和する()
    {
        var (sim, war, fr, uk) = Board(1, 2 * Big, 3 * Big);
        int e0 = sim.Diplomacy.EndedWars.Count;
        Step(sim);
        NotWeary(fr);
        double want = 1.5 * war.PushA / (war.PushA + war.PushB + 1e-12);   // 英が崩壊＝勝ち手は仏（A）
        Near(0.6, want, 1e-6);
        Assert.True(want < 1.0, $"前提が崩れた：上書きの点が決定的の線に届く（{want:G6}）");
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        Assert.Equal(e0 + 1, sim.Diplomacy.EndedWars.Count);
        var rec = sim.Diplomacy.EndedWars[^1];
        Assert.Equal(fr.Id, rec.AId); Assert.Equal(uk.Id, rec.BId);
        Near(want, rec.Score, 1e-12);
        Assert.Equal(WarVerdict.AWon, rec.Verdict);
    }

    [Fact]
    public void E1z_旗0では同じ盤面の戦争は続き戦勝点は上書きの値()
    {
        var (sim, war, fr, _) = Board(0, 2 * Big, 3 * Big);
        int e0 = sim.Diplomacy.EndedWars.Count;
        Step(sim);
        NotWeary(fr);
        Assert.Contains(war, sim.Diplomacy.Wars);
        Assert.Equal(e0, sim.Diplomacy.EndedWars.Count);
        Near(1.5 * war.PushA / (war.PushA + war.PushB + 1e-12), war.Score, 1e-12);
    }

    [Fact]
    public void E2_A側の崩壊はB側の勝ちで講和する()
    {
        var (sim, war, fr, uk) = Board(1, 3 * Big, 2 * Big, ukCollapses: false);
        Step(sim);
        NotWeary(uk);
        double want = -1.5 * war.PushB / (war.PushA + war.PushB + 1e-12);   // 仏が崩壊＝勝ち手は英（B）
        Near(-0.6, want, 1e-6);
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        var rec = sim.Diplomacy.EndedWars[^1];
        Assert.Equal(fr.Id, rec.AId);
        Near(want, rec.Score, 1e-12);
        Assert.Equal(WarVerdict.BWon, rec.Verdict);
    }

    [Fact]
    public void E3_届きが小さい崩壊はその月に白紙で講和する()
    {
        var (sim, war, fr, _) = Board(1, 1 * Big, 9 * Big);
        Step(sim);
        NotWeary(fr);
        double want = 1.5 * war.PushA / (war.PushA + war.PushB + 1e-12);
        Near(0.15, want, 1e-6);
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        var rec = sim.Diplomacy.EndedWars[^1];
        Assert.Equal(fr.Id, rec.AId);
        Near(want, rec.Score, 1e-12);
        Assert.Equal(WarVerdict.Blank, rec.Verdict);   // |点|＜白紙の線 0.25
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void E4_接触なしの崩壊は旗NoContactCollapseBlankに依らず白紙で終わる(double noContactFlag)
    {
        var (sim, war, fr, uk) = Board(1, 0, 0, ukCollapses: false);
        sim.Coef.NoContactCollapseBlank = noContactFlag;
        fr.Nation!.MilitaryReadiness = 0; uk.Nation!.MilitaryReadiness = 0;   // 押し＝0
        Step(sim);
        NotWeary(uk);
        Assert.True(war.PushA + war.PushB == 0, $"前提が崩れた：押しが立った（{war.PushA:G6}/{war.PushB:G6}）");
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        var rec = sim.Diplomacy.EndedWars[^1];
        Assert.Equal(fr.Id, rec.AId);
        Assert.Equal(0.0, rec.Score);
        Assert.Equal(WarVerdict.Blank, rec.Verdict);
    }

    [Fact]
    public void E5_累計の押しが1e_12以下の崩壊の戦争は点が白紙でなくても矯正講和の群に入らない()
    {
        // 英が 2 本の崩壊の戦争の負け手。1 本目（仏×英）は累計の押しが仏 9e-13・英 0（和≤1e-12＝接触なし）で、上書きの点は 1.5×9e-13÷(1.9e-12)≈0.71（白紙でない）。
        // 2 本目（英×西）は西が押す決定的。1 本目は接触なしとして単独で講和する＝仏は自分の点で賠償を受け取る（群に入ると押しの比 ≈1e-24 で 0 に近い）。
        var sim = Make(1, "フランス", "イギリス", "スペイン");
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!; var es = sim.Nations[2].World.SelfPower!;
        uk.WarExhaustion = 1.0;
        fr.Nation!.MilitaryReadiness = 0; uk.Nation!.MilitaryReadiness = 0;   // 1 本目の月の押し＝0（2 本目は西だけが押す）
        uk.Nation.FiscalFundingRatio = new Share(0.8);
        var w1 = new War { A = fr, B = uk, PushA = 9e-13, PushB = 0 };
        var w2 = new War { A = uk, B = es, PushA = 1, PushB = 1e12 };
        sim.Diplomacy.Wars.Add(w1); sim.Diplomacy.Wars.Add(w2);
        double f0 = Led(fr), e0 = Led(es);
        Step(sim);
        NotWeary(fr); NotWeary(es);
        Assert.True(w1.PushA + w1.PushB <= 1e-12, $"前提が崩れた：1 本目に押しが立った（{w1.PushA:G6}/{w1.PushB:G6}）");
        double want1 = 1.5 * 9e-13 / (9e-13 + 0 + 1e-12);
        Near(want1, w1.Score, 1e-9);
        Assert.True(w1.Score >= 0.25, $"前提が崩れた：1 本目の点が白紙（{w1.Score:G6}）");
        Assert.True(w2.Score <= -1.0, $"前提が崩れた：2 本目が決定的でない（{w2.Score:G6}）");
        Assert.Empty(sim.Diplomacy.Wars);
        double frGain = Led(fr) - f0, esGain = Led(es) - e0;
        Assert.True(esGain > 0, $"前提が崩れた：西が賠償を受け取っていない（{esGain:G6}）");
        Assert.True(frGain > 1e-6 * esGain, $"接触なしの 1 本目が群に入った（仏の受け取り {frGain:G6}・西 {esGain:G6}）");
    }

    [Fact]
    public void E6_両側の崩壊の戦争の負け手は前走査と歩で一致し同じ負け手の群に入る()
    {
        // 1 本目（英×仏）は両国の厭戦 1.0 で並ぶ＝負け手は塹壕の後の月の押しが小さい側。英の即応度を下げて英の押しを小さくする＝英が負ける。
        // 累計の押しは 1 対 1＝届き 0.5＝点 −0.75（両側の崩壊は旧の規則でも疲れ果ての項で同じ月に終わる＝この試験は旗の門ではなく、前走査と歩の負け手の一致の番人）。2 本目（英×西）は英が崩壊・西が押す決定的。英は 2 本とも負け、賠償は 1 回分を押しの比で配る。
        var sim = Make(1, "フランス", "イギリス", "スペイン");
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!; var es = sim.Nations[2].World.SelfPower!;
        fr.WarExhaustion = 1.0; uk.WarExhaustion = 1.0;
        uk.Nation!.MilitaryReadiness *= 0.1;
        uk.Nation.FiscalFundingRatio = new Share(0.8);
        var w1 = new War { A = uk, B = fr, PushA = Big, PushB = Big };
        var w2 = new War { A = uk, B = es, PushA = 1, PushB = 1e12 };
        sim.Diplomacy.Wars.Add(w1); sim.Diplomacy.Wars.Add(w2);
        double f0 = Led(fr), e0 = Led(es);
        Step(sim);
        NotWeary(es);
        Assert.True(w1.Score < 0, $"英が 1 本目の負け手になっていない（点 {w1.Score:G6}）");
        Near(-1.5 * w1.PushB / (w1.PushA + w1.PushB + 1e-12), w1.Score, 1e-12);
        Near(-0.75, w1.Score, 1e-6);
        Assert.True(w2.Score <= -1.0, $"前提が崩れた：2 本目が決定的でない（{w2.Score:G6}）");
        Assert.Empty(sim.Diplomacy.Wars);
        double frGain = Led(fr) - f0, esGain = Led(es) - e0;
        Assert.True(frGain > 0, $"仏が賠償を受け取っていない（{frGain:G6}）");
        Near(0.2 * uk.Nation.GdpPerMonth.Value * 0.8, frGain + esGain, 1e-9);   // 群で 1 回分（別々なら 2 回分に近い）
    }

    [Fact]
    public void E7_崩壊で終えた講和のお金と州は移るだけ()
    {
        var (sim, war, fr, uk) = Board(1, 2 * Big, 3 * Big);
        uk.Nation!.FiscalFundingRatio = new Share(0.8);
        double m0 = fr.Nation!.TotalMoney.Value + uk.Nation.TotalMoney.Value;
        int r0 = fr.Nation.Regions.Count + uk.Nation.Regions.Count;
        double f0 = Led(fr), u0 = Led(uk);
        Step(sim);
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        double frGain = Led(fr) - f0, ukLoss = u0 - Led(uk);
        Assert.True(frGain > 0, $"仏が賠償を受け取っていない（{frGain:G6}）");
        Near(frGain, ukLoss, 1e-9);
        Near(m0, fr.Nation.TotalMoney.Value + uk.Nation.TotalMoney.Value, 1e-9);
        Assert.Equal(r0, fr.Nation.Regions.Count + uk.Nation.Regions.Count);
    }
}
