using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace PriceOfBread.App;

/// <summary>
/// 地図中心UIの地理データ（UI側リソース＝SimCore非接触）。州（都市）には座標が無いので、ここで実在都市の緯度経度を与える。
/// 等距円筒図法（プレートカレ）の仮想キャンバス（<see cref="MapWidth"/>×<see cref="MapHeight"/>）へ投影する。
/// 州の○はこの座標に置き、所有国の色（<see cref="NationColor"/>）で塗る。背景画像は後で差し替え可（投影規約だけ固定）。
/// </summary>
public static class MapData
{
    // 仮想地図の寸法。経度 -180..180 → X、緯度は下の LatTop..LatBottom → Y。
    // 2026-06-30：上下の空白（極域）を削るため緯度を [82, -56] にクロップ。高さはその範囲に合わせる（横360°は不変・アスペクトはほぼ実寸）。
    public const double MapWidth = 2000.0;
    public const double MapHeight = 780.0;

    // 仮想キャンバスの四隅が表す経度/緯度。経度はSVG実測較正（中心+13°E・全360°・継ぎ目は太平洋）。
    // 緯度は背景SVG自体は [98,-100]（極外に余白）だが、表示は空の極域を削って [82,-56] にクロップ（BuildLandBitmap が同じ範囲で背景を切り出す）。
    public const double LonLeft = -166.4, LonRight = 193.6, LatTop = 82.0, LatBottom = -56.0;

    /// <summary>緯度経度→仮想キャンバス座標（等距円筒）。範囲は上の定数で背景に合わせて較正可能。</summary>
    public static (double X, double Y) Project(double lat, double lon)
        => ((lon - LonLeft) / (LonRight - LonLeft) * MapWidth, (LatTop - lat) / (LatTop - LatBottom) * MapHeight);

    /// <summary>都市名→(緯度, 経度)。★一元化2026-08-26（作者指示(1)）：実体は SimCore の places.json（Places.cs）。
    /// ⚠旧＝ここに258件の写しがあり、SimCore 側の表と**手で対に保つ**約束だった。実害の記録は GameViewModel.Map.cs の
    ///   BuildPathGraphLayer（「陸グラフには居るのに この表だけに無かった15町」＝ボルドーからの線が途切れる）。写しを持たなければその病は起きない。</summary>
    public static readonly IReadOnlyDictionary<string, (double Lat, double Lon)> CityCoords = BuildCityCoords();

    private static Dictionary<string, (double Lat, double Lon)> BuildCityCoords()
    {
        var d = new Dictionary<string, (double Lat, double Lon)>();
        foreach (var pl in PriceOfBread.SimCore.Places.All) d[pl.Name] = (pl.Lat, pl.Lon);
        return d;
    }

