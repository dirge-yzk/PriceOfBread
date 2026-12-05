using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1646) c194va 屈服線が国の標的の強さを兵の頭数（兵 K÷SoldiersPerMilitary）で読む旗 <see cref="Coefficients.SubmitLineReadsSoldiers"/> の機構の番人。
/// 事前登録 measurements/m1646_20261205_prereg_va.txt [§0-6]。根＝総動員で装備の充足が落ちて Military が桁で落ち、小国の届く力でも 3 倍の線を越えて列強が属国になる（§0-3）。
/// 盤面は試験の中で置く（軍の量・兵の頭数・文化・宗教）。期待値は盤面の桁の開き（兵 1e5 千＝ゲージ千級 対 勝者の陸軍力 900×投射＝届かない・兵 1 千＝床の線 0.15＝必ず届く）から作り、
/// エンジンの SubmitLine・ColonizeForce を呼ばない。旗は既定の値を読む（既定 0 の木では S1・S3 の兵の多い側・S4・S5 が赤＝旗 0 で赤）。前提の確かめは旗 0 を明示した盤面で旧の道を通す。</summary>
public class SubmitLineReadsSoldiersTests
{
    const double ManySoldiersK = 1e5, FewSoldiersK = 1.0, CollapsedMilitary = 1.0;

