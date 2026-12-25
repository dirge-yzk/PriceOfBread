using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1917) c269mt 肉の値段のデータ（台帳 A095 ①②・案ロ）の機構の試験 TD1・TD2・TD4・TD5（TD3 は NutritionTests）。
/// 期待値は手書き（measurements/m1917_20261215_prereg_mt.txt の表・紙の台本 scripts/instruments/c269mt/refprice_paper_mt.py で goods.json から独立に組んだ値）＝Catalog の式を写さない。
/// 突然変異（measurements/m1917_20261215_mutants.txt）：MD2 農の口を戻す→TD4 赤・MD3 肉の歩留まりを戻す→TD1・TD2 赤・MD4 工場の口を戻す→TD1・TD2・TD5 赤。</summary>
public class MeatPriceDataTests
{
    private static double Ref(string name) => Catalog.RefPrices[System.Array.Find(Catalog.Goods, d => d.Name == name)!.Id];

    [Fact]
    public void TD1_肉の3財と缶詰の基本の値段は紙で組んだ手書きの値()
    {
        (string Name, double Ref)[] hand =
        [
            ("肉", 1.541000),     // 0.06＋0.5×0.5＋0.02×0.8＋2.25×0.54（(2161) c330r2 0.25 刻み・旧 1.514）（畜産の歩留まり 2.25）
            ("加工肉", 2.108000), // 0.06＋2.0×0.5＋0.02×0.8＋0.5×1.541＋0.25×0.776＋0.125×0.54（(2161) c330r2・旧 2.227246）（加工の労働 2.0）
            ("干物", 2.008500),   // 0.06＋1.3×0.5＋0.02×0.8＋2.25×0.54＋0.125×0.54（(2161) c330r2・旧 2.022）（漁獲の歩留まり 2.25・加工の労働 1.3）
            ("缶詰", 1.589000),   // fx/tin 0.06＋0.5×0.5＋0.02×0.8＋0.5×1.541＋0.25×1.43＋0.25×0.54（鉄 0.25 がブリキ・旧 1.724000＝錫鉱 0.25×0.54 を足した値）   // (2161) c330r2（旧 1.726900）   // 肉 1.514 を通して（缶詰の作り方は範囲の外）・(2144) c324rs 鉄の石炭 0.824→0.75 で鉄の参照の値段が下がった分（旧 1.736890・紙の台本 c185s2/refprice_paper.py）
        ];
        foreach (var (name, rp) in hand)
        {
            double v = Ref(name);
            Assert.True(System.Math.Abs(v / rp - 1.0) <= 0.005, $"{name}：基本の値段 {v:F6}（手書き {rp:F6}）");
        }
    }

    [Fact]
    public void TD2_加工肉と干物の基本の値段はパンの2から3倍()
    {
        double bread = Ref("パン");
        Assert.True(System.Math.Abs(bread - 0.977) <= 1e-6,   // (2161) c330r2 小麦粉の麦 1.3→1.25（旧 1.004）
            $"前提が崩れた：パンの基本の値段 {bread:F6}");
        foreach (string name in new[] { "加工肉", "干物" })
        {
            double r = Ref(name) / bread;
            Assert.True(r >= 2.0 && r <= 3.0, $"{name}÷パン＝{r:F4}（2〜3 の外・A095 ①・干物の加工の労働 1.3 は下の端 2.0 に合わせた値＝賃金や塩の値が少し下がるだけで外へ出る）");
        }
    }

    [Fact]
    public void TD4_家内工業の行の費用は工場の基本の値段の0_8から1_25倍()
    {
        // 盤面を試験の中で置く：仏の世界の州の家内工業の行を読み、行の投入×基本の値段（農業労働力 0.5 を含む）を工場の基本の値段と比べる
        var w = new Simulation(NationConfig.France().ToScenario(41, sharedWorld: true), new NullAgent()).World;
        int checkedRows = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers.Where(p => p.RecipeName == "家内工業" && (p.GoodId == Catalog.PreservedMeatId || p.GoodId == Catalog.DriedFishId)))
            {
                double farm = p.GoodId == Catalog.PreservedMeatId ? 2.0 : 1.3;   // 手書き（加工の手間＝工場の口と同じ）
                Assert.Equal(Catalog.FarmLaborId, p.Inputs[^1].GoodId);
                Assert.Equal(farm, p.Inputs[^1].QtyPerOutput);
                double cost = p.Inputs.Sum(i => i.QtyPerOutput * Catalog.RefPrices[i.GoodId]);
                double ratio = cost / Catalog.RefPrices[p.GoodId];
                Assert.True(ratio >= 0.8 && ratio <= 1.25, $"{Catalog.Goods[p.GoodId].Name} の家内工業の行：費用 {cost:F4}÷工場 {Catalog.RefPrices[p.GoodId]:F4}＝{ratio:F4}（0.8〜1.25 の外）");
                checkedRows++;
            }
        Assert.True(checkedRows >= 2, $"前提が崩れた：調べた家内工業の行が {checkedRows}");
    }

    [Fact]
    public void TD5_冷蔵の加工肉の行の労働は加工肉の口と同じ()
    {
        var r = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.FullChain }, new NullAgent()).World.Regions[0];
        var chilled = r.Producers.Where(p => p.RecipeName == "冷蔵の加工肉").ToList();
        Assert.Single(chilled);
        var labor = chilled[0].Inputs.Where(i => i.GoodId == Catalog.LaborId).ToList();
        Assert.Single(labor);
        Assert.Equal(2.0, labor[0].QtyPerOutput);   // 手書き（加工肉の加工の労働）
        Assert.Equal(Catalog.LaborPerOutputOf(Catalog.PreservedMeatId), labor[0].QtyPerOutput);
    }
}
