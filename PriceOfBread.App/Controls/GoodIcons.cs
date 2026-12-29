using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.Controls;

/// <summary>画像の共通の読み込み（avares:// の 1 本のパスを 1 回だけ読み使い回す）。無い・読めない時は null。財のアイコン・国旗・階級の絵が共有する。
/// 実行ファイルの横に assets_dir.txt（1 行目＝Assets のフォルダ）があれば、そのフォルダの画像を先に読む＝画像を足しても建て直さずに起動し直すだけで出る。</summary>
public static class Pictures
{
    private const string Prefix = "avares://PriceOfBread.App/Assets/";
    /// <summary>(2395) 鍵つきの並びに強い辞書（画面の糸と読み込みの糸が同時に Load する）。読めない絵の null も覚える。</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, IImage?> Cache = new();

    /// <summary>先に読むディスクのフォルダ（Assets に当たる）。無ければ埋め込みの画像だけ。</summary>
    public static string? DiskRoot { get; set; } = ReadDiskRoot();

    private static string? ReadDiskRoot()
    {
        try
        {
            string file = System.IO.Path.Combine(AppContext.BaseDirectory, "assets_dir.txt");
            if (!System.IO.File.Exists(file)) return null;
            foreach (var line in System.IO.File.ReadAllLines(file))
            {
                string dir = line.Trim();
                if (dir.Length > 0) return System.IO.Directory.Exists(dir) ? dir : null;
            }
        }
        catch { }
        return null;
    }

    /// <summary>埋め込みのパスに当たるディスクの画像のパス（DiskRoot が無い・ファイルが無い時は null）。</summary>
    public static string? DiskPathOf(string uriText)
    {
        if (DiskRoot is null || !uriText.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        string path = System.IO.Path.Combine(DiskRoot, uriText[Prefix.Length..].Replace('/', System.IO.Path.DirectorySeparatorChar));
        return System.IO.File.Exists(path) ? path : null;
    }

    private static IImage? FromDisk(string uriText)
    {
        if (DiskPathOf(uriText) is not { } path) return null;
        try { return new Bitmap(path); } catch { return null; }
    }

    public static IImage? Load(string uriText)
    {
        return Cache.GetOrAdd(uriText, static u => FromDisk(u) ?? Embedded(u));
    }

    private static IImage? Embedded(string uriText)
    {
        try
        {
            var uri = new Uri(uriText);
            if (!AssetLoader.Exists(uri)) return null;
            using var s = AssetLoader.Open(uri);
            return new Bitmap(s);
        }
        catch { return null; }
    }

    internal static string Of(string folder, string file) => Prefix + folder + "/" + file + ".png";
}

/// <summary>財のアイコン（Assets/Goods/＜財の名＞.png）。画像が無い財は null（空）。
/// 財の Id から目録の名を引いて実行時にパスを組む（番号をファイル名にしない＝財の削減で番号が振り直されても名前の通りに引く）。</summary>
public static class GoodIcons
{
    public static string UriOf(int goodId) => Pictures.Of("Goods", Catalog.Goods[goodId].Name);

    public static IImage? Of(int goodId) => goodId < 0 || goodId >= Catalog.Goods.Length ? null : Pictures.Load(UriOf(goodId));

    public static IImage? OfKey(string? rowKey) => int.TryParse(rowKey, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? Of(id) : null;

    /// <summary>行の鍵が財の Id である表（先頭の列の名前の左にアイコンを置く）。</summary>
    public static bool IsGoodTable(string tableKey) => GoodTableKeys.Contains(tableKey);

    private static readonly HashSet<string> GoodTableKeys = ["market.prices", "production.goods", "production.labor", "trade.imports", "trade.exports"];
}

/// <summary>財の Id（整数）から画像へ（axaml の束縛用）。</summary>
public sealed class GoodIconConverter : IValueConverter
{
    public static readonly GoodIconConverter Instance = new();
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int id ? GoodIcons.Of(id) : null;
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>国旗（Assets/Flags/＜国名＞.png）。同名の画像が無い国（ゲーム中にできる国・反乱勢力など）は _unknown。国名はシミュが付けた名のまま引く。</summary>
public static class FlagIcons
{
    public const string UnknownFile = "_unknown";

    public static string UriOf(string nation) => Pictures.Of("Flags", nation);

    /// <summary>旗を探す名の順＝与えられた名そのまま→政体の語（○○王国・○○共和国など）を外した元の名。内戦の反乱勢力（頭書きの名）は親の旗を借りない。</summary>
    public static IEnumerable<string> Candidates(string nation)
    {
        yield return nation;
        string bare = PriceOfBread.SimCore.SecessionNames.StripPolityTitle(nation);
        if (bare != nation) yield return bare;
    }

    public static IImage? Of(string? nation)
    {
        if (!string.IsNullOrEmpty(nation))
        {
            foreach (var c in Candidates(nation))
                if (Pictures.Load(UriOf(c)) is { } img) return img;
            if (RebelFile(nation) is { } rebel && Pictures.Load(UriOf(rebel)) is { } r) return r;
        }
        return Pictures.Load(Pictures.Of("Flags", UnknownFile));
    }

