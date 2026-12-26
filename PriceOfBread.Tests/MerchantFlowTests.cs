using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 商人の行き来（工場労働者 ⇔ 商人）を両向きの式 1 本にした機構の番人。設計 root1224_merchentry.md §4 の甲。
/// 行き先の人数＝(M＋N)×E÷(E＋1.5×N×u)・四半期に差の 3% だけ動く・入りだけ元手の効き a(M＋N)÷(a(M＋N)＋D)。
/// M・N＝商人と工場労働者の人数・E＝商人の先月の手取りの総額・u＝工場労働者 1 人の先月の手取り・a＝工場労働者 1 人の純資産・D＝商人の荷の借り。
/// 期待は手の数（設計の〈手計算の盤〉）。エンジンの関数を期待に使わない。
/// </summary>
public class MerchantFlowTests
{
    private const double Rate = 0.03, Premium = 1.5;   // MiddleExitRatePerQuarter・PromotionPremium の既定を手で書く

    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(System.Math.Abs(want - got) <= tol, $"{what}：{got:R} ≠ 手の {want:R}");

    private static double Flow(double m, double n, double u, double sav, double owe, double debt, double earned)
    {
        var c = new Coefficients();
        Assert.Equal(Rate, c.MiddleExitRatePerQuarter.Value); Assert.Equal(Premium, c.PromotionPremium);
        var merchant = new Pop { Size = m, Savings = new MoneyStock(1000), Debt = new MoneyStock(debt) };
        var worker = new Pop { Size = n, Savings = new MoneyStock(sav * n), Debt = new MoneyStock(owe * n) };
        return Meritocracy.MerchantFlow(merchant, worker, earned, u * c.PromotionPremium, c.MiddleExitRatePerQuarter.Value);
    }

    /// <summary>設計の〈手計算の盤〉。突然変異：元手の効きを外す→1・8・9 行目／点の 1.5 を外す→2 行目／出にも元手を掛ける→3 行目／赤字の守りを外す→5 行目／空の商人を飛ばす→6 行目／借り 0 の守りを逆にする→7・8 行目。</summary>
    [Theory]
    [InlineData(10, 100, 2, 3, 0, 60, 60, 0.211538462)]     // 基本：行き先 18.333・差 8.333・元手の効き 330÷390
    [InlineData(10, 100, 2, 3, 0, 60, 30, 0.0)]             // 商人 1 人の手取りがちょうど点（3）
    [InlineData(10, 100, 2, 3, 0, 60, 15, -0.142857143)]    // 点の下＝出（元手は掛からない）
    [InlineData(10, 100, 2, 3, 0, 60, 0, -0.3)]             // 手取り 0＝出の率の全部
    [InlineData(10, 100, 2, 3, 0, 60, -29, -0.3)]           // 赤字の月は 0 と同じ
    [InlineData(0, 100, 2, 3, 0, 60, 60, 0.416666667)]      // 商人が 0 人でも、口座に手取りが在れば入る
    [InlineData(10, 100, 2, 3, 0, 0, 60, 0.25)]             // 借りが無ければ元手は要らない
    [InlineData(10, 100, 2, 0, 0, 0, 60, 0.25)]             // 借りも持ち金も無い
    [InlineData(10, 100, 2, 0, 0, 60, 60, 0.0)]             // 立て替える額が在るのに持ち金 0
    [InlineData(10, 100, 2, 8, 5, 60, 60, 0.211538462)]     // 持ち金 8 のうち 5 は借りた物＝純 3
    [InlineData(10, 100, 2, 1, 5, 60, 60, 0.0)]             // 借りが持ち金を超えた人は持ち金 0 と同じ
    [InlineData(10, 100, 0, 3, 0, 60, 60, 2.538461538)]     // 工場労働者の稼ぎ 0
    [InlineData(10, 0, 2, 3, 0, 60, 60, 0.0)]               // 工場労働者 0 人
    [InlineData(10, 0, 2, 3, 0, 60, 0, 0.0)]                // 分母 0
    [InlineData(0, 0, 0, 0, 0, 0, 0, 0.0)]                  // 誰も居ない
    public void 行き来は手計算の盤と合う(double m, double n, double u, double sav, double owe, double debt, double earned, double want)
        => Is(want, Flow(m, n, u, sav, owe, debt, earned), "商人の行き来", 5e-10);

