using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>支配の 4 区分は、州の数に依らず Politics.Step の 1 回で 1 歩だけ目標へ寄る（前は州が 2 つ未満の国で一度も動かなかった）。
/// 期待は手の数：1 歩＝今＋0.025×（目標−今）。1 州の国の州は首都＝届き 1 なので無統治の目標は 0・在地の目標＝開幕の在地×仲介者の権利の残高・残りが国家。</summary>
public class RuleSharesOneRegionTests
{
    private static Simulation Board(string name, double[] rule, double[] init)
    {
        var sim = new Simulation(OpeningFixture.Named(name).ToScenario(1789), new NullAgent());
        var w = sim.World;
        w.Bureaucracy = BureaucracyLaw.Spoils; w.LandReform = ReformLevel.None;   // 仲介者の権利の残高 1
        foreach (var r in w.Regions) { r.Rule = (double[])rule.Clone(); r.RuleInit = (double[])init.Clone(); r.ForeignRulers = []; r.ForeignShares = []; }
        return sim;
    }

    private static void Same(double[] want, double[] got) { for (int k = 0; k < 4; k++) Assert.Equal(want[k], got[k], 12); }

    [Fact]
    public void 一州の国でも政治の歩の1回で1歩だけ目標へ寄る()
    {
        var sim = Board("バイエルン", [0.35, 0.55, 0.0, 0.10], [0.35, 0.55, 0.0, 0.10]);
        var r = Assert.Single(sim.World.Regions);
        Politics.Step(sim.World, sim.World.Coef);
        Same([0.3525, 0.55, 0.0, 0.0975], r.Rule);   // 目標 [0.45, 0.55, 0, 0]
    }

    [Fact]
    public void 一州の国で仲介者の権利を剥がすと在地が減り国家と税の届きが増える()
    {
        var sim = Board("バイエルン", [0.55, 0.45, 0.0, 0.0], [0.55, 0.45, 0.0, 0.0]);
        var w = sim.World; var r = Assert.Single(w.Regions);
        Politics.Step(w, sim.World.Coef);
        Same([0.55, 0.45, 0.0, 0.0], r.Rule);          // 剥がす前は目標と同じ＝動かない
        w.Bureaucracy = BureaucracyLaw.Professional;
        Politics.Step(w, sim.World.Coef);
        Same([0.55, 0.45, 0.0, 0.0], r.Rule);          // 官職だけ剥がしても、地代を取る権利が残る
        w.LandReform = ReformLevel.Full; r.AdminFill = 1.0;
        double before = Politics.RuleDelivery(r, sim.World.Coef);
        Politics.Step(w, sim.World.Coef);
        Same([0.56125, 0.43875, 0.0, 0.0], r.Rule);    // 目標 [1, 0, 0, 0]
        Assert.Equal(0.3 * 0.01125, Politics.RuleDelivery(r, sim.World.Coef) - before, 12);
    }

    [Fact]
    public void 州が2つ以上の国も政治の歩の1回で1歩だけ寄る()
    {
        var sim = Board("フランス", [0.5, 0.3, 0.1, 0.1], [0.6, 0.4, 0.0, 0.0]);
        Assert.True(sim.World.Regions.Count >= 2);
        Politics.Step(sim.World, sim.World.Coef);
        Assert.All(sim.World.Regions, r => { Assert.Equal(0.3025, r.Rule[1], 12); Assert.Equal(0.0975, r.Rule[2], 12); });   // 在地の目標 0.4・外国の目標 0（どちらも秩序に依らない）
    }

    [Fact]
    public void 一州の国で外国の取り分があると外国の目標がその取り分になり1歩だけ寄る()
    {
        // (2314) 持ち主の名つきの外国の取り分（フランス 0.2）を置く。目標は無統治 0・在地 0.55・外国 0.2・国家 0.25（残り）。1 歩＝今＋0.025×（目標−今）・和は 1
        var sim = Board("バイエルン", [0.35, 0.55, 0.0, 0.10], [0.35, 0.55, 0.0, 0.10]);
        var w = sim.World; var r = Assert.Single(w.Regions);
        r.ForeignRulers = ["フランス"]; r.ForeignShares = [0.2];
        Politics.Step(w, w.Coef);
        Same([0.3475, 0.55, 0.005, 0.0975], r.Rule);
        Assert.Equal(1.0, r.Rule.Sum(), 12);
    }

    [Fact]
    public void 一州の国は離れる州が無いので分離の戦争を予約しない()
    {
        var sim = Board("バイエルン", [0.35, 0.55, 0.0, 0.10], [0.35, 0.55, 0.0, 0.10]);
        var w = sim.World; var r = Assert.Single(w.Regions);
        r.Dominance = 0.0;
        foreach (var p in r.Pops) p.Militancy = 1.0;
        Politics.CheckSecession(w, sim.World.Coef, 0.0);
        Assert.Null(w.PendingSecessionWars); Assert.Equal(0.0, r.Dominance);
        Same([0.35, 0.55, 0.0, 0.10], r.Rule);         // 支配の割合は分離の判定では動かない
    }
}
