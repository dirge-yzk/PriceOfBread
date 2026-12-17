using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1984) 線 c285m2 闘争度の線 2（上書き 27 (c)・台帳 A103・作者 12-16「権力の喪失と飢えの 2 つだけ」）の機構の番人。事前登録 measurements/m1984_20261217_prereg_m2.txt。
/// L1＝喪失の項は州の外国の分 Rule[2] に比例する。L2＝徴兵の項は戦時だけ立ち、兵が庶民に戻ると消える。L3＝意識と識字が高く声の無い層でも目標＝喪失＋飢え（法の隔たりを読まない）。
/// L4＝割譲・屈服・通貨改革・植民地・徴兵の引き・特権の 6 か所が闘争度を直に足さない（SimCore の走査）。L5＝移りの押しは州の不満度を読み、闘争度を読まない。
/// 期待値はテストの側で組む（係数のリテラル 0.5・4.0 と、州の兵と庶民の人数を自分で数える）。
/// </summary>
[Collection("Instruments")]
public class MilitancyLossFamineTests
{
    /// <summary>仏 1789＋英（外交のある盤面）。中核 1（少数派の項 0）・食は満ちて平常どおり（飢えの項 0）・州の外国の分 0・意識の速さ 0・闘争度の速さ 1（闘争度＝目標）。</summary>
    private static (MultiNationSim Sim, World W) Board()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        var w = sim.Nations[0].World; var c = w.Coef;
        c.ConsciousnessSpeed = 0; c.MilitancySpeed = FractionPerQuarter.FromQuarter(1.0);
        foreach (var r in w.Regions)
        {
            if (r.Rule.Length == 4) r.Rule[2] = 0;
            foreach (var p in r.Pops) { p.Militancy = 0; p.CoreEthnicShare = new Share(1.0); p.FoodNeed = 1.0; p.FoodMet = 1.0; p.FoodRef = 1.0; }
        }
        sim.Diplomacy.Wars.Clear();
        return (sim, w);
    }

    private static void Calm(World w) { foreach (var p in w.AllPops()) p.Militancy = 0; }

    [Fact]
    public void L1_喪失の項は州の外国の分に比例する()
    {
        Assert.Equal(0.5, new Coefficients().ForeignRuleLossWeight);   // 手計算のリテラルの前提
        var (_, a) = Board(); var (_, b) = Board();
        foreach (var r in a.Regions) if (r.Rule.Length == 4) r.Rule[2] = 0.1;
        foreach (var r in b.Regions) if (r.Rule.Length == 4) r.Rule[2] = 0.3;
        Assert.False(a.AtWarNow); Assert.False(b.AtWarNow);
        Politics.Step(a, a.Coef); Politics.Step(b, b.Coef);
        var pa = a.AllPops().ToList(); var pb = b.AllPops().ToList();
        Assert.Equal(pa.Count, pb.Count);
        int n = 0;
        for (int i = 0; i < pa.Count; i++)
        {
            if (pa[i].Size <= 1e-9) continue;
            Assert.Equal(0.5 * 0.1, pa[i].MilLoss, 12);
            Assert.Equal(0.5 * 0.3, pb[i].MilLoss, 12);
            Assert.Equal(3.0 * pa[i].MilLoss, pb[i].MilLoss, 12);
            Assert.Equal(pb[i].MilLoss, pb[i].Militancy, 12);   // 闘争度＝目標＝喪失（飢え 0）
            n++;
        }
        Assert.True(n > 50, $"対照：見た POP {n}");
    }

    [Fact]
    public void L2_徴兵の項は戦時だけ立ち兵が庶民に戻ると消える()
    {
        Assert.Equal(4.0, new Coefficients().ConscriptLossWeight);
        var (sim, w) = Board();
        var foe = sim.Nations[1].World.SelfPower!;
        // 盤面：兵の層の人数をテストの側で置く（州ごとに庶民の 5%）
        foreach (var r in w.Regions)
        {
            double com = 0; foreach (var p in r.Pops) if (p.IsCommoner) com += p.Size;
            foreach (var p in r.Pops) if (p.IsSoldier) p.Size = 0.05 * com;
        }
        double Share(Region r) { double s = 0, k = 0; foreach (var p in r.Pops) { if (p.IsSoldier) s += p.Size; else if (!p.Closed) k += p.Size; } return s + k > 0 ? s / (s + k) : 0; }
        bool Mass(Pop p) => !p.Closed && !p.IsSoldier && !p.IsModernElite;

        // 平時：0
        Politics.Step(w, w.Coef);
        foreach (var p in w.AllPops()) Assert.Equal(0.0, p.MilLoss);
        // 戦時：大衆の層だけ 4×州の兵÷(兵＋庶民)
        Calm(w);
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = foe, Score = 0.0 });
        Assert.True(w.AtWarNow);
        var expect = new List<double>();
        foreach (var r in w.Regions) { double sh = Share(r); foreach (var p in r.Pops) expect.Add(Mass(p) ? 4.0 * sh : 0.0); }
        Politics.Step(w, w.Coef);
        int i = 0, mass = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                Assert.Equal(expect[i++], p.MilLoss, 12);
                if (Mass(p) && p.MilLoss > 0.1) mass++;
            }
        Assert.True(mass > 20, $"対照：徴兵の項が立った大衆の POP {mass}");
        // 復員：兵が庶民へ戻る（戦時のまま）＝0
        Calm(w);
        foreach (var r in w.Regions)
        {
            Pop? back = null; foreach (var p in r.Pops) if (Mass(p)) { back = p; break; }
            foreach (var p in r.Pops) if (p.IsSoldier && back is not null) { back.Size += p.Size; p.Size = 0; }
        }
        Politics.Step(w, w.Coef);
        foreach (var p in w.AllPops()) Assert.Equal(0.0, p.MilLoss);
    }

    [Fact]
    public void L3_意識が高く声の無い層でも闘争度の目標は喪失と飢えだけ()
    {
        var (_, w) = Board();
        w.Polity = Polity.Absolutist;
        foreach (var p in w.AllPops()) { p.Consciousness = 0.95; p.Literacy = 0.95; }   // 旧の規則なら法の隔たりの項が立つ盤面（意識×識字×(1−声)×距離）
        Assert.False(w.AtWarNow);
        Politics.Step(w, w.Coef);
        int n = 0;
        foreach (var p in w.AllPops())
        {
            if (p.Size <= 1e-9) continue;
            Assert.Equal(0.0, p.MilLoss);
            Assert.Equal(0.0, p.MilFamine);
            Assert.Equal(0.0, p.Militancy);   // 目標＝Clamp01(喪失＋飢え)＝0・速さ 1
            n++;
        }
        Assert.True(n > 50, $"対照：見た POP {n}");
    }

    [Fact]
    public void L4_六か所は闘争度を直に足さない_SimCoreの走査()
    {
        // 走査：POP の闘争度へ〈今の値＋何か〉を書く形（= Math.Min(1, x.Militancy + …)・+=）は SimCore に無い。
        //   許すのは層の混ぜ（Model.cs の重みの平均）と植民地の物 Colony.Militancy（上書き 27 (c) の外＝A093 の後）だけ。
        var rx = new Regex(@"(\w+)\.Militancy\s*(\+=|=\s*(System\.)?Math\.Min\(\s*1(\.0)?\s*,\s*\1\.Militancy\s*\+)", RegexOptions.Compiled);
        string dir = Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        var hits = new List<string>(); int files = 0;
        foreach (var f in Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories))
        {
            if (f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
            files++;
            int ln = 0;
            foreach (var line in File.ReadLines(f))
            {
                ln++;
                int cmt = line.IndexOf("//", StringComparison.Ordinal);
                string code = cmt >= 0 ? line[..cmt] : line;
                if (rx.IsMatch(code)) hits.Add($"{Path.GetFileName(f)}:{ln}");
            }
        }
        Assert.True(files > 50, $"前提：SimCore の .cs を見つけた（{files}）");
        Assert.True(hits.Count == 0, "闘争度を直に足す行：" + string.Join("・", hits));
        // 対照：走査の模様が旧の 6 か所の形に当たる（空振りでない）
        Assert.Matches(rx, "foreach (var p in cede.Pops) p.Militancy = Math.Min(1, p.Militancy + c.CededColonyMilitancy);");
        Assert.Matches(rx, "pop.Militancy = Math.Min(1, pop.Militancy + homePressure);");
        Assert.Matches(rx, "p.Militancy = System.Math.Min(1.0, p.Militancy + anger);");
        Assert.Matches(rx, "a.Militancy = Math.Min(1, a.Militancy + c.ConscriptGrievanceRate * (da / sa));");
        Assert.DoesNotMatch(rx, "col.Militancy = Math.Min(1.0, Math.Max(col.Militancy, x));");
    }

    [Fact]
    public void L5_移りの押しは不満度を読み闘争度を読まない()
    {
        var (_, w) = Board(); var c = w.Coef;
        var r = w.Regions.First(x => x.SumPopulation() >= 1.0);
        foreach (var p in r.Pops) p.LivingRef = p.NeedFill;   // 不満度 0（暮らしの落ち込み 0）
        foreach (var p in r.Pops) p.Militancy = 0;
        double calm = Territory.Opportunity(r, c);
        foreach (var p in r.Pops) p.Militancy = 0.9;          // 闘争度が高く不満度 0
        Assert.Equal(calm, Territory.Opportunity(r, c));      // 押さない（ビット一致）
        foreach (var p in r.Pops) p.LivingRef = p.NeedFill + 0.3;   // 不満度 0.8×0.3＝0.24
        Assert.Equal(0.24, Politics.AvgRegionDiscontent(r, c), 9);
        double pushed = Territory.Opportunity(r, c);
        Assert.True(pushed < calm, $"不満度があるのに押さない（{pushed} ≧ {calm}）");
        Assert.True(calm > 0, "前提：機会が 0 の州（比べが空振り）");
    }
}
