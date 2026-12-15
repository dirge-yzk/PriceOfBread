namespace PriceOfBread.SimCore;

public sealed record FormationRule(
    string NewName,
    int Tier,
    string[]? BaseNames,
    string? CultureIs,
    string? ReligionIs,
    string[]? ExcludeBaseNames,
    string[] RequiredAll,
    string[]? ReligionAnyOf = null,
    string[]? AnyOfSet = null,
    int AnyOfMin = 0,
    string? NewCapital = null,
    string? CultureOrigin = null,
    Polity[]? PolityAnyOf = null,     // (1905) 政体の名簿（null は問わない）＝データの欄
    bool CapitalInRange = false       // (1905) 今の都（Regions[0]）が RequiredAll か AnyOfSet に在る国だけ（refute 16 の述語）＝データの欄
);

public static class Formations
{
    private const int NationalistShareIndex = 4;

    public static readonly FormationRule[] Rules =
    [
        new FormationRule("ローマ", Tier: 4,
            BaseNames: null, CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ローマ", "イスタンブール", "カイロ"],
            ReligionAnyOf: ["カトリック", "プロテスタント", "正教", "イスラム", "シーア派"],
            AnyOfSet: ["ナポリ", "パレルモ", "カリャリ", "ミラノ", "ヴェネツィア", "パドヴァ", "フィレンツェ",
                       "ボローニャ", "ジェノヴァ", "トリノ", "ノヴァーラ", "マルセイユ", "リヨン", "ボルドー",
                       "マドリード", "バルセロナ", "セビーリャ", "バレンシア", "リスボン", "ポルト",
                       "アテネ", "サロニカ", "スミルナ", "アンカラ", "エルズルム", "ダマスカス", "エルサレム",
                       "ベオグラード", "ソフィア", "ブカレスト"], AnyOfMin: 8,
            NewCapital: "ローマ"),

        new FormationRule("神聖ローマ", Tier: 3,
            BaseNames: ["オーストリア", "プロイセン"], CultureIs: "ドイツ", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ウィーン", "プラハ", "ベルリン", "ミュンヘン", "ケルン",
                          "ドレスデン", "ハノーファー", "シュトゥットガルト", "ミラノ"]),

        new FormationRule("ビザンツ", Tier: 3,
            BaseNames: null, CultureIs: null, ReligionIs: "正教", ExcludeBaseNames: ["オスマン"],
            RequiredAll: ["イスタンブール", "アンカラ", "スミルナ", "エルズルム"],
            AnyOfSet: ["アテネ", "サロニカ", "ソフィア", "ベオグラード", "ブカレスト"], AnyOfMin: 2,
            NewCapital: "イスタンブール"),

        new FormationRule("ドイツ", Tier: 2,
            BaseNames: ["プロイセン", "バイエルン", "ザクセン", "ハノーファー", "ヴュルテンベルク", "ライン諸邦"],
            CultureIs: "ドイツ", ReligionIs: null, ExcludeBaseNames: ["オーストリア"],
            RequiredAll: ["ベルリン", "シュテッティン", "ケーニヒスベルク", "ブレスラウ", "ケルン",
                          "ドレスデン", "ハノーファー", "ミュンヘン", "シュトゥットガルト"]),

        new FormationRule("イタリア", Tier: 2,
            BaseNames: ["サルデーニャ＝ピエモンテ", "両シチリア", "教皇領", "トスカーナ", "ヴェネツィア", "ジェノヴァ"],
            CultureIs: "イタリア", ReligionIs: null, ExcludeBaseNames: ["オーストリア"],
            RequiredAll: ["トリノ", "ジェノヴァ", "ミラノ", "ヴェネツィア", "フィレンツェ", "ボローニャ", "ローマ", "ナポリ"],
            NewCapital: "ローマ"),

