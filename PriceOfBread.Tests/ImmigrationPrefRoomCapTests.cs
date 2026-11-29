using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1449) c156mp 旗 <see cref="Coefficients.ImmigrationPrefReadsRoomCap"/>：AI の移民制限法の締める条件を、人口に比例する旧の線
/// （流入×(1＋失業)＞率×法の率×総人口）から〈この四半期の越境の流入＞今の法の越境の上限の州の和〉（<see cref="Territory.CrossBorderRecvCap"/>）へ替える。
/// 事前登録 measurements/m1449_20261129_prereg_mp.txt。盤面は試験の中で置き、本番の UtilityAgent.DecideQuarter（SelfPlay の法の段）を通す。
/// 期待の値は試験が自分で書いた式（率×Σ空き×(食×住居)^指数）か、本番の越境の段が実際に移した量（T4）。
/// 突然変異の表は measurements/m1449_20261129_mutants.txt（M1 和を人口へ＝T1・T2 赤／M2 法の率を 1＝T3 赤／M3 旗を読まない＝T1 赤／M4 SelfPlay が別の式＝T4 赤）。
/// 腕の前の反証を受けて左辺を上限で縮める前の計画の流入（World.LastImmigrationDemand）へ替えた後の表は measurements/m1449_20261129_mutants2.txt（M5〜M8・T5・T6）。</summary>
public class ImmigrationPrefRoomCapTests
{
    private const double Flag = 1.0, Housing = 0.8;

