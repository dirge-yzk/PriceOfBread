using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using PriceOfBread.App.Layout;

namespace PriceOfBread.App.Views;

/// <summary>浮かぶ窓を重ねる層（作者の指示 2026-11-11）。背景（<see cref="PageHost"/>）と同じ場所に重ね、開いている窓ごとに 1 つの <see cref="FloatingWindow"/> を置く。
/// 層そのものは何も描かない・当たりも持たない（窓の無い所の押下・ホイールは下の背景＝地図へ通る）。
/// 窓の本数・順・位置は <see cref="LayoutModel"/> が決める＝ここは映すだけ。窓の部品は開いている間だけ生き、中のページの部品は種類ごとに 1 度だけ作って使い回す。</summary>
public sealed class WindowLayer : Canvas
{
    private LayoutModel? _layout;
    private Func<Slot, Control>? _factory;
    private readonly Dictionary<Slot, FloatingWindow> _windows = new();

    public WindowLayer() { ClipToBounds = true; }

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
        foreach (var w in _windows.Values) { w.SetPage(null); Children.Remove(w); }
        _windows.Clear();
    }

    /// <summary>開いている窓（重なりの順・撮影の検査用）。枠番号は背景が 0＝窓は 1 から。</summary>
    public IEnumerable<(int Pane, Slot Slot, Control Page, FloatingWindow Frame)> Mounted()
    {
        if (_layout is null) yield break;
        int i = 1;
        foreach (var s in _layout.OpenWindows)
            if (_windows.TryGetValue(s, out var w) && w.Page is { } p) yield return (i++, s, p, w);
    }

    public FloatingWindow? WindowOf(Slot slot) => _windows.TryGetValue(slot, out var w) ? w : null;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        foreach (var w in _windows.Values) w.Page?.SetCurrentValue(DataContextProperty, DataContext);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var r = base.ArrangeOverride(finalSize);
        Place(finalSize);   // 領域の大きさが変わったとき収め直す（Bounds は配置の後に入る＝最初の配置では 0 のまま・渡された大きさで置く）
        return r;
    }

    private void Apply()
    {
        if (_layout is null || _factory is null) return;
        var open = _layout.OpenWindows;
        // 閉じた窓を外す（中身のページは DataContext を外して離す）
        foreach (var slot in _windows.Keys.Where(k => !open.Contains(k)).ToList())
        {
            var w = _windows[slot];
            w.SetPage(null);
            Children.Remove(w);
            _windows.Remove(slot);
        }
        // 開いた窓を作る
        foreach (var slot in open)
            if (!_windows.ContainsKey(slot))
            {
                var w = new FloatingWindow(slot, SlotInfo.Name(slot), _layout);
                var page = _factory(slot);
                w.SetPage(page);
                page.DataContext = DataContext;
                _windows[slot] = w;
                Children.Add(w);
            }
        // 重なりの順（開いた順＝後ろほど前）と、一番前の窓の縁の色
        for (int i = 0; i < open.Count; i++)
        {
            var w = _windows[open[i]];
            w.ZIndex = i;
            w.SetFront(i == open.Count - 1);
        }
        Place();
    }

    /// <summary>利用者が動かした位置と大きさ（無ければ開いたときに置いた物）を領域の中に収めて窓へ置く。開いたときの置き場は 1 度だけ決める（以後は動かさない）。ドラッグ中の窓は触らない。</summary>
    private void Place(Size? host = null)
    {
        double hostW = host?.Width ?? Bounds.Width, hostH = host?.Height ?? Bounds.Height;
        if (_layout is null || !(hostW > 0) || !(hostH > 0)) return;
        foreach (var slot in _layout.OpenWindows)
        {
            if (!_windows.TryGetValue(slot, out var w) || w.Interacting) continue;
            var r = slot == Slot.Province ? LayoutModel.ProvinceRect(hostW, hostH) : _layout.RectOf(slot) ?? _layout.AutoRectOf(slot) ?? Open(slot, w);   // 州の窓は保存された位置を読まず左上の決まった位置
            w.SetRect(LayoutModel.Fit(r, hostW, hostH));
            if (slot == Slot.Province) { w.Height = double.NaN; w.MaxHeight = hostH; }   // 州の窓の高さは中身に合わせる
        }
    }

    /// <summary>開いた窓の置き場を決める：中身の自然な幅と高さ（盤の高さまで）で、既に開いている窓と重ならない次の空き場所へ。州の窓は左上の決まった所（他の窓の邪魔にしない）。</summary>
    /// <summary>盤に入らない窓を広げて測り直す時の幅の刻み。</summary>
    private const double WidenStep = 120;

    /// <summary>窓の幅 <paramref name="width"/> で中身を上限なしで測った時の、窓の高さと、盤の高さ <paramref name="maxH"/> からはみ出す量
    /// （欄の並べの列ごとに超えた高さの合計＝入らない窓で欄の中で流れる量）。欄の並べを持たないページは窓の高さの超えた分。</summary>
    private static (double Height, double Over) MeasureAt(FloatingWindow w, double width, double maxH)
    {
        w.Page?.Measure(new Size(width - 2, double.PositiveInfinity));
        double pageH = w.Page?.DesiredSize.Height ?? 0;
        double h = FloatingWindow.TitleHeight + 2 + pageH;
        var grid = w.Page is null ? null : Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.Page).OfType<PriceOfBread.App.Controls.PageGrid>().FirstOrDefault();
        if (grid?.LastPlan is not { } plan) return (h, Math.Max(0, h - maxH));
        double room = maxH - (h - grid.DesiredSize.Height);   // 欄の並べに使える高さ（題の帯・枠・ページの余白を除く）
        double over = plan.Sum(col => Math.Max(0, col.Sum(p => p.Height) + PriceOfBread.App.Controls.PagePlan.SectionGap * Math.Max(0, col.Count - 1) - room));
        return (h, over);
    }

    private WindowRect Open(Slot slot, FloatingWindow w)
    {
        if (slot == Slot.Province) return LayoutModel.ProvinceRect(Bounds.Width, Bounds.Height);
        // 発見は開いた時から盤いっぱい（作者の指示 2026-11-29「発見は開いたタイミングでフルサイズに」）
        if (slot == Slot.Discovery)
        {
            var full = new WindowRect(0, 0, Bounds.Width, Bounds.Height);
            _layout!.SetAuto(slot, full);
            return full;
        }
        // 中身が全部見える窓の大きさ（作者指示 2026-11-23）：列の数の候補（狭い順）と、その先は盤いっぱいまで少しずつ広げた幅（表を横に何段も並べる欄
        // ＝FlowTable は幅が広いほど低くなる）を順に測り、盤の高さに全部入る最小の幅を選ぶ（作者の指示 2026-11-29「メニューは必ずスクロールが出ないように」）。
        // どの幅でも入らなければ、盤からはみ出す量（列ごとの超えた高さの合計＝欄の中で流れる量）が最も少ない幅（同じなら狭い方）。
        double maxH = Bounds.Height;
        var widths = PriceOfBread.App.Views.Pages.PageSizes.Candidates(slot).Where((c, i) => i == 0 || c <= Bounds.Width).ToList();
        for (double c = widths.Max() + WidenStep; widths.Max() < Bounds.Width; c += WidenStep) widths.Add(Math.Min(Bounds.Width, c));
        double width = widths[0], height = double.PositiveInfinity, over = double.PositiveInfinity;
        foreach (double cand in widths)
        {
            var (h, o) = MeasureAt(w, cand, maxH);
            if (o < over - 0.5 || (o < over + 0.5 && h < height - 0.5)) { width = cand; height = h; over = o; }
            if (over <= 0.5) break;
        }
        if (height > maxH)
        {
            // 窓は盤の高さで切り、長い一覧の欄だけを中で流す。どの欄が流れるかを記録に残す（作者への報告の物差し）
            w.Page?.Measure(new Size(width - 2, maxH - FloatingWindow.TitleHeight - 2));
            var grid = w.Page is null ? null : Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.Page).OfType<PriceOfBread.App.Controls.PageGrid>().FirstOrDefault();
            string flows = grid is null ? "（欄の並べなし）" : string.Join("・", grid.Squeezed.Select(q => $"{q.Key} {q.Natural:F0}→{q.Given:F0}"));
            BootLog.Write($"窓の中身が盤に入らない：{slot} 自然な高さ {height:F0}／盤 {maxH:F0}（幅 {width:F0}）・欄の中で流れる欄：{flows}");
        }
        height = Math.Clamp(height, LayoutModel.MinWindowHeight, Bounds.Height);
        var occupied = _layout!.OpenWindows.Where(s => s != slot && s != Slot.Province).Select(s => _layout.RectOf(s) ?? _layout.AutoRectOf(s)).OfType<WindowRect>().ToList();
        // 3 枚目からの高さの 6 割の上限は外した＝どの窓も開いた時に中身を全部見せる（作者の指示 2026-11-23「全てのタブは、初期サイズで全情報が出るように」）
        var r = LayoutModel.AutoPlace(slot, width, height, occupied, Bounds.Width, Bounds.Height);
        _layout.SetAuto(slot, r);
        return r;
    }
}

