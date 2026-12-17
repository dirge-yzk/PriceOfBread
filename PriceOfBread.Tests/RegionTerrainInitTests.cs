using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>試験だけの道具＝開幕の後に州の地形を差し替える（本体は init だけ＝州を作る時の初期化子でしか書けない）。</summary>
internal static class RegionTerrainForTest
{
    public static void Set(Region r, Terrain t)
    {
        var f = typeof(Region).GetField("<Terrain>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(f);
        f!.SetValue(r, t);
    }
}

/// <summary>(1977) 上書き 27 (b) ②：Region.Terrain は開幕の後に書けない（決まり 9）＝型が閉じる。
/// ⚠突然変異「public 欄へ戻す」「set にする」で T1 赤・「道具の本体を空にする」で T2 赤。</summary>
public class RegionTerrainInitTests
{
    [Fact]
    public void Region_Terrain_の書き口はinitだけ()
    {
        var p = typeof(Region).GetProperty("Terrain", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(p);
        var set = p!.SetMethod;
        Assert.True(set is not null && set.ReturnParameter.GetRequiredCustomModifiers().Any(t => t.FullName == "System.Runtime.CompilerServices.IsExternalInit"),
            "Region.Terrain の書き込みが init だけになっていない＝開幕の後に地形を直に書ける");
    }

    [Fact]
    public void 試験の道具は地形の値を入れられる()
    {
        var r = new Region { Terrain = Terrain.Plain };
        RegionTerrainForTest.Set(r, Terrain.Mountain);
        Assert.Equal(Terrain.Mountain, r.Terrain);
    }
}
