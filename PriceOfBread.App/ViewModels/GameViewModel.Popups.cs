// GameViewModel.Popups.cs ＝ ポップアップ群（1934拡張#106）＝緊張・開戦/終戦・国内危機・参戦要請・議会解散。
// ★2026-08-10のUI分割：GameViewModel.cs から**メンバーを移しただけ**（ロジック・順序とも不変）。
//   同じ partial class GameViewModel の一部＝どのファイルからでも全メンバーに触れる。
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    // ★2026-08-24作者指示：**選択肢を押しても時間は再開しない**（プレイヤーが自分で再開する）＝閉じても止まったまま。
    //   モーダル中は時間を動かすこともできない（TogglePause がここを見る／キー入力も GameView 側で無視）。
    //   ⚠2026-08-16の「開く直前の状態へ戻す」復帰は撤去＝選択の直後に世界が走り出さない（結果を読む時間を奪わない）。
    // ★2026-08-24作者指示「選挙含め全てのポップアップは時間停止に」＝確認モーダル・Escメニュー・終局もこの1本に載せる。
    //   ⚠ここに載せ忘れた画面があると、別のポップアップが閉じた瞬間に**開いたままの画面の裏で時間が動き出す**（旧＝確認モーダルが外にいた）。
    internal bool AnyPopupOpen => TensionPopupOpen || WarPopupOpen || WarEndPopupOpen || FactionCrisisOpen || ElectionPopupOpen || CallToArmsOpen
                              || ConfirmOpen || MenuOpen || EndingOpen || SideChoiceOpen || LawOpenPopupOpen;

    // ★内戦の陣営選択（P8・作者裁定2026-09-06「プレイヤー側UIはやる」）：自国から反乱国家（内戦タグの戦争の相手）が立ったとき、
    //   政府側に残るか反乱側で続けるかを選ぶ。乗り換え＝MainWindowViewModel.SwitchPlayer（旧国は効用AIへ・新国は操作者へ）。
    [ObservableProperty] private bool _sideChoiceOpen;
    [ObservableProperty] private string _sideChoiceBody = "";
    private long _sideChoiceRebelId = -1;   // 答えを待つ反乱国の Power の Id（−1＝待ちなし・国の並びの番号は国が消えるとずれるので持たない）
    partial void OnSideChoiceOpenChanged(bool value) { if (value) PopupPause(); else { _sideChoiceRebelId = -1; PopupResume(); } }
    /// <summary>陣営を選ぶ内戦（待っている反乱国と自国との戦争）。終わっていれば null。</summary>
    private War? SideChoiceWar() => _sim.Diplomacy.Wars.Find(w => w.CivilWarParent == Me && (w.A == Me ? w.B : w.A).Id == _sideChoiceRebelId);
    [RelayCommand] private void SideChoiceStay() { SideChoiceOpen = false; }
    [RelayCommand]
    private void SideChoiceSwitch()
    {
        int to = SideChoiceWar() is { } w ? _sim.Nations.FindIndex(n => n.World.SelfPower == (w.A == Me ? w.B : w.A)) : -1;
        SideChoiceOpen = false;
        if (to >= 0) OnSwitchPlayer?.Invoke(to);
    }
    private void PopupPause() => Playing = false;
    /// <summary>問いと報せの窓を閉じた時の受け皿（時間は再開しない・2026-08-24）。他の窓が無ければ、まだ出していない待ちを続けて出す（同じ四半期に重なった窓が抜けない）。
    /// 答えは閉じる前に世界へ反映される＝同じ待ちは二度出ない。利用者が自分で開く物（メニュー・確認）はここを通らない。</summary>
    private void PopupResume() { if (!AnyPopupOpen) DetectDiplomacyPopups(); }
    // === 1934拡張 #106：外交・戦争ポップアップ（緊張が高まると自動で出す／開戦の最後通牒＋総動員／終戦報告） ===
    [ObservableProperty] private bool _tensionPopupOpen;
    partial void OnTensionPopupOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }   // 表示中は時間停止（開いた瞬間の兵力/緊張のまま）
    [ObservableProperty] private string _tensionPopupTitle = "";
    [ObservableProperty] private string _tensionPopupWhy = "";   // 緊張が高まった理由（内訳・寄与の大きい順。作者FB①・2026-08-10）
    [ObservableProperty] private string _tensionPopupBody = "";
    private Power? _tensionPopupFoe;
    private readonly System.Collections.Generic.HashSet<long> _tensionPrompted = new();   // プロンプト済み（連発防止・緊張が十分下がると解除）

    [ObservableProperty] private bool _warPopupOpen;
    partial void OnWarPopupOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }
    [ObservableProperty] private string _warPopupBody = "";
    [ObservableProperty] private bool _warPopupMobilize;   // 開戦時に総動員するか（チェックボックス）

    [ObservableProperty] private bool _warEndPopupOpen;
    partial void OnWarEndPopupOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }
    [ObservableProperty] private string _warEndPopupBody = "";

    // 国内危機（2026-07-20・戦争ポップアップと同型）：組織運動が蜂起寸前になると通知を出す（時間停止・閉じるだけ＝要求は法の経路・作者裁定2026-09-11）。
    // ⚠段6（2026-09-08）：FactionCrisisSuppressNote（＝無血鎮圧の値段「必要○%／現在○%」）は撤去＝払う余剰戦力そのものが無くなった（死んだ表示）。
    [ObservableProperty] private bool _factionCrisisOpen;
    partial void OnFactionCrisisOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }
    [ObservableProperty] private string _factionCrisisBody = "";

    // ★E3（選挙doc §3-1/3-2・点火2026-08-17・四半期の公示時に出る）：
    // 総選挙の公示＝「どの思想に加担するか」1つだけの択（議題は情報＝個別に倒す対象ではない・§3-2a）。
    [ObservableProperty] private bool _electionPopupOpen;
    partial void OnElectionPopupOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }
    [ObservableProperty] private string _electionPopupTitle = "総選挙";   // ★2026-08-31：タイトル＝「yyyy年 総選挙」
    // ★E3''（確定形2026-08-17）：レバーの意味が「0..1の押す強さ」→**裁量余剰の何%を注ぐか**に変わった
    //   ＝軍事費・教育費と同じ物差しの上での配分（注いだ分だけ他が減る）。既定は控えめな2割。
    [ObservableProperty] private double _electionPushShare = 0.2;
    partial void OnElectionPushShareChanged(double value) { OnPropertyChanged(nameof(ElectionSpendText)); }
    /// <summary>スライダーの実効値＝注ぐ実額と効き（エンジンと同じ1本の式＝World.ElectionSpendOf/ElectionPushEffectOf を読む）。</summary>
    public string ElectionSpendText => $"{Fmt.Share(ElectionPushShare)}　資金 {Fmt.Money(_player.ElectionSpendOf(ElectionPushShare))}　効き {Fmt.Share(_player.ElectionPushEffectOf(ElectionPushShare))}";
    public System.Collections.ObjectModel.ObservableCollection<ElectionAgendaVm> ElectionAgendas { get; } = [];
    public sealed record ElectionAgendaVm(int Ideology, string Label);
    [RelayCommand] private void ElectionBack(ElectionAgendaVm a) { _player.ResolveElection(a.Ideology, ElectionPushShare); ElectionPopupOpen = false; Refresh(); }
    [RelayCommand] private void ElectionAbstain() { _player.ResolveElection(-1, 0); ElectionPopupOpen = false; Refresh(); }

    // 機能5-③（2026-07-28）：同盟からの参戦要請＝受ける／断る（断ると要請元との緊張＋AllyRefusalTension＝同盟破棄水準）。
    [ObservableProperty] private bool _callToArmsOpen;
    partial void OnCallToArmsOpenChanged(bool value) { if (value) PopupPause(); else PopupResume(); }
    [ObservableProperty] private string _callToArmsBody = "";
    [RelayCommand] private void CallToArmsAccept() { _sim.Diplomacy.ResolveCallToArms(Me, true, _player.Coef); CallToArmsOpen = false; Refresh(); }
    [RelayCommand] private void CallToArmsRefuse() { _sim.Diplomacy.ResolveCallToArms(Me, false, _player.Coef); CallToArmsOpen = false; Refresh(); }

    // 機能2-4（2026-07-28）：議会の解散＝任期途中の総選挙（プレイヤーの動詞。AI側の等価物＝不信任の繰り上げ選挙2-5）。
    // 次のParliament.Stepで選挙が走る（民意VoteSharesで新与党）。乱発防止＝不信任と同じ最短間隔。
    public bool CanDissolveParliament => _player.Polity is Polity.ConstitutionalMonarchy or Polity.Republic
        && _player.ParliamentEnabled && _player.QuartersSinceElection >= (int)_player.Coef.EarlyElectionMinQuarters;
    public string DissolveParliamentTip => $"前回選挙から {_player.QuartersSinceElection / (double)Calendar.QuartersPerYear:F1} 年";
    [RelayCommand]
    private void DissolveParliament()
    {
        if (!CanDissolveParliament) return;
        Parliament.Dissolve(_player);
        _sim.Diplomacy.Log.Add($"{_player.Year} {Me.Name}が議会を解散（総選挙へ）");
        OnPropertyChanged(nameof(CanDissolveParliament));
        Refresh();
    }

    /// <summary>総動員（戦争タブのチェック＝後から追加できる）。交戦中ONで戦時徴兵を levée en masse 水準へ＝非兵士POP(農民/都市労働者)を兵士へ大量変換（Military.cs）。代償は自然（労働喪失で経済悪化・兵増で戦死増）。</summary>
    public bool PlayerMobilized { get => _player.Mobilized; set { _player.Mobilized = value; OnPropertyChanged(); } }

    // === 新たに設定できる法（前提の門が初めて開いた法の段）：四半期ごとに 1 枚。時間は止まり、閉じても再開しない（他の窓と同じ）。世界には書かない。
    /// <summary>窓の 1 行（法の名・段の名・賛成と反対）。</summary>
    public sealed record LawOpenRow(string Key, string Name, string Stage, string Text);
    [ObservableProperty] private bool _lawOpenPopupOpen;
    partial void OnLawOpenPopupOpenChanged(bool value) { if (value) PopupPause(); else { _lawOpenPending.RemoveAll(d => LawOpenRows.Any(r => r.Key == d.Key)); PopupResume(); } }   // 待ちは閉じた時に下ろす（窓の間のセーブに載る）
    public System.Collections.ObjectModel.ObservableCollection<LawOpenRow> LawOpenRows { get; } = [];

    /// <summary>窓の中身を組んで開く（検出経路と撮影の口が共有）。賛否は次の段の賛成と反対（<see cref="PriceOfBread.SimCore.Display.LawStakes.Split"/>）。</summary>
    private void ShowLawOpenPopup(IReadOnlyList<PriceOfBread.SimCore.Display.LawDef> laws)
    {
        LawOpenRows.Clear();
        foreach (var d in laws)
        {
            var (_, text, _) = StakeView(PriceOfBread.SimCore.Display.LawStakes.Split(_player, d, true));
            LawOpenRows.Add(new LawOpenRow(d.Key, d.Name, d.StageName(d.Current(_player) + 1), text));
        }
        LawOpenPopupOpen = true;
    }

    /// <summary>窓の釦「法の表へ」：閉じて政治と法のページを開き、束の先頭の法を選ぶ。</summary>
    [RelayCommand]
    private void LawOpenGo()
    {
        string? first = LawOpenRows.Count > 0 ? LawOpenRows[0].Key : null;
        LawOpenPopupOpen = false;
        Layout.Open(PriceOfBread.App.Layout.Slot.PoliticsLaw);
        if (first is not null) SelectLaw(first);
    }

    [RelayCommand] private void LawOpenClose() => LawOpenPopupOpen = false;

    /// <summary>uishot（無人撮影）専用フック：今の盤面で次の段が前提の門を越えている法を最大 3 本選び、検出と同じ組み立てで窓を開く。開けたら true。</summary>
    public bool OpenLawOpenPopupForCapture()
    {
        var picks = PriceOfBread.SimCore.Display.LawCatalog.All
            .Where(d => d.Slot != PriceOfBread.SimCore.Display.LawSlot.NoRow && d.IsVisible(_player) && PriceOfBread.SimCore.Display.StageGate.NextOpen(_player, d))
            .Take(3).ToList();
        if (picks.Count == 0) return false;
        ShowLawOpenPopup(picks);
        return true;
    }

    // 待ちと緊張から次に出す窓を 1 つだけ開く。呼び手＝四半期の末（DetectEvents）・窓を閉じた時（PopupResume）・ロードと付け直しの直後。プレイヤー経路のみ＝AI/自己対戦は従来どおり。
    private void DetectDiplomacyPopups()
    {
        if (AnyPopupOpen) return;   // 重ねない＝閉じた時に PopupResume がもう一度呼ぶ
        var dip = _sim.Diplomacy; var me = Me;
        // ① 最後通牒：プレイヤーが絡む緊張戦が成立寸前（PendingWar）＝要求を受け入れる／開戦を選ぶ
        if (me.PendingWar is { } foe)
        {
            var o = dip.WarOutlook(me, foe, _player.Coef);
            string win = o.WinShare >= 0.6 ? "優勢" : o.WinShare <= 0.4 ? "劣勢" : "拮抗";
            // ★実兵数表示（2026-08-08）：陸海空は**人員の配分**（海軍＝維持費比の乗員・空軍＝航空装備で立つ要員）。
            //   質の差は数に混ぜず勝勢%が担う＝「大軍だが勝勢は低い」（技術劣位・低即応）がそのまま読める。
            double myU = TroopUnits(me), enU = TroopUnits(foe);
            double myAirFill = me.Military > 1e-9 ? o.MyAir / me.Military : 0;
            double enAirFill = foe.Military > 1e-9 ? o.EnAir / foe.Military : 0;
            // ★2026-09-07 作者指示「要求が出ていないので表示」：争点＝緊張の内訳の最大項（Diplomacy.TensionBreakdown＝エンジンと同じ1本）。
            //   受諾の代価も実値で出す＝緊張の下げ先（ConcedeTensionTarget）。(2174) 正統性の傷（名簿 86）は消した。
            string issue = ""; double topV = 0;
            foreach (var (reason, value) in dip.TensionBreakdown(me, foe)) if (value > topV) { topV = value; issue = Diplomacy.TensionReasonJa(reason); }
            double tNow = dip.Tension(me, foe), tTo = _player.Coef.ConcedeTensionTarget;
            WarPopupBody = $"{Lbl(foe)}との緊張が限界に達した。\n"
                + (issue.Length > 0 ? $"争点：{issue} {topV:F0}/緊張 {tNow:F0}\n\n" : "\n")
                + $"自軍　陸軍 {Fmt.Men(myU * (1 - me.NavalShare.Value))}/海軍 {Fmt.Men(myU * me.NavalShare.Value)}/空軍 {Fmt.Men(myU * myAirFill)}\n"
                + $"{Lbl(foe)}　陸軍 {Fmt.Men(enU * (1 - foe.NavalShare.Value))}/海軍 {Fmt.Men(enU * foe.NavalShare.Value)}/空軍 {Fmt.Men(enU * enAirFill)}\n\n"
                + $"戦況予測：勝勢 {Fmt.Share(o.WinShare)}　{win}\n"
                + $"要求を受け入れる：緊張 {tNow:F0}→{tTo:F0}";
            WarPopupMobilize = WarPopupMobilizeInitial(_player.Mobilized, _player.AtWarNow);
            WarPopupOpen = true;
            return;   // 最後通牒が最優先
        }
        // ①' 機能5-③（2026-07-28）：同盟からの参戦要請（PendingCallsToArms の先頭から 1 件ずつ）＝受ける／断る（最後通牒の次点）
        if (me.PendingCallsToArms is [var call, ..])
        {
            double refuse = _player.Coef.AllyRefusalTension;
            CallToArmsBody = $"{Lbl(call.Caller)} が同盟に基づき {Lbl(call.Enemy)} への参戦を求めている。\n\n"
                + $"自軍 {Troops(me)}　{Lbl(call.Enemy)} {Troops(call.Enemy)}\n"
                + $"断る場合：{Lbl(call.Caller)}との緊張 +{refuse:F0}（同盟破棄の水準）";
            CallToArmsOpen = true;
            return;
        }
        // ①'' 内戦の陣営選択：自国から立った反乱国との内戦が続いている間だけ（前の政府への問い＝上の 2 つに答えてから）
        if (SideChoiceWar() is { } sw)
        {
            string rebel = (sw.A == me ? sw.B : sw.A).Name;
            SideChoiceBody = $"{rebel}が{me.Name}に対して立った（{(sw.CivilWarSecession ? "分離独立" : "内戦")}）\n政府側に残るか、{rebel}で続けるか";
            SideChoiceOpen = true;
            return;
        }
        // ②' 国内危機：組織運動が蜂起寸前（PendingFactionCrisis）＝**通知**（戦争ポップアップと同型・閉じるだけ）。
        // ★要求は法の経路（作者裁定2026-09-11「モーダルはあくまで通知用」・同日点火）：受諾のボタンも軍を差し向けるボタンも無い＝受諾は法律タブで同じ法の目標を置く
        //   （AI の Parliament.TargetCrisisDemands と同じ p.X・同じ GateInfo）・蜂起はエンジンが「要求した法が動いたか」で決める（Politics.CrisisThroughLawPath）。
        //   同じ運動の札が立っている間は一度だけ出す（閉じても札は残る＝危機が立っている限りエンジンが持ち、立たなくなれば自分で下ろす）。
        if (_player.PendingFactionCrisis is null) _crisisShown = null;
        if (_player.PendingFactionCrisis is { } fc && !ReferenceEquals(fc, _crisisShown))
        {
            _crisisShown = fc;
            FactionCrisisBody = $"{Factions.DisplayName(fc)} が蜂起の構えを見せている。\n\n"
                + $"規模 {Fmt.PopFmt(fc.Size)}　闘争度 {Fmt.Share(fc.AvgMilitancy)}\n"
                + $"要求：{_player.PendingFactionCrisisDemands}";
            FactionCrisisOpen = true;
            return;
        }
        // ②'' ★E3：総選挙の公示（PendingElection）＝どの思想に加担するか
        if (_player.PendingElection is { } pe)
        {
            ElectionAgendas.Clear();
            for (int k = 0; k < pe.AgendaIdeologies.Length; k++)
                ElectionAgendas.Add(new ElectionAgendaVm(pe.AgendaIdeologies[k], pe.AgendaLabels[k]));
            // ★E3''：レバーは「裁量余剰の何%を注ぐか」＝原資の実額を出す（データのみ）。半減点＝効きが半分になる投入額。
            ElectionPopupTitle = $"{_player.Year}年 総選挙";   // ★2026-08-31作者指示：説明行（公示・開票まで・裁量余剰・半減点）は全て撤去＝タイトルと択と金額だけ
            OnPropertyChanged(nameof(ElectionSpendText));   // 原資は四半期ごとに動く＝開いた時点の実効値を出す
            ElectionPopupOpen = true;
            return;
        }
        // ②''' 新たに設定できる法（四半期ごとに 1 枚へ束ねる・観戦では出さない）。
        if (_lawOpenPending.Count > 0 && !Spectating)
        {
            ShowLawOpenPopup(_lawOpenPending);
            return;
        }
        // ② 緊張ポップアップ：同ランク列強と緊張が高まった（閾値超え・未プロンプト・非交戦）
        foreach (var pow in dip.Powers)
        {
            if (pow == me || pow.Nation is null) continue;
            double t = dip.Tension(me, pow);
            // ⚠再通知の解除は**発火閾値を基準に**する（2026-08-02）。旧は ConcedeTensionTarget(110) 基準だったので、
            //   発火閾値を70へ下げた途端「発火した瞬間にもう解除条件を満たしている」＝毎四半期出続ける罠になる。
            if (t < _player.Coef.TensionPopupThreshold - TensionRepromptDrop) _tensionPrompted.Remove(pow.Id);
            if (!TensionAsks(me, pow) || !_tensionPrompted.Add(pow.Id)) continue;
            BuildTensionPopup(me, pow, t);
            TensionPopupOpen = true;
            break;
        }
    }

    /// <summary>緊張の窓の対象か＝同じ格（緊張の増減操作の対象・AI と**同じ束** Diplomacy.Bracket）で、交戦しておらず、緊張が窓の線以上。</summary>
    private bool TensionAsks(Power me, Power pow)
        => pow != me && pow.Nation is not null && _sim.Diplomacy.Tension(me, pow) >= _player.Coef.TensionPopupThreshold
           && _sim.Diplomacy.Bracket(pow, _player.Coef) == _sim.Diplomacy.Bracket(me, _player.Coef) && !_sim.Diplomacy.IsAtWar(me, pow);

    /// <summary>ロードの時点で窓の線を超えている相手を〈もう出した〉へ入れる（答えた緊張の窓をロードのたびに出し直さない・セーブの形は足さない）。</summary>
    private void SeedTensionPrompted()
    {
        foreach (var pow in _sim.Diplomacy.Powers) if (TensionAsks(Me, pow)) _tensionPrompted.Add(pow.Id);
    }

    /// <summary>割合（0〜1）を整数のパーセントへ（Fmt.Share の 0.5% 以上の丸めと同じ向き）。</summary>
    private static int WholePercent(double share) => (int)System.Math.Round(share * 100.0, System.MidpointRounding.AwayFromZero);

    // 緊張ポップアップの中身（検出経路と撮影フックが共有＝二実装にしない）。時間停止中＝開いた瞬間の構成で固定。
    private void BuildTensionPopup(Power me, Power pow, double t)
    {
        var dip = _sim.Diplomacy;
        _tensionPopupFoe = pow;
        // ★2026-08-02：見出しに%を入れ、本文の同じ文言は消した（作者指摘「メインテキストとヘッダーで同じことを言っている」）
        TensionPopupTitle = $"{Lbl(pow)}との緊張 {Fmt.Share(TensionPctUncapped(t))}";   // 題は 100%（開戦の閾値）で切らない値＝内訳の和と合わせる（B54）
        // ★緊張が高まった理由（作者FB①・2026-08-10）：エンジンの内訳台帳（合計＝現在の緊張）を寄与の大きい順に。
        //   単位は見出しの緊張%と同じ物差し（TensionPct＝開戦閾値で割る）。上位4件まで＝主因だけを出す。
        // ⚠表示名は多対一（アヘン交易・植民地の競合＝どちらも「経済摩擦」）なので**名前で束ねてから**並べる。
        //   束ねは表示だけ＝台帳（enum別）は無傷、合計も不変（同じ値を足し合わせるだけ）。
        var merged = new List<(string Name, double Value)>();
        foreach (var (reason, v) in dip.TensionBreakdown(me, pow))   // 既に降順＝最初に現れた順＝束ねた行の並びも安定
        {
            string name = Diplomacy.TensionReasonJa(reason);
            int at = merged.FindIndex(x => x.Name == name);
            if (at >= 0) merged[at] = (name, merged[at].Value + v);
            else merged.Add((name, v));
        }
        // 内訳の和が題と合うように：寄与の大きい順に上位 4 件・負の寄与（緊張を下げる物）は「緩和」の 1 行。「その他」＝題−画面に出した行の和（丸めた整数のパーセントで差を取る＝画面の上で和が必ず題に合う・V6）
        var why = new List<string>();
        double easeSum = 0; int shown = 0;
        foreach (var (name, v) in merged.OrderByDescending(x => x.Value))
        {
            if (v < 0) easeSum += v;
            else if (why.Count < 4 && TensionPctUncapped(v) >= 0.005) { int p = WholePercent(TensionPctUncapped(v)); why.Add($"{name} +{p}%"); shown += p; }   // 降順＝0%に丸まる寄与以降はその他へ
        }
        int easePct = easeSum < 0 ? WholePercent(TensionPctUncapped(-easeSum)) : 0;
        int otherPct = WholePercent(TensionPctUncapped(t)) - shown + easePct;
        if (otherPct != 0) why.Add($"その他 {PriceOfBread.SimCore.Display.DisplayFormat.SignedPercent(otherPct / 100.0)}");
        if (easePct > 0) why.Add($"緩和 {PriceOfBread.SimCore.Display.DisplayFormat.Minus}{easePct}%");
        TensionPopupWhy = string.Join("\n", why);
        // 機能5-①-1（2026-07-28）：相手・自国の同盟関係と参戦見込み（表示のみ＝計算へは加算しない。閾値式はエンジンと単一ソース）
        double jtFoe = dip.AllyJoinThreshold(me, _player.Coef);    // 相手の同盟国が自国相手に参戦する閾値
        double jtMe = dip.AllyJoinThreshold(pow, _player.Coef);    // 自国の同盟国が相手に参戦する閾値
        var foeAl = dip.AlliesOf(pow).ToList();
        var myAl = dip.AlliesOf(me).ToList();
        // ★戦力は「自国＋同盟の合計」を先に出し、その内訳を次の行に置く（作者指摘「戦力比較しづらい」）
        string myList = string.Join("\n　", myAl.Select(x => $"{Lbl(x)} {Troops(x)}（参戦 {Fmt.Share(System.Math.Clamp(dip.Tension(x, pow) / jtMe, 0, 1))}）"));
        string foeList = string.Join("\n　", foeAl.Select(x => $"{Lbl(x)} {Troops(x)}（参戦 {Fmt.Share(System.Math.Clamp(dip.Tension(x, me) / jtFoe, 0, 1))}）"));
        TensionPopupBody = $"{Lbl(me)} {Troops(me)}　+ 同盟 {Fmt.Men(myAl.Sum(TroopUnits))}";
        if (myAl.Count > 0) TensionPopupBody += $"\n{Lbl(me)}の同盟：\n　{myList}";   // 同盟国は 1 国 1 行（括弧の中で折り返さない・V6）
        TensionPopupBody += $"\n\n{Lbl(pow)} {Troops(pow)}　+ 同盟 {Fmt.Men(foeAl.Sum(TroopUnits))}";
        if (foeAl.Count > 0) TensionPopupBody += $"\n{Lbl(pow)}の同盟：\n　{foeList}";
        BuildTensionActionTips(me, pow);   // 2つのボタンのホバー＝緊張量（(2174) 政治的帰結の3行は消した・項5・2026-07-27／作者FB②・2026-08-10）
        double ramp = dip.TensionRampRemaining(me, pow);   // 自国が押してまだ反映されていない緊張（回8-1＝待ちの撤去の後はデータだけを出す）
        TensionRampText = System.Math.Abs(ramp) >= 0.5 ? $"反映待ちの緊張 {(ramp > 0 ? "+" : "−")}{System.Math.Abs(ramp):F0}" : "";
    }

    /// <summary>uishot（無人撮影）専用フック：最も緊張の高い同ランク国で緊張モーダルを実際に組んで開く。
    /// 検出経路と同じ <see cref="BuildTensionPopup"/> を通す＝撮れる画面は本番と同一。開けたら true。</summary>
    public bool OpenTensionPopupForCapture()
    {
        var dip = _sim.Diplomacy; var me = Me;
        Power? best = null; double bestT = 0;
        foreach (var pow in dip.Powers)
        {
            if (pow == me || pow.Nation is null || dip.IsAtWar(me, pow)) continue;
            double t = dip.Tension(me, pow);
            if (t > bestT) { bestT = t; best = pow; }
        }
        if (best is null || bestT <= 0) return false;
        BuildTensionPopup(me, best, bestT);
        TensionPopupOpen = true;
        return true;
    }

    [RelayCommand] private void TensionRaise() { if (_tensionPopupFoe is { } f) _sim.Diplomacy.RaiseTension(Me, f, _player.Coef); TensionPopupOpen = false; Refresh(); }
    [RelayCommand] private void TensionEase() { if (_tensionPopupFoe is { } f) _sim.Diplomacy.EaseTension(Me, f, _player.Coef); TensionPopupOpen = false; Refresh(); }
    [RelayCommand] private void TensionIgnore() => TensionPopupOpen = false;   // ✕/Esc＝何もせず閉じる（静観ボタンは廃止・項5）

    // 挑発/緩和ボタンのホバー（項5・2026-07-27）＝緊張量（(2174) 政治的帰結の3行＝正統性への一回の加算の予告は名簿 322 と一緒に消した）。
    // ★作者裁定2026-08-10：3行は**ボタンに合わせたときだけ**出す（常時表示は取り止め）＝ボタンの見た目と配置は元のまま。
    //   ツールチップはポップアップ＝高さが変わってもモーダル本体のレイアウトは動かない。
    [ObservableProperty] private string _tensionProvokeTip = "";
    [ObservableProperty] private string _tensionEaseTip = "";
    // ★2026-09-28 回8-1：待ち（旧 TensionActionCooldown・18か月）の撤去＝ボタンは常に押せる。自国が押してまだ反映されていない緊張の量だけを出す。
    [ObservableProperty] private string _tensionRampText = "";
    private void BuildTensionActionTips(Power me, Power foe)
    {
        var c = _player.Coef;
        var (neighbors, spreadSum) = _sim.Diplomacy.PreviewProvocationSpread(me, foe, c);   // ★(474) 近隣への波及はエンジンの 1 本を読む（旧は距離の式を画面に書き写していた）
        TensionProvokeTip = $"緊張 +{c.ActionTensionStep:F0}（{c.TensionActionRampMonths}か月かけて）"
            + (neighbors > 0 ? $"　近隣 {neighbors}か国へ波及 計+{spreadSum:F0}" : "");
        TensionEaseTip = $"緊張 −{c.ActionTensionStep:F0}（{c.TensionActionRampMonths}か月かけて）";
    }

    // 要求を受け入れる＝屈服（緊張を下げて開戦を回避）。総動員には触れない（新たな戦争は始まらない＝進行中の別戦争の動員を巻き込まない・レビュー2026-07-20）。講和時は WarRows.Count==0 で自動解除。
    [RelayCommand] private void WarAccept() { _sim.Diplomacy.ResolvePendingWar(Me, false, _player.Coef); WarPopupOpen = false; Refresh(); }
    /// <summary>開戦の窓の総動員の印の初めの値。平時の窓では付けない（講和の後に旗が四半期の末まで残っても、新しい開戦が初めから総動員にならない）。別の戦争で交戦中に総動員している時だけ付いたまま（開戦を押すと <see cref="WarDeclareGo"/> が窓の印を書き戻す＝付けずに開くと今の戦争の総動員が外れる）。</summary>
    public static bool WarPopupMobilizeInitial(bool mobilized, bool atWar) => mobilized && atWar;
    // 開戦＝チェックしていれば総動員して開戦。
    [RelayCommand] private void WarDeclareGo() { _player.Mobilized = WarPopupMobilize; _sim.Diplomacy.ResolvePendingWar(Me, true, _player.Coef); WarPopupOpen = false; OnPropertyChanged(nameof(PlayerMobilized)); Refresh(); }

    [RelayCommand] private void WarEndAck() => WarEndPopupOpen = false;

    // 国内危機の通知（作者裁定2026-09-11「モーダルはあくまで通知用」）：閉じるだけ（世界には書かない）。
    //   受諾＝法律タブで同じ法の目標を置く＝AI（Parliament.TargetCrisisDemands）と同じ p.X・同じ GateInfo。蜂起はエンジンが翌四半期に「要求した法が動いたか」で決める。
    //   ⚠撤去の履歴：第4択「別の軸で譲歩する」（2026-09-03）・無血鎮圧（2026-09-08 段6）・「要求を受け入れる」「軍を差し向ける」（2026-09-11）＝AI と同じくボタンで決着する道は無い。
    [RelayCommand] private void FactionClose() { FactionCrisisOpen = false; }
    private FactionState? _crisisShown;   // 通知を出した運動（同じ札で二度出さない）

    /// <summary>(2193) 侵略の確かめ：自国の陸の余りの届く分（×投射）と相手の抵抗（軍＋住民を抑える兵）を兵数に直して並べる（門の閾値と説明の文は出さない）。</summary>
    private string InvadeLandLine(Power t)
    {
        var c = _player.Coef;
        return $"陸の余り {Fmt.Men(Me.LandSurplus * _sim.Diplomacy.Projection(Me, t, c) * c.SoldiersPerMilitary)}／相手の抵抗 {Fmt.Men(_sim.Diplomacy.Resistance(t, c) * c.SoldiersPerMilitary)}";
    }

    // P4 統一戦争（プレイヤーの動詞・AIと同条件＝RNGなし・無償）：確認モーダル経由。宣戦は四半期の外交の歩（AI と同じ 1 回）・取り消しは侵略の予定と同じ口（DiploInvade）
    [RelayCommand]
    private void DiploUnifWar(string? name)
    {
        if (FindPower(name) is not { } t) return;
        bool can = _player.CanUnificationWar(t, out string reason);
        ConfirmTitle = "宣戦布告（統一戦争）";
        ConfirmBody = $"{Lbl(t)}\n目標 {_player.UnificationRule?.NewName ?? ""}　必要州の保有国" + (can ? "" : $"\n不可：{Fmt.Zen(reason)}");
        ConfirmAcceptLabel = "宣戦布告";
        ConfirmCan = can;
        _confirmDo = () => _player.PlanInvade(t, unify: true);
        ConfirmOpen = true;
    }

    // 通商条約ボタン（DiploTreaty）は廃止（2026-09-07作者指示「通商条約は自動化したい」）＝締結は Diplomacy.TradeTreaties が四半期に自動で行い、
    //   プレイヤー国もAIと同じ掃引に入る（同盟の自動化と同じ型）。UIは状態（関税目標）だけを映す。締結の知らせは事件ログ。

    // ★2026-08-23作者裁定：植民地化と侵略の1本化＝確認モーダルも1つ。屈服の見込み（実効戦力/必要）と狙い先を同じ画面で読む。
    [RelayCommand]
    private void DiploInvade(string? name)
    {
        if (FindPower(name) is not { } t) return;
        if (Me.PendingInvade is { } plan && plan.Target == t) { _player.PlanInvade(t, plan.Interest, plan.Unify); Refresh(); return; }   // (2193) 置いた予定をもう一度押す＝取り消し
        bool can = _player.CanInvade(t, out string reason);
        double force = _sim.Diplomacy.ColonizeForce(Me, t, _player.Coef);
        double need = _sim.Diplomacy.SubmitLine(t, _player.Coef);   // 屈服線＝エンジンと同じ1本
        string outlook = force >= need ? "屈服の見込み" : "拒否=開戦の見込み";
        ConfirmTitle = "宣戦布告";
        var aimCol = _interestColony is { } ic && t.ColonyList.Contains(ic) ? ic : null;   // 02断線走査2026-07-28：狙い先が標的国の植民地なら講和の優先割譲へ
        ConfirmBody = $"{Lbl(t)}\n{InvadeLandLine(t)}\n実効戦力 {Fmt.Men(force * _player.Coef.SoldiersPerMilitary)}/必要 {Fmt.Men(need * _player.Coef.SoldiersPerMilitary)}　→ {outlook}"
                      + (aimCol is not null ? $"\n狙い先 {aimCol.Name}" : "")
                      + (can ? "" : $"\n不可：{Fmt.Zen(reason)}");
        ConfirmAcceptLabel = "宣戦布告";
        ConfirmCan = can;
        _confirmDo = () => _player.PlanInvade(t, aimCol);   // (2193) 四半期の外交の歩が AI と同じ 1 回だけ実行する
        ConfirmOpen = true;
    }
}