    /// <summary>点のすぐ上と下で跳ばない・手取りが大きくても 1 四半期の入りは工場労働者の 3% を超えない（上限を置かずに式の形から）。</summary>
    [Fact]
    public void 点の近くで跳ばず入りは式の形から3分を超えない()
    {
        Is(0, Flow(10, 100, 2, 3, 0, 60, 30 * (1 + 1e-6)), "点のすぐ上", 1e-6); Is(0, Flow(10, 100, 2, 3, 0, 60, 30 * (1 - 1e-6)), "点のすぐ下", 1e-6);
        Assert.True(Flow(10, 100, 2, 3, 0, 60, 30 * (1 + 1e-6)) > 0 && Flow(10, 100, 2, 3, 0, 60, 30 * (1 - 1e-6)) < 0, "点の両側で向きが変わらない");
        double most = Flow(10, 100, 2, 3, 0, 0, 1e12);
        Assert.True(most <= Rate * 100 && most > 0.99 * Rate * 100, $"手取りが桁外れの時の入り {most:R} が 3 の手前に無い");
    }

    /// <summary>手取りが 0 の四半期が混じっても商人は消えない。平均の手取りは 60 のまま（止まる人数 20・合わせて 120 人）、<paramref name="period"/> 回に 1 回だけ 0。手の数は設計 §4 の 3。</summary>
    [Theory]
    [InlineData(5, 0, 19.04)] [InlineData(5, 60, 18.31)] [InlineData(5, 600, 13.65)]
    [InlineData(2, 0, 16.72)] [InlineData(2, 60, 15.26)] [InlineData(2, 600, 8.58)]
    public void 手取り0の四半期が混じっても商人は残る(int period, double debt, double want)
    {
        double m = 20, sum = 0; const int Q = 2000, Tail = 1000;
        for (int q = 0; q < Q; q++) { m += Flow(m, 120 - m, 2, 3, 0, debt, q % period == period - 1 ? 0 : 60.0 * period / (period - 1)); if (q >= Q - Tail) sum += m; }
        Is(want, sum / Tail, "商人の平均", 0.005);
    }

    // ---------------------------------------------------------------- 社会移動の 1 回（Meritocracy.Step）の中 ----------------------------------------------------------------

    /// <summary>商人 0 人の州で、入れば受ける月の流通の取り分がちょうど <paramref name="take"/> になる売り買い：家計がパンだけを 取り分÷4%÷値段 買う（ほかの財は家計が買わない）。</summary>
    internal static void HouseholdsBuy(Region r, double take)
    {
        foreach (var x in r.Markets) x.PopBought = null;
        var bread = r.Markets[Catalog.BreadId];
        bread.PopBought = [take / 0.04 / bread.Price * 0.25, take / 0.04 / bread.Price * 0.75];   // 2 つの階級に分けて置く＝階級の和で読む
    }

