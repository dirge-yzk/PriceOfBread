namespace PriceOfBread.SimCore;

public static class MarketFlow
{
    private const double Eps = 1e-9;

    private const double InnerT = 0.5;

    private const double PinnedTol = 1e-8;

    private const double PinnedClosedMaxDev = 0.1;

    private const double PinnedClosedMaxDeficit = 1e-3;

    private const double StepPerTau = 0.1;

    internal static long CntGoodSteps, CntClosedGoods, CntClosedPinned, CntClosedLabor,
        CntDailyStartBand, CntDailyStartHigh, CntDailyPredBand, CntDailyLabor, CntDailyHardBand, CntDailyNaN, CntDailyStep1,
        CntDailyDaysRun, CntDailyDaysSkipped;

    private static void Prefetch(Region region, Good[] live)
    {
        double acc = 0;
        foreach (var g in live)
        {
            var m = region.Markets[g.Id];
            acc += m.Price + m.LastDemand + m.LastProduced + m.LastImport + m.Stock + m.ReservationWage + (m.FlowAsleep ? 1 : 0) + g.RefPrice + (int)g.Tier;
        }
        PrefetchSink += acc;
    }
    [System.ThreadStatic] private static double PrefetchSink;

    public static void StepDay(Region region, Coefficients coef, int days = 1, long[]? cost = null, bool monthStart = true, MinimumWageLaw minWage = MinimumWageLaw.None, World? world = null)
    {
        int h = days;
        double div = Calendar.DaysPerMonth;
        double k = coef.SoftBandSharpness;
        double lnCeilGoods = DetMath.Log(coef.PriceCeilFactor);
        double lnFloorGoods = -DetMath.Log(coef.PriceFloorFactor);
        double effWageMax = coef.WageClampMax;
        double lnCeilWage = DetMath.Log(effWageMax);
        double lnFloorWage = -DetMath.Log(coef.WageClampMin);
        bool closedGoods = h > 1 && lnFloorGoods > Eps && lnCeilGoods > Eps;
        long nSteps = 0, nClosedL = 0, nClosedG = 0, nClosedP = 0, nStart = 0, nStartHi = 0, nPred = 0, nLabor = 0, nHard = 0, nNaN = 0, nStep1 = 0, nRun = 0, nSkip = 0;
        long kLabor = 0, kSvcD = 0, kGoodsD = 0, kRunL = 0, kRunS = 0, kRunG = 0;
        bool insOn = Instruments.On;
        if (monthStart && cost is not null)
        {
            long deadM = 0;
            foreach (var mk in region.Markets) if (mk.LastDemand == 0.0 && mk.LastProduced == 0.0 && mk.Stock == 0.0) deadM++;
            cost[CostLedger.DeadMarketMonth] += deadM;
        }
        var live = region.EnsureLiveGoods();
        Prefetch(region, live);
        long nAsleep = 0;
        bool services = false;
        foreach (var good in live)
        {
            int gi = good.Id;
            if (IsPersonalService(good)) { services = true; continue; }
            var m = region.Markets[gi];
            if (!monthStart && m.FlowAsleep) { nAsleep++; continue; }
            m.FlowAsleep = false;
            double totalDemand = m.LastDemand;
            if (totalDemand < Eps && m.LastProduced < Eps) continue;
            nSteps++;

            m.TargetStock = TargetStockOf(coef, totalDemand);   // (1510) 目標＝需要×覆う月数（床を外した）・(1712) 開幕の解き（Simulation.SolveOpeningStockCredit）と同じ関数
            double gap = (m.TargetStock - m.Stock) / (m.TargetStock + System.Math.Sqrt(m.TargetStock * System.Math.Max(m.Stock, 0)) + Eps);   // (1793) c236sq 在庫の差＝1−√(在庫÷目標)（上は在庫 0 で 1・下は飽和しない＝在庫の山の大きさが値段に効き続ける）・√ の中の max(在庫,0) は丸めの −ε で NaN を出さない守り
            double supply = MarketSupply(good, m);
            if (insOn && monthStart) Instruments.ImcapCount(region, good);   // (1592) c181im 計器 imcap_s・(1902) c265pr 旧と新の供給（流れに輸入を読む・読まない）を計器が自分で数える

            double pl = region.PriceLevel;
            if (good.Tier == GoodTier.Service)
            {
                double flow = (totalDemand - supply) / (totalDemand + supply + Eps);
                double adj = coef.FlowAdjustSpeed * flow / div;
                double wrp = good.RefPrice * pl;
                double mwFloor = 0;
                if (minWage != MinimumWageLaw.None && MinimumWageFloor.Applies(minWage, gi))
                {
                    mwFloor = MinimumWageFloor.AbsFloor(region, gi, wrp * effWageMax, minWage);
                    if (cost is not null) cost[CostLedger.MinimumWageBasketScans] += region.Goods.Count + region.Producers.Count;
                }
                bool laborClosed = h > 1;   // 帯の床は置かない
                double P = m.Price, RW = m.ReservationWage;
                int run = 0;
                while (run < h)
                {
                    run++;
                    double target = P * (1 + adj);
                    double rw = RW;
                    if (!(rw > Eps)) rw = P;
                    double rwSpeed = target >= rw ? coef.ReservationWageRisePerDay : coef.ReservationWageFallPerDay;
                    rw = PoliticalQuantities.Toward(rw, target, rwSpeed);
                    double want = System.Math.Max(target, rw);
                    double p1 = want < wrp
                        ? System.Math.Max(want, Eps)
                        : SoftBandLn(want, wrp, lnFloorWage, lnCeilWage, k);
                    bool free1 = laborClosed && run == 1 && want < wrp && !(mwFloor > 0 && p1 < mwFloor);
                    if (mwFloor > 0 && p1 < mwFloor) p1 = mwFloor;
                    bool still = Same(p1, P) && Same(rw, RW);
                    P = p1; RW = rw;
                    if (still) break;
                    if (free1 && LaborClosed(P, RW, adj, h - 1, wrp, mwFloor, coef.ReservationWageRisePerDay, coef.ReservationWageFallPerDay, out double pL))
                    {
                        P = pL; RW = pL;
                        nClosedL++;
                        break;
                    }
                }
                m.ReservationWage = RW;
                m.Price = P;
                if (insOn) Instruments.LwStep(region, gi, P, mwFloor);
                if (h == 1) nStep1++; else nLabor++;
                nRun += run; nSkip += h - run; kLabor++; kRunL += run;
            }
            else
            {
                double rp = System.Math.Max(good.RefPrice * pl, Eps);
                double demandRaw = totalDemand + m.LastExport;   // 輸出も値段に映る（需給差の需要の側に前の月の輸出を足す・在庫の目標には入れない）
                double P0 = m.Price;
                bool pinned = !(supply > Eps * demandRaw) && P0 > rp;
                if (closedGoods)
                {
                    double t0 = BandT(P0, rp, lnFloorGoods, lnCeilGoods, out _, out double u0);
                    if (System.Math.Abs(t0) < InnerT)
                    {
                        int hs = SubStep(h, u0, coef, div, out double amp0);
                        double Ps = P0, us = u0; bool inner = true;
                        for (int dn = 0; dn < h; dn += hs)
                        {
                            if (dn > 0 && !(System.Math.Abs(BandT(Ps, rp, lnFloorGoods, lnCeilGoods, out _, out us)) < InnerT)) { inner = false; break; }
                            double g1 = 1 + (dn == 0 && Ps >= Eps ? GoodsYAmp(Ps, rp, demandRaw, supply, gap, coef, div, amp0) : GoodsY(Ps, rp, demandRaw, supply, gap, coef, div, Ps >= Eps ? us : DetMath.Log(Ps / rp)));
                            double tp = BandT(Ps * DetMath.Pow(g1, hs), rp, lnFloorGoods, lnCeilGoods, out double lp, out _);
                            if (!(g1 > 0 && System.Math.Abs(tp) < InnerT)) { inner = false; break; }
                            Ps = rp * DetMath.Exp(lp * SoftT(tp, k, hs));
                        }
                        if (inner)
                        {
                            m.Price = Ps;
                            nClosedG++;
                            continue;
                        }
                        nPred++;
                    }
                    else if (MultiNationSim.TimeOn && double.IsNaN(t0)) nNaN++;
                    else if (pinned && PinnedClosed(P0, rp, u0, demandRaw, supply, gap, coef, div, lnCeilGoods, k, h, out double pc, out bool atRest))
                    {
                        m.Price = pc;
                        if (atRest) m.FlowAsleep = true;
                        nClosedP++;
                        continue;
                    }
                    else { nStart++; if (MultiNationSim.TimeOn && t0 > 0) nStartHi++; }
                }
                else if (h == 1) nStep1++;
                else nHard++;
                double P = P0;
                int run = 0;
                while (run < h)
                {
                    run++;
                    double p1 = P * (1 + GoodsY(P, rp, demandRaw, supply, gap, coef, div, DetMath.Log(P / rp)));
                    p1 = SoftBandLn(p1, rp, lnFloorGoods, lnCeilGoods, k);
                    bool still = Same(p1, P) || (pinned && System.Math.Abs(p1 - P) <= PinnedTol * P);
                    P = p1;
                    if (still) { if (pinned) m.FlowAsleep = true; break; }
                }
                m.Price = P;
                nRun += run; nSkip += h - run; kGoodsD++; kRunG += run;
            }
        }
        if (services) StepServices(region, coef, h, live, world, insOn && monthStart, ref nSteps, ref kSvcD, ref kRunS);
        nRun += kRunS;
        if (insOn) Instruments.PxStep(region, live.Length, nSteps, nAsleep, kLabor, kSvcD, nClosedG, nClosedP, kGoodsD, kRunL, kRunS, kRunG);
        if (cost is not null) cost[CostLedger.PriceGoods] += live.Length - nAsleep;
        if (cost is not null) cost[CostLedger.PriceDailyRuns] += nRun;
        if (MultiNationSim.TimeOn)
        {
            System.Threading.Interlocked.Add(ref CntGoodSteps, nSteps);
            System.Threading.Interlocked.Add(ref CntClosedGoods, nClosedG);
            System.Threading.Interlocked.Add(ref CntClosedPinned, nClosedP);
            System.Threading.Interlocked.Add(ref CntDailyStartBand, nStart);
            System.Threading.Interlocked.Add(ref CntDailyStartHigh, nStartHi);
            System.Threading.Interlocked.Add(ref CntDailyPredBand, nPred);
            System.Threading.Interlocked.Add(ref CntDailyLabor, nLabor);
            System.Threading.Interlocked.Add(ref CntClosedLabor, nClosedL);
            System.Threading.Interlocked.Add(ref CntDailyHardBand, nHard);
            System.Threading.Interlocked.Add(ref CntDailyNaN, nNaN);
            System.Threading.Interlocked.Add(ref CntDailyStep1, nStep1);
            System.Threading.Interlocked.Add(ref CntDailyDaysRun, nRun);
            System.Threading.Interlocked.Add(ref CntDailyDaysSkipped, nSkip);
        }
    }

