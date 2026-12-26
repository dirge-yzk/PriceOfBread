// GameViewModel.cs ＝ ゲーム本体の核＝シム駆動・時間/速度・タブ切替・地図状態・書式ユーティリティ・行の据え置き同期。
// ★2026-08-10のUI分割：GameViewModel.cs から**メンバーを移しただけ**（ロジック・順序とも不変）。
//   同じ partial class GameViewModel の一部＝どのファイルからでも全メンバーに触れる。
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PriceOfBread.App.Layout;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

// ゲーム本体。ヘッドレス SimCore を駆動。プレイヤー国は NullAgent ＝ UI が World.Policy を操作（AIは介入しない）。
// 速度クロック：x1=1秒1日。経済は四半期刻みなので「画面は毎日進め、90日ごとに StepQuarter」。
// ★2026-08-10：タブ別 partial へ分割。Fiscal/Law/Politics/Diplomacy/Pop/War/Popups/Header/News/Map/SaveMenu/Refresh/Rows。
public partial class GameViewModel : ViewModelBase
{
    private readonly MultiNationSim _sim;
    private readonly int _playerIndex;
    private readonly World _player;
    // ★スレッドタイマー駆動（2026-08-03・作者報告「速度3でも時間の進みがかなり遅いが、地図を動かすと時間がちゃんと進む」）：
    //   旧 DispatcherTimer はディスパッチャの都合（描画アイドル・ウィンドウ遮蔽・入力の有無）で発火が間引かれ、
    //   ゲーム内時間そのものが減速していた（実測＝同一ビルドで 20日/秒の時間帯と 3.7日/秒の時間帯が混在）。
    //   スレッドプールのタイマーが 50ms ごとに **Post でディスパッチャを起こす**＝遮蔽やアイドルに左右されない。
    //   OnTick は従来どおり UIスレッドで走る（スレッド安全性は不変）。Post が詰まって連続実行されても
    //   壁時計の実経過（_tickWatch）で加算するので二重進行しない（elapsed≈0）。
    public double PerfStepDayMs, PerfDailyMs, PerfMonthRefreshMs, PerfQuarterRefreshMs;
    public double PerfElapsedRaw, PerfElapsedUsed, PerfDays; public int PerfTicks, PerfSpeedSeen;   // A1 計測用の累計（--perf が読む・力学非接触）
    private System.Threading.Timer? _timer;
    private volatile bool _timerStopped;
    private double _simDays, _daysSinceStep, _monthDelta;
    // _satHistory（四半期満足度＝旧SatBars用）は削除（監査2026-07-12 死16/他20）
    // イベントログ（アラート）：SimCore は外交ログしか持たないので、UI 側が四半期ごとに「状態遷移の瞬間」を検出して
    // 「yyyy/MM/dd 国名で、〇〇が発生」の形で Alerts に積む。解決法は提示しない（何が起きたかだけ）。
    private double _prevDeval; private bool _prevAusterity, _prevDepression, _prevHeatHot, _prevFamine;
    // 全国の政体・内戦の前回値（政変/内戦の発火検出）。★国の Id をキー（2026-09-28 処理の一元化 段2 束2）＝旧は Powers の添字の配列で、
    //   国の数が変わった四半期（建国・再併合）に配列ごと作り直して比べなかった＝戦争の形の革命（再併合と同じ四半期に親の政体が変わる）の政変の報せが出なかった。
    private System.Collections.Generic.Dictionary<long, Polity>? _prevPolities;
    private System.Collections.Generic.HashSet<long>? _prevCivilWarKeys;   // ★内戦一元化：タグ付き戦争のペアIdキー（新経路の内戦検出）
    private System.Collections.Generic.HashSet<long>? _prevPowerIds;   // 前四半期に存在した実国のId集合（分離独立の建国ニュース＝新Id出現）
    private System.Collections.Generic.Dictionary<long, (bool Dep, bool Gold, int Def, bool Fam)>? _prevEconState;   // 外国経済イベントの前回値（恐慌/金本位/デフォルト/大凶作・Id基準＝2026-07-24 §3-2）
    // 終局年代記（#129・2026-07-25）：政変・戦争・恐慌・デフォルト・建国の事実記録（発生日・全国・遅延なし）。終局画面で年表表示
    private readonly System.Collections.Generic.List<AnnalRow> _annals = new();
    private System.Collections.Generic.Dictionary<(long, long), string>? _prevWars;   // 戦争の開戦/終戦エッジ（Id対→表示名）
    private void Annal(Page? page, string text) => _annals.Add(new AnnalRow(EventDate(), page, text));
    // 自国の転機通知の前回値（法律・税解禁・与党・金本位・ランク・疫病・制度・デフォルト）
    private IReadOnlyList<PriceOfBread.SimCore.Display.LawGateState> _lawGatePrev = [];   // 前の四半期の法の門の写し（新たに設定できる法の差分）
    private readonly System.Collections.Generic.HashSet<(string Key, int Level)> _lawSeen = new();   // そのゲームで一度でも開いた（法×段）＝画面の記憶・セーブには載せない
    private readonly System.Collections.Generic.List<LawDef> _lawOpenPending = new();
    private Suffrage _pfSuf; private EducationLaw _pfEdu; private CensorshipLaw _pfCen; private LaborUnionLaw _pfUni; private WorkHours _pfWh;
    private bool _pfChild; private WomenRightsLaw _pfWomenRights; private ReformLevel _pfCorn, _pfLand, _pfSerf;   // ★女性の権利（統合法・2026-08-10）＝旧・財産権/参政権の2boolを1段へ
    private SocialSecurityLaw _pfSS;   // 社会保障法の段（弧3-3・2026-07-24＝段の変わり目をニュースに残す）
    private ColonialSuffrageLaw _pfColSuf; private MigrantNativeSuffrageLaw _pfMigSuf;   // 参政権の範囲2法（2026-08-16）
    private bool _pfOrderLow;          // 治安崩壊の前回値（接15・2026-07-25＝秩序<50%のエッジ通知）
    private bool _pfGold, _pfEpidemic;
    private int _pfDefault;   // B131：国債の不履行の回数（World.SovereignDefaultCount）＝印（HadSovereignDefault）は 1 度立つと戻らず、2 度目以降が年代記に出なかった
    private int _pfParty; private PowerRank _pfRank;
    // (2304) 0 の 366：報せの色は変わらない筆＝別のスレッドが先に作っても、保存が色を読める（可変の SolidColorBrush は作ったスレッドしか読めない）
    private static readonly IBrush NewsBlue = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#4A6A8C"));
    private static readonly IBrush NewsGold = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#8A6A20"));
    private static readonly IBrush NewsRed = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#A0432D"));
    private static readonly IBrush NewsGreen = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#2E7D32"));
    private static readonly IBrush SelfRowHighlight = UiRes.Brush("AccentFaintBrush", Brushes.Orange);   // 自国行のハイライト（終局ランキング）
    // 報せの伝播：遠い国の事件は距離分だけ遅れて届く（配達待ちキュー）。電信の普及（年代）でラグは縮み、1870年に実質リアルタイム。
    private readonly List<PendingNews> _pending = new();
    private sealed record PendingNews(double DeliveryDay, double EventDay, Page? Page, string Body, IBrush Color, bool Mine);   // 表示日付＝届いた日・遅延分は「（nヶ月前）」を付す
    private const double NewsDelayPerKm = 0.007;       // 1789年の伝播の遅さ＝1kmあたり日数（米≒5600km→約39日・東京≒9600km→約67日・パリ≒340km→約2日）
    // ★2026-09-03（AUD-05）：NewsRealtimeYear（暦年1870）は撤去＝報せの速さは前線技術のランプから導く（GameViewModel.News.cs）。
    // 経済イベント検出の閾値（基準化と検出で同値＝ズレると誤発火。UI通知のみ・エンジンとは独立）
    // ★恐慌の閾値は SelfPlayMatch の1組を読む（fis-24・2026-09-26・旧＝同じ値の写し）。入り0.20／出0.08の2値＝境界で「恐慌に入った／回復した」が交互に出る点滅を止める（2026-08-23）
    //   ★(450) 判定そのもの（入り・出の 2 値と恐慌の語）は SelfPlayMatch.InDepression／IsGreatDepression／DepressionWord の 1 組を呼ぶ（Runner の play の報告も同じ関数・旧はここに 3 本の定数の写しと判定式があった）。
    private const double FinancialHeatHot = 0.85;          // 金融過熱の警報
    private const double FamineHarvest = 0.80;             // 収穫係数がこれ未満で飢饉
    private const double AusterityActive = 0.01;           // 緊縮の発動判定
    private const double FillWarnThreshold = 0.95;         // 充足率がこれ未満で不足警告（過密/主食/住居）
    private const double TensionRepromptDrop = 20.0;       // 緊張がこの幅だけ下がると再プロンプト可
    // 階級名（3層分類の文字列比較・複数箇所で使用）
    private const string CapitalistClass = PlayText.CapitalistClass;   // ★(435) 階級名の定数は SimCore の 1 か所（Runner の報告と同じ層の分け方）
    private const string BureaucratClass = PlayText.BureaucratClass;
    private const string ArtisanClass = PlayText.ArtisanClass;
    private const string MerchantClass = PlayText.MerchantClass;

