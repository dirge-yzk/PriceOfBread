using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using PriceOfBread.App.Controls;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.Views.Pages;

/// <summary>生産のページ（設計 §3-3）。欄の並べの表（ページごとに 1 つだけ手で書く）と、盤の操作ハンドラ（財ノードの選択・空きのドラッグで盤を動かす）。
/// ★2026-08-10のUI分割：GameView.axaml.cs にあった生産タブ用のハンドラ4本を**そのまま**旧の生産タブへ移した物を、(501) 段3 で旧のタブごとこのページへ移した（挙動は不変）。
///   ドラッグ量は e.GetPosition(this) の差分なので、基準を移しても原点差は打ち消し合う。</summary>
public partial class ProductionPage : UserControl
{
    /// <summary>このページの幅がこれ以上のとき、盤の列と他の欄の列の 2 つに分ける（盤が幅の約 56%＝1 行に 3 枚以上並ぶ）。これ未満は 1 つの列に全部を積み、高さに入らない欄は同じ比で狭める。</summary>
    public const double WideWidth = 1300;
    private const double MainShare = 0.56, SideShare = 1 - MainShare;

    /// <summary>欄の宣言（鍵・名前・最小の行数・余りの高さの重み）と置き場（列ごとに上から下）。
    /// 並びは 財詳細 → 州別の工場（札の ▲▼ で開く）→ 財の表（作者の指示 2026-12-15「財の表は州別の工場の下に配置」・財を選んでいる間は財の表を出さない）。
    /// 狭いとき＝1 つの PageGrid（サプライチェーンの下に全部を 1 列）／広いとき＝盤の列（サプライチェーン）と他の欄の列の 2 つの PageGrid。
    /// 財詳細の欄は中身に合わせず、重みで高さを取り、中身をその高さに合わせる（流さない・グラフが残りの高さを分け合う・作者 12-15「スクロールにならないように」）。
    /// 戻り値は [主の表] か [主の表, 側の表]。</summary>
    public static PageTable[] BuildPlans(bool wide, bool full = false)
    {
        var supply = new SectionSpec("supply", "サプライチェーン", MinRows: 14, Weight: 3);
        var detail = new SectionSpec("detail", "財詳細", MinRows: 9, Weight: 5);
        var regions = new SectionSpec("regions", "州別の工場", MinRows: 6, Weight: 4);
        var goods = new SectionSpec("goods", "財の表", MinRows: 6, Weight: 3);
        // 工場全体の定員の棒と労働力は、生産のページの上の行（ProductionHost）にある（作者の指示 2026-12-09・12-15）
        var side = new System.Collections.Generic.List<SectionSpec> { detail, regions, goods };
        if (!wide)
        {
            var all = new System.Collections.Generic.List<SectionSpec> { supply };
            all.AddRange(side);
            return [new PageTable(all, [all.Select(s => s.Key).ToList()])];
        }
        if (full)
        {
            // 全面（Q）：盤だけで左の列を使い切り（高さも幅も盤が主）。右の列は旧の生産タブの右パネルと同じ固定の幅で 1 列に積む
            return
            [
                new PageTable([supply], [["supply"]]),
                new PageTable(side, [side.Select(s => s.Key).ToList()]),
            ];
        }
        return
        [
            new PageTable([supply], [["supply"]]),
            new PageTable(side, [["detail"], ["regions", "goods"]]),
        ];
    }

