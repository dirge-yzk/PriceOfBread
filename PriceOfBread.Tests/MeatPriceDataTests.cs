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
            ("肉", 1.934750),     // 0.06＋0.5×0.5＋0.02×0.8＋2.25×0.715（畜産の歩留まり 2.25・(2247) c348al 畜産 0.34＋0.75×0.5＝0.715・旧 1.541）
            ("加工肉", 2.506438), // 0.06＋2.25×0.5＋0.02×0.8＋0.5×1.93475＋0.25×0.99475＋0.125×0.715（(2247) c348al 加工の労働 2.0→2.25・旧 2.108000）
            ("干物", 2.524125),   // 0.06＋1.5×0.5＋0.02×0.8＋2.25×0.715＋0.125×0.715（(2247) c348al 加工の労働 1.3→1.5・旧 2.008500）（漁獲の歩留まり 2.25）
            ("缶詰", 1.964625),   // (2247) c348al 肉 1.934750 と塩 0.715 を通して 1.724000→1.964625 // (2161) c330r2 肉 0.5・錫鉱 0.25・塩 0.25（紙の台本 c185s2/refprice_paper.py・旧 1.726900）   // 肉 1.514 を通して（缶詰の作り方は範囲の外）・(2144) c324rs 鉄の石炭 0.824→0.75 で鉄の参照の値段が下がった分（旧 1.736890・紙の台本 c185s2/refprice_paper.py）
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
        Assert.True(System.Math.Abs(bread - 1.19575) <= 1e-6,   // (2247) c348al 作物の農業労働 0.75（旧 0.977）
            $"前提が崩れた：パンの基本の値段 {bread:F6}");
        foreach (string name in new[] { "加工肉", "干物" })
        {
            double r = Ref(name) / bread;
            Assert.True(r >= 2.0 && r <= 3.0, $"{name}÷パン＝{r:F4}（2〜3 の外・A095 ①・紙の値は加工肉 2.0961・干物 2.1109＝下の端の近く）");
        }
    }

    /// <summary>TD2b（(2247) c348al）：加工肉÷パンが加工の手間でどう動くかの手の式（Catalog を呼ばない）。旧の手間 2.0 のままでは 2 倍を割り、2.25 で 2〜3 の内へ戻る。
    /// 干物は旧の 1.3 でも 2.027 で内（1.5 は 0.25 刻みに置くための値）。本体の値は手の式の 2.25・1.5 の側と一致する。</summary>
    [Fact]
    public void TD2b_加工肉の手間2_0ではパンの2倍を割り2_25で内に入る()
    {
        const double crop = 0.34 + 0.75 * 0.5, va = 0.06 + 0.02 * 0.8;   // 作物・畜産・漁獲・塩＝0.715
        double flour = va + 0.05 * 0.5 + 1.25 * crop, bread = va + 0.25 * 0.5 + flour, meat = va + 0.5 * 0.5 + 2.25 * crop;
        double Preserved(double l) => va + l * 0.5 + 0.5 * meat + 0.25 * flour + 0.125 * crop;
        double Fish(double l) => va + l * 0.5 + 2.25 * crop + 0.125 * crop;
        Assert.True(Preserved(2.0) / bread < 2.0, $"手間 2.0 の加工肉÷パン {Preserved(2.0) / bread:F4}（手 1.9916）");
        Assert.InRange(Preserved(2.25) / bread, 2.0, 3.0);
        Assert.InRange(Fish(1.3) / bread, 2.0, 3.0);
        Assert.InRange(Fish(1.5) / bread, 2.0, 3.0);
        Assert.Equal(Preserved(2.25), Ref("加工肉"), 9);
        Assert.Equal(Fish(1.5), Ref("干物"), 9);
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
                double farm = p.GoodId == Catalog.PreservedMeatId ? 2.25 : 1.5;   // (2247) c348al 手書き（加工の手間＝工場の口と同じ）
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
        Assert.Equal(2.25, labor[0].QtyPerOutput);   // 手書き（加工肉の加工の労働・(2247) c348al 2.0→2.25）
        Assert.Equal(Catalog.LaborPerOutputOf(Catalog.PreservedMeatId), labor[0].QtyPerOutput);
    }
}
