using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 専門職へ入る人の学費（台帳 A157＝学識は教師と聖職者から買う・職人→技師だけは修業で代える）。設計 root1228_learnentry.md 版 3 §2 の③・§4。
/// 大人 1 人の学び＝子 1 人の 1 か月分×48 か月＝約 13 単位を、入る月にまとめて買う。食の次に払い、自分の層の子と同じ列に並ぶ。買えた割合だけが月の終わりに移る。
/// 盤は EconomyStep.Run の 1 か月（ProfessionEntryTests の盤：工場労働者 100・読める人 20・1 人の稼ぎ 2）。期待は手の式と、同じ盤で学びの量だけを 0 にした対照。
/// </summary>
public class LearningFeeTests
{
    private static readonly double Month = ProfessionEntryTests.Month;
    private const double Price = 0.65;   // 教師の費用の 1.5 倍より上（採算は満額）
    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(System.Math.Abs(want - got) <= tol, $"{what}：{got:R} ≠ 手の {want:R}");
    private static Producer Teachers(Region r) => r.Producers.Single(p => p.GoodId == Catalog.EducationId && p.LaborPopIndex == r.TeacherPopIndex);
    private static double AdultShare(Pop p) => p.AgeShare(15, double.PositiveInfinity);

    /// <summary>1 か月だけ回す前の盤：今月の稼ぎの欄に先月の値を置く（Run の頭が写す）・先月の欄には嘘を置く・先月の頭数を置く。技師の空いている席は <paramref name="seats"/>・技師 1 人の稼ぎ 6（工場労働者の x＝2）。</summary>
    private static (World W, Region R) Board(bool study = true, double wealth = 1000, double teachers = 10, bool readyTeachers = true, double seats = 20)
    {
        var (w, r) = ProfessionEntryTests.Board(); if (!study) w.Coef.LearnedJobStudyMonths = 0;   // 対照＝入ろうとする人は同じで、学びの量だけ 0
        var tech = r.Pops[r.MeritToIndex]; tech.LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.MeritToIndex, seats);
        r.Pops[r.TeacherPopIndex].Size = teachers; r.Pops[r.TeacherPopIndex].LastEarnedPerMonth = new MoneyPerMonth(3 * teachers); r.Pops[r.ClergyPopIndex].Size = 0;
        r.Markets[Catalog.EducationId].Price = Price; r.Markets[Catalog.EducationId].Stock = 0;
        foreach (int g in new[] { Catalog.BookId, Catalog.PaperId }) { r.Markets[g].Stock = 1e6; r.Markets[g].Price = 0.01; }   // 教材は足りる
        foreach (var p in r.Pops) p.SetSavings(wealth * p.Size);
        if (!readyTeachers) { Teachers(r).Output = 0; r.Pops[r.TeacherPopIndex].Size = 0; }
        Ready(r);
        return (w, r);
    }
    private static void Ready(Region r)
    {
        foreach (var p in r.Pops) { p.EarnedPerMonth = p.LastEarnedPerMonth; p.LastEarnedPerMonth = new MoneyPerMonth(7777); }
        SocialBoards.HeadsNow(r);
    }
    private static void Run(World w, Region r) => EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
    private static double Children(Region r, Pop p, World w) => p.AgeShare(5, 15) * p.Size * w.Coef.EduPerChild;

    /// <summary>大人 1 人の量＝人口 1 人あたり 0.06÷標準の人口の 5〜14 歳の割合×48 か月。</summary>
    [Fact]
    public void 大人一人の学びは子の48か月分()
    {
        var c = new Coefficients(); Is(0.06 / Pop.StdAges().AsSpan().ToArray().Sum() / c.EduPerChild, Pop.StdShare(5, 15), "前提：子 1 人の量"); Assert.Equal(48, c.LearnedJobStudyMonths); Assert.InRange(c.EduPerChild * 48, 12.5, 13.5);
    }

    /// <summary>人数は、先月の稼ぎ・先月の足りない量・先月の頭数から出る。突然変異：数える所を先月の稼ぎを写す前へ→嘘の 7777 を読んで赤・不足を 0 に戻した後へ→席 10 で赤・頭数を書き直した後へ→赤。</summary>
    [Fact]
    public void 月の頭に先月の稼ぎと不足と頭数から数える()
    {
        var (w, r) = Board(); var maker = r.Producers.Single(p => p.LaborPopIndex == r.MeritToIndex); maker.HeadsLastMonth = 8; r.Pops[r.MeritToIndex].EarnedPerMonth = new MoneyPerMonth(48);   // 先月は 8 人だった
        Run(w, r);
        var d = r.EntryDesk!; Assert.True(d.IsOpenFor(w));
        Is(2, d.X[0], "x"); Is(28, d.Seats[0], "席"); Is(Month * 10 * 46 / 56, d.Plan[0], "工場労働者から技師へ"); Is(0, d.Plan[1] + d.Plan[2] + d.Plan[3], "x＝1 の 3 職");
        Assert.NotEqual(8, maker.HeadsLastMonth);   // 前提：頭数はこの月に書き直された
    }

    /// <summary>足りる月：注文も売上も学びの分だけ増え、子の就学は 1 のまま。足りない月：自分の層の子と同じ比で届き、不足は翌月の教師の席になる。どちらも、移る人×大人の割合×大人 1 人の量＝買えた量。
    /// 突然変異：配りの輪だけに学びを足す→注文と翌月の席が赤・学びを子の後か先に配る→届く比が赤・就学や PopBought に混ぜる→赤・売上へ入れない→赤・大人の割合を掛けない→赤。</summary>
    [Theory]
    [InlineData(10, false)] [InlineData(1, true)]
    public void 学費は子と同じ列で買い売上と翌月の席になる(double teachers, bool scarce)
    {
        var (w, r) = Board(teachers: teachers); var (w0, r0) = Board(study: false, teachers: teachers);
        if (scarce) { Teachers(r).Output = Teachers(r0).Output = 0.1; }
        var k = r.Pops[r.MeritFromIndex]; double size = k.Size, adults = AdultShare(k), kids = r.Pops.Sum(p => Children(r, p, w));
        Run(w, r); Run(w0, r0);
        var m = r.Markets[Catalog.EducationId]; var m0 = r0.Markets[Catalog.EducationId]; double unit = w.Coef.EduPerChild * 48, plan = Month * 25 / 3, study = plan * adults * unit;
        Assert.Equal(r0.EntryDesk!.Plan, r.EntryDesk!.Plan); double cut = m0.LastDemand / kids; Assert.InRange(cut, 0.5, 1);   // 対照の注文は子だけ・値段（専売の上乗せ込み）が参照の値を超える分だけ同じ割りで減る
        Is(study, m.LastDemand - m0.LastDemand, "注文の増え");
        double avail = m.LastSold + m.Stock, fill = System.Math.Min(1, avail / (r.Pops.Where(Politics.IsMassPop).Sum(p => Children(r, p, w)) * cut + study));   // 下の層の子と、下の層の大人の学びが同じ列
        if (scarce) Assert.InRange(fill, 0.01, 0.99); else Is(1, fill, "前提：足りる");
        Is(avail, m0.LastSold + m0.Stock, "前提：教える量は対照と同じ");
        Is(fill, r.EntryDesk!.Bought[0], "学べた割合"); Is(cut * fill, k.EducationFill, "工場労働者の子の就学"); Is(Children(r, k, w) * cut * fill, m.PopBought![k.ClassId], "階級の買った量は子の分だけ");
        Is(m.LastSold * m.Price, r.Producers.Where(p => p.GoodId == Catalog.EducationId).Sum(p => p.LastRevenue), "教育の売上", 1e-7);
        if (!scarce) Is(study, m.LastSold - m0.LastSold, "売れた量の増え");
        Is(scarce ? study : 0, m.LastShortage - m0.LastShortage, "不足の増え");
        // 翌月の教師の席＝不足÷5
        double seat0 = r.EntryDesk.Seats[1];
        var tech = r.Pops[r.MeritToIndex]; double t0 = tech.Size, read = ProfessionEntryTests.Readers(r), money = ProfessionEntryTests.Money(r);
        w.IsQuarterEndMonth = false; Meritocracy.EnterProfessions(r, w);
        Is(plan * fill, tech.Size - t0, "技師へ移った人"); Is(plan * fill * adults * unit, study * fill, "移った人の学び＝買えた量"); Is(size - plan * fill, k.Size, "工場労働者");
        Is(read, ProfessionEntryTests.Readers(r), "読める人の和"); Is(money, ProfessionEntryTests.Money(r), "お金の和", 1e-6);
        Assert.False(r.EntryDesk.IsOpenFor(w), "四半期末でない月の終わりに作業欄が閉じていない");
        Meritocracy.OpenEntryDesk(r, w); Meritocracy.OpenEntryDesk(r0, w0);
        Is(scarce ? study / 5 : 0, r.EntryDesk.Seats[1] - r0.EntryDesk.Seats[1], "翌月の教師の席の増え"); Assert.True(seat0 >= 0);
    }

    /// <summary>食が先・日用の財は後：持ち金を振ると、少ない所では学費を 1 つも買わず、食はどこでも対照と同じだけ食べ、買い始めた所では日用の財が対照より減る。突然変異：食の代金を残さずに取り分ける→食べた量が赤。</summary>
    [Fact]
    public void 学費は食の次で日用の財より先()
    {
        bool none = false, some = false, squeezed = false; string log = "";
        foreach (double wealth in new[] { 0.001, 0.01, 0.03, 0.1, 0.2, 0.3, 0.5, 1, 1.5, 1.7, 1.9, 2, 2.1, 2.2, 2.4, 2.6, 3, 5, 1000 })
        {
            var (w, r) = Board(wealth: wealth); var (w0, r0) = Board(study: false, wealth: wealth);
            Run(w, r); Run(w0, r0);
            Pop k = r.Pops[r.MeritFromIndex], k0 = r0.Pops[r0.MeritFromIndex]; double got = r.EntryDesk!.Bought[0];
            Is(k0.FoodMet, k.FoodMet, $"持ち金 {wealth}：食べた量", 1e-9 * k0.FoodNeed); Assert.InRange(got, 0, 1); Assert.True(k.RemainingBudget >= -1e-9, $"持ち金 {wealth}：予算を超えて使った {k.RemainingBudget:R}");
            log += $"\n{wealth}: 学べた {got:F3} 食 {k.FoodMet / k.FoodNeed:F3} 充足 {k.NeedMet:F6} 対照 {k0.NeedMet:F6} 残り {k.RemainingBudget:F4} 対照 {k0.RemainingBudget:F4} 払い {k.PaidPerMonth.Value:F4} 対照 {k0.PaidPerMonth.Value:F4} 要る {k.NeedTotal:F4}";
            if (got == 0) { none = true; Is(k0.PaidPerMonth.Value, k.PaidPerMonth.Value, "買わない月の払い"); }
            if (got > 0) { some = true; squeezed |= k.NeedMet < k0.NeedMet - 1e-9; }
        }
        Assert.True(none && some && squeezed, $"前提：買えない {none}・買う {some}・日用の財が減る {squeezed}{log}");
    }

    /// <summary>翌月の食の代金も学費より先に残す：学費を買い始める手元は、今月の食を満たす手元の約 2 倍（今月の分＋翌月の分）。突然変異：翌月の食の取り置き FoodKeep だけを残さない→1 倍で赤。</summary>
    [Fact]
    public void 学費は翌月の食の代金を残した余りで買う()
    {
        (double Food, double Learned) At(double wealth) { var (w, r) = Board(wealth: wealth); Run(w, r); var k = r.Pops[r.MeritFromIndex]; return (k.FoodMet / k.FoodNeed, r.EntryDesk!.Bought[0]); }
        double full = At(1000).Food; Assert.InRange(full, 0.5, 1.0 + 1e-9);
        double From(System.Func<(double Food, double Learned), bool> ok)
        {
            double lo = 1e-3, hi = 1000; Assert.True(!ok(At(lo)) && ok(At(hi)), "前提：端の 2 点");
            for (int i = 0; i < 24; i++) { double mid = System.Math.Sqrt(lo * hi); if (ok(At(mid))) hi = mid; else lo = mid; }
            return hi;
        }
        double food = From(x => x.Food >= full * (1 - 1e-6)), learn = From(x => x.Learned > 0);
        Assert.True(learn / food is > 1.9 and < 2.1, $"学費を買い始める手元 {learn:G6}÷今月の食を満たす手元 {food:G6}＝{learn / food:F3}（食べた割合 {full:F3}）");
        Is(0, At(1.5 * food).Learned, "翌月の食の半分までしか無い手元で学べた割合");
    }

    /// <summary>学ぶ月数を 0 にすると、学費が 0 になるのであって、道が閉じるのではない：教える人が居ない州でも、入ろうとする人が全員入る。突然変異：学ぶ量 0 の時に買えた割合を 1 にする行を消す→0 人で赤。</summary>
    [Fact]
    public void 学ぶ月数が0なら学費なしで入る()
    {
        var (w, r) = Board(study: false, readyTeachers: false); var tech = r.Pops[r.MeritToIndex]; double t0 = tech.Size; Run(w, r);
        Is(0, r.Markets[Catalog.EducationId].LastSold, "前提：教える量"); Is(1, r.EntryDesk!.Bought[0], "学べた割合"); Meritocracy.EnterProfessions(r, w); Is(Month * 25 / 3, tech.Size - t0, "技師へ移った人");
    }

    /// <summary>取り分けた学費は、贅沢の割り当てが引く〈先に決まった払い〉に入る＝同じ稼ぎを学費と贅沢に二重に使わない。工場労働者の先月の稼ぎ 200・必需の払い 0 の盤：贅沢はどの財も (200−学費)÷200 倍、払いの和は同じ。
    /// 突然変異：〈先に決まった払い〉に足さない→贅沢が赤・学費を PaidPerMonth に載せない→払いが赤。</summary>
    [Fact]
    public void 学費は払いに載り贅沢の割り当てから引かれる()
    {
        var (w, r) = Board(); var (w0, r0) = Board(study: false); var k = r.Pops[r.MeritFromIndex]; var k0 = r0.Pops[r0.MeritFromIndex];
        foreach (var x in new[] { r, r0 })
        {
            foreach (var g in x.Goods) { if (!LuxuryResidual.IsResidualGood(g, g.Tier == GoodTier.Service)) x.Markets[g.Id].PopBought = null; else if (g.Tier == GoodTier.Luxury) x.Markets[g.Id].Stock = 1e9; }
            x.Markets[Catalog.EducationId].LastRation = new Share(1);
        }
        double monopoly = EconomyStep.BuyerWedge(r, w.Coef, Catalog.EducationId, true).stateMonop, fee = Month * 25 / 3 * AdultShare(k) * w.Coef.EduPerChild * 48 * Price * (1 + monopoly);
        Run(w, r); Run(w0, r0); Is(1, r.EntryDesk!.Bought[0], "前提：学費は全部買えた");
        int seen = 0;
        foreach (var g in r.Goods)
            if (g.Tier == GoodTier.Luxury && r0.Markets[g.Id].PopBought?[k.ClassId] is > 1e-6 and var q0) { seen++; Is(1 - fee / 200, r.Markets[g.Id].PopBought![k.ClassId] / q0, $"{g.Name} の買った量の比"); }
        Assert.True(seen >= 2, $"前提：贅沢の財が {seen}"); Assert.InRange(fee, 0.1, 2); Is(k0.PaidPerMonth.Value, k.PaidPerMonth.Value, "払い＝学費が増えた分だけ贅沢が減る", 1e-3 * fee);
        Is(k0.RemainingBudget + k0.PaidPerMonth.Value, k.RemainingBudget + k.PaidPerMonth.Value, "残り＋払い", 1e-6);
    }

    /// <summary>先月から教える人が居ない州：学費の要る道は閉じ、職人から技師への道だけが、払い 0 で開く。職人→教師・官僚・医者は学費が要るので、職人の票は全部技師へ行く。職がある職人（失業 0・x 1 以上）も出し手に入る。
    /// 突然変異：職人→技師に学費を掛ける→赤・職人→ほかの職を無料にする→赤・商人を無料にする→赤・職がある職人を外す→赤。</summary>
    [Fact]
    public void 教える人が居なければ職人から技師への道だけが開く()
    {
        var (w, r) = Board(readyTeachers: false); var (w0, r0) = Board(study: false, readyTeachers: false);
        foreach (var x in new[] { r, r0 })
        {
            foreach (int i in SocialBoards.Pros(x)) { if (i == x.TeacherPopIndex) continue; x.Pops[i].EarnedPerMonth = new MoneyPerMonth(90); if (x == r) SocialBoards.Open(x, i, 20); }   // 1 人 9＝職人（1 人 3）から見て x 2・工場労働者から見て x 3
            foreach (int i in new[] { x.ArtisanPopIndex, x.MerchantPopIndex }) x.Pops[i].Literacy = 0.5;
            x.Markets[Catalog.EducationId].LastRation = new Share(0);
        }
        Run(w, r); Run(w0, r0);
        var a = r.Pops[r.ArtisanPopIndex]; Is(0, a.UnemploymentRate.Value, "前提：職人の失業");
        // 手を挙げる人：工員 20×2÷3・職人 5÷2・商人 5÷2（商人の先月の稼ぎも 1 人 3）。職人の票は全部技師へ、ほかの 2 つは席の同じ 3 職へ 3 分の 1 ずつ
        double each = (40.0 / 3 + 2.5) / 3, want = Month * 2.5 * 50 / (2.5 + each + 50); int[] pro = SocialBoards.Pros(r); double[] before = pro.Select(i => r.Pops[i].Size).ToArray();
        Is(want, r.EntryDesk!.Plan[4], "職人から技師へ"); Is(0, r.EntryDesk.Plan[6], "職人から官僚へ（入ろうとする人）"); Is(want / 3, r.EntryDesk.Plan[8], "商人から技師へ（入ろうとする人）"); Is(Month * 2.5 / 3 * 50 / (each + 50), r.EntryDesk.Plan[10], "商人から官僚へ（入ろうとする人）");
        Is(0, r.EntryDesk.Bought.Sum(), "学べた割合"); Is(0, r.Markets[Catalog.EducationId].LastSold, "前提：教える量 0");
        Is(0, r.EntryDesk.Study(1, w.Coef), "職人の学びの量"); Assert.Equal(ArtisanPaid(false), ArtisanPaid(true));   // 職人の払いは、学費の無い世界と同じ
        Meritocracy.EnterProfessions(r, w);
        Is(want, r.Pops[pro[0]].Size - before[0], "技師の増え"); for (int j = 1; j < 4; j++) Is(0, r.Pops[pro[j]].Size - before[j], $"{r.Pops[pro[j]].ClassName}の増え"); Is(10 - want, a.Size, "職人");

        // 職人だけが字を読める盤の、職人の今月の払い（読める工場労働者が並ぶと、その人たちが学費を取り分けて日用の財を買い控える分が、職人の払いにも響く）
        static double ArtisanPaid(bool study)
        {
            var (w, r) = Board(study: study, readyTeachers: false); Pop a = r.Pops[r.ArtisanPopIndex], k = r.Pops[r.MeritFromIndex]; a.Literacy = 0.5; k.Literacy = 0; r.Markets[Catalog.EducationId].LastRation = new Share(0);
            foreach (int i in SocialBoards.Pros(r)) if (i != r.TeacherPopIndex) { r.Pops[i].EarnedPerMonth = new MoneyPerMonth(90); SocialBoards.Open(r, i, 20); }
            Run(w, r); Assert.True(r.EntryDesk!.Plan[4] > 0.005 && r.EntryDesk.Plan[0] == 0, "前提：入ろうとするのは職人だけ"); return a.PaidPerMonth.Value;
        }
    }

    /// <summary>毎月入る：3 か月とも技師が増え、教育の売上が立つ。作業欄は四半期末の月だけ社会移動まで開いている。突然変異：四半期末の月だけに買う→赤。</summary>
    [Fact]
    public void 毎月買って毎月移る()
    {
        var (w, r) = Board(); var tech = r.Pops[r.MeritToIndex];
        for (int m = 0; m < 3; m++)
        {
            if (m > 0) { foreach (var p in r.Pops) p.LastEarnedPerMonth = new MoneyPerMonth(ReferenceEquals(p, r.Pops[r.MeritFromIndex]) ? 2 * p.Size : ReferenceEquals(p, tech) ? 6 * p.Size : 3 * p.Size); SocialBoards.Open(r, r.MeritToIndex, 20); Ready(r); }
            double t0 = tech.Size; w.IsQuarterEndMonth = m == 2; Run(w, r); Assert.True(r.EntryDesk!.Bought[0] > 0, $"{m + 1} か月目に学びを買っていない");
            Meritocracy.EnterProfessions(r, w); Assert.InRange(tech.Size - t0, 0.5 * Month * 25 / 3, 1.1 * Month * 25 / 3); Assert.Equal(m == 2, r.EntryDesk.IsOpenFor(w));
        }
        Meritocracy.Step(w, w.Coef); Assert.False(r.EntryDesk!.IsOpenFor(w));
    }

    /// <summary>月の途中で出し手が徴兵された：残った読める人の数まで移し、払いは戻さない。人数も読める人の和も負にならない。持ち主が替わった州の作業欄は読まない。</summary>
    [Fact]
    public void 徴兵で減った出し手は残った読める人まで移る()
    {
        var (w, r) = Board(); Run(w, r); var k = r.Pops[r.MeritFromIndex]; var tech = r.Pops[r.MeritToIndex]; double planned = r.EntryDesk!.Heads(0, 0), t0 = tech.Size;
        k.Size = planned; k.Literacy = 0.25;   // 読める人は、入ろうとした人の 4 分の 1 だけ残った
        double read = ProfessionEntryTests.Readers(r), savings = k.Savings.Value;
        var other = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL).Nations[1].World;
        Meritocracy.EnterProfessions(r, other); Is(0, tech.Size - t0, "ほかの国の月の欄は読まない");
        Meritocracy.EnterProfessions(r, w);
        Is(planned / 4, tech.Size - t0, "技師へ移った人"); Is(planned * 3 / 4, k.Size, "残った工場労働者"); Is(0, k.Literacy, "残った人の識字"); Is(read, ProfessionEntryTests.Readers(r), "読める人の和"); Assert.True(savings > 0);
    }

    /// <summary>本国と植民地の州で、同じ盤なら入ろうとする人も、学べた割合も、移る人も同じ＝州の格を読まない。突然変異：植民地の学費を止める・無料にする→赤。</summary>
    [Fact]
    public void 州の格で学費を分けない()
    {
        (double[] Plan, double Bought, double Paid, double Moved) Of(RegionTier tier)
        {
            var (w, r) = Board(); r.Tier = tier; var tech = r.Pops[r.MeritToIndex]; Run(w, r); double t0 = tech.Size, sold = r.Markets[Catalog.EducationId].LastSold; Meritocracy.EnterProfessions(r, w);
            return ([.. r.EntryDesk!.Plan], r.EntryDesk.Bought[0], sold, tech.Size - t0);
        }
        var a = Of(RegionTier.Core); var b = Of(RegionTier.Colonial);
        Assert.Equal(a.Plan, b.Plan); Is(1, a.Bought, "前提：本国は全部学べた"); Is(a.Bought, b.Bought, "学べた割合"); Is(a.Paid, b.Paid, "売れた教育"); Is(a.Moved, b.Moved, "移った人"); Assert.True(a.Moved > 0.01);
    }

    /// <summary>短い実走：8 四半期、9 国の人数・稼ぎ・就学・貯蓄に非有限も負の人数も無く、国の不変条件（お金と人口）が毎月通り、学費の要る入りが実際に起きる。保存して読み直した世界は、四半期の途中からでも同じビットで進む。</summary>
    [Fact]
    public void 実走で数の形が壊れず保存の往復も同じ()
    {
        MultiNationSim New() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);
        var sim = New(); double study = 0;
        for (int d = 0; d < 8 * Calendar.DaysPerQuarter + 40; d++)
        {
            sim.StepDay();
            if (!Calendar.IsMonthEndDay(d % Calendar.DaysPerQuarter)) continue;
            foreach (var r in sim.Nations.SelectMany(n => n.World.Regions))
            {
                foreach (var p in r.Pops) Assert.True(double.IsFinite(p.Size + p.Savings.Value + p.EarnedPerMonth.Value + p.EducationFill + p.Literacy) && p.Size >= 0 && p.Literacy is >= 0 and <= 1, $"日 {d} {r.Name} {p.ClassName}：人数 {p.Size:R}・貯蓄 {p.Savings.Value:R}・識字 {p.Literacy:R}");
                if (r.EntryDesk is { } k) { Assert.True(k.Plan.Concat(k.Seats).Concat(k.X).Concat(k.Bought).All(double.IsFinite)); Assert.All(k.Bought, b => Assert.InRange(b, 0, 1)); study += k.Bought.Sum(); }
            }
        }
        Assert.True(study > 0, "前提：学費を買った州が 1 つも無い");
        using var ms = new System.IO.MemoryStream(); SaveGame.Save(sim, ms); ms.Position = 0; var back = SaveGame.Load(ms);
        for (int d = 0; d < 60; d++) { sim.StepDay(); back.StepDay(); }
        var a = sim.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value, p.Literacy)).ToArray();
        Assert.Equal(a, back.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value, p.Literacy)).ToArray());
    }
}
