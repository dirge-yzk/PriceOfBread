using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2144) c324rs 作り方の量を 0.25 刻みへそろえる（台帳 A119・A120・設計 D:/PoB_work/spare_1205/root1221_recipestep.md の 3-1・3-5）の刻みの走査。
/// 事前登録 measurements/m2144_20261221_prereg_rs.txt。済んだ財の作り手の投入（労働力・高度労働力・農業労働力を除く＝線 4 まで）は〈0.25 の正の倍〉か〈名指しの表の 0.125 刻みの値〉。
/// 0 は許さない（投入が黙って消えるのを止める）。2 つの世界（国の世界＝AddAdvancedProducers を通る・簡易世界＝FullChain の写し）と Catalog.Goods の表を歩く。
/// 済んだ財の名簿は線 2・3 で足し、線 3 で名簿ごと消す（全ての財が対象になる）。
/// ⚠突然変異（measurements/m2144_mut_rs.tsv）：μ0 データを今の木へ戻す→R1・R2 赤／μ1 鉄の石炭 0.824→R1・R2 赤／μ2 ガラスの珪砂 0.125→R1・R2 赤／
///   μ5 簡易世界の水力の機械だけ 0.302→R1 赤／μ6 名簿からガスを抜く→R3 赤。
/// (2161) c330r2 線 2 を足した（事前登録 measurements/m2161_20261221_prereg_r2.txt・突然変異 measurements/m2161_mut_r2.tsv：μ1 加工肉の肉 0.6→R1・R2 赤／
///   μ2 ChilledMeatColdInput 0.15→R1 赤／μ3 簡易世界の魚の缶詰の錫鉱 0.05→R1 赤／μ5 名簿から新聞を抜く→R3 赤）。</summary>
public class RecipeStepGridTests
{
    /// <summary>線 1〈素材・燃料・化学・建材〉の財の集合（事前登録 1 節の写し＝23 財）。</summary>
    internal static readonly string[] Line1 =
    [
        "鉄", "鋼", "銅", "鉛", "セメント", "ガラス", "硫酸", "火薬", "ゴム", "紙", "電力", "ガス", "機械", "蒸気機関", "内燃機関", "肥料", "建造物", "住居",
        "線路", "ソーダ灰", "染料", "絹織物", "原油",
    ];

    /// <summary>(2161) c330r2 線 2〈食と日用品と贅沢品〉の財の集合（事前登録 measurements/m2161_20261221_prereg_r2.txt 1 節の写し＝28 財・医薬品は生薬の線で済み）。</summary>
    internal static readonly string[] Line2 =
    [
        "小麦粉", "肉", "加工肉", "干物", "缶詰", "チーズ", "飼料", "馬", "ワイン", "灯油", "石鹸", "チョコレート", "防水布", "衣料", "高級衣料", "家具", "高級家具",
        "陶磁器", "革", "革製品", "宝飾", "時計", "楽器", "キニーネ", "書籍", "新聞", "砂糖", "酒",
    ];

    /// <summary>済んだ財の名簿（走査の対象）。線ごとに足す。</summary>
    internal static readonly string[] Done =
    [
        "鉄", "鋼", "銅", "鉛", "セメント", "ガラス", "硫酸", "火薬", "ゴム", "紙", "電力", "ガス", "機械", "蒸気機関", "内燃機関", "肥料", "建造物", "住居",
        "線路", "ソーダ灰", "染料", "絹織物", "原油",
        "小麦粉", "肉", "加工肉", "干物", "缶詰", "チーズ", "飼料", "馬", "ワイン", "灯油", "石鹸", "チョコレート", "防水布", "衣料", "高級衣料", "家具", "高級家具",
        "陶磁器", "革", "革製品", "宝飾", "時計", "楽器", "キニーネ", "書籍", "新聞", "砂糖", "酒",
    ];

    /// <summary>名指しの 0.125 刻みの値（財・作り方〔""＝財の表の既定〕・投入・値・必要性）。A120「あまりに世界を壊すなら、刻みを0.125にしてもよい。必要性があるなら」。</summary>
    internal static readonly (string Good, string Recipe, string Input, double Qty, string Why)[] Named =
    [
        ("紙", "", "硫酸", 0.125, "0.25 だと硫酸の使い÷作ったが約 1.26（新しい使いすぎ）"),
        ("紙", "", "ソーダ灰", 0.125, "0.25 だと木材パルプの紙が家内工業の紙より高い（順の逆転）"),
        ("電力", "", "機械", 0.125, "0.25 だと水力が石炭火力より常に安い（順の逆転）"),
        ("電力", "水力発電", "機械", 0.375, "0.25 だとタービンと同じ機械でタービンが常に負ける（順の逆転）"),
        ("建造物", "鋼の骨組み", "石炭", 0.125, "0.25 だと鋼の骨組みが鋳鉄の骨組みより高い（順の逆転）"),
        ("建造物", "鉄筋コンクリート造", "鋼", 0.125, "0.25 だと鉄筋コンクリート造が最も高い（順の逆転）"),
        ("肥料", "ハーバーボッシュ", "硫酸", 0.125, "0.25 だとハーバーボッシュが最も高い（順の逆転）"),
        ("肥料", "グアノ肥料", "硫酸", 0.125, "0.25 だとグアノが既定と同点以上（順の逆転）"),
        ("火薬", "ダイナマイト", "硝石", 0.125, "0.25 だとダイナマイトが既定より高い（順の逆転）"),
        ("加工肉", "", "塩", 0.125, "0.25 だと塩の使い÷作ったが 1.035→1.418（新しい使いすぎ）"),
        ("干物", "", "塩", 0.125, "0.25 だと塩の使い÷作ったが 1.035→1.392（新しい使いすぎ）"),
    ];

