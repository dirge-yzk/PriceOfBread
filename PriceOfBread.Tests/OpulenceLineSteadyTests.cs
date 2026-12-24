using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国庫の余りを使う線（<see cref="World.SpendableRevenue"/> が読む）は、軍の請求（兵の給与＋装備）のうち歳入の器で立つ分だけを数える。減税の線（<see cref="UtilityAgent.OpulenceLineOf"/>）は請求の全額のまま。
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

    /// <summary>使う側の線を、使える歳入から逆に解く（余りの月 5%）。</summary>
    private static double SpendLine(World w)
    {
        double t0 = w.Treasury.Value, big = 1e9; w.SetTreasuryRaw(big);
        double line = big - (w.SpendableRevenue() - w.LastRevenuePerMonth.Value) / 0.05;
        w.SetTreasuryRaw(t0); return line;
    }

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

    /// <summary>装備の必要額が小さく、器の残りが幹部の給与へ回る盤：給与が使える歳入に従っても、使える歳入は落ち着く。</summary>
    [Fact]
    public void 器の残りが幹部の給与へ回る国でも使える歳入は落ち着く()
    {
        var sim = France(1.0); var w = sim.World;
        w.Coef.MilitaryUpkeepScale *= 1e-3; w.SetMilitarySpending(new Share(1.0), new Share(0));   // 装備の必要額はほぼ 0・海の分も 0
        w.Coef.MilitaryCadrePayRatio = 1e4;   // 幹部の給与の必要額を器より大きく＝器の残りの全額が給与へ
        w.Coef.MaxSoldierFraction = new Share(0);
        var rev = w.LastRevenuePerMonth; Assert.True(rev.Value > 0, "前提が崩れた：歳入 0");
        var s = new List<double>();
        for (int m = 0; m < 12; m++)
        {
            Hoard(w, 200 * rev.Value); w.LastRevenuePerMonth = rev; w.LastInterestPerMonth = default; w.LastAdminClaimPerMonth = default;
            w.SetMilitarySpending(new Share(1.0), new Share(0));
            s.Add(w.SpendableRevenue());
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            Assert.True(w.LastSoldierPayPerMonth.Value > 10 * w.LastMilitaryClaimPerMonth.Value, $"前提が崩れた：{m} か月目に給与が装備の請求より大きくない");
        }
        Assert.True(w.LastSoldierPayPerMonth.Value > 0.7 * rev.Value, "前提が崩れた：給与が歳入の器を超えて余りから出ていない");
        for (int m = 2; m < 12; m++)
            Assert.True(Math.Abs(s[m] - s[m - 1]) <= 0.01 * Math.Max(s[m], s[m - 1]), $"使える歳入が落ち着かない＝{string.Join("・", s.Select(x => (x / rev.Value).ToString("F2")))}（歳入の倍）");
    }

    /// <summary>使う側の線の軍の項＝min(兵の給与＋装備の請求, 歳入だけの器)。給与だけを増やしても線は下がらない。財政難の判定の緩衝と減税の線は請求の全額のまま。</summary>
    [Fact]
    public void 使う側の線は歳入の器までの軍の請求を数え緩衝と減税の線は全額を数える()
    {
        var w = France(1.0).World;
        w.LastRevenuePerMonth = new MoneyPerMonth(1000); w.LastInterestPerMonth = new MoneyPerMonth(10); w.LastAdminClaimPerMonth = new MoneyPerMonth(20);
        void Set(double pay, double equip) { w.LastSoldierPayPerMonth = new MoneyPerMonth(pay); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(equip); }
        double Hand(double mil) => 8 * 5 * (10 + 20 + mil);   // 線の式を手で写した値（8 四半期・5 か月）
        const double env = 700;   // 段 1・器の割合 0.7・歳入 1000
        foreach (double pay in new double[] { 100, 300, 600, 5000 })   // 請求が器を超える：給与の大きさで線は動かない
        {
            Set(pay, 6000);
            Assert.Equal(Hand(env), SpendLine(w), 3);
            Assert.Equal(5 * (10 + 20 + 6000), UtilityAgent.FiscalBufferOf(w), 6);
            Assert.Equal(8 * (5 * (10 + 20 + 6000) + 0.5 * 5 * pay), UtilityAgent.OpulenceLineOf(w), 6);
        }
        Set(100, 200); Assert.Equal(Hand(300), SpendLine(w), 3);   // 器より小さい請求は、給与も装備も全額が入る
        Set(300, 200); Assert.Equal(Hand(500), SpendLine(w), 3);
    }

    /// <summary>戦時に膨らんだ請求の備えを国庫に持つ国は減税しない：国庫が使う側の線の上でも、請求の全額で引いた線の下なら税の目標は動かない。</summary>
    [Fact]
    public void 減税は歳入の器を超えた軍の請求の備えも残す()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789, _ => new NullAgent());
        var w = sim.Nations.First(n => n.World.SelfPower is not null).World;
        w.SetMilitarySpending(new Share(1.0), w.NavalSpendShare);
        w.LastRevenuePerMonth = new MoneyPerMonth(1000); w.LastSoldierPayPerMonth = new MoneyPerMonth(100); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(6000);
        w.LastInterestPerMonth = new MoneyPerMonth(10); w.LastAdminClaimPerMonth = new MoneyPerMonth(20);
        double full = 8 * (5 * (10 + 20 + 6000) + 0.5 * 5 * 100);
        double LandTaxAfter(double treasury) { w.Policy.LandTaxTarget = 0.4; w.SetTreasuryRaw(treasury); UtilityAgent.RelieveOpulence(w); return w.Policy.LandTaxTarget; }
        w.SetTreasuryRaw(0.9 * full); Assert.True(w.SpendableRevenue() > 2 * 1000, "前提が崩れた：国庫が使う側の線の上に無い");
        Assert.Equal(0.4, LandTaxAfter(0.9 * full), 12);
        Assert.Equal(0.4 / 2, LandTaxAfter(2 * full), 9);   // 線の 2 倍の国庫＝半分へ
    }

    /// <summary>月初の予算の線（使う側）は、先月の兵の給与を数える（旧は、線を読む前に給与の請求を 0 へ戻していた）。双子の国で先月の給与だけを替えると、給与の大きい国の行政の予算が小さい。</summary>
    [Fact]
    public void 月初の予算の線は先月の兵の給与を数える()
    {
        double Admin(double payShare)
        {
            var sim = France(0.5); var w = sim.World;
            for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
            double rev = w.LastRevenuePerMonth.Value;
            w.LastSoldierPayPerMonth = new MoneyPerMonth(payShare * rev); w.LastMilitaryClaimPerMonth = default;   // 装備の請求 0＝違いは給与の項だけ
            Hoard(w, 100 * rev);
            w.FiscalFundingRatio = new Share(1.0);
            sim.StepDay();
            Assert.Equal(1.0, w.FiscalFundingRatio.Value);
            double b = 0; foreach (var r in w.Regions) b += r.AdminBudget;
            return b;
        }
        double none = Admin(0), big = Admin(0.35);   // 段 0.5・器の割合 0.7＝歳入だけの器の全額
        Assert.True(none > 0, "前提が崩れた：行政の予算 0");
        Assert.True(big < 0.99 * none, $"先月の兵の給与が月初の線に入っていない（給与 0 の国 {none}・歳入の器いっぱいの国 {big}）");
    }
}
