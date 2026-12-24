using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>建国と割譲の後に、写し忘れと古い控えが残らないことの番人。盤面は試験の中で置き、期待値は親の国の値か手の数から取る。
/// 建国＝<c>MultiNationSim.SpawnNation</c>（乱数の種・暦・豊凶・専売）、地図の配線＝<c>RewirePorts</c>（最寄りの港・通り抜けの港・海峡の持ち主）、政党＝<c>Parliament.Qualifies</c>（失った州の勢力）。</summary>
public class NewMapCarryOverTests
{
    static MultiNationSim World2(string a, string b) => new([WorldData.ByName(a), WorldData.ByName(b)], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    static Simulation Secede(MultiNationSim sim, World parent, string regionName)
    {
        parent.PendingSecessionWars = [parent.Regions.Find(r => r.Name == regionName)!];
        int n0 = sim.Nations.Count;
        sim.SpawnSecededNations();
        Assert.Equal(n0 + 1, sim.Nations.Count);   // 前提：国が 1 つ生まれた
        return sim.Nations[^1];
    }

    static ulong[] RngState(DeterministicRng rng) => [.. new[] { "_s0", "_s1", "_s2", "_s3" }.Select(f => (ulong)typeof(DeterministicRng).GetField(f, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(rng)!)];

    [Fact]
    public void 国が消えた後に生まれた国も_先に生まれた国と別の乱数の列を持つ()
    {
        var sim = World2("フランス", "オスマン");
        var fr = sim.Nations[0].World; var ot = sim.Nations[1].World;
        var a = Secede(sim, fr, "リヨン");
        var b = Secede(sim, ot, "ダマスカス");
        Assert.NotEqual(RngState(a.Rng), RngState(b.Rng));   // 同じ四半期に生まれた 2 国
        var bRng = RngState(b.Rng); var bEpi = RngState(b.EpidemicRng);
        sim.Nations.Remove(a);   // 先の国が親へ戻る（ReabsorbNations と同じ＝国の数が 1 減る）
        var c = Secede(sim, fr, "ボルドー");
        Assert.NotEqual(bRng, RngState(c.Rng));
        Assert.NotEqual(bEpi, RngState(c.EpidemicRng));
    }

    [Fact]
    public void 建国の国は親の暦と豊凶を継ぎ_最初の月に豊凶も疫病も引かない()
    {
        var sim = World2("フランス", "オスマン");
        sim.StepQuarter(); sim.StepQuarter();
        var fr = sim.Nations[0].World;
        Assert.NotEqual(1.0, fr.HarvestFactor); Assert.NotEqual(1.0, fr.WeatherBandFactor);   // 前提：親は今年の豊凶を引いている
        var child = Secede(sim, fr, "リヨン"); var w = child.World;
        Assert.Equal(fr.Tick, w.Tick);
        Assert.Equal(fr.HarvestFactor, w.HarvestFactor);
        Assert.Equal(fr.WeatherBandFactor, w.WeatherBandFactor);
        double harvest = fr.HarvestFactor; var epi = RngState(child.EpidemicRng); var main = RngState(child.Rng);
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        Assert.Equal(harvest, w.HarvestFactor);            // 今年の収穫のまま
        Assert.Equal(epi, RngState(child.EpidemicRng));    // 疫病の乱数を引かない
        Assert.Equal(main, RngState(child.Rng));           // 豊凶の乱数を引かない
        while (Calendar.HarvestYearOfTick(fr.Tick) == 0) sim.StepDay();
        while (fr.Tick % Calendar.DaysPerMonth != 0) sim.StepDay();
        // 年が変わる月には、親と同じ月に 1 回だけ引く。前の年の収穫の項は継いだ値から出る（手で式を書く）
        var probe = new DeterministicRng(0);
        string[] fs = ["_s0", "_s1", "_s2", "_s3"];
        for (int i = 0; i < 4; i++) typeof(DeterministicRng).GetField(fs[i], BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(probe, main[i]);
        double eps = Simulation.SkewHarvest(probe.NextDouble(), w.Coef), rho = w.Coef.HarvestPersistence;
        Assert.True(rho > 0, "前提：前の年の収穫の項がある");
        Assert.Equal(1.0 + rho * (harvest - 1.0) + Math.Sqrt(1.0 - rho * rho) * eps, w.HarvestFactor, 12);
    }

    [Fact]
    public void 建国の国は_労働時間と賃金の保持と児童労働の法の染み具合を親から継ぐ()
    {
        var sim = World2("フランス", "オスマン"); var fr = sim.Nations[0].World;
        fr.WomenRights = WomenRightsLaw.Property; fr.ChildLaborAllowed = false;
        fr.WorkHoursValue = 11.5; fr.WomenWageRetention = 0.7; fr.ChildLaborLegal = 0.2;   // 途中の値＝法の両端（0 と 1）のどちらからも出ない
        var w = Secede(sim, fr, "リヨン").World;
        Assert.True(w.WomenPropertyLaw); Assert.False(w.ChildLaborAllowed);                // 前提：法そのものは継いでいる
        Assert.Equal(11.5, w.WorkHoursValue);
        Assert.Equal(0.7, w.WomenWageRetention);
        Assert.Equal(0.2, w.ChildLaborLegal);
    }

    [Theory]
    [InlineData(0)] [InlineData(2)]
    public void 建国の国は親の疫病の流行の残りの年を継ぐ(int years)
    {
        var sim = World2("フランス", "オスマン"); var fr = sim.Nations[0].World;
        fr.EpidemicActiveYears = years;
        Assert.Equal(years, Secede(sim, fr, "リヨン").World.EpidemicActiveYears);
    }

    [Theory]
    [InlineData(true)] [InlineData(false)]   // 段の 2 段目まで／1 財だけを選んだ形
    public void 建国の国は親の専売の選びを継ぎ_片方を変えても他方は動かない(bool byTier)
    {
        var sim = World2("フランス", "オスマン"); var fr = sim.Nations[0].World;
        fr.SetStateMonopolyTier(0);
        int one = Array.FindIndex(World.StateMonopolyStepOf, s => s == 1);
        if (byTier) fr.SetStateMonopolyTier(2); else Assert.True(fr.SetStateMonopolyOn(one, true));
        var want = (double[])fr.StateMonopolyMargins.Clone();
        Assert.Contains(want, v => v > 0);   // 前提：親が専売を持つ
        var w = Secede(sim, fr, "リヨン").World;
        Assert.Equal(want, w.StateMonopolyMargins);
        Assert.True(w.SetStateMonopolyOn(one, false));
        Assert.Equal(want, fr.StateMonopolyMargins);   // 子を変えても親は動かない
        fr.SetStateMonopolyTier(0);
        Assert.Equal(byTier ? 2 : 0, w.StateMonopolyMargins.Any(v => v > 0) ? 2 : 0);   // 親を変えても子は動かない（1 財の形は子が自分で外した後＝空）
    }

    /// <summary>四半期の末の清算より前に州が移ったら、その四半期の末の清算が新しい配線を読む。港の無い国（スイス）へ移った内陸の州は、外国の港を通り抜けて世界へ出る
    /// ＝清算が <c>LastTransitPortName</c> に使った港を書く（配線の張り直し自体は書かない欄）。</summary>
    [Fact]
    public void 四半期の末に移った州は_その末の清算から新しい国の港の配線で取引する()
    {
        // ネーデルラント＝三つ目の国の港。州を取られたフランスがその月に開戦すると、敵の港は通れない＝第三国の港が要る
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スイス"), WorldData.ByName("ネーデルラント")], seed: 1789, coef: new Coefficients());
        var fr = sim.Nations[0].World; var ch = sim.Nations[1].World;
        Assert.DoesNotContain(ch.Regions, r => r.IsPort);   // 前提：受け手に港が無い
        var lyon = fr.Regions.Find(r => r.Name == "リヨン")!;
        for (int d = 0; d < Calendar.DaysPerQuarter - 1; d++) sim.StepDay();
        Assert.NotEqual("", lyon.NearestPortName);          // 前提：移る前はフランスの港を使う
        Assert.Equal("", lyon.LastTransitPortName);
        Territory.TransferRegion(fr, ch, lyon, Territory.Rehoming.Ceded);
        Assert.True(sim.StepDay());
        Assert.Contains(lyon, ch.Regions);
        Assert.NotEqual("", lyon.LastTransitPortName);
    }

    [Fact]
    public void 海峡の州が独立したら_その四半期の内に押さえる国が替わる()
    {
        var sim = World2("オスマン", "フランス"); var ot = sim.Nations[0].World;
        sim.StepQuarter();
        var cp = sim.Diplomacy.Chokepoints.Find(x => x.Host == "カイロ")!;
        Assert.Same(ot.SelfPower, cp.Owner);
        var cairo = ot.Regions.Find(r => r.Name == "カイロ")!;
        for (int d = 0; d < Calendar.DaysPerQuarter - 1; d++) sim.StepDay();
        ot.PendingSecessionWars = [cairo];
        Assert.True(sim.StepDay());
        var holder = sim.Nations.Find(n => n.World.Regions.Contains(cairo))!.World.SelfPower;
        Assert.NotSame(ot.SelfPower, holder);   // 前提：カイロは別の国になった
        Assert.Same(holder, cp.Owner);
    }

    static World PartyBoard()
    {
        var w = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()).World;
        w.Suffrage = Suffrage.AdultMale; w.ParliamentControl = 0.5;
        w.Factions.Clear();
        return w;
    }

    [Fact]
    public void 失った州の勢力は政党を作らず_残っていた政党の存続にも数えない()
    {
        var w = PartyBoard(); var lost = w.Regions.Find(r => r.Name == "リヨン")!;
        w.Factions.Add(new FactionState { Region = lost, Bloc = 2, Ideo = (int)Ideology.Republicanism, Size = 500, AvgMilitancy = 0.6, Cohesion = 0.9 });
        Parliament.Step(w, w.Coef);
        var party = Assert.Single(w.Parties, p => !p.Permanent);   // 対照：州がある間は政党になる
        Assert.Equal(0, party.AbsentQuarters);
        Territory.TransferRegion(w, null, lost, Territory.Rehoming.Seceded);
        Parliament.Step(w, w.Coef);
        Assert.Equal(1, party.AbsentQuarters);   // 存続に数えない
        Assert.Contains(w.Factions, f => ReferenceEquals(f.Region, lost));   // 勢力の一覧からは消さない（内戦の主体が参照する）
        var w2 = PartyBoard();
        var gone = w2.Regions.Find(r => r.Name == "リヨン")!;
        w2.Factions.Add(new FactionState { Region = gone, Bloc = 2, Ideo = (int)Ideology.Republicanism, Size = 500, AvgMilitancy = 0.6, Cohesion = 0.9 });
        Territory.TransferRegion(w2, null, gone, Territory.Rehoming.Seceded);
        Parliament.Step(w2, w2.Coef);
        Assert.DoesNotContain(w2.Parties, p => !p.Permanent);      // 結成にも数えない
    }
}
