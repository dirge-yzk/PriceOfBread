using System.Reflection;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1989) c286cr 通貨改革の 120 か月の待ちを消した（名簿 46・278・台帳 S21-23・上書き 28 (d)①・作者の決まり〈クールダウン禁止〉）。
/// 事前登録 measurements/m1989_20261217_prereg_cr.txt [7]。改革の入口は経済の状態の条件（記憶が壊れた・切下げゼロの月数・財源の比・兌換の外）だけで決まる。
/// 盤面は試験の中で置く。突然変異（待ちを戻す・切下げゼロの門を外す・画面にだけ待ちを戻す）は measurements/m1989_20261217_mut_cr.txt。</summary>
[Collection("Instruments")]
public class CurrencyReformNoWaitTests
{
    /// <summary>記憶の線＝CurrencyMemoryLineOfMonthlyGdp×月の名目 GDP（Fiscal.CurrencyMemoryBroken と同じ不等号の右辺を試験が自分で組む）。</summary>
    private static double Line(World w) => w.Coef.CurrencyMemoryLineOfMonthlyGdp * w.NominalOf(w.GdpPerMonth.Value);

    /// <summary>兌換の外の英（金属本位の法は立てたまま）。財源の門は試験が置く（比 1・下限 0.85 の既定のまま）。切下げゼロの月数は既定の門（24）。</summary>
    private static World Board(MultiNationSim? simOut = null)
    {
        var sim = simOut ?? new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        w.MonetaryLaw = MonetaryStandardLaw.Silver;
        w.OnGoldStandard = false;
        w.FiscalFundingRatio = new Share(1.0);
        w.NoDevaluationMonths = 100;
        return w;
    }

    private static int Reforms(World w) => w.PendingLog.Records.Count(r => r.Form == EventForm.CurrencyReform);

    private static void Break(World w) => w.CumulativeDevaluation = 2.0 * Line(w);

    [Fact]
    public void R1a_改革の翌月に条件が揃えば再び発動する()
    {
        var w = Board();
        Assert.True(w.MonetaryEnabled, "前提が崩れた：英に貨幣経済が無い");
        Assert.Equal(24, w.Coef.CurrencyReformCalmMonths);   // 既定の門のまま（盤面は 100 か月）
        Break(w);
        w.RequestCurrencyReform(w.ExchangeRate);
        TaxedFiscal.Step(w, w.Coef);
        Assert.Equal(1, Reforms(w));
        Assert.Equal(0.0, w.CumulativeDevaluation);   // 赦し 1＝全消し
        // 翌月：記憶が再び線を越え、切下げゼロと財源の条件は揃ったまま
        Break(w);
        Assert.True(Fiscal.CurrencyMemoryBroken(w.CumulativeDevaluation, w.NominalGdpPerMonth.Value, w.Coef.CurrencyMemoryLineOfMonthlyGdp), "前提：記憶が壊れた");
        w.RequestCurrencyReform(w.ExchangeRate);
        TaxedFiscal.Step(w, w.Coef);
        Assert.Equal(2, Reforms(w));   // 待ちが無い＝翌月にも発動
        Assert.Equal(0.0, w.CumulativeDevaluation);
    }

    [Fact]
    public void R1b_月の駆動で2か月続けて要求すると2か月とも発動する()
    {
        var cfg = OpeningFixture.Named("フランス");
        cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;
        var sim = new Simulation(cfg.ToScenario(29), new NullAgent());
        var w = sim.World;
        w.Coef.GoldStandardMinFunding = new Share(0);   // 財源の門を開けて置く（月の決算が比を置き直す）
        w.NoDevaluationMonths = 100;
        Assert.True(w.MonetaryEnabled && !w.OnGoldStandard, "前提が崩れた：仏が兌換の外の貨幣経済でない");
        // 改革の印＝記憶が 0 に戻る（切下げの無い月に記憶を 0 にするのは改革の帳消しだけ＝四半期の薄れは正の記憶を 0 にしない）
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();   // 開幕の月を 1 つ回して名目 GDP を落ち着かせる（月の中で線が動く）
        int total = 0; string dbg = "";
        for (int m = 0; m < 2; m++)
        {
            w.CumulativeDevaluation = 10.0 * Line(w);   // 月の中の名目 GDP の動きより十分上
            Assert.True(w.CumulativeDevaluation > 0, "前提：記憶を置いた");
            w.RequestCurrencyReform(w.ExchangeRate);
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            Assert.True(w.NoDevaluationMonths >= w.Coef.CurrencyReformCalmMonths, $"前提が崩れた：{m} か月目に切り下げがあった（{w.NoDevaluationMonths}）");
            Assert.Equal(0.0, w.PendingCurrencyReform);   // 予約はその月に消化された
            if (w.CumulativeDevaluation == 0) total++;
            dbg += $"[m{m} mem={w.CumulativeDevaluation:R} line={Line(w):R} calm={w.NoDevaluationMonths} fund={w.FiscalFundingRatio.Value} gold={w.OnGoldStandard} frozen={w.WarmupFrozen} yr={w.Year}]";
        }
        Assert.True(2 == total, dbg);   // 待ちが無い＝2 か月とも発動
    }

