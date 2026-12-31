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
        double maxLoans = t.MaxLoans, repayable = t.Repayable, targetLoans = t.Target;
        var home = w.Region;
        if (Instruments.On) { Instruments.CreditCap(w, t.ReserveCap, repayable, days); Instruments.InvfinCredit(w, 0); }
        bank.Heat = maxLoans > 1e-9 ? PoliticalQuantities.ClampOr(bank.Loans.Value / maxLoans, 0, HeatClampMax, 0) : 0;
        if (w.Explain is { } exCredit)
        {
            exCredit.Reset("CreditTarget");
            exCredit.Add("CreditTarget", "与信の上限（準備×信用乗数と返せる額の小さい方）", maxLoans);
            exCredit.Add("CreditTarget", "銀行の信頼（ミンスキー）", maxLoans * confL - maxLoans);
            exCredit.Add("CreditTarget", "政策金利（貸出意欲）", targetLoans - maxLoans * confL);
        }
        double adjSpd = c.CreditAdjustSpeed / div;
        if (days > 1) adjSpd = Calendar.OverSteps(adjSpd, days);
        MoveLoans(w, bank, adjSpd * (targetLoans - bank.Loans.Value), Pops);

        if (Instruments.On) Instruments.InvfinCredit(w, 1);
    }

    /// <summary>(1712) 準備＝基礎貨幣×(1−退蔵率)（退蔵率は信頼が下がると上がる）。月の歩（Step）と開幕の解き（Simulation.SolveOpeningStockCredit）が同じこの 1 本を呼ぶ。</summary>
    internal static MoneyStock GoldOf(World w, Coefficients c, Bank bank)
    {
        double hoardRaw = c.CurrencyHoldingRatio.Value * (1.0 + c.HoardPanicWeight * (1.0 - bank.Confidence));
        double hoardRatio = !double.IsFinite(hoardRaw) ? c.CurrencyHoldingRatio.Value : hoardRaw < 0 ? 0 : hoardRaw;   // 上限は置かない（設計思想⑧）・非有限は既定の退蔵率へ（否定形）
        return new MoneyStock(Math.Max(0, w.BaseMoney.Value) * (1.0 - hoardRatio));
    }

    /// <summary>(1712) 与信の目標の内訳。ReserveCap＝準備×(信用乗数−1)・Repayable＝首都の投資家の年の所得×返せる年数・MaxLoans＝両者の小さい方・Target＝×信頼×貸出意欲。</summary>
    internal readonly record struct CreditTarget(double ReserveCap, double Repayable, double MaxLoans, double Target);

    /// <summary>(1712) 与信の目標（純関数・状態を書かない）。月の歩（Step）と開幕の解き（Simulation.SolveOpeningStockCredit）が同じこの 1 本を呼ぶ。</summary>
    internal static CreditTarget TargetLoans(World w, Coefficients c, Bank bank, MoneyStock gold, double confL)
    {
        double appetite = PoliticalQuantities.Clamp01(1.0 - c.InterestRateEffect * w.InterestRate);
        double maxLoans = (gold * (c.CreditMultiplier - 1)).Value;
        var home = w.Region;
        double repayable = double.PositiveInfinity;
        if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
            repayable = Calendar.PerMonthToPerYear(Math.Max(0, home.Pops[home.InvestorPopIndex].LastEarnedPerMonth.Value)) * c.CreditRepayableYears;
        double reserveCap = maxLoans;
        if (repayable < maxLoans) maxLoans = repayable;
        return new CreditTarget(reserveCap, repayable, maxLoans, maxLoans * confL * appetite);
    }

    /// <summary>(1712) 与信の増減 delta を動かす 1 本（貸しは負にならない・回収は、持ち手の貯蓄のうち翌月の食の代金と次の税を残した余りまで＝<see cref="RecallRoom"/>。取り残した分は残高に残り、次の歩でまた請求される）。貸しが預けを作る＝外（Outside.Credit）から首都の投資家へ（投資家がいなければ全ての POP へ貯蓄の比で貸し、余りの比で回収する）。月の歩と開幕の解きが同じこの 1 本を呼ぶ。</summary>
    internal static void MoveLoans(World w, Bank bank, double delta, Func<List<Pop>> popsOf)
    {
        if (bank.Loans.Value + delta < 0) delta = -bank.Loans.Value;
        var home = w.Region;
        double lent = delta; List<double>? rooms = null;
        if (delta < 0)
        {
            double room = RecallRoom(w, out rooms);
            if (Instruments.On) Instruments.InvfinRecall(w, delta, room);
            lent = Math.Max(delta, -room);
        }
        if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
        {
            var inv = home.Pops[home.InvestorPopIndex];
            if (lent > 0) World.Transfer((null, null), (w, [inv], [1.0]), lent, outside: World.Outside.Credit);
            else if (lent < 0) World.Transfer((w, [inv]), (null, null, null), -lent, outside: World.Outside.Credit);
        }
        else
        {
            var pops = popsOf();
            var held = new List<double>(pops.Count);
            foreach (var p in pops) held.Add(Recallable(p, 0));
            if (lent > 0) World.Transfer((null, null), (w, pops, held), lent, outside: World.Outside.Credit);
            else if (lent < 0) World.Transfer((w, pops), (null, null, null), -lent, outside: World.Outside.Credit, fromWeights: rooms);
        }
    }

    /// <summary>層から取り立てられる額＝貯蓄のうち <paramref name="hold"/> を越える余り（負と数でない値は 0）。</summary>
    internal static double Recallable(Pop p, double hold) { double v = p.Savings.Value - hold; return v > 0 ? v : 0; }

    /// <summary>取り立てられる額の和：首都の投資家 1 層の余り。投資家がいなければ国の全ての層の余りの和（<paramref name="rooms"/>＝層ごと・州と POP の並び順）。手元へ残す額＝<see cref="Fiscal.BillKeep.Hold"/>。盤を書かない。
    /// 投資家の枝の十分の一税の率は 0：近代の上の層には掛からない（<see cref="Fiscal.TitheClaim"/>）＝聖職者を探す走査をしない。</summary>
    private static double RecallRoom(World w, out List<double>? rooms)
    {
        rooms = null; var home = w.Region; int inv = home.InvestorPopIndex;
        if (inv >= 0 && inv < home.Pops.Count) return Recallable(home.Pops[inv], Fiscal.BillKeep.Of(w, home, 0).Hold(w, home, inv));
        rooms = []; double sum = 0, tithe = Fiscal.TitheNow(w, w.Coef).Rate;
        foreach (var r in w.Regions)
        {
            var keep = Fiscal.BillKeep.Of(w, r, tithe);
            for (int k = 0; k < r.Pops.Count; k++) { double v = Recallable(r.Pops[k], keep.Hold(w, r, k)); rooms.Add(v); sum += v; }
        }
        return sum;
    }
}
