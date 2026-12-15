using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PriceOfBread.SimCore;

namespace PriceOfBread.App;

/// <summary>地図の政治塗り分け（作者指示2026-09-02）。所持州（本国州＋植民地）を種に**陸の上だけ**を同時に広げ、
/// 他国の塗りとぶつかった所で止める。
///
/// ── 上限距離（Vic風） ────────────────────────────────────────────────────
/// 無制限に広げると、シベリア・サハラ・北米内陸のような1783年の未領有地まで最寄り国の色で埋まる（EU4風）。
/// 上限＝<see cref="Places.MaxSpacingKm"/>＝**州を敷いたときの最長間隔と同じ値**（作者裁定）。
/// 州はその規約で置かれているので、同じ距離で打ち切れば「そこに置かれ得た未保有の州の領分」までは届かない。
/// ⚠新しい調整値を作らない＝規約の共有。値は SimCore 側の1本だけを読む。
///
/// ── 海を渡る割当（2026-10-23・作者指摘「四国やルソン島など、人がいた所が塗りから漏れている」）────────
/// 段1（陸だけを広げる）だけでは、**州の点が1つも無い陸の連結成分**は何色にもならなかった（旧 Relax の「海を渡らない」）。
/// 四国・海南島・ミンドロ島・ビサヤ諸島・キプロス・クレタ・マヨルカ、そして陸マスクの収縮で切れた半島
/// （ビコール・アヴァロン＝ニューファンドランド・クリミア・ペロポネソス・シェラン西部）がそれ。
/// 段2＝段1で塗られた陸の縁から海を渡り、**種が1つも無い連結成分**だけを塗る。
///   ・種のある成分（未領有の標的を持つボルネオ・スマトラ・ニューギニア・ニュージーランド、段1の上限で止まったシベリア等）には入らない＝未領有地と上限の規約はそのまま。
///
/// ── 未領有の標的（2026-12-15 作者「抽象対象は適当な色で塗ってください」）────────
/// 種は 2 組：[0, firstTier) が国（本国州・植民地）、[firstTier, Count) が未領有の標的（抽象勢力の植民地化標的）。
/// 標的は国が広げ終わった後に同じ上限で広げる＝国の塗りの絵と当たりは標的の有無で 1 格子も変わらない（旧＝当たりだけの種で塗らなかった・同じ順で広げていた）。
///   ・合計の上限は段1と同じ <see cref="Places.MaxSpacingKm"/>（海の上の距離も数える）。
///   ・1回の渡海は <see cref="StraitKm"/> まで（上陸で0へ戻す＝島伝いは渡れる）。⚠渡海は**実際の水**（陸路用マスク＝収縮なし）の上だけを数える
///     ＝収縮の帯（両岸1格子ずつ）は渡海に数えない＝値は実際の海峡の幅で読める。
///   ⚠表示だけ＝エンジンは何も読まない（その島の人口は、その国の州の share＝国の人口の取り分の中に元から入っている）。
///
/// ── 格子と真値 ────────────────────────────────────────────────────────────
/// <see cref="Landmask"/> と同じ 0.1°格子＝**見えている陸（背景SVGを焼いた物）と塗りの陸が同じ物**。
/// ⚠陸マスクは海岸線を1格子ぶん内側へ収縮させてある（航路判定の都合）ので、塗りは最後に1格子だけ膨らませて
///   見えている海岸まで戻す＝収縮の打ち消しであり、新しい余白ではない。
/// ⚠表示のみ＝ここで作った物をエンジンは一切読まない（塗りは観測であって領有ではない）。</summary>
public static class MapFill
{
    public readonly record struct Seed(double Lat, double Lon, Color Color, double Weight = 1.0, int Nation = -1, Color Edge = default);   // Color＝支配の持分で混ぜた色（無統治の分を除いて正規化・在地勢力の分は黒）／Weight＝1−無統治（0..1）。塗りの不透明度に掛ける＝無統治は透けて地図本来の色が見える／Nation・Edge＝国の番号と国の色（国の縁の帯・2026-11-28。Nation<0 は帯なし）

