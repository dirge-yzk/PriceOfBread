using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1902) c265pr 州の値段の往復の直し（推奨 2＋3）の単体の機構の試験（事前登録 measurements/m1902_20261215_prereg_pr.txt の新1〜新4）。
/// 推奨 2：値の式（MarketFlow.StepDay）の供給の〈流れ〉は産出だけ＝届いた輸入（LastImport）は Stock に入っている分として備蓄の側で 1 度だけ読む。
/// 推奨 3：在庫の目標＝TargetStockBuffer×需要×(値÷rp)^PriceElasticity（参照の値での需要・rp＝参照×州の物価）・月の初めの回に 1 回。
/// 盤面は試験の中で置く（英の 1 州・役務でない最初の財・他の財は死んだ財）。期待はエンジンの関数を呼ばず、試験が System.Math で自分の式を書く。
/// 突然変異（measurements/m1902_20261215_mut/）：M1 流れに輸入を戻す→新1 赤／M2 目標を需要だけ→新2・新3 赤／M3 指数の符号を逆→新2・新3 赤／M4 開幕の解きに比 1→新3 赤／M5 月の中でも取り直す→新4 赤。</summary>
public class PriceRoundTripTests
{
    private static (Simulation sim, Good g, Market m) Make(double p, double i, double s, double d, double mult)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region;
        var g = r.Goods.First(x => x.Tier != GoodTier.Service && x.RefPrice > 0);
        foreach (var x in r.Goods) { var m0 = r.Markets[x.Id]; m0.LastDemand = 0; m0.LastProduced = 0; }   // 他の財は死んだ財
        var m = r.Markets[g.Id];
        m.LastProduced = p; m.LastImport = i; m.Stock = s; m.LastDemand = d; m.LastExport = 0;
        m.Price = mult == 1.0 ? g.RefPrice * r.PriceLevel : mult * g.RefPrice * r.PriceLevel;
        return (sim, g, m);
    }

    private static long Bits(double x) => System.BitConverter.DoubleToInt64Bits(x);

    private static void Near(double expect, double got, string what)
        => Assert.True(System.Math.Abs(got / expect - 1) <= 1e-12, $"{what}：期待 {expect:R}・実際 {got:R}");

    /// <summary>新1：在庫に入った輸入 q（50）を LastImport に持つ盤面と持たない盤面で、次の値の月の値がビットで同じ（産出 0・在庫 50・需要 20・値は参照の 4 倍）。
    /// 旧の規則（流れ＝産出＋輸入）では供給が 50 と 20 に割れて値が違う。</summary>
    [Fact]
    public void 新1_在庫に入った輸入は流れで2度読まない()
    {
        var (a, _, ma) = Make(p: 0, i: 50, s: 50, d: 20, mult: 4);
        var (b, _, mb) = Make(p: 0, i: 0, s: 50, d: 20, mult: 4);
        Assert.Equal(Bits(ma.Price), Bits(mb.Price));   // 前提：同じ値から
        MarketFlow.StepDay(a.World.Region, a.World.Coef, 30);
        MarketFlow.StepDay(b.World.Region, b.World.Coef, 30);
        Assert.True(double.IsFinite(ma.Price) && ma.Price > 0, $"値 {ma.Price:R}");
        Assert.Equal(Bits(mb.Price), Bits(ma.Price));
    }

    /// <summary>新2：値が参照の 30 倍で需要が 10 に縮んだ盤面で、目標＝Buffer×10×30^弾力（参照の値での需要）。</summary>
    [Fact]
    public void 新2_値が参照の30倍なら目標は参照の値での需要()
    {
        var (sim, _, m) = Make(p: 0, i: 0, s: 3, d: 10, mult: 30);
        var c = sim.World.Coef;
        MarketFlow.StepDay(sim.World.Region, c, 30);
        double expect = c.TargetStockBuffer * 10 * System.Math.Pow(30, c.PriceElasticity);
        Assert.True(c.PriceElasticity > 0, "前提：弾力が正");
        Near(expect, m.TargetStock, "目標");
        Assert.True(m.TargetStock > c.TargetStockBuffer * 10 * 2, $"目標 {m.TargetStock:R} が需要だけの目標の 2 倍を超えない");
    }

    /// <summary>新2b：値＝参照ちょうどなら目標＝Buffer×需要（旧の目標とビットで同じ）。</summary>
    [Fact]
    public void 新2b_値が参照と同じなら旧の目標とビットで同じ()
    {
        var (sim, _, m) = Make(p: 40, i: 0, s: 30, d: 100, mult: 1);
        var c = sim.World.Coef;
        MarketFlow.StepDay(sim.World.Region, c, 30);
        Assert.Equal(Bits(c.TargetStockBuffer * 100), Bits(m.TargetStock));
    }

    /// <summary>新3：需要 0 の財の目標は 0。開幕の解き（SolveOpeningStockCredit）は月の歩と同じ比で在庫＝目標を置く（値＝参照の 4 倍と 1/4 倍の市場）。</summary>
    [Fact]
    public void 新3_需要0は目標0で開幕の解きも同じ比を読む()
    {
        var (z, _, mz) = Make(p: 100, i: 0, s: 20, d: 0, mult: 7);
        MarketFlow.StepDay(z.World.Region, z.World.Coef, 30);
        Assert.Equal(0.0, mz.TargetStock);

        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World; var c = w.Coef; var r = w.Region;
        Assert.True(c.OpeningStockCreditSolved > 0, "前提：開幕の解きの旗が 1");
        var gs = r.Goods.Where(x => x.Tier != GoodTier.Service && x.RefPrice > 0).Take(2).ToArray();
        double[] mult = [4.0, 0.25]; double[] dem = [100.0, 50.0];
        for (int k = 0; k < 2; k++)
        {
            var m = r.Markets[gs[k].Id];
            m.LastDemand = dem[k]; m.Price = mult[k] * gs[k].RefPrice * w.PriceLevel;
        }
        sim.SolveOpeningStockCredit();
        for (int k = 0; k < 2; k++)
        {
            var m = r.Markets[gs[k].Id];
            double expect = c.TargetStockBuffer * dem[k] * System.Math.Pow(mult[k], c.PriceElasticity);
            Near(expect, m.Stock, $"開幕の在庫（値÷参照 {mult[k]}）");
            Assert.Equal(Bits(m.Stock), Bits(m.TargetStock));
        }
    }

    /// <summary>新4：目標は月の初めの回に 1 回だけ求める＝その後に値を 10 倍に置き直して月の初めでない回を回しても目標は変わらない。</summary>
    [Fact]
    public void 新4_目標は月の初めに1回だけ求める()
    {
        var (sim, _, m) = Make(p: 40, i: 0, s: 30, d: 100, mult: 1);
        var c = sim.World.Coef; var r = sim.World.Region;
        MarketFlow.StepDay(r, c, 10, null, true);
        double t1 = m.TargetStock;
        Assert.True(t1 > 0, $"前提：目標が正 {t1:R}");
        m.Price *= 10; m.FlowAsleep = false;
        MarketFlow.StepDay(r, c, 10, null, false);
        Assert.Equal(Bits(t1), Bits(m.TargetStock));
        MarketFlow.StepDay(r, c, 10, null, true);   // 次の月の初めは新しい値で取り直す（対照）
        Assert.NotEqual(Bits(t1), Bits(m.TargetStock));
    }
}