/// <summary>浮かぶ窓 1 枚＝題の帯（ページの名前・閉じる）と、ページの部品。題の帯をつかむと動き、縁と角をつかむと大きさが変わる。
/// 窓のどこを押しても一番前に出る。動かし・大きさ変えの最中は窓の部品だけを動かし、終わったときに 1 度だけ <see cref="LayoutModel.SetRect"/> へ渡す
/// （配置の保存を毎フレーム書かない）。</summary>
public sealed class FloatingWindow : Border
{
    private const double Grip = 6, CornerGrip = 14;
    public const double TitleHeight = 26;   // 題の帯の高さ

    private readonly Slot _slot;
    private readonly LayoutModel _layout;
    private readonly Border _body = new();
    private readonly Border _titleBar;
    private enum Mode { None, Move, Resize }
    private Mode _mode;
    private bool _left, _top, _right, _bottom;       // 大きさ変えでつかんだ辺
    private Point _startPoint;                        // つかんだ位置（層の座標）
    private WindowRect _startRect;

    public Control? Page { get; private set; }
    /// <summary>動かし・大きさ変えの最中か（層が置き直さない）。</summary>
    public bool Interacting => _mode != Mode.None;

    public FloatingWindow(Slot slot, string title, LayoutModel layout)
    {
        _slot = slot; _layout = layout;
        MinWidth = LayoutModel.MinWindowWidth; MinHeight = slot == Slot.Province ? 0 : LayoutModel.MinWindowHeight;
        Background = Brush("PaperBrush", Brushes.Beige);
        BorderThickness = new Thickness(1);   // 様式（2026-11-12）：線 1・角 3・影なし
        CornerRadius = new CornerRadius(3);
        ClipToBounds = true;

        var close = new Button { Content = "×", Classes = { "edge" }, Padding = new Thickness(10, 0), FontSize = 16, VerticalAlignment = VerticalAlignment.Stretch };
        close.Click += (_, _) => _layout.Close(_slot);
        var name = new TextBlock { Text = title, FontWeight = FontWeight.Bold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0), Foreground = Brush("InkBrush", Brushes.Black) };
        var bar = new Grid { ColumnDefinitions = { new ColumnDefinition(1, GridUnitType.Star), new ColumnDefinition(GridLength.Auto) } };
        bar.Children.Add(name); Grid.SetColumn(close, 1); bar.Children.Add(close);
        _titleBar = new Border { Height = TitleHeight, Background = Brush("TraceBrush", Brushes.Tan), Child = bar, Cursor = slot == Slot.Province ? new Cursor(StandardCursorType.Arrow) : new Cursor(StandardCursorType.SizeAll) };
        _titleBar.PointerPressed += (s, e) => Begin(s, e, Mode.Move, false, false, false, false);
        _titleBar.PointerMoved += OnMoved;
        _titleBar.PointerReleased += OnReleased;
        _titleBar.PointerCaptureLost += (_, _) => Finish();

