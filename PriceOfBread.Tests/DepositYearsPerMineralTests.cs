using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1778) c231dp 鉱物の埋蔵の年数（GoodDef.DepositYears）と鉱物ごとの鉱脈の単体の機構の試験。
/// 盤面＝英を 1 四半期温め、空の国際社会を置き（StepMineralDeposits の門を開ける）、州の生産者を手で置いた鉱物の生産者に替える。
/// 期待は試験の中の定数（石炭 8000 年・鉄鉱石 10000 年・金 100 年・膝と床は係数）と 12 から直接書く（エンジンの関数を通さない）。
/// 事前登録 measurements/m1778_20261210_prereg_dp.txt §4（T1〜T6・突然変異 μ1〜μ5）。</summary>
public class DepositYearsPerMineralTests
{
    private const double YCoal = 8000.0, YIron = 10000.0, YGold = 100.0;
    private static readonly int[] Endless = [Catalog.LimestoneId, Catalog.SilicaSandId, Catalog.ClayId];   // どこにでも在る鉱物＝尽きない（年数 0）

    private static Simulation Sim()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        sim.World.WarmupFrozen = false;
        sim.World.Diplomacy = new Diplomacy();
        return sim;
    }

    private static Producer P(int good, double des, double output) => new() { GoodId = good, DesiredOutput = des, Output = output, Capacity = 2 * des, Scale = 1.0 };

    /// <summary>州の生産者を手で置いた物に替え、鉱脈を白紙に戻す。</summary>
    private static Region Put(Region r, params Producer[] ps)
    {
        r.Producers = [.. ps];
        r.MineralDepositInitial = null; r.MineralDeposit = null;
        return r;
    }

    private static void Step(Simulation sim) =>
        typeof(Simulation).GetMethod("StepMineralDeposits", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    private static double Ini(Region r, int g) => r.MineralDepositInitial![Region.MineralSlot(g)];
    private static double Dep(Region r, int g) => r.MineralDeposit![Region.MineralSlot(g)];

    [Fact]
    public void T1_初めの量は鉱物ごとに目標の年率にその財の年数を掛けた量()
    {
        Assert.Equal(YCoal, Catalog.Goods[Catalog.CoalId].DepositYears);
        Assert.Equal(YIron, Catalog.Goods[Catalog.IronOreId].DepositYears);
        Assert.Equal(YGold, Catalog.Goods[Catalog.GoldOreId].DepositYears);
        var sim = Sim();
        var r = Put(sim.World.Regions[0], P(Catalog.CoalId, 30, 10), P(Catalog.IronOreId, 7, 2), P(Catalog.GoldOreId, 3, 1), P(Catalog.CoalId, 5, 4));
        Step(sim);
        double wc = 12.0 * (30 + 5) * YCoal, wi = 12.0 * 7 * YIron, wg = 12.0 * 3 * YGold;
        Assert.True(Math.Abs(Ini(r, Catalog.CoalId) - wc) <= 1e-12 * wc, $"石炭の初めの量 {Ini(r, Catalog.CoalId)}・期待 {wc}");
        Assert.True(Math.Abs(Ini(r, Catalog.IronOreId) - wi) <= 1e-12 * wi, $"鉄鉱石の初めの量 {Ini(r, Catalog.IronOreId)}・期待 {wi}");
        Assert.True(Math.Abs(Ini(r, Catalog.GoldOreId) - wg) <= 1e-12 * wg, $"金の初めの量 {Ini(r, Catalog.GoldOreId)}・期待 {wg}");
        Assert.True(Math.Abs(Dep(r, Catalog.CoalId) - (wc - 14)) <= 1e-12 * wc, "石炭の残り＝初めの量−その月の石炭の産出（2 本の和）");
        Assert.True(Math.Abs(Dep(r, Catalog.GoldOreId) - (wg - 1)) <= 1e-12 * wg, "金の残り＝初めの量−その月の金の産出");
    }

    [Fact]
    public void T2_品位が膝に届く月は財の年数に比例して延びる()
    {
        var sim = Sim();
        var c = sim.World.Coef;
        double knee = c.DepositGradeKnee.Value;
        Assert.Equal(0.5, knee);
        var r = Put(sim.World.Regions[0], P(Catalog.GoldOreId, 2, 6), P(Catalog.CoalId, 2, 6));   // どちらも目標の 3 倍を掘る
        // 金：膝に届く月＝(1−膝)×12×年数×目標÷月の産出＝0.5×12×100×2÷6＝200 か月目まで品位 1・201 か月目に 1 未満
        int kneeGold = -1;
        for (int m = 1; m <= 201; m++)
        {
            Step(sim);
            if (kneeGold < 0 && r.MineralGrade(Catalog.GoldOreId, c) < 1.0) kneeGold = m;
            Assert.Equal(1.0, r.MineralGrade(Catalog.CoalId, c));
        }
        Assert.Equal(201, kneeGold);
        // 石炭：同じ月数で残りの割合＝1−201×6÷(12×8000×2)（手の式）＝膝に届く月は 0.5×12×8000×2÷6＝16000 か月＝金の 80 倍
        double fracCoal = Dep(r, Catalog.CoalId) / Ini(r, Catalog.CoalId);
        double want = 1.0 - 201 * 6.0 / (12.0 * YCoal * 2);
        Assert.True(Math.Abs(fracCoal - want) <= 1e-9, $"石炭の残りの割合 {fracCoal}・期待 {want}");
        double kneeMonthsCoal = (1 - knee) / ((1 - fracCoal) / 201);
        Assert.True(Math.Abs(kneeMonthsCoal / 200.0 - YCoal / YGold) <= 0.01 * YCoal / YGold, $"石炭の膝の月 {kneeMonthsCoal}・金の 200 か月の {YCoal / YGold} 倍の期待");
    }

    /// <summary>旧の式（州の 1 本・年数 100）を試験の中に写した物。</summary>
    private sealed class OldDeposit
    {
        public double Init = -1.0, Dep = -1.0, Grade = 1.0;
        public void Step(IReadOnlyList<Producer> ps, Coefficients c)
        {
            double outSum = 0, desSum = 0;
            foreach (var p in ps) if (Catalog.IsMineral(p.GoodId)) { outSum += p.Output; if (p.DesiredOutput > 0) desSum += p.DesiredOutput; }
            if (!(outSum > 0)) return;
            if (Init <= 0) { Init = desSum * 12 * 100.0; Dep = Init; }
            Dep = Math.Max(0, Dep - outSum);
            double frac = Init > 1e-9 ? Dep / Init : 1.0;
            double knee = Math.Clamp(c.DepositGradeKnee.Value, 1e-6, 1.0);
            double grade = frac >= knee ? 1.0 : c.DepositGradeFloor + (1.0 - c.DepositGradeFloor) * Math.Max(0, frac) / knee;
            if (!(grade >= c.DepositGradeFloor && grade <= 1.0)) grade = 1.0;
            Grade = grade;
        }
    }

    [Fact]
    public void T3_金だけの州の品位の道は旧の式と全ての月でビット一致()
    {
        var sim = Sim();
        var c = sim.World.Coef;
        var g1 = P(Catalog.GoldOreId, 1.5, 0.3); var g2 = P(Catalog.GoldOreId, 0.7, 0.2);
        var r = Put(sim.World.Regions[0], g1, g2);
        var old = new OldDeposit();
        int below = 0;
        for (int m = 1; m <= 48; m++)
        {
            g1.Output = 1.5 * (5 + 0.5 * m); g2.Output = 0.7 * (5 + 0.5 * m);   // 掘る量を月ごとに増やして膝を越える
            Step(sim); old.Step(r.Producers, c);
            Assert.Equal(old.Grade, r.MineralGrade(Catalog.GoldOreId, c));
            Assert.Equal(old.Dep, Dep(r, Catalog.GoldOreId));
            if (old.Grade < 1.0) below++;
        }
        Assert.True(below >= 5, $"前提：膝を越えた月が少ない（{below}）＝品位の式を通っていない");
    }

    [Fact]
    public void T4_大鉱床を開いても鉱脈は動かず開いた後の最初の産出の月にその財の年数で捕らえる()
    {
        // 事前登録 §11（腕の前の反証役の中 1 への答え）：開く前の産地は門 0＝産出 0＝その鉱物の席は捕らえていない。
        var sim = Sim();
        var w = sim.World; var c = w.Coef;
        var gold = P(Catalog.GoldOreId, 4, 0);   // 開く前＝産出 0
        var coal = P(Catalog.CoalId, 9, 9);
        var r = Put(w.Regions[0], gold, coal);
        int row = Array.FindIndex(Catalog.Sites, s => s.Kind == Catalog.SiteKind.Deposit && s.Good == Catalog.GoldOreId);
        Assert.True(row >= 0, "前提：金の鉱床の行が表に無い");
        gold.SiteRow = row; gold.SiteFound = false;
        Step(sim);
        Assert.Equal(0.0, Ini(r, Catalog.GoldOreId));   // 産出 0 の金はまだ捕らえない
        double coalIni = 12.0 * 9 * YCoal;
        Assert.True(Math.Abs(Ini(r, Catalog.CoalId) - coalIni) <= 1e-12 * coalIni, "前提：石炭を捕らえていない");
        var iniBefore = (double[])r.MineralDepositInitial!.Clone(); var depBefore = (double[])r.MineralDeposit!.Clone();
        Discovery.OpenSite(w, r, gold, c);
        Assert.True(gold.SiteFound);
        for (int k = 0; k < iniBefore.Length; k++)
        {
            Assert.Equal(iniBefore[k], r.MineralDepositInitial![k]);
            Assert.Equal(depBefore[k], r.MineralDeposit![k]);
        }
        // 開いた後の月：富鉱を掛けた目標（ここでは手で 20）の年率×金の年数で捕らえる・石炭は掘った分だけ減る
        gold.DesiredOutput = 20; gold.Output = 5;
        Step(sim);
        double wg = 12.0 * 20 * YGold;
        Assert.True(Math.Abs(Ini(r, Catalog.GoldOreId) - wg) <= 1e-12 * wg, $"金の初めの量 {Ini(r, Catalog.GoldOreId)}・期待 {wg}");
        Assert.True(Math.Abs(Dep(r, Catalog.GoldOreId) - (wg - 5)) <= 1e-12 * wg, "金の残り＝初めの量−その月の産出");
        Assert.True(Math.Abs(Dep(r, Catalog.CoalId) - (coalIni - 18)) <= 1e-12 * coalIni, "石炭は掘った分だけ減る（2 か月×9）");
    }

    [Fact]
    public void T5_鉱物の年数は尽きない3財が0で残りは有限で正で鉱物でない財は0()
    {
        int n = 0;
        foreach (var g in Catalog.Goods)
        {
            if (Endless.Contains(g.Id)) { n++; Assert.True(Catalog.IsMineral(g.Id) && g.DepositYears == 0.0, $"尽きない {g.Name} の年数 {g.DepositYears}"); }
            else if (Catalog.IsMineral(g.Id)) { n++; Assert.True(double.IsFinite(g.DepositYears) && g.DepositYears > 0, $"{g.Name} の年数 {g.DepositYears}"); }
            else Assert.True(g.DepositYears == 0.0, $"鉱物でない {g.Name} の年数 {g.DepositYears}");
        }
        Assert.Equal(12, n);   // fx/tin 錫鉱を消して 13→12・(1873) c258dg 14→13＝クロムを消した
        Assert.Equal(12, Region.MineralSlotCount);
        Assert.Equal(YCoal, Catalog.Goods[Catalog.CoalId].DepositYears);
        Assert.Equal(YIron, Catalog.Goods[Catalog.IronOreId].DepositYears);
        Assert.Equal(YGold, Catalog.Goods[Catalog.GoldOreId].DepositYears);
        Assert.Equal(100.0, Catalog.Goods[Catalog.SilverId].DepositYears);
    }

    [Fact]
    public void T6_石炭を掘っても金の品位の道は金だけの州と同じ()
    {
        var sim = Sim();
        var a1 = P(Catalog.GoldOreId, 2, 0); var coal = P(Catalog.CoalId, 50, 0);
        var b1 = P(Catalog.GoldOreId, 2, 0);
        var ra = Put(sim.World.Regions[0], coal, a1);
        var rb = Put(sim.World.Regions[1], b1);
        int below = 0;
        for (int m = 1; m <= 60; m++)
        {
            a1.Output = b1.Output = 2 * (4 + 0.5 * m); coal.Output = 50 * (8 + m);   // 石炭は大きく掘る
            Step(sim);
            Assert.Equal(rb.MineralGrade(Catalog.GoldOreId, sim.World.Coef), ra.MineralGrade(Catalog.GoldOreId, sim.World.Coef));
            if (rb.MineralGrade(Catalog.GoldOreId, sim.World.Coef) < 1.0) below++;
        }
        Assert.True(below >= 5, $"前提：金が膝を越えた月が少ない（{below}）");
    }

    [Fact]
    public void T7_石灰石と珪砂と粘土は100年分より多く掘っても品位が1のままで銅は床まで落ちる()
    {
        var sim = Sim();
        var c = sim.World.Coef;
        int[] goods = [.. Endless, Catalog.CopperOreId];
        var r = Put(sim.World.Regions[0], [.. goods.Select(g => P(g, 2, 6))]);   // 目標の 100 年分＝12×100×2＝2400＝月 6 で 400 か月
        for (int m = 1; m <= 410; m++)
        {
            Step(sim);
            foreach (int g in Endless) Assert.True(r.MineralGrade(g, c) == 1.0, $"{Catalog.Goods[g].Name} の品位 {r.MineralGrade(g, c)}（{m} か月目）");
        }
        Assert.Equal(c.DepositGradeFloor, r.MineralGrade(Catalog.CopperOreId, c));   // 対照：年数を持つ鉱物は今までどおり尽きる
    }

    /// <summary>経済の 1 四半期を通した能力：100 年分の 3 倍を掘った盤と、掘っていない同じ盤を比べる。</summary>
    [Theory]
    [InlineData(Catalog.LimestoneId, true)]
    [InlineData(Catalog.SilicaSandId, true)]
    [InlineData(Catalog.ClayId, true)]
    [InlineData(Catalog.CopperOreId, false)]
    public void T8_100年分より多く掘った後の能力は尽きない財では同じで銅では落ちる(int good, bool endless)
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
                p.DesiredOutput = 1.0;                                 // この月の目標 1＝年数 100 なら初めの量 1200
                p.Output = 3 * 12.0 * 100.0 / p.LastInputFill;         // 作った量 3600＝その 3 倍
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