    [ObservableProperty] private string _dateText = "";
    // ★2026-09-23（作者指示「文字数固定」）：国庫と収支を**2枚に割る**。1枚のままだと箱の右端は止まっても
    //   中の収支の桁が動いて読み位置がずれる（＝指摘が消えない）。それぞれが自前の最小幅を持つ。
    [ObservableProperty] private string _treasuryText = "";
    // 金融（物価・為替・金利・貸出金利・損失の負債化・家計債務・兌換カバー率）は財政と貨幣のページの金融の表（本体の目録 FiscalTables.Finance）が渡す。ここには持たない。
    [ObservableProperty] private string _playerName = "";   // 旧DebtText/DebtVisible（未バインド）は削除＝財政劣化の連鎖はDebtLineへ統合（監査2026-07-12 死14）
    // ★2026-09-23（作者指示「文字数固定」）：地位（列強12位／準列強／中堅／弱小）を国名から割る。
    //   動くのは**地位の側**（順位・ランクは世界の側で変わる）＝ここだけ固定幅にすれば桁ズレは止まる。
    //   ⚠国名まで固定幅にはしない：最長の変体名「ポーランド＝リトアニア」は18px太字で216px あり、常時確保すると
    //     ヘッダー1行目の合計が全画面の枠を越えて WrapPanel が折り返す＝2段化（2026-08-02に却下済み）を招く。
    [ObservableProperty] private string _playerRankText = "";
    /// <summary>ヘッダーの国名＝「フランス（列強7位）」（2026-11-03 作者）。</summary>
    public string PlayerTitle => PlayerRankText.Length > 0 ? $"{PlayerName}（{PlayerRankText}）" : PlayerName;
    public Avalonia.Media.IImage? PlayerFlag => PriceOfBread.App.Controls.FlagIcons.Of(PlayerName);
    partial void OnPlayerNameChanged(string value) { OnPropertyChanged(nameof(PlayerTitle)); OnPropertyChanged(nameof(PlayerFlag)); }
    partial void OnPlayerRankTextChanged(string value) => OnPropertyChanged(nameof(PlayerTitle));
    // 速度レベル（1〜3＝レート）と再生状態は分離：1/2/3は速度の選択（ハイライトのみ）・スペースで再生/停止。
    [ObservableProperty] private int _speed = 2;
    [ObservableProperty] private bool _playing;
    public bool IsSpeed1 => Speed == 1;
    public bool IsSpeed2 => Speed == 2;
    public bool IsSpeed3 => Speed == 3;
    public bool IsSpeed4 => Speed == 4;
    public bool Paused => !Playing;
    partial void OnSpeedChanged(int value) { if (value > 3) { Speed = 3; return; }   // ★最高速廃止＝旧状態(4)も3へ丸める
        OnPropertyChanged(nameof(IsSpeed1)); OnPropertyChanged(nameof(IsSpeed2)); OnPropertyChanged(nameof(IsSpeed3)); OnPropertyChanged(nameof(IsSpeed4)); }
    partial void OnPlayingChanged(bool value) => OnPropertyChanged(nameof(Paused));


