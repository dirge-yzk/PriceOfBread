using System;
using System.Collections.Generic;
using Avalonia.Controls;
using PriceOfBread.App.Layout;

namespace PriceOfBread.App.Views;

/// <summary>画面の中央の背景＝地図か生産の 1 枚をそのまま映す箱（作者の指示 2026-11-11：背景は地図と生産の切り替えだけ・Tab で切り替える）。
/// 枠も見出しの行も持たない。中身は <see cref="LayoutModel.Background"/> が決める＝ここは映すだけ。ページの部品は種類ごとに 1 度だけ作って使い回す。
/// 外れたページは DataContext を外す（見えない部品が毎 tick の更新を受けない）。浮かぶ窓は <see cref="WindowLayer"/> がこの上に重ねる。</summary>
public sealed class PageHost : Border
{
    private LayoutModel? _layout;
    private Func<Slot, Control>? _factory;

    /// <summary>年表の帯の高さ（GameView.axaml の帯が読む唯一の値）と、帯の下の余白・帯の上の隙間。</summary>
    public const double ChronicleHeight = 152, ChronicleBottomGap = 12, ChronicleTopGap = 4;

    public Slot? Current { get; private set; }
    public Control? Page { get; private set; }

    /// <summary>配置とページの作り手をつなぐ。</summary>
    public void Attach(LayoutModel layout, Func<Slot, Control> factory)
    {
        if (_layout is not null) _layout.Changed -= Apply;
        _layout = layout; _factory = factory;
        layout.Changed += Apply;
        Apply();
    }

    public void Detach()
    {
        if (_layout is not null) _layout.Changed -= Apply;
        _layout = null;
        SetContent(null, null);
    }

    /// <summary>いま載っているページの部品（撮影の検査用・背景は枠番号 0）。</summary>
    public IEnumerable<(int Pane, Slot Slot, Control Page)> Mounted()
    {
        if (Current is { } s && Page is { } p && IsVisible) yield return (0, s, p);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (Page is { } page) page.DataContext = DataContext;
    }

    private void Apply()
    {
        if (_layout is null || _factory is null) return;
        var want = _layout.Background;
        // 地図でない背景（生産）は年表の帯の上で止める（外部の画面レビュー 2026-12-16「年表が供給の網と右の表の下部に重なり、比較中の行が隠れる」）。
        // 地図は帯の下まで敷いたまま（帯の後ろも地図）。浮かぶ窓は帯に重なってよい（作者の指示 2026-11-23）＝窓の層は触らない。
        double reserve = want != Slot.Map && _layout.ChronicleOpen ? ChronicleHeight + ChronicleBottomGap + ChronicleTopGap : 0;
        if (Padding.Bottom != reserve) Padding = new Avalonia.Thickness(0, 0, 0, reserve);
        if (Current == want) return;
        SetContent(null, null);   // 外れる物を先に外してから載せる（同じ部品が 2 か所の親に付く瞬間を作らない）
        var page = _factory(want);
        page.DataContext = DataContext;
        SetContent(want, page);
    }

    private void SetContent(Slot? slot, Control? page)
    {
        if (Page is { } old) { old.DataContext = null; Child = null; }
        Current = slot; Page = page;
        if (page is not null) Child = page;
    }
}
