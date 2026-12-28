namespace PriceOfBread.SimCore;

public static class MarketFlow
{
    private const double Eps = 1e-9;

    private const double InnerT = 0.5;

    private const double PinnedTol = 1e-8;

    private const double PinnedClosedMaxDev = 0.1;

    private const double PinnedClosedMaxDeficit = 1e-3;

    private const double StepPerTau = 0.1;

    internal static long CntGoodSteps, CntClosedGoods, CntClosedService, CntClosedPinned, CntClosedLabor,
        CntDailyStartBand, CntDailyStartHigh, CntDailyStartService, CntDailyPredBand, CntDailyLabor, CntDailyHardBand, CntDailyNaN, CntDailyStep1,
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

    public static void StepDay(Region region, Coefficients coef, int days = 1, long[]? cost = null, bool monthStart = true, MinimumWageLaw minWage = MinimumWageLaw.None)
    {
        int h = days;
        double div = Calendar.DaysPerMonth;
        double k = coef.SoftBandSharpness;
        double lnCeilGoods = DetMath.Log(coef.PriceCeilFactor);
        double lnFloorGoods = -DetMath.Log(coef.PriceFloorFactor);
        double effWageMax = coef.WageClampMax;
        double lnCeilWage = DetMath.Log(effWageMax);
        double lnFloorWage = -DetMath.Log(coef.WageClampMin);
        long nSteps = 0, nClosedL = 0, nClosedG = 0, nClosedS = 0, nClosedP = 0, nStart = 0, nStartHi = 0, nStartSvc = 0, nPred = 0, nLabor = 0, nHard = 0, nNaN = 0, nStep1 = 0, nRun = 0, nSkip = 0;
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
        foreach (var good in live)
        {
            int gi = good.Id;
            var m = region.Markets[gi];
            if (!monthStart && m.FlowAsleep) { nAsleep++; continue; }
            m.FlowAsleep = false;
            double totalDemand = m.LastDemand;
            if (totalDemand < Eps && m.LastProduced < Eps) continue;
            nSteps++;

            m.TargetStock = TargetStockOf(coef, totalDemand);   // (1510) 目標＝需要×覆う月数（床を外した）・(1712) 開幕の解き（Simulation.SolveOpeningStockCredit）と同じ関数
            if (insOn && monthStart) Instruments.ImcapCount(region, good);   // (1592) c181im 計器 imcap_s・(1902) c265pr 旧と新の供給（流れに輸入を読む・読まない）を計器が自分で数える

            double pl = region.PriceLevel;
            if (good.Tier == GoodTier.Service)
            {
                double supply = SupplyOf(m.LastProduced, m.Stock, m.LastExport, totalDemand);   // (1592) c181im 役務は需要の側が D＝上限も D（役務は NonTradeable で清算が飛ばす＝LastExport は立たない）
                double flow = (totalDemand - supply) / (totalDemand + supply + Eps);
                double adj = coef.FlowAdjustSpeed * flow / div;
                double wrp = good.RefPrice * pl;
                if (Catalog.IsLaborGood(gi))
                {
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
                    // 〔例外 ⑧ A133〕家事奉仕だけは財の側の広い帯（止まる所は供給 0 で参照の約 21.8 倍・下見の腕 10 種の最大は 9 倍＝その腕では帯は値段を止めていない）。買い手が全て家計で、値段が上がれば欲しい量が減る。供給 0 の役務の値段を決める形ができたら消す〈AI の推奨・確認待ち〉
                    bool wide = gi == Catalog.DomesticServiceId;
                    double lnFloorSvc = wide ? lnFloorGoods : lnFloorWage, lnCeilSvc = wide ? lnCeilGoods : lnCeilWage;
                    bool closedSvc = h > 1 && lnFloorSvc > Eps && lnCeilSvc > Eps;
                    double P0 = m.Price;
                    if (closedSvc)
                    {
                        double t0 = BandT(P0, wrp, lnFloorSvc, lnCeilSvc, out _, out _);
                        if (System.Math.Abs(t0) < InnerT)
                        {
                            double g1 = 1 + adj;
                            double tp = BandT(P0 * DetMath.Pow(g1, h), wrp, lnFloorSvc, lnCeilSvc, out double lp, out _);
                            if (g1 > 0 && System.Math.Abs(tp) < InnerT)
                            {
                                m.Price = wrp * DetMath.Exp(lp * SoftT(tp, k, h));
                                nClosedS++;
                                continue;
                            }
                            nPred++;
                        }
                        else if (MultiNationSim.TimeOn && double.IsNaN(t0)) nNaN++;
                        else { nStart++; if (MultiNationSim.TimeOn) { nStartSvc++; if (t0 > 0) nStartHi++; } }
                    }
                    else if (h == 1) nStep1++;
                    else nHard++;
                    if (closedSvc && ServiceClosed(P0, wrp, adj, lnFloorSvc, lnCeilSvc, k, h, out double psc, coef.ServiceClosedMaxCurv))
                    {
                        m.Price = psc;
                        nClosedS++;
                        continue;
                    }
                    double P = P0;
                    int run = 0;
                    while (run < h)
                    {
                        run++;
                        double p1 = SoftBandLn(P * (1 + adj), wrp, lnFloorSvc, lnCeilSvc, k);
                        bool still = Same(p1, P);
                        P = p1;
                        if (still) break;
                    }
                    m.Price = P;
                    nRun += run; nSkip += h - run; kSvcD++; kRunS += run;
                }
            }
            else
            {
                m.Price = GoodsStep(coef, lnFloorGoods, lnCeilGoods, m.Price, totalDemand, m.LastProduced, m.Stock, m.LastExport, System.Math.Max(good.RefPrice * pl, Eps), h, out var walk);
                if (walk.AtRest) m.FlowAsleep = true;
                switch (walk.Path)
                {
                    case GoodsPath.Closed: nClosedG++; continue;
                    case GoodsPath.Pinned: nClosedP++; continue;
                    case GoodsPath.Step1: nStep1++; break;
                    case GoodsPath.Hard: nHard++; break;
                    case GoodsPath.Pred: nPred++; break;
                    case GoodsPath.NaN: nNaN++; break;
                    case GoodsPath.High: nStart++; nStartHi++; break;
                    default: nStart++; break;
                }
                nRun += walk.Run; nSkip += h - walk.Run; kGoodsD++; kRunG += walk.Run;
            }
        }
        if (insOn) Instruments.PxStep(region, live.Length, nSteps, nAsleep, kLabor, nClosedS, kSvcD, nClosedG, nClosedP, kGoodsD, kRunL, kRunS, kRunG);
        if (cost is not null) cost[CostLedger.PriceGoods] += live.Length - nAsleep;
        if (cost is not null) cost[CostLedger.PriceDailyRuns] += nRun;
        if (MultiNationSim.TimeOn)
        {
            System.Threading.Interlocked.Add(ref CntGoodSteps, nSteps);
            System.Threading.Interlocked.Add(ref CntClosedGoods, nClosedG);
            System.Threading.Interlocked.Add(ref CntClosedService, nClosedS);
            System.Threading.Interlocked.Add(ref CntClosedPinned, nClosedP);
            System.Threading.Interlocked.Add(ref CntDailyStartBand, nStart);
            System.Threading.Interlocked.Add(ref CntDailyStartHigh, nStartHi);
            System.Threading.Interlocked.Add(ref CntDailyStartService, nStartSvc);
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

    internal enum GoodsPath : byte { Closed, Pinned, Step1, Hard, Pred, NaN, Low, High }

    /// <summary>財の値段の歩みの道の記録（値段そのものではない）：Path＝通った道・Run＝1 日ずつ歩いた日数・AtRest＝供給の無い財が止まる値段に着いた。</summary>
    internal struct GoodsWalk { public GoodsPath Path; public int Run; public bool AtRest; }

    /// <summary>供給の読み＝max（産出, min（産出＋在庫＋出た輸出, 需要の側 cap））。
    /// (1902) c265pr 届いた輸入は在庫に入っている＝流れの側では読まない・(1479) c160im 輸入は在庫の側で 1 度だけ・(1576) c178im 出た輸出は在庫の側へ戻す。cap は財なら需要＋輸出（(1592) c181im）・役務なら需要。</summary>
    private static double SupplyOf(double produced, double stock, double export, double cap)
        => System.Math.Max(produced, System.Math.Min(produced + stock + export, cap));

    /// <summary>1 つの州の 1 つの財の値段を h 日進めた値段（純関数＝市場を書かない）。国内の値段（StepDay）と、清算の買い手の先読みが同じこの 1 本を呼ぶ。
    /// 引数＝今の値段・前の月の需要・産出・在庫・輸出・基準の値段（参照×物価）・日数。在庫の目標は中で作る（TargetStockOf）。</summary>
    internal static double GoodsStep(Coefficients coef, double lnFloorGoods, double lnCeilGoods, double P0, double demand, double produced, double stock, double export, double rp, int h, out GoodsWalk walk)
    {
        walk = default;
        double div = Calendar.DaysPerMonth, k = coef.SoftBandSharpness;
        double target = TargetStockOf(coef, demand);
        double gap = (target - stock) / (target + System.Math.Sqrt(target * System.Math.Max(stock, 0)) + Eps);   // (1793) c236sq 在庫の差＝1−√(在庫÷目標)（上は在庫 0 で 1・下は飽和しない＝在庫の山の大きさが値段に効き続ける）・√ の中の max(在庫,0) は丸めの −ε で NaN を出さない守り
        double demandRaw = demand + export;   // 輸出も値段に映る（需給差の需要の側に前の月の輸出を足す・在庫の目標には入れない）
        double supply = SupplyOf(produced, stock, export, demandRaw);
        bool pinned = !(supply > Eps * demandRaw) && P0 > rp;
        if (h > 1 && lnFloorGoods > Eps && lnCeilGoods > Eps)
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
                if (inner) return Ps;   // walk.Path＝Closed
                walk.Path = GoodsPath.Pred;
            }
            else if (double.IsNaN(t0)) walk.Path = GoodsPath.NaN;
            else if (pinned && PinnedClosed(P0, rp, u0, demandRaw, supply, gap, coef, div, lnCeilGoods, k, h, out double pc, out bool atRest))
            {
                walk.Path = GoodsPath.Pinned; walk.AtRest = atRest;
                return pc;
            }
            else walk.Path = t0 > 0 ? GoodsPath.High : GoodsPath.Low;
        }
        else walk.Path = h == 1 ? GoodsPath.Step1 : GoodsPath.Hard;
        double P = P0;
        int run = 0;
        while (run < h)
        {
            run++;
            double p1 = P * (1 + GoodsY(P, rp, demandRaw, supply, gap, coef, div, DetMath.Log(P / rp)));
            p1 = SoftBandLn(p1, rp, lnFloorGoods, lnCeilGoods, k);
            bool still = Same(p1, P) || (pinned && System.Math.Abs(p1 - P) <= PinnedTol * P);
            P = p1;
            if (still) { walk.AtRest = pinned; break; }
        }
        walk.Run = run;
        return P;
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

    internal static bool ServiceClosed(double P0, double rp, double adj, double lnFloor, double lnCeil, double k, int h, out double P, double maxCurv = 0.05)
    {
        P = P0;
        if (!(adj > -1) || adj == 0) return false;
        double u0 = DetMath.Log(System.Math.Max(P0, Eps) / rp);
        double lnc = DetMath.Log(1 + adj);
        double sg = lnc > 0 ? 1.0 : -1.0;
        if (!(u0 * sg >= 0)) return false;
        double L = sg > 0 ? lnCeil : lnFloor;
        if (!(L > Eps)) return false;
        double c = sg * lnc / L, t0 = sg * u0 / L, t = t0, xk = 0, b = 0, root = 0, x = 0;
        bool conv = false;
        for (int it = 0; it < 40; it++)
        {
            x = t + c;
            if (!(x > 0)) return false;
            xk = DetMath.Pow(x, k); b = 1 + xk; root = DetMath.Pow(b, 1.0 / k);
            double dt = (x / root - t) / (1.0 / (root * b) - 1);
            t -= dt;
            if (!(System.Math.Abs(dt) > 1e-13)) { conv = !double.IsNaN(t); break; }
        }
        if (!conv || !(t > 0)) return false;
        double e0 = t0 - t;
        if (!(System.Math.Abs(e0) * L < PinnedClosedMaxDev)) return false;
        SecondOrderCoef(t, c, k, out double rho, out double a);
        if (!(System.Math.Abs(a * e0) < maxCurv)) return false;
        double eh = SecondOrderEh(rho, a, e0, h);
        double p = rp * DetMath.Exp(sg * L * (t + eh));
        if (!(p > 0) || double.IsInfinity(p)) return false;
        P = p;
        return true;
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

    /// <summary>(1392) 軟らかい帯の 2 次の展開の係数（ServiceClosed と PinnedClosed で共通）＝t の近くの rho（1 刻みの縮み）と a（曲率）。x＝t＋c が正の前提（呼び手が確かめ済み）。</summary>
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
