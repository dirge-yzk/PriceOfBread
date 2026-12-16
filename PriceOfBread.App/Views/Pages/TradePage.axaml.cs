using Avalonia;
using Avalonia.Controls;
using PriceOfBread.App.Controls;

namespace PriceOfBread.App.Views.Pages;

/// <summary>貿易のページ（作者指示 2026-11-22）。輸入を左・輸出を右に並べる（作者 2026-12-16「UI全体として支出を左、収入を右に置く」＝払う側の輸入が左・受け取る側の輸出が右。旧は輸出が左）。欄の並べの表（ページごとに 1 つだけ手で書く）はここ。</summary>
public partial class TradePage : UserControl
{
    /// <summary>欄の宣言と置き場（左＝輸入・右＝輸出）。幅が 2 列入る限り左右に並ぶ（幅で決まる 1 本の規則）・狭ければ 1 列に積む。</summary>
    public static readonly PageTable Plan = new(
    [
        new SectionSpec("imports", "輸入", MinRows: 12),
        new SectionSpec("exports", "輸出", MinRows: 12),
    ],
    [["imports"], ["exports"]],
    ColumnMinWidth: 430,
    ColumnWeights: [1, 1.35]);   // 輸出は行が多い（約 57）＝盤いっぱいの幅で 2 段に割れるよう広く・輸入は 1 段（2026-11-29）

    public TradePage()
    {
        InitializeComponent();
        TradeGrid.Table = Plan;
    }
}
