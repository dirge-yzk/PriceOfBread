using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PriceOfBread.App.Controls;

/// <summary>線グラフ（設計 §6-7）。名前つきの系列の倉から点を受け、折れ線を 1 本描く。目盛りは数字だけ（最小と最大・説明文を書かない）。
/// ⚠Polyline の点が null だと毎フレーム例外で描画が止まる（2026-08-02 の事故）＝この部品は Polyline を使わず、描画の中で有限の点だけから線を組む
/// （null を返す経路が無い）。非有限は否定形 <c>!(v &gt; double.MinValue &amp;&amp; v &lt; double.MaxValue)</c> で落とす（Math.Clamp/Min/Max は NaN を除去しない）。</summary>
public sealed class LineChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<double>?> ValuesProperty = AvaloniaProperty.Register<LineChart, IReadOnlyList<double>?>(nameof(Values));
    public static readonly StyledProperty<IBrush?> StrokeProperty = AvaloniaProperty.Register<LineChart, IBrush?>(nameof(Stroke));
    public static readonly StyledProperty<double> StrokeThicknessProperty = AvaloniaProperty.Register<LineChart, double>(nameof(StrokeThickness), 1.5);
    public static readonly StyledProperty<Func<double, string>?> LabelFormatProperty = AvaloniaProperty.Register<LineChart, Func<double, string>?>(nameof(LabelFormat));
    public static readonly StyledProperty<bool> ShowLabelsProperty = AvaloniaProperty.Register<LineChart, bool>(nameof(ShowLabels), true);
    /// <summary>2 本目の線（同じ目盛りで重ねる＝財の国内価格と世界価格・2026-12-05）。null なら 1 本だけ。</summary>
    public static readonly StyledProperty<IReadOnlyList<double>?> Values2Property = AvaloniaProperty.Register<LineChart, IReadOnlyList<double>?>(nameof(Values2));
    public static readonly StyledProperty<IBrush?> Stroke2Property = AvaloniaProperty.Register<LineChart, IBrush?>(nameof(Stroke2));

    /// <summary>横÷縦の比（0＝枠いっぱい）。正なら高さは「幅÷比」と枠の高さの小さい方（上に寄せて置く）。</summary>
    public static readonly StyledProperty<double> AspectProperty = AvaloniaProperty.Register<LineChart, double>(nameof(Aspect));
    /// <summary>上の帯の指標のグラフ（GameView.axaml の 240×64 の枠）と同じ横縦比（作者 2026-12-16「高さを半分以下（ヘッダーのグラフと同じアスペクト比）に」）。</summary>
    public const double HeaderAspect = 240.0 / 64.0;

    static LineChart()
    {
        AffectsMeasure<LineChart>(AspectProperty);
        AffectsRender<LineChart>(ValuesProperty, StrokeProperty, StrokeThicknessProperty, LabelFormatProperty, ShowLabelsProperty, Values2Property, Stroke2Property);
    }

    public double Aspect { get => GetValue(AspectProperty); set => SetValue(AspectProperty, value); }

    public IReadOnlyList<double>? Values2 { get => GetValue(Values2Property); set => SetValue(Values2Property, value); }
    public IBrush? Stroke2 { get => GetValue(Stroke2Property); set => SetValue(Stroke2Property, value); }

    public IReadOnlyList<double>? Values { get => GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }
    /// <summary>目盛りの数字の書式（単位から決まる書式を渡す）。null なら素の数。</summary>
    public Func<double, string>? LabelFormat { get => GetValue(LabelFormatProperty); set => SetValue(LabelFormatProperty, value); }
    public bool ShowLabels { get => GetValue(ShowLabelsProperty); set => SetValue(ShowLabelsProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        double w = double.IsInfinity(availableSize.Width) ? 120 : availableSize.Width;
        double h = double.IsInfinity(availableSize.Height) ? 40 : availableSize.Height;
        if (Aspect > 0) h = double.IsInfinity(availableSize.Height) ? w / Aspect : Math.Min(h, w / Aspect);
        return new(w, h);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // 比を持つ時は上に寄せる（伸ばすと測った高さを越えて枠いっぱいに描く）
        if (change.Property == AspectProperty) VerticalAlignment = Aspect > 0 ? Avalonia.Layout.VerticalAlignment.Top : Avalonia.Layout.VerticalAlignment.Stretch;
    }

    /// <summary>有限の点だけの最小と最大。有限の点が無ければ false。</summary>
    public static bool Range(IReadOnlyList<double> values, out double min, out double max)
    {
        min = double.MaxValue; max = double.MinValue; bool any = false;
        foreach (var v in values)
        {
            if (!(v > double.MinValue && v < double.MaxValue)) continue;
            any = true;
            if (v < min) min = v;
            if (v > max) max = v;
        }
        return any;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Values is not { Count: > 0 } values || Stroke is not { } stroke) return;
        if (!Range(values, out double min, out double max)) return;
        var values2 = Values2 is { Count: > 0 } v2 && Stroke2 is not null ? v2 : null;
        if (values2 is not null && Range(values2, out double min2, out double max2)) { min = Math.Min(min, min2); max = Math.Max(max, max2); }
        double w = Bounds.Width, h = Bounds.Height;
        if (!(w > 4 && h > 4)) return;
        double padL = 0;
        double span = max - min;
        bool flat = !(span > Math.Max(Math.Abs(max), 1.0) * 1e-9);   // 点が 1 つ・値が変わっていない＝上下の目盛りが同じ値になる
        if (ShowLabels)
        {
            var fmt = LabelFormat ?? (v => v.ToString("0.##", CultureInfo.InvariantCulture));
            var tf = new Typeface(UiRes.Font);
            IBrush ink = Application.Current?.TryFindResource("InkMutedBrush", out var b) == true && b is IBrush ib ? ib : Brushes.Gray;
            var top = new FormattedText(fmt(max), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, 10, ink);
            if (flat)
            {
                // 目盛りは 1 つ（線と同じ高さ）
                padL = Math.Min(w / 3, top.Width + 4);
                context.DrawText(top, new Point(0, Math.Max(0, (h - top.Height) / 2)));
            }
            else
            {
                var bottom = new FormattedText(fmt(min), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, 10, ink);
                padL = Math.Min(w / 3, Math.Max(top.Width, bottom.Width) + 4);
                context.DrawText(top, new Point(0, 0));
                context.DrawText(bottom, new Point(0, Math.Max(0, h - bottom.Height)));
            }
        }
        double x0 = padL + 1, x1 = w - 1, y0 = h - 2, y1 = 2;   // y0=最小の高さ・y1=最大の高さ
        // 横の目盛りは「最初に値のある点」から最後の点まで（前が空欄で埋まった系列＝途中から記録が始まった系列でも、点が右端に寄って見えなくならない・2026-12-16）
        int first = FirstFinite(values), len = values.Count;
        if (values2 is not null) { first = Math.Min(first, FirstFinite(values2)); len = Math.Max(len, values2.Count); }
        if (values2 is not null) DrawSeries(context, values2, new Pen(Stroke2!, StrokeThickness, lineJoin: PenLineJoin.Round), flat, min, span, x0, x1, y0, y1, first, len);   // 2 本目を先に＝1 本目（主）が上に乗る
        DrawSeries(context, values, new Pen(stroke, StrokeThickness, lineJoin: PenLineJoin.Round), flat, min, span, x0, x1, y0, y1, first, len);
    }

    /// <summary>最初の有限の点の位置（無ければ系列の長さ）。</summary>
    private static int FirstFinite(IReadOnlyList<double> values)
    {
        for (int i = 0; i < values.Count; i++) if (values[i] > double.MinValue && values[i] < double.MaxValue) return i;
        return values.Count;
    }

    private static void DrawSeries(DrawingContext context, IReadOnlyList<double> values, Pen pen, bool flat, double min, double span, double x0, double x1, double y0, double y1, int first, int len)
    {
        int n = values.Count;
        if (flat)
        {
            // 値が変わっていない＝横 1 本（点が 1 つでも線が見える）
            context.DrawLine(pen, new Point(x0, (y0 + y1) / 2), new Point(x1, (y0 + y1) / 2));
            return;
        }
        var geo = new StreamGeometry();
        var dots = new List<Point>();   // 前後が空の 1 点（線にならない）は丸で描く＝記録の始めの 1 点でも見える
        using (var g = geo.Open())
        {
            bool open = false; int pts = 0; Point last = default;
            int span_ = Math.Max(1, len - 1 - first);
            for (int i = 0; i < n; i++)
            {
                double v = values[i];
                if (!(v > double.MinValue && v < double.MaxValue)) { if (open) { g.EndFigure(false); open = false; if (pts == 1) dots.Add(last); } continue; }
                double x = len - 1 > first ? x0 + (x1 - x0) * (i - first) / span_ : x1;
                double y = span > 0 ? y0 - (y0 - y1) * (v - min) / span : (y0 + y1) / 2;
                last = new Point(x, y);
                if (!open) { g.BeginFigure(last, false); open = true; pts = 1; }
                else { g.LineTo(last); pts++; }
            }
            if (open) { g.EndFigure(false); if (pts == 1) dots.Add(last); }
        }
        context.DrawGeometry(null, pen, geo);
        foreach (var d in dots) context.DrawEllipse(pen.Brush, null, d, pen.Thickness + 1, pen.Thickness + 1);
    }
}
