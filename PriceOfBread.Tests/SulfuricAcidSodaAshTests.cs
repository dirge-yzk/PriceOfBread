using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(493) 化学薬品を〈硫酸〉(33) と〈ソーダ灰〉(128) に割った（作者 2026-10-21〜23「「硫酸」と「ソーダ灰」は2つに分けましょう。」・材の粒度の最低ライン＝
/// 酸の材料からアルカリが生産されてはならない）の番人（事前登録 measurements/gd_20261023_prereg.txt の [4]）。機構と不変条件だけを見る
/// （ルブラン法とソルベー法が開く・市場が選ぶ・値段の年代は成績表と計器 chem_s が見る）。
/// ・期待値は本体の定数・新しい goods.json から作らない：①は旧の goods.json（8c8f987a）から作った参照価格の表・③は精査の docs §5-1 から手で書いた使い手の表。
/// ・費用の大小は参照価格（<c>Catalog.RefPrices</c>）での単位費用の大小の順だけを確かめる（値のコピーにしない）。
/// ⚠突然変異（それぞれ赤になることを確かめる）：石鹸のソーダ灰の量を 0.3 に／ソーダ灰の既定の木を 1.0 に（順序が反転）／ルブラン法から塩を外す／硫酸の既定へ塩を足す／
///   ガラスからソーダ灰を外す／肥料の硫酸を化学兵器へ付け替える。</summary>
public class SulfuricAcidSodaAshTests
{
    // 旧の参照価格（8c8f987a の goods.json から python で組み直した値・小数 6 桁）。名前は新しい名前（33＝硫酸）。表の出所は新しいレシピではない。(1569) S2a のデータで小麦粉・パン・加工肉・米の 4 行だけ紙の台本 scripts/instruments/c177s2/refprice_paper.py の値へ書き直した。（(2155) c328al 作物の口 0.75・米 1.75・干物 1.5 で 79 行を紙の台本 c328al/refprice_paper_al.py の値へ焼き直した＝scripts/instruments/c328al/rebake_oldref.py）
    private static readonly (string Name, double Ref)[] OldRefPrices =
    [
        ("鉄鉱石", 0.540000),
        ("石炭", 0.540000),
        ("銅鉱", 0.540000),
        ("鉛鉱", 0.540000),
        ("金", 0.540000),
        ("硫黄", 0.540000),
        ("塩", 0.715000),
        ("石灰石", 0.540000),
        ("珪砂", 0.540000),
        ("粘土", 0.540000),
        ("原油", 0.540000),
        ("木", 0.715000),
        ("綿花", 0.715000),
        ("麻", 0.715000),
        ("生糸", 0.715000),
        ("麦", 0.715000),
        ("果実", 0.715000),
        ("染料", 0.715000),
        ("葉煙草", 0.715000),
        ("畜産", 0.715000),
        ("漁獲", 0.715000),
        ("生ゴム", 0.715000),
        ("パーム油", 0.715000),
        ("象牙", 0.715000),
        ("サトウキビ", 0.715000),
        ("カカオ", 0.715000),
        ("香辛料", 0.715000),
        ("鉄", 1.469960),
        ("鋼", 2.175820),
        ("銅", 1.245860),
        ("鉛", 1.245860),
        ("セメント", 1.106000),
        ("ガラス", 1.104512),
        ("硫酸", 1.160000),
        ("火薬", 0.916250),
        ("製材", 1.041000),
        ("綿布", 1.041000),
        ("帆布", 1.041000),
        ("羊毛", 0.683500),
        ("毛織物", 1.009500),
        ("絹織物", 1.041000),
        ("革", 0.790750),
        ("小麦粉", 1.030500),   // (1569) S2a のデータ（粉ひき 0.05・挽き 1.3）
        ("肉", 1.899000),   // (1917) c269mt 畜産 2.2（旧 0.650000）
        ("砂糖", 1.041000),
        ("ゴム", 1.149000),
        ("機械", 4.394332),
        ("蒸気機関", 3.796285),
        ("線路", 2.501820),
        ("衣料", 1.093600),
        ("高級衣料", 1.259750),
        ("家具", 1.187825),
        ("高級家具", 1.301800),
        ("紙", 1.460128),
        ("パン", 1.231500),   // (1569) S2a のデータ（パン焼き 0.25）
        ("加工肉", 2.528148),   // (1569) S2a のデータ（小麦粉を読む）・(1917) c269mt 肉 1.514・加工の労働 2.0（旧 0.958846）
        ("干物", 2.542000),   // (1917) c269mt 漁獲 2.2・加工の労働 1.3（旧 0.812000）
        ("缶詰", 2.002890),   // (1917) c269mt 肉 1.514 を通して（旧 1.218490）
        ("酒", 0.683500),   // (2001) c288sk ビール→酒（基本の作り方〈醸造所〉は同じ）
        ("ワイン", 0.904402),
        ("灯油", 0.898000),
        ("煙草", 1.041000),
        ("革製品", 1.007375),
        ("陶磁器", 0.812000),
        ("石鹸", 1.116752),
        ("チョコレート", 1.099900),
        ("茶", 0.715000),
        ("コーヒー", 0.715000),
        ("防水布", 1.316900),
        ("医薬品", 0.504750),   // (2132) c322mf この線で医薬品の費用中立をわざと外す（生薬の果実を物の量 0.25 に・化学の分の値打ちは受け継がない）＝0.06＋0.25＋0.016＋0.25×0.54・旧 1.068000
        ("キニーネ", 1.031500),
        ("電化製品", 3.0147),   // (1789) c235el 火力の燃料を 0.47 倍にした（電力が安くなる）＝旧 3.144278
        ("火砲", 4.096962),
        ("小銃", 2.047892),
        ("弾薬", 1.498680),
        ("帆船", 1.887500),
        ("汽船", 3.292371),
        ("軍艦", 4.325981),
        ("電力", 1.3116),   // (1789) c235el 石炭 0.9→0.42＝旧 1.570755
        ("機関車", 3.755681),
        ("宝飾", 0.981354),
        ("時計", 1.816356),
        ("楽器", 1.061000),
        ("アヘン", 0.715000),
        ("労働力", 0.500000),
        ("教育", 0.600000),
        ("医療", 0.600000),
        ("行政", 0.600000),
        ("高度労働力", 0.800000),
        ("農業労働力", 0.500000),
        ("米", 1.215000),   // (1569) S2a のデータ（米の農の労働 0.88）
        ("機関銃", 4.312254),
        ("装甲艦", 7.906672),
        ("チーズ", 0.755000),
        ("野菜", 0.715000),
        ("肥料", 0.918726),
        ("飼料", 0.755000),
        ("上下水道", 0.600000),
        ("書籍", 1.056064),
        ("ガス", 0.650000),
        ("ジャガイモ", 0.715000),
        ("トウモロコシ", 0.715000),
        ("錫鉱", 0.540000),
        ("硝石", 0.540000),
        ("毛皮", 0.715000),
        ("銀", 0.540000),
        ("グアノ", 0.715000),
        ("戦車", 7.224751),
        ("弩級戦艦", 12.832248),
        ("家事奉仕", 0.600000),
        ("内燃機関", 5.033576),
        ("住居", 0.954500),
        ("馬", 1.057000),
        ("自転車", 2.716574),
        ("軍用機", 4.255040),
        ("自動車", 4.446334),
        ("化学兵器", 1.200090),   // (1789) c235el 電力が安くなった分＝旧 1.130000
        ("新聞", 1.360273),
        ("ラジオ", 2.7720),   // (1789) c235el 電力が安くなった分＝旧 2.849745
        ("冷蔵庫", 2.563563),
        ("金鶏樹皮", 0.715000),
    ];

