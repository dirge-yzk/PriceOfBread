using System.Linq;
using System.Reflection;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1839) c249tb2 売買方針の釦と命令と動詞が無い（事前登録 measurements/m1839_20261213_prereg_tb2.txt の G3・G4）。期待値は〈名が無い・動詞が不明〉＝エンジンの式を呼ばない。</summary>
public class TradeBiasUiRemovedTests
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [Fact]
    public void G3_生産の詳細のVMに売買方針の釦の命令も欄も無い_補助金と専売は残る()
    {
        var t = typeof(PriceOfBread.App.ViewModels.ProdDetail);
        foreach (var n in new[] { "BuyDearOn", "SellCheapOn", "TradeBias", "ToggleBuyDearCommand", "ToggleSellCheapCommand" })
            Assert.True(t.GetMember(n, All).Length == 0, n + " が ProdDetail に残っている");
        Assert.NotNull(t.GetProperty("SubsidyOn", All));
        Assert.NotNull(t.GetProperty("MonopolyOn", All));
        Assert.NotNull(t.GetProperty("ToggleSubsidyCommand", All));
        Assert.NotNull(t.GetProperty("ToggleMonopolyCommand", All));
    }

    [Fact]
    public void G4_Runnerに_bias_の動詞は無い_専売の動詞は残る()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        var w = sim.Nations[0].World;
        string gn = w.Region.Goods.First().Name;
        Assert.StartsWith("⚠不明な動作", PlayHarness.RunVerb(w, $"!bias {gn} 1"));
        Assert.DoesNotContain("!bias", PlayHarness.PromptsLine(w, w.SelfPower!));
        Assert.DoesNotContain("売買方針", PlayHarness.RunVerb(w, $"!bias {gn} 1"));
        Assert.StartsWith("専売", PlayHarness.RunVerb(w, $"!monopoly {gn} 入"));
    }
}
