using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1427) 線 c153fb（旧の旗 RepayFloorOnly を焼いた＝国債の返済を床＝残高×BondRepayFracPerMonth だけにし、余りでは返さない）の機構の番人。
/// 事前登録 measurements/m1416_20261127_prereg_fl.txt。盤面は試験の中で置く（英を 1 四半期温め、税・福祉・年金・外債を止めて 1 回起債・国債は全て国内の持ち手）。
/// 期待値は式の写しでなく、盤面に置いた量（起債の額×率・置いた国庫・線）から作る。AI とプレイヤー（NullAgent）の両方で踏む。</summary>
public class RepayFloorOnlyTests
{
    private const double Ample = 1e18;

    private static void Month(World w, double r, double spare)
    {
        w.FiscalFundingRatio = new Share(r); Fiscal.Step(w, w.Coef, spare);
        Fiscal.Borrow(w, w.Coef, spare);
    }

    /// <summary>備え（請求の 5 か月分）を大きく超える国庫を置くための額（返済の式はこの額を読まない）。</summary>
    private static double Ample8(World w) => 8 * UtilityAgent.FiscalBufferOf(w);

    private static World Board(bool ai)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), ai ? new UtilityAgent() : new NullAgent());
        sim.Run(1);   // (1602) 盤面の前提（㊴・助走なし）：ゲームは旧の割り当ての助走の終わりの頭数で席を置く＝盤面を作る四半期を旧の割り当て（旗 0）で回し、旗を戻す（旗 1 では助走なしの置きで最初の月の頭数が席に凍り、GDP と食が細る＝この試験の前提が崩れる）
        var w = sim.World;
        w.TaxRate = new Share(0); w.PollTax = 0; w.LandTax = 0; w.ProgressiveTax = 0;
        w.SocialSecurity = 0; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw;
        w.Coef.ForeignBondCapacity = new Share(0);
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0);
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.BondHoldings = new MoneyStock(0);
        w.LastTariffRevenuePerClearing = w.NominalGdpPerMonth.Value;
        // (2102) c314lb 事前登録 8.：前提〈GovDebt が 2e3 を越える〉を〈起債の前後の GovDebt の差が満額の 1 件の額と相対 1e-9〉へ（作った量で数えた国内総生産で 1 件の額が下がった＝額の大きさは試験の目的の外）。
        //   Month を Fiscal.Step と Fiscal.Borrow の間で分け、Borrow の直前に期待の額を読み、門・持ち金・不足の 3 つの前提を名指しで確かめる（後ろの Assert は替えない）。
        w.FiscalFundingRatio = new Share(0.5); Fiscal.Step(w, w.Coef, -Ample);   // r＜1 の月に起債
        double expected = Fiscal.BorrowTicket(w.NominalGdpPerMonth.Value, w.Coef);
        Assert.True(expected > 0, $"前提が崩れた：満額の 1 件の額が 0（{expected}）");
        Assert.True(Fiscal.BorrowGateOpen(w, w.Coef), "前提が崩れた：起債の門が閉じている");
        Assert.True(CapitalMarket.InvestorSavings(w) * w.Coef.BondAppetite.Value >= expected, $"前提が崩れた：持ち金（投資家の貯蓄×国債の割合 {CapitalMarket.InvestorSavings(w) * w.Coef.BondAppetite.Value}）が 1 件の額 {expected} に届かない");
        Assert.True(Ample >= expected, "前提が崩れた：不足が 1 件の額に届かない");
        double debt0 = w.GovDebt.Value;
        Fiscal.Borrow(w, w.Coef, -Ample);
        Assert.True(Math.Abs(w.GovDebt.Value - debt0 - expected) <= 1e-9 * expected, $"前提が崩れた：起債が立っていない（{w.GovDebt}・期待 {expected}）");
        return w;
    }

    /// <summary>T1：国庫が線の上（線＋起債の 0.4 倍）・支払い率 1・余剰は十分 → 返済は起債×率ちょうど、余りは国庫に残り、台帳は閉じる。
    /// 突然変異 μ1（余りでも返す旧の式へ戻す）・μ2（余りだけを返す）・μ4（余剰まで返す）で赤。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 線の上の国庫でも返済は床ちょうどで_余りは国庫に残る(bool ai)
    {
        var b = Board(ai);
        double line = Ample8(b), d0 = b.GovDebt.Value;
        Assert.True(line > 1.0, "前提が崩れた：線が立っていない");
        b.SetTreasuryRaw(line + 0.4 * d0);
        double rate = b.Coef.BondRepayFracPerMonth.Value;
        Assert.True(rate > 0 && rate < 0.1, "前提が崩れた：床の率");
        Month(b, 1.0, Ample);
        double repaid = d0 - b.GovDebt.Value;
        Assert.True(Math.Abs(repaid - d0 * rate) <= 1e-9 * d0, $"返済 {repaid} が床 {d0 * rate} でない（起債 {d0}）");
        double lineB = Ample8(b);
        Assert.True(b.Treasury.Value - lineB > 0.1 * d0, $"余りが国庫に残っていない（国庫 {b.Treasury.Value}・線 {lineB}・起債 {d0}）");
        new BondLedger().Check(b);
    }

    /// <summary>T2：保存＝床が国債を越える盤面（率 2.0／月）でも国債は負にならず、返した額は国債ちょうど。突然変異 μ3（min(GovDebt) を外す）で赤。</summary>
    [Fact]
    public void 床が国債を越える盤面でも国債は負にならず返した額は国債ちょうど()
    {
        var b = Board(false);
        double line = Ample8(b), d0 = b.GovDebt.Value;
        b.Coef.BondRepayFracPerMonth = new RatePerMonth(2.0);
        b.SetTreasuryRaw(line + 5.0 * d0);
        double t0 = b.Treasury.Value;
        Month(b, 1.0, Ample);
        Assert.True(b.GovDebt.Value >= 0, $"国債が負（{b.GovDebt.Value}・起債 {d0}）");
        Assert.True(b.GovDebt.Value <= 1e-9 * d0, $"国債が返りきっていない（{b.GovDebt.Value}・起債 {d0}）");
        Assert.True(t0 - b.Treasury.Value >= d0 * (1 - 1e-9), $"国庫の減り {t0 - b.Treasury.Value} が起債 {d0} より小さい");
        new BondLedger().Check(b);
    }

    /// <summary>T3：余剰が床より小さい月は、返済は余剰で頭打ち（余剰を越えない・余剰の半分より多い）。</summary>
    [Fact]
    public void 余剰が床より小さい月は余剰で頭打ち()
    {
        var b = Board(false);
        double line = Ample8(b), d0 = b.GovDebt.Value;
        double spare = 0.5 * d0 * b.Coef.BondRepayFracPerMonth.Value;
        b.SetTreasuryRaw(line + 5.0 * d0);
        Month(b, 1.0, spare);
        double repaid = d0 - b.GovDebt.Value;
        Assert.True(repaid <= spare * (1 + 1e-9) + 1e-9, $"返済 {repaid} が余剰 {spare} を越えた");
        Assert.True(repaid > 0.5 * spare, $"返済 {repaid} が余剰 {spare} まで届いていない");
        new BondLedger().Check(b);
    }
}
