using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>
/// (2228) 線 c344li：報道の法と教育の法が投資の望みに掛かる倍率（旧の報道の表 1.0・0.75・0.5、教育の法の表 0・0.1・1.0・1.2、教師の取り分の水路）と、
/// 平均の識字の写しだった国の値（旧 World のエリート水準）を消した番人。事前登録 measurements/m2228_20261223_prereg_li.txt の G1〜G4・突然変異 measurements/m2228_20261223_mutants.txt。
/// 期待は手の数：吸収＝識字÷0.5、投資の倍＝0.5＋0.5×吸収（識字 0・0.1・0.25 → 吸収 0・0.2・0.5 → 倍 0.5・0.6・0.75）。
/// 盤：識字の伸びを止め（WarmupFrozen）、法を替えるたびに GrowLiteracy を 1 回呼ぶ＝法を識字の段で書き写す形へ戻しても捕まる。
/// </summary>
[Collection("Instruments")]
public class AbsorptionLiteracyOnlyTests
{
    private readonly ITestOutputHelper _out;
    public AbsorptionLiteracyOnlyTests(ITestOutputHelper o) { _out = o; }

    private static readonly CensorshipLaw[] Press = [CensorshipLaw.StatePressOnly, CensorshipLaw.Censorship, CensorshipLaw.FreePress];
    private static readonly EducationLaw[] Edu = [EducationLaw.None, EducationLaw.Religious, EducationLaw.Public, EducationLaw.Compulsory];
    private static IEnumerable<(CensorshipLaw P, EducationLaw E)> Laws() => from p in Press from e in Edu select (p, e);

