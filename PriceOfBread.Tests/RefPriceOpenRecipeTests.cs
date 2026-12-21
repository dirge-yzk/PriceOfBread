using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2183) c335rf 参照の値段の 2 本目（式を 2 段にする・設計 D:/PoB_work/spare_1205/root1221_refprice.md 3-3）の機構の番人。
/// G1：開いた作り方を持つ財の参照は、開いた作り方の費用の最小に等しい。開いているかは式の判定を借りず、開幕の世界の作り手に
///     Discovery.Gate（国ごとの既知を読まない＝既知の表を全て偽で渡す）を当て、試験の中で材料の輪を回して導く。開いた作り方の無い財は、試験の中で別に解いた 1 段目の値。
/// G3：名指しの値（数を直に書く・事前登録 measurements/m2183_20261222_prereg_rf.txt の予言の値）。
/// M4：閉じた作り方の量を動かしても参照は動かず、開いた作り方の量を動かすと動く（式に別の表を渡す）。
/// ⚠突然変異（scripts/instruments/c335rf/mutate.py）：M1 閉じた既定を候補に戻す→G3（と G1）赤／M2 作り方の表を空に→G3 赤／M3 既定が開いていれば既定→G1 赤。</summary>
public class RefPriceOpenRecipeTests
{
    private static Region Britain() => new MultiNationSim([NationConfig.Britain()], seed: 29).Nations[0].World.Region;

    private static bool Excluded(Producer p)
        => p.RecipeName == Simulation.HouseholdRecipeName || p.RecipeName == Improvement.ArtisanRecipeName
           || Catalog.Goods[p.GoodId].Tier == GoodTier.Service || Catalog.Goods[p.GoodId].Inputs.Length == 0;

    /// <summary>試験の側の 1 段目（既定の作り方だけ・門を読まない）＝式の写しではなく、試験の中で別に書いた緩和の輪。</summary>
    private static double[] Stage1ByTest()
    {
        var g = Catalog.Goods;
        var rp = new double[g.Length];
        for (int i = 0; i < g.Length; i++)
            rp[i] = g[i].Tier == GoodTier.Service ? Catalog.ServiceRefPrice(i)
                  : g[i].Inputs.Length == 0 ? Catalog.RgoVa + Catalog.FarmLaborPerOutputOf(i) * Catalog.ServiceRefPrice(Catalog.FarmLaborId)
                  : Catalog.FactoryVa;
        for (int k = 0; k < 60; k++)
            for (int i = 0; i < g.Length; i++)
            {
                if (g[i].Tier == GoodTier.Service || g[i].Inputs.Length == 0) continue;
                double c = Catalog.FactoryVa + Catalog.LaborPerOutputOf(i) * 0.5 + Catalog.AdvLaborPerOutput(i) * 0.8;
                foreach (var inp in g[i].Inputs) c += inp.QtyPerOutput * rp[inp.GoodId];
                rp[i] = c;
            }
        return rp;
    }

