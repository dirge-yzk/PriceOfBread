using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PriceOfBread.App.Controls;

/// <summary>押し合いの帯（他国の戦争・作者指示 2026-12-05）。左＝攻撃側（赤）・右＝防御側（青）。境目が <see cref="Frac"/>（攻撃側の取り分 0〜1）で動く。国名は行の見出しにあるので帯は色だけ。</summary>
public sealed class TugBar : Control
{
    public static readonly StyledProperty<double> FracProperty = AvaloniaProperty.Register<TugBar, double>(nameof(Frac), 0.5);
    public double Frac { get => GetValue(FracProperty); set => SetValue(FracProperty, value); }

    /// <summary>攻撃側（赤）と防御側（青）の色。</summary>
    public static readonly IBrush Attacker = new SolidColorBrush(Color.Parse("#B23A3A"));
    public static readonly IBrush Defender = new SolidColorBrush(Color.Parse("#2F5D8C"));

    static TugBar() => AffectsRender<TugBar>(FracProperty);

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double w = Bounds.Width, h = Bounds.Height;
        if (!(w > 2 && h > 2)) return;
        double f = double.IsFinite(Frac) ? System.Math.Clamp(Frac, 0, 1) : 0.5;
        double x = w * f;
        context.FillRectangle(Attacker, new Rect(0, 0, x, h));
        context.FillRectangle(Defender, new Rect(x, 0, w - x, h));
        // 境目の細い線（押し合いの位置を読み取る目印）
        context.DrawLine(new Pen(Brushes.White, 1.5), new Point(x, 0), new Point(x, h));
    }
}
