using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>試験だけの道具＝開幕の後に州の生産性の欄を差し替える（本体は init だけ＝州を作る時の初期化子でしか書けない）。</summary>
internal static class RegionProductivityForTest
{
    public static void Set(Region r, double v)
    {
        var f = typeof(Region).GetField("<ProductivityBonus>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(f);
        f!.SetValue(r, v);
    }
}

/// <summary>(2205) 名簿 356：Region.ProductivityBonus は開幕の後に書けない（地理の不変）＝型が閉じる。前例 RegionTerrainInitTests。
/// ⚠突然変異 M1「public の set へ戻す」で T1 赤・M2「道具の本体を空にする」で T2 赤。T3＝新しい欄の形でセーブの往復が値を保つ。</summary>
public class RegionProductivityInitTests
{
    [Fact]
    public void Region_ProductivityBonus_の書き口はinitだけ()
    {
        var p = typeof(Region).GetProperty("ProductivityBonus", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(p);
        var set = p!.SetMethod;
        Assert.True(set is not null && set.ReturnParameter.GetRequiredCustomModifiers().Any(t => t.FullName == "System.Runtime.CompilerServices.IsExternalInit"),
            "Region.ProductivityBonus の書き込みが init だけになっていない＝開幕の後に生産性を直に書ける");
    }

    [Fact]
    public void 試験の道具は生産性の値を入れられる()
    {
        var r = new Region { ProductivityBonus = 1.0 };
        RegionProductivityForTest.Set(r, 0.3);
        Assert.Equal(0.3, r.ProductivityBonus);
    }

    [Fact]
    public void セーブの往復で州の生産性が保たれる()
    {
        var sim1 = new MultiNationSim([NationConfig.France(), NationConfig.Japan()], seed: 7);
        var r1 = sim1.Nations[0].World.Regions[0];
        RegionProductivityForTest.Set(r1, 0.3);
        using var ms = new MemoryStream();
        SaveGame.Save(sim1, ms);
        ms.Position = 0;
        var sim2 = SaveGame.Load(ms);
        Assert.Equal(0.3, sim2.Nations[0].World.Regions[0].ProductivityBonus);
        Assert.Equal(sim1.Nations[1].World.Regions[0].ProductivityBonus, sim2.Nations[1].World.Regions[0].ProductivityBonus);
    }
}
