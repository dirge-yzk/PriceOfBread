using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.Views;

/// <summary>
/// 地図の境目の線（2026-11-27：塗りの格子に焼いていた 1 格子幅の線をやめ、滑らかな線を重ねる）。
/// 塗りの当たりの格子（種の番号）で、隣り合う 2 つの格子の持ち主が違う所の格子の辺をつなぎ、辺の中点を結ぶ（段々が斜めの直線になる）。
/// 形は <see cref="BorderLines"/>＝塗りを焼き直した時だけ作り直す。線の太さは地図の単位（拡大で太る＝塗りや他の線と同じ）。
/// </summary>
public sealed class MapBorderLayer : Control
{
    /// <summary>線の太さ（地図の単位＝幅 2000 が経度 360°）。旧の焼き込みの線は 1 格子＝約 0.56。州の境目は細く薄く、国境は太く濃く（支配度で塗りが混ざっても国の形が読める）。</summary>
    private const double LineWidth = 0.3, NationWidth = 0.9;
    private static readonly IPen LinePen = new Pen(new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)), LineWidth, lineJoin: PenLineJoin.Round, lineCap: PenLineCap.Round);
    private static readonly IPen NationPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 20, 14, 8)), NationWidth, lineJoin: PenLineJoin.Round, lineCap: PenLineCap.Round);
    /// <summary>国境の芯（2026-11-28 作者「国境は 2 本の線で区切る」）：太い暗い線の中に明るい芯を通す＝暗い線が 2 本に見え、その外側に両国の色の帯（MapFill）が来る。</summary>
    private const double CoreWidth = 0.36;
    private static readonly IPen CorePen = new Pen(new SolidColorBrush(Color.FromArgb(235, 0xE6, 0xDA, 0xB4)), CoreWidth, lineJoin: PenLineJoin.Round, lineCap: PenLineCap.Round);

    public static readonly StyledProperty<BorderLines?> LinesProperty =
        AvaloniaProperty.Register<MapBorderLayer, BorderLines?>(nameof(Lines));

    public BorderLines? Lines
    {
        get => GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    static MapBorderLayer() => AffectsRender<MapBorderLayer>(LinesProperty);

    public MapBorderLayer() => IsHitTestVisible = false;

    // 幾何は東西 2 枚の複製で共有（2026-12-09・地形の模様と同じ）。鍵は Lines の参照。
    private static BorderLines? _builtFor;
    private static Geometry? _geo, _nationGeo;
    private static int _slowLogs;

    private static void Rebuild(BorderLines lines)
    {
        _builtFor = lines;
        _geo = Geo(lines.Paths);
        _nationGeo = Geo(lines.NationPaths);
    }

    private static Geometry Geo(List<(float[] Pts, bool Closed)> paths)
    {
        double sx = MapData.MapWidth / MapFill.Nx, sy = MapData.MapHeight / MapFill.Ny;
        var g = new StreamGeometry();
        using (var c = g.Open())
            foreach (var (pts, closed) in paths)
            {
                c.BeginFigure(new Point(pts[0] * sx, pts[1] * sy), false);
                for (int i = 2; i < pts.Length; i += 2) c.LineTo(new Point(pts[i] * sx, pts[i + 1] * sy));
                c.EndFigure(closed);
            }
        return g;
    }

    public override void Render(DrawingContext ctx)
    {
        if (Lines is not { } lines) return;
        if (!ReferenceEquals(lines, _builtFor)) Rebuild(lines);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (_geo is not null) ctx.DrawGeometry(null, LinePen, _geo);
        if (_nationGeo is not null) { ctx.DrawGeometry(null, NationPen, _nationGeo); ctx.DrawGeometry(null, CorePen, _nationGeo); }
        if (sw.ElapsedMilliseconds >= 8 && _slowLogs++ < 5) BootLog.Write($"⏱ 境目の線の描画 {sw.ElapsedMilliseconds}ms（点 {lines.Points}）");
    }
}

