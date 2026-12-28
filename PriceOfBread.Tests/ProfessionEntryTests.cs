using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 専門職（技師・教師・官僚・医者）の入り（台帳 A155＝条件は読み書き）。設計 root1228_jobrule2.md。
/// 入り＝0.03×F×n×(x−1)÷(F＋x×n)。F＝字の読める工場労働者・n＝席＝今の人数＋空いている席（先月の役務の足りない量÷1 人の作る量）・x＝1 人の先月の稼ぎ÷(工場労働者 1 人の先月の稼ぎ×1.5)。
/// 落ちる商人や職人が横に移る口も、字の読める人だけ・空いている席まで。期待は手の数。
/// </summary>
public class ProfessionEntryTests
{
    private const double Rate = 0.03;
    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(System.Math.Abs(want - got) <= tol, $"{what}：{got:R} ≠ 手の {want:R}");

    /// <summary>突然変異：席を人数＋1 人へ→2 行目・頭打ち min(x−1, 1)→5 行目・F÷(F＋xn) を外す→5 行目。</summary>
    [Theory]
    [InlineData(20, 30, 2, 0.225)]
    [InlineData(20, 40, 2, 0.24)]
    [InlineData(20, 30, 1.5, 0.138461538)]
    [InlineData(20, 30, 1, 0)] [InlineData(20, 30, 0.5, 0)] [InlineData(20, 30, double.NaN, 0)]
    [InlineData(20, 30, 1e9, 0.6)]     // どれだけ稼げても、読める人の 3%
    [InlineData(20, 0, 1e9, 0)]        // 注文が無く人も居ない職は開かない
    [InlineData(0, 30, 2, 0)]          // 読める人が居ない＝0÷0 を出さない
    public void 入りの式は手の数と合う(double readers, double seats, double x, double want)
        => Is(want, Meritocracy.JobEntry(readers, seats, x, Rate), "入り");