    public const double CellDeg = Landmask.Step;   // 0.1°（陸マスクと同じ）
    public const int Nx = 3600;                    // 表示は経度360°ぶん＝東西で巻く
    public static readonly int Ny = (int)Math.Round((MapData.LatTop - MapData.LatBottom) / CellDeg);
    private const double KmPerDeg = 111.32;        // 緯度1°の距離（子午線）
    /// <summary>塗りを海へにじませる格子の数（海の絵が上で切り落とす・2026-11-27）。</summary>
    private const int SeaBleed = 3;
    /// <summary>国の縁の帯の濃さ（縁の格子から内へ 1 格子ごと・国の色へ寄せる割合）。長さ＝帯の幅（格子＝約 0.56 地図の単位）。</summary>
    private static readonly double[] BandStrength = [0.95, 0.85, 0.65, 0.4, 0.18];
    /// <summary>国の縁の帯の不透明度。</summary>
    private const int BandAlpha = 205;
    /// <summary>帯の縁にしない穴の大きさの上限（格子）。一国だけに囲まれた、塗りの届かなかった陸の塊。</summary>
    private const int HoleCells = 400;
    private const byte FillAlpha = 150;           // 背景の陸色が透けて見える濃さ（2026-11-22 鮮やかに：105→150）
    /// <summary>段2の1回の渡海の上限（km・実際の水の上だけを数える）。
    /// ⚠渡海の長さは**合計の最短経路に沿って**測る（海峡の最も狭い所を選ぶとは限らない）＝実際の海峡の幅より長めに出る。
    /// 根拠＝1783年に同じ国の中で人が住んでいた島のうち、最も遠いものまで届く値（2026-10-23 に試作で上限100/150/200を比べた）。
    ///   届く：マヨルカ（スペイン）・クレタ（オスマン）・キプロス（オスマン）・ビサヤ（スペイン）・四国・海南島・サハリン南部。
    ///   150 ではマヨルカが、100 ではクレタも落ちる（キプロス・四国・海南島は100でも届く）。測った値は経路で変わるので島ごとの数字は書かない。
    ///   届かない（この値でも塗られない）：スヴァールバル・アゾレス・バミューダ・カナリア（モロッコの塗りは合計の上限で岸まで届かない）・バハマ。
    ///   ⚠塗りすぎ（無人の島）：ウランゲリ島・ノヴァヤゼムリャ南部がロシア色になる＝この値の代価として受け入れる。</summary>
    public const double StraitKm = 200.0;

    private static byte[]? _land;    // 表示格子の陸（0/1）。地図は不変なので一度だけ焼く
    private static byte[]? _roadLand; // 表示格子の陸路用マスク（収縮なし）。段2の渡海で「実際の水か」だけを読む
    private static int[]? _comp; private static int _compCount;   // 陸の連結成分（8近傍・東西で巻く＝Spread の歩き方と同じ）。不変なので一度だけ数える
    private static float[]? _sea;    // 段2の作業場＝いまの渡海の長さ（km）
    private static float[]? _dist; private static short[]? _own; private static byte[]? _px;   // 焼くときの作業場（使い回す）
    private static byte[]? _drawn;   // **描かれている**陸（背景ビットマップから読んだ0/1）。塗りはこの内側にだけ置く

    /// <summary>背景（世界地図）を焼いたときに、その絵から読み取った陸を渡す。
    /// ⚠陸マスクは航路判定用で**湖を陸として持つ**（湖は海ではない）ので、これが無いと湖が国色に染まる。
    /// 絵そのものを型紙にすれば、塗りは見えている陸の内側にぴったり収まる（海岸線の1格子ぶんのずれも同時に消える）。</summary>
    public static void SetDrawnLand(byte[] mask)
    {
        if (mask.Length == Nx * Ny) _drawn = mask;
    }

    /// <summary>格子の中心が絵の上で海・湖か（型紙が無い時は false）。境目の線を海岸まで伸ばすかの判定（Views/MapBorderLayer）。</summary>
    public static bool IsDrawnSea(int cell) => _drawn is { } d && (uint)cell < (uint)d.Length && d[cell] == 0;

    /// <summary>格子が陸マスク（海岸を 1 格子縮めた陸）の上か。国境の線を未領有の陸との間に引くかの判定（海岸の細い帯・入り江を国境にしない）。</summary>
    public static bool IsMaskLand(int cell) { var l = Land(); return (uint)cell < (uint)l.Length && l[cell] != 0; }

