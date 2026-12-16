using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1967) 線 c281fi：外債の利払いの溜まり（ForeignIntPaidThisQuarter）は配る先が無い時に消えず、払った国の国庫へ返る（名簿 367・保存則）。
/// 盤面＝英仏の 2 国・為替 1・外資と対外資産は 0・逃避と新規の流れは 0。払い手（仏）の国庫から利子 X を外へ出し、溜まりに X を置いて Step を 1 回。
/// 期待は試験が置いた X から作る（エンジンの局所値を読まない）：請求 0・投資家の貯蓄 0 の盤面では全国の基礎貨幣の和が Step の前後で変わらない／請求のある盤面では配りの合計が X。
/// 突然変異（使い捨ての木・measurements/m1967_20261217_mutation.txt）：m1＝0 戻しを配りの判定の前へ戻す／m2＝返す額を fx に載せる。</summary>
public class CapitalIntPoolReturnTests
{
    private static Coefficients Quiet() => new()
    {
        CapitalFlightRatePerQuarter = new RatePerQuarter(0), CapitalDemandScale = 0,
        CapitalDomesticFlightRatePerQuarter = new RatePerQuarter(0),
    };

    private static (MultiNationSim Sim, World Uk, World Fr) Setup(Coefficients coef)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        CapitalMarket.Step(sim.Nations, coef);
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.ExchangeRate = 1.0; fr.ExchangeRate = 1.0;
        foreach (var w in new[] { uk, fr }) { w.ForeignIntPaidThisQuarter = 0; w.ForeignCapitalIn = default; w.CapitalAbroad = default; w.ForeignBondClaims = default; w.ForeignDebt = default; w.PrevForeignDebt = default; }
        return (sim, uk, fr);
    }

    private static double BaseSum(World uk, World fr) => uk.BaseMoney.Value + fr.BaseMoney.Value - (uk.Diplomacy?.CumulativeFxResidual ?? 0);   // 為替の換算の台帳を差し引く（MultiNationSim.ProbeWorldW と同じ形）

    /// <summary>仏が利子 x を外へ払った状態を置いて Step。返り値＝(前の基礎貨幣の和, 後の基礎貨幣の和, 払いの前の和)。</summary>
    private static (double Before, double After, double Original) Run(bool investors, double x)
    {
        var coef = Quiet();
        var (sim, uk, fr) = Setup(coef);
        if (!investors) foreach (var w in new[] { uk, fr }) foreach (var (_, p) in w.AllPopsWithRegion()) p.IsModernElite = false;
        double original = BaseSum(uk, fr);
        World.Transfer((fr, null), (null, null, null), x, TreasuryCat.Interest);
        fr.ForeignIntPaidThisQuarter += x;
        double before = BaseSum(uk, fr);
        CapitalMarket.Step(sim.Nations, coef);
        return (before, BaseSum(uk, fr), original);
    }

    [Fact]
    public void 配る先が無い時は払った国の国庫へ返り基礎貨幣の和が戻る()
    {
        double x = 1234.5;
        var (before, after, original) = Run(investors: false, x);
        Assert.True(Math.Abs(before - (original - x)) <= 1e-6, $"前提が崩れた：払いで基礎貨幣が x 減っていない {before} {original}");
        Assert.True(Math.Abs(after - original) <= 1e-6 * Math.Max(1, original), $"配る先が無いのに溜まり {x} が消えた：{original} → {after}");
    }

    [Fact]
    public void 配る先がある時は溜まりの全額が投資家へ渡り基礎貨幣の和も戻る()
    {
        double x = 1234.5;
        var coef = Quiet();
        var (sim, uk, fr) = Setup(coef);
        uk.ForeignBondClaims = new MoneyStock(1000); fr.ForeignDebt = new MoneyStock(1000); fr.PrevForeignDebt = fr.ForeignDebt;
        double sUk = CapitalMarket.InvestorSavings(uk);
        Assert.True(sUk > 0, "前提が崩れた：英の投資家の貯蓄が 0");
        double original = BaseSum(uk, fr);
        World.Transfer((fr, null), (null, null, null), x, TreasuryCat.Interest);
        fr.ForeignIntPaidThisQuarter += x;
        CapitalMarket.Step(sim.Nations, coef);
        Assert.Equal(0, fr.ForeignIntPaidThisQuarter);
        Assert.True(CapitalMarket.InvestorSavings(uk) - sUk > 0.99 * x, $"配りが英の投資家へ届かない：{CapitalMarket.InvestorSavings(uk) - sUk}");
        Assert.True(Math.Abs(BaseSum(uk, fr) - original) <= 1e-6 * Math.Max(1, original), "請求があるのに配りで基礎貨幣の和が戻らない");
    }
}
