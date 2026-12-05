using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1642) c193vs 講和で属国にする 3 か所（属国化・保護国・宗主の交代）の受け入れを侵略の屈服と同じ力の比
/// （ColonizeForce(勝者, 相手) ≧ SubmitLine(相手)）へそろえる旗 <see cref="Coefficients.VassalAcceptByForce"/> の機構の番人。
/// 事前登録 measurements/m1642_20261205_prereg_vs.txt。盤面は試験の中で置く（軍の量・文化・宗教）。期待値は盤面の桁の開き
/// （敗者の軍 1e6 対 勝者の陸軍力 900 前後＝届かない・敗者の軍 1＝必ず届く）から作り、エンジンの ColonizeForce・SubmitLine を呼ばない
/// （T6 だけは投射の値で盤面の軍の量を置く＝判定の期待はリテラルの比で書く）。
/// 旗は既定の値を読む（既定 0 の木では T1・T3・T4・T6 が赤＝旗 0 で赤）。前提の確かめは旗 0 を明示した盤面で旧の道を通す。</summary>
public class VassalAcceptByForceTests
{
    const double Strong = 1e6, Weak = 1.0;

    static MultiNationSim Board(double? flag)
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "プロイセン", "ザクセン" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        if (flag is { } f)
        {
            sim.Coef.VassalAcceptByForce = f;
            foreach (var n in sim.Nations) n.World.Coef.VassalAcceptByForce = f;
        }
        foreach (var n in sim.Nations)
        {
            var p = n.World.SelfPower!;
            p._fleetDriven = false; p.Military = 1000; p.NavalShare = new Share(0.1); p.NavySkillMul = 1.0; p.ArmySkillMul = 1.0;
        }
        foreach (var p in sim.Diplomacy.Powers) if (p.Nation is null) p.Military = 0;
        // 統治コスト：仏と西は文化の群が違い宗教が同じ（0.5×1＋0.5×0＝0.5 ≧ 0.4＝属国化の席）・普とザクセンは同文化同宗教（0＝保護国の席）
        P(sim, "フランス").Culture = "フランス"; P(sim, "スペイン").Culture = "トルコ";
        P(sim, "プロイセン").Culture = "ドイツ"; P(sim, "ザクセン").Culture = "ドイツ";
        foreach (var n in sim.Nations) n.World.SelfPower!.Religion = "カトリック";
        return sim;
    }

    static Power P(MultiNationSim sim, string name) => sim.Nations.First(n => n.World.SelfPower!.Name == name).World.SelfPower!;

    /// <summary>(1646) c194va ㉜ の書き換え（事前登録 measurements/m1646_20261205_prereg_va.txt [§0-11]）：相手の強さを Military と兵の頭数（兵 K＝強さ×SoldiersPerMilitary）の両方で置く
    /// ＝屈服線が Military を読む旗 SubmitLineReadsSoldiers 0 でも兵の頭数を読む 1 でも同じ強さ（守っていた性質＝強い相手は属国にならない・弱い相手はなる・投射の分だけ落ちる、は残す）。</summary>
    static void Strength(MultiNationSim sim, string name, double gauge)
    {
        var p = P(sim, name); p.Military = gauge;
        bool first = true;
        foreach (var pop in p.Nation!.AllPops())
            if (pop.IsSoldier) { pop.Size = first ? gauge * sim.Coef.SoldiersPerMilitary : 0; first = false; }
        Assert.False(first, $"前提が崩れた：{name} に兵の POP が無い");
    }
    static World W(MultiNationSim sim, string name) => P(sim, name).Nation!;
    static void Crush(MultiNationSim sim, string winner, string loser)
        => sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = P(sim, winner), B = P(sim, loser), Score = 1.5 });   // 1.4 以上＝壊滅（属国化の線）

    [Fact]
    public void T1_勝者の届く力を兵が上回る敗者は属国にならず境界の割譲になる()
    {
        // 前提：旗 0（旧の道）では同じ盤面で属国になり、1 州を割譲する（属国化の席に届いている）
        var old = Board(0);
        Strength(old, "スペイン", Strong);
        int oldRegions = W(old, "スペイン").Regions.Count;
        Crush(old, "フランス", "スペイン");
        Assert.Same(P(old, "フランス"), old.Diplomacy.Suzerain(P(old, "スペイン")));
        Assert.Equal(oldRegions - 1, W(old, "スペイン").Regions.Count);

        var sim = Board(null);
        Strength(sim, "スペイン", Strong);
        int regions = W(sim, "スペイン").Regions.Count, frRegions = W(sim, "フランス").Regions.Count;
        Crush(sim, "フランス", "スペイン");
        Assert.Null(sim.Diplomacy.Suzerain(P(sim, "スペイン")));
        Assert.Equal(regions - 1, W(sim, "スペイン").Regions.Count);   // 境界の割譲は残る
        Assert.Equal(frRegions + 1, W(sim, "フランス").Regions.Count);
    }

    [Fact]
    public void T2_兵の弱い敗者は属国になる()
    {
        var sim = Board(null);
        Strength(sim, "スペイン", Weak);
        Crush(sim, "フランス", "スペイン");
        Assert.Same(P(sim, "フランス"), sim.Diplomacy.Suzerain(P(sim, "スペイン")));
    }

    [Theory]
    [InlineData(Strong, false)]
    [InlineData(Weak, true)]
    public void T3_1州の国の保護国も同じ力の比(double loserMilitary, bool expectProtectorate)
    {
        // 前提：旗 0 では兵の量によらず保護国になる（保護国の席に届いている）
        var old = Board(0);
        Strength(old, "ザクセン", loserMilitary);
        Assert.Single(W(old, "ザクセン").Regions);
        Crush(old, "プロイセン", "ザクセン");
        Assert.Same(P(old, "プロイセン"), old.Diplomacy.Suzerain(P(old, "ザクセン")));

        var sim = Board(null);
        Strength(sim, "ザクセン", loserMilitary);
        Crush(sim, "プロイセン", "ザクセン");
        if (expectProtectorate) Assert.Same(P(sim, "プロイセン"), sim.Diplomacy.Suzerain(P(sim, "ザクセン")));
        else Assert.Null(sim.Diplomacy.Suzerain(P(sim, "ザクセン")));
        Assert.Single(W(sim, "ザクセン").Regions);   // 最後の 1 州は残る
    }

    [Theory]
    [InlineData(Strong, false)]
    [InlineData(Weak, true)]
    public void T4_宗主の交代も同じ力の比(double dependentMilitary, bool expectTaken)
    {
        // 盤面：西の属国ザクセン。西は強い（旗 1 では西そのものは属国にならない）。仏が西を壊滅させる。
        var old = Board(0);
        Strength(old, "スペイン", Strong); Strength(old, "ザクセン", dependentMilitary);
        old.Diplomacy.SetDependency(P(old, "スペイン"), P(old, "ザクセン"));
        Crush(old, "フランス", "スペイン");
        Assert.Same(P(old, "フランス"), old.Diplomacy.Suzerain(P(old, "ザクセン")));   // 前提：旧の道では兵の量によらず宗主が替わる

        var sim = Board(null);
        Strength(sim, "スペイン", Strong); Strength(sim, "ザクセン", dependentMilitary);
        sim.Diplomacy.SetDependency(P(sim, "スペイン"), P(sim, "ザクセン"));
        Crush(sim, "フランス", "スペイン");
        Assert.Same(expectTaken ? P(sim, "フランス") : P(sim, "スペイン"), sim.Diplomacy.Suzerain(P(sim, "ザクセン")));
    }

    [Fact]
    public void T6_投射が届かない分だけ受け入れが落ちる()
    {
        // 勝者の陸軍力そのものは屈服線を越えるが、投射を掛けると越えない盤面（投射 p＜0.9 の組で、屈服線を 陸軍力×(1+p)/2 に置く）。
        var sim = Board(null);
        var fr = P(sim, "フランス"); var es = P(sim, "スペイン");
        double p = Math.Max(0.05, sim.Diplomacy.Projection(fr, es, sim.Coef));
        Assert.True(p < 0.9, $"前提が崩れた：仏→西の投射 {p}");
        Strength(sim, "スペイン", fr.LandPower * (1 + p) / 2 / sim.Coef.ColonizeSubmitRatio);   // 屈服線＝比×敵の軍＝陸軍力×(1+p)/2
        Assert.True(es.Military > sim.Coef.ColonizeSubmitFloorMilitary);
        Crush(sim, "フランス", "スペイン");
        Assert.Null(sim.Diplomacy.Suzerain(es));
    }
}
