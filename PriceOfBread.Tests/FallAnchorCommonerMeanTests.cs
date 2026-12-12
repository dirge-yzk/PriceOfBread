using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1662) c198rm 旗 FallAnchorCommonerMean：社会移動の昇格と転落のアンカーの州の平均を、閉じた上流（貴族・聖職者）を除く POP の平均にする。
/// 盤面は試験の中で置く：平民は 1 単位あたり 10・資本家は 30・閉じた上流には平民の平均の 200 倍×州の総人数ぶん（全体の平均が平民の平均の約 200 倍）。
/// 事前登録 measurements/m1662_20261206_prereg_rm.txt [5]・突然変異の表 [7]。
/// </summary>
public class FallAnchorCommonerMeanTests
{
    private const double CommonerPerCap = 10, CapitalistPerCap = 30, HoardMultiple = 200;

    private static Simulation Board(double flag, System.Action<Coefficients> tune, double merchantPerCap = CommonerPerCap)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        c.FallAnchorCommonerMean = flag;
        tune(c);
        var r = sim.World.Region;
        Assert.True(r.InvestorPopIndex >= 0 && r.MerchantPopIndex >= 0, "盤面に資本家か商人の席が無い");
        double total = 0, closedSize = 0;
        foreach (var p in r.Pops) { total += p.Size; if (p.Closed) closedSize += p.Size; }
        Assert.True(closedSize > 1e-6, "盤面に閉じた上流が居ない");
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i];
            if (p.Closed) continue;
            double pc = i == r.InvestorPopIndex ? CapitalistPerCap : i == r.MerchantPopIndex ? merchantPerCap : CommonerPerCap;
            p.SetSavings(pc * p.Size);
        }
        double openMean = OpenMean(r);
        foreach (var p in r.Pops) if (p.Closed) p.SetSavings(HoardMultiple * openMean * total * (p.Size / closedSize));
        foreach (int i in new[] { r.InvestorPopIndex, r.MerchantPopIndex })
        {
            r.Pops[i].EarnedPerMonth = new MoneyPerMonth(0);
            r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(0);
        }
        return sim;
    }

    // 試験の側の数え直し（前提の確かめだけに使う）
    private static double OpenMean(Region r)
    {
        double n = 0, s = 0;
        foreach (var p in r.Pops) if (!p.Closed) { n += p.Size; s += System.Math.Max(0, p.Savings.Value); }
        return s / n;
    }

    private static double AllMean(Region r)
    {
        double n = 0, s = 0;
        foreach (var p in r.Pops) { n += p.Size; s += System.Math.Max(0, p.Savings.Value); }
        return s / n;
    }

    private static void NoRise(Coefficients c) => c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);

    private static void NoFall(Coefficients c)
    {
        c.UpperFallRatePerQuarter = new RatePerQuarter(0); c.MiddleFallRatePerQuarter = new RatePerQuarter(0);
    }

    /// <summary>(1806) c240cr 昇格（資本家へ）の他の道を止める（商人の減り＝昇格だけにする）。</summary>
    private static void OnlyRise(Coefficients c)
    {
        NoFall(c);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
        c.PromotionSpeedPerQuarter = new RatePerQuarter(0); c.PettyEntryRatePerQuarter = new RatePerQuarter(0); c.ArtisanDeclineRatePerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
    }

    /// <summary>(1806) c240cr 消した旧の昇格の閾値の倍率（盤面の前提の物差しにだけ使う）。</summary>
    private const double OldRiseLine = 8.0;

    [Fact]
    public void T1_貴族が溜め込む州で資本家は全体の平均の線で転落しない()
    {
        double[] ratio = new double[2];
        for (int k = 0; k < 2; k++)
        {
            var sim = Board(k == 0 ? 1 : 0, NoRise);
            var c = sim.World.Coef; var r = sim.World.Region;
            var cap = r.Pops[r.InvestorPopIndex];
            double f = c.FallAnchorReform, pc = cap.Savings.Value / cap.Size;
            Assert.True(pc < 0.5 * c.UpperFallThreshold * (1 - f) * AllMean(r), "前提：資本家が全体の平均の転落の線の半分の下に居ない");   // (1800) 破産の線は消えた＝深さ 0.5 超の所へ
            Assert.True(pc > c.UpperFallThreshold * (1 - f) * OpenMean(r), "前提：資本家が平民の平均の転落の線の上に居ない");
            double size0 = cap.Size;
            Meritocracy.Step(sim.World, c);
            ratio[k] = r.Pops[r.InvestorPopIndex].Size / size0;
        }
        Assert.True(ratio[1] <= 1 - 0.5 * new Coefficients().UpperFallRatePerQuarter.Value, $"対照：旗 0 で資本家が転落しない（後÷前 {ratio[1]:F4}）＝盤面が旧の規則を起こしていない");   // (1800) 率×深さ（深さ 0.5 超）
        Assert.True(ratio[0] >= 0.99, $"旗 1 で資本家が転落した（後÷前 {ratio[0]:F4}）＝アンカーが平民の平均から出ていない");
    }

    [Fact]
    public void T2_貴族が溜め込む州で商人の昇格はアンカーの旗に依らない()   // (1806) c240cr 旧＝旗 1 だけ平民の平均の 8 倍の線で上がる・新＝昇格はアンカーを読まない（持ち金の比）
    {
        const double merchantPc = 300;
        double[] drop = new double[2];
        double rate = 0;
        for (int k = 0; k < 2; k++)
        {
            var sim = Board(k == 0 ? 1 : 0, OnlyRise, merchantPc);
            var c = sim.World.Coef; var r = sim.World.Region;
            var mt = r.Pops[r.MerchantPopIndex];
            double f = c.FallAnchorReform;
            Assert.True(merchantPc > OldRiseLine * (1 - f) * OpenMean(r), "前提：商人が平民の平均の旧の昇格の線に届かない");   // 盤面は旧の規則なら旗で分かれる所
            Assert.True(merchantPc < OldRiseLine * (1 - f) * AllMean(r), "前提：商人が全体の平均の旧の昇格の線に届いている");
            rate = c.CapitalRiseRatePerQuarter.Value;
            double size0 = mt.Size;
            Meritocracy.Step(sim.World, c);
            drop[k] = (size0 - r.Pops[r.MerchantPopIndex].Size) / size0;
        }
        Assert.True(rate > 0, "昇格の率が 0");
        Assert.True(drop[0] > 0 && drop[0] <= rate * (1 + 1e-9), $"旗 1 で商人の減りが (0, 率] の外（減り {drop[0]:E3}・率 {rate}）");
        Assert.True(System.Math.Abs(drop[0] - drop[1]) <= 1e-9 * drop[0], $"昇格がアンカーの旗で変わった（旗 1 {drop[0]:R}・旗 0 {drop[1]:R}）＝昇格が閾値かアンカーを読んでいる");
    }

    // (1662) 腕の前の反証役の中（片側の門）への答え：上の側から見る盤面。
    // 閉じた上流の頭数を開いた POP の 3 倍に置き（分母を全体の頭数にする誤り＝平民の平均の 1/4 を見分ける）、
    // 資本家と商人を〈平民の平均から出した線〉の 0.4 倍に置く（線を 0 にする誤りと 1/4 にする誤りの両方で線の上へ出る）。
    private const double ClosedToOpen = 3, BelowLine = 0.4;

    private static Simulation BoardBelowLine(System.Action<Coefficients> tune)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        c.FallAnchorCommonerMean = 1;
        tune(c);
        var r = sim.World.Region;
        Assert.True(r.InvestorPopIndex >= 0 && r.MerchantPopIndex >= 0, "盤面に資本家か商人の席が無い");
        double open = 0, closed = 0;
        foreach (var p in r.Pops) { if (p.Closed) closed += p.Size; else open += p.Size; }
        Assert.True(closed > 1e-6 && open > 1e-6, "盤面に閉じた上流か開いた POP が居ない");
        foreach (var p in r.Pops) if (p.Closed) p.Size *= ClosedToOpen * open / closed;
        foreach (var p in r.Pops) if (!p.Closed) p.SetSavings(CommonerPerCap * p.Size);
        foreach (int i in new[] { r.InvestorPopIndex, r.MerchantPopIndex })
        {
            r.Pops[i].EarnedPerMonth = new MoneyPerMonth(0);
            r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(0);
        }
        double k = 1 - c.FallAnchorReform;
        var cap = r.Pops[r.InvestorPopIndex]; var mt = r.Pops[r.MerchantPopIndex];
        for (int it = 0; it < 60; it++)
        {
            double om = OpenMean(r);
            cap.SetSavings(BelowLine * c.UpperFallThreshold * k * om * cap.Size);
            mt.SetSavings(BelowLine * OldRiseLine * k * om * mt.Size);
        }
        double omF = OpenMean(r), tot = open + ClosedToOpen * open;
        foreach (var p in r.Pops) if (p.Closed) p.SetSavings(HoardMultiple * omF * tot * (p.Size / (ClosedToOpen * open)));
        return sim;
    }

    private static double OpenShare(Region r)
    {
        double open = 0, all = 0;
        foreach (var p in r.Pops) { all += p.Size; if (!p.Closed) open += p.Size; }
        return open / all;
    }

    [Fact]
    public void T4_旗1で平民の平均から出した転落の線の下の資本家は転落する()
    {
        var sim = BoardBelowLine(NoRise);
        var c = sim.World.Coef; var r = sim.World.Region;
        var cap = r.Pops[r.InvestorPopIndex];
        double k = 1 - c.FallAnchorReform, pc = cap.Savings.Value / cap.Size, om = OpenMean(r), share = OpenShare(r);
        Assert.True(pc < 0.5 * c.UpperFallThreshold * k * om, "前提：資本家が平民の平均の転落の線の半分の下に居ない");
        Assert.True(pc > 1.2 * c.UpperFallThreshold * k * om * share, "前提：資本家が〈分母を全体の頭数にした線〉の上に居ない");
        double rate = c.UpperFallRatePerQuarter.Value;
        Assert.True(rate > 0, "転落の率が 0");
        double size0 = cap.Size;
        Meritocracy.Step(sim.World, c);
        double drop = (size0 - r.Pops[r.InvestorPopIndex].Size) / size0;
        Assert.True(drop >= 0.5 * rate, $"旗 1 で線の下の資本家が転落しない（減り {drop:E3}・率 {rate}）＝アンカーが平民の平均より小さい（0 か分母の取り違え）");
    }

    [Fact]
    public void T5_旗1で旧の昇格の線の下の商人も持ち金の比で上がる()   // (1806) c240cr 旧＝線の下の商人は上がらない・新＝閾値が無く持ち金が正なら率×比で上がる
    {
        var sim = BoardBelowLine(OnlyRise);
        var c = sim.World.Coef; var r = sim.World.Region;
        var mt = r.Pops[r.MerchantPopIndex];
        double k = 1 - c.FallAnchorReform, pc = mt.Savings.Value / mt.Size, om = OpenMean(r), share = OpenShare(r);
        Assert.True(pc < 0.5 * OldRiseLine * k * om, "前提：商人が平民の平均の旧の昇格の線の半分の下に居ない");
        Assert.True(pc > 1.2 * OldRiseLine * k * om * share, "前提：商人が〈分母を全体の頭数にした旧の線〉の上に居ない");
        double rate = c.CapitalRiseRatePerQuarter.Value;
        Assert.True(rate > 0, "昇格の率が 0");
        double size0 = mt.Size;
        Meritocracy.Step(sim.World, c);
        double drop = (size0 - r.Pops[r.MerchantPopIndex].Size) / size0;
        Assert.True(drop > 0 && drop <= rate * (1 + 1e-9), $"旗 1 で旧の線の下の商人の減りが (0, 率] の外（減り {drop:E3}・率 {rate}）＝閾値が残っている");
    }

    [Fact]
    public void T3_平民0の州は今の平均へ退避し値が有限のまま()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        c.FallAnchorCommonerMean = 1;
        var r = sim.World.Region;
        int nobleIdx = -1;
        for (int i = 0; i < r.Pops.Count; i++) if (r.Pops[i].Closed && i != r.ClergyPopIndex) { nobleIdx = i; break; }
        Assert.True(nobleIdx >= 0, "盤面に貴族が居ない");
        int closedCount = 0;
        foreach (var p in r.Pops)
        {
            if (p.Closed)
            {
                closedCount++;
                p.SetSavings(1000.0 * p.Size);
                p.EarnedPerMonth = new MoneyPerMonth(0); p.LastEarnedPerMonth = new MoneyPerMonth(0);
            }
            else { p.Size = 0; p.SetSavings(0); }
        }
        Assert.True(closedCount >= 1, "閉じた上流の POP が無い");
        double size0 = r.Pops[nobleIdx].Size;
        Meritocracy.Step(sim.World, c);
        foreach (var p in r.Pops)
            Assert.True(double.IsFinite(p.Size) && double.IsFinite(p.Savings.Value), $"{p.ClassName} の人数か貯蓄が有限でない（{p.Size}・{p.Savings.Value}）");
        Assert.True(r.Pops[nobleIdx].Size >= size0 * (1 - 1e-9), $"平民 0 の州で貴族が転落した（{size0}→{r.Pops[nobleIdx].Size}）＝退避のアンカーが今の平均でない");
    }
}
