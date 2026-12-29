using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2213) c341sb：聖職者と教師の学校を並べ、どの教育の法でも両方が教える（台帳 A148）。旧＝州の教育の作り手は 1 行で、法が毎月 担い手・生産性・教材を差し替えた。
/// 期待の値は手の数（教師 5.0・費用 0.4・書籍 0.05／聖職者 2.0・費用 0.4×5÷2＝1.0・紙 0.05）。事前登録 measurements/m2213_20261223_prereg_sb.txt の [3]。
/// </summary>
public class SchoolBothTeachTests
{
    private const string Church = "教会の学校";
    private static readonly EducationLaw[] Laws = [EducationLaw.None, EducationLaw.Religious, EducationLaw.Public, EducationLaw.Compulsory];

    private static Simulation Nation(string name, EducationLaw law, ulong seed = 7)
    {
        var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName(name), Seed = seed, EducationLaw = law, Coef = new Coefficients() }, new NullAgent());
        SetLaw(sim.World, law);
        return sim;
    }
    private static void SetLaw(World w, EducationLaw law) { w.EducationLaw = law; w.Policy.EducationLaw = law; }
    private static void Month(Simulation sim) { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }
    private static Producer Teachers(Region r) => r.Producers.Single(p => p.GoodId == Catalog.EducationId && p.LaborPopIndex == r.TeacherPopIndex);
    private static Producer Clergy(Region r) => r.Producers.Single(p => p.GoodId == Catalog.EducationId && p.LaborPopIndex == r.ClergyPopIndex);

    private static void TwoRows(Region r, string where)
    {
        var edu = r.Producers.Where(p => p.GoodId == Catalog.EducationId).ToList();
        Assert.True(edu.Count == 2, $"{where} {r.Name}：教育の行が {edu.Count} 件");
        Assert.True(edu.Count(p => p.LaborPopIndex == r.TeacherPopIndex) == 1 && edu.Count(p => p.LaborPopIndex == r.ClergyPopIndex) == 1, $"{where} {r.Name}：教師と聖職者が 1 行ずつでない");
        var t = Teachers(r); var c = Clergy(r);
        Assert.Equal(7, r.Pops[t.LaborPopIndex].ClassId); Assert.Equal(6, r.Pops[c.LaborPopIndex].ClassId);
        Assert.Equal(t.LaborPopIndex, t.OwnerPopIndex); Assert.Equal(c.LaborPopIndex, c.OwnerPopIndex);
        Assert.Equal("", t.RecipeName); Assert.Equal(Church, c.RecipeName);
        Assert.Equal((Catalog.BookId, 0.05), (Assert.Single(t.Inputs).GoodId, t.Inputs[0].QtyPerOutput));
        Assert.Equal((Catalog.PaperId, 0.05), (Assert.Single(c.Inputs).GoodId, c.Inputs[0].QtyPerOutput));
        Assert.Equal(5.0, t.Productivity); Assert.Equal(2.0, c.Productivity);
    }

    // ---- (ア) どの法でも、州を作る 3 か所の全ての州に 2 行

    [Fact]
    public void ア_教育の法のどの段でも全ての州に教師と聖職者の2行がある()
    {
        foreach (var law in Laws)
        {
            var sim = Nation("フランス", law);
            Assert.True(sim.World.Regions.Count > 3, "前提：州が少ない");
            foreach (var r in sim.World.Regions) TwoRows(r, $"{law} 開幕");
            Month(sim);
            Assert.Equal(law, sim.World.EducationLaw);   // 前提：法が動いていない
            foreach (var r in sim.World.Regions) TwoRows(r, $"{law} 1 か月の後");
        }
        var small = new Simulation(new Scenario { Kind = ScenarioKind.France, Seed = 7, Coef = new Coefficients() }, new NullAgent());
        foreach (var r in small.World.Regions) TwoRows(r, "試験の仏");
    }

    [Fact]
    public void ア_昇格した植民地の州にも2行があり人のいない聖職者は教育を作らない()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83, coef: new Coefficients()) { DiplomacyFrozen = true };
        var colonies = sim.Nations.SelectMany(n => n.World.Regions).Where(r => r.SoldierPopIndex == 12).ToList();   // 昇格した植民地の州は兵士が 12
        Assert.True(colonies.Count > 5, $"前提：昇格した州が {colonies.Count}");
        foreach (var r in sim.Nations.SelectMany(n => n.World.Regions)) TwoRows(r, "2 か国");
        foreach (var r in colonies) { Assert.Equal(0.0, r.Pops[r.ClergyPopIndex].Size); Assert.Equal(0.0, Clergy(r).Output); }
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        foreach (var r in colonies.Where(r => r.Pops[r.ClergyPopIndex].Size == 0)) Assert.Equal(0.0, Clergy(r).MadeOutput);
    }

    // ---- (イ) 1 人の手間が同じ

    [Fact]
    public void イ_二つの行の1人あたりの費用は同じで40四半期回しても値が変わらない()
    {
        var sim = Nation("フランス", EducationLaw.Religious);
        void Check(double perHead, double clergyCost, double tp, double cp)
        {
            foreach (var r in sim.World.Regions)
            {
                var t = Teachers(r); var c = Clergy(r);
                Assert.Equal((tp, cp), (t.Productivity, c.Productivity));
                Assert.Equal(0.4, t.MarginalCost); Assert.Equal(clergyCost, c.MarginalCost);
                Assert.Equal(perHead, t.MarginalCost * t.Productivity, 12); Assert.Equal(perHead, c.MarginalCost * c.Productivity, 12);
            }
        }
        Check(2.0, 1.0, 5.0, 2.0);
        for (int q = 0; q < 40; q++) { sim.Run(1); if (q is 0 or 39) Check(2.0, 1.0, 5.0, 2.0); }
        sim.World.Coef.TeacherEduProductivity = 4.0; sim.World.Coef.ClergyEduProductivity = 1.0;   // シムを作った後の係数の書き換え（POB_COEF と同じ届き方）
        Month(sim);
        Check(1.6, 1.6, 4.0, 1.0);
    }

    // ---- (ウ) 値段で聖職者が教えるかが決まり、0 の後も戻る

    /// <summary>仏の首都の州を直に月だけ回す（EconomyStep.Run は値段を動かさない）。紙と書籍の在庫を厚く置く。</summary>
    private static (Region R, World W, double ClergyCost, Action<double, int> Run) PriceBoard()
    {
        var sim = Nation("フランス", EducationLaw.Public);
        sim.Run(1);
        var w = sim.World; var r = w.Region;
        double mc = 1.0 * w.CostPriceLevel + 0.05 * r.Markets[Catalog.PaperId].Price;   // 手の式：自己費用 1.0×物価水準＋紙 0.05
        void Run(double price, int months)
        {
            for (int m = 0; m < months; m++)
            {
                r.Markets[Catalog.EducationId].Price = price;
                r.Markets[Catalog.PaperId].Stock = 1e7; r.Markets[Catalog.BookId].Stock = 1e7;
                EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            }
        }
        return (r, w, mc, Run);
    }

    [Fact]
    public void ウ_値段が聖職者の費用を下回ると聖職者は0で教師は正_上回ると両方正_戻れば聖職者も戻る()
    {
        var (r, _, mc, run) = PriceBoard();
        var t = Teachers(r); var c = Clergy(r);
        Assert.True(r.Pops[r.ClergyPopIndex].Size > 1 && r.Pops[r.TeacherPopIndex].Size > 1, "前提：聖職者か教師がいない");

        run(1.25 * mc, 30);
        Assert.Equal(0.5, c.DesiredOutput / c.Capacity, 9);      // 費用の 1.25 倍＝傾き 0.5 の真ん中
        Assert.Equal(1.0, t.DesiredOutput / t.Capacity, 9);
        Assert.Equal(2.0 * r.Pops[r.ClergyPopIndex].Size, c.Capacity, 6);
        double full = c.Output; Assert.InRange(full / c.Capacity, 0.45, 0.5);

        run(1.6 * mc, 1);
        Assert.Equal(1.0, c.DesiredOutput / c.Capacity, 9);

        run(0.9 * mc, 1);
        Assert.Equal(0.0, c.DesiredOutput);
        run(0.9 * mc, 120);
        Assert.Equal(0.0, c.Output); Assert.True(t.Output > 0.1 * t.Capacity, $"教師の産出 {t.Output}");

        run(0.9 * mc, 24);                                        // 0 のまま 24 か月
        Assert.Equal(0.0, c.Output);
        run(1.25 * mc, 12);
        Assert.InRange(c.Output / c.Capacity, 0.35, 0.5);        // 0.5×(1−0.85^12)＝0.43
        Assert.False(c.Bankrupt);
    }

    // ---- (エ) 専門職の入りは教育法を読まない（工場労働者からの入り・職探しの道の 2 か所）

    /// <summary>工場労働者と職人の稼ぎを 1、教師と医者の稼ぎを 10、ほかの行き先を 0 に置いた盤で社会移動を 1 回。返り値＝教師と医者の増え分の和。</summary>
    private static (double Teacher, double Doctor) Entry(EducationLaw law, bool promotion)
    {
        var sim = Nation("イギリス", EducationLaw.Public, 41);
        sim.Run(8);
        var w = sim.World; var c = w.Coef; SetLaw(w, law);
        Quiet(c);
        if (promotion) c.MiddleExitRatePerQuarter = new RatePerQuarter(0.03); else c.JobSearchRatePerQuarter = new RatePerQuarter(0.10);
        double t0 = 0, d0 = 0, t1 = 0, d1 = 0;
        foreach (var r in w.Regions)
        {
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                double e = i == r.MeritFromIndex || i == r.ArtisanPopIndex ? 1.0 : i == r.TeacherPopIndex || i == r.DoctorPopIndex ? 10.0 : 0.0;
                p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(e * p.Size); p.SubsistenceValuePerMonth = new MoneyPerMonth(0);
                p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0);
            }
            foreach (int i in new[] { r.ArtisanPopIndex, r.BureaucratPopIndex }) { var a = r.Pops[i]; a.UnemploymentRate = new Share(0.5); a.UnemploymentEma = new Share(0.5); a.Literacy = 0.8; }   // 職探しで教師と医者へ移れるのは専門職（官僚）だけ・職人は学費の入り口から
            SocialBoards.Open(r, r.TeacherPopIndex, 1000); SocialBoards.Open(r, r.DoctorPopIndex, 1000);
            t0 += r.Pops[r.TeacherPopIndex].Size; d0 += r.Pops[r.DoctorPopIndex].Size;
        }
        SocialBoards.Quarter(w);
        foreach (var r in w.Regions) { t1 += r.Pops[r.TeacherPopIndex].Size; d1 += r.Pops[r.DoctorPopIndex].Size; }
        return (t1 - t0, d1 - d0);
    }

    private static void Quiet(Coefficients c)
    {
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0); c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0); c.MiddleExitRatePerQuarter = new RatePerQuarter(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
    }

    [Theory]
    [InlineData(true)]    // 工場労働者と職人からの入り（学費）
    [InlineData(false)]   // 専門職どうしの職探しの道
    public void エ_教師と医者の入りはどの法でも公教育と同じ量(bool promotion)
    {
        var pub = Entry(EducationLaw.Public, promotion);
        Assert.True(pub.Teacher > 0.01 && pub.Doctor > 0.01, $"前提：公教育で入りが無い（教師 {pub.Teacher}・医者 {pub.Doctor}）");
        foreach (var law in new[] { EducationLaw.Religious, EducationLaw.None, EducationLaw.Compulsory })
        {
            var got = Entry(law, promotion);
            Assert.True(Math.Abs(got.Teacher / pub.Teacher - 1) < 1e-9 && Math.Abs(got.Doctor / pub.Doctor - 1) < 1e-9, $"{(promotion ? "工場労働者から" : "職探し")}：{law} の教師 {got.Teacher}・医者 {got.Doctor}／公教育 {pub.Teacher}・{pub.Doctor}");
        }
    }

    // ---- (オ) 売上の保存

    [Fact]
    public void オ_二つの行の売上の和は売れた量と値段の積で_分けは作った量の比()
    {
        var (r, _, mc, run) = PriceBoard();
        run(1.6 * mc, 24);
        var t = Teachers(r); var c = Clergy(r); var m = r.Markets[Catalog.EducationId];
        Assert.True(t.MadeOutput > 0 && c.MadeOutput > 0 && m.LastSold > 0, "前提：片方が作っていない");
        Assert.Equal(1.0, (t.LastRevenue + c.LastRevenue) / (m.LastSold * m.Price), 9);
        Assert.Equal(c.MadeOutput / t.MadeOutput, c.LastRevenue / t.LastRevenue, 9);
        Assert.Equal(m.LastProduced, t.MadeOutput + c.MadeOutput, 6);
    }

    // ---- (カ) 法を替えた月に跳ばない

    [Theory]
    [InlineData(EducationLaw.Religious, EducationLaw.Public)]
    [InlineData(EducationLaw.Public, EducationLaw.Religious)]
    [InlineData(EducationLaw.Public, EducationLaw.None)]
    [InlineData(EducationLaw.None, EducationLaw.Public)]
    public void カ_法を替えた月に二つの行の能力と二つの層の人数が替えない盤と同じ(EducationLaw from, EducationLaw to)
    {
        var keep = Nation("日本", from); var swap = Nation("日本", from);
        keep.Run(8); swap.Run(8);
        SetLaw(swap.World, to);
        double before = Clergy(swap.World.Region).Capacity;
        Month(keep); Month(swap);
        Assert.Equal((from, to), (keep.World.EducationLaw, swap.World.EducationLaw));
        double cap = 0;
        for (int i = 0; i < keep.World.Regions.Count; i++)
        {
            var a = keep.World.Regions[i]; var b = swap.World.Regions[i];
            Same(Teachers(a).Capacity, Teachers(b).Capacity, $"{a.Name} 教師の能力"); Same(Clergy(a).Capacity, Clergy(b).Capacity, $"{a.Name} 聖職者の能力");
            Same(a.Pops[a.TeacherPopIndex].Size, b.Pops[b.TeacherPopIndex].Size, $"{a.Name} 教師の人数"); Same(a.Pops[a.ClergyPopIndex].Size, b.Pops[b.ClergyPopIndex].Size, $"{a.Name} 聖職者の人数");
            cap += Math.Min(Teachers(b).Capacity, Clergy(b).Capacity);
        }
        Assert.True(cap > 0, "前提：2 つの行の能力が 0");
        Assert.InRange(Clergy(swap.World.Region).Capacity / before, 0.95, 1.05);
        // 識字の伸びの速さは今も法の段の定数（TechEducation・この線の外）＝識字→産む数で人数が 1e-7 ほど動く。だから幅は 1e-6（旧の差し替えでは片方の能力が丸ごと 0 になる）
        static void Same(double x, double y, string what) => Assert.True(Math.Abs(x - y) <= 1e-6 * Math.Max(Math.Abs(x), 1e-9), $"{what}：替えない盤 {x}・替えた盤 {y}");
    }

    // ---- (キ) 〈教育なし〉でも教える・数でない値が出ない

    [Fact]
    public void キ_教育なしの法でも教育の産出は正で有限()
    {
        var sim = Nation("日本", EducationLaw.None);
        sim.Run(8);
        Assert.Equal(EducationLaw.None, sim.World.EducationLaw);
        double made = 0, teach = 0;
        foreach (var r in sim.World.Regions) { made += Teachers(r).MadeOutput + Clergy(r).MadeOutput; teach += Teachers(r).MadeOutput; Assert.True(double.IsFinite(r.Markets[Catalog.EducationId].Price)); }
        Assert.True(double.IsFinite(made) && made > 1 && teach > 0, $"教育の産出 {made}・教師 {teach}");
    }

    [Fact]
    public void キ_聖職者の生産性が0でも数でない値にならない()
    {
        var sim = Nation("日本", EducationLaw.Religious);
        sim.World.Coef.ClergyEduProductivity = 0;
        sim.Run(4);
        foreach (var r in sim.World.Regions)
        {
            Assert.Equal(0.4, Clergy(r).MarginalCost); Assert.Equal(0.0, Clergy(r).Capacity);
            Assert.True(double.IsFinite(Clergy(r).Output) && double.IsFinite(Teachers(r).Output) && double.IsFinite(r.Markets[Catalog.EducationId].Price));
        }
    }

    // ---- (ク) 聖職者の出は法を読まない・入りは宗教教育だけ（残した門）

    [Fact]
    public void ク_貧しい聖職者はどの法でも同じだけ出る_入りは宗教教育だけ()
    {
        double Change(EducationLaw law, bool rich)
        {
            var sim = Nation("フランス", EducationLaw.Public);
            sim.Run(1);
            var w = sim.World; SetLaw(w, law); Quiet(w.Coef);
            w.Coef.ClergyExitRatePerQuarter = new RatePerQuarter(0.004); w.Coef.ClergyJoinRatePerQuarter = new RatePerQuarter(0.004);
            double s0 = 0, s1 = 0;
            foreach (var r in w.Regions) { var p = r.Pops[r.ClergyPopIndex]; s0 += p.Size; p.SetSavings(rich ? 1e6 * p.Size : 0); }
            Meritocracy.Step(w, w.Coef);
            foreach (var r in w.Regions) s1 += r.Pops[r.ClergyPopIndex].Size;
            return s1 / s0 - 1;
        }
        foreach (var law in Laws)
        {
            Assert.Equal(-0.004, Change(law, rich: false), 9);   // 持ち金 0＝貧しさ 1＝率そのもの
            double join = Change(law, rich: true);
            Assert.True(law == EducationLaw.Religious ? join > 1e-4 : join == 0, $"{law} の豊かな聖職者の入り {join}");
        }
    }
}
