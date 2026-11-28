using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace PriceOfBread.App.Views;
// Views/MapPane.axaml.cs ＝ 地図の欄（(501) 段2a：GameView.axaml.cs から地図の部分を**そのまま**移した。挙動は不変）。
// 地図中心UI（2026-06-29 再構成）：MapRoot（仮想2000×780＝MapData.MapWidth×MapHeight）に拡縮(Scale)＋移動(Translate)の RenderTransform を当てる。
// ホイール=カーソル中心ズーム／背景ドラッグ=パン。**縦はマップ外に出ない（クランプ）／横は東西ループ（折り返し）**。
// ★F7（2026-09-28）：州○を廃止＝州のホバー・クリックは**塗り分けのセル**で当てる（GameViewModel.MapHitAt）。押下は常にパンの始まりで、
//   動かさずに離したときだけクリック（他国植民地の狙い）。横ループは VM が層を2コピー描き、ここで translate.X を周期で折り返して継ぎ目なく繋ぐ。
public partial class MapPane : UserControl
{
    private readonly ScaleTransform _scale = new(1, 1);
    private readonly TranslateTransform _translate = new(0, 0);
    private bool _panning, _fitted;
    private Point _last;
    private const double MaxScale = 12.0;   // 過剰ズームの防止（20→6・2026-07-05）。★6→12（2026-08-31作者指示「解像度2倍＝2倍ズーム」）

    public MapPane()
    {
        InitializeComponent();
        MapRoot.RenderTransform = new TransformGroup { Children = { _scale, _translate } };
        MapRoot.RenderTransformOrigin = RelativePoint.TopLeft;
        MapHost.PointerWheelChanged += OnWheel;
        MapHost.PointerPressed += OnPressed;
        MapHost.PointerMoved += OnMoved;
        MapHost.PointerReleased += OnReleased;
        MapHost.PointerCaptureLost += (_, _) => _panning = false;   // 窓の外で離した・別のアプリへ移った＝離した知らせが来ない。パンが残るとホバーが効かなくなる
        MapHost.SizeChanged += OnHostSizeChanged;
        MapHost.PointerExited += (_, _) => { if (DataContext is ViewModels.GameViewModel vmx) vmx.MapHover = null; };   // 地図から離れたら左上パネルを閉じる
        MapHost.Focusable = true;
        DataContextChanged += (_, _) => _hoverGate.Reset();
        Loaded += OnMapLoaded;
        Unloaded += OnMapUnloaded;
        TryLoadWorldMap();
    }

    /// <summary>地図の箱の寸法と、自国の首都が箱のどこに映っているか（撮影の確かめ・設計 §9「地図の箱の大きさ」）。HomeView 後は首都が箱の中心に来る＝差が数画素以内なら、拡縮・パン・当たりが読む箱の寸法は箱に合っている。
    /// 横は東西ループ（周期 = 地図の幅 × 倍率）で折り返されるので、差は周期で最も近い値に直して出す。</summary>
    public string BoxReport()
    {
        double w = MapHost.Bounds.Width, h = MapHost.Bounds.Height;
        if (DataContext is not ViewModels.GameViewModel vm || vm.PlayerCapitalCanvas() is not { } cap) return $"地図の箱 {w:F0}×{h:F0}・首都なし";
        double s = _scale.ScaleX, period = MapData.MapWidth * s;
        double sx = cap.X * s + _translate.X, sy = cap.Y * s + _translate.Y;
        double dx = (sx - w / 2) % period; if (dx > period / 2) dx -= period; if (dx < -period / 2) dx += period;
        double dy = sy - h / 2;
        // 縦は地図が極を越えないクランプ（ClampAndWrap）で、高緯度の首都は箱の中心まで寄り切れない＝クランプの端に当たっていればずれではない
        bool yClamped = Math.Abs(_translate.Y) < 1e-6 || Math.Abs(_translate.Y - (h - MapData.MapHeight * s)) < 1e-6;
        string verdict = Math.Abs(dx) > 3 ? "　横が中心からずれている" : Math.Abs(dy) <= 3 ? "　中心に合っている" : yClamped ? "　横は中心・縦はクランプの端で寄り切れない" : "　縦が中心からずれている";
        return $"地図の箱 {w:F0}×{h:F0}・倍率 {s:F2}・首都の画面座標 ({sx:F0},{sy:F0})・箱の中心 ({w / 2:F0},{h / 2:F0})・差 ({dx:F1},{dy:F1}){verdict}";
    }

    /// <summary>地図の箱にキーの焦点を置く（スペースや数字キーが効く）。</summary>
    public void FocusHost() => MapHost.Focus();

    private ViewModels.GameViewModel? _vmHooked;   // CenterMap を購読したVM（解放用）

    private bool _homed;   // 自国センタリングを一度だけ実行
    private Size? _lastBox;   // 直前の箱の大きさ（大きさが変わったとき中心を保つ）

    private void OnMapLoaded(object? sender, RoutedEventArgs e)
    {
        // ツリー構築直後だと Border.Focus() が通らないことがあるので遅延実行。
        Dispatcher.UIThread.Post(() => MapHost.Focus(), DispatcherPriority.Loaded);
        if (_vmHooked is null && DataContext is ViewModels.GameViewModel vm) { _vmHooked = vm; vm.CenterMap += OnCenterMap; }
        Dispatcher.UIThread.Post(HomeView, DispatcherPriority.Background);   // レイアウト確定後に自国を中央へ
    }

    private void OnMapUnloaded(object? sender, RoutedEventArgs e)
    {
        _panning = false;
        if (_vmHooked is not null) { _vmHooked.CenterMap -= OnCenterMap; _vmHooked = null; }
    }

    // 地図の初期表示：自国が見やすい倍率にズームし、自国首都を画面中央へ。レイアウト未確定なら再試行。
    private void HomeView()
    {
        if (_homed) return;
        if (MapHost.Bounds.Width < 1 || MapHost.Bounds.Height < 1) { Dispatcher.UIThread.Post(HomeView, DispatcherPriority.Background); return; }
        double s = Math.Clamp(MinScale() * 2.2, MinScale(), MaxScale);
        _scale.ScaleX = _scale.ScaleY = s;
        _fitted = true;
        (DataContext as ViewModels.GameViewModel)?.SetMapFitScale(MinScale());   // 地名の表示閾値をフィット倍率基準に
        if (DataContext is ViewModels.GameViewModel vm && vm.PlayerCapitalCanvas() is { } p)
        {
            _translate.X = MapHost.Bounds.Width / 2 - p.X * s;
            _translate.Y = MapHost.Bounds.Height / 2 - p.Y * s;
        }
        else { _translate.X = MapHost.Bounds.Width / 2 - MapData.MapWidth * s / 2; _translate.Y = 0; }
        ClampAndWrap();
        (DataContext as ViewModels.GameViewModel)?.SetMapZoom(s, immediate: true);   // 即時補正＝初回描画（_mapZoom=1）と初期ズームの間の「一瞬大きい文字」を根絶。首都なし分岐でも適用
        _homed = true;
    }

