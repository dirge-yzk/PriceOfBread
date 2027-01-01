using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>〔線 fx/loankeep〕銀行の貸しの取り立て（Credit.MoveLoans）は、持ち手の貯蓄のうち、翌月の食の代金と次の税を残した余りまで。取り残した分は貸しの残高に残る。事前登録 measurements/fx_loankeep_20270101_prereg.txt [3]。
/// 盤＝仏の開幕の首都の州（パリ）。食の 8 財を全て同じ値 0.5（上乗せ 0）で棚に十分に置く＝層の食の代金は 0.5×Σ主食 BaseNeed×人数（農家の層を除く・試験の手の式）。</summary>
public class LoanKeepTests
{
    const double Px = 0.5, Invest = 0.05;
    static readonly int[] Foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];

    sealed class Board
    {
        public World W = null!; public Region R = null!; public Pop Cap = null!;
        public Bank Bank => W.Bank!;
        public double Food(Pop p) => Px * R.Goods.Where(g => g.Nutrition > 0 && g.Tier == GoodTier.Staple && g.BaseNeed > 0).Sum(g => g.BaseNeed) * p.Size;
        /// <summary>貸しを <paramref name="loans"/> に置き、<paramref name="ask"/> を請求する。返り値＝貸しの減り。</summary>
        public double Recall(double ask, double loans) { Bank.Loans = new MoneyStock(loans); Move(-ask); return loans - Bank.Loans.Value; }
        public void Move(double delta) => Credit.MoveLoans(W, Bank, delta, () => [.. W.Regions.SelectMany(r => r.Pops)]);
    }

    /// <summary>税の無い盤。<paramref name="taxed"/>＝所得税 .10・累進税 .20・人頭税の段 .5・土地税 .30、支配の配り 0.5／0.4・行政の足り .5（届き .705＋領主の取り分 .195＝.9）・資本家の稼ぎ 40F・地代 F。</summary>
    static Board New(bool taxed = false)
    {
        var w = new Simulation(NationConfig.France().ToScenario(41), new NullAgent()).World; var r = w.Region; var c = w.Coef;
        c.MerchantMargin = 0; r.StateMonopolyMargins = null; r.InsuranceCoverage = 0; r.SoldierPayBudget = 0;
        r.Producers.RemoveAll(p => Foods.Contains(p.GoodId) || (p.OwnerPopIndex >= 0 && p.Inputs.Count > 0 && !Catalog.IsLaborGood(p.GoodId) && p.GoodId != Catalog.HealthcareId));   // 投入を買う作り手と食の作り手を消す＝持ち主の予算から注文が出ない
        foreach (var g in r.Goods) if (g.Id != Catalog.LaborId && g.Id != Catalog.FarmLaborId) r.Markets[g.Id].Stock = 1e9;
        foreach (var id in Foods) { r.Markets[id].Price = Px; r.Markets[id].TargetStock = 100; }
        Assert.True(r.InvestorPopIndex >= 0 && c.IndInvestmentFrac.Value == Invest && w.Bank is not null, "前提：首都に投資家が居て、投資の枠は貯蓄の .05・銀行が在る");
        var b = new Board { W = w, R = r, Cap = r.Pops[r.InvestorPopIndex] };
        Assert.True(b.Cap.ClassId == PopClass.Capitalist && b.Cap.Size > 0 && b.Cap.IsModernElite && b.Cap.IsCommoner, "前提：投資家は資本家の層");
        w.FiscalEnabled = true; w.TaxRate = default; w.ProgressiveTax = w.PollTax = w.LandTax = 0; c.TaxConsentWeight = 0; w.Polity = Polity.Republic;
        if (!taxed) return b;
        double f = b.Food(b.Cap);
        w.TaxRate = new Share(0.10); w.ProgressiveTax = 0.20; w.PollTax = 0.5; w.LandTax = 0.30;
        r.Rule = [0.5, 0.4, 0.0, 0.0]; r.AdminFill = 0.5; Assert.Contains(r.Pops, p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9);
        b.Cap.EarnedPerMonth = new MoneyPerMonth(40 * f); b.Cap.LandRentPerMonth = new MoneyPerMonth(f); b.Cap.LandTaxBasisAdjPerMonth = default;
        return b;
    }
    /// <summary>税の在る盤の、資本家の次の税（手の式）。</summary>
    static double TaxOf(Board b) => 0.9 * (0.30 * b.Cap.EarnedPerMonth.Value + 0.30 * b.Cap.LandRentPerMonth.Value + 0.5 * b.W.Coef.PollTaxRate * b.W.CostPriceLevel * b.Cap.Size);
    static void Near(double want, double got, double scale, string what, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * scale, $"{what}：手の数 {want:R}・実際 {got:R}");

    [Theory, InlineData(10, 4, 6), InlineData(4, 4, 0), InlineData(3, 4, 0), InlineData(0, 0, 0), InlineData(double.NaN, 4, 0), InlineData(4, double.NaN, 0), InlineData(4, double.PositiveInfinity, 0)]
    public void 門1_余りは残す額を越える分だけで負と数でない値は0(double savings, double hold, double want)
    {
        var p = new Pop { Savings = new MoneyStock(savings) };
        Assert.Equal(want, Credit.Recallable(p, hold));
    }

    /// <summary><paramref name="capital"/> 偽＝投資の枠が引かれない州：食の代金は枠で割らずに残す。</summary>
    [Theory, InlineData(false, true), InlineData(true, true), InlineData(false, false), InlineData(true, false)]
    public void 門2_大きい請求でも翌月の食の代金と次の税が残る(bool taxed, bool capital)
    {
        var b = New(taxed); b.R.CapitalEnabled = capital; double f = b.Food(b.Cap), hold = f / (capital ? 1 - Invest : 1) + (taxed ? TaxOf(b) : 0), x = 3 * f;
        if (taxed) Assert.True(TaxOf(b) > 5 * f, "前提：税は食の代金より大きい");
        b.Cap.SetSavings(hold + x); b.Bank.Loans = new MoneyStock(100 * f); double base0 = b.W.BaseMoney.Value;
        double got = b.Recall(50 * f, 100 * f);
        Near(x, got, hold, "取り立てた額"); Near(hold, b.Cap.Savings.Value, hold, "手元に残った額");
        Near(base0, b.W.BaseMoney.Value, Math.Abs(base0) + 100 * f, "基礎の貨幣", 1e-12);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void 門3_余りより小さい請求はそのまま取る(bool taxed)
    {
        var b = New(taxed); double f = b.Food(b.Cap), hold = f / (1 - Invest) + (taxed ? TaxOf(b) : 0);
        b.Cap.SetSavings(hold + 3 * f);
        Near(2 * f, b.Recall(2 * f, 100 * f), hold, "取り立てた額"); Near(hold + f, b.Cap.Savings.Value, hold, "手元に残った額");
    }

    [Theory, InlineData(false, 0.99), InlineData(true, 0.99), InlineData(true, 0.0)]
    public void 門4_残す額に届かない手元からは取らない(bool taxed, double part)
    {
        var b = New(taxed); double f = b.Food(b.Cap), s = part * (f / (1 - Invest) + (taxed ? TaxOf(b) : 0));
        b.Cap.SetSavings(s);
        Assert.Equal(0.0, b.Recall(50 * f, 100 * f)); Assert.Equal(s, b.Cap.Savings.Value);
    }

    /// <summary>取り立ての後に徴収と州の 1 か月を通す。対照：手元が空の盤は食べられず、食の代金ちょうどの盤は投資の枠の分だけ足りない（.95）。</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void 門5_取り立ての後の月に税を払い切って食べ切る(bool taxed)
    {
        double Fill(Board b)
        {
            if (taxed)
            {
                var book = Fiscal.TaxBook.Of(b.W, b.W.Coef); int i = book.Scan.Pops.IndexOf(b.Cap);
                Near(TaxOf(b), book.Claims[i].Claims, TaxOf(b), "請求の表"); if (b.Cap.Savings.Value > 0) Assert.True(book.PayRateOf(i) >= 1 - 1e-12, $"税の払える率 {book.PayRateOf(i):R}");
                Fiscal.Collect(b.W, b.W.Coef, book);
            }
            EconomyStep.Run(b.R, b.W.Coef, 1.0, b.W.Bank, b.W); return b.Cap.FoodMet / b.Cap.FoodNeed;
        }
        var a = New(taxed); double f = a.Food(a.Cap); a.Cap.SetSavings(200 * f); a.Recall(500 * f, 1000 * f);
        Near(1, Fill(a), 1, "取り立ての後の食の充足", 1e-6);
        var none = New(taxed); none.Cap.SetSavings(0); Assert.True(Fill(none) < 0.8, "対照：手元が空の盤が食べられた");
        var bare = New(taxed); bare.Cap.SetSavings(f + (taxed ? TaxOf(bare) : 0)); Near(1 - Invest, Fill(bare), 1, "対照：食の代金だけを残した盤の充足", 1e-6);
        var off = New(taxed); off.R.CapitalEnabled = false; off.Cap.SetSavings(f + (taxed ? TaxOf(off) : 0)); Near(1, Fill(off), 1, "投資の枠が引かれない州：食の代金だけを残した盤の充足", 1e-6);
    }

    /// <summary>首都に投資家の番号が無い盤：国の全ての層から、余りの比で取る。貧しい層＝食の代金の 1.2 倍・豊かな層＝10 倍・ほかは 0。請求は余りの和の .9。
    /// 税の在る盤＝所得税 .10・人頭税の段 .5・十分の一税 .05。貧しい層は届き .9 と十分の一税、豊かな層（貴族＝領主その人）は届き .705 の所得税だけ。</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void 門6_投資家の居ない首都では余りの比で取り貧しい層の食の代金と税を割らない(bool taxed)
    {
        var b = New(); b.W.FiscalEnabled = taxed; b.R.InvestorPopIndex = -1;
        foreach (var p in b.W.AllPops()) p.SetSavings(0);
        var poor = b.R.Pops.First(p => p.ClassName == "工場労働者"); var rich = b.R.Pops.First(p => p.ClassName == "貴族"); double fp = b.Food(poor), fr = b.Food(rich);
        double tp = 0, tr = 0;
        if (taxed)
        {
            b.W.TaxRate = new Share(0.10); b.W.PollTax = 0.5; b.R.Rule = [0.5, 0.4, 0.0, 0.0]; b.R.AdminFill = 0.5; poor.EarnedPerMonth = new MoneyPerMonth(2 * fp); rich.EarnedPerMonth = new MoneyPerMonth(3 * fr);
            Near(0.05, Fiscal.TitheNow(b.W, b.W.Coef).Rate, 1, "前提：十分の一税の率"); Assert.Same(rich, b.R.Pops.First(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9));
            tp = 0.9 * (0.10 * 2 * fp + 0.5 * b.W.Coef.PollTaxRate * b.W.CostPriceLevel * poor.Size) + 0.05 * 2 * fp; tr = 0.705 * 0.10 * 3 * fr;
        }
        Assert.True(fp > 0 && fr > 0); poor.SetSavings(1.2 * fp + tp); rich.SetSavings(10 * fr + tr);
        double rooms = 0.2 * fp + 9 * fr; b.Bank.Loans = new MoneyStock(100 * rooms); double base0 = b.W.BaseMoney.Value, got = b.Recall(0.9 * rooms, 100 * rooms);
        Near(base0, b.W.BaseMoney.Value, Math.Abs(base0) + 100 * rooms, "基礎の貨幣", 1e-12);
        Near(0.9 * rooms, got, rooms, "取り立てた額の和"); Near(1.02 * fp + tp, poor.Savings.Value, fp, "貧しい層の残り"); Near(1.9 * fr + tr, rich.Savings.Value, fr, "豊かな層の残り");
        got = b.Recall(100 * rooms, 100 * rooms);
        Near(0.1 * rooms, got, rooms, "残りの余りの和"); Near(fp + tp, poor.Savings.Value, fp, "貧しい層の食の代金と税"); Near(fr + tr, rich.Savings.Value, fr, "豊かな層の食の代金と税");
    }

    /// <summary>先月の稼ぎが 0＝貸しの目標は 0（信頼にも金利にも依らない）。1 日の請求は残高×.05÷30。<paramref name="spare"/>＝余り÷残高：.005 は 1 日分より多く 10 日分より少ない（縛る）・1 は縛らない。</summary>
    [Theory, InlineData(0.005), InlineData(1.0)]
    public void 門7_10日を1歩でも10歩でも取る額は同じ(double spare)
    {
        double Take(int steps, int days)
        {
            var b = New(); double f = b.Food(b.Cap), loans = 100 * f; b.Cap.LastEarnedPerMonth = default; b.Cap.SetSavings(f / (1 - Invest) + spare * loans); b.Bank.Loans = new MoneyStock(loans);
            for (int i = 0; i < steps; i++) Credit.Step(b.W, b.W.Coef, null, days);
            return (loans - b.Bank.Loans.Value) / loans;
        }
        double once = Take(1, 10), want = spare < 0.01 ? spare : 1 - Math.Pow(1 - 0.05 / 30, 10);
        Near(want, once, 1, "1 歩"); Near(want, Take(10, 1), 1, "10 歩");
    }

    [Fact]
    public void 門8_払えなかった分は残高に残り貯蓄が戻った歩で請求される()
    {
        var b = New(); double f = b.Food(b.Cap), loans = 100 * f, hold = f / (1 - Invest), s = 0.05 / 30; b.Cap.LastEarnedPerMonth = default; b.Bank.Loans = new MoneyStock(loans);
        b.Cap.SetSavings(0); Credit.Step(b.W, b.W.Coef); Assert.Equal(loans, b.Bank.Loans.Value); Assert.Equal(0.0, b.Cap.Savings.Value);
        b.Cap.SetSavings(hold + 0.25 * s * loans); Credit.Step(b.W, b.W.Coef); Near((1 - 0.25 * s) * loans, b.Bank.Loans.Value, f, "4 分の 1 だけ払えた歩の残高");
        b.Cap.SetSavings(hold + f); Credit.Step(b.W, b.W.Coef); Near((1 - 0.25 * s) * (1 - s) * loans, b.Bank.Loans.Value, f, "手元が戻った歩の残高");
    }

    [Theory, InlineData(0.0), InlineData(50.0)]
    public void 門9_貸し増しは手元の額に依らない(double hand)
    {
        var b = New(true); double f = b.Food(b.Cap); b.Cap.SetSavings(hand * f); b.Bank.Loans = new MoneyStock(f); b.Move(7 * f);
        Assert.Equal((new MoneyStock(f) + new MoneyStock(7 * f)).Value, b.Bank.Loans.Value); Near((hand + 7) * f, b.Cap.Savings.Value, (hand + 7) * f, "貯蓄", 1e-12);
    }
}
