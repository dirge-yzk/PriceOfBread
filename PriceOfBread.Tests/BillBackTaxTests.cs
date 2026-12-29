using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2401) 借りの返しの式（Pop.BillBack）：翌月の食と〈返した後の稼ぎに掛かる税〉の両方が残る、一番大きい額。手の数は設計の紙の盤（root1221_taxtiming.md V-6 の試験 8）。</summary>
public class BillBackTaxTests
{
    /// <summary>手持ち・食 45・借り・稼ぎ・稼ぎに掛かる率・人頭税など稼ぎによらない税 → 返す額。返した後に残る手持ちは、食と、返した後の稼ぎの税を払ってもちょうど足りる（借りで頭打ちの行と返さない行を除く）。
    /// ⚠突然変異：残す額から税を外す→ア〜ウ・キが 105／返す前の稼ぎで税を数える→ア 90／b−K が 0 以下の時の 0 を外す→キが手持ちより多く返す。</summary>
    [Theory]
    [InlineData("ア", 150, 500, 150, 0.10, 0, 100, true)]
    [InlineData("イ", 150, 500, 150, 0.10, 9, 90, true)]
    [InlineData("ウ", 150, 500, 40, 0.10, 5, 100, true)]
    [InlineData("エ", 150, 60, 150, 0.10, 0, 60, false)]
    [InlineData("オ", 40, 500, 150, 0.10, 0, 0, false)]
    [InlineData("キ", 150, 500, 150, 1.15, 0, 0, false)]
    public void 返す額は翌月の食と返した後の稼ぎの税を残す(string name, double sav, double debt, double earned, double rate, double head, double back, bool exact)
    {
        var p = new Pop { Size = 10, Savings = new MoneyStock(sav), Debt = new MoneyStock(debt), EarnedPerMonth = new MoneyPerMonth(earned) };
        double got = p.BillBack(45, new Fiscal.TaxAhead(head, rate * earned));
        Assert.True(Math.Abs(got - back) <= 1e-9, $"{name}：手の数 {back}・実際 {got}");
        double left = sav - got - head - rate * Math.Max(0, earned - got);
        if (exact) Assert.True(Math.Abs(left - 45) <= 1e-9, $"{name}：税の後に残る {left}（食 45）");
    }
}
