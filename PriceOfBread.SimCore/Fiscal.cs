namespace PriceOfBread.SimCore;

public static class Fiscal
{
    // (1997) c287hc 外国の利回り比の上限 3.0（ForeignBondYieldRatioCap）は消した＝比は下だけ 0 で切る（名簿 272・世界の比の最大は紙で 2.469）。行数はここで保つ＝[CallerLineNumber] の鍵を動かさない
    private static readonly RatioToGdpYear DebtToGdpYearUnbounded = new(DebtRatioUnbounded);
    private const double DebtRatioUnbounded = 1e9;

    /// <summary>徴収の結果：国庫へ入った直接税と、受けた取り分（領主の分・十分の一税）。取り分のお金は徴収の時に動いている＝稼ぎの欄への記帳だけを州の月の後に 1 回する（<see cref="BookIncome"/>）。</summary>
    internal sealed class TaxTaken
    {
        internal double State;
        internal readonly List<(Pop P, double V)> Shares = [];
        /// <summary>受けた取り分を今月の稼ぎへ記帳する＝翌月の税が読む。州の月が稼ぎの欄を 0 に戻し、月の精算で稼ぎを手持ちへ移した後に呼ぶ（前なら税の元から落ちるか、手持ちに 2 度入る）。</summary>
        internal void BookIncome() { foreach (var (p, v) in Shares) p.EarnedPerMonth += new MoneyPerMonth(v); }
    }

