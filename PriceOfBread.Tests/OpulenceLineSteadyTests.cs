using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>豊かさの線（<see cref="UtilityAgent.OpulenceLineOf"/>）は、軍の装備の請求のうち歳入の器で立つ分だけを数える。
/// 旧は、国庫の余りで膨らんだ請求が翌月の線を上げ、使える歳入が 1 か月おきに満額とほぼ 0 を往復した（軍事費の段×0.7×40 か月×月 5% が 1 を超える段で振れ続ける）。</summary>
public class OpulenceLineSteadyTests
{
    private static Simulation France(double level)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        sim.World.SetMilitarySpending(new Share(level), sim.World.NavalSpendShare);
        return sim;
    }

    /// <summary>国庫を置き直す。差は国境の出入りの台帳へ同じ額を書く（貨幣の保存の見張りが閉じる）。</summary>
    private static void Hoard(World w, double v) { w.CumulativeTradeFlow += new MoneyStock(v - w.Treasury.Value); w.SetTreasuryRaw(v); }

    /// <summary>歳入を毎月同じ額へ、国庫を余りの大きい同じ額へ置き直して 12 か月回す。器が装備の必要額より小さい盤（必要額で切られない）＝請求は器に従う。</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(0.75)]
    [InlineData(1.0)]
    public void 国庫と歳入が同じなら使える歳入は落ち着く(double level)
    {
        var sim = France(level); var w = sim.World;
        w.Coef.MilitaryUpkeepScale *= 1e4;   // 装備の必要額を器より大きく＝請求は器の残りの全額
        w.Coef.MaxSoldierFraction = new Share(0);   // 兵を増やさない（給与で器を埋めない）
        var rev = w.LastRevenuePerMonth; Assert.True(rev.Value > 0, "前提が崩れた：歳入 0");
        double hoard = 200 * rev.Value;
        var s = new List<double>();
        for (int m = 0; m < 12; m++)
        {
            Hoard(w, hoard); w.LastRevenuePerMonth = rev; w.LastInterestPerMonth = default; w.LastAdminClaimPerMonth = default;
            w.SetMilitarySpending(new Share(level), w.NavalSpendShare);
            s.Add(w.SpendableRevenue());
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            Assert.True(w.LastMilitaryClaimPerMonth.Value > 0, $"前提が崩れた：{m} か月目に装備の請求が立たない");
        }
        for (int m = 7; m < 12; m++)
            Assert.True(Math.Abs(s[m] - s[m - 1]) <= 0.05 * Math.Max(s[m], s[m - 1]), $"段 {level}：使える歳入が落ち着かない＝{string.Join("・", s.Select(x => (x / rev.Value).ToString("F2")))}（歳入の倍）");
        Assert.True(s[^1] > 2 * rev.Value, $"前提が崩れた：国庫の余りが使える歳入に出ていない（{s[^1]}・歳入 {rev}）");
    }

    /// <summary>線の軍の項：歳入の器の残りより大きい請求は線を動かさない・小さい請求は全額が入る。財政難の判定の緩衝（FiscalBufferOf）は請求の全額のまま。</summary>
    [Fact]
    public void 線は歳入の器を超えた請求を数えず緩衝は全額を数える()
    {
        var w = France(1.0).World; var c = w.Coef;
        w.LastRevenuePerMonth = new MoneyPerMonth(1000); w.LastSoldierPayPerMonth = new MoneyPerMonth(100);
        w.LastInterestPerMonth = new MoneyPerMonth(10); w.LastAdminClaimPerMonth = new MoneyPerMonth(20);
        double Line(double claim) { w.LastMilitaryClaimPerMonth = new MoneyPerMonth(claim); return UtilityAgent.OpulenceLineOf(w); }
        double Buffer(double claim) { w.LastMilitaryClaimPerMonth = new MoneyPerMonth(claim); return UtilityAgent.FiscalBufferOf(w); }
        double Hand(double equip) => 8 * (5 * (10 + 20 + equip) + 0.5 * 5 * 100);   // 線の式を手で写した値（8 四半期・5 か月・給与の重み 0.5）
        double room = 0.7 * 1000 - 100;   // 段 1・器の割合 0.7・給与 100
        Assert.Equal(Hand(room), Line(room * 10), 6);
        Assert.Equal(Line(room * 2), Line(room * 10));
        Assert.Equal(Hand(room / 2), Line(room / 2), 6);
        Assert.Equal(5 * (10 + 20 + room * 10), Buffer(room * 10), 6);
        w.LastSoldierPayPerMonth = new MoneyPerMonth(5000);   // 給与だけで歳入の器を超える国＝装備の分は 0（負にしない）
        Assert.Equal(8 * (5 * (10 + 20) + 0.5 * 5 * 5000), Line(700), 6);
    }

    /// <summary>月初の予算の線は、先月の兵の給与を数える（旧は、線を読む前に給与の請求を 0 へ戻していた）。双子の国で先月の給与だけを替えると、給与の大きい国の行政の予算が小さい。</summary>
    [Fact]
    public void 月初の予算の線は先月の兵の給与を数える()
    {
        double Admin(double payShare)
        {
            var sim = France(0.5); var w = sim.World;
            for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
            double rev = w.LastRevenuePerMonth.Value;
            w.LastSoldierPayPerMonth = new MoneyPerMonth(payShare * rev); w.LastMilitaryClaimPerMonth = default;   // 装備の請求 0＝違いは給与の項だけ
            Hoard(w, 400 * rev);
            w.FiscalFundingRatio = new Share(1.0);
            sim.StepDay();
            Assert.Equal(1.0, w.FiscalFundingRatio.Value);
            double b = 0; foreach (var r in w.Regions) b += r.AdminBudget;
            return b;
        }
        double none = Admin(0), big = Admin(5);
        Assert.True(none > 0, "前提が崩れた：行政の予算 0");
        Assert.True(big < 0.9 * none, $"先月の兵の給与が月初の線に入っていない（給与 0 の国 {none}・歳入の 5 倍の国 {big}）");
    }
}
