using Avalonia.Media;

namespace PriceOfBread.App.Controls;

/// <summary>州と POP の宗教名から宗教のアイコン（Assets/Religions/＜宗教名＞.png）を引く。画像が無い宗教は null（空）。
/// 名の一覧は書かない＝画像を足せば（assets_dir.txt の指すフォルダに置けば）建て直さずに出る。シミュの名と画像の名が違う物だけ読み替える。</summary>
public static class ReligionIcons
{
    public static string? UriOf(string? religion)
        => string.IsNullOrEmpty(religion) ? null : Pictures.Of("Religions", religion == "ヒンドゥー" ? "ヒンドゥー教" : religion);

    public static IImage? Of(string? religion) => UriOf(religion) is { } uri ? Pictures.Load(uri) : null;
}
