using System.Runtime.CompilerServices;
using PriceOfBread.App.Controls;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>財のアイコンの番人：目録の全ての財に、財の Id から組んだ画像の資源がある（番号は書かず目録を回す）。</summary>
public class GoodIconTests
{
    private static string Here([CallerFilePath] string p = "") => p;

    private static string GoodsDir(string root) => Path.Combine(root, "PriceOfBread.App", "Assets", "Goods");

    [Fact]
    public void 目録の全ての財に名のアイコンの資源がある()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        Assert.Contains(@"Assets\**", File.ReadAllText(Path.Combine(root, "PriceOfBread.App", "PriceOfBread.App.csproj")));   // 資源として埋め込む宣言
        var missing = new List<string>();
        for (int g = 0; g < Catalog.Goods.Length; g++)
            if (!File.Exists(Path.Combine(GoodsDir(root), Uri.UnescapeDataString(GoodIcons.UriOf(g).Split('/')[^1])))) missing.Add(g + ":" + Catalog.Goods[g].Name);
        Assert.True(missing.Count == 0, "アイコンの無い財: " + string.Join(", ", missing));
    }

    [Fact]
    public void アイコンのファイルの集合は財の名の集合と同じ()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        var files = Directory.GetFiles(GoodsDir(root), "*.png").Select(f => Path.GetFileNameWithoutExtension(f)).Order(StringComparer.Ordinal).ToList();
        var names = Catalog.Goods.Select(g => g.Name).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(122, names.Count);   // 目録の財の数（goods.json）・fx/tin 錫鉱を消して 122・(2001) c288sk ビールと蒸留酒を酒へ畳んで 123・(1873) c258dg クロムとダイナマイトを消して 124
        Assert.Empty(files.Except(names));   // 今の財に無い絵
        Assert.Empty(names.Except(files));   // 絵の無い財
        Assert.Equal(names.Count, files.Count);
    }

    [Fact]
    public void アイコンは財の番号でなく名の通りに引く()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        // 期待値は goods.json を直に読んだ名から作る（Catalog から作らない）
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "PriceOfBread.SimCore", "goods.json")).TrimStart('\uFEFF'));
        int n = 0;
        foreach (var el in doc.RootElement.EnumerateArray())
        {
            int id = el.GetProperty("id").GetInt32();
            string name = el.GetProperty("name").GetString()!;
            Assert.EndsWith("/" + Uri.EscapeDataString(name) + ".png", GoodIcons.UriOf(id).Replace(name, Uri.EscapeDataString(name)));
            Assert.Equal(name, Catalog.Goods[id].Name);
            n++;
        }
        Assert.Equal(Catalog.Goods.Length, n);
        Assert.DoesNotContain("/" + 5 + ".png", GoodIcons.UriOf(5));
    }

    [Fact]
    public void 世界データに登場する宗教のアイコンが全てある()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        var provinces = WorldData.Nations().SelectMany(nation => nation.Provinces).Select(province => province.Religion);
        foreach (var religion in provinces.Concat(Places.All.Select(place => place.Religion)).Where(r => !string.IsNullOrEmpty(r)).Distinct())
        {
            string? uri = ReligionIcons.UriOf(religion);
            Assert.NotNull(uri);
            Assert.True(File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "Religions", uri.Split('/')[^1])), religion);
        }
        Assert.Equal(ReligionIcons.UriOf("ヒンドゥー教"), ReligionIcons.UriOf("ヒンドゥー"));
        Assert.Null(ReligionIcons.UriOf(null));
    }

    [Fact]
    public void 財の表の行の鍵から財の番号へ戻る()
    {
        Assert.True(GoodIcons.IsGoodTable("production.goods"));
        Assert.False(GoodIcons.IsGoodTable("pop.regions"));
    }

    [Fact]
    public void 横のフォルダの画像を埋め込みより先に引く()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_assets_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "Flags"));
        string file = Path.Combine(dir, "Flags", "試しの国.png");
        File.WriteAllBytes(file, [0]);
        var before = Pictures.DiskRoot;
        try
        {
            Pictures.DiskRoot = dir;
            Assert.Equal(file, Pictures.DiskPathOf(FlagIcons.UriOf("試しの国")));
            Assert.Null(Pictures.DiskPathOf(FlagIcons.UriOf("無い国")));
            Pictures.DiskRoot = null;
            Assert.Null(Pictures.DiskPathOf(FlagIcons.UriOf("試しの国")));
        }
        finally { Pictures.DiskRoot = before; Directory.Delete(dir, true); }
    }

    [Fact]
    public void 開始国の全てに国旗の画像がある()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        var missing = new List<string>();
        foreach (var n in WorldData.Nations())
            if (!File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "Flags", n.Name + ".png"))) missing.Add(n.Name);
        Assert.True(missing.Count == 0, "国旗の無い開始国: " + string.Join(", ", missing));
        Assert.True(File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "Flags", FlagIcons.UnknownFile + ".png")));
    }

    [Fact]
    public void 政体の語が付いた表示名でも元の国名の旗を引く()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        var n = WorldData.Nations().First(x => File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "Flags", x.Name + ".png")));
        foreach (var title in new[] { "王国", "共和国", "立憲王国", "帝国" })
            Assert.Contains(n.Name, FlagIcons.Candidates(n.Name + title));
        Assert.Equal(new[] { "王政・" + n.Name }, FlagIcons.Candidates("王政・" + n.Name).Take(1).ToArray());   // 反乱勢力は親の旗を借りない
    }

    [Fact]
    public void 内戦の反乱勢力は頭書きの旗を引く()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        var heads = Enum.GetValues<Polity>().Select(SecessionNames.PolityPrefix).Where(h => h.Length > 0).ToList();
        Assert.Equal(8, heads.Count);
        foreach (var h in heads)
        {
            Assert.Equal("_rebel_" + h, FlagIcons.RebelFile(h + "フランス"));
            Assert.Equal("_rebel_" + h, FlagIcons.RebelFile("第2" + h + "フランス"));
            Assert.True(File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "Flags", "_rebel_" + h + ".png")), h);
        }
        Assert.Equal("_rebel_立憲王政", FlagIcons.RebelFile("立憲王政イギリス"));   // 長い方の語（王政ではない）
        Assert.Equal("_rebel_運動", FlagIcons.RebelFile("パリの急進派労働者・フランス"));
        Assert.Equal("_rebel_運動", FlagIcons.RebelFile("ラス・パルマスの急進派労働者・ラ・プラタ"));
        Assert.True(File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "Flags", "_rebel_運動.png")));
        foreach (var plain in new[] { "フランス", "ヌエバ・グラナダ", "ラ・プラタ", "第2フランス", "王政" })
            Assert.Null(FlagIcons.RebelFile(plain));
    }

    [Fact]
    public void 階級の番号の全てに絵がある()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Here()))!;
        var missing = new List<int>();
        for (int c = 0; c < PopClass.Count; c++)
            if (!File.Exists(Path.Combine(root, "PriceOfBread.App", "Assets", "PopClasses", ClassIcons.UriOf(c).Split('/')[^1]))) missing.Add(c);
        Assert.True(missing.Count == 0, "絵の無い階級の番号: " + string.Join(", ", missing));
    }
}