    static MultiNationSim Board(double? flag)
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "プロイセン", "ザクセン" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        if (flag is { } f)
        {
            sim.Coef.SubmitLineReadsSoldiers = f;
            foreach (var n in sim.Nations) n.World.Coef.SubmitLineReadsSoldiers = f;
        }
        foreach (var n in sim.Nations)
        {
            var p = n.World.SelfPower!;
            p._fleetDriven = false; p.Military = 1000; p.NavalShare = new Share(0.1); p.NavySkillMul = 1.0; p.ArmySkillMul = 1.0;
        }
        foreach (var p in sim.Diplomacy.Powers) if (p.Nation is null) p.Military = 0;
        // 統治コスト：仏と西は文化の群が違い宗教が同じ（属国化の席）・普とザクセンは同文化同宗教（ザクセンは 1 州＝保護国の席）
        P(sim, "フランス").Culture = "フランス"; P(sim, "スペイン").Culture = "トルコ";
        P(sim, "プロイセン").Culture = "ドイツ"; P(sim, "ザクセン").Culture = "ドイツ";
        foreach (var n in sim.Nations) n.World.SelfPower!.Religion = "カトリック";
        return sim;
    }

    static Power P(MultiNationSim sim, string name) => sim.Nations.First(n => n.World.SelfPower!.Name == name).World.SelfPower!;

    /// <summary>標的の強さを置く：Military（総動員で落ちた値）と兵の頭数（兵の POP の和＝最初の兵の POP に全てを置き、他の兵の POP は 0）。</summary>
    static void Army(MultiNationSim sim, string name, double military, double soldiersK)
    {
        var p = P(sim, name); p.Military = military;
        bool first = true;
        foreach (var pop in p.Nation!.AllPops())
            if (pop.IsSoldier) { pop.Size = first ? soldiersK : 0; first = false; }
        Assert.False(first, $"前提が崩れた：{name} に兵の POP が無い");
        double sum = 0; foreach (var pop in p.Nation!.AllPops()) if (pop.IsSoldier) sum += pop.Size;
        Assert.Equal(soldiersK, sum);
    }

    static void Crush(MultiNationSim sim, string winner, string loser, Diplomacy.CollapseGroup? cg = null)
        => sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = P(sim, winner), B = P(sim, loser), Score = 1.5 }, cg);   // 1.4 以上＝壊滅（属国化の線）

    static Diplomacy.CollapseGroup Group() => new() { Sa = 1.0, AbsMax = 1.5, CedeLeft = 1 };

    [Fact]
    public void S1_崩壊の群で兵の多い敗者はMilitaryが落ちていても属国にならない()
    {
        // 前提：旗 0（旧の道）では同じ盤面で属国になる（落ちた Military 1 の線 3 を勝者の陸軍力 900 が越える）
        var old = Board(0);
        Army(old, "スペイン", CollapsedMilitary, ManySoldiersK);
        Crush(old, "フランス", "スペイン", Group());
        Assert.Same(P(old, "フランス"), old.Diplomacy.Suzerain(P(old, "スペイン")));

        var sim = Board(null);
        Army(sim, "スペイン", CollapsedMilitary, ManySoldiersK);
        int regions = P(sim, "スペイン").Nation!.Regions.Count;
        Crush(sim, "フランス", "スペイン", Group());
        Assert.Null(sim.Diplomacy.Suzerain(P(sim, "スペイン")));
        Assert.True(P(sim, "スペイン").Nation!.Regions.Count < regions, "境界の割譲は残る（属国の線だけが落ちる）");
    }

    [Fact]
    public void S2_兵の弱い敗者は属国になる()
    {
        var sim = Board(null);
        Army(sim, "スペイン", CollapsedMilitary, FewSoldiersK);
        Crush(sim, "フランス", "スペイン", Group());
        Assert.Same(P(sim, "フランス"), sim.Diplomacy.Suzerain(P(sim, "スペイン")));
    }

    [Theory]
    [InlineData(ManySoldiersK, false)]
    [InlineData(FewSoldiersK, true)]
    public void S3_屈服の道も兵の頭数を読む(double soldiersK, bool expectSubmit)
    {
        // 前提：旗 0 では兵の量によらず屈服する（Military 1 の線 3 を勝者の陸軍力が越える）
        var old = Board(0);
        Army(old, "ザクセン", CollapsedMilitary, soldiersK);
        Assert.True(old.Diplomacy.Subjugate(P(old, "プロイセン"), P(old, "ザクセン"), old.Coef));

        var sim = Board(null);
        Army(sim, "ザクセン", CollapsedMilitary, soldiersK);
        bool ret = sim.Diplomacy.Subjugate(P(sim, "プロイセン"), P(sim, "ザクセン"), sim.Coef);
        Assert.Equal(expectSubmit, ret);
        Assert.Equal(expectSubmit, sim.Diplomacy.Suzerain(P(sim, "ザクセン")) == P(sim, "プロイセン"));
        Assert.Equal(!expectSubmit, sim.Diplomacy.IsAtWar(P(sim, "プロイセン"), P(sim, "ザクセン")));   // 拒否は戦争（別の述語から作った期待）
    }

    [Theory]
    [InlineData(ManySoldiersK, false)]
    [InlineData(FewSoldiersK, true)]
    public void S4_宗主の交代は取る属国の兵の頭数を読む(double dependentSoldiersK, bool expectTaken)
    {
        // 盤面：西の属国ザクセン。西は兵も Military も強い（どちらの旗でも西そのものは属国にならない）。仏が西を壊滅させる。
        var old = Board(0);
        Army(old, "スペイン", 1e6, ManySoldiersK); Army(old, "ザクセン", CollapsedMilitary, dependentSoldiersK);
        old.Diplomacy.SetDependency(P(old, "スペイン"), P(old, "ザクセン"));
        Crush(old, "フランス", "スペイン");
        Assert.Same(P(old, "フランス"), old.Diplomacy.Suzerain(P(old, "ザクセン")));   // 前提：旧の道では兵の量によらず宗主が替わる

        var sim = Board(null);
        Army(sim, "スペイン", 1e6, ManySoldiersK); Army(sim, "ザクセン", CollapsedMilitary, dependentSoldiersK);
        sim.Diplomacy.SetDependency(P(sim, "スペイン"), P(sim, "ザクセン"));
        Crush(sim, "フランス", "スペイン");
        Assert.Null(sim.Diplomacy.Suzerain(P(sim, "スペイン")));
        Assert.Same(expectTaken ? P(sim, "フランス") : P(sim, "スペイン"), sim.Diplomacy.Suzerain(P(sim, "ザクセン")));
    }

    [Fact]
    public void S5_1州の国の保護国も兵の頭数を読む()
    {
        var old = Board(0);
        Army(old, "ザクセン", CollapsedMilitary, ManySoldiersK);
        Assert.Single(old.Nations.First(n => n.World.SelfPower!.Name == "ザクセン").World.Regions);
        Crush(old, "プロイセン", "ザクセン");
        Assert.Same(P(old, "プロイセン"), old.Diplomacy.Suzerain(P(old, "ザクセン")));   // 前提：旧の道では保護国になる

        var sim = Board(null);
        Army(sim, "ザクセン", CollapsedMilitary, ManySoldiersK);
        Crush(sim, "プロイセン", "ザクセン");
        Assert.Null(sim.Diplomacy.Suzerain(P(sim, "ザクセン")));
        Assert.Single(P(sim, "ザクセン").Nation!.Regions);   // 最後の 1 州は残る
    }

    [Theory]
    [InlineData(1e6, false)]
    [InlineData(0.0, true)]
    public void S6_抽象標的はMilitaryを読む(double abstractMilitary, bool expectSubmit)
    {
        var sim = Board(null);
        var t = sim.Diplomacy.Powers.First(p => p.Nation is null);
        t.Military = abstractMilitary;
        Assert.Equal(expectSubmit, sim.Diplomacy.Subjugate(P(sim, "フランス"), t, sim.Coef));
    }
}