    /// <summary>仏 1783 の 1 か国。全ての州の耕地を 農村＋roomPerPop×州の人口（0＝農村の空き 0）・職の足りない量 0・食と住居の充足 1。今の法 law・流入＝総人口×inflowShare。
    /// 門（法律タブと同じ GateInfo）は在庫ハンマーで両向きとも開ける（AiFirstWaveTests と同じ置き方）＝動かない理由は AI の意図だけ。</summary>
    private static World Board(double roomPerPop, ImmigrationLaw law, double inflowShare)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(7), new NullAgent());
        var w = sim.World;
        w.Coef.ImmigrationPrefReadsRoomCap = Flag;
        w.PoliticsEnabled = true;
        w.Legitimacy = 1.0;
        w.Coef.MandateWeight = 50.0;
        w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w); w.MandateSpent = 0;
        w.ImmigrationRestriction = law; w.Policy.ImmigrationRestriction = law;
        foreach (var r in w.Regions)
        {
            r.ArableLand = r.SumRuralPopulation() + roomPerPop * r.SumPopulation();
            Assert.True(r.ArableLand < 1e8, $"前提が崩れた：{r.Name} の耕地 {r.ArableLand}");
            r.FoodFill = 1.0; r.HousingFill = 1.0;
            if (Catalog.LaborId < r.Markets.Length) r.Markets[Catalog.LaborId].LastShortage = 0;
        }
        w.LastImmigration = w.LastImmigrationDemand = w.TotalPopulation * inflowShare;   // 上限が満ちない盤面＝計画の流入と実際の流入は同じ（旗 0 は実際の流入を読む＝判別を残す）
        Assert.False(w.UnequalTreatyInForce, "前提が崩れた：条約港");
        if (law != ImmigrationLaw.Closed)
            Assert.True(Government.GateInfo(w, PolicyAxis.ImmigrationRestriction, true, (int)law + 1).Ok, "前提が崩れた：締める1段が門で止まる");
        return w;
    }

    /// <summary>試験が自分で数える上限の和：率×Σ(耕地−農村)×(食×住居)^指数（食と住居は 1）。</summary>
    private static double OwnCapSum(World w, double lawFrac)
    {
        double room = 0;
        foreach (var r in w.Regions) room += Math.Max(0.0, r.ArableLand - r.SumRuralPopulation());
        return w.Coef.ImmigrationReceiveCapPerQuarter.Value * lawFrac * room;
    }

    [Fact]
    public void T1_人口は大きいが空きが0なら旧の線に届かない流入でも締める()
    {
        var w = Board(0.0, ImmigrationLaw.Open, 1e-4);   // 旧の線＝率 0.012×総人口＝流入の 120 倍
        Assert.Equal(0.0, OwnCapSum(w, 1.0));
        Assert.True(w.LastImmigration > 0, "前提が崩れた：流入 0");
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(ImmigrationLaw.Selective, w.Policy.ImmigrationRestriction);
    }

    [Fact]
    public void T2_空きが大きければ旧の線を超える流入でも締めない()
    {
        var w = Board(100.0, ImmigrationLaw.Open, 0.05);   // 旧の線の 4 倍超の流入・上限の和＝率×100×総人口≒流入の 24 倍
        Assert.True(OwnCapSum(w, 1.0) > 10 * w.LastImmigration, $"前提が崩れた：上限の和 {OwnCapSum(w, 1.0)}・流入 {w.LastImmigration}");
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(ImmigrationLaw.Open, w.Policy.ImmigrationRestriction);
    }

    [Theory]
    [InlineData(ImmigrationLaw.Open, ImmigrationLaw.Open)]          // 上限の和（法の率 1）の 0.75 倍＝満ちない
    [InlineData(ImmigrationLaw.Selective, ImmigrationLaw.Selective)]   // (1458) 旗 ImmigrationLawTarget 1：比べる相手は法の率 1 の上限の和（今の法に依らない）＝0.75 倍は R の内＝締めない・緩めない（作者裁定 F5）。旧＝選別の法の率 0.5 で上限が縮む＝Closed
    public void T3_同じ流入でも今の法の率で上限が縮む(ImmigrationLaw law, ImmigrationLaw expect)
    {
        var w = Board(10.0, law, 0.0);
        w.LastImmigration = w.LastImmigrationDemand = 0.75 * OwnCapSum(w, 1.0);
        Assert.True(w.LastImmigration > w.Coef.ImmigrationReceiveCapPerQuarter.Value * w.TotalPopulation, "前提が崩れた：流入が旧の線に届かない（旗 0 との判別が無い）");
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(expect, w.Policy.ImmigrationRestriction);
    }

    private static double Total(Region r) { double s = 0; foreach (var p in r.Pops) s += p.Size; return s; }
    private static double Rural(Region r) { double s = 0; foreach (var p in r.Pops) if (!p.IsUrban) s += p.Size; return s; }

    /// <summary>越境：英仏米普露西を 1 四半期回した盤面・率 1e-4（共有の係数と米の係数を揃える）・距離の尺度 0。米の州 A だけ受け入れの能力
    /// （人口 100 千人・農村の空き 1 千人・住居 0.8・食 1・職の足りない量 0・機会を全ての州の最大の 3 倍＋1）・他の米の州は住居 0（上限 0）。</summary>
    private static (MultiNationSim Sim, World Us, Region A) CrossBoard()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("アメリカ"),
                                      WorldData.ByName("プロイセン"), WorldData.ByName("ロシア"), WorldData.ByName("スペイン")], seed: 1789,
                                     coef: new Coefficients { ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e-4) }) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StepQuarter();
        var c = sim.Coef;
        c.MigrationDistanceScale = 0;
        var us = sim.Nations.First(n => n.World.SelfPower?.BaseName == "アメリカ").World;
        us.Coef.ImmigrationReceiveCapPerQuarter = c.ImmigrationReceiveCapPerQuarter;
        us.Coef.CrossBorderCapByRoom = c.CrossBorderCapByRoom;
        us.Coef.ImmigrationAbsorbExponent = c.ImmigrationAbsorbExponent;
        us.Coef.ImmigrationPrefReadsRoomCap = Flag;
        c.ImmigrationPrefReadsRoomCap = Flag;   // 越境の段（共有の係数）が計画の流入を書く
        Assert.True(c.CrossBorderCapByRoom > 0, "前提が崩れた：越境の上限が空きの形でない");
        var A = us.Regions.FirstOrDefault(r => r.SumPopulation() >= 1.0 && Rural(r) > 0);
        Assert.True(A is not null, "前提が崩れた：米に農村のある州が無い");
        double k = 100.0 / Total(A!);
        foreach (var p in A!.Pops) p.Size *= k;
        foreach (var r in us.Regions)
        {
            if (Catalog.LaborId < r.Markets.Length) r.Markets[Catalog.LaborId].LastShortage = 0;
            r.HousingFill = ReferenceEquals(r, A) ? Housing : 0.0;
        }
        A.ArableLand = A.SumRuralPopulation() + 1.0;
        A.FoodFill = 1.0;
        double oMax = 0;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) { double o = Territory.Opportunity(r, c); if (double.IsFinite(o)) oMax = Math.Max(oMax, o); }
        A.ProductivityBonus *= (3 * oMax + 1) / Territory.Opportunity(A, c);
        Assert.Equal(ImmigrationLaw.Open, us.ImmigrationRestriction);
        us.PoliticsEnabled = true;
        us.Legitimacy = 1.0;
        us.Coef.MandateWeight = 50.0;
        return (sim, us, A);
    }

    [Fact]
    public void T4_SelfPlayの上限の和は越境の段が実際に受け取った上限と同じ()
    {
        var (sim, us, A) = CrossBoard();
        double a0 = Total(A);
        sim.MigrateBetweenNations();
        double got = us.LastImmigration;
        double own = sim.Coef.ImmigrationReceiveCapPerQuarter.Value * 1.0 * Math.Pow(Housing, 2.0);   // 試験が自分で書く上限＝率×空き 1×住居²
        Assert.True(got > 0.99 * own && got <= own * (1 + 1e-9), $"前提が崩れた：受け取り {got}・上限 {own}（満ちていない）");
        Assert.True(Math.Abs(Total(A) - a0 - got) <= 1e-9 + 1e-6 * got, $"前提が崩れた：A の受け取り {Total(A) - a0}・国の流入 {got}");
        // 越境の段が書く計画の流入は上限で縮める前の量＝実際に移った量（上限まで縮められた）より大きい。
        double demand = us.LastImmigrationDemand;
        Assert.True(demand > 2 * got, $"計画の流入 {demand} が上限で縮める前の量でない（実際の流入 {got}）");
        // 越境の段が書いた計画の流入のまま判断する＝上限の和を超える＝締める。
        void Reset()
        {
            us.Policy.ImmigrationRestriction = ImmigrationLaw.Open;
            us.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(us); us.MandateSpent = 0;
            Assert.True(Government.GateInfo(us, PolicyAxis.ImmigrationRestriction, true, (int)ImmigrationLaw.Selective).Ok, "前提が崩れた：締める1段が門で止まる");
        }
        Reset();
        new UtilityAgent().DecideQuarter(us);
        Assert.True(ImmigrationLaw.Selective == us.Policy.ImmigrationRestriction, $"計画の流入 {demand}・上限 {own} の目標 {us.Policy.ImmigrationRestriction}（Selective のはず）");
        // SelfPlay の上限の和は越境の段が実際に受け取った上限と同じ＝計画の流入を上限の 0.95 倍・1.05 倍に置くと境で分かれる。
        foreach (var (scale, expect) in new[] { (0.95, ImmigrationLaw.Open), (1.05, ImmigrationLaw.Selective) })
        {
            Reset();
            us.LastImmigrationDemand = got * scale;
            new UtilityAgent().DecideQuarter(us);
            Assert.True(expect == us.Policy.ImmigrationRestriction, $"計画の流入＝受け取り×{scale} の目標 {us.Policy.ImmigrationRestriction}（{expect} のはず）");
        }
    }

    [Fact]
    public void T5_上限を通らない実際の流入は締める条件に入らない()
    {
        // 技師の招聘は LastImmigration に足されるが上限を通らない＝締める条件は計画の流入（LastImmigrationDemand）だけを読む。
        var w = Board(0.0, ImmigrationLaw.Open, 0.0);   // 上限の和 0
        Assert.Equal(0.0, OwnCapSum(w, 1.0));
        w.LastImmigration = 0.05 * w.TotalPopulation;   // 旧の線（率 0.012×総人口）も上限の和 0 も超える実際の流入
        w.LastImmigrationDemand = 0.0;
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(ImmigrationLaw.Open, w.Policy.ImmigrationRestriction);
    }

    [Fact]
    public void T6_上限がNaNの州は0として数える()
    {
        // 移民の段は NaN の上限を 0 へ倒す（fail-closed）＝締める条件の和も同じ向き。食と住居は Clamp01 で NaN を弾く＝耕地を NaN にして空きを NaN にする。
        var w = Board(0.0, ImmigrationLaw.Open, 1e-4);
        var r0 = w.Regions[0];
        r0.ArableLand = double.NaN;
        Assert.True(double.IsNaN(Territory.CrossBorderRecvCap(r0, w.Coef, 1.0)), "前提が崩れた：上限が NaN にならない");
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(ImmigrationLaw.Selective, w.Policy.ImmigrationRestriction);
    }
}
