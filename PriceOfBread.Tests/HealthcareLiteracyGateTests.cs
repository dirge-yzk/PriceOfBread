using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>診療が扶養力へ効く道の番人（fx/doctor・設計 D:/PoB_work/spare_1205/root1229_doctoreffect.md 版 2 §10〈AI の推奨・確認待ち〉・事前登録 measurements/doctor_20261229_prereg.txt [3]）。
/// 医療の項＝住民が買えた診療の充足×その州で作られた診療の効き、の人口の重みの平均。昔の診療（薬だけ）の効きは 0・消毒の診療（薬＋石鹸）は 0.6。どちらが作られるかは発見〈細菌学〉の門だけが決める。
/// (1222)(2385) の〈識字の錠・社会保障の項を戻さない〉の番人も兼ねる（T8）。期待は手の数で、本体の表と係数を読まない。
/// 突然変異で赤：昔の診療の効きを 0.6 に（T3・T4＝知らない国は周を回さないので T1 には出ない）・0.6×充足 の項を戻す（T1・T3・T4）・効きを 1.2 に（T2・T4・T8）・効きを〈知っているか〉から読む（T3・T4）・国の平均どうしを掛ける（T4）・
/// 退場の行を消す（T5・T5b）・新しい作り手の始まりの規模を 1 に（T6・T6b）・1 国だけの構築の道から外す（T6b）・知らない国でも周を回す（T10）・項へ社会保障か識字を足す（T8）・作り手の名を保存で落とす（T9）。</summary>
public class HealthcareLiteracyGateTests
{
    private const string Clean = "消毒の診療";
    private static readonly int Germ = Catalog.DiscoveryRowNamed("細菌学");

    private static Producer Care(Region r, string recipe) => r.Producers.Single(p => p.GoodId == Catalog.HealthcareId && p.RecipeName == recipe);

