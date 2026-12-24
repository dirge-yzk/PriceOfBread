using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>鉱脈の挙動の試験：初めの量は、開いた月の人数や規模でなく、財の数×作り手の生産性で決まる（B12）。
/// 盤面＝英を 1 四半期温め、空の国際社会を置き（StepMineralDeposits の門を開ける）、州の生産者を手で置いた鉱物の生産者に替える。
/// 期待は試験の中の数から直接書く（エンジンの DepositInitial を通さない）。財の数と式の試験は DepositLaborMonthsTests。</summary>
public class MineralDepositTests
{
    private const double Normal = 8.4, Rich = 56.0;   // 生産性：印の無い州の鉱山（3.0×7×0.4）と金の産地（2.0×7×4.0）
    private static readonly int[] Endless = [Catalog.LimestoneId, Catalog.SilicaSandId, Catalog.ClayId];   // どこにでも在る鉱物＝尽きない

    private static Simulation Sim()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        sim.World.WarmupFrozen = false;
        sim.World.Diplomacy = new Diplomacy();
        return sim;
    }

    private static Producer P(int good, double productivity) => new() { GoodId = good, Productivity = productivity, Scale = 1.0 };

    /// <summary>州の生産者を手で置いた物だけに替える（1 四半期の盤は国際社会が無い＝まだ何も掘っていない）。</summary>
    private static Region Put(Region r, params Producer[] ps) { r.Producers = [.. ps]; return r; }

    private static void Step(Simulation sim) =>
        typeof(Simulation).GetMethod("StepMineralDeposits", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    /// <summary>その月の目標と作った量を置いて 1 か月掘る。</summary>
    private static void Dig(Simulation sim, params (Producer P, double Made)[] rows)
    {
        foreach (var (p, made) in rows) { p.DesiredOutput = made; p.Capacity = 2 * made; p.Output = made; p.LastInputFill = 1; }
        Step(sim);
    }

    /// <summary>品位が初めて 1 を切る月（毎月 made ずつ掘る）。</summary>
    private static int KneeMonth(Simulation sim, Region r, Producer p, double made, int limit)
    {
        for (int m = 1; m <= limit; m++) { Dig(sim, (p, made)); if (r.MineralGrade(p, sim.World.Coef) < 1.0) return m; }
        return -1;
    }

    [Theory]
    [InlineData(1.0, 10.0)]    // 立ち上がりの規模 0.1 の油井と、初めから 1 の油井
    [InlineData(10.0, 100.0)]  // 掘る人が 10 倍の州
    public void 掘り始めの大きさが違っても_同じだけ掘れば品位は同じ(double firstA, double firstB)
    {
        var sim = Sim(); var c = sim.World.Coef;
        var a = P(Catalog.CrudeOilId, Normal); var b = P(Catalog.CrudeOilId, Normal);
        var ra = Put(sim.World.Regions[0], a); var rb = Put(sim.World.Regions[1], b);
        Dig(sim, (a, firstA), (b, firstB));
        Dig(sim, (a, firstB), (b, firstA));   // 2 か月で掘った量をそろえる
        int below = 0;
        for (int m = 1; m <= 100; m++)
        {
            double made = m <= 50 ? 50 * firstA : 8000;   // 初めは小さく、後は膝を越えるまで大きく
            Dig(sim, (a, made), (b, made));
            double ga = r(ra, a), gb = r(rb, b);
            Assert.True(ga == gb, $"{m} か月目：掘り始めが小さい方の品位 {ga}・大きい方 {gb}");
            if (ga < 1.0) below++;
        }
        Assert.True(below >= 5, $"前提：膝を越えた月が少ない（{below}）");
        double r(Region rr, Producer p) => rr.MineralGrade(p, c);
    }

    [Fact]
    public void 小さく開いた油井が育った後に20年掘っても品位は1()
    {
        var sim = Sim();
        var p = P(Catalog.CrudeOilId, Normal);
        var r = Put(sim.World.Regions[0], p);
        Dig(sim, (p, 0.5));   // 開いた月＝規模 0.1 の細い産出
        for (int m = 1; m <= 240; m++)
        {
            Dig(sim, (p, 60 * Normal));   // 6 万人が掘る
            double g = r.MineralGrade(p, sim.World.Coef);
            Assert.True(g == 1.0, $"{m} か月目の品位 {g}");
        }
    }

    [Fact]
    public void 開いた大鉱床の量は開く前の5倍で_掘った累計は動かない()
    {
        var sim = Sim(); var w = sim.World; var c = w.Coef;
        Assert.Equal(5.0, c.GoldRushEndowment);
        int row = Array.FindIndex(Catalog.Sites, s => s.Kind == Catalog.SiteKind.Deposit && s.Good == Catalog.GoldOreId);
        Assert.True(row >= 0, "前提：金の鉱床の行が表に無い");
        var plain = P(Catalog.GoldOreId, Rich); var opened = P(Catalog.GoldOreId, Rich);
        opened.SiteRow = row; opened.SiteFound = false;
        var r0 = Put(w.Regions[0], plain); var r1 = Put(w.Regions[1], opened);
        Discovery.OpenSite(w, r1, opened, c);
        Assert.True(opened.SiteFound);
        // 量＝5000×56＝280,000。月に 1 万ずつ掘ると 14 か月で半分＝15 か月目に 1 を切る。5 倍なら 71 か月目
        Assert.Equal(15, KneeMonth(sim, r0, plain, 10_000, 400));
        Assert.Equal(71, KneeMonth(sim, r1, opened, 10_000, 400));
    }

    [Fact]
    public void 掘った量で品位が落ち_掘り続けると床で止まる()
    {
        var sim = Sim(); var c = sim.World.Coef;
        var p = P(Catalog.CopperOreId, Normal);   // 量＝50,000×8.4＝420,000
        var r = Put(sim.World.Regions[0], p);
        Dig(sim, (p, 210_000)); Assert.Equal(1.0, r.MineralGrade(p, c));                       // 残り半分＝膝の上
        Dig(sim, (p, 105_000)); Assert.Equal(0.15 + 0.85 * 0.5, r.MineralGrade(p, c), 12);    // 残り 4 分の 1
        Dig(sim, (p, 105_000)); Assert.Equal(0.15, r.MineralGrade(p, c), 12);                  // 残り 0
        Dig(sim, (p, 420_000)); Assert.Equal(0.15, r.MineralGrade(p, c), 12);                  // 量を超えて掘っても床
    }

    [Fact]
    public void 石炭を掘っても金の品位の道は金だけの州と同じ()
    {
        var sim = Sim(); var c = sim.World.Coef;
        var a = P(Catalog.GoldOreId, Rich); var coal = P(Catalog.CoalId, Normal); var b = P(Catalog.GoldOreId, Rich);
        var ra = Put(sim.World.Regions[0], coal, a); var rb = Put(sim.World.Regions[1], b);
        int below = 0;
        for (int m = 1; m <= 60; m++)
        {
            Dig(sim, (coal, 1000.0 * m), (a, 200.0 * m), (b, 200.0 * m));
            Assert.Equal(rb.MineralGrade(b, c), ra.MineralGrade(a, c));
            if (rb.MineralGrade(b, c) < 1.0) below++;
        }
        Assert.True(below >= 5, $"前提：金が膝を越えた月が少ない（{below}）");
    }

    [Fact]
    public void 石灰石と珪砂と粘土はいくら掘っても品位が1()
    {
        var sim = Sim();
        Producer[] ps = [.. Endless.Select(g => P(g, Normal))];
        var r = Put(sim.World.Regions[0], ps);
        for (int m = 1; m <= 24; m++)
        {
            Dig(sim, [.. ps.Select(p => (p, 1e9))]);
            foreach (var p in ps) Assert.True(r.MineralGrade(p, sim.World.Coef) == 1.0, $"{Catalog.Goods[p.GoodId].Name} の品位（{m} か月目）");
        }
    }

    [Fact]
    public void 硫黄の産地でない州は生産性0で_品位は1のまま有限()
    {
        var sim = Sim();
        var p = P(Catalog.SulfurId, 0.0);
        var r = Put(sim.World.Regions[0], p);
        Dig(sim, (p, 0)); Assert.Equal(1.0, r.MineralGrade(p, sim.World.Coef));
        Dig(sim, (p, 5)); Assert.Equal(1.0, r.MineralGrade(p, sim.World.Coef));   // 生産性 0 なら産出は出ないが、出ても 0 で割らない
    }

    /// <summary>経済の 1 四半期を通した能力：掘り尽くした盤と、掘っていない同じ盤を比べる。</summary>
    [Theory]
    [InlineData(Catalog.LimestoneId, true)]
    [InlineData(Catalog.SilicaSandId, true)]
    [InlineData(Catalog.ClayId, true)]
    [InlineData(Catalog.CopperOreId, false)]
    public void 掘り尽くした後の能力は尽きない財では同じで銅では落ちる(int good, bool endless)
    {
        double Capacity(bool mined)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            sim.Run(1);
            var w = sim.World;
            var r = w.Regions.First(x => x.Producers.Any(q => q.GoodId == good && q.MadeOutput > 0));
            var p = r.Producers.First(q => q.GoodId == good && q.MadeOutput > 0);
            if (mined)
            {
                var (dip, frozen, made, des) = (w.Diplomacy, w.WarmupFrozen, p.Output, p.DesiredOutput);
                w.Diplomacy = new Diplomacy(); w.WarmupFrozen = false;   // 掘り減りの段の門を開ける
                p.DesiredOutput = 1.0;
                p.Output = 3 * 50_000 * p.Productivity / p.LastInputFill;   // 銅の鉱脈の量の 3 倍
                Step(sim);
                p.Output = made; p.DesiredOutput = des; w.Diplomacy = dip; w.WarmupFrozen = frozen;
            }
            sim.Run(1);
            return p.Capacity;
        }
        double fresh = Capacity(false), after = Capacity(true);
        Assert.True(fresh > 0, "前提：能力が 0");
        if (endless) Assert.Equal(BitConverter.DoubleToInt64Bits(fresh), BitConverter.DoubleToInt64Bits(after));
        else Assert.True(after < 0.5 * fresh, $"対照が効かない：銅の能力 {after}・掘る前 {fresh}");
    }
}
