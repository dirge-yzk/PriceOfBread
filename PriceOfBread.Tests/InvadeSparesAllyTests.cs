using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1701) c207ca 侵略の門（World.CanInvade）は同盟を結んでいる相手を通さない（旗 <see cref="Coefficients.InvadeSparesAlly"/>・理由〈同盟国〉）。
/// 事前登録 measurements/m1701_20261208_prereg_ca.txt [4] の A1〜A7。盤面は試験の中で置く（同盟は本体の締結が条件の枝だけ＝私有の同盟の表へ反射で置く・WarThemeTests と同じ作法）。
/// 期待は盤面に置いた同盟の有無と旗から手で書き、門の式を期待の側で写さない。旗は各試験が sim.Coef と全ての国の World.Coef の両方へ置く（World.Coef は国ごと）。</summary>
[Collection("Instruments")]
public class InvadeSparesAllyTests
{
    private static void SetFlag(MultiNationSim sim, double f)
    {
        sim.Coef.InvadeSparesAlly = f;
        foreach (var n in sim.Nations) n.World.Coef.InvadeSparesAlly = f;
    }

    private static void Ally(Diplomacy d, Power a, Power b)
    {
        var set = (HashSet<long>)typeof(Diplomacy).GetField("_alliance", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(d)!;
        set.Add((long)typeof(Diplomacy).GetMethod("Key", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [a, b])!);
    }

    /// <summary>英・仏・スウェーデン（実在の弱小国）の盤面。攻め手（英と仏）に余剰戦力・兵・物資を置き、同盟が無ければどちらも門を通る形にする。</summary>
    private static (MultiNationSim sim, World uk, World fr, Power swe) Board(double flag)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("スウェーデン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        SetFlag(sim, flag);
        var swe = sim.Diplomacy.Powers.Find(p => p.Name == "スウェーデン")!;
        Assert.True(swe.Nation is not null && sim.Diplomacy.RankOf(swe) == PowerRank.Minor, "前提が崩れた：標的が実在の弱小国でない");
        swe.Military = 100;
        foreach (var w in new[] { sim.Nations[0].World, sim.Nations[1].World })
        {
            w.ExpansionWill = 1e12; w.FiscalFundingRatio = new Share(1.0);
            w.SelfPower!.Military = 1e9;
            foreach (int g in new[] { Catalog.SailingShipId, Catalog.SteamshipId, Catalog.CannedFoodId, Catalog.QuinineId }) w.Region.Markets[g].Stock = 1e6;
        }
        Assert.False(sim.Diplomacy.HasAlliance(sim.Nations[0].World.SelfPower!, swe), "前提が崩れた：盤面に同盟が既にある");
        return (sim, sim.Nations[0].World, sim.Nations[1].World, swe);
    }

    [Fact]
    public void A1_同盟を結んでいる弱小国には門が閉じ理由は同盟国_旗0では開く()
    {
        var (sim, uk, _, swe) = Board(1);
        Ally(sim.Diplomacy, uk.SelfPower!, swe);
        Assert.False(uk.CanInvade(swe, out string why));
        Assert.Equal("同盟国", why);
        double will0 = uk.ExpansionWill;
        Assert.False(uk.Invade(swe));   // 実行の動詞も同じ門を読む＝何も動かない
        Assert.Equal(will0, uk.ExpansionWill);
        Assert.False(sim.Diplomacy.IsAtWar(uk.SelfPower!, swe));
        Assert.Null(sim.Diplomacy.Suzerain(swe));

        SetFlag(sim, 0);   // 旧の門＝同盟を見ない
        Assert.True(uk.CanInvade(swe, out string why0), why0);
    }

    [Fact]
    public void A2_同盟の無い弱小国には今のまま門が開く()
    {
        var (sim, uk, fr, swe) = Board(1);
        Assert.True(uk.CanInvade(swe, out string why), why);
        Ally(sim.Diplomacy, fr.SelfPower!, swe);   // 第三国（仏）とスウェーデンの同盟は英の門に関わらない
        Assert.True(uk.CanInvade(swe, out why), why);
        Assert.False(fr.CanInvade(swe, out string whyFr));
        Assert.Equal("同盟国", whyFr);
    }

    [Fact]
    public void A3_プレイヤーの国とAIの国が同じ答えを返す()
    {
        var (sim, uk, fr, swe) = Board(1);
        uk.SelfPower!.IsPlayer = true; fr.SelfPower!.IsPlayer = false;
        Ally(sim.Diplomacy, uk.SelfPower!, swe); Ally(sim.Diplomacy, fr.SelfPower!, swe);
        bool okP = uk.CanInvade(swe, out string whyP), okA = fr.CanInvade(swe, out string whyA);
        Assert.False(okP); Assert.False(okA);
        Assert.Equal("同盟国", whyP); Assert.Equal(whyP, whyA);
        uk.SelfPower!.IsPlayer = false; fr.SelfPower!.IsPlayer = true;   // 役を入れ替えても答えは同じ
        Assert.False(uk.CanInvade(swe, out whyP)); Assert.False(fr.CanInvade(swe, out whyA));
        Assert.Equal(whyP, whyA);
    }

    /// <summary>AI の標的選び（Diplomacy.TryAiSubjugate）を 1 回通し、侵略された標的（従属したか・交戦に入ったか・植民地を取られた標的）を返す。</summary>
    private static List<Power> Pick(double flag, bool ally)
    {
        var (sim, uk, _, swe) = Board(flag);
        var d = sim.Diplomacy; var me = uk.SelfPower!;
        me.IsPlayer = false;
        // 標的の候補を 2 つに絞る：スウェーデン（兵 1）と、届く（投射が AI の床 AiColonizeMinProjection 以上の）抽象の弱小の標的 1 つ（兵 1000）。他の全ての力は兵を桁で上げて〈兵力が不足〉で落とす。
        var other = d.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0 && d.RankOf(p) == PowerRank.Minor && d.Suzerain(p) is null
                                        && d.Projection(me, p, sim.Coef) >= Diplomacy.AiColonizeMinProjection);
        foreach (var p in d.Powers) if (p != me && p != swe && p != other) p.Military = 1e15;
        swe.Military = 1; other.Military = 1000;
        if (ally) Ally(d, me, swe);
        var cols = d.Powers.ToDictionary(p => p, p => p.ColonyList.Count);
        typeof(Diplomacy).GetMethod("TryAiSubjugate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(d, [me, sim.Coef]);
        return cols.Keys.Where(p => p != me && (d.Suzerain(p) == me || d.IsAtWar(me, p) || p.ColonyList.Count != cols[p])).ToList();
    }

    [Fact]
    public void A4_AIは同盟の相手を標的に選ばず同盟の無い次の候補を選ぶ()
    {
        var free = Pick(1, ally: false);
        Assert.Single(free);
        Assert.Equal("スウェーデン", free[0].Name);   // 前提＝同盟が無ければスウェーデンが最も魅力のある標的
        var allied = Pick(1, ally: true);
        Assert.Single(allied);
        Assert.NotEqual("スウェーデン", allied[0].Name);   // 同盟の相手は飛ばし、次の候補（抽象の標的）を選ぶ
        Assert.Null(allied[0].Nation);
        var old = Pick(0, ally: true);   // 旧の門＝同盟の相手でも選ぶ
        Assert.Single(old);
        Assert.Equal("スウェーデン", old[0].Name);
    }

    [Fact]
    public void A5_影の評価は同じ盤面で本物の門と同じ番号と名を返す()
    {
        var (sim, uk, _, swe) = Board(1);
        var d = sim.Diplomacy; var me = uk.SelfPower!;
        Ally(d, me, swe);
        Assert.False(uk.CanInvade(swe, out string why));
        int gate = Instruments.WarShadowGate(uk, d, sim.Coef, me, swe);
        Assert.Equal(why, Instruments.WarShadowReasons[gate]);
        Assert.Equal("ally", Instruments.WarShadowGates[gate]);
        Assert.Equal(0, Instruments.WarShadowGate(uk, d, sim.Coef, me, swe, skipAlly: true));   // 同盟の門を飛ばすと全て通る（旧の規則なら通った）
        int rIdx = Array.IndexOf(Instruments.WarReasons, why);
        Assert.Equal("ally", Instruments.WarReasonCols[rIdx]);   // 理由の列の名も同じ添字
        SetFlag(sim, 0);
        Assert.True(uk.CanInvade(swe, out string why0), why0);
        Assert.Equal(0, Instruments.WarShadowGate(uk, d, sim.Coef, me, swe));
    }

    [Fact]
    public void A6_旗の既定は1() => Assert.Equal(1.0, new Coefficients().InvadeSparesAlly);

    /// <summary>計器（warentry_s の r_ally・allyOldOk・allyInvades・allySubmits）：旗 1 の盤面で同盟の標的を評価すると r_ally と allyOldOk が 1、
    /// 旗 0 の盤面で同盟の標的を侵略すると allyInvades が 1（屈服なら allySubmits も 1）。期待は盤面に置いた回数から手で書く。</summary>
    [Fact]
    public void A7_計器は同盟の標的の評価と侵略を数える()
    {
        bool saved = Instruments.On;
        var dir = Path.Combine(Path.GetTempPath(), "pob_ca_a7_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        Instruments.Configure(dir, null);
        try
        {
            var (s1, uk1, _, swe1) = Board(1);
            Instruments.Phase(s1, 1UL, "open");
            Ally(s1.Diplomacy, uk1.SelfPower!, swe1);
            bool ok1 = uk1.CanInvade(swe1, out string r1);
            Instruments.WarEval(s1.Diplomacy, s1.Coef, uk1.SelfPower!, swe1, r1);
            Assert.False(ok1);
            Instruments.Quarter(s1, 1UL, 0);
            Instruments.Close(s1);

            var (s0, uk0, _, swe0) = Board(0);
            Instruments.Phase(s0, 2UL, "open");
            Ally(s0.Diplomacy, uk0.SelfPower!, swe0);
            Assert.True(uk0.Invade(swe0));
            bool submitted = s0.Diplomacy.Suzerain(swe0) == uk0.SelfPower;
            Instruments.Quarter(s0, 2UL, 0);
            Instruments.Close(s0);

            Dictionary<string, string> Row(string file, string nation)
            {
                var lines = File.ReadAllLines(Path.Combine(dir, file));
                var h = lines[0].Split('\t');
                var row = lines.Skip(1).Select(l => l.Split('\t')).First(f => f[Array.IndexOf(h, "nation")] == nation);
                return h.Zip(row).ToDictionary(x => x.First, x => x.Second);
            }
            var a = Row("warentry_s1.tsv", uk1.SelfPower!.Name);
            Assert.Equal("1", a["r_ally"]);
            Assert.Equal("1", a["allyOldOk"]);
            Assert.Equal("0", a["allyInvades"]);
            var b = Row("warentry_s2.tsv", uk0.SelfPower!.Name);
            Assert.Equal("0", b["r_ally"]);
            Assert.Equal("1", b["allyInvades"]);
            Assert.Equal(submitted ? "1" : "0", b["allySubmits"]);
        }
        finally { Instruments.On = saved; }
    }
}
