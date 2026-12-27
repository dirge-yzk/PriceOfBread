namespace PriceOfBread.SimCore;

public static class Fiscal
{
    // (1997) c287hc 外国の利回り比の上限 3.0（ForeignBondYieldRatioCap）は消した＝比は下だけ 0 で切る（名簿 272・世界の比の最大は紙で 2.469）。行数はここで保つ＝[CallerLineNumber] の鍵を動かさない
    private static readonly RatioToGdpYear DebtToGdpYearUnbounded = new(DebtRatioUnbounded);
    private const double DebtRatioUnbounded = 1e9;

    public static void Step(World w, Coefficients c, double spare = 0, double devalued = 0, double unopenedRoom = 0, double squeezedInterest = 0)
    {
        if (!w.FiscalEnabled) return;
        double payRate = w.FiscalFundingRatio.Value;
        bool underLimit = InterestUnderLimit(w, c);
        double gdp = w.GdpPerMonth.Value, nominalGdp = w.NominalOf(gdp);

        double revenue = 0;
        Instruments.LandsaleStep(w);
        var scan = TaxScan.Of(w, c);
        w.Cost[CostLedger.AiTaxPops] += scan.Pops.Count;   // 計算量の台帳：上の端の税の見込みが見た層
        w.LastTaxTopPerMonth = TaxTop(w, c, scan);   // 徴税の前に数える＝後だと、今の税が重いほど手持ちが減って小さく出る
        var pops = scan.Pops;
        List<double>? scopeInc = scan.ScopeInc; List<double> ruleMul = scan.RuleMul, ruleCut = scan.RuleCut; List<Pop?> ruleLord = scan.RuleLord;
        double titheRate = c.TitheRate.Value * Privileges.TitheDegree(w, c);
        List<Pop>? clergy = null;
        if (titheRate > 1e-9)
        {
            clergy = [];
            double clergySize = 0;
            foreach (var p in pops) if (p.ClassId == PopClass.Clergy && p.Size > 1e-9) { clergy.Add(p); clergySize += p.Size; }
            if (!(clergySize > 1e-9)) clergy = null;
        }
        double titheCollected = 0;
        w.LastRuleCut = 0;
        var taxPayers = new List<Pop>(); var taxClaim = new List<double>();
        double paidInc = 0, paidProg = 0, paidPoll = 0, paidLand = 0;
        var tithePayers = new List<Pop>(); var titheClaim = new List<double>();
        List<(int Pi, double V)>? landSales = null;
        double[]? luxTaken = Instruments.LuxTaxBuffer(pops.Count);   // 計器 lux_s：層ごとに実際に取った額
        for (int pi = 0; pi < pops.Count; pi++)
        {
            var p = pops[pi]; if (p.IsCriminal) continue;
            var pc = ClaimPop(w, c, p, scopeInc is null ? null : scopeInc[pi], w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, ruleMul[pi], ruleCut[pi], ruleLord[pi], clergy is not null, titheRate);
            if (!(pc.Claims > 0)) continue;
            double tax = pc.Tax, cut = pc.Cut, tithe = pc.Tithe, rp = pc.Rp; Pop? lord = pc.Lord;
            double kInc = pc.A.Income, kProg = pc.A.Progressive, kPoll = pc.A.Poll, kLand = pc.A.Land;
            if (rp < 1.0 && kLand > 0) (landSales ??= []).Add((pi, kLand * ruleMul[pi] * (1.0 - rp)));
            tax *= rp; cut *= rp; tithe *= rp;
            { double f = ruleMul[pi] * rp; paidInc += kInc * f; paidProg += kProg * f; paidPoll += kPoll * f; paidLand += kLand * f; }
            if (lord is not null && cut > 0)
            {
                double moved = World.Transfer((w, [p]), (w, [lord], [1.0]), cut, income: true);
                w.LastRuleCut += moved; if (luxTaken is not null) luxTaken[pi] += moved;
            }
            if (tax > 0) { taxPayers.Add(p); taxClaim.Add(tax); }
            if (tithe > 0) { tithePayers.Add(p); titheClaim.Add(tithe); }
            titheCollected += tithe;
            revenue += tax;
            if (luxTaken is not null) luxTaken[pi] += tax + tithe;
        }
        if (luxTaken is not null) Instruments.LuxTax(w, luxTaken);
        Instruments.LandTax(w, taxPayers, taxClaim);   // 計器 invade_s：取った国の無い土地から実際に入る税（計器が閉じていれば入口で返る）
        revenue = World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);
        w.LastTaxIncomePerMonth = new MoneyPerMonth(paidInc); w.LastTaxProgressivePerMonth = new MoneyPerMonth(paidProg);
        w.LastTaxPollPerMonth = new MoneyPerMonth(paidPoll); w.LastTaxLandPerMonth = new MoneyPerMonth(paidLand);

        if (clergy is not null && titheCollected > 0) titheCollected = World.Transfer((w, tithePayers), (w, clergy, null), titheCollected, income: true, fromWeights: titheClaim);
        if (landSales is not null) LandSale.Resolve(w, c, pops, landSales);


        w.GovAvgCouponPerYear = CouponAfterRollover(w, c);
        var (interest, goldDebtBurden, foreignShare) = InterestClaim(w, w.GovAvgCouponPerYear);
        double indirectRevenue = Math.Max(0, w.LastTariffRevenuePerClearing);
        foreach (var r in w.Regions) indirectRevenue -= r.StateSpent[(int)TreasuryCat.StateMonopoly];
        double budgetBase = revenue + indirectRevenue;
        double statePaid = 0;   // 今月払った行政・水道・装備（請求の満額でない＝届かなかった分は余りに残る）と国営の損益。AI の税は支出から国営の利を引いた額に合わせる（AiTax.SpendingPerMonth）＝利の入る国の余りを歳入だけで測ると 0 に張り付く
        foreach (var r in w.Regions) statePaid += AdminPaid(r) + EquipPaid(r) + r.StateSpent[(int)TreasuryCat.StateFactory];
        double surplus = Math.Max(0, budgetBase - interest - statePaid);
        if (Instruments.On) Instruments.Revenue(w, revenue, indirectRevenue);
        w.LastRevenuePerMonth = new MoneyPerMonth(budgetBase); w.LastInterestPerMonth = new MoneyPerMonth(interest);
        w.FiscalCapacityPerMonth = new MoneyPerMonth(w.FiscalCapacityPerMonth.Value < 1e-9 ? surplus : PoliticalQuantities.Toward(w.FiscalCapacityPerMonth.Value, surplus, c.FiscalCapacitySmoothing));


