using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1458) c157sl：AI の移民制限法の締める段の目標は法の段ごと（旗と旧の形〈今の法＋1〉は (1471) で消した）。
/// R＝法の率 1 の越境の上限の州の和（今の法に依らない）・D＝計画の流入（World.LastImmigrationDemand）。D≦R は Open・D×選別の率≦R は Selective・他は Closed・目標は下げない（作者裁定 F5 2026-09-28）。
/// 事前登録 measurements/m1458_20261129_prereg_sl.txt。盤面は試験の中で置き、本番の UtilityAgent.DecideQuarter（SelfPlay の法の段）を通す。
/// R は試験が自分で数える（率×Σ(耕地−農村)・食と住居は 1・職の足りない量 0）。突然変異の表は measurements/m1458_20261129_mutants.txt。</summary>
public class ImmigrationLawTargetTests
{
    /// <summary>仏 1783 の 1 か国。全ての州の耕地＝農村＋人口の 10 倍・食と住居の充足 1・職の足りない量 0。今の法と目標 law。門は在庫ハンマーで両向きとも開ける。</summary>
    private static World Board(ImmigrationLaw law)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(7), new NullAgent());
        var w = sim.World;
        w.PoliticsEnabled = true;
        w.Legitimacy = 1.0;
        w.Coef.MandateWeight = 50.0;
        foreach (var r in w.Regions)
        {
            r.ArableLand = r.SumRuralPopulation() + 10.0 * r.SumPopulation();
            Assert.True(r.ArableLand < 1e8, $"前提が崩れた：{r.Name} の耕地 {r.ArableLand}");
            r.FoodFill = 1.0; r.HousingFill = 1.0;
            if (Catalog.LaborId < r.Markets.Length) r.Markets[Catalog.LaborId].LastShortage = 0;
        }
        Assert.Equal(0.0, Politics.ForeignPortShare(w));   // 前提が崩れた：港の外国の持分
        SetLaw(w, law);
        return w;
    }

    private static void SetLaw(World w, ImmigrationLaw law)
    {
        w.ImmigrationRestriction = law; w.Policy.ImmigrationRestriction = law;
        w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w); w.MandateSpent = 0;
        if (law != ImmigrationLaw.Closed)
            Assert.True(Government.GateInfo(w, PolicyAxis.ImmigrationRestriction, true, (int)law + 1).Ok, "前提が崩れた：締める1段が門で止まる");
        if (law != ImmigrationLaw.Open)
            Assert.True(Government.GateInfo(w, PolicyAxis.ImmigrationRestriction, false, (int)law - 1).Ok, "前提が崩れた：開く1段が門で止まる");
    }

    /// <summary>試験が自分で数える法の率 1 の上限の和：率×Σ max(0, 耕地−農村)（食と住居は 1）。</summary>
    private static double OwnR(World w)
    {
        double room = 0;
        foreach (var r in w.Regions) room += System.Math.Max(0.0, r.ArableLand - r.SumRuralPopulation());
        return w.Coef.ImmigrationReceiveCapPerQuarter.Value * room;
    }

    private static ImmigrationLaw Decide(World w, double demand)
    {
        w.LastImmigration = w.LastImmigrationDemand = demand;
        new UtilityAgent().DecideQuarter(w);
        return w.Policy.ImmigrationRestriction;
    }

    [Fact]
    public void T1_上限の内から2倍までの流入は選別で止まり次の四半期に閉鎖へ進まない()
    {
        var w = Board(ImmigrationLaw.Open);
        double R = OwnR(w);
        Assert.True(R > 0, "前提が崩れた：上限の和 0");
        Assert.Equal(ImmigrationLaw.Selective, Decide(w, 1.5 * R));   // Open から 1 段
        SetLaw(w, ImmigrationLaw.Selective);   // 法が選別へ進んだ次の四半期・同じ計画の流入
        Assert.Equal(ImmigrationLaw.Selective, Decide(w, 1.5 * R));
    }

    [Fact]
    public void T2_上限の内の流入でも選別を緩めない()
    {
        var w = Board(ImmigrationLaw.Selective);
        double R = OwnR(w);
        Assert.True(0.75 * R > w.Coef.ImmigrationSelectiveFrac.Value * R, "前提が崩れた：0.75R が選別の法の率×R を超えていない＝比べる相手が法の率 1 の上限の和 R であることを、選別の率で縮めた上限と見分けられない盤面");
        Assert.Equal(ImmigrationLaw.Selective, Decide(w, 0.75 * R));
    }

    [Theory]
    [InlineData(1.99, ImmigrationLaw.Selective)]
    [InlineData(2.01, ImmigrationLaw.Closed)]
    [InlineData(2.5, ImmigrationLaw.Closed)]
    public void T3_選別から閉鎖への境は上限の和を選別の率で割った所(double scale, ImmigrationLaw expect)
    {
        var w = Board(ImmigrationLaw.Selective);
        double R = OwnR(w);
        double edge = R / w.Coef.ImmigrationSelectiveFrac.Value;   // 試験が自分で書く境（選別の率 0.5 で 2R）
        Assert.True(System.Math.Abs(edge - 2.0 * R) <= 1e-9 * R, $"前提が崩れた：選別の率 {w.Coef.ImmigrationSelectiveFrac.Value}");
        Assert.Equal(expect, Decide(w, scale * R));
    }

    [Fact]
    public void T5_上限がNaNの州は0として数える()
    {
        var w = Board(ImmigrationLaw.Open);
        var r0 = w.Regions[0];   // SelfPlay の和が最初に読む州
        r0.ArableLand = double.NaN;
        Assert.True(double.IsNaN(Territory.CrossBorderRecvCap(r0, w.Coef, 1.0)), "前提が崩れた：上限が NaN にならない");
        double rest = 0;
        foreach (var r in w.Regions)
            if (r != r0) rest += System.Math.Max(0.0, r.ArableLand - r.SumRuralPopulation());
        rest *= w.Coef.ImmigrationReceiveCapPerQuarter.Value;
        Assert.True(rest > 0, "前提が崩れた：他の州の上限の和 0");
        Assert.Equal(ImmigrationLaw.Open, Decide(w, 0.5 * rest));   // NaN の州を 0 と数えれば上限の内＝締めない
    }

    /// <summary>(1471) 境の等号：D＝R は Open（D≦R）・R を 1 ulp 超えれば Selective。空きを 1 州だけに置く＝試験の R（率×その州の空き）は和の項が 1 つで、足す順に依らない。</summary>
    [Fact]
    public void T6_流入が上限の和にちょうど等しければ開放のまま_1ulp超えれば選別()
    {
        var w = Board(ImmigrationLaw.Open);
        var a = w.Regions[^1];
        foreach (var r in w.Regions)
            if (r != a) r.ArableLand = r.SumRuralPopulation();   // 他の州の空き 0
        double room = a.ArableLand - a.SumRuralPopulation();
        Assert.True(room > 0, "前提が崩れた：空きを置いた州の空き 0");
        foreach (var r in w.Regions)
            if (r != a) Assert.True(r.ArableLand - r.SumRuralPopulation() == 0.0, $"前提が崩れた：{r.Name} に空きが残る");
        double R = w.Coef.ImmigrationReceiveCapPerQuarter.Value * room;   // 試験が自分で書く上限の和
        Assert.True(R > 0 && double.IsFinite(R), "前提が崩れた：上限の和");
        Assert.Equal(ImmigrationLaw.Open, Decide(w, R));
        Assert.Equal(ImmigrationLaw.Selective, Decide(w, System.Math.BitIncrement(R)));
    }
}