        var content = new DockPanel();
        DockPanel.SetDock(_titleBar, Dock.Top);
        content.Children.Add(_titleBar);
        content.Children.Add(_body);

        // 縁と角のつかみ代（見えない帯）。内側へ少し入れて、ページの端の部品と重なっても当たるようにする
        var root = new Grid();
        root.Children.Add(content);
        root.Children.Add(Handle(HorizontalAlignment.Stretch, VerticalAlignment.Top, double.NaN, Grip, StandardCursorType.SizeNorthSouth, false, true, false, false));
        root.Children.Add(Handle(HorizontalAlignment.Stretch, VerticalAlignment.Bottom, double.NaN, Grip, StandardCursorType.SizeNorthSouth, false, false, false, true));
        root.Children.Add(Handle(HorizontalAlignment.Left, VerticalAlignment.Stretch, Grip, double.NaN, StandardCursorType.SizeWestEast, true, false, false, false));
        root.Children.Add(Handle(HorizontalAlignment.Right, VerticalAlignment.Stretch, Grip, double.NaN, StandardCursorType.SizeWestEast, false, false, true, false));
        root.Children.Add(Handle(HorizontalAlignment.Left, VerticalAlignment.Top, CornerGrip, CornerGrip, StandardCursorType.TopLeftCorner, true, true, false, false));
        root.Children.Add(Handle(HorizontalAlignment.Right, VerticalAlignment.Top, CornerGrip, CornerGrip, StandardCursorType.TopRightCorner, false, true, true, false));
        root.Children.Add(Handle(HorizontalAlignment.Left, VerticalAlignment.Bottom, CornerGrip, CornerGrip, StandardCursorType.BottomLeftCorner, true, false, false, true));
        root.Children.Add(Handle(HorizontalAlignment.Right, VerticalAlignment.Bottom, CornerGrip, CornerGrip, StandardCursorType.BottomRightCorner, false, false, true, true));
        Child = root;

