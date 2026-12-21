using Avalonia.Controls;
using PriceOfBread.App.Controls;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.Views.Pages;

/// <summary>人口のページ（設計 §3-3）。階級の表は列が多い（規模・失業者・不満度・闘争度・識字率・なし・保守・自由・社会・特権）ので、左の列に広く取る＝列は 2 つ（幅が足りなければ 1 列へ積む）。
/// 欄の並べの表（置き場）はここに 1 つだけ手で書く。</summary>
public partial class PopulationPage : UserControl
{
    public static PageTable Plan { get; } = new(
    [
        new SectionSpec("classes", "階級", 16), new SectionSpec("age", "人口ピラミッド", 11),
        new SectionSpec("religion", "宗教", 4), new SectionSpec("culture", "文化", 4),
    ],
    [["classes", "religion"], ["age", "culture"]],
    ColumnMinWidth: 420,
    ColumnWeights: [610, 420]);
    // 州の表は窓「州の一覧」へ分けた（2026-12-05 作者の指摘 15）。2 列＝[階級・宗教] | [年齢の層・文化]。階級の表は列が多い（約 610）＝左を広く。

    public PopulationPage()
    {
        InitializeComponent();
        PageBody.Table = Plan;
    }
}
