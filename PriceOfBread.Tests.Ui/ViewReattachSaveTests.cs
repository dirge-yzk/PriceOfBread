using System.Reflection;
using PriceOfBread.App;
using PriceOfBread.App.Layout;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>(2219) 画面の操作国の取り違えと付け直し・セーブの番人。実際の GameViewModel を作って確かめる（タイマーは動かさず Shutdown で止める・画面は出さない）。
/// 盤：イギリスとフランスの世界に SpawnNation で末尾に 1 国を足す＝Powers は開幕の国の後ろに抽象の標的が挟まるので、Nations の添字と Powers の添字が食い違う。</summary>
[Collection("LayoutStore")]   // (2279) 実際の GameViewModel を作り、配置の保存先を読み書きする＝WindowTableFixTests と同時に走らせない
public class ViewReattachSaveTests : IDisposable
{
    // (2285) 実際の GameViewModel は窓や配置の保存で配置の保存先を書く＝一時の場所へ向け、終わりに戻す（作者の本物の配置を書かない・WindowTableFixTests と同じ形）
    private readonly string? _oldLayoutPath = LayoutStore.PathOverride;
    private readonly string _layoutDir = Path.Combine(Path.GetTempPath(), "pob_rs_layout_" + Guid.NewGuid().ToString("N"));
    public ViewReattachSaveTests() { LayoutStore.PathOverride = Path.Combine(_layoutDir, "配置.json"); }
    public void Dispose() { LayoutStore.PathOverride = _oldLayoutPath; try { Directory.Delete(_layoutDir, true); } catch { } }

    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    private sealed record Board(MultiNationSim Sim, int Appended);