    /// <summary>徴収（1 か月に 1 回・支払い率を書いた後・給付と州の月の前）：請求の表 <paramref name="book"/> を、今の手持ちで払える率で取り、国庫・領主・聖職者へ移す。払えない土地税の代わりの土地の公売もここ。</summary>
    internal static TaxTaken Collect(World w, Coefficients c, TaxBook book)
    {
        var got = new TaxTaken();
        if (!w.FiscalEnabled) return got;
        Instruments.LandsaleStep(w);
        var pops = book.Scan.Pops; var ruleMul = book.Scan.RuleMul;
        double titheCollected = 0, revenue = 0;
        w.LastRuleCut = 0;
        var taxPayers = new List<Pop>(); var taxClaim = new List<double>();
        double paidInc = 0, paidProg = 0, paidPoll = 0, paidLand = 0;
        var tithePayers = new List<Pop>(); var titheClaim = new List<double>();
        List<(int Pi, double V)>? landSales = null;
        double[]? luxTaken = Instruments.LuxTaxBuffer(pops.Count);   // 計器 lux_s：層ごとに実際に取った額
        for (int pi = 0; pi < pops.Count; pi++)
        {
            var pc = book.Claims[pi];
            if (!(pc.Claims > 0)) continue;
            var p = pops[pi];
            double tax = pc.Tax, cut = pc.Cut, tithe = pc.Tithe, rp = book.PayRateOf(pi);
            double kInc = pc.A.Income, kProg = pc.A.Progressive, kPoll = pc.A.Poll, kLand = pc.A.Land;
            if (rp < 1.0 && kLand > 0) (landSales ??= []).Add((pi, kLand * ruleMul[pi] * (1.0 - rp)));
            tax *= rp; cut *= rp; tithe *= rp;
            { double f = ruleMul[pi] * rp; paidInc += kInc * f; paidProg += kProg * f; paidPoll += kPoll * f; paidLand += kLand * f; }
            if (pc.Lord is { } lord && cut > 0)
            {
                double moved = World.Transfer((w, [p]), (w, [lord], [1.0]), cut);
                got.Shares.Add((lord, moved));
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
        got.State = World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);
        w.LastTaxIncomePerMonth = new MoneyPerMonth(paidInc); w.LastTaxProgressivePerMonth = new MoneyPerMonth(paidProg);
        w.LastTaxPollPerMonth = new MoneyPerMonth(paidPoll); w.LastTaxLandPerMonth = new MoneyPerMonth(paidLand);

        if (book.Clergy is { } clergy && titheCollected > 0)
        {
            titheCollected = World.Transfer((w, tithePayers), (w, clergy, null), titheCollected, fromWeights: titheClaim);
            double clergySize = 0; foreach (var p in clergy) clergySize += p.Size;
            foreach (var p in clergy) got.Shares.Add((p, titheCollected * (p.Size / clergySize)));   // 配りの重みと同じ＝人数の比（和が正の時だけ聖職者の並びが立つ）
        }
        if (landSales is not null) LandSale.Resolve(w, c, pops, landSales);
        return got;
    }

    /// <summary>月の財政の後半（州の月の後）：利払い・歳入の見込み・減債・国債の金利。直接税は月の頭の徴収 <paramref name="taxes"/> で取り終わっている。</summary>
    internal static void Step(World w, Coefficients c, TaxTaken taxes, double spare = 0, double devalued = 0, double unopenedRoom = 0, double squeezedInterest = 0)
    {
        if (!w.FiscalEnabled) return;
        double payRate = w.FiscalFundingRatio.Value;
        bool underLimit = InterestUnderLimit(w, c);
        double gdp = w.GdpPerMonth.Value, nominalGdp = w.NominalOf(gdp);

        double revenue = taxes.State;   // 今月の徴収（月の頭の Collect）で国庫へ入った直接税
        var pops = w.AllPops().ToList();
        w.GovAvgCouponPerYear = CouponAfterRollover(w, c);
        var (interest, goldDebtBurden, foreignShare) = InterestClaim(w, w.GovAvgCouponPerYear);
        double indirectRevenue = Math.Max(0, w.LastTariffRevenuePerClearing);
        foreach (var r in w.Regions) indirectRevenue -= r.StateSpent[(int)TreasuryCat.StateMonopoly];
        double budgetBase = revenue + indirectRevenue;
        double adminClaim = AdminClaim(w, c, w.AdminSpending, budgetBase);
        double militaryClaim = Math.Max(0, w.LastMilitaryClaimPerMonth.Value);
        double surplus = Math.Max(0, budgetBase - interest - adminClaim - militaryClaim);
        if (Instruments.On) Instruments.Revenue(w, revenue, indirectRevenue);
        w.LastRevenuePerMonth = new MoneyPerMonth(budgetBase); w.LastInterestPerMonth = new MoneyPerMonth(interest);
        w.LastAdminClaimPerMonth = new MoneyPerMonth(adminClaim);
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
            double repay = Math.Min(w.GovDebt.Value, floorRepay);   // 返済は床（残高×BondRepayFracPerMonth・余剰で頭打ち）だけ。豊かさの線の上の余りでは返さない（余りは国庫に残り減税と歳出の読み手へ）
            if (Instruments.On)   // 計器の fsx_s の excessWouldSum 専用（旧の規則なら余りで返した額＝計器の列として残す・計器の無い走りでは求めない）
            {
                double excess = w.Treasury.Value - UtilityAgent.OpulenceLineOf(w);
                if (!(excess > 0)) excess = 0;
                Instruments.FsxRepay(w, floorRepay, repay, excess);
            }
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
        Instruments.ArrearsMonth(w, c, spare, unopenedRoom, squeezedForeign, foreignDebtFrac);   // 計器（読むだけ）：arrears_s
        if (onePredicate) MetallicStandardGate(w, c, owes, broken);
        if (owes) w.InsolvencyMonths = ArrearsCarried(w.InsolvencyMonths, payRate, foreignDebtFrac) + (ArrearsOfMonth(w, c, payRate, spare, unopenedRoom) + squeezedForeign); else w.InsolvencyMonths = 0;
        if (w.InsolvencyMonths >= c.DefaultArrearsMonths)
        {
            RepudiateDebt(w, c);
            w.InsolvencyMonths = 0; w.HadSovereignDefault = true; w.SovereignDefaultCount++;
            if (w.Bank is { } dbank) dbank.Confidence = 0;   // (2174) 正統性への一回の加算は消した＝名簿 128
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

    /// <summary>国の行政費の月の請求＝割合×行政費の段×基数（税＋正の関税＋専売の益）×距離の割増の人口加重の平均。本体の決算（段＝今の段）と予算表の見込み（段＝目標の段・基数＝見込み）が同じこの 1 本を読む。</summary>
    internal static double AdminClaim(World w, Coefficients c, double adminLevel, double budgetBase)
        => c.AdminBudgetFrac.Value * adminLevel * budgetBase * AdminDistanceMean(w);

    public static double AdminDistanceMean(World w)
    {
        double s = 0, n = 0;
        foreach (var r in w.Regions)
        {
            double rp = r.SumPopulation();
            if (!(rp > 0)) continue;
            s += rp * AdminDistanceMul(w, r); n += rp;
        }
        return n > 0 ? s / n : 1.0;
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

    private static bool InterestUnderLimit(World w, Coefficients c)
        => w.LastInterestPerMonth < c.MaxInterestShareOfRevenue * w.LastRevenuePerMonth;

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

    /// <summary>月の請求の和（国の状態を変えない。書くのは州の工事の一覧の作り直し EnsureSites だけ）。月初の決算（Simulation）と AI の先の読みが同じこの 1 本を読む。足す順は変えない（和のビット）。
    /// 州の予算と、教育と薬の割合はそのまま数える（月初は r を掛ける前・AI の先の読みは先月の r がちょうど 1 の時だけ呼ばれる）。regrow＝先月払った額（StateSpent の工場の材料と民営の補助）を請求へ戻す数（1÷先月の r・r＝0 なら 0）。
    /// payQuarter＝四半期の締め月（貢納・招聘の支度金・港の請求が足される）。portThr＝国の港の取扱高の和（締め月だけ読む）。</summary>
    internal static double MonthClaims(World w, double regrow, bool payQuarter, double portThr)
    {
        double claims = (w.LastInterestPerMonth + w.LastWelfareCostPerMonth + w.LastPensionCostPerMonth).Value;
        if (payQuarter) claims += w.LastTributeOutPerQuarter + w.RecruitBudget;   // 四半期の請求（貢納・招聘の支度金）
        // 負の関税の輸出補助（清算ごと・清算の末尾の World.Transfer）＝直近の清算の越境の輸出額で見込む（同国の州どうしの売り買いの分は見込みの外）。
        //   清算は金建て＝自国通貨へ為替で換算して見込む。率は払いの側（清算の末尾）と同じ InternationalMarket.TariffRate。
        claims += InternationalMarket.ExportSubsidyClaim(w);
        foreach (var r in w.Regions)
        {
            if (payQuarter) claims += w.PortStateRequest(r, portThr);
            claims += r.MilitaryBudget + r.NavalBudget + r.AdminBudget + r.InfraBudget + r.SoldierPayBudget
                    + EducationClaim(w, r) + MedicineClaim(w, r)   // (2445) 義務教育・健康保険＝今の値段×量
                    + regrow * (Math.Max(0, r.StateSpent[(int)TreasuryCat.FactoryBuild]) + Math.Max(0, r.StateSpent[(int)TreasuryCat.Subsidy]));   // 先月の工場の材料・民営の補助
            r.EnsureSites();
            foreach (var pr in r.StateSites!) Simulation.AddStateClaim(pr, r, w, ref claims);
        }
        return claims;
    }

    /// <summary>家計が先月に買った量（階級ごとの記帳の和・誰も買わなかった月は欄が null＝0）。</summary>
    private static double HouseholdBought(Market m)
    {
        double q = 0;
        if (m.PopBought is { } b) foreach (double x in b) q += x;
        return q;
    }

    /// <summary>(2445) 州の義務教育の請求＝教育の今の値段×min(国が欲しい量, 家計の後に残る量)。欲しい量＝割合（<see cref="Region.CompulsoryEduFunding"/>）×兵士でない層の必要のうち家計が買わなかった分・
    /// 残る量＝先月の産出−家計が買った量（教育は毎月全部傷む＝在庫は数えない）。買う側は <see cref="EconomyStep.Run"/> の義務教育の段。</summary>
    internal static double EducationClaim(World w, Region r)
    {
        if (!(r.CompulsoryEduFunding > 0) || Catalog.EducationId >= r.Markets.Length) return 0;
        var m = r.Markets[Catalog.EducationId];
        double bought = HouseholdBought(m), need = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier) need += EconomyStep.SchoolNeed(p, w.Coef);
        return m.Price * Math.Min(r.CompulsoryEduFunding * Math.Max(0, need - bought), Math.Max(0, m.LastProduced - bought));
    }

    /// <summary>(2445) 州の健康保険の請求＝薬の今の値段×(1＋専売＋流通)×国の割合×家計が先月に買った薬。買う側の払い（EconomyStep の補助）と同じ式。</summary>
    internal static double MedicineClaim(World w, Region r)
    {
        int g = w.Coef.MedicalGoodId;
        if (!(r.InsuranceCoverage > 0) || g < 0 || g >= r.Markets.Length) return 0;
        var (mono, dist, _, insure) = EconomyStep.BuyerWedge(r, w.Coef, g, false);
        return MedicineClaimOfShare(r.Markets[g], mono, dist, insure);
    }

    /// <summary>計算量の台帳（診断）：請求の和が教育の必要で見た層（POP×財の行へ足す）。reads＝和を作った回数。</summary>
    internal static void CountClaimPops(World w, int reads)
    {
        foreach (var r in w.Regions) if (r.CompulsoryEduFunding > 0) w.Cost[CostLedger.ConsumePopGoods] += (long)reads * r.Pops.Count;
    }

    /// <summary>次に AI が決め直すまで（3 か月）に、自前の金（国庫＋先月の歳入×3）が請求に足りなくなるか。借りと切り下げは数えない＝借りて払えている間も分かる。
    /// 戦争中で借りの門が開いている間は偽＝戦費はまず国債で払い、平時か門が閉じた時に税で払う。数でない値は偽。
    /// 歳入がまだ無い国（生まれてから最初の決算の前）は偽＝親の時の予算だけが残っていて、比べる歳入が無い。先月の支払い率がちょうど 1 の決めだけが呼ぶ（割った国は逼迫の枝が上げる）ので、州の予算は請求の額そのもの。招聘の支度金は決めの後で積まれるので、ここではいつも 0。</summary>
    internal static bool ShortBeforeNextDecision(World w)
    {
        if (!(w.LastRevenuePerMonth > default(MoneyPerMonth))) return false;
        if (w.AtWarNow && BorrowGateOpen(w, w.Coef)) return false;
        double claims = (Calendar.MonthsPerQuarter - 1) * MonthClaims(w, 1, false, 0) + MonthClaims(w, 1, true, w.PortThroughputTotal());
        CountClaimPops(w, 2);
        return w.Treasury.Value + Calendar.PerMonthToPerQuarter(w.LastRevenuePerMonth.Value) < claims;
    }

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
            if (c.TaxConsentWeight > 0) s.ScopeInc = [];
            foreach (var r in w.Regions)
            {
                var (mul, cut, lord) = RuleOf(r, c);
                foreach (var p in r.Pops)
                {
                    s.Pops.Add(p);
                    s.ScopeInc?.Add(InterestGroups.SuffrageInclusion(w, r, p));
                    s.RuleMul.Add(mul); s.RuleCut.Add(cut); s.RuleLord.Add(lord);
                }
            }
            return s;
        }

        /// <summary>州の支配の配り：国庫へ届く割合・領主の取り分の割合（領主の居ない州は 0）・領主の層。</summary>
        internal static (double Mul, double Cut, Pop? Lord) RuleOf(Region r, Coefficients c)
        {
            double ruleDeliver = 1.0 - PoliticalQuantities.Clamp01(c.PrivilegeTaxDiscount.Value);
            Pop? lord = null;
            foreach (var lp in r.Pops) if (lp.ClassId == PopClass.Noble && !lp.IsSoldier && lp.Size > 1e-9) { lord = lp; break; }
            double cut = lord is not null && r.Rule.Length == 4
                ? (PoliticalQuantities.Clamp01(r.Rule[1]) + PoliticalQuantities.Clamp01(r.Rule[0]) * (1.0 - PoliticalQuantities.Clamp01(r.AdminFill))) * (1.0 - ruleDeliver)
                : 0;
            return (Politics.RuleDelivery(r, c), cut, lord);
        }
    }

    /// <summary>層の税の満額（届きを掛ける前）。<paramref name="earned"/>＝掛ける稼ぎ（月）：徴収の側は今の欄 EarnedPerMonth（州の月が 0 に戻す前の、直前の月の稼ぎ）・月の別の所で走る戦争の値踏みは先月の欄 LastEarnedPerMonth。</summary>
    internal static TaxAssessed AssessPop(World w, Coefficients c, Pop p, double earned, double? scopeInc, double incomeRate, double progressiveRate, double pollRate, double landRate)
    {
        double privBase = Privileges.TaxAssessment(w, c, p);
        double consent = 1.0;
        if (c.TaxConsentWeight > 0)
        {
            double voice = InterestGroups.FranchiseVoice(p, w.Suffrage, c);
            if (scopeInc is { } si) voice *= si;
            consent = 1.0 - c.TaxConsentWeight * (1.0 - voice);
        }
        double tax = incomeRate * Math.Max(0, earned) * privBase * consent;
        double kInc = tax, kProg = 0, kPoll = 0, kLand = 0;
        if (progressiveRate > 1e-9 && (p.IsModernElite || p.Closed) && !p.IsSoldier)
        { kProg = progressiveRate * Math.Max(0, earned) * consent; tax += kProg; }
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
        public TaxBook? Taxes;   // 計画が引いた、これから取る税の請求の表（計器 relief_s も同じ表を読む）
        public long SeenPops;   // 食の代金を求めた層の数（計算量の台帳は Simulation が足す＝Relief は盤を書かない）
        public bool Empty => Pops.Count == 0;
    }

    /// <summary>(2277) 給付＝max(x×max(0,C−K), C−S, 0)（届きを掛ける前）。C＝食の代金・S＝これから取る税を引いた手持ち（0 以上）・K＝稼ぎを抜いた手持ち・x＝1 人ずつ数える人の割合。数でない値は 0。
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

    /// <summary>(2277) 月初の給付の計画。救貧法の段から払う（食の代金−手持ち）。助走の間・財政が閉じた国は空。届き（直に治める割合×行政の足り具合）が 0 の州は飛ばす。兵士は給与で養う＝除く。
    /// 計画は徴収の前に立てる＝手持ちは〈貯蓄−これから取る税〉と読む。<paramref name="taxes"/>＝今月の請求の表（月の締め）。渡さない呼び手（画面の予算表）は自分で 1 回作る。</summary>
    internal static ReliefPlan Relief(World w, Coefficients c, SocialSecurityLaw law, TaxBook? taxes = null)
    {
        var plan = new ReliefPlan();
        if (!w.FiscalEnabled || w.WarmupFrozen || ReliefOffForTest) return plan;
        plan.Taxes = taxes ??= TaxBook.Of(w, c);
        double[] bill = new double[0];
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            double reach = Politics.RegionStateReach(r);
            if (!(reach > 0)) continue;
            if (bill.Length < r.Pops.Count) bill = new double[r.Pops.Count];
            plan.SeenPops += r.Pops.Count;
            double[] tax = taxes.ByRegion[ri];
            EconomyStep.FoodBills(r, w, c, bill, out double u, tax);
            if (!(u > 0)) continue;
            for (int k = 0; k < r.Pops.Count; k++)
            {
                var p = r.Pops[k];
                if (p.IsSoldier || !(p.Size > 0) || !(bill[k] > 0)) continue;
                double held = HeldAfterTax(p, tax[k]);
                double x2 = AloneShare(r, p, c, law), x1 = law == SocialSecurityLaw.Pension ? AloneShare(r, p, c, SocialSecurityLaw.Unemployment) : x2;
                double kept = 0;
                if (x2 > 0)
                {
                    double n0 = p.FoodNeed / u;
                    // 月初の EarnedPerMonth＝先月の稼ぎ（州の計算の頭で LastEarnedPerMonth へ移る前・手持ちに入っているのはこの月の分）。税はこの稼ぎに掛かり、これから取る額＝手持ちと稼ぎの両方から同じ額を引く
                    double e = n0 > 1e-9 ? Math.Max(0, p.EarnedPerMonth.AtLeastZero - tax[k]) * p.Size / n0 : 0;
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

    /// <summary>徴収の前に見た層の手持ち＝貯蓄−これから取る税の請求（0 以上）。給付の計画・食の代金の割り振り・計器 relief_s が読む。</summary>
    internal static double HeldAfterTax(Pop p, double claim) => Math.Max(0, p.Savings.AtLeastZero - claim);

    /// <summary>(2277) 計画を払う（国庫→層・支払い率を掛ける・稼ぎに数えない）。社会保障の行と年金の行の 2 回。</summary>
    internal static void PayRelief(World w, ReliefPlan plan, double payRate)
    {
        if (plan.Empty || !(payRate > 0)) return;
        if (plan.WelfareClaim > 0) World.Transfer((w, null), (w, plan.Pops, plan.Welfare), plan.WelfareClaim * payRate, TreasuryCat.Welfare);
        if (plan.PensionClaim > 0) World.Transfer((w, null), (w, plan.Pops, plan.Pension), plan.PensionClaim * payRate, TreasuryCat.Pension);
    }

    internal static MoneyPerMonth LandTaxBase(Pop p) => p.LandRentPerMonth + p.LandTaxBasisAdjPerMonth;

    internal readonly record struct TaxAssessed(double PrivBase, double Consent, double Income, double Progressive, double Poll, double Land, double Total);

    /// <summary>層 1 つの請求（税の満額×届き・領主の取り分・十分の一税）。請求の表（TaxBook）と、借りを返す時に残す次の税（BillKeep.Tax）が同じ式を呼ぶ。足す順は〈所得→累進→人頭→土地〉のまま（満額）に届き m を掛ける。</summary>
    internal static PopClaim ClaimPop(World w, Coefficients c, Pop p, double earned, double? scopeInc, double incomeRate, double progressiveRate, double pollRate, double landRate, double m, double cutFrac, Pop? ruleLord, double titheRate)
    {
        var a = AssessPop(w, c, p, earned, scopeInc, incomeRate, progressiveRate, pollRate, landRate);
        double full = a.Total;
        double tax = full * m, cut = 0; Pop? lord = null;
        if (ruleLord is { } lp && !ReferenceEquals(lp, p) && full * cutFrac > 1e-12) { cut = full * cutFrac; lord = lp; }
        double tithe = TitheClaim(p, earned, titheRate);
        return new PopClaim(a, tax, cut, tithe, tax + cut + tithe, lord);
    }

    internal readonly record struct PopClaim(TaxAssessed A, double Tax, double Cut, double Tithe, double Claims, Pop? Lord);

    internal static double TitheClaim(Pop p, double earned, double titheRate)
        => Politics.IsMassPop(p) && earned > 0 ? titheRate * earned : 0;

    /// <summary>十分の一税の率と受け手の聖職者の並び。率が無いか受け手が居なければ (0, null)。</summary>
    internal static (double Rate, List<Pop>? Clergy) TitheNow(World w, Coefficients c)
    {
        double rate = c.TitheRate.Value * Privileges.TitheDegree(w, c), size = 0;
        if (!(rate > 1e-9)) return (0, null);
        var clergy = new List<Pop>();
        foreach (var p in w.AllPops()) if (p.ClassId == PopClass.Clergy && p.Size > 1e-9) { clergy.Add(p); size += p.Size; }
        return size > 1e-9 ? (rate, clergy) : (0, null);
    }

    internal static double PayRate(Pop p, double claims)
    {
        double held = Math.Max(0, p.Savings.Value);
        return held >= claims ? 1.0 : held / claims;
    }

    /// <summary>税の請求の表（満額・払える率を掛ける前）。月の締めは 1 か月に 1 回だけ作り、給付の計画・徴収・贅沢の割り当て・計器が同じ表を読む（州の月が稼ぎと地代の欄を 0 に戻す前に作る＝直前の月の稼ぎと地代に掛かる）。盤を書かない。</summary>
    internal sealed class TaxBook
    {
        internal readonly TaxScan Scan;
        /// <summary>全ての層の請求（<see cref="TaxScan.Pops"/> の並び・犯罪者の層は 0）。</summary>
        internal readonly PopClaim[] Claims;
        /// <summary>請求の和（税＋領主の取り分＋十分の一税・0 以上）を州ごと・POP の並びで。</summary>
        internal readonly double[][] ByRegion;
        /// <summary>十分の一税の受け手（取らない国は null）。</summary>
        internal readonly List<Pop>? Clergy;

        private TaxBook(World w, Coefficients c, double incomeRate, double progressiveRate, double pollRate, double landRate, bool open)
        {
            Scan = open ? TaxScan.Of(w, c) : new TaxScan();
            Claims = new PopClaim[Scan.Pops.Count];
            (double titheRate, Clergy) = TitheNow(w, c);
            ByRegion = new double[w.Regions.Count][];
            int pi = 0;
            for (int ri = 0; ri < ByRegion.Length; ri++)
            {
                var by = ByRegion[ri] = new double[w.Regions[ri].Pops.Count];
                for (int k = 0; open && k < by.Length; k++, pi++)
                {
                    var p = Scan.Pops[pi]; if (p.IsCriminal) continue;
                    Claims[pi] = ClaimPop(w, c, p, p.EarnedPerMonth.Value, Scan.ScopeInc?[pi], incomeRate, progressiveRate, pollRate, landRate, Scan.RuleMul[pi], Scan.RuleCut[pi], Scan.RuleLord[pi], titheRate);
                    by[k] = Math.Max(0, Claims[pi].Claims);
                }
            }
        }

        /// <summary>層の払える率（今の手持ち÷請求・上は 1）。表を作った後に手持ちが動く（借入・切り下げ）ので、取る時に出す。</summary>
        internal double PayRateOf(int pi) => PayRate(Scan.Pops[pi], Claims[pi].Claims);

        /// <summary>今の率の表（徴収が取る請求）。財政の閉じた国は税を取らない＝全て 0。</summary>
        internal static TaxBook Of(World w, Coefficients c) => new(w, c, w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, w.FiscalEnabled);
        /// <summary>率を渡した表。</summary>
        internal static TaxBook At(World w, Coefficients c, double incomeRate, double progressiveRate, double pollRate, double landRate) => new(w, c, incomeRate, progressiveRate, pollRate, landRate, true);
    }

    /// <summary>率を渡した時に次の徴収が取る 4 つの税（画面の予算表の見込み）。月と月の間の盤＝徴収の前なので、徴収と同じ表と同じ払える率で読む。</summary>
    internal static (double Income, double Progressive, double Poll, double Land) ForecastTax(World w, Coefficients c, double incomeRate, double progressiveRate, double pollRate, double landRate)
    {
        var book = TaxBook.At(w, c, incomeRate, progressiveRate, pollRate, landRate);
        double paidInc = 0, paidProg = 0, paidPoll = 0, paidLand = 0;
        for (int pi = 0; pi < book.Claims.Length; pi++)
        {
            var pc = book.Claims[pi];
            if (!(pc.Claims > 0)) continue;
            var a = pc.A;
            double f = book.Scan.RuleMul[pi] * book.PayRateOf(pi);
            paidInc += a.Income * f; paidProg += a.Progressive * f; paidPoll += a.Poll * f; paidLand += a.Land * f;
        }
        return (paidInc, paidProg, paidPoll, paidLand);
    }

    /// <summary>次の月の頭に取る税のうち、稼ぎによらない分（人頭税・土地税）と、今の稼ぎに掛かる分（所得税・累進税・十分の一税）。領主の取り分も入る。</summary>
    internal readonly record struct TaxAhead(double Fixed, double OnEarned);

    /// <summary>借りを返す時に手元へ残す物（翌月の食の代金と、次の税）を州に 1 回だけ見積もった入れ物。清算の頭・社会移動の上の層の物差し・計器の商人の写しと、銀行の貸しの取り立て（Credit.MoveLoans）が同じ 1 本を読む。荷の借りの在る層の居る州と、貸しを取り立てる州だけが作る。</summary>
    internal readonly record struct BillKeep(EconomyStep.NextFood Food, double Mul, double CutFrac, Pop? Lord, double TitheRate)
    {
        internal bool Known => Food.Known;

        /// <summary><paramref name="titheRate"/>＝国の十分の一税の率（<see cref="TitheNow"/>）。</summary>
        internal static BillKeep Of(World w, Region r, double titheRate)
        {
            var (mul, cut, lord) = TaxScan.RuleOf(r, w.Coef);
            return new(EconomyStep.NextFoodOf(r, w), mul, cut, lord, titheRate);
        }

        /// <summary>州の <paramref name="pop"/> 番目の層が、次の清算の頭で返す荷の代金。</summary>
        internal double Back(World w, Region r, int pop) => r.Pops[pop].BillBack(Food.Of(r, pop), Tax(w, r, pop));

        /// <summary>銀行の貸しの取り立てが、州の <paramref name="pop"/> 番目の層の手元へ残す額＝翌月の食の代金＋次の税。投資家の層は、月の頭に投資の枠が食より先に引かれる（EconomyStep.Run）＝枠を引いた残りで食の代金に届く額を残す。
        /// 貸しの返しは荷の借りと違って稼ぎの欄から引かれない＝次の税は今の稼ぎの全額に掛かる。</summary>
        internal double Hold(World w, Region r, int pop)
        {
            var t = Tax(w, r, pop); double food = Food.Of(r, pop);
            if (pop == r.InvestorPopIndex && EconomyStep.CapitalRuns(r, w.Coef)) food /= w.Coef.IndInvestmentFrac.Remaining(1.0);
            return food + t.Fixed + t.OnEarned;
        }

        /// <summary>次の月の頭の税を、今の稼ぎの欄（清算の頭＝この月の稼ぎ）と今の地代と人数で分けて数える。</summary>
        internal TaxAhead Tax(World w, Region r, int pop)
        {
            var p = r.Pops[pop]; var c = w.Coef;
            if (!w.FiscalEnabled || p.IsCriminal) return default;
            var pc = ClaimPop(w, c, p, p.EarnedPerMonth.Value, c.TaxConsentWeight > 0 ? InterestGroups.SuffrageInclusion(w, r, p) : null, w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, Mul, CutFrac, Lord, TitheRate);
            double share = Mul + (pc.Lord is not null ? CutFrac : 0);
            return new((pc.A.Poll + pc.A.Land) * share, (pc.A.Income + pc.A.Progressive) * share + pc.Tithe);
        }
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

    /// <summary>州の水（上下水道）の予算の請求（月・支払い率を掛ける前）＝min(都市の必要×今の値段, 財布)。財布＝段×行政の割合×使えるお金×州の水の必要÷国の行政の必要
    /// ＝必要 1 単位あたり、行政と同じ額。0 になる所＝水道局の無い州・都市の人 0・使えるお金か行政の必要が正でない（否定形＝非数も 0）。月初の決算と画面の予算表の見込みがこの 1 本を呼ぶ。</summary>
    internal static double WaterBudget(World w, Region r, double adminLevel, double spendable, double nationPop)
    {
        var c = w.Coef;
        double need = c.InfraNeedPerUrban * r.SumUrbanPopulation(), adminNeed = c.AdminNeedPerPop * nationPop;
        if (!(need > 0) || !(adminNeed > 0) || !(spendable > 0) || !EconomyStep.HasProducerOf(r, Catalog.InfrastructureId, r.Markets.Length)) return 0;
        double purse = adminLevel * c.AdminBudgetFrac.Value * spendable * (need / adminNeed);
        return Math.Min(need * Math.Max(r.Markets[Catalog.InfrastructureId].Price, 1e-9), purse);   // 要らない額を請求に載せない（買う量は変わらない）
    }

    /// <summary>(2453) 薬代の式の 1 本＝家計が先月に買った薬×薬の今の値段×(1＋専売＋流通)×国の割合。月の請求（<see cref="MedicineClaim"/>・割合は今の値）と予算表の予想（割合は目標の段の値）が呼ぶ。掛ける順は変えない。</summary>
    internal static double MedicineClaimOfShare(Market m, double stateMonop, double distM, double share)
        => HouseholdBought(m) * m.Price * (1 + (stateMonop + distM)) * share;
}
