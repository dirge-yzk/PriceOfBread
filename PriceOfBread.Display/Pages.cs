namespace PriceOfBread.SimCore.Display;

/// <summary>画面の 9 ページ（設計 docs/202610/20261023 §3）。表示の目録は文字と読み口だけを持つ＝盤面に書かない・状態を持たない・計算の順序も係数も持たない
/// （<see cref="PlayText"/> と同じ立場＝シムの軌道に触れない）。</summary>
public enum Page { Production, Market, FiscalMoney, Population, PoliticsLaw, DiplomacyWar, Discovery, Trade, Finance, Rights, ProvinceList }

/// <summary>ページの切り替えキー。生産は Tab（地図との切り替え・作者の指示 2026-11-04）・残りのページは優先度の列 <see cref="Priority"/>（作者の指示 2026-10-23
/// 「QWERASDFZXCV の優先度で、順に埋める」・2026-12-09「速度は1-2-3ボタンに戻す。合わせてWASD移動を廃止し、QWERASDFZXCVにメニューを配置」）を前から、<see cref="HeaderOrder"/> の並びの順に割り当てる（生産を除く。速度は数字の 1〜3）。
/// 地図にはキーが無い（Tab で生産と切り替える・開いているページのキーをもう一度押すか Esc で戻る）。
/// 割り当ては列と並びの順から導く＝表を手で書かない（ページを足すと自動で次のキーが埋まる）。</summary>
public static class PageKeys
{
    /// <summary>キーの優先度の列（作者の指示）。2026-11-28 作者「WASD をカメラ移動に」＝W・A・S・D を外した。
    /// 2026-12-06 作者「速度操作をF1、F2、F3に割り振り、1,2,3,4,q,e,r,f,z,x,c,vにキーを割り当てよう」＝数字の 1〜4 を先頭に足し、G を外した。
    /// 2026-12-09 作者「速度は1-2-3ボタンに戻す。合わせてWASD移動を廃止し、QWERASDFZXCVにメニューを配置」＝数字を外し、W・A・S・D を戻した（地図のキーのカメラは廃止）。</summary>
    public const string Priority = "QWERASDFZXCV";

    /// <summary>ページの名前（ヘッダーの押し釦）。漢字 1 字の名前・かっこの補足は置かない。2026-11-28 作者：財価格→価格・外交と戦争→外交（ヘッダーを 1 行に収める）。</summary>
    public static string Name(Page page) => page switch
    {
        Page.Production => "生産",
        Page.Market => "価格",
        Page.Trade => "貿易",
        Page.Finance => "金融",
        Page.Rights => "政権",
        Page.FiscalMoney => "収支",
        Page.Population => "POP",
        Page.PoliticsLaw => "法律",
        Page.DiplomacyWar => "外交",
        Page.Discovery => "発見",
        Page.ProvinceList => "州一覧",   // 作者 2026-12-16「州の一覧→州一覧」。 人口から分けた州の表（2026-12-05 作者の指摘 15・2026-12-06 キーの割り当て）。窓「州」（地図で指す州）とは別
        _ => "",
    };

    /// <summary>ヘッダーの押し釦の並び（手で書くのは 1 か所・関連の順・作者の指示 2026-11-23）。キーはこの並びの順に <see cref="Priority"/> から振る（宣言の順ではない）。</summary>
    public static IReadOnlyList<Page> HeaderOrder { get; } =
    [
        Page.Production, Page.Market, Page.Trade, Page.FiscalMoney, Page.Finance,
        Page.Population, Page.ProvinceList, Page.PoliticsLaw, Page.Rights, Page.DiplomacyWar, Page.Discovery,
    ];

    /// <summary>地図の名前。</summary>
    public const string MapName = "地図";

    /// <summary>生産のキーの名前（押し釦の文字）。生産だけは文字のキーでなく Tab。</summary>
    public const string ProductionKeyName = "Tab";

    /// <summary>ページの文字のキー（<see cref="Priority"/> の前から、生産を除く並びの順）。生産は文字のキーを持たない（'\0'）。</summary>
    public static char Key(Page page) => page == Page.Production ? '\0' : Priority[HeaderOrder.ToList().IndexOf(page) - 1];

    /// <summary>空きのキー（最後のページの次から末尾まで）。</summary>
    public static string FreeKeys => Priority[(System.Enum.GetValues<Page>().Length - 1)..];

    /// <summary>キーで引くページ。文字のキーを持つページでなければ null（生産の Tab は文字でないので引かない）。</summary>
    public static Page? PageOfKey(char key)
    {
        char k = char.ToUpperInvariant(key);
        foreach (var p in System.Enum.GetValues<Page>()) if (p != Page.Production && Key(p) == k) return p;
        return null;
    }

    /// <summary>押し釦の文字（「Tab:生産」「Q:財価格」の形）。</summary>
    public static string ButtonText(Page page) => $"{(page == Page.Production ? ProductionKeyName : Key(page).ToString())}：{Name(page)}";
}
