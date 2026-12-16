// GameViewModel.ProductionFlow.cs ＝ 生産のページの選択財の欄のうち、稼働率と一番の足かせ・レシピごとの生産コストの推移・販売価格の推移・工場の定員（作者の指示 2026-12-15）。
// 材料と用途の表・稼働率の内訳の全行・費用の内訳と価格の積み上げの文字の表・世界の中の割合は外した（作者 12-15「選んだ財の表示はスクロールにならないように」＝欄に収める）。
// 費用と価格はどちらも「採算」と同じ側で読む＝作り手の居る州の能力で重みを付けた値（ProductionDiag.ExplainRecipeCosts・為替で £ へ）。記録は GameViewModel.PriceSeries.cs。
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using PriceOfBread.App.Controls;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

/// <summary>選択財の欄のレシピ 1 本。<see cref="Title"/>＝「石炭×0.87 + 鉄×0.97」（労働も含む・作者 12-15「A×0.5 + B×1」）。
/// <see cref="Cost"/>＝そのレシピの生産コストの推移（四半期・£）・<see cref="Price"/>＝同じ目盛りに重ねる販売価格の推移・<see cref="CostNow"/>＝今の生産コスト。
/// <see cref="Cheapest"/>＝レシピが 2 本以上ある時、解禁されたうちで今の生産コストが一番安い物（作者 12-15「採用される最安値レシピは枠で囲む」）。</summary>
public sealed record ProdRecipeChart(string Title, IReadOnlyList<double> Cost, IReadOnlyList<double> Price, string CostNow, bool Cheapest, bool Open, bool HasLine);

/// <summary>選択財の欄の価格のマス（販売価格＝自国・世界価格の推移）。グラフの 2 列の並びの先頭に置く（作者 2026-12-16「高さを半分以下（ヘッダーのグラフと同じアスペクト比）」で空いた右下をレシピが使う）。</summary>
public sealed record ProdPriceChart(IReadOnlyList<double> Sale, IReadOnlyList<double> World, string SaleNow, string WorldNow, bool HasLine);

/// <summary>上の行の労働力の 1 つ（名前と需要−供給）。</summary>
public sealed record ProdLaborChip(string Name, string Gap);

public partial class GameViewModel
{
    [ObservableProperty] private string _prodFlowFactories = "";
    // 稼働率と一番の足かせ（作者の指示 2026-12-15：内訳の全行は外し、稼働率が満ちていない時に一番小さい因子を 1 つだけ横に書く）
    [ObservableProperty] private string _prodUtilText = "—";
    [ObservableProperty] private IBrush _prodUtilBrush = PUtilText;
    [ObservableProperty] private string _prodUtilLimit = "";
    // レシピごとの生産コストの推移（左）と販売価格の推移（右）
    [ObservableProperty] private IReadOnlyList<ProdRecipeChart> _prodRecipes = [];
    [ObservableProperty] private IReadOnlyList<double> _prodSalePrice = System.Array.Empty<double>();
    [ObservableProperty] private IReadOnlyList<double> _prodFlowPriceWorld = System.Array.Empty<double>();
    [ObservableProperty] private bool _prodFlowHasPrice;
    [ObservableProperty] private string _prodSalePriceNow = "";
    [ObservableProperty] private string _prodFlowWorldPriceNow = "";
    /// <summary>グラフの 2 列の並び＝価格のマス（<see cref="ProdPriceChart"/>）→レシピ（<see cref="ProdRecipeChart"/>）の順。</summary>
    [ObservableProperty] private IReadOnlyList<object> _prodChartCells = [];
    /// <summary>価格の線の目盛りの書式（単価 £0.00）。</summary>
    public static System.Func<double, string> PriceLabelFormat { get; } = v => Fmt.Of(Unit.PricePerUnit, v);