    /// <summary>工場労働者 100（識字 0.2・1 人の稼ぎ 2）。4 職は <paramref name="heads"/> 人ずつ・1 人の稼ぎ <paramref name="pay"/>（既定 3＝点）。商人と職人は 10 人・点の稼ぎ。ほかは 10 人。空いている席は 0。</summary>
    private static (World W, Region R) Board(double heads = 10, double pay = 3)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef; var off = new RatePerQuarter(0);
        Assert.Equal(Rate, c.MiddleExitRatePerQuarter.Value); Assert.Equal(1.5, c.PromotionPremium);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.JobSearchRatePerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off; c.UpperFallRatePerQuarter = off;
        foreach (var x in w.Regions)
        {
            for (int i = 0; i < x.Pops.Count; i++)
            {
                var p = x.Pops[i]; bool worker = i == x.MeritFromIndex, pro = System.Array.IndexOf(SocialBoards.Pros(x), i) >= 0;
                p.Size = worker ? 100 : pro ? heads : 10; p.SetSavings(p.Size); p.Debt = default; p.UnemploymentRate = default; p.UnemploymentEma = default; p.SubsistenceValuePerMonth = default; p.Literacy = worker ? 0.2 : 0.5;
                p.EarnedPerMonth = new MoneyPerMonth(7777); p.LastEarnedPerMonth = new MoneyPerMonth(worker ? 200 : pro ? heads * pay : 30);   // 読むのは先月の欄だけ
            }
            foreach (int i in SocialBoards.Pros(x)) SocialBoards.Open(x, i, 0);
        }
        return (w, w.Regions.First(x => x.MeritFromIndex >= 0 && SocialBoards.Pros(x).All(i => i >= 0) && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0 && x.InvestorPopIndex >= 0));
    }

    private static double Readers(Region r) => r.Pops.Sum(p => p.Size * p.Literacy);
    private static double Money(Region r) => r.Pops.Sum(p => p.Savings.Value - p.Debt.Value);

    /// <summary>1 つの職だけが席 30・x 2。移るのは字の読める人だけ＝州の読める人の和は同じで、残る工場労働者の識字が下がる。突然変異：移る人の識字を平均へ→赤・F を全員へ→赤。</summary>
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void 席へ寄り移るのは字の読める人だけ(int job)
    {
        var (w, r) = Board(); int idx = SocialBoards.Pros(r)[job]; var t = r.Pops[idx]; var k = r.Pops[r.MeritFromIndex];
        t.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, idx, 20);
        double people = r.Pops.Sum(p => p.Size), money = Money(r), read = Readers(r);
        Meritocracy.Step(w, w.Coef);
        Is(0.225, t.Size - 10, "入り"); Is(100 - 0.225, k.Size, "工場労働者");
        Is((20 - 0.225) / (100 - 0.225), k.Literacy, "残った工場労働者の識字"); Is((5 + 0.225) / 10.225, t.Literacy, "職の識字");
        Is(people, r.Pops.Sum(p => p.Size), "人の和"); Is(money, Money(r), "お金の和", 1e-7); Is(read, Readers(r), "読める人の和");
    }

    /// <summary>4 職が同時に席 30・x 2：同じ 20 人の読める人から、動かす前に数える＝0.225 が 4 つ。</summary>
    [Fact]
    public void 四つの職の入りは人を動かす前に数える()
    {
        var (w, r) = Board(10, 6); foreach (int i in SocialBoards.Pros(r)) SocialBoards.Open(r, i, 20);
        Meritocracy.Step(w, w.Coef);
        foreach (int i in SocialBoards.Pros(r)) Is(10.225, r.Pops[i].Size, r.Pops[i].ClassName);
    }

    /// <summary>教育の法と、中流と本人の子の就学は読まない。突然変異：どれかを掛け直す→赤。</summary>
    [Fact]
    public void 教育の法も子の就学も読まない()
    {
        foreach (var law in Enum.GetValues<EducationLaw>())
            foreach (double fill in new[] { 0.0, 1.0 })
            {
                var (w, r) = Board(10, 6); w.EducationLaw = law; w.Policy.EducationLaw = law;
                foreach (int i in SocialBoards.Pros(r)) SocialBoards.Open(r, i, 20);
                foreach (var p in r.Pops) p.EducationFill = fill;
                Meritocracy.Step(w, w.Coef);
                foreach (int i in SocialBoards.Pros(r)) Is(10.225, r.Pops[i].Size, $"{law}・就学 {fill}・{r.Pops[i].ClassName}");
            }
    }

    /// <summary>その職が払う値段を、1 人の見込みがちょうど <paramref name="each"/> になるように置く（採算は満額＝値段が費用の 2 倍を超える）。</summary>
    private static void PriceFor(World w, Region r, int idx, double each, double mul = 1)
    {
        var s = r.Producers.Single(p => p.LaborPopIndex == idx); s.LastInputFill = 1; s.MarginalCost = 0;
        foreach (var i in s.Inputs) r.Markets[i.GoodId].Price = 0.01;
        double cost = s.Inputs.Sum(i => 0.01 * i.QtyPerOutput);
        r.Markets[s.GoodId].Price = (each / s.Productivity + cost) / mul;
    }

    /// <summary>1 人も居ない職も、注文が在って割に合えば 1 四半期で開く（植民地の州の官僚・教師・医者）。割に合わなければ、注文が無ければ、開かない。突然変異：0 人の職を飛ばす行を戻す→赤。</summary>
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void 一人も居ない職も注文が在れば1四半期で開く(int job)
    {
        foreach (var (each, open, want) in new[] { (6.0, 30.0, 0.225), (2.9, 30.0, 0.0), (6.0, 0.0, 0.0) })
        {
            var (w, r) = Board(0); int idx = SocialBoards.Pros(r)[job];
            foreach (int i in SocialBoards.Pros(r)) PriceFor(w, r, i, 1);
            PriceFor(w, r, idx, each, idx == r.BureaucratPopIndex ? Fiscal.AdminDistanceMul(w, r) : 1); SocialBoards.Open(r, idx, open);
            Meritocracy.Step(w, w.Coef);
            Is(want, r.Pops[idx].Size, $"{r.Pops[idx].ClassName}：見込み {each}・空いている席 {open}", 1e-7);
            if (want > 0) Is(1, r.Pops[idx].Literacy, "1 人目は字が読める");
        }
    }

    /// <summary>1 人の見込み＝1 人の作る量 4×採算×先月の投入の届き×(値段−材料費 1)。採算＝(値段−1)÷(1×0.5)、1 まで。突然変異：投入の届きを外す→2 行目が赤・採算を外す→3 行目が赤。</summary>
    [Theory]
    [InlineData(1, 3, 8)]
    [InlineData(0.5, 3, 4)]
    [InlineData(1, 1.2, 0.32)]     // 採算 0.4
    [InlineData(1, 0.9, 0)]        // 材料費も出ない
    public void 一人の見込みは投入の届きと採算を読む(double fill, double price, double want)
    {
        var (w, r) = Board(0); int doc = r.DoctorPopIndex;
        var s = r.Producers.Single(p => p.LaborPopIndex == doc); s.LastInputFill = fill; s.MarginalCost = 0;
        Assert.Equal(4.0, s.Productivity); Assert.Equal(0.5, w.Coef.SupplySlope);
        var i = Assert.Single(s.Inputs); r.Markets[i.GoodId].Price = 1 / i.QtyPerOutput; r.Markets[s.GoodId].Price = price;
        Is(want, Meritocracy.VacantJobEarned(r, w, doc), $"届き {fill}・値段 {price}");
    }

    /// <summary>上の層から押し込まれた人も席を埋める：字の読めない資本家 1 人が、ほかに行き先の無い技師へ入ると、空いている席 5 は 4 になる（後から横に移る人はその残りまで）。突然変異：押し込みの道で席を減らさない→赤。</summary>
    [Fact]
    public void 押し込まれた人も空いている席を減らす()
    {
        var (w, r) = Board(); var src = r.Pops[r.InvestorPopIndex]; var t = r.Pops[r.MeritToIndex]; src.Literacy = 0; r.Pops[r.ArtisanPopIndex].Size = 0;
        foreach (int i in SocialBoards.Pros(r)) if (i != r.MeritToIndex) r.Pops[i].Size = 0;
        System.Span<double> open = [5, 5, 5, 5]; double vac = 0;
        Meritocracy.RouteViaPool(r, w, src, 2, 1, open, w.Coef, ref vac, forced: true);
        Is(11, t.Size, "技師"); Is(9, src.Size, "資本家"); Is(4, open[0], "技師の空いている席"); Is(5, open[1], "教師の空いている席");
    }

    /// <summary>行政は国が遠さの割増を付けて買う：遠い州の 1 人の見込みは、値段×(1＋km÷1 万) から投入を引いた額。突然変異：割増を外す→赤。</summary>
    [Fact]
    public void 遠い州の官僚の見込みは国の払う割増を含む()
    {
        var (w, r) = Board(0); var at = Places.Coord(r.Name);
        w.Latitude = at.Lat; w.Longitude = at.Lon + 90;
        double km = Geo.DistanceKm(w.Latitude, w.Longitude, at.Lat, at.Lon); Assert.True(km > 3000, $"前提：遠い（{km}）");
        PriceFor(w, r, r.BureaucratPopIndex, 4);
        var s = r.Producers.Single(p => p.LaborPopIndex == r.BureaucratPopIndex); double price = r.Markets[Catalog.AdminId].Price;
        Is(4 + 3 * price * km / 10000, Meritocracy.VacantJobEarned(r, w, r.BureaucratPopIndex), "官僚の見込み", 1e-9);
        PriceFor(w, r, r.DoctorPopIndex, 4); Is(4, Meritocracy.VacantJobEarned(r, w, r.DoctorPopIndex), "医者には割増が無い");
        Assert.Equal(3.0, s.Productivity);
    }

    /// <summary>1 人が作る量の読みは、Run の役務の能力と同じ（内戦の混乱も）。技師だけは年齢と男女の構成の分がずれる。国の払いの割増も Run と同じ。</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void 一人の作る量と行政の払いはRunと同じ(bool war)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef; if (war) c.CivilWarEconomyDisruption = 0.3;
        int seen = 0, far = 0;
        foreach (var r in w.Regions)
        {
            if (r.MeritFromIndex < 0) continue;
            r.CivilWarActive = war;
            EconomyStep.Run(r, c, 1.0, w.Bank, w);
            foreach (int i in SocialBoards.Pros(r))
            {
                if (i < 0 || !(r.Pops[i].Size > 1e-6)) continue;
                var s = r.Producers.Single(p => p.LaborPopIndex == i);
                double run = s.Capacity / r.Pops[i].Size, mine = Meritocracy.OutputPerHead(r, s, c); seen++;
                if (i == r.MeritToIndex) Assert.InRange(run / mine, 0.7, 1.3); else Assert.True(System.Math.Abs(run / mine - 1) < 1e-12, $"{r.Name} {r.Pops[i].ClassName}：Run {run:R}・読み {mine:R}");
            }
            var m = r.Markets[Catalog.AdminId]; var b = r.Producers.FirstOrDefault(p => p.LaborPopIndex == r.BureaucratPopIndex);
            if (b is null || !(m.LastSold > 1e-6)) continue;
            double mul = b.LastRevenue / (m.LastSold * m.Price), want = Fiscal.AdminDistanceMul(w, r);
            Assert.True(System.Math.Abs(mul / want - 1) < 1e-6, $"{r.Name}：国の払い÷(量×値段) {mul:R}・割増 {want:R}"); if (want > 1.05) far++;
        }
        Assert.True(seen >= 8 && far >= 1, $"前提：見た層 {seen}・遠い州 {far}");
    }

    /// <summary>落ちる職人（1 人の稼ぎ 1.5＝x 0.5・識字 0.5）の横の口：字の読める人だけが、空いている席まで技師へ入り、残りは下の職へ落ちる。州の読める人の和は同じ。
    /// 出＝0.03×0.5×200＝3 人。技師の席は足りない 20 人・技師の稼ぎは点ちょうど（工場労働者からの入りは 0）。突然変異：横の口で席を読まない→2 行目が赤・移る人を平均の識字へ→赤。</summary>
    [Theory]
    [InlineData(0.5, 20, 1.5)]      // 読める半分だけ
    [InlineData(0.5, 0.4, 0.4)]     // 空いている席まで
    [InlineData(0.5, 0, 0)]         // 席が無ければ入らない
    [InlineData(0, 20, 0)]          // 字の読めない職人は入らない
    public void 落ちる職人の横の口も読める人だけが空いている席まで(double lit, double open, double want)
    {
        var (w, r) = Board(); var a = r.Pops[r.ArtisanPopIndex]; var t = r.Pops[r.MeritToIndex];
        foreach (int i in SocialBoards.Pros(r)) if (i != r.MeritToIndex) r.Pops[i].Size = 0;   // ほかの 3 職は人も注文も無い＝行き先は技師だけ
        a.Size = 200; a.Literacy = lit; a.LastEarnedPerMonth = new MoneyPerMonth(300); SocialBoards.Open(r, r.MeritToIndex, open);
        double read = Readers(r), people = r.Pops.Sum(p => p.Size), money = Money(r), t0 = t.Size * t.Literacy;
        Meritocracy.Step(w, w.Coef);
        Is(3, 200 - a.Size, "職人の出"); Is(want, t.Size - 10, "技師へ入った人"); Is(t0 + want, t.Size * t.Literacy, "技師の読める人");
        Is(read, Readers(r), "読める人の和", 1e-9); Is(people, r.Pops.Sum(p => p.Size), "人の和"); Is(money, Money(r), "お金の和", 1e-7);
    }

    /// <summary>工場労働者からの入りが先に席を埋める：空いている席 0.3 人に、読める工場労働者が先に入り、落ちる職人は残りだけに入る。</summary>
    [Fact]
    public void 工場労働者が埋めた席に横の口は入らない()
    {
        var (w, r) = Board(); var a = r.Pops[r.ArtisanPopIndex]; var t = r.Pops[r.MeritToIndex];
        foreach (int i in SocialBoards.Pros(r)) if (i != r.MeritToIndex) r.Pops[i].Size = 0;
        a.Size = 200; a.LastEarnedPerMonth = new MoneyPerMonth(300); t.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.MeritToIndex, 0.3);
        double worker = 0.03 * 20 * 10.3 * 1 / (20 + 2 * 10.3);   // 0.1522
        Meritocracy.Step(w, w.Coef);
        Is(0.3, t.Size - 10, $"技師へ入った人（うち工場労働者 {worker:F4}）");
        Assert.True(worker < 0.3, "前提：工場労働者だけでは埋まらない");
    }
}

