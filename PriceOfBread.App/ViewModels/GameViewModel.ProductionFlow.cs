// GameViewModel.ProductionFlow.cs ＝ 生産のページの「財の流れ」の形（作者の指示 2026-12-05・試作）。
// 左に財の表（盤の形と同じ表・同じ選び）、右に選んだ財の材料（上）・選んだ財の今（中）・加工先（下）。盤の形（供給の網）は残し、押し釦で切り替える。
// 行は本体の目録（SimCore/Display/ProductionFlow）が作る＝ここは選んだ財を渡して表の写しを置くだけ。
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PriceOfBread.App.Controls;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    /// <summary>生産のページを「財の流れ」の形で出しているか（既定は盤＝供給の網）。</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ProdBoardMode))] private bool _prodFlowMode;
    public bool ProdBoardMode => !ProdFlowMode;
    [RelayCommand] private void ShowProdBoard() => ProdFlowMode = false;
    [RelayCommand] private void ShowProdFlow() => ProdFlowMode = true;
    partial void OnProdFlowModeChanged(bool value) { if (value) { if (_sAllLines is null) RefreshProduction(); else RefreshProdFlow(); } }

    [ObservableProperty] private TableSnapshot _prodFlowMaterials = TableSnapshot.Empty;
    [ObservableProperty] private TableSnapshot _prodFlowUses = TableSnapshot.Empty;
    [ObservableProperty] private bool _prodFlowHasGood;
    [ObservableProperty] private bool _prodFlowHasMaterials;
    [ObservableProperty] private bool _prodFlowHasUses;
    [ObservableProperty] private string _prodFlowTitle = "";
    [ObservableProperty] private string _prodFlowTier = "";
    // 選んだ財の今（財の表の行と稼働率の内訳＝ProductionDiag.ExplainUtilization の全国値）
    [ObservableProperty] private string _prodFlowProd = "";
    [ObservableProperty] private string _prodFlowSold = "";
    [ObservableProperty] private string _prodFlowExp = "";
    [ObservableProperty] private string _prodFlowImp = "";
    [ObservableProperty] private string _prodFlowFactories = "";
    [ObservableProperty] private string _prodFlowUtil = "";
    [ObservableProperty] private string _prodFlowProfit = "";
    [ObservableProperty] private string _prodFlowInputFill = "";
    [ObservableProperty] private string _prodFlowMaterialFill = "";
    [ObservableProperty] private string _prodFlowInventory = "";
    [ObservableProperty] private string _prodFlowInertia = "";
    // 価格の推移（自国の首都の価格と世界価格・四半期・GameViewModel.PriceSeries.cs）と今の価格
    [ObservableProperty] private System.Collections.Generic.IReadOnlyList<double> _prodFlowPriceDomestic = System.Array.Empty<double>();
    [ObservableProperty] private System.Collections.Generic.IReadOnlyList<double> _prodFlowPriceWorld = System.Array.Empty<double>();
    [ObservableProperty] private bool _prodFlowHasPrice;
    [ObservableProperty] private string _prodFlowPriceNow = "";
    [ObservableProperty] private string _prodFlowWorldPriceNow = "";
    /// <summary>価格の線の目盛りの書式（単価 £0.00）。</summary>
    public System.Func<double, string> PriceLabelFormat { get; } = v => Fmt.Of(Unit.PricePerUnit, v);

    // 工場の席（作者の指示 2026-12-06）：選んだ財の席と、自国の工場全体の席。盤の形と流れの形の両方が読む（RefreshProdSeats）
    [ObservableProperty] private ProductionFlow.SeatLine _prodSeats;
    [ObservableProperty] private ProductionFlow.SeatLine _prodSeatsAll;
    [ObservableProperty] private bool _prodHasSeatsAll;

    /// <summary>工場の席の棒を作り直す（生産のページの更新と財の選びが呼ぶ・形に依らない）。</summary>
    private void RefreshProdSeats()
    {
        ProdSeatsAll = ProductionFlow.Seats(_player, -1);
        ProdHasSeatsAll = ProdSeatsAll.Valid;
        ProdSeats = _prodSelGood >= 0 ? ProductionFlow.Seats(_player, _prodSelGood) : default;
    }

    /// <summary>選んでいる財の番号（無ければ −1）＝見出しの絵。</summary>
    public int ProdSelectedGood => _prodSelGood;

    /// <summary>財の表の 1 周（RefreshProduction が作る）＝材料と加工先の行がその財の値を引く。</summary>
    private System.Collections.Generic.IReadOnlyList<GoodLine>? _sAllLines;

    /// <summary>流れの形の右側を作り直す。用途（加工先）の表は盤の形の「選んだ財」も読む（2026-12-09）＝形に依らず作る。</summary>
    public void RefreshProdFlow()
    {
        if (_sAllLines is not { } all) return;
        int gi = _prodSelGood;
        OnPropertyChanged(nameof(ProdSelectedGood));
        var line = gi >= 0 ? all.FirstOrDefault(l => l.Good == gi) : null;
        ProdFlowHasGood = line is not null;
        if (line is null)
        {
            ProdFlowMaterials = TableSnapshot.Empty; ProdFlowUses = TableSnapshot.Empty;
            ProdFlowHasMaterials = false; ProdFlowHasUses = false;
            return;
        }
        var mats = ProductionFlow.Materials(_player, gi, all);
        var uses = ProductionFlow.Uses(_player, gi, all);
        ProdFlowMaterials = TableSnapshot.From((ProductionFlow.MaterialTable with { Rows = (_, _) => mats }).Read(_sim, _player));
        ProdFlowUses = TableSnapshot.From((ProductionFlow.UseTable with { Rows = (_, _) => uses }).Read(_sim, _player));
        ProdFlowHasMaterials = mats.Count > 0;
        ProdFlowHasUses = uses.Count > 0;
        ProdFlowTitle = line.Name;
        ProdFlowTier = TierLabel(gi);
        ProdFlowProd = Fmt.Qty(line.Prod);
        ProdFlowSold = Fmt.Qty(line.Sold);
        ProdFlowExp = Fmt.Qty(line.Exp);
        ProdFlowImp = Fmt.Qty(line.Imp);
        int built = line.State + line.Private, want = line.Planned - built;
        ProdFlowFactories = want > 0 ? $"{built}+{want}" : $"{built}";
        var u = ProductionDiag.ExplainUtilization(_player, gi);
        string P(double v) => u.Valid ? Fmt.Share(v) : "—";
        ProdFlowUtil = u.Capacity > QtyEps ? Fmt.Share(u.Utilization) : "—";
        ProdFlowProfit = P(u.ProfitFactor);
        ProdFlowInputFill = P(u.InputFill);
        ProdFlowMaterialFill = u.Output > QtyEps ? Fmt.Share(u.MaterialFill) : "—";
        ProdFlowInventory = P(u.InventoryAdjust);
        ProdFlowInertia = P(u.Inertia);
        var (dom, wld) = PriceHistoryOf(gi);
        ProdFlowPriceDomestic = dom; ProdFlowPriceWorld = wld;
        ProdFlowHasPrice = dom.Count > 0;
        double dNow = gi < _player.Region.Markets.Length ? _player.Region.Markets[gi].Price * _player.ExchangeRate : double.NaN;
        double wNow = gi < _sim.Market.Price.Count ? _sim.Market.Price[gi] : double.NaN;
        ProdFlowPriceNow = dNow > 1e-9 ? Fmt.Of(Unit.PricePerUnit, dNow) : "—";
        ProdFlowWorldPriceNow = wNow > 1e-9 ? Fmt.Of(Unit.PricePerUnit, wNow) : "—";
    }
}