    // 工場の席（作者の指示 2026-12-06）：選んだ財の棒（農場・鉱山も・12-15）と、自国の工場全体の席（RefreshProdSeats）
    [ObservableProperty] private ProductionFlow.SeatLine _prodSeats;
    [ObservableProperty] private ProductionFlow.SeatLine _prodSeatsAll;
    [ObservableProperty] private bool _prodHasSeatsAll;

    /// <summary>上の行の労働力（労働の表の 3 行を横に並べる・作者の指示 2026-12-15「労働力は横ならべにする」）。</summary>
    [ObservableProperty] private IReadOnlyList<ProdLaborChip> _prodLaborItems = [];
    partial void OnProdLaborTableChanged(TableSnapshot value)
        => ProdLaborItems = value.Rows.Select(r => new ProdLaborChip(r.Name, r.Cells.Count > 1 ? r.Cells[1].Text : "")).ToList();

    /// <summary>工場の席の棒を作り直す（生産のページの更新と財の選びが呼ぶ）。</summary>
    private void RefreshProdSeats()
    {
        ProdSeatsAll = ProductionFlow.Seats(_player, -1);
        ProdHasSeatsAll = ProdSeatsAll.Valid;
        ProdSeats = _prodSelGood >= 0 ? ProductionFlow.SeatsOfSelected(_player, _prodSelGood) : default;
    }

    /// <summary>選んでいる財の番号（無ければ −1）。</summary>
    public int ProdSelectedGood => _prodSelGood;

    /// <summary>財の表の 1 周（RefreshProduction が作る）＝工場の数がその財の値を引く。</summary>
    private IReadOnlyList<GoodLine>? _sAllLines;

    /// <summary>選択財の欄の稼働率・レシピの推移・販売価格の推移を作り直す。</summary>
    public void RefreshProdFlow()
    {
        if (_sAllLines is not { } all) return;
        int gi = _prodSelGood;
        OnPropertyChanged(nameof(ProdSelectedGood));
        var line = gi >= 0 ? all.FirstOrDefault(l => l.Good == gi) : null;
        if (line is null)
        {
            ProdRecipes = []; ProdChartCells = []; ProdUtilText = "—"; ProdUtilLimit = "";
            return;
        }
        int built = line.State + line.Private, want = line.Planned - built;
        ProdFlowFactories = want > 0 ? $"{built}+{want}" : $"{built}";
        (ProdUtilText, ProdUtilBrush, ProdUtilLimit) = UtilAndLimit(gi);
        double ex = _player.ExchangeRate;
        var (sale, wld) = PriceHistoryOf(gi);
        ProdSalePrice = sale; ProdFlowPriceWorld = wld;
        ProdFlowHasPrice = sale.Count > 0;
        var rc = ProductionDiag.ExplainRecipeCosts(_player, gi);
        double sNow = SalePriceNow(gi, rc);
        double wNow = gi < _sim.Market.Price.Count ? _sim.Market.Price[gi] : double.NaN;
        ProdSalePriceNow = sNow > 1e-9 ? Fmt.Of(Unit.PricePerUnit, sNow) : "—";
        ProdFlowWorldPriceNow = wNow > 1e-9 ? Fmt.Of(Unit.PricePerUnit, wNow) : "—";
        ProdRecipes = RecipeCharts(gi, rc, sale, ex);
        ProdChartCells = [new ProdPriceChart(sale, wld, ProdSalePriceNow, ProdFlowWorldPriceNow, ProdFlowHasPrice), .. ProdRecipes];
    }