        // どこを押しても一番前へ（子が押下を握っても届くよう Tunnel・握られた後も受ける）
        AddHandler(PointerPressedEvent, (_, _) => _layout.BringToFront(_slot), RoutingStrategies.Tunnel, handledEventsToo: true);
        SetFront(false);
    }

    private static IBrush Brush(string key, IBrush fallback)
        => Application.Current is { } app && app.TryFindResource(key, app.ActualThemeVariant, out var v) && v is IBrush b ? b : fallback;

    private Border Handle(HorizontalAlignment ha, VerticalAlignment va, double w, double h, StandardCursorType cursor, bool l, bool t, bool r, bool b)
    {
        var hd = new Border { HorizontalAlignment = ha, VerticalAlignment = va, Background = Brushes.Transparent, Cursor = new Cursor(cursor) };
        if (!double.IsNaN(w)) hd.Width = w;
        if (!double.IsNaN(h)) hd.Height = h;
        hd.PointerPressed += (s, e) => Begin(s, e, Mode.Resize, l, t, r, b);
        hd.PointerMoved += OnMoved;
        hd.PointerReleased += OnReleased;
        hd.PointerCaptureLost += (_, _) => Finish();
        return hd;
    }

    public void SetPage(Control? page)
    {
        if (Page is { } old) { old.DataContext = null; _body.Child = null; }
        Page = page;
        if (page is null) return;
        // 窓そのものは流さない（作者の指示 2026-11-29「メニューは必ずスクロールが出ないようにする」）：ページの欄は自然な高さで並び、
        // 窓に入らない列だけ長い一覧の欄を削って欄の中で流す（PageGrid.NaturalFit）。州の窓は中身の高さに合わせる
        if (_slot != Slot.Province) PriceOfBread.App.Controls.PageGrid.SetNaturalFit(_body, true);
        _body.Child = page;
    }

    public void SetFront(bool front)
    {
        BorderBrush = front ? Brush("AccentBrush", Brushes.Orange) : Brush("LineBrush", Brushes.Tan);
        _titleBar.Background = front ? Brush("AccentSoftBrush", Brushes.Orange) : Brush("TraceBrush", Brushes.Tan);   // 前の窓だけ題の帯も橙の淡い地＝重なった窓の前後が分かる（点検2回目 ⑤）
    }

    /// <summary>層の座標での位置と大きさを置く（Canvas の置き方）。</summary>
    public void SetRect(WindowRect r)
    {
        Canvas.SetLeft(this, r.X); Canvas.SetTop(this, r.Y);
        Width = r.W; Height = r.H;
    }

    private WindowRect CurrentRect() => new(Canvas.GetLeft(this) is var x && double.IsFinite(x) ? x : 0, Canvas.GetTop(this) is var y && double.IsFinite(y) ? y : 0, Width, Height);

    private Canvas? LayerOf() => Parent as Canvas;

    private void Begin(object? sender, PointerPressedEventArgs e, Mode mode, bool l, bool t, bool r, bool b)
    {
        if (_slot == Slot.Province) return;   // 州の窓は動かせず大きさも変えられない（作者の指示 2026-11-23）
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || LayerOf() is not { } layer) return;
        _mode = mode; _left = l; _top = t; _right = r; _bottom = b;
        _startPoint = e.GetPosition(layer);
        _startRect = CurrentRect();
        e.Pointer.Capture(sender as IInputElement ?? this);
        e.Handled = true;
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_mode == Mode.None || LayerOf() is not { } layer) return;
        var p = e.GetPosition(layer);
        double dx = p.X - _startPoint.X, dy = p.Y - _startPoint.Y;
        double hostW = layer.Bounds.Width, hostH = layer.Bounds.Height;
        var r = _startRect;
        if (_mode == Mode.Move)
            r = new WindowRect(r.X + dx, r.Y + dy, r.W, r.H);
        else
        {
            double x = r.X, y = r.Y, w = r.W, h = r.H;
            if (_right) w = r.W + dx;
            if (_bottom) h = r.H + dy;
            if (_left) { w = r.W - dx; x = r.X + dx; }
            if (_top) { h = r.H - dy; y = r.Y + dy; }
            if (w < LayoutModel.MinWindowWidth) { if (_left) x -= LayoutModel.MinWindowWidth - w; w = LayoutModel.MinWindowWidth; }
            if (h < LayoutModel.MinWindowHeight) { if (_top) y -= LayoutModel.MinWindowHeight - h; h = LayoutModel.MinWindowHeight; }
            r = new WindowRect(x, y, w, h);
        }
        SetRect(LayoutModel.Fit(r, hostW, hostH));
        e.Handled = true;
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
        Finish();
        e.Handled = true;
    }

    /// <summary>つかみ終わり＝最終の位置と大きさを配置へ渡す（1 度だけ）。</summary>
    private void Finish()
    {
        if (_mode == Mode.None) return;
        _mode = Mode.None;
        _layout.SetRect(_slot, CurrentRect());
    }
}