    /// <summary>値段の歩が読む先月の供給＝作った量と、需要までの在庫の大きい方。</summary>
    private static double MarketSupply(Good good, Market m)
    {
        double flowIn = m.LastProduced;   // (1902) c265pr 届いた輸入は Stock に入っている＝流れの側では読まず stockSide の側で 1 度だけ（不足を 1 回で埋めた量を〈毎月来る流れ〉に見ない）
        double stockSide = m.LastProduced + m.Stock;   // (1479) c160im 着いた輸入は Stock に入っている＝min の側は産出＋備蓄（輸入を 1 度だけ）
        stockSide += m.LastExport;   // (1576) c178im 出た輸出は需要の側（demandRaw）で数える＝備蓄の項は清算で引かれる前へ戻す（輸出を 1 度だけ）
        double capD = m.LastDemand;
        if (good.Tier != GoodTier.Service) capD += m.LastExport;   // (1592) c181im 上限は需要の側（財の枝の demandRaw＝D＋X）と同じ量・役務は需要の側が D＝上限も D（役務は NonTradeable で清算が飛ばす＝LastExport は立たない）
        return System.Math.Max(flowIn, System.Math.Min(stockSide, capD));
    }

    /// <summary>人が作り、値段の帯を持たない役務（教育・医療・行政・上下水道・家事奉仕）。労働の 3 財は入らない（工場が払えない分まで買う所を直す線が、労働の帯を受け持つ）。</summary>
    private static bool IsPersonalService(Good g) => g.Tier == GoodTier.Service && !Catalog.IsLaborGood(g.Id);