    /// <summary>入れば受ける取り分は、家計が買った量だけから数える：工場の材料・国・造幣に売れた量（<see cref="Market.LastSold"/>）と役務には取り分が付かない。手の数＝(パン 10×2＋衣料 5×4)×4%＝1.6。</summary>
    [Fact]
    public void 商人の居ない州の取り分は家計が買った量だけから数える()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var r = sim.Nations[0].World.Region; var c = sim.Nations[0].World.Coef;
        foreach (var x in r.Markets) { x.PopBought = null; x.LastSold = 1000; x.Price = 1; }
        Market bread = r.Markets[Catalog.BreadId], cloth = r.Markets[Catalog.ClothingId], school = r.Markets[Catalog.EducationId];
        bread.Price = 2; bread.PopBought = [4, 6]; cloth.Price = 4; cloth.PopBought = [0, 5]; school.Price = 7; school.PopBought = [100];
        Is(1.6, EconomyStep.VacantMerchantEarned(r, c), "取り分");
    }

    /// <summary>商人の行き来だけが動く州：英国の 1 つの州。工場労働者 100 人・1 人の手取り 2・純資産 3、商人 <paramref name="merchants"/> 人・手取りの総額 60・借り 60（0 人なら、入れば受ける取り分 60・借り 0＝荷の借りは州の人が負う）。ほかの層は 100 人・貴族と資本家は桁違いに豊か（1 人 5,000）。</summary>
    private static (World W, Region R, Pop Merchant, Pop Worker) Board(double merchants)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef; var off = new RatePerQuarter(0);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.PromotionSpeedPerQuarter = off; c.PettyEntryRatePerQuarter = off; c.JobSearchRatePerQuarter = off;
        c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off; c.UpperFallRatePerQuarter = off;
        var r = w.Regions.First(x => x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0 && x.InvestorPopIndex >= 0);
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i];
            p.Size = 100; p.SetSavings(p.Closed || i == r.InvestorPopIndex ? 500000 : 300); p.Debt = default; p.BondHoldings = default; p.SubsistenceValuePerMonth = default;
            p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(300);   // 中流は 1 人 3＝点＝出入り無し
        }
        Pop worker = r.Pops[r.MeritFromIndex], merchant = r.Pops[r.MerchantPopIndex];
        worker.SetSavings(800); worker.Debt = new MoneyStock(500); worker.EarnedPerMonth = worker.LastEarnedPerMonth = new MoneyPerMonth(200);
        merchant.Size = merchants; merchant.SetSavings(merchants > 0 ? 40 : 0); merchant.Debt = new MoneyStock(merchants > 0 ? 60 : 0); merchant.EarnedPerMonth = new MoneyPerMonth(merchants > 0 ? 400 : 0); merchant.LastEarnedPerMonth = new MoneyPerMonth(merchants > 0 ? 60 : 0);
        HouseholdsBuy(r, 60);
        var shelf = r.Markets[0]; shelf.Stock = 10; shelf.Price = 10; shelf.MerchantShare = new Share(1);   // 借り 60 は貯蓄 40 と店の荷 100 で覆える＝破産（MerchantBankruptcyTests）は起きない
        return (w, r, merchant, worker);
    }

    /// <summary>貴族と資本家がどれだけ豊かでも、工場労働者は店の代金を背負える分だけ入る（前の門＝〈1 人の純資産が州の平均以上〉なら 0 のまま）。人・貯蓄・借りは移るだけ。</summary>
    [Theory]
    [InlineData(10, 0.211538462)]
    [InlineData(0, 0.5)]   // 商人が 0 人の州も同じ式で開く（立て替える荷が無い＝元手の効き 1）
    public void 豊かな貴族の居る州でも入り人とお金は移るだけ(double merchants, double want)
    {
        var (w, r, merchant, worker) = Board(merchants);
        double total = r.Pops.Sum(p => p.Size), avg = r.Pops.Sum(p => System.Math.Max(0, (p.Savings - p.Debt).Value)) / total;
        Assert.True(3 < 0.01 * avg, $"前提：工場労働者の純資産 3 が州の平均 {avg:F0} の 1% の下に無い");
        double s0 = r.Pops.Sum(p => p.Savings.Value), d0 = r.Pops.Sum(p => p.Debt.Value), n0 = worker.Size;
        Meritocracy.Step(w, w.Coef);
        Is(want, merchant.Size - merchants, "商人の入り"); Is(want, n0 - worker.Size, "工場労働者の減り");
        Is(total, r.Pops.Sum(p => p.Size), "人数の和"); Is(s0, r.Pops.Sum(p => p.Savings.Value), "貯蓄の和", 1e-6); Is(d0, r.Pops.Sum(p => p.Debt.Value), "借りの和", 1e-6);
        Is((merchants > 0 ? 40 : 0) + 8 * want, merchant.Savings.Value, "商人が持って来た貯蓄（1 人 8）", 1e-7); Is((merchants > 0 ? 60 : 0) + 5 * want, merchant.Debt.Value, "商人が持って来た借り（1 人 5）", 1e-7);
        for (int i = 0; i < r.Pops.Count; i++) if (i != r.MerchantPopIndex && i != r.MeritFromIndex) Is(100, r.Pops[i].Size, $"動かない層 {r.Pops[i].ClassName}");
    }

    /// <summary>商人への入りは読み書きで人を選ばない：入った人は工場労働者の平均の識字を持って来て、残った工場労働者の識字は動かない（突然変異：入りを読み書きで選ぶ→赤）。</summary>
    [Fact]
    public void 入る人は読み書きで選ばれない()
    {
        var (w, r, merchant, worker) = Board(10); merchant.Literacy = 0.9; worker.Literacy = 0.3;
        Assert.True(w.Coef.PromotionLiteracySelection > 0, "前提：読み書きで選ぶ道の係数が 0 だと、選んでも選ばなくても同じになる");
        Meritocracy.Step(w, w.Coef);
        Is(0.3, worker.Literacy, "残った工場労働者の識字"); Is(0.887570621, merchant.Literacy, "商人の識字＝(10×0.9＋0.211538×0.3)÷10.211538");
    }

    /// <summary>点の下では中流の出の道で出る：人数は手の数・和は同じ・工場労働者だけが受け取るとは限らない。</summary>
    [Fact]
    public void 点の下では出て人とお金は移るだけ()
    {
        var (w, r, merchant, _) = Board(10); merchant.LastEarnedPerMonth = new MoneyPerMonth(15);
        double n0 = r.Pops.Sum(p => p.Size), s0 = r.Pops.Sum(p => p.Savings.Value), d0 = r.Pops.Sum(p => p.Debt.Value);
        Meritocracy.Step(w, w.Coef);
        Is(0.142857143, 10 - merchant.Size, "商人の出");
        Is(n0, r.Pops.Sum(p => p.Size), "人数の和"); Is(s0, r.Pops.Sum(p => p.Savings.Value), "貯蓄の和", 1e-6); Is(d0, r.Pops.Sum(p => p.Debt.Value), "借りの和", 1e-6);
    }

    /// <summary>同じ手取り 60 の州は、商人 0 人から始めても 60 人から始めても、1 人の手取りが点になる 20 人（合わせて 120 人）へ寄る＝片方向の錠でない。</summary>
    [Fact]
    public void ゼロ人からも多すぎる側からも同じ人数へ寄る()
    {
        double End(double start)
        {
            var (w, r, merchant, worker) = Board(start); worker.Size = 120 - start;
            for (int q = 0; q < 400; q++)
            {
                merchant.LastEarnedPerMonth = new MoneyPerMonth(60); merchant.Debt = default;
                worker.LastEarnedPerMonth = new MoneyPerMonth(2 * worker.Size);
                double back = merchant.Size + worker.Size;
                Meritocracy.Step(w, w.Coef);
                worker.Size += back - merchant.Size - worker.Size;   // 出た商人が別の職へ入った分を工場労働者へ戻す＝合わせて 120 人の盤に保つ
                for (int i = 0; i < r.Pops.Count; i++) if (i != r.MerchantPopIndex && i != r.MeritFromIndex) { r.Pops[i].Size = 100; r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(300); }
            }
            return merchant.Size;
        }
        Is(20, End(0), "0 人から", 0.02); Is(20, End(60), "60 人から", 0.02);
    }

    /// <summary>工場労働者が居ない州では商人へ入らない。農民が町へ出られれば（農奴の自由の割り 1）工場労働者が生まれ、次の回から商人が入る。農奴制（0）の間は閉じたまま＝法が閉じている。</summary>
    [Theory]
    [InlineData(0.0, false)]
    [InlineData(1.0, true)]
    public void 商人も工場労働者も0人の州は農民が町へ出ると開く(double serfFree, bool opens)
    {
        var (w, r, merchant, worker) = Board(0);
        worker.Size = 0; worker.SetSavings(0); worker.Debt = default; worker.EarnedPerMonth = worker.LastEarnedPerMonth = default;
        Meritocracy.Step(w, w.Coef);
        Assert.Equal(0.0, merchant.Size);
        var (rural, urban) = PopDecision.MigrationPair(r);
        Assert.Same(worker, urban); Assert.NotNull(rural);
        rural!.EarnedPerMonth = default;   // 現金の稼ぎの無い自給の農民
        PopDecision.Run(r, w.Coef, serfFree);
        Assert.Equal(opens, worker.Size > 1e-9);
        worker.LastEarnedPerMonth = new MoneyPerMonth(2 * worker.Size);
        Meritocracy.Step(w, w.Coef);
        Assert.Equal(opens, merchant.Size > 0);
    }

    /// <summary>セーブの往復：商人 0 人の州（家計の売り買いだけが在る）を書いて読んだ世界でも、次の社会移動の後の人数・貯蓄・借りがビットまで同じ＝入れば受ける取り分の材料がセーブに載っている。</summary>
    [Fact]
    public void 商人の居ない州の売り買いはセーブに載り往復の後も同じに人が入る()
    {
        var a = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL);
        a.StepQuarter();
        int at = a.Nations[0].World.Regions.FindIndex(x => x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0 && x.Pops[x.MeritFromIndex].Size > 1);
        Assert.True(at >= 0, "前提：工場労働者の居る州が無い");
        var m = a.Nations[0].World.Regions[at].Pops[a.Nations[0].World.Regions[at].MerchantPopIndex];
        m.Size = 0; m.SetSavings(0); m.Debt = default; m.EarnedPerMonth = m.LastEarnedPerMonth = default;
        Assert.True(EconomyStep.VacantMerchantEarned(a.Nations[0].World.Regions[at], a.Nations[0].World.Coef) > 0, "前提：家計が何も買っていない");
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(a, ms); ms.Position = 0;
        var b = SaveGame.Load(ms);
        Region ra = a.Nations[0].World.Regions[at], rb = b.Nations[0].World.Regions[at];
        Meritocracy.Step(a.Nations[0].World, a.Nations[0].World.Coef); Meritocracy.Step(b.Nations[0].World, b.Nations[0].World.Coef);
        Assert.True(ra.Pops[ra.MerchantPopIndex].Size > 1e-9, "前提：空の商人に人が入らない");
        for (int i = 0; i < ra.Pops.Count; i++)
        {
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(ra.Pops[i].Size), System.BitConverter.DoubleToInt64Bits(rb.Pops[i].Size));
            Assert.Equal(ra.Pops[i].Savings, rb.Pops[i].Savings); Assert.Equal(ra.Pops[i].Debt, rb.Pops[i].Debt);
        }
    }
}

