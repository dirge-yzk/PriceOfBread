using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2209) c340cs：開幕の資本家と使用人は、貴族・農民・工場労働者と同じ家族ごとの層（男女半々）として置く（台帳 A145）。
/// 旧＝大人の女を資本家 2 割・使用人 7 割 5 分に置き、その時の産む力を出生の重みの分母に凍らせた＝生まれる子は半々なので、1 人あたりの出生が貴族の 1.5〜1.6 倍へ膨らんだ。
/// 期待の値は年齢の表の手の数から作る（エンジンの StdShare を呼ばない）。事前登録 measurements/m2209_20261223_prereg_cs.txt の [3]。
/// </summary>
public class CapitalistHouseholdTests
{
    // 年齢の表（11 層）：11〜15 歳 0.1005・16〜20 歳 0.0903・21〜30 歳 0.1568・31〜40 歳 0.1273・41〜50 歳 0.1025。産む力は 15〜49 歳＝11〜15 歳の層の 1/5 と 41〜50 歳の層の 9/10。
    private const double Young = 0.1005 / 5 + 0.0903;                 // 20 歳まで＝いつも男女半々
    private const double Adult = 0.1568 + 0.1273 + 0.9 * 0.1025;      // 21 歳から
    /// <summary>産む力＝少ない方の性の割合×2（大人の女の割合 female）。</summary>
    private static double Pool(double female) => 2 * Math.Min(Young / 2 + Adult * female, Young / 2 + Adult * (1 - female));
    private const int Teacher = 7, Doctor = 9, Merchant = 10, Servant = 12;   // PopClass に名の無い層の番号
    private const double Half = 0.48675;                              // Pool(0.5)＝0.1104＋0.37635

    private static readonly (int Id, string Name, double Pool)[] Jobs =
    [
        (PopClass.Engineer, "技師", 0.125454), (PopClass.Clergy, "聖職者", 0.18567), (Teacher, "教師", 0.298575), (PopClass.Bureaucrat, "官僚", 0.132981),
        (Doctor, "医者", 0.148035), (Merchant, "商人", 0.298575), (PopClass.Artisan, "職人", 0.33621),
    ];

    private static Simulation France() => new(NationConfig.France().ToScenario(1), new NullAgent());

    private static Region Colony(Simulation sim)
        => Simulation.PromoteColonyToRegion(sim.World, sim.World.Coef, new Colony { Name = "試験の植民地", Resources = [], PopSize = 10, Population = 1.0 }, RegionTier.Colonial);

    private static Pop Of(Region r, int cls) => r.Pops.Single(p => p.ClassId == cls && !p.IsSoldier);

    private static void Same(double want, Pop p, World w, string what)
    {
        double got = Simulation.FertilePool(p, w.Coef);
        Assert.True(Math.Abs(got - want) < 1e-12, $"{what}の産む力 {got:R} ≠ {want:R}");
    }

    private static void HomeIsHousehold(int cls, string name)
    {
        Assert.Equal(Half, Pool(0.5), 12);
        var w = France().World;
        Assert.True(w.Regions.Count > 0 && w.Regions.Sum(r => Of(r, cls).Size) > 1, $"前提：仏の開幕の盤に{name}が居る");
        foreach (var r in w.Regions) Same(Half, Of(r, cls), w, $"{r.Name}の{name}");
    }

    private static void ColonyIsHousehold(int cls, string name)
    {
        var sim = France();
        var p = Of(Colony(sim), cls);
        Assert.Equal(0.0, p.Size);   // 前提：海外の州の器は人数 0（分母は人数 0 の時にも凍る）
        Same(Half, p, sim.World, $"海外の州の{name}の器");
    }

    [Fact] public void T1_開幕の資本家の産む力は男女半々の家族の層の値() => HomeIsHousehold(PopClass.Capitalist, "資本家");

    [Fact]
    public void T2_満ち足りた州で三十年回しても資本家と使用人は貴族に比べて膨らまない()
    {
        var sim = France(); var w = sim.World; var r = w.Regions[0];
        Pop nob = Of(r, PopClass.Noble), cap = Of(r, PopClass.Capitalist), ser = Of(r, Servant);
        double n0 = nob.Size, c0 = cap.Size, s0 = ser.Size;
        Assert.True(n0 > 1 && c0 > 1 && s0 > 1, $"前提：3 つの層が居る（{n0}・{c0}・{s0}）");
        bool same = nob.Ages.SequenceEqual(cap.Ages) && nob.Ages.SequenceEqual(ser.Ages);
        for (int m = 0; m < 360; m++)
        {
            foreach (var g in w.Regions) foreach (var p in g.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; }   // 全ての層の充足 1
            sim.DemographicStep();
        }
        Assert.True(Math.Abs(nob.Size / n0 - 1) > 1e-4, $"前提：人数が動いた（貴族 {n0:R}→{nob.Size:R}）");
        double kc = cap.Size / nob.Size / (c0 / n0), ks = ser.Size / nob.Size / (s0 / n0);
        Assert.True(Math.Abs(kc - 1) < 1e-9 && Math.Abs(ks - 1) < 1e-9, $"貴族に比べた人数が動いた：資本家 {kc:F6} 倍・使用人 {ks:F6} 倍（はじめの年齢の配列が同じ {same}）");
        Assert.True(same, "前提：はじめの年齢の配列が 3 つの層で同じ");
    }

    [Fact] public void T3_海外の州の資本家の器の産む力も男女半々の値() => ColonyIsHousehold(PopClass.Capitalist, "資本家");

    [Fact]
    public void T4_ほかの職業の層の女の割合は変わらない()
    {
        var sim = France(); var w = sim.World; var col = Colony(sim);
        foreach (var (id, name, pool) in Jobs)
        {
            foreach (var r in w.Regions) Same(pool, Of(r, id), w, $"{r.Name}の{name}");
            Same(pool, Of(col, id), w, $"海外の州の{name}の器");
        }
    }

    [Fact] public void T5_開幕の使用人の産む力は男女半々の家族の層の値() => HomeIsHousehold(Servant, "使用人");

    [Fact] public void T6_海外の州の使用人の器の産む力も男女半々の値() => ColonyIsHousehold(Servant, "使用人");
}
