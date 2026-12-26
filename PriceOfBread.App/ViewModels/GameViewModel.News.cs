// GameViewModel.News.cs ＝ 出来事（通知）＝フィルタ・四半期のイベント検出・距離ラグ付きの配達。
// ★2026-08-10のUI分割：GameViewModel.cs から**メンバーを移しただけ**（ロジック・順序とも不変）。
//   同じ partial class GameViewModel の一部＝どのファイルからでも全メンバーに触れる。
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    // 旧SatBars（満足度チャート）・旧Notifications（外交生ログ）＝XAML未バインドの死構築を削除（監査2026-07-12 死16。外交はニュース配達が現役）
    public ObservableCollection<AlertRow> Alerts { get; } = new();   // 出来事（表示中＝フィルタ適用後）
    // 出来事のフィルタ（2026-07-19・2026-10-23 に 3 つへ）：全国（すべて）・列強（列強が関わる出来事）・自国（自国が当事者）。全件は _allAlerts に保持し、表示は Alerts へ流す。
    private readonly List<AlertRow> _allAlerts = new();
    private const int AlertsShown = 25, AlertsKept = 150;
    /// <summary>全件（絞りの前）。撮影が絞りごとの件数を数えるために読む。</summary>
    internal IReadOnlyList<AlertRow> AlertsForCapture => _allAlerts;
    /// <summary>年表の絞り。"world"＝全国・"great"＝列強・"mine"＝自国。</summary>
    [ObservableProperty] private string _newsFilter = "world";
    public bool NewsWorld => NewsFilter == "world";
    public bool NewsGreat => NewsFilter == "great";
    public bool NewsMine => NewsFilter == "mine";
    partial void OnNewsFilterChanged(string value) { OnPropertyChanged(nameof(NewsWorld)); OnPropertyChanged(nameof(NewsGreat)); OnPropertyChanged(nameof(NewsMine)); RebuildAlerts(); }
    [RelayCommand] private void SetNewsFilter(string? p) => NewsFilter = p is "great" or "mine" ? p : "world";
    /// <summary>出来事 1 行が今の絞りに合うか。</summary>
    private bool NewsPasses(bool mine, bool great) => NewsFilter switch { "mine" => mine, "great" => great, _ => true };
    /// <summary>列強が関わる出来事か。列強の判定は外交の既存の定義（<see cref="Diplomacy.IsGreatPower"/>＝国力の順位）をそのまま使う。
    /// 本文に名前が出る国（旧名も）に列強がいれば真・自国の出来事は自国が列強のときも真。</summary>
    /// <summary>本文で最初に出る国の国旗（国名が出ない本文は null）。</summary>
    private Avalonia.Media.IImage? FirstNationFlag(string body)
    {
        string? best = null; int at = int.MaxValue;
        foreach (var p in _sim.Diplomacy.Powers)
        {
            int i = body.IndexOf(p.Name, StringComparison.Ordinal);
            if (i >= 0 && i < at && MentionsName(body, p.Name)) { best = p.Name; at = i; }
        }
        return best is null ? null : PriceOfBread.App.Controls.FlagIcons.Of(best);
    }

    private bool InvolvesGreatPower(string body, bool mine)
    {
        var dip = _sim.Diplomacy;
        if (mine && dip.IsGreatPower(_player.SelfPower!)) return true;
        foreach (var p in dip.Powers)
            if (dip.IsGreatPower(p) && (MentionsName(body, p.Name) || (p.BaseName != p.Name && MentionsName(body, p.BaseName)))) return true;
        return false;
    }

    /// <summary>本文に国名が出るか。国名の前後が漢字のとき（国名の端も漢字）は別の語の一部とみなす＝「清」が「粛清」「清算」に当たらない。</summary>
    public static bool MentionsName(string body, string name)
    {
        if (name.Length == 0) return false;
        static bool Han(char c) => c is >= '一' and <= '鿿';
        for (int at = body.IndexOf(name, StringComparison.Ordinal); at >= 0; at = body.IndexOf(name, at + 1, StringComparison.Ordinal))
        {
            int end = at + name.Length;
            bool headCut = at > 0 && Han(body[at - 1]) && Han(name[0]);
            bool tailCut = end < body.Length && Han(body[end]) && Han(name[^1]);
            if (!headCut && !tailCut) return true;
        }
        return false;
    }
    private void RebuildAlerts()
    {
        Alerts.Clear();
        foreach (var a in _allAlerts)
        {
            if (!NewsPasses(a.Mine, a.Great)) continue;
            Alerts.Add(a);
            if (Alerts.Count >= AlertsShown) break;
        }
    }

    // イベント検出（四半期ごと）：状態遷移の「瞬間」を「yyyy/MM/dd 国名で、〇〇が発生」で Alerts に積む。
    // 全国の政変・内戦（追加した政体機構＝革命/独裁化の通知）＋自国の恐慌・飢饉・緊縮・切下げ。解決法は出さない（何が起きたかだけ）。
    /// <summary>転機通知の基準値を現在の状態で取り直す（唯一定義）。月次の <see cref="DetectEvents"/> の末尾と、開始/ロード時の初期化が同じ1本を呼ぶ
    /// ＝基準の項目が片方だけ抜ける（旧＝初期化に治安と条約港が無く、治安&lt;50%で開始/ロードすると1回目に誤発火）ことがない（2026-09-11 #20）。</summary>
    private void SnapshotTurningPoints()
    {
        _pfSuf = _player.Suffrage; _pfEdu = _player.EducationLaw; _pfCen = _player.Censorship; _pfUni = _player.LaborUnion; _pfWh = _player.WorkHours;
        _pfChild = _player.ChildLaborLegal >= 0.5; _pfWomenRights = _player.WomenRights;
        _pfCorn = _player.CornLaws; _pfLand = _player.LandReform; _pfSerf = _player.SerfEmancipation; _pfSS = _player.SocialSecurityLaw;
        _pfColSuf = _player.ColonialSuffrage; _pfMigSuf = _player.MigrantNativeSuffrage;   // 参政権の範囲2法（2026-08-16）
        _pfGold = _player.OnGoldStandard;
        _pfDefault = _player.SovereignDefaultCount; _pfEpidemic = _player.EpidemicActiveYears > 0;
        _pfOrderLow = _player.PublicOrder < 0.5;   // 治安崩壊のエッジ（接15）
        _pfParty = _player.GoverningParty; _pfRank = _sim.Diplomacy.RankOf(_player.SelfPower!);
        // 新たに設定できる法の基準（開始・ロードの時点で開いている段は「既に見た」へ入れる＝直後に誤発火しない）
        _lawGatePrev = LawOpenings.Snapshot(_player);
        LawOpenings.Opened([], _lawGatePrev, _lawSeen);
    }

    /// <summary>前の四半期から前提の門が閉から開になった法の段を、待ちの束へ積み・報せの欄に 1 行残す（観戦では束へ積まない＝窓を出さない）。
    /// 差分の規則（同じ段・初めて開いた段だけ）は <see cref="LawOpenings.Opened"/>。世界には書かない。</summary>
    private void DetectLawOpenings(Action<Page?, string, IBrush> notice)
    {
        var now = LawOpenings.Snapshot(_player);
        var opened = LawOpenings.Opened(_lawGatePrev, now, _lawSeen);
        _lawGatePrev = now;
        if (opened.Count == 0) return;
        notice(Page.PoliticsLaw, "新たに設定できる法：" + string.Join("・", opened.Select(d => d.Name)), NewsBlue);
        if (!Spectating) _lawOpenPending.AddRange(opened);
    }

    private void DetectEvents()
    {
        var powers = _sim.Diplomacy.Powers;
        // 分離独立の建国（新国家の誕生・R8民族分離）：前四半期になかった実国のIdが現れたらワールドニュース。count変動に強いId基準（初回は積まず基準化のみ）。
        var curIds = new System.Collections.Generic.HashSet<long>();
        foreach (var p in powers) if (p.Nation is not null) curIds.Add(p.Id);
        if (_prevPowerIds != null)
            foreach (var p in powers)
                if (p.Nation is not null && !_prevPowerIds.Contains(p.Id))
                {
                    // B61：国が生まれる口は 2 つ（MultiNationSim.cs:259・:283）で、どちらも直後に内戦の記録を残す＝年表は外交の記録の行、年代記は下の内戦の始まりの行が出す（ここで〈独立して建国〉と書くと、政体をめぐる内戦の反乱側まで独立と書き、2 行・3 行に重なった）。
                    // ★内戦の陣営選択（P8・2026-09-06）：自国を親とする内戦タグの戦争の相手＝自国から立った反乱国家。ここは待ちに置くだけ＝窓は DetectDiplomacyPopups が出す。
                    if (!Spectating && SideChoiceWar() is null && _sim.Diplomacy.Wars.Exists(w2 => w2.CivilWarParent == Me && (w2.A == p || w2.B == p))) _sideChoiceRebelId = p.Id;   // 観戦では陣営を選ばない（選ぶ主体が居ない）
                }
        _prevPowerIds = curIds;

        // 初回のみ開始イベント（基準化だけ）。★前回値は国の Id をキーに持つ＝国数が変動（建国/消滅）した四半期も比べる（建国は上で既に告知済み・新しい国は前回値が無い＝比べない）。
        if (_prevPolities == null)
        {
            _prevPolities = new System.Collections.Generic.Dictionary<long, Polity>();
            foreach (var p in powers)
                if (p.Nation is { } tw) _prevPolities[p.Id] = tw.Polity;
            _prevAusterity = _player.AusterityIntensity > AusterityActive;
            _prevDeval = _player.CumulativeDevaluation;
            _prevDepression = SelfPlayMatch.InDepression(false, _player.GdpPcDrawdown.Value);   // ★E2：1人あたり（割譲で総額が落ちただけの国を恐慌と呼ばない）
            _prevHeatHot = _player.FinancialHeat > FinancialHeatHot;
            _prevFamine = _player.HarvestFactor < FamineHarvest;
            if (_player.Diplomacy is { } dipCw0) _prevCivilWarKeys ??= CivilWarKeysOf(dipCw0);   // (2304) 0 の 355：続いている内戦も、最初の回で基準に置く（次の回で新しい内戦と読まない）
            QueueNews("ev_start", PlayerNationName, 0, 0, true);
            DetectDiplomacyPopups();   // 比べる前回値が無い最初の四半期でも、待ちの窓は出す（公示は次の四半期に選挙が済んで消える）
            return;
        }

        // ★内戦一元化（2026-08-31）：内戦の実体は War.CivilWarParent 付きの戦争（2026-09-28 から首都の蜂起も＝旧経路の CivilWarYears は削除）＝
        //   タグ付き戦争の出現＝開戦ニュース・消滅＝決着の年表。ペアIdキー＝国数の変動（建国/消滅）に強い（Id基準の作法）。
        if (_player.Diplomacy is { } dipCw)
        {
            // (2304) 0 の 355：前回値が無い最初の回（ロード・陣営の乗り換えの後）は、今ある内戦を基準に置くだけ＝続いている内戦の始まりの行を出さない
            bool civilBaseline = _prevCivilWarKeys is null;
            var prevKeys = _prevCivilWarKeys ?? new System.Collections.Generic.HashSet<long>();
            var curKeys = new System.Collections.Generic.HashSet<long>();
            foreach (var war in dipCw.Wars)
                if (war.CivilWarParent is { } cwp)
                {
                    var reb = war.A == cwp ? war.B : war.A;
                    long k = ((long)cwp.Id << 32) | (uint)reb.Id;
                    curKeys.Add(k);
                    if (!civilBaseline && !prevKeys.Contains(k))
                    {
                        bool mineCw = cwp.Nation == _player;
                        CountNews("内戦の始まり", false);   // 年表へは流さない（外交ログの内戦の始まりと同じ出来事が 2 行になるため）＝年代記は残す
                        Annal(Page.DiplomacyWar, war.CivilWarSecession ? $"{reb.Name}が{cwp.Name}から独立を宣言した" : $"{cwp.Name}で内戦が起き、{reb.Name}が立った");   // B61：分離独立と政体の内戦で書き分ける（政体の内戦に〈独立〉の字を使わない）
                    }
                }
            foreach (var k in prevKeys)
                if (!curKeys.Contains(k))
                {
                    string pname = powers.FirstOrDefault(p => p.Id == (int)(k >> 32))?.Name ?? "";
                    Annal(Page.DiplomacyWar, pname.Length > 0 ? $"{pname}の内戦が決着した" : "内戦が決着した");   // 詳細（再併合/革命/分断）は外交ログが持つ＝二重に書かない
                }
            _prevCivilWarKeys = curKeys;
        }
        // 全国の政変・内戦（列強すべて＝ワールドニュース）。遠い国ほど遅れて届く（QueueNews が距離でラグを付与）。
        for (int i = 0; i < powers.Count; i++)
        {
            var w = powers[i].Nation;
            if (w == null) continue;
            bool mine = w == _player;
            long id = powers[i].Id;
            if (_prevPolities.TryGetValue(id, out var prev) && w.Polity != prev)
            { QueueNews("ev_revolution", powers[i].Name, w.Latitude, w.Longitude, mine, powers[i].Name, PolityRegimeJa(w.Polity)); Annal(Page.Rights, $"{powers[i].Name}：{PolityRegimeJa(prev)} → {PolityRegimeJa(w.Polity)}"); }
            // 外国経済イベント（外国経済の可視化doc §3-2・2026-07-24）：恐慌入り/回復・金本位の離脱/復帰・デフォルト・大凶作を既存の距離遅延網へ。
            // 自国分は既存の自国エッジ（恐慌/金本位/デフォルト＝即時）が流すため他国のみ＝二重にしない。Id基準＝建国/消滅の国数変動に強い。
            if (!mine)
            {
                _prevEconState ??= new System.Collections.Generic.Dictionary<long, (bool Dep, bool Gold, int Def, bool Fam)>();
                // ★ヒステリシス（2026-08-23）：入り>0.20／出<0.08＝エンジンの計器（depEnter/depExit）と同じ2値。以前は同一閾値で入りと出を判定＝境界で点滅していた。
                bool depN = SelfPlayMatch.InDepression(_prevEconState.TryGetValue(id, out var pePrev) && pePrev.Dep, w.GdpPcDrawdown.Value);
                bool famN = w.HarvestFactor < FamineHarvest;
                if (_prevEconState.TryGetValue(id, out var pe))
                {
                    // ★語と閾値の1対1（2026-08-23）：>0.25＝恐慌／それ以下＝景気後退＝自国側の通知（ev_depression/ev_recession）と同じ分け方
                    string word = SelfPlayMatch.DepressionWord(w.GdpPcDrawdown.Value);   // ★E2：以下この節は1人あたりで統一
                    if (depN && !pe.Dep) { CountNews("外国の恐慌", false); Annal(Page.Market, $"{powers[i].Name}が{word}（下落{Fmt.Share(w.GdpPcDrawdown.Value)}）"); }
                    else if (!depN && pe.Dep) CountNews("外国の景気の回復", false);
                    if (w.OnGoldStandard && !pe.Gold) CountNews("外国の金本位", false);
                    else if (!w.OnGoldStandard && pe.Gold) CountNews("外国の金本位", false);
                    if (w.SovereignDefaultCount > pe.Def) { CountNews("外国の債務不履行", false); Annal(Page.FiscalMoney, $"{powers[i].Name}が債務不履行"); }
                    if (famN && !pe.Fam) CountNews("外国の大凶作", false);
                }
                _prevEconState[id] = (depN, w.OnGoldStandard, w.SovereignDefaultCount, famN);
            }
            _prevPolities[id] = w.Polity;
        }

        // 自国の経済イベント（突入の瞬間＝エッジのみ）。自国＝距離0＝即時。
        string me = PlayerNationName;
        double dd = _player.GdpPcDrawdown.Value, heat = _player.FinancialHeat, harvest = _player.HarvestFactor;   // ★E2：1人あたりで統一（外国側・初期基準値と同じ物差し）
        bool depression = SelfPlayMatch.InDepression(_prevDepression, dd);   // ★ヒステリシス（2026-08-23）＝外国側と同じ2値
        if (depression && !_prevDepression) { CountNews("自国の恐慌", false); Annal(Page.Market, $"{me}が{SelfPlayMatch.DepressionWord(dd)}（下落{Fmt.Share(dd)}）"); }   // ★年代記の語も通知の分岐と一致させる
        bool famine = harvest < FamineHarvest;
        if (famine && !_prevFamine) CountNews("自国の大凶作", false);
        bool heatHot = heat > FinancialHeatHot;
        if (heatHot && !_prevHeatHot) CountNews("自国の信用の過熱", false);
        bool austerity = _player.AusterityIntensity > AusterityActive;
        if (austerity && !_prevAusterity) CountNews("自国の緊縮", false);
        else if (!austerity && _prevAusterity) CountNews("自国の緊縮", false);
        if (_player.CumulativeDevaluation > _prevDeval + 1) CountNews("自国の切下げ", false);

        _prevDepression = depression; _prevFamine = famine; _prevHeatHot = heatHot;
        _prevAusterity = austerity; _prevDeval = _player.CumulativeDevaluation;

        // === 自国の制度・政治の転機（プレイ判断に効く通知・変化した瞬間だけ）===
        void Notice(Page? page, string text, IBrush b) { CountNews("自国の転機", true); QueueNewsText(page, text, b, 0, 0, true); }
        if (_player.Suffrage != _pfSuf) Notice(Page.PoliticsLaw, $"参政権が「{JaEnumConverter.Ja(_player.Suffrage)}」になった", NewsBlue);
        if (_player.EducationLaw != _pfEdu) Notice(Page.PoliticsLaw, $"教育が「{JaEnumConverter.Ja(_player.EducationLaw)}」になった", NewsBlue);
        if (_player.Censorship != _pfCen) Notice(Page.PoliticsLaw, $"報道が「{JaEnumConverter.Ja(_player.Censorship)}」になった", NewsBlue);
        if (_player.LaborUnion != _pfUni) Notice(Page.PoliticsLaw, $"労働組合が「{JaEnumConverter.Ja(_player.LaborUnion)}」になった", NewsBlue);
        // 条約港の自然失効（案A・2026-08-16）：力の均衡が不平等条約を風化させた＝関税自主権の回復はプレイヤーに直接効く転機
        if (_player.WorkHours != _pfWh) Notice(Page.PoliticsLaw, $"労働時間が「{JaEnumConverter.Ja(_player.WorkHours)}」になった", NewsBlue);
        bool childNow = _player.ChildLaborLegal >= 0.5;
        if (childNow != _pfChild) Notice(Page.PoliticsLaw, childNow ? "児童労働が合法化された" : "児童労働が禁止された", NewsBlue);
        if (_player.WomenRights != _pfWomenRights) Notice(Page.PoliticsLaw, $"女性の権利が「{JaEnumConverter.Ja(_player.WomenRights)}」になった", NewsBlue);   // ★統合法（2026-08-10）：段の変わり目を残す（教育権の段は旧UIに通知が無かった＝統合で自然に埋まる）
        if (_player.CornLaws != _pfCorn) Notice(Page.PoliticsLaw, $"穀物法が「{JaEnumConverter.Ja(_player.CornLaws)}」になった", NewsBlue);
        if (_player.LandReform != _pfLand) Notice(Page.PoliticsLaw, $"土地改革が「{JaEnumConverter.Ja(_player.LandReform)}」になった", NewsBlue);
        if (_player.SerfEmancipation != _pfSerf) Notice(Page.PoliticsLaw, $"農奴解放が「{JaEnumConverter.Ja(_player.SerfEmancipation)}」になった", NewsBlue);
        // (1919) 年金の知らせは消した＝次の行の社会保障の段の知らせが同じ変化を知らせる（行数を保つ注）
        if (_player.SocialSecurityLaw != _pfSS) Notice(Page.PoliticsLaw, $"社会保障が「{JaEnumConverter.Ja(_player.SocialSecurityLaw)}」になった", NewsBlue);   // 弧3-3（2026-07-24）：段階の変わり目をニュースに残す
        // 参政権の範囲2法（2026-08-16）：施行通知。点火2026-09-06
        if (_player.ColonialSuffrage != _pfColSuf) Notice(Page.PoliticsLaw, $"植民地参政権が「{JaEnumConverter.Ja(_player.ColonialSuffrage)}」になった", NewsBlue);
        if (_player.MigrantNativeSuffrage != _pfMigSuf) Notice(Page.PoliticsLaw, _player.MigrantNativeSuffrage == MigrantNativeSuffrageLaw.Granted ? "移民原住民参政権が施行された" : "移民原住民参政権が廃止された", NewsBlue);
        if (_player.GoverningParty != _pfParty) Notice(Page.Rights, $"選挙で{GoverningName()}が与党になった", NewsBlue);
        if (_player.OnGoldStandard != _pfGold) Notice(Page.FiscalMoney, _player.OnGoldStandard ? "金本位制に加入した" : "兌換を停止し、金本位制から離脱した", NewsGold);
        if (_player.SovereignDefaultCount > _pfDefault) { CountNews("自国の債務不履行", false); Annal(Page.FiscalMoney, $"{me}が債務不履行"); }
        bool epiNow = _player.EpidemicActiveYears > 0;
        if (epiNow != _pfEpidemic) CountNews("自国の疫病", false);
        // 接15（監査2026-07-11・2026-07-25）：治安崩壊のエッジ通知（従来は観測量が毎月更新されるのにプレイヤーに不可視だった）
        bool orderLow = _player.PublicOrder < 0.5;
        // ⚠★指標名は**UIと通知で完全に一致させる**（2026-08-02・作者指示「治安と秩序など」）。
        //   同じ量を2つの名前で呼ぶと、プレイヤーは別々の量だと思う。ヘッダーの指標名（治安）が正。
        if (orderLow != _pfOrderLow) CountNews("自国の治安", false);
        var rankNow = _sim.Diplomacy.RankOf(_player.SelfPower!);
        if (rankNow != _pfRank) Notice(Page.DiplomacyWar, $"国家ランクが{RankJa(rankNow)}になった", NewsGold);
        DetectLawOpenings((_, _, _) => CountNews("法の段の開放", false));   // 基準を取り直す前に差分を取る
        SnapshotTurningPoints();
        // 終局年代記（#129）：全国の開戦/終戦のエッジ（Id対キー＝国数変動に強い）。ニュース網とは独立の事実記録
        var warNow = new System.Collections.Generic.Dictionary<(long, long), string>();
        foreach (var war in _sim.Diplomacy.Wars)
        {
            if (war.CivilWarParent is not null) continue;   // B61：内戦は上の内戦の始まりと決着の行が持つ＝開戦と講和の行を重ねない
            var k = war.A.Id < war.B.Id ? (war.A.Id, war.B.Id) : (war.B.Id, war.A.Id);
            warNow[k] = $"{war.A.Name}と{war.B.Name}";
            if (_prevWars != null && !_prevWars.ContainsKey(k)) Annal(Page.DiplomacyWar, $"{warNow[k]}が開戦");
        }
        if (_prevWars != null)
            foreach (var kv in _prevWars)
                if (!warNow.ContainsKey(kv.Key)) Annal(Page.DiplomacyWar, $"{kv.Value}が講和");
        _prevWars = warNow;
        DetectDiplomacyPopups();   // #106：緊張ポップアップ／開戦の最後通牒（四半期）
    }

    /// <summary>年表の種類ごとの件数（残した・消した）。撮影が 1800 年まで回した後の件数を読む。</summary>
    internal readonly Dictionary<string, (int Kept, int Dropped)> NewsKindTally = new();
    private static System.Collections.Generic.HashSet<long> CivilWarKeysOf(Diplomacy dip)
    {
        var keys = new System.Collections.Generic.HashSet<long>();
        foreach (var war in dip.Wars)
            if (war.CivilWarParent is { } cwp) { var reb = war.A == cwp ? war.B : war.A; keys.Add(((long)cwp.Id << 32) | (uint)reb.Id); }   // 本文の内戦の検出と同じ鍵
        return keys;
    }

    private void CountNews(string kind, bool kept)
    {
        NewsKindTally.TryGetValue(kind, out var t);
        NewsKindTally[kind] = kept ? (t.Kept + 1, t.Dropped) : (t.Kept, t.Dropped + 1);
    }

    private string PlayerNationName => _player.SelfPower?.Name ?? _player.Region.Name;
    private string EventDate() => DateAt(_simDays);
    private static string DateAt(double day) { int t = Math.Max(0, (int)day); return $"{Calendar.StartYear + t / Calendar.DaysPerYear:D4}/{t % Calendar.DaysPerYear / Calendar.DaysPerMonth + 1:D2}/{t % Calendar.DaysPerMonth + 1:D2}"; }   // 任意の経過日→表示暦（開戦日の導出）
    // 講和結果のログ文字列照合（PeaceResultFromLog）は廃止＝包含国名（ローマ⊂神聖ローマ等）で誤爆するため、
    // エンジンの終戦記録 Diplomacy.EndedWars（終戦月の最終値つき）を一次ソースにした（レビュー2026-07-19）。

    // 報せを配達キューへ。自国(isPlayer)＝即時。他国＝首都間の大圏距離×年代のラグだけ遅れて届く（電信普及でラグ縮小、1870年で実質0）。
    // 文言（助言なし）は alerts.csv。日付は「届いた日」（遅れの表記は付けない）。
    private void QueueNews(string id, string nation, double srcLat, double srcLon, bool isPlayer, params object[] args)
    {
        var e = AlertCatalog.Make(id, args);
        DispatchNews(e.Page, AlertCatalog.WholeSentence(id) ? e.Text : $"{nation}で、{e.Text}", e.Color, srcLat, srcLon, isPlayer);
    }

    // 任意文面の報せを距離ラグ付きで配達キューへ（外交ログ用。QueueNews と同じ伝播則＝電信普及で短縮・1870で実質0）。
    private void QueueNewsText(Page? page, string body, IBrush color, double srcLat, double srcLon, bool isPlayer)
        => DispatchNews(page, body, color, srcLat, srcLon, isPlayer);

    private void DispatchNews(Page? page, string body, IBrush color, double srcLat, double srcLon, bool isPlayer)
    {
        double delay = NewsDelay(srcLat, srcLon, isPlayer);
        if (delay < 1) DeliverNews(page, body, color, _simDays, isPlayer);                                   // ほぼ即時
        else _pending.Add(new PendingNews(_simDays + delay, _simDays, page, body, color, isPlayer));         // 距離分だけ遅れて到着
    }

    /// <summary>報せが届くまでの日数＝自国の首都から発生地までの距離だけ（自国の報せは 0）。</summary>
    private double NewsDelay(double srcLat, double srcLon, bool mine)
        => mine ? 0 : Geo.DistanceKm(_player.Latitude, _player.Longitude, srcLat, srcLon) * NewsDelayPerKm;

    /// <summary>本文から引く報せの当事者と発生地。発生地＝本文で最初に名前が出る国（無ければ Found は偽で自国の首都）。
    /// 自国が当事者（本文に自国名）なら距離の遅れなし＝宣戦布告される・属国化される等の重大事を見逃さない。国名の出ない行は自国の出来事にしない（V14）。</summary>
    private (bool Mine, bool Found, double Lat, double Lon) NewsOrigin(string body)
    {
        if (MentionsName(body, Me.Name)) return (true, true, _player.Latitude, _player.Longitude);
        Power? src = null; int best = int.MaxValue;
        foreach (var p in _sim.Diplomacy.Powers)
        {
            int ix = body.IndexOf(p.Name, StringComparison.Ordinal);
            if (ix < 0 && p.BaseName != p.Name) ix = body.IndexOf(p.BaseName, StringComparison.Ordinal);   // 変名直前に書かれたログ行は旧名のまま＝旧名でも解決
            if (ix >= 0 && ix < best) { best = ix; src = p; }
        }
        if (src?.Nation is { } sw) return (false, true, sw.Latitude, sw.Longitude);
        if (src is not null && src.ColonyList.Count > 0) return (false, true, src.ColonyList[0].Latitude, src.ColonyList[0].Longitude);
        return (false, false, _player.Latitude, _player.Longitude);
    }

    /// <summary>自国が絡む開戦の報せか（赤で強調する）。</summary>
    private static bool OwnWarNews(string body, bool mine) => mine && (body.Contains("開戦") || body.Contains("宣戦"));

    /// <summary>届く前の報せを今の国の基準（自国の印・遅れ・色）で付け直す。発生地を引けない報せはそのまま。</summary>
    private void RebasePending()
    {
        for (int k = 0; k < _pending.Count; k++)
        {
            var n = _pending[k];
            var (mine, found, lat, lon) = NewsOrigin(n.Body);
            if (found) _pending[k] = n with { Mine = mine, DeliveryDay = n.EventDay + NewsDelay(lat, lon, mine), Color = OwnWarNews(n.Body, mine) ? NewsRed : n.Color };
        }
    }

    // 到着日を過ぎた報せを配達（毎tick・日次判定）。
    // ★同じ日にまとめて届く分の並び（2026-08-10・作者「月が逆走している気がする」）：出来事パネル全体は新しい順なのに、
    //   **1回の配達の中だけが古い順**に並んでいた。原因＝待ち行列を末尾から（新しいものから）走査して配達し、
    //   DeliverNews が毎回 Insert(0) するので、**最後に配られた最古の報せが一番上に来る**という反転。
    //   除去のための逆走査は正しいので、取り出した分を古い順へ戻してから配達する＝先頭に積み上がる順が新しい順になる。
    private void FlushPending()
    {
        List<PendingNews>? due = null;
        for (int k = _pending.Count - 1; k >= 0; k--)
            if (_pending[k].DeliveryDay <= _simDays)
            {
                (due ??= new()).Add(_pending[k]);
                _pending.RemoveAt(k);
            }
        if (due is null) return;
        due.Reverse();   // 逆走査で新しい順に溜まっている＝古い順へ戻す（_pending は発生順＝EventDay の昇順で積まれる）
        foreach (var n in due) DeliverNews(n.Page, n.Body, n.Color, n.EventDay, n.Mine);
    }

    // 配達：日付は「届いた日」。全件リストへ積み、フィルタ（世界⇄自国のみ）に合う分だけ表示へ。
    private void DeliverNews(Page? page, string body, IBrush color, double eventDay, bool mine = true)
    {
        var row = new AlertRow(page, $"{EventDate()} {Fmt.Zen(body)}", color, mine, InvolvesGreatPower(body, mine)) { Flag = FirstNationFlag(body) };   // 経過の表記（nヶ月前）は付けない＝日付がある（B6）
        _allAlerts.Insert(0, row);
        while (_allAlerts.Count > AlertsKept) _allAlerts.RemoveAt(_allAlerts.Count - 1);
        if (NewsPasses(mine, row.Great))
        {
            Alerts.Insert(0, row);
            while (Alerts.Count > AlertsShown) Alerts.RemoveAt(Alerts.Count - 1);
        }
    }
}
