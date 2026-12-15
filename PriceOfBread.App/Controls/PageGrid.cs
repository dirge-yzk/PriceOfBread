using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace PriceOfBread.App.Controls;

/// <summary>ページの欄 1 つの宣言（設計 §2-5）。最小の行数はその欄に最低限見せる行数。重みは余った高さの分け方（欄どうしの比）。</summary>
public sealed record SectionSpec(string Key, string Title, int MinRows = 6, double Weight = 1);

/// <summary>ページの並べの表（設計 §2-5・§6-9）＝ページごとに 1 つだけ手で書く。欄の宣言と、幅が 3 列のときの欄の置き場（列ごとに上から下の順）。
/// 2 列・1 列のときは 3 列の並びを左の列から順に下へ積んだ列を、最小の高さの合計が半分になる所で割る（表に書かない）。</summary>
/// <param name="ColumnMinWidth">1 列の最小の幅。null（既定）なら幅で決める（1200 以上＝3 列・700 以上＝2 列）。幅の広い表を持つページは、列を増やしすぎない最小の幅を宣言する
/// （列の数＝幅 ÷ 最小の幅・1〜3 の間・置き場の列の数を超えない）。</param>
/// <param name="ColumnWeights">列の幅の比（列の数が比の数より少ない時は先頭から使う）。null（既定）なら均等。幅の広い表を持つ欄がある列だけを広げる（列の数は変えずに、広い表を欄の外へ押し出さない）。</param>
/// <param name="Columns2">2 列のときの置き場（任意）。null なら 3 列の並びを左から積んで高さの半分で割る。3 列の置き場を変えても、2 列の見た目を今までどおりに保つ時に書く。</param>
public sealed record PageTable(IReadOnlyList<SectionSpec> Sections, IReadOnlyList<IReadOnlyList<string>> Columns3, double? ColumnMinWidth = null, IReadOnlyList<double>? ColumnWeights = null, IReadOnlyList<IReadOnlyList<string>>? Columns2 = null);

/// <summary>欄 1 つの割り当て＝高さ（見出しを含む）。</summary>
public readonly record struct SectionPlace(string Key, double Height);

/// <summary>ページの欄の並べの計算（Avalonia に依らない＝番人から直接見る）。
/// <list type="number">
/// <item>幅で列の数を決める（1200 以上＝3・700 以上＝2・それ未満＝1）。</item>
/// <item>欄を列へ置く（<see cref="Arrange"/>）。</item>
/// <item>列の高さに最小の高さの合計が入らなければ、全ての欄を同じ比で狭める（欄は常に開いている・中身は欄の中で流れる）。</item>
/// <item>余りの高さは欄へ重みの比で分ける。</item>
/// </list></summary>
public static class PagePlan
{
    public const double HeaderHeight = 22;   // 欄の見出しの 1 行
    public const double RowHeight = 22;      // 行の高さの見積り（最小の行数 × これ＝最小の高さ）
    public const double ColumnGap = 4, SectionGap = 4;   // 欄どうしの隙間（作者の指示 2026-11-12：空白を詰める）
    public const double BodyPadV = 4;                    // 欄の中身の上下の余白の合計（Section の中身の Margin の上 2＋下 2）

    public static int ColumnCount(double width) => width >= 1200 ? 3 : width >= 700 ? 2 : 1;

    /// <summary>表の宣言（<see cref="PageTable.ColumnMinWidth"/>）を踏まえた列の数。</summary>
    public static int ColumnCount(double width, PageTable t)
    {
        if (t.ColumnMinWidth is not { } min || !(min > 0)) return ColumnCount(width);
        int n = (int)Math.Floor((width + ColumnGap) / (min + ColumnGap));
        return Math.Clamp(n, 1, Math.Max(1, Math.Min(3, t.Columns3.Count)));
    }

    public static double MinHeight(SectionSpec s) => HeaderHeight + Math.Max(0, s.MinRows) * RowHeight;

