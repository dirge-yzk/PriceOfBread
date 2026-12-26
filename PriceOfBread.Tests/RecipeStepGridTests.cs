using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2144) c324rs 作り方の量を 0.25 刻みへそろえる（台帳 A119・A120・設計 D:/PoB_work/spare_1205/root1221_recipestep.md の 3-1・3-5）の刻みの走査。
/// 事前登録 measurements/m2144_20261221_prereg_rs.txt。全ての財の作り手の投入（労働力・高度労働力・農業労働力を除く＝線 4 まで）は〈0.25 の正の倍〉か〈名指しの表の 0.125 刻みの値〉。
/// 0 は許さない（投入が黙って消えるのを止める）。2 つの世界（国の世界＝AddAdvancedProducers を通る・簡易世界＝FullChain の写し）と Catalog.Goods の表を歩く。
/// 対象から名指しで外す物：役務の財（GoodTier.Service＝労働の 3 種・教育・医療・行政・上下水道・家事奉仕＝線 4）と、小銃と火砲の既定（〈後装銃〉〈鋼の砲〉＝構築の時に係数 k で割る・設計 3-2 の案 1）。マスケットと鋳鉄砲は外さない。
/// ⚠突然変異（measurements/m2144_mut_rs.tsv）：μ0 データを今の木へ戻す→R1・R2 赤／μ1 鉄の石炭 0.824→R1・R2 赤／μ2 ガラスの珪砂 0.125→R1・R2 赤／
///   μ5 簡易世界の水力の機械だけ 0.302→R1 赤／μ6 名簿からガスを抜く→R3 赤。
/// (2161) c330r2 線 2 を足した（事前登録 measurements/m2161_20261221_prereg_r2.txt・突然変異 measurements/m2161_mut_r2.tsv：μ1 加工肉の肉 0.6→R1・R2 赤／
///   μ2 ChilledMeatColdInput 0.15→R1 赤／μ3 簡易世界の魚の缶詰の投入 0.05→R1 赤／μ5 名簿から新聞を抜く→R3 赤）。
/// (2173) c333r3 線 3〈乗り物・電機〉を入れ、済んだ財の名簿と線の集合の表を消して全ての財を対象にした（事前登録 measurements/m2173_20261222_prereg_r3.txt・突然変異 measurements/m2173_mut_r3.tsv）。</summary>
public class RecipeStepGridTests
{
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

    /// <summary>走査の対象から名指しで外す財か（役務＝線 4・小銃と火砲の既定＝設計 3-2 の案 1。代わりの作り方〈マスケット〉〈鋳鉄砲〉は対象）。</summary>
    private static bool Excluded(int goodId, string recipe) =>
        Catalog.Goods[goodId].Tier == GoodTier.Service || ((goodId == Catalog.RifleId || goodId == Catalog.ArtilleryId) && recipe == "");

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

    /// <summary>世界の全ての州の全ての財の作り手の投入を歩き、刻みの外の行と調べた投入の数を返す（外す物は Excluded）。</summary>
    private static (List<string> Bad, int Seen, HashSet<(string, string, string, double)> Found) Walk(World w, string label)
    {
        var bad = new List<string>(); int seen = 0; var found = new HashSet<(string, string, string, double)>();
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                string good = NameOf(p.GoodId);
                if (Excluded(p.GoodId, RecipeKey(p))) continue;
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
    public void R1_国の世界と簡易世界の全ての財の作り手の投入は0_25の倍か名指しの値()
    {
        var (badN, seenN, _) = Walk(NationWorld(), "国");
        var (badS, seenS, _) = Walk(SmallWorld(), "簡易");
        // 対照の下限（事前登録 06:58 の追記：国の世界の実数 550 を見て 1000→500 へ直した＝結果の後の変更 1 回目・試験のバグ〈対照の下限の見積もり違い〉）
        Assert.True(seenN >= 500 && seenS >= 20, $"調べた投入が少ない（国の世界 {seenN}・簡易世界 {seenS}）");
        var bad = badN.Concat(badS).Distinct().ToList();
        Assert.True(bad.Count == 0, $"刻みの外 {bad.Count} 件：" + string.Join(" / ", bad.Take(12)));
    }

    [Fact]
    public void R2_財の表の全ての財の投入は0_25の倍か名指しの値()
    {
        var bad = new List<string>(); int seen = 0;
        foreach (var g in Catalog.Goods)
        {
            if (Excluded(g.Id, "")) continue;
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
    public void R3_名指しの値は全て実在し重ならない()
    {
        var (_, _, foundN) = Walk(NationWorld(), "国");
        var (_, _, foundS) = Walk(SmallWorld(), "簡易");
        foreach (var n in Named)
            Assert.True(foundN.Contains((n.Good, n.Recipe, n.Input, n.Qty)) || foundS.Contains((n.Good, n.Recipe, n.Input, n.Qty)),
                $"名指しの値 {n.Good}〈{n.Recipe}〉{n.Input} {n.Qty} がどの作り手にも無い（古い名指しを残さない）");
        Assert.Equal(Named.Length, Named.Select(n => (n.Good, n.Recipe, n.Input)).Distinct().Count());
    }
}