    /// <summary>役務の作り手 1 つの、歩の頭の能力と 1 単位の費用（この歩の中だけの値）。</summary>
    private readonly record struct ServiceMaker(Producer Maker, double Capacity, double Cost);

    [System.ThreadStatic] private static List<ServiceMaker>? _makers;

    /// <summary>役務の値段の歩。投入（薬・紙・鋼・労働力）の値段が動いた後に回す＝ここで読む費用が、月の締めで作り手が計画に読む費用と同じになる（ずれると、能力の余る市場で作り手が作り過ぎと休みを繰り返す）。
    /// 上下の端は無い。上は買い手（家計の財布・国の予算）が、下は作り手の採算が止める。</summary>
    private static void StepServices(Region region, Coefficients coef, int days, Good[] live, World? world, bool count, ref long steps, ref long markets, ref long runs)
    {
        var makers = _makers ??= [];
        foreach (var good in live)
        {
            if (!IsPersonalService(good)) continue;
            var m = region.Markets[good.Id];
            m.FlowAsleep = false;
            if (m.LastDemand < Eps && m.LastProduced < Eps) continue;
            steps++; markets++;
            m.TargetStock = TargetStockOf(coef, m.LastDemand);
            if (count) Instruments.ImcapCount(region, good);
            CollectMakers(region, good.Id, coef, world, makers);
            m.Price = ServicePrice(m.Price, m.LastDemand, MarketSupply(good, m), makers, coef, days, out int run);
            runs += run;
        }
        makers.Clear();
    }