    // 州ホバー：詳細を地図左上の固定パネルへ（ツールチップより長いリストを出せる）。
    // ★F7（2026-09-28）：当たりは塗り分けのセル＝カーソルの下に塗られている州／植民地（塗りと同じ割り当て・VM の MapHitAt）。
    //   州と州の境は塗りの境そのもの＝隣へ移れば持ち替え、海・塗られていない陸へ出れば閉じる（旧・○の縁の点滅止めの幅は不要＝境に隙間が無い）。
    private const double ClickSlop = 5.0;   // 押してから離すまでにこれ以内しか動かなければクリック（画面px）＝ドラッグのパンと分ける。値は旧・○のホバーの離脱幅を引き継ぐ
    private Point _pressAt;
    private readonly ViewModels.PointerMoveGate _hoverGate = new();

    private void HoverAt(PointerEventArgs e)
    {
        if (DataContext is not ViewModels.GameViewModel vm) return;
        var host = e.GetPosition(MapHost);
        if (!_hoverGate.Moved(host.X, host.Y)) return;   // 開始・読み込みの直後はポインタが実際に動くまで窓「州」の首都を上書きしない
        var p = e.GetPosition(MapRoot);   // キャンバス座標（拡縮・移動を織り込む）
        var (hover, region, _) = vm.MapHitAt(p.X, p.Y);
        if (!ReferenceEquals(vm.MapHover, hover)) vm.MapHover = hover;
        vm.SetRouteRegion(region);   // 2026-11-28：その州の貿易の経路だけを出す（窓「州」と同じ州）
    }

    // クリック（動かさずに離した）：他国の植民地＝狙いのトグル（02断線走査2026-07-28＝講和の優先割譲 Colony.PlayerInterest の書き手）。
    //   州の左クリックでは何もしない（ピン留めは2026-11-22に廃止）。
    private void ClickAt(PointerEventArgs e, bool left)
    {
        if (DataContext is not ViewModels.GameViewModel vm) return;
        var p = e.GetPosition(MapRoot);
        var (hover, region, aim) = vm.MapHitAt(p.X, p.Y);
        if (aim is not null) vm.ToggleColonyInterest(aim);
    }

    // 外交の行クリック：その国の座標（仮想キャンバス）が画面中央に来るよう translate を合わせる（ズームは維持）。
    private void OnCenterMap(double x, double y)
    {
        double s = _scale.ScaleX;
        _translate.X = MapHost.Bounds.Width / 2 - x * s;
        _translate.Y = MapHost.Bounds.Height / 2 - y * s;
        ClampAndWrap();
    }

    // スライダーの硬い上下限は Views/SliderLimit.cs（添付プロパティ）。

    // 生産ページ（ProdScroll のパン・ノード選択）のハンドラは Views/Pages/ProductionPage.axaml.cs にある。

    // 背景の世界地図：SVG（Assets/worldmap.svg）の全 <path> を Avalonia の Geometry に解析し、viewBox(2752.766×1537.631)→仮想(2000×780)へ
    // スケールして1枚のビットマップに焼く。それを東西ループ用に3枚（-2000/0/+2000）MapBackground に敷く。外部SVGライブラリに依存しない（描画安定）。
    /// <summary>海の絵の LOD（2026-09-06・2026-11-28 に段を 3→5）：地図の単位あたりの画素 Ss と絵。最後が焼いた元（5 倍）。
    /// 2026-11-28 計測：高品質（3 次）の補間で大きい絵を毎回縮めるのが地図の描画の半分以上だった＝補間を双線形（低）にし、
    /// 縮める比が 1.6 を超えないよう段を細かくした（双線形は 2 倍以上縮めると細い線が欠ける）。メモリ＝1.6 倍 約 16MB・3.5 倍 約 76MB が増えた分。</summary>
    private (double Ss, Bitmap Bmp)[]? _landLods;
    private static readonly double[] LandLodSs = [1.0, 1.6, 2.5, 3.5];
    private readonly Image?[] _landImgs = new Image?[2];
    private int _landLod = -1;   // _landLods の番号（-1＝未設定）

    /// <summary>倍率に応じて背景の解像度を選ぶ。画面1pxあたりの地図単位＝1/scale。焼きの倍率 ss は「地図1単位あたり ss px」なので、scale ≤ ss なら十分。</summary>
    private void ApplyLandLod()
    {
        if (_landLods is not { } lods) return;
        double s = _scale.ScaleX;
        int want = lods.Length - 1;   // 画面の画素密度（s）以上で最も小さい段（少しの拡大は許す）
        for (int k = 0; k < lods.Length; k++) if (lods[k].Ss >= s * 0.95) { want = k; break; }
        if (want == _landLod) return;
        _landLod = want;
        var src = lods[want].Bmp;
        foreach (var img in _landImgs) if (img is not null) img.Source = src;
        (DataContext as ViewModels.GameViewModel)?.SetMapLod(lods[want].Ss <= 1.0);   // 政治塗りも同じ帯で1倍の写しへ        ApplyGroundLod(s);
    }

    /// <summary>陸の下地＝羊皮紙の紙の地（2026-11-28・画像担当 Codex の依頼 01・1024px の継ぎ目なしのタイル）。
    /// 地図の単位 GroundTile ごとに 1 枚を敷く（2000 の約数＝東西の継ぎ目で絵がずれない）。補間は双線形（低）。絵が無い時は単色のまま。</summary>
    private const double GroundTile = 250;
    private (int Px, IBrush Brush)[]? _groundLods;
    private int _groundLod = -1;

    private void LoadGround()
    {
        if (Controls.Pictures.Load(Controls.Pictures.Of("Map", "parchment")) is not Bitmap src) return;
        // ⚠縮めた写し（256／512）は試したが、元の 1024 より描くのが重かった（2026-11-28 地形の模様で計測：写し 49ms／元 36ms）＝元の 1 枚だけ
        _groundLods = [(src.PixelSize.Width, GroundBrush(src))];
        RenderOptions.SetBitmapInterpolationMode(MapGround, BitmapInterpolationMode.LowQuality);
    }

    private static IBrush GroundBrush(Bitmap bmp) => new ImageBrush(bmp)
    {
        TileMode = TileMode.Tile,
        Stretch = Stretch.Fill,
        DestinationRect = new RelativeRect(0, 0, GroundTile, GroundTile, RelativeUnit.Absolute),
    };

    private void ApplyGroundLod(double scale)
    {
        if (_groundLods is not { } g) return;
        double need = GroundTile * scale / 1.6;   // 画面での 1 枚の大きさ÷1.6 以上の画素を持つ最も小さい写し
        int want = g.Length - 1;
        for (int k = 0; k < g.Length; k++) if (g[k].Px >= need) { want = k; break; }
        if (want == _groundLod) return;
        _groundLod = want;
        MapGround.Fill = g[want].Brush;
    }

