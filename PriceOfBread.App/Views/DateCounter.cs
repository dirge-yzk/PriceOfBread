using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace PriceOfBread.App.Views;

/// <summary>
/// 日付の数取り器（2026-11-28 作者「速度と共に日付も計器にして画面に出すのもよい」）：機械式の回転数字の窓（年 4 桁・月 2 桁・日 2 桁）。
/// 板の絵＝Assets/Gauge/date_counter.png（1024×260・画像担当 Codex の依頼 07・数字なし）。数字はここで描き、桁が変わると筒が回って次の数字へ送る。
/// 窓の位置は依頼 07 の counter_plate_windows.json の値（年 162,65,300×130・月 512,65,150×130・日 712,65,150×130）。
/// </summary>
public sealed class DateCounter : Control
{
    /// <summary>"yyyy/mm/dd"（GameViewModel.DateText）。</summary>
    public static readonly StyledProperty<string?> DateProperty = AvaloniaProperty.Register<DateCounter, string?>(nameof(Date));
    public string? Date { get => GetValue(DateProperty); set => SetValue(DateProperty, value); }

    private const double PlateW = 1024, PlateH = 260;
    private static readonly (double X, double Y, double W, double H, int Digits)[] Windows =
        [(162, 65, 300, 130, 4), (512, 65, 150, 130, 2), (712, 65, 150, 130, 2)];
    private const double RollSeconds = 0.12;   // 筒が 1 つ送られる時間（速さ 3 は 1 日 50ms＝送りが途中で次に替わっても見た目が崩れない短さ）

    private static Bitmap? _plate;
    private string _shown = "", _from = "";
    private double _t = 1;   // 送りの進み（0→1）
    private readonly DispatcherTimer _anim;
    private readonly System.Diagnostics.Stopwatch _clock = new();

    public DateCounter()
    {
        IsHitTestVisible = false;
        _anim = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => Step());
    }

    static DateCounter() => DateProperty.Changed.AddClassHandler<DateCounter>((c, _) => c.OnDate());

    private static string Digits(string? date) => date is null ? "" : date.Replace("/", "", StringComparison.Ordinal);

    private void OnDate()
    {
        string next = Digits(Date);
        if (next.Length != 8) { _shown = _from = next; _t = 1; InvalidateVisual(); return; }
        if (_shown.Length != 8) { _shown = _from = next; _t = 1; InvalidateVisual(); return; }
        if (next == _shown) return;
        _from = _shown;   // 送りの途中で替わっても、いま向かっている数字から次へ
        _shown = next;
        _t = 0;
        _clock.Restart();
        if (!_anim.IsEnabled) _anim.Start();
    }

    private void Step()
    {
        _t = Math.Min(1, _clock.Elapsed.TotalSeconds / RollSeconds);
        if (_t >= 1) _anim.Stop();
        InvalidateVisual();
    }

    private static readonly IBrush DigitBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xE8, 0xD8));
    private static readonly Typeface DigitFace = new(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);

    public override void Render(DrawingContext ctx)
    {
        double k = Math.Min(Bounds.Width / PlateW, Bounds.Height / PlateH);
        if (k <= 0) return;
        var rect = new Rect((Bounds.Width - PlateW * k) / 2, (Bounds.Height - PlateH * k) / 2, PlateW * k, PlateH * k);
        _plate ??= Controls.Pictures.Load(Controls.Pictures.Of("Gauge", "date_counter")) as Bitmap;
        if (_plate is { } p)
            using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                ctx.DrawImage(p, new Rect(0, 0, p.PixelSize.Width, p.PixelSize.Height), rect);
        if (_shown.Length != 8) return;
        double ease = 1 - (1 - _t) * (1 - _t);   // 送りの終わりで減速
        int pos = 0;
        foreach (var (wx, wy, ww, wh, n) in Windows)
        {
            var win = new Rect(rect.X + wx * k, rect.Y + wy * k, ww * k, wh * k);
            double cell = win.Width / n, fs = win.Height * 0.62;
            using (ctx.PushClip(win))
                for (int i = 0; i < n; i++, pos++)
                {
                    char to = _shown[pos], from = _from.Length == 8 ? _from[pos] : to;
                    double cx = win.X + cell * (i + 0.5);
                    if (from == to || _t >= 1) Digit(ctx, to, cx, win.Center.Y, fs);
                    else
                    {
                        double dy = win.Height * ease;   // 古い数字は上へ抜け、新しい数字が下から入る
                        Digit(ctx, from, cx, win.Center.Y - dy, fs);
                        Digit(ctx, to, cx, win.Center.Y + win.Height - dy, fs);
                    }
                }
        }
    }

    // 組んだ数字 10 字の覚え（2026-12-09 作者「FPSが低い」）：再生中は 16ms ごとに描き直す＝毎コマ最大 16 個の FormattedText を組んでいた。
    // 字の大きさ（窓の高さ×0.62）が同じ間は同じ物を使う＝描く物は前と同じ。大きさが変わったら組み直す。
    private static readonly FormattedText?[] _glyphs = new FormattedText?[10];
    private static double _glyphSize = double.NaN;

    private static void Digit(DrawingContext ctx, char c, double cx, double cy, double fs)
    {
        if (fs != _glyphSize) { Array.Clear(_glyphs); _glyphSize = fs; }
        int i = c - '0';
        var ft = (uint)i < 10u
            ? _glyphs[i] ??= new FormattedText(c.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, DigitFace, fs, DigitBrush)
            : new FormattedText(c.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, DigitFace, fs, DigitBrush);
        ctx.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2));
    }
}