/// <summary>境目の折れ線（格子の座標・x, y を交互に並べた配列）。<see cref="MapFill"/> の当たりの格子から作る。</summary>
public sealed class BorderLines
{
    /// <summary>州の境目（同じ国の州どうし）。</summary>
    public List<(float[] Pts, bool Closed)> Paths { get; } = new();
    /// <summary>国境（別の国どうし・国と未領有の陸）。</summary>
    public List<(float[] Pts, bool Closed)> NationPaths { get; } = new();
    public int Points { get; private set; }

    /// <summary>境目の線を 2 種類作る。州の境目＝同じ国の州どうし（細い線）、国境＝別の国の州どうしと、国と未領有の陸の間（太い線・2026-11-28 作者「国単位で太い線で囲う」）。
    /// 塗る種は painted 未満。seedNation＝塗る種ごとの国の番号（未領有の標的は国の後ろに続く番号＝標的と国の間にも線を引く）。海岸（海から 2 格子以内）は国境にしない＝海岸線は海の絵が描く。
    /// 東西の端はつながない（地図は 2 枚並べて描く）。</summary>
    public static BorderLines Build(short[] hit, int painted, IReadOnlyList<int> seedNation)
    {
        var r = new BorderLines();
        int nx = MapFill.Nx, ny = MapFill.Ny, n = nx * ny;
        if (hit.Length != n || seedNation.Count < painted) return r;
        bool Painted(int s) => s >= 0 && s < painted;
        // 海の近く（海から 2 格子以内）＝未領有の陸と分ける（海岸の細い帯・海の格子は当たりが無い）
        var sea = new bool[n];
        for (int c = 0; c < n; c++) sea[c] = MapFill.IsDrawnSea(c);
        var near = new bool[n];
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                bool any = false;
                for (int dx = -2; dx <= 2 && !any; dx++) { int xx = x + dx; if (xx >= 0 && xx < nx && sea[y * nx + xx]) any = true; }
                near[y * nx + x] = any;
            }
        var nearSea = new bool[n];
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                bool any = false;
                for (int dy = -2; dy <= 2 && !any; dy++) { int yy = y + dy; if (yy >= 0 && yy < ny && near[yy * nx + x]) any = true; }
                nearSea[y * nx + x] = any;
            }
        // 2 つの格子の間の線の種類（0＝無し・1＝州の境目・2＝国境）
        int Kind(int a, int b)
        {
            int sa = hit[a], sb = hit[b];
            bool pa = Painted(sa), pb = Painted(sb);
            if (pa && pb) return sa == sb ? 0 : seedNation[sa] == seedNation[sb] ? 1 : 2;
            if (pa != pb) { int o = pa ? b : a; return nearSea[o] || !MapFill.IsMaskLand(o) ? 0 : 2; }   // 塗られた国と、海から離れた未領有の陸（陸マスクの上だけ＝海岸の帯・細い入り江は除く）
            return 0;
        }
        int vx = nx + 1;
        var v1 = new bool[vx * ny]; var h1 = new bool[nx * (ny + 1)];
        var v2 = new bool[vx * ny]; var h2 = new bool[nx * (ny + 1)];
        for (int y = 0; y < ny; y++)
        {
            int row = y * nx;
            for (int x = 0; x < nx; x++)
            {
                int c = row + x;
                if (x + 1 < nx) switch (Kind(c, c + 1)) { case 1: v1[y * vx + x + 1] = true; break; case 2: v2[y * vx + x + 1] = true; break; }
                if (y + 1 < ny) switch (Kind(c, c + nx)) { case 1: h1[(y + 1) * nx + x] = true; break; case 2: h2[(y + 1) * nx + x] = true; break; }
            }
        }
        r.Trace(v2, h2, r.NationPaths);   // 国境を先に（州の境目の端の判定は州の線だけで見る）
        r.Trace(v1, h1, r.Paths);
        return r;
    }

    /// <summary>辺の集まり（縦 v・横 h）を折れ線へ辿って list へ足す。</summary>
    private void Trace(bool[] v, bool[] h, List<(float[] Pts, bool Closed)> list)
    {
        int nx = MapFill.Nx, ny = MapFill.Ny, vx = nx + 1;
        // 格子点の次数（つながる辺の数）
        int Degree(int X, int Y)
        {
            int d = 0;
            if (Y > 0 && v[(Y - 1) * vx + X]) d++;
            if (Y < ny && v[Y * vx + X]) d++;
            if (X > 0 && h[Y * nx + X - 1]) d++;
            if (X < nx && h[Y * nx + X]) d++;
            return d;
        }
        // 格子点 (X, Y) から、まだ使っていない辺を 1 本取って消し、その先の格子点を返す（無ければ false）
        bool Take(ref int X, ref int Y)
        {
            if (Y > 0 && v[(Y - 1) * vx + X]) { v[(Y - 1) * vx + X] = false; Y--; return true; }
            if (Y < ny && v[Y * vx + X]) { v[Y * vx + X] = false; Y++; return true; }
            if (X > 0 && h[Y * nx + X - 1]) { h[Y * nx + X - 1] = false; X--; return true; }
            if (X < nx && h[Y * nx + X]) { h[Y * nx + X] = false; X++; return true; }
            return false;
        }
        // 元の次数（辿る前）。端（次数 1）で、まわりの格子に海があれば線を海岸の先まで伸ばす（海の絵が切り落とす）＝線が海岸の 1 格子手前で止まらない
        bool CoastEnd(int X, int Y)
        {
            if (Degree(X, Y) != 1) return false;
            for (int dy = -2; dy <= 1; dy++)   // 2 格子先まで（当たりの格子は海岸の細い帯を含まない＝端は海岸の 1 格子手前にある）
                for (int dx = -2; dx <= 1; dx++)
                {
                    int cx = X + dx, cy = Y + dy;
                    if (cx < 0 || cx >= nx || cy < 0 || cy >= ny) continue;
                    if (MapFill.IsDrawnSea(cy * nx + cx)) return true;
                }
            return false;
        }
        var coastEnds = new HashSet<(int, int)>();
        for (int Y = 0; Y <= ny; Y++)
            for (int X = 0; X <= nx; X++)
                if (CoastEnd(X, Y)) coastEnds.Add((X, Y));
        var walk = new List<(int X, int Y)>();
        void From(int X0, int Y0)
        {
            while (true)
            {
                walk.Clear();
                int X = X0, Y = Y0;
                walk.Add((X, Y));
                bool startCoast = coastEnds.Contains((X, Y));
                if (!Take(ref X, ref Y)) return;
                walk.Add((X, Y));
                while (!(X == X0 && Y == Y0) && Degree(X, Y) == 1 && Take(ref X, ref Y)) walk.Add((X, Y));   // 次数 2 の点（残り 1 本）だけを通り抜ける
                bool endCoast = Degree(X, Y) == 0 && coastEnds.Contains((X, Y));
                Add(list, walk, startCoast, endCoast);
            }
        }
        // 端と分かれ目（次数が 2 でない点）から先に、残りは輪
        for (int Y = 0; Y <= ny; Y++)
            for (int X = 0; X <= nx; X++)
            {
                int d = Degree(X, Y);
                if (d != 0 && d != 2) From(X, Y);
            }
        for (int Y = 0; Y <= ny; Y++)
            for (int X = 0; X <= nx; X++)
                if (Degree(X, Y) != 0) From(X, Y);
    }

    /// <summary>格子点の列 → 辺の中点を結んだ折れ線（両端の格子点は残す＝分かれ目で線がつながる）→ 間引き → 角を 1 回削る（Chaikin）。
    /// 海岸の端は向きのまま <see cref="CoastReach"/> 格子だけ伸ばす。</summary>
    private void Add(List<(float[] Pts, bool Closed)> list, List<(int X, int Y)> w, bool startCoast, bool endCoast)
    {
        bool closed = w.Count > 2 && w[0] == w[^1];
        var pts = new List<(float X, float Y)>(w.Count + 1);
        if (!closed) pts.Add((w[0].X, w[0].Y));
        for (int i = 0; i + 1 < w.Count; i++) pts.Add(((w[i].X + w[i + 1].X) * 0.5f, (w[i].Y + w[i + 1].Y) * 0.5f));
        if (!closed) pts.Add((w[^1].X, w[^1].Y));
        var keep = Simplify(pts, Tolerance);
        if (keep.Count < 2) return;
        keep = Chaikin(keep, closed);
        if (!closed && startCoast) keep[0] = Reach(keep[0], keep[1]);
        if (!closed && endCoast) keep[^1] = Reach(keep[^1], keep[^2]);
        var arr = new float[keep.Count * 2];
        for (int i = 0; i < keep.Count; i++) { arr[2 * i] = keep[i].X; arr[2 * i + 1] = keep[i].Y; }
        list.Add((arr, closed));
        Points += keep.Count;
    }

    /// <summary>間引きで許す外れ（格子の単位）。段々の中点の小さなジグザグ（約 0.3 格子）を消す大きさ。</summary>
    private const float Tolerance = 0.45f;
    /// <summary>海岸の端を伸ばす長さ（格子の単位）。塗りを海へにじませる幅（MapFill.SeaBleed）より短い。</summary>
    private const float CoastReach = 2.5f;

    private static (float X, float Y) Reach((float X, float Y) end, (float X, float Y) prev)
    {
        float dx = end.X - prev.X, dy = end.Y - prev.Y, len = MathF.Sqrt(dx * dx + dy * dy);
        return len < 1e-4f ? end : (end.X + dx / len * CoastReach, end.Y + dy / len * CoastReach);
    }

    /// <summary>角を 1 回削る（各辺の 1/4 と 3/4 の点へ置き換える）。開いた線は両端を残す。</summary>
    private static List<(float X, float Y)> Chaikin(List<(float X, float Y)> p, bool closed)
    {
        if (p.Count < 3) return p;
        var r = new List<(float X, float Y)>(p.Count * 2);
        if (!closed) r.Add(p[0]);
        int n = closed ? p.Count - (p[0] == p[^1] ? 1 : 0) : p.Count;
        int segs = closed ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            var a = p[i]; var b = p[(i + 1) % n];
            if (!closed && i == 0) { r.Add((0.25f * a.X + 0.75f * b.X, 0.25f * a.Y + 0.75f * b.Y)); continue; }
            if (!closed && i == segs - 1) { r.Add((0.75f * a.X + 0.25f * b.X, 0.75f * a.Y + 0.25f * b.Y)); continue; }
            r.Add((0.75f * a.X + 0.25f * b.X, 0.75f * a.Y + 0.25f * b.Y));
            r.Add((0.25f * a.X + 0.75f * b.X, 0.25f * a.Y + 0.75f * b.Y));
        }
        if (!closed) r.Add(p[^1]);
        return r;
    }

    /// <summary>Douglas–Peucker（許す外れ＝格子の単位）。</summary>
    private static List<(float X, float Y)> Simplify(List<(float X, float Y)> p, float tol)
    {
        if (p.Count <= 2) return p;
        var mark = new bool[p.Count];
        mark[0] = mark[^1] = true;
        var stack = new Stack<(int A, int B)>();
        stack.Push((0, p.Count - 1));
        float tol2 = tol * tol;
        while (stack.Count > 0)
        {
            var (a, b) = stack.Pop();
            float ax = p[a].X, ay = p[a].Y, dx = p[b].X - ax, dy = p[b].Y - ay, len2 = dx * dx + dy * dy;
            int best = -1; float bestD = tol2;
            for (int i = a + 1; i < b; i++)
            {
                float px = p[i].X - ax, py = p[i].Y - ay, d2;
                if (len2 == 0) d2 = px * px + py * py;
                else { float cr = px * dy - py * dx; d2 = cr * cr / len2; }
                if (d2 > bestD) { bestD = d2; best = i; }
            }
            if (best < 0) continue;
            mark[best] = true;
            stack.Push((a, best)); stack.Push((best, b));
        }
        var r = new List<(float X, float Y)>();
        for (int i = 0; i < p.Count; i++) if (mark[i]) r.Add(p[i]);
        return r;
    }
}