    /// <summary>焼いた絵の縮小写し（起動時に1回）。地図単位あたり ss px。</summary>
    private static RenderTargetBitmap Downscale(Bitmap src, double ss)
    {
        int pw = (int)(MapData.MapWidth * ss), ph = (int)(MapData.MapHeight * ss);
        var rtb = new RenderTargetBitmap(new PixelSize(pw, ph), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            ctx.DrawImage(src, new Rect(0, 0, src.PixelSize.Width, src.PixelSize.Height), new Rect(0, 0, pw, ph));
        return rtb;
    }

    private void TryLoadWorldMap()
    {
        try
        {
            var swBake = System.Diagnostics.Stopwatch.StartNew();
            var bmp = BuildLandBitmap();
            BootLog.Write($"⏱ 背景の焼き {swBake.ElapsedMilliseconds}ms");   // A1（2026-09-05）：起動の最大コスト＝A2のキャッシュ判断の物差し
            if (bmp is null) { MapGround.Fill = new SolidColorBrush(SeaColor); return; }   // 海の絵が無い＝下地を海の色へ戻す（陸の形は出ない）
            // ★LOD（作者指示2026-09-06「マップスクロールがかなり重い」・実測＝全景のパンが 5倍焼き 174ms/フレーム・2倍 54ms＝縮小描画が支配的）：
            //   5倍の焼き（10000×3900）は寄った時だけ使い、引いた帯では同じ絵を 1倍／2.5倍へ縮小した写しを表示する（画面の画素密度を超える解像度は描かない）。
            //   写しは起動時に1回だけ作る（拡縮1回ずつ）。切替は ClampAndWrap（拡縮の全経路が通る）で倍率を見て行う。
            var swLod = System.Diagnostics.Stopwatch.StartNew();
            _landLods = LandLodSs.Select(ss => (ss, (Bitmap)Downscale(bmp, ss))).Append((Program.LandSS, bmp)).ToArray();
            BootLog.Write($"⏱ 海の絵の縮めた写し {_landLods.Length - 1} 枚 {swLod.ElapsedMilliseconds}ms");
            for (int k = 0; k <= 1; k++)   // ★2026-08-02：世界の複製は**2枚で足りる**。ClampAndWrap が translate.X を (−period, 0] に折り返し、period = 2000×scale ≥ viewport
            {
                var img = new Image { Source = _landLods[0].Bmp, Width = MapData.MapWidth, Height = MapData.MapHeight, Stretch = Stretch.Fill };
                RenderOptions.SetBitmapInterpolationMode(img, Program.LandInterp == "LowQuality" ? BitmapInterpolationMode.LowQuality : Program.LandInterp == "MediumQuality" ? BitmapInterpolationMode.MediumQuality : BitmapInterpolationMode.HighQuality);
                Canvas.SetLeft(img, k * MapData.MapWidth);
                Canvas.SetTop(img, 0);
                MapSea.Children.Add(img);
                _landImgs[k] = img;
            }
            _landLod = 0;
            try { LoadGround(); ApplyGroundLod(_scale.ScaleX); } catch (Exception ex) { BootLog.Write("陸の下地の読み込みに失敗: " + ex.Message); }
            ApplyLandLod();
        }
        catch { MapGround.Fill = new SolidColorBrush(SeaColor); /* 背景が出なくても地図の他の層とゲームは動く（致命的にしない） */ }
    }

    /// <summary>陸の色（下地の MapGround と同じ）と海の色（湖も同じ）。</summary>
    private static readonly Color LandColor = Color.FromRgb(0xAE, 0xA0, 0x76);
    private static readonly Color SeaColor = Color.FromRgb(0x16, 0x31, 0x4E);
    /// <summary>海岸沿いの線（2026-11-27・古い地図の描き方）：海岸からの距離（地図の単位＝幅 2000 が経度 360°）と色。外ほど海の色に近い。</summary>
    /// 最初の 1 本＝海岸線そのもの（2026-11-28 作者「国境線を海側にも＝領土を囲う」：暗い線で陸を縁取る。国の色の帯は MapFill が陸の側に塗る）。太さも地図の単位。
    private static readonly (double Dist, double Width, Color Color)[] CoastRings =
        [(0.16, 0.32, Color.FromRgb(0x14, 0x0E, 0x08)),
         (1.0, 0.22, Color.FromRgb(0x2A, 0x50, 0x73)), (2.2, 0.22, Color.FromRgb(0x22, 0x44, 0x66)), (3.6, 0.22, Color.FromRgb(0x1C, 0x3B, 0x5B))];

    /// <summary>背景の絵＝**陸を透かした海**（2026-11-27）。海の色・海岸沿いの線・湖を不透明に、陸を透明に焼く。陸の色は下地（MapGround）が出し、
    /// 政治の塗りと地形の模様はこの絵の下に入る＝塗りの格子の段々を SVG の滑らかな海岸線が切り落とす。</summary>
    private static Bitmap? BuildLandBitmap()
    {
        const double vbW = 2752.766, vbH = 1537.631;   // worldmap.svg の viewBox
        using var stream = AssetLoader.Open(new Uri("avares://PriceOfBread.App/Assets/worldmap.svg"));
        using var reader = new StreamReader(stream);
        var doc = XDocument.Parse(reader.ReadToEnd());

        // 陸＝明るいタン／湖＝海色。
        // ★2026-08-31作者指示：**国境線を消す**＝SVGは国ごとのパスなので、旧「海岸線の薄い暗線」は実際には現代の国境として
        //   見えていた（1783年の世界に現代国境は不適）。線は**陸と同色の縫い目埋め**へ＝隣接国パス間の1px隙間（AAシーム）を塞ぎつつ
        //   国境は不可視。海岸線は陸/海の色境界として自然に残る。
        var land = new SolidColorBrush(LandColor);
        var water = new SolidColorBrush(SeaColor);   // 湖は海と同色
        var coast = new Pen(land, 1.2);   // 同色ペン＝縫い目埋め（国境・海岸線の線は描かない）

        // 背景SVG自体の四隅の緯度（実測較正）。表示は MapData.LatTop..LatBottom にクロップするので、その緯度帯の viewBox y スライスだけ焼く（上下の空白除去）。
        const double svgLatTop = 98.0, svgLatBot = -100.0;
        double sliceTop = (svgLatTop - MapData.LatTop) / (svgLatTop - svgLatBot) * vbH;   // クロップ上端の viewBox y
        double sliceBot = (svgLatTop - MapData.LatBottom) / (svgLatTop - svgLatBot) * vbH;
        double sliceH = sliceBot - sliceTop;

        double ss = Program.LandSS;   // スーパーサンプル：既定5＝表示の5倍解像度で焼く（計測腕 --perf-ss で切替・2026-09-06）（約10000×3900・RAM≈156MB）。★3→5（2026-08-31作者指示＝ズーム上限12倍化でジャギー）
                                 //   ベクター源泉なので焼き解像度は定数1つ＝毎フレームコストは不変（GPUの1枚絵拡縮）・増えるのはロード時の焼きとRAMのみ
        int pw = (int)(MapData.MapWidth * ss), ph = (int)(MapData.MapHeight * ss);
        double scaleX = pw / vbW, scaleY = ph / sliceH;
        var paths = LandPaths(doc);
        if (paths.Count == 0) return null;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var rtb = new RenderTargetBitmap(new PixelSize(pw, ph), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        {
            ctx.FillRectangle(water, new Rect(0, 0, pw, ph));
            using (ctx.PushTransform(Matrix.CreateScale(scaleX, scaleY) * Matrix.CreateTranslation(0, -sliceTop * scaleY)))
                DrawLandPaths(ctx, paths, land, water, coast);
        }
        long msDraw = sw.ElapsedMilliseconds;
        CaptureDrawnLandMask(rtb, pw, ph);   // 政治の塗り分けの型紙＝いま焼いた絵から陸を読む（2026-09-02）。⚠陸を透かす前に読む（透かした後は陸が色を持たない）
        var sea = SeaOnly(rtb, pw, ph, ss);
        BootLog.Write($"⏱ 海の絵：描く {msDraw}ms・陸を透かして海岸沿いの線 {sw.ElapsedMilliseconds - msDraw}ms");
        return sea;
    }

    /// <summary>不透明に焼いた絵から陸を透かし、海岸沿いの線を描き足す。
    /// 陸の被覆 a を赤から読み（海・湖は赤が 0x16）、画素＝a×陸の色＋(1−a)×海の色 なので、プリマルチプライの (1−a)×海の色 ＝ 画素 − a×陸の色・不透明度 ＝ 1−a。
    /// 海岸沿いの線＝陸からの距離（半分の解像度の距離場を双線形で読む）が <see cref="CoastRings"/> の距離に近い海の画素を線の色へ寄せる。
    /// ⚠線を SVG の輪郭の太いペンで描くと焼きが約 1 秒延びた（2026-11-27 実測）＝距離場で描く。</summary>
    /// <summary>海の細い横線のタイル（地図の単位・2000 の約数＝東西の継ぎ目で線がずれない）と濃さ・色。</summary>
    private const double SeaLineTile = 125;
    private const double SeaLineInk = 0.32;
    private static readonly Color SeaLineColor = Color.FromRgb(0x0A, 0x1A, 0x2C);

    /// <summary>海の線のタイルを焼きの画素の大きさへ縮めて、不透明度だけの配列にする（無ければ null＝線なし）。</summary>
    private static byte[]? SeaLineTileAlpha(double ss, out int n)
    {
        n = Math.Max(1, (int)Math.Round(SeaLineTile * ss));
        if (Controls.Pictures.Load(Controls.Pictures.Of("Map", "sea_lines")) is not Bitmap src) return null;
        using var rtb = new RenderTargetBitmap(new PixelSize(n, n), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            ctx.DrawImage(src, new Rect(0, 0, src.PixelSize.Width, src.PixelSize.Height), new Rect(0, 0, n, n));
        var buf = new byte[n * n * 4];
        var h = System.Runtime.InteropServices.GCHandle.Alloc(buf, System.Runtime.InteropServices.GCHandleType.Pinned);
        try { rtb.CopyPixels(new PixelRect(0, 0, n, n), h.AddrOfPinnedObject(), buf.Length, n * 4); }
        finally { h.Free(); }
        var a = new byte[n * n];
        for (int i = 0; i < a.Length; i++) a[i] = buf[i * 4 + 3];
        return a;
    }

    private static WriteableBitmap SeaOnly(RenderTargetBitmap rtb, int pw, int ph, double ss)
    {
        byte[]? lines = null; int lineN = 1;
        try { lines = SeaLineTileAlpha(ss, out lineN); } catch (Exception ex) { BootLog.Write("海の線の読み込みに失敗: " + ex.Message); }
        var wb = new WriteableBitmap(new PixelSize(pw, ph), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var fb = wb.Lock())
        {
            rtb.CopyPixels(new PixelRect(0, 0, pw, ph), fb.Address, fb.RowBytes * ph, fb.RowBytes);
            nint addr = fb.Address; int rowBytes = fb.RowBytes;
            int sr = SeaColor.R; double span = LandColor.R - sr;
            int mid = (sr + LandColor.R) / 2;
            // 距離場（半分の解像度・単位は画素）。陸＝赤が中間より上。
            const int H = 2;
            int gw = pw / H, gh = ph / H;
            var dist = new float[gw * gh];
            System.Threading.Tasks.Parallel.For(0, gh, () => new byte[pw * 4], (gy, _, row) =>
            {
                System.Runtime.InteropServices.Marshal.Copy(addr + (nint)(gy * H) * rowBytes, row, 0, pw * 4);
                for (int gx = 0; gx < gw; gx++) dist[gy * gw + gx] = row[gx * H * 4 + 2] > mid ? 0f : 1e20f;
                return row;
            }, _ => { });
            DistanceField(dist, gw, gh);
            double maxD = 0;
            foreach (var (d, wd, _) in CoastRings) maxD = Math.Max(maxD, d + wd);
            float far = (float)(maxD * ss / H + 2);   // これより遠い所に線は無い（半分の解像度の画素）
            var rings = CoastRings.Select(r => (D: r.Dist * ss, Half: r.Width * ss / 2, C: r.Color)).ToArray();   // 距離と太さは焼きの画素
            System.Threading.Tasks.Parallel.For(0, ph, () => new byte[pw * 4], (y, _, row) =>
            {
                System.Runtime.InteropServices.Marshal.Copy(addr + (nint)y * rowBytes, row, 0, pw * 4);
                double fy = Math.Clamp((y + 0.5) / H - 0.5, 0, gh - 1.001);
                int y0 = (int)fy; double ty = fy - y0;
                int r0 = y0 * gw, r1 = Math.Min(y0 + 1, gh - 1) * gw;
                for (int x = 0, o = 0; x < pw; x++, o += 4)
                {
                    int r = row[o + 2];
                    if (r <= sr)
                    {
                        if (lines is not null)
                        {
                            // 海の細い横線（2026-11-28・画像担当 Codex の依頼 02）：タイルの不透明度ぶん線の色へ寄せる（海岸沿いの線はこの後で上に描く）
                            int la = lines[(y % lineN) * lineN + (x % lineN)];
                            if (la > 0)
                            {
                                double k = la / 255.0 * SeaLineInk;
                                row[o] = (byte)Math.Round(row[o] + (SeaLineColor.B - row[o]) * k);
                                row[o + 1] = (byte)Math.Round(row[o + 1] + (SeaLineColor.G - row[o + 1]) * k);
                                row[o + 2] = (byte)Math.Round(row[o + 2] + (SeaLineColor.R - row[o + 2]) * k);
                            }
                        }
                        double fx = Math.Clamp((x + 0.5) / H - 0.5, 0, gw - 1.001);
                        int x0 = (int)fx, x1 = Math.Min(x0 + 1, gw - 1); double tx = fx - x0;
                        float d00 = dist[r0 + x0], d01 = dist[r0 + x1], d10 = dist[r1 + x0], d11 = dist[r1 + x1];
                        if (d00 > far && d01 > far && d10 > far && d11 > far) continue;
                        double d = ((d00 * (1 - tx) + d01 * tx) * (1 - ty) + (d10 * (1 - tx) + d11 * tx) * ty) * H;   // 焼きの画素
                        foreach (var (rd, half, rc) in rings)
                        {
                            double cov = Math.Clamp(half + 0.5 - Math.Abs(d - rd), 0, 1);
                            if (cov <= 0) continue;
                            row[o] = (byte)Math.Round(row[o] + (rc.B - row[o]) * cov);
                            row[o + 1] = (byte)Math.Round(row[o + 1] + (rc.G - row[o + 1]) * cov);
                            row[o + 2] = (byte)Math.Round(row[o + 2] + (rc.R - row[o + 2]) * cov);
                            break;
                        }
                        continue;
                    }
                    double a = Math.Min(1.0, (r - sr) / span);
                    int alpha = (int)Math.Round(255 * (1 - a));
                    row[o] = (byte)Math.Clamp((int)Math.Round(row[o] - a * LandColor.B), 0, alpha);
                    row[o + 1] = (byte)Math.Clamp((int)Math.Round(row[o + 1] - a * LandColor.G), 0, alpha);
                    row[o + 2] = (byte)Math.Clamp((int)Math.Round(r - a * LandColor.R), 0, alpha);
                    row[o + 3] = (byte)alpha;
                }
                System.Runtime.InteropServices.Marshal.Copy(row, 0, addr + (nint)y * rowBytes, pw * 4);
                return row;
            }, _ => { });
        }
        return wb;
    }

    /// <summary>距離場（Felzenszwalb の 2 乗ユークリッド距離を列→行の 1 次元で 2 回）。入力＝陸 0・海 1e20、出力＝最も近い陸までの距離（画素）。</summary>
    private static void DistanceField(float[] g, int w, int h)
    {
        System.Threading.Tasks.Parallel.For(0, w, () => new float[h * 4 + 2], (x, _, buf) =>
        {
            for (int y = 0; y < h; y++) buf[y] = g[y * w + x];
            Edt1D(buf, h);
            for (int y = 0; y < h; y++) g[y * w + x] = buf[h + y];
            return buf;
        }, _ => { });
        System.Threading.Tasks.Parallel.For(0, h, () => new float[w * 4 + 2], (y, _, buf) =>
        {
            Array.Copy(g, y * w, buf, 0, w);
            Edt1D(buf, w);
            for (int x = 0; x < w; x++) g[y * w + x] = MathF.Sqrt(buf[w + x]);
            return buf;
        }, _ => { });
    }

    /// <summary>1 次元の 2 乗距離の下側包絡（buf[0..n)＝入力 f、buf[n..2n)＝出力、残りは作業域＝頂点 v と境 z）。</summary>
    private static void Edt1D(float[] buf, int n)
    {
        int fo = 0, d = n, v = 2 * n, z = 3 * n;   // z は n+1 個（buf の長さ 4n+2）
        int k = 0;
        buf[v] = 0; buf[z] = float.NegativeInfinity; buf[z + 1] = float.PositiveInfinity;
        for (int q = 1; q < n; q++)
        {
            float s;
            while (true)
            {
                int vk = (int)buf[v + k];
                s = ((buf[fo + q] + (float)q * q) - (buf[fo + vk] + (float)vk * vk)) / (2f * (q - vk));
                if (s > buf[z + k]) break;
                k--;   // z[0]＝−∞ なので k は 0 より下へ行かない
            }
            k++; buf[v + k] = q; buf[z + k] = s; buf[z + k + 1] = float.PositiveInfinity;
        }
        k = 0;
        for (int q = 0; q < n; q++)
        {
            while (buf[z + k + 1] < q) k++;
            int vk = (int)buf[v + k];
            buf[d + q] = (float)(q - vk) * (q - vk) + buf[fo + vk];
        }
    }

    /// <summary>SVG の陸/湖パスを読む（背景の焼きと陸マスクの焼き直しで**同じ**物を使う＝見えている陸と判定の陸が一致する）。</summary>
    private static System.Collections.Generic.List<(Geometry G, Matrix Tm, bool Lake)> LandPaths(XDocument doc)
    {
        var list = new System.Collections.Generic.List<(Geometry, Matrix, bool)>();
            foreach (var e in doc.Descendants().Where(e => e.Name.LocalName == "path"))
            {
                var d = (string?)e.Attribute("d");
                if (string.IsNullOrWhiteSpace(d)) continue;
                // クラスは path 自身か祖先 <g> にある。このSVGは多くの国を <g class="land coast jp"><path d=.../></g> で持つ
                // （子pathは無クラス）一方で中国等は <path class="land cn"> 直書き。両対応のため自身→祖先へ遡って最初のクラスを採る。
                string cls = "";
                for (XElement? n = e; n != null; n = n.Parent)
                {
                    var c = (string?)n.Attribute("class");
                    if (!string.IsNullOrEmpty(c)) { cls = c; break; }
                }
                if (cls.Contains("ocean") || cls.Contains("circle")) continue;   // 海の背景／極小島嶼の○マーカーは描かない
                bool isLake = cls.Contains("lake");
                // class付きで land/lake 以外（境界線等）は除外。**class無しのパス**（例：transform持ちのスーダン id="sd"）は陸として描く＝取りこぼし防止。
                if (cls.Length > 0 && !isLake && !cls.Contains("land")) continue;
                Geometry g;
                try { g = Geometry.Parse(d); } catch { continue; }
                // 一部の国（例：スーダン）は path/祖先に transform="matrix(...)" を持つ＝独自座標系。DrawGeometry は Geometry.Transform を見ないので、
                // その場で PushTransform して描く（地図全体スケールに合成）。適用しないと位置がずれて消える。
                list.Add((g, CumulativeTransform(e), isLake));
            }
        return list;
    }

    /// <summary>SVG の陸/湖パスを1本ずつ描く。戻り＝描いた本数。</summary>
    private static int DrawLandPaths(DrawingContext ctx, XDocument doc, IBrush land, IBrush water, Pen? coast) => DrawLandPaths(ctx, LandPaths(doc), land, water, coast);

    private static int DrawLandPaths(DrawingContext ctx, System.Collections.Generic.List<(Geometry G, Matrix Tm, bool Lake)> paths, IBrush land, IBrush water, Pen? coast)
    {
        foreach (var (g, tm, isLake) in paths)
        {
            var brush = isLake ? water : land;
            var pen = isLake ? null : coast;
            if (tm.IsIdentity) ctx.DrawGeometry(brush, pen, g);
            else using (ctx.PushTransform(tm)) ctx.DrawGeometry(brush, pen, g);
        }
        return paths.Count;
    }

    /// <summary>★陸マスクの焼き直し（2026-09-05）：`--bakemask <out.bin>`。0.1°格子（3600×1800）へ SVG を等距円筒で描き、
    /// 赤>青を陸として読み、海岸線を1格子収縮（4近傍のどれかが海なら陸としない＝SimCore/Landmask.cs の規約）して LSB 先で詰める。
    /// SVG の四隅緯度（svgLatTop=98/svgLatBot=−100）と経度（MapData.LonLeft..LonRight）は BuildLandBitmap と同じ較正値。
    /// 経度 180 を超える右端（〜193.6°）は −180 側へ折り返して2回描く。</summary>
    public static void BakeLandmask(string outPath, bool forRoads = false)
    {
        // forRoads（2026-09-05）＝**陸路用**の陸マスク：多数決・**収縮なし**（any-coverage は群島の湾を陸続きにするので使わない）。海岸線の収縮は海路（沿岸をかすめる航路）の
        //   ためのもので、陸路の判定に使うと幅1〜2格子の地峡（諫早・クラ）が消えて半島が島になる（実測＝長崎が北九州から届かない）。
        //   海路用（既定）は従来どおり多数決＋収縮1格子。
        const double vbW = 2752.766, vbH = 1537.631, svgLatTop = 98.0, svgLatBot = -100.0;
        const int Nx = 3600, Ny = 1800; const double Step = 0.1;
        using var stream = AssetLoader.Open(new Uri("avares://PriceOfBread.App/Assets/worldmap.svg"));
        using var reader = new StreamReader(stream);
        var doc = XDocument.Parse(reader.ReadToEnd());
        var land = new SolidColorBrush(Color.FromRgb(0xFF, 0x00, 0x00));
        var water = new SolidColorBrush(Color.FromRgb(0x00, 0x00, 0xFF));
        var rtb = new RenderTargetBitmap(new PixelSize(Nx, Ny), new Vector(96, 96));
        // SVG座標→格子：lon = LonLeft + x/vbW×360 → px = (lon+180)/Step；lat = svgLatTop − y/vbH×(svgLatTop−svgLatBot) → py = (90−lat)/Step
        double sx = 360.0 / vbW / Step, sy = (svgLatTop - svgLatBot) / vbH / Step;
        double tx = (MapData.LonLeft + 180.0) / Step, ty = (90.0 - svgLatTop) / Step;
        using (var ctx = rtb.CreateDrawingContext())
        {
            ctx.FillRectangle(water, new Rect(0, 0, Nx, Ny));
            foreach (double shift in new[] { 0.0, -Nx })   // 右端（lon>180）の折り返し
                using (ctx.PushTransform(Matrix.CreateScale(sx, sy) * Matrix.CreateTranslation(tx + shift, ty)))
                    DrawLandPaths(ctx, doc, land, water, null);
        }
        var raw = new byte[Nx * Ny];
        int stride = Nx * 4; var row = new byte[stride];
        var buf = System.Runtime.InteropServices.Marshal.AllocHGlobal(stride);
        try
        {
            for (int iy = 0; iy < Ny; iy++)
            {
                rtb.CopyPixels(new PixelRect(0, iy, Nx, 1), buf, stride, stride);
                System.Runtime.InteropServices.Marshal.Copy(buf, row, 0, stride);
                // BGRA：**赤が少しでも載れば陸**（AAの部分被覆も陸）。格子（11km）より狭い海峡（ジブラルタル14km・ズンド4km・ベルト16km）は
                //   両岸の被覆で潰れて陸になる＝旧マスクと同じ性質（Landmask.cs の注記「海峡は passages.json の通路が担う」）。次の収縮1格子で海岸線は戻る。
                for (int ix = 0; ix < Nx; ix++) raw[iy * Nx + ix] = row[ix * 4 + 2] > row[ix * 4] ? (byte)1 : (byte)0;   // 多数決（赤>青）。⚠陸路用も多数決＝「少しでも赤なら陸」は群島の湾（ゴナーヴ湾・クヴァルネル湾・インサイドパッセージ）を陸続きにした（実測2026-09-05）
            }
        }
        finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(buf); }
        var bits = new byte[(Nx * Ny + 7) / 8];
        int landCells = 0;
        for (int iy = 0; iy < Ny; iy++)
            for (int ix = 0; ix < Nx; ix++)
            {
                if (raw[iy * Nx + ix] == 0) continue;
                bool n = iy > 0 && raw[(iy - 1) * Nx + ix] != 0, s2 = iy < Ny - 1 && raw[(iy + 1) * Nx + ix] != 0;
                bool w = raw[iy * Nx + (ix + Nx - 1) % Nx] != 0, e = raw[iy * Nx + (ix + 1) % Nx] != 0;
                if (!forRoads && !(n && s2 && w && e)) continue;   // 収縮1格子（海路用のみ。極の行は隣が無い側を海扱い＝航行しないので影響なし）
                int idx = iy * Nx + ix; bits[idx >> 3] |= (byte)(1 << (idx & 7)); landCells++;
            }
        File.WriteAllBytes(outPath, bits);
        BootLog.Write($"bakemask: {outPath} 陸セル {landCells}");
    }

    // 焼いた背景から「描かれている陸」を MapFill の格子へ読み出す。陸色は赤>青・海/湖色は青>赤＝1本の判別式で足りる
    // （中間色のアンチエイリアス画素も濃い側へ倒れる）。⚠取れなければ何もしない＝塗りは陸マスクだけで出る（湖が薄く染まる）。
    private static void CaptureDrawnLandMask(RenderTargetBitmap rtb, int pw, int ph)
    {
        try
        {
            var mask = new byte[MapFill.Nx * MapFill.Ny];
            int stride = pw * 4;
            var row = new byte[stride];
            var buf = System.Runtime.InteropServices.Marshal.AllocHGlobal(stride);
            try
            {
                for (int iy = 0; iy < MapFill.Ny; iy++)
                {
                    int py = Math.Min(ph - 1, (int)((iy + 0.5) / MapFill.Ny * ph));
                    rtb.CopyPixels(new PixelRect(0, py, pw, 1), buf, stride, stride);
                    System.Runtime.InteropServices.Marshal.Copy(buf, row, 0, stride);
                    int mrow = iy * MapFill.Nx;
                    for (int ix = 0; ix < MapFill.Nx; ix++)
                    {
                        int o = Math.Min(pw - 1, (int)((ix + 0.5) / MapFill.Nx * pw)) * 4;   // BGRA
                        mask[mrow + ix] = row[o + 2] > row[o] ? (byte)1 : (byte)0;
                    }
                }
            }
            finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(buf); }
            MapFill.SetDrawnLand(mask);
        }
        catch { }
    }

    // path 自身→祖先の transform を合成（SVG。row-vector で path を先に適用＝M = Tpath * Tparent * …）。worldmap.svg は matrix(...) のみだが translate/scale も解釈。
    private static Matrix CumulativeTransform(XElement e)
    {
        var m = Matrix.Identity;
        for (XElement? n = e; n != null; n = n.Parent)
        {
            var t = (string?)n.Attribute("transform");
            if (!string.IsNullOrEmpty(t)) m *= ParseTransform(t);
        }
        return m;
    }

    private static Matrix ParseTransform(string t)
    {
        static double D(string s) => double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        static string[] Nums(string g) => g.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var mm = System.Text.RegularExpressions.Regex.Match(t, @"matrix\(([^)]+)\)");
        if (mm.Success) { var p = Nums(mm.Groups[1].Value); if (p.Length == 6) return new Matrix(D(p[0]), D(p[1]), D(p[2]), D(p[3]), D(p[4]), D(p[5])); }
        var tr = System.Text.RegularExpressions.Regex.Match(t, @"translate\(([^)]+)\)");
        if (tr.Success) { var p = Nums(tr.Groups[1].Value); return Matrix.CreateTranslation(D(p[0]), p.Length > 1 ? D(p[1]) : 0); }
        var sc = System.Text.RegularExpressions.Regex.Match(t, @"scale\(([^)]+)\)");
        if (sc.Success) { var p = Nums(sc.Groups[1].Value); return Matrix.CreateScale(D(p[0]), p.Length > 1 ? D(p[1]) : D(p[0])); }
        return Matrix.Identity;
    }

    // 最小倍率：マップが縦に画面を満たし、かつ横方向もループ用に viewport 幅を超える倍率（max(幅フィット, 高さフィット)）。
    /// <summary>全景（世界全体が入る倍率）へ引く。無人撮影が「州名が消えて国名が出る帯」を必ず撮れるようにするための入口
    /// （2026-09-02＝初期倍率は窓の大きさで決まり、実行ごとに閾値の上下どちらにも転ぶため）。ホイールのズームと同じ経路を使う。</summary>
    /// <summary>層ごとの描画の重さ（--uishot の計器・2026-11-28 作者「地図のスクロール・拡縮が滑らかでない」）：地図の欄を画面外の絵へ
    /// reps 回描き、全部・層を 1 つずつ隠した時の平均 ms を 1 行に書く（差＝その層の重さ）。画面外の描画（ソフトウェア）の値＝窓の GPU とは絶対値が違う。
    /// 他の処理で CPU が混む時があるので、同じ行の中の比で読む。</summary>
    public void BenchLayers(string label, int reps = 4)
    {
        var ps = new PixelSize(Math.Max(1, (int)MapHost.Bounds.Width), Math.Max(1, (int)MapHost.Bounds.Height));
        if (ps.Width < 2 || ps.Height < 2) return;
        using var rtb = new RenderTargetBitmap(ps, new Vector(96, 96));
        double Ms()
        {
            rtb.Render(MapHost);   // 1 回目は温め
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < reps; i++) rtb.Render(MapHost);
            return sw.Elapsed.TotalMilliseconds / reps;
        }
        var layers = new (string Name, Control C)[]
        {
            ("下地", MapBackground), ("塗り", MapPolitical), ("地形", MapTerrainCanvas), ("境目", MapBorderCanvas), ("海", MapSea), ("線", MapEdges), ("文字", MapLabelItems),
        };
        var parts = new List<string> { $"全部 {Ms():F1}" };
        foreach (var (name, c) in layers)
        {
            bool was = c.IsVisible;
            c.IsVisible = false;
            parts.Add($"{name}なし {Ms():F1}");
            c.IsVisible = was;
        }
        // 補間の比べ（海の絵・政治の塗り）：高品質（3 次）→中（双線形＋縮小の段の写し）→低
        Image[] fills = MapPolitical.Children.OfType<Image>().ToArray();
        foreach (var (tag, mode) in new[] { ("中", BitmapInterpolationMode.MediumQuality), ("低", BitmapInterpolationMode.LowQuality) })
        {
            var keepSea = _landImgs.Select(i => i is null ? BitmapInterpolationMode.Unspecified : RenderOptions.GetBitmapInterpolationMode(i)).ToArray();
            foreach (var i in _landImgs) if (i is not null) RenderOptions.SetBitmapInterpolationMode(i, mode);
            parts.Add($"海を{tag} {Ms():F1}");
            for (int k = 0; k < _landImgs.Length; k++) if (_landImgs[k] is { } i) RenderOptions.SetBitmapInterpolationMode(i, keepSea[k]);
            var keepFill = fills.Select(RenderOptions.GetBitmapInterpolationMode).ToArray();
            foreach (var i in fills) RenderOptions.SetBitmapInterpolationMode(i, mode);
            parts.Add($"塗りを{tag} {Ms():F1}");
            for (int k = 0; k < fills.Length; k++) RenderOptions.SetBitmapInterpolationMode(fills[k], keepFill[k]);
        }
        BootLog.Write($"⏱ 層の重さ[{label}]（倍率 {_scale.ScaleX:F2}・{ps.Width}×{ps.Height}・{reps}回の平均 ms） {string.Join(" ／ ", parts)}");
    }