    /// <summary>内戦の反乱勢力の旗の名（<see cref="PriceOfBread.SimCore.SecessionNames.CivilWarName"/> の頭書き）。
    /// 頭が政体の語（王政・共和制など）→ _rebel_＜その語＞、運動の名＋「・」→ _rebel_運動。頭書きの無い名は null。同名の旗が先に見つかる国はここへ来ない。</summary>
    public static string? RebelFile(string name)
    {
        int i = 0;
        if (name.StartsWith('第'))   // 同名の 2 つ目以降（第2…）
        {
            i = 1;
            while (i < name.Length && char.IsAsciiDigit(name[i])) i++;
            if (i == 1) i = 0;
        }
        var rest = name.AsSpan(i);
        string? best = null;
        foreach (var p in Enum.GetValues<PriceOfBread.SimCore.Polity>())
            if (PriceOfBread.SimCore.SecessionNames.PolityPrefix(p) is { Length: > 0 } head && rest.Length > head.Length
                && rest.StartsWith(head, StringComparison.Ordinal) && (best is null || head.Length > best.Length))
                best = head;   // 長い方（立憲王政＞王政）
        if (best is not null) return "_rebel_" + best;
        // 運動の名＝「＜州＞の＜…＞」（Factions.DisplayName）＋「・」＋元の国名。「ヌエバ・グラナダ」のような「・」入りの国名と分けるため、「の」より後ろの「・」だけを見る
        int no = rest.IndexOf('の');
        int dot = no > 0 ? rest[no..].IndexOf('・') : -1;
        return dot > 0 && no + dot < rest.Length - 1 ? "_rebel_運動" : null;
    }
}

/// <summary>階級の絵（Assets/PopClasses/＜PopClass の番号＞.png・番号は階級の番号そのまま＝全身の人物）。無ければ null（空）。</summary>
public static class ClassIcons
{
    public static string UriOf(int classId) => Pictures.Of("PopClasses", classId.ToString(CultureInfo.InvariantCulture));

    public static IImage? Of(int classId) => classId < 0 ? null : Pictures.Load(UriOf(classId));

    /// <summary>行の鍵「class.＜番号＞」「class.＜番号＞.＜党派＞」の番号の部分から。</summary>
    public static IImage? OfKey(string? rowKey)
    {
        if (rowKey is null || !rowKey.StartsWith("class.", StringComparison.Ordinal)) return null;
        var rest = rowKey.AsSpan(6);
        int dot = rest.IndexOf('.');
        return int.TryParse(dot < 0 ? rest : rest[..dot], NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? Of(id) : null;
    }
}

/// <summary>ページのアイコン（Assets/Tabs/＜名＞.png・10 ページに 1 枚ずつ）。ヘッダーのページの釦と、年表の行の頭（その報せを見るページ）が使う。</summary>
public static class TabIcons
{
    public static string File(PriceOfBread.SimCore.Display.Page page) => page switch
    {
        PriceOfBread.SimCore.Display.Page.Production => "production",
        PriceOfBread.SimCore.Display.Page.Market => "goods-prices",
        PriceOfBread.SimCore.Display.Page.Trade => "trade",
        PriceOfBread.SimCore.Display.Page.Finance => "finance",
        PriceOfBread.SimCore.Display.Page.Rights => "government",
        PriceOfBread.SimCore.Display.Page.FiscalMoney => "budget",
        PriceOfBread.SimCore.Display.Page.Population => "population",
        PriceOfBread.SimCore.Display.Page.PoliticsLaw => "laws",
        PriceOfBread.SimCore.Display.Page.DiplomacyWar => "diplomacy-war",
        PriceOfBread.SimCore.Display.Page.Discovery => "discovery",
        _ => "",
    };

    public static IImage? Of(PriceOfBread.SimCore.Display.Page? page) => page is { } p && File(p).Length > 0 ? Pictures.Load(Pictures.Of("Tabs", File(p))) : null;
}

/// <summary>量のアイコン（Assets/Quantity/＜英字＞.png・64×64）。上の帯の各項目と法の窓の政治資本の行が名前の前に置く。同じ名前のファイルを差し替えるだけで絵が変わる。</summary>
public static class QuantityIcons
{
    /// <summary>項目の名前（上の帯の Key）→ ファイル名。絵を持たない名前は空。</summary>
    public static string File(string key) => key switch
    {
        "国庫" => "money", "国債" => "debt", "GDP" => "gdp", "不満度" => "discontent",
        "闘争度" => "militancy", "正統性" => "legitimacy", "政治資本" => "political_capital",
        _ => "",
    };

    public static IImage? Of(string key) => File(key) is { Length: > 0 } f ? Pictures.Load(Pictures.Of("Quantity", f)) : null;
}
