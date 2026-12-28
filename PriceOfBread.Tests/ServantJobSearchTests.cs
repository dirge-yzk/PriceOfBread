using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>使用人の職探し：出る割合＝1−自分の暮らし÷ほかの下の職の一番良い暮らし（設計 root1226_servant.md）。盤＝英の 1 国・ほかの流れの率 0・下の層の失業 0。</summary>
public class ServantJobSearchTests
{
    private const double Rate = 0.025;   // JobSearchRatePerQuarter の既定を手で書く

    private static (World W, Region R, Pop S, Pop F, Pop K) Board(double servant, double farmCash, double farmSub, double worker, double servantEma = 0, double workerEma = 0)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        Assert.Equal(Rate, c.JobSearchRatePerQuarter.Value);
        c.PromotionSpeedPerQuarter = c.UpperFallRatePerQuarter = c.MiddleExitRatePerQuarter = new RatePerQuarter(0);
        c.CapitalRiseRatePerQuarter = c.ClergyJoinRatePerQuarter = c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        var r = sim.World.Region;
        foreach (var p in r.Pops) { p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0); if (p.IsSoldier || Meritocracy.ClassOf(r, r.Pops.IndexOf(p)) == 0) Set(p, 0, 0); }
        var s = r.Pops[r.ServantPopIndex]; var f = r.Pops[1]; var k = r.Pops[r.MeritFromIndex];
        Assert.True(s.Size > 1 && f.Size > 1 && k.Size > 1, "前提：使用人・農民・工場労働者が居る");
        Set(s, servant, 0); Set(f, farmCash, farmSub); Set(k, worker, 0);
        s.UnemploymentEma = new Share(servantEma); k.UnemploymentEma = new Share(workerEma);
        return (sim.World, r, s, f, k);
    }
    private static void Set(Pop p, double cash, double sub) { p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(cash * p.Size); p.SubsistenceValuePerMonth = new MoneyPerMonth(sub * p.Size); }
    private static double Out((World W, Region R, Pop S, Pop F, Pop K) b) { double n = b.S.Size; Meritocracy.Step(b.W, b.W.Coef); return (n - b.S.Size) / n; }

    [Fact]
    public void T1_売れ残りが0でも暮らしが低ければ農民へ移る()
    {
        var b = Board(0.5, 0.5, 1.5, 0.1); double f0 = b.F.Size, s0 = b.S.Size, d = Out(b);
        Assert.True(Math.Abs(d - Rate * 0.75) <= 1e-9, $"出 {d:R} ≠ 0.025×(1−0.5÷2.0)");
        Assert.True(Math.Abs(b.F.Size - f0 - d * s0) <= 1e-6 * s0, "農民へ移っていない");
    }

    [Fact]
    public void T2_売れ残りは読まない()
        => Assert.True(Math.Abs(Out(Board(0.5, 0.5, 1.5, 0.1, servantEma: 0.2)) - Rate * 0.75) <= 1e-9, "売れ残りを稼ぎと二重に数えている");

    [Fact]
    public void T3_暮らしが並べば0で差に連ねて増える()
    {
        Assert.True(Math.Abs(Out(Board(1.0, 0.9999, 0, 0.1))) <= 1e-12, "より低い職へ移った");
        double d = Out(Board(1.0, 1.00001, 0, 0.1));
        Assert.True(d > 0 && d < 3e-7, $"点の近くで跳んだ（{d:E3}）");
    }

    [Fact]
    public void T4_同じ四半期に入った人で薄まった稼ぎを読まない()
    {
        // 工場労働者（暮らし 0.1・売れ残り 1）が使用人（1.0）と農民（1.0）へ流れ込んでも、暮らしの並ぶ使用人は出ない
        var b = Board(1.0, 1.0, 0, 0.1, workerEma: 1); double k0 = b.K.Size, f0 = b.F.Size, s0 = b.S.Size;
        Meritocracy.Step(b.W, b.W.Coef);
        double left = k0 - b.K.Size, got = b.F.Size - f0 + b.S.Size - s0;
        Assert.True(left > 1e-3 * k0 && Math.Abs(left - got) <= 1e-6 * k0, "前提：工場労働者が流れ込む");
        Assert.True(Math.Abs((b.S.Size - s0) / left - 0.5) <= 1e-6, $"使用人の増え {(b.S.Size - s0) / left:R} が入りの按分 {0.5:R} と違う＝同じ四半期に出た");
    }

    [Fact]
    public void T6_自分より低い職へは移らない()
    {
        // 工場労働者 0.99 は農民 1.1 のすぐ近く＝最低線が無ければ出る人の 3 割が落ちて行く
        var b = Board(1.0, 1.1, 0, 0.99); double k0 = b.K.Size, f0 = b.F.Size, s0 = b.S.Size, d = Out(b);
        Assert.True(Math.Abs(d - Rate * (1 - 1 / 1.1)) <= 1e-9 && Math.Abs(b.F.Size - f0 - d * s0) <= 1e-6 * d * s0, $"出 {d:R}・農民へ {(b.F.Size - f0) / s0:R}");
        Assert.True(Math.Abs(b.K.Size - k0) <= 1e-6 * d * s0, $"自分より低い工場労働者へ {(b.K.Size - k0) / s0:R}");
    }

    [Fact]
    public void T7_兵の席は比べに入れず行き先には入る()
    {
        static (double Out, double ToSoldier, double Left) Run(double farm)
        {
            var b = Board(1.0, farm, 0, 0.1); var a = b.R.Pops[b.R.SoldierPopIndex];
            Pop.Blend(a, b.F, a.Size * 0.9); Set(b.F, farm, 0); Set(a, 3.0, 0);   // 兵の席を空ける
            double seats = Military.EstablishmentOf(b.W, b.W.Coef, out double men) * (Military.RegionManpower(b.R, b.W.Coef) / men);
            double a0 = a.Size, s0 = b.S.Size, d = Out(b); return (d, (a.Size - a0) / s0, (seats - a.Size) / seats);
        }
        var low = Run(0.9999); var high = Run(1.2);
        Assert.True(high.ToSoldier > 0, "前提：空いた兵の席が在り、出た人が入れる");
        Assert.True(Math.Abs(low.Out) <= 1e-12, $"兵の席だけが良い時に出た {low.Out:R}");
        Assert.True(high.Left > 0.1, $"前提：出た人が入った後も兵の席が余る（残り {high.Left:R}）＝席が埋まると、入れない人は使用人に残り、出の割合が式より小さく見える");
        Assert.True(Math.Abs(high.Out - Rate * (1 - 1 / 1.2)) <= 1e-9, $"出 {high.Out:R} を兵の席の額で決めている");
    }

    /// <summary>ほかの下の職の暮らしが全部 0 の盤：良い行き先が無いので誰も出ない（0÷0 も、1 を超える割合も出さない）。1 人目の稼ぎが付けば戻れる。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void T8_ほかの下の職の暮らしが0なら出ない(double servant)
    {
        var b = Board(servant, 0, 0, 0); double s0 = b.S.Size;
        Assert.Equal(0.0, Meritocracy.ServantShort(b.R, out double min)); Assert.Equal(servant, min, 9);   // 前提：自分の暮らしは盤のとおり
        Meritocracy.Step(b.W, b.W.Coef);
        Assert.True(double.IsFinite(b.S.Size) && Math.Abs(b.S.Size - s0) <= 1e-12 * s0, $"使用人 {s0:R}→{b.S.Size:R}");
        var e = Board(servant, 2.0, 0, 0); double d = Out(e);
        Assert.True(Math.Abs(d - Rate * (1 - servant / 2.0)) <= 1e-9, $"農民に稼ぎが付いた後の出 {d:R}");
    }

    [Fact]
    public void T5_人数とお金と借りの和は動かない()
    {
        var b = Board(0.2, 0.5, 1.5, 0.1); double n = b.R.Pops.Sum(p => p.Size), m = b.R.Pops.Sum(p => p.Savings.Value), e = b.R.Pops.Sum(p => p.Debt.Value);
        Assert.True(Out(b) > 0.015);
        Assert.True(Math.Abs(b.R.Pops.Sum(p => p.Size) - n) <= 1e-9 * n && Math.Abs(b.R.Pops.Sum(p => p.Savings.Value) - m) <= 1e-9 * Math.Abs(m) && Math.Abs(b.R.Pops.Sum(p => p.Debt.Value) - e) <= 1e-9 * Math.Max(1, Math.Abs(e)));
    }
}
