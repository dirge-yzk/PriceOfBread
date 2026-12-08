using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.Controls;

/// <summary>工場の席の棒（作者の指示 2026-12-06）＝発見と同じ積み上げの棒（<see cref="StackBar"/>）で、席（分母）に対する労働者（赤）・機械（青）・空き（灰）。
/// 棒の下に凡例（席の数と、色の印と割合）。ホバーは使わない（2026-11-11 作者「ヘッダー以外のホバー表示で廃止したい」）。行と色は本体の目録（ProductionFlow.SeatBar・BarInk）が持つ＝ここは並べるだけ。</summary>
public sealed class SeatBars : StackPanel
{
    public static readonly StyledProperty<ProductionFlow.SeatLine> LineProperty = AvaloniaProperty.Register<SeatBars, ProductionFlow.SeatLine>(nameof(Line));
    public ProductionFlow.SeatLine Line { get => GetValue(LineProperty); set => SetValue(LineProperty, value); }

    private readonly StackBar _bar = new() { Height = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _seats = Legend(), _workers = Legend(), _machines = Legend(), _vacant = Legend();

    public SeatBars()
    {
        Spacing = 3;
        IsVisible = false;   // 席の無い財（RGO・役務・席を置く前）は出さない
        Children.Add(_bar);
        var legend = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 14 };
        legend.Children.Add(_seats);
        legend.Children.Add(Item(BarInk.Bad, _workers));
        legend.Children.Add(Item(BarInk.Good, _machines));
        legend.Children.Add(Item(BarInk.Empty, _vacant));
        Children.Add(legend);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != LineProperty) return;
        var l = Line;
        IsVisible = l.Valid;
        _bar.Cell = l.Valid ? ProductionFlow.SeatBar(l) : null;
        string P(double v) => l.Valid ? Fmt.Share(v / l.Seats) : "—";
        _seats.Text = l.Valid ? $"定員 {Fmt.PopFmt(l.Seats)}" : "";   // 「席」→「定員」・欄の名「工場の席」→「労働力」（2026-12-09 作者「席→言い換えを考える」）
        _workers.Text = $"労働者 {P(l.Workers)}";
        _machines.Text = $"機械 {P(l.Machines)}";
        _vacant.Text = $"空き {P(l.Vacant)}";
    }

    private static TextBlock Legend() => new()
    {
        FontSize = Application.Current is { } app && app.TryFindResource("FontSmall", app.ActualThemeVariant, out var v) && v is double d ? d : 11,
        Foreground = UiRes.Brush("InkSoftBrush", Brushes.DimGray),
        VerticalAlignment = VerticalAlignment.Center,
    };

    private static StackPanel Item(string color, TextBlock text)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        p.Children.Add(new Rectangle { Width = 10, Height = 10, Fill = new SolidColorBrush(Color.Parse(color)), VerticalAlignment = VerticalAlignment.Center });
        p.Children.Add(text);
        return p;
    }
}