    /// <summary>層の識字と法を置き、教育の作り手の産出を 0 か（教師 30・ほか 70）に置いて、識字を止めたまま識字の段を 1 回通す。</summary>
    private static void Set(World w, double literacy, CensorshipLaw press, EducationLaw edu, bool teaching)
    {
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Pops) p.Literacy = literacy;
            foreach (var p in r.Producers)
                if (p.GoodId == Catalog.EducationId) { p.LastInputFill = 1.0; p.Output = !teaching ? 0 : p.LaborPopIndex >= 0 && p.LaborPopIndex == r.TeacherPopIndex ? 30 : 70; }
        }
        if (teaching)
        {
            var made = w.Regions.SelectMany(r => r.Producers.Where(p => p.GoodId == Catalog.EducationId).Select(p => (T: p.LaborPopIndex >= 0 && p.LaborPopIndex == r.TeacherPopIndex, p.Output))).ToList();
            Assert.True(made.Any(x => x.T) && made.Any(x => !x.T), "前提が崩れた：教師と教師でない作り手の両方が居ない");
        }
        w.Censorship = press; w.EducationLaw = edu;
        w.WarmupFrozen = true;
        TechEducation.GrowLiteracy(w, w.Coef);
        w.WarmupFrozen = false;
        foreach (var r in w.Regions) foreach (var p in r.Pops) Assert.Equal(literacy, p.Literacy);   // 前提：識字は動いていない
    }

    private static World France() => new Simulation(NationConfig.France().ToScenario(2228), new NullAgent()).World;

    /// <summary>州ごとの民間の建設の望み（値段×束・計器 consf_s の積み）。盤は毎回作り直す＝前の呼びの跡を持ち込まない。</summary>
    private static double[] Desired(double literacy, CensorshipLaw press, EducationLaw edu, bool teaching, double? passed = null)
    {
        var w = France(); Set(w, literacy, press, edu, teaching);
        var rs = w.Regions.Where(r => r.CapitalEnabled && r.InvestorPopIndex >= 0).Take(3).ToList();
        Assert.Equal(3, rs.Count);
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_absorb_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("consf_s");
            var res = new double[rs.Count];
            for (int i = 0; i < rs.Count; i++)
            {
                double before = Instruments.U4Of(rs[i])?.Desired ?? 0.0;
                EconomyStep.Run(rs[i], w.Coef, 1.0, w.Bank, w, avgLiteracy: passed);
                res[i] = Instruments.U4Of(rs[i])!.Desired - before;
                Assert.True(res[i] > 0 && double.IsFinite(res[i]), $"前提が崩れた：{rs[i].Name} の建設の望みが立たない（{res[i]:R}）");
            }
            return res;
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    private static MultiNationSim Two(NationConfig a, NationConfig b) => new([a, b], 1789, _ => new NullAgent()) { DiplomacyFrozen = true };

    /// <summary>フランスの外国資本の余地（CapitalMarket.Step が説明の台帳へ書く〈設備の収益の持ち分〉＝余地×吸収の倍×信用の門）。</summary>
    private static double Room(double literacy, CensorshipLaw press, EducationLaw edu, bool teaching)
    {
        var sim = Two(NationConfig.Britain(), NationConfig.France()); var w = sim.Nations[1].World;
        Set(w, literacy, press, edu, teaching);
        w.Explain = new ExplainLedger();
        CapitalMarket.Step(sim.Nations, w.Coef);
        double v = w.Explain.Get("CapitalReturn")[0].Delta;
        Assert.True(v > 0 && double.IsFinite(v), $"前提が崩れた：外国資本の余地が立たない（{v:R}）");
        return v;
    }

    // ---- G1 法は効かない ------------------------------------------------------------------------------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void G1_吸収は報道と教育の法のどの段でも同じ(bool teaching)
    {
        var w = France();
        foreach (var (p, e) in Laws())
        {
            Set(w, 0.25, p, e, teaching);
            Assert.Equal(0.5, TechEducation.AbsorptionOf(w, w.Coef), 12);   // 手の数 0.25÷0.5
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void G1_州の建設の望みは報道と教育の法のどの段でも全ビット同じ(bool teaching)
    {
        double[]? first = null;
        foreach (var (p, e) in Laws())
        {
            var d = Desired(0.25, p, e, teaching);
            first ??= d;
            Assert.True(first.SequenceEqual(d), $"報道 {p}・教育 {e} で望みが動いた（{string.Join(" ", first)} → {string.Join(" ", d)}）");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void G1_外国資本の余地は報道と教育の法のどの段でも全ビット同じ(bool teaching)
    {
        double? first = null;
        foreach (var (p, e) in Laws())
        {
            double v = Room(0.25, p, e, teaching);
            first ??= v;
            Assert.True(first.Value == v, $"報道 {p}・教育 {e} で余地が動いた（{first:R} → {v:R}）");
        }
    }

    /// <summary>双子の 2 国。法だけが違えば新しい外資は流れず、識字だけが違えば識字の高い国へ流れる（同じ盤の両側）。</summary>
    [Fact]
    public void G1_双子の国は法だけの違いでは外資が流れず識字の違いでは流れる()
    {
        foreach (bool byLiteracy in new[] { false, true })
        {
            var sim = Two(NationConfig.Britain(), NationConfig.Britain()); var a = sim.Nations[0].World; var b = sim.Nations[1].World;
            Set(a, 0.25, CensorshipLaw.FreePress, EducationLaw.Public, true);
            Set(b, byLiteracy ? 0.1 : 0.25, byLiteracy ? CensorshipLaw.FreePress : CensorshipLaw.StatePressOnly, byLiteracy ? EducationLaw.Public : EducationLaw.Religious, true);
            foreach (var w in new[] { a, b }) { w.ForeignIntPaidThisQuarter = 0; w.ForeignCapitalIn = default; w.CapitalAbroad = default; }
            CapitalMarket.Step(sim.Nations, a.Coef);
            _out.WriteLine($"識字の差 {byLiteracy}：流入 {a.ForeignCapitalIn.Value:G6}・{b.ForeignCapitalIn.Value:G6}／流出 {a.CapitalAbroad.Value:G6}・{b.CapitalAbroad.Value:G6}");
            Assert.Equal(0.0, b.ForeignCapitalIn.Value); Assert.Equal(0.0, a.CapitalAbroad.Value);
            if (byLiteracy) { Assert.True(a.ForeignCapitalIn.Value > 0 && b.CapitalAbroad.Value > 0, "識字の高い国へ外資が流れない"); }
            else { Assert.Equal(0.0, a.ForeignCapitalIn.Value); Assert.Equal(0.0, b.CapitalAbroad.Value); }
        }
    }

    // ---- G2・G3 識字は効き、0 から戻る ----------------------------------------------------------------------

    [Fact]
    public void G2G3_吸収は識字に比例し識字0で0_識字が立てば戻る()
    {
        var w = France();
        foreach (var (lit, want) in new[] { (0.1, 0.2), (0.25, 0.5), (0.0, 0.0), (0.25, 0.5), (0.5, 1.0), (0.8, 1.0) })
        {
            Set(w, lit, CensorshipLaw.StatePressOnly, EducationLaw.Religious, false);
            Assert.Equal(want, TechEducation.AbsorptionOf(w, w.Coef), 12);
        }
    }

    [Fact]
    public void G2G3_州の建設の望みは識字の倍だけ増え識字0でも半分で残る()
    {
        double[] At(double lit) => Desired(lit, CensorshipLaw.StatePressOnly, EducationLaw.Religious, true);
        double[] d0 = At(0.0), d1 = At(0.1), d2 = At(0.25);
        for (int i = 0; i < d0.Length; i++)
        {
            Assert.Equal(0.75 / 0.6, d2[i] / d1[i], 9);   // 識字 0.1→0.25 で 1.25 倍
            Assert.Equal(0.75 / 0.5, d2[i] / d0[i], 9);   // 識字 0→0.25 で 1.5 倍
        }
    }

    [Fact]
    public void G2G3_外国資本の余地は識字の倍だけ増え識字0でも半分で残る()
    {
        double At(double lit) => Room(lit, CensorshipLaw.StatePressOnly, EducationLaw.Religious, true);
        double r0 = At(0.0), r1 = At(0.1), r2 = At(0.25);
        Assert.Equal(0.75 / 0.6, r2 / r1, 9);
        Assert.Equal(0.75 / 0.5, r2 / r0, 9);
    }

    // ---- G4 道の配線 ----------------------------------------------------------------------------------------

    [Fact]
    public void G4_渡した平均の識字で州の望みが決まる()
    {
        var own = Desired(0.1, CensorshipLaw.StatePressOnly, EducationLaw.Religious, true);
        var given = Desired(0.1, CensorshipLaw.StatePressOnly, EducationLaw.Religious, true, passed: 0.25);
        for (int i = 0; i < own.Length; i++) Assert.Equal(0.75 / 0.6, given[i] / own[i], 9);
    }

    /// <summary>Simulation が自分で回した四半期で、全ての州の計器の吸収の因子が 0.75（識字 0.25・報道は国営だけ）。</summary>
    [Fact]
    public void G4_月の締めは国の平均の識字を州の投資へ渡す()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_absorbq_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("cons_s");
        try
        {
            var sim = Two(NationConfig.Britain(), NationConfig.France());
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Pops) p.Literacy = 0.25;
            foreach (var n in sim.Nations) { n.World.Censorship = CensorshipLaw.StatePressOnly; n.World.Policy.Censorship = CensorshipLaw.StatePressOnly; }   // 目標も置く＝四半期の頭の法の段が元へ 1 段戻さない
            try { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, 0); } finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "cons_s1789.tsv"));
            var h = lines[0].Split('\t'); int iA = Array.IndexOf(h, "absorbFactorMean"), iN = Array.IndexOf(h, "termMonthsCount");
            Assert.True(iA >= 0 && iN >= 0, "前提が崩れた：計器の列が無い");
            var f = lines.Skip(1).Select(l => l.Split('\t')).Where(c => double.Parse(c[iN], System.Globalization.CultureInfo.InvariantCulture) > 0)
                .Select(c => double.Parse(c[iA], System.Globalization.CultureInfo.InvariantCulture)).ToList();
            Assert.True(f.Count >= 4, $"前提が崩れた：投資を判定した州が {f.Count}");
            _out.WriteLine($"州 {f.Count}・吸収の因子 {f.Min():G6}〜{f.Max():G6}");
            Assert.All(f, x => Assert.InRange(x, 0.745, 0.755));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