    private static byte[] Land()
    {
        if (_land is not null) return _land;
        var a = new byte[Nx * Ny];
        for (int iy = 0; iy < Ny; iy++)
        {
            double lat = MapData.LatTop - (iy + 0.5) * CellDeg;
            int row = iy * Nx;
            for (int ix = 0; ix < Nx; ix++)
                a[row + ix] = Landmask.IsLand(lat, MapData.LonLeft + (ix + 0.5) * CellDeg) ? (byte)1 : (byte)0;
        }
        return _land = a;
    }

    private static byte[] RoadLand()
    {
        if (_roadLand is not null) return _roadLand;
        var a = new byte[Nx * Ny];
        for (int iy = 0; iy < Ny; iy++)
        {
            double lat = MapData.LatTop - (iy + 0.5) * CellDeg;
            int row = iy * Nx;
            for (int ix = 0; ix < Nx; ix++)
                a[row + ix] = Landmask.IsLandForRoads(lat, MapData.LonLeft + (ix + 0.5) * CellDeg) ? (byte)1 : (byte)0;
        }
        return _roadLand = a;
    }

    /// <summary>陸の連結成分の番号（海＝-1）。8近傍・東西で巻く＝段1の Spread が歩ける範囲と同じ切れ目。</summary>
    private static int[] Comps(byte[] land)
    {
        if (_comp is not null) return _comp;
        int n = Nx * Ny;
        var comp = new int[n];
        Array.Fill(comp, -1);
        var stack = new Stack<int>(4096);
        int k = 0;
        for (int c0 = 0; c0 < n; c0++)
        {
            if (land[c0] == 0 || comp[c0] >= 0) continue;
            comp[c0] = k; stack.Push(c0);
            while (stack.Count > 0)
            {
                int c = stack.Pop();
                int iy = c / Nx, ix = c - iy * Nx;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int y2 = iy + dy;
                    if (y2 < 0 || y2 >= Ny) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int x2 = ix + dx; if (x2 < 0) x2 += Nx; else if (x2 >= Nx) x2 -= Nx;
                        int c2 = y2 * Nx + x2;
                        if (land[c2] != 0 && comp[c2] < 0) { comp[c2] = k; stack.Push(c2); }
                    }
                }
            }
            k++;
        }
        _compCount = k;
        return _comp = comp;
    }

    private static readonly object Gate = new();   // 作業場（下の使い回し配列）を守る＝セーブ読込で新旧2つのVMが重なっても混ざらない

    /// <summary>種から塗りを1枚焼く（重いのは呼び出し側が背景スレッドで回す）。種が無ければ null。
    /// ★地図の州○の廃止（作者裁定 F7・2026-09-28）：州の当たり（ホバー・クリック）は**この塗りの割り当てそのもの**で取る＝
    ///   <paramref name="hit"/>＝格子ごとの種の番号（-1＝海・塗られていない）。塗りと当たりが同じ規則の1本。
    ///   種の [0, firstTier) は国、[firstTier, Count) は未領有の標的＝国の取った格子には入らず、どの国も届かない陸だけを取る（冒頭の「未領有の標的」）。</summary>
    public static WriteableBitmap? Build(IReadOnlyList<Seed> seeds, int firstTier, out short[]? hit)
    {
        hit = null;
        if (seeds.Count == 0) return null;
        lock (Gate) return BuildCore(seeds, firstTier, out hit);
    }

    private static WriteableBitmap BuildCore(IReadOnlyList<Seed> seeds, int firstTier, out short[] hit)
    {
        int painted = seeds.Count;
        var land = Land();
        int n = Nx * Ny;
        // 作業配列は使い回す（1枚ずつしか焼かない＝呼び出し側が重ならないよう見張っている）。
        // ⚠30MB級の確保を領土が動くたびに繰り返すと大きなオブジェクトの山が荒れる＝毎回作らない。
        var dist = _dist ??= new float[n];
        var owner = _own ??= new short[n];
        var px = _px ??= new byte[n * 4];
        Array.Fill(dist, float.PositiveInfinity);
        Array.Fill(owner, (short)-1);
        Array.Clear(px);

        // 歩幅＝実距離（km）。南北は一定、東西は緯度で縮む（子午線の収束）＝格子数でなく距離で切るための最小限。
        float stepY = (float)(KmPerDeg * CellDeg);
        var stepX = new float[Ny];
        for (int iy = 0; iy < Ny; iy++)
            stepX[iy] = (float)(KmPerDeg * CellDeg * Math.Cos((MapData.LatTop - (iy + 0.5) * CellDeg) * Math.PI / 180.0));

        // 多源流ダイクストラ（1kmのバケツ）。最小の歩幅は表示北端（緯度82°）でも約1.5km＞1km＝
        // 押し込む先のバケツは必ず今より後ろ＝バケツ順の処理で厳密に最短が出る。
        double maxKm = Places.MaxSpacingKm;
        int nb = (int)Math.Ceiling(maxKm) + 2;
        var buckets = new List<int>?[nb];

        void Push(int cell, float d)
        {
            int b = (int)d;
            if (b >= nb) return;
            (buckets[b] ??= new List<int>(512)).Add(cell);
        }

        // 種の格子（-1＝表示の外／近くに陸が無い）。海へ丸められた港町は近くの陸へ吸着。段2の「種のある成分」もこの格子で数える。
        var seedCell = new int[seeds.Count];
        for (int si = 0; si < seeds.Count; si++)
        {
            int c = CellOf(seeds[si].Lat, seeds[si].Lon);
            if (c >= 0 && land[c] == 0) c = Nearest(c, c3 => land[c3] != 0);
            seedCell[si] = c;
        }

        // 種 [s0, s1) を置いて広げる。s0 より前の種が既に取った格子には入らない（s0=0 の1回目は制約なし）。2回目＝未領有の標的。
        void Spread(int s0, int s1)
        {
            for (int si = s0; si < s1; si++)
            {
                int c = seedCell[si];
                if (c < 0) continue;
                if (owner[c] >= 0) continue;   // 同じ格子に2つ目＝先着（決定論：種の並び順）
                dist[c] = 0f; owner[c] = (short)si; Push(c, 0f);
            }

            for (int b = 0; b < nb; b++)
            {
                var q = buckets[b];
                if (q is null) continue;
                for (int qi = 0; qi < q.Count; qi++)
                {
                    int c = q[qi];
                    float dc = dist[c];
                    if ((int)dc != b) continue;   // より短い距離で入れ直された古い項目
                    int iy = c / Nx, ix = c - iy * Nx;
                    short own = owner[c];
                    float sx = stepX[iy];
                    float sd = MathF.Sqrt(sx * sx + stepY * stepY);   // 斜めの実距離＝前線が45°の直線に折れない（4近傍だとひし形になる）
                    int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1;      // 東（端で巻く＝東西ループ）
                    int w2 = ix == 0 ? c + (Nx - 1) : c - 1;          // 西
                    Relax(e, dc + sx, own);
                    Relax(w2, dc + sx, own);
                    if (iy > 0)
                    {
                        Relax(c - Nx, dc + stepY, own);
                        Relax(e - Nx, dc + sd, own); Relax(w2 - Nx, dc + sd, own);
                    }
                    if (iy < Ny - 1)
                    {
                        Relax(c + Nx, dc + stepY, own);
                        Relax(e + Nx, dc + sd, own); Relax(w2 + Nx, dc + sd, own);
                    }
                }
                buckets[b] = null;   // 使い終わったバケツは捨てる（ピークメモリを抑える）
            }

            void Relax(int c2, float nd, short own)
            {
                if (!(nd <= maxKm)) return;     // 否定形＝NaNは広げない
                if (land[c2] == 0) return;      // 陸だけ（海は段2＝Hop だけが渡る）
                if (owner[c2] >= 0 && owner[c2] < s0) return;   // 前の回の種が取った格子＝未領有の標的は国の土地を奪わない
                if (!(nd < dist[c2])) return;
                dist[c2] = nd; owner[c2] = own; Push(c2, nd);
            }
        }

        Spread(0, firstTier);
        Spread(firstTier, painted);
        Hop();

        // 段2：段1で塗った陸の縁から海を渡り、種の無い連結成分だけを塗る（規約は冒頭の「海を渡る割当」）。
        // ⚠海の格子にも dist/owner を書く（渡った経路の記録）。塗りと当たりは陸の格子だけを読む（下の ownFinal の組み立て）＝海は塗られない。
        void Hop()
        {
            var comp = Comps(land);
            var road = RoadLand();
            var sea = _sea ??= new float[n];
            var seeded = new bool[_compCount];
            foreach (int c in seedCell) if (c >= 0 && comp[c] >= 0) seeded[comp[c]] = true;
            // 出発点＝国の種が取った陸のうち、8近傍に海がある格子（内陸から出ても縁を通る＝縁だけで足りる）。距離は段1の続き。
            //   未領有の標的は海を渡らない＝国の島の取り分は標的の有無で変わらない（冒頭の「未領有の標的」）。
            for (int c = 0; c < n; c++)
            {
                short o = owner[c];
                if (land[c] == 0 || o < 0 || o >= firstTier) continue;
                int iy = c / Nx, ix = c - iy * Nx;
                int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1, w2 = ix == 0 ? c + (Nx - 1) : c - 1;
                bool coast = land[e] == 0 || land[w2] == 0
                             || (iy > 0 && (land[c - Nx] == 0 || land[e - Nx] == 0 || land[w2 - Nx] == 0))
                             || (iy < Ny - 1 && (land[c + Nx] == 0 || land[e + Nx] == 0 || land[w2 + Nx] == 0));
                if (!coast) continue;
                sea[c] = 0f; Push(c, dist[c]);
            }
            for (int b = 0; b < nb; b++)
            {
                var q = buckets[b];
                if (q is null) continue;
                for (int qi = 0; qi < q.Count; qi++)
                {
                    int c = q[qi];
                    float dc = dist[c];
                    if ((int)dc != b) continue;
                    int iy = c / Nx, ix = c - iy * Nx;
                    short own = owner[c];
                    float sr = land[c] != 0 ? 0f : sea[c];   // 陸（縁・渡った先の島）に立てば渡海は0から
                    float sx = stepX[iy];
                    float sd = MathF.Sqrt(sx * sx + stepY * stepY);
                    int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1;
                    int w2 = ix == 0 ? c + (Nx - 1) : c - 1;
                    Step(e, dc, sx, sr, own);
                    Step(w2, dc, sx, sr, own);
                    if (iy > 0) { Step(c - Nx, dc, stepY, sr, own); Step(e - Nx, dc, sd, sr, own); Step(w2 - Nx, dc, sd, sr, own); }
                    if (iy < Ny - 1) { Step(c + Nx, dc, stepY, sr, own); Step(e + Nx, dc, sd, sr, own); Step(w2 + Nx, dc, sd, sr, own); }
                }
                buckets[b] = null;
            }

            void Step(int c2, float dc, float step, float sr, short own)
            {
                float nd = dc + step;
                if (!(nd <= maxKm)) return;                       // 合計は段1と同じ上限（否定形＝NaNは広げない）
                float nsr;
                if (land[c2] != 0)
                {
                    if (seeded[comp[c2]]) return;                 // 種のある成分には入らない（段1の結果・未領有の標的・上限の規約をそのまま守る）
                    nsr = 0f;
                }
                else
                {
                    nsr = road[c2] != 0 ? sr : sr + step;         // 実際の水の上だけを渡海に数える（収縮の帯は数えない）
                    if (!(nsr <= StraitKm)) return;
                }
                if (!(nd < dist[c2])) return;
                dist[c2] = nd; owner[c2] = own; sea[c2] = nsr; Push(c2, nd);
            }
        }

        var drawn = _drawn;
        // ★国境線（B1'・2026-09-05）：最終の持ち主（膨らませ後）を1本の配列に残し、東/南の隣が別の持ち主なら暗い画素にする＝国境が見える。
        //   海岸は型紙（背景の絵）が決めるので線を引かない（陸と海の色境界がそのまま海岸線）。
        // ★F7（2026-09-28）：この配列がそのまま州の当たりになる＝呼び出し側へ渡すので、焼くたびに新しく作る（UIが読んでいる間に次の1枚が書き換えない）。
        var ownFinal = new short[n];
        System.Array.Fill(ownFinal, (short)-1);
        for (int c = 0; c < n; c++)
        {
            if (drawn is not null && drawn[c] == 0) continue;   // 絵の上で海/湖の所は塗らない（型紙＝背景そのもの）
            short own = land[c] != 0 ? owner[c] : (short)-1;    // 陸の格子の持ち主だけ（海の格子の owner は段2の経路の記録）
            if (own < 0)
            {
                // 1格子ぶんの膨らませ＝陸マスクの収縮の打ち消し（見えている海岸まで塗る）。4近傍の**陸**で最も近い持ち主を借りる。
                int iy = c / Nx, ix = c - iy * Nx;
                float best = float.PositiveInfinity;
                int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1, w = ix == 0 ? c + (Nx - 1) : c - 1;
                if (land[e] != 0 && owner[e] >= 0 && dist[e] < best) { best = dist[e]; own = owner[e]; }
                if (land[w] != 0 && owner[w] >= 0 && dist[w] < best) { best = dist[w]; own = owner[w]; }
                if (iy > 0 && land[c - Nx] != 0 && owner[c - Nx] >= 0 && dist[c - Nx] < best) { best = dist[c - Nx]; own = owner[c - Nx]; }
                if (iy < Ny - 1 && land[c + Nx] != 0 && owner[c + Nx] >= 0 && dist[c + Nx] < best) { own = owner[c + Nx]; }
                if (own < 0) continue;
            }
            ownFinal[c] = own;
            var col = seeds[own].Color;
            int o = c * 4;
            // 支配度＝不透明度に掛ける（無統治の分は透明＝下の地図の色）。色は持分で混ぜ済み（国家＝持ち主・外国勢力＝各国・在地勢力＝黒）。Weight=1 で従来の不透明度。
            int a = (int)(FillAlpha * seeds[own].Weight);
            px[o] = (byte)(col.B * a / 255);       // プリマルチプライ済みBGRA
            px[o + 1] = (byte)(col.G * a / 255);
            px[o + 2] = (byte)(col.R * a / 255);
            px[o + 3] = (byte)a;
        }
        // ★国の縁の帯（2026-11-28 作者「国境の内側が自国の色になるように」・古い地図の手彩色の縁取り）：
        //   別の国・未領有・海と接する格子から内へ BandCells 格子を、支配度に関わらず国の色へ寄せる（縁ほど濃い）＝塗りが支配度で混ざっても国の形が読める。
        //   海へのにじませより前に塗る＝にじませが帯の色を海の下へ写し、海の絵の滑らかな海岸線まで帯が届く。当たり（ownFinal）は変えない。
        {
            int NationOf(int c) { short o = ownFinal[c]; return o >= 0 && o < painted ? seeds[o].Nation : -1; }   // 無統治で透けている州も国の内（帯は支配度に依らない）
            // 塗りの届かなかった小さな穴（州の塗りの上限で残った陸・一国だけに囲まれる）は縁にしない＝国の内側に帯の斑点を作らない
            var hole = new bool[n];
            {
                var seen = new bool[n]; var comp = new List<int>(); var stack = new Stack<int>();
                for (int c0 = 0; c0 < n; c0++)
                {
                    if (seen[c0] || ownFinal[c0] >= 0 || drawn is null || drawn[c0] == 0) continue;
                    comp.Clear(); stack.Push(c0); seen[c0] = true;
                    int only = -1; bool many = false;
                    while (stack.Count > 0)
                    {
                        int c = stack.Pop(); comp.Add(c);
                        int iy = c / Nx, ix = c - iy * Nx;
                        int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1, w = ix == 0 ? c + (Nx - 1) : c - 1;
                        for (int k = 0; k < 4; k++)
                        {
                            int c2 = k == 0 ? e : k == 1 ? w : k == 2 ? (iy > 0 ? c - Nx : -1) : (iy < Ny - 1 ? c + Nx : -1);
                            if (c2 < 0) continue;
                            if (ownFinal[c2] < 0 && drawn[c2] != 0) { if (!seen[c2]) { seen[c2] = true; stack.Push(c2); } continue; }
                            int nn = ownFinal[c2] >= 0 && ownFinal[c2] < painted ? seeds[ownFinal[c2]].Nation : -2;   // −2＝海・湖
                            if (nn == -2 && land[c2] != 0) continue;   // 湖は囲いの判定に数えない
                            if (only == -1) only = nn; else if (only != nn) many = true;
                        }
                    }
                    if (!many && only >= 0 && comp.Count <= HoleCells) foreach (int c in comp) hole[c] = true;
                }
            }
            var band = new byte[n];
            System.Array.Fill(band, byte.MaxValue);
            var front = new List<int>(); var next = new List<int>();
            for (int c = 0; c < n; c++)
            {
                int me = NationOf(c);
                if (me < 0) continue;
                int iy = c / Nx, ix = c - iy * Nx;
                int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1, w = ix == 0 ? c + (Nx - 1) : c - 1;
                bool Out(int c2) => NationOf(c2) != me && !hole[c2] && !(drawn is not null && drawn[c2] == 0 && land[c2] != 0);   // 湖（絵では水・陸マスクでは陸）は縁にしない＝内陸の湖のまわりに帯の輪を作らない
                if (Out(e) || Out(w) || (iy > 0 && Out(c - Nx)) || (iy < Ny - 1 && Out(c + Nx)))
                { band[c] = 0; front.Add(c); }
            }
            for (byte dd = 1; dd < BandStrength.Length && front.Count > 0; dd++)
            {
                next.Clear();
                foreach (int c in front)
                {
                    int me = NationOf(c);
                    int iy = c / Nx, ix = c - iy * Nx;
                    int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1, w = ix == 0 ? c + (Nx - 1) : c - 1;
                    void Grow(int c2) { if (band[c2] == byte.MaxValue && NationOf(c2) == me) { band[c2] = dd; next.Add(c2); } }
                    Grow(e); Grow(w);
                    if (iy > 0) Grow(c - Nx);
                    if (iy < Ny - 1) Grow(c + Nx);
                }
                (front, next) = (next, front);
            }
            for (int c = 0; c < n; c++)
            {
                if (band[c] >= BandStrength.Length) continue;
                var edge = seeds[ownFinal[c]].Edge;
                double t = BandStrength[band[c]];
                int o = c * 4;
                px[o] = (byte)Math.Round(px[o] * (1 - t) + edge.B * BandAlpha / 255.0 * t);
                px[o + 1] = (byte)Math.Round(px[o + 1] * (1 - t) + edge.G * BandAlpha / 255.0 * t);
                px[o + 2] = (byte)Math.Round(px[o + 2] * (1 - t) + edge.R * BandAlpha / 255.0 * t);
                px[o + 3] = (byte)Math.Round(px[o + 3] * (1 - t) + BandAlpha * t);
            }
        }
        // ★海へのにじませ（2026-11-27）：海の絵を塗りより上の層に置いた（MapPane の MapSea）＝塗りは海へはみ出してよく、海の絵の滑らかな海岸線が切り落とす。
        //   格子の中心が海の格子（型紙の海）と陸マスクの外の縁へ、4 近傍の塗られた格子の色を写す（SeaBleed 回）＝海岸線の内側の陸の画素を残さず塗る。
        //   当たり（ownFinal）と国境線は変えない。型紙が無い初回は何もしない。
        if (drawn is not null)
        {
            var add = new List<(int C, int From)>();
            for (int pass = 0; pass < SeaBleed; pass++)
            {
                add.Clear();
                for (int c = 0; c < n; c++)
                {
                    if ((drawn[c] != 0 && land[c] != 0) || px[c * 4 + 3] != 0) continue;   // 海の格子と、絵では陸でも陸マスクの外の縁（海岸の細い帯）だけ。陸マスクの内の未領有の陸へは広げない
                    int iy = c / Nx, ix = c - iy * Nx;
                    int e = ix == Nx - 1 ? c - (Nx - 1) : c + 1, w = ix == 0 ? c + (Nx - 1) : c - 1;
                    int from = px[e * 4 + 3] != 0 ? e : px[w * 4 + 3] != 0 ? w
                             : iy > 0 && px[(c - Nx) * 4 + 3] != 0 ? c - Nx
                             : iy < Ny - 1 && px[(c + Nx) * 4 + 3] != 0 ? c + Nx : -1;
                    if (from >= 0) add.Add((c, from));
                }
                foreach (var (c, from) in add) Buffer.BlockCopy(px, from * 4, px, c * 4, 4);
            }
        }
        // 国境線は塗りに焼かない（2026-11-27）：Views/MapBorderLayer が当たりの格子から滑らかな線を重ねる。
        hit = ownFinal;

        var bmp = new WriteableBitmap(new PixelSize(Nx, Ny), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var fb = bmp.Lock())
        {
            int rowBytes = Nx * 4;
            for (int iy = 0; iy < Ny; iy++)   // 行ごと＝確保側の行幅（RowBytes）が広い場合でもずれない
                System.Runtime.InteropServices.Marshal.Copy(px, iy * rowBytes, fb.Address + iy * fb.RowBytes, rowBytes);
        }
        return bmp;
    }

    /// <summary>uishot の計器（2026-12-15・作者「蝦夷地の上半分やシベリアの中ほどが塗られていない原因を調査」）：その点の格子が
    /// 陸マスク・絵の陸・陸の連結成分のどれに当たり、直近に焼いた 1 枚で誰がどの距離で取ったかを 1 行で返す。</summary>
    public static string Probe(double lat, double lon, short[]? hit)
    {
        int c = CellOf(lat, lon);
        if (c < 0) return "表示の外";
        lock (Gate)
        {
            var land = Land();
            var comp = Comps(land);
            string Dist(float d) => float.IsPositiveInfinity(d) ? "届かず" : $"{d:F0}km";
            return $"陸マスク={land[c]} 絵の陸={(_drawn is { } dr ? dr[c].ToString() : "無")} 成分={comp[c]} 種={(_own is { } o ? o[c] : -9)} 距離={(_dist is { } ds ? Dist(ds[c]) : "-")} 当たり={(hit is null ? -9 : hit[c])}";
        }
    }

    /// <summary>緯度経度→表示格子の番号。表示の緯度帯の外（極域）は -1。</summary>
    private static int CellOf(double lat, double lon)
    {
        if (!(lat < MapData.LatTop && lat > MapData.LatBottom)) return -1;   // 否定形＝NaNは外
        if (!double.IsFinite(lon)) return -1;
        int ix = (int)Math.Floor((lon - MapData.LonLeft) / CellDeg) % Nx;
        if (ix < 0) ix += Nx;
        int iy = (int)((MapData.LatTop - lat) / CellDeg);
        if (iy < 0 || iy >= Ny) return -1;
        return iy * Nx + ix;
    }

    /// <summary>★F7（2026-09-28）：州の当たり＝キャンバス座標（幅 MapWidth・高さ MapHeight の塗りの絵の上の点）→その画素の持ち主の種の番号（-1＝無し）。
    /// 塗られていない格子（海岸の町の座標・小島＝0.1°格子で海へ丸められた所）は、**種を陸へ吸着したのと同じ半径**で最寄りの持ち主を借りる
    /// ＝種の吸着と当たりが同じ規則（海岸の州名の上でも、その州に当たる）。</summary>
    public static int HitAt(short[] hit, double x, double y)
    {
        x %= MapData.MapWidth; if (x < 0) x += MapData.MapWidth;
        int ix = (int)(x * Nx / MapData.MapWidth), iy = (int)(y * Ny / MapData.MapHeight);
        if (!(ix >= 0 && ix < Nx && iy >= 0 && iy < Ny) || hit.Length != Nx * Ny) return -1;   // 否定形＝NaN も外
        int c = iy * Nx + ix;
        if (hit[c] < 0) { c = Nearest(c, c3 => hit[c3] >= 0); if (c < 0) return -1; }
        return hit[c];
    }

    /// <summary>近傍で条件を満たす最寄りの格子（半径5格子までの環）。種の陸への吸着（0.1°格子は海峡や小島を海へ丸める）と、州の当たりの両方が使う。
    /// 見つからなければ -1＝その種は捨てる／当たりは無し。</summary>
    private static int Nearest(int c, Func<int, bool> ok)
    {
        int iy0 = c / Nx, ix0 = c - iy0 * Nx;
        for (int r = 1; r <= 5; r++)
            for (int dy = -r; dy <= r; dy++)
            {
                int iy = iy0 + dy;
                if (iy < 0 || iy >= Ny) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Abs(dy) != r && Math.Abs(dx) != r) continue;   // 環の上だけ見る（内側は前の r で見た）
                    int ix = (ix0 + dx) % Nx;
                    if (ix < 0) ix += Nx;
                    int c2 = iy * Nx + ix;
                    if (ok(c2)) return c2;
                }
            }
        return -1;
    }
}
