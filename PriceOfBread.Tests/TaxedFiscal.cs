using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>試験の盤で、月の締めの税と財政だけを続けて 1 回回す：請求の表 → 徴収 → 受けた取り分の記帳 → 財政の後半（本体は、徴収と記帳の間に給付と州の月が入る）。税の元は今の稼ぎの欄 EarnedPerMonth。</summary>
internal static class TaxedFiscal
{
    internal static void Step(World w, Coefficients c, double spare = 0, double devalued = 0, double unopenedRoom = 0, double squeezedInterest = 0)
    {
        var taxes = Fiscal.Collect(w, c, Fiscal.TaxBook.Of(w, c));
        taxes.BookIncome();
        Fiscal.Step(w, c, taxes, spare, devalued, unopenedRoom, squeezedInterest);
    }
}