    [Fact]
    public void R2_切下げゼロ_財源_記憶のどれか1つを欠けば発動しない()
    {
        int Run(Action<World> spoil)
        {
            var w = Board();
            Break(w);
            spoil(w);
            w.RequestCurrencyReform(w.ExchangeRate);
            TaxedFiscal.Step(w, w.Coef);
            return Reforms(w);
        }
        Assert.Equal(1, Run(_ => { }));   // 対照：全て揃う
        Assert.Equal(0, Run(w => w.NoDevaluationMonths = w.Coef.CurrencyReformCalmMonths - 1));
        Assert.Equal(0, Run(w => w.FiscalFundingRatio = new Share(w.Coef.GoldStandardMinFunding.Value * 0.5)));
        Assert.Equal(0, Run(w => w.CumulativeDevaluation = 0));
        Assert.Equal(1, Run(w => w.NoDevaluationMonths = w.Coef.CurrencyReformCalmMonths));   // 境界：ちょうど門の月数で開く
    }

    [Fact]
    public void R3_AIの要求と画面の釦は同じ盤面で一致し_改革の直後も開く()
    {
        var visible = typeof(FiscalTables).GetMethod("CurrencyReformVisible", BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert.NotNull(visible);
        int rows = 0, open = 0, afterOpen = 0, offMemory = 0;
        foreach (bool after in new[] { false, true })
        foreach (bool broken in new[] { false, true })
        foreach (int calmGap in new[] { -1, 0 })
        {
            var cfgs = new[] { NationConfig.Britain(), NationConfig.France() };
            var sim = new MultiNationSim(cfgs, 1789, _ => new NullAgent()) { DiplomacyFrozen = true };
            var w = Board(sim);
            if (after)
            {
                Break(w); w.RequestCurrencyReform(w.ExchangeRate); TaxedFiscal.Step(w, w.Coef);
                Assert.Equal(1, Reforms(w));   // 前提：改革が起きた（この盤面は改革の直後）
            }
            w.NoDevaluationMonths = w.Coef.CurrencyReformCalmMonths + calmGap;
            w.CumulativeDevaluation = broken ? 2.0 * Line(w) : 0;
            w.RequestCurrencyReform(w.ExchangeRate);
            TaxedFiscal.Step(w, w.Coef);   // 予約を消化して空にする（この盤面の判定と同じ条件で 2 件目が起きうる）
            int reformedNow = Reforms(w) - (after ? 1 : 0);
            Assert.Equal(broken && calmGap == 0 ? 1 : 0, reformedNow);   // 改革の段の門（記憶と切下げゼロ・待ちは無い）
            // 改革で記憶が 0 に戻った盤面は、記憶を置き直して画面と AI を比べる。記憶の無い盤面は Fiscal.Step が兌換へ戻す＝兌換の外へ置き直す
            //（置き直さないと記憶の無い盤面は兌換の中で両方偽になり、画面の記憶の門を外しても通る＝突然変異 M6 で見つけた穴）
            w.CumulativeDevaluation = broken ? 2.0 * Line(w) : 0;
            w.OnGoldStandard = false;
            Assert.Equal(0.0, w.PendingCurrencyReform);
            bool show = (bool)visible.Invoke(null, [w])!;
            new UtilityAgent().DecideQuarter(w);
            bool asked = w.PendingCurrencyReform > 0;
            Assert.True(show == asked, $"直後={after}・記憶={broken}・切下げゼロの差={calmGap}：画面 {show} ≠ AI の要求 {asked}");
            Assert.Equal(broken && calmGap == 0, show);
            rows++; if (show) open++; if (show && after) afterOpen++;
            if (!broken && calmGap == 0) offMemory++;
        }
        Assert.Equal(8, rows);
        Assert.Equal(2, offMemory);   // 記憶だけが欠けた盤面（兌換の外・切下げゼロと財源は揃う）を 2 つ比べた
        Assert.Equal(2, open);
        Assert.Equal(1, afterOpen);   // 改革の直後の盤面で開く（待ちが無い）
    }
}