        bool broken = CurrencyMemoryBroken(w.CumulativeDevaluation, nominalGdp, c.CurrencyMemoryLineOfMonthlyGdp);
        if (w.PendingCurrencyReform > 0)
        {
            double parity = w.PendingCurrencyReform;
            w.PendingCurrencyReform = 0;
            if (w.MonetaryEnabled && !w.OnGoldStandard && broken
                && w.NoDevaluationMonths >= c.CurrencyReformCalmMonths
                && w.FiscalFundingRatio >= c.GoldStandardMinFunding)
            {
                double sav = 0; foreach (var p in pops) sav += Math.Max(0, p.Savings.Value);
                double burnMem = c.CurrencyReformBurnShare.Value * w.CumulativeDevaluation;
                double kp = parity * Math.Max(1e-9, w.PriceLevel);
                double burnParity = (w.TotalMoney * Math.Max(0, 1.0 - 1.0 / Math.Max(1e-9, kp))).Value;
                double burn = Math.Min(Math.Max(burnMem, burnParity), sav * c.CurrencyReformBurnCap.Value);
                double lo = c.GoldCoverMin.Value * c.GoldRejoinCoverMargin;
                double loans = w.OutstandingLoans.Value, tre = Math.Max(0, w.Treasury.Value);
                if (loans > tre && lo < 1.0) burn = Math.Min(burn, Math.Max(0, w.TotalMoney.Value - (loans - tre) / (1.0 - lo)));
                if (burn > 1e-12 && sav > 1e-9)
                {
                    burn = World.Transfer((w, pops), (null, null, null), burn, outside: World.Outside.Fiat, fromHeld: sav);
                }
                w.CumulativeDevaluation *= 1.0 - PoliticalQuantities.Clamp01(c.CurrencyReformForgiveShare.Value);   // (2174) 正統性への一回の加算（帳消しの比×係数）は消した＝名簿 125
                w.GoldParity = parity;
                Instruments.CurrencyReformed(w);   // (1989) 計器の印（On でなければ何もしない）＝今月の改革の見分け（待ちの欄を消した）
                w.LogAdd(EventForm.CurrencyReform, w.Year, [EventRef.Actor(w.SelfPower)], parity, burn);
            }
        }

        double interestPaid = interest * payRate;
        double ForeignFrac(double share) => goldDebtBurden > 1.0
            ? share * goldDebtBurden / Math.Max(1e-12, 1.0 + share * (goldDebtBurden - 1.0))
            : share;
        double foreignDebtFrac = ForeignFrac(foreignShare);
        double foreignInt = interestPaid * foreignDebtFrac;
        double domInt = interestPaid - foreignInt;
        if (domInt > 1e-12) { var (holders, held) = BondHolders(pops); World.Transfer((w, null), (w, holders, held), domInt, TreasuryCat.Interest); }
        World.Transfer((w, null), (null, null, null), foreignInt, TreasuryCat.Interest);
        w.ForeignIntPaidThisQuarter += foreignInt;
        double unpaidInt = interest - interestPaid;
        if (unpaidInt > 1e-12 && !w.WarmupFrozen)
        {
            double unpaidForeign = unpaidInt * foreignDebtFrac;
            double unpaidDom = unpaidInt - unpaidForeign;
            var unpaidForeignStock = new MoneyStock(unpaidForeign);
            w.GovDebt += unpaidForeignStock; w.ForeignDebt += unpaidForeignStock;
            MoneyStock held = default; foreach (var p in pops) if (p.BondHoldings.Value > 0) held += p.BondHoldings;
            if (held.Value > 0 && unpaidDom > 0)
            {
                double grow = 1.0 + unpaidDom / held.Value;
                foreach (var p in pops) if (p.BondHoldings.Value > 0) p.BondHoldings *= grow;
                w.GovDebt += new MoneyStock(unpaidDom);
            }
        }



        if (w.GovDebt.Value > 1e-9 && payRate >= 1 && spare > 0 && !w.WarmupFrozen)
        {
            double floorRepay = Math.Min(w.GovDebt.Value * c.BondRepayFracPerMonth.Value, spare);
            double repay = Math.Min(w.GovDebt.Value, floorRepay);   // 返済は床（残高×BondRepayFracPerMonth・余剰で頭打ち）だけ。ほかの余りでは返さない（余りは国庫に残り、AI の税の選びが読む）
            if (Instruments.On) Instruments.FsxRepay(w, floorRepay, repay);
            double shareNow = PoliticalQuantities.Clamp01(w.ForeignDebt / w.GovDebt);
            double frForeign = repay * shareNow;
            MoneyStock domBefore = w.GovDebt - w.ForeignDebt;
            w.GovDebt -= new MoneyStock(repay); w.ForeignDebt = new MoneyStock(Math.Max(0, w.ForeignDebt.Value - frForeign));
            var (holders, held) = BondHolders(pops);
            double heldTotal = 0; foreach (var h in held) heldTotal += h;
            World.Transfer((w, null), (w, holders, held), Math.Max(0, repay - frForeign), TreasuryCat.DebtRepay);
            double principal = (domBefore - (w.GovDebt - w.ForeignDebt)).Value;
            if (principal > 0 && heldTotal > 0)
            {
                double keep = principal < heldTotal ? 1.0 - principal / heldTotal : 0.0;
                foreach (var p in pops) p.BondHoldings *= keep;
            }
            World.Transfer((w, null), (null, null, null), frForeign, TreasuryCat.DebtRepay);
            w.ForeignIntPaidThisQuarter += frForeign;
        }

