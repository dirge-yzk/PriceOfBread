using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>参戦要請の並び（重なる要請・連鎖の段数・同盟の破棄）と、終戦と国の消滅の後始末（首都の印・親が消えた内戦）、発見の見え方のセーブの番人。
/// 稀な枝＝盤面へ直に置き、決着の 1 段だけを踏む（WarThemeTests の戦後処理の番人と同じ流儀）。</summary>
public class WarAftermathTests
{
    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    private static MultiNationSim Board(params string[] names)
        => new(names.Select(OpeningFixture.Named).ToArray(), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    private static void Ally(Diplomacy d, Power a, Power b)
        => ((HashSet<long>)typeof(Diplomacy).GetField("_alliance", NP)!.GetValue(d)!).Add((long)typeof(Diplomacy).GetMethod("Key", NP)!.Invoke(null, [a, b])!);

    private static Coefficients OpenChain() => new()
    {
        DefendProjectionMin = 0, AllyJoinTension = 1,
        AllyJoinFoodMin = double.NegativeInfinity, AllyJoinFundingMin = new Share(double.NegativeInfinity), AllyJoinLegitimacyMin = double.NegativeInfinity,
    };

    private static Power P(MultiNationSim sim, int i) => sim.Nations[i].World.SelfPower!;

    // ⚠国の対象グラフを Assert の表示に渡さない（表示の再帰でテストホストが落ちる）＝国は Id に直して比べる
    private static (int Caller, int Enemy, int Depth)[] Calls(Power p) => (p.PendingCallsToArms ?? []).Select(x => (x.Caller.Id, x.Enemy.Id, x.Depth)).ToArray();

    [Fact]
    public void 返事を待つ間に来た参戦要請も来た順に届く()
    {
        var sim = Board("フランス", "イギリス", "スペイン", "ロシア", "プロイセン");
        sim.StepQuarter();
        var dip = sim.Diplomacy; var c = OpenChain();
        var fr = P(sim, 0); var me = P(sim, 1); var es = P(sim, 2); var ru = P(sim, 3); var pr = P(sim, 4);
        me.IsPlayer = true; me.Military = 1e9;
        Ally(dip, me, fr); Ally(dip, me, ru);
        dip.SeedTension(me, es, 100); dip.SeedTension(me, pr, 100);

        Assert.True(dip.DeclareWar(fr, es, c));
        Assert.True(dip.DeclareWar(ru, pr, c));
        Assert.Equal([(fr.Id, es.Id, 0), (ru.Id, pr.Id, 0)], Calls(me));

        dip.ResolveCallToArms(me, join: false, c);
        Assert.False(dip.IsAtWar(me, es));
        Assert.Equal([(ru.Id, pr.Id, 0)], Calls(me));   // 断っても 2 本目は残る
        dip.ResolveCallToArms(me, join: true, c);
        Assert.True(dip.IsAtWar(me, pr));
        Assert.Null(me.PendingCallsToArms);              // 空＝待ちなし
    }

    [Fact]
    public void 参戦した敵への残りの要請は問わない()
    {
        var sim = Board("フランス", "イギリス", "スペイン", "ロシア");
        sim.StepQuarter();
        var dip = sim.Diplomacy; var c = OpenChain();
        var fr = P(sim, 0); var me = P(sim, 1); var es = P(sim, 2); var ru = P(sim, 3);
        me.IsPlayer = true;
        me.PendingCallsToArms = [(fr, es, 0), (ru, es, 0), (es, ru, 0)];
        dip.ResolveCallToArms(me, join: true, c);
        Assert.True(dip.IsAtWar(me, es));
        Assert.Equal([(es.Id, ru.Id, 0)], Calls(me));   // 別の敵への要請は残る（対照）
    }

    [Fact]
    public void 連鎖の段数は要請に載り_後の段で受ければ先の段へは広がらない()
    {
        // 段数が載る：フランス→（同盟）ロシアが AI で参戦→その同盟のプレイヤーは 2 段目で問われる
        var sim = Board("フランス", "イギリス", "スペイン", "ロシア");
        sim.StepQuarter();
        var c = OpenChain(); var dip = sim.Diplomacy;
        var fr = P(sim, 0); var me = P(sim, 1); var es = P(sim, 2); var ru = P(sim, 3);
        me.IsPlayer = true; me.Military = 1e9; ru.Military = 1e9;
        Ally(dip, fr, ru); Ally(dip, ru, me);
        dip.SeedTension(ru, es, 100); dip.SeedTension(me, es, 100);
        Assert.True(dip.DeclareWar(fr, es, c));
        Assert.True(dip.IsAtWar(ru, es), "前提が崩れた：1 段目の同盟国が参戦していない");
        Assert.Equal([(ru.Id, es.Id, 1)], Calls(me));

        // 受けた後の広がり：最後の段（WarChainMaxDepth）で受ければ自分の同盟国は呼ばれない・1 段目で受ければ呼ばれる（対照）
        bool AllyJoins(int depth)
        {
            var s = Board("フランス", "イギリス", "スペイン", "ロシア");
            s.StepQuarter();
            var d = s.Diplomacy; var k = OpenChain();
            var player = P(s, 1); var ally = P(s, 3); var foe = P(s, 2);
            player.IsPlayer = true; ally.Military = 1e9; foe.Military = 1;
            Ally(d, player, ally); d.SeedTension(ally, foe, 100);
            d.Wars.Add(new War { A = P(s, 0), B = foe });
            player.PendingCallsToArms = [(P(s, 0), foe, depth)];
            d.ResolveCallToArms(player, join: true, k);
            Assert.True(d.IsAtWar(player, foe), "前提が崩れた：プレイヤーが参戦していない");
            return d.IsAtWar(ally, foe);
        }
        Assert.True(AllyJoins(0));
        Assert.False(AllyJoins((int)c.WarChainMaxDepth));
    }

    [Fact]
    public void 同盟が破棄されるとその国からの参戦要請だけが消える()
    {
        var sim = Board("フランス", "イギリス", "スペイン", "ロシア");
        sim.StepQuarter();
        var dip = sim.Diplomacy; var c = new Coefficients();
        var fr = P(sim, 0); var me = P(sim, 1); var es = P(sim, 2); var ru = P(sim, 3);
        me.IsPlayer = true;
        Ally(dip, me, fr); Ally(dip, me, ru);
        dip.SeedTension(me, fr, 100); dip.SeedTension(me, ru, 0);
        me.PendingCallsToArms = [(fr, es, 0), (ru, es, 0)];
        typeof(Diplomacy).GetMethod("BreakStrainedAlliances", NP)!.Invoke(dip, [c]);
        Assert.False(dip.HasAlliance(me, fr)); Assert.True(dip.HasAlliance(me, ru));
        Assert.Equal([(ru.Id, es.Id, 0)], Calls(me));
    }

    [Fact]
    public void 交戦に入った相手の最後通牒は問わない()
    {
        var sim = Board("フランス", "イギリス", "スペイン");
        sim.StepQuarter();
        var dip = sim.Diplomacy; var c = OpenChain();
        var fr = P(sim, 0); var me = P(sim, 1); var es = P(sim, 2);
        me.IsPlayer = true;
        me.PendingWar = es;
        Assert.True(dip.DeclareWar(fr, me, c));
        Assert.True(me.PendingWar == es);       // 別の相手との交戦では残る（対照）
        Assert.True(dip.DeclareWar(es, me, c));
        Assert.True(me.PendingWar is null, "もう戦っている相手の最後通牒が残っている");
    }

    // ---- 終戦と国の消滅の後始末 ----

    private static (MultiNationSim Sim, World Parent, Power Rebel, War War) CivilWarBoard(int region)
    {
        var sim = Board("フランス", "イギリス");
        var fr = sim.Nations[0].World;
        fr.PendingRebelRegions = [fr.Regions[region]]; fr.PendingRebelPolity = Polity.Republic;
        sim.StepQuarter();
        var rebel = sim.Nations[^1].World.SelfPower!;
        var war = sim.Diplomacy.Wars.Find(x => x.CivilWarParent == fr.SelfPower && (x.A == rebel || x.B == rebel));
        Assert.True(war is not null && (fr.SecedingRegion is not null) == (region == 0), "前提が崩れた：内戦か首都の印が立っていない");
        return (sim, fr, rebel, war!);
    }

    private static void EndWar(MultiNationSim sim, War war)
        => typeof(Diplomacy).GetMethod("EndWar", NP)!.Invoke(sim.Diplomacy, [war, sim.Diplomacy.Wars.IndexOf(war), sim.Coef]);

    [Theory]
    [InlineData(false)]   // 内戦の途中で反乱国が第三国に併合された
    [InlineData(true)]    // 決着の後（再併合の予約あり・戦争は閉じた）に第三国が先に併合した＝予約を飛ばす所
    public void 首都が第三国へ渡れば親の首都の印が外れる(bool reserved)
    {
        var (sim, fr, rebel, war) = CivilWarBoard(0);
        var capital = fr.SecedingRegion!; var gb = P(sim, 1);
        if (reserved)
        {
            sim.Diplomacy.PendingReintegrations.Add((fr.SelfPower!, rebel, false, fr.Polity));
            EndWar(sim, war);
            Assert.Same(capital, fr.SecedingRegion);   // 予約が残る間は外さない（再併合が首都を返す時に読む）
        }
        sim.Diplomacy.PendingAnnexations.Add((gb, rebel));
        sim.ReabsorbNations();
        Assert.True(gb.Nation!.Regions.Contains(capital), "前提が崩れた：首都が第三国へ渡っていない");
        Assert.True(fr.SecedingRegion is null, "首都を返す相手が居ないのに印が残っている");
    }

    [Fact]
    public void 別の内戦が続く間は首都の印を外さない()
    {
        var (sim, fr, rebel, war) = CivilWarBoard(0);
        var other = new War { A = fr.SelfPower!, B = P(sim, 1), CivilWarParent = fr.SelfPower };
        sim.Diplomacy.Wars.Add(other);
        EndWar(sim, war);
        Assert.True(fr.SecedingRegion is not null);
        EndWar(sim, other);
        Assert.True(fr.SecedingRegion is null);
    }

    [Theory]
    [InlineData(false)]   // 内戦の途中で親が国ごと消えた（RemovePower の戦争の輪）
    [InlineData(true)]    // 戦争は閉じて再併合の予約だけが残る間に親が消えた（予約を飛ばす所）
    public void 親が国ごと消えれば反乱国の州は完全な領土になる(bool reserved)
    {
        var (sim, fr, rebel, war) = CivilWarBoard(1);
        var gb = P(sim, 1);
        foreach (var r in rebel.Nation!.Regions) { r.Tier = RegionTier.Colonial; r.Dominance = 0.3; }
        if (reserved)
        {
            sim.Diplomacy.PendingReintegrations.Add((fr.SelfPower!, rebel, false, fr.Polity));
            EndWar(sim, war);
        }
        sim.Diplomacy.PendingAnnexations.Add((gb, fr.SelfPower!));
        sim.ReabsorbNations();
        Assert.False(sim.Diplomacy.Powers.Contains(fr.SelfPower!), "前提が崩れた：親が消えていない");
        Assert.True(sim.Nations.Exists(n => n.World.SelfPower == rebel), "前提が崩れた：反乱国が残っていない");
        Assert.All(rebel.Nation!.Regions, r => { Assert.Equal(RegionTier.Core, r.Tier); Assert.Equal(1.0, r.Dominance); });
        Assert.Empty(sim.Diplomacy.PendingReintegrations);
    }

    // 反乱国が親を併合する予約と、その親へ戻る予約の輪＝併合が先に済み、戻る予約は済ませられない。
    [Theory]
    [InlineData(false)]   // 戻る予約は内戦の決着＝独立が確定し、州は完全な領土になる
    [InlineData(true)]    // 戻る予約は残骸の平和的な復帰＝独立は分断の時に確定済み。格と支配度を置き直さない
    public void 親を併合した反乱国は残り独立の確定は内戦の決着の時だけ(bool peaceful)
    {
        var (sim, fr, rebel, war) = CivilWarBoard(1);
        var rw = rebel.Nation!; var land = rw.Regions[0];
        if (peaceful)
        {
            war.Score = 0;
            sim.Diplomacy.ResolvePeace(sim.Coef, war);
            Assert.True(rw.RumpParentName.Length > 0, "前提が崩れた：分断の枝を通っていない");
            sim.Coef.RumpGdpFractionOfParent = double.PositiveInfinity; rw.RumpLowQuarters = 100000;
        }
        else sim.Diplomacy.PendingReintegrations.Add((fr.SelfPower!, rebel, false, fr.Polity));
        EndWar(sim, war);
        land.Tier = RegionTier.Colonial; land.Dominance = 0.3;
        var all = fr.Regions.Concat(rw.Regions).ToHashSet();
        sim.Diplomacy.PendingAnnexations.Add((rebel, fr.SelfPower!));
        sim.ReabsorbNations();
        Assert.False(sim.Diplomacy.Powers.Contains(fr.SelfPower!), "前提が崩れた：親が消えていない");
        Assert.True(all.SetEquals(rw.Regions));
        Assert.Equal("", rw.RumpParentName);
        Assert.Equal(peaceful ? RegionTier.Colonial : RegionTier.Core, land.Tier);
        Assert.Equal(peaceful ? 0.3 : 1.0, land.Dominance);
        Assert.Empty(sim.Diplomacy.PendingReintegrations);
    }

    // 首都を持つ反乱国が別の反乱国を通って親へ戻る鎖。首都を持つ側と親の内戦は、溶ける途中で終わる＝その時に印を外すと首都が戻らない。
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 首都が鎖を通って戻る途中では親の首都の印を外さない(bool bottomFirst)
    {
        var (sim, fr, holder, _) = CivilWarBoard(0);
        var capital = fr.SecedingRegion!; var frP = fr.SelfPower!;
        fr.PendingRebelRegions = [fr.Regions[1]]; fr.PendingRebelPolity = Polity.Republic;
        sim.StepQuarter();
        var via = sim.Nations[^1].World.SelfPower!;
        var war2 = sim.Diplomacy.Wars.Find(x => x.CivilWarParent == frP && (x.A == via || x.B == via));
        Assert.True(via != holder && war2 is not null, "前提が崩れた：2 つ目の内戦が立っていない");
        void Put(Power parent, Power rebel) => sim.Diplomacy.PendingReintegrations.Add((parent, rebel, false, parent.Nation!.Polity));
        if (bottomFirst) { Put(via, holder); Put(frP, via); } else { Put(frP, via); Put(via, holder); }
        EndWar(sim, war2!);
        Assert.True(fr.SecedingRegion == capital && sim.Diplomacy.Wars.Exists(x => x.CivilWarParent == frP), "前提が崩れた：首都の印か、首都を持つ側との内戦が無い");
        int nations = sim.Nations.Count;
        sim.ReabsorbNations();
        Assert.Equal(nations - 2, sim.Nations.Count);
        Assert.True(fr.Regions[0] == capital, "首都が元の州へ戻っていない");
        Assert.True(fr.SecedingRegion is null);
    }

    [Theory]
    [InlineData(false)]   // 同じ四半期に決着した 2 つの内戦のうち、首都を持たない側が先に親へ戻る
    [InlineData(true)]    // 首都を持つ側の予約がある四半期に、親が第三国を併合する
    public void 首都を持つ反乱国の番が後でも首都は元の州へ戻る(bool annex)
    {
        var (sim, fr, rebel, war) = CivilWarBoard(0);
        var capital = fr.SecedingRegion!; var frP = fr.SelfPower!;
        if (annex) sim.Diplomacy.PendingAnnexations.Add((frP, P(sim, 1)));
        else
        {
            fr.PendingRebelRegions = [fr.Regions[1]]; fr.PendingRebelPolity = Polity.Republic;
            sim.StepQuarter();
            var second = sim.Nations[^1].World.SelfPower!;
            var war2 = sim.Diplomacy.Wars.Find(x => x.CivilWarParent == frP && (x.A == second || x.B == second));
            Assert.True(second != rebel && war2 is not null, "前提が崩れた：2 つ目の内戦が立っていない");
            sim.Diplomacy.PendingReintegrations.Add((frP, second, false, fr.Polity));
            EndWar(sim, war2!);
        }
        sim.Diplomacy.PendingReintegrations.Add((frP, rebel, false, fr.Polity));
        EndWar(sim, war);
        Assert.NotSame(capital, fr.Regions[0]);
        int nations = sim.Nations.Count;
        sim.ReabsorbNations();
        Assert.Equal(nations - 2, sim.Nations.Count);
        Assert.Same(capital, fr.Regions[0]);
        Assert.Equal(0, capital.Id);
        Assert.True(fr.SecedingRegion is null);
    }

    [Fact]
    public void 分断で独立した国は親が消えても植民地の格を置き直されない()
    {
        var (sim, fr, rebel, war) = CivilWarBoard(1);
        var gb = P(sim, 1); var rw = rebel.Nation!;
        war.Score = 0;                                    // 白紙＝分断の固定（独立はここで確定）
        sim.Diplomacy.ResolvePeace(sim.Coef, war);
        EndWar(sim, war);
        Assert.True(rw.RumpParentName.Length > 0, "前提が崩れた：分断の枝を通っていない");
        var land = rw.Regions[0]; land.Tier = RegionTier.Colonial; land.Dominance = 0.3;   // 独立の後に得た植民地格の州
        sim.Coef.RumpGdpFractionOfParent = double.PositiveInfinity; rw.RumpLowQuarters = 100000;   // 今四半期に平和的な復帰の予約が立つ
        sim.Diplomacy.PendingAnnexations.Add((gb, fr.SelfPower!));
        sim.ReabsorbNations();
        Assert.False(sim.Diplomacy.Powers.Contains(fr.SelfPower!), "前提が崩れた：親が消えていない");
        Assert.Equal("", rw.RumpParentName);              // 前提：復帰の予約を通った
        Assert.Equal(RegionTier.Colonial, land.Tier);
        Assert.Equal(0.3, land.Dominance);
    }

    // ---- 発見の見え方のセーブ ----
    [Fact]
    public void ロードの直後の発見の項は保存の前と同じ()
    {
        var sim = Board("イギリス", "フランス");
        sim.StepQuarter(); sim.StepQuarter();
        var a = sim.Nations[0].World;
        a.LastDiscoveryView = DiscoveryPremise.OpenClock(a.LastDiscoveryView);   // 時計を開ける＝見え方の在庫が項に出る盤
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(sim, ms); ms.Position = 0;
        var b = SaveGame.Load(ms).Nations[0].World;
        var before = Discovery.Evaluate(a, a.LastDiscoveryView, a.Coef, includeKnown: true);
        Assert.NotEqual(before, Discovery.Evaluate(a, null, a.Coef, includeKnown: true));   // 前提：見え方が無いと 3 項のどれかが低く出る盤
        var after = Discovery.Evaluate(b, b.LastDiscoveryView, b.Coef, includeKnown: true);
        Assert.Equal(before, after);
    }
}