    // 州（都市）名の英語表記（地図ラベル用）。未登録は日本語名のまま。
    public static readonly Dictionary<string, string> CityEn = new()
    {
        // ★2026-08-02：座標を足した15町の英語名（作者報告「一部の州名がカタカナになっている」）。
        // ⚠En() は対応表に無ければ**日本語をそのまま返す**。CityCoords は SimCore の Places.All から自動生成されるが、
        //   この英語表は手作業のまま＝新しい州を Places.All に足しても英語名は自動で付かず、この表が無ければ地名だけ和名で浮く。
        ["アボメイ"] = "Abomey", ["ウィダー"] = "Ouidah", ["クラクフ"] = "Krakow", ["トゥールーズ"] = "Toulouse",
        ["トビリシ"] = "Tbilisi", ["トリエステ"] = "Trieste", ["ルアーヴル"] = "Le Havre",
        ["京都"] = "Kyoto", ["全州"] = "Jeonju", ["北九州"] = "Kitakyushu", ["南京"] = "Nanjing",
        ["天津"] = "Tianjin", ["横浜"] = "Yokohama", ["釜山"] = "Busan", ["開城"] = "Kaesong",
        ["パリ"] = "Paris", ["リヨン"] = "Lyon", ["マルセイユ"] = "Marseille", ["ボルドー"] = "Bordeaux", ["リール"] = "Lille",
        ["江戸"] = "Edo", ["大阪"] = "Osaka", ["仙台"] = "Sendai", ["長崎"] = "Nagasaki",
        ["ロンドン"] = "London", ["マンチェスター"] = "Manchester", ["バーミンガム"] = "Birmingham", ["グラスゴー"] = "Glasgow",
        ["ニューヨーク"] = "New York", ["フィラデルフィア"] = "Philadelphia", ["ボストン"] = "Boston", ["チャールストン"] = "Charleston",
        ["モスクワ"] = "Moscow", ["サンクトペテルブルク"] = "St. Petersburg", ["リガ"] = "Riga", ["キエフ"] = "Kiev",
        ["ハリコフ"] = "Kharkov", ["カザン"] = "Kazan", ["ニジニ・ノヴゴロド"] = "Nizhny Novgorod", ["アルハンゲリスク"] = "Arkhangelsk",
        ["エカテリンブルク"] = "Yekaterinburg", ["ロストフ"] = "Rostov", ["オムスク"] = "Omsk",
        ["ベルリン"] = "Berlin", ["シュテッティン"] = "Stettin", ["ケーニヒスベルク"] = "Königsberg", ["ブレスラウ"] = "Breslau", ["ダンツィヒ"] = "Danzig",
        ["イスタンブール"] = "Istanbul", ["カイロ"] = "Cairo", ["スミルナ"] = "Smyrna", ["アンカラ"] = "Ankara",
        ["エルズルム"] = "Erzurum", ["ダマスカス"] = "Damascus", ["エルサレム"] = "Jerusalem", ["バグダード"] = "Baghdad", ["バスラ"] = "Basra",
        ["ベオグラード"] = "Belgrade", ["ソフィア"] = "Sofia", ["サロニカ"] = "Salonica", ["アテネ"] = "Athens", ["ブカレスト"] = "Bucharest",
        ["ウィーン"] = "Vienna", ["グラーツ"] = "Graz", ["プラハ"] = "Prague", ["ブリュン"] = "Brünn", ["ブダペスト"] = "Budapest",
        ["プレスブルク"] = "Pressburg", ["レンベルク"] = "Lemberg", ["ザグレブ"] = "Zagreb", ["クラウゼンブルク"] = "Klausenburg", ["ミラノ"] = "Milan",
        ["ブリュッセル"] = "Brussels", ["アムステルダム"] = "Amsterdam", ["ロッテルダム"] = "Rotterdam", ["ハーグ"] = "The Hague", ["ユトレヒト"] = "Utrecht",
        ["マドリード"] = "Madrid", ["バルセロナ"] = "Barcelona", ["セビーリャ"] = "Seville", ["バレンシア"] = "Valencia",
        ["カディス"] = "Cadiz", ["ビルバオ"] = "Bilbao",   // 経路グラフ第1段 Stage B（§13州再配分・2026-08-09）
        ["トリノ"] = "Turin", ["カリャリ"] = "Cagliari", ["ノヴァーラ"] = "Novara",
        ["上海"] = "Shanghai", ["済南"] = "Jinan", ["成都"] = "Chengdu", ["開封"] = "Kaifeng", ["北京"] = "Beijing",
        ["漢口"] = "Hankou", ["長沙"] = "Changsha", ["杭州"] = "Hangzhou", ["広州"] = "Guangzhou", ["西安"] = "Xi'an",
        ["福州"] = "Fuzhou", ["桂林"] = "Guilin", ["昆明"] = "Kunming", ["奉天"] = "Mukden", ["台北"] = "Taipei",
        ["フフホト"] = "Hohhot", ["ハルビン"] = "Harbin", ["ウルガ"] = "Urga", ["ラサ"] = "Lhasa", ["カシュガル"] = "Kashgar",
        ["漢城"] = "Hanseong", ["平壌"] = "Pyongyang",
        ["プーナ"] = "Pune", ["ナーグプル"] = "Nagpur", ["グワーリヤル"] = "Gwalior", ["インドール"] = "Indore", ["バローダ"] = "Baroda", ["バサイン"] = "Bassein",
        ["シュリーランガパトナ"] = "Srirangapatna",
        ["バンガロール"] = "Bangalore", ["マンガロール"] = "Mangalore",   // Stage B
        ["ハイデラバード"] = "Hyderabad",
        ["オーランガーバード"] = "Aurangabad", ["ワランガル"] = "Warangal",   // Stage B
        ["ラホール"] = "Lahore",
        ["ラングーン"] = "Rangoon", ["アマラプラ"] = "Amarapura",
        ["カトマンズ"] = "Kathmandu",
        ["バンコク"] = "Bangkok",
        ["ハノイ"] = "Hanoi", ["フエ"] = "Hue",
        ["プノンペン"] = "Phnom Penh",
        ["ヴィエンチャン"] = "Vientiane",
        ["テヘラン"] = "Tehran", ["イスファハン"] = "Isfahan", ["シーラーズ"] = "Shiraz", ["タブリーズ"] = "Tabriz", ["メシェッド"] = "Mashhad", ["ブーシェフル"] = "Bushehr",
        ["ディルイーヤ"] = "Diriyah", ["カティーフ"] = "Qatif",   // 地理データ実装（2026-08-16）
        ["サヌア"] = "Sana'a", ["モカ"] = "Mocha",
        ["マスカット"] = "Muscat",
        ["カブール"] = "Kabul", ["カンダハール"] = "Kandahar", ["ヘラート"] = "Herat", ["ペシャーワル"] = "Peshawar",
        ["ブハラ"] = "Bukhara", ["サマルカンド"] = "Samarkand",
        ["ヒヴァ"] = "Khiva",
        ["タシュケント"] = "Tashkent", ["コーカンド"] = "Kokand",
        ["フェズ"] = "Fez", ["マラケシュ"] = "Marrakesh", ["タンジェ"] = "Tangier",
        ["ゴンダール"] = "Gondar", ["マサワ"] = "Massawa",   // 地理データ実装（2026-08-16）
        ["アンタナナリヴ"] = "Antananarivo", ["トアマシナ"] = "Toamasina",
        ["ストックホルム"] = "Stockholm", ["ヨーテボリ"] = "Gothenburg", ["ウメオ"] = "Umeå", ["ヘルシングフォシュ"] = "Helsingfors",
        ["コペンハーゲン"] = "Copenhagen", ["クリスチャニア"] = "Christiania", ["トロムソ"] = "Tromsø",
        ["ベルン"] = "Bern",
        ["ワルシャワ"] = "Warsaw", ["ヴィルナ"] = "Vilna",
        ["ポズナン"] = "Poznań", ["ルブリン"] = "Lublin",   // Stage B
        ["リスボン"] = "Lisbon", ["ポルト"] = "Porto",
        ["ジェノヴァ"] = "Genoa",
        ["ケルン"] = "Cologne",
        ["ナポリ"] = "Naples", ["パレルモ"] = "Palermo",
        ["バーリ"] = "Bari", ["メッシーナ"] = "Messina",   // Stage B
        ["ローマ"] = "Rome", ["ボローニャ"] = "Bologna", ["チヴィタヴェッキア"] = "Civitavecchia",
        ["フィレンツェ"] = "Florence", ["リヴォルノ"] = "Livorno",
        ["ヴェネツィア"] = "Venice", ["パドヴァ"] = "Padua", ["ザラ"] = "Zara",
        ["ミュンヘン"] = "Munich",
        ["ドレスデン"] = "Dresden",
        ["ハノーファー"] = "Hanover", ["クックスハーフェン"] = "Cuxhaven",   // 地理データ実装（2026-08-16・E2裁定=与える）
        ["シュトゥットガルト"] = "Stuttgart",
        ["サイゴン"] = "Saigon",
        ["アデン"] = "Aden",
        ["デリー"] = "Delhi",
        ["ラクナウ"] = "Lucknow", ["ホノルル"] = "Honolulu",
        ["ダブリン"] = "Dublin", ["バクー"] = "Baku",
        ["蝦夷地"] = "Ezo", ["ウラル"] = "Ural", ["シベリア"] = "Siberia", ["ウラジオストク"] = "Vladivostok", ["西部"] = "The West",
        // ★植民地の積出港の英語名（州昇格2026-08-09）：CityCoords は自動生成なのでこの表だけ手作業で足す必要がある（無いと地名だけ和名で浮く）
        ["マルティニーク"] = "Martinique", ["ポンディシェリ"] = "Pondicherry", ["マドラス"] = "Madras", ["ボンベイ"] = "Bombay",
        ["ジャマイカ"] = "Jamaica", ["沿岸西アフリカ"] = "West African Coast", ["カナダ"] = "Canada", ["オーストラリア"] = "Australia",
        ["アラスカ"] = "Alaska", ["琉球"] = "Ryukyu", ["アルタ=カリフォルニア"] = "Alta California", ["ボルネオ"] = "Borneo",
        ["クマシ"] = "Kumasi", ["アノマブ"] = "Anomabu", ["コンゴ"] = "Congo", ["アルジェ"] = "Algiers", ["アシャンティ"] = "Ashanti", ["ソコト"] = "Sokoto",
        ["カノ"] = "Kano", ["ザリア"] = "Zaria", ["ンバンザ=コンゴ"] = "Mbanza-Kongo", ["ボマ"] = "Boma",
        ["コンスタンティーヌ"] = "Constantine", ["オラン"] = "Oran", ["オヨ=イレ"] = "Oyo-Ile", ["バダグリ"] = "Badagry", ["ンガザルガム"] = "Ngazargamu",
        ["ザンジバル"] = "Zanzibar", ["南アフリカ"] = "South Africa", ["バタヴィア"] = "Batavia", ["ケープタウン"] = "Cape Town",
        ["セイロン"] = "Ceylon", ["スリナム"] = "Suriname", ["カラカス"] = "Caracas", ["ペルー"] = "Peru",
        ["ブラジル"] = "Brazil", ["キューバ"] = "Cuba", ["フィリピン"] = "Philippines", ["小アンティル"] = "Lesser Antilles",
        ["ウィンドワード諸島"] = "Windward Islands", ["中核ベンガル"] = "Bengal Proper", ["内陸ベンガル"] = "Inland Bengal",
        ["北部サン=ドマング"] = "North Saint-Domingue", ["南部サン=ドマング"] = "South Saint-Domingue", ["マスカリン諸島"] = "Mascarene Islands",
        ["セネガル"] = "Senegal", ["ヌエバ・エスパーニャ銀地帯"] = "New Spain Silver Belt", ["中央メキシコ"] = "Central Mexico",
        ["ヌエバ・グラナダ"] = "New Granada", ["ラ・プラタ"] = "La Plata", ["プエルトリコ"] = "Puerto Rico",
        ["ルイジアナ・フロリダ"] = "Louisiana-Florida", ["マレー"] = "Malaya", ["ジブラルタル"] = "Gibraltar",
        ["チリ"] = "Chile", ["アマゾン"] = "Amazonia",   // R0b b-2 の追加植民地（2026-08-13）＝積出港はバルパライソ／ベレン
        ["パナマ"] = "Panama",   // ⚠「ボスポラス」は削除（2026-08-10）＝州イスタンブール（Istanbul）に統合
        // ★2026-09-02（作者指摘「州名が一部カタカナになっています」）：辺境・植民地標的の80件が未登録＝日本語のまま出ていた。
        ["アイグン"] = "Aigun", ["アクモラ"] = "Akmolinsk", ["アスンシオン"] = "Asuncion",
        ["アデレード"] = "Adelaide", ["アナディリ"] = "Anadyr", ["アベシェ"] = "Abeche",
        ["アリススプリングス"] = "Alice Springs", ["イカルイト"] = "Iqaluit", ["イキトス"] = "Iquitos",
        ["ウォルビスベイ"] = "Walvis Bay", ["ウジジ"] = "Ujiji", ["エドモントン"] = "Edmonton",
        ["エルパソ"] = "El Paso", ["オブドルスク"] = "Obdorsk", ["オホーツク"] = "Okhotsk",
        ["オークランド"] = "Auckland", ["カルメン・デ・パタゴネス"] = "Carmen de Patagones", ["カンパラ"] = "Kampala",
        ["キサンガニ"] = "Kisangani", ["キト"] = "Quito", ["クイアバ"] = "Cuiaba",
        ["クルマン"] = "Kuruman", ["グリエフ"] = "Guryev", ["ゴイアス"] = "Goias",
        ["サラーラ"] = "Salalah", ["サルヴァドール"] = "Salvador", ["サンタフェ"] = "Santa Fe",
        ["サンボアンガ"] = "Zamboanga", ["サンルイス"] = "Sao Luis", ["シンゲッティ"] = "Chinguetti",
        ["スレドネコリムスク"] = "Srednekolymsk", ["セントジョンズ"] = "St. John's", ["セントポール"] = "St. Paul",
        ["セントマイケル"] = "St. Michael", ["センナール"] = "Sennar", ["ソルトレークシティ"] = "Salt Lake City",
        ["タマンラセット"] = "Tamanrasset", ["ダニーデン"] = "Dunedin", ["ダーウィン"] = "Darwin",
        ["ダーバン"] = "Durban", ["チャーチル"] = "Churchill", ["テテ"] = "Tete",
        ["トゥクマン"] = "Tucuman", ["トゥルハンスク"] = "Turukhansk", ["トンブクトゥ"] = "Timbuktu",
        ["ドンゴラ"] = "Dongola", ["ナイン"] = "Nain", ["ヌーク"] = "Nuuk",
        ["ハミ"] = "Hami", ["バルナウル"] = "Barnaul", ["バロー"] = "Barrow",
        ["バンクーバー"] = "Vancouver", ["バンダアチェ"] = "Banda Aceh", ["パース"] = "Perth",
        ["ファショダ"] = "Fashoda", ["フォートウィリアム"] = "Fort William", ["フォートシンプソン"] = "Fort Simpson",
        ["フォートユーコン"] = "Fort Yukon", ["フリータウン"] = "Freetown", ["ブラワヨ"] = "Bulawayo",
        ["ブリスベン"] = "Brisbane", ["プンタアレナス"] = "Punta Arenas", ["ペトロパヴロフスク"] = "Petropavlovsk",
        ["ホバート"] = "Hobart", ["ホータン"] = "Khotan", ["ボゴタ"] = "Bogota",
        ["ポートモレスビー"] = "Port Moresby", ["マカッサル"] = "Makassar", ["マナウス"] = "Manaus",
        ["マノクワリ"] = "Manokwari", ["ムルズク"] = "Murzuk", ["モガディシュ"] = "Mogadishu",
        ["ヤウンデ"] = "Yaounde", ["ヤクーツク"] = "Yakutsk", ["ラパス"] = "La Paz",
        ["ルアンダ"] = "Luanda", ["レイキャヴィク"] = "Reykjavik", ["レオン"] = "Leon",
        ["ロレート"] = "Loreto", ["蘭州"] = "Lanzhou",
        // ★2026-11-12（2 回目の目の点検 W11）：地図に和名で浮いていた 6 件。以後は MapLabelTests が「座標のある全ての場所は英語名を持つ」を固定する。
        ["アジャクシオ"] = "Ajaccio", ["ラス・パルマス"] = "Las Palmas", ["モルッカ諸島"] = "Moluccas",
        ["バハマ諸島"] = "Bahamas", ["パラワン"] = "Palawan", ["チロエ"] = "Chiloe",
    };