    [Fact]
    public void G1_開いた財の参照は開いた作り方の費用の最小で閉じた財は1段目()
    {
        var r = Britain();
        var none = new bool[Catalog.Discoveries.Length];
        var gated = r.Producers.Where(p => !Excluded(p) && Discovery.Gate(r, p, none) == 1.0).ToList();
        var open = new bool[Catalog.Goods.Length];
        foreach (var g in Catalog.Goods) open[g.Id] = g.Tier == GoodTier.Service || g.Inputs.Length == 0;
        var live = new List<Producer>();
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var p in gated)
                if (!live.Contains(p) && p.Inputs.All(i => open[i.GoodId])) { live.Add(p); if (!open[p.GoodId]) open[p.GoodId] = true; grew = true; }
        }
        var rp = Catalog.RefPrices;
        var stage1 = Stage1ByTest();
        int openChecked = 0, closedChecked = 0;
        foreach (var g in Catalog.Goods)
        {
            if (g.Tier == GoodTier.Service || g.Inputs.Length == 0) continue;
            var cands = live.Where(p => p.GoodId == g.Id).ToList();
            if (cands.Count == 0)
            {
                Assert.False(open[g.Id]);
                Assert.True(Math.Abs(rp[g.Id] - stage1[g.Id]) <= 1e-9 * stage1[g.Id], $"閉じた財 {g.Name}：{rp[g.Id]} ≠ 1 段目 {stage1[g.Id]}");
                closedChecked++;
                continue;
            }
            double min = cands.Min(p => Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * rp[i.GoodId]));
            Assert.True(Math.Abs(rp[g.Id] - min) <= 1e-9 * min, $"開いた財 {g.Name}：{rp[g.Id]} ≠ 開いた作り方の最小 {min}（{string.Join("・", cands.Select(p => p.RecipeName))}）");
            openChecked++;
        }
        Assert.True(openChecked >= 50, $"調べた開いた財の数の下限（{openChecked}）");
        Assert.True(closedChecked >= 10, $"調べた閉じた財の数の下限（{closedChecked}）");
    }

    [Theory]
    [InlineData(Catalog.PaperId, 0.866)]
    [InlineData(Catalog.SteelId, 4.6475)]
    [InlineData(Catalog.RifleId, 2.189)]
    [InlineData(Catalog.ArtilleryId, 2.33)]
    [InlineData(Catalog.FertilizerId, 0.741)]
    [InlineData(Catalog.QuinineId, 1.136)]
    [InlineData(Catalog.MachineryId, 4.6125)]
    public void G3_名指しの値(int good, double expected)
        => Assert.True(Math.Abs(Catalog.RefPrices[good] - expected) <= 5e-4, $"{Catalog.Goods[good].Name}：{Catalog.RefPrices[good]} ≠ {expected}");

    [Fact]
    public void M4_閉じた作り方の量は参照を動かさず開いた作り方の量は動かす()
    {
        var baseRp = Catalog.ComputeRefPrices(Catalog.Goods, Catalog.OpenRecipes);
        var paper = Catalog.Goods[Catalog.PaperId];
        Assert.True(Catalog.DefaultDiscoveryRowOf(Catalog.PaperId) >= 0, "紙の既定（木材パルプ製紙）は 1783 年に閉じている前提");
        var goodsMut = Catalog.Goods.Select(g => g.Id == Catalog.PaperId ? g with { Inputs = g.Inputs.Select(i => new Input(i.GoodId, i.QtyPerOutput * 1.5)).ToArray() } : g).ToArray();
        var closedMoved = Catalog.ComputeRefPrices(goodsMut, Catalog.OpenRecipes);
        Assert.Equal(baseRp[Catalog.PaperId], closedMoved[Catalog.PaperId]);
        var tableMut = Catalog.OpenRecipes.Select(t => t.Recipe == "ぼろ布製紙" ? (t.Good, t.Recipe, t.Materials.Select(i => new Input(i.GoodId, i.QtyPerOutput * 1.5)).ToArray()) : t).ToArray();
        var openMoved = Catalog.ComputeRefPrices(Catalog.Goods, tableMut);
        Assert.True(openMoved[Catalog.PaperId] > baseRp[Catalog.PaperId] + 1e-6, $"開いた作り方の量で紙の参照が動かない（{openMoved[Catalog.PaperId]}）");
        Assert.Equal(baseRp, Catalog.RefPrices);
    }

    /// <summary>記録の台本の口（環境変数 POB_REFDUMP に道があれば、旧の式〔作り方の表を空で渡す＝1 段目〕と新の式の全ての財を書く）。門ではない。</summary>
    [Fact]
    public void Dump_旧と新の参照の表()
    {
        var path = Environment.GetEnvironmentVariable("POB_REFDUMP");
        if (string.IsNullOrEmpty(path)) return;
        var oldRp = Catalog.ComputeRefPrices(Catalog.Goods, []);
        var newRp = Catalog.RefPrices;
        var lines = new List<string> { "id\tgood\told\tnew\tratio\tbitSame" };
        foreach (var g in Catalog.Goods)
            lines.Add($"{g.Id}\t{g.Name}\t{oldRp[g.Id]:R}\t{newRp[g.Id]:R}\t{newRp[g.Id] / oldRp[g.Id]:F4}\t{(BitConverter.DoubleToInt64Bits(oldRp[g.Id]) == BitConverter.DoubleToInt64Bits(newRp[g.Id]) ? 1 : 0)}");
        System.IO.File.WriteAllText(path, string.Join("\n", lines) + "\n");
    }
}
