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

    // ---- (2322) 建国の国は物価・自己費用の物価・貨幣の循環の位置を親から継ぐ。係数は盤の中で置き、期待は手の数（事前登録 measurements/m2322_20261227_prereg_nb.txt の G1〜G4）。

    static readonly FieldInfo TrendF = typeof(World).GetField("_moTrend", BindingFlags.Instance | BindingFlags.NonPublic)!, FlowF = typeof(World).GetField("_prevTradeFlow", BindingFlags.Instance | BindingFlags.NonPublic)!;
    static double Trend(World w) => (double)TrendF.GetValue(w)!;
    static void Near(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Abs(want), $"{what}：期待 {want:R}・実際 {got:R}");

    /// <summary>不換の国の〈お金÷産出〉を手で作る：全ての層の貯蓄の和 ÷ 役務でない財の（作った量×参照価格）の和。</summary>
    static double HandRatio(World w)
    {
        double money = 0, made = 0;
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Pops) money += p.Savings.Value;
            foreach (var s in r.Producers) if (r.Goods.First(g => g.Id == s.GoodId) is { } g && g.Tier != GoodTier.Service) made += s.MadeOutput * g.RefPrice;
        }
        return money / made;
    }

    /// <summary>フランス＝物価 0.80・自己費用の物価 0.85・循環の位置 0.70・不換・為替 1。物価の寄り 0.25・趨勢の寄り 0.02・為替の寄り 0.2・貿易収支の重み 3・人頭税の率 0.15。</summary>
    static (MultiNationSim Sim, World Fr) PriceBoard(double lyonSavings = 1.0)
    {
        var sim = World2("フランス", "オスマン"); var fr = sim.Nations[0].World; var c = fr.Coef;
        c.MonetaryPriceSensitivity = 0.25; c.MonetaryTrendSpeed = FractionPerQuarter.FromQuarter(0.02); c.ExchangeRateSpeed = FractionPerQuarter.FromQuarter(0.2); c.ExchangeTradeAdjust = 3.0; c.PollTaxRate = 0.15;
        foreach (var p in fr.Regions.Find(r => r.Name == "リヨン")!.Pops) p.SetSavings(p.Savings.Value * lyonSavings);
        fr.OnGoldStandard = false; fr.Convertibility = 0; fr.ExchangeRate = 1.0;
        fr.PriceLevel = 0.80; fr.CostPriceLevel = 0.85; foreach (var r in fr.Regions) r.PriceLevel = 0.80;
        TrendF.SetValue(fr, HandRatio(fr) / 0.70);
        return (sim, fr);
    }

    /// <summary>全員が払える・国が全域を治める月の人頭税の請求 ÷ 払う人（1 人・1 か月）。</summary>
    static double PollPerHead(World w)
    {
        w.TaxRate = new Share(0); w.LandTax = 0; w.ProgressiveTax = 0; w.PollTax = 0.5; w.Coef.TitheRate = new Share(0);
        double heads = 0;
        foreach (var r in w.Regions)
        {
            r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0;
            foreach (var p in r.Pops) { p.SetSavings(Math.Max(p.Savings.Value, 0) + 1e3 * p.Size); if (p.IsCommoner && !p.IsCriminal) heads += p.Size; }
        }
        Assert.True(heads > 1, "前提：払う人が居る");
        Fiscal.Step(w, w.Coef);
        return w.LastTaxPollPerMonth.Value / heads;
    }

    [Fact]
    public void G1_建国の国と移った州の物価は親の続きで_1人あたりの人頭税の請求が変わらない()
    {
        var (sim, fr) = PriceBoard();
        var w = Secede(sim, fr, "リヨン").World;
        Assert.Equal(0.80, w.PriceLevel);
        Assert.Equal(0.85, w.CostPriceLevel);
        Assert.All(w.Regions, r => Assert.Equal(0.80, r.PriceLevel));
        Near(0.15 * 0.85 * 0.5, PollPerHead(fr), "親の 1 人あたりの請求");
        Near(0.15 * 0.85 * 0.5, PollPerHead(w), "子の 1 人あたりの請求");
    }

    /// <summary>子の〈お金÷産出〉が親と違っても、物価は親の循環の位置へ同じ歩幅で寄る（0.80 → 0.7÷0.994 へ 1/4）。</summary>
    [Theory]
    [InlineData(0.5)] [InlineData(1.0)] [InlineData(2.0)]
    public void G2_次の締めの物価は_州のお金の厚みによらず_親の循環の位置の手の数になる(double lyonSavings)
    {
        var (sim, fr) = PriceBoard(lyonSavings);
        double parentRatio = HandRatio(fr);
        var w = Secede(sim, fr, "リヨン").World;
        double ratio = HandRatio(w);
        if (lyonSavings != 1.0) Assert.True(Math.Abs(ratio / parentRatio - 1) > 0.1, $"前提：子の比が親と違う（{ratio / parentRatio}）");
        Assert.Equal(0.0, w.Convertibility);
        w.UpdatePriceLevel(w.Coef);
        Near(0.776056338028169, w.PriceLevel, "物価");
        Near(0.848521126760563, w.CostPriceLevel, "自己費用の物価");
        Near(ratio * 1.42, Trend(w), "趨勢");
    }

    /// <summary>2 つの州が同じ四半期に別々の国として離れる。1 つ目（貯蓄を 2 倍にしたリヨン）が抜けると親の〈お金÷産出〉が動くが、2 つ目も離れる前の親の位置を継ぐ。</summary>
    [Fact]
    public void G2c_同じ四半期に離れた2つの国は_どちらも離れる前の親の循環の位置を継ぐ()
    {
        var (sim, fr) = PriceBoard(2.0);
        double before = HandRatio(fr);
        fr.PendingSecessionWars = [fr.Regions.Find(r => r.Name == "リヨン")!, fr.Regions.Find(r => r.Name == "ボルドー")!];
        sim.SpawnSecededNations();
        Assert.Equal(4, sim.Nations.Count);   // 前提：国が 2 つ生まれた
        Assert.True(Math.Abs(HandRatio(fr) / before - 1) > 0.01, $"前提：親の比が動いた（{HandRatio(fr) / before}）");
        foreach (var w in new[] { sim.Nations[2].World, sim.Nations[3].World })
        {
            double ratio = HandRatio(w);
            w.UpdatePriceLevel(w.Coef);
            Near(0.776056338028169, w.PriceLevel, w.Regions[0].Name + " の物価");
            Near(ratio * 1.42, Trend(w), w.Regions[0].Name + " の趨勢");
        }
    }

    /// <summary>為替の手の数：先は 1÷0.776056…＝1.288566…、1 回で 0.2 寄る。流れが名目の産出の 1% なら先が 1.03 倍。</summary>
    [Fact]
    public void G2b_貿易収支の起点は建国の時の累計で_その後の流れだけが最初の締めの為替を動かす()
    {
        const double quiet = 1 + 0.2 * (1 / 0.776056338028169 - 1), flowing = 1 + 0.2 * (1.03 / 0.776056338028169 - 1);
        // 建国の道：生まれた時の累計は 0、最初の四半期の流れは 1 回だけ効く
        var (sim, fr) = PriceBoard();
        var w = Secede(sim, fr, "リヨン").World;
        Assert.Equal(0.0, w.CumulativeTradeFlow.Value);
        w.CumulativeTradeFlow += new MoneyStock(0.01 * w.GdpPerMonth.Value * 0.776056338028169);
        w.UpdatePriceLevel(w.Coef);
        Near(flowing, w.ExchangeRate, "建国の国の最初の締めの為替");
        // 累計を先に積んだ国：継ぐ前の分は数えない
        foreach (var (add, want) in new[] { (0.0, quiet), (0.01, flowing) })
        {
            var (sim2, fr2) = PriceBoard(); var ot = sim2.Nations[1].World;
            ot.OnGoldStandard = false; ot.Convertibility = 0; ot.ExchangeRate = 1.0;
            ot.CumulativeTradeFlow = new MoneyStock(5.0 * ot.GdpPerMonth.Value);
            ot.InheritPrices(fr2, 0.70);
            ot.CumulativeTradeFlow += new MoneyStock(add * ot.GdpPerMonth.Value * 0.776056338028169);
            ot.UpdatePriceLevel(ot.Coef);
            Near(want, ot.ExchangeRate, $"流れ {add} の為替");
        }
    }

    [Fact]
    public void G3_対照_親の物価が1で趨勢が無ければ_子も1から始まり最初の締めは基準を置くだけ()
    {
        var sim = World2("フランス", "オスマン"); var fr = sim.Nations[0].World;
        Assert.Equal(1.0, fr.PriceLevel); Assert.Equal(0.0, Trend(fr));   // 前提：助走の前の盤
        var w = Secede(sim, fr, "リヨン").World;
        Assert.Equal(1.0, w.PriceLevel); Assert.Equal(1.0, w.CostPriceLevel); Assert.Equal(0.0, Trend(w));
        w.UpdatePriceLevel(w.Coef);
        Assert.Equal(1.0, w.PriceLevel); Assert.Equal(1.0, w.CostPriceLevel);
        Near(HandRatio(w), Trend(w), "基準");
    }

    [Fact]
    public void G3b_産出の無い州が建国したら趨勢を置かず_産出が戻った最初の締めで基準が置かれる()
    {
        var (sim, fr) = PriceBoard();
        var lyon = fr.Regions.Find(r => r.Name == "リヨン")!;
        var kept = lyon.Producers.Select(s => s.Output).ToArray();
        foreach (var s in lyon.Producers) s.Output = 0;
        var w = Secede(sim, fr, "リヨン").World;
        Assert.Equal(0.80, w.PriceLevel);
        Assert.Equal(0.0, Trend(w));
        for (int i = 0; i < kept.Length; i++) lyon.Producers[i].Output = kept[i];
        w.UpdatePriceLevel(w.Coef);
        Assert.Equal(0.80, w.PriceLevel);
        Near(HandRatio(w), Trend(w), "戻った後の基準");
    }

    [Fact]
    public void G4_建国の前後でお金の和は同じで_継いだ値は保存の往復で変わらない()
    {
        var (sim, fr) = PriceBoard();
        double before = fr.TotalMoney.Value + fr.Treasury.Value;
        var w = Secede(sim, fr, "リヨン").World;
        double after = fr.TotalMoney.Value + fr.Treasury.Value + w.TotalMoney.Value + w.Treasury.Value;
        Assert.True(Math.Abs(after - before) <= 1e-12 * Math.Abs(before), $"お金の和 {before:R} → {after:R}");
        sim.StepQuarter(); sim.StepQuarter();   // 不変条件（お金・人口）の見張りつき。清算は締めの後＝流れは 2 回目の締めが初めて読む
        Assert.NotEqual(0.0, ((MoneyStock)FlowF.GetValue(w)!).Value);   // 前提：起点が 0 でない盤で往復を見る
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms); ms.Position = 0;
        var w2 = SaveGame.Load(ms).Nations[^1].World;
        Assert.Equal(w.PriceLevel, w2.PriceLevel); Assert.Equal(w.CostPriceLevel, w2.CostPriceLevel);
        Assert.Equal(Trend(w), Trend(w2)); Assert.Equal(FlowF.GetValue(w), FlowF.GetValue(w2));
        Assert.True(Trend(w) > 0);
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
