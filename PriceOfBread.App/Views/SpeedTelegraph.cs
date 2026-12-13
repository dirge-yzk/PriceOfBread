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
/// 握り付きのレバーをコードで描いて回す。軸＝絵の (512, 560)。扇（各 45°）の中央＝真上を 0° として Stopp −67.5°・Langsame Fahrt −22.5°（速さ 1）・
/// Halbe Fahrt 22.5°（速さ 2）・Volle Fahrt 67.5°（速さ 3）。
/// 扇を押す＝その速さで進める（Stopp＝止める）。キーの 1〜3（2026-12-09 作者・12-06 の F1〜F3 から戻した）・スペース（GameView）。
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
        double k = rect.Width / FaceW;
        _face ??= Controls.Pictures.Load(Controls.Pictures.Of("Gauge", "telegraph")) as Bitmap;
        if (_face is { } f)
            using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                ctx.DrawImage(f, new Rect(0, 0, f.PixelSize.Width, f.PixelSize.Height), rect);
        if (double.IsNaN(_angle)) _angle = Target;
        // レバー：軸から文字盤の縁の外まで伸びる握り付きの棒（機関の速度指示器の形）。先は部品の外枠の中に収める（半径 1.12×弧）
        var c = new Point(rect.X + PivotX * k, rect.Y + PivotY * k);
        double R = FaceR * k, len = R * 1.12, w = Math.Max(2.0, R * 0.05);
        double a = _angle * Math.PI / 180;
        var dir = new Vector(Math.Sin(a), -Math.Cos(a));
        var tail = c - dir * (R * 0.10);
        var gripFrom = c + dir * (len * 0.74);
        var tip = c + dir * len;
        // 棒（真鍮の縁取り→黒い芯）
        ctx.DrawLine(new Pen(ShaftEdge, w + 2, lineCap: PenLineCap.Round), tail, gripFrom);
        ctx.DrawLine(new Pen(ShaftBrush, w, lineCap: PenLineCap.Round), tail, gripFrom);
        // 握り（太い木の持ち手）と先の玉
        ctx.DrawLine(new Pen(ShaftEdge, w * 2.4 + 2, lineCap: PenLineCap.Round), gripFrom, tip);
        ctx.DrawLine(new Pen(GripBrush, w * 2.4, lineCap: PenLineCap.Round), gripFrom, tip);
        ctx.DrawLine(new Pen(GripShine, Math.Max(1.0, w * 0.5), lineCap: PenLineCap.Round), gripFrom + dir * (len * 0.04), tip - dir * (len * 0.04));
        ctx.DrawEllipse(HubBrush, HubPen, c, R * 0.075, R * 0.075);   // 軸の頭（レバーの上）
    }

    private static readonly IBrush ShaftBrush = new SolidColorBrush(Color.FromRgb(0x1C, 0x16, 0x10));
    private static readonly IBrush ShaftEdge = new SolidColorBrush(Color.FromRgb(0xB0, 0x8A, 0x3E));
    private static readonly IBrush GripBrush = new SolidColorBrush(Color.FromRgb(0x5A, 0x2A, 0x14));
    private static readonly IBrush GripShine = new SolidColorBrush(Color.FromArgb(0x70, 0xE0, 0xB0, 0x70));
    private static readonly IBrush HubBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xA2, 0x55));
    private static readonly IPen HubPen = new Pen(new SolidColorBrush(Color.FromRgb(0x5A, 0x40, 0x18)), 1.0);
}
