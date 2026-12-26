using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1484) c161ob：World.LastImmigrationDemand（(1449)・越境の計画の流入・上限で縮める前）のセーブの往復の番人。
/// この量は四半期の終わりに MultiNationSim.MigrateBetweenNations が書き、次の四半期の SelfPlay（移民制限法の締める条件）が読む＝書き手と読み手の間でセーブをまたぐ。
/// 既存の状態から導けない（全ての国の州の対を巡って足した計画の量で、縮める前の値は移した後の盤面に残らない）＝セーブに載っていなければ、読み戻した直後の四半期だけ AI が締めない。
/// 突然変異（measurements/m1484_20261201/mutation.txt）：裏の欄に [field: System.NonSerialized] を付ける→T1 と T2 が赤。</summary>
public class ImmigrationDemandSaveObTests
{
    private static MultiNationSim RoundTrip(MultiNationSim sim)
    {
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms);
        ms.Position = 0;
        return SaveGame.Load(ms);
    }

    [Fact]
    public void T1_書き手の後の計画の流入はセーブの往復でビットが同じで次の四半期の移民制限法も同じ()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1UL, _ => new UtilityAgent());
        sim.StartWarmup();
        // (2311) 越境の差は、移住が読む州の値打ち（ProductivityBonus）で作る＝奇数番の国の州を 3 倍に置く（ほかの越境の試験と同じ置き方）。
        //   旧の置き方（平民の参照点 LivingRef・(2008)）は、(2198) で移住が不満度を読まなくなってから効いておらず、移住がたまたま起きる四半期に頼っていた＝試験のバグ（軌道に依る前提）。Assert・12 四半期・種は同じ。
        for (int i = 1; i < sim.Nations.Count; i += 2) foreach (var r in sim.Nations[i].World.Regions) RegionProductivityForTest.Mul(r, 3.0);
        int positive = 0;
        for (int q = 0; q < 12 && positive == 0; q++)
        {
            sim.StepQuarter();   // 四半期の終わりに MigrateBetweenNations が全ての国の値を書く＝ここは書き手の後・次の四半期の読み手の前
            positive = sim.Nations.Count(n => n.World.LastImmigrationDemand > 0);
        }
        Assert.True(positive >= 1, "前提が崩れた：12 四半期のうちに計画の流入が正の国が無い＝往復で 0 と見分けがつかない");
        var back = RoundTrip(sim);
        Assert.Equal(sim.Nations.Count, back.Nations.Count);
        for (int i = 0; i < sim.Nations.Count; i++)
            Assert.True(BitConverter.DoubleToInt64Bits(sim.Nations[i].World.LastImmigrationDemand) == BitConverter.DoubleToInt64Bits(back.Nations[i].World.LastImmigrationDemand),
                $"{sim.Nations[i].World.SelfPower?.BaseName}：計画の流入が往復で変わった（{sim.Nations[i].World.LastImmigrationDemand:R}→{back.Nations[i].World.LastImmigrationDemand:R}）");
        // 続き：元と読み戻した側を 1 四半期進める＝読み手（SelfPlay）が同じ値を読み、法も次の値も同じ
        sim.StepQuarter(); back.StepQuarter();
        Assert.Equal(sim.Nations.Count, back.Nations.Count);
        for (int i = 0; i < sim.Nations.Count; i++)
        {
            World a = sim.Nations[i].World, b = back.Nations[i].World;
            Assert.Equal(a.ImmigrationRestriction, b.ImmigrationRestriction);
            Assert.Equal(a.Policy.ImmigrationRestriction, b.Policy.ImmigrationRestriction);
            Assert.Equal(BitConverter.DoubleToInt64Bits(a.LastImmigrationDemand), BitConverter.DoubleToInt64Bits(b.LastImmigrationDemand));
        }
    }

    /// <summary>仏 1783 の 1 か国。全ての州の空き 0（耕地＝農村の人口）・法 Open・計画の流入＝総人口×1e-4（ImmigrationPrefRoomCapTests.T1 と同じ置き方）。
    /// 空き 0＝法の率 1 の越境の上限の和 R は 0＝正の流入 D は R を超える＝AI は 1 段締める（Open→Selective）。</summary>
    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim([NationConfig.France()], 7UL, _ => new NullAgent());
        var w = sim.Nations[0].World;
        w.PoliticsEnabled = true;
        w.Legitimacy = 1.0;
        w.Coef.MandateWeight = 50.0;
        w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w); w.MandateSpent = 0;
        w.ImmigrationRestriction = ImmigrationLaw.Open; w.Policy.ImmigrationRestriction = ImmigrationLaw.Open;
        foreach (var r in w.Regions)
        {
            r.ArableLand = r.SumRuralPopulation();
            r.FoodFill = 1.0; r.HousingFill = 1.0;
            if (Catalog.LaborId < r.Markets.Length) r.Markets[Catalog.LaborId].LastShortage = 0;
        }
        w.LastImmigration = w.LastImmigrationDemand = w.TotalPopulation * 1e-4;
        return sim;
    }

    [Fact]
    public void T2_読み戻した側でもAIは同じく1段締め_値を0にした写しは締めない()
    {
        var sim = Board();
        double placed = sim.Nations[0].World.LastImmigrationDemand;
        Assert.True(placed > 0 && double.IsFinite(placed), "前提が崩れた：置いた流入が正でない");
        var back = RoundTrip(sim);       // 読み戻した側（値はセーブから）
        var zeroed = RoundTrip(sim);     // 対照：読み戻してから値を 0 にした写し＝値が判断を決めていること
        zeroed.Nations[0].World.LastImmigrationDemand = 0.0;
        foreach (var s in (MultiNationSim[])[sim, back, zeroed])
        {
            var w = s.Nations[0].World;
            Assert.Equal(0.0, Politics.ForeignPortShare(w));   // 前提が崩れた：港の外国の持分
            Assert.Equal(ImmigrationLaw.Open, w.Policy.ImmigrationRestriction);
            Assert.True(Government.GateInfo(w, PolicyAxis.ImmigrationRestriction, true, (int)ImmigrationLaw.Selective).Ok, "前提が崩れた：締める 1 段が門で止まる");
            new UtilityAgent().DecideQuarter(w);
        }
        Assert.Equal(BitConverter.DoubleToInt64Bits(placed), BitConverter.DoubleToInt64Bits(back.Nations[0].World.LastImmigrationDemand));
        Assert.Equal(ImmigrationLaw.Selective, sim.Nations[0].World.Policy.ImmigrationRestriction);      // 盤面から：空き 0・流入が正＝1 段締める
        Assert.Equal(ImmigrationLaw.Selective, back.Nations[0].World.Policy.ImmigrationRestriction);     // 読み戻した側も同じ判断
        Assert.Equal(ImmigrationLaw.Open, zeroed.Nations[0].World.Policy.ImmigrationRestriction);        // 対照：値が 0 なら締めない
    }
}