    /// <summary>州（都市）名の英語表記。未登録は日本語名を返す。</summary>
    public static string En(string name) => CityEn.TryGetValue(name, out var en) ? en : name;

    // 国の表（2026-11-28 作り直し・本線の依頼・作者「名乗った時は国の色も変わるように＝すべての国に色を」「色は彩度高めの方が良い」）：
    //   名前 → (英語の名前, 色)。world.json の 61 か国＋名乗りの国（Formations・CultureRealms）＋これから足すかもしれない名乗り。
    //   英語：州名が消える縮尺で国名を出す（2026-09-02 作者指示）。表に無い名（分離独立の国など）は日本語の名前のまま。
    //   色：旗や昔の地図の慣習から選んだ色相の近くで、隣り合う国の見た目の差（塗りを陸の色に重ねた CIELAB ΔE）の最小が大きくなるよう
    //   彩度と明度を決めた（彩度 0.70〜0.88・明度 0.72〜0.88 で、狙い 0.80・0.80 から外れるほど罰＝蛍光やくすみに張り付かない。広い面の国は少し控えめ。
    //   茶の系統は少し暗く。彩度の中央 0.80＝前の色の 0.75 より上）。金・黄の国が混むのでスペイン・オーストリア・ジェノヴァは手で決め、教皇領は旗の赤へ。
    //   1783・1800 年の隣の組 153 で最小 ΔE 1.1→9.9（暗い段＝国の色を黒へ半分寄せた時も含めた小さい方）。
    //   計算の台本は D:/PoB_work/uifix3_notes/nation_colors/（table.py＝色相と由来・optimize.py）。名乗りの国は元の国の色相の近く。
    //   ⚠本線が SimCore の国の表へ移す時は、この 1 つの辞書をそのまま移せる形にしてある。
    private static readonly Dictionary<string, (string En, uint Color)> Nations = new()
    {
        ["フランス"] = ("France", 0x2965CC),   // 王家の青
        ["イギリス"] = ("Britain", 0xE01B1B),   // 英国の赤
        ["ロシア"] = ("Russia", 0x34C765),   // 昔の地図の緑
        ["プロイセン"] = ("Prussia", 0x2929CC),   // プロイセンの紺
        ["オーストリア"] = ("Austria", 0xEDD664),   // ハプスブルクの黒と金の金
        ["オスマン"] = ("Ottoman Empire", 0x84C733),   // オスマンの緑
        ["ネーデルラント"] = ("Netherlands", 0xB86237),   // オラニエの橙
        ["スペイン"] = ("Spain", 0xCC8925),   // スペインの赤と金の金
        ["サルデーニャ＝ピエモンテ"] = ("Sardinia-Piedmont", 0xCC2990),   // 作者指定の藤色（2026-06-30）
        ["清"] = ("Qing", 0xC9BB36),   // 皇帝の黄
        ["朝鮮"] = ("Joseon", 0x2975CC),   // 青
        ["マラータ同盟"] = ("Maratha Confederacy", 0xCC297A),   // 既存の色（紅）
        ["マイソール"] = ("Mysore", 0x29CC6D),   // 既存の色（緑）
        ["ハイデラバード"] = ("Hyderabad", 0xCC9629),   // 既存の色（黄土）
        ["シク連邦"] = ("Sikh Confederacy", 0xCC7529),   // サフラン
        ["ビルマ"] = ("Burma", 0x29CCB6),   // 既存の色（青緑）
        ["ネパール"] = ("Nepal", 0xCC3657),   // 旗の紅
        ["シャム"] = ("Siam", 0x2952CC),   // 既存の色（青）
        ["西山朝"] = ("Tay Son", 0xBB8738),   // 作者指定の茶
        ["カンボジア"] = ("Cambodia", 0x2996CC),   // 旗の青
        ["ラオス"] = ("Laos", 0xA329CC),
        ["ペルシャ"] = ("Persia", 0x8233C7),   // 既存の色（紫）
        ["アラビア"] = ("Arabia", 0x2FCC29),   // イスラムの緑
        ["イエメン"] = ("Yemen", 0xCC5229),
        ["オマーン"] = ("Oman", 0xCC2952),   // 旗の赤
        ["アフガニスタン"] = ("Afghanistan", 0xC6E01D),
        ["ブハラ"] = ("Bukhara", 0x29CCCC),   // 青緑のタイル
        ["ヒヴァ"] = ("Khiva", 0xCC29CC),
        ["コーカンド"] = ("Kokand", 0xCB7F29),
        ["モロッコ"] = ("Morocco", 0xCC2929),   // 旗の赤
        ["エチオピア"] = ("Ethiopia", 0x29B1CC),   // 既存の色（水色）
        ["マダガスカル"] = ("Madagascar", 0x29CC5F),   // 作者指定の濃い緑
        ["スウェーデン"] = ("Sweden", 0x2988CC),   // 旗の青
        ["デンマーク"] = ("Denmark", 0xCC2944),   // 旗の赤
        ["スイス"] = ("Switzerland", 0xAD7134),   // 作者指定の茶
        ["ポーランド"] = ("Poland", 0xCC2965),   // 旗の紅
        ["ポルトガル"] = ("Portugal", 0x29CCA3),   // 既存の色（緑）
        ["ジェノヴァ"] = ("Genoa", 0xD6D01A),   // 作者指定の濃い黄
        ["ライン諸邦"] = ("Rhine States", 0x5229CC),
        ["両シチリア"] = ("Two Sicilies", 0xCC6529),   // 既存の色（橙）
        ["教皇領"] = ("Papal States", 0xCC2949),   // 教皇の旗（ゴンファローネ）の赤＝黄はオーストリア・ジェノヴァ・スペインと重なる
        ["トスカーナ"] = ("Tuscany", 0x6529CC),   // 作者指定の紫（2026-06-30）
        ["ヴェネツィア"] = ("Venice", 0x29BECC),
        ["バイエルン"] = ("Bavaria", 0x2988CC),   // バイエルンの青
        ["ザクセン"] = ("Saxony", 0x29CC36),   // ザクセンの緑
        ["ハノーファー"] = ("Hanover", 0xE0441B),
        ["ヴュルテンベルク"] = ("Wurttemberg", 0xCC293F),   // 作者指定の赤（2026-06-30）
        ["阮氏"] = ("Nguyen", 0x994C2E),   // 作者指定の茶
        ["ラヘジ"] = ("Lahej", 0x2996CC),
        ["デリー"] = ("Delhi", 0xCC29CC),   // 既存の色（紫）
        ["アワド"] = ("Awadh", 0x29B1CC),
        ["ダホメ王国"] = ("Dahomey", 0xCC5529),
        ["アシャンティ王国"] = ("Ashanti", 0xCCA329),   // 金
        ["ソコト"] = ("Sokoto", 0x29CC29),
        ["コンゴ王国"] = ("Kongo", 0x297ACC),
        ["アルジェ摂政国"] = ("Algiers", 0xA3CC29),
        ["オヨ帝国"] = ("Oyo", 0xCC297A),
        ["ボルヌ帝国"] = ("Bornu", 0x7A29CC),
        ["ハワイ王国"] = ("Hawaii", 0x29B1CC),
        ["アメリカ"] = ("United States", 0x3471C7),   // 既存の色（青）
        ["日本"] = ("Japan", 0xCC2944),   // 既存の色（深紅）
        ["ローマ"] = ("Roman Empire", 0xD035BB),   // 帝政ローマの紫
        ["神聖ローマ"] = ("Holy Roman Empire", 0xCCB129),   // 帝国の金
        ["ビザンツ"] = ("Byzantium", 0xB129CC),   // ビザンツの紫
        ["ドイツ"] = ("Germany", 0x293FCC),   // プロイセンから
        ["イタリア"] = ("Italy", 0x29CC5F),   // イタリアの緑
        ["北ドイツ連邦"] = ("North German Confederation", 0x2949CC),   // プロイセンから
        ["フランス帝国"] = ("French Empire", 0x2965CC),   // フランスから
        ["大英帝国"] = ("British Empire", 0xCC2929),   // イギリスから
        ["ポーランド＝リトアニア"] = ("Poland-Lithuania", 0xCC2965),   // ポーランドから
        ["スカンジナビア"] = ("Scandinavia", 0x2988CC),   // スウェーデンから
        ["イベリア"] = ("Iberia", 0xCC9629),   // スペインから
        ["大ネーデルラント"] = ("Greater Netherlands", 0xCC7529),   // ネーデルラントから
        ["ユーゴスラビア"] = ("Yugoslavia", 0x297ACC),
        ["大ブルガリア"] = ("Greater Bulgaria", 0x29CC29),
        ["ギリシャ"] = ("Greece", 0x2988CC),   // ギリシャの青
        ["ハンガリー"] = ("Hungary", 0xCC4429),
        ["大ルーマニア"] = ("Greater Romania", 0xCCB129),
        ["チェコスロバキア"] = ("Czechoslovakia", 0x295FCC),
        ["カリフ国"] = ("Caliphate", 0x5FCC29),   // オスマンから
        ["トゥーラーン"] = ("Turan", 0x29CCCC),
        ["マシュリク"] = ("Mashriq", 0x44CC29),
        ["ペルシア帝国"] = ("Persian Empire", 0x9629CC),   // ペルシャから
        ["トルキスタン"] = ("Turkestan", 0x29B1CC),
        ["ドゥッラーニー帝国"] = ("Durrani Empire", 0xCCCC29),   // アフガニスタンから
        ["サウード"] = ("Saud", 0x36CC29),   // アラビアから
        ["ルーム"] = ("Rum", 0x6DCC29),   // オスマンから
        ["ムワッヒド"] = ("Almohad", 0xCC3629),   // モロッコから
        ["大モンゴル"] = ("Great Mongolia", 0x2996CC),
        ["バーラト"] = ("Bharat", 0xCC7529),   // サフラン
        ["ムガル帝国"] = ("Mughal Empire", 0x29CC6D),
        ["インドシナ"] = ("Indochina", 0xAD6D34),
        ["大日本"] = ("Greater Japan", 0xCC2944),   // 日本から
        ["中華"] = ("China", 0xCCB629),   // 清から
        ["大チベット"] = ("Greater Tibet", 0xCC8829),
        ["マラーター帝国"] = ("Maratha Empire", 0xCC297A),   // マラータから
        ["越南"] = ("Vietnam", 0xAD6734),   // 阮氏から
        ["シャム帝国"] = ("Siamese Empire", 0x2952CC),   // シャムから
        ["ビルマ帝国"] = ("Burmese Empire", 0x29CCB6),   // ビルマから
        ["統一朝鮮"] = ("Unified Korea", 0x2975CC),   // 朝鮮から
        ["満洲国"] = ("Manchuria", 0xCCA329),   // 清の近く
        ["イタリア王国"] = ("Italy", 0x29CC5F),   // イタリアと同じ
        ["ローマ帝国"] = ("Roman Empire", 0xCC29CC),   // ローマと同じ
        ["ドイツ帝国"] = ("German Empire", 0x293FCC),   // ドイツと同じ
        ["神聖ローマ帝国"] = ("Holy Roman Empire", 0xCCB129),   // 神聖ローマと同じ
        ["アラブ王国"] = ("Arab Kingdom", 0x44CC29),   // アラビアから
        ["マラーター王国"] = ("Maratha Kingdom", 0xCC297A),   // マラータから
        ["中華帝国"] = ("Chinese Empire", 0xCCB629),   // 清から
        ["ソ連"] = ("Soviet Union", 0xCC2936),   // 赤
        ["トルコ共和国"] = ("Turkey", 0x7ACC29),   // オスマンから
        ["中華民国"] = ("Republic of China", 0xCCA329),   // 清から
        ["オーストリア＝ハンガリー"] = ("Austria-Hungary", 0xCCB129),   // オーストリアから
        ["エジプト"] = ("Egypt", 0xA3CC29),
        ["ベルギー"] = ("Belgium", 0xCC9B29),
    };

