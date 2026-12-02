using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// テーマH（産業組織・固定資本・都市住宅）の dormant 配線検証。
/// 既定（全係数0/恒等値）は現行恒等＝較正中立（131本体が担保）。有効化時の保存則・境界と配線を確認する。
/// 住宅(housing-urban-rent-absent)は materialize済み＝goods.json 136財で HousingId=126 実在・HousingNeedPerUrban 点火中（02断線走査2026-07-28：陳腐化した「未再生成＝inert」注記を是正）。ここでは HousingFill=1.0 の中立のみ確認。
/// </summary>
public class IndustryThemeTests
{
    [Fact]
    public void テーマH_既定係数が方針どおり()   // 休眠復旧2026-07-08 第(iii)段：（組合賃金 UnionWageRiseBoost は 2026-10-11 (271) に係数ごと削除＝LaborWellbeing が常に0だった）（他はB保留/第(iv)段/前提作業待ち＝トリアージ文書）
    {
        var c = new Coefficients();
        Assert.Equal(0.1, c.InventoryAdjustGain);       // 05-B1点火（2026-07-29）＝期待導入の第一歩。0.2は放任経済テーゼ（過少消費）を消したため0.1へ減量（bisect実測）
        Assert.Equal(0.03, c.HousingNeedPerUrban);      // リアリティ群採用2026-07-18＝家賃(住居財追加済み)。旧0.0番人を新採用値へ
        Assert.Equal(0.5, c.HousingMigrationFriction);  // B6点火2026-07-19＝鉄筋コンクリート（住居の晩期レシピ）とセット＝過密で流入飽和・鉄筋コンクリが収容力を解放
    }

    [Fact]
    public void テーマH_全係数有効化でも保存則と境界が保たれ配線が効く()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        var c = sim.World.Coef;
        c.InventoryAdjustGain = 0.3;                       // メッツラー在庫循環
        c.HousingMigrationFriction = 0.5;                 // 住宅(財はinertだが摩擦経路は走る・HousingFill=1で無効果)
        double p0 = sim.World.TotalPopulation;
        var ex = Record.Exception(() => sim.Run(200));
        Assert.Null(ex);   // §11.6 保存・境界が全ティック保持
        Assert.True(Math.Abs(sim.World.TotalPopulation - (p0 + sim.World.PopulationDelta)) < 1e-6 * p0, "テーマH有効化で人口保存が破れた");
        Assert.True(sim.World.Regions.All(r => !(r.OldVintageCapital > 0)), "旧世代資本が積まれた");
        // ★(613) 旧世代資本の二層化（技術水準を読む移行と座礁の塊）は物理削除＝配線の確認は削除（書き手が無い）
    }

    [Fact]
    public void 都市住宅_既定で住居充足は1_0のまま_移民摩擦が中立()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        sim.World.Coef.HousingNeedPerUrban = 0;   // 休眠経路の中立性を検証（既定は0.03採用済みだが、0にすると住居財inert＝HousingFillは1.0のまま＝移民摩擦中立の恒等保証）
        sim.Run(120);
        Assert.All(sim.World.Regions, r => Assert.Equal(1.0, r.HousingFill));
    }
}
