using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>生産タブの札の字とレシピの式（表示の層の静的な関数）の番人。</summary>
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
    public void レシピの式は財名と量を掛けて半角のプラスでつなぎ_労働も書く()
    {
        int a = Catalog.Goods[0].Id, b = Catalog.Goods[1].Id;
        var inputs = new[] { new Input(a, 2.2), new Input(Catalog.LaborId, 0.5), new Input(b, 1.9784) };
        string t = GameViewModel.RecipeExpr(inputs);
        Assert.Equal($"{Catalog.Goods[a].Name}×2.2 + {Catalog.Goods[Catalog.LaborId].Name}×0.5 + {Catalog.Goods[b].Name}×1.978", t);
        Assert.Equal("", GameViewModel.RecipeExpr([]));
    }
}
