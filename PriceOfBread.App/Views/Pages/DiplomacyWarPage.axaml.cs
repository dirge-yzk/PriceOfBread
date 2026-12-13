using System;
using Avalonia.Controls;
using PriceOfBread.App.Controls;
using PriceOfBread.App.ViewModels;

namespace PriceOfBread.App.Views.Pages;

/// <summary>外交と戦争のページ（(501) 段3）。欄の並べの表（<see cref="Table"/>）を持つ＝ページのどこに欄を置くかは手で決める（設計 §6-9）。
/// 地図の欄は 2026-11-11 作者指示で削除（地図は背景だけ）。行を押すと背景の地図がその国の中心へ動く。</summary>
public partial class DiplomacyWarPage : UserControl
{
    /// <summary>欄・最小の行数・2 列のときの置き場（列ごとに上から下）。1 列は 2 列の並びを左から順に積む。
    /// 高さが足りない時は全ての欄を同じ比で狭める。</summary>
    public static PageTable Table { get; } = new(
    [
        new SectionSpec("nations", "国の一覧", 10, 3),
        new SectionSpec("war", "戦争", 6),
        new SectionSpec("army", "軍事力の必要量", 10),
        new SectionSpec("faction", "反乱勢力", 5),
        new SectionSpec("mediation", "他国の戦争", 4),
        new SectionSpec("past", "終わった戦争", 3),
    ],
    [
        ["nations"],
        ["war", "army", "faction"],
        ["mediation", "past"],
    ], ColumnMinWidth: 470, ColumnWeights: [1.22, 1, 1],
    Columns2: [["nations"], ["war", "army", "faction", "mediation", "past"]]);
    // 3 列（2026-11-29 作者「メニューは必ずスクロールが出ないようにする」）：右の 5 つの欄は 1 列に積むと盤の高さを超える＝2 列に分ける。
    // 国の一覧は国の数だけ長い＝入らない分は欄の中で流れる（作者「非常に長いもの（外交リストなど）は仕方がない」）。2 列は今までどおり   // 左右 2 列（作者指示 2026-11-23）：左＝国の一覧・右＝戦争・軍事力の必要量・反乱勢力・他国の戦争・終わった戦争。最小の幅＝右の列の自然な幅（窓の初めの幅の見積り PageSizes と揃える）
    // 国の一覧は列が多い（順位・国名・関係・緊張・宣戦布告とその理由＝約 650）＝左の列だけを広げ、理由の列が欄の外へ出ないようにする。列の数は幅で決まる（2026-11-12 点検2回目 2-2）

    public DiplomacyWarPage()
    {
        InitializeComponent();
        Sections.Table = Table;
        NationList.Legend = GameViewModel.PolityLegend;   // 国名の前の丸の色（政体）の凡例（B49）
        NationList.RowActivated += key => (DataContext as GameViewModel)?.CenterNationCommand.Execute(key);   // 行を押すと地図がその国の中心へ動く（地図が欄か枠に載っている間だけ効く）
    }

    /// <summary>枠に載って見えた瞬間（DataContext が付いた時）に、国の一覧と国内勢力を読み直す。見えている間は毎月の更新が追従する。</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is GameViewModel vm) vm.RefreshDiplomacyPage();
    }
}
