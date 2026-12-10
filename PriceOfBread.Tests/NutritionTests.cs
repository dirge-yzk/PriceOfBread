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
        var c = new Coefficients();
        Assert.Equal(0.0, c.FoodIncludesAnimalProtein); // 休眠温存（英常勝復活のため＝負帰還とセットで再挑戦）
        // goods.json の nutrition 列＝加工肉63/干物64のみ1.0（dumpgoods再生成2026-08-31）
        Assert.Equal(1.0, Catalog.Goods[Catalog.PreservedMeatId].Nutrition);
        Assert.Equal(1.0, Catalog.Goods[Catalog.DriedFishId].Nutrition);
        Assert.Equal(1.0, Catalog.Goods[Catalog.BreadId].Nutrition);   // (1565) 主食 5 財は Nutrition 1.0（腹の口・×1.0 で恒等）
        // 再配分率＝データ導出（(1772) c229ra 缶詰に栄養 1.0＝(0.12+0.10+0.10)/1.10=0.291・旧 0.22/1.10=0.2）
        Assert.Equal(0.32 / 1.10, Catalog.AnimalNutritionNeedRatio, 2);
    }

    [Fact]
    public void ギッフェンの創発_肉が高騰すると需要がパンへ流れゲート0では流れない()
    {
        // ⚠絶対比較（ON vs OFF）は物差し違い＝ONは主食BaseNeedの×0.8再配分（総食料の中立化）で基準量ごと縮むため、
        //   交差の増分が隠れる（初版で実測 OFF1071.6/ON1041.9）。ギッフェンの証拠は**肉の価格だけを動かした双子**で見る：
        //   同じゲートの2世界で肉高騰側だけパンの需要が増えるか（ゲート0では肉→パンの経路が無い＝不変が対照）。
        const int bread = Catalog.BreadId, meat = Catalog.PreservedMeatId;
        static (double breadD, double meatD) Probe(double gate, bool meatSpike)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(41), new NullAgent());
            double fs = sim.World.Coef.FactorySlots; sim.World.Coef.FactorySlots = 0; sim.Run(20); sim.World.Coef.FactorySlots = fs;   // (1602) 盤面の前提（㊴・助走なし）：ゲームは旧の割り当ての助走の終わりの頭数で席を置く＝盤面を作る四半期を旧の割り当て（旗 0）で回し、旗を戻す（旗 1 では助走なしの置きで最初の月の頭数が席に凍り、GDP と食が細る＝この試験の前提が崩れる）（試す 1 か月は旗 1＝その月の頭で置く）
            sim.World.Coef.FoodIncludesAnimalProtein = gate; sim.World.Coef.StapleTwoTier = 0;   // (1714) c211f2：動物性の道は旗 0 の道だけが読む（旗 1 は読まない＝StapleTwoTierTests.T6）＝旗 0 の道が残る間は試験の中で旗 0 を置く
            var r = sim.World.Region;
            if (meatSpike) r.Markets[meat].Price *= 5.0;   // 肉だけ高騰（パンの価格は不変）
            EconomyStep.Run(r, sim.World.Coef);
            return (r.Markets[bread].LastDemand, r.Markets[meat].LastDemand);
        }
        var onCalm = Probe(1.0, false); var onSpike = Probe(1.0, true);
        var offCalm = Probe(0.0, false); var offSpike = Probe(0.0, true);
        Assert.True(onSpike.breadD > onCalm.breadD * 1.001,
            $"ゲートONで肉高騰なのにパンの需要が増えない（平常 {onCalm.breadD:F1} / 高騰 {onSpike.breadD:F1}）＝ギッフェンが創発していない");
        Assert.True(offSpike.breadD < offCalm.breadD * 1.0001,
            $"ゲートOFFなのに肉高騰がパンへ波及した（平常 {offCalm.breadD:F1} / 高騰 {offSpike.breadD:F1}）＝恒等の破れ");
        // ⚠肉自身の需要は検証しない：Markets[].LastDemand はコア需要の合計＝缶詰工場の投入需要が支配的で（実測＝価格×5でも329.7で不変）、
        //   POPの食卓分の減少が埋もれる。ギッフェンの証拠は上の2本（パンへの波及＋OFF恒等）で足りる。
        _ = onSpike.meatD; _ = onCalm.meatD;
    }
}