    /// <summary>最小の高さ。中身の高さの上限（<paramref name="caps"/>）が小さい欄は、その上限まで（中身より高く確保せず・最後の行も切らない・A10・A11）。</summary>
    private static double MinHeight(SectionSpec s, IReadOnlyDictionary<string, double>? caps, IReadOnlyDictionary<string, double>? chrome = null, IReadOnlySet<string>? exact = null)
    {
        if (exact is not null && exact.Contains(s.Key) && caps is not null && caps.TryGetValue(s.Key, out double natural)) return Math.Max(HeaderHeight, natural);   // 自然な高さで止める欄＝最小もその高さ（他の欄が譲る）
        double min = MinHeight(s);
        if (caps is null || !caps.TryGetValue(s.Key, out double cap)) return min;
        // 中身が最小の高さに近い（全部の行が収まる）なら中身の全部を最小にする＝最後の行が半分に切れない（A11）。
        // 中身が多い欄は最小の行数のまま（表の見出しの分だけ足す＝最小の行数はデータの行数）
        if (cap <= min + 3 * RowHeight) return Math.Max(HeaderHeight, cap);
        return chrome is not null && chrome.TryGetValue(s.Key, out double ch) ? min + ch : min;
    }

    /// <summary>欄を <paramref name="columns"/> 列へ置く。表に無い鍵・重複は例外（宣言の間違いは起動時に落とす）。</summary>
    public static IReadOnlyList<IReadOnlyList<SectionSpec>> Arrange(PageTable t, int columns)
    {
        var byKey = new Dictionary<string, SectionSpec>();
        foreach (var s in t.Sections) if (!byKey.TryAdd(s.Key, s)) throw new ArgumentException($"欄の鍵が重なっている: {s.Key}");
        var three = t.Columns3.Select(c => (IReadOnlyList<SectionSpec>)c.Select(k => byKey.TryGetValue(k, out var s) ? s : throw new ArgumentException($"表に無い欄: {k}")).ToList()).ToList();
        if (three.SelectMany(c => c).Select(s => s.Key).Distinct().Count() != three.Sum(c => c.Count)) throw new ArgumentException("同じ欄を 2 つの列に置いている");
        if (columns >= 3 || columns >= three.Count || three.Count <= 1) return columns == 1 ? [three.SelectMany(c => c).ToList()] : three;
        var flat = three.SelectMany(c => c).ToList();
        if (columns <= 1) return [flat];
        if (columns == 2 && t.Columns2 is { Count: 2 } two)
        {
            var placed = two.Select(c => (IReadOnlyList<SectionSpec>)c.Select(k => byKey.TryGetValue(k, out var s) ? s : throw new ArgumentException($"表に無い欄: {k}")).ToList()).ToList();
            if (!placed.SelectMany(c => c).Select(s => s.Key).OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(flat.Select(s => s.Key).OrderBy(k => k, StringComparer.Ordinal)))
                throw new ArgumentException("2 列の置き場と 3 列の置き場の欄が揃っていない");
            return placed;
        }
        // 2 列：左から順に積み、最小の高さの合計が半分に届いた所で次の列へ（各列に最低 1 つ）
        double total = flat.Sum(MinHeight), acc = 0;
        var left = new List<SectionSpec>(); var right = new List<SectionSpec>();
        foreach (var s in flat)
        {
            bool toLeft = left.Count == 0 || (acc < total / 2 && flat.Count - left.Count > 1);
            if (toLeft) { left.Add(s); acc += MinHeight(s); } else right.Add(s);
        }
        return [left, right];
    }

