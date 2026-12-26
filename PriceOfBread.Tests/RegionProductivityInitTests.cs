using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>試験だけの道具＝開幕の後に州の値打ちの倍を差し替える（本体は init だけ＝州を作る時の初期化子でしか書けない）。</summary>
internal static class RegionProductivityForTest
{
    private static readonly FieldInfo? Backing =
        typeof(Region).GetField("<ProductivityBonus>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

    public static void Set(Region r, double v)
    {
        Assert.NotNull(Backing);
        Backing!.SetValue(r, v);
    }

    /// <summary>r.ProductivityBonus *= f と同じ（f は先に評価され、読んだ値に掛ける）。</summary>
    public static void Mul(Region r, double f) => Set(r, r.ProductivityBonus * f);
}

/// <summary>(2324) 名簿 356：Region.ProductivityBonus は開幕の後に書けない＝型が閉じる。旧い保存（欄の名 ProductivityBonus）も読める。
/// ⚠突然変異「public 欄へ戻す」「set にする」で G1 赤・「MapOf の読み替えを外す」で G2 赤・「道具の本体を空にする」で G3 赤。</summary>
public class RegionProductivityInitTests
{
    [Fact]
    public void Region_ProductivityBonus_の書き口はinitだけ()
    {
        var p = typeof(Region).GetProperty("ProductivityBonus", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(p);
        var set = p!.SetMethod;
        Assert.True(set is not null && set.ReturnParameter.GetRequiredCustomModifiers().Any(t => t.FullName == "System.Runtime.CompilerServices.IsExternalInit"),
            "Region.ProductivityBonus の書き込みが init だけになっていない＝開幕の後に値打ちの倍を直に書ける");
    }

    [Fact]
    public void 試験の道具は値打ちの倍を入れられる()
    {
        var r = new Region { ProductivityBonus = 1.0 };
        RegionProductivityForTest.Set(r, 0.4);
        Assert.Equal(0.4, r.ProductivityBonus);
        RegionProductivityForTest.Mul(r, 2.5);
        Assert.Equal(0.4 * 2.5, r.ProductivityBonus);
    }

    /// <summary>G2：欄の名が旧い形（Region.ProductivityBonus）で書かれた保存を、新しい欄（自動の欄）へ読み戻す。</summary>
    [Fact]
    public void 旧い欄の名で書いた保存を読んで値が戻る()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83, coef: new Coefficients()) { DiplomacyFrozen = true };
        RegionProductivityForTest.Set(sim.Nations[0].World.Regions[0], 2.75);
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms);
        var bytes = ms.ToArray();
        var newKey = System.Text.Encoding.UTF8.GetBytes(typeof(Region).FullName + ".<ProductivityBonus>k__BackingField");
        var oldKey = System.Text.Encoding.UTF8.GetBytes(typeof(Region).FullName + ".ProductivityBonus");
        Assert.True(newKey.Length < 128 && oldKey.Length < 128);
        var from = new byte[] { (byte)newKey.Length }.Concat(newKey).ToArray();
        var to = new byte[] { (byte)oldKey.Length }.Concat(oldKey).ToArray();
        var at = IndexesOf(bytes, from);
        Assert.Single(at);   // 欄の一覧は型ごとに 1 回だけ書かれる
        var patched = bytes.Take(at[0]).Concat(to).Concat(bytes.Skip(at[0] + from.Length)).ToArray();
        var back = SaveGame.Load(new MemoryStream(patched));
        Assert.Equal(2.75, back.Nations[0].World.Regions[0].ProductivityBonus);
        Assert.Equal(1.0, back.Nations[1].World.Regions[0].ProductivityBonus, 12);
    }

    private static List<int> IndexesOf(byte[] hay, byte[] needle)
    {
        var r = new List<int>();
        for (int i = 0; i + needle.Length <= hay.Length; i++)
        {
            int j = 0;
            while (j < needle.Length && hay[i + j] == needle[j]) j++;
            if (j == needle.Length) r.Add(i);
        }
        return r;
    }
}