    /// <summary>その役務の作り手を並べる。能力は先月の計画が書いた値（役務の作り手は休まず倒産もしない＝毎月書く）。1 人も居ない作り手は 1 人分の能力で数える＝〈1 人が開業したら受ける値段〉で値段の上がりが止まる。</summary>
    private static void CollectMakers(Region region, int goodId, Coefficients coef, World? world, List<ServiceMaker> makers)
    {
        makers.Clear();
        foreach (var s in region.Producers)
        {
            if (s.GoodId != goodId || s.LaborPopIndex < 0) continue;
            double capacity = System.Math.Max(s.Capacity, Meritocracy.OnePersonOutput(region, s, coef));
            if (capacity > 0) makers.Add(new(s, capacity, EconomyStep.MineralSelfCost(s, region, coef, world) + EconomyStep.InputCostPerUnit(s, region, region, coef)));   // 否定形＝NaN は数えない
        }
    }

    /// <summary>値段 <paramref name="price"/> で売り手が出す量＝先月の供給 <paramref name="read"/> と、Σ能力×採算（作り手の計画と同じ <see cref="EconomyStep.ProfitFactor"/>）の大きい方。
    /// 採算が満ちる手前では、作り手の計画と同じく先月の材料の届きも掛ける＝手の空いた作り手が、届かない分だけ多く計画する所まで値段が上がる（掛けないと、計画も作る量も届きの割合で縮み、足りが届きの 2 乗へ落ちる）。
    /// 採算が満ちた作り手は、値段が上がっても計画を増やせない＝材料の不足は数えず、居る人の数だけで決まる（薬の無い医者の値段は、医者の数で止まる）。値段について増える向きは保たれる。</summary>
    private static double ServiceSupply(double price, double read, List<ServiceMaker> makers, Coefficients coef)
    {
        double able = 0;
        foreach (var k in makers)
        {
            double profit = EconomyStep.ProfitFactor(k.Maker, price, k.Cost, coef);
            able += k.Capacity * profit * (profit < 1 ? k.Maker.LastInputFill : 1.0);
        }
        return System.Math.Max(read, able);
    }