    private static Board MakeBoard()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 2219UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations.First(n => Instruments.NameOf(n.World) == "イギリス");
        var regs = new List<Region> { uk.World.Regions[^1] };
        typeof(MultiNationSim).GetMethod("SpawnNation", NP)!.Invoke(sim, [uk, regs, null]);
        Assert.Equal(3, sim.Nations.Count);
        return new(sim, sim.Nations.Count - 1);
    }

    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, NP)!.GetValue(o)!;
    private static void SetField(object o, string name, object? v) => o.GetType().GetField(name, NP)!.SetValue(o, v);
    private static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, NP | BindingFlags.Static)!.Invoke(o, args)!;

    private static Power MeOf(GameViewModel vm) => (Power)typeof(GameViewModel).GetProperty("Me", NP)!.GetValue(vm)!;

    // ---- T1 H1：操作国の引き方 ----
    [Fact]
    public void H1_AppendedNation_MeIsOwnPower_NotPowersByNationIndex()
    {
        var b = MakeBoard();
        var powers = b.Sim.Diplomacy.Powers;
        Assert.NotSame(b.Sim.Nations[b.Appended].World.SelfPower, powers[b.Appended]);   // 前提：添字で引くと別の物を指す盤になっている
        var vm = new GameViewModel(b.Sim, b.Appended);
        try { Assert.Same(b.Sim.Nations[b.Appended].World.SelfPower, MeOf(vm)); }
        finally { vm.Shutdown(); }
        var vm0 = new GameViewModel(b.Sim, 0);   // 逆側：開幕の国は添字が同じ＝今と同じ
        try { Assert.Same(powers[0], MeOf(vm0)); Assert.Same(b.Sim.Nations[0].World.SelfPower, MeOf(vm0)); }
        finally { vm0.Shutdown(); }
    }

    // ---- T1b H1：走査の番人（Powers を Nations の添字で引く口が App に無い） ----
    [Fact]
    public void H1_Scan_NoPowersIndexedByPlayerIndexInApp()
    {
        string dir = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App");
        var hits = new List<string>();
        foreach (var f in System.IO.Directory.EnumerateFiles(dir, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (f.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}") || f.Contains($"{System.IO.Path.DirectorySeparatorChar}bin{System.IO.Path.DirectorySeparatorChar}")) continue;
            var lines = System.IO.File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++)
                if (System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"Powers\[_playerIndex\]")) hits.Add($"{System.IO.Path.GetFileName(f)}:{i + 1}");
        }
        Assert.Empty(hits);   // 件数の予言＝0
    }

    // ---- T8 P3：総動員 ----
    [Fact]
    public void P3_PeaceRefresh_DoesNotWriteMobilized()
    {
        var b = MakeBoard();
        var vm = new GameViewModel(b.Sim, 0);
        try
        {
            var w = b.Sim.Nations[0].World;
            Assert.False(w.AtWarNow);
            w.Mobilized = true;
            Call(vm, "Refresh", true);
            Assert.True(w.Mobilized);   // 平時に戻すのは本体（四半期の頭）＝画面は書かない
        }
        finally { vm.Shutdown(); }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]   // 平時の窓：旗が残っていても印を付けない
    [InlineData(true, true, true)]     // 別の戦争で交戦中に総動員：付いたまま
    [InlineData(false, true, false)]
    public void P3_WarPopupMobilizeInitial(bool mobilized, bool atWar, bool expected)
        => Assert.Equal(expected, GameViewModel.WarPopupMobilizeInitial(mobilized, atWar));

    // ---- T4 M4：書き終えてから置き換える ----
    private static string TempDir()
    {
        string d = System.IO.Path.Combine(AppContext.BaseDirectory, "ui_save_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(d);
        return d;
    }

    [Fact]
    public void M4_AtomicWrite_FailureMidway_KeepsOldBytes_AndLeavesNoTemp()
    {
        string dir = TempDir();
        try
        {
            string path = System.IO.Path.Combine(dir, "slot1.pob");
            byte[] old = [1, 2, 3, 4, 5, 6, 7];
            System.IO.File.WriteAllBytes(path, old);
            var ex = Assert.Throws<InvalidOperationException>(() => PriceOfBread.App.AtomicFile.Write(path, fs =>
            {
                fs.Write([9, 9, 9, 9, 9, 9, 9, 9, 9, 9], 0, 10);
                fs.Flush();
                throw new InvalidOperationException("途中で落ちた");
            }));
            Assert.Equal("途中で落ちた", ex.Message);
            Assert.Equal(old, System.IO.File.ReadAllBytes(path));
            Assert.False(System.IO.File.Exists(PriceOfBread.App.AtomicFile.TempPath(path)));
        }
        finally { System.IO.Directory.Delete(dir, true); }
    }

    [Fact]
    public void M4_AtomicWrite_Success_ReplacesWithNewBytes_AndLeavesNoTemp()
    {
        string dir = TempDir();
        try
        {
            string path = System.IO.Path.Combine(dir, "slot1.pob");
            System.IO.File.WriteAllBytes(path, [1, 2, 3]);
            PriceOfBread.App.AtomicFile.Write(path, fs => fs.Write([7, 8, 9, 10], 0, 4));
            Assert.Equal(new byte[] { 7, 8, 9, 10 }, System.IO.File.ReadAllBytes(path));
            Assert.False(System.IO.File.Exists(PriceOfBread.App.AtomicFile.TempPath(path)));
            string fresh = System.IO.Path.Combine(dir, "slot2.pob");   // 元が無いスロットも書ける
            PriceOfBread.App.AtomicFile.Write(fresh, fs => fs.WriteByte(5));
            Assert.Equal(new byte[] { 5 }, System.IO.File.ReadAllBytes(fresh));
        }
        finally { System.IO.Directory.Delete(dir, true); }
    }

    // ---- T5 M5・L3・L4：追記ブロックの書き読み ----
    private static PriceOfBread.App.UiSaveBlock SampleBlock()
    {
        var b = new PriceOfBread.App.UiSaveBlock { CostStamp = 41, HistStartYear = 1850 };
        b.Tracks.Add(new(7, 3, 4, 1234.5, -0.25, 9, 10.5, 20.5, 30.5, 40.5, 50.5));
        b.Tracks.Add(new(8, 0, 1, 999.0, 0.5, 2, 1, 2, 3, 4, 5));
        b.Pasts.Add(new("7@500", 500.0, "フランス　勝利", "1790/01/01〜1791/02/03　13か月"));
        b.Annals.Add(new("1800/05/06", 5, "プロイセンが独立して建国"));
        b.Annals.Add(new("1801/01/01", -1, "ページの無い年表の行"));
        b.Alerts.Add(new(1, "1800/05/06 報せの本文", 0xFFA0432Du, true, false));
        b.Alerts.Add(new(-1, "1800/05/07 ページ無し", 0xFF4A6A8Cu, false, true));
        b.PendingNews.Add(new(2000.5, 1990.25, 7, "届く前の報せ", 0xFF8A6A20u, false));
        b.SideChoiceRebelId = 77; b.LawOpenKeys.Add("suffrage");
        return b;
    }

    private static PriceOfBread.App.UiSaveBlock? RoundTrip(PriceOfBread.App.UiSaveBlock b)
    {
        using var ms = new System.IO.MemoryStream();
        using (var bw = new System.IO.BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) b.Write(bw);
        ms.Position = 0;
        using var br = new System.IO.BinaryReader(ms, System.Text.Encoding.UTF8);
        return PriceOfBread.App.UiSaveBlock.Read(br);
    }

    [Fact]
    public void M5_UiSaveBlock_RoundTrip_AllFields()
    {
        var b = SampleBlock();
        var r = RoundTrip(b);
        Assert.NotNull(r);
        Assert.True(b.SameAs(r!));
        Assert.Equal(2, r!.Annals.Count);
        Assert.Equal(1234.5, r.Tracks[0].StartDay);      // L4：開戦の日
        Assert.Equal(2, r.Alerts.Count);                  // L3：届いた報せ
        Assert.Single(r.PendingNews);                     // L3：届く前の報せ
        Assert.Equal(1990.25, r.PendingNews[0].EventDay);
        Assert.Equal(1850, r.HistStartYear);
    }

    [Fact]
    public void M5_UiSaveBlock_OldMagicOrTruncated_ReadsNull()
    {
        using var ms = new System.IO.MemoryStream();
        using (var bw = new System.IO.BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) { bw.Write("POBWAR2"); bw.Write(5); }
        ms.Position = 0;
        using (var br = new System.IO.BinaryReader(ms, System.Text.Encoding.UTF8, leaveOpen: true)) Assert.Null(PriceOfBread.App.UiSaveBlock.Read(br));
        using var ms2 = new System.IO.MemoryStream();
        using (var bw = new System.IO.BinaryWriter(ms2, System.Text.Encoding.UTF8, leaveOpen: true)) bw.Write(PriceOfBread.App.UiSaveBlock.Magic);
        ms2.Position = 0;
        using var br2 = new System.IO.BinaryReader(ms2, System.Text.Encoding.UTF8);
        Assert.Null(PriceOfBread.App.UiSaveBlock.Read(br2));   // 印の後で切れている
        using var br3 = new System.IO.BinaryReader(new System.IO.MemoryStream());
        Assert.Null(PriceOfBread.App.UiSaveBlock.Read(br3));   // 追記が無い（旧いセーブ）
    }

    private static readonly System.Reflection.FieldInfo SaveDirField = typeof(GameViewModel).GetField("SaveDirOverride", BindingFlags.NonPublic | BindingFlags.Static)!;
    private static Avalonia.Media.IBrush Brush(string hex) => new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(hex));

    private static GameViewModel SaveAndLoad(GameViewModel vm, string dir)
    {
        SaveDirField.SetValue(null, dir);
        string path = GameViewModel.SlotPath(0);
        if (File.Exists(path)) File.Delete(path);                 // (2285) 先に消す＝この保存で書かれた事を、時計の秒に頼らず見る
        Call(vm, "SaveToSlot", 0);
        // SaveToSlot は失敗を知らせの行に書くだけで例外を出さない＝成否を見ずに読み込みへ進むと、保存の失敗が別の赤に化ける
        var failed = Field<List<AlertRow>>(vm, "_allAlerts").FirstOrDefault(a => a.Text.Contains("セーブに失敗"));   // 知らせの文は日付が前に付く
        Assert.True(failed is null, $"保存が失敗の知らせを出した（例外の文）：{failed?.Text}");   // (2304) 0 の 360 の①：赤の時に例外の文が見える
        Assert.True(File.Exists(path), $"保存したはずのスロットのファイルが無い：{path}");
        Assert.Contains(Field<List<AlertRow>>(vm, "_allAlerts"), a => a.Text.Contains("セーブした"));   // 成功の知らせが出ている（失敗の知らせの見落としでない事の裏）
        var loaded = GameViewModel.TryLoad(0, null, null);
        Assert.NotNull(loaded);
        return loaded!;
    }

    // ---- (2304) 0 の 366・0 の 360 の①：報せの筆を別のスレッドで作っても、保存が色を読める ----
    [Fact]
    public void NewsBrushes_ReadFromAnotherThread_SaveReadsColorTwice()
    {
        // 訳の読み（ソースの読み）：報せの筆は静的＝最初に GameViewModel を作ったスレッドの物。別のスレッドの保存が色を読むと、可変の筆は触れず保存が失敗する。
        // 今の盤では、筆を作ったスレッドとは別の新しいスレッドで、保存が使う ColorCode を 4 色とも 2 回呼ぶ。
        var colorCode = typeof(GameViewModel).GetMethod("ColorCode", BindingFlags.NonPublic | BindingFlags.Static)!;
        var want = new Dictionary<string, uint> { ["NewsBlue"] = 0xFF4A6A8Cu, ["NewsGold"] = 0xFF8A6A20u, ["NewsRed"] = 0xFFA0432Du, ["NewsGreen"] = 0xFF2E7D32u };
        var got = new List<string>();
        var th = new System.Threading.Thread(() =>
        {
            foreach (var (name, code) in want)
            {
                var brush = typeof(GameViewModel).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
                for (int k = 0; k < 2; k++)
                {
                    try { uint v = (uint)colorCode.Invoke(null, [brush!])!; if (v != code) got.Add($"{name} 色 {v:X8}"); }
                    catch (TargetInvocationException e) { got.Add($"{name} {k + 1} 回目 {e.InnerException?.Message}"); }
                }
            }
        });
        th.Start(); th.Join();
        Assert.True(got.Count == 0, string.Join(" / ", got));
    }

    [Fact]
    public void NewsBrushes_AreImmutableBrushes()
    {
        // 報せの 4 色は変わらない筆（どのスレッドが作っても読める・書き換わらない）
        foreach (var name in new[] { "NewsBlue", "NewsGold", "NewsRed", "NewsGreen" })
        {
            var v = typeof(GameViewModel).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
            Assert.IsAssignableFrom<Avalonia.Media.Immutable.ImmutableSolidColorBrush>(v);
        }
    }

    [Fact]
    public void AlertRowBrush_IsImmutable_AndSavesTwiceFromAnotherThread()
    {
        // (2309) 報せの行の筆（色の字から作る）も変わらない筆＝作ったスレッドと別のスレッドが 2 回保存しても読める・色は元の値のまま。不正な色の字は中立グレー
        var colorCode = typeof(GameViewModel).GetMethod("ColorCode", BindingFlags.NonPublic | BindingFlags.Static)!;
        var rows = new[] { (Row: new AlertRow(null, "a", "#4A6A8C"), Want: 0xFF4A6A8Cu), (Row: new AlertRow(null, "b", "不正"), Want: 0xFF808080u) };
        foreach (var (row, _) in rows) Assert.IsAssignableFrom<Avalonia.Media.Immutable.ImmutableSolidColorBrush>(row.Color);
        var got = new List<string>();
        var th = new System.Threading.Thread(() =>
        {
            foreach (var (row, want) in rows)
                for (int k = 0; k < 2; k++)
                {
                    try { uint v = (uint)colorCode.Invoke(null, [row.Color])!; if (v != want) got.Add($"{row.Text} 色 {v:X8}"); }
                    catch (TargetInvocationException e) { got.Add($"{row.Text} {k + 1} 回目 {e.InnerException?.Message}"); }
                }
        });
        th.Start(); th.Join();
        Assert.True(got.Count == 0, string.Join(" / ", got));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void AlertRowColorCode_KeepsMineAndGreat(bool mine, bool great)
    {
        // (2314) 色の字の口へ渡した mine と great が欄にそのまま残る（代入が同じ行の注に飲まれていた＝true の側が赤だった）
        var row = new AlertRow(null, "a", "#4A6A8C", mine, great);
        Assert.Equal(mine, row.Mine);
        Assert.Equal(great, row.Great);
    }

    // ---- (2285) 保存の成否の Assert ----
    [Fact]
    public void SaveAndLoad_書けない保存先なら保存の失敗で赤になる()
    {
        string dir = TempDir();
        string blocker = Path.Combine(dir, "ファイル");
        File.WriteAllText(blocker, "x");                          // ディレクトリの名のところに通常のファイルがある＝CreateDirectory が失敗する
        var vm = new GameViewModel(MakeBoard().Sim, 0);
        try
        {
            Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => SaveAndLoad(vm, blocker));   // 失敗の知らせの Assert で赤（読み込みへ進んで別の赤に化けない）
        }
        finally { vm.Shutdown(); SaveDirField.SetValue(null, null); try { Directory.Delete(dir, true); } catch { } }
    }

    // ---- T5b：実際の VM でセーブして読み戻す（年表・報せ・届く前の報せ・開戦の日・終わった戦争） ----
    [Fact]
    public void M5_L3_L4_Vm_SaveLoad_KeepsAnnalsAlertsPendingStartDayAndPastWars()
    {
        string dir = TempDir();
        GameViewModel? loaded = null;
        var b = MakeBoard();
        var vm = new GameViewModel(b.Sim, 0);
        try
        {
            SetField(vm, "_simDays", 20000.0);
            Call(vm, "Annal", Page.DiplomacyWar, "年表の試験の行");
            Call(vm, "DeliverNews", Page.Market, "届いた報せの試験", Brush("#A0432D"), 19990.0, false);
            var pt = typeof(GameViewModel).GetNestedType("PendingNews", BindingFlags.NonPublic)!;
            Field<System.Collections.IList>(vm, "_pending").Add(Activator.CreateInstance(pt, 20100.0, 20050.0, (Page?)Page.Trade, "届く前の報せの試験", Brush("#8A6A20"), true)!);
            // 開戦の日：自国が交戦していない相手の追跡を置く＝最初の Refresh が終わった戦争へ移し、欄の頭に開戦の日が出る
            var wt = typeof(GameViewModel).GetNestedType("WarTrack", BindingFlags.NonPublic)!;
            var track = Activator.CreateInstance(wt)!;
            wt.GetField("StartDay")!.SetValue(track, 1000.0);
            Field<System.Collections.IDictionary>(vm, "_warTracks")[123456L] = track;
            var annalsBefore = Field<List<AnnalRow>>(vm, "_annals").Select(a => (a.Date, a.Page, a.Text)).ToList();
            var alertsBefore = Field<List<AlertRow>>(vm, "_allAlerts").Select(a => a.Text).ToList();
            Assert.Contains(alertsBefore, t => t.Contains("届いた報せの試験"));

            loaded = SaveAndLoad(vm, dir);

            var annals = Field<List<AnnalRow>>(loaded, "_annals").Select(a => (a.Date, a.Page, a.Text)).ToList();
            foreach (var a in annalsBefore) Assert.Contains(a, annals);                                         // M5：年表
            Assert.Contains(annals, a => a.Text == "年表の試験の行" && a.Page == Page.DiplomacyWar);
            var alerts = Field<List<AlertRow>>(loaded, "_allAlerts");
            foreach (var t in alertsBefore) Assert.Contains(alerts, a => a.Text == t);                          // L3：届いた報せ
            var row = alerts.First(a => a.Text.Contains("届いた報せの試験"));
            Assert.Equal(Page.Market, row.Page); Assert.False(row.Mine);
            Assert.Equal(Avalonia.Media.Color.Parse("#A0432D"), ((Avalonia.Media.ISolidColorBrush)row.Color).Color);
            Assert.Contains(loaded.Alerts, a => a.Text.Contains("届いた報せの試験"));                            // 表示の一覧も組み直す
            var pend = Field<System.Collections.IList>(loaded, "_pending");                                      // L3：届く前の報せ
            Assert.Single(pend);
            Assert.Equal(20100.0, (double)pt.GetProperty("DeliveryDay")!.GetValue(pend[0])!);
            Assert.Equal(20050.0, (double)pt.GetProperty("EventDay")!.GetValue(pend[0])!);
            Assert.Equal("届く前の報せの試験", (string)pt.GetProperty("Body")!.GetValue(pend[0])!);
            Assert.True((bool)pt.GetProperty("Mine")!.GetValue(pend[0])!);
            Assert.Equal(20000.0, Field<double>(loaded, "_simDays"));
            // L4：ロードの最初の Refresh が追跡を終わった戦争へ移す時、欄の頭は置いた開戦の日（0 で読むと 1783/01/01 になる）
            string startText = (string)Call(loaded, "DateAt", 1000.0);
            Assert.NotEqual((string)Call(loaded, "DateAt", 0.0), startText);
            Assert.Single(loaded.PastWarRows);
            Assert.StartsWith(startText + "〜", loaded.PastWarRows[0].Detail);
        }
        finally
        {
            SaveDirField.SetValue(null, null);
            vm.Shutdown(); loaded?.Shutdown();
            System.IO.Directory.Delete(dir, true);
        }
    }

    // ---- T6 M6：ロード直後の月の差が 0 ----
    [Fact]
    public void M6_Load_LedgerBaseIsNow_AndFirstMonthDiffIsZero()
    {
        string dir = TempDir();
        GameViewModel? loaded = null;
        var b = MakeBoard();
        var vm = new GameViewModel(b.Sim, 0);
        try
        {
            var w = b.Sim.Nations[0].World;
            w.TreasuryLedger[(int)TreasuryCat.Army] = -5000.0;
            w.TreasuryLedger[(int)TreasuryCat.Navy] = -3000.0;
            w.TreasuryLedger[(int)TreasuryCat.WarCost] = -700.0;
            loaded = SaveAndLoad(vm, dir);
            var lw = loaded.Sim.Nations[loaded.PlayerIndex].World;
            Assert.Equal(-5000.0, lw.TreasuryLedger[(int)TreasuryCat.Army]);   // 前提：台帳の累計はセーブに載る
            var prev = Field<double[]>(loaded, "_ledgerPrev");
            Assert.Equal(lw.TreasuryLedger, prev);
            Call(loaded, "SampleTreasuryLedger");
            Assert.All(Field<double[]>(loaded, "_ledgerDiff"), d => Assert.Equal(0.0, d));
            Assert.Equal(lw.TreasuryLedger, Field<double[]>(loaded, "_ledgerPrev"));
        }
        finally { SaveDirField.SetValue(null, null); vm.Shutdown(); loaded?.Shutdown(); System.IO.Directory.Delete(dir, true); }
    }

    // ---- T7 L5：内訳の台帳 ----
    [Fact]
    public void L5_Load_KeepsExplainLedger_NewGameStartsEmpty()
    {
        string dir = TempDir();
        GameViewModel? loaded = null;
        var b = MakeBoard();
        var vm = new GameViewModel(b.Sim, 0);
        try
        {
            var w = b.Sim.Nations[0].World;
            Assert.NotNull(w.Explain);                                      // 新規：台帳が付く
            Assert.Empty(w.Explain!.Get("Legitimacy"));                     // 新規は空で始まる
            w.Explain.Add("Legitimacy", "試験の項", 0.25);
            loaded = SaveAndLoad(vm, dir);
            var lw = loaded.Sim.Nations[loaded.PlayerIndex].World;
            Assert.NotNull(lw.Explain);
            Assert.Contains(lw.Explain!.Get("Legitimacy"), t => t.Reason == "試験の項" && t.Delta == 0.25);   // ロードで中身が残る
            var again = new GameViewModel(b.Sim, 0, null, null);            // 付け直しでも同じ台帳を残す
            try { Assert.Contains(w.Explain.Get("Legitimacy"), t => t.Reason == "試験の項"); } finally { again.Shutdown(); }
        }
        finally { SaveDirField.SetValue(null, null); vm.Shutdown(); loaded?.Shutdown(); System.IO.Directory.Delete(dir, true); }
    }

    // ---- T2・T3 H2：付け直しで引き継ぐ ----
    private static GameViewModel PrepareOld(Board b, int index)
    {
        var vm = new GameViewModel(b.Sim, index);
        SetField(vm, "_simDays", 30000.5);
        SetField(vm, "_dayInQuarterUI", 33);
        SetField(vm, "_endingShown", true);
        SetField(vm, "_warCostStamp", 7);
        Call(vm, "Annal", Page.DiplomacyWar, "付け直しの試験の年表");
        Call(vm, "DeliverNews", Page.Market, "付け直しの試験の報せ", Brush("#A0432D"), 29990.0, false);
        var pt = typeof(GameViewModel).GetNestedType("PendingNews", BindingFlags.NonPublic)!;
        Field<System.Collections.IList>(vm, "_pending").Add(Activator.CreateInstance(pt, 30100.0, 30050.0, (Page?)Page.Trade, "付け直しの試験の届く前", Brush("#8A6A20"), true)!);
        vm.PastWarRows.Add(new PastWarRow { Key = "1@100", EndDay = 29000.0, Title = "試験　勝利", Detail = "詳細" });
        return vm;
    }

    private static void AssertCountryFreeCarried(GameViewModel nw)
    {
        Assert.Equal(30000.5, Field<double>(nw, "_simDays"));            // 暦が 1783 年へ戻らない
        Assert.Equal(33, Field<int>(nw, "_dayInQuarterUI"));
        Assert.True(Field<bool>(nw, "_endingShown"));
        Assert.Contains(Field<List<AnnalRow>>(nw, "_annals"), a => a.Text == "付け直しの試験の年表");
        Assert.Contains(Field<List<AlertRow>>(nw, "_allAlerts"), a => a.Text.Contains("付け直しの試験の報せ"));
        Assert.Contains(nw.Alerts, a => a.Text.Contains("付け直しの試験の報せ"));
        var pend = Field<System.Collections.IList>(nw, "_pending");
        Assert.Single(pend);
        Assert.Equal("付け直しの試験の届く前", (string)pend[0]!.GetType().GetProperty("Body")!.GetValue(pend[0])!);
    }

    [Fact]
    public void H2_SameNation_Reattach_CarriesCalendarRecordsWarsAndSeries()
    {
        var b = MakeBoard();
        var old = PrepareOld(b, 0);
        old.Shutdown();
        var oldSeries = Field<SeriesStore>(old, "_series");
        oldSeries.Of("test.marker").Add(2.5);
        int pop0 = oldSeries.Of(SeriesKeys.Population).Count;
        var nw = new GameViewModel(b.Sim, 0, null, null, old);
        try
        {
            AssertCountryFreeCarried(nw);
            Assert.Equal(7, Field<int>(nw, "_warCostStamp"));             // 戦費の月の印
            Assert.Single(nw.PastWarRows, r => r.Key == "1@100");        // 終わった戦争
            var ser = Field<SeriesStore>(nw, "_series");
            Assert.Equal(new[] { 2.5 }, ser.Of("test.marker"));           // 系列がそのまま続く
            Assert.Equal(pop0, ser.Of(SeriesKeys.Population).Count);      // 構築子が年次の点を足さない
            Assert.Equal(Field<int>(old, "_lastSampledYear"), Field<int>(nw, "_lastSampledYear"));
        }
        finally { nw.Shutdown(); }
    }

    [Fact]
    public void H2_OtherNation_Reattach_CarriesCalendarButNotTheOldNationsWarsOrSeries()
    {
        var b = MakeBoard();
        var old = PrepareOld(b, 0);
        old.Shutdown();
        Field<SeriesStore>(old, "_series").Of("test.marker").Add(2.5);
        var nw = new GameViewModel(b.Sim, b.Appended, null, null, old);   // 反乱側の新国家へ
        try
        {
            AssertCountryFreeCarried(nw);
            Assert.Equal(-1, Field<int>(nw, "_warCostStamp"));            // 前の国の戦争の追跡は残らない
            Assert.Empty(Field<System.Collections.IDictionary>(nw, "_warTracks"));
            Assert.DoesNotContain(nw.PastWarRows, r => r.Key == "1@100");
            var ser = Field<SeriesStore>(nw, "_series");
            Assert.False(ser.Contains("test.marker"));                    // 前の国の年次の系列は混ざらない
            int year = b.Sim.Nations[b.Appended].World.Year;
            Assert.Single(ser.Of(SeriesKeys.Population));                  // 新しい国の起点の 1 点
            Assert.Equal(year, Field<int>(nw, "_histStartYear"));          // グラフの年ラベルが今の年から
            Assert.Equal(year, Field<int>(nw, "_lastSampledYear"));
        }
        finally { nw.Shutdown(); }
    }

    // 届く前の報せは新しい国の基準（自国の印と首都からの距離）で付け直す。
    [Fact]
    public void H2_OtherNation_Reattach_PendingNewsUsesTheNewNationsBasis()
    {
        var b = MakeBoard();
        var nations = b.Sim.Nations;
        var uk = nations[0].World; var fr = nations[1].World; var mine = nations[b.Appended].World;
        string me = mine.SelfPower!.Name;
        double kmOld = Geo.DistanceKm(uk.Latitude, uk.Longitude, fr.Latitude, fr.Longitude);
        double kmNew = Geo.DistanceKm(mine.Latitude, mine.Longitude, fr.Latitude, fr.Longitude);
        Assert.True(Math.Abs(kmNew - kmOld) > 1, "前提：フランスまでの距離が 2 つの国で違う");
        var old = new GameViewModel(b.Sim, 0);
        SetField(old, "_simDays", 30000.0);
        Call(old, "DispatchNews", Page.DiplomacyWar, $"{me}が独立して建国された", Brush("#8A6A20"), mine.Latitude, mine.Longitude, false);
        Call(old, "DispatchNews", Page.Rights, "フランスで政変が起き、共和政になった", Brush("#A0432D"), fr.Latitude, fr.Longitude, false);
        old.Shutdown();
        var before = Field<System.Collections.IList>(old, "_pending");
        Assert.Equal(2, before.Count);                                  // 前提：どちらも前の国へは届く前
        static T Prop<T>(object o, string n) => (T)o.GetType().GetProperty(n)!.GetValue(o)!;
        double delayOld = Prop<double>(before[1]!, "DeliveryDay") - 30000.0;
        var nw = new GameViewModel(b.Sim, b.Appended, null, null, old);
        try
        {
            var pend = Field<System.Collections.IList>(nw, "_pending");
            Assert.Equal(2, pend.Count);
            Assert.True(Prop<bool>(pend[0]!, "Mine"));                  // 新しい国が当事者＝自国の報せ・遅れなし
            Assert.Equal(30000.0, Prop<double>(pend[0]!, "DeliveryDay"));
            Assert.False(Prop<bool>(pend[1]!, "Mine"));                 // 他国の報せ＝新しい国の首都からの距離だけ遅れる
            Assert.Equal(delayOld * kmNew / kmOld, Prop<double>(pend[1]!, "DeliveryDay") - 30000.0, 6);
            Call(nw, "FlushPending");
            Assert.Contains(Field<List<AlertRow>>(nw, "_allAlerts"), a => a.Mine && a.Text.Contains("独立して建国された"));
        }
        finally { nw.Shutdown(); }
    }

    // 自国の印は国名が語として出る時だけ＝「日本」は「大日本」に当たらない。
    [Fact]
    public void H2_OtherNation_Reattach_PendingNewsDoesNotMatchTheNameInsideAnotherName()
    {
        var b = MakeBoard();
        var mine = b.Sim.Nations[b.Appended].World;
        mine.SelfPower!.Name = "日本";
        var old = new GameViewModel(b.Sim, 0);
        foreach (string body in new[] { "大日本とフランスが開戦した", "日本とフランスが開戦した" })
            Call(old, "DispatchNews", Page.DiplomacyWar, body, Brush("#8A6A20"), mine.Latitude, mine.Longitude, false);
        old.Shutdown();
        var nw = new GameViewModel(b.Sim, b.Appended, null, null, old);
        try
        {
            var pend = Field<System.Collections.IList>(nw, "_pending");
            Assert.Equal(new[] { false, true }, pend.Cast<object>().Select(n => (bool)n.GetType().GetProperty("Mine")!.GetValue(n)!));
        }
        finally { nw.Shutdown(); }
    }

    // 付け直しの 3 か所（陣営選択・再併合の追従・観戦の付け替え）が前の画面を渡す（走査＝3 件の予言）。
    [Fact]
    public void H2_Scan_MainWindowReattachSitesPassThePreviousView()
    {
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "ViewModels", "MainWindowViewModel.cs"));
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(src, @"new GameViewModel\(sim, newIndex, GoToTitle, LoadQuick, old\)").Count);
        Assert.DoesNotContain("new GameViewModel(sim, newIndex, GoToTitle, LoadQuick)", src);
    }

    // ==== 窓の続き・セーブ・付け直し（答えていない待ちが黙って消えない） ====
    private static (Board B, GameViewModel Vm, World W, Power Me, Power Fr, Power Third) PlayerBoard()
    {
        var b = MakeBoard();
        var w = b.Sim.Nations[0].World; var me = w.SelfPower!;
        me.IsPlayer = true;
        foreach (var p in b.Sim.Diplomacy.Powers) if (p != me) b.Sim.Diplomacy.SeedTension(me, p, 0);   // 緊張の窓を混ぜない
        return (b, new GameViewModel(b.Sim, 0), w, me, b.Sim.Nations[1].World.SelfPower!, b.Sim.Nations[b.Appended].World.SelfPower!);
    }
    private static ElectionEvent Writ() => new() { AgendaIdeologies = [0, 1], AgendaAxes = [PolicyAxis.Suffrage, PolicyAxis.Censorship], AgendaIncrease = [true, true], AgendaLabels = ["自由主義：参政権", "保守主義：報道"] };
    private static void Detect(GameViewModel vm) => typeof(GameViewModel).GetMethod("DetectDiplomacyPopups", NP)!.Invoke(vm, []);
    private static void DetectEvents(GameViewModel vm) => typeof(GameViewModel).GetMethod("DetectEvents", NP)!.Invoke(vm, []);

    [Fact]
    public void Windows_SameQuarter_AllWaitsAreShownOneAfterAnother()
    {
        var (_, vm, w, me, fr, third) = PlayerBoard();
        try
        {
            me.PendingWar = fr; me.PendingCallsToArms = [(fr, third, 0), (third, fr, 0)]; w.PendingElection = Writ();
            DetectEvents(vm);   // 比べる前回値の無い最初の四半期でも出る
            Assert.True(vm.WarPopupOpen); Assert.False(vm.CallToArmsOpen); Assert.False(vm.ElectionPopupOpen);
            vm.MenuOpen = true; vm.MenuOpen = false;   // メニューの開け閉めは窓を重ねない
            Assert.False(vm.CallToArmsOpen);
            vm.WarAcceptCommand.Execute(null);
            Assert.False(vm.WarPopupOpen); Assert.True(vm.CallToArmsOpen);
            string first = vm.CallToArmsBody;
            vm.CallToArmsRefuseCommand.Execute(null);
            Assert.True(vm.CallToArmsOpen); Assert.NotEqual(first, vm.CallToArmsBody);
            vm.CallToArmsRefuseCommand.Execute(null);
            Assert.False(vm.CallToArmsOpen); Assert.True(vm.ElectionPopupOpen);   // 総選挙の公示まで届く
            vm.ElectionAbstainCommand.Execute(null);
            Assert.False(vm.ElectionPopupOpen);
            Assert.False(vm.Playing);
        }
        finally { vm.Shutdown(); }
    }

    [Theory]
    [InlineData("公示")]
    [InlineData("参戦要請")]
    [InlineData("法")]
    public void Windows_SavedWhileOpen_ReopenOnLoad(string kind)
    {
        string dir = TempDir();
        GameViewModel? loaded = null;
        var (_, vm, w, me, fr, third) = PlayerBoard();
        try
        {
            bool Open(GameViewModel v) => kind switch { "公示" => v.ElectionPopupOpen, "参戦要請" => v.CallToArmsOpen, _ => v.LawOpenPopupOpen };
            if (kind == "公示") w.PendingElection = Writ();
            else if (kind == "参戦要請") me.PendingCallsToArms = [(fr, third, 1)];
            else Field<List<LawDef>>(vm, "_lawOpenPending").Add(LawCatalog.All.First(d => d.Slot != LawSlot.NoRow && d.IsVisible(w) && StageGate.NextOpen(w, d)));
            Detect(vm);
            Assert.True(Open(vm));
            loaded = SaveAndLoad(vm, dir);
            Assert.True(Open(loaded));
            if (kind == "参戦要請") Assert.Equal(1, loaded.Sim.Nations[0].World.SelfPower!.PendingCallsToArms![0].Depth);
            if (kind == "法")
            {
                Assert.Equal(vm.LawOpenRows.Select(r => r.Key), loaded.LawOpenRows.Select(r => r.Key));
                loaded.LawOpenCloseCommand.Execute(null);
                Assert.False(loaded.LawOpenPopupOpen);
                Assert.Empty(Field<List<LawDef>>(loaded, "_lawOpenPending"));   // 閉じれば待ちは残らない
            }
        }
        finally { SaveDirField.SetValue(null, null); vm.Shutdown(); loaded?.Shutdown(); System.IO.Directory.Delete(dir, true); }
    }

    [Fact]
    public void SideChoice_SavedWhileOpen_ReopensOnLoad_AndSwitchesByPowerId()
    {
        string dir = TempDir();
        GameViewModel? loaded = null, ended = null;
        var (b, vm, _, me, fr, third) = PlayerBoard();
        try
        {
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = third, CivilWarParent = me });
            SetField(vm, "_prevPowerIds", new HashSet<long>(b.Sim.Diplomacy.Powers.Where(p => p != third).Select(p => (long)p.Id)));
            me.PendingWar = fr;                      // 別の窓が先でも消えない
            DetectEvents(vm);
            Assert.True(vm.WarPopupOpen); Assert.False(vm.SideChoiceOpen);
            vm.WarAcceptCommand.Execute(null);
            Assert.True(vm.SideChoiceOpen);
            loaded = SaveAndLoad(vm, dir);
            Assert.True(loaded.SideChoiceOpen);
            Assert.Equal(vm.SideChoiceBody, loaded.SideChoiceBody);
            int to = -1;
            loaded.OnSwitchPlayer = i => to = i;
            loaded.SideChoiceSwitchCommand.Execute(null);
            Assert.Equal(b.Appended, to);
            Assert.False(loaded.SideChoiceOpen);
            Detect(loaded);
            Assert.False(loaded.SideChoiceOpen);     // 答えた後は出ない
            b.Sim.Diplomacy.Wars.Clear();            // 内戦が終わっていれば読み直しても問わない
            ended = SaveAndLoad(vm, dir);
            Assert.False(ended.SideChoiceOpen);
        }
        finally { SaveDirField.SetValue(null, null); vm.Shutdown(); loaded?.Shutdown(); ended?.Shutdown(); System.IO.Directory.Delete(dir, true); }
    }

    [Fact]
    public void Tension_AnsweredWindow_DoesNotReopenOnLoadOrReattach()
    {
        string dir = TempDir();
        GameViewModel? loaded = null, again = null;
        var (b, vm, w, me, fr, _) = PlayerBoard();
        try
        {
            b.Sim.Diplomacy.SeedTension(me, fr, 100);
            Assert.True(100 >= w.Coef.TensionPopupThreshold);
            Detect(vm);
            Assert.True(vm.TensionPopupOpen, "前提が崩れた：緊張の窓が出る盤ではない");
            vm.TensionIgnoreCommand.Execute(null);
            Assert.False(vm.TensionPopupOpen);
            loaded = SaveAndLoad(vm, dir);
            Assert.False(loaded.TensionPopupOpen);
            Detect(loaded);
            Assert.False(loaded.TensionPopupOpen);
            vm.Shutdown();
            again = new GameViewModel(b.Sim, 0, null, null, vm);
            Assert.False(again.TensionPopupOpen);
        }
        finally { SaveDirField.SetValue(null, null); vm.Shutdown(); loaded?.Shutdown(); again?.Shutdown(); System.IO.Directory.Delete(dir, true); }
    }

    [Fact]
    public void UiSaveBlock_PreviousMagic_IsStillRead()
    {
        var b = SampleBlock();
        b.SideChoiceRebelId = -1; b.LawOpenKeys.Clear();
        using var ms = new System.IO.MemoryStream();
        using (var bw = new System.IO.BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) b.Write(bw);
        byte[] bytes = ms.ToArray()[..^12];                       // 末尾の 2 つの待ち（Id 8 バイト・件数 4 バイト）が無い形
        System.Text.Encoding.UTF8.GetBytes("POBUI3").CopyTo(bytes, 1);
        using var br = new System.IO.BinaryReader(new System.IO.MemoryStream(bytes), System.Text.Encoding.UTF8);
        var r = PriceOfBread.App.UiSaveBlock.Read(br);
        Assert.NotNull(r);
        Assert.True(b.SameAs(r!));
    }

    [Fact]
    public void DayBundle_StopsAtQuarterEndWhenAWindowOpens_AndCalendarFollowsTheWorld()
    {
        var (_, vm, _, me, fr, _) = PlayerBoard();
        try
        {
            void Tick(int days) { SetField(vm, "_simDays", Field<double>(vm, "_simDays") + days); Assert.True((bool)Call(vm, "AdvanceTickDays", days)); }
            Tick(85);
            Assert.Equal(85, Field<int>(vm, "_dayInQuarterUI"));
            me.PendingWar = fr;
            Tick(20);
            Assert.True(vm.WarPopupOpen);
            Assert.Equal(0, Field<int>(vm, "_dayInQuarterUI"));   // 四半期の末で止まる
            Assert.Equal(90.0, Field<double>(vm, "_simDays"));    // 暦も世界と同じ日
            vm.WarAcceptCommand.Execute(null);
            Assert.False((bool)typeof(GameViewModel).GetProperty("AnyPopupOpen", NP)!.GetValue(vm)!);
            Tick(100);                                             // 窓が無ければ四半期をまたいで全部進む
            Assert.Equal(190.0, Field<double>(vm, "_simDays"));
            Assert.Equal(10, Field<int>(vm, "_dayInQuarterUI"));
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void Reattach_SamplesTheYear_ShowsTheEnding_AndDeliversTheQuartersDiplomacyLines()
    {
        var (b, vm, w, me, _, _) = PlayerBoard();
        GameViewModel? nw = null, nw2 = null;
        try
        {
            SetField(vm, "_lastSampledYear", w.Year - 1);            // 年が進んだ四半期に付け直した
            int n0 = Field<SeriesStore>(vm, "_series").Of(SeriesKeys.Population).Count;
            b.Sim.Diplomacy.Log.Add($"{w.Year} {me.Name}の付け直しの試験の記録");   // 前の画面がまだ配っていない行
            vm.Shutdown();
            nw = new GameViewModel(b.Sim, 0, null, null, vm);
            Assert.Equal(n0 + 1, Field<SeriesStore>(nw, "_series").Of(SeriesKeys.Population).Count);
            Assert.False(nw.EndingOpen);
            Assert.Single(Field<List<AlertRow>>(nw, "_allAlerts"), a => a.Text.Contains("付け直しの試験の記録"));
            SetField(nw, "_simDays", (double)((Calendar.EndYear - Calendar.StartYear) * Calendar.DaysPerYear));
            nw.Shutdown();
            nw2 = new GameViewModel(b.Sim, 0, null, null, nw);
            Assert.True(nw2.EndingOpen);
            Assert.Equal(n0 + 1, Field<SeriesStore>(nw2, "_series").Of(SeriesKeys.Population).Count);   // 同じ年を 2 度採らない
            Assert.Single(Field<List<AlertRow>>(nw2, "_allAlerts"), a => a.Text.Contains("付け直しの試験の記録"));   // 配った行は二度配らない
        }
        finally { vm.Shutdown(); nw?.Shutdown(); nw2?.Shutdown(); }
    }

    [Fact]
    public void Reattach_SameNation_DetectsTheQuartersFoundingLawAndTurningPoints()
    {
        var (b, vm, w, me, fr, third) = PlayerBoard();
        GameViewModel? nw = null, nw2 = null;
        try
        {
            DetectEvents(vm);                                        // 前の四半期まで（開始の報せと前回値）
            Assert.False((bool)typeof(GameViewModel).GetProperty("AnyPopupOpen", NP)!.GetValue(vm)!);
            Field<HashSet<long>>(vm, "_prevPowerIds").Remove(third.Id);   // ここから付け直す四半期の変化：建国と内戦・法の門・参政権・外国の政体
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = third, CivilWarParent = me });
            var gate = LawOpenings.Snapshot(w).First(g => g.NextOpen);
            SetField(vm, "_lawGatePrev", Field<IReadOnlyList<LawGateState>>(vm, "_lawGatePrev").Select(g => g.Key == gate.Key ? g with { NextOpen = false } : g).ToList());
            Assert.True(Field<HashSet<(string Key, int Level)>>(vm, "_lawSeen").Remove((gate.Key, gate.Current + 1)));
            w.GoverningParty += 1;
            var frPrev = fr.Nation!.Polity; fr.Nation.Polity = frPrev == Polity.Republic ? Polity.Absolutist : Polity.Republic;
            int start = Field<List<AlertRow>>(vm, "_allAlerts").Count;
            vm.Shutdown();

            nw = new GameViewModel(b.Sim, 0, null, null, vm);
            var annals = Field<List<AnnalRow>>(nw, "_annals").Select(a => a.Text).ToList();
            Assert.Contains($"{me.Name}で内戦が起き、{third.Name}が立った", annals);   // (2279) B61：〈独立して建国〉の行は消えた＝政体の内戦の始まりの 1 行だけ
            Assert.DoesNotContain(annals, t => t.Contains("独立して建国"));
            Assert.Contains(annals, t => t.StartsWith($"{fr.Name}："));
            Assert.Single(Field<List<AlertRow>>(nw, "_allAlerts"), a => a.Text.Contains("が与党になった"));
            Assert.True(nw.SideChoiceOpen);                           // 陣営の選択 → 法の窓の順に続く
            nw.HandleEscape();
            Assert.True(nw.SideChoiceOpen); Assert.False(nw.MenuOpen);   // 選択必須の窓に Esc でメニューを重ねない
            nw.SideChoiceStayCommand.Execute(null);
            Assert.True(nw.LawOpenPopupOpen);
            Assert.Contains(nw.LawOpenRows, r => r.Key == gate.Key);
            nw.LawOpenCloseCommand.Execute(null);

            int n1 = Field<List<AnnalRow>>(nw, "_annals").Count, a1 = Field<List<AlertRow>>(nw, "_allAlerts").Count;
            Assert.True(a1 > start);
            nw.Shutdown();
            nw2 = new GameViewModel(b.Sim, 0, null, null, nw);        // 何も変わっていなければ二度出ない
            Assert.Equal(n1, Field<List<AnnalRow>>(nw2, "_annals").Count);
            Assert.Equal(a1, Field<List<AlertRow>>(nw2, "_allAlerts").Count);
            Assert.False((bool)typeof(GameViewModel).GetProperty("AnyPopupOpen", NP)!.GetValue(nw2)!);
        }
        finally { vm.Shutdown(); nw?.Shutdown(); nw2?.Shutdown(); }
    }

    // ---- (2304) 0 の 355：内戦の始まりの行は、最初の回で今の内戦を基準に置くだけ（ロードと陣営の乗り換えの後に 2 本出ない） ----
    private static int CivilWarStartLines(GameViewModel vm, params string[] rebelNames)
        => Field<List<AnnalRow>>(vm, "_annals").Count(a => a.Text.Contains("で内戦が起き、") && rebelNames.Any(n => a.Text.Contains($"、{n}が立った")));

    [Fact]
    public void CivilWarStart_FirstPassIsBaselineOnly_NewWarGivesOneLine()
    {
        var (b, vm, w, me, fr, third) = PlayerBoard();
        GameViewModel? nw = null;
        try
        {
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = third, CivilWarParent = me });   // 付け直しの前から続いている内戦
            vm.Shutdown();
            nw = new GameViewModel(b.Sim, 0);
            DetectEvents(nw); DetectEvents(nw); DetectEvents(nw);                              // 最初の回と、その後の回
            Assert.Equal(0, CivilWarStartLines(nw, third.Name));                               // 今ある内戦は始まりの行を出さない
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = fr, CivilWarParent = me });          // 新しく始まった内戦
            DetectEvents(nw);
            Assert.Equal(1, CivilWarStartLines(nw, fr.Name));                                   // 1 本だけ
            Assert.Equal(0, CivilWarStartLines(nw, third.Name));
            DetectEvents(nw);
            Assert.Equal(1, CivilWarStartLines(nw, fr.Name));                                   // 次の回では増えない
        }
        finally { vm.Shutdown(); nw?.Shutdown(); }
    }

    [Fact]
    public void CivilWarStart_AfterLoad_NoStartLineForTheRunningWar()
    {
        string dir = TempDir();
        GameViewModel? loaded = null;
        var (b, vm, w, me, fr, third) = PlayerBoard();
        try
        {
            DetectEvents(vm);
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = third, CivilWarParent = me });
            DetectEvents(vm);
            Assert.Equal(1, CivilWarStartLines(vm, third.Name));                                // 前提：始まりの回は 1 本
            loaded = SaveAndLoad(vm, dir);
            DetectEvents(loaded); DetectEvents(loaded);
            Assert.Equal(1, CivilWarStartLines(loaded, third.Name));                            // 年代記に載ったセーブ前の 1 本のまま＝ロードの直後に新しい行は 0 本（続いている内戦を新しい内戦と読まない）
        }
        finally { SaveDirField.SetValue(null, null); vm.Shutdown(); loaded?.Shutdown(); System.IO.Directory.Delete(dir, true); }
    }

    [Fact]
    public void CivilWarStart_WarBeginningInTheFirstQuarter_GivesOneLine_AfterBuildAndAfterSwitch()
    {
        // (2309) 基準は構築の時点の盤。構築より前から続く内戦は 0 本・構築の後から最初の回までに始まった内戦は 1 本・次の回で増えない（付け直しの後も同じ）
        var (b, vm, w, me, fr, third) = PlayerBoard();
        GameViewModel? nw = null, sw = null;
        try
        {
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = third, CivilWarParent = me });   // 構築の前から続く内戦
            vm.Shutdown();
            nw = new GameViewModel(b.Sim, 0);
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = fr, CivilWarParent = me });       // 構築の後・最初の DetectEvents の前に始まった内戦
            DetectEvents(nw); DetectEvents(nw);                                               // 最初の回（転機の基準だけ置いて戻る）と次の回
            Assert.Equal(1, CivilWarStartLines(nw, fr.Name));
            Assert.Equal(0, CivilWarStartLines(nw, third.Name));
            DetectEvents(nw);
            Assert.Equal(1, CivilWarStartLines(nw, fr.Name));
            Assert.Equal(0, CivilWarStartLines(nw, third.Name));
            // 別の国へ付け直した後（引き継ぎが基準を渡さない）も同じ
            b.Sim.Diplomacy.Wars.RemoveAll(x => x.B == fr);
            sw = new GameViewModel(b.Sim, 1, null, null, nw);
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = fr, CivilWarParent = me });
            DetectEvents(sw); DetectEvents(sw);
            Assert.Equal(1, CivilWarStartLines(sw, fr.Name) - CivilWarStartLines(nw, fr.Name));   // 引き継いだ年代記の 1 本の上に新しい 1 本
            Assert.Equal(0, CivilWarStartLines(sw, third.Name));
        }
        finally { vm.Shutdown(); nw?.Shutdown(); sw?.Shutdown(); }
    }

    [Fact]
    public void CivilWarStart_SameNationReattach_KeepsTheCarriedBase()
    {
        // 同じ国の付け直し：引き継いだ前回値は上書きしない＝付け直しの四半期に始まった内戦は 1 本出る
        var (b, vm, w, me, fr, third) = PlayerBoard();
        GameViewModel? nw = null;
        try
        {
            DetectEvents(vm);                                                                  // 基準（内戦なし）
            b.Sim.Diplomacy.Wars.Add(new War { A = me, B = third, CivilWarParent = me });
            nw = new GameViewModel(b.Sim, 0, null, null, vm);                                  // 同じ国＝引き継ぎが前回値を渡し、構築子が検出を回す
            Assert.Equal(1, CivilWarStartLines(nw, third.Name));
        }
        finally { vm.Shutdown(); nw?.Shutdown(); }
    }

    [Fact]
    public void Reattach_CarriesEveryTurningPointBase()
    {
        // 前回値の欄（_prev*・_pf*・法の門）は全て引き継ぎの 1 本に書く＝欄を足して書き忘れると赤
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "ViewModels", "GameViewModel.Carry.cs"));
        string news = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "ViewModels", "GameViewModel.News.cs"));
        var names = System.Text.RegularExpressions.Regex.Matches(news, @"\b(_prev[A-Z]\w*|_pf[A-Z]\w*|_law(GatePrev|Seen))\b").Select(m => m.Value).Distinct().ToList();
        Assert.True(names.Count >= 28, $"前回値の欄の拾い方が崩れた（{names.Count} 件）");
        Assert.All(names, n => Assert.Contains("prev." + n, src));
    }

    [Fact]
    public void Spectate_FollowNotice_UsesTheFullWidthColon()
    {
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "ViewModels", "GameViewModel.cs"));
        Assert.Contains("映す国：{toName}", src);
        Assert.DoesNotContain("映す国:", src);
    }
}
