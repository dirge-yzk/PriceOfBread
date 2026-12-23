using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2114) c317hj 空洞化の根（00一覧 2 の 94・設計 D:/PoB_work/spare_1205/root1220_hollow.md §3-2）：職探しの所得の比べ（出どころ・行き先・兵の席の読み替え）を、
/// 農村と町の移りと同じ〈現金＋自給の値〉の 1 本の関数 <see cref="Meritocracy.LivingIncomePerHead"/> で読む。事前登録 measurements/m2114_20261220_prereg_hj.txt §2。
/// 盤面＝英の 1 国（種 41・20 四半期の後）。他の流れの率を 0・全ての層の失業を 0・農民と工場労働者の他の級 0 の層の稼ぎと自給の値を 0 に置き、
/// 出どころの失業の平滑値だけを 0.5 と 0 にした 2 つの盤の差 d（行き先の層の増え）を読む（平滑値に依らない流れは差から消える）。
/// 門ごとに〈現金だけの比べで移る〉対照（前提の確かめ）を置く。突然変異の表は measurements/m2114_20261220_mut_hj.tsv。</summary>
public class LivingIncomeJobSearchTests
{
    private const double Rate = 0.10;

    private sealed record Board(Simulation Sim, Region R, int Farmer, int Worker);

    private static Board Make()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(20);
        var c = sim.World.Coef;
        c.JobSearchRatePerQuarter = new RatePerQuarter(Rate);
        c.PromotionSpeedPerQuarter = new RatePerQuarter(0);
        c.PettyEntryRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0);
        c.MiddleExitRatePerQuarter = new RatePerQuarter(0);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        foreach (var reg in sim.World.Regions)
            foreach (var p in reg.Pops) { p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0); }
        var r = sim.World.Region;
        int farmer = 1, worker = r.MeritFromIndex;
        Assert.Equal(0, Meritocracy.ClassOf(r, farmer));
        Assert.Equal(0, Meritocracy.ClassOf(r, worker));
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (i == farmer || i == worker) continue;
            var p = r.Pops[i];
            if (p.IsSoldier || Meritocracy.ClassOf(r, i) == 0) { p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(0); p.SubsistenceValuePerMonth = new MoneyPerMonth(0); }
        }
        r.Pops[worker].SubsistenceValuePerMonth = new MoneyPerMonth(0);
        return new Board(sim, r, farmer, worker);
    }

    private static void Set(Pop p, double earnedPerHead, double subPerHead)
    {
        p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(earnedPerHead * p.Size);
        p.SubsistenceValuePerMonth = new MoneyPerMonth(subPerHead * p.Size);
    }

    /// <summary>出どころの平滑値 0.5 と 0 の 2 つの盤の、行き先の層の増えの差。setup は (農民, 工場労働者) に所得を置く。</summary>
    private static (double D, double SrcSize) Delta(Action<Pop, Pop> setup, bool farmerIsSource)
    {
        double srcSize = 0;
        double Arm(double ema)
        {
            var b = Make();
            var f = b.R.Pops[b.Farmer]; var w = b.R.Pops[b.Worker];
            setup(f, w);
            var src = farmerIsSource ? f : w;
            int dst = farmerIsSource ? b.Worker : b.Farmer;
            src.UnemploymentRate = new Share(0.5); src.UnemploymentEma = new Share(ema);
            srcSize = src.Size;
            double before = b.R.Pops[dst].Size;
            Meritocracy.Step(b.Sim.World, b.Sim.World.Coef);
            return b.R.Pops[dst].Size - before;
        }
        double d = Arm(0.5) - Arm(0.0);
        return (d, srcSize);
    }

    private static double Floor(double srcSize) => 1e-6 * srcSize * Rate * 0.5;

    private static void AssertRel(double expected, double got, string what)
        => Assert.True(Math.Abs(got - expected) <= 1e-12 * Math.Max(1.0, Math.Abs(expected)), $"{what}：{got:R}（手の値 {expected:R}）");

    [Fact]
    public void G1_自給の値を数えると稼ぎの高くない職へ移らない()
    {
        var pre = Delta((f, w) => { Set(f, 0.5, 0); Set(w, 10, 0); }, farmerIsSource: true);
        Assert.True(pre.D > Floor(pre.SrcSize), $"前提が崩れた：現金だけの比べで農民が移らない（{pre.D:R}）");
        var g = Delta((f, w) => { Set(f, 0.5, 20); Set(w, 10, 0); }, farmerIsSource: true);
        Assert.True(Math.Abs(g.D) <= 1e-9 * g.SrcSize, $"自給の値 20／人の農民が 10／人の職へ移った（{g.D:R}）");
    }

    [Fact]
    public void G2_行き先の稼ぎが現金と自給の値の和の割増を超えれば移る()
    {
        var g = Delta((f, w) => { Set(f, 0.5, 20); Set(w, 40, 0); }, farmerIsSource: true);
        Assert.True(g.D > Floor(g.SrcSize), $"40／人（＞1.5×20.5）の職へ移らない（{g.D:R}）");
    }

    [Fact]
    public void G3_町の層から農民へ移る側も自給の値を所得に数える()
    {
        var ctl = Delta((f, w) => { Set(f, 0.1, 0); Set(w, 1, 0); }, farmerIsSource: false);
        Assert.True(Math.Abs(ctl.D) <= 1e-9 * ctl.SrcSize, $"前提が崩れた：農民の現金 0.1／人（＜1.5）でも移る（{ctl.D:R}）");
        var cash = Delta((f, w) => { Set(f, 20.1, 0); Set(w, 1, 0); }, farmerIsSource: false);
        Assert.True(cash.D > Floor(cash.SrcSize), $"前提が崩れた：農民の現金 20.1／人でも工場労働者が移らない（{cash.D:R}）");
        var g = Delta((f, w) => { Set(f, 0.1, 20); Set(w, 1, 0); }, farmerIsSource: false);
        Assert.True(g.D > Floor(g.SrcSize), $"現金 0.1＋自給の値 20／人の農民の職へ移らない（{g.D:R}）");
    }

    [Fact]
    public void G4_値は稼ぎと自給の値をそれぞれ大きさで割って0以下を0にした和で農村と町の移りも同じ値()
    {
        var b = Make();
        var f = b.R.Pops[b.Farmer]; var w = b.R.Pops[b.Worker];
        Set(f, 0.5, 20);
        AssertRel(0.5 + 20, Meritocracy.LivingIncomePerHead(f), "稼ぎ 0.5・自給の値 20");
        var (rural, urban) = PopDecision.MigrationPair(b.R);
        Assert.True(ReferenceEquals(rural, f) && urban is not null, "前提が崩れた：農村と町の組の農村が農民でない");
        AssertRel(0.5 + 20, PopDecision.MigrationValues(b.R, b.Sim.World.Coef, rural!, urban!).VRural, "農村と町の移りの農村の値");
        Set(f, -5, 20);
        AssertRel(20, Meritocracy.LivingIncomePerHead(f), "稼ぎ −5・自給の値 20");
        f.EarnedPerMonth = f.LastEarnedPerMonth = new MoneyPerMonth(double.NaN);
        AssertRel(20, Meritocracy.LivingIncomePerHead(f), "稼ぎ NaN・自給の値 20");
        Set(f, 0.5, 0); f.SubsistenceValuePerMonth = new MoneyPerMonth(-0.0);
        AssertRel(0.5, Meritocracy.LivingIncomePerHead(f), "稼ぎ 0.5・自給の値 −0");
        Set(f, 0.5, 20);
        double size = f.Size; f.Size = 0;
        Assert.Equal(0.0, Meritocracy.LivingIncomePerHead(f));
        f.Size = size;
        Assert.True(w.Size > 1, "対照：工場労働者が居る");
    }

    [Fact]
    public void G5_兵が送り手の時の民間の職は稼ぎと自給の値をそれぞれ0以下を0にして働き盛りで割る()
    {
        var b = Make();
        var f = b.R.Pops[b.Farmer]; var s = b.R.Pops[b.R.SoldierPopIndex];
        Assert.True(s.IsSoldier && s.Size > 1, "前提が崩れた：首都に兵が居ない");
        double waF = Military.WorkingAdults(f), perHead = Military.WorkingAdults(s) / s.Size;
        Assert.True(waF > 1, "前提が崩れた：農民の働き盛り");
        Set(f, 0.5, 20);
        AssertRel((0.5 * f.Size + 20 * f.Size) / waF * perHead, Meritocracy.JobIncome(f, s), "稼ぎ 0.5・自給の値 20");
        Set(f, -5, 20);
        AssertRel(20 * f.Size / waF * perHead, Meritocracy.JobIncome(f, s), "稼ぎ −5・自給の値 20");
    }

    [Fact]
    public void G6_負の稼ぎは自給の値を減らさない()
    {
        var pre = Delta((f, w) => { Set(f, -5, 0); Set(w, 25, 0); }, farmerIsSource: true);
        Assert.True(pre.D > Floor(pre.SrcSize), $"前提が崩れた：現金だけの比べで農民が移らない（{pre.D:R}）");
        var g = Delta((f, w) => { Set(f, -5, 20); Set(w, 25, 0); }, farmerIsSource: true);
        Assert.True(Math.Abs(g.D) <= 1e-9 * g.SrcSize, $"稼ぎ −5・自給の値 20／人の農民が 25／人（＜1.5×20）の職へ移った（{g.D:R}）");
    }

    [Fact]
    public void G7_量でなく自給の値を読む()
    {
        var b = Make();
        var f = b.R.Pops[b.Farmer];
        Set(f, 0.5, 20);
        double v1 = Meritocracy.LivingIncomePerHead(f);
        f.SubsistenceValuePerMonth = new MoneyPerMonth(40 * f.Size);
        double v2 = Meritocracy.LivingIncomePerHead(f);
        AssertRel(20, v2 - v1, "自給の値を 2 倍にした増え");
    }
}
