using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>出生は州の夫婦の数で決まり、子は父と母の階級へ半分ずつ入る（設計 D:/PoB_work/spare_1205/root1224_food1901.md §4・台帳 A171・形は〈AI の推奨・確認待ち〉）。
/// 夫婦の数＝2×min(兵でない 15〜49 歳の男, 同じ年齢の女)＝州で 1 回。層の取り分＝½×層の男÷州の男＋½×層の女÷州の女。
/// 盤面＝フランス（種 13）の開幕。食は試験が全員に満たして置く。期待は試験の手の数で、エンジンの出生の式を呼ばない。</summary>
public class CoupleBirthTests
{
    // 年齢の表（11 層）の手の数：11〜15 歳 0.1005 の 1/5・16〜20 歳 0.0903・21〜30 歳 0.1568・31〜40 歳 0.1273・41〜50 歳 0.1025 の 9/10
    private const double Adult = 0.1005 / 5 + 0.0903 + 0.1568 + 0.1273 + 0.9 * 0.1025;   // 0.48675
    private const int FirstBand = 3, LastBand = 7;                                       // 11〜15 歳の層から 41〜50 歳の層まで

    /// <summary>層 b のうち 15〜49 歳に入る割合。</summary>
    private static double In(int b) => b == FirstBand ? 0.2 : b == LastBand ? 0.9 : b > FirstBand && b < LastBand ? 1.0 : 0.0;

    /// <summary>層の 15〜49 歳の人数（sex 0＝男・1＝女）。</summary>
    private static double Adults(Pop p, int sex)
    {
        double s = 0;
        for (int b = 0; b < Pop.Layout.Bands; b++) s += In(b) * p.Ages[2 * b + sex];
        return p.Size * s;
    }