    /// <summary>需要 <paramref name="demand"/> の月の <paramref name="days"/> 日ぶんの歩。採算は日ごとの値段で読み直す。1 日の歩が需要と供給の釣り合う値段をまたぐ時は、釣り合う値段で止まる
    /// （日をいくら細かく割っても着く所。能力が需要の何千倍も在る上下水道では、またいだまま月を終えると作り手の計画が 0 か桁違いの作り過ぎになる）。</summary>
    private static double ServicePrice(double price, double demand, double read, List<ServiceMaker> makers, Coefficients coef, int days, out int run)
    {
        double supply = ServiceSupply(price, read, makers, coef), div = Calendar.DaysPerMonth;
        for (run = 0; run < days;)
        {
            run++;
            double next = price * (1 + coef.FlowAdjustSpeed * ((demand - supply) / (demand + supply + Eps)) / div);
            if (Same(next, price)) break;
            double there = ServiceSupply(next, read, makers, coef);
            if ((demand - supply) * (demand - there) < 0)
            {
                double lo = System.Math.Min(price, next), hi = System.Math.Max(price, next);
                for (double mid = lo + (hi - lo) / 2; mid > lo && mid < hi; mid = lo + (hi - lo) / 2)
                    if (ServiceSupply(mid, read, makers, coef) < demand) lo = mid; else hi = mid;
                return hi;
            }
            price = next; supply = there;
        }
        return price;
    }

    private static double GoodsY(double price, double rp, double demandRaw, double supply, double gap, Coefficients coef, double div, double lnDev)
    {
        return GoodsYAmp(price, rp, demandRaw, supply, gap, coef, div, AmpOf(lnDev, coef));
    }

    private static double AmpOf(double lnDev, Coefficients coef)
    {
        double lnRef = coef.PriceAmpLnScale;
        double ndist = System.Math.Min(1.0, System.Math.Abs(lnDev) / lnRef);
        return coef.PriceAmpCenter + (coef.PriceAmpEdge - coef.PriceAmpCenter) * (ndist == 1.0 ? 1.0 : DetMath.Pow(ndist, coef.PriceAmpPower));
    }

    private static double GoodsYAmp(double price, double rp, double demandRaw, double supply, double gap, Coefficients coef, double div, double amp)
    {
        double dev = price / rp;
        double e = coef.PriceElasticity;
        double eD = demandRaw * DetMath.Pow(dev, -e);
        double eS = supply == 0 && dev > 0 && dev <= double.MaxValue && e >= 0 && e <= 1 ? supply : supply * DetMath.Pow(dev, e);
        double flow = (eD - eS) / (eD + eS + Eps);
        return (coef.PriceAdjustSpeed * gap + coef.FlowAdjustSpeed * flow) / div * amp;
    }

    private static bool Same(double a, double b) => System.BitConverter.DoubleToInt64Bits(a) == System.BitConverter.DoubleToInt64Bits(b);

    private static double BandT(double price, double rp, double lnFloorPos, double lnCeilPos, out double L, out double u)
    {
        u = DetMath.Log(System.Math.Max(price, Eps) / rp);
        L = u >= 0 ? lnCeilPos : lnFloorPos;
        return u / L;
    }

    internal static bool LaborClosed(double P1, double RW1, double adj, int n, double wrp, double mwFloor, double rise, double fall, out double P)
    {
        P = P1;
        double g = 1 + adj;
        if (!(n >= 1) || !(g > 0) || !(RW1 > Eps)) return false;
        if (adj >= 0)
        {
            if (!(rise == 1.0)) return false;
            double t2 = P1 * g;
            if (!(t2 >= RW1) || !(t2 > Eps)) return false;
            if (mwFloor > 0 && !(t2 >= mwFloor)) return false;
            double pe = P1 * DetMath.Pow(g, n);
            if (!(pe < wrp)) return false;
            P = pe; return true;
        }
        if (!(fall > 0 && fall < 1)) return false;
        double t = P1 * g;
        if (!(t < RW1)) return false;
        double rw2 = RW1 + (t - RW1) * fall;
        if (!(rw2 < wrp)) return false;
        double p = n == 1 ? rw2 : rw2 * DetMath.Pow(1 + fall * adj, n - 1);
        if (!(p > Eps) || (mwFloor > 0 && !(p >= mwFloor))) return false;
        P = p; return true;
    }

