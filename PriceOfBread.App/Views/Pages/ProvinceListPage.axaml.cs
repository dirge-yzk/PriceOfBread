using Avalonia.Controls;
using PriceOfBread.App.Controls;

namespace PriceOfBread.App.Views.Pages;

/// <summary>州の一覧の窓（人口のページから分けた州の表・2026-12-05 作者の指摘 15）。欄は州の表 1 つ＝1 列。
/// 欄の並べの表（置き場）はここに 1 つだけ手で書く。</summary>
public partial class ProvinceListPage : UserControl
{
    public static PageTable Plan { get; } = new(
    [
        new SectionSpec("regions", "州の表", 8, 3),
    ],
    [["regions"]],
    ColumnMinWidth: 490);   // 州の表の自然な幅（約 490）

    public ProvinceListPage()
    {
        InitializeComponent();
        PageBody.Table = Plan;
    }
}
