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

    /// <summary>(1907) c266tq 往復そのもの：偶数の月に輸入 200（需要 80 を超える）・奇数の月は 0 の盤面を 24 か月回し、値の向きが変わった回数の上限を手で書く。
    /// 在庫は毎月 200 に置く（届いた輸入は在庫に入っている）＝供給は毎月 min(在庫 200，需要 80)＝80 で、輸入を流れで読まなければ入力は毎月同じ＝値は 1 次元の写像の単調な収束＝向きの変わる回数は 4 以下（紙の式・突然変異の前の実測から合わせない）。
    /// 旧の規則（流れ＝産出＋輸入）では偶数の月の供給が 200・奇数の月が 80 に割れ、値の向きが毎月変わる（約 22 回）。突然変異 M1（measurements/m1907_20261215_mut_tq.txt）で赤。</summary>
    [Fact]
    public void 新5_輸入が需要を超える月おきの盤面で値の向きは往復しない()
    {
        var (sim, _, m) = Make(p: 0, i: 0, s: 200, d: 80, mult: 1.5);
        double prev = m.Price, prevDiff = 0;
        int flips = 0, moves = 0;
        for (int month = 0; month < 24; month++)
        {
            m.LastImport = month % 2 == 0 ? 200 : 0;
            m.Stock = 200; m.LastDemand = 80; m.LastProduced = 0; m.LastExport = 0;
            MarketFlow.StepDay(sim.World.Region, sim.World.Coef, 30);
            Assert.True(double.IsFinite(m.Price) && m.Price > 0, $"値 {m.Price:R}（{month} か月目）");
            double diff = m.Price - prev;
            if (System.Math.Abs(diff) > 1e-12 * prev)
            {
                moves++;
                if (prevDiff != 0 && System.Math.Sign(diff) != System.Math.Sign(prevDiff)) flips++;
                prevDiff = diff;
            }
            prev = m.Price;
        }
        Assert.True(moves >= 2, $"前提：値が動く盤面（動いた月 {moves}）");
        Assert.True(flips <= 4, $"値の向きが往復している（向きの変わった回数 {flips}）＝届いた輸入を流れで読んでいる");
    }
}