    public void ZoomToWorld()
    {
        double s = MinScale();
        _scale.ScaleX = _scale.ScaleY = s;
        _translate.X = MapHost.Bounds.Width / 2 - MapData.MapWidth * s / 2;
        _translate.Y = 0;
        ClampAndWrap();
        (DataContext as ViewModels.GameViewModel)?.SetMapZoom(s, immediate: true);
    }

    // uishot 用（2026-09-05・B4検証）：画面中心を保ったままフィット倍率の factor 倍へ＝州名の帯を決定的に撮る。
    public void SetZoomFactor(double factorOfFit)
    {
        double s0 = _scale.ScaleX, s = MinScale() * factorOfFit;
        double cx = (MapHost.Bounds.Width / 2 - _translate.X) / s0, cy = (MapHost.Bounds.Height / 2 - _translate.Y) / s0;
        _scale.ScaleX = _scale.ScaleY = s;
        _translate.X = MapHost.Bounds.Width / 2 - cx * s;
        _translate.Y = MapHost.Bounds.Height / 2 - cy * s;
        ClampAndWrap();
        (DataContext as ViewModels.GameViewModel)?.SetMapZoom(s, immediate: true);
    }

    // 計測用（2026-09-06）：パン試験＝translate を動かす（ユーザーのドラッグと同じ経路）。
    public void PanBy(double dx, double dy) { _translate.X += dx; _translate.Y += dy; ClampAndWrap(); }