    /// <summary>1 つの列の割り当て。<paramref name="height"/> が無限大なら最小の高さのまま。</summary>
    /// <param name="chrome">表の見出しの高さ（最小の行数に足す＝データの行が最低でも最小の行数だけ見える）。</param>
    /// <param name="caps">欄ごとの高さの上限（中身に合わせる。見出しを含む）。余りの高さをこの上限を超えて分けない（超えた分は他の欄へ回し、全部が上限なら空ける）。</param>
    public static IReadOnlyList<SectionPlace> PlanColumn(IReadOnlyList<SectionSpec> column, double height, IReadOnlyDictionary<string, double>? caps = null, IReadOnlyDictionary<string, double>? chrome = null, IReadOnlySet<string>? exact = null)
    {
        int n = column.Count;
        var mins = new double[n];
        double gaps = Math.Max(0, n - 1) * SectionGap, need = gaps;
        for (int i = 0; i < n; i++) { mins[i] = MinHeight(column[i], caps, chrome, exact); need += mins[i]; }
        bool finite = !double.IsPositiveInfinity(height);
        double spare = finite ? Math.Max(0, height - need) : 0;
        if (finite && need > height + 1e-9)
        {
            // 入らない：床（見出し＋1 行）まで、最小の高さを同じ比で狭める（自然な高さで止める欄は狭めず、他の欄が譲る）
            double floor = HeaderHeight + RowHeight;
            bool Fixed(int i) => exact is not null && exact.Contains(column[i].Key);
            double fixedSum = 0, sumFloor = 0, sumMin = 0;
            for (int i = 0; i < n; i++) { if (Fixed(i)) fixedSum += mins[i]; else { sumFloor += floor; sumMin += mins[i]; } }
            double fixedRoom = Math.Max(0, height - gaps - sumFloor);   // 自然な高さの欄も、他の欄の床（見出し＋1 行）を残す所までしか取らない（列からはみ出さない）
            if (fixedSum > fixedRoom && fixedSum > 1e-9)
            {
                double scale = fixedRoom / fixedSum; fixedSum = 0;
                for (int i = 0; i < n; i++) if (Fixed(i)) { mins[i] = Math.Max(floor, mins[i] * scale); fixedSum += mins[i]; }
            }
            double room = height - gaps - fixedSum;
            double k = sumMin - sumFloor > 1e-9 ? Math.Clamp((room - sumFloor) / (sumMin - sumFloor), 0, 1) : 0;
            for (int i = 0; i < n; i++) if (!Fixed(i)) mins[i] = Math.Min(mins[i], floor + (mins[i] - floor) * k);
        }
        // 余りの高さを重みの比で分ける。上限（caps）に届いた欄はそこで止め、残りを他の欄へ回す
        var extra = new double[n];
        var capped = new bool[n];
        for (int round = 0; round < n && spare > 1e-9; round++)
        {
            double weights = 0;
            for (int i = 0; i < n; i++) if (!capped[i]) weights += Math.Max(0, column[i].Weight);
            if (!(weights > 0)) break;
            double given = 0; bool any = false;
            for (int i = 0; i < n; i++)
            {
                if (capped[i]) continue;
                double want = spare * Math.Max(0, column[i].Weight) / weights;
                double room = caps is not null && caps.TryGetValue(column[i].Key, out double cap) ? Math.Max(0, cap - mins[i] - extra[i]) : double.PositiveInfinity;
                if (want > room) { extra[i] += room; given += room; capped[i] = true; any = true; }
                else { extra[i] += want; given += want; }
            }
            spare -= given;
            if (!any) break;
        }
        var result = new List<SectionPlace>(n);
        for (int i = 0; i < n; i++) result.Add(new SectionPlace(column[i].Key, Math.Max(HeaderHeight, mins[i] + extra[i])));
        return result;
    }

    /// <summary>窓の中の 1 つの列の高さ（作者の指示 2026-11-29「メニューは必ずスクロールが出ないようにする」「非常に長いもの（外交リストなど）は仕方がない」）：
    /// 欄は自然な高さのまま（引き伸ばさない）。列が <paramref name="height"/> に入らない時だけ、縮められる欄（<paramref name="shrinkable"/>＝中身が欄の中で流れる）を
    /// 高い物から順に同じ高さへ揃えて削る（水位を下げる）＝短い欄は流れず、いちばん長い一覧だけが欄の中で流れる。床（<paramref name="floors"/>）より下へは削らない。
    /// 差が 1 px 以内なら削らない（窓の矩形の丸めで、収まる表に流しが出ないように）。</summary>
    public static double[] FitNatural(IReadOnlyList<double> naturals, IReadOnlyList<bool> shrinkable, IReadOnlyList<double> floors, double height)
    {
        int n = naturals.Count;
        var result = naturals.ToArray();
        double avail = height - Math.Max(0, n - 1) * SectionGap;
        if (result.Sum() <= avail + 1) return result;
        double fixedSum = 0;
        for (int i = 0; i < n; i++) if (!shrinkable[i]) fixedSum += naturals[i];
        double budget = avail - fixedSum;
        double Floor(int i) => Math.Min(floors[i], naturals[i]);
        double Used(double level) { double s = 0; for (int i = 0; i < n; i++) if (shrinkable[i]) s += Math.Max(Floor(i), Math.Min(naturals[i], level)); return s; }
        double lo = 0, hi = n == 0 ? 0 : naturals.Max();
        for (int it = 0; it < 60; it++) { double mid = (lo + hi) / 2; if (Used(mid) > budget) hi = mid; else lo = mid; }
        for (int i = 0; i < n; i++) if (shrinkable[i]) result[i] = Math.Max(Floor(i), Math.Min(naturals[i], lo));
        return result;
    }

