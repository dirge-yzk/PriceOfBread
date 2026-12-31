using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2431) c388rfp 参照の値段を 1783 年に使える作り方の費用から解く式の番人（事前登録 measurements/m2431_20270101_prereg_rfp.txt の G1・G3〜G6）。
/// 〈開いているか〉は式の判定を借りず、開幕の世界の作り手に Discovery.Gate を当てて試験の中で導く。突然変異の表は同じ事前登録の [5]。</summary>
public class RefPriceOpenRecipeTests
{
    private static readonly string[] Moved = ["鋼", "機械", "蒸気機関", "線路", "紙", "キニーネ", "火砲", "小銃", "軍艦", "時計", "肥料", "書籍", "新聞"];

    private static bool Made(GoodDef g) => g.Tier != GoodTier.Service && g.Inputs.Length > 0;

    /// <summary>1 段目（既定の作り方だけ・門を読まない）を、式とは別に書いた輪で解く。</summary>
    private static double[] Stage1ByTest()
    {
        var rp = Catalog.Goods.Select(g => g.Tier == GoodTier.Service ? Catalog.ServiceRefPrice(g.Id) : 0.34 + Catalog.FarmLaborPerOutputOf(g.Id) * 0.5).ToArray();
        for (int k = 0; k < 60; k++)
            foreach (var g in Catalog.Goods.Where(Made))
                rp[g.Id] = 0.06 + Catalog.LaborPerOutputOf(g.Id) * 0.5 + Catalog.AdvLaborPerOutput(g.Id) * 0.8 + g.Inputs.Sum(i => i.QtyPerOutput * rp[i.GoodId]);
        return rp;
    }

    [Fact]
    public void G1_参照は開いた作り方の費用の最小で_開いた作り方の無い財は1段目()
    {
        var r = new MultiNationSim([NationConfig.Britain()], seed: 29).Nations[0].World.Region;
        var none = new bool[Catalog.Discoveries.Length];
        var gated = r.Producers.Where(p => Made(Catalog.Goods[p.GoodId]) && p.RecipeName != Simulation.HouseholdRecipeName && p.RecipeName != Improvement.ArtisanRecipeName
                                           && Discovery.Gate(r, p, none) == 1.0).ToList();
        var makeable = Catalog.Goods.Where(g => !Made(g)).Select(g => g.Id).ToHashSet();
        while (gated.Where(p => p.Inputs.All(i => makeable.Contains(i.GoodId))).Count(p => makeable.Add(p.GoodId)) > 0) { }
        var live = gated.Where(p => p.Inputs.All(i => makeable.Contains(i.GoodId))).ToLookup(p => p.GoodId);

        var rp = Catalog.RefPrices;
        var stage1 = Stage1ByTest();
        int open = 0, closed = 0;
        foreach (var g in Catalog.Goods.Where(Made))
        {
            if (!live.Contains(g.Id))
            {
                closed++;
                Assert.True(Math.Abs(rp[g.Id] / stage1[g.Id] - 1) <= 1e-9, $"1783 年に作れない財 {g.Name}：{rp[g.Id]} ≠ 1 段目 {stage1[g.Id]}");
                continue;
            }
            open++;
            var costs = live[g.Id].Select(p => (p.RecipeName, Cost: Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * rp[i.GoodId]))).ToList();
            Assert.All(costs, c => Assert.True(rp[g.Id] <= c.Cost * (1 + 1e-9), $"{g.Name}：参照 {rp[g.Id]} が開いた作り方〈{c.RecipeName}〉の費用 {c.Cost} より高い"));
            Assert.True(costs.Any(c => Math.Abs(rp[g.Id] / c.Cost - 1) <= 1e-9), $"{g.Name}：参照 {rp[g.Id]} がどの開いた作り方の費用とも違う（{string.Join("・", costs)}）");
        }
        Assert.True(open >= 50 && closed >= 10, $"調べた財が少ない（開いた財 {open}・作れない財 {closed}）");
    }

    [Theory]
    [InlineData("鋼", 4.6475)]
    [InlineData("機械", 4.6125)]
    [InlineData("蒸気機関", 4.1194)]
    [InlineData("線路", 2.1135)]
    [InlineData("紙", 0.8660)]
    [InlineData("キニーネ", 1.1360)]
    [InlineData("火砲", 2.3300)]
    [InlineData("小銃", 2.1890)]
    [InlineData("軍艦", 3.1800)]
    [InlineData("時計", 1.7491)]
    [InlineData("肥料", 0.7410)]
    [InlineData("書籍", 0.7590)]
    [InlineData("新聞", 1.9121)]
    public void G3_名指しの値(string good, double expected)
    {
        double now = Catalog.RefPrices[Catalog.Goods.Single(g => g.Name == good).Id];
        Assert.True(Math.Abs(now - expected) <= 5e-4, $"{good}：{now} ≠ {expected}");
    }

    private static GoodDef[] ScaleDefault(int good, double k)
        => Catalog.Goods.Select(g => g.Id == good ? g with { Inputs = g.Inputs.Select(i => new Input(i.GoodId, i.QtyPerOutput * k)).ToArray() } : g).ToArray();

    [Fact]
    public void G4_閉じた作り方の量は参照を動かさず_開いた作り方の量は動かす()
    {
        var rp = Catalog.RefPrices;
        Assert.Equal(rp, Catalog.ComputeRefPrices(Catalog.Goods, Catalog.OpenRecipes));
        Assert.Equal(rp[Catalog.PaperId], Catalog.ComputeRefPrices(ScaleDefault(Catalog.PaperId, 1.5), Catalog.OpenRecipes)[Catalog.PaperId]);
        Assert.Equal(rp[Catalog.SteelId], Catalog.ComputeRefPrices(ScaleDefault(Catalog.SteelId, 0.5), Catalog.OpenRecipes)[Catalog.SteelId]);
        var moreHemp = Catalog.OpenRecipes.Select(t => t.Recipe == "ぼろ布製紙" ? (t.Good, t.Recipe, new[] { new Input(Catalog.HempId, 1.5) }) : t).ToArray();
        Assert.Equal(1.136, Catalog.ComputeRefPrices(Catalog.Goods, moreHemp)[Catalog.PaperId], 9);   // 0.06＋0.25＋0.016＋1.5×0.54
    }

    [Fact]
    public void G5_既定の作り方の値から動く財は13だけで_ほかはビット単位で同じ()
    {
        var stage1 = Catalog.ComputeRefPrices(Catalog.Goods, []);
        var rp = Catalog.RefPrices;
        Assert.All(rp, p => Assert.True(double.IsFinite(p) && p > 0));
        Assert.Equal(Moved, Catalog.Goods.Where(g => BitConverter.DoubleToInt64Bits(rp[g.Id]) != BitConverter.DoubleToInt64Bits(stage1[g.Id])).Select(g => g.Name));
    }

    [Fact]
    public void G6_1783年に作れない材料の作り方は安くても選ばれない()
    {
        double Paper(int material) => Catalog.ComputeRefPrices(Catalog.Goods, [.. Catalog.OpenRecipes, (Catalog.PaperId, "試しの紙", new[] { new Input(material, 0.01) })])[Catalog.PaperId];
        Assert.Equal(Catalog.RefPrices[Catalog.PaperId], Paper(Catalog.RubberId));   // ゴムは加硫ゴムの発見まで誰も作れない
        Assert.Equal(0.3314, Paper(Catalog.HempId), 9);                              // 0.06＋0.25＋0.016＋0.01×0.54
    }
}
