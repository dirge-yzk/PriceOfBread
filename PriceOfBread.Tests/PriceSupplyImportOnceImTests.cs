using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1479) c160im 旗 <see cref="Coefficients.PriceSupplyImportOnce"/> の番人：値の式（MarketFlow.StepDay）の供給で、月末に着いた輸入を 1 度だけ数える。
/// 着荷は Stock と LastImport の両方に入る（BilateralMarket.cs の `m.Stock += qA; m.LastImport += qA;`）＝旗 0 の min の側〈産出＋輸入＋備蓄〉は輸入を 2 度数える。
/// 旗 1＝max(産出＋輸入, min(産出＋備蓄, 需要))＝月末に配れる量（EconomyStep の available＝Stock＋produced）と同じ物。
/// 盤面は試験の中で置く（英の 1 州・財は役務でない最初の財・他の財は死んだ財）。期待の値は値の式の止まる所を手で解いた式から作る（エンジンの関数を呼ばない）：
/// 1 日の動き 0 ⇔ 速さ_在庫×gap＋速さ_流れ×flow＝0・flow＝(D x^-e − S x^e)÷(D x^-e ＋ S x^e) ⇒ x^(2e)＝(D÷S)×(1−f)÷(1＋f)・f＝−(速さ_在庫÷速さ_流れ)×gap。
/// 突然変異（measurements/m1479_*_mut）：μ1 今の式に戻す→T1・T2 赤／μ2 Max(P+I, Min(S, D))→T9 赤／μ3 flowIn から輸入を外す→T3 赤／μ4 Stock を外す→T4 赤／μ5 旗を読まない→T6 か T1 赤。</summary>
public class PriceSupplyImportOnceImTests
{
    private const int Months = 48;   // 30 日×48＝1440 日（止まる所の近くの時定数は約 140 日〈式の上の線形の近似〉）

    private sealed record Board(double P, double I, double S, double D, double X = 0, double Mult = 1.0);

