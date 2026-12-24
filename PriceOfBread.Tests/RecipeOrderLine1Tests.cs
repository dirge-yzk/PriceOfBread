using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2144) c324rs 作り方の量を 0.25 刻みへ寄せても、同じ財の作り方どうしの参照の値段での順（どの製法がいつ勝つか）を保つ（設計 root1221_recipestep.md の 3-13）。
/// 事前登録 measurements/m2144_20261221_prereg_rs.txt の 4 節 O1・O2。期待の順と境は手で書く（Catalog や式から作らない）。
/// 費用＝Catalog.FactoryVa＋Σ量×参照の値段（労働力・高度労働力を含む＝SulfuricAcidSodaAshTests の RefCost と同じ式）。
/// ⚠突然変異（measurements/m2144_mut_rs.tsv）：μ0 データを今の木へ戻す→O1（銅と鉛の同点が 1.8%）・O2 赤／μ1 鉄の石炭 0.824→O1 赤／μ7 ソルベー法の石灰石 0.5→O1 赤。
/// (2247) c348al 作物の農業労働 0.4→0.75：木炭の 3 組は同点から〈既定＜木炭〉へ・肥料は合成（ハーバーボッシュ 0.7808）がグアノ 0.8285 より安い・天然ゴム 1.1760 は合成ゴム 1.3507（電力 0.25→0.5）より安いまま。⚠突然変異：合成ゴムの電力 0.25→O1 赤。</summary>
public class RecipeOrderLine1Tests
{
    private static double RefCost(Producer p) => Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * Catalog.RefPrices[i.GoodId]);

    private static int IdOf(string name) => Catalog.Goods.First(g => g.Name == name).Id;

    /// <summary>安い順（""＝財の表の既定・家内工業は Simulation.HouseholdRecipeName）。</summary>
    private static readonly (string Good, string[] Order)[] Strict =
    [
        ("ソーダ灰", ["ソルベー法", "電解", "ルブラン法", ""]),
        ("ゴム", ["", "合成ゴム"]),
        ("蒸気機関", ["", "鋳鉄の機関"]),
        ("火薬", ["無煙火薬", "ダイナマイト", ""]),
        ("肥料", ["ハーバーボッシュ", "グアノ肥料", "", "堆肥"]),
        ("建造物", ["鉄筋コンクリート造", "鋼の骨組み", "鋳鉄の骨組み", "", "煉瓦造"]),
        ("紙", ["ぼろ布製紙", "", "家内工業"]),
        ("電力", ["", "蒸気タービン", "水力発電", "石油火力"]),
        ("線路", ["錬鉄レール", ""]),
        ("機械", ["", "鋳鉄の機械"]),
        ("硫酸", ["", "黄鉄鉱法"]),
        ("鋼", ["", "坩堝鋼"]),
        ("絹織物", ["", "人絹"]),
        ("住居", ["", "鉄筋コンクリート"]),
        ("鉄", ["", "木炭製鉄"]), ("銅", ["", "木炭製銅"]), ("鉛", ["", "木炭製鉛"]),   // (2247) c348al 同点の組だった（作物の農業労働 0.75 で木が 0.54→0.715＝木を切って焼く手間の分だけ木炭が 9〜10% 高い）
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
    public void O1_同じ財の作り方の参照の費用は手で書いた順()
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
        Assert.Equal(28, pairs);
        Assert.True(bad.Count == 0, "製法の順が手で書いた表と違う：" + string.Join(" / ", bad));
    }

    [Fact]
    public void O2_電力の3つの境と燃料の比は手の値()
    {
        var w = Nation();
        var d = Recipes(w, "電力", ["", "蒸気タービン", "水力発電"]);
        double Q(string rec, int g) => d[rec].Inputs.Where(i => i.GoodId == g).Sum(i => i.QtyPerOutput);
        double cm = Q("", Catalog.MachineryId), cc = Q("", Catalog.CoalId), tm = Q("蒸気タービン", Catalog.MachineryId), tc = Q("蒸気タービン", Catalog.CoalId), hm = Q("水力発電", Catalog.MachineryId);
        Assert.Equal(0.0, Q("水力発電", Catalog.CoalId));
        // 境＝石炭の値段÷機械の値段（これより石炭が高いと相手が勝つ）：水力と石炭火力・タービンと石炭火力・水力とタービン（手の値 0.5・0.5・0.5・燃料の比 2.0＝組 E）
        Assert.Equal(0.5, (hm - cm) / cc, 9);
        Assert.Equal(0.5, (tm - cm) / (cc - tc), 9);
        Assert.Equal(0.5, (hm - tm) / tc, 9);
        Assert.Equal(2.0, cc / tc, 9);
    }
}
