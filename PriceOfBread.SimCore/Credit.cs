namespace PriceOfBread.SimCore;

public static class Credit
{
    private const double HeatClampMax = 1.5;

    public static void Step(World w, Coefficients c, double? monthNominalGdp = null, int days = 1)
    {
        var bank = w.Bank;
        if (bank is null) return;

        bank.Gold = GoldOf(w, c, bank);

        List<Pop>? popsLazy = null;
        List<Pop> Pops()
        {
            if (popsLazy is null)
            {
                popsLazy = [];
                foreach (var r0 in w.Regions) popsLazy.AddRange(r0.Pops);
            }
            return popsLazy;
        }
        double bondLoss = w.FiscalEnabled ? c.BondLossConfWeight * Math.Max(0, 1.0 - w.BondPrice) * PoliticalQuantities.Clamp01(Calendar.ToGdpYear(w.GovDebt, new MoneyPerYear(Math.Max(1.0, Calendar.PerMonthToPerYear(monthNominalGdp ?? w.NominalGdpPerMonth.Value)))).Value) : 0;
        double overheatFragility = c.OverheatFragility * Math.Max(0, bank.Heat - c.OverheatFragilityThreshold);
        double targetConf = PoliticalQuantities.Clamp01(1.0 - bondLoss - overheatFragility);   // 目標を下げるのは国債の評価損と過熱の脆さだけ（(1663) 不満度・景気後退・財政の不足・負債デフレの倍率は消した＝台帳 A058）
        double div = Calendar.DaysPerMonth;
        double spd = (targetConf < bank.Confidence ? c.PanicSpeed : c.ConfidenceSpeed) / div;
        if (days > 1) spd = Calendar.OverSteps(spd, days);
        double confStart = bank.Confidence;
        bank.Confidence = PoliticalQuantities.Clamp01(PoliticalQuantities.Toward(bank.Confidence, targetConf, spd));
        double confL = days > 1 ? 0.5 * (confStart + bank.Confidence) : bank.Confidence;

        var t = TargetLoans(w, c, bank, bank.Gold, confL);
        double maxLoans = t.MaxLoans, repayable = t.Repayable, effMaxLoans = t.EffMaxLoans, targetLoans = t.Target;
        var home = w.Region;
        if (Instruments.On) { Instruments.CreditCap(w, t.ReserveCap, repayable, days); Instruments.InvfinCredit(w, 0); }
        bank.Heat = maxLoans > 1e-9 ? PoliticalQuantities.ClampOr(bank.Loans.Value / maxLoans, 0, HeatClampMax, 0) : 0;
        if (w.Explain is { } exCredit)
        {
            exCredit.Reset("CreditTarget");
            exCredit.Add("CreditTarget", "与信の上限（準備×信用乗数と返せる額の小さい方）", maxLoans);
            exCredit.Add("CreditTarget", "最後の貸し手の準備拡張", effMaxLoans - maxLoans);
            exCredit.Add("CreditTarget", "銀行の信頼（ミンスキー）", effMaxLoans * confL - effMaxLoans);
            exCredit.Add("CreditTarget", "政策金利（貸出意欲）", targetLoans - effMaxLoans * confL);
        }
        double adjSpd = c.CreditAdjustSpeed / div;
        if (days > 1) adjSpd = Calendar.OverSteps(adjSpd, days);
        MoveLoans(w, bank, adjSpd * (targetLoans - bank.Loans.Value), Pops);

        if (Instruments.On) Instruments.InvfinCredit(w, 1);
        double loanRate = w.LoanRatePerYear.Value;
        if (loanRate > 1e-12 && bank.Loans.Value > 1e-9)
        {
            double interestDue = Calendar.PerYearToPerDay(bank.Loans.Value * loanRate) * days;
            double paid;
            Pop? borrower = null;
            if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
            {
                borrower = home.Pops[home.InvestorPopIndex];
                double profitDaily = Calendar.PerMonthToPerDay(Math.Max(0, (borrower.EarnedPerMonth - borrower.PaidPerMonth).Value)) * days;
                paid = Math.Min(interestDue, Math.Min(profitDaily, Math.Max(0, borrower.Savings.Value)));
            }
            else
            {
                var pops = Pops();
                double tot = 0, profitTot = 0;
                foreach (var p in pops) { tot += Math.Max(0, p.Savings.Value); profitTot += Math.Max(0, (p.EarnedPerMonth - p.PaidPerMonth).Value); }
                paid = Math.Min(interestDue, Math.Min(Calendar.PerMonthToPerDay(profitTot) * days, tot));
            }
            double unpaidInterest = interestDue - paid;
            double capitalized = c.InterestCapitalization.Value > 0 && unpaidInterest > 1e-12 ? c.InterestCapitalization.Value * unpaidInterest : 0;
            if (Instruments.On) Instruments.InvfinInterest(w, paid, capitalized);
            if (paid > 0 || capitalized > 0)
            {
                var pops = Pops();
                var held = new List<double>(pops.Count); double heldSum = 0;
                foreach (var p in pops) { double h = Math.Max(0, ReferenceEquals(p, borrower) ? p.Savings.Value - paid : p.Savings.Value); held.Add(h); heldSum += h; }
                var weights = heldSum > 1e-9 ? held : null;
                if (paid > 0) World.Transfer((w, borrower is not null ? [borrower] : pops), (w, pops, weights), paid);
                if (capitalized > 0) World.Transfer((null, null), (w, pops, weights), capitalized, outside: World.Outside.Credit);
            }
        }
    }

