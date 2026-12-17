using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>塊1 段1a/1b（Nutrition配線と動物性タンパクの食料化・docs/20260830/20260830_塊1）のON経路検証。
/// 「ゲート緑≠機構が働いた」＝ギッフェンの創発（肉高騰→需要がパン/芋へ流れる）を双子シムで直接観測する。</summary>
public class NutritionTests
{
    [Fact]
    public void 既定は休眠で栄養データは配線済み()
    {
        // goods.json の nutrition 列＝加工肉63/干物64のみ1.0（dumpgoods再生成2026-08-31）
        Assert.Equal(1.0, Catalog.Goods[Catalog.PreservedMeatId].Nutrition);
        Assert.Equal(1.0, Catalog.Goods[Catalog.DriedFishId].Nutrition);
        Assert.Equal(1.0, Catalog.Goods[Catalog.BreadId].Nutrition);   // (1565) 主食 5 財は Nutrition 1.0（腹の口・×1.0 で恒等）
    }

    /// <summary>(1917) c269mt TD3＝台帳 A095 ② の番人：栄養は 1 単位 1.0 のまま（1 単位＝熱量の等しい量）。食の 8 財（手書き）だけが正で、全て 1.0。</summary>
    [Fact]
    public void TD3_食の8財の栄養は全て1()
    {
        string[] food = ["パン", "加工肉", "干物", "缶詰", "米", "野菜", "ジャガイモ", "トウモロコシ"];
        int positive = 0;
        foreach (var g in Catalog.Goods)
        {
            if (System.Array.IndexOf(food, g.Name) >= 0) Assert.True(g.Nutrition == 1.0, $"{g.Name} の栄養 {g.Nutrition}（1.0 のはず）");
            else Assert.True(!(g.Nutrition > 0.0), $"{g.Name} の栄養 {g.Nutrition}（食の 8 財の外は正でない＝目録の既定は −1）");
            if (g.Nutrition > 0) positive++;
        }
        Assert.Equal(8, positive);
    }
}