    /// <summary>国名の英語表記。未登録は日本語名を返す（分離独立で生まれた国など）。</summary>
    public static string EnNation(string name) => Nations.TryGetValue(name, out var n) ? n.En : name;

    /// <summary>国名→色。表の国は表の色、表に無い名（分離独立の国など）は名前から決まる色（国の番号に依らない＝世界が進んでも色がぶれない）。
    /// fallbackIndex は使わない（呼び出しの形を保つためだけに残す）。</summary>
    public static Color NationColor(string name, int fallbackIndex)
    {
        if (Nations.TryGetValue(name, out var n)) return Color.FromRgb((byte)(n.Color >> 16), (byte)(n.Color >> 8), (byte)n.Color);
        return HashColor(name);
    }

    /// <summary>未領有の標的（抽象勢力・world.json の abstractTargets）の塗りの色（2026-12-15 作者「抽象対象は適当な色で塗ってください」）。
    /// 名前から色相を決め、彩度を国の色の半分より低くする＝国ではない土地だと国の色と見分けられる。</summary>
    public static Color AbstractColor(string name) => HashColor(name, 0.30, 0.72);

    /// <summary>名前から決まる色（FNV-1a で色相を選ぶ・既定は彩度 0.78・明度 0.80＝表の色と同じ帯）。string.GetHashCode は実行ごとに変わるので使わない。</summary>
    private static Color HashColor(string name, double sat = 0.78, double val = 0.80)
    {
        uint h = 2166136261;
        foreach (char ch in name) { h ^= ch; h *= 16777619; }
        double hue = h % 360;
        double c = val * sat, x = c * (1 - System.Math.Abs(hue / 60 % 2 - 1)), m = val - c;
        (double R, double G, double B) = (int)(hue / 60) switch { 0 => (c, x, 0.0), 1 => (x, c, 0.0), 2 => (0.0, c, x), 3 => (0.0, x, c), 4 => (x, 0.0, c), _ => (c, 0.0, x) };
        return Color.FromRgb((byte)System.Math.Round((R + m) * 255), (byte)System.Math.Round((G + m) * 255), (byte)System.Math.Round((B + m) * 255));
    }
}
