using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1642) c193vs 講和で属国にする 3 か所（属国化・保護国・宗主の交代）の受け入れを侵略の屈服と同じ力の比
/// （ColonizeForce(勝者, 相手) ≧ SubmitLine(相手)）へそろえる規則（<c>Diplomacy.VassalAcceptByForce</c>・旗は (1642) の後に焼き込み済み）の機構の番人。
/// 事前登録 measurements/m1642_20261205_prereg_vs.txt。盤面は試験の中で置く（軍の量・文化・宗教）。期待値は盤面の桁の開き
/// （敗者の軍 1e6 対 勝者の陸軍力 900 前後＝届かない・敗者の軍 1＝必ず届く）から作り、エンジンの ColonizeForce・SubmitLine を呼ばない
/// （T6 だけは投射の値で盤面の軍の量を置く＝判定の期待はリテラルの比で書く）。
/// (1699) c206fk：旗は焼き込み済み（旧の道の前提の確かめは消した）。受け入れの主張（T1〜T4・T6）は今の盤面で残す。</summary>
public class VassalAcceptByForceTests
{
    const double Strong = 1e6, Weak = 1.0;

    static MultiNationSim Board()
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "プロイセン", "ザクセン" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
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
    static World W(MultiNationSim sim, string name) => P(sim, name).Nation!;
    static void Crush(MultiNationSim sim, string winner, string loser)
        => sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = P(sim, winner), B = P(sim, loser), Score = 1.5 });   // 1.4 以上＝壊滅（属国化の線）

    [Fact]
    public void T1_勝者の届く力を兵が上回る敗者は属国にならず境界の割譲になる()
    {
        var sim = Board();
        P(sim, "スペイン").Military = Strong;
        int regions = W(sim, "スペイン").Regions.Count, frRegions = W(sim, "フランス").Regions.Count;
        Crush(sim, "フランス", "スペイン");
        Assert.Null(sim.Diplomacy.Suzerain(P(sim, "スペイン")));
        Assert.Equal(regions - 1, W(sim, "スペイン").Regions.Count);   // 境界の割譲は残る
        Assert.Equal(frRegions + 1, W(sim, "フランス").Regions.Count);
    }

    [Fact]
    public void T2_兵の弱い敗者は属国になる()
    {
        var sim = Board();
        P(sim, "スペイン").Military = Weak;
        Crush(sim, "フランス", "スペイン");
        Assert.Same(P(sim, "フランス"), sim.Diplomacy.Suzerain(P(sim, "スペイン")));
    }

    [Theory]
    [InlineData(Strong, false)]
    [InlineData(Weak, true)]
    public void T3_1州の国の保護国も同じ力の比(double loserMilitary, bool expectProtectorate)
    {
        var sim = Board();
        P(sim, "ザクセン").Military = loserMilitary;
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
        var sim = Board();
        P(sim, "スペイン").Military = Strong; P(sim, "ザクセン").Military = dependentMilitary;
        sim.Diplomacy.SetDependency(P(sim, "スペイン"), P(sim, "ザクセン"));
        Crush(sim, "フランス", "スペイン");
        Assert.Same(expectTaken ? P(sim, "フランス") : P(sim, "スペイン"), sim.Diplomacy.Suzerain(P(sim, "ザクセン")));
    }

    [Fact]
    public void T6_投射が届かない分だけ受け入れが落ちる()
    {
        // 勝者の陸軍力そのものは屈服線を越えるが、投射を掛けると越えない盤面（投射 p＜0.9 の組で、屈服線を 陸軍力×(1+p)/2 に置く）。
        var sim = Board();
        var fr = P(sim, "フランス"); var es = P(sim, "スペイン");
        double p = sim.Diplomacy.Projection(fr, es, sim.Coef);
        Assert.True(p < 0.9, $"前提が崩れた：仏→西の投射 {p}");
        double garrison = sim.Coef.InternalGarrisonPerPop * es.Nation!.TotalPopulation / sim.Coef.SoldiersPerMilitary;   // (2193) 屈服線＝比×抵抗（軍＋住民を抑える兵）＝陸軍力×(1+p)/2
        es.Military = fr.LandPower * (1 + p) / 2 / sim.Coef.ColonizeSubmitRatio - garrison;
        Assert.True(es.Military > 0, $"前提が崩れた：敵の軍 {es.Military}");
        Crush(sim, "フランス", "スペイン");
        Assert.Null(sim.Diplomacy.Suzerain(es));
    }
}
