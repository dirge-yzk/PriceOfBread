using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2173) c333r3 作り方の量を 0.25 刻みへ寄せた線 3〈乗り物・電機〉でも、小銃と火砲の作り方どうしの参照の値段での順を保つ（設計 root1221_recipestep.md の 3-5 の単体 2・3-13 の〈確かめていない組〉）。
/// 事前登録 measurements/m2173_20261222_prereg_r3.txt の 3 節 O4。期待の順は手で書く（Catalog や式から作らない）。
/// 費用＝Catalog.FactoryVa＋Σ量×参照の値段（労働力・高度労働力を含む＝RecipeOrderLine1Tests と同じ式）。既定〈後装銃〉〈鋼の砲〉は構築の時に係数 k で割った後の作り手の投入のまま比べる（世界の作り手の 1 個あたりの費用）。
/// ⚠突然変異（measurements/m2173_mut_r3.tsv）：μ5 WeaponStrengthArtillery 4→1→O4 赤／μ6 期待の表の小銃の組を入れ替える→O4 赤。</summary>
public class RecipeOrderLine3Tests
{
    private static double RefCost(Producer p) => Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * Catalog.RefPrices[i.GoodId]);

    /// <summary>安い順（""＝財の表の既定）。</summary>
    private static readonly (int Good, string[] Order)[] Strict =
    [
        (Catalog.RifleId, ["", "マスケット"]),
        (Catalog.ArtilleryId, ["", "鋳鉄砲"]),
    ];

    private static World Nation() => new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;

    /// <summary>その財の名指しの作り方を全て持つ州の作り手を引く。</summary>
    private static Dictionary<string, Producer> Recipes(World w, int id, IEnumerable<string> names)
    {
        var want = names.ToList();
        foreach (var r in w.Regions)
        {
            var d = new Dictionary<string, Producer>();
            foreach (var n in want)
            {
                var p = r.Producers.FirstOrDefault(x => x.GoodId == id && x.RecipeName == n);
                if (p is not null) d[n] = p;
            }
            if (d.Count == want.Count) return d;
        }
        throw new Xunit.Sdk.XunitException($"{Catalog.Goods[id].Name} の作り方 {string.Join("・", want)} を全て持つ州が無い（前提が崩れた）");
    }

    [Fact]
    public void O4_線3の小銃と火砲の作り方の参照の費用は手で書いた順()
    {
        var w = Nation(); var bad = new List<string>(); int pairs = 0;
        foreach (var (good, order) in Strict)
        {
            var d = Recipes(w, good, order);
            for (int k = 0; k + 1 < order.Length; k++)
            {
                double a = RefCost(d[order[k]]), b = RefCost(d[order[k + 1]]); pairs++;
                if (!(a < b)) bad.Add($"{Catalog.Goods[good].Name}：{order[k]} {a:F4} が {order[k + 1]} {b:F4} 以上");
            }
        }
        Assert.Equal(2, pairs);
        Assert.True(bad.Count == 0, "製法の順が手で書いた表と違う：" + string.Join(" / ", bad));
    }
}
