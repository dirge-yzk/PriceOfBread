// GameViewModel.UiSave.cs ＝ セーブの追記ブロック（UiSaveBlock）と画面の状態の写し（(2219) M5・L3・L4）。書き読みの形そのものは UiSaveBlock（画面の型に依らない）。
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    private static int PageCode(Page? p) => p is null ? -1 : (int)p.Value;
    private static Page? PageOf(int code) => code < 0 ? null : (Page)code;
    private static uint ColorCode(IBrush b) => b is ISolidColorBrush s ? s.Color.ToUInt32() : 0xFF808080u;
    private static IBrush BrushOf(uint code) => new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromUInt32(code));   // (2304) 読み込んだ筆も変わらない筆（読み込んだスレッドと保存するスレッドが違っても色を読める）

    /// <summary>今の画面の状態をセーブの追記ブロックへ写す。</summary>
    private UiSaveBlock CaptureUiBlock()
    {
        var b = new UiSaveBlock { CostStamp = _warCostStamp, HistStartYear = _histStartYear, SideChoiceRebelId = _sideChoiceRebelId };
        foreach (var d in _lawOpenPending) b.LawOpenKeys.Add(d.Key);
        foreach (var (id, tr) in _warTracks)
            b.Tracks.Add(new UiSaveBlock.Track(id, tr.Won0, tr.Lost0, tr.StartDay, tr.LastScore, tr.LastMonths, tr.LastDeadSelf, tr.LastDeadEnemy, tr.LastCivDeadSelf, tr.LastCivDeadEnemy, tr.CostShare));
        foreach (var pw in PastWarRows) b.Pasts.Add(new UiSaveBlock.Past(pw.Key, pw.EndDay, pw.Title, pw.Detail));
        foreach (var a in _annals) b.Annals.Add(new UiSaveBlock.Annal(a.Date, PageCode(a.Page), a.Text));
        foreach (var a in _allAlerts) b.Alerts.Add(new UiSaveBlock.Alert(PageCode(a.Page), a.Text, ColorCode(a.Color), a.Mine, a.Great));
        foreach (var n in _pending) b.PendingNews.Add(new UiSaveBlock.Pending(n.DeliveryDay, n.EventDay, PageCode(n.Page), n.Body, ColorCode(n.Color), n.Mine));
        return b;
    }

    /// <summary>読み戻したブロックを画面の状態へ戻す（ロードの構築子が InitAfterSimReady の前に 1 回だけ呼ぶ＝最初の Refresh が既存の交戦を新しい敵として基準し直さない）。</summary>
    private void RestoreUiBlock(UiSaveBlock b)
    {
        _warCostStamp = b.CostStamp;
        _histStartYear = b.HistStartYear;
        foreach (var t in b.Tracks)
            _warTracks[t.Id] = new WarTrack
            {
                Won0 = t.Won0, Lost0 = t.Lost0, StartDay = t.StartDay, LastScore = t.LastScore, LastMonths = t.LastMonths,
                LastDeadSelf = t.DeadSelf, LastDeadEnemy = t.DeadEnemy,
                LastCivDeadSelf = t.CivSelf, LastCivDeadEnemy = t.CivEnemy, CostShare = t.Cost,
            };
        foreach (var p in b.Pasts) PastWarRows.Add(new PastWarRow { Key = p.Key, EndDay = p.EndDay, Title = p.Title, Detail = p.Detail });
        foreach (var a in b.Annals) _annals.Add(new AnnalRow(a.Date, PageOf(a.Page), a.Text));
        foreach (var a in b.Alerts)
            _allAlerts.Add(new AlertRow(PageOf(a.Page), a.Text, BrushOf(a.Color), a.Mine, a.Great) { Flag = FirstNationFlag(a.Text) });   // 国旗は本文から作り直す（日付の頭に国名は無い）
        foreach (var n in b.PendingNews) _pending.Add(new PendingNews(n.DeliveryDay, n.EventDay, PageOf(n.Page), n.Body, BrushOf(n.Color), n.Mine));
        _sideChoiceRebelId = b.SideChoiceRebelId;
        foreach (string key in b.LawOpenKeys)
            if (LawCatalog.All.FirstOrDefault(d => d.Key == key) is { } law) _lawOpenPending.Add(law);
        RebuildAlerts();
    }
}
