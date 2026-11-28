using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace PriceOfBread.App.Views;

/// <summary>
/// 時間の速さの計器（2026-11-28 作者「時間圧縮を計器にしたい・船の速力レバーのような」「U-boat のこれが好き・ドイツ語も面白い」）。
/// 機関の速力通信器（Maschinentelegraf）の半円の文字盤（Assets/Gauge/telegraph.png・1024×600・画像担当 Codex の依頼 06＝作者「半円の方が」「文字の向きを揃えて」）に、
/// 針をコードで描いて回す。軸＝絵の (512, 560)。扇（各 45°）の中央＝真上を 0° として Stopp −67.5°・Langsame Fahrt −22.5°（速さ 1）・
/// Halbe Fahrt 22.5°（速さ 2）・Volle Fahrt 67.5°（速さ 3）。
/// 扇を押す＝その速さで進める（Stopp＝止める）。キーの 1〜3・スペースは今までどおり（GameView）。
/// ⚠実際の速さの 2 本目の針は置かない：時計は tick の実経過で日を足す（GameViewModel.OnTick）ので、1 tick が 1 秒を超えない限り実際の速さ＝選んだ速さ＝針が重なるだけ。
/// </summary>
public sealed class SpeedTelegraph : Control
{
    public static readonly StyledProperty<int> SpeedProperty = AvaloniaProperty.Register<SpeedTelegraph, int>(nameof(Speed), 1);
    public static readonly StyledProperty<bool> PlayingProperty = AvaloniaProperty.Register<SpeedTelegraph, bool>(nameof(Playing));

    public int Speed { get => GetValue(SpeedProperty); set => SetValue(SpeedProperty, value); }
    public bool Playing { get => GetValue(PlayingProperty); set => SetValue(PlayingProperty, value); }

    /// <summary>扇を押した時（0＝Stopp・1〜3＝速さ）。GameView が VM へつなぐ。</summary>
    public event Action<int>? Ordered;

    private static Bitmap? _face;
    private double _angle = double.NaN;   // いま描いている針の角度（度・12 時＝0・時計回り）
    private readonly DispatcherTimer _anim;

    public SpeedTelegraph()
    {
        Cursor = new Cursor(StandardCursorType.Hand);
        _anim = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => Step());
    }

    static SpeedTelegraph()
    {
        SpeedProperty.Changed.AddClassHandler<SpeedTelegraph>((t, _) => t.Kick());
        PlayingProperty.Changed.AddClassHandler<SpeedTelegraph>((t, _) => t.Kick());
    }

    private const double FaceW = 1024, FaceH = 600, PivotX = 512, PivotY = 560, FaceR = 470;   // 絵の寸法・軸・弧の内側の半径（px）

    private double Target => -67.5 + 45.0 * (Playing ? Math.Clamp(Speed, 1, 3) : 0);

    /// <summary>絵を縦横比を保って枠に収めた時の矩形。</summary>
    private Rect FaceRect()
    {
        double k = Math.Min(Bounds.Width / FaceW, Bounds.Height / FaceH);
        double w = FaceW * k, h = FaceH * k;
        return new Rect((Bounds.Width - w) / 2, (Bounds.Height - h) / 2, w, h);
    }

    private void Kick()
    {
        if (double.IsNaN(_angle)) { _angle = Target; InvalidateVisual(); return; }
        if (!_anim.IsEnabled) _anim.Start();
    }

    /// <summary>針を目標へ寄せる（1 コマで残りの 25%＝止まる手前でゆっくり・実物の針の重さ）。</summary>
    private void Step()
    {
        double d = Target - _angle;
        if (Math.Abs(d) < 0.3) { _angle = Target; _anim.Stop(); }
        else _angle += d * 0.25;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var p = e.GetPosition(this);
        var fr = FaceRect(); double k = fr.Width / FaceW;
        double cx = fr.X + PivotX * k, cy = fr.Y + PivotY * k, r = FaceR * k;
        double dx = p.X - cx, dy = p.Y - cy;
        if (dy > 0 || dx * dx + dy * dy > r * r) return;            // 弦より下・弧の外
        double deg = Math.Atan2(dx, -dy) * 180 / Math.PI;           // 真上＝0・時計回り（−90〜90）
        int order = (int)Math.Floor((deg + 90) / 45.0);             // 0＝Stopp・1〜3＝速さ
        Ordered?.Invoke(Math.Clamp(order, 0, 3));
        e.Handled = true;
    }

    public override void Render(DrawingContext ctx)
    {
        var rect = FaceRect();
        if (rect.Width < 4) return;
        double k = rect.Width / FaceW, s = 2 * FaceR * k;   // s＝弧の直径（針の長さと太さの物差し）
        _face ??= Controls.Pictures.Load(Controls.Pictures.Of("Gauge", "telegraph")) as Bitmap;
        if (_face is { } f)
            using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                ctx.DrawImage(f, new Rect(0, 0, f.PixelSize.Width, f.PixelSize.Height), rect);
        if (double.IsNaN(_angle)) _angle = Target;
        // 針：軸から扇の文字の手前まで（半径の 0.74）。黒い細身の針に真鍮の縁取り、根元は軸の座の下に隠れる
        var c = new Point(rect.X + PivotX * k, rect.Y + PivotY * k);
        double len = s * 0.5 * 0.70, baseW = s * 0.026;
        double a = _angle * Math.PI / 180;
        var dir = new Vector(Math.Sin(a), -Math.Cos(a));
        var nrm = new Vector(-dir.Y, dir.X);
        var tip = c + dir * len;
        var tail = c - dir * (s * 0.05);
        var g = new StreamGeometry();
        using (var gc = g.Open())
        {
            gc.BeginFigure(tail + nrm * (baseW * 0.6), true);
            gc.LineTo(c + nrm * baseW);
            gc.LineTo(tip);
            gc.LineTo(c - nrm * baseW);
            gc.LineTo(tail - nrm * (baseW * 0.6));
            gc.EndFigure(true);
        }
        ctx.DrawGeometry(NeedleBrush, NeedlePen, g);
        ctx.DrawEllipse(HubBrush, HubPen, c, s * 0.035, s * 0.035);   // 軸の頭（針の上）
    }

    private static readonly IBrush NeedleBrush = new SolidColorBrush(Color.FromRgb(0x1C, 0x16, 0x10));
    private static readonly IPen NeedlePen = new Pen(new SolidColorBrush(Color.FromRgb(0xB0, 0x8A, 0x3E)), 1.0);
    private static readonly IBrush HubBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xA2, 0x55));
    private static readonly IPen HubPen = new Pen(new SolidColorBrush(Color.FromRgb(0x5A, 0x40, 0x18)), 1.0);
}