        new FormationRule("北ドイツ連邦", Tier: 1,
            BaseNames: ["プロイセン"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ベルリン", "シュテッティン", "ケーニヒスベルク", "ブレスラウ", "ケルン", "ドレスデン", "ハノーファー"]),


        new FormationRule("フランス帝国", Tier: 3,
            BaseNames: ["フランス"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["パリ", "ブリュッセル", "アムステルダム", "ミラノ"],
            AnyOfSet: ["ケルン", "ジェノヴァ", "トリノ", "バルセロナ", "マドリード", "ヴェネツィア"], AnyOfMin: 2,
            NewCapital: "パリ"),

        new FormationRule("大英帝国", Tier: 3,
            BaseNames: ["イギリス"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ロンドン", "ダブリン", "グラスゴー"],
            AnyOfSet: ["ニューヨーク", "フィラデルフィア", "チャールストン", "デリー", "ラクナウ",
                       "カイロ", "広州", "上海", "ラングーン"], AnyOfMin: 4),

        new FormationRule("ポーランド＝リトアニア", Tier: 2,
            BaseNames: ["ポーランド"], CultureIs: "ポーランド", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ワルシャワ", "ヴィルナ", "レンベルク"],
            AnyOfSet: ["キエフ", "ハリコフ", "リガ", "ブレスラウ", "ケーニヒスベルク"], AnyOfMin: 2,
            NewCapital: "ワルシャワ"),

        new FormationRule("スカンジナビア", Tier: 2,
            BaseNames: ["スウェーデン", "デンマーク"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ストックホルム", "コペンハーゲン", "クリスチャニア"],
            AnyOfSet: ["ウメオ", "ヘルシングフォシュ", "トロムソ"], AnyOfMin: 1,
            NewCapital: "ストックホルム"),

        new FormationRule("イベリア", Tier: 2,
            BaseNames: ["スペイン", "ポルトガル"], CultureIs: "スペイン", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["マドリード", "バルセロナ", "リスボン"],
            AnyOfSet: ["セビーリャ", "バレンシア", "ポルト"], AnyOfMin: 2,
            NewCapital: "マドリード"),

        new FormationRule("大ネーデルラント", Tier: 2,
            BaseNames: ["ネーデルラント"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["アムステルダム", "ブリュッセル", "リール"],
            AnyOfSet: ["ロッテルダム", "ケルン"], AnyOfMin: 2,
            NewCapital: "アムステルダム"),

        new FormationRule("ユーゴスラビア", Tier: 2,
            BaseNames: null, CultureIs: "セルビア", ReligionIs: null, ExcludeBaseNames: ["オスマン", "オーストリア"],
            RequiredAll: ["ベオグラード", "ザグレブ", "ソフィア"],
            AnyOfSet: ["ザラ", "サロニカ"], AnyOfMin: 1,
            NewCapital: "ベオグラード"),

        new FormationRule("大ブルガリア", Tier: 2,
            BaseNames: null, CultureIs: "ブルガリア", ReligionIs: null, ExcludeBaseNames: ["オスマン"],
            RequiredAll: ["ソフィア", "サロニカ", "ベオグラード"],
            AnyOfSet: ["イスタンブール", "ブカレスト", "アテネ"], AnyOfMin: 1,
            NewCapital: "ソフィア"),

        new FormationRule("ギリシャ", Tier: 2,
            BaseNames: null, CultureIs: "ギリシャ", ReligionIs: null, ExcludeBaseNames: ["オスマン"],
            RequiredAll: ["アテネ", "サロニカ", "スミルナ"],
            AnyOfSet: ["イスタンブール", "アンカラ"], AnyOfMin: 1,
            NewCapital: "アテネ"),

        new FormationRule("ハンガリー", Tier: 2,
            BaseNames: null, CultureIs: "ハンガリー", ReligionIs: null, ExcludeBaseNames: ["オーストリア"],
            RequiredAll: ["ブダペスト", "プレスブルク", "クラウゼンブルク"],
            AnyOfSet: ["ザグレブ", "ウィーン", "グラーツ"], AnyOfMin: 1,
            NewCapital: "ブダペスト"),

        new FormationRule("大ルーマニア", Tier: 2,
            BaseNames: null, CultureIs: "ルーマニア", ReligionIs: null, ExcludeBaseNames: ["オスマン", "オーストリア"],
            RequiredAll: ["ブカレスト", "クラウゼンブルク"],
            AnyOfSet: ["ソフィア", "ベオグラード", "サロニカ"], AnyOfMin: 1,
            NewCapital: "ブカレスト"),

        new FormationRule("チェコスロバキア", Tier: 1,
            BaseNames: null, CultureIs: "チェコ", ReligionIs: null, ExcludeBaseNames: ["オーストリア"],
            RequiredAll: ["プラハ", "ブリュン", "プレスブルク"],
            NewCapital: "プラハ"),

        new FormationRule("カリフ国", Tier: 3,
            BaseNames: null, CultureIs: "アラブ", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ダマスカス", "バグダード", "カイロ"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["エルサレム", "バスラ", "ディルイーヤ", "マスカット", "サヌア", "アデン", "フェズ", "マラケシュ"], AnyOfMin: 3,
            NewCapital: "バグダード"),

        new FormationRule("トゥーラーン", Tier: 3,
            BaseNames: ["オスマン", "コーカンド", "ヒヴァ", "ブハラ"], CultureIs: "トルコ", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["イスタンブール", "バクー", "タシュケント"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["カザン", "カシュガル", "アンカラ"], AnyOfMin: 2,
            NewCapital: "イスタンブール"),

        new FormationRule("マシュリク", Tier: 2,
            BaseNames: null, CultureIs: "アラブ", ReligionIs: null, ExcludeBaseNames: ["オスマン"],
            RequiredAll: ["ダマスカス", "エルサレム", "バグダード"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["バスラ", "カイロ"], AnyOfMin: 1,
            NewCapital: "ダマスカス"),

        new FormationRule("ペルシア帝国", Tier: 2,
            BaseNames: ["ペルシャ"], CultureIs: null, ReligionIs: "シーア派", ExcludeBaseNames: null,
            RequiredAll: ["テヘラン", "イスファハン", "タブリーズ"],
            AnyOfSet: ["ヘラート", "バクー", "バグダード", "カブール"], AnyOfMin: 2,
            NewCapital: "テヘラン"),

        new FormationRule("トルキスタン", Tier: 2,
            BaseNames: ["ブハラ", "ヒヴァ", "コーカンド"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ブハラ", "タシュケント"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["ヒヴァ", "カシュガル"], AnyOfMin: 1,
            NewCapital: "ブハラ"),

        new FormationRule("ドゥッラーニー帝国", Tier: 2,
            BaseNames: ["アフガニスタン"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["カブール", "カンダハール", "ヘラート"],
            AnyOfSet: ["ラホール", "メシェッド", "デリー"], AnyOfMin: 1,
            NewCapital: "カブール"),

        new FormationRule("サウード", Tier: 2,
            BaseNames: ["アラビア"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ディルイーヤ", "マスカット", "サヌア"],
            ReligionAnyOf: ["イスラム"],
            NewCapital: "ディルイーヤ"),

        new FormationRule("ルーム", Tier: 2,
            BaseNames: null, CultureIs: "トルコ", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["アンカラ", "イスタンブール", "スミルナ", "エルズルム"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["バクー", "カザン", "カシュガル", "タブリーズ"], AnyOfMin: 1,
            NewCapital: "アンカラ"),

        new FormationRule("ムワッヒド", Tier: 2,
            BaseNames: ["モロッコ"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["フェズ", "マラケシュ", "セビーリャ"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["マドリード", "バレンシア", "バルセロナ", "リスボン"], AnyOfMin: 1,
            NewCapital: "マラケシュ"),


        new FormationRule("大モンゴル", Tier: 3,
            BaseNames: null, CultureIs: "蒙古", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ウルガ", "フフホト", "北京"],
            AnyOfSet: ["カシュガル", "ラサ", "カザン", "タシュケント"], AnyOfMin: 2,
            NewCapital: "北京"),

        new FormationRule("バーラト", Tier: 3,
            BaseNames: ["マラータ同盟", "マイソール", "ハイデラバード", "ネパール"], CultureIs: "マラーター", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["デリー", "プーナ", "ハイデラバード", "シュリーランガパトナ"],
            ReligionAnyOf: ["ヒンドゥー教"],
            AnyOfSet: ["ナーグプル", "グワーリヤル", "インドール", "バローダ", "ラクナウ", "ラホール", "カトマンズ"], AnyOfMin: 3,
            NewCapital: "デリー"),

        new FormationRule("ムガル帝国", Tier: 3,
            BaseNames: ["デリー", "アワド"], CultureIs: "ヒンドゥスタン", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["デリー", "ラクナウ", "ラホール"],
            ReligionAnyOf: ["イスラム"],
            AnyOfSet: ["カブール", "カンダハール", "ペシャーワル", "プーナ", "ハイデラバード"], AnyOfMin: 2,
            NewCapital: "デリー"),

        new FormationRule("インドシナ", Tier: 3,
            BaseNames: ["西山朝", "阮氏"], CultureIs: "ベトナム", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ハノイ", "フエ", "サイゴン", "プノンペン", "ヴィエンチャン"],
            AnyOfSet: ["バンコク", "ラングーン", "アマラプラ"], AnyOfMin: 1,
            NewCapital: "ハノイ"),

        new FormationRule("大日本", Tier: 3,
            BaseNames: ["日本"], CultureIs: "日本", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["江戸", "漢城", "平壌"],
            AnyOfSet: ["上海", "台北", "奉天", "北京", "ハルビン", "広州"], AnyOfMin: 2,
            NewCapital: "江戸"),

        new FormationRule("中華", Tier: 2,
            BaseNames: null, CultureIs: "漢", ReligionIs: null, ExcludeBaseNames: ["清"],
            RequiredAll: ["北京", "上海", "広州", "漢口", "西安"],
            AnyOfSet: ["済南", "成都", "開封", "長沙", "杭州", "福州", "桂林", "昆明", "台北"], AnyOfMin: 4,
            NewCapital: "北京"),

        new FormationRule("大チベット", Tier: 2,
            BaseNames: null, CultureIs: null, ReligionIs: "チベット仏教", ExcludeBaseNames: null,
            RequiredAll: ["ラサ", "フフホト", "ウルガ"],
            AnyOfSet: ["カシュガル", "カトマンズ", "北京"], AnyOfMin: 1,
            NewCapital: "ラサ"),

        new FormationRule("マラーター帝国", Tier: 2,
            BaseNames: ["マラータ同盟"], CultureIs: "マラーター", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["プーナ", "ナーグプル", "グワーリヤル", "インドール", "バローダ"],
            AnyOfSet: ["ハイデラバード", "シュリーランガパトナ", "ラクナウ"], AnyOfMin: 1,
            NewCapital: "プーナ"),

        new FormationRule("越南", Tier: 2,
            BaseNames: ["西山朝", "阮氏"], CultureIs: "ベトナム", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ハノイ", "フエ", "サイゴン"],
            NewCapital: "フエ"),

        new FormationRule("シャム帝国", Tier: 2,
            BaseNames: ["シャム"], CultureIs: "タイ", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["バンコク"],
            AnyOfSet: ["プノンペン", "ヴィエンチャン", "ラングーン", "アマラプラ"], AnyOfMin: 3,
            NewCapital: "バンコク"),

        new FormationRule("ビルマ帝国", Tier: 2,
            BaseNames: ["ビルマ"], CultureIs: "ビルマ", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ラングーン", "アマラプラ"],
            AnyOfSet: ["バンコク", "カトマンズ", "ヴィエンチャン"], AnyOfMin: 1,
            NewCapital: "アマラプラ"),

        new FormationRule("統一朝鮮", Tier: 2,
            BaseNames: ["朝鮮"], CultureIs: "朝鮮", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["漢城", "平壌", "奉天", "ハルビン"],
            NewCapital: "漢城"),

        new FormationRule("満洲国", Tier: 2,
            BaseNames: null, CultureIs: "満洲", ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["奉天", "ハルビン"],
            AnyOfSet: ["北京", "フフホト", "ウルガ", "漢城"], AnyOfMin: 1,
            NewCapital: "奉天"),

        // (1905) 州の名乗り 3 つ（台帳 B043・作者「全て推奨で」で推奨を採った）。始めに成り立たない条件は政体と都と元の名の欄で置く（国別の特例と年の門は置かない）。
        new FormationRule("オーストリア＝ハンガリー", Tier: 2,
            BaseNames: ["オーストリア"], CultureIs: null, ReligionIs: null, ExcludeBaseNames: null,
            RequiredAll: ["ウィーン", "ブダペスト", "プレスブルク", "クラウゼンブルク", "ザグレブ"],
            NewCapital: "ウィーン", PolityAnyOf: [Polity.ConstitutionalMonarchy]),

        new FormationRule("エジプト", Tier: 2,
            BaseNames: null, CultureIs: null, ReligionIs: null, ExcludeBaseNames: ["オスマン"],
            RequiredAll: ["カイロ", "ダマスカス", "エルサレム"],
            ReligionAnyOf: ["イスラム", "シーア派"],
            NewCapital: "カイロ", CapitalInRange: true),

        new FormationRule("ベルギー", Tier: 1,
            BaseNames: null, CultureIs: null, ReligionIs: null, ExcludeBaseNames: ["オーストリア", "フランス", "ネーデルラント"],
            RequiredAll: ["ブリュッセル"],
            NewCapital: "ブリュッセル", CapitalInRange: true),
    ];

    /// <summary>名乗り（四半期ごと）。今の段より上で満たす一番上の段の規則を名乗る。
    /// (1905) 戻り（台帳 B043・作者 12-14「足してよい。戻るのは条件を満たせなくなった場合」）：名乗った国（段＞0）は、今の名と同じ NewName の規則を同じ式（Qualifies）で毎回読み、
    /// どれも満たさなければ段を問わず満たす一番上の規則へ移る（段が下がってもよい）・無ければ元の名へ戻り段 0（都は戻さない）。新しい状態なし（名と段は既にある）。
    /// RenameNation が偽（先着）なら名も段も変えない。</summary>
    public static void Check(Diplomacy d, Coefficients c)
    {
        foreach (var power in d.Powers)
        {
            if (power.Nation is not { } w) continue;
            int floor = power.FormationTier;   // この段より上の規則だけを探す
            if (floor > 0)
            {
                bool held = false;
                foreach (var rule in Enumerate())
                    if (rule.NewName == power.Name && Qualifies(d, power, rule, c)) { held = true; break; }
                if (!held) floor = 0;   // (1905) 名乗った名の規則を満たさなくなった＝段を問わず探す
            }
            FormationRule? best = null;
            foreach (var rule in Enumerate())
            {
                if (rule.Tier <= floor) continue;
                if (best is not null && rule.Tier <= best.Tier) continue;
                if (!Qualifies(d, power, rule, c)) continue;
                best = rule;
            }
            if (best is null)
            {
                if (floor < power.FormationTier && d.RenameNation(power, power.BaseName)) power.FormationTier = 0;   // (1905) 満たす規則が無い＝元の名へ戻る
                continue;
            }
            if (!d.RenameNation(power, best.NewName)) continue;
            power.FormationTier = best.Tier;
            if (best.NewCapital is { } capName)
            {
                var newCap = w.Regions.Find(r => r.Name == capName);
                if (newCap is not null && newCap.Id != 0)
                {
                    w.SetCapital(newCap);
                    d.Log.On?.Add(EventForm.CapitalMoved, w.Year, [EventRef.Actor(power), EventRef.Place(newCap)]);
                }
            }
        }
        if (Instruments.On) Instruments.FormationHold(d);   // (1905) 計器 formhold_s（読むだけ・満たすかは計器が自分で数え直す）
    }

    private static bool Qualifies(Diplomacy d, Power power, FormationRule rule, Coefficients c)
    {
        if (!IdentityEligible(power, rule)) return false;
        if (rule.PolityAnyOf is { } pols && (power.Nation is not { } pw || System.Array.IndexOf(pols, pw.Polity) < 0)) return false;   // (1905)
        if (rule.CapitalInRange && !CapitalInRange(power, rule)) return false;   // (1905)
        if (rule.CultureOrigin is { } cul && !CultureRealms.HasGained(d, power, cul)) return false;
        foreach (var name in rule.RequiredAll) if (!Owns(d, power, name)) return false;
        if (rule.AnyOfSet is not null)
        {
            int have = 0;
            foreach (var name in rule.AnyOfSet) if (Owns(d, power, name)) have++;
            if (have < rule.AnyOfMin) return false;
        }
        return true;
    }

    public static bool IdentityEligible(Power power, FormationRule rule)
    {
        if (rule.ExcludeBaseNames is not null && System.Array.IndexOf(rule.ExcludeBaseNames, power.BaseName) >= 0) return false;
        if (rule.ReligionAnyOf is not null && System.Array.IndexOf(rule.ReligionAnyOf, power.Religion) < 0) return false;
        bool eligible = rule.BaseNames is null && rule.CultureIs is null && rule.ReligionIs is null;
        if (!eligible && rule.BaseNames is not null && System.Array.IndexOf(rule.BaseNames, power.BaseName) >= 0) eligible = true;
        if (!eligible && rule.CultureIs is not null && power.Culture == rule.CultureIs) eligible = true;
        if (!eligible && rule.ReligionIs is not null && power.Religion == rule.ReligionIs) eligible = true;
        return eligible;
    }

    /// <summary>(1905) 今の都（Regions[0]＝SetCapital が先頭へ置く）が規則の範囲（RequiredAll か AnyOfSet）に在るか。</summary>
    private static bool CapitalInRange(Power p, FormationRule rule)
    {
        if (p.Nation is not { } w || w.Regions.Count == 0) return false;
        string cap = w.Region.Name;
        return System.Array.IndexOf(rule.RequiredAll, cap) >= 0 || rule.AnyOfSet is { } set && System.Array.IndexOf(set, cap) >= 0;
    }

    public static IEnumerable<FormationRule> Enumerate()
    {
        foreach (var r in Rules) yield return r;
        foreach (var r in CultureRealms.Rules) yield return r;
    }

    public static bool OwnsRegion(Diplomacy d, Power power, string regionName) => Owns(d, power, regionName);

    public static readonly string[] UnificationV1 = ["北ドイツ連邦", "ドイツ", "イタリア"];

    public static FormationRule? UnificationCandidate(Diplomacy d, Power p, World w, Coefficients c)
    {
        if (p.Nation is null) return null;
        FormationRule? best = null;
        foreach (var r in Enumerate())
        {
            if (c.UnificationV1Only > 0 && System.Array.IndexOf(UnificationV1, r.NewName) < 0) continue;
            if (r.Tier <= p.FormationTier) continue;
            if (!IdentityEligible(p, r)) continue;
            if (FormedElsewhere(d, p, r)) continue;   // (1258) 同じ統一がもう成立した規則は候補にしない
            if (Qualifies(d, p, r, c)) continue;
            if (best is null || r.Tier < best.Tier) best = r;
        }
        if (best is null) return null;
        return Ideologies.National(w)[NationalistShareIndex] >= c.UnificationNatioShare.Value ? best : null;
    }

    /// <summary>(1258) 他の国が r と同じ統一をもう成立させたか。既にある状態（国の名と FormationTier）から導く＝新しい状態なし。
    /// 他の国の今の名がある規則 f の NewName（RenameNation が成立の時に付けた名）で、f の札（文化・文化の無い規則は規則の名）が r と同じ・その国の FormationTier（成立の時に f の段が入る）≧r の段。</summary>
    private static bool FormedElsewhere(Diplomacy d, Power p, FormationRule r)
    {
        string key = r.CultureIs ?? r.NewName;
        foreach (var q in d.Powers)
        {
            if (q == p || q.Nation is null || q.FormationTier < r.Tier) continue;
            foreach (var f in Enumerate())
                if (f.NewName == q.Name && (f.CultureIs ?? f.NewName) == key) return true;   // 名と札が同じ規則が他の国の今の名ならば成立済み（段は外側の q.FormationTier ≥ r.Tier で見る）
        }
        return false;
    }

    public static System.Collections.Generic.List<Power> UnificationTargets(Diplomacy d, Power p, FormationRule r)
    {
        var holders = new System.Collections.Generic.List<Power>();
        void AddHolder(string name)
        {
            foreach (var q in d.Powers)
            {
                if (q == p || q.Nation is null) continue;
                if (HasRegion(q, name)) { if (!holders.Contains(q)) holders.Add(q); break; }
            }
        }
        foreach (var name in r.RequiredAll)
            if (!Owns(d, p, name)) AddHolder(name);
        if (r.AnyOfSet is { Length: > 0 } set && r.AnyOfMin > 0)
        {
            int have = 0;
            foreach (var name in set) if (Owns(d, p, name)) have++;
            if (have < r.AnyOfMin)
                foreach (var name in set) if (!Owns(d, p, name)) AddHolder(name);
        }
        return holders;
    }

    /// <summary>(1195) 統一の宣戦を妨げる物。AI（Diplomacy.TryUnificationWars）とプレイヤー（World.CanUnificationWar）が同じ判定を呼ぶ。</summary>
    public enum UnificationBlock { None, NotTarget, AtWar, Allied, Weary, Hopeless }

    /// <summary>(1195) この標的へ統一の宣戦ができるか（targets＝UnificationTargets の結果）。理由の文字列はプレイヤーの側だけが持つ。
    /// 攻め手が戦えない状態なら Weary（WarExitFromCapacity が 0 なら厭戦が WarWearyThreshold を超えた時・0 超なら内戦中）。
    /// (1681) 旗 UnificationWarOutlook が 1 なら、残った標的に緊張の道（AI が緊張を上げる前の判定）と同じ勝ち目の判定
    /// （WarOutlook の WinShare＞0.5 かつ WorthFighting）を掛け、外れたら Hopeless。勝ち目は歩の Projection の表を通さずに求める
    /// （ProjectionBypass＝表を埋めない・読まない）＝AI（外交の歩の中）とプレイヤー（歩の外）が同じ値を読み、門が他の読み手の値を変えない。</summary>
    public static UnificationBlock UnificationWarBlock(Diplomacy d, Power p, System.Collections.Generic.List<Power> targets, Power t, Coefficients c)
    {
        var b = !targets.Contains(t) ? UnificationBlock.NotTarget
              : d.IsAtWar(p, t) ? UnificationBlock.AtWar
              : d.HasAlliance(p, t) ? UnificationBlock.Allied
              : (c.WarExitFromCapacity > 0 ? p.Nation is { } pcw && pcw.InCivilWar : p.WarExhaustion > c.WarWearyThreshold) ? UnificationBlock.Weary
              : UnificationBlock.None;
        double win = double.NaN; int worth = -1; bool ins = Instruments.On;   // 計器へ渡す値（求めなかった評価は NaN と -1）・計器の門は 1 回だけ読む（OnDoubleReadScanTests）
        if (b == UnificationBlock.None && (c.UnificationWarOutlook > 0 || ins && Instruments.WantsUnifWar))
        {
            using (new Diplomacy.ProjectionBypass(d)) { win = d.WarOutlook(p, t, c).WinShare; worth = d.WorthFighting(p, t, c) ? 1 : 0; }
            if (c.UnificationWarOutlook > 0 && !(win > 0.5 && worth == 1)) b = UnificationBlock.Hopeless;   // NaN の勝ち目は勝ち目なし
        }
        if (ins) Instruments.UnifWarEval(d, c, p, t, targets, (int)b, win, worth);   // 計器（読むだけ）
        return b;
    }

    private static bool Owns(Diplomacy d, Power power, string regionName)
    {
        if (HasRegion(power, regionName)) return true;
        foreach (var dep in d.DependentsOf(power)) if (HasRegion(dep, regionName)) return true;
        return false;
    }

    private static bool HasRegion(Power p, string name)
    {
        if (p.Nation is not { } w) return false;
        foreach (var r in w.Regions) if (r.Name == name) return true;
        return false;
    }
}
