using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2180) c334rp 参照の値段の 1 本目（結果を変えない）の番人 G2。1783 年に開いている代わりの作り方は Catalog.OpenRecipes（静的な表）に載り、
/// Simulation.cs はそこから材料を読む。後から Simulation.cs に表の外の開いた作り方を足す／量を直に書くと赤になる。
/// ⚠突然変異（それぞれ赤になることを確かめる）：Simulation.cs の 1 行に表と違う量を直に書く（T1）／WeaponSuccessorGoods へ蒸気機関を戻す（T3）。
/// T2 は確かめの関数そのものが赤を出せることを、複製の表と作り手の一覧で示す（突然変異を試験の中に持つ）。</summary>
public class OpenRecipeTableTests
{
    // 門の行が無く材料が閉じた財を使うため 1783 年には動けない既定の外の作り方（設計 root1221_refprice 3-1）。表に載せない物の許可名は理由つきでここだけ。
    private static readonly string[] ClosedByMaterials = ["冷蔵の加工肉"];

    private static List<Producer> OpenAlternates(Region r)
    {
        var inputsOf = Catalog.Goods.ToDictionary(g => g.Id, g => g.Inputs.Length);
        return r.Producers.Where(p => p.RecipeName != "" && p.RecipeName != Simulation.HouseholdRecipeName && p.RecipeName != Improvement.ArtisanRecipeName
                && p.DiscoveryRow < 0 && p.OpenedByRow < 0 && p.SiteRow < 0
                && Catalog.Goods.First(g => g.Id == p.GoodId).Tier != GoodTier.Service
                && inputsOf[p.GoodId] > 0
                && !ClosedByMaterials.Contains(p.RecipeName))
            .ToList();
    }

    /// <summary>違反の一覧（空なら一致）。作り手の材料 ＝ 表の材料 ＋ 末尾の労働と高度労働（2 本）・表の全行に作り手がある。</summary>
    private static List<string> Violations(IEnumerable<Producer> open, (int Good, string Recipe, Input[] Materials)[] table)
    {
        var v = new List<string>();
        var list = open.ToList();
        foreach (var p in list)
        {
            var row = table.Where(t => t.Good == p.GoodId && t.Recipe == p.RecipeName).ToList();
            if (row.Count != 1) { v.Add($"表に無い開いた作り方：{p.GoodId}/{p.RecipeName}"); continue; }
            var mats = row[0].Materials;
            if (p.Inputs.Count != mats.Length + 2) { v.Add($"材料の数が違う：{p.RecipeName}"); continue; }
            for (int i = 0; i < mats.Length; i++)
                if (p.Inputs[i].GoodId != mats[i].GoodId || p.Inputs[i].QtyPerOutput != mats[i].QtyPerOutput) v.Add($"材料が違う：{p.RecipeName}[{i}]");
            if (p.Inputs[mats.Length].GoodId != Catalog.LaborId || p.Inputs[mats.Length + 1].GoodId != Catalog.AdvLaborId) v.Add($"末尾が労働と高度労働でない：{p.RecipeName}");
        }
        foreach (var t in table)
            if (!list.Any(p => p.GoodId == t.Good && p.RecipeName == t.Recipe)) v.Add($"表の行に作り手が無い：{t.Recipe}");
        return v;
    }

    private static Region Britain() => new MultiNationSim([NationConfig.Britain()], seed: 29).Nations[0].World.Region;

    [Fact]
    public void T1_開いた代わりの作り方は表の行と材料が一致する()
    {
        var open = OpenAlternates(Britain());
        Assert.True(open.Count >= 21, $"調べた作り手の数の下限（{open.Count}）");
        Assert.Empty(Violations(open, Catalog.OpenRecipes));
    }

    [Fact]
    public void T2_確かめは表のずれと表の外の作り方で赤を出す()
    {
        var open = OpenAlternates(Britain());
        var mutated = Catalog.OpenRecipes.Select(t => t.Recipe == "坩堝鋼" ? (t.Good, t.Recipe, new[] { new Input(t.Materials[0].GoodId, 2.5), t.Materials[1] }) : t).ToArray();
        Assert.NotEmpty(Violations(open, mutated));
        Assert.NotEmpty(Violations(open, Catalog.OpenRecipes.Where(t => t.Recipe != "麦の蒸留").ToArray()));
        var extra = open.Concat([new Producer { GoodId = Catalog.SteelId, RecipeName = "表に無い鋼", Inputs = [new Input(Catalog.IronId, 1.0), new Input(Catalog.LaborId, 1.0), new Input(Catalog.AdvLaborId, 1.0)] }]);
        Assert.NotEmpty(Violations(extra, Catalog.OpenRecipes));
    }

    [Fact]
    public void T3_蒸気機関に発見の門の印は立たない()
    {
        Assert.Equal(-1, Catalog.OpenedByRowOf(Catalog.SteamEngineId));
        Assert.True(Catalog.OpenedByRowOf(Catalog.RifleId) >= 0);
        Assert.True(Catalog.OpenedByRowOf(Catalog.ArtilleryId) >= 0);
        var steam = Britain().Producers.Where(p => p.GoodId == Catalog.SteamEngineId).ToList();
        Assert.NotEmpty(steam);
        Assert.All(steam, p => Assert.Equal(-1, p.OpenedByRow));
    }

    [Fact]
    public void T4_表の形は労働を持たず堆肥は畜産1_25()
    {
        Assert.Equal(21, Catalog.OpenRecipes.Length);
        Assert.Equal(21, Catalog.OpenRecipes.Select(t => (t.Good, t.Recipe)).Distinct().Count());
        Assert.All(Catalog.OpenRecipes, t => Assert.DoesNotContain(t.Materials, m => m.GoodId == Catalog.LaborId || m.GoodId == Catalog.AdvLaborId));
        var compost = Assert.Single(Catalog.OpenRecipes, t => t.Recipe == "堆肥");
        Assert.Equal(1.25, Assert.Single(compost.Materials).QtyPerOutput);   // (2183) c335rf 係数 CompostLivestockInput を消して表の行へ一本化（量は (2144) c324rs の 1.25 のまま）
    }
}