    /// <summary>レシピ 1 本ずつの推移の絵。作り手が居なければ目録の既定のレシピを 1 本（首都の価格で積んだ材料費だけ・線なし）。</summary>
    private List<ProdRecipeChart> RecipeCharts(int gi, ProductionDiag.RecipeCost[] rc, IReadOnlyList<double> sale, double ex)
    {
        var o = new List<ProdRecipeChart>(System.Math.Max(1, rc.Length));
        if (rc.Length == 0)
        {
            var c = ProductionDiag.ExplainCostByRecipe(_player, _player.Region, gi)[0];
            string t = RecipeExpr(Catalog.Goods[gi].Inputs);
            if (t.Length > 0) o.Add(new ProdRecipeChart(t, [], [], c.Mc > 1e-9 ? Fmt.Of(Unit.PricePerUnit, c.Mc * ex) : "—", false, c.Open, false));
            return o;
        }
        int cheap = -1;
        if (rc.Length > 1)
            for (int i = 0; i < rc.Length; i++)
                if (rc[i].Open && (cheap < 0 || rc[i].Mc < rc[cheap].Mc)) cheap = i;
        for (int i = 0; i < rc.Length; i++)
        {
            var r = rc[i];
            string t = RecipeExpr(r.Inputs);
            if (t.Length == 0) t = r.RecipeName;
            var cost = RecipeCostHistoryOf(gi, r.Key);
            o.Add(new ProdRecipeChart(t, cost, sale, Fmt.Of(Unit.PricePerUnit, r.Mc * ex), i == cheap, r.Open, cost.Count > 0));
        }
        return o;
    }

    /// <summary>自国で作り手の居るレシピの本数が一番多い財（撮影の確かめ用＝選択財の欄はグラフが高さを分け合うので、本数が多いほど 1 本が低い）。</summary>
    internal (int Count, string Name) MaxRecipeCount()
    {
        int maxN = 0; string name = "";
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            int n = ProductionDiag.ExplainRecipeCosts(_player, g).Length;
            if (n > maxN) { maxN = n; name = Catalog.Goods[g].Name; }
        }
        return (maxN, name);
    }

    /// <summary>レシピの式（作者 12-15「A×0.5 + B×1」）＝投入の財名×産出 1 単位あたりの量を「 + 」でつなぐ。労働も書く（加工の手間はレシピで違う）。</summary>
    public static string RecipeExpr(IEnumerable<Input> inputs)
        => string.Join(" + ", inputs.Where(i => i.GoodId >= 0 && i.GoodId < Catalog.Goods.Length).Select(i => $"{Catalog.Goods[i.GoodId].Name}×{i.QtyPerOutput:0.###}"));

    /// <summary>稼働率と、満ちていない時の一番の足かせ（エンジンの恒等式 <c>稼働率 ＝ 採算 × 投入充足 × 在庫調整 × 目標への追いつき</c>＝<see cref="ProductionDiag.UtilParts.Rebuilt"/> の一番小さい因子）。
    /// 投入充足が足かせの時は一番足りない投入の名前を添える（労働の不足もここで名指す）。</summary>
    private (string Text, IBrush Brush, string Limit) UtilAndLimit(int gi)
    {
        var u = ProductionDiag.ExplainUtilization(_player, gi);
        if (!(u.Capacity > QtyEps)) return ("—", PUtilText, "");
        bool low = u.Utilization < MaterialFillThreshold;
        string text = Fmt.Share(u.Utilization);
        if (!low || !u.Valid) return (text, PUtilText, "");
        var factors = new (string Label, double V)[]
        {
            ("採算", u.ProfitFactor),
            ("投入充足", u.InputFill),
            ("在庫調整", u.InventoryAdjust),
            ("目標への追いつき", u.Inertia),   // 産出÷目標（前の月からの動きの遅れ）。目標が下がった直後は 100% を超える
        };
        int k = 0;
        for (int i = 1; i < factors.Length; i++) if (factors[i].V < factors[k].V) k = i;
        string limit = $"{factors[k].Label} {Fmt.Share(factors[k].V)}";
        if (k == 1)
        {
            var (bn, fill) = ProductionFlow.Bottleneck(_player, gi);
            if (bn >= 0 && fill < MaterialFillThreshold) limit += $"（{Catalog.Goods[bn].Name} {Fmt.Share(fill)}）";
        }
        return (text, PMinus, limit);
    }
}
