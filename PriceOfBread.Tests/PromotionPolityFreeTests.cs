using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2263) c351lc：昇格の流れと職探しの門は、政体の名も、出し手の民族の割合も読まない（台帳 A150・名簿 194・197・198・206）。
/// 昇格（1 か月）＝(1−0.97^(1÷3))×A×V÷(A＋V)：A＝字の読める工場労働者×(1−1÷x)・V＝x×席−今の人数・席＝今の人数＋空いている席・x＝稼ぎの比。学費は全員が払えたと置く（市場は LearningFeeTests）。期待の値は手の数で書き、エンジンの関数を呼ばない。
/// 盤面＝英の全ての州を 8 四半期回し、識字・就学・稼ぎ・失業・空いている席を手で置く。事前登録 measurements/m2263_20261225_prereg_lc.txt。</summary>
public class PromotionPolityFreeTests
{
    private const double Lit = 0.6, EliteFill = 0.8, OwnFill = 0.5, Rate = 0.03, JobRate = 0.10, U = 0.5;

    private static Simulation Britain()
    {
        var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 41, EducationLaw = EducationLaw.Public, Coef = new Coefficients() }, new NullAgent());
        sim.Run(8);
        sim.World.EducationLaw = EducationLaw.Public; sim.World.Policy.EducationLaw = EducationLaw.Public;
        Assert.True(sim.World.EthnicEnabled, "前提：民族の割合が働く世界でない");
        return sim;
    }

    private static void Quiet(Coefficients c)
    {
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0); c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0); c.MiddleExitRatePerQuarter = new RatePerQuarter(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
    }

    /// <summary>識字・就学・失業を手で置き、稼ぎは工場労働者と職人が 1 人 1・指した専門職が pay・ほかは <paramref name="rest"/>。<paramref name="rest"/> が正なら職人とほかの中流はその額（1.5＝点＝出入り無し）。</summary>
    private static void Place(World w, Func<Region, int[]> paid, double pay, double lit = Lit, double rest = 0)
    {
        foreach (var r in w.Regions)
        {
            int[] idx = paid(r);
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                double e = i == r.MeritFromIndex || i == r.ArtisanPopIndex && rest == 0 ? 1.0 : idx.Contains(i) ? pay : rest;
                p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(e * p.Size); p.SubsistenceValuePerMonth = new MoneyPerMonth(0);
                p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0);
                p.EducationFill = p.IsModernElite ? EliteFill : OwnFill; p.Literacy = lit;
            }
        }
    }

    private static double[] Sizes(World w) => w.Regions.SelectMany(r => r.Pops).Select(p => p.Size).ToArray();
    private static int[] Four(Region r) => [r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex];
    private static double Four(World w) => w.Regions.Sum(r => Four(r).Sum(i => r.Pops[i].Size));

    private static void Same(double[] a, double[] b, string what)
    {
        Assert.Equal(a.Length, b.Length);
        for (int i = 0; i < a.Length; i++)
            Assert.True(BitConverter.DoubleToInt64Bits(a[i]) == BitConverter.DoubleToInt64Bits(b[i]), $"{what}：{i} 番目の層の人数が違う（{a[i]:R} と {b[i]:R}）");
    }

    // ---- G1 政体の名を替えても、社会移動の後の全ての層の人数が同じ

    [Theory]
    [InlineData(true)]    // 手で置いた盤（専門職 4 層の稼ぎが労働者の 3 倍・職人の半分が失業）
    [InlineData(false)]   // 8 四半期回したままの盤・既定の率
    public void G1_政体を替えても社会移動の後の全ての層の人数がビットで同じ(bool placed)
    {
        double[]? first = null;
        foreach (Polity polity in Enum.GetValues<Polity>())
        {
            var w = Britain().World;
            if (placed)
            {
                Place(w, Four, 3.0);
                foreach (var r in w.Regions) { var a = r.Pops[r.ArtisanPopIndex]; a.UnemploymentRate = new Share(U); a.UnemploymentEma = new Share(U); }
            }
            w.Polity = polity;
            double before = Four(w);
            SocialBoards.Quarter(w);
            Assert.Equal(polity, w.Polity);
            if (placed) Assert.True(Four(w) > before + 1.0, $"前提：専門職が増えない（{before:R}→{Four(w):R}）");
            var s = Sizes(w);
            if (first is null) first = s; else Same(first, s, $"{polity}");
        }
    }

    // ---- G2 昇格：出し手の民族の割合だけを替えても同じ

    [Fact]
    public void G2_昇格の出し手の中核の民族の割合だけを替えても人数がビットで同じ()
    {
        double[]? first = null;
        foreach (double core in new[] { 1.0, 0.5, 0.0 })
        {
            var w = Britain().World; Quiet(w.Coef); w.Coef.MiddleExitRatePerQuarter = new RatePerQuarter(Rate);
            Place(w, Four, 3.0);
            foreach (var r in w.Regions) r.Pops[r.MeritFromIndex].CoreEthnicShare = new Share(core);
            double before = Four(w);
            SocialBoards.Quarter(w);
            Assert.True(Four(w) > before + 1.0, "前提：昇格が無い");
            var s = Sizes(w);
            if (first is null) first = s; else Same(first, s, $"中核の割合 {core}");
        }
    }

    // ---- G3 職探しの門：民族の割合も政体も読まず、手の式どおり

    /// <summary>医者の半分が失業し（専門職どうしだけが横へ移れる）、稼ぎの良い中流の職は 1 つだけの盤。返り値＝（人数, 行き先へ入った数と手の式の組）。</summary>
    private static (double[] Sizes, List<(double Got, double Hand)> In) JobSearch(Func<Region, int> target, double open, double core, Polity polity)
    {
        var w = Britain().World; Quiet(w.Coef); w.Coef.JobSearchRatePerQuarter = new RatePerQuarter(JobRate);
        Place(w, r => [target(r)], 10.0);
        w.Polity = polity;
        var exp = new List<(Pop T, double Before, double Hand)>();
        foreach (var r in w.Regions)
        {
            var a = r.Pops[r.DoctorPopIndex]; a.UnemploymentRate = new Share(U); a.UnemploymentEma = new Share(U); a.CoreEthnicShare = new Share(core);
            var t = r.Pops[target(r)]; SocialBoards.Open(r, target(r), open);
            if (a.Size > 1e-2 && t.Size > 1e-3) exp.Add((t, t.Size, Math.Min(open, JobRate * U * a.Size * Lit)));   // 率×失業×人数×識字、空いている席まで（売れ残り 0・行き先は 1 つ）
        }
        SocialBoards.Quarter(w);
        return (Sizes(w), exp.Select(x => (x.T.Size - x.Before, x.Hand)).ToList());
    }

    [Theory]
    [InlineData(true, 1e6)]
    [InlineData(false, 1e6)]
    [InlineData(false, 1e-4)]   // 空いている席が 0.1 人＝席の数まで
    public void G3_職探しの門は民族の割合も政体も読まず手の式どおり(bool teacher, double open)
    {
        int Target(Region r) => teacher ? r.TeacherPopIndex : r.BureaucratPopIndex;
        double[]? first = null;
        foreach (var (core, polity) in new[] { (1.0, Polity.Absolutist), (0.5, Polity.Absolutist), (0.0, Polity.Absolutist), (0.0, Polity.ProletarianDictatorship) })
        {
            var (s, inflow) = JobSearch(Target, open, core, polity);
            Assert.True(inflow.Count > 0 && inflow.Sum(x => x.Hand) > (open > 1 ? 0.1 : 1e-5), $"前提：職探しの州が無い（{inflow.Count}）");
            foreach (var (got, hand) in inflow) Assert.True(Math.Abs(got / hand - 1) < (open > 1 ? 1e-9 : 1e-6), $"中核 {core}・{polity}：入り {got:R}・手の式 {hand:R}");
            if (first is null) first = s; else Same(first, s, $"中核 {core}・{polity}");
        }
    }

    // ---- G4 昇格の流れは手の式どおり（残した因子は働く）

    private static List<(double Got, double Hand)> Promotion(Func<Region, int> target, double pay, double lit)
    {
        const double Open = 2;
        Assert.Equal(Rate, new Coefficients().MiddleExitRatePerQuarter.Value);   // 既定の率は置き直していない
        var w = Britain().World; Quiet(w.Coef); w.Coef.MiddleExitRatePerQuarter = new RatePerQuarter(Rate);
        Place(w, r => [target(r)], pay, lit, rest: 1.5);
        foreach (var r in w.Regions) { r.Pops[r.MeritFromIndex].CoreEthnicShare = new Share(1.0); r.Pops[r.ArtisanPopIndex].Literacy = 0; if (r.MerchantPop is { } mt) mt.Literacy = 0; }   // 出し手は工場労働者だけに
        var exp = new List<(Pop T, double Before, double Hand)>();
        foreach (var r in w.Regions)
        {
            var from = r.Pops[r.MeritFromIndex]; var t = r.Pops[target(r)];
            foreach (int i in Four(r)) SocialBoards.Open(r, i, i == target(r) ? Open : 0);
            double x = pay / 1.5, A = lit * from.Size * (1 - 1 / x), V = x * (t.Size + Open) - t.Size;
            if (from.Size > 1 && t.Size > 1e-3) exp.Add((t, t.Size, x > 1 ? (1 - Math.Pow(0.97, 1.0 / 3)) * A * V / (A + V) : -0.03 * (1 - x) * t.Size));
        }
        Assert.True(exp.Count > 0, "前提：昇格の州が無い");
        SocialBoards.Quarter(w);
        return exp.Select(x => (x.T.Size - x.Before, x.Hand)).ToList();
    }

    [Theory]
    [InlineData(2.25, 0.6)]    // 稼ぎの比 2.25÷1.5＝1.5
    [InlineData(2.25, 0.3)]    // 字の読める工場労働者が半分
    [InlineData(3.0, 0.6)]     // 比 2
    [InlineData(9.0, 0.6)]     // 比 6（頭打ちは無い）
    [InlineData(1.5, 0.6)]     // 比がちょうど 1 → 0
    [InlineData(1.2, 0.6)]     // 比が 1 を割る → 同じ率の出
    public void G4_昇格の流れは手の式どおりで稼ぎの比が1以下なら入らない(double pay, double lit)
    {
        foreach (var (got, hand) in Promotion(r => r.MeritToIndex, pay, lit))
            Assert.True(hand == 0 ? Math.Abs(got) < 1e-12 : Math.Abs(got / hand - 1) < 1e-8, $"入り {got:R}・手の式 {hand:R}");
    }

    [Theory]
    [InlineData("教師")]
    [InlineData("官僚")]
    [InlineData("医者")]
    public void G4b_ほかの専門職の昇格も同じ手の式どおり(string who)
    {
        foreach (var (got, hand) in Promotion(r => who == "教師" ? r.TeacherPopIndex : who == "官僚" ? r.BureaucratPopIndex : r.DoctorPopIndex, 2.25, Lit))
            Assert.True(Math.Abs(got / hand - 1) < 1e-8, $"{who} の入り {got:R}・手の式 {hand:R}");
    }

    // ---- 見張り（着手前の木でも緑）：人口とお金は移るだけ

    [Fact]
    public void 見張り_昇格と職探しの後も人口と純資産の和が同じ()
    {
        var w = Britain().World;
        Place(w, Four, 9.0, 0.95);
        foreach (var r in w.Regions) { var a = r.Pops[r.ArtisanPopIndex]; a.UnemploymentRate = new Share(U); a.UnemploymentEma = new Share(U); }
        double k0 = Sizes(w).Sum(), s0 = w.Regions.SelectMany(r => r.Pops).Sum(p => (p.Savings - p.Debt).Value), four = Four(w);
        SocialBoards.Quarter(w);
        double k1 = Sizes(w).Sum(), s1 = w.Regions.SelectMany(r => r.Pops).Sum(p => (p.Savings - p.Debt).Value);
        Assert.True(Four(w) > four, "前提：昇格が無い");
        Assert.True(Math.Abs(k1 / k0 - 1) < 1e-12 && Math.Abs(s1 / s0 - 1) < 1e-12, $"人口 {k0:R}→{k1:R}・純資産 {s0:R}→{s1:R}");
        Assert.All(w.Regions.SelectMany(r => r.Pops), p => Assert.True(p.Size >= 0 && double.IsFinite(p.Size)));
    }
}
