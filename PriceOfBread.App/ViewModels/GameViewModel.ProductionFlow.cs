// GameViewModel.ProductionFlow.cs ＝ 生産のページの「選んだ財」の欄のうち、材料と用途の表・稼働率の内訳・価格の推移・工場の定員（作者の指示 2026-12-05 の試作「財の流れ」から）。
// 財の流れの形（押し釦で切り替えた別の形）は廃止した（作者の指示 2026-12-15「財の流れタブは廃止。ただ情報欄は財の流れの方が見やすいので、生産 tab の財詳細はそちらに寄せる」）。
// 行は本体の目録（SimCore/Display/ProductionFlow）が作る＝ここは選んだ財を渡して表の写しを置くだけ。
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using PriceOfBread.App.Controls;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

/// <summary>稼働率の内訳の 1 行。先頭（<see cref="IsTotal"/>）が稼働率そのもの、続く 4 行がその積の因子（採算・投入充足・在庫調整・慣性）。
/// <see cref="Note"/> は因子の元（価格と費用・一番足りない投入・在庫と目標）。</summary>
public sealed record ProdUtilRow(string Label, string Value, string Note, IBrush ValueBrush, bool IsTotal);

/// <summary>上の行の労働力の 1 つ（名前と需要−供給）。</summary>
public sealed record ProdLaborChip(string Name, string Gap);

public partial class GameViewModel
{
    [ObservableProperty] private TableSnapshot _prodFlowMaterials = TableSnapshot.Empty;
    [ObservableProperty] private TableSnapshot _prodFlowUses = TableSnapshot.Empty;
    [ObservableProperty] private bool _prodFlowHasMaterials;
    [ObservableProperty] private bool _prodFlowHasUses;
    [ObservableProperty] private string _prodFlowFactories = "";
    /// <summary>稼働率の内訳（先頭が稼働率・続いて積の因子）。作り手の居ない財は空。</summary>
    [ObservableProperty] private IReadOnlyList<ProdUtilRow> _prodUtilRows = [];
    [ObservableProperty] private bool _prodHasUtil;
    // 価格の推移（自国の首都の価格と世界価格・四半期・GameViewModel.PriceSeries.cs）と今の価格
    [ObservableProperty] private IReadOnlyList<double> _prodFlowPriceDomestic = System.Array.Empty<double>();
    [ObservableProperty] private IReadOnlyList<double> _prodFlowPriceWorld = System.Array.Empty<double>();
    [ObservableProperty] private bool _prodFlowHasPrice;
    [ObservableProperty] private string _prodFlowPriceNow = "";
    [ObservableProperty] private string _prodFlowWorldPriceNow = "";
    /// <summary>価格の線の目盛りの書式（単価 £0.00）。</summary>
    public System.Func<double, string> PriceLabelFormat { get; } = v => Fmt.Of(Unit.PricePerUnit, v);