    private double MinScale()
        => Math.Max(MapHost.Bounds.Width / MapData.MapWidth, MapHost.Bounds.Height / MapData.MapHeight);

    private void OnHostSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (MapHost.Bounds.Width < 1 || MapHost.Bounds.Height < 1) return;
        // 箱の大きさが変わっても、映している中心は動かさない（地図が欄に畳まれて広さが変わる・分割の境目を動かす）。最初の大きさの決まりは HomeView が持つ。
        if (_homed && _lastBox is { } prev) { _translate.X += (MapHost.Bounds.Width - prev.Width) / 2; _translate.Y += (MapHost.Bounds.Height - prev.Height) / 2; }
        _lastBox = MapHost.Bounds.Size;
        (DataContext as ViewModels.GameViewModel)?.SetMapFitScale(MinScale());   // ウィンドウサイズでフィット倍率が変わる＝地名閾値も追従
        if (!_fitted)
        {
            double s = MinScale();
            _scale.ScaleX = _scale.ScaleY = s;
            _translate.X = MapHost.Bounds.Width / 2 - MapData.MapWidth * s / 2;   // 経度0を中央に
            _translate.Y = 0;
            _fitted = true;
        }
        else if (_scale.ScaleX < MinScale())   // ウィンドウ拡大で最小倍率を割ったら引き上げ
            _scale.ScaleX = _scale.ScaleY = MinScale();
        ClampAndWrap();
    }

    // ── キーでのカメラ（2026-11-28 作者「WASD をカメラ移動に」）：押している向きへ一定の速さで流す。離したら止まる。窓が非アクティブになったら全部離す。
    public enum PanKey { Up, Down, Left, Right }
    private readonly bool[] _panHeld = new bool[4];
    private DispatcherTimer? _panTimer;
    private readonly System.Diagnostics.Stopwatch _panClock = new();
    /// <summary>キーで流す速さ（画面の px／秒）。</summary>
    private const double PanSpeed = 900;

    public void SetPan(PanKey k, bool down)
    {
        _panHeld[(int)k] = down;
        bool any = _panHeld[0] || _panHeld[1] || _panHeld[2] || _panHeld[3];
        if (any && _panTimer is not { IsEnabled: true })
        {
            _panTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => PanStep());
            _panClock.Restart();
            _panTimer.Start();
        }
        else if (!any) _panTimer?.Stop();
    }

    public void ReleasePan() { for (int i = 0; i < 4; i++) _panHeld[i] = false; _panTimer?.Stop(); }

    private void PanStep()
    {
        double dt = Math.Min(0.1, _panClock.Elapsed.TotalSeconds);   // 引っかかった時に一度に飛ばない
        _panClock.Restart();
        double dx = (_panHeld[(int)PanKey.Left] ? 1 : 0) - (_panHeld[(int)PanKey.Right] ? 1 : 0);   // 左を押す＝地図が右へ動く（カメラが左へ）
        double dy = (_panHeld[(int)PanKey.Up] ? 1 : 0) - (_panHeld[(int)PanKey.Down] ? 1 : 0);
        if (dx == 0 && dy == 0) return;
        double len = Math.Sqrt(dx * dx + dy * dy);
        _translate.X += dx / len * PanSpeed * dt;
        _translate.Y += dy / len * PanSpeed * dt;
        ClampAndWrap();
    }

    // ホイール＝カーソル位置を固定点にしたズーム。
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.Delta.Y == 0) return;   // 横スクロール（タッチパッドの横方向）ではズームしない
        var p = e.GetPosition(MapHost);
        double target = _scale.ScaleX * (e.Delta.Y > 0 ? 1.15 : 1.0 / 1.15);
        double newScale = Math.Clamp(target, MinScale(), MaxScale);
        double factor = newScale / _scale.ScaleX;
        _translate.X = p.X - (p.X - _translate.X) * factor;   // カーソル下の内容点を固定
        _translate.Y = p.Y - (p.Y - _translate.Y) * factor;
        _scale.ScaleX = _scale.ScaleY = newScale;
        ClampAndWrap();
        if (DataContext is ViewModels.GameViewModel vmz) vmz.SetMapZoom(newScale);   // 文字のズーム補正（拡大しても文字が巨大化しない）
        e.Handled = true;
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        MapHost.Focus();   // 地図のどこかを押すたびにフォーカスを確保＝スペース/数字キーが効く
        if (e.Source is Button) return;
        _pressAt = e.GetPosition(MapHost);
        if (!e.GetCurrentPoint(MapHost).Properties.IsLeftButtonPressed)
        {
            ClickAt(e, left: false);   // 右/中ボタン＝パンしない＝押した時点でクリック（植民地の狙いだけ）
            return;
        }
        _panning = true;
        _last = _pressAt;
        e.Pointer.Capture(MapHost);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_panning && !e.GetCurrentPoint(MapHost).Properties.IsLeftButtonPressed) _panning = false;   // 押していないのにパン中＝離しを取り逃した
        if (!_panning) { HoverAt(e); return; }   // パン中は持ち替えない（地図が動いているだけ）
        var cur = e.GetPosition(MapHost);
        _translate.X += cur.X - _last.X;
        _translate.Y += cur.Y - _last.Y;
        _last = cur;
        ClampAndWrap();
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_panning)
        {
            var d = e.GetPosition(MapHost) - _pressAt;
            if (Math.Abs(d.X) <= ClickSlop && Math.Abs(d.Y) <= ClickSlop) ClickAt(e, left: true);
        }
        _panning = false;
        e.Pointer.Capture(null);
    }

    // 縦＝マップ外（極より上下）に出さないクランプ。横＝東西ループ（translate.X を地図1周期で折り返す。層は2コピーなので継ぎ目なし）。
    private void ClampAndWrap()
    {
        double s = _scale.ScaleX;
        double mapHpx = MapData.MapHeight * s, mapWpx = MapData.MapWidth * s;
        double hostH = MapHost.Bounds.Height, hostW = MapHost.Bounds.Width;
        if (hostH < 1 || hostW < 1) return;

        // 縦クランプ：地図が画面より高ければ端を越えさせない／低ければ中央寄せ（通常は MinScale で高さは満たされる）。
        _translate.Y = mapHpx <= hostH ? (hostH - mapHpx) / 2 : Math.Clamp(_translate.Y, hostH - mapHpx, 0);

        // 横ループ：translate.X を (-周期, 0] に折り返す。2コピー描画と周期≥viewport幅で常に継ぎ目なく覆う。
        double period = mapWpx;
        double tx = _translate.X % period;
        if (tx > 0) tx -= period;
        _translate.X = tx;
        ApplyLandLod();   // ★LOD（2026-09-06）：拡縮の全経路がここを通る
    }
}
