// GameViewModel.MapFill.cs ＝ 地図の政治塗り分け（作者指示2026-09-02）のVM側。
// 種（所持州＋植民地）を集めて MapFill へ渡し、焼き上がった1枚を地図の背景の上に敷く。
// ★F7（2026-09-28）：州○を廃止＝州のホバー・クリックは**この塗りの割り当て**（格子→種→州/植民地）で当てる（MapHitAt）。
// ⚠塗り自体の規約（陸を広げる・上限＝州配置の最長間隔・種の無い島へは海を渡る）は MapFill 側の説明を正とする。ここは「いつ焼き直すか」だけ。
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    [ObservableProperty] private WriteableBitmap? _politicalFill;
    /// <summary>地図の地形の模様の帯（2026-11-27 作者採択：案 A）。塗りと同じ当たりの格子から、塗りを焼き直す時に一緒に作る。</summary>
    [ObservableProperty] private Views.TerrainRuns? _mapTerrain;
    /// <summary>境目の線（2026-11-27・塗りに焼いていた格子の線の置き換え）。塗りと同時に差し替える。</summary>
    [ObservableProperty] private Views.BorderLines? _mapBorders;
    // ★支配度（2026-11-03 作者「支配度切り替えは廃止し、100%でない場合その分だけ塗りを黒くする」）：切替の釦と地図モードは廃止＝政治の塗りは常に支配度で暗くする（色だけ・アイコンなし）。
    // 支配度の暗さの刻み＝1/DominanceQ。**値も指紋も同じ量子化入力から作る**（量子化キャッシュの不変条件）。
    //   16 の根拠：DominanceSpeed=0.025（Coefficients.cs:2646）＞1/64 なので 64 刻みだとほぼ毎四半期 MapFill.Build（120ms級）が走る。1/16=0.0625 なら2〜3四半期に1回。
    private const int DominanceQ = 16;
    // ★政治塗りのLOD（2026-09-06・作者指示「マップスクロールがかなり重い」）：3600×1380 の塗りを引いた帯では 1倍（2000×780）の写しで描く。
    //   背景と同じ規則（View の ApplyLandLod が SetMapLod で知らせる）。写しは塗りが変わった時だけ作る（所有が変わる四半期のみ）。
    private Avalonia.Media.Imaging.RenderTargetBitmap? _politicalFillLo;
    private bool _mapLodLow = true;
    public Avalonia.Media.Imaging.Bitmap? PoliticalFillView => _mapLodLow && _politicalFillLo is not null ? _politicalFillLo : PoliticalFill;
    public void SetMapLod(bool low) { if (_mapLodLow == low) return; _mapLodLow = low; OnPropertyChanged(nameof(PoliticalFillView)); }
    partial void OnPoliticalFillChanged(WriteableBitmap? value)
    {
        _politicalFillLo = null;
        if (value is not null)
        {
            try
            {
                int pw = (int)MapData.MapWidth, ph = (int)MapData.MapHeight;
                var rtb = new Avalonia.Media.Imaging.RenderTargetBitmap(new Avalonia.PixelSize(pw, ph), new Avalonia.Vector(96, 96));
                using (var ctx = rtb.CreateDrawingContext())
                using (ctx.PushRenderOptions(new Avalonia.Media.RenderOptions { BitmapInterpolationMode = Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality }))
                    ctx.DrawImage(value, new Avalonia.Rect(0, 0, value.PixelSize.Width, value.PixelSize.Height), new Avalonia.Rect(0, 0, pw, ph));
                _politicalFillLo = rtb;
            }
            catch { _politicalFillLo = null; }
        }
        OnPropertyChanged(nameof(PoliticalFillView));
    }

    private ulong _fillSignature;   // 直近に焼いた「誰がどこを持っているか」の指紋（変わった時だけ焼き直す）
    // ★F7：州の当たり＝いま表示している1枚の割り当て（格子→種の番号）と、種の番号→州/植民地。塗りと同時に差し替える＝絵と当たりが食い違わない。
    //   Aim＝クリックで狙いを付けられる植民地（他国の植民地だけ＝旧・植民地○の Colony と同じ条件）。
    private short[]? _fillHit;
    //   Nation＝種の国の番号（国境の太い線・未領有の標的は国の後ろに続く番号）。地形の模様と境目の線を作り直すかの比べにも使う（RefreshPoliticalFill）。
    private List<(Region? Rg, Colony? Col, bool Aim, int Nation)>? _fillTargets;
    private bool _fillBusy;         // 焼いている最中（重なって走らせない）

    /// <summary>所有が変わっていなくても焼き直す。地図の背景（＝塗りの型紙）が用意できた直後に View から1回だけ呼ぶ
    /// ＝型紙の無いまま焼いた初回の1枚（湖が染まる）を、次の四半期を待たずに置き換える。</summary>
    public void RebuildPoliticalFill()
    {
        _fillSignature = 0;
        RefreshPoliticalFill(reshape: true);   // 型紙（陸と海のマスク）が変わった＝当たりが同じでも境目の線が変わりうる＝形も必ず作り直す
    }

    /// <summary>所有が変わっていれば塗りを焼き直す（四半期の地図更新から呼ぶ）。
    /// ⚠焼くのは背景スレッド＝征服や割譲の瞬間に時間が止まらない。種の採取だけはUIスレッドで行う
    /// （エンジンはUIスレッドで進む＝背景スレッドから World を読むと競合する）。</summary>
    private void RefreshPoliticalFill(bool reshape = false)
    {
        // 種＝active な本国州＋植民地（色は MapData.NationColor）＝UIに第二の所有データを置かない。
        var seeds = new List<MapFill.Seed>(384);
        var targets = new List<(Region? Rg, Colony? Col, bool Aim, int Nation)>(384);   // seeds と同じ並び＝種の番号→州/植民地と国の番号（国境の太い線・2026-11-28）
        ulong sig = 1469598103934665603UL;   // FNV-1a 64の初期値（指紋＝この実行の中だけで比べる）
        for (int ni = 0; ni < _sim.Nations.Count; ni++)
        {
            var w = _sim.Nations[ni].World;
            var col = MapData.NationColor(w.SelfPower?.Name ?? w.Region.Name, ni);
            foreach (var rg in w.Regions)
            {
                if (!MapData.CityCoords.TryGetValue(rg.Name, out var co)) continue;
                // ★州の色＝支配度の 4 区分（PopTables.RuleParts の 1 本・表の〈支配度〉の列と州の窓の半円と同じ定義）を混ぜる（2026-11-22 作者指示）：
                //   国家の分＝持ち主の国の色・外国勢力の分＝その外国の国ごとの色（Region.ForeignRulers・ForeignShares の持分）・在地勢力の分＝黒・無統治の分＝透明（不透明度に掛ける）。
                //   ⚠値も指紋も量子化した入力（DominanceQ 刻みの整数）から作る＝「焼き直さない」と「同じ絵」が一致する（量子化キャッシュの不変条件）。
                var rp = PriceOfBread.SimCore.Display.PopTables.RuleParts(rg);
                int qState = QuantShare(rp[0].Share), qLocal = QuantShare(rp[1].Share), qUngov = QuantShare(rp[3].Share);
                int qForeign = System.Math.Max(0, DominanceQ - qState - qLocal - qUngov);   // 4 区分の合計＝DominanceQ に保つ（丸めの差は外国勢力が受ける）
                double inv = 1.0 / DominanceQ;
                double cr = qState * inv * col.R, cg = qState * inv * col.G, cb = qState * inv * col.B;
                sig = Mix(Mix(Mix(Mix(sig, (ulong)rg.Name.GetHashCode()), (ulong)ni), (ulong)qState), (ulong)(qLocal * 64 + qUngov));
                if (qForeign > 0)
                {
                    var (fr, fg, fb, fsig) = ForeignMix(rg, qForeign);
                    cr += fr * inv; cg += fg * inv; cb += fb * inv;
                    sig = Mix(sig, fsig);
                }
                int qCover = DominanceQ - qUngov;
                double cover = qCover * inv;
                Avalonia.Media.Color mixed = qCover <= 0 ? default : Avalonia.Media.Color.FromRgb(ToByte(cr / cover), ToByte(cg / cover), ToByte(cb / cover));
                seeds.Add(new MapFill.Seed(co.Lat, co.Lon, mixed, cover, ni, col));
                targets.Add((rg, null, false, ni));
            }
            if (w.SelfPower is { } sp)
                foreach (var colony in sp.ColonyList)
                {
                    if (Math.Abs(colony.Latitude) < 1e-9 && Math.Abs(colony.Longitude) < 1e-9) continue;   // 座標未登録(0,0)＝ギニア湾の海上
                    seeds.Add(new MapFill.Seed(colony.Latitude, colony.Longitude, col, 1.0, ni, col));
                    targets.Add((null, colony, sp != _player.SelfPower, ni));
                    sig = Mix(Mix(sig, (ulong)(long)(colony.Latitude * 64 + colony.Longitude * 4096)), (ulong)ni);
                }
        }
        // 未領有の植民地化標的（抽象勢力＝Nation==null）＝国が広げ終わった後に広げる 2 組目の種（MapFill 冒頭の「未領有の標的」）。
        //   色＝勢力の名前から決まる淡い色（MapData.AbstractColor・2026-12-15 作者「抽象対象は適当な色で塗ってください」）。国の番号は国の後ろに続ける（縁の帯と境目の線）。
        int firstTier = seeds.Count;
        var tierNames = new List<string>();
        foreach (var p in _sim.Diplomacy.Powers)
        {
            if (p.Nation is not null) continue;
            int ai = _sim.Nations.Count + tierNames.Count;
            tierNames.Add(p.Name);
            var acol = MapData.AbstractColor(p.Name);
            foreach (var colony in p.ColonyList)
            {
                if (Math.Abs(colony.Latitude) < 1e-9 && Math.Abs(colony.Longitude) < 1e-9) continue;
                seeds.Add(new MapFill.Seed(colony.Latitude, colony.Longitude, acol, 1.0, ai, acol));
                targets.Add((null, colony, false, ai));
                sig = Mix(Mix(Mix(sig, (ulong)(long)(colony.Latitude * 64 + colony.Longitude * 4096)), 0xFFFFUL), (ulong)ai);
            }
        }
        int painted = seeds.Count;
        if (sig == _fillSignature) return;   // 領土も国も変わっていない＝焼き直さない（毎四半期の常のケース）
        if (_fillBusy) return;               // 前の1枚を焼いている最中＝指紋は更新せず次の更新で拾い直す
        _fillSignature = sig;
        _fillBusy = true;
        // 種ごとの地形（州は Region.Terrain・植民地は地名の地形＝places.json）。並びは seeds と同じ
        var seedTerrain = new Terrain[targets.Count];
        for (int i = 0; i < targets.Count; i++) seedTerrain[i] = targets[i].Rg is { } trg ? trg.Terrain : targets[i].Col is { } tcol ? Places.TerrainOf(tcol.Name) : Terrain.Plain;
        var seedNation = targets.Select(t => t.Nation).ToList();
        var nationNames = _sim.Nations.Select(nn => nn.World.SelfPower?.Name ?? nn.World.Region.Name).Concat(tierNames).ToArray();
        int year = _sim.Nations.Count > 0 ? _sim.Nations[0].World.Year : 0;
        // 地形の模様と境目の線は、当たりの格子・種の並び（州と植民地＝地形を決める）・種の国が前と同じなら前の形をそのまま使う（2026-12-17・本線の依頼の反証で採った）。
        //   支配度だけが動いた焼き直し（序盤に数秒おき）は塗りの濃さだけが変わり、当たりは変わらない（MapFill の種の重みは不透明度にだけ掛かる）＝形を作り直すと、
        //   参照が変わって UI のスレッドで帯 約 1.66 万本・点 約 4 万の形を作り直していた。型紙が変わった直後（reshape）は境目が陸と海のマスクも読むので必ず作り直す。
        var prevHit = _fillHit; var prevTerr = MapTerrain; var prevBorders = MapBorders;
        bool sameSeeds = !reshape && prevHit is not null && prevTerr is not null && prevBorders is not null && _fillTargets is { } prevTargets && prevTargets.Count == targets.Count;
        for (int i = 0; sameSeeds && i < targets.Count; i++)
        {
            var (a, b) = (targets[i], _fillTargets![i]);
            sameSeeds = ReferenceEquals(a.Rg, b.Rg) && ReferenceEquals(a.Col, b.Col) && a.Nation == b.Nation;
        }
        Task.Run(() =>
        {
            WriteableBitmap? bmp = null;
            short[]? hit = null;
            Views.TerrainRuns? terr = null;
            Views.BorderLines? borders = null;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try { bmp = MapFill.Build(seeds, firstTier, out hit); } catch { /* 塗りが出なくてもゲームは動く */ }
            if (sameSeeds && hit is not null && hit.AsSpan().SequenceEqual(prevHit))   // 同じ形＝同じ参照（描き直さない）
            {
                terr = prevTerr; borders = prevBorders;
                if (Program.UiShotDir is not null) BootLog.Write("uishot: 地図の塗りを焼き直し、地形の模様と境目の線は前の形のまま");
            }
            else
            {
                try { if (hit is not null) terr = Views.TerrainRuns.Build(hit, seedTerrain); } catch { /* 模様が出なくてもゲームは動く */ }
                try { if (hit is not null) borders = Views.BorderLines.Build(hit, painted, seedNation); } catch { /* 線が出なくてもゲームは動く */ }
            }
            if (sw.ElapsedMilliseconds >= 120) BootLog.Write($"⏱ 政治の塗り分け {sw.ElapsedMilliseconds}ms（種{seeds.Count}）");
            if (Program.UiShotDir is { } shotDir && hit is not null) DumpNationPairs(shotDir, hit, painted, seedNation, nationNames, year);
            Dispatcher.UIThread.Post(() =>
            {
                if (bmp is not null) { PoliticalFill = bmp; _fillHit = hit; _fillTargets = targets; MapTerrain = terr; MapBorders = borders; }
                _fillBusy = false;
                // 焼いている最中に来た頼み（型紙つきの焼き直し・領土の変化）は :135 で捨てられ指紋だけが残る＝終わりの後に拾う（指紋が同じなら :134 で帰る・閉じた後は呼ばない）
                if (!_timerStopped) RefreshPoliticalFill(reshape: _fillSignature == 0);
            });
        });
    }

    /// <summary>隣り合う国の組と境の長さ（格子の辺の数）を --uishot の場所へ書く（2026-11-28 国の色の作り直しの計器：隣どうしの色の差を外で数える）。
    /// 年ごとに 1 回だけ（nation_pairs_＜年＞.tsv）。</summary>
    private static readonly HashSet<int> _pairsDumped = new();
    private static void DumpNationPairs(string dir, short[] hit, int painted, List<int> seedNation, string[] names, int year)
    {
        lock (_pairsDumped) if (!_pairsDumped.Add(year)) return;
        try
        {
            int nx = MapFill.Nx, ny = MapFill.Ny;
            var count = new Dictionary<(int, int), int>();
            void Add(int a, int b)
            {
                int sa = hit[a], sb = hit[b];
                if (sa < 0 || sb < 0 || sa >= painted || sb >= painted) return;
                int na = seedNation[sa], nb = seedNation[sb];
                if (na == nb) return;
                var k = na < nb ? (na, nb) : (nb, na);
                count[k] = count.GetValueOrDefault(k) + 1;
            }
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    int c = y * nx + x;
                    Add(c, x == nx - 1 ? c - (nx - 1) : c + 1);
                    if (y + 1 < ny) Add(c, c + nx);
                }
            var lines = new List<string> { "a	b	edge" };
            foreach (var ((a, b), n) in count.OrderByDescending(kv => kv.Value)) lines.Add($"{names[a]}	{names[b]}	{n}");
            lines.Add("#nations	" + string.Join("	", names));
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, $"nation_pairs_{year}.tsv"), lines);
        }
        catch (Exception ex) { BootLog.Write("nation_pairs 失敗: " + ex.Message); }
    }

    /// <summary>★F7：地図のキャンバス座標（2000×780・東西の複製ぶんは折り返す）→そこに塗られている州／植民地。
    /// 当たりは塗りの画素そのもの＝見えている色の持ち主が返る（海岸の町・小島は種の吸着と同じ半径で最寄りの持ち主＝MapFill.HitAt）。海・未焼成は null。</summary>
    public (MapHoverInfo? Hover, Region? Region, Colony? AimColony) MapHitAt(double x, double y)
    {
        if (_fillHit is not { } hit || _fillTargets is not { } tg) return default;
        int s = MapFill.HitAt(hit, x, y);
        if (s < 0 || s >= tg.Count) return default;
        var t = tg[s];
        if (t.Rg is { } rg) return (ProvinceHoverOf(rg), rg, null);
        if (t.Col is { } col) return (ColonyHoverOf(col), null, t.Aim ? col : null);
        return default;
    }

    /// <summary>uishot 用（2026-12-15）：その点の塗りの格子の中身（MapFill.Probe）。</summary>
    public string ProbeFill(double lat, double lon) => MapFill.Probe(lat, lon, _fillHit);

    /// <summary>uishot 用（2026-10-23）：緯度経度を画面の中央へ（島の塗りの無人の確かめ）。</summary>
    public void CenterOnLatLon(double lat, double lon) { var (x, y) = MapData.Project(lat, lon); CenterMap?.Invoke(x, y); }

    private static byte ToByte(double v) => (byte)System.Math.Round(!(v > 0) ? 0 : v < 255 ? v : 255);   // ⚠NaN は 0 へ（否定形）
    private static int QuantShare(double share) { if (!(share > 0)) return 0; if (!(share < 1)) return DominanceQ; return (int)(share * DominanceQ); }

    /// <summary>国名→色（模型国の並びの番号を代替の番号に使う＝国の塗りと同じ色）。見つからない名前は名前の文字列から決める。</summary>
    internal Avalonia.Media.Color NationColorByName(string name)
    {
        for (int ni = 0; ni < _sim.Nations.Count; ni++)
        {
            var w = _sim.Nations[ni].World;
            if ((w.SelfPower?.Name ?? w.Region.Name) == name) return MapData.NationColor(name, ni);
        }
        return MapData.NationColor(name, name.Length);
    }

    /// <summary>B148：持ち分の持ち主の鍵（Region.ForeignRulers＝構築時の名 BaseName）→今の表示名と色。名乗った国（変名）は BaseName か Name で探して本国と同じ名と色を返す。
    /// 見つからない鍵（消えた国・抽象の勢力）は鍵のまま・名前から決めた色（旧と同じ）。先例は FindPower（GameViewModel.Law.cs）。</summary>
    private (string Name, Avalonia.Media.Color Color) ForeignRulerOf(string key)
        => FindPower(key) is { } p ? (Lbl(p), NationColorByName(p.Name)) : (key, NationColorByName(key));

    /// <summary>外国勢力の分（qForeign/DominanceQ）を、持分の比で外国ごとの色へ按分した色の和（0..255×その分）と指紋。持ち主の内訳が無いときは黒。</summary>
    private (double R, double G, double B, ulong Sig) ForeignMix(Region rg, int qForeign)
    {
        double total = 0;
        int n = System.Math.Min(rg.ForeignRulers.Length, rg.ForeignShares.Length);
        for (int k = 0; k < n; k++) if (rg.ForeignShares[k] > 0 && !string.IsNullOrEmpty(rg.ForeignRulers[k])) total += rg.ForeignShares[k];
        if (!(total > 0)) return (0, 0, 0, 0xF0F0UL);
        double r = 0, g = 0, b = 0; ulong sg = 0xF1F1UL;
        for (int k = 0; k < n; k++)
        {
            if (!(rg.ForeignShares[k] > 0) || string.IsNullOrEmpty(rg.ForeignRulers[k])) continue;
            int qk = (int)(rg.ForeignShares[k] / total * qForeign * 8);   // 指紋の刻み＝按分の 1/8（値も同じ整数から作る）
            double f = qk / 8.0;                                          // DominanceQ 刻みの分
            var c = ForeignRulerOf(rg.ForeignRulers[k]).Color;   // B148：変名した国の今の色（旧は BaseName で今の名を引いて外れ、名前から決めた別の色になった）
            r += f * c.R; g += f * c.G; b += f * c.B;
            sg = Mix(Mix(Mix(sg, (ulong)rg.ForeignRulers[k].GetHashCode()), ((ulong)c.R << 16) | ((ulong)c.G << 8) | c.B), (ulong)qk);   // 指紋に引き直した色を混ぜる（国が名乗って色が替われば塗りを焼き直す）
        }
        return (r, g, b, sg);
    }

    private static ulong Mix(ulong h, ulong v) => (h ^ v) * 1099511628211UL;   // FNV-1a 64
}
