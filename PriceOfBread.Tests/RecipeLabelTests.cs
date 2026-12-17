using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1991) c286rn レシピの名の番人（恒等の線）。名の持ち主は財の定義の欄 <see cref="GoodDef.BaseRecipeName"/> と発見の表の製法の行の 2 つだけで、
/// 画面は <see cref="Catalog.RecipeLabel"/> の 1 つの口から読む。作り手の鍵（Producer.RecipeName）は変えない＝基本の作り方は鍵が空のまま。
/// 世界は標準の 5 か国（古い試験の世界は原料の作り手の鍵が空なので対象外）。期待は names.tsv や欄の値から作らず、構造の主張と手で書いた集合で持つ。</summary>
public class RecipeLabelTests
{
    private static List<Producer> AllProducers()
    {
        var all = new List<Producer>();
        foreach (var cfg in new[] { NationConfig.Britain(), NationConfig.France(), NationConfig.Japan(), NationConfig.America(), NationConfig.Russia() })
        {
            var w = new Simulation(cfg.ToScenario(41), new NullAgent()).World;
            foreach (var r in w.Regions) all.AddRange(r.Producers);
        }
        return all;
    }

    // 名を付ける対象＝役務でない財と労働力（農業労働力・教育・医療・行政・上下水道ほかの役務は盤に出ない＝名を付けない・summary §1-2）
    private static bool Named(int g) => Catalog.Goods[g].Tier != GoodTier.Service || g == Catalog.LaborId;

    private static readonly int[] ProcessRowGoods = [Catalog.SteelId, Catalog.PaperId, Catalog.QuinineId, Catalog.FertilizerId];

    [Fact]
    public void T2_全ての作り手で口の返す名が空でない()
    {
        var ps = AllProducers();
        Assert.True(ps.Count > 300);
        foreach (var p in ps.Where(p => Named(p.GoodId)))
            Assert.False(string.IsNullOrEmpty(Catalog.RecipeLabel(p.GoodId, p.RecipeName)), $"{Catalog.Goods[p.GoodId].Name}（鍵 '{p.RecipeName}'）");
    }

    [Fact]
    public void T3_同じ財の中で違う鍵が同じ名に写らない()
    {
        var ps = AllProducers();
        int groups = 0;
        foreach (var g in ps.GroupBy(p => p.GoodId))
        {
            var keys = g.Select(p => p.RecipeName).Distinct().ToList();
            var labels = keys.Select(k => Catalog.RecipeLabel(g.Key, k)).ToList();
            Assert.Equal(keys.Count, labels.Distinct().Count());
            if (keys.Count > 1) groups++;
        }
        Assert.True(groups >= 20, $"鍵が複数ある財 {groups}");
    }

    [Fact]
    public void T4_名は2字以上()
    {
        var ps = AllProducers();
        foreach (var p in ps.Where(p => Named(p.GoodId)))
            Assert.True(Catalog.RecipeLabel(p.GoodId, p.RecipeName).Length >= 2, $"{Catalog.Goods[p.GoodId].Name}（鍵 '{p.RecipeName}'）");
        foreach (var d in Catalog.Goods)
            Assert.True(d.BaseRecipeName.Length == 0 || d.BaseRecipeName.Length >= 2, d.Name);
    }

    [Fact]
    public void T5_製法の行がある財は欄が空()
    {
        var rows = Catalog.Discoveries.Where(d => d.Field == DiscoveryField.Process && d.Recipe.Length == 0).Select(d => d.Good).Distinct().OrderBy(x => x).ToArray();
        Assert.Equal(ProcessRowGoods.OrderBy(x => x).ToArray(), rows);   // 手で書いた集合（鋼・紙・キニーネ・肥料）
        foreach (int g in rows) Assert.Equal("", Catalog.Goods[g].BaseRecipeName);
    }

    [Fact]
    public void T6_欄に名があるのは鍵が空の基本の作り手が居る財だけ()
    {
        var ps = AllProducers();
        var baseGoods = ps.Where(p => p.RecipeName.Length == 0).Select(p => p.GoodId).ToHashSet();
        int named = 0;
        foreach (var d in Catalog.Goods)
            if (d.BaseRecipeName.Length > 0)
            {
                named++;
                Assert.Contains(d.Id, baseGoods);
            }
        Assert.Equal(72, named);   // 工場の財 71＋労働力（手で書いた件数）・(2001) c288sk 蒸留酒の〈麦の蒸留〉が鍵つきの作り手へ移って 73→72
    }

    [Fact]
    public void T7_工場の財の基本の作り手は鍵が空()
    {
        var ps = AllProducers();
        int checkedGoods = 0;
        foreach (var g in ps.Where(p => Catalog.Goods[p.GoodId].Inputs.Length > 0 && Named(p.GoodId)).GroupBy(p => p.GoodId))
        {
            Assert.Contains(g, p => p.RecipeName.Length == 0);
            checkedGoods++;
        }
        Assert.True(checkedGoods >= 60, $"調べた財 {checkedGoods}");
    }
}