    /// <summary>列ごとの幅。重みの宣言があればその比・無ければ均等割り。</summary>
    public static double[] ColumnWidths(int columns, double width, IReadOnlyList<double>? weights = null)
    {
        var result = new double[columns];
        if (columns == 0) return result;
        double avail = Math.Max(0, width - ColumnGap * (columns - 1));
        if (weights is { } w && w.Count >= columns && w.Take(columns).All(x => x > 0)) { double sum = w.Take(columns).Sum(); for (int i = 0; i < columns; i++) result[i] = avail * w[i] / sum; }   // 列が比の数より少ない時は先頭から使う（3 列の比 [国の一覧, 右, 右] の 2 列＝[国の一覧, 右]）
        else Array.Fill(result, avail / columns);
        return result;
    }

    /// <summary>ページ全体の割り当て。</summary>
    public static IReadOnlyList<IReadOnlyList<SectionPlace>> Plan(PageTable t, double width, double height, IReadOnlyDictionary<string, double>? caps = null, IReadOnlyDictionary<string, double>? chrome = null, IReadOnlySet<string>? exact = null)
        => Arrange(t, ColumnCount(width, t)).Select(c => PlanColumn(c, height, caps, chrome, exact)).ToList();
}

/// <summary>ページの欄 1 つ＝見出しの 1 行（名前）と、その下の中身（<see cref="Body"/>）。中身は欄の中だけで縦に流れる（ページの外側は流れない）。高さは <see cref="PageGrid"/> が決める。</summary>
public sealed class Section : Border
{
    public static readonly StyledProperty<string> KeyProperty = AvaloniaProperty.Register<Section, string>(nameof(Key), "");
    public static readonly StyledProperty<string> TitleProperty = AvaloniaProperty.Register<Section, string>(nameof(Title), "");
    public static readonly StyledProperty<bool> ScrollsProperty = AvaloniaProperty.Register<Section, bool>(nameof(Scrolls), true);
    public static readonly StyledProperty<Control?> HeaderRightProperty = AvaloniaProperty.Register<Section, Control?>(nameof(HeaderRight));


    public string Key { get => GetValue(KeyProperty); set => SetValue(KeyProperty, value); }
    public string Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>中身を欄の中で縦に流すか（既定は流す）。偽なら中身は欄の大きさで測られる＝自分で見出しを止めて中身だけ流す表（TableView）や、決まった大きさの絵（地図）を置く欄に使う。</summary>
    public bool Scrolls { get => GetValue(ScrollsProperty); set => SetValue(ScrollsProperty, value); }
    /// <summary>見出しの行の右に置く物（欄の値の 1 行＝法の表の政治資本など）。中身の上に行を足さずに済む＝欄の高さが増えない（窓を流さない）。</summary>
    public Control? HeaderRight { get => GetValue(HeaderRightProperty); set => SetValue(HeaderRightProperty, value); }

    /// <summary>欄の中身（XAML では子として書く）。</summary>
    [Avalonia.Metadata.Content]
    public Control? Body
    {
        get => _inner.Content as Control;
        set
        {
            if (_inner.Content is TableView old) old.SnapshotChanged -= OnBodyTableChanged;
            _inner.Content = value;
            if (value is TableView tv) tv.SnapshotChanged += OnBodyTableChanged;
        }
    }

    /// <summary>表の中身が入れ替わった（0 行↔行あり）。欄の空と高さの上限が変わるので、並べ直す（中の流れが大きさの変化を吸うため、親の測り直しが届かない）。</summary>
    private void OnBodyTableChanged() => (Parent as PageGrid)?.InvalidateMeasure();