    // 地図中心UI：ラベル層と線の層。線は**リストごと差し替え**（要素単位のCollectionChanged千発を出さない＝ズーム/四半期の再構築が軽い）。
    // 文字は同じ位置の項目へ値だけ流す（SyncMapLabels・2026-12-09）＝数が大きく変わる時だけ丸ごと差し替え。
    // ★F7（作者裁定 2026-09-28）：州○（ProvinceDots）と山脈・砂漠・峠の○（BarrierDots）は廃止＝州は塗り分けと地名で表す。
    [ObservableProperty] private ObservableCollection<MapLabel> _mapLabels = new();
    [ObservableProperty] private List<MapEdgeLine> _mapEdges = new();   // 03地理 手順1（§6作者裁定）：陸グラフの辺＝陸路の骨格を地図に出す（データそのものの表示＝思想⑦に反しない）
    // 州ホバー＝地図左上の固定パネルに詳細（ツールチップより長いリストを出せる・上位品目のハイライト付き）。
    [ObservableProperty] private MapHoverInfo? _mapHover;
    /// <summary>窓「州」が出す州＝最後に指した州（指す先が無くなっても残す＝窓へ移る間に消えない）。</summary>
    [ObservableProperty] private MapHoverInfo? _shownHover;
    /// <summary>画面に出す国の名（国の一覧と同じ国号つきの名・<see cref="PowerLabel"/>）。欄ごとに同じ国が別の名で出ない（W10）。</summary>
    private string Lbl(Power p) => PowerLabel.Of(p, _sim.Diplomacy.Wars);
    partial void OnMapHoverChanged(MapHoverInfo? value) { if (value is not null) ShownHover = value; }
    // B57：窓「州」が出している相手（州か植民地）の参照。四半期の更新が入れ物を捨てた後、窓が見えている時だけ 1 件を作り直す（全州ぶんは作らない）。
    private Region? _shownRegion; private Colony? _shownColony;
    partial void OnShownHoverChanged(MapHoverInfo? value)
    {
        _shownRegion = null; _shownColony = null;
        if (value is null) return;
        foreach (var kv in _provHoverCache) if (ReferenceEquals(kv.Value, value)) { _shownRegion = kv.Key; return; }
        foreach (var kv in _colHoverCache) if (ReferenceEquals(kv.Value, value)) { _shownColony = kv.Key; return; }
    }
    // 旧・国選択（SelectedNationName/Info/IsPlayer/DetailModalOpen）＝クリックモーダル廃止後の残骸を削除（監査2026-07-12 死35）

