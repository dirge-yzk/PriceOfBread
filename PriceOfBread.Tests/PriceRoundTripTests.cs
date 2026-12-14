using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1902) c265pr 州の値段の往復の直し（推奨 2）の単体の機構の試験（事前登録 measurements/m1902_20261215_prereg_pr.txt の新1・追記 1 で推奨 3 を外した）。
/// 推奨 2：値の式（MarketFlow.StepDay）の供給の〈流れ〉は産出だけ＝届いた輸入（LastImport）は Stock に入っている分として備蓄の側で 1 度だけ読む。
/// 盤面は試験の中で置く（英の 1 州・役務でない最初の財・他の財は死んだ財）。
/// 突然変異（measurements/m1902_20261215_mut/）：M1 流れに輸入を戻す→新1 赤。</summary>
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
}