/// <summary>計器 jobentry_s：手で置いた盤の 1 行が手の数と合い、実走で第 4 四半期の末に全ての州の行が出る。</summary>
[Collection("Instruments")]
public class JobEntryInstrumentTests
{
    [Fact]
    public void 手で置いた州の1行は手の数と合う()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Regions.First(x => x.MeritFromIndex >= 0 && SocialBoards.Pros(x).All(i => i >= 0));
        var k = r.Pops[r.MeritFromIndex]; k.Size = 100; k.Literacy = 0.2; k.LastEarnedPerMonth = new MoneyPerMonth(200);
        var b = r.Pops[r.BureaucratPopIndex]; b.Size = 10; b.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.BureaucratPopIndex, 7); r.AdminFill = 0.25;
        r.Pops[r.DoctorPopIndex].Size = 0; r.CivilWarActive = false;
        r.Markets[Catalog.LaborId].LastDemand = 8; r.Markets[Catalog.LaborId].LastShortage = 2;
        string[] h = Instruments.JobEntryHeaderText.Split('\t'), v = Instruments.JobEntryRow(r, w.Coef).Split('\t');
        Assert.Equal(h.Length - 3, v.Length);
        string At(string name) => v[System.Array.IndexOf(h, name) - 3];
        double D(string name) => double.Parse(At(name), System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(r.Name, At("region")); Assert.Equal(100, D("workerK")); Assert.Equal(0.2, D("workerLitShare")); Assert.Equal(0.25, D("laborLackShare")); Assert.Equal(0.25, D("adminFillShare"));
        Assert.Equal(10, D("burK")); Assert.Equal(7, D("burOpenK"), 9); Assert.Equal(2, D("burX"), 9); Assert.Equal("nan", At("docX")); Assert.InRange(D("workerMenShare"), 0.4, 0.6);
    }

    [Fact]
    public void 実走で年の末に全ての州の行が出る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_jobentry_" + System.Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("jobentry_s");
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("イギリス")], seed: 1789UL);
        try { for (int q = 0; q < 5; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "jobentry_s1789.tsv"), Instruments.JobEntryHeaderText);
        Assert.True(rows.Count > 10); Assert.All(rows, x => Assert.True(x["quarter"] == "3" && x["year"] == "1783"));
        Assert.Contains(rows, x => SubstInstrumentTests.D(x, "engK") > 0 && SubstInstrumentTests.D(x, "engX") > 0);
    }
}