    private readonly TextBlock _title = new() { FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
    private readonly Avalonia.Controls.Presenters.ContentPresenter _headerRight = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly Border _body = new();   // 中身の入れ物（流す欄は ScrollViewer を、流さない欄は中身そのものを持つ）
    private readonly Avalonia.Controls.Presenters.ContentPresenter _inner = new() { Margin = new Thickness(6, 2, 8, 2) };   // 余白は中身の Margin（スクロールの Padding はスクロールの範囲に入らない）

    static Section()
    {
        ScrollsProperty.Changed.AddClassHandler<Section>((s, _) => s.MountBody());
        HeaderRightProperty.Changed.AddClassHandler<Section>((s, _) => s._headerRight.Content = s.HeaderRight);
        TitleProperty.Changed.AddClassHandler<Section>((s, _) => s.FillTitle());
        // 隠した欄をもう一度見せた時に題を組み直す（2026-12-15）：字の並び（Inlines）を持つ題は、隠れて戻ると字の組みが空の古い物のまま残り、
        //   題が白く抜けた（生産の財の表＝財を選ぶと隠れ、外すと戻る欄で起きた。Inlines の字は残っていた）。
        IsVisibleProperty.Changed.AddClassHandler<Section>((s, e) => { if (e.NewValue is true) s.FillTitle(); });
    }

    private void FillTitle() => LatinText.Fill(_title, Title, Brush("GrayBrush", Brushes.Gray));   // 見出しの中の数字は本文の灰（見出しの字は淡い灰・点検⑯）

    public Section()
    {
        _title.Classes.Add("section");
        MountBody();
        var headerRow = new DockPanel();
        DockPanel.SetDock(_headerRight, Dock.Right);
        headerRow.Children.Add(_headerRight); headerRow.Children.Add(_title);
        var header = new Border
        {
            Height = PagePlan.HeaderHeight, Padding = new Thickness(6, 0), Background = Brush("TraceBrush", Brushes.Beige),
            Child = headerRow,
        };
        var line = new Border { Height = 1, Background = Brush("LineBrush", Brushes.Tan) };
        var dock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top); DockPanel.SetDock(line, Dock.Top);
        dock.Children.Add(header); dock.Children.Add(line); dock.Children.Add(_body);
        Child = dock;
        BorderThickness = new Thickness(1); BorderBrush = Brush("LineBrush", Brushes.Tan); Background = Brush("PaperBrush", Brushes.Beige);
        ClipToBounds = true;
    }

    /// <summary>中身に合わせた高さの上限（見出しを含む・A10）。表だけを入れる欄（中身が表）にだけ付ける。他は null＝上限なし（<see cref="FitContent"/> の欄は <see cref="PageGrid"/> が自然な高さを測る）。</summary>
    public double? ContentHeightCap()
        => Body is TableView tv ? PagePlan.HeaderHeight + 1 + PagePlan.BodyPadV + tv.EstimatedHeight() : null;

    /// <summary>欄を自然な高さより低くしても中身が欄の中で流れるか（窓の中で列が入らない時に削ってよい欄・<see cref="PagePlan.FitNatural"/>）。
    /// 欄そのものが流れる（<see cref="Scrolls"/>）か、中身に自分で流れる表（<see cref="TableView.InnerScroll"/>）を持つ。それ以外を削ると中身が黙って切れる。</summary>
    public bool CanShrink
        => Scrolls || (Body is { } b && (b is TableView { InnerScroll: true } || Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(b).OfType<TableView>().Any(t => t.InnerScroll)));

    /// <summary>表の見出しの高さ（中身が表のとき）。削る時の床の見積りに使う。</summary>
    public double TableChrome
        => Body is TableView tv ? tv.ChromeHeight() : Body is { } b ? Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(b).OfType<TableView>().Select(t => t.ChromeHeight()).DefaultIfEmpty(0).Max() : 0;

    /// <summary>中身の自然な高さで止める欄か（高さを外から決めない中身＝文字と絵の積み重ね。盤のように大きさを自分で決める中身には付けない）。</summary>
    public bool FitContent { get; set; }

    private void MountBody()
    {
        _scroll.Content = null; _body.Child = null;   // 中身の入れ物は同時に 1 か所にしか置けない
        if (Scrolls) { _scroll.Content = _inner; _body.Child = _scroll; }
        else _body.Child = _inner;
    }

    private static IBrush Brush(string key, IBrush fallback)
        => Application.Current is { } app && app.TryFindResource(key, app.ActualThemeVariant, out var v) && v is IBrush b ? b : fallback;
}