    private static readonly HashSet<int> LaborInputs = [Catalog.LaborId, Catalog.AdvLaborId, Catalog.FarmLaborId];

    private static string NameOf(int id) => Catalog.Goods[id].Name;

    /// <summary>家内工業と職人の行は財の表の投入を写す（紙の家内工業だけは別の表＝木 2.0）＝名指しの表は既定の作り方の名で引く。</summary>
    private static string RecipeKey(Producer p) => p.RecipeName == Simulation.HouseholdRecipeName || p.RecipeName == "工房" ? "" : p.RecipeName;

    private static bool OnGrid(string good, string recipe, string input, double q)
    {
        if (!(q > 0)) return false;
        double k = q / 0.25;
        if (Math.Abs(k - Math.Round(k)) < 1e-9) return true;
        return Named.Any(n => n.Good == good && n.Recipe == recipe && n.Input == input && n.Qty == q);
    }

    private static World NationWorld() => new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;
    private static World SmallWorld() => new Simulation(new Scenario { Seed = 5, Kind = ScenarioKind.FullChain }, new NullAgent()).World;

    /// <summary>世界の全ての州の済んだ財の作り手の投入を歩き、刻みの外の行と調べた投入の数を返す。</summary>
    private static (List<string> Bad, int Seen, HashSet<(string, string, string, double)> Found) Walk(World w, string label)
    {
        var done = new HashSet<string>(Done);
        var bad = new List<string>(); int seen = 0; var found = new HashSet<(string, string, string, double)>();
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                string good = NameOf(p.GoodId);
                if (!done.Contains(good)) continue;
                foreach (var i in p.Inputs)
                {
                    if (LaborInputs.Contains(i.GoodId)) continue;
                    seen++;
                    string inp = NameOf(i.GoodId), rec = RecipeKey(p);
                    found.Add((good, rec, inp, i.QtyPerOutput));
                    if (!OnGrid(good, rec, inp, i.QtyPerOutput)) bad.Add($"{label} {r.Name} {good}〈{p.RecipeName}〉 {inp} {i.QtyPerOutput}");
                }
            }
        return (bad, seen, found);
    }

    [Fact]
    public void R1_国の世界と簡易世界の済んだ財の作り手の投入は0_25の倍か名指しの値()
    {
        var (badN, seenN, _) = Walk(NationWorld(), "国");
        var (badS, seenS, _) = Walk(SmallWorld(), "簡易");
        // 対照の下限（事前登録 06:58 の追記：国の世界の実数 550 を見て 1000→500 へ直した＝結果の後の変更 1 回目・試験のバグ〈対照の下限の見積もり違い〉）
        Assert.True(seenN >= 500 && seenS >= 20, $"調べた投入が少ない（国の世界 {seenN}・簡易世界 {seenS}）");
        var bad = badN.Concat(badS).Distinct().ToList();
        Assert.True(bad.Count == 0, $"刻みの外 {bad.Count} 件：" + string.Join(" / ", bad.Take(12)));
    }

    [Fact]
    public void R2_財の表の済んだ財の投入は0_25の倍か名指しの値()
    {
        var done = new HashSet<string>(Done);
        var bad = new List<string>(); int seen = 0;
        foreach (var g in Catalog.Goods)
        {
            if (!done.Contains(g.Name)) continue;
            foreach (var i in g.Inputs)
            {
                if (LaborInputs.Contains(i.GoodId)) continue;
                seen++;
                if (!OnGrid(g.Name, "", NameOf(i.GoodId), i.QtyPerOutput)) bad.Add($"{g.Name} {NameOf(i.GoodId)} {i.QtyPerOutput}");
            }
        }
        Assert.True(seen >= 40, $"調べた投入が少ない（{seen}）");
        Assert.True(bad.Count == 0, $"財の表の刻みの外 {bad.Count} 件：" + string.Join(" / ", bad));
    }

    [Fact]
    public void R3_済んだ財の名簿は線1と線2の集合を含み_名指しの値は全て実在する()
    {
        var done = new HashSet<string>(Done);
        var missing = Line1.Concat(Line2).Where(g => !done.Contains(g)).ToList();
        Assert.True(missing.Count == 0, "済んだ財の名簿に線 1 か線 2 の財が無い：" + string.Join("・", missing));
        foreach (var g in Done) Assert.Contains(Catalog.Goods, x => x.Name == g);
        var (_, _, foundN) = Walk(NationWorld(), "国");
        var (_, _, foundS) = Walk(SmallWorld(), "簡易");
        foreach (var n in Named)
            Assert.True(foundN.Contains((n.Good, n.Recipe, n.Input, n.Qty)) || foundS.Contains((n.Good, n.Recipe, n.Input, n.Qty)),
                $"名指しの値 {n.Good}〈{n.Recipe}〉{n.Input} {n.Qty} がどの作り手にも無い（古い名指しを残さない）");
        Assert.Equal(Named.Length, Named.Select(n => (n.Good, n.Recipe, n.Input)).Distinct().Count());
    }
}
