namespace PriceOfBread.SimCore;

public static class CultureRealms
{
    public sealed record CultureRealm(string Culture, string Name, string GreatName, string Capital, string[] Cities, (string Nation, int Held)[] InitialHeld);

    internal const int TierA = 2, TierB = 3;

    public static readonly CultureRealm[] Table =
    [
        new("イタリア", "イタリア王国", "ローマ帝国", "ローマ",
            ["ミラノ", "トリエステ", "トリノ", "ノヴァーラ", "ジェノヴァ", "ローマ", "ボローニャ", "チヴィタヴェッキア", "フィレンツェ", "リヴォルノ", "ヴェネツィア", "パドヴァ"],
            [("オーストリア", 2), ("サルデーニャ＝ピエモンテ", 2), ("ジェノヴァ", 1), ("教皇領", 3), ("トスカーナ", 2), ("ヴェネツィア", 2)]),
        new("ドイツ", "ドイツ帝国", "神聖ローマ帝国", "ベルリン",
            ["ベルリン", "シュテッティン", "ケーニヒスベルク", "ブレスラウ", "ウィーン", "グラーツ", "ケルン", "ミュンヘン", "ドレスデン", "ハノーファー", "クックスハーフェン", "シュトゥットガルト"],
            [("プロイセン", 4), ("オーストリア", 2), ("ライン諸邦", 1), ("バイエルン", 1), ("ザクセン", 1), ("ハノーファー", 2), ("ヴュルテンベルク", 1)]),
        new("アラブ", "アラブ王国", "カリフ国", "ダマスカス",
            ["カイロ", "ダマスカス", "エルサレム", "バグダード", "バスラ", "マサワ", "ディルイーヤ", "カティーフ", "サヌア", "モカ", "マスカット", "サラーラ", "フェズ", "マラケシュ", "タンジェ", "アデン", "アルジェ", "オラン"],
            [("オスマン", 6), ("アラビア", 2), ("イエメン", 2), ("オマーン", 2), ("モロッコ", 3), ("ラヘジ", 1), ("アルジェ摂政国", 2)]),
        new("マラーター", "マラーター王国", "マラーター帝国", "プーナ",
            ["プーナ", "ナーグプル", "グワーリヤル", "インドール", "バローダ", "バサイン"],
            [("マラータ同盟", 6)]),
        new("漢", "中華", "中華帝国", "北京",
            ["北京", "南京", "済南", "成都", "開封", "上海", "天津", "漢口", "長沙", "杭州", "広州", "西安", "福州", "桂林", "昆明", "台北", "蘭州"],
            [("清", 17)]),
    ];

    private static readonly Dictionary<string, CultureRealm> ByCulture = BuildByCulture();

    public static readonly FormationRule[] Rules = Build();

    private static Dictionary<string, CultureRealm> BuildByCulture()
    {
        var map = new Dictionary<string, CultureRealm>();
        foreach (var realm in Table) map[realm.Culture] = realm;
        return map;
    }

    private static FormationRule[] Build()
    {
        var rules = new List<FormationRule>();
        foreach (var realm in Table)
        {
            string[] cities = realm.Cities;
            if (cities.Length < 2) continue;
            int n = cities.Length;
            rules.Add(new FormationRule(realm.GreatName, TierB, null, realm.Culture, null, null, [.. cities],
                NewCapital: realm.Capital, CultureOrigin: realm.Culture));
            int half = n / 2 + 1;
            if (half < n)
                rules.Add(new FormationRule(realm.Name, TierA, null, realm.Culture, null, null, [],
                    AnyOfSet: [.. cities], AnyOfMin: half, NewCapital: realm.Capital, CultureOrigin: realm.Culture));
        }
        return [.. rules];
    }

    public static bool HasGained(Diplomacy d, Power p, string culture)
    {
        if (!ByCulture.TryGetValue(culture, out var realm)) return false;
        int now = 0;
        foreach (var city in realm.Cities) if (Formations.OwnsRegion(d, p, city)) now++;
        string holder = p.BaseName ?? p.Name;
        int held = 0;
        foreach (var (nation, count) in realm.InitialHeld) if (nation == holder) { held = count; break; }
        return now > held;
    }
}