/// <summary>merch_s の末尾の 7 列（商人の行き来）は、手の数と、社会移動の前後の人数の差に合う。</summary>
[Collection("Instruments")]
public class MerchantFlowInstrumentTests
{
    [Theory]
    [InlineData(60, 18.333333333, 0.211538462)]
    [InlineData(15, 5.238095238, -0.142857143)]
    public void 末尾の7列は手の数と合う(double settled, double target, double moved)
    {
        Assert.Equal(7, Instruments.MerchGoHeader.Split('\t').Length - 1);
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mgo_" + System.Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
            sim.StepQuarter();
            var w = sim.Nations[0].World; var c = w.Coef; var off = new RatePerQuarter(0);
            c.PromotionSpeedPerQuarter = off; c.PettyEntryRatePerQuarter = off; c.JobSearchRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.UpperFallRatePerQuarter = off;
            c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
            var before = new System.Collections.Generic.Dictionary<Region, double[]>();   // 上の StepQuarter の分が道の列に残っている＝差で読む
            foreach (bool colonial in new[] { false, true })
            {
                var r = w.Regions.First(x => x.Tier == RegionTier.Colonial == colonial && x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0);
                before[r] = Instruments.MerchStepGet(r).Route;
                Pop mt = r.Pops[r.MerchantPopIndex], wk = r.Pops[r.MeritFromIndex];
                mt.Size = 10; mt.SetSavings(40); mt.Debt = new MoneyStock(60); mt.LastEarnedPerMonth = new MoneyPerMonth(settled);
                wk.Size = 100; wk.SetSavings(800); wk.Debt = new MoneyStock(500); wk.LastEarnedPerMonth = new MoneyPerMonth(200);
                var shelf = r.Markets[0]; shelf.Stock = 10; shelf.Price = 10; shelf.MerchantShare = new Share(1);   // 借り 60 は貯蓄 40 と店の荷 100 で覆える＝破産は起きない
            }
            Meritocracy.Step(w, c);
            foreach (bool colonial in new[] { false, true })
            {
                var r = w.Regions.First(x => x.Tier == RegionTier.Colonial == colonial && x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0);
                double[] g = Instruments.MerchGoGet(r)!; var (route, _, _) = Instruments.MerchStepGet(r); string at = colonial ? "植民地格" : "本国格";
                Assert.Equal(settled, g[0], 9); Assert.Equal(2, g[1], 9); Assert.Equal(target, g[2], 8); Assert.Equal(330.0 / 390.0, g[3], 9);
                double inK = moved > 0 ? moved : 0, outK = moved < 0 ? -moved : 0;
                Assert.True(System.Math.Abs(10 + moved - r.Pops[r.MerchantPopIndex].Size) < 1e-8, $"{at} の商人 {r.Pops[r.MerchantPopIndex].Size:R}");
                double insIn = route[0] - before[r][0], insOut = route[3] - before[r][3];
                Assert.True(System.Math.Abs(insIn - inK) < 1e-8, $"{at} の計器の入り（merchPettyIn）{insIn:R} ≠ {inK:R}"); Assert.True(System.Math.Abs(insOut - outK) < 1e-8, $"{at} の計器の出（merchFallOut）{insOut:R} ≠ {outK:R}");
                Assert.True(System.Math.Abs(g[4] + g[5] + g[6] - outK) < 1e-8, $"{at} の出の行き先の和 {g[4] + g[5] + g[6]:R} ≠ {outK:R}");
                Assert.True(outK == 0 || g[4] + g[5] > 0, $"{at} の行き先に工場労働者も農民も無い");
            }
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