        if (w.BorrowCooldownMonths > 0) w.BorrowCooldownMonths--;
        // owes＝不履行の導火線の述語（Owes）。旗 ArrearsOnePredicate＞0 は本位の停止の門も同じ述語で、累計と判定の前に置く（C1＋C2）。
        double squeezedForeign = squeezedInterest * foreignDebtFrac;   // 取り立ての金で外国の持ち主へ払った利子÷月の請求（国内の持ち主への分は国の中に残る＝数えない）
        bool owes = Owes(w, payRate, squeezedForeign, underLimit);
        bool onePredicate = c.ArrearsOnePredicate > 0;
        Instruments.ArrearsMonth(w, c, spare, unopenedRoom, squeezedForeign, foreignDebtFrac, underLimit);   // 計器（読むだけ）：arrears_s
        if (onePredicate) MetallicStandardGate(w, c, owes, broken);
        if (owes) w.InsolvencyMonths = ArrearsCarried(w.InsolvencyMonths, payRate, foreignDebtFrac) + (ArrearsOfMonth(w, c, payRate, spare, unopenedRoom) + squeezedForeign); else w.InsolvencyMonths = 0;
        if (w.InsolvencyMonths >= c.DefaultArrearsMonths)
        {
            RepudiateDebt(w, c);
            w.InsolvencyMonths = 0; w.HadSovereignDefault = true; w.SovereignDefaultCount++;
            if (w.Bank is { } dbank) { dbank.Confidence = 0; dbank.Heat = 0; }   // (2174) 正統性への一回の加算は消した＝名簿 128
        }
        MoneyPerYear gdpPerYear = Calendar.PerMonthToPerYear(new MoneyPerMonth(nominalGdp));
        double gdpDenom = gdpPerYear.Value;
        RatioToGdpYear dGdp = gdpDenom > 1e-9 ? Calendar.ToGdpYear(w.GovDebt, gdpPerYear) : (w.GovDebt.Value > 0 ? DebtToGdpYearUnbounded : default);
        if (!(dGdp <= DebtToGdpYearUnbounded)) dGdp = DebtToGdpYearUnbounded;
        if (!onePredicate) MetallicStandardGate(w, c, w.FiscalFundingRatio.Value < c.GoldSuspendMinFundingRatio, broken);
        double fisher = Math.Max(c.FisherDeflationFloor, w.ExpectedInflationPerYear.Value) * c.FisherInflationWeight;
        double devalSpeed = devalued > 0 ? (gdpDenom > 1e-9 ? Calendar.PerMonthToPerYear(devalued) / gdpDenom : DebtRatioUnbounded) : 0;
        if (!(devalSpeed <= DebtRatioUnbounded)) devalSpeed = DebtRatioUnbounded;
        double distrust = c.BondRateDistrustScale * devalSpeed;
        double bondPre = BondRateUncapped(c, dGdp, fisher, distrust, w.InterestRate);
        w.GovBondRatePerYear = new RatePerYear(Math.Min(c.BondRateMaxPerYear.Value, bondPre));
        if (w.Explain is { } bl)
        {
            bl.Reset("BondRate");
            bl.Add("BondRate", "基礎金利", c.BondBaseRatePerYear.Value);
            bl.Add("BondRate", "債務比プレミアム", c.BondRateDebtScale * dGdp.Value);
            bl.Add("BondRate", "インフレ期待", fisher);
            bl.Add("BondRate", "信認喪失（直近の切り下げ）", distrust);
            bl.Add("BondRate", "政策金利", c.PolicyRateBondWeight * w.InterestRate);
            bl.Add("BondRate", "上限クランプ", w.GovBondRatePerYear.Value - bondPre);
        }
        if (Instruments.On) Instruments.BondRate(w, c.BondBaseRatePerYear.Value, c.BondRateDebtScale * dGdp.Value, fisher, distrust, c.PolicyRateBondWeight * w.InterestRate, w.GovBondRatePerYear.Value - bondPre, dGdp.Value);
    }

        // 本位の停止と復帰の門。fundingTrip＝停止の財政の項（旗 0＝r＜GoldSuspendMinFundingRatio・旗 ArrearsOnePredicate＞0＝owes）。法と正貨カバーの項は共通。
    private static void MetallicStandardGate(World w, Coefficients c, bool fundingTrip, bool broken)
    {
        if (w.MonetaryEnabled)
        {
            double coverage = w.SpecieCoverRatio();
            if (w.OnGoldStandard)
            {
                if (!w.MetallicStandardLaw || fundingTrip || coverage < c.GoldCoverMin.Value)
                {
                    w.OnGoldStandard = false; w.GoldStandardSuspendedInCrisis = w.MetallicStandardLaw;
                    if (w.GoldStandardSuspendedInCrisis)
                    {
                        bool coverTrip = coverage < c.GoldCoverMin.Value;
                        w.GoldSuspensions++; if (coverTrip) w.GoldCoverSuspensions++;
                        w.LogAdd(coverTrip ? EventForm.GoldSuspendedCover : EventForm.GoldSuspendedFiscal, w.Year, [EventRef.Actor(w.SelfPower)], coverage, c.GoldCoverMin);
                    }
                }
            }
            else if (w.MetallicStandardLaw && w.FiscalFundingRatio >= c.GoldStandardMinFunding
                     && coverage >= c.GoldCoverMin.Value * c.GoldRejoinCoverMargin && !broken)
            { w.OnGoldStandard = true; w.GoldStandardSuspendedInCrisis = false; }
        }
    }

    internal static double AdminDistanceMul(World w, Region r)
    {
        var rc = Places.Coord(r.Name);
        if (rc.Lat == 0 && rc.Lon == 0) return 1.0;
        double km = Geo.DistanceKm(w.Latitude, w.Longitude, rc.Lat, rc.Lon);
        return AdminDistanceMulOfKm(km, w.Coef.DistanceWarDecay);
    }

    internal static double AdminDistanceMulOfKm(double km, double decay)
        => km > 0 && double.IsFinite(km) ? 1.0 + decay * km / Diplomacy.DistanceNormKm : 1.0;

    /// <summary>国債の利払いの月の請求＝残高×利率÷12。銀本位の国の外債は、銀が安い分だけ重い（<see cref="GoldDebtBurden"/>）。本体の決算と予算表の予測が同じ 1 本を読む。</summary>
    internal static (double Interest, double GoldBurden, double ForeignShare) InterestClaim(World w, RatePerYear coupon)
    {
        double interest = Calendar.PerYearToPerMonth(w.GovDebt.Value * coupon.Value);
        double burden = 1.0;
        if (w.MonetaryLaw == MonetaryStandardLaw.Silver && w.WorldSilverPrice > 1e-9)
            burden = GoldDebtBurden(Catalog.RefPrices[Catalog.SilverId], w.WorldSilverPrice);
        double foreignShare = w.GovDebt.Value > 1e-9 ? PoliticalQuantities.Clamp01(w.ForeignDebt / w.GovDebt) : 0;
        if (burden > 1.0) interest *= 1.0 + foreignShare * (burden - 1.0);
        return (interest, burden, foreignShare);
    }

    /// <summary>今月の借り換えの後の国債の平均の利率＝今の平均を、借り換えの割合だけ市場金利へ寄せた率。本体の利払いと予算表の予測が同じ 1 本を読む。</summary>
    internal static RatePerYear CouponAfterRollover(World w, Coefficients c)
    {
        double rollover = PoliticalQuantities.Clamp01(c.BondRolloverFracPerMonth.Value);
        return (1.0 - rollover) * w.GovAvgCouponPerYear + rollover * w.GovBondRatePerYear;
    }

    internal static double GoldDebtBurden(double refSilver, double worldSilverPrice)
    {
        double b = refSilver > 1e-9 ? refSilver / worldSilverPrice : 1.0;
        if (!(b >= 1.0 && b < double.PositiveInfinity)) b = 1.0;
        return b;
    }

    /// <summary>国債の金利の式（上限の前）＝基礎＋債務÷年名目GDP＋期待インフレの上乗せ＋切り下げの不信＋政策金利。月次の決算と、開幕の国債の置き（World.RebaseOpeningFiscal）が同じこの 1 本を読む。</summary>
    internal static double BondRateUncapped(Coefficients c, RatioToGdpYear debt, double fisher, double distrust, double policyRate)
        => c.BondBaseRatePerYear.Value + c.BondRateDebtScale * debt.Value + fisher + distrust + c.PolicyRateBondWeight * policyRate;

    /// <summary>国庫の過不足を均す月数＝1 会計年。AI の税の 2 つの線（<see cref="AiTax.Lines"/>）と利払いの重さの分母が同じ 1 つを読む。</summary>
    internal const double ReserveMonths = 12.0;

    /// <summary>利払いの重さの分母＝先月の歳入＋国庫（負は 0）÷12。借入の門・議会の召集・計器が同じ 1 本を読む。国庫が足りて税を自分から下げた国の門が、歳入の細りだけで閉じない。</summary>
    internal static MoneyPerMonth InterestBase(World w) => new(w.LastRevenuePerMonth.Value + Math.Max(0, w.Treasury.Value) / ReserveMonths);

    internal static bool InterestUnderLimit(World w, Coefficients c)
        => w.LastInterestPerMonth < c.MaxInterestShareOfRevenue * InterestBase(w);

    internal static bool BorrowGateOpen(World w, Coefficients c)
        => !(w.BorrowCooldownMonths > 0) && !w.WarmupFrozen && InterestUnderLimit(w, c);

    internal static double FiatPressureOfLedger(double devalue, double savingsBefore, double issue)
    {
        double den = savingsBefore + issue;
        return den > 0 ? devalue / den : 0.0;
    }

    internal static bool CurrencyMemoryBroken(double cumulativeDevaluation, double nominalGdpPerMonth, double lineOfMonthlyGdp)
        => nominalGdpPerMonth > 1e-9
           && Calendar.ToGdpYear(new MoneyStock(cumulativeDevaluation), Calendar.PerMonthToPerYear(new MoneyPerMonth(nominalGdpPerMonth))).Value
              > Calendar.PerYearToPerMonth(lineOfMonthlyGdp);

    internal static double BorrowTicket(double nominalGdp, Coefficients c) => Math.Max(0, nominalGdp) * c.BorrowFractionOfGdp.Value;

    internal static double Borrow(World w, Coefficients c, double spare)
    {
        double shortfall = spare < 0 ? -spare : 0;
        if (Instruments.On && shortfall > 0 && !BorrowGateOpen(w, c)) Instruments.Gate(w, shortfall);
        if (!(shortfall > 0) || !BorrowGateOpen(w, c)) return 0;
        double nominalGdp = w.NominalGdpPerMonth.Value;
        double borrowWant = Math.Min(BorrowTicket(nominalGdp, c), shortfall);
        var capitalists = CapitalMarket.Investors(w);
        double capSavings = CapitalMarket.InvestorSavings(w);
        double openness = w.CapitalControlLaw ? PoliticalQuantities.Clamp01(c.CapitalControlOpenness.Value) : 1.0;
        double domesticPool = capSavings * c.BondAppetite.Value;
        double foreignPool = openness * c.ForeignBondCapacity.Value * Math.Max(0, nominalGdp) * Math.Max(0, c.BondBaseRatePerYear.Value / Math.Max(1e-9, w.GovBondRatePerYear.Value));
        double foreignPoolRaw = foreignPool;
        foreignPool = Math.Min(foreignPool, Math.Max(0.0, w.ForeignBondInvestorPool));
        double pool = domesticPool + foreignPool;
        double borrowed = Math.Min(borrowWant, pool);
        if (Instruments.On) Instruments.Borrow(w, shortfall, BorrowTicket(nominalGdp, c), domesticPool, foreignPool, borrowed, foreignPoolRaw);
        if (!(borrowed > 1e-9)) return 0;
        double foreignPortion = pool > 1e-9 ? borrowed * (foreignPool / pool) : 0;
        double domesticPortion = borrowed - foreignPortion;
        double domesticMoved = 0;
        if (domesticPortion > 0 && capSavings > 0)
        {
            var paid = new List<double>(capitalists.Count);
            domesticMoved = World.Transfer((w, capitalists), (w, null, null), domesticPortion, TreasuryCat.Borrow, taken: paid);
            for (int i = 0; i < paid.Count; i++) capitalists[i].BondHoldings += new MoneyStock(paid[i]);
        }
        World.Transfer((null, null), (w, null, null), foreignPortion, TreasuryCat.Borrow);
        w.PendingForeignBorrow += foreignPortion;
        double added = domesticMoved + foreignPortion;
        w.GovDebt += new MoneyStock(added); var foreignPortionStock = new MoneyStock(foreignPortion); w.ForeignDebt += foreignPortionStock;
        { double debtBefore = w.GovDebt.Value - added; w.GovAvgCouponPerYear = (debtBefore * w.GovAvgCouponPerYear + added * w.GovBondRatePerYear) / System.Math.Max(1e-9, w.GovDebt.Value); }
        return domesticMoved > 0 ? borrowed : foreignPortion;
    }

    internal sealed class TaxScan
    {
        internal readonly List<Pop> Pops = [];
        internal List<double>? ScopeInc;
        internal readonly List<double> RuleMul = [], RuleCut = [];
        internal readonly List<Pop?> RuleLord = [];

        internal static TaxScan Of(World w, Coefficients c)
        {
            var s = new TaxScan();
            bool scopeOn = c.TaxConsentWeight > 0;
            double ruleDeliver = 1.0 - PoliticalQuantities.Clamp01(c.PrivilegeTaxDiscount.Value);
            if (scopeOn) s.ScopeInc = [];
            foreach (var r in w.Regions)
            {
                Pop? lord = null;
                foreach (var lp in r.Pops) if (lp.ClassId == PopClass.Noble && !lp.IsSoldier && lp.Size > 1e-9) { lord = lp; break; }
                double mul = Politics.RuleDelivery(r, c);
                double cut = r.Rule.Length == 4
                    ? (PoliticalQuantities.Clamp01(r.Rule[1]) + PoliticalQuantities.Clamp01(r.Rule[0]) * (1.0 - PoliticalQuantities.Clamp01(r.AdminFill))) * (1.0 - ruleDeliver)
                    : 0;
                foreach (var p in r.Pops)
                {
                    s.Pops.Add(p);
                    s.ScopeInc?.Add(InterestGroups.SuffrageInclusion(w, r, p));
                    s.RuleMul.Add(mul); s.RuleCut.Add(lord is not null ? cut : 0); s.RuleLord.Add(lord);
                }
            }
            return s;
        }
    }

    internal static TaxAssessed AssessPop(World w, Coefficients c, Pop p, double? scopeInc, double incomeRate, double progressiveRate, double pollRate, double landRate)
    {
        double privBase = Privileges.TaxAssessment(w, c, p);
        double consent = 1.0;
        if (c.TaxConsentWeight > 0)
        {
            double voice = InterestGroups.FranchiseVoice(p, w.Suffrage, c);
            if (scopeInc is { } si) voice *= si;
            consent = 1.0 - c.TaxConsentWeight * (1.0 - voice);
        }
        double tax = incomeRate * Math.Max(0, p.LastEarnedPerMonth.Value) * privBase * consent;
        double kInc = tax, kProg = 0, kPoll = 0, kLand = 0;
        if (progressiveRate > 1e-9 && (p.IsModernElite || p.Closed) && !p.IsSoldier)
        { kProg = progressiveRate * Math.Max(0, p.LastEarnedPerMonth.Value) * consent; tax += kProg; }
        if (pollRate > 1e-9 && p.IsCommoner)
        { kPoll = PollTaxPerHead(w, c) * pollRate * p.Size; tax += kPoll; }
        var landBase = LandTaxBase(p);
        if (landRate > 1e-9 && landBase.Value > 0)
        { kLand = (landRate * landBase * privBase).Value; tax += kLand; }
        return new TaxAssessed(privBase, consent, kInc, kProg, kPoll, kLand, tax);
    }

    /// <summary>人頭税の段 1.0 の 1 人あたりの月額（名目）。係数は物価 1 の時の額＝自己費用の物価水準を掛ける（兵の装備の費用と同じ物差し）。</summary>
    internal static double PollTaxPerHead(World w, Coefficients c) => c.PollTaxRate * w.CostPriceLevel;

    /// <summary>(2277) 月初の給付の計画（層ごとの額・払う前）。Relief が作り、PayRelief が払う。盤を書かない。</summary>
    internal sealed class ReliefPlan
    {
        public readonly List<Pop> Pops = new();
        public readonly List<double> Welfare = new(), Pension = new();
        public double WelfareClaim, PensionClaim;
        public long SeenPops;   // 食の代金を求めた層の数（計算量の台帳は Simulation が足す＝Relief は盤を書かない）
        public bool Empty => Pops.Count == 0;
    }

    /// <summary>(2277) 給付＝max(x×max(0,C−K), C−S, 0)（届きを掛ける前）。C＝食の代金・S＝手持ち（0 以上）・K＝稼ぎを抜いた手持ち・x＝1 人ずつ数える人の割合。数でない値は 0。
    /// 段は x を決めるだけで額には掛からない。</summary>
    internal static double ReliefOf(double bill, double held, double kept, double alone)
    {
        double v = Math.Max(Math.Max(0, alone * Math.Max(0, bill - kept)), bill - held);
        return double.IsFinite(v) && v > 0 ? v : 0;
    }

    /// <summary>(2277) 1 人ずつ数える人の割合 x。救貧法と労災は 0（層を 1 つの家と見る）・失業保険は u1＝売れ残りの率×働きに出る人の割合 W・年金は u1＋o（o＝60 歳以上のうち働きに出ない割合）。
    /// 女の参加率は先月の充足率（Pop.SupplyFill）で引く＝今月の州の計算（EconomyStep.Run の lastSupply）が働き手を数えるのと同じ値。</summary>
    internal static double AloneShare(Region r, Pop p, Coefficients c, SocialSecurityLaw law)
    {
        if (law < SocialSecurityLaw.Unemployment) return 0;
        double part = LaborSupply.FemaleParticipation(r, c, p.SupplyFill);
        double[] a = p.Ages;
        double wk = LaborSupply.AdultWork(a, c, part, 1.0);
        double u1 = PoliticalQuantities.Clamp01(p.UnemploymentRate.Value) * wk;
        if (law != SocialSecurityLaw.Pension) return u1;
        double old60 = p.AgeShare(60, double.PositiveInfinity);
        double work60 = Pop.AgeShareOf(a, 60, 65, 0) + Pop.AgeShareOf(a, 60, 65, 1) * part
                      + c.OldLaborFactor * (Pop.AgeShareOf(a, 65, double.PositiveInfinity, 0) + Pop.AgeShareOf(a, 65, double.PositiveInfinity, 1) * part);
        double o = Math.Max(0, old60 - work60);
        return u1 + o;
    }

    /// <summary>試験だけが立てる口：真の間は <see cref="Relief"/> が空の計画を返す（給付の無い対照の盤。行政の届きなど、ほかの読み手の値は動かさない）。ゲームの道は書かない。</summary>
    [System.ThreadStatic] internal static bool ReliefOffForTest;

    /// <summary>(2277) 月初の給付の計画。救貧法の段から払う（食の代金−手持ち）。助走の間・財政が閉じた国は空。届き（直に治める割合×行政の足り具合）が 0 の州は飛ばす。兵士は給与で養う＝除く。</summary>
    internal static ReliefPlan Relief(World w, Coefficients c, SocialSecurityLaw law)
    {
        var plan = new ReliefPlan();
        if (!w.FiscalEnabled || w.WarmupFrozen || ReliefOffForTest) return plan;
        double[][]? tax = null;
        double[] bill = new double[0];
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            double reach = Politics.RuleReach(r) * PoliticalQuantities.Clamp01(r.AdminFill);
            if (!(reach > 0)) continue;
            if (bill.Length < r.Pops.Count) bill = new double[r.Pops.Count];
            plan.SeenPops += r.Pops.Count;
            EconomyStep.FoodBills(r, w, c, bill, out double u);
            if (!(u > 0)) continue;
            for (int k = 0; k < r.Pops.Count; k++)
            {
                var p = r.Pops[k];
                if (p.IsSoldier || !(p.Size > 0) || !(bill[k] > 0)) continue;
                double held = p.Savings.AtLeastZero;
                double x2 = AloneShare(r, p, c, law), x1 = law == SocialSecurityLaw.Pension ? AloneShare(r, p, c, SocialSecurityLaw.Unemployment) : x2;
                double kept = 0;
                if (x2 > 0)
                {
                    tax ??= ClaimsByRegion(w, c);
                    double n0 = p.FoodNeed / u;
                    // 月初の EarnedPerMonth＝先月の稼ぎ（州の計算の頭で LastEarnedPerMonth へ移る前・手持ちに入っているのはこの月の分）。税は先月の末に取った額（ClaimsByRegion が同じ欄を読む）
                    double e = n0 > 1e-9 ? Math.Max(0, p.EarnedPerMonth.AtLeastZero - tax[ri][k]) * p.Size / n0 : 0;
                    kept = Math.Max(0, held - e);
                }
                double wel = ReliefOf(bill[k], held, kept, x1) * reach;
                double all = ReliefOf(bill[k], held, kept, x2) * reach;
                double pen = Math.Max(0, all - wel);
                if (!(wel > 0) && !(pen > 0)) continue;
                plan.Pops.Add(p); plan.Welfare.Add(wel); plan.Pension.Add(pen);
                plan.WelfareClaim += wel; plan.PensionClaim += pen;
            }
        }
        return plan;
    }

    /// <summary>(2277) 計画を払う（国庫→層・支払い率を掛ける・稼ぎに数えない）。社会保障の行と年金の行の 2 回。</summary>
    internal static void PayRelief(World w, ReliefPlan plan, double payRate)
    {
        if (plan.Empty || !(payRate > 0)) return;
        if (plan.WelfareClaim > 0) World.Transfer((w, null), (w, plan.Pops, plan.Welfare), plan.WelfareClaim * payRate, TreasuryCat.Welfare);
        if (plan.PensionClaim > 0) World.Transfer((w, null), (w, plan.Pops, plan.Pension), plan.PensionClaim * payRate, TreasuryCat.Pension);
    }

    internal static MoneyPerMonth LandTaxBase(Pop p) => p.LandRentPerMonth + p.LandTaxBasisAdjPerMonth;

    internal readonly record struct TaxAssessed(double PrivBase, double Consent, double Income, double Progressive, double Poll, double Land, double Total);

    /// <summary>1 人ぶんの請求（税の満額×届き・領主の取り分・十分の一税）と払える率。徴税の環（Step）と予算表の見込み（ForecastTax）が同じ式を呼ぶ。足す順は〈所得→累進→人頭→土地〉のまま（満額）に届き m を掛ける。</summary>
    internal static PopClaim ClaimPop(World w, Coefficients c, Pop p, double? scopeInc, double incomeRate, double progressiveRate, double pollRate, double landRate, double m, double cutFrac, Pop? ruleLord, bool tithing, double titheRate)
    {
        var a = AssessPop(w, c, p, scopeInc, incomeRate, progressiveRate, pollRate, landRate);
        double full = a.Total;
        double tax = full * m, cut = 0; Pop? lord = null;
        if (ruleLord is { } lp && !ReferenceEquals(lp, p) && full * cutFrac > 1e-12) { cut = full * cutFrac; lord = lp; }
        double tithe = tithing ? TitheClaim(p, titheRate) : 0;
        double claims = tax + cut + tithe;
        return new PopClaim(a, tax, cut, tithe, claims, claims > 0 ? PayRate(p, claims) : 1.0, lord);
    }

    internal readonly record struct PopClaim(TaxAssessed A, double Tax, double Cut, double Tithe, double Claims, double Rp, Pop? Lord);

    internal static double TitheClaim(Pop p, double titheRate)
        => Politics.IsMassPop(p) && p.LastEarnedPerMonth.Value > 0 ? (titheRate * p.LastEarnedPerMonth).Value : 0;

    internal static double PayRate(Pop p, double claims)
    {
        double held = Math.Max(0, p.Savings.Value);
        return held >= claims ? 1.0 : held / claims;
    }

    /// <summary>所得税・人頭税・土地税を段の上の端まで上げたら 1 か月に取れる税（手持ちで払える分まで）。累進税は入れない＝資格任用の官僚が前提で、法を通した月に枠が跳ねる。</summary>
    internal static MoneyPerMonth TaxTop(World w, Coefficients c, TaxScan scan)
    {
        var (income, _, poll, land) = ForecastTax(w, c, scan, Government.IncomeTaxTop, 0, Government.PollTaxTop, Government.LandTaxTop);
        return new MoneyPerMonth(income + poll + land);
    }

    /// <summary>州の行政の請求（月・支払い率を掛ける前）＝min(段 <paramref name="level"/>×割合×上の端の税×人口の比, 要る量×今の値段)×距離の割増。官僚か行政の市場の無い州は 0。
    /// 本体の月初（Simulation）と予算表の予測（<see cref="AdminClaimForecast"/>）が同じ 1 本を呼ぶ。</summary>
    internal static double AdminClaimOf(World w, Coefficients c, Region r, double level, double pop, double nationPop)
    {
        if (!(AdminNeedCost(c, r, pop) is { } need) || !(nationPop > 1e-9)) return 0;
        double room = level * c.AdminBudgetFrac.Value * Math.Max(0, w.LastTaxTopPerMonth.Value) * (pop / nationPop);
        return Math.Min(room, need) * AdminDistanceMul(w, r);
    }

    /// <summary>州の行政の要る額（月・距離の割増を掛ける前）＝人の数×1 人の必要×今の値段（購買の見積りと同じ 1 本 <see cref="EconomyStep.StateProcureWant"/>）。官僚か行政の市場の無い州は null。</summary>
    internal static double? AdminNeedCost(Coefficients c, Region r, double pop)
    {
        if (r.BureaucratPopIndex < 0 || Catalog.AdminId >= r.Markets.Length) return null;
        EconomyStep.StateProcureWant(c.AdminNeedPerPop * pop, r.Markets[Catalog.AdminId].Price, 1.0, 0, out double est);
        return est;
    }

    /// <summary>国の行政の請求の予測（州の和・目標の段で）。</summary>
    internal static double AdminClaimForecast(World w, Coefficients c, double level)
    {
        double nationPop = w.TotalPopulation, sum = 0;
        foreach (var r in w.Regions) sum += AdminClaimOf(w, c, r, level, r.SumPopulation(), nationPop);
        return sum;
    }

    /// <summary>州が直近の月の決算で払った装備＝陸と海の支出−兵の給与（給与も陸の欄に入る）。余り（Step）は今月の分を、月初の請求（<see cref="EquipClaimOf"/>）は先月の分を、同じ 1 本で読む。
    /// ⚠月初は、給与の予算を今月の額へ書き直す前に呼ぶ。</summary>
    internal static double EquipPaid(Region r)
        => Math.Max(0, r.StateSpent[(int)TreasuryCat.Army] + r.StateSpent[(int)TreasuryCat.Navy] - (r.SoldierPopIndex >= 0 ? r.SoldierPayBudget : 0));

    /// <summary>州の装備の月の請求＝min(予算, 先月に払った装備÷先月の支払い率)。<paramref name="regrow"/>＝1÷先月の支払い率（教育・工場の材料の見込みと同じ割り戻し）。</summary>
    internal static double EquipClaimOf(Region r, double paidLastMonth, double regrow)
        => Math.Min(r.MilitaryBudget + r.NavalBudget, regrow * paidLastMonth);

    /// <summary>州が直近の月の決算で払った行政と水道（同じ支出の欄）。読み手と時点は <see cref="EquipPaid"/> と同じ。</summary>
    internal static double AdminPaid(Region r) => Math.Max(0, r.StateSpent[(int)TreasuryCat.Admin]);

    /// <summary>州の行政と水道の月の請求＝min(予算, 先月に払った額÷先月の支払い率)。装備（<see cref="EquipClaimOf"/>）と同じ形＝官僚が作れない分は請求に入れない。</summary>
    internal static double AdminBillOf(Region r, double regrow) => Math.Min(r.AdminBudget + r.InfraBudget, regrow * AdminPaid(r));

    internal static (double Income, double Progressive, double Poll, double Land) ForecastTax(World w, Coefficients c, double incomeRate, double progressiveRate, double pollRate, double landRate)
        => ForecastTax(w, c, TaxScan.Of(w, c), incomeRate, progressiveRate, pollRate, landRate);

    /// <summary><paramref name="by"/>＝層ごとに出ていく額（税＋領主の取り分・手持ちで払える分）を書く先（<see cref="TaxScan.Pops"/> の並び・要らない呼び手は null）。</summary>
    internal static (double Income, double Progressive, double Poll, double Land) ForecastTax(World w, Coefficients c, TaxScan scan, double incomeRate, double progressiveRate, double pollRate, double landRate, double[]? by = null)
    {
        var pops = scan.Pops;
        double titheRate = c.TitheRate.Value * Privileges.TitheDegree(w, c);
        bool clergy = false;
        if (titheRate > 1e-9) foreach (var p in pops) if (p.ClassId == PopClass.Clergy && p.Size > 1e-9) { clergy = true; break; }
        double paidInc = 0, paidProg = 0, paidPoll = 0, paidLand = 0;
        for (int pi = 0; pi < pops.Count; pi++)
        {
            var p = pops[pi]; if (p.IsCriminal) continue;
            var pc = ClaimPop(w, c, p, scan.ScopeInc is null ? null : scan.ScopeInc[pi], incomeRate, progressiveRate, pollRate, landRate, scan.RuleMul[pi], scan.RuleCut[pi], scan.RuleLord[pi], clergy, titheRate);
            if (!(pc.Claims > 0)) continue;
            var a = pc.A; if (by is not null) by[pi] = (pc.Tax + pc.Cut) * pc.Rp;
            double f = scan.RuleMul[pi] * pc.Rp;
            paidInc += a.Income * f; paidProg += a.Progressive * f; paidPoll += a.Poll * f; paidLand += a.Land * f;
        }
        return (paidInc, paidProg, paidPoll, paidLand);
    }

    /// <summary>(2242) c347lx 税の請求の満額（税＋領主の取り分＋十分の一税・払えた率は掛けない）を州ごと・POP の並びで返す（読むだけ）。月の経済の前に呼ぶ＝LastEarnedPerMonth と LandRentPerMonth は先月の徴税が読んだ値と同じ。</summary>
    internal static double[][] ClaimsByRegion(World w, Coefficients c)
    {
        var by = new double[w.Regions.Count][];
        for (int ri = 0; ri < by.Length; ri++) by[ri] = new double[w.Regions[ri].Pops.Count];
        if (!w.FiscalEnabled) return by;
        var scan = TaxScan.Of(w, c);
        double titheRate = c.TitheRate.Value * Privileges.TitheDegree(w, c), clergySize = 0;
        foreach (var p in scan.Pops) if (p.ClassId == PopClass.Clergy && p.Size > 1e-9) clergySize += p.Size;
        bool tithing = titheRate > 1e-9 && clergySize > 1e-9;
        int pi = 0;
        for (int ri = 0; ri < by.Length; ri++)
            for (int k = 0; k < by[ri].Length; k++, pi++)
            {
                var p = scan.Pops[pi]; if (p.IsCriminal) continue;
                by[ri][k] = Math.Max(0, ClaimPop(w, c, p, scan.ScopeInc is null ? null : scan.ScopeInc[pi], w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, scan.RuleMul[pi], scan.RuleCut[pi], scan.RuleLord[pi], tithing, titheRate).Claims);
            }
        return by;
    }

    private static (List<Pop> Holders, List<double> Held) BondHolders(List<Pop> pops)
    {
        var holders = new List<Pop>(); var held = new List<double>();
        foreach (var p in pops) if (p.BondHoldings.Value > 0) { holders.Add(p); held.Add(p.BondHoldings.Value); }
        return (holders, held);
    }

    internal static void BookForeignDebt(Pop? p, MoneyStock h, World issuer, World holderNation)
    {
        if (!(h.Value > 0)) return;
        if (p is null) issuer.GovDebt += h; else p.BondHoldings -= h;
        issuer.ForeignDebt += h;
        holderNation.ForeignBondClaims += h * issuer.FxRate / holderNation.FxRate;
    }

    /// <summary>不履行の累計に積むその月の未払い（月の請求の割合）。金本位でない月は、
    /// 払えない額（−spare＝切り下げの後）のうち、兌換の遅れでまだ開いていない切り下げの余地（unopenedRoom＝deficit−余地）の分を数えない
    /// ＝1−r に (1−unopenedRoom÷払えない額) を掛ける（＝余地−切り下げ額 の分だけ）。unopenedRoom 0 は旧と同じ値。負は 0・NaN は旧の 1−r。</summary>
    internal static double ArrearsOfMonth(World w, Coefficients c, double payRate, double spare, double unopenedRoom)
    {
        double unpaid = 1.0 - payRate;
        if (w.OnGoldStandard || !(-spare > 0) || !(unopenedRoom >= 0)) return unpaid;
        double left = 1.0 - unopenedRoom / -spare;
        return left > 0 ? unpaid * left : 0;
    }

    /// <summary>払えた利子のうち、自前の金（ownMoney＝国庫＋歳入＋借入）で足りず切り下げの金で払った分÷月の請求（claims）＝累計と同じ単位。自前の金が負の月は 0 と読む（払った利子より多くは数えない）。</summary>
    internal static double SqueezedInterest(MoneyPerMonth interest, double payRate, MoneyPerMonth ownMoney, MoneyPerMonth claims)
    {
        MoneyPerMonth paid = interest * payRate, own = ownMoney < default(MoneyPerMonth) ? default : ownMoney;
        return claims > default(MoneyPerMonth) && paid > own ? (paid - own) / claims : 0;
    }

    /// <summary>前の月までの累計のうち、この月に残る分。払えない月は全部残る（兌換の遅れで 1 をわずかに割る月も）。払えた月は、前の累計の全部に外国の割合 f を掛ける（前に残した外国の分も、その月にまた f 倍に減る）＝取り立ての金で払い切る月が続くと、累計は s×f÷(1−f) へ近づいて止まる（s＝取り立てで払った利子÷月の請求）。</summary>
    internal static double ArrearsCarried(double arrears, double payRate, double foreignDebtFrac) => Unpaid(payRate) ? arrears : arrears * foreignDebtFrac;

    /// <summary>請求を払い切れなかった月か。切り下げは請求をちょうど埋めるので、払えた率は割り算の丸めで 1 を 1e-15 ほど割る事がある＝払えた月と読む。累計の持ち越しと不履行の述語が読む 1 本。</summary>
    private static bool Unpaid(double payRate) => payRate < 1 - RateRounding;
    private const double RateRounding = 1e-12;

    /// <summary>不履行の導火線の述語＝払えない月か、取り立ての金で外国へ利子を払った月（squeezedForeign＞0）で、国債があり、利払いが上限の外で、助走でない。本体と計器 arrears_s が読む。</summary>
    internal static bool Owes(World w, double payRate, double squeezedForeign, bool underLimit)
        => (Unpaid(payRate) || squeezedForeign > 0) && w.GovDebt.Value > 1e-9 && !underLimit && !w.WarmupFrozen;

    internal static void RepudiateDebt(World w, Coefficients c)
    {
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = default;
        foreach (var (_, p) in w.AllPopsWithRegion()) p.BondHoldings = default;
        w.OnGoldStandard = false; w.GoldStandardSuspendedInCrisis = true;
        w.BorrowCooldownMonths = c.DefaultCooldownMonths;
    }

    internal static void SeedBondHoldings(World w)
    {
        MoneyStock dom = w.GovDebt - w.ForeignDebt, held = default; double invSav = 0, size = 0;
        foreach (var (_, p) in w.AllPopsWithRegion()) { held += p.BondHoldings; size += p.Size; if (Buys(p)) invSav += Math.Max(0, p.Savings.Value); }
        if (held.Value > 0 || !(dom.Value > 0) || BondLedger.Balanced(w, held)) return;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
                p.BondHoldings += dom * (invSav > 0 ? (Buys(p) ? Math.Max(0, p.Savings.Value) / invSav : 0) : (size > 0 ? p.Size / size : 0));
        static bool Buys(Pop p) => CapitalMarket.IsInvestor(p) && EmptyPopEstate.Lives(p);   // 人の居る投資家だけ
    }
}
