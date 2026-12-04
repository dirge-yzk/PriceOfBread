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
        new SectionSpec("classes", "階級", 16), new SectionSpec("regions", "州の表", 8, 3), new SectionSpec("age", "年齢の層", 11),
        new SectionSpec("religion", "宗教", 4), new SectionSpec("culture", "文化", 4),
    ],
    [["classes", "religion"], ["regions"], ["age", "culture"]],
    ColumnMinWidth: 490,
    ColumnWeights: [610, 520, 420],   // 州の表は約 490＋欄の枠と流しの余白（490 では横の流しが出た）
    Columns2: [["classes", "regions"], ["age", "religion", "culture"]]);
    // 3 列（2026-11-29 作者「メニューは必ずスクロールが出ないようにする」）：州の表は州の数だけ長い＝1 列を丸ごと渡す。階級の表は列が多い（約 610）＝左を広く。
    // 2 列は今までどおり [階級・州の表] | [年齢の層・宗教・文化]。1 列の最小の幅＝州の表の自然な幅（約 490）

    public PopulationPage()
    {
        InitializeComponent();
        PageBody.Table = Plan;
    }
}