    /// <summary>盤面を置く。ex＝<see cref="Coefficients.PriceDemandExportOnce"/>（(1576) c178im・T1〜T9 は 0＝im の旗だけを見る・T10〜T12 が両方を置く）。</summary>
    private static (Simulation sim, Good g) Make(double flag, Board b, double ex = 0, double? cap = null)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region; var c = sim.World.Coef;
        c.PriceSupplyImportOnce = flag;
        c.PriceDemandExportOnce = ex;
        if (cap is double cv) c.PriceSupplyCapWithExport = cv;   // (1592) c181im T13・T14 だけが置く（T1〜T12 は既定のまま）
        var g = r.Goods.First(x => x.Tier != GoodTier.Service && x.RefPrice > 0);
        foreach (var x in r.Goods) { var m0 = r.Markets[x.Id]; m0.LastDemand = 0; m0.LastProduced = 0; }   // 他の財は死んだ財（動かさない）
        var m = r.Markets[g.Id];
        m.LastProduced = b.P; m.LastImport = b.I; m.Stock = b.S; m.LastDemand = b.D; m.LastExport = b.X;
        m.Price = b.Mult * g.RefPrice * r.PriceLevel;
        return (sim, g);
    }

    private static double Dev(Simulation sim, Good g) => sim.World.Region.Markets[g.Id].Price / (g.RefPrice * sim.World.Region.PriceLevel);

    /// <summary>盤面を置いて StepDay(30) を n 回回した値÷参照。</summary>
    private static double Run(double flag, Board b, int n, double ex = 0, double? cap = null)
    {
        var (sim, g) = Make(flag, b, ex, cap);
        for (int t = 0; t < n; t++) MarketFlow.StepDay(sim.World.Region, sim.World.Coef, 30);
        return Dev(sim, g);
    }

    /// <summary>供給 sup の時の止まる値÷参照（手で解いた式）。</summary>
    private static double Rest(Board b, double sup)
    {
        var c = new Coefficients();
        double target = c.TargetStockByDemand > 0 ? c.TargetStockBuffer * b.D : System.Math.Max(c.TargetStockFloor, c.TargetStockBuffer * b.D);   // 本番（MarketFlow.cs:67）と同じ分岐
        double gap = (target - b.S) / (target + b.S);
        double f = -(c.PriceAdjustSpeed / c.FlowAdjustSpeed) * gap;
        double y = ((b.D + b.X) / sup) * (1 - f) / (1 + f);
        return System.Math.Pow(y, 1.0 / (2 * c.PriceElasticity));
    }

    private static void Near(double expect, double got, double tol, string what)
        => Assert.True(System.Math.Abs(got / expect - 1) <= tol, $"{what}：期待 {expect:R}・実際 {got:R}（相対 {got / expect - 1:E3}・許し {tol}）");

    private static readonly Board B1 = new(P: 0, I: 50, S: 50, D: 100);           // 輸入だけ・半分の充足
    private static readonly Board B2 = new(P: 0, I: 0, S: 50, D: 100);            // 備蓄だけ（配れる量は B1 と同じ 50）
    private static readonly Board B3 = new(P: 80, I: 60, S: 60, D: 100);          // 流れが需要を超える月
    private static readonly Board B4 = new(P: 0, I: 0, S: 300, D: 100);           // 硫黄の番人（備蓄が需要を覆う）
    private static readonly Board B4t = new(P: 100, I: 0, S: 300, D: 100);        // 産出が需要を覆う（同じ備蓄＝同じ gap）
    private static readonly Board B5 = new(P: 0, I: 50, S: 20, D: 100, X: 30);    // 再輸出（着いた 50 のうち 30 を出した）
    private static readonly Board B9 = new(P: 30, I: 0, S: 30, D: 100);           // 産出と備蓄（μ2 の盤面）

    [Fact]
    public void T1_輸入だけの州は配れる量で止まる()
    {
        double x1 = Run(1, B1, Months);
        Near(Rest(B1, 50), x1, 0.02, "旗 1・供給 50 の止まる所");
        double x0 = Run(0, B1, Months);
        Assert.True(x1 > 1.5 * x0, $"旗 1 の値 {x1:R} が旗 0 の値 {x0:R} の 1.5 倍を超えない（旗 0 は輸入を 2 度＝供給 100）");
    }

    [Fact]
    public void T2_着いた輸入と同じ量の備蓄は同じ値()
    {
        double a = Run(1, B1, 3), b = Run(1, B2, 3);
        Assert.Equal(b, a);   // 旗 1：どちらも供給 50・同じ gap
        double a0 = Run(0, B1, 3), b0 = Run(0, B2, 3);
        Assert.NotEqual(b0, a0);   // 対照：旗 0 は着荷の州だけ供給 100
    }

    [Fact]
    public void T3_流れが需要を超える月は旗で変わらない()
    {
        double a1 = Run(1, B3, 3), a0 = Run(0, B3, 3);
        Assert.Equal(a0, a1);
        Assert.True(a1 < 1.0, $"供給 140＞需要 100 で値が下がっていない（{a1:R}）");
        Near(B3Flag0After3, a1, 1e-12, "旗 1・流れの側（今の木の旗 0 で取った数）");
    }

    [Fact]
    public void T4_備蓄が需要を覆う州は産出が覆う州と同じ値()
    {
        double s = Run(1, B4, 3), p = Run(1, B4t, 3);
        Assert.Equal(p, s);   // 旗 1：どちらも供給 100＝需要・同じ gap
        double one = Run(1, B4, 0);
        var (sim, g) = Make(1, B4); MarketFlow.StepDay(sim.World.Region, sim.World.Coef, 1);
        double d1 = Dev(sim, g);
        Assert.True(d1 < one, $"値＝参照で備蓄が目標を超える州の値が下がらない（{one:R}→{d1:R}）");
        var c = new Coefficients();
        double gap = (100.0 - 300) / (100 + 300);
        Near(1 + c.PriceAdjustSpeed * gap / 30 * c.PriceAmpCenter, d1, 1e-6, "旗 1・1 日・flow＝0（gap の項だけ）");
    }

    [Fact]
    public void T5_再輸出の州は流れの側で負もNaNも出ない()
    {
        double x1 = Run(1, B5, Months);
        Assert.True(double.IsFinite(x1) && x1 > 0, $"値÷参照 {x1:R}");
        Near(Rest(B5, 50), x1, 0.02, "旗 1・供給 50（流れの側）の止まる所");
        double x0 = Run(0, B5, Months);
        Near(Rest(B5, 70), x0, 0.02, "旗 0・供給 70（流入＋備蓄）の止まる所");
    }

    // 今の木（479b5c4ac の式＝旗 0）で取った値（StepDay(30)×3・値＝参照から）。同じ式を自分と比べないため手で書き込む。
    private const double B1Flag0After3 = 1.0766789071701488;
    private const double B2Flag0After3 = 1.4232584412036324;
    private const double B3Flag0After3 = 0.9217948213816805;
    private const double B4Flag0After3 = 0.8950053085097519;
    private const double B5Flag0After3 = 1.4904440732697073;
    private const double B9Flag0After3 = 1.3868031948888464;

    [Fact]
    public void T6_旗0は今の式の値()
    {
        Near(B1Flag0After3, Run(0, B1, 3), 1e-12, "B1");
        Near(B2Flag0After3, Run(0, B2, 3), 1e-12, "B2");
        Near(B3Flag0After3, Run(0, B3, 3), 1e-12, "B3");
        Near(B4Flag0After3, Run(0, B4, 3), 1e-12, "B4");
        Near(B5Flag0After3, Run(0, B5, 3), 1e-12, "B5");
        Near(B9Flag0After3, Run(0, B9, 3), 1e-12, "B9");
    }

    [Fact]
    public void T7_輸入の無い州は旗で変わらない()
    {
        Simulation Prep(double flag)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            for (int d = 0; d < 30; d++) sim.StepDay();   // 1 か月回して需給の欄を埋める（旗 0）
            sim.World.Coef.PriceSupplyImportOnce = flag;
            foreach (var m in sim.World.Region.Markets) m.LastImport = 0;
            return sim;
        }
        var a = Prep(0); var b = Prep(1);
        var ra = a.World.Region; var rb = b.World.Region;
        int live = 0;
        for (int i = 0; i < ra.Markets.Length; i++) if (ra.Markets[i].LastDemand > 0 && ra.Markets[i].Stock > 0) live++;
        Assert.True(live >= 10, $"前提：需要と備蓄のある市場が {live}（10 未満）");
        for (int t = 0; t < 3; t++) { MarketFlow.StepDay(ra, a.World.Coef, 30); MarketFlow.StepDay(rb, b.World.Coef, 30); }
        for (int i = 0; i < ra.Markets.Length; i++) Assert.Equal(ra.Markets[i].Price, rb.Markets[i].Price);
    }

    /// <summary>着荷が月おき：偶数の月に輸入 60（備蓄にも入る）・奇数の月は 0。需要 80 のうち売れるのは min(備蓄, 需要)、残りは次の月へ。</summary>
    private static (double max, double min) Saw(double flag)
    {
        var (sim, g) = Make(flag, new Board(P: 0, I: 0, S: 0, D: 80));
        var m = sim.World.Region.Markets[g.Id];
        double left = 0, hi = 0, lo = double.MaxValue;
        for (int mo = 0; mo < Months; mo++)
        {
            double a = mo % 2 == 0 ? 60 : 0;
            m.LastImport = a; m.Stock = left + a; m.LastProduced = 0; m.LastDemand = 80;
            MarketFlow.StepDay(sim.World.Region, sim.World.Coef, 30);
            left = m.Stock - System.Math.Min(m.Stock, 80);
            if (mo >= Months / 2) { double d = Dev(sim, g); hi = System.Math.Max(hi, d); lo = System.Math.Min(lo, d); }
        }
        return (hi, lo);
    }

    [Fact]
    public void T8_着荷が月おきでも値の鋸歯は広がらない()
    {
        var (h1, l1) = Saw(1); var (h0, l0) = Saw(0);
        Assert.True(l1 > 0 && l0 > 0, "値が 0");
        Assert.True(h1 / l1 <= h0 / l0 * (1 + 1e-12), $"旗 1 の最大÷最小 {h1 / l1:R} が旗 0 の {h0 / l0:R} を超えた");
    }

    [Fact]
    public void T9_産出と備蓄は両方とも供給に入る()
    {
        double x1 = Run(1, B9, Months);
        Near(Rest(B9, 60), x1, 0.02, "旗 1・供給 60（産出 30＋備蓄 30）の止まる所");
    }

    // (1576) c178im 2 の⑨ の番人（旗 PriceDemandExportOnce）：清算は出た輸出を Stock から引き、同じ量を LastExport に積む（BilateralMarket.cs の `msA.Stock -= qA; msA.LastExport += qA;`）。
    // 値の式は需要の側（demandRaw＝需要＋LastExport）で輸出を数える＝旗 0 の備蓄の項（清算で引かれた後）は同じ量を供給の側でもう 1 度数える（窓＝産出＋備蓄＜需要の州）。
    // 旗 1＝備蓄の項に LastExport を戻す（輸出の前の備蓄）＝輸出は需要の側の 1 度だけ。期待は手で解いた止まる所（Rest）から作る。
    // 突然変異（measurements/m1576_20261203/mutation.txt）：μ6 ⑨ の項を外す→T10・T12 赤／μ7 X を flowIn にも足す→T11・T12 赤／μ8 需要の側で直す→T10・T11・T12 赤。
    private static readonly Board BX = new(P: 50, I: 0, S: 20, D: 100, X: 30);     // 窓：産出 50＋備蓄 20＜需要 100・出た輸出 30（輸出の前の備蓄は 50）
    private static readonly Board BO = new(P: 120, I: 0, S: 50, D: 100, X: 30);    // 窓の外：産出が需要を覆う（供給＝産出）

    [Fact]
    public void T10_輸出の窓の州は輸出の前の備蓄で止まる()
    {
        double x1 = Run(1, BX, Months, ex: 1);
        Near(Rest(BX, 100), x1, 0.02, "⑨ 旗 1・供給 100（産出 50＋備蓄 20＋出た輸出 30）・需要の側 130 の止まる所");
        double x0 = Run(1, BX, Months, ex: 0);
        Near(Rest(BX, 70), x0, 0.02, "⑨ 旗 0・供給 70（輸出を備蓄からも引いた後）の止まる所");
        Assert.True(x0 > x1, $"⑨ 旗 0 の値 {x0:R} が旗 1 の値 {x1:R} を超えない（旗 0 は輸出を 2 度＝値が高い）");
    }

    [Fact]
    public void T11_窓の外は旗で変わらず輸出は需要の側で1度だけ値に映る()
    {
        double a = Run(1, BO, 3, ex: 1), b = Run(1, BO, 3, ex: 0);
        Assert.Equal(b, a);   // 供給＝max(産出 120, …)＝120 のまま（備蓄の項は min で需要 100 に切られる）
        double c = Run(1, BO with { X = 0 }, 3, ex: 1);
        Assert.True(a > c, $"輸出 30 の州の値 {a:R} が輸出の無い州の値 {c:R} を超えない（需要の側の 1 度が消えた）");
    }

    [Fact]
    public void T12_再輸出の州は輸入も輸出も1度だけ()
    {
        double both = Run(1, B5, Months, ex: 1);
        Near(Rest(B5, 50), both, 0.02, "im 1・⑨ 1・供給 50（備蓄 20＋出た輸出 30＝着いた 50）の止まる所");
        double exOnly = Run(0, B5, Months, ex: 1);
        Near(Rest(B5, 100), exOnly, 0.02, "im 0・⑨ 1・供給 100（流入 50＋備蓄 20＋出た輸出 30）の止まる所");
    }

    // (1592) c181im 旗 PriceSupplyCapWithExport の番人：値の式の供給の min の上限を需要の側（demandRaw＝D＋X）と同じ量にする（財の枝だけ）。
    // 旗 0 の上限 D では、⑨ で備蓄の項に戻した輸出 X が上限で切られる（P＋S＋X＞D の州では需要の側だけに X が残る＝輸出が値を上げる向きに片側で効く）。期待は手で解いた止まる所（Rest）から作る。
    // 突然変異（measurements/m1592_20261204/mutation.txt）：μ1 上限を D へ戻す→T13・TradeClearingTests (a) 赤／μ3 役務にも D＋X→T14 赤。
    private static readonly Board BC = new(P: 80, I: 0, S: 50, D: 100, X: 40);    // 備蓄の項 170＞D＋X 140＝新の上限で切られる
    private static readonly Board BC2 = new(P: 60, I: 0, S: 20, D: 100, X: 40);   // 備蓄の項 120（D 100 と D＋X 140 の間）＝新の上限は効かない

    [Fact]
    public void T13_供給の上限は需要と輸出の和()
    {
        double x1 = Run(1, BC, Months, ex: 1, cap: 1);
        Near(Rest(BC, 140), x1, 0.02, "旗 1・供給 140（上限 D＋X）の止まる所");
        double x0 = Run(1, BC, Months, ex: 1, cap: 0);
        Near(Rest(BC, 100), x0, 0.02, "旗 0・供給 100（上限 D）の止まる所");
        Assert.True(x0 > x1, $"旗 0 の値 {x0:R} が旗 1 の値 {x1:R} を超えない（旗 0 は輸出を需要の側だけで数える）");
        double y1 = Run(1, BC2, Months, ex: 1, cap: 1);
        Near(Rest(BC2, 120), y1, 0.02, "旗 1・供給 120（備蓄の項＝上限の内）の止まる所");
    }

    [Fact]
    public void T14_役務の上限は需要のまま()
    {
        double RunSvc(double cap, double x, double p = 50)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            var r = sim.World.Region; var c = sim.World.Coef;
            c.PriceSupplyImportOnce = 1; c.PriceDemandExportOnce = 1; c.PriceSupplyCapWithExport = cap;
            var g = r.Goods.First(z => z.Tier == GoodTier.Service && !Catalog.IsLaborGood(z.Id) && z.RefPrice > 0);
            foreach (var z in r.Goods) { var m0 = r.Markets[z.Id]; m0.LastDemand = 0; m0.LastProduced = 0; }
            var m = r.Markets[g.Id];
            m.LastProduced = p; m.LastImport = 0; m.Stock = 100; m.LastDemand = 80; m.LastExport = x;   // 備蓄の項 190＞D＋X＝役務に D＋X を使えば供給が変わる盤面（役務の X は清算では立たない＝盤面で置く）
            m.Price = g.RefPrice * r.PriceLevel;
            for (int t = 0; t < 3; t++) MarketFlow.StepDay(r, c, 30);
            return m.Price / (g.RefPrice * r.PriceLevel);
        }
        double a = RunSvc(1, 40), b = RunSvc(0, 40);
        Assert.Equal(b, a);   // 役務の需要の側は D＝上限も D
        Assert.Equal(RunSvc(1, 0), a);   // 役務の値は X を上限に読まない（X 0 の盤面と同じ）
        double c = RunSvc(1, 0, p: 120);   // 対照：産出 120＞需要 80（供給 120＝役務に D＋X を使った時の供給と同じ量）
        Assert.True(c < a, $"対照：供給 120＞需要 80 の役務の値 {c:R} が供給 80 の値 {a:R} より下がらない（盤面が供給に敏くない）");
    }
}
