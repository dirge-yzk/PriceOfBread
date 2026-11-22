using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>生産タブの札の字と費用の塊の見出し（表示の層の静的な関数）の番人。</summary>
public class ProductionCardTextTests
{
    [Fact]
    public void 稼働の字は棟があれば割合で終わり_棟が0なら横線()
    {
        Assert.EndsWith("%", GameViewModel.RunningText(3, 0.45));
        Assert.StartsWith("稼働", GameViewModel.RunningText(3, 0.0));
        Assert.EndsWith("%", GameViewModel.RunningText(1, 1.0));
        Assert.Equal("稼働—", GameViewModel.RunningText(0, 0.7));
    }

    [Fact]
    public void レシピ名は材料の財名を全角のプラスでつなぎ_数と労働を含まない()
    {
        int a = Catalog.Goods[0].Id, b = Catalog.Goods[1].Id;
        var items = new[]
        {
            new ProductionDiag.CostItem(a, 2.2, 1, 2.2, false, 1),
            new ProductionDiag.CostItem(Catalog.LaborId, 0.5, 1, 0.5, true, 1),
            new ProductionDiag.CostItem(b, 1.978, 1, 1.978, false, 1),
        };
        string t = GameViewModel.RecipeTitle(items);
        Assert.Equal(Catalog.Goods[a].Name + "＋" + Catalog.Goods[b].Name, t);
        Assert.DoesNotContain("×", t);
        Assert.DoesNotContain("2.2", t);
        Assert.Equal("", GameViewModel.RecipeTitle([]));
    }
}