/// <summary>ページの欄の並べ（設計 §2-5）。子は <see cref="Section"/>。<see cref="Table"/> の宣言に従い、幅で 3／2／1 列に置く。欄は常に開いている。</summary>
public sealed class PageGrid : Panel
{
    public static readonly StyledProperty<PageTable?> TableProperty = AvaloniaProperty.Register<PageGrid, PageTable?>(nameof(Table));
    public PageTable? Table { get => GetValue(TableProperty); set => SetValue(TableProperty, value); }

    private IReadOnlyList<IReadOnlyList<SectionPlace>>? _lastPlan;
    /// <summary>直近の割り当て（撮影の検査用）。</summary>
    public IReadOnlyList<IReadOnlyList<SectionPlace>>? LastPlan => _lastPlan;

    /// <summary>窓の中のページか（浮かぶ窓が中身の入れ物に付ける・子へ受け継ぐ）。真なら高さが決まっていても欄は自然な高さのまま並べ、
    /// 列が入らない時だけ縮められる欄の高い物から削る（<see cref="PagePlan.FitNatural"/>＝窓そのものは流さない）。偽（背景の生産の枠など）は従来の割り振り（最小の行数と重み）。</summary>
    public static readonly AttachedProperty<bool> NaturalFitProperty = AvaloniaProperty.RegisterAttached<PageGrid, Control, bool>("NaturalFit", false, inherits: true);
    public static void SetNaturalFit(Control c, bool v) => c.SetValue(NaturalFitProperty, v);
    public static bool GetNaturalFit(Control c) => c.GetValue(NaturalFitProperty);

    /// <summary>直近の並べで、自然な高さより低くした欄（鍵・自然な高さ・割り当てた高さ）＝中身が欄の中で流れている欄。窓の層が記録に書く（作者への報告の物差し）。</summary>
    public IReadOnlyList<(string Key, double Natural, double Given)> Squeezed { get; private set; } = [];

    static PageGrid()
    {
        AffectsMeasure<PageGrid>(TableProperty, NaturalFitProperty);
    }