    private static World France()
    {
        var w = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()).World;
        foreach (var r in w.Regions) r.Discovered = w.Discovered;   // 月の決算と同じ＝国の配列への参照
        return w;
    }

    private readonly record struct Setup(bool Known = false, double Old = 0, double New = 0, double Fill = 0.3, double Literacy = 0.9, double SocialSecurity = 0, double Funding = 1, Polity? Gov = null);

    /// <summary>仏の 1 国。全ての州で、その月に作った昔の診療と消毒の診療の量・住民の充足を手で置いて、人口の段を 1 回呼ぶ。</summary>
    private static (double Term, double Capacity, double Base) Board(Setup b)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()); var w = sim.World;
        w.Discovered[Germ] = b.Known;
        foreach (var p in w.AllPops()) { p.Literacy = b.Literacy; p.HealthFill = b.Fill; }
        foreach (var r in w.Regions) { Set(r, "", b.Old); Set(r, Clean, b.New); }
        w.SocialSecurity = b.SocialSecurity; w.FiscalFundingRatio = new Share(b.Funding); w.WorkHoursValue = 12;   // 12 時間＝労働時間の倍 1
        if (b.Gov is { } g) w.Polity = g;
        Assert.True(w.AllPops().Count(p => p.Size > 1e-9) >= 3, "前提：仏に人の居る POP が 3 つ以上");
        w.DiagHealthcare = double.NaN;   // 人口の段が書かなければ NaN のまま＝下の Assert で赤
        sim.DemographicStep();
        return (w.DiagHealthcare, w.DiagCapacity, w.DiagCapacityBaseline);
    }

    private static void Set(Region r, string recipe, double made) { var p = Care(r, recipe); p.Output = made; p.LastInputFill = 1; }

    [Fact]
    public void T1_細菌学を知らない国では診療を買えても買えなくても扶養力は同じ()
    {
        var none = Board(new(Old: 10, Fill: 0)); var full = Board(new(Old: 10, Fill: 1));
        Assert.True(none.Base > 0); Assert.Equal(none.Base, full.Base);
        Assert.Equal(0.0, full.Term); Assert.Equal(none.Capacity, full.Capacity);
    }

    [Theory]
    [InlineData(0.3, 0.18)]
    [InlineData(1.0, 0.60)]
    public void T2_消毒の診療だけの州は充足の6割だけ扶養力が増える(double fill, double want)
    {
        var none = Board(new(Known: true, New: 10, Fill: 0)); var with = Board(new(Known: true, New: 10, Fill: fill));
        Assert.True(none.Base > 0); Assert.Equal(none.Base, with.Base);
        Assert.Equal(want, (with.Capacity - none.Capacity) / none.Base, 1e-9);
        Assert.Equal(want, with.Term, 1e-12);
    }

    /// <summary>細菌学を知っていても、その月に消毒の診療を作っていなければ効かない（材料が切れた月・移りの月）。昔の診療しか作っていない州も同じ。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(10.0)]
    public void T3_知っていても消毒の診療を作らなかった月は効かない(double old)
        => Assert.Equal(0.0, Board(new(Known: true, Old: old, Fill: 1)).Term);

    /// <summary>2 州・人数 1：3・効き 0.6 と 0・作った量は同じ。州ごとに掛けてから人口で平均する。国の平均の効き .3 と国の平均の充足を掛ける形なら .30・.075・.225 になる。</summary>
    [Theory]
    [InlineData(1.0, 1.0, 0.15)]
    [InlineData(1.0, 0.0, 0.15)]
    [InlineData(0.0, 1.0, 0.0)]
    [InlineData(0.5, 1.0, 0.075)]
    public void T4_効きは州ごとに充足へ掛ける(double fillA, double fillB, double want)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()); var w = sim.World;
        Assert.True(w.Regions.Count >= 2, "前提：仏の州が 2 つ以上");
        foreach (var p in w.AllPops()) { p.Size = 0; p.HealthFill = 0; }
        Region a = w.Regions[0], b = w.Regions[1]; Pop x = a.Pops[1], y = b.Pops[1];
        x.Size = 100; x.HealthFill = fillA; y.Size = 300; y.HealthFill = fillB;
        Set(a, "", 0); Set(a, Clean, 10); Set(b, "", 10); Set(b, Clean, 0);
        w.Discovered[Germ] = true; w.DiagHealthcare = double.NaN;
        sim.DemographicStep();
        Assert.Equal(want, w.DiagHealthcare, 1e-12);
    }

    /// <summary>1 つの州で 2 つの診療が混ざる月は、作った量の割合で効く（1：3 → .15）。</summary>
    [Fact]
    public void T4b_同じ州で混ざった月は作った量の割合で効く()
        => Assert.Equal(0.15, Board(new(Known: true, Old: 30, New: 10, Fill: 1)).Term, 1e-12);

    /// <summary>州の月を手で回す：知る前は昔の診療だけ、知った月は 0（昔の門が閉じ、新しい作り手の規模がまだ 0）、次の月からは消毒の診療だけが、医者の全員（1 人 4.0）を使う。
    /// 退場の行を消すと、2 つの作り手が医者を分け合う＝昔の診療の能力が 0 でなくなって赤（能力の和は、配りが和 1 なので変わらない）。</summary>
    [Fact]
    public void T5_細菌学を知ると医者の全員が消毒の診療へ移り_2度数えない()
    {
        var w = France(); int n = 0;
        foreach (var r in w.Regions)
        {
            double all = 4.0 * r.Pops[r.DoctorPopIndex].Size; if (!(all > 0)) continue; n++;
            Producer old = Care(r, ""), clean = Care(r, Clean);
            w.Discovered[Germ] = false;
            for (int m = 0; m < 3; m++) { Month(r, w); Near(all, old.Capacity); Assert.Equal(0.0, clean.Capacity); Assert.Equal(0.0, clean.Output); Assert.Equal(0.0, Simulation.CareGain(r)); }   // 門の閉じた州の効きは 0＝周を省ける前提
            w.Discovered[Germ] = true;
            Month(r, w);
            Assert.Equal(0.0, old.Capacity); Assert.Equal(0.0, old.Output); Assert.Equal(0.0, clean.Capacity);
            for (int m = 0; m < 3; m++) { Month(r, w); Near(all, clean.Capacity); Assert.Equal(0.0, old.Capacity); Assert.Equal(0.0, old.Output); Assert.True(clean.Output > 0, "消毒の診療の計画が立たない"); }
        }
        Assert.True(n >= 2, $"前提：医者の居る州が {n}");
    }

    /// <summary>州の 1 か月。薬と石鹸は山ほど在る（州どうしの取引を回さないので手で置く）。</summary>
    private static void Month(Region r, World w) { r.Markets[Catalog.MedicineId].Stock = r.Markets[Catalog.SoapId].Stock = 1e9; EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w); }

    /// <summary>細菌学を知る国の州が、知らない国の手に移る（州が受け手の国の発見の表を読む＝Territory の割譲と同じ）：移った月は 0、次の月からは昔の診療が医者の全員を使い、消毒の診療は止まる。戻した時も同じ 1 か月の移り。</summary>
    [Fact]
    public void T5b_知らない国へ移った州は昔の診療へ戻り_知る国へ返すと消毒の診療へ戻る()
    {
        var w = France(); int n = 0; w.Discovered[Germ] = true;
        var taker = (bool[])w.Discovered.Clone(); taker[Germ] = false;
        foreach (var r in w.Regions)
        {
            double all = 4.0 * r.Pops[r.DoctorPopIndex].Size; if (!(all > 0)) continue; n++;
            Producer old = Care(r, ""), clean = Care(r, Clean);
            for (int m = 0; m < 4; m++) Month(r, w); Near(all, clean.Capacity);
            r.Discovered = taker; Month(r, w);
            Assert.Equal(0.0, clean.Capacity); Assert.Equal(0.0, clean.Output); Assert.Equal(0.0, old.Capacity); Assert.Equal(0.0, Simulation.CareGain(r));   // 移った月から効き 0＝知らない国は周を省ける
            for (int m = 0; m < 2; m++) { Month(r, w); Near(all, old.Capacity); Assert.True(old.Output > 0, "昔の診療の計画が立たない"); Assert.Equal(0.0, clean.Capacity); Assert.Equal(0.0, clean.Output); }
            r.Discovered = w.Discovered; Month(r, w); Month(r, w);
            Near(all, clean.Capacity); Assert.Equal(0.0, old.Capacity); Assert.Equal(0.0, old.Output);
        }
        Assert.True(n >= 2, $"前提：医者の居る州が {n}");
    }

    /// <summary>開幕の最初の月：全ての国と州で、昔の診療の能力＝その州の医者×4.0、消毒の診療は 0。作り手はどの州にも 1 つずつ。</summary>
    [Fact]
    public void T6_開幕の最初の月は昔の診療が医者の全員を使う()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent(), null); int n = 0;
        foreach (var w in sim.Nations.Select(x => x.World)) foreach (var r in w.Regions)
        {
            r.Discovered = w.Discovered; Assert.False(w.Discovered[Germ]);
            Producer old = Care(r, ""), clean = Care(r, Clean);
            Assert.Equal(0.0, clean.Scale); Assert.Equal(0.0, clean.Output);
            double all = 4.0 * r.Pops[r.DoctorPopIndex].Size;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            Near(all, old.Capacity); Assert.Equal(0.0, clean.Capacity); if (all > 0) n++;
        }
        Assert.True(n >= 100, $"前提：医者の居る州が {n}");
    }

    /// <summary>1 国だけの構築の道（BuildFrance）でも、消毒の診療が 1 本・規模 0・産出 0 で、昔の診療と同じ医者の層を使う（ほかの 2 つの構築の道は T6）。</summary>
    [Fact]
    public void T6b_1国だけの構築の道でも消毒の診療が規模0で1本在る()
    {
        var w = new Simulation(new Scenario { Seed = 3, Kind = ScenarioKind.France }, new NullAgent()).World;
        Assert.NotEmpty(w.Regions);
        foreach (var r in w.Regions)
        {
            Producer old = Care(r, ""), clean = Care(r, Clean);
            Assert.Equal(0.0, clean.Scale); Assert.Equal(0.0, clean.Output); Assert.True(old.Scale > 0);
            Assert.True(r.DoctorPopIndex >= 0); Assert.Equal(r.DoctorPopIndex, clean.LaborPopIndex); Assert.Equal(r.DoctorPopIndex, clean.OwnerPopIndex); Assert.Equal(r.DoctorPopIndex, old.LaborPopIndex);
        }
    }

    /// <summary>州の作り手の周は、効く診療の門が開いた国だけが回し、その件数を計算量の台帳に数える：知る国と知らない国の件数の差＝充足が正の州の作り手の数の和。</summary>
    [Fact]
    public void T10_診療の効きの周は知る国だけが回し台帳に数える()
    {
        long Seen(bool known, double fill, out long producers)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()); var w = sim.World; w.Discovered[Germ] = known;
            foreach (var p in w.AllPops()) p.HealthFill = fill;
            foreach (var r in w.Regions) { Set(r, "", known ? 0 : 10); Set(r, Clean, known ? 10 : 0); }
            producers = w.Regions.Sum(r => (long)r.Producers.Count);
            long before = w.Cost[CostLedger.GdpScans]; sim.DemographicStep(); return w.Cost[CostLedger.GdpScans] - before;
        }
        long no = Seen(false, 0.3, out _), yes = Seen(true, 0.3, out long n), none = Seen(true, 0, out _);
        Assert.True(n >= 100, $"前提：州の作り手が {n}");
        Assert.Equal(n, yes - no); Assert.Equal(no, none);
    }

    /// <summary>識字・社会保障の法・国庫の支払い率・政体だけを替えても、医療の項は同じ（(1222)(2385)・台帳 A150 の〈似た物も消す〉）。</summary>
    [Fact]
    public void T8_識字と社会保障と支払い率と政体は医療の項を動かさない()
    {
        foreach (var lit in new[] { 0.05, 0.9 }) foreach (var ss in new[] { 0.0, 1.0 / 3, 1.0 }) foreach (var pay in new[] { 0.5, 1.0 }) foreach (var gov in Enum.GetValues<Polity>())
        {
            Assert.Equal(0.18, Board(new(true, 0, 10, 0.3, lit, ss, pay, gov)).Term, 1e-12);
            Assert.Equal(0.0, Board(new(false, 10, 0, 0.3, lit, ss, pay, gov)).Term);
        }
        var none = Board(new(Known: true, New: 10)); var law = Board(new(Known: true, New: 10, SocialSecurity: 1, Funding: 0.5));
        Assert.True(none.Capacity > 0); Assert.Equal(1.0, law.Capacity / none.Capacity, 1e-12);
    }

    [Fact]
    public void T9_細菌学を知った後の世界は保存の往復で同じに続く()
    {
        var a = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()], 1789UL, _ => new UtilityAgent()); a.StartWarmup();
        a.StepQuarter(); a.Nations[0].World.Discovered[Germ] = true; for (int q = 0; q < 2; q++) a.StepQuarter();
        Assert.True(a.Nations[0].World.DiagHealthcare > 0, "前提：知った国で診療が効いている"); Assert.Equal(0.0, a.Nations[2].World.DiagHealthcare);
        using var ms = new System.IO.MemoryStream(); SaveGame.Save(a, ms); ms.Position = 0; var b = SaveGame.Load(ms);
        for (int q = 0; q < 2; q++) { a.StepQuarter(); b.StepQuarter(); }
        Assert.True(b.Nations[0].World.DiagHealthcare > 0);
        var d = SaveGame.StateDiff(a, b, 8);
        Assert.True(d.Compared > 1000 && d.Values == 0, $"値の違い {d.Values}（比べた数 {d.Compared}）：{string.Join(" ／ ", d.Samples)}");
    }

    private static void Near(double want, double got) => Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1, Math.Abs(want)), $"手の数 {want}・実際 {got}");
}