    private static bool PinnedClosed(double P0, double rp, double u0, double demandRaw, double supply, double gap, Coefficients coef, double div, double L, double k, int h,
                                     out double P, out bool atRest)
    {
        P = P0; atRest = false;
        if (!(u0 >= coef.PriceAmpLnScale) || !(L > Eps)) return false;
        double eD = demandRaw * DetMath.Pow(P0 / rp, -coef.PriceElasticity);
        if (!(Eps < PinnedClosedMaxDeficit * (eD + Eps))) return false;
        double y = GoodsY(P0, rp, demandRaw, supply, gap, coef, div, u0);
        if (!(y > -1)) return false;
        double c = DetMath.Log(1 + y) / L;
        double t0 = u0 / L, t = t0, xk = 0, b = 0, root = 0, x = 0;
        bool conv = false;
        for (int it = 0; it < 40; it++)
        {
            x = t + c;
            if (!(x > 0)) return false;
            xk = DetMath.Pow(x, k); b = 1 + xk; root = DetMath.Pow(b, 1.0 / k);
            double dt = (x / root - t) / (1.0 / (root * b) - 1);
            t -= dt;
            if (!(System.Math.Abs(dt) > 1e-15)) { conv = !double.IsNaN(t); break; }
        }
        if (!conv || !(t * L >= coef.PriceAmpLnScale)) return false;
        double e0 = t0 - t;
        if (!(System.Math.Abs(e0) * L < PinnedClosedMaxDev)) return false;
        SecondOrderCoef(t, c, k, out double rho, out double a);
        double eh = SecondOrderEh(rho, a, e0, h);
        double p = rp * DetMath.Exp(L * (t + eh));
        if (!(p > 0) || double.IsInfinity(p)) return false;
        P = p;
        atRest = !(L * (1 - rho) * System.Math.Abs(eh) > PinnedTol);
        return true;
    }

    private static int SubStep(int h, double lnDev, Coefficients coef, double div, out double amp)
    {
        amp = AmpOf(lnDev, coef);
        double g = coef.FlowAdjustSpeed * coef.PriceElasticity / div * amp;
        int hs = h;
        while (hs > 1 && hs * g > StepPerTau) { hs--; while (hs > 1 && h % hs != 0) hs--; }
        return hs;
    }

    /// <summary>(1392) 軟らかい帯の 2 次の展開の係数（PinnedClosed が読む）＝t の近くの rho（1 刻みの縮み）と a（曲率）。x＝t＋c が正の前提（呼び手が確かめ済み）。</summary>
    private static void SecondOrderCoef(double t, double c, double k, out double rho, out double a)
    {
        double x = t + c, xk = DetMath.Pow(x, k), b = 1 + xk, root = DetMath.Pow(b, 1.0 / k);
        rho = 1.0 / (root * b);
        double s2 = -(k + 1) * (xk / x) / (root * b * b);
        a = s2 / (2 * rho * (1 - rho));
    }

    /// <summary>(1392) h 刻み後の差の 2 次の展開（e0＝初めの差・rho・a は SecondOrderCoef）。</summary>
    private static double SecondOrderEh(double rho, double a, double e0, int h)
    {
        double z = DetMath.Pow(rho, h) * (e0 + a * e0 * e0);
        return z - a * z * z;
    }

    private static double SoftT(double t, double k, int h)
        => t / DetMath.Pow(1 + h * DetMath.Pow(System.Math.Abs(t), k), 1.0 / k);

    internal static double SoftBandLn(double price, double rp, double lnFloorPos, double lnCeilPos, double sharpness)
    {
        double u = DetMath.Log(System.Math.Max(price, Eps) / rp);
        double L = u >= 0 ? lnCeilPos : lnFloorPos;
        if (L <= Eps) return rp;
        double t = u / L;
        double k = sharpness;
        double soft = SoftT(t, k, 1);   // (1392) h=1 の SoftT（1×x は x と同じビット）
        return rp * DetMath.Exp(L * soft);
    }

    /// <summary>(1712) 市場の在庫目標＝需要×覆う月数（TargetStockBuffer）。月の流れ（Run）と開幕の解き（Simulation.SolveOpeningStockCredit）が同じこの 1 本を呼ぶ。</summary>
    internal static double TargetStockOf(Coefficients coef, double demand) => coef.TargetStockBuffer * demand;
}