    /// <summary>(1712) 準備＝基礎貨幣×(1−退蔵率)（退蔵率は信頼が下がると上がる）。月の歩（Step）と開幕の解き（Simulation.SolveOpeningStockCredit）が同じこの 1 本を呼ぶ。</summary>
    internal static MoneyStock GoldOf(World w, Coefficients c, Bank bank)
    {
        double hoardRaw = c.CurrencyHoldingRatio.Value * (1.0 + c.HoardPanicWeight * (1.0 - bank.Confidence));
        double hoardRatio = !double.IsFinite(hoardRaw) ? c.CurrencyHoldingRatio.Value : hoardRaw < 0 ? 0 : hoardRaw;   // 上限は置かない（設計思想⑧）・非有限は既定の退蔵率へ（否定形）
        return new MoneyStock(Math.Max(0, w.BaseMoney.Value) * (1.0 - hoardRatio));
    }

    /// <summary>(1712) 与信の目標の内訳。ReserveCap＝準備×(信用乗数−1)（金準備の縛りの後）・Repayable＝首都の投資家の年の所得×返せる年数・MaxLoans＝両者の小さい方・EffMaxLoans＝最後の貸し手の拡張の後・Target＝×信頼×貸出意欲。</summary>
    internal readonly record struct CreditTarget(double ReserveCap, double Repayable, double MaxLoans, double EffMaxLoans, double Target);

    /// <summary>(1712) 与信の目標（純関数・状態を書かない）。月の歩（Step）と開幕の解き（Simulation.SolveOpeningStockCredit）が同じこの 1 本を呼ぶ。危機の判定は今の過熱（bank.Heat）を読む。</summary>
    internal static CreditTarget TargetLoans(World w, Coefficients c, Bank bank, MoneyStock gold, double confL)
    {
        double appetite = PoliticalQuantities.Clamp01(1.0 - c.InterestRateEffect * w.InterestRate);
        double maxLoans = (gold * (c.CreditMultiplier - 1)).Value;
        if (c.GoldCoverCreditRestraint > 0 && w.OnGoldStandard && w.BroadMoney.Value > 1e-9 && w.GoldStandardLaw)
        {
            double gcCoverage = w.BaseMoney / w.BroadMoney;
            double gcFloor = c.GoldCoverMin.Value * (1.0 + c.GoldCoverCreditRestraint);
            if (gcFloor > 1e-9 && gcCoverage < gcFloor) maxLoans *= gcCoverage / gcFloor;
        }
        var home = w.Region;
        double repayable = double.PositiveInfinity;
        if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
            repayable = Calendar.PerMonthToPerYear(Math.Max(0, home.Pops[home.InvestorPopIndex].LastEarnedPerMonth.Value)) * c.CreditRepayableYears;
        double reserveCap = maxLoans;
        if (repayable < maxLoans) maxLoans = repayable;
        bool crisis = bank.Heat > c.LolrHeatTrigger;   // 最後の貸し手が立つのは与信の過熱だけ
        double lolrBoost = crisis && w.FiscalFundingRatio > c.LolrMinFunding ? c.LolrReserveBoost : 0;
        double effMaxLoans = maxLoans * (1.0 + lolrBoost);
        if (repayable < effMaxLoans) effMaxLoans = repayable;
        return new CreditTarget(reserveCap, repayable, maxLoans, effMaxLoans, effMaxLoans * confL * appetite);
    }

    /// <summary>(1712) 与信の増減 delta を動かす 1 本（貸しは負にならない・回収は持ち手の貯蓄まで）。貸しが預けを作る＝外（Outside.Credit）から首都の投資家へ（投資家がいなければ全ての POP へ貯蓄の比で）。月の歩と開幕の解きが同じこの 1 本を呼ぶ。</summary>
    internal static void MoveLoans(World w, Bank bank, double delta, Func<List<Pop>> popsOf)
    {
        if (bank.Loans.Value + delta < 0) delta = -bank.Loans.Value;
        var home = w.Region;
        if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
        {
            var inv = home.Pops[home.InvestorPopIndex];
            double lent = Math.Max(delta, -Math.Max(0, inv.Savings.Value));
            if (lent > 0) World.Transfer((null, null), (w, [inv], [1.0]), lent, outside: World.Outside.Credit);
            else if (lent < 0) World.Transfer((w, [inv]), (null, null, null), -lent, outside: World.Outside.Credit);
        }
        else
        {
            var pops = popsOf();
            var held = new List<double>(pops.Count); double heldSum = 0;
            foreach (var p in pops) { double h = Math.Max(0, p.Savings.Value); held.Add(h); heldSum += h; }
            double lent = Math.Max(delta, -heldSum);
            if (lent > 0) World.Transfer((null, null), (w, pops, held), lent, outside: World.Outside.Credit);
            else if (lent < 0) World.Transfer((w, pops), (null, null, null), -lent, outside: World.Outside.Credit);
        }
    }
}
