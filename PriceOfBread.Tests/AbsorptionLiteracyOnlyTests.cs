using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2228) 線 c344li：報道の法と教育の法が投資の望みに掛かる倍率（旧の報道の表 1.0・0.75・0.5、教育の法の表 0・0.1・1.0・1.2、教師の取り分の水路）と、
/// 平均の識字の写しだった国の値（旧 World のエリート水準）を消した番人。事前登録 measurements/m2228_20261223_prereg_li.txt の G1〜G4・突然変異 measurements/m2228_20261223_mutants.txt。
/// 民間の建設の望みは線 fx/invest で、外国の資本の率は線 fx/investsignal で、どちらも工場の儲けから決まるようになった＝識字の吸収（識字÷0.5 の倍）は読み手が無くなり関数ごと消した。
/// 識字は技師の数・賃金・作った量を通って儲けに出る。残す性質＝先月の儲けが同じなら、法も識字も、望みと外国の率を直には動かさない。
/// 盤：識字の伸びを止め（WarmupFrozen）、法を替えるたびに GrowLiteracy を 1 回呼ぶ＝法を識字の段で書き写す形へ戻しても捕まる。
/// </summary>
[Collection("Instruments")]
public class AbsorptionLiteracyOnlyTests
{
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
    private static double[] Desired(double literacy, CensorshipLaw press, EducationLaw edu, bool teaching)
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
                foreach (var p in rs[i].Producers) if (FactoryEquipment.Eligible(p)) p.LastRevenue = p.LastCost + 5;   // 先月の儲け（望みはここから決まる）
                double before = Instruments.U4Of(rs[i])?.Desired ?? 0.0;
                EconomyStep.Run(rs[i], w.Coef, 1.0, w.Bank, w);
                res[i] = Instruments.U4Of(rs[i])!.Desired - before;
                Assert.True(res[i] > 0 && double.IsFinite(res[i]), $"前提が崩れた：{rs[i].Name} の建設の望みが立たない（{res[i]:R}）");
            }
            return res;
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    private static MultiNationSim Two(NationConfig a, NationConfig b) => new([a, b], 1789, _ => new NullAgent()) { DiplomacyFrozen = true };

    /// <summary>フランスの工場の手取りの率（CapitalMarket.Step が説明の台帳へ書く 1 つ目の項）。先月の儲けは手で置く。</summary>
    private static double Room(double literacy, CensorshipLaw press, EducationLaw edu, bool teaching)
    {
        var sim = Two(NationConfig.Britain(), NationConfig.France()); var w = sim.Nations[1].World;
        Set(w, literacy, press, edu, teaching);
        foreach (var r in w.Regions) foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) p.LastRevenue = p.LastCost + 5;
        w.Explain = new ExplainLedger();
        CapitalMarket.Step(sim.Nations, w.Coef);
        double v = w.Explain.Get("CapitalReturn")[0].Delta;
        Assert.True(v > 0 && double.IsFinite(v), $"前提が崩れた：工場の手取りの率が立たない（{v:R}）");
        return v;
    }

    // ---- G1 法は効かない ------------------------------------------------------------------------------------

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

    // 双子の 2 国の流れ（法と識字だけの違いでは流れず、儲けの違いで流れる）は FactorySignalTests へ移した。

    // ---- G2・G3 識字は直には効かない ------------------------------------------------------------------------

    /// <summary>民間の建設の望みは工場の儲けから決まる＝識字を直には読まない（識字は技師の数・賃金・作った量を通って儲けに出る）。旧の規則は識字の倍を掛けていた。</summary>
    [Fact]
    public void G2G3_州の建設の望みは先月の儲けが同じなら識字で動かない()
    {
        double[] At(double lit) => Desired(lit, CensorshipLaw.StatePressOnly, EducationLaw.Religious, true);
        double[] d0 = At(0.0), d1 = At(0.1), d2 = At(0.25);
        for (int i = 0; i < d0.Length; i++) { Assert.Equal(d0[i], d1[i], 9); Assert.Equal(d0[i], d2[i], 9); }
    }

    /// <summary>外国の資本の率も同じ：識字を直には読まない（旧の規則は 0.5＋0.5×識字÷0.5 の倍を掛けていた＝儲けにすでに出ている物を二重に数えていた）。</summary>
    [Fact]
    public void G2G3_外国の資本の率は先月の儲けが同じなら識字で動かない()
    {
        double At(double lit) => Room(lit, CensorshipLaw.StatePressOnly, EducationLaw.Religious, true);
        double r0 = At(0.0); Assert.Equal(r0, At(0.1), 12); Assert.Equal(r0, At(0.25), 12);
    }
}