    /// <summary>画面に付いた直後にもう一度測る（欄の中の表がまだ中身を持たないうちに最初の測りが済み、高さの上限を見落とすことがある・A10）。</summary>
    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Avalonia.Threading.Dispatcher.UIThread.Post(InvalidateMeasure, Avalonia.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>欄ごとの高さの上限（中身に合わせる）と、表の見出しの高さ。幅 <paramref name="w"/> の列に割ったときの見積り。</summary>
    private (Dictionary<string, double> Caps, Dictionary<string, double> Chrome) CapsOf(PageTable t, double w)
    {
        var caps = new Dictionary<string, double>();
        var chrome = new Dictionary<string, double>();
        double colW = PagePlan.ColumnWidths(PagePlan.ColumnCount(w, t), w, t.ColumnWeights).Min();
        foreach (var s in Children.OfType<Section>())
        {
            if (s.ContentHeightCap() is double cap) caps[s.Key] = cap;
            else if (s.FitContent && s.IsVisible) { s.Measure(new Size(colW, double.PositiveInfinity)); caps[s.Key] = s.DesiredSize.Height; }   // 自然な高さ（欄そのものを測る）
            if (s.Body is TableView tv) chrome[s.Key] = tv.ChromeHeight();
        }
        return (caps, chrome);
    }

    protected override Size MeasureOverride(Size available)
    {
        if (Table is not { } t) { foreach (var c in Children) c.Measure(available); return default; }
        double w = double.IsPositiveInfinity(available.Width) ? 1200 : available.Width;
        double h = available.Height;
        var hidden = Children.OfType<Section>().Where(c => !c.IsVisible).Select(c => c.Key).ToHashSet();   // 見えない欄は置かない（空の欄の分の隙間を作らない）
        if (hidden.Count > 0)
            t = t with
            {
                Sections = t.Sections.Where(sp => !hidden.Contains(sp.Key)).ToList(),
                Columns3 = t.Columns3.Select(c => (IReadOnlyList<string>)c.Where(k => !hidden.Contains(k)).ToList()).ToList(),
                Columns2 = t.Columns2?.Select(c => (IReadOnlyList<string>)c.Where(k => !hidden.Contains(k)).ToList()).ToList(),
            };
        var sections = Children.OfType<Section>().ToDictionary(s => s.Key);
        if (double.IsPositiveInfinity(h) || GetValue(NaturalFitProperty))
        {
            // 高さに上限が無い（窓の高さを決める測り）・窓の中：欄は自然な高さ。列ごとに積んだ高さの最大がページの高さ。
            // 窓の中で高さが決まっている時は、入らない列だけ縮められる欄を高い物から削る（PagePlan.FitNatural＝窓そのものは流さない）
            bool finite = !double.IsPositiveInfinity(h);
            var cols = PagePlan.Arrange(t, PagePlan.ColumnCount(w, t));
            var widths = PagePlan.ColumnWidths(cols.Count, w, t.ColumnWeights);
            var natural = new List<IReadOnlyList<SectionPlace>>();
            var squeezed = new List<(string, double, double)>();
            double tallest = 0;
            for (int i = 0; i < cols.Count; i++)
            {
                var col = new List<SectionPlace>();
                var hs = new double[cols[i].Count]; var shrink = new bool[hs.Length]; var floors = new double[hs.Length];
                for (int j = 0; j < hs.Length; j++)
                {
                    if (!sections.TryGetValue(cols[i][j].Key, out var sec)) continue;
                    sec.Measure(new Size(widths[i], double.PositiveInfinity)); hs[j] = sec.DesiredSize.Height;
                    shrink[j] = sec.CanShrink;
                    floors[j] = PagePlan.HeaderHeight + PagePlan.BodyPadV + sec.TableChrome + 3 * PagePlan.RowHeight;   // 削っても見出しと 3 行は見せる
                }
                var fit = finite ? PagePlan.FitNatural(hs, shrink, floors, h) : hs;
                double y = 0;
                for (int j = 0; j < hs.Length; j++)
                {
                    var key = cols[i][j].Key;
                    if (fit[j] < hs[j] - 0.5)
                    {
                        squeezed.Add((key, hs[j], fit[j]));
                        if (sections.TryGetValue(key, out var sec)) sec.Measure(new Size(widths[i], fit[j]));
                    }
                    col.Add(new SectionPlace(key, fit[j])); y += fit[j] + PagePlan.SectionGap;
                }
                natural.Add(col); tallest = Math.Max(tallest, y - PagePlan.SectionGap);
            }
            _lastPlan = natural;
            Squeezed = squeezed;
            if (finite) tallest = Math.Min(tallest, h);
            foreach (var c in Children) if (c is not Section) c.Measure(default);
            return new Size(w, Math.Max(0, tallest));
        }
        var (caps, chrome) = CapsOf(t, w);
        var exact = Children.OfType<Section>().Where(c => c.FitContent && c.IsVisible).Select(c => c.Key).ToHashSet();
        var plan = PagePlan.Plan(t, w, h, caps, chrome, exact);
        _lastPlan = plan;
        var colWs = PagePlan.ColumnWidths(plan.Count, w, t.ColumnWeights);
        double used = 0; int ci = 0;
        foreach (var col in plan)
        {
            double colW = colWs[ci++];
            double y = 0;
            foreach (var p in col)
            {
                if (sections.TryGetValue(p.Key, out var s))
                {
                    s.Measure(new Size(colW, p.Height));
                }
                y += p.Height + PagePlan.SectionGap;
            }
            used = Math.Max(used, y - PagePlan.SectionGap);
        }
        foreach (var c in Children) if (c is not Section) c.Measure(default);
        return new Size(w, Math.Min(h, Math.Max(used, 0)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Table is not { } t || _lastPlan is not { } plan) { foreach (var c in Children) c.Arrange(new Rect(finalSize)); return finalSize; }
        int cols = plan.Count;
        var colWs = PagePlan.ColumnWidths(plan.Count, finalSize.Width, t.ColumnWeights);
        var sections = Children.OfType<Section>().ToDictionary(s => s.Key);
        double x = 0;
        for (int i = 0; i < cols; i++)
        {
            double y = 0, colW = colWs[i], x0 = x;
            x += colW + PagePlan.ColumnGap;
            foreach (var p in plan[i])
            {
                if (sections.TryGetValue(p.Key, out var s)) s.Arrange(new Rect(x0, y, colW, p.Height));
                y += p.Height + PagePlan.SectionGap;
            }
        }
        return finalSize;
    }
}
