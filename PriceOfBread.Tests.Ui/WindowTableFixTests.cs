using System.Reflection;
using PriceOfBread.App;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore.Display;
using PriceOfBread.App.Layout;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>(2279) c354wn 画面の窓と年表の誤り 10 件の番人。実際の GameViewModel を作って確かめる（タイマーは動かさず Shutdown で止める・画面は出さない）。期待は手の数か盤で作る。</summary>
[Collection("LayoutStore")]   // 窓の開閉は配置を保存する＝保存先を一時の場所へ向け、同じ集まりの試験と同時に走らせない（作者の本物の配置を書かない）
public class WindowTableFixTests : IDisposable
{
    private readonly string? _oldPath = LayoutStore.PathOverride;
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pob_wn_layout_" + Guid.NewGuid().ToString("N"));
    public WindowTableFixTests() { LayoutStore.PathOverride = Path.Combine(_dir, "配置.json"); }
    public void Dispose() { LayoutStore.PathOverride = _oldPath; try { Directory.Delete(_dir, true); } catch { } }

    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    private static (MultiNationSim Sim, GameViewModel Vm, World W, Power Me, World Fw) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 2279UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var me = w.SelfPower!;
        me.IsPlayer = true;
        foreach (var p in sim.Diplomacy.Powers) if (p != me) sim.Diplomacy.SeedTension(me, p, 0);   // 緊張の窓を混ぜない
        return (sim, new GameViewModel(sim, 0), w, me, sim.Nations[1].World);
    }

    private static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, NP)!.GetValue(o)!;
    private static void Set(object o, string name, object? v) => o.GetType().GetField(name, NP)!.SetValue(o, v);
    private static object? Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, NP)!.Invoke(o, args);
    private static object? CallStatic(string name, params object?[] args) => typeof(GameViewModel).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args);
    private static Region Port(World w) => w.Regions.First(r => r.IsPort && MapData.CityCoords.ContainsKey(r.Name) && !ReferenceEquals(r, w.Region));
    private static MapHoverInfo Hover(GameViewModel vm, Region rg) => (MapHoverInfo)Call(vm, "ProvinceHoverOf", rg)!;
    private static string PortLine(MapHoverInfo h) => h.Lines.First(l => l.Text.StartsWith("港の取引額")).Text;
    private static void RefreshAll(GameViewModel vm) => Call(vm, "Refresh", true);

    // ---- B57：窓「州」の中身が最後に押した時の値のまま更新されない ----
    [Fact]
    public void B57_ShownProvince_FollowsTheQuarterRefresh()
    {
        var (_, vm, w, _, _) = Board();
        try
        {
            var rg = Port(w);
            rg.LastPortThroughput = 3000;
            vm.MapHover = Hover(vm, rg);
            Assert.Equal($"港の取引額：{Fmt.Money(1000)}/月", PortLine(vm.ShownHover!));
            rg.LastPortThroughput = 9000;
            RefreshAll(vm);   // 四半期の更新
            Assert.Equal($"港の取引額：{Fmt.Money(3000)}/月", PortLine(vm.ShownHover!));   // 今の値（手の数＝9000÷3）
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void B57_ShownProvince_TitleFollowsTheNewOwnerAfterCession()
    {
        var (sim, vm, w, _, fw) = Board();
        try
        {
            var rg = Port(w);
            vm.MapHover = Hover(vm, rg);
            string before = vm.ShownHover!.Title;
            w.Regions.Remove(rg); fw.Regions.Add(rg);   // 割譲＝州の持ち主が替わる
            RefreshAll(vm);
            Assert.NotEqual(before, vm.ShownHover!.Title);
            Assert.Contains(PowerLabel.Of(fw.SelfPower!, sim.Diplomacy.Wars), vm.ShownHover.Title);
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void B57_ClosedWindow_IsNotRebuilt_UntilReopened()
    {
        var (_, vm, w, _, _) = Board();
        try
        {
            var rg = Port(w);
            rg.LastPortThroughput = 3000;
            vm.MapHover = Hover(vm, rg);
            var old = vm.ShownHover;
            vm.Layout.Toggle(Slot.Province);            // 閉じる
            Assert.False(vm.Layout.IsShown(Slot.Province));
            rg.LastPortThroughput = 9000;
            RefreshAll(vm);
            Assert.Same(old, vm.ShownHover);            // 閉じている間は作り直さない
            vm.Layout.Toggle(Slot.Province);            // 開き直す
            Assert.NotSame(old, vm.ShownHover);
            Assert.Equal($"港の取引額：{Fmt.Money(3000)}/月", PortLine(vm.ShownHover!));
        }
        finally { vm.Shutdown(); }
    }

    // ---- B54：港の取引額が四半期の途中で 1/3 や 2/3 になる ----
    [Theory]
    [InlineData(0, 3)]    // 四半期の頭＝前の四半期の 3 回ぶんが残っている
    [InlineData(29, 3)]
    [InlineData(30, 1)]   // 最初の月末の清算で 0 に戻って 1 回ぶん
    [InlineData(59, 1)]
    [InlineData(60, 2)]
    [InlineData(89, 2)]
    public void B54_ClearingsInAccumulation_FollowsTheDay(int day, int expected)
        => Assert.Equal(expected, (int)CallStatic("ClearingsInAccumulation", day)!);

    [Fact]
    public void B54_PortThroughputLine_IsEqualOnThe1st2nd3rdMonth()
    {
        var (_, vm, w, _, _) = Board();
        try
        {
            var rg = Port(w);
            var cache = Get<Dictionary<Region, MapHoverInfo>>(vm, "_provHoverCache");
            // 毎月の取引が £300（同じ盤）：累計は 1 か月目 300・2 か月目 600・3 か月目（と次の四半期の頭）900
            foreach (var (day, cum) in new[] { (30, 300.0), (60, 600.0), (0, 900.0) })
            {
                Set(vm, "_dayInQuarterUI", day);
                rg.LastPortThroughput = cum;
                cache.Clear();
                Assert.Equal($"港の取引額：{Fmt.Money(300)}/月", PortLine(Hover(vm, rg)));
            }
        }
        finally { vm.Shutdown(); }
    }

    // ---- B55：州を得た四半期に教育費と専売の予測が跳ねる・失った四半期に 0 になる ----
    [Fact]
    public void B55_CumDelta_CountsOnlyRegionsPresentAtBothTimes()
    {
        var (_, vm, w, _, fw) = Board();
        try
        {
            var a = w.Regions[0]; var gained = fw.Regions[0];
            var prev = new Dictionary<Region, (double Edu, double Monop)> { [a] = (60, 4) };
            a.CumEducationCost = 100; a.CumStateMonopolyRevenue = 10;
            gained.CumEducationCost = 1000; gained.CumStateMonopolyRevenue = 500;   // 得た州の過去の累計（大きい）
            var d = ((double Edu, double Monop))CallStatic("CumDeltaAndRebase", new List<Region> { a, gained }, prev)!;
            Assert.Equal(40, d.Edu); Assert.Equal(6, d.Monop);                       // 手の数＝100−60 と 10−4（得た州は混ざらない）
            gained.CumEducationCost = 1030;
            var d2 = ((double Edu, double Monop))CallStatic("CumDeltaAndRebase", new List<Region> { gained }, prev)!;   // a は失った
            Assert.Equal(30, d2.Edu);                                                 // 負にならず、残った州の分だけ（旧は 0 へ丸めて 30 を失った）
            Assert.Equal(0, d2.Monop);
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void B55_QuarterForecast_WithAMovedRegion_EqualsTheBoardWithoutTheMove()
    {
        var (_, vm, w, _, fw) = Board();
        try
        {
            var own = w.Regions[0]; var gained = fw.Regions[0];
            own.CumEducationCost += 90; own.CumStateMonopolyRevenue += 30;            // この四半期の自国の分（手の数）
            gained.CumEducationCost += 900000; gained.CumStateMonopolyRevenue += 300000;   // 累計の大きい州
            fw.Regions.Remove(gained); w.Regions.Add(gained);                          // 州を得る
            Set(vm, "_prevQuarterStamp", w.Year * Calendar.QuartersPerYear + w.Quarter - 1);
            RefreshAll(vm);
            Assert.Equal(30.0, Get<double>(vm, "_eduMonthly"));                       // 90÷3
            Assert.Equal(10.0, Get<double>(vm, "_stateMonopMonthly"));                // 30÷3
        }
        finally { vm.Shutdown(); }
    }

    // ---- B61・B58：政体をめぐる内戦の反乱側が〈独立して建国された〉と出る・革命で終わった内戦の行が二重に出る ----
    private static (MultiNationSim Sim, GameViewModel Vm, Power Me, Power Reb) Board3()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 2279UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations.First(n => Instruments.NameOf(n.World) == "イギリス");
        typeof(MultiNationSim).GetMethod("SpawnNation", NP)!.Invoke(sim, [uk, new List<Region> { uk.World.Regions[^1] }, null]);
        var me = sim.Nations[0].World.SelfPower!; me.IsPlayer = true;
        foreach (var p in sim.Diplomacy.Powers) if (p != me) sim.Diplomacy.SeedTension(me, p, 0);
        return (sim, new GameViewModel(sim, 0), me, sim.Nations[^1].World.SelfPower!);
    }

    private static List<string> CivilAnnals(GameViewModel vm, Power reb) =>
        Get<List<AnnalRow>>(vm, "_annals").Select(a => a.Text).Where(t => t.Contains(reb.Name) || t.Contains("内戦") || t.Contains("開戦") || t.Contains("講和")).ToList();

    private static List<string> RunCivilWar(bool secession)
    {
        var (sim, vm, me, reb) = Board3();
        try
        {
            Call(vm, "DetectEvents");                                                  // 前回値の基準化
            Get<HashSet<long>>(vm, "_prevPowerIds").Remove(reb.Id);                    // この四半期に反乱国が生まれた
            var war = new War { A = me, B = reb, CivilWarParent = me, CivilWarSecession = secession };
            sim.Diplomacy.Wars.Add(war);
            Call(vm, "DetectEvents");
            sim.Diplomacy.Wars.Remove(war);                                           // 次の四半期に終わる
            Call(vm, "DetectEvents");
            return CivilAnnals(vm, reb);
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void B61_RegimeCivilWar_AnnalsHaveOneStartAndOneEnd_WithoutTheWordIndependence()
    {
        var a = RunCivilWar(secession: false);
        Assert.Equal(2, a.Count);
        Assert.Contains(a, t => t.Contains("で内戦が起き、") && t.Contains("が立った"));
        Assert.Contains(a, t => t.EndsWith("内戦が決着した"));
        Assert.DoesNotContain(a, t => t.Contains("独立"));
        Assert.DoesNotContain(a, t => t.Contains("開戦") || t.Contains("講和"));
    }

    [Fact]
    public void B61_Secession_AnnalsHaveOneStartAndOneEnd()
    {
        var a = RunCivilWar(secession: true);
        Assert.Equal(2, a.Count);
        Assert.Contains(a, t => t.Contains("から独立を宣言した"));
        Assert.Contains(a, t => t.EndsWith("内戦が決着した"));
        Assert.DoesNotContain(a, t => t.Contains("独立して建国") || t.Contains("開戦") || t.Contains("講和"));
    }

    [Fact]
    public void B58_RevolutionWonLine_FromTheEventRecordForm_IsDroppedFromTheTimeline()
    {
        var (_, vm, me, reb) = Board3();
        try
        {
            string won = EventRecord.Make(EventForm.RevolutionWon, 1800, [EventRef.Actor(reb), EventRef.Target(me)], []).Text;
            Assert.Contains("（革命の成就", won);
            Assert.Equal(NewsKinds.Scope.Drop, NewsKinds.Classify(won).Scope);          // 四半期の末の再統合の行と重なるので出さない（旧は閉じ括弧つきの語で当たらず二重）
            string began = EventRecord.Make(EventForm.CivilWarBegan, 1800, [EventRef.Actor(reb), EventRef.Target(me)], []).Text;
            Assert.Equal(NewsKinds.Scope.World, NewsKinds.Classify(began).Scope);       // 始まりの行は年表に 1 行
            Assert.DoesNotContain("独立", began);
        }
        finally { vm.Shutdown(); }
    }

    // ---- B131：2 度目以降の国債の不履行が年代記に出ない ----
    [Fact]
    public void B131_SecondSovereignDefault_AppearsInTheAnnals_OwnAndForeign()
    {
        var (sim, vm, w, me, fw) = Board();
        try
        {
            var fr = fw.SelfPower!;
            Call(vm, "DetectEvents"); Call(vm, "DetectEvents");                         // 基準化と、外国の前回値の取り込み
            int Count(string who) => Get<List<AnnalRow>>(vm, "_annals").Count(a => a.Text == $"{who}が債務不履行");
            w.HadSovereignDefault = true; w.SovereignDefaultCount = 1; fw.HadSovereignDefault = true; fw.SovereignDefaultCount = 1;
            Call(vm, "DetectEvents");
            Assert.Equal(1, Count(me.Name)); Assert.Equal(1, Count(fr.Name));
            Call(vm, "DetectEvents");
            Assert.Equal(1, Count(me.Name)); Assert.Equal(1, Count(fr.Name));          // 変わらなければ二度書かない
            w.SovereignDefaultCount = 2; fw.SovereignDefaultCount = 2;                  // 印はすでに立っている＝旧は見えなかった 2 度目
            Call(vm, "DetectEvents");
            Assert.Equal(2, Count(me.Name)); Assert.Equal(2, Count(fr.Name));
        }
        finally { vm.Shutdown(); }
    }

    // ---- B213：受け取った賠償が画面の〈戦費〉から差し引かれる ----
    [Fact]
    public void B213_MonthWarCost_ReparationsReceivedAreNotSubtracted()
    {
        int n = Enum.GetValues<TreasuryCat>().Cast<int>().Max() + 1;
        double[] Ledger(double army, double navy, double warCost) { var l = new double[n]; l[(int)TreasuryCat.Army] = army; l[(int)TreasuryCat.Navy] = navy; l[(int)TreasuryCat.WarCost] = warCost; return l; }
        double Cost(double[] prev, double[] now) => (double)CallStatic("MonthWarCostOf", prev, now)!;
        var prev = Ledger(1000, 500, 200);
        // 賠償を受けた月（区分〈戦費〉の台帳が +300）：陸軍の支出 100・海軍の支出 40 → 戦費は 140（旧は 140−300 で 0）
        Assert.Equal(140, Cost(prev, Ledger(900, 460, 500)));
        // 賠償を払った月（区分〈戦費〉が −250）：陸海軍 140 に払い 250 が入る
        Assert.Equal(390, Cost(prev, Ledger(900, 460, -50)));
        // 戦費の区分が動かない月は陸海軍の支出だけ
        Assert.Equal(140, Cost(prev, Ledger(900, 460, 200)));
    }

    // ---- B148：外国の持ち分が、名乗りの前の旧い名と旧い色で出る ----
    [Fact]
    public void B148_RenamedForeignRuler_ShowsTheSameNameAndColorAsItsHome()
    {
        var (sim, vm, w, _, fw) = Board();
        try
        {
            var fr = fw.SelfPower!;
            string baseName = fr.BaseName.Length > 0 ? fr.BaseName : fr.Name;
            Assert.True(sim.Diplomacy.RenameNation(fr, "新フランス帝国"));              // 名乗り
            var (name, color) = ((string, Avalonia.Media.Color))Call(vm, "ForeignRulerOf", baseName)!;
            Assert.Equal(PowerLabel.Of(fr, sim.Diplomacy.Wars), name);                // 本国の欄と同じ今の名
            Assert.Equal((Avalonia.Media.Color)Call(vm, "NationColorByName", "新フランス帝国")!, color);
            Assert.Equal(MapData.NationColor("新フランス帝国", 1), color);             // 本国の塗りの色（模型国の並びの番号 1）
            // 塗りの按分も同じ色：持分 100% を qForeign=8 で混ぜると 64/8 倍＝8×色
            var rg = w.Regions[0]; rg.ForeignRulers = [baseName]; rg.ForeignShares = [1.0];
            var mix = ((double R, double G, double B, ulong Sig))Call(vm, "ForeignMix", rg, 8)!;
            Assert.Equal(8.0 * color.R, mix.R); Assert.Equal(8.0 * color.G, mix.G); Assert.Equal(8.0 * color.B, mix.B);
        }
        finally { vm.Shutdown(); }
    }

    // ---- B56：国を選ぶ画面の強さが半角の括弧で出る ----
    [Fact]
    public void B56_StrengthLabel_UsesFullWidthParentheses()
    {
        var c = new NationChoice(0, "サルデーニャ", _ => { }, strength: "中堅");
        Assert.Equal("（中堅）", c.StrengthLabel);
        Assert.DoesNotContain("(", c.StrengthLabel); Assert.DoesNotContain(")", c.StrengthLabel);
        Assert.Equal("", new NationChoice(1, "x", _ => { }).StrengthLabel);
    }

    // ---- B62：確認の窓の ZIndex がほかの重ねる窓より小さく、F9 のロードの確認が後ろに隠れる ----
    [Fact]
    public void B62_ConfirmWindow_IsAboveEveryOtherModalWindow()
    {
        string axaml = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "Views", "GameView.axaml"));
        int layer = axaml.IndexOf("モーダル層", StringComparison.Ordinal);
        Assert.True(layer > 0);
        var borders = System.Text.RegularExpressions.Regex.Matches(axaml[layer..], @"<Border\b[^>]*?IsVisible=""\{Binding (\w+)\}""[^>]*?ZIndex=""(\d+)""", System.Text.RegularExpressions.RegexOptions.Singleline);
        var z = borders.ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value));
        Assert.True(z.ContainsKey("ConfirmOpen"));
        Assert.True(z.Count >= 5);                                                          // ほかの重ねる窓を読めている
        foreach (var kv in z.Where(kv => kv.Key != "ConfirmOpen")) Assert.True(z["ConfirmOpen"] > kv.Value, $"{kv.Key}={kv.Value}");
    }
}