    private static (double Men, double Women) Adults(Region r)
    {
        double m = 0, f = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier) { m += Adults(p, 0); f += Adults(p, 1); }
        return (m, f);
    }

    private static double Couples(Region r) { var (m, f) = Adults(r); return 2 * Math.Min(m, f); }

    /// <summary>標準の年齢の表のうち、11〜50 歳の層だけ女の割合を female にする（層ごとの人数は同じ）。</summary>
    private static double[] Skewed(double female)
    {
        var a = Pop.StdAges();
        for (int b = FirstBand; b <= LastBand; b++) { double t = a[2 * b] + a[2 * b + 1]; a[2 * b + 1] = t * female; a[2 * b] = t - a[2 * b + 1]; }
        return a;
    }

    private static void Feed(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }

    /// <summary>出生の率の側を動かす物（識字・空き土地）を 0 にした盤。grow 0＝国の純増 0（いつも平常の月＝出生は粗出生そのもの）。</summary>
    private static Simulation Board(double? grow = null)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent()); var w = sim.World;
        Assert.True(w.Regions.Count >= 2, "前提：州が 2 つ以上");
        w.Coef.LandRoomFertilityWeight = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.Literacy = 0;
        if (grow is { } g) w.Coef.PopGrowthRatePerMonth = new RatePerMonth(g);
        Feed(w);
        return sim;
    }

    /// <summary>人口の段を 1 か月回し、国の出生と純増を返す。回復期（平常の死 0）かどうかを前提として確かめる。回復期の月は、層の増えがそのまま層の出生。</summary>
    private static (double Births, double Net) Month(Simulation sim, bool recover)
    {
        var w = sim.World; double b0 = w.DiagBirths, d0 = w.DiagDeaths, n0 = w.PopulationDelta, p0 = w.TotalPopulation;
        sim.DemographicStep();
        Assert.True((w.DiagDeaths - d0 <= 1e-9 * (w.DiagBirths - b0)) == recover, $"前提：回復期 {recover}（死 {w.DiagDeaths - d0:R}）");   // 回復期の死は引き算の丸めだけ
        Assert.True(Math.Abs((w.TotalPopulation - p0) - (w.PopulationDelta - n0)) <= 1e-9 * Math.Max(1, p0), "人口の台帳が閉じない");
        return (w.DiagBirths - b0, w.PopulationDelta - n0);
    }

    /// <summary>人口を 5% へ減らす＝純増が粗出生を超える回復期の盤。</summary>
    private static Simulation Recovering()
    {
        var sim = Board();
        foreach (var r in sim.World.Regions) foreach (var p in r.Pops) p.Size *= 0.05;
        sim.World.Coef.PopGrowthRatePerMonth = new RatePerMonth(0.02);
        Feed(sim.World);
        return sim;
    }

    private static void Near(double want, double got, double tol, string what)
        => Assert.True(Math.Abs(got - want) <= tol * Math.Abs(want), $"{what}：{got:R}（期待 {want:R}）");

    [Fact]
    public void 女が少ない層も多い層も大人の数が同じなら同じ数の子を持つ()
    {
        Assert.Equal(0.48675, Adult, 12);
        var sim = Recovering(); var r = sim.World.Regions[0];
        double[] female = [0.02, 0.98, 0.50];
        var three = r.Pops.Where(p => !p.IsSoldier).Take(3).ToArray();
        Assert.Equal(3, three.Length);
        foreach (var p in r.Pops) if (!p.IsSoldier) p.Ages = Pop.StdAges();
        for (int i = 0; i < 3; i++) { three[i].Ages = Skewed(female[i]); three[i].Size = 100; }
        Feed(sim.World);
        var (m, f) = Adults(r); Near(m, f, 1e-12, "前提：州の大人の男女が同数");
        Near(2 * Adults(three[0], 1) / (Adults(three[0], 0) + Adults(three[0], 1)), 0.04, 1e-9, "前提：1 つ目の層の女の割合の 2 倍");
        double state0 = r.Pops.Sum(p => p.Size);
        Month(sim, recover: true);
        var born = three.Select(p => p.Size - 100).ToArray(); double state = r.Pops.Sum(p => p.Size) - state0;
        Assert.True(born[2] > 1e-6, $"前提：子が生まれた（{born[2]:R}）");
        Assert.True(Math.Abs(born[0] / born[2] - 1) < 1e-9 && Math.Abs(born[1] / born[2] - 1) < 1e-9, $"大人の数が同じ 3 つの層の出生が違う：女 2% {born[0]:R}・98% {born[1]:R}・50% {born[2]:R}");
        Near(state * 100 * Adult / (m + f), born[2], 1e-9, "層の出生＝州の出生×層の大人÷州の大人");
    }

    [Fact]
    public void 偏った年齢の月があっても年齢が戻れば出生は戻る()
    {
        // 1 か月目だけ 1 つの州の層の年齢を偏らせ、2 か月目の前に、初めから標準だった盤と全く同じ構成と人数へ戻す＝2 か月目の国の出生と層の人数が一致する（過去の構成を覚えない）
        var never = Board(0.0); var once = Board(0.0);
        foreach (var s in new[] { never, once }) foreach (var r in s.World.Regions) foreach (var p in r.Pops) if (!p.IsSoldier) p.Ages = Pop.StdAges();
        foreach (var p in once.World.Regions[0].Pops) if (!p.IsSoldier) p.Ages = Skewed(0.10);
        double a1 = Month(never, recover: false).Births, b1 = Month(once, recover: false).Births;
        for (int i = 0; i < never.World.Regions.Count; i++)
            for (int j = 0; j < never.World.Regions[i].Pops.Count; j++)
            {
                Pop src = never.World.Regions[i].Pops[j], dst = once.World.Regions[i].Pops[j];
                dst.Size = src.Size; dst.Ages = (double[])src.Ages.Clone();
            }
        Feed(never.World); Feed(once.World);
        double a = Month(never, recover: false).Births, b = Month(once, recover: false).Births;
        Near(a, b, 1e-12, "年齢を戻した月の国の出生");
        for (int i = 0; i < never.World.Regions.Count; i++)
            for (int j = 0; j < never.World.Regions[i].Pops.Count; j++)
                Assert.True(Math.Abs(never.World.Regions[i].Pops[j].Size - once.World.Regions[i].Pops[j].Size) <= 1e-12 * Math.Max(1, never.World.Regions[i].Pops[j].Size), $"州 {i} の層 {j} の人数が過去の構成で変わった");
        Assert.True(b1 < 0.99 * a1, $"対照：偏った月の出生は少ない（{b1:R}／{a1:R}）");
    }

    /// <summary>州 0 のほかを空にし、州 0 の兵でない層を標準の年齢にした盤（国の出生＝州の出生・純増 0）。兵は男だけの年齢のまま置く。</summary>
    private static Simulation OneState()
    {
        var sim = Board(0.0); var w = sim.World;
        for (int i = 1; i < w.Regions.Count; i++) foreach (var p in w.Regions[i].Pops) p.Size = 0;
        foreach (var p in w.Regions[0].Pops) if (!p.IsSoldier) p.Ages = Pop.StdAges();
        Feed(w);
        return sim;
    }

    [Fact]
    public void 大人の男の三割を兵へ取ると州の出生が三割下がる()
    {
        var home = OneState(); var war = OneState(); var r = war.World.Regions[0];
        var soldier = r.Pops[r.SoldierPopIndex]; double pop0 = war.World.TotalPopulation;
        Assert.True(soldier.IsSoldier, "前提：兵の層が在る");
        int bands = Pop.Layout.Bands; var men = new double[2 * bands]; double moved = 0;
        for (int k = 0; k < men.Length; k++) men[k] = soldier.Size * soldier.Ages[k];
        foreach (var p in r.Pops)
        {
            if (p.IsSoldier || p.Size <= 0) continue;
            var n = new double[2 * bands]; double left = 0;
            for (int k = 0; k < n.Length; k++) n[k] = p.Size * p.Ages[k];
            for (int b = FirstBand; b <= LastBand; b++) { double go = 0.3 * n[2 * b]; n[2 * b] -= go; men[2 * b] += go; moved += go; }
            foreach (var x in n) left += x;
            for (int k = 0; k < n.Length; k++) n[k] /= left;
            p.Size = left; p.Ages = n;
        }
        soldier.Size += moved; for (int k = 0; k < men.Length; k++) men[k] /= soldier.Size;
        soldier.Ages = men; Feed(war.World);
        Assert.True(moved > 1, "前提：男が動いた"); Near(pop0, war.World.TotalPopulation, 1e-12, "前提：人口は同じ");
        double a = Month(home, recover: false).Births, b2 = Month(war, recover: false).Births;
        Near(0.7, b2 / a, 1e-9, "兵へ取った後の出生の比");
    }

    [Fact]
    public void 層の出生の和は州の出生で州の和は国の出生()
    {
        var sim = Recovering(); var w = sim.World;   // 開幕の年齢のまま＝女の割合が層ごとに違う
        foreach (var p in w.Regions[1].Pops) if (!p.IsSoldier && p.ClassId == PopClass.Peasant) p.Ages = Skewed(0.30);   // 州 1 だけ農民の女が少ない＝州の夫婦の割合が人口の割合と違う
        Assert.True(Math.Abs(Couples(w.Regions[1]) / w.Regions[1].SumPopulation() / (Couples(w.Regions[0]) / w.Regions[0].SumPopulation()) - 1) > 0.05, "前提：1 人あたりの夫婦の数が州で違う");
        double all = w.Regions.Sum(Couples); Assert.True(all > 0, "前提：夫婦が居る");
        var want = new Dictionary<Pop, double>(); var state = new Dictionary<Region, double>(); var size = new Dictionary<Pop, double>();
        foreach (var r in w.Regions)
        {
            var (m, f) = Adults(r); state[r] = Couples(r) / all;
            foreach (var p in r.Pops) { size[p] = p.Size; want[p] = p.IsSoldier || !(m > 0 && f > 0) ? 0 : state[r] * (0.5 * Adults(p, 0) / m + 0.5 * Adults(p, 1) / f); }
        }
        var (births, net) = Month(sim, recover: true);
        Near(net, births, 1e-9, "回復期の国の出生＝純増"); double nation = 0;
        foreach (var r in w.Regions)
        {
            double sum = r.Pops.Sum(p => p.Size - size[p]); nation += sum;
            Assert.True(Math.Abs(sum - births * state[r]) <= 1e-9 * births, $"{r.Name} の出生 {sum:R} が夫婦の数の割合 {births * state[r]:R} と違う");
            foreach (var p in r.Pops) Assert.True(Math.Abs((p.Size - size[p]) - births * want[p]) <= 1e-9 * births, $"{r.Name} の {p.ClassName} の出生 {p.Size - size[p]:R} が手の式 {births * want[p]:R} と違う");
        }
        Near(births, nation, 1e-9, "州の出生の和");
    }

    [Fact]
    public void 標準の年齢で字も空き土地も無い州の粗出生は千人に三十五()
    {
        var sim = OneState(); var r = sim.World.Regions[0];
        foreach (var p in r.Pops) if (p.IsSoldier) p.Size = 0;
        Feed(sim.World);
        double pop = r.Pops.Sum(p => p.Size); Assert.True(pop > 1, "前提：人が居る");
        Near(0.035, 12 * Month(sim, recover: false).Births / pop, 1e-9, "粗出生（年）");
    }

    /// <summary>夫婦は州の中だけで出来る。夫婦が 1 組も居ない国は、人口が増える側の月（grow 0.02）でも誰も増えず、人口の台帳も増えない。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.02)]
    public void 男だけの州と女だけの州の間に夫婦は出来ない(double grow)
    {
        var sim = Board(grow); var w = sim.World;
        for (int i = 0; i < w.Regions.Count; i++)
            foreach (var p in w.Regions[i].Pops) { if (i > 1) p.Size = 0; else if (!p.IsSoldier) p.Ages = Skewed(i); p.Size *= 0.05; }   // 州 0 は大人が男だけ・州 1 は女だけ
        Feed(w);
        Assert.True(Adults(w.Regions[0]).Men > 1 && Adults(w.Regions[0]).Women == 0 && Adults(w.Regions[1]).Women > 1 && Adults(w.Regions[1]).Men == 0, "前提：大人の性が州ごとに分かれている");
        double b0 = w.DiagBirths, p0 = w.TotalPopulation, n0 = w.PopulationDelta;
        sim.DemographicStep();
        Assert.Equal(0.0, w.DiagBirths - b0);
        Assert.True(w.TotalPopulation <= p0, $"夫婦が居ないのに人口が増えた（{p0:R}→{w.TotalPopulation:R}）");
        Assert.True(Math.Abs((w.TotalPopulation - p0) - (w.PopulationDelta - n0)) <= 1e-9 * p0, "人口の台帳が閉じない");
        foreach (var r in w.Regions) foreach (var p in r.Pops) Assert.True(double.IsFinite(p.Size) && p.Size >= 0, $"{r.Name} の {p.ClassName} の人数 {p.Size}");
    }
}
