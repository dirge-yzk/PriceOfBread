// GameViewModel.Fiscal.cs ＝ 財政と貨幣のページ（(501) UI の作り直し 段3）。
// 支出・収入・金融・国債と外資信用は、本体の目録（SimCore/Display/FiscalTables）が渡す表を共通の表（Controls/TableView）が描く。
// 予測と実効の額・段の押し釦（税・教育費・軍事費・社会保障・行政費・近代化投資・関税・政策金利・通貨制度・資本移動・通貨改革）の読み口と書き口は目録の側（AI と同じ門を通る）。
// ここに残すのは、App だけが採れる標本（教育費・専売益・外資の流れの四半期差分／国庫の台帳の月の差分）と、国債の年次の標本（ヘッダーの国債の線）。
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using PriceOfBread.App.Controls;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    // ---- 標本（四半期の境で採る差分）＝教育費・専売益・外資の流れの実績は州の累積カウンタの四半期差分→月平均（市場依存で毎 tick の予測が難しい項）。Refresh.cs が採る ----
    private double _eduMonthly, _stateMonopMonthly;                 // 実績（直近四半期の月平均）＝Region の累積の差分から
    // B55：教育費と専売の前の累計は州の実体ごとに控える＝州を得た四半期に、得た州の過去の累計が差へ混じらない・失った四半期に差が負にならない。
    private readonly Dictionary<Region, (double Edu, double Monop)> _prevRegionCum = new();
    /// <summary>両方の時（控えと今）に自国に居る州だけの累計の差を足し、控えを今の州へ取り直す。控えが空の最初の呼びは差 0＝基準化（開始とロードも同じ口）。</summary>
    private static (double Edu, double Monop) CumDeltaAndRebase(IReadOnlyList<Region> now, Dictionary<Region, (double Edu, double Monop)> prev)
    {
        double edu = 0, monop = 0;
        foreach (var rg in now)
            if (prev.TryGetValue(rg, out var p)) { edu += rg.CumEducationCost - p.Edu; monop += rg.CumStateMonopolyRevenue - p.Monop; }
        prev.Clear();
        foreach (var rg in now) prev[rg] = (rg.CumEducationCost, rg.CumStateMonopolyRevenue);
        return (edu, monop);
    }
    private int _prevQuarterStamp = -1;   // 四半期境界の検出（年×4＋四半期）。-1＝未捕捉＝初回は基準化のみ
    private double _prevForeignNet;       // 外資の純フロー（流入なら収入側・流出なら支出側に計上＝片方は £0）
    private double _fInMonthly, _fOutMonthly;
    /// <summary>国庫の台帳の月の差分（<see cref="TreasuryCat"/> の添字）。台帳（World.TreasuryLedger）はエンジンの全ての書き手を通した＝合計はヘッダーの収支と厳密に一致する。</summary>
    private double[] _ledgerDiff = new double[(int)TreasuryCat.Count];

    // ---- 表（本体の目録が行と列を渡す）----
    [ObservableProperty] private TableSnapshot _spendTable = TableSnapshot.Empty;
    [ObservableProperty] private TableSnapshot _incomeTable = TableSnapshot.Empty;
    [ObservableProperty] private TableSnapshot _financeTable = TableSnapshot.Empty;
    [ObservableProperty] private TableSnapshot _financeTableLeft = TableSnapshot.Empty;    // 金融の表の 2 段組（作者 2026-12-16「法がない部分は二段組に」）＝上の半分
    [ObservableProperty] private TableSnapshot _financeTableRight = TableSnapshot.Empty;   // 下の半分
    [ObservableProperty] private TableSnapshot _financePolicyTable = TableSnapshot.Empty;  // 金融政策（政策金利・法・通貨改革）＝段の押し釦だけ
    [ObservableProperty] private TableSnapshot _debtTable = TableSnapshot.Empty;
    // 欄の見出しに合計を載せる（表の列と合計の位置を揃える仕掛けを作らない）：支出＝予測と払った額の合計／収入＝予測と入った額の合計（国庫の台帳は両方の表の実績の列へ吸収した）
    [ObservableProperty] private string _spendTitle = "支出", _incomeTitle = "収入";
    // 実際の差引（収支の頁の下に大きく出す。符号つき・月あたり・色は赤字だけ赤）。予想の差引と箱の中の支出・収入の内訳は外した
    //（作者 2026-12-09「収支は支出・収入の欄の合計は大きく。差し引きは実際のみ表示で良い」＝合計は表の一番下の行を大きく出す）
    [ObservableProperty] private string _balanceActualText = "";
    [ObservableProperty] private IBrush _balanceActualBrush = SeverityBrushes.Normal;

    private const string GovDebtSeries = "fiscal.govDebt", FiscalYearSeries = "fiscal.sampleYear";

    /// <summary>目録の表を読んで画面の写しにする。段の押し釦は、押したら書き込みの後ですぐ財政の表を読み直す（停止中でも押した瞬間に予測が追従する）。</summary>
    private TableSnapshot SnapFiscal(ITable table)
    {
        var data = table.Read(_sim, _player);
        var rows = data.Rows.Select(r => r with
        {
            Cells = r.Cells.Select(c => c is StageCell st ? st with { Select = level => { st.Select(level); UpdateForecast(); } } : c).ToList(),
        }).ToList();
        return TableSnapshot.From(data with { Rows = rows });
    }

    /// <summary>年に 1 回、国債の残高を名前つきの系列へ採る（年は系列に持つ＝ロード後も重ならない）。</summary>
    private void SampleFiscalYear()
    {
        var years = _series.Of(FiscalYearSeries);
        int y = _player.Year;
        if (years.Count > 0 && years[^1] >= y) return;
        years.Add(y);
        _series.Of(GovDebtSeries).Add(_player.GovDebt.Value);
    }

    /// <summary>国庫の台帳の月の差分を採る（月の境で 1 回・ヘッダーの収支と同じ瞬間）。表の組み直しは Refresh と見えた瞬間が行う。</summary>
    private void SampleTreasuryLedger()
    {
        var now = _player.TreasuryLedger;
        for (int i = 0; i < _ledgerDiff.Length; i++) _ledgerDiff[i] = i < now.Length && i < _ledgerPrev.Length ? now[i] - _ledgerPrev[i] : 0;
        _ledgerPrev = (double[])now.Clone();
    }

    [ObservableProperty] private string _unifLine = "";   // P4 統一の機運（ヘッダーの概況・空＝非表示）

    /// <summary>★総動員のスイッチ（戦争ページの総動員トグル）。総動員中は「復員」に変わる。</summary>
    public string MobilizeButtonText => PlayerMobilized ? "復員" : "総動員";
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleMobilize()
    {
        PlayerMobilized = !PlayerMobilized;
        OnPropertyChanged(nameof(MobilizeButtonText));
    }

    /// <summary>財政の更新（月・四半期の Refresh と、財政のページが見えた瞬間と、段の押し釦を押した直後）。
    /// 見えている時だけ表を組む（見えていないページは更新を受けない）。</summary>
    private void UpdateForecast()
    {
        SampleFiscalYear();   // 年に 1 回の採取は見えているかに依らない（線は見えた時に写す）
        if (!FiscalShown && !FinanceShown) return;
        var flows = new FiscalFlows(_eduMonthly, _stateMonopMonthly, _fInMonthly, _fOutMonthly, _ledgerDiff);
        if (FinanceShown)
        {
            FinanceTable = SnapFiscal(FiscalTables.Finance);
            int half = (FinanceTable.Rows.Count + 1) / 2;
            FinanceTableLeft = FinanceTable with { Key = FinanceTable.Key + ".left", Rows = FinanceTable.Rows.Take(half).ToList() };
            FinanceTableRight = FinanceTable with { Key = FinanceTable.Key + ".right", Rows = FinanceTable.Rows.Skip(half).ToList() };
            FinancePolicyTable = SnapFiscal(FiscalTables.FinancePolicy);
            DebtTable = SnapFiscal(FiscalTables.DebtOf(flows));
        }
        if (!FiscalShown) return;
        var budget = FiscalTables.Budget(_player, flows);
        SpendTable = SnapFiscal(FiscalTables.Spend(budget));
        IncomeTable = SnapFiscal(FiscalTables.Income(budget));
        SpendTitle = "支出";    // 合計は表の一番下の行（作者指示 2026-11-23）
        IncomeTitle = "収入";
        BalanceActualText = Fmt.SignedMoneyPerMonthFine(budget.BalanceActual);
        BalanceActualBrush = budget.BalanceActual < 0 ? SeverityBrushes.Danger : SeverityBrushes.Normal;
    }

    [ObservableProperty] private HeaderStat _treasuryHover = new();   // ヘッダーの国庫の数字と年次の線（押すと線が開く）。Points は HeaderStat 側で必ず非 null
}
