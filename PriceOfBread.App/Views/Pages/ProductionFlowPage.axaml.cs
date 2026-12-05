using Avalonia.Controls;
using PriceOfBread.App.Controls;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.Views.Pages;

/// <summary>生産のページの「財の流れ」の形（作者の指示 2026-12-05・試作）。左＝財の表・右＝選んだ財の材料・今・加工先。
/// どの表の行を押しても、その財を選ぶ（押し直しで外さない＝右側が空にならない）。選んだ財は左の表で見える所へ送る。</summary>
public partial class ProductionFlowPage : UserControl
{
    public ProductionFlowPage()
    {
        InitializeComponent();
        SectionFit.Attach(GoodsSection, GoodsTable);
        SectionFit.Attach(UsesSection, UsesTable);
        GoodsTable.RowActivated += Select;
        MaterialsTable.RowActivated += Select;
        UsesTable.RowActivated += Select;
    }

    private void Select(string key)
    {
        int gid = ProductionFlow.GoodOfKey(key);   // 国民がそのまま買う行（鍵 pop）は財ではない＝−1
        if (DataContext is not GameViewModel vm || gid < 0) return;
        vm.SelectProdGoodIfNew(gid);   // 押し直しで外さない
        GoodsTable.FocusRow(gid.ToString());
    }
}