    // Escメニュー（設定=無効・タイトルに戻る）と終局（1949年12月のあと＝EndYear の1950年到達でランキング表示）
    [ObservableProperty] private bool _menuOpen;
    [ObservableProperty] private bool _endingOpen;
    partial void OnEndingOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }   // ★2026-08-24：終局のランキングも時間停止（裏で1935年以降が進まない）
    [ObservableProperty] private string _endingTitle = "";
    [ObservableProperty] private List<EndingRow> _endingRows = new();
    [ObservableProperty] private List<AnnalRow> _endingAnnals = new();   // 終局年代記（#129・2026-07-25）
    private bool _endingShown;
    private readonly Action? _onExit;   // タイトルへ戻る（MainWindowViewModel が注入）
    // ヘッダー2行目：国家指標のリスト（一部はホバーで年次推移グラフ）。**行オブジェクトは据え置き＝値だけ更新**
    // （毎月のリスト差し替えは ItemsControl 全再構築＝行の高さが一瞬消え、上部バーが表示/非表示を繰り返して見えた・2026-07-19）。
    public ObservableCollection<HeaderStat> HeaderStats { get; } = new();
    // 年次時系列（毎年1点・126年ぶん）：ヘッダーのホバーグラフの素。★(501) 段1：名前つきの系列の倉（SeriesStore）が持ち、セーブは名前と値の組で書く
    //   （旧は18本を配列の位置で書いた＝途中に足すと全系列が黙ってずれた）。系列を足すときは SeriesKeys に名前を1つ足してここに読み口を1行足す。
    private SeriesStore _series = new();
    private List<double> _histPop => _series.Of(SeriesKeys.Population);
    private List<double> _histGdp => _series.Of(SeriesKeys.Gdp);
    private List<double> _histProd => _series.Of(SeriesKeys.Production);
    private List<double> _histLit => _series.Of(SeriesKeys.Literacy);
    private List<double> _histMil => _series.Of(SeriesKeys.Militancy);
    private List<double> _histFood => _series.Of(SeriesKeys.Food);   // 主食充足の年次履歴（ヘッダーホバー）
    private List<double> _histLeg => _series.Of(SeriesKeys.Legitimacy);   // 正統性・国民意識の年次履歴（2026-07-15＝説明API/隠れドライバのヘッダーホバー）
    private List<double> _histTreasury => _series.Of(SeriesKeys.Treasury);  // 国庫の年次履歴（ヘッダー国庫のホバーグラフ・2026-07-16）
    // ★2026-08-13（作者指摘「信用が非常に大切というのがUIからわからない」＋ヘッダー監査）：工業化・金融・対外信用の3系列（国力スコアの項）。
    private List<double> _histInd => _series.Of(SeriesKeys.Industry);
    private List<double> _histCredit => _series.Of(SeriesKeys.Credit);
    private List<double> _histFin => _series.Of(SeriesKeys.Finance);
    private List<double> _histGini => _series.Of(SeriesKeys.Gini);      // ジニ係数の年次履歴（2026-08-10作者要望）。2026-09-23にヘッダー表示は撤去したが採取は残す
    private List<double> _histDis => _series.Of(SeriesKeys.Discontent);   // 不満度の年次履歴（2026-09-23 作者指示「識字率の右に満足度・不満度・闘争度」）
    private int _histStartYear = Calendar.StartYear, _lastSampledYear;

    /// <summary>年次系列の点列と最小/最大の記憶（2026-08-10）。系列は**1年に1点しか伸びない**のに、
    /// ヘッダーは Refresh（月次）ごとに全系列の点列を作り直し、さらに Min/Max を別々に走査していた
    /// （1系列あたり5パス×14系列）。点数が変わるまでは同じ結果になるので、点数をキーに使い回す。
    /// 値は LINQ の Min/Max のまま求める＝**表示される数値は1ビットも変えない**（NaN の順序規約まで同じ）。
    /// キーは List の参照（系列の実体は生涯1つ）。</summary>
    private readonly Dictionary<List<double>, (int N, global::Avalonia.Points Pts, double Min, double Max)> _seriesCache = new();

    // ★(501) 段2：4タブの右ドック（ActiveTab・SelectTab・PanelWidth・Tab*）は分割の配置（GameViewModel.Layout.cs の Layout）へ置き換えた。
    //   ページは常に枠のどれかに置かれる＝「閉じた」状態は無い。旧の Tab*／ProductionShown／DiscoveryShown は、見えているかを配置から導く読み取り専用の名前として Layout.cs に残る。

    // 法律タブの通知（受動レイヤ・裁定2026-07-09「変更可能になった時点で法律タブを光らせる」）：
    // 各法の改革方向の一歩が「通らない→通る」へ変わった四半期に政治タブを点灯（Government.CanStep＝副作用なしの照会）。
    private bool _politicsTabAlert;
    public bool PoliticsTabAlert { get => _politicsTabAlert; set { _politicsTabAlert = value; OnPropertyChanged(); SyncPageButtons(); } }
    private ulong? _lawMovableBits;
    private void UpdateLawAlert()
    {
        ulong bits = ProblemScan.MovableLawBits(_player);   // 動かせる改正の方向の 9 本は本体の目録の 1 本（問題の一覧の「動かせる法」と同じ）
        if (_lawMovableBits is { } prev && (bits & ~prev) != 0 && !Layout.IsShown(Slot.PoliticsLaw)) PoliticsTabAlert = true;   // 初回（ロード/開始直後）は基準線のみ＝点灯しない
        _lawMovableBits = bits;
    }
    // ⚠撤去2026-08-23（読み手ゼロ）: _buildableGoodIds/_buildableGoodNames ＝旧・工場建設コンボの残骸（着工は生産タブの StepStateTargetAt が現役）。


    // ★旧「海軍偏重」のレバー（戦争タブ）は撤去（2026-08-10 作者裁定「陸軍と海軍の注力レバーは廃止し、海軍維持費と陸軍維持費で表現する」）。
    //   陸海の重点は財政タブの陸軍維持費・海軍維持費の2本＝払う金そのもので置く（UI最小主義＝同じことを2箇所で操作させない）。

    // 旧UI由来の未バインド残骸を削除（監査2026-07-12 死16）＝法律の書込可能ラッパ（Militarism/WomenPropertyLaw/CornLaws/LandReform/SerfEmancipation/Pension/ReformOptions
    // ＝XAMLは*Target・LawXxxText系が現役）・ForeignCapitalText（外資は予算表の外資流入/流出の行が現役）・GoldStandardStatus（説明文＝文言規律にも抵触。状態はGoldShortが現役）。

    /// <summary>新規ゲーム＝**構築済み**のシムと助走中の価格標本を受け取る（必ずUIスレッドで呼ぶ＝InitAfterSimReady がタイマー等を起動）。
    /// ★シムの組み立てと開始前の助走（数秒）は MainWindowViewModel.BuildWarmedSim へ分離（作者指示2026-08-15）＝
    /// 裏スレッドで回して読み込み画面の点アニメを動かすため。⚠この型の静的フィールド初期化子は Avalonia のブラシを持つ
    /// ＝裏スレッドでこの型に触れてはならない（価格標本が素の List&lt;double&gt; で渡ってくるのはそのため）。
    /// 決定論の注意書き（シード1789UL・エージェント生成順・専売0・助走は StartWarmup の1本）は BuildWarmedSim 側に集約。
    /// 阿片の初期禁令（2026-07-20）は撤去（禁制品doc C3・2026-07-30）：法になった以上、初期値は他の法と同じく世界の初期状態が決める
    /// （プレイヤー国だけ最初から禁令＝AIと非対称だった）。禁令は法律タブで通す＝議会と利益集団の政治ゲートを経る。</summary>
    public MultiNationSim Sim => _sim;          // 内戦の陣営選択（P8）＝同じ世界のまま操作国を差し替える呼び手（MainWindowViewModel）
    public int PlayerIndex => _playerIndex;
    /// <summary>観戦（どの国にも IsPlayer が立っていない＝選んだ国の判断も全て AI）。世界から導く＝新しい旗もセーブへの添え書きも持たない（IsPlayer と操作者はシムごとセーブされる）。
    /// 映す国の番号は <see cref="PlayerIndex"/> のまま（観戦でも画面が映す国）。</summary>
    public bool Spectating => SimFactory.IsSpectating(_sim);
    private Region? _watchHome;   // 観戦中だけ四半期ごとに控える映す国の首都州（国が消えた後に、その州を受け取った国＝吸収した国を引く手掛かり）

    /// <param name="previous">付け直しの時の前の画面（暦・年表・報せ・同じ国なら戦争の追跡と系列を引き継ぐ・<see cref="InheritFrom"/>）。新規の開始は null。</param>
    public GameViewModel(MultiNationSim sim, int playerIndex, Action? onExit = null, Action? onLoad = null, GameViewModel? previous = null)
    {
        _playerIndex = playerIndex;
        _onExit = onExit;
        _onLoad = onLoad;
        _sim = sim;
        _player = _sim.Nations[playerIndex].World;
        _lastSampledYear = _player.Year;
        bool continued = previous is not null && InheritFrom(previous);   // 同じ国の付け直しは年次系列の続き（採り直さない）
        if (!continued) SampleYearStats();   // 開始時点（1783）または付け直した国の起点を年次グラフの起点に
        if (previous is not null) YearEndChecks();   // 付け直した四半期は AdvanceDays が途中で終わる＝年次の採点と終局の判定をここで済ませる（最初の Refresh より前＝普段と同じ順）
        InitAfterSimReady(reattached: previous is not null, continued);
        if (continued) DetectEvents();   // 付け直した四半期は AdvanceDays が途中で終わる＝建国・転機・法の段・待ちの窓の検出をここで済ませる（国が替わった時は比べる前回値が無い＝待ちの窓だけが、報せの窓を閉じた時に出る）
    }

    // ロード用：復元済みシム＋エンベロープ（UI側の経過日数・年次グラフ・戦争UI状態）から再開。
    private GameViewModel(MultiNationSim sim, int playerIndex, double simDays, int dayInQuarterUI, int lastSampledYear,
                          SeriesStore series, Action? onExit, Action? onLoad, UiSaveBlock? ui = null)
    {
        _series = series;   // セーブから読んだ名前つきの系列をそのまま持つ（足された系列は旧セーブに無い＝空で始まる）
        _playerIndex = playerIndex;
        _onExit = onExit;
        _onLoad = onLoad;
        _sim = sim;
        _player = _sim.Nations[playerIndex].World;
        _simDays = simDays;
        _dayInQuarterUI = dayInQuarterUI;
        _lastSampledYear = lastSampledYear;
        // 年次系列は名前と値の組で復元済み（_series）。旧の位置で並べる配列の注意書き（先頭に挿すと全系列がずれる）は、名前で引く形にした今は不要。
        _endingShown = PlayText.IsEnded(Calendar.StartYear + (int)_simDays / Calendar.DaysPerYear);   // 終局後のセーブでランキングを再表示しない。表示暦基準（★2026-08-10に助走が暦を進めなくなり、エンジン暦＝表示暦で一致した。旧＝助走4四半期ぶんエンジンが1年先行＝監査2026-07-11 他9）。★1950延長2026-09-22＝終局は表示暦が EndYear（1950年1月1日）に入った時＝GameQuarters 経過＝自己対戦と同じ四半期（旧＝EndYear+1で自己対戦より4四半期長かった）
        // 画面の状態を復元（(2219)：戦争の追跡・終わった戦争・年代記・報せ）。InitAfterSimReady 内の初回 Refresh より前に適用（既存の交戦が「新規の敵」として再基準化されない）。
        if (ui is not null) RestoreUiBlock(ui);
        InitAfterSimReady();
        SeedTensionPrompted();       // 次の行と必ず組＝無いとロードのたびに緊張の窓が出る
        DetectDiplomacyPopups();     // 窓の間にセーブした待ち（最後通牒・参戦要請・危機・公示・陣営・法）をその場で出し直す
    }

    // 新規/ロード共通の初期化（シムが確定した後）：通知基準・州リスト・建設可能財・タイマー。
    private void InitAfterSimReady(bool reattached = false, bool continued = false)
    {
        InitLayout();   // 画面の配置（見えているページの導出・ヘッダーの押し釦）＝最初の Refresh より前
        foreach (var n in _sim.Nations) n.TelemetryEnabled = false;   // UIはTelemetryを読まない＝四半期スナップショットの割当/保持（セーブ肥大の一因）を止める
        _player.Explain ??= new ExplainLedger();   // 説明API（#63）：プレイヤー国だけに台帳を常設装着＝毎四半期のPolitics.Stepが正統性の内訳を記帳（本計算はビット恒等・ゼロコスト）。World.Explain はセーブに載る（載せない印は無い）＝ロードで読み戻した中身を捨てない・付け直しでも残す（(2219) L5・旧は無条件に作り直して正統性と厭戦の内訳が次の四半期まで空だった）
        _ledgerPrev = (double[])_player.TreasuryLedger.Clone();   // 台帳の前月値の基準＝今の累計（(2219) M6・0 で始めるとロード直後の最初の月の差が開始からの累積になり、戦費と財政の表が膨らんだ）
        _treasuryMStart = _player.Treasury.Value;      // 月次収支の基準（新規/ロード共通）
        _watchHome = _player.Regions.Count > 0 ? _player.Regions[0] : null;   // 観戦で国が消えた時の付け直しの手掛かり（SimFactory.SuccessorIndex）
        PlayerName = _player.SelfPower?.Name ?? _player.Region.Name;   // 国名（首都州名ではなく国名）
        CumDeltaAndRebase(_player.Regions, _prevRegionCum);   // 累積カウンタの基準化（初回表示が過去合計にならない・B55＝州の実体ごと）
        _prevForeignNet = (_player.ForeignCapitalIn - _player.CapitalAbroad).Value;   // 外資純フローの基準化
        if (!continued) SnapshotTurningPoints();   // 同じ国の付け直しは前の画面の基準のまま（直後の DetectEvents が比べて取り直す）。転機通知の基準値（開始/ロード時点の状態＝直後に誤発火しない）＝DetectEvents の基準更新と同じ1本（2026-09-11 #20・旧は治安と条約港が抜けていた＝治安<50%で開始/ロードすると誤発火）
        if (!reattached) _diploLogSeen = _sim.Diplomacy.Log.Count;   // 既存の外交ログは既読（ロード直後に過去ログが再配達されない）。付け直しは前の画面の続きから＝まだ配っていない行を最初の Refresh が配る
        BuildLaws();   // 法律タブの段階ボタン行（1934拡張E8・新規/ロード共通）
        if (_player.Diplomacy is { } dipCw0) _prevCivilWarKeys ??= CivilWarKeysOf(dipCw0);   // (2309) 内戦の基準は構築の時点の盤＝最初の DetectEvents の回に始まった内戦も新しい内戦と読む。引き継ぎが渡した値（_prevCivilWarKeys が null でない）には触れない

        _timerStopped = false;
        _timer = new System.Threading.Timer(_ =>
        {
            if (_timerStopped) return;
            Dispatcher.UIThread.Post(() => { if (!_timerStopped) OnTick(null, EventArgs.Empty); }, DispatcherPriority.Input);
        }, null, 50, 50);   // 50ms＝日付が滑らかに進む見た目の粒度。常時稼働（停止中も予算予想がスライダーに即応。Speed=0はOnTickでシムだけ止める）
        Refresh();
        UpdateDate();
    }

    private readonly System.Diagnostics.Stopwatch _tickWatch = System.Diagnostics.Stopwatch.StartNew();   // tick間の実経過（2026-08-03＝時間の進みをtickの疎密から独立させる）
    private static readonly int[] SpeedDays = { 0, 3, 9, 20, 45 };   // 速度レベル1..4→1秒あたりの日数（1遅/2中/3速/4最速）。index0は未使用。★4=45日/秒≝四半期2秒（作者指示2026-08-03「実行速度が遅い」）

    // 速度キー/ボタン：速度レベルを選ぶだけ（時間は動かさない＝ハイライトのみ）。再生/停止はスペース（TogglePause）に限る。
    [RelayCommand]
    private void SetSpeed(string s) { if (int.TryParse(s, out var v)) Speed = System.Math.Clamp(v, 1, 3); }   // ★2026-08-31：最高速(4=45日/秒)は廃止＝かくつくため（作者指示）

    /// <summary>速さの計器の扇を押した（2026-11-28）：0＝Stopp（止める）・1〜3＝その速さで進める（止まっていれば動かす）。
    /// 旧の速度の箱（いまの速さの箱＝入り切り・別の箱＝選ぶだけ）は外した。キーの 1〜3 もここを通る（作者 2026-11-28：止まっている時に押せばその速さで動き出す・2026-12-06 F1〜F3 へ・2026-12-09 数字の 1〜3 へ戻した）。スペースは入り切り。</summary>
    public void OrderSpeed(int order)
    {
        if (order <= 0) { if (Playing) TogglePause(); return; }
        Speed = System.Math.Clamp(order, 1, 3);
        if (!Playing) TogglePause();
    }

    [RelayCommand]
    private void TogglePause()
    {
        if (AnyPopupOpen) return;   // ★2026-08-24作者指示：モーダル中は時間を動かせない（ポップアップの裏で世界が進まない）
        Playing = !Playing;         // スペースキー：再生⇔停止
    }

    // 金額表示：通貨単位はポンド（£）。k（千）または M（百万）。例 200000→"£200k"、1_500_000→"£1.50M"。
    // ── 実兵数の表示（2026-08-08・作者指示「表示上は実際の兵数にする」）───────────────────
    //   旧 Force()（ゲージ×100の抽象数）は全置換で撤去済み。
    //   軍の規模は抽象ゲージでなく**人数**で見せる（代表スケール1単位＝1000人）。質（即応・熟練・技術・装備）は
    //   数に混ぜない＝勝勢%・即応%・熟練ツールチップへ分離。数は嘘をつかない（多いが弱い軍＝アヘン戦争が読める）。
    //   Nation を持たない抽象的な外国だけはゲージ×SoldiersPerMilitary で人数へ近似（実POPが無い）。
    private double TroopUnits(Power p) => p.Nation is { } nw ? nw.SoldierSizeK() : p.Military * _player.Coef.SoldiersPerMilitary;
    private string Troops(Power p) => Fmt.Men(TroopUnits(p));

    /// <summary>緊張の表示値＝**開戦までの近さ**（100%＝宣戦の閾値）。
    /// ⚠★2026-08-02の是正：旧は内部緊張を 0〜100 でクランプして「%」と呼んでいた。ところが
    ///   ポップアップの発火条件 <c>TensionPopupThreshold</c> も 100 だったので、**通知は必ず「100%」と表示された**
    ///   （作者報告「毎回100%にしか表示されない」）＝数字が情報を持っていなかった。
    ///   内部緊張の上限は200・宣戦は <c>WarDeclareTension</c>(140) なので、100 は本当は開戦の71%である。
    /// ★宣戦閾値で割れば「あと何割で戦争か」を意味する数になり、閾値を動かしても表示が自動で追随する。</summary>
    private double TensionPct(double tension)
        => System.Math.Clamp(tension / _player.Coef.WarDeclareTension, 0, 1);

    /// <summary>緊張の内訳と合わせる値＝宣戦の閾値で割るだけ（切らない）。緊張の窓の題と内訳が読む。</summary>
    private double TensionPctUncapped(double tension) => tension / _player.Coef.WarDeclareTension;


    private double[] _ledgerPrev = [];   // 台帳の前月値（月次差分の基準・InitAfterSimReady が今の国の台帳の写しにする）
    private double _monthWarCost;      // 今月ぶんの戦費の実払い額（TreasuryLedger の陸軍・海軍・戦費の月次差分の和・符号反転）＝戦争タブが読む（GameViewModel.Refresh.cs）。SampleTreasuryLedgerが_ledgerPrevを上書きする前にOnTickで1回だけ取る
    private double _treasuryMStart;    // 月初の国庫（月次収支の基準・InitAfterSimReady で初期化）
    private int _dayInQuarterUI;        // 0..89（月/四半期境界の検出）

    // 三層時計に合わせた描写：日次＝価格（物価/国庫/生産詳細）、月次＝生産グラフ/POP/外交/州、四半期＝地図/法律。
    // ⚠2026-09-26 ㊽ から国内価格は旬の最終日（PriceFlowStepDays 日ごと＝2026-09-30 (114) から10日）にだけ動く＝その間の日は同じ価格を描き直す（描写は日次のまま）。
    //   建設の進捗と信用（与信・信頼）も (114) から旬の初日にまとめて動く。
    // ＝それぞれの表示頻度をその計算頻度に一致させる（シム計算は軽く、重いのはUI再構築＝各層のcadenceで最小限に描く）。
    private void OnTick(object? sender, EventArgs e)
    {
        ConsumeZoom();   // ホイールが止まった後に1回だけ地図を再構築（ズームの軽量化）
        if (!Playing) { _tickWatch.Restart(); return; }   // 停止中の財政の予測は、段の押し釦を押した直後に表を読み直す（FiscalTables・毎 tick は組み直さない）
        // ★実測の経過時間で進める（2026-08-03・作者報告「速度3でも時間の進みがかなり遅いが、地図を動かすと時間がちゃんと進む」）。
        //   旧＝「tick は 50ms ごとに来る」前提の固定加算（×0.05）。DispatcherTimer は描画や入力が無いと間引かれるので、
        //   放置中は tick が疎になり**ゲーム内時間そのものが減速**していた。地図を動かすとディスパッチャが活性化して
        //   tick が密になり「ちゃんと進む」＝報告の症状そのもの。壁時計の実経過で加算すれば tick の疎密と無関係に速度が真になる。
        double elapsed = System.Math.Min(_tickWatch.Elapsed.TotalSeconds, 1.0);
        PerfTicks++; PerfElapsedRaw += _tickWatch.Elapsed.TotalSeconds; PerfElapsedUsed += elapsed;   // A1 計測：tick数・実経過・採用経過   // 上限1秒＝速度3で1tick最大20日（計算burstは有界のまま、疎tickでも速度が落ちない）
        _tickWatch.Restart();
        double days = SpeedDays[System.Math.Clamp(Speed, 1, 4)] * elapsed;
        PerfDays += days; PerfSpeedSeen = Speed;
        _simDays += days;
        _daysSinceStep += days;
        int whole = (int)_daysSinceStep;   // 端数を溜めて整数日ずつ進める（低速でも1日ずつ・高速でも日単位）
        if (whole > 0)
        {
            _daysSinceStep -= whole;
            if (!AdvanceTickDays(whole)) return;
        }
        UpdateDate();           // 毎tick 日付を進める（経過日だけ安く更新＝UIスレッドを塞がず入力が通る）
        FlushPending();         // 報せの配達は毎日判定（遠い事件ほど遅れて到着＝距離分のラグ）
    }

    /// <summary>1 回の tick で溜まった日の束（暦 _simDays には足し終えている）を、四半期の末で切って進める＝四半期の末の窓が出た日で止まる。窓が開いたら残りの日は捨て、暦も世界と同じ日へ戻す。画面の VM を付け直したら false。</summary>
    private bool AdvanceTickDays(int whole)
    {
        _simDays -= whole;
        while (whole > 0)
        {
            int days = System.Math.Min(whole, Calendar.DaysPerQuarter - _dayInQuarterUI);
            _simDays += days; whole -= days;
            if (!AdvanceDays(days)) return false;   // 日を進める本体は撮影の口（StepDaysForShot）と共有
            if (AnyPopupOpen) break;
        }
        return true;
    }

    /// <summary>whole 日ぶん世界を進め、月・四半期の境界で遊ぶ時と同じ画面の更新を走らせる（OnTick と撮影 StepDaysForShot の共通の本体）。画面の VM を付け直す必要が出たら false。</summary>
    private bool AdvanceDays(int whole)
    {
        bool monthCrossed = false, quarterCrossed = false;
        for (int d = 0; d < whole; d++)
        {
            var swDay = System.Diagnostics.Stopwatch.StartNew();   // A1 計測（2026-09-05）：1四半期あたりの内訳＝StepDay／日次更新／月次・四半期更新
            bool qDone = _sim.StepDay();
            PerfStepDayMs += swDay.Elapsed.TotalMilliseconds;   // 1日進める（StepDay内で月次決算・四半期戦略が境界発火。RNG順はStepQuarterと同一＝決定論不変）
            _dayInQuarterUI = (_dayInQuarterUI + 1) % Calendar.DaysPerQuarter;
            if (_dayInQuarterUI % Calendar.DaysPerMonth == 0) monthCrossed = true;   // 30/60/0(=90日)＝月次決算の境界
            if (qDone) quarterCrossed = true;
        }
        if (monthCrossed)
        {
            _monthDelta = _player.Treasury.Value - _treasuryMStart; _treasuryMStart = _player.Treasury.Value;
            // ★戦争タブの「戦費」はエンジンが実際に払った軍の支出を読む＝UIで係数から再計算しない。
            //   2026-09-30（支払いの一元化 段3-2）から戦費の独自の支払い（旧 Diplomacy.Fund）は無い＝戦争の費用は軍需の調達と兵士の給与（区分 陸軍・海軍）＋賠償（区分 戦費）。
            //   SampleTreasuryLedger が _ledgerPrev を「今」へ上書きする前に、その直前の月次差分を取る（符号は支出が負＝反転）。
            _monthWarCost = MonthWarCostOf(_ledgerPrev, _player.TreasuryLedger);
            SampleTreasuryLedger();   // ★台帳の月次差分を**ヘッダーの収支と同じ瞬間に**取る（2026-08-13）＝両者が構成上一致する   // 月次収支（先月の国庫増減・四半期境界も月境界）
        }
        // 戦費の按分累計は Refresh 内（月スタンプで1回/月・戦線数で均等按分）＝レビュー2026-07-19で移設
        if (quarterCrossed)
        {
            // ★作者裁定 f（2026-09-28）：操作国が再併合で吸収された（反乱側に乗り換えた後に親が勝った・革命が成就した）＝エンジンは親の国へ
            //   IsPlayer と操作者を移している（MultiNationSim.ReabsorbNations）。画面を親の国へ付け直して報せる。
            //   ⚠国を除くと Nations の添字が動く＝操作国より前の反乱国が消えても _playerIndex がずれる＝同じ付け直しで直す（報せは出さない）。
            if (Spectating)
            {
                // 観戦＝IsPlayer で国を探せない。映している国の世界そのものを探す：添字だけずれたなら付け直し・消えた（再併合）なら州を受け取った国（無ければ最大の国）へ付け直して報せる。
                int me = _sim.Nations.FindIndex(n => ReferenceEquals(n.World, _player));
                if (me >= 0 && me == _playerIndex) _watchHome = _player.Regions.Count > 0 ? _player.Regions[0] : _watchHome;
                else
                {
                    int to = me >= 0 ? me : SimFactory.SuccessorIndex(_sim, _watchHome);
                    if (to >= 0)
                    {
                        string toName = _sim.Nations[to].World.SelfPower?.Name ?? _sim.Nations[to].World.Region.Name;
                        OnFollowPlayer?.Invoke(to, me >= 0 ? "" : $"{PlayerNationName}は{toName}へ再併合された。\n\n映す国：{toName}");
                        return false;
                    }
                }
            }
            int follow = _sim.Nations.FindIndex(n => n.World.SelfPower?.IsPlayer == true);
            if (follow >= 0 && (follow != _playerIndex || !ReferenceEquals(_sim.Nations[follow].World, _player)))
            {
                bool absorbed = !_sim.Nations.Exists(n => ReferenceEquals(n.World, _player));
                string newName = _sim.Nations[follow].World.SelfPower!.Name;
                string notice = absorbed ? $"{PlayerNationName}は{newName}へ再併合された。\n\n操作国：{newName}" : "";
                OnFollowPlayer?.Invoke(follow, notice);
                return false;
            }
            // （借入はエンジンが自動で借りる＝Fiscal の1行・国家の支払い率 r＜1 の月・2026-09-28 作者裁定「借入は自動化・借金ボタンは不要」＝画面の自動起債の予約2行を削除）
            // 法律の自動決定（UtilityAgent.DecideLaws の四半期呼び出し）は廃止＝プレイヤーが政治タブで目標を置く（AIボタンで随時助言）。
            DetectEvents();
            // _satHistory（四半期満足度＝旧SatBars用）は読者消滅につき削除（監査2026-07-12 死16/他20。満足度の系列は画面から外した＝台帳 B018）
            YearEndChecks();
            { var swQ = System.Diagnostics.Stopwatch.StartNew(); Refresh(includeMap: true); PerfQuarterRefreshMs += swQ.Elapsed.TotalMilliseconds; }          // 四半期＝地図含む全再構築（政策・議会・所有権が変わる層）
        }
        else if (monthCrossed) { var swM = System.Diagnostics.Stopwatch.StartNew(); Refresh(includeMap: false); PerfMonthRefreshMs += swM.Elapsed.TotalMilliseconds; }   // 月次＝地図以外（生産グラフ・POP・外交・州＝MonthSettle の層）
        else { var swR = System.Diagnostics.Stopwatch.StartNew(); RefreshDaily(); PerfDailyMs += swR.Elapsed.TotalMilliseconds; }   // 日次＝価格のみ（物価・国庫・生産詳細＝MarketFlow の層・価格そのものは旬の最終日に動く）
        return true;
    }

    /// <summary>B213：今月の戦費＝陸軍・海軍の支出と、区分〈戦費〉の払い。区分〈戦費〉に受け取り（賠償・月の差が正）が入った月は、その分を足さない
    /// （旧は受け取りが陸海軍の支出から引かれ、終戦の月の戦費が £0 になり、同じ月に続く別の戦争の戦費も消えた）。
    /// 残る弱さ：同じ月に払いと受け取りが重なると、区分の月の差は差し引きしか見えない（払いが受け取りに隠れる）。</summary>
    private static double MonthWarCostOf(double[] ledgerPrev, double[] ledgerNow)
    {
        double warOut = 0;
        foreach (var wc in new[] { TreasuryCat.Army, TreasuryCat.Navy, TreasuryCat.WarCost })
        {
            int wcIdx = (int)wc;
            if (wcIdx >= ledgerNow.Length || wcIdx >= ledgerPrev.Length) continue;
            double paid = ledgerPrev[wcIdx] - ledgerNow[wcIdx];   // 支出が正（台帳は支出で減る）
            if (wc == TreasuryCat.WarCost && paid < 0) continue;  // 受け取り（賠償）は戦費に足さない
            warOut += paid;
        }
        return Math.Max(0, warOut);
    }

    /// <summary>年が変わった四半期の年次の採点と、終局の判定（どちらも一度きりの印で守られる＝2 回呼んでも重ならない）。四半期の末と、付け直しの直後が呼ぶ。</summary>
    private void YearEndChecks()
    {
        if (_player.Year > _lastSampledYear) { _lastSampledYear = _player.Year; SampleYearStats(); }   // 年次グラフの採点（年が変わった四半期に1回）
        if (!_endingShown && PlayText.IsEnded(Calendar.StartYear + (int)_simDays / Calendar.DaysPerYear)) ShowEnding();   // 終局：**表示暦**の1949年12月が終わったら（＝GameQuarters 経過）ランキング（以後は観戦続行可）。★2026-08-10に助走が暦を進めなくなり、エンジン暦＝表示暦で一致した（旧＝助走で+1年先行し、表示上の最終年が丸ごと失われていた＝監査2026-07-11 他9）
    }

    /// <summary>暦の通し日（1783/01/01 からの整数日）。撮影が目標の年の頭を日で数える。</summary>
    internal int SimDayNumber => (int)_simDays;

    /// <summary>撮影（--uishot）専用：実時間に依らず n 日を 1 日ずつ進める。窓が開いた日で止め、回した日数を返す。国の付け直しが起きたら followed を立てる。</summary>
    internal int StepDaysForShot(int n, out bool followed)
    {
        followed = false;
        int done = 0;
        while (done < n && !AnyPopupOpen)
        {
            _simDays += 1;
            done++;
            if (!AdvanceDays(1)) { followed = true; return done; }
            UpdateDate();
            FlushPending();
        }
        return done;
    }

    // 日次の描写：価格層だけ（物価・国庫・生産タブの詳細パネルの価格）。重いグラフ本体・地図・国家・POPは触らない＝軽量。
    private void RefreshDaily()
    {
        TreasuryText = $"国庫：{Fmt.Money(_player.Treasury.Value)}"
            + (_player.MonetaryEnabled ? $"（価値 {PlayText.ExchangeRateText(_player)}）" : "　")
            + Fmt.SignedMoneyPerMonth(_monthDelta);
        TreasuryHover.Text = TreasuryText;   // ヘッダーの国庫の数字（日次）
        // ★2026-12-09 作者「国庫:￡n(価値 n%) +￡n/月 の形がよい」＝括弧の中は自国の £ の金建ての値打ち（ExchangeRate・財政のページの「通貨価値」と同じ数。
        //   2026-12-08「自国1￡が世界基準0.9￡なら90%」）・後ろは先月の収支（2026-11-03 の「国庫:£n(+£n)」の括弧から外へ出した）
        RefreshProdDetail();                        // 生産タブの詳細パネルの価格（選択財のみ・軽い）。グラフ本体は月次
    }

    // 経過日表示のみ（毎tickで安く呼べる）。経済状態に触れないので軽い。
    private void UpdateDate()
    {
        int t = (int)_simDays;
        DateText = $"{Calendar.StartYear + t / Calendar.DaysPerYear}/{t % Calendar.DaysPerYear / Calendar.DaysPerMonth + 1:00}/{t % Calendar.DaysPerMonth + 1:00}";   // yyyy/mm/dd（日単位で滑らかに進む・360日年/30日月）
    }

    // 行コレクションの据え置き同期（2026-07-19）：キー集合が同じなら既存行へ値だけ流す（並び替えは Move＝コンテナ温存）。
    // 集合が変わった時だけ作り直す。毎月の Clear+再構築は行の Button/ツールチップを破棄し「時間を止めないとボタンが押せない」の主因だった。

    /// <param name="reorder">既存行を desired の並びへ Move するか。false＝**画面上の並びを動かさない**（値だけキーで突き合わせて流す）。
    /// クリックできる行（生産タブの州別＝着工/売却ボタン）は、押下と離上の間に行が動くと Avalonia が Click を捨てるので false で呼ぶ（2026-08-09）。</param>
    internal static void SyncRows<T>(ObservableCollection<T> target, IReadOnlyList<T> desired, Func<T, string> keyOf, Action<T, T> copy, bool reorder = true) where T : class
    {
        if (target.Count == desired.Count)
        {
            var keys = new HashSet<string>();
            bool same = true;
            for (int i = 0; i < target.Count; i++) if (!keys.Add(keyOf(target[i]))) { same = false; break; }   // 既存キーの重複＝作り直し
            if (same) foreach (var d in desired) if (!keys.Contains(keyOf(d))) { same = false; break; }
            if (same)
            {
                if (!reorder)
                {
                    // ⚠Move を飛ばすだけでは copy(target[i], desired[i]) が**別の行の値**を流し込む。必ずキーで突き合わせる。
                    var byKey = new Dictionary<string, T>(desired.Count);
                    foreach (var d in desired) byKey[keyOf(d)] = d;
                    foreach (var t in target) if (byKey.TryGetValue(keyOf(t), out var src)) copy(t, src);
                    return;
                }
                for (int i = 0; i < desired.Count; i++)
                {
                    string k = keyOf(desired[i]);
                    if (keyOf(target[i]) != k)
                        for (int j = i + 1; j < target.Count; j++)
                            if (keyOf(target[j]) == k) { target.Move(j, i); break; }
                    copy(target[i], desired[i]);
                }
                return;
            }
        }
        target.Clear();
        foreach (var d in desired) target.Add(d);
    }

    // 国家ランクの和名（列強/中堅/弱小・改修2026-06-28）。
    private static string RankJa(PowerRank r) => r switch { PowerRank.Great => "列強", PowerRank.Secondary => "準列強", PowerRank.Middle => "中堅", _ => "弱小" };

    // 政体の和名（英語enumをそのまま出さない）。9政体すべてを網羅。★(435) 表は SimCore の 1 か所（Runner の報告と同じ）。
    private static string PolityRegimeJa(Polity? p) => PlayText.PolityRegimeJa(p);

    // 政体で変わる国号（イギリス王国／イギリス共和国／…）と内戦の国名（政体の頭書き）の表は SimCore の1か所（SecessionNames・2026-09-28 処理の一元化 段2 束3）。
}
