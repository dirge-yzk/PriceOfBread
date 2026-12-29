using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 専門職（技師・教師・官僚・医者）の入り（台帳 A155・A157＝条件は読み書きと学識）。設計 root1228_learnentry.md 版 3・root1229_learnentry4.md。
/// 1 か月の入り＝(1−0.97^(1÷3))×A×V÷(ΣA＋V)。A＝字の読める出し手×(1−1÷x)・V＝x×席−今の人数・席＝先月の頭数＋先月の役務の足りない量÷1 人の作る量・x＝1 人の先月の稼ぎ÷(出し手と工場労働者の、1 人の先月の稼ぎの良い方×1.5)。
/// 出し手は工場労働者・職人・商人。期待は手の数。比べる相手と、職が 2 つ以上の時の票の分け方は ProfessionVoteTests・学費の市場は LearningFeeTests。
/// </summary>
public class ProfessionEntryTests
{
    private const double Rate = 0.03;
    internal static readonly double Month = 1 - System.Math.Pow(0.97, 1.0 / 3);   // 0.0101＝3 か月で 3%
    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(System.Math.Abs(want - got) <= tol, $"{what}：{got:R} ≠ 手の {want:R}");

    /// <summary>突然変異：版 1 の式 率×F×V÷(F＋xS) へ→5 行目が 0.24・席の引数へ今の人数を渡す→1・2・4 行目・今の人数を引かない→1・3 行目。</summary>
    [Theory]
    [InlineData(20, 10, 30, 2, 0.25)]
    [InlineData(20, 0, 30, 2, 0.257142857)]
    [InlineData(20, 40, 40, 2, 0.24)]
    [InlineData(20, 10, 30, 1.5, 0.168)]
    [InlineData(20, 10, 30, 1.0001, 0.00006)]   // 点のすぐ上は 0 の近く＝跳ばない
    [InlineData(20, 10, 30, 1, 0)] [InlineData(20, 10, 30, 0.5, 0)] [InlineData(20, 10, 30, double.NaN, 0)]
    [InlineData(20, 10, 30, 1e9, 0.6)]     // どれだけ稼げても、読める人の 3%
    [InlineData(20, 10, 30, double.PositiveInfinity, 0.6)]
    [InlineData(20, 0, 0, 1e9, 0)]         // 注文が無く人も居ない職は開かない
    [InlineData(0, 10, 30, 2, 0)]
    public void 入りの式は手の数と合う(double readers, double heads, double seats, double x, double want)
    {
        double a = Meritocracy.Hands(readers, x);
        Is(want, Meritocracy.JobEntry(a, a, heads, seats, x, Rate), "入り", want is > 0 and < 1e-3 ? 1e-7 : 1e-9);
    }

    /// <summary>出し手が 2 つ：席は手を挙げる人の比で分ける。突然変異：読める人の比で分ける（版 2）→2 行目が 0.214・分けずに足す→1 行目が 0.32 を超える。</summary>
    [Theory]
    [InlineData(5, 2, 0.24, 0.06)]                 // x が同じ＝1 つの出し手 25 人の 0.30
    [InlineData(20, 1.0001, 0.249991668, 0.000039995)]   // 稼ぎの良くない職人が並んでも、工員の入りは減らない
    [InlineData(20, 1, 0.25, 0)] [InlineData(20, 0.5, 0.25, 0)]
    public void 出し手が二つの時は手を挙げる人の比で席を分ける(double artisans, double x2, double want1, double want2)
    {
        double a = Meritocracy.Hands(20, 2), b = Meritocracy.Hands(artisans, x2);
        Is(want1, Meritocracy.JobEntry(a, a + b, 10, 30, 2, Rate), "工場労働者"); Is(want2, Meritocracy.JobEntry(b, a + b, 10, 30, x2, Rate), "職人");
    }

