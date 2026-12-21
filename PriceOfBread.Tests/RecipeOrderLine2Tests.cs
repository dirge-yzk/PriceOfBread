using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2161) c330r2 作り方の量を 0.25 刻みへ寄せた線 2〈食と日用品と贅沢品〉でも、同じ財の作り方どうしの参照の値段での順を保つ（設計 root1221_recipestep.md の 3-13・酒の順）。
/// 事前登録 measurements/m2161_20261221_prereg_r2.txt の 3 節 O3。期待の順は手で書く（Catalog や式から作らない）。
/// 費用＝Catalog.FactoryVa＋Σ量×参照の値段（労働力・高度労働力を含む＝RecipeOrderLine1Tests と同じ式）。
/// ⚠突然変異（measurements/m2161_mut_r2.tsv）：μ0 データを今の木へ戻す→O3 赤（酒の既定と麦の蒸留の差 9%）／μ6 米の蒸留の米 0.5→O3 赤（米が芋より安い）／
///   μ7 期待の表の酒の組〈ジャガイモ蒸留酒・米の蒸留〉を入れ替える→O3 赤。</summary>
public class RecipeOrderLine2Tests
{
    private static double RefCost(Producer p) => Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * Catalog.RefPrices[i.GoodId]);

    private static int IdOf(string name) => Catalog.Goods.First(g => g.Name == name).Id;

    /// <summary>安い順（""＝財の表の既定）。</summary>
    private static readonly (string Good, string[] Order)[] Strict =
    [
        ("酒", ["", "ジャガイモ蒸留酒", "米の蒸留"]),
        ("加工肉", ["", "冷蔵の加工肉"]),
        ("缶詰", ["魚の缶詰", ""]),
        ("砂糖", ["", "甜菜糖"]),
        ("石鹸", ["", "獣脂石鹸"]),
        ("衣料", ["", "毛織衣料"]),
        ("灯油", ["石油ケロシン", ""]),
        ("キニーネ", ["", "樹皮の粉末"]),
    ];

    /// <summary>同点を許す組（問い 6）＝差が 1% 以内。</summary>
    private static readonly (string Good, string A, string B)[] Ties =
    [
        ("酒", "", "麦の蒸留"), ("衣料", "", "亜麻衣料"), ("飼料", "", "トウモロコシ飼料"),
    ];

    private static World Nation() => new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;

    /// <summary>その財の名指しの作り方を全て持つ州の作り手を引く。</summary>
    private static Dictionary<string, Producer> Recipes(World w, string good, IEnumerable<string> names)
    {
        int id = IdOf(good); var want = names.ToList();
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
        throw new Xunit.Sdk.XunitException($"{good} の作り方 {string.Join("・", want)} を全て持つ州が無い（前提が崩れた）");
    }

    [Fact]
    public void O3_線2の同じ財の作り方の参照の費用は手で書いた順()
    {
        var w = Nation(); var bad = new List<string>(); int pairs = 0;
        foreach (var (good, order) in Strict)
        {
            var d = Recipes(w, good, order);
            for (int k = 0; k + 1 < order.Length; k++)
            {
                double a = RefCost(d[order[k]]), b = RefCost(d[order[k + 1]]); pairs++;
                if (!(a < b)) bad.Add($"{good}：{order[k]} {a:F4} が {order[k + 1]} {b:F4} 以上");
            }
        }
        foreach (var (good, x, y) in Ties)
        {
            var d = Recipes(w, good, [x, y]);
            double a = RefCost(d[x]), b = RefCost(d[y]); pairs++;
            if (!(Math.Abs(a / b - 1.0) <= 0.01)) bad.Add($"{good}：{x} {a:F4} と {y} {b:F4} の差が 1% を越える");
        }
        Assert.Equal(12, pairs);
        Assert.True(bad.Count == 0, "製法の順が手で書いた表と違う：" + string.Join(" / ", bad));
    }
}
