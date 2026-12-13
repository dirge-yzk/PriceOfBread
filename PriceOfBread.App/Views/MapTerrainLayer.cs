using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.Views;

/// <summary>
/// 地図の地形の模様（2026-11-27 作者採択：案 A＝政治の塗りの上に薄く重ねる）。
/// 州の地形（<see cref="Region.Terrain"/>）ごとに、塗りの当たりの格子から切り抜いた形へ、地形のタイル（Assets/Terrain/＜名＞.png・黒一色の線）を敷き詰める。
/// 形は帯の集まり（<see cref="TerrainRuns"/>）＝塗りを焼き直した時だけ作り直す。平地は模様なし。
/// </summary>
public sealed class MapTerrainLayer : Control
{
    /// <summary>タイル 1 枚の大きさ（地図の仮想座標・幅 2000＝経度 360°）。</summary>
    private const double TileSize = 64;
    /// <summary>模様の濃さ（線は黒・下の国の色が読めるように薄く）。</summary>
    private const double InkOpacity = 0.35;
    /// <summary>描く座標の倍率。タイルの筆は層の座標の大きさで一度描かれてから地図の拡大で引き伸ばされる＝倍率 1 だと拡大でぎざぎざになる。
    /// 形もタイルも K 倍の座標で作り、描く時に 1/K へ戻す（タイル 1024 px ÷ 64＝16）。</summary>
    private const double K = TilePixels / TileSize;
    /// <summary>タイルの画像の大きさ（px）。筆の大きさを画像と同じにする＝縮めの中間の絵を作らずに画像をそのまま敷く。</summary>
    private const double TilePixels = 1024;

    public static readonly StyledProperty<TerrainRuns?> RunsProperty =
        AvaloniaProperty.Register<MapTerrainLayer, TerrainRuns?>(nameof(Runs));

    public TerrainRuns? Runs
    {
        get => GetValue(RunsProperty);
        set => SetValue(RunsProperty, value);
    }

    static MapTerrainLayer() => AffectsRender<MapTerrainLayer>(RunsProperty);

    public MapTerrainLayer() => IsHitTestVisible = false;

    // 幾何は東西 2 枚の複製で共有（2026-12-09 作者「FPSが低い」）：同じ Runs から部品ごとに 2 回組んでいた＝領土が変わるたびに UI スレッドで 2 倍。鍵は Runs の参照。
    private static TerrainRuns? _builtFor;
    private static readonly Geometry?[] _geo = new Geometry?[TerrainRuns.Count];
    private static IBrush?[]? _brushes;
    private static int _slowLogs;

    private static IBrush?[] Brushes()
    {
        if (_brushes is not null) return _brushes;
        var b = new IBrush?[TerrainRuns.Count];
        for (int t = 0; t < b.Length; t++)
        {
            string file = TerrainRuns.File((Terrain)t);
            if (file.Length == 0) continue;
            if (Controls.Pictures.Load(Controls.Pictures.Of("Terrain", file)) is not Bitmap bmp) continue;
            b[t] = new ImageBrush(bmp)
            {
                TileMode = TileMode.Tile,
                Stretch = Stretch.None,
                DestinationRect = new RelativeRect(0, 0, TileSize * K, TileSize * K, RelativeUnit.Absolute),
                Opacity = InkOpacity,
            };
        }
        return _brushes = b;
    }

    private static void Rebuild(TerrainRuns runs)
    {
        _builtFor = runs;
        double sx = K * MapData.MapWidth / MapFill.Nx, sy = K * MapData.MapHeight / MapFill.Ny;
        for (int t = 0; t < _geo.Length; t++)
        {
            var list = runs.Rects[t];
            if (list is null || list.Count == 0) { _geo[t] = null; continue; }
            var g = new StreamGeometry();
            using (var c = g.Open())
                foreach (var (x, y, w, h) in list)
                {
                    double x0 = x * sx, y0 = y * sy, x1 = (x + w) * sx, y1 = (y + h) * sy;
                    c.BeginFigure(new Point(x0, y0), true);
                    c.LineTo(new Point(x1, y0)); c.LineTo(new Point(x1, y1)); c.LineTo(new Point(x0, y1));
                    c.EndFigure(true);
                }
            _geo[t] = g;
        }
    }

    public override void Render(DrawingContext ctx)
    {
        if (Runs is not { } runs) return;
        if (!ReferenceEquals(runs, _builtFor)) Rebuild(runs);
        var brushes = Brushes();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using (ctx.PushTransform(Matrix.CreateScale(1 / K, 1 / K)))
        using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))   // 512 のタイルを縮めて敷く＝粗い補間だと線がぎざぎざになる
            for (int t = 0; t < _geo.Length; t++)
                if (_geo[t] is { } g && brushes[t] is { } b) ctx.DrawGeometry(b, null, g);
        if (sw.ElapsedMilliseconds >= 8 && _slowLogs++ < 5) BootLog.Write($"⏱ 地形の模様の描画 {sw.ElapsedMilliseconds}ms（帯 {runs.Total}）");
    }
}

/// <summary>地形ごとの帯（格子の (x, y, 幅, 高さ)）。<see cref="MapFill"/> の当たりの格子（種の番号）と、種ごとの地形から作る。
/// 横に同じ地形が続く所を 1 本の帯にし、真下の行が同じ範囲なら高さを伸ばす。</summary>
public sealed class TerrainRuns
{
    public const int Count = 7;   // Terrain の数
    public List<(int X, int Y, int W, int H)>?[] Rects { get; } = new List<(int, int, int, int)>?[Count];
    public int Total { get; private set; }

    public static string File(Terrain t) => t switch
    {
        Terrain.Mountain => "mountain",
        Terrain.Hill => "hill",
        Terrain.Forest => "forest",
        Terrain.Barren => "barren",
        Terrain.WaterMajor => "water_major",
        Terrain.WaterMinor => "water_minor",
        _ => "plain",   // 平地（2026-11-28 作者「平地だけが浮いている」＝軽い模様を敷く）
    };

    public static TerrainRuns Build(short[] hit, IReadOnlyList<Terrain> seedTerrain)
    {
        var r = new TerrainRuns();
        int nx = MapFill.Nx, ny = MapFill.Ny;
        if (hit.Length != nx * ny) return r;
        // 開いている帯：前の行の (x, 幅, 地形) → Rects の中の番号
        var open = new Dictionary<(int X, int W, int T), int>();
        var next = new Dictionary<(int X, int W, int T), int>();
        for (int y = 0; y < ny; y++)
        {
            next.Clear();
            int row = y * nx, x = 0;
            while (x < nx)
            {
                int s = hit[row + x];
                int t = s >= 0 && s < seedTerrain.Count ? (int)seedTerrain[s] : -1;   // −1＝種の無い格子（海・湖）＝模様なし（平地の 0 と分ける）
                int x0 = x;
                while (x < nx)
                {
                    int s2 = hit[row + x];
                    int t2 = s2 >= 0 && s2 < seedTerrain.Count ? (int)seedTerrain[s2] : -1;
                    if (t2 != t) break;
                    x++;
                }
                if (t < 0) continue;
                var key = (x0, x - x0, t);
                var list = r.Rects[t] ??= new();
                if (open.TryGetValue(key, out int idx)) { var e = list[idx]; list[idx] = (e.X, e.Y, e.W, e.H + 1); next[key] = idx; }
                else { list.Add((x0, y, x - x0, 1)); next[key] = list.Count - 1; r.Total++; }
            }
            (open, next) = (next, open);
        }
        return r;
    }
}