    /// <summary>州の盤でも同じ：読める職人 20 人の x が 0.999→1.0001→1.05 と点をまたいでも、技師へ入ろうとする人の和は減らない（働きたい人が増えたのに入りが減る跳びが無い）。突然変異：席を読める人の比で分ける（版 2）→2 つ目が 25%÷3% の 0.86 倍に落ちて赤。</summary>
    [Fact]
    public void 点をまたいだ職人が並んでも入りの和は減らない()
    {
        double last = 0;
        foreach (double x in new[] { 0.999, 1.0001, 1.05, 1.5 })
        {
            var (w, r) = Board(); var a = r.Pops[r.ArtisanPopIndex]; r.Pops[r.MeritToIndex].LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.MeritToIndex, 20); SocialBoards.HeadsNow(r);
            a.Size = 40; a.Literacy = 0.5; a.LastEarnedPerMonth = new MoneyPerMonth(40 * 6 / 1.5 / x);   // 技師 1 人の稼ぎ 6
            Meritocracy.OpenEntryDesk(r, w); var p = r.EntryDesk!.Plan; double sum = p[0] + p[4];
            double hands = x > 1 ? 20 * (1 - 1 / x) : 0; Is(Month * 10 * 50 / (10 + hands + 50), p[0], $"職人の x {x}：工場労働者", 1e-9);
            if (x > 1) Is(Month * hands * (30 * x - 10) / (10 + hands + 30 * x - 10), p[4], $"職人の x {x}：職人", 1e-9); else Is(0, p[4], "点の下の職人");
            Assert.True(sum >= last - 1e-12, $"職人の x {x} で入りの和が減った（{last:R}→{sum:R}）"); last = sum;
        }
        Assert.True(last > Month * 25 / 3 * 1.1, $"前提：職人の分が入っていない（{last:R}）");
    }

    /// <summary>工場労働者 100（識字 0.2・1 人の稼ぎ 2）。4 職は <paramref name="heads"/> 人ずつ・1 人の稼ぎ <paramref name="pay"/>（既定 3＝点）。商人と職人は 10 人・点の稼ぎ・字は読めない。ほかは 10 人。空いている席は 0。</summary>
    internal static (World W, Region R) Board(double heads = 10, double pay = 3)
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
                var p = x.Pops[i]; bool worker = i == x.MeritFromIndex, pro = System.Array.IndexOf(SocialBoards.Pros(x), i) >= 0, petty = i == x.ArtisanPopIndex || i == x.MerchantPopIndex;
                p.Size = worker ? 100 : pro ? heads : 10; p.SetSavings(p.Size); p.Debt = default; p.UnemploymentRate = default; p.UnemploymentEma = default; p.SubsistenceValuePerMonth = default; p.Literacy = worker ? 0.2 : petty ? 0 : 0.5;
                p.EarnedPerMonth = new MoneyPerMonth(7777); p.LastEarnedPerMonth = new MoneyPerMonth(worker ? 200 : pro ? heads * pay : 30);   // 読むのは先月の欄だけ
            }
            foreach (int i in SocialBoards.Pros(x)) SocialBoards.Open(x, i, 0);
        }
        return (w, w.Regions.First(x => x.MeritFromIndex >= 0 && SocialBoards.Pros(x).All(i => i >= 0) && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0 && x.InvestorPopIndex >= 0));
    }

    internal static double Readers(Region r) => r.Pops.Sum(p => p.Size * p.Literacy);
    internal static double Money(Region r) => r.Pops.Sum(p => p.Savings.Value - p.Debt.Value);

    /// <summary>1 つの職だけが席 30・x 2。移るのは字の読める人だけ＝州の読める人の和は同じで、残る工場労働者の識字が下がる。突然変異：移る人の識字を平均へ→赤・F を全員へ→赤。</summary>
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void 席へ寄り移るのは字の読める人だけ(int job)
    {
        var (w, r) = Board(); int idx = SocialBoards.Pros(r)[job]; var t = r.Pops[idx]; var k = r.Pops[r.MeritFromIndex];
        t.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, idx, 20);
        double people = r.Pops.Sum(p => p.Size), money = Money(r), read = Readers(r), n = Month * 25 / 3;
        SocialBoards.MonthEnd(w);
        Is(n, t.Size - 10, "入り"); Is(100 - n, k.Size, "工場労働者");
        Is((20 - n) / (100 - n), k.Literacy, "残った工場労働者の識字"); Is((5 + n) / (10 + n), t.Literacy, "職の識字");
        Is(people, r.Pops.Sum(p => p.Size), "人の和"); Is(money, Money(r), "お金の和", 1e-7); Is(read, Readers(r), "読める人の和");
    }

    /// <summary>4 職が同時に席 30・x 2：同じ 20 人の読める人のうち手を挙げる 10 人が、1 人 1 票で 4 職へ 2.5 票ずつ＝2.5×50÷52.5 が 4 つ（動かす前に数える）。教育の法と、子の就学と、州の格は読まない。突然変異：どれかを掛け直す→赤・州の格で学費を分ける→赤。</summary>
    [Fact]
    public void 四つの職の入りは動かす前に数え教育の法も就学も州の格も読まない()
    {
        foreach (var law in System.Enum.GetValues<EducationLaw>())
            foreach (var (fill, tier) in new[] { (0.0, RegionTier.Core), (1.0, RegionTier.Colonial) })
            {
                var (w, r) = Board(10, 6); w.EducationLaw = law; w.Policy.EducationLaw = law; r.Tier = tier;
                foreach (int i in SocialBoards.Pros(r)) SocialBoards.Open(r, i, 20);
                foreach (var p in r.Pops) p.EducationFill = fill;
                SocialBoards.Quarter(w, bought: 0.5);
                foreach (int i in SocialBoards.Pros(r)) Is(10 + 0.5 * Month * 125 / 52.5, r.Pops[i].Size, $"{law}・就学 {fill}・{tier}・{r.Pops[i].ClassName}");
            }
    }

    /// <summary>1 人の稼ぎは、稼いだ月の頭数で割る：教師 10 人が 60 を稼ぎ、月の終わりに 5 人が入った（今 15 人）。x＝(60÷10)÷3＝2・席 30・V＝60−15＝45。突然変異：今の人数で割る→x 1.33 で赤・席に今の人数を使う→赤。</summary>
    [Fact]
    public void 一人の稼ぎは稼いだ月の頭数で割る()
    {
        var (w, r) = Board(); var t = r.Pops[r.TeacherPopIndex]; t.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.TeacherPopIndex, 20); SocialBoards.HeadsNow(r);
        t.Size = 15; Meritocracy.OpenEntryDesk(r, w);
        Is(2, r.EntryDesk!.X[1], "x"); Is(30, r.EntryDesk.Seats[1], "席"); Is(Month * 10 * 45 / 55, r.EntryDesk.Plan[1], "入ろうとする人");
    }

    /// <summary>その職が払う値段を、1 人の見込みがちょうど <paramref name="each"/> になるように置く（採算は満額＝値段が費用の 2 倍を超える）。</summary>
    private static void PriceFor(World w, Region r, int idx, double each, double mul = 1)
    {
        var s = r.Producers.Single(p => p.LaborPopIndex == idx); s.LastInputFill = 1; s.MarginalCost = 0;
        foreach (var i in s.Inputs) r.Markets[i.GoodId].Price = 0.01;
        double cost = s.Inputs.Sum(i => 0.01 * i.QtyPerOutput);
        r.Markets[s.GoodId].Price = (each / s.Productivity + cost) / mul;
    }

    /// <summary>1 人も居ない職も、注文が在って割に合えば 1 か月で開く（植民地の州の官僚・医者）。割に合わなければ、注文が無ければ、開かない。突然変異：0 人の職を飛ばす行を戻す→赤。</summary>
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void 一人も居ない職も注文が在れば開く(int job)
    {
        foreach (var (each, open, want) in new[] { (6.0, 30.0, Month * 60 / 7), (2.9, 30.0, 0.0), (6.0, 0.0, 0.0) })
        {
            var (w, r) = Board(0); int idx = SocialBoards.Pros(r)[job];
            foreach (int i in SocialBoards.Pros(r)) PriceFor(w, r, i, 1);
            PriceFor(w, r, idx, each, idx == r.BureaucratPopIndex ? Fiscal.AdminDistanceMul(w, r) : 1); SocialBoards.Open(r, idx, open);
            SocialBoards.Quarter(w);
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

    /// <summary>4 職を x＝1・空いている席 20 に置き、落ちる層を 200 人・1 人の稼ぎ 1.5（x 0.5）に置く。返り値＝出（3 人のはず）と、技師へ入った人。</summary>
    private static (double Out, double In) Fall(int from, double lit, double open, double techPay = 3)
    {
        var (w, r) = Board(); int src = from == 0 ? r.TeacherPopIndex : from == 1 ? r.ArtisanPopIndex : r.MerchantPopIndex; var a = r.Pops[src]; var t = r.Pops[r.MeritToIndex];
        foreach (int i in SocialBoards.Pros(r)) if (i != r.MeritToIndex && i != src) r.Pops[i].Size = 0;   // ほかの職は人も注文も無い＝横の行き先は技師だけ
        a.Size = 200; a.Literacy = lit; a.LastEarnedPerMonth = new MoneyPerMonth(300); t.LastEarnedPerMonth = new MoneyPerMonth(10 * techPay); SocialBoards.Open(r, r.MeritToIndex, open);
        if (from == 0) r.Pops[r.ArtisanPopIndex].Size = 0;
        if (from == 1) t.LastEarnedPerMonth = new MoneyPerMonth(10 * 2.25);   // 技師の稼ぎが職人の 1.5 倍ちょうど＝職人からの入りの式は 0
        double read = Readers(r), people = r.Pops.Sum(p => p.Size), money = Money(r);
        SocialBoards.Quarter(w, bought: 0);
        Is(read, Readers(r), "読める人の和"); Is(people, r.Pops.Sum(p => p.Size), "人の和"); Is(money, Money(r), "お金の和", 1e-7);
        return (200 - a.Size, t.Size - 10);
    }

    /// <summary>落ちる教師は、字の読める人だけが、空いている席まで技師へ移る（学識が在る＝学費なし・四半期末）。突然変異：横の口で席を読まない→2 行目が赤。</summary>
    [Theory]
    [InlineData(0.5, 20, 1.5)]
    [InlineData(0.5, 0.4, 0.4)]
    [InlineData(0.5, 0, 0)]
    [InlineData(0, 20, 0)]
    public void 落ちる専門職の横の口は読める人だけが空いている席まで(double lit, double open, double want)
    {
        var (gone, got) = Fall(0, lit, open); Is(3, gone, "教師の出"); Is(want, got, "技師へ入った人");
    }

    /// <summary>落ちる教師と落ちる官僚が、技師の同じ空いている席を取り合う：どちらも 1.5 人ずつ来るが、席は 2 つ＝入った和は 2 で止まる。突然変異：横の口で、先に入った人の分だけ席を減らす行（TakeSeat）を消す→3 で赤。</summary>
    [Fact]
    public void 落ちる二つの専門職は同じ席を二度使わない()
    {
        var (w, r) = Board(); Pop t = r.Pops[r.MeritToIndex], a = r.Pops[r.TeacherPopIndex], b = r.Pops[r.BureaucratPopIndex];
        r.Pops[r.DoctorPopIndex].Size = 0; r.Pops[r.ArtisanPopIndex].Size = 0;
        foreach (var p in new[] { a, b }) { p.Size = 200; p.Literacy = 0.5; p.LastEarnedPerMonth = new MoneyPerMonth(300); }
        SocialBoards.Open(r, r.MeritToIndex, 2); SocialBoards.Quarter(w, bought: 0);
        Is(3, 200 - a.Size, "教師の出"); Is(3, 200 - b.Size, "官僚の出"); Is(2, t.Size - 10, "技師へ入った人の和");
    }

    /// <summary>落ちる職人は、席が空いていても横の口からは技師へ入らない（入り口は月の終わりの 1 本＝同じ人を 2 度数えない）。突然変異：FillJobs の学識の条件を外す→赤。技師の稼ぎ 2.25 は点の下なので、技師の出 0.03×0.25×10 だけが減る。</summary>
    [Fact]
    public void 落ちる職人の横の口から専門職へは入らない()
    {
        var (gone, got) = Fall(1, 1, 20); Is(3, gone, "職人の出"); Is(-0.075, got, "技師の増え");
    }

    /// <summary>上の層から落ちる人も専門職へは入らない：資本家 1 人は、技師の席が空いていても職人へ、職人も居なければ下の職へ。突然変異：押し込みの道の条件を外す→赤。</summary>
    [Theory]
    [InlineData(true)] [InlineData(false)]
    public void 上の層から落ちる人は専門職へ入らない(bool artisans)
    {
        var (w, r) = Board(); var src = r.Pops[r.InvestorPopIndex]; if (!artisans) r.Pops[r.ArtisanPopIndex].Size = 0;
        double pros = SocialBoards.Pros(r).Sum(i => r.Pops[i].Size), art = r.Pops[r.ArtisanPopIndex].Size;
        System.Span<double> open = [5, 5, 5, 5]; double vac = 0;
        Meritocracy.RouteViaPool(r, w, src, 2, 1, open, w.Coef, ref vac, forced: true);
        Is(9, src.Size, "資本家"); Is(pros, SocialBoards.Pros(r).Sum(i => r.Pops[i].Size), "専門職"); Is(5, open[0], "技師の空いている席"); Is(artisans ? 1 : 0, r.Pops[r.ArtisanPopIndex].Size - art, "職人");
    }

    /// <summary>貧しい聖職者は、教師でなく工場労働者へ出る。</summary>
    [Fact]
    public void 貧しい聖職者は教師にならない()
    {
        var (w, r) = Board(); w.Coef.ClergyExitRatePerQuarter = new RatePerQuarter(0.5); var g = r.Pops[r.ClergyPopIndex]; g.SetSavings(0);
        SocialBoards.Quarter(w, bought: 0);
        Is(5, g.Size, "聖職者"); Is(10, r.Pops[r.TeacherPopIndex].Size, "教師");
    }

    /// <summary>学費を払って入った人が先に席を埋める：空いている席 0.3 に、工場労働者が月の終わりに入り、落ちる教師は残りだけに入る。突然変異：四半期末の席から、移った人を引かない→赤。</summary>
    [Fact]
    public void 学費の人が埋めた席に横の口は入らない()
    {
        var (w, r) = Board(); var a = r.Pops[r.TeacherPopIndex]; var t = r.Pops[r.MeritToIndex];
        foreach (int i in SocialBoards.Pros(r)) if (i != r.MeritToIndex && i != r.TeacherPopIndex) r.Pops[i].Size = 0;
        a.Size = 200; a.LastEarnedPerMonth = new MoneyPerMonth(300); t.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.MeritToIndex, 0.3);
        double worker = Month * 10 * 10.6 / 20.6;   // 0.052
        SocialBoards.Quarter(w);
        Assert.InRange(worker, 0.01, 0.29); Is(0.3, t.Size - 10, "技師へ入った人の和");
    }

    /// <summary>作業欄が無ければ 4 職は動かない（本体に、その場で数える別の道は無い）。</summary>
    [Fact]
    public void 作業欄が無ければ専門職は動かない()
    {
        var (w, r) = Board(10, 1.5); foreach (var x in w.Regions) x.EntryDesk = null;
        Meritocracy.Step(w, w.Coef);
        foreach (int i in SocialBoards.Pros(r)) Is(10, r.Pops[i].Size, r.Pops[i].ClassName);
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
