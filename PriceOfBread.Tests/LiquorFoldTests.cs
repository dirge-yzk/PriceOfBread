using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2001) c288sk ビールと蒸留酒を 1 つの財〈酒〉に畳んだ線の機構の試験（事前登録 measurements/m2001_20261217_prereg_sk.txt の §7・台帳 A108 ②）。
/// 期待は手で書く（Catalog や goods.json から作らない）。盤面は試験の中で英国の世界を建てる。
/// ⚠突然変異（それぞれ赤になることを確かめた・measurements/m2001_20261217_mut/）：M1 物品税の配列に酒を 2 度→S2 赤／M2 家内工業の配列に酒を 2 度→S2 赤／
///   M3 麦の蒸留の行を落とす→S1 赤／M4 傷みの率 0.06→S3 赤／M5 必要 0.12→S3 赤／M6（追記 2）傷みの段で酒を飛ばす→S3 赤。</summary>
public class LiquorFoldTests
{
    private static World Britain() => new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;

    [Fact]
    public void S1_酒の作り手は醸造所と3つの蒸留の製法と家内工業を持ち名は読み口で引ける()
    {
        var r = Britain().Regions[0];
        var keys = r.Producers.Where(p => p.GoodId == Catalog.LiquorId).Select(p => p.RecipeName).OrderBy(k => k, StringComparer.Ordinal).ToList();
        var want = new[] { "", "ジャガイモ蒸留酒", "家内工業", "米の蒸留", "麦の蒸留" }.OrderBy(k => k, StringComparer.Ordinal).ToList();
        Assert.Equal(want, keys);
        Assert.Equal("醸造所", Catalog.RecipeLabel(Catalog.LiquorId, ""));
        foreach (var k in new[] { "麦の蒸留", "ジャガイモ蒸留酒", "米の蒸留" }) Assert.Equal(k, Catalog.RecipeLabel(Catalog.LiquorId, k));
        var brew = r.Producers.Single(p => p.GoodId == Catalog.LiquorId && p.RecipeName == "");
        var still = r.Producers.Single(p => p.GoodId == Catalog.LiquorId && p.RecipeName == "麦の蒸留");
        Assert.Equal(0.5, brew.Inputs.Single(i => i.GoodId == Catalog.WheatId).QtyPerOutput, 12);   // 醸造所＝麦 0.5（旧ビールの行）
        Assert.Equal(0.5, still.Inputs.Single(i => i.GoodId == Catalog.WheatId).QtyPerOutput, 12);  // 麦の蒸留＝麦 0.5（(2161) c330r2 0.25 刻み・旧 0.6＝旧蒸留酒の行）
        Assert.Equal(1.8 / 1.9, still.Productivity / brew.Productivity, 12);
        Assert.Contains(still.Inputs, i => i.GoodId == Catalog.LaborId && i.QtyPerOutput > 0);   // 工場の作り手＝労働を買う
    }

    [Fact]
    public void S2_物品税と家内工業の配列は酒を1度だけ数える()
    {
        Assert.Equal(1, World.ExciseGoods.Count(g => g == Catalog.LiquorId));
        Assert.Equal(1, Simulation.HouseholdGoods.Count(g => g == Catalog.LiquorId));
        Assert.Equal(World.ExciseGoods.Length, World.ExciseGoods.Distinct().Count());
        Assert.Equal(Simulation.HouseholdGoods.Length, Simulation.HouseholdGoods.Distinct().Count());
        Assert.DoesNotContain(Catalog.Goods, g => g.Name is "ビール" or "蒸留酒");
        Assert.Equal("酒", Catalog.Goods[Catalog.LiquorId].Name);
        Assert.Equal(0, World.StateMonopolyStepOf[Catalog.LiquorId]);   // 専売の梯子の最初の群
        var r = Britain().Regions[0];
        Assert.Equal(1, r.Producers.Count(p => p.GoodId == Catalog.LiquorId && p.RecipeName == "家内工業"));
        Assert.Equal(1, r.Goods.Count(g => g.Id == Catalog.LiquorId));
    }

    [Fact]
    public void S3_酒の傷みの率と必要と弾力は必要の重みの平均で月の経済の傷みの道で在庫が率どおり減る()
    {
        // 手の値：必要 0.12＋0.05・弾力 (0.12×0.7＋0.05×0.6)÷0.17＝0.6706→0.67・傷み (0.12×0.06＋0.05×0.005)÷0.17＝0.0438→0.044
        Assert.Equal(0.044, Catalog.WearRatePerMonthOf(Catalog.LiquorId));
        Assert.Equal(0.17, Catalog.Goods[Catalog.LiquorId].BaseNeed);
        Assert.Equal(0.67, Catalog.Goods[Catalog.LiquorId].Elasticity);
        var w = Britain(); var r = w.Regions[0];
        var g = r.Goods.Single(x => x.Id == Catalog.LiquorId);
        Assert.Equal(0.044, g.WearRatePerMonth);
        Assert.Equal(0.17, g.BaseNeed);
        Assert.False(Catalog.IsRefrigerable(Catalog.LiquorId));   // 冷蔵の減らしは酒に効かない
        // 実際の在庫の減りの道（EconomyStep.Run の傷みの段）を 1 か月動かし、その月に腐った量（SpoilLog の最新）を読む
        var m = r.Markets[Catalog.LiquorId];
        m.Stock = 1000.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(44.0, m.SpoilLog[(m.SpoilIdx + 11) % 12], 9);   // 1000×0.044＝44 が 1 か月で傷む
    }
}
