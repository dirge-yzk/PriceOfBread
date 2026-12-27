using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>税の選び方の線（fx/taxchoice）のコミット②：税の法の前提 2 つ（所得税の〈払えない請求〉・人頭税の〈緊縮の下限〉）を消した（設計 root1227_taxchoice.md §3 ②・〈AI の推奨・確認待ち〉）。
/// 税の法を止めるのは政治の門（賛成と政治資本）と段の順だけ。どちらもプレイヤーの国で見る（同じ LawPrereq を AI も通る）。直す前の木は 2 本とも赤。</summary>
public class TaxPrereqTests
{
    private static World PlayerBoard()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
        var w = sim.Nations[0].World;
        w.SelfPower!.IsPlayer = true;
        sim.Run(1);
        w.PoliticalLockEnabled = false;   // 賛成と政治資本の門は別の番人が見る＝ここは前提だけ
        return w;
    }

    [Fact]
    public void 請求を払い切れる国でも所得税の1段目が前提で止まらない()
    {
        var w = PlayerBoard();
        w.TaxRate = new Share(0); w.FiscalFundingRatio = new Share(1.0);
        Assert.Equal((true, ""), Government.LawPrereq(w, PolicyAxis.IncomeTax, 1, w.Coef));
        Assert.True(Government.GateInfo(w, PolicyAxis.IncomeTax, true, 1).Ok, "払える国で所得税の 1 段目の門が閉じている");
        w.Policy.IncomeTaxTarget = Government.TaxValue(PolicyAxis.IncomeTax, 1);
        Government.Step(w, w.Coef);
        Assert.True(w.TaxRate.Value > 0, "施行しても所得税の率が動かない");
        Assert.False(Government.LawPrereq(w, PolicyAxis.IncomeTax, 3, w.Coef).Ok);   // 段の順は残る
    }

    [Fact]
    public void 債務が重い国でも人頭税を0段へ下げる門が開く()
    {
        var w = PlayerBoard();
        w.GovDebt = new MoneyStock((Calendar.PerMonthToPerYear(w.NominalGdpPerMonth) * (w.Coef.AusterityStartDebt + w.Coef.AusterityRange).Value).Value);   // 緊縮の強さが満額になる債務
        w.PollTax = Government.TaxValue(PolicyAxis.PollTax, 1);
        Government.Step(w, w.Coef);
        Assert.Equal(1.0, w.AusterityIntensity);   // 盤の前提：緊縮は立っている
        double before = w.PollTax;
        Assert.Equal((true, ""), Government.LawPrereq(w, PolicyAxis.PollTax, 0, w.Coef));
        Assert.True(Government.GateInfo(w, PolicyAxis.PollTax, false, 0).Ok, "債務の重い国で人頭税を下げる門が閉じている");
        w.Policy.PollTaxTarget = 0;
        Government.Step(w, w.Coef);
        Assert.True(w.PollTax < before, "施行しても人頭税の率が下がらない");
        w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw;   // 社会保障の段の上限は残る
        Assert.Equal((false, "緊縮の上限"), Government.LawPrereq(w, PolicyAxis.SocialSecurity, (int)SocialSecurityLaw.WorkersComp, w.Coef));
    }
}
