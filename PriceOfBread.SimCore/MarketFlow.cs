namespace PriceOfBread.SimCore;

public static class MarketFlow
{
    private const double Eps = 1e-9;

    private const double InnerT = 0.5;

    private const double PinnedTol = 1e-8;

    private const double StillTol = 1e-15;   // 1 日の動きが丸めの大きさ＝止まった（基準の倍の対数・30 日続いても 3e-14）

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
            acc += m.Price + m.LastDemand + m.LastProduced + m.LastImport + m.Stock + m.ReservationWage + g.RefPrice + (int)g.Tier;
        }
        PrefetchSink += acc;
    }
    [System.ThreadStatic] private static double PrefetchSink;

    /// <summary>役務と労働の値段を days 日進める（月の締めの直前＝Simulation.StepDayDaily）。財は動かさない（<see cref="StepGoods"/>）。
    /// <paramref name="world"/>＝水道局の費用の側の物価を読む国（無ければ物価 1）。</summary>
    public static void StepDay(Region region, Coefficients coef, int days = 1, long[]? cost = null, MinimumWageLaw minWage = MinimumWageLaw.None, World? world = null)
    {
        int h = days;
        double div = Calendar.DaysPerMonth;
        double k = coef.SoftBandSharpness;
        double lnCeilGoods = DetMath.Log(coef.PriceCeilFactor);
        double lnFloorGoods = -DetMath.Log(coef.PriceFloorFactor);
        double effWageMax = coef.WageClampMax;
        double lnCeilWage = DetMath.Log(effWageMax);
        double lnFloorWage = -DetMath.Log(coef.WageClampMin);
        long nLive = 0, nSteps = 0, nClosedL = 0, nClosedS = 0, nStart = 0, nStartHi = 0, nStartSvc = 0, nPred = 0, nLabor = 0, nHard = 0, nNaN = 0, nStep1 = 0, nRun = 0, nSkip = 0;
        long kLabor = 0, kSvcD = 0, kRunL = 0, kRunS = 0;
        bool insOn = Instruments.On;
        var toOrder = region.Producers.Find(EconomyStep.MakesToOrder);   // 注文の分だけ作る役務の作り手（水道局・州に 1 つ）
        foreach (var good in region.EnsureLiveGoods())
        {
            if (good.Tier != GoodTier.Service) continue;
            nLive++;
            int gi = good.Id;
            var m = region.Markets[gi];
            double totalDemand = m.LastDemand;
            if (totalDemand < Eps && m.LastProduced < Eps) continue;
            nSteps++;

            m.TargetStock = TargetStockOf(coef, totalDemand);   // (1510) 目標＝需要×覆う月数（床を外した）・(1712) 開幕の解き（Simulation.SolveOpeningStockCredit）と同じ関数

            double pl = region.PriceLevel;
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
            else if (toOrder is not null && toOrder.GoodId == gi)
            {
                int run = 0;
                if (toOrder.Capacity > 0)   // 売り手が居ない月は値段が付かない＝歩を休む（非数も休む）
                {
                    double mc = EconomyStep.MineralSelfCost(toOrder, region, coef, world) + EconomyStep.InputCostPerUnit(toOrder, region, region, coef);   // この後の計画と同じ費用。労働力と技師の値段は上の枝で先に歩いている（財の番号の順）
                    m.Price = StepToOrderPrice(m.Price, totalDemand, toOrder, mc, coef, h, out run);
                }
                if (h == 1) nStep1++; else nHard++;
                nRun += run; nSkip += h - run; kSvcD++; kRunS += run;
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
        if (insOn) Instruments.PxStep(region, nLive, nSteps, kLabor, nClosedS, kSvcD, 0, 0, 0, kRunL, kRunS, 0);
        if (cost is not null) { cost[CostLedger.PriceGoods] += nLive; cost[CostLedger.PriceDailyRunsSvc] += kRunL + kRunS; }   // 財と、役務・労働は 1 日の時間が違う＝日次の写像は 2 行
        if (MultiNationSim.TimeOn)
        {
            CountSteps(nSteps, nStart, nStartHi, nPred, nHard, nNaN, nStep1, nRun, nSkip);
            System.Threading.Interlocked.Add(ref CntClosedService, nClosedS);
            System.Threading.Interlocked.Add(ref CntDailyStartService, nStartSvc);
            System.Threading.Interlocked.Add(ref CntDailyLabor, nLabor);
            System.Threading.Interlocked.Add(ref CntClosedLabor, nClosedL);
        }
    }

    /// <summary>注文の分だけ作る役務の値段を days 日進める：売り手が出す量（能力×その日の値段での採算）と注文の差で毎日動き、〈出す量＝注文〉の値段＝費用×(1＋SupplySlope×注文÷能力) をまたぐ日にそこで止まる。
    /// 能力が注文に足りなければ止まり所は無く、国の財布が注文を縮めるまで上がる。〔設計 root0102_waterprice §3〕
    /// 〔例外 ⑧ A133〕役務のうち水道局だけは賃金の帯を読まない：人の数でなく買った材料で作るので、帯が値段を費用の下で止め、水が作られない。水道局をスロットの工場へ移す線か、役務の全部が同じ値段の道へ移る線で消す〈AI の推奨・確認待ち〉</summary>
    private static double StepToOrderPrice(double price, double order, Producer maker, double mc, Coefficients coef, int days, out int run)
    {
        double capacity = maker.Capacity;   // 材料の届きは掛けない（掛けると、届き 0 の州で値段が際限なく上がる）
        double stop = order <= capacity ? mc * (1 + coef.SupplySlope * order / capacity) : double.PositiveInfinity;
        double speed = coef.FlowAdjustSpeed / Calendar.DaysPerMonth, p = price;
        run = 0;
        while (run < days && p != stop)
        {
            run++;
            double offer = capacity * EconomyStep.ProfitFactor(maker, p, mc, coef);
            double p1 = p * (1 + speed * ((order - offer) / (order + offer + Eps)));
            if (p < stop != p1 < stop) return stop;
            if (Same(p1, p)) break;   // 注文 0 で費用の下＝動かない
            p = p1;
        }
        return p;
    }

    private static void CountSteps(long steps, long start, long startHi, long pred, long hard, long nan, long step1, long run, long skip)
    {
        System.Threading.Interlocked.Add(ref CntGoodSteps, steps);
        System.Threading.Interlocked.Add(ref CntDailyStartBand, start);
        System.Threading.Interlocked.Add(ref CntDailyStartHigh, startHi);
        System.Threading.Interlocked.Add(ref CntDailyPredBand, pred);
        System.Threading.Interlocked.Add(ref CntDailyHardBand, hard);
        System.Threading.Interlocked.Add(ref CntDailyNaN, nan);
        System.Threading.Interlocked.Add(ref CntDailyStep1, step1);
        System.Threading.Interlocked.Add(ref CntDailyDaysRun, run);
        System.Threading.Interlocked.Add(ref CntDailyDaysSkipped, skip);
    }

    /// <summary>国内の値段の刻み（日）。財は月の清算の後に 1 か月分をこの刻みで歩き、役務と労働は刻みの末の日に歩く。清算の買い手の先読みも同じ刻みで読む。</summary>
    internal static int SpanDays(Coefficients c)
    {
        int h = c.PriceOnlyStepDays > 0 ? c.PriceOnlyStepDays : c.PriceFlowStepDays;
        if (h < 1 || Calendar.DaysPerMonth % h != 0)
            throw new System.InvalidOperationException($"PriceOnlyStepDays={h} は {Calendar.DaysPerMonth} の約数でない（旬は月をまたげない）");
        return h;
    }

    /// <summary>州の財（役務でない全て。清算を通らない肉・電力・建造物・住居も）の値段を days 日進める。刻みは span 日（0 なら days を 1 回）。
    /// 呼び手は Simulation.StepGoodsPrices＝月の清算が全部終わった後に 1 か月分を 1 回（1 国だけの道は月の締めの直後）。読む在庫・需要・産出・輸出は清算の後の物。
    /// 供給の無い財が止まる値段に着いたら、残りの刻みは歩かない。</summary>
    public static void StepGoods(Region region, Coefficients coef, int days = Calendar.DaysPerMonth, long[]? cost = null, int span = 0)
    {
        int h = span > 0 ? span : days;
        var gk = new GoodsK(coef);   // 財の歩みの係数の写し（州ごとに 1 度）
        long nSteps = 0, nClosedG = 0, nClosedP = 0, nStart = 0, nStartHi = 0, nPred = 0, nHard = 0, nNaN = 0, nStep1 = 0, nRun = 0, nSkip = 0, kGoodsD = 0;
        bool insOn = Instruments.On;
        if (cost is not null)
        {
            long deadM = 0;
            foreach (var mk in region.Markets) if (mk.LastDemand == 0.0 && mk.LastProduced == 0.0 && mk.Stock == 0.0) deadM++;
            cost[CostLedger.DeadMarketMonth] += deadM;
        }
        var live = region.EnsureLiveGoods();
        Prefetch(region, live);
        foreach (var good in live)
        {
            if (good.Tier == GoodTier.Service) continue;
            var m = region.Markets[good.Id];
            double totalDemand = m.LastDemand;
            if (totalDemand < Eps && m.LastProduced < Eps) continue;
            m.TargetStock = TargetStockOf(coef, totalDemand);   // (1510) 目標＝需要×覆う月数（床を外した）・(1712) 開幕の解き（Simulation.SolveOpeningStockCredit）と同じ関数
            if (insOn) Instruments.ImcapCount(region, good);   // (1592) c181im 計器 imcap_s・(1902) c265pr 旧と新の供給（流れに輸入を読む・読まない）を計器が自分で数える
            double rp = System.Math.Max(good.RefPrice * region.PriceLevel, Eps);
            for (int left = days; left > 0; left -= h)
            {
                nSteps++;
                m.Price = GoodsStep(gk, m.Price, totalDemand, m.LastProduced, m.Stock, m.LastExport, rp, h, out var walk);
                bool daily = false;
                switch (walk.Path)
                {
                    case GoodsPath.Closed: nClosedG++; break;
                    case GoodsPath.Pinned: nClosedP++; break;
                    case GoodsPath.Step1: nStep1++; daily = true; break;
                    case GoodsPath.Hard: nHard++; daily = true; break;
                    case GoodsPath.Pred: nPred++; daily = true; break;
                    case GoodsPath.NaN: nNaN++; daily = true; break;
                    case GoodsPath.High: nStart++; nStartHi++; daily = true; break;
                    default: nStart++; daily = true; break;
                }
                if (daily) { nRun += walk.Run; nSkip += h - walk.Run; kGoodsD++; }
                if (walk.AtRest) break;
            }
        }
        if (insOn) Instruments.PxStep(region, nSteps, nSteps, 0, 0, 0, nClosedG, nClosedP, kGoodsD, 0, 0, nRun);
        if (cost is not null) { cost[CostLedger.PriceGoods] += nSteps; cost[CostLedger.PriceDailyRuns] += nRun; }
        if (MultiNationSim.TimeOn)
        {
            CountSteps(nSteps, nStart, nStartHi, nPred, nHard, nNaN, nStep1, nRun, nSkip);
            System.Threading.Interlocked.Add(ref CntClosedGoods, nClosedG);
            System.Threading.Interlocked.Add(ref CntClosedPinned, nClosedP);
        }
    }

    internal enum GoodsPath : byte { Closed, Pinned, Step1, Hard, Pred, NaN, Low, High }

    /// <summary>財の値段の歩みの道の記録（値段そのものではない）：Path＝通った道・Run＝1 日ずつ歩いた日数・Steps＝計算した刻みの数・Unmoved＝1 日目で動かなかった・AtRest＝供給の無い財が止まる値段に着いた。</summary>
    internal struct GoodsWalk { public GoodsPath Path; public int Run, Steps; public bool AtRest, Unmoved; }

    /// <summary>(1793) c236sq 在庫の差＝1−√(在庫÷目標)（上は在庫 0 で 1・下は飽和しない＝在庫の山の大きさが値段に効き続ける）。√ の中の max(在庫,0) は丸めの −ε で NaN を出さない守り。</summary>
    private static double StockGap(double target, double stock)
        => (target - stock) / (target + System.Math.Sqrt(target * System.Math.Max(stock, 0)) + Eps);

    /// <summary>供給の読み＝max（産出, min（産出＋在庫＋出た輸出, 需要の側 cap））。
    /// (1902) c265pr 届いた輸入は在庫に入っている＝流れの側では読まない・(1479) c160im 輸入は在庫の側で 1 度だけ・(1576) c178im 出た輸出は在庫の側へ戻す。cap は財なら需要＋輸出（(1592) c181im）・役務なら需要。</summary>
    private static double SupplyOf(double produced, double stock, double export, double cap)
        => System.Math.Max(produced, System.Math.Min(produced + stock + export, cap));

    /// <summary>財の値段の歩みの係数の写し（1 日の速さは日数で割ってある）。値は全て係数から作る＝新しい係数は無い。</summary>
    internal readonly struct GoodsK
    {
        public readonly Coefficients Coef;
        public readonly double LnFloor, LnCeil, Gap, Flow, Elast, AmpLo, AmpSpan, AmpLn, AmpPow, Sharp, Speed;
        public GoodsK(Coefficients c)
        {
            double div = Calendar.DaysPerMonth;
            Coef = c; LnFloor = -DetMath.Log(c.PriceFloorFactor); LnCeil = DetMath.Log(c.PriceCeilFactor);
            Gap = c.PriceAdjustSpeed / div; Flow = c.FlowAdjustSpeed / div; Elast = c.PriceElasticity;
            AmpLo = c.PriceAmpCenter; AmpSpan = c.PriceAmpEdge - c.PriceAmpCenter; AmpLn = c.PriceAmpLnScale; AmpPow = c.PriceAmpPower;
            Sharp = c.SoftBandSharpness; Speed = c.FlowAdjustSpeed * c.PriceElasticity / div;
        }

        /// <summary>増幅の倍率＝中央〜端・対数の距離の AmpPow 乗（既定の 3 乗は掛け算・違えば冪）。</summary>
        public double Amp(double u)
        {
            double n = System.Math.Min(1.0, System.Math.Abs(u) / AmpLn);
            return AmpLo + AmpSpan * (AmpPow == 3.0 ? n * n * n : DetMath.Pow(n, AmpPow));
        }

        /// <summary>軟らかい帯の h 刻みぶん t÷(1＋h·|t|^k)^(1/k)（既定の k＝8 は掛け算 3 回と平方根 3 回・違えば冪）。</summary>
        public double Soft(double t, int h)
        {
            if (Sharp != 8.0) return SoftT(t, Sharp, h);
            double x = t * t; x *= x; x *= x;
            return t / System.Math.Sqrt(System.Math.Sqrt(System.Math.Sqrt(1 + h * x)));
        }
    }

    /// <summary>1 つの州の 1 つの財の値段を h 日進めた値段（純関数＝市場を書かない）。国内の値段（StepGoods）と、清算の買い手の先読みが同じこの 1 本を呼ぶ。
    /// 引数＝今の値段・前の月の需要・産出・在庫・輸出・基準の値段（参照×物価）・日数。在庫の目標は中で作る（TargetStockOf）。</summary>
    internal static double GoodsStep(in GoodsK c, double P0, double demand, double produced, double stock, double export, double rp, int h, out GoodsWalk walk)
    {
        double u = GoodsLn(c, DetMath.Log(System.Math.Max(P0, Eps) / rp), demand, produced, stock, export, rp, h, out walk);
        return walk.Unmoved ? P0 : rp * DetMath.Exp(u);   // 1 日目で動かない値段は元の値のまま（対数へ行って戻すと最後の桁がずれる）
    }

    /// <summary>歩みの本体：値段を〈基準の何倍か〉の対数 u で持ち、刻みの間は対数のまま回す（1 刻み＝指数 1 回・対数 1 回・平方根 3 回）。返すのは h 日後の u。</summary>
    private static double GoodsLn(in GoodsK c, double u0, double demand, double produced, double stock, double export, double rp, int h, out GoodsWalk walk)
    {
        walk = default;
        double gap = StockGap(TargetStockOf(c.Coef, demand), stock);
        double demandRaw = demand + export;   // 輸出も値段に映る（需給差の需要の側に前の月の輸出を足す・在庫の目標には入れない）
        double supply = SupplyOf(produced, stock, export, demandRaw);
        bool pinned = !(supply > Eps * demandRaw) && u0 > 0;
        double pull = c.Gap * gap;
        if (h > 1 && c.LnFloor > Eps && c.LnCeil > Eps)
        {
            if (System.Math.Abs(BandT(u0, c)) < InnerT)
            {
                int hs = SubStep(h, u0, c);
                double us = u0; bool inner = true;
                for (int dn = 0; dn < h; dn += hs)
                {
                    if (dn > 0 && !(System.Math.Abs(BandT(us, c)) < InnerT)) { inner = false; break; }
                    double g1 = 1 + GoodsY(c, us, demandRaw, supply, pull);
                    if (!(g1 > 0)) { inner = false; break; }
                    double uf = AboveEps(us + hs * DetMath.Log(g1), rp), tp = BandT(uf, c);
                    if (!(System.Math.Abs(tp) < InnerT)) { inner = false; break; }
                    us = (uf >= 0 ? c.LnCeil : c.LnFloor) * c.Soft(tp, hs);
                    walk.Steps++;
                }
                if (inner) return us;   // walk.Path＝Closed
                walk.Path = GoodsPath.Pred;
            }
            else if (double.IsNaN(u0)) walk.Path = GoodsPath.NaN;
            else if (pinned && PinnedClosed(c, u0, demandRaw, supply, pull, rp, h, out double pc, out bool atRest))
            {
                walk.Path = GoodsPath.Pinned; walk.AtRest = atRest;
                return pc;
            }
            else walk.Path = u0 > 0 ? GoodsPath.High : GoodsPath.Low;
        }
        else walk.Path = h == 1 ? GoodsPath.Step1 : GoodsPath.Hard;
        double u = u0;
        int run = 0;
        while (run < h)
        {
            run++;
            double g1 = 1 + GoodsY(c, u, demandRaw, supply, pull);
            double uf = AboveEps(g1 <= 0 ? double.NegativeInfinity : u + DetMath.Log(g1), rp);   // 1 日の動きが −1 以下（在庫の大きな山）＝値段の下の端 Eps へ落とす
            double L = uf >= 0 ? c.LnCeil : c.LnFloor, u1 = L <= Eps ? 0.0 : L * c.Soft(uf / L, 1);
            double move = System.Math.Abs(u1 - u); bool same = move <= StillTol, still = same || (pinned && move <= PinnedTol);
            if (same && run == 1) walk.Unmoved = true;
            u = u1;
            if (still) { walk.AtRest = pinned; break; }
        }
        walk.Run = run; walk.Steps += run;
        return u;
    }

    /// <summary>清算の買い手 1 行（州×財）の先読み：荷が着いた後、次の月の締めで売る時の値段（清算の直後に StepGoods が書く値段）を、国内の値段の歩みと同じ 1 本（GoodsLn）で求める。
    /// 同じ行の中では値段・需要・産出・輸出が動かない＝先の値段は在庫だけの関数で、在庫が増えれば下がる。求めた組（在庫・先の値段）は払いに依らないので、行の間は使い回す。
    /// 市場を書かない。覚えは計算を減らすためだけの物で、答えは必ず本物の歩みで確かめる。</summary>
    internal sealed class Ahead
    {
        /// <summary>止まる所の値段の許しの幅（対数）と、本物の歩みで確かめる回数の上の数（使い切ったら、払いを割らないと確かめた一番多い在庫）。</summary>
        internal const double LnTol = 0.03;
        internal const int MaxTry = 6;
        private const int Bisect = 12;

        private GoodsK _k; private int _h; private double _u0, _d, _q, _x, _rp;
        private readonly double[] _memS = new double[16], _memU = new double[16]; private int _memN;
        /// <summary>計算量の台帳の件数：歩みの刻み（Steps）・止まる在庫を解いた回（Solves）。Calls＝先の値段を求めた回（試験と計器が読む）。</summary>
        internal long Steps, Solves, Calls;

        /// <summary>行の始め：買い手の州の市場 m と基準の値段 rp（参照×物価）。</summary>
        internal void Begin(in GoodsK k, Market m, double rp)
        {
            _k = k; _h = SpanDays(k.Coef);
            _rp = System.Math.Max(rp, Eps); _u0 = DetMath.Log(System.Math.Max(m.Price, Eps) / _rp);
            _d = m.LastDemand; _q = m.LastProduced; _x = m.LastExport; _memN = 0;
        }

        /// <summary>在庫を stock と置いて、国内の値段の歩みを 1 か月ぶん進めた値段。</summary>
        internal double PriceAt(double stock) => _rp * DetMath.Exp(LnAt(stock));

        /// <summary>値段 price の、基準に対する対数（LnHere と同じ物差し）。</summary>
        internal double LnOf(double price) => DetMath.Log(price / _rp);

        /// <summary>在庫を stock と置いた先の値段の対数。この行で同じ在庫をもう歩いていれば、覚えた値を返す（歩みは在庫だけの関数＝同じ値）。</summary>
        internal double LnHere(double stock)
        {
            for (int i = System.Math.Min(_memN, _memS.Length) - 1; i >= 0; i--) if (_memS[i] == stock) return _memU[i];
            return LnAt(stock);
        }

        private double LnAt(double stock)
        {
            double u = _u0; Calls++;
            if (_d < Eps && _q < Eps) return u;   // 死んだ財は歩まない（StepGoods と同じ判定）
            for (int left = Calendar.DaysPerMonth; left > 0; left -= _h)
            {
                u = GoodsLn(_k, u, _d, _q, stock, _x, _rp, _h, out var walk); Steps += walk.Steps;
                if (walk.AtRest) break;   // 止まった財は月の残りを眠る
            }
            int at = _memN++ % _memS.Length; _memS[at] = stock; _memU[at] = u;
            return u;
        }

        /// <summary>先の値段が払い pay を割らない一番多い在庫（今の在庫 have 〜 必要の側の在庫 need の間）。have を返せば買わない。</summary>
        internal double StockAt(double have, double need, double pay)
        {
            if (!(need > have)) return need;
            Solves++;
            double up = DetMath.Log(pay / _rp);
            if (_d < Eps && _q < Eps) return _u0 >= up ? need : have;
            double dr = _d + _x;
            // 1 必要の側の在庫で、払いの値段の所の 1 日の動きが上向き（帯の引き戻しも足して）なら、そこより下へは下がらない＝歩まずに終わり
            if (_u0 >= up)
            {
                double y = GoodsY(_k, up, dr, SupplyOf(_q, need, _x, dr), _k.Gap * GapOf(need));
                if (y > 0) { double uf = up + DetMath.Log(1 + y); if ((uf >= 0 ? _k.LnCeil : _k.LnFloor) * _k.Soft(BandT(uf, _k), 1) >= up) return need; }
            }
            // 2 覚えた組で決まるなら終わり
            for (int i = System.Math.Min(_memN, _memS.Length) - 1; i >= 0; i--)
            {
                if (_memS[i] >= need && _memU[i] >= up) return need;
                if (_memS[i] <= have && _memU[i] <= up) return have;
            }
            // 3 見当：今の値段から払いまで下がる日数を 3 点（払い・対数の真ん中・今の値段）の速さから手の式で出し、ちょうど 1 か月になる在庫を二分で解く
            double span = _u0 - up;
            Pt p0 = default, p1 = default, p2 = default;
            if (span > 0) { p0 = new Pt(_k, up, span / 6); p1 = new Pt(_k, 0.5 * (up + _u0), span * 4 / 6); p2 = new Pt(_k, _u0, span / 6); }
            double days = Calendar.DaysPerMonth, lo = double.NaN, hi = double.NaN;
            for (int it = 0; it < MaxTry; it++)
            {
                double s = double.NaN;
                if (span > 0 && it < 2)
                {
                    if (DaysTo(need, dr, p0, p1, p2) >= days) s = need;
                    else if (DaysTo(have, dr, p0, p1, p2) <= days) s = have;
                    else
                    {
                        double a = have, b = need;
                        for (int n = 0; n < Bisect; n++) { double mid = 0.5 * (a + b); if (DaysTo(mid, dr, p0, p1, p2) >= days) a = mid; else b = mid; }
                        s = a;
                    }
                }
                if (double.IsNaN(s) || s <= lo || s >= hi)
                {   // 見当が使えない：挟んだ間の、在庫の平方根の真ん中（値段の動きは在庫の平方根で効く）
                    double r = 0.5 * (System.Math.Sqrt(System.Math.Max(double.IsNaN(lo) ? have : lo, 0)) + System.Math.Sqrt(double.IsNaN(hi) ? need : hi)); s = System.Math.Clamp(r * r, have, need);
                }
                double u = LnAt(s), f = u - up;
                if (s >= need && f >= 0) return need;
                if (s <= have && f <= 0) return have;
                if (System.Math.Abs(f) <= LnTol) return s;
                if (f > 0) lo = s; else hi = s;
                days *= u < _u0 && span > 0 ? System.Math.Clamp((_u0 - u) / span, 0.2, 5.0) : 0.2;   // 下がりすぎたら長く・下がり足りなければ短く見直す
            }
            return double.IsNaN(lo) ? have : lo;
        }

        private double GapOf(double stock) { double t = TargetStockOf(_k.Coef, _d); return StockGap(t, stock); }

        /// <summary>見当の 1 点：その値段での需要と供給の倍（指数は 1 回だけ先に求める）・増幅・帯の引き戻し・その点が受け持つ対数の幅。</summary>
        private readonly struct Pt
        {
            public readonly double A, A2, Amp, Pull, W;
            public Pt(in GoodsK k, double u, double w)
            {
                A = DetMath.Exp(k.Elast * u); A2 = A * A; Amp = k.Amp(u); W = w;
                double t = System.Math.Abs(BandT(u, k)), x;
                if (k.Sharp == 8.0) { x = t * t; x *= x; x *= x; } else x = DetMath.Pow(t, k.Sharp);
                Pull = -x * u / k.Sharp;
            }
        }

        private double DaysTo(double stock, double dr, in Pt a, in Pt b, in Pt c)
        {
            double pull = _k.Gap * GapOf(stock), sup = SupplyOf(_q, stock, _x, dr), z = 0;
            if (!Leg(a, dr, sup, pull, ref z) || !Leg(b, dr, sup, pull, ref z) || !Leg(c, dr, sup, pull, ref z)) return double.MaxValue;   // 途中で下がらなくなる
            return z;
        }

        private bool Leg(in Pt p, double dr, double sup, double pull, ref double z)
        {
            double eS = sup * p.A2, v = (pull + _k.Flow * ((dr - eS) / (dr + eS + Eps * p.A))) * p.Amp;
            v = (v > -1 ? v - 0.5 * v * v + v * v * v / 3 : -9.0) + p.Pull;   // 1 日の動きの対数は 3 次までの式（見当だけ＝答えは本物の歩みで確かめる）
            if (v >= -1e-12) return false;
            z -= p.W / v; return true;
        }
    }

    /// <summary>1 日の動き（値段の割合）＝（在庫の差の分 pull＋需給の差の分）×増幅。需要は値段の −弾力 乗・供給は ＋弾力 乗で、分子と分母に（倍）^弾力 を掛けて指数を 1 回にしてある。</summary>
    private static double GoodsY(in GoodsK c, double u, double demandRaw, double supply, double pull)
    {
        double a = DetMath.Exp(c.Elast * u), eS = supply * (a * a);
        return (pull + c.Flow * ((demandRaw - eS) / (demandRaw + eS + Eps * a))) * c.Amp(u);
    }

    /// <summary>値段の下の端 Eps（絶対の値段）より下へ行かない対数。基準の値段 rp が 1e-4 以上で u が −11.5 以上なら必ず Eps より上なので、対数を引かない。</summary>
    private static double AboveEps(double u, double rp)
        => u >= -11.5 && rp >= 1e-4 ? u : System.Math.Max(u, DetMath.Log(Eps / rp));

    private static double BandT(double u, in GoodsK c) => u / (u >= 0 ? c.LnCeil : c.LnFloor);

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


    private static bool PinnedClosed(in GoodsK gk, double u0, double demandRaw, double supply, double pull, double rp, int h, out double u, out bool atRest)
    {
        double L = gk.LnCeil, k = gk.Sharp;
        u = u0; atRest = false;
        if (!(u0 >= gk.AmpLn) || !(L > Eps)) return false;
        double eD = demandRaw * DetMath.Exp(-gk.Elast * u0);
        if (!(Eps < PinnedClosedMaxDeficit * (eD + Eps))) return false;
        double y = GoodsY(gk, u0, demandRaw, supply, pull);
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
        if (!conv || !(t * L >= gk.AmpLn)) return false;
        double e0 = t0 - t;
        if (!(System.Math.Abs(e0) * L < PinnedClosedMaxDev)) return false;
        SecondOrderCoef(t, c, k, out double rho, out double a);
        double eh = SecondOrderEh(rho, a, e0, h);
        double ue = L * (t + eh), p = rp * DetMath.Exp(ue);
        if (!(p > 0) || double.IsInfinity(p)) return false;
        u = ue;
        atRest = !(L * (1 - rho) * System.Math.Abs(eh) > PinnedTol);
        return true;
    }

    private static int SubStep(int h, double u, in GoodsK c)
    {
        double g = c.Speed * c.Amp(u);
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