    private void OnStepArrowPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Shift) == 0) return;
        if ((e.Source as Avalonia.Visual)?.GetSelfAndVisualAncestors().OfType<Button>().FirstOrDefault() is { Tag: System.Windows.Input.ICommand ten, IsEnabled: true } b
            && b.Classes.Contains("counter") && ten.CanExecute(null))
        {
            ten.Execute(null);
            e.Handled = true;
        }
    }

    private GameViewModel? _vm;
    private (bool Wide, bool Full)? _applied;   // 今の並べ（広い・盤を主にした並べか）

    /// <summary>盤を主にした並びのとき、右の列（財の表ほか）の固定の幅。旧の生産タブの右パネルは 530 だったが、左右の縁の釦・枠・欄の縁の分（約 60）が盤の視野を削るので、
    /// 盤の視野が旧と同じ約 1380（1 行 6 枚）になるようその分を引いた（530 のままでは視野 1306＝5 枚だった）。</summary>
    public const double FullSideWidth = 560;   // 500→560＝州別の工場の「状況」の列と長い見出し（作者の指示 2026-11-29）。440 では財の表の右端の見出し（国営・民営）が切れた（V19）

    public ProductionPage()
    {
        InitializeComponent();
        // ▲▼の釦：Shift を押しながらなら 10 単位の命令（釦の Tag）へ差し替える（押下を先に拾い、釦自身の 1 単位の命令は走らせない）
        AddHandler(PointerPressedEvent, OnStepArrowPressed, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // 表・盤・州別は欄の高さに合わせる＝見出しを止めて行だけを欄の中で流す
        SectionFit.Attach(SupplySection, BoardBody);
        SectionFit.Attach(GoodsSection, GoodsTable);
        SectionFit.Attach(RegionsSection, RegionsBody);
        SectionFit.Attach(DetailSection, DetailBody);   // 財詳細も欄の高さに合わせる＝流さない（作者の指示 2026-12-15）
        // 州別の工場は自前の行の並び＝行の下端を欄へ教え、最後の行が半分で切れないようにする
        RegionsRows.RowControls = () => RegionsList.ItemsPanelRoot?.Children ?? (IEnumerable<Control>)System.Array.Empty<Control>();
        // 財の表の行を押す＝その財を選ぶ（盤の財を押したのと同じ動詞）
        GoodsTable.RowActivated += key => { if (_vm is not null && int.TryParse(key, out int gid)) _vm.SelectProdGood(gid); };
        // 盤は視野の幅に追従する（分割の枠の幅に合わせて並べ直す）
        ProdScroll.PropertyChanged += (_, e) => { if (e.Property == Visual.BoundsProperty) FeedViewport(); };
        PageRoot.PropertyChanged += (_, e) => { if (e.Property == Visual.BoundsProperty) ApplyLayout(); };
        DataContextChanged += (_, _) => AttachVm();
        ApplyLayout();
    }

    private void AttachVm()
    {
        _vm = DataContext as GameViewModel;
        ApplyLayout();
        FeedViewport();
    }

    /// <summary>ページの幅から、1 列か 2 列か（盤の列＋他の欄の列）を決め、欄を動かして並べの表を付け直す。設備の欄は旗が 0 の世界では欄ごと出さない（並べの表からも外す）。</summary>
    private void ApplyLayout()
    {
        bool wide = PageRoot.Bounds.Width >= WideWidth;
        bool full = wide;   // 生産は中央いっぱいに出る（2026-11-04 に分割を廃止）＝広ければ盤を主にした並べ
        if (_applied == (wide, full)) return;   // 同じ形なら置き直さない（幅が少し動くたびに並べの表を付け直して測り直しを連鎖させない）
        _applied = (wide, full);
        var sideSections = new Control[] { DetailSection, RegionsSection, GoodsSection };
        var home = wide ? SideGrid : MainGrid;
        foreach (var s in sideSections)
            if (!ReferenceEquals(s.Parent, home)) { (s.Parent as Panel)?.Children.Remove(s); home.Children.Add(s); }
        var plans = BuildPlans(wide, full);
        MainGrid.Table = plans[0];
        SideGrid.Table = wide ? plans[1] : null;
        SideGrid.IsVisible = wide;
        if (full)
        {
            PageRoot.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            PageRoot.ColumnDefinitions[1].Width = new GridLength(FullSideWidth, GridUnitType.Pixel);
        }
        else
        {
            PageRoot.ColumnDefinitions[0].Width = new GridLength(wide ? MainShare : 1, GridUnitType.Star);
            PageRoot.ColumnDefinitions[1].Width = new GridLength(wide ? SideShare : 0, wide ? GridUnitType.Star : GridUnitType.Pixel);
        }
    }

    private void FeedViewport()
    {
        if (_vm is not null && ProdScroll.Bounds.Width > 0) _vm.SetProdViewport(ProdScroll.Bounds.Width);
    }

    // 生産タブ：財ノードのクリック＝選択（同じ財の再クリックで解除）。ホバーでは再構築しない＝軽量
    private void OnProdNodePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border b && b.DataContext is ViewModels.ProdNode node && DataContext is ViewModels.GameViewModel vm)
        {
            vm.SelectProdGood(node.GoodId);
            e.Handled = true;
        }
    }

    // 札の矢印の場所の押下は札へ抜けさせない（押せない矢印＝無効のボタンは当たり判定から外れ、押下が札の OnProdNodePressed へ届いていた）
    private void OnArrowZonePressed(object? sender, PointerPressedEventArgs e) => e.Handled = true;

    // 財詳細のレシピの欄を押す＝その財の配線をそのレシピに替える（作者 2026-12-16）
    private void OnProdRecipePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control c && c.DataContext is ViewModels.ProdRecipeChart r && DataContext is ViewModels.GameViewModel vm)
        {
            vm.SelectProdRecipe(r.Key);
            e.Handled = true;
        }
    }

    // 生産タブ：空き領域のドラッグで画面（グラフ）を移動。ノード上の押下は上でHandled済み＝ここには来ない
    private ScrollViewer? _prodScroll;
    private bool _prodPanning;
    private Point _prodPanStart;
    private Vector _prodPanOffset0;
    private bool _prodPanMoved;                   // 押下からドラッグ閾値を超えたか（超えなければ背景クリック＝選択解除で一覧へ）
    private const double ProdClickSlopPx = 5.0;   // クリックとドラッグの境（px）
    // 財を選んだ時の自動スクロール（2026-08-02の ScrollGraphToX）は廃止（作者仕様2026-08-09 項目12）＝
    // 選ぶたびに視界が飛ぶと隣のノードを続けて押せない。視点はドラッグとスクロールバーだけが動かす。
    private void OnProdPanPressed(object? sender, PointerPressedEventArgs e)
    {
        // 分割前は GameView 側から FindControl("ProdScroll") で引いていた同じ実体。x:Name の生成フィールドを直に使う
        // ＝名前が食い違えば**コンパイルで落ちる**（GUI起動できない環境では、これが結線の唯一の証拠になる）。
        _prodScroll ??= ProdScroll;
        if (_prodScroll is null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;   // 左ボタンのみパン開始（地図側 OnPressed と同じ流儀）
        _prodPanning = true;
        _prodPanMoved = false;
        _prodPanStart = e.GetPosition(this);
        _prodPanOffset0 = _prodScroll.Offset;
        e.Pointer.Capture(sender as IInputElement);
        e.Handled = true;
    }
    private void OnProdPanMoved(object? sender, PointerEventArgs e)
    {
        if (_prodPanning && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) _prodPanning = false;   // 押していないのにパン中＝離しを取り逃した（地図の OnMoved と同じ守り）
        if (!_prodPanning || _prodScroll is null) return;
        var d = e.GetPosition(this) - _prodPanStart;
        if (System.Math.Abs(d.X) > ProdClickSlopPx || System.Math.Abs(d.Y) > ProdClickSlopPx) _prodPanMoved = true;
        _prodScroll.Offset = new Vector(_prodPanOffset0.X - d.X, _prodPanOffset0.Y - d.Y);
    }
    private void OnProdPanCaptureLost(object? sender, PointerCaptureLostEventArgs e) => _prodPanning = false;   // 窓の外で離した・別のアプリへ移った＝離した知らせが来ない（地図の PointerCaptureLost と同じ）
    private void OnProdPanReleased(object? sender, PointerReleasedEventArgs e)
    {
        // 動かさずに離した＝背景クリック＝財の選択を解除して一覧へ戻す（✕ボタン/TAB2段閉じと同じ既存経路）。
        // ノード上の押下は OnProdNodePressed が Handled 済みでここに来ない＝ノードクリックと衝突しない。
        if (_prodPanning && !_prodPanMoved && DataContext is ViewModels.GameViewModel vm)
            vm.CloseProdDetailCommand.Execute(null);
        _prodPanning = false;
        e.Pointer.Capture(null);
    }
}