    private static World Nation()
        => new Simulation(NationConfig.Britain().ToScenario(41, sharedWorld: true), new NullAgent()).World;

    private static string NameOf(int id) => Catalog.Goods[id].Name;

    /// <summary>レシピの札＝既定は財の名前だけ・並存は 財〈レシピ〉。</summary>
    private static string Label(Producer p) => p.RecipeName.Length == 0 ? NameOf(p.GoodId) : $"{NameOf(p.GoodId)}〈{p.RecipeName}〉";

    /// <summary>州の生産者のうち、指定した財を投入にするレシピの札の集合（家内工業・職人も含む＝既定の投入を写した行は同じ札になる）。</summary>
    private static SortedSet<string> UsersOf(Region r, params int[] goods)
    {
        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var p in r.Producers)
            if (goods.All(g => p.Inputs.Any(i => i.GoodId == g && i.QtyPerOutput > 0))) set.Add(Label(p));
        return set;
    }

    private static double RefCost(Producer p) => Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * Catalog.RefPrices[i.GoodId]);

    private static int IdOf(string name) => Catalog.Goods.First(g => g.Name == name).Id;

    [Fact]
    public void 費用中立_旧の財の参照価格は動かずソーダ灰は草木灰の価格()
    {
        Assert.Equal(121, OldRefPrices.Length);   // (2001) c288sk 蒸留酒の 1 行を消した（→121）・(1873) c258dg クロムとダイナマイトの 2 行を消した（→122）・(1789) c235el 送電網と電化インフラの 2 行を消した（128→126）・(1843) c250he 高等教育の 1 行を消した（→125）・(1850) c252mp 兵力の 1 行を消した（→124）
        var bad = new List<string>();
        for (int i = 0; i < OldRefPrices.Length; i++)
        {
            var (name, old) = OldRefPrices[i];
            int id = Array.FindIndex(Catalog.Goods, g => g.Name == name);   // (1789) c235el 番号を詰めた（ソーダ灰 128→90・建造物 129→104）＝名で引く
            Assert.True(id >= 0, $"{name} が財の表に無い");
            double now = Catalog.RefPrices[id];
            if (Math.Abs(now - old) > 5e-4) bad.Add($"{i} {name}: 旧 {old:F4} 新 {now:F4}");
        }
        Assert.True(bad.Count == 0, "費用中立が崩れた参照価格：" + string.Join(" / ", bad));
        Assert.Equal(88, Catalog.SodaAshId);   // (1789) c235el 128→90・(1850) c252mp →89・(1873) c258dg →88
        Assert.Equal(1.78, Catalog.RefPrices[Catalog.SodaAshId], 3);   // 木 2.0 の草木灰（0.06＋0.25＋0.04＋2.0×0.715・(2155) c328al 木 0.54→0.715）
    }

    [Fact]
    public void 順序_草木灰が最も高くルブラン法_電解_ソルベー法の順に安い()
    {
        var r = Nation().Regions[0];
        double Cost(string recipe) => RefCost(r.Producers.First(p => p.GoodId == Catalog.SodaAshId && p.RecipeName == recipe));
        double ash = Cost(""), leblanc = Cost("ルブラン法"), electro = Cost("電解"), solvay = Cost("ソルベー法");
        Assert.True(ash > leblanc, $"草木灰 {ash:F3} がルブラン法 {leblanc:F3} 以下＝市場が新しい製法を選ぶ順序にならない");
        Assert.True(leblanc > electro, $"ルブラン法 {leblanc:F3} が電解 {electro:F3} 以下");
        Assert.True(electro > solvay, $"電解 {electro:F3} がソルベー法 {solvay:F3} 以下");
        // 硫酸の黄鉄鉱法は旧と同じく既定（鉛室法）より高い（硫黄が安い間は負ける・硫黄の地理が不足したときだけ勝つ）
        double lead = RefCost(r.Producers.First(p => p.GoodId == Catalog.SulfuricAcidId && p.RecipeName.Length == 0));
        double pyrite = RefCost(r.Producers.First(p => p.GoodId == Catalog.SulfuricAcidId && p.RecipeName == "黄鉄鉱法"));
        Assert.True(pyrite > lead, $"黄鉄鉱法 {pyrite:F3} が鉛室法 {lead:F3} 以下＝硫黄の地理の不足の代替でなくなった");
    }

    [Fact]
    public void 使い手の表_硫酸とソーダ灰とその両方()
    {
        var r = Nation().Regions[0];
        // 精査 docs §5-1 の割り振りから手で書いた期待（札＝財〈レシピ〉）
        string[] acid = ["火薬〈ダイナマイト〉", "キニーネ", "紙", "肥料", "肥料〈ハーバーボッシュ〉", "肥料〈グアノ肥料〉", "火薬〈無煙火薬〉", "絹織物〈人絹〉", "染料〈合成染料〉", "ソーダ灰〈ルブラン法〉"];
        string[] alkali = ["石鹸", "石鹸〈獣脂石鹸〉", "ガラス", "紙", "絹織物〈人絹〉", "染料〈合成染料〉"];
        string[] both = ["紙", "絹織物〈人絹〉", "染料〈合成染料〉"];
        Assert.Equal(acid.OrderBy(x => x, StringComparer.Ordinal), UsersOf(r, Catalog.SulfuricAcidId));
        Assert.Equal(alkali.OrderBy(x => x, StringComparer.Ordinal), UsersOf(r, Catalog.SodaAshId));
        Assert.Equal(both.OrderBy(x => x, StringComparer.Ordinal), UsersOf(r, Catalog.SulfuricAcidId, Catalog.SodaAshId));
        // 化学薬品の外へ出した行（酸でもアルカリでもない）：塩素・アンモニア・根菜の糖・カーバイドは硫酸もソーダ灰も使わない
        // (2113) c317md 医薬品の既定の作り方〈生薬〉は果実だけ＝酸とアルカリの使い手の表から外した（旧の表は 3 つの集合に医薬品）
        foreach (var label in new[] { "医薬品", "化学兵器", "冷蔵庫", "砂糖〈甜菜糖〉", "ゴム〈合成ゴム〉", "セメント", "内燃機関", "加工肉", "缶詰〈魚の缶詰〉" })
        {
            Assert.DoesNotContain(label, UsersOf(r, Catalog.SulfuricAcidId));
            Assert.DoesNotContain(label, UsersOf(r, Catalog.SodaAshId));
        }
    }

    [Fact]
    public void 元素の出どころ_酸の行に塩が無くアルカリの行にナトリウムか灰がある()
    {
        var r = Nation().Regions[0];
        int[] labor = [Catalog.LaborId, Catalog.AdvLaborId, Catalog.FarmLaborId];
        foreach (var p in r.Producers.Where(p => p.GoodId == Catalog.SulfuricAcidId))
        {
            Assert.DoesNotContain(p.Inputs, i => i.GoodId == Catalog.SaltId);   // 酸の行からナトリウムは出ない（旧の化学薬品の行は塩を含んだ）
            Assert.DoesNotContain(p.Inputs, i => i.GoodId == Catalog.SodaAshId);
            Assert.Contains(p.Inputs, i => i.GoodId == Catalog.SulfurId || i.GoodId == Catalog.CopperOreId);   // 硫黄の出どころ（硫黄・含銅黄鉄鉱）
        }
        foreach (var p in r.Producers.Where(p => p.GoodId == Catalog.SodaAshId))
        {
            Assert.Contains(p.Inputs, i => i.GoodId == Catalog.SaltId || i.GoodId == Catalog.TimberId);   // ナトリウムの出どころ（塩）か灰（木）
            if (p.RecipeName.Length > 0) Assert.Contains(p.Inputs, i => i.GoodId == Catalog.SaltId);   // 新しい製法は塩から（ルブラン法の硫酸は塩を分ける薬）
            // 酸の材料だけからアルカリを作らない：労働・硫酸を除いた材料が 1 つはある
            Assert.Contains(p.Inputs, i => !labor.Contains(i.GoodId) && i.GoodId != Catalog.SulfuricAcidId);
        }
        // 割った財を使う行の材料の取り違えを突き合わせる（付け替えた行の出どころ）
        Assert.Contains(r.Producers.First(p => p.GoodId == Catalog.FertilizerId && p.RecipeName.Length == 0).Inputs, i => i.GoodId == Catalog.LivestockId);   // 骨
        Assert.Contains(r.Producers.First(p => p.GoodId == Catalog.ChemicalWeaponId).Inputs, i => i.GoodId == Catalog.SaltId);   // 塩素は塩から
        Assert.Contains(r.Producers.First(p => p.GoodId == Catalog.GlassId).Inputs, i => i.GoodId == Catalog.SodaAshId);   // 融剤
        Assert.Contains(r.Producers.First(p => p.GoodId == Catalog.SoapId && p.RecipeName.Length == 0).Inputs, i => i.GoodId == Catalog.SodaAshId);   // 鹸化
        Assert.DoesNotContain(r.Producers.First(p => p.GoodId == Catalog.CombustionEngineId).Inputs, i => i.GoodId == Catalog.CrudeOilId);   // 燃料は材料でない
    }

    [Fact]
    public void 化学薬品の財と定数は残っていない()
    {
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "化学薬品");
        Assert.Equal("硫酸", NameOf(33));
        Assert.Equal("ソーダ灰", NameOf(88));   // (1789) c235el 送電網を消して 128→90 へ詰めた
        Assert.Equal(123, Catalog.Goods.Length);   // (2001) c288sk ビールと蒸留酒を酒へ畳んで 123・(1873) c258dg クロムとダイナマイトを消して 124・(1850) c252mp 兵力を消して 126・(1843) c250he 高等教育を消して 127・★(550) 129→130＝建造物を末尾に足した（線 fb）・(1789) c235el 送電網と電化インフラを消して 128
        // ソース全域に旧の定数の読み手が 0（この文字列はここで組み立てる＝自分に当たらない）
        string token = "Chemicals" + "Id";
        string root = GoodIdGuardTests.RepoRoot();
        var hits = new List<string>();
        foreach (var dir in new[] { "PriceOfBread.SimCore", "PriceOfBread.Display", "PriceOfBread.Runner", "PriceOfBread.App", "PriceOfBread.Tests", "PriceOfBread.Tests.Ui" })
            foreach (var f in Directory.EnumerateFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
                int line = 0;
                foreach (var text in File.ReadLines(f)) { line++; if (text.Contains(token)) hits.Add($"{Path.GetRelativePath(root, f)}:{line}"); }
            }
        Assert.True(hits.Count == 0, "旧の定数の読み手が残っている：" + string.Join(", ", hits));
    }

    [Fact]
    public void 発見の表_末尾の3行と既存の添字()
    {
        var d = Catalog.Discoveries;
        int dye = Array.FindIndex(d, x => x.Name == "合成染料");
        int leb = Array.FindIndex(d, x => x.Name == "ルブラン法"), sol = Array.FindIndex(d, x => x.Name == "ソルベー法"), ele = Array.FindIndex(d, x => x.Name == "電解");
        Assert.True(dye >= 0 && leb == dye + 1 && sol == dye + 2 && ele == dye + 3, "ルブラン法・ソルベー法・電解は合成染料の直後（添字を動かさない）");
        Assert.Equal(("ソーダ灰", 1790), (NameOf(d[leb].Good), d[leb].Decade));
        Assert.Equal(("ソーダ灰", 1860), (NameOf(d[sol].Good), d[sol].Decade));
        Assert.Equal(("ソーダ灰", 1890), (NameOf(d[ele].Good), d[ele].Decade));
        Assert.Equal("石炭火力", d[ele].After);
        int pyr = Array.FindIndex(d, x => x.Name == "黄鉄鉱法");
        Assert.Equal("硫酸", NameOf(d[pyr].Good));
        foreach (int row in new[] { leb, sol, ele }) Assert.Equal(DiscoveryField.Process, d[row].Field);
    }

    [Fact]
    public void 生産者_全ての州にソーダ灰の既定と並存3本があり発見の行に結ばれている()
    {
        var w = Nation();
        foreach (var r in w.Regions)
        {
            var soda = r.Producers.Where(p => p.GoodId == Catalog.SodaAshId).ToList();
            Assert.Equal(4, soda.Count);
            Assert.Single(soda, p => p.RecipeName.Length == 0);
            foreach (var name in new[] { "ルブラン法", "ソルベー法", "電解" })
            {
                var p = soda.Single(x => x.RecipeName == name);
                Assert.True(p.DiscoveryRow >= 0, $"{r.Name}:{name} が発見の行に結ばれていない");
                Assert.Equal(name, Catalog.Discoveries[p.DiscoveryRow].Name);
                Assert.Equal(0.0, Discovery.Gate(r, p, w.Discovered));   // 未発見の国では門が閉じている
            }
        }
    }
}
