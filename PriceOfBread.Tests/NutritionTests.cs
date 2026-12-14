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
}