    // 工場の席（作者の指示 2026-12-06）：選んだ財の席と、自国の工場全体の席（RefreshProdSeats）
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
        ProdSeats = _prodSelGood >= 0 ? ProductionFlow.Seats(_player, _prodSelGood) : default;
    }

    /// <summary>選んでいる財の番号（無ければ −1）。</summary>
    public int ProdSelectedGood => _prodSelGood;

    /// <summary>財の表の 1 周（RefreshProduction が作る）＝材料と用途の行がその財の値を引く。</summary>
    private IReadOnlyList<GoodLine>? _sAllLines;

    /// <summary>「選んだ財」の欄の表・稼働率の内訳・価格の推移を作り直す。</summary>
    public void RefreshProdFlow()
    {
        if (_sAllLines is not { } all) return;
        int gi = _prodSelGood;
        OnPropertyChanged(nameof(ProdSelectedGood));
        var line = gi >= 0 ? all.FirstOrDefault(l => l.Good == gi) : null;
        if (line is null)
        {
            ProdFlowMaterials = TableSnapshot.Empty; ProdFlowUses = TableSnapshot.Empty;
            ProdFlowHasMaterials = false; ProdFlowHasUses = false;
            ProdUtilRows = []; ProdHasUtil = false;
            return;
        }
        var mats = ProductionFlow.Materials(_player, gi, all);
        var uses = ProductionFlow.Uses(_player, gi, all);
        ProdFlowMaterials = TableSnapshot.From((ProductionFlow.MaterialTable with { Rows = (_, _) => mats }).Read(_sim, _player));
        ProdFlowUses = TableSnapshot.From((ProductionFlow.UseTable with { Rows = (_, _) => uses }).Read(_sim, _player));
        ProdFlowHasMaterials = mats.Count > 0;
        ProdFlowHasUses = uses.Count > 0;
        int built = line.State + line.Private, want = line.Planned - built;
        ProdFlowFactories = want > 0 ? $"{built}+{want}" : $"{built}";
        ProdUtilRows = BuildUtilRows(gi);
        ProdHasUtil = ProdUtilRows.Count > 0;
        var (dom, wld) = PriceHistoryOf(gi);
        ProdFlowPriceDomestic = dom; ProdFlowPriceWorld = wld;
        ProdFlowHasPrice = dom.Count > 0;
        double dNow = gi < _player.Region.Markets.Length ? _player.Region.Markets[gi].Price * _player.ExchangeRate : double.NaN;
        double wNow = gi < _sim.Market.Price.Count ? _sim.Market.Price[gi] : double.NaN;
        ProdFlowPriceNow = dNow > 1e-9 ? Fmt.Of(Unit.PricePerUnit, dNow) : "—";
        ProdFlowWorldPriceNow = wNow > 1e-9 ? Fmt.Of(Unit.PricePerUnit, wNow) : "—";
    }

    /// <summary>稼働率の内訳（作者の指示 2026-12-15「稼働率が下がっている場合の因果が読みづらい」）。
    /// エンジンの恒等式 <c>稼働率 ＝ 採算 × 投入充足 × 在庫調整 × 慣性</c>（<see cref="ProductionDiag.UtilParts.Rebuilt"/>）をそのまま縦に並べ、
    /// 各因子の横に元（採算＝価格と費用・投入充足＝一番足りない投入・在庫調整＝在庫と望ましい在庫）を書く。
    /// 稼働率が満ちていない時は、一番小さい因子の値を赤にする＝どこで落ちたかが 1 目で読める。</summary>
    private IReadOnlyList<ProdUtilRow> BuildUtilRows(int gi)
    {
        var u = ProductionDiag.ExplainUtilization(_player, gi);
        if (!(u.Capacity > QtyEps)) return [];
        var rows = new List<ProdUtilRow> { new("稼働率", Fmt.Share(u.Utilization), "", u.Utilization < MaterialFillThreshold ? PMinus : PUtilText, true) };
        if (!u.Valid) return rows;
        double ex = _player.ExchangeRate;
        var (bn, bnFill) = ProductionFlow.Bottleneck(_player, gi);
        string inputNote = bn >= 0 && bnFill < MaterialFillThreshold ? $"{Catalog.Goods[bn].Name} {Fmt.Share(bnFill)}" : "";
        var factors = new (string Label, double V, string Note)[]
        {
            ("採算", u.ProfitFactor, $"価格 {Fmt.Of(Unit.PricePerUnit, u.Price * ex)}／費用 {Fmt.Of(Unit.PricePerUnit, u.Cost * ex)}"),
            ("投入充足", u.InputFill, inputNote),
            ("在庫調整", u.InventoryAdjust, $"在庫 {Fmt.Qty(u.Stock)}／目標 {Fmt.Qty(u.DesiredStock)}"),
            ("慣性による遅れ", u.Inertia, ""),
        };
        int low = -1;
        if (u.Utilization < MaterialFillThreshold)
            for (int i = 0; i < factors.Length; i++) if (low < 0 || factors[i].V < factors[low].V) low = i;
        for (int i = 0; i < factors.Length; i++)
            rows.Add(new ProdUtilRow("× " + factors[i].Label, Fmt.Share(factors[i].V), factors[i].Note, i == low ? PMinus : PUtilText, false));
        return rows;
    }
}
