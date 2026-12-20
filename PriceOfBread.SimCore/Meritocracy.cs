namespace PriceOfBread.SimCore;

public static class Meritocracy
{
    private const double Eps = 1e-9;

    public static void Step(World w, Coefficients c)
    {
        Span<int> targets = stackalloc int[5];
        bool fallReform = c.FallAnchorReform > 0;
        var poolMemo = new double[3 * w.Regions.Count]; var poolHave = new bool[w.Regions.Count];   // (1834) c248wp2 Step の頭の 2 か所（EstablishmentOf と SeatPayRate）が同じ状態で組む州の賃金の和を共有（頭で作り終わりで捨てる・移動の途中の EmptySeatIncome には使わない＝移動の後は POP が変わる）
        double seatsNat = Military.EstablishmentOf(w, c, out double seatNatMan, null, out _, poolMemo, poolHave);
        bool atWar = w.AtWarNow;
        double dischargeQ = Calendar.OverSteps(c.SoldierMigrationRatePerMonth.Value, Calendar.MonthsPerQuarter);
        double volunteers = 0;
        bool ins = Instruments.On;
        _seatWorld = w; _seatPayRate = SeatPayRate(w, c, poolMemo, poolHave);   // 社会移動の頭の国の兵の受け取りの比（州の移動の前）
        if (ins) Instruments.SoldierVacBegin(w);
        if (ins) Instruments.ClsBegin(w);
        foreach (var r in w.Regions)
        {
            double openPop = 0, openAsset = 0;   // (1662) 閉じた上流（貴族・聖職者）を除く頭数と資産＝転落の物差しの母集合
            double total = 0, modern = 0, totalSav = 0, totalAsset = 0;
            foreach (var p in r.Pops)
            {
                total += p.Size; totalSav += Math.Max(0, p.Savings.Value); if (p.IsModernElite) modern += p.Size;
                if (fallReform) totalAsset += Math.Max(0, p.Savings.Value); if (!p.Closed) { openPop += p.Size; openAsset += Math.Max(0, p.Savings.Value); }
            }
            if (total <= Eps) continue;
            double avgPerCap = totalSav / total;
            double fallAvg = openPop > Eps ? openAsset / openPop : fallReform ? totalAsset / total : avgPerCap;   // (1662) 平民 0 の州は今の平均

            double modernity = PolityModernity(w.Polity);
            double m = PoliticalQuantities.Clamp01(modernity + (modern / total) * c.MeritGroupWeight);

            if (r.MeritFromIndex < 0 || r.MeritToIndex < 0) continue;
            var from = r.Pops[r.MeritFromIndex];

            int tn = 0;
            targets[tn++] = r.MeritToIndex;
            if (r.TeacherPopIndex >= 0) targets[tn++] = r.TeacherPopIndex;
            if (r.BureaucratPopIndex >= 0) targets[tn++] = r.BureaucratPopIndex;
            if (r.DoctorPopIndex >= 0) targets[tn++] = r.DoctorPopIndex;
            if (r.ResearcherPopIndex >= 0) targets[tn++] = r.ResearcherPopIndex;

            double fromIncome = from.Size > Eps ? Math.Max(0, from.EarnedPerMonth.Value) / from.Size : 0;
            double secular = w.EducationLaw switch
            {
                EducationLaw.Public or EducationLaw.Compulsory => 1.0,
                EducationLaw.Religious => c.ReligiousProfessionShare.Value,
                _ => 0.0,
            };
            double he = 0, hw = 0;
            foreach (var p in r.Pops) if (p.IsModernElite) { he += p.EducationFill * p.Size; hw += p.Size; }
            double eliteEducationFill = hw > Eps ? he / hw : 1.0;
            double gateEduPro = ProGateEdu(c, eliteEducationFill, from.EducationFill);

            Pop? soldierPop = null;
            foreach (var p in r.Pops) if (p.IsSoldier) { soldierPop = p; break; }
            double soldierVac = 0;
            if (soldierPop is not null && seatNatMan > Eps)
            {
                double seatsR = seatsNat * (Military.RegionManpower(r, c) / seatNatMan);
                if (!atWar && soldierPop.Size > seatsR + Eps)
                {
                    double noSeat = 0;
                    if (ins) Instruments.ClsRoute(Instruments.ClsRtDischarge);
                    RouteViaPool(r, w, m, avgPerCap, soldierPop, 0, dischargeQ * (soldierPop.Size - seatsR), secular, eliteEducationFill, c, ref noSeat, forced: true);
                }
                soldierVac = Math.Max(0, seatsR - soldierPop.Size);
            }
            double soldierVac0 = soldierVac;
            if (ins && soldierPop is not null) Instruments.SoldierVacEnter(w, r, soldierPop, soldierVac0);

            for (int i = 0; i < tn; i++)
            {
                var t = r.Pops[targets[i]];
                if (t.Size <= Eps) continue;
                double gate = targets[i] == r.BureaucratPopIndex ? 1.0 : secular;
                if (gate <= Eps) continue;
                double attract = AttractRatio(t, fromIncome, c);
                if (attract <= 1.0) continue;
                double minorityF = MinorityFactor(w, c, m, from);
                double gateEdu = targets[i] == r.BureaucratPopIndex ? eliteEducationFill : gateEduPro;
                double flow = c.PromotionSpeedPerQuarter.Value * m * from.Literacy * gateEdu * gate * from.Size * Math.Min(attract - 1.0, 1.0) * minorityF;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtPromo);   // (1496) clsflow_s
                Move(from, t, Math.Min(flow, from.Size), c, selectLiteracy: true, genderAccess: GenderAccess(w, r, targets[i], c));
            }

            if (c.PettyEntryRatePerQuarter.Value > 0 && avgPerCap > Eps && from.Size > Eps
                && from.Savings.Value / from.Size >= avgPerCap)
            {
                for (int pi = 0; pi < 2; pi++)
                {
                    int idx = pi == 0 ? r.ArtisanPopIndex : r.MerchantPopIndex;
                    if (idx < 0) continue;
                    var t = r.Pops[idx];
                    if (t.Size <= Eps && idx != r.MerchantPopIndex) continue;
                    double attract = AttractRatio(t, fromIncome, c);
                    if (attract > 1.0)
                    {
                        double petty = Math.Min(c.PettyEntryRatePerQuarter.Value * from.Size * Math.Min(attract - 1.0, 1.0), from.Size);
                        double szP0 = ins ? t.Size : 0;
                        if (ins) Instruments.ClsRoute(Instruments.ClsRtPetty);
                        Move(from, t, petty, c);
                        if (ins) Instruments.MerchRoute(r, pi == 1 ? 0 : 1, t.Size - szP0);
                    }
                }
            }

            if (c.ArtisanDeclineRatePerQuarter.Value > 0 && r.ArtisanPopIndex >= 0)
            {
                var artisan = r.Pops[r.ArtisanPopIndex];
                if (artisan.Size > Eps && from.Size > Eps)
                {
                    double artIncome = Math.Max(0, artisan.EarnedPerMonth.Value) / artisan.Size;
                    double wrkIncome = Math.Max(0, from.EarnedPerMonth.Value) / from.Size;
                    double attract = wrkIncome / Math.Max(Eps, artIncome * c.PromotionPremium);
                    if (attract > 1.0)
                    {
                        double f = Math.Min(c.ArtisanDeclineRatePerQuarter.Value * artisan.Size * Math.Min(attract - 1.0, 1.0), artisan.Size);
                        if (ins) Instruments.ClsRoute(Instruments.ClsRtArtisanDecline);   // (1496) clsflow_s
                        RouteViaPool(r, w, m, avgPerCap, artisan, 1, f, secular, eliteEducationFill, c, ref soldierVac, forced: true);
                    }
                }
            }

            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (p.Closed || p.Size <= Eps) continue;
                double u = c.JobSearchUsesEma > 0 && p.UnemploymentEma.Value >= 0 ? p.UnemploymentEma.Value : p.UnemploymentRate.Value;
                if (u <= Eps) continue;
                int cls = ClassOf(r, i);
                if (cls < 0) continue;
                double eff = c.JobSearchRatePerQuarter.Value;   // 職探しの率は識字に依らない
                double poolFlow = eff * u * p.Size;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtJobSearch);
                RouteViaPool(r, w, m, avgPerCap, p, cls, poolFlow, secular, eliteEducationFill, c, ref soldierVac, forced: p.IsSoldier);
            }

            if (w.EducationLaw == EducationLaw.Religious && r.ClergyPopIndex >= 0 && avgPerCap > Eps)
            {
                var clergy = r.Pops[r.ClergyPopIndex];
                double clergyPerCap = clergy.Size > Eps ? clergy.Savings.Value / clergy.Size : 0;
                double attract = clergyPerCap / avgPerCap;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtClergyJoin);
                if (attract > c.ClergyAttractThreshold)
                    Move(from, clergy, c.ClergyJoinRatePerQuarter.Value * from.Literacy * from.Size * Math.Min(1.0, attract / c.ClergyAttractThreshold - 1.0), c, selectLiteracy: true);
            }

            if (c.ClergyExitRatePerQuarter.Value > 0 && w.EducationLaw != EducationLaw.Religious && r.ClergyPopIndex >= 0 && avgPerCap > Eps)
            {
                var clergyOut = r.Pops[r.ClergyPopIndex];
                if (clergyOut.Size > Eps)
                {
                    double poverty = 1.0 - (clergyOut.Savings.Value / clergyOut.Size) / avgPerCap;
                    if (poverty > 0)
                    {
                        Pop? dest = r.TeacherPopIndex >= 0 ? r.Pops[r.TeacherPopIndex] : null;
                        if (dest is null)
                            foreach (var pp in r.Pops) if (pp.IsCommoner && pp.ClassId == PopClass.Worker) { dest = pp; break; }
                        if (ins) Instruments.ClsRoute(Instruments.ClsRtClergyExit);
                        if (dest is not null) Move(clergyOut, dest, c.ClergyExitRatePerQuarter.Value * poverty * clergyOut.Size, c);
                    }
                }
            }

            if (r.InvestorPopIndex >= 0 && avgPerCap > Eps)
            {
                var capitalist = r.Pops[r.InvestorPopIndex];
                double seatWorth = CapitalistSeatWorth(r, c);   // (1806) c240cr 州の席の走査は州ごとに 1 回
                double riseRate = c.CapitalRiseRatePerQuarter.Value;
                for (int i = 0; i < tn; i++)
                {
                    var t = r.Pops[targets[i]];
                    if (t.Size <= Eps) continue;
                    if (ins) Instruments.ClsRoute(Instruments.ClsRtRiseMiddle);
                    Move(t, capitalist, RiseFlow(riseRate, t.Size, AssetPerCap(t), capitalist.Size, capitalist.Savings.Value + seatWorth), c);
                }
                {
                    for (int pi = 0; pi < 2; pi++)
                    {
                        int idx = pi == 0 ? r.MerchantPopIndex : r.ArtisanPopIndex;
                        if (idx < 0) continue;
                        var t = r.Pops[idx];
                        if (t.Size <= Eps) continue;
                        double riseFlow = RiseFlow(riseRate, t.Size, AssetPerCap(t), capitalist.Size, capitalist.Savings.Value + seatWorth);
                        if (riseFlow > 0)
                        {
                            double szC0 = ins ? t.Size : 0;
                            if (ins) Instruments.ClsRoute(pi == 0 ? Instruments.ClsRtRiseMerchant : Instruments.ClsRtRiseArtisan);
                            Move(t, capitalist, riseFlow, c);
                            if (ins && pi == 0) Instruments.MerchRoute(r, 2, szC0 - t.Size);
                        }
                    }
                }
            }

            if (avgPerCap > Eps && tn > 0)
            {
                foreach (var p in r.Pops)
                {
                    bool isCapitalist = r.InvestorPopIndex >= 0 && p == r.Pops[r.InvestorPopIndex];
                    bool upper = p.Closed || isCapitalist;
                    if (!upper || p.IsSoldier || p.Size <= Eps) continue;
                    if (r.ClergyPopIndex >= 0 && p == r.Pops[r.ClergyPopIndex] && p.Size <= c.ClergyFloorShare.Value * total) continue;
                    double pc = AssetPerCap(p);
                    double anchor = FallAnchor(p, fallAvg, c);
                    bool debtRuined = c.PopDebtDriven > 0 && c.DebtRuinRatio > 0
                                   && p.Debt.Value > c.DebtRuinRatio * Math.Max(Eps, Calendar.PerMonthToPerYear(p.EarnedPerMonth).Value);
                    if (!debtRuined && pc >= c.UpperFallThreshold * anchor) continue;
                    double depth = FallDepth(pc, c.UpperFallThreshold * anchor, debtRuined);
                    if (ins) Instruments.ClsRoute(Instruments.ClsRtUpperFall);
                    RouteViaPool(r, w, m, avgPerCap, p, 2, c.UpperFallRatePerQuarter.Value * depth * p.Size, secular, eliteEducationFill, c, ref soldierVac, forced: true);
                }
            }

            if (avgPerCap > Eps)
                for (int i = 0; i < tn; i++)
                {
                    var t = r.Pops[targets[i]];
                    if (t.Size <= Eps) continue;
                    double pc5 = AssetPerCap(t);
                    double thr5 = c.MiddleFallThreshold * FallAnchor(t, fallAvg, c);
                    if (pc5 < thr5)
                    {
                        double depth5 = FallDepth(pc5, thr5, false);
                        if (ins) Instruments.ClsRoute(Instruments.ClsRtMidFall);
                        RouteViaPool(r, w, m, avgPerCap, t, 1, c.MiddleFallRatePerQuarter.Value * depth5 * t.Size, secular, eliteEducationFill, c, ref soldierVac, forced: true);
                    }
                }

            if (r.MerchantPopIndex >= 0 && avgPerCap > Eps)
            {
                var mt = r.Pops[r.MerchantPopIndex];
                double pcM = mt.Size > Eps ? AssetPerCap(mt) : 0;
                double thrM = c.MiddleFallThreshold * FallAnchor(mt, fallAvg, c);
                if (ins) Instruments.MerchGate(r, mt, c);
                if (mt.Size > Eps && pcM < thrM)
                {
                    double depthM = FallDepth(pcM, thrM, false);
                    double szF0 = ins ? mt.Size : 0;
                    if (ins) Instruments.ClsRoute(Instruments.ClsRtMidFall);
                    RouteViaPool(r, w, m, avgPerCap, mt, 1, c.MiddleFallRatePerQuarter.Value * depthM * mt.Size, secular, eliteEducationFill, c, ref soldierVac, forced: true);
                    if (ins) Instruments.MerchRoute(r, 3, szF0 - mt.Size);
                }
            }

            if (r.ArtisanPopIndex >= 0 && avgPerCap > Eps)
            {
                var artisan = r.Pops[r.ArtisanPopIndex];
                double pc = artisan.Size > Eps ? AssetPerCap(artisan) : 0;
                double anc6 = FallAnchor(artisan, fallAvg, c);
                if (artisan.Size > Eps && pc < c.MiddleFallThreshold * anc6)
                {
                    double depth6 = FallDepth(pc, c.MiddleFallThreshold * anc6, false);
                    double szA0 = ins ? artisan.Size : 0;
                    if (ins) Instruments.ClsRoute(Instruments.ClsRtMidFall);
                    RouteViaPool(r, w, m, avgPerCap, artisan, 1, c.MiddleFallRatePerQuarter.Value * depth6 * artisan.Size, secular, eliteEducationFill, c, ref soldierVac, forced: true);
                    if (ins) Instruments.MerchRoute(r, 4, szA0 - artisan.Size);
                }
            }

            volunteers += Math.Max(0, soldierVac0 - soldierVac);
            if (ins && soldierPop is not null) Instruments.SoldierVacExit(w, r, soldierPop);
        }
        if (volunteers > Eps) { double sEnd = w.SoldierSizeK(); Military.DiluteSkill(w, sEnd - volunteers, sEnd); }
        if (ins) Instruments.ClsEnd();
        _seatWorld = null;
    }

    internal static int ClassOf(Region r, int i)
    {
        var p = r.Pops[i];
        if (p.Closed || i == r.InvestorPopIndex) return 2;
        if (i == r.MeritToIndex || i == r.TeacherPopIndex || i == r.BureaucratPopIndex
            || i == r.DoctorPopIndex || i == r.MerchantPopIndex || i == r.ArtisanPopIndex) return 1;
        return 0;
    }

    private static void RouteViaPool(Region r, World w, double m, double avgPerCap, Pop src, int srcClass, double flow,
                                     double secular, double eliteEducationFill, Coefficients c, ref double soldierVac, bool forced = false)
    {
        if (flow <= Eps || srcClass < 0 || src.Size <= Eps) return;
        double srcInc = LivingIncomePerHead(src);
        double remaining = Math.Min(flow, src.Size);
        bool ins = Instruments.On;   // 段の札
        if (ins) Instruments.ClsStage(Instruments.ClsStFillSame);
        remaining = FillJobs(r, w, m, avgPerCap, src, srcClass, remaining, srcInc * c.PromotionPremium, secular, eliteEducationFill, ref soldierVac, c);
        if (ins) Instruments.ClsStage(Instruments.ClsStFillLower);
        if (remaining > Eps && srcClass > 0)
            remaining = FillJobs(r, w, m, avgPerCap, src, srcClass - 1, remaining, -1.0, secular, eliteEducationFill, ref soldierVac, c);
        if (forced && remaining > Eps)
            for (int cls = Math.Max(0, srcClass - 1); cls >= 0 && remaining > Eps; cls--)
            {
                int best = -1; double bestInc = -1;
                for (int i = 0; i < r.Pops.Count; i++)
                {
                    var t = r.Pops[i];
                    if (ReferenceEquals(t, src) || t.Closed || t.IsSoldier || t.Size <= Eps) continue;
                    if (i == r.InvestorPopIndex || i == r.MerchantPopIndex || i == r.CriminalPopIndex) continue;
                    if (ClassOf(r, i) != cls) continue;
                    double inc = JobIncome(t, src);
                    if (inc > bestInc) { bestInc = inc; best = i; }
                }
                if (ins) Instruments.ClsStage(Instruments.ClsStForced, cls);
                if (best >= 0) { Move(src, r.Pops[best], remaining, c, genderAccess: GenderAccess(w, r, best, c)); remaining = 0; }
            }
        if (forced && remaining > Eps)   // 上の輪で全ての階級に候補が 0（住民 0 の州）＝徴募の階級 A の POP（無ければ B）を大きさ 0 でも行き先に（Military の徴募の母数の鏡写し・NaN は旧の形）
        {
            int to = -1;
            for (int pass = 0; pass < 2 && to < 0; pass++)
            {
                int cid = pass == 0 ? c.SoldierRecruitClassA : c.SoldierRecruitClassB;
                for (int i = 0; i < r.Pops.Count; i++)
                {
                    var t = r.Pops[i];
                    if (ReferenceEquals(t, src) || t.Closed || t.IsSoldier || t.ClassId != cid) continue;
                    if (i == r.InvestorPopIndex || i == r.MerchantPopIndex || i == r.CriminalPopIndex) continue;
                    to = i; break;
                }
            }
            if (ins) Instruments.ClsStage(Instruments.ClsStEmpty);
            if (to >= 0) Move(src, r.Pops[to], remaining, c, genderAccess: GenderAccess(w, r, to, c));
        }
    }

    private static double FillJobs(Region r, World w, double m, double avgPerCap, Pop src, int jobClass, double amount, double minIncome,
                                   double secular, double eliteEducationFill, ref double soldierVac, Coefficients c)
    {
        double temperature = c.JobPoolTemperature > Eps ? c.JobPoolTemperature : Eps;   // 否定形のガード（0・負・NaN は Eps へ）
        int n = r.Pops.Count;
        Span<double> share = n <= 64 ? stackalloc double[n] : new double[n];
        share.Clear();
        double incMax = double.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            var t = r.Pops[i];
            if (ReferenceEquals(t, src) || t.Closed || (!(t.Size > Eps) && !t.IsSoldier)) continue;
            if (t.IsSoldier && !(soldierVac > Eps)) continue;
            if (i == r.InvestorPopIndex || i == r.MerchantPopIndex || i == r.CriminalPopIndex) continue;
            if (ClassOf(r, i) != jobClass) continue;
            double inc = t.IsSoldier && !(t.Size > Eps) ? EmptySeatIncome(w, r, t, src, c) : JobIncome(t, src);
            if (inc <= minIncome) continue;
            share[i] = 1.0; if (inc > incMax) incMax = inc;
        }
        if (incMax == double.NegativeInfinity) return amount;
        double sumW = 0;
        for (int i = 0; i < n; i++)
            if (share[i] > 0)
            {
                var t = r.Pops[i];
                double inc = t.IsSoldier && !(t.Size > Eps) ? EmptySeatIncome(w, r, t, src, c) : JobIncome(t, src);
                share[i] = DetMath.Exp(Math.Max((inc - incMax) / temperature, -40));
                sumW += share[i];
            }
        double placed = 0;
        for (int i = 0; i < n; i++)
            if (share[i] > 0)
            {
                var t = r.Pops[i];
                double gate = JobGate(r, w, m, avgPerCap, src, i, jobClass, secular, eliteEducationFill, c);
                double vacancy = Math.Max(0, 1.0 - t.UnemploymentRate.Value);
                double f = amount * (share[i] / sumW) * gate * vacancy;
                if (t.IsSoldier) f = Math.Min(f, soldierVac);
                if (f <= Eps) continue;
                f = MoveToJob(w, r, i, src, t, f, c, ref soldierVac);
                placed += f;
            }
        return amount - placed;
    }

    /// <summary>(2114) c317hj 1 人あたりの暮らしの所得＝現金の稼ぎ÷大きさ＋自給の値÷大きさ（それぞれ 0 以下と NaN を 0）。
    /// 職探しの比べ（出どころ <see cref="RouteViaPool"/>・行き先 <see cref="JobIncome"/>）が読む定義。<see cref="PopDecision.MigrationValues"/> も同じ式を読むが、既定（旗 UrbanFlowReal 0）の農村→町の流れの本体は現金だけで比べる（一本化は 2 の 95）。
    /// 自給の値は自分の畑で食べた量の値（EconomyStep の自給の段）＝現金の外の所得。三項の形は NaN を 0 にする（Math.Max は NaN を通す）。</summary>
    internal static double LivingIncomePerHead(Pop p)
    {
        if (!(p.Size > Eps)) return 0.0;
        double e = p.EarnedPerMonth.Value / p.Size;
        double s = p.SubsistenceValuePerMonth.Value / p.Size;
        return (e > 0 ? e : 0.0) + (s > 0 ? s : 0.0);
    }

    internal static double JobIncome(Pop t, Pop src)
    {
        double inc = LivingIncomePerHead(t);
        if (t.IsSoldier == src.IsSoldier) return inc;
        double wa = t.IsSoldier ? t.Size : Military.WorkingAdults(t);
        double earned = t.EarnedPerMonth.Value, sub = t.SubsistenceValuePerMonth.Value;
        double perWorker = wa > Eps ? ((earned > 0 ? earned : 0.0) + (sub > 0 ? sub : 0.0)) / wa : 0;
        double perHead = src.Size > Eps ? Military.WorkingAdults(src) / src.Size : 0;
        return perWorker * perHead;
    }

    /// <summary>大きさ 0 の兵の席の所得（大きさ＞0 は <see cref="JobIncome"/>）。
    /// 兵 1 人の月の給与＝州の単価（<see cref="Military.RecruitWage"/>＝Simulation.MonthSettle の給与の請求と同じ関数・(1826) c246rw 人力の労働の売れた量×州の値段。
    /// 社会移動の時点では四半期の最後の月の作り手と市場を読む＝その月の請求が読んだ前の月の値と 1 か月ずれる・比 SeatPayRate も同じ単価で割る＝国の中で同じ割合の動きは打ち消す）
    /// ×国の兵が実際に受け取る比（<see cref="SeatPayRate"/>）。
    /// 徴兵の国は頭数あたり（keep）。送り手の世帯の 1 人あたりへ直す規則は JobIncome の兵の席と同じ（×働き盛り÷頭数）。</summary>
    private static double EmptySeatIncome(World w, Region r, Pop t, Pop src, Coefficients c)
    {
        double unit = Military.RecruitWage(r, c, keep: w.ConscriptionLaw >= ConscriptionLaw.Selective);
        double perWorker = unit * (ReferenceEquals(_seatWorld, w) ? _seatPayRate : SeatPayRate(w, c));
        double perHead = src.Size > Eps ? Military.WorkingAdults(src) / src.Size : 0;
        return perWorker * perHead;
    }

    [ThreadStatic] private static World? _seatWorld;   // Step の中だけ：SeatPayRate を州ごとに組み直さない（Step の頭で組み、終わりで外す＝持ち越さない）
    [ThreadStatic] private static double _seatPayRate;

    /// <summary>国の大きさ＞0 の兵が実際に受け取った比＝Σ兵の EarnedPerMonth ÷ Σ（兵の大きさ×州の単価）。
    /// 兵の給与（Simulation.cs の SoldierPayBudget＝満額×充足＋幹部の給与・×payRate）を、大きさ 0 の席の読みと同じ単価で割った物＝分子と分母を同じ規則で。
    /// 大きさ＞0 の兵がいなければ 0（誰も受け取っていない）。</summary>
    private static double SeatPayRate(World w, Coefficients c, double[]? poolMemo = null, bool[]? poolHave = null)
    {
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double num = 0, den = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            if (r.SoldierPopIndex < 0 || r.SoldierPopIndex >= r.Pops.Count) continue;
            var s = r.Pops[r.SoldierPopIndex];
            if (!s.IsSoldier || !(s.Size > Eps)) continue;
            num += Math.Max(0, s.EarnedPerMonth.Value);
            double wage = poolMemo is not null && poolHave is not null && poolHave[ri] ? Military.RecruitWageOf(poolMemo[3 * ri], poolMemo[3 * ri + 1], poolMemo[3 * ri + 2], keep) : Military.RecruitWage(r, c, keep: keep);
            den += s.Size * wage;
        }
        return den > 1e-9 ? num / den : 0;
    }

    private static double MoveToJob(World w, Region r, int idx, Pop src, Pop dst, double f, Coefficients c, ref double soldierVac)
    {
        if (!dst.IsSoldier) { Move(src, dst, f, c, genderAccess: GenderAccess(w, r, idx, c)); return f; }
        double before = dst.Size;
        bool ins = Instruments.On;   // 兵の席の移りの前後
        if (ins) Instruments.ClsMoveBegin(src, dst);
        Military.MoveCohort(src, dst, f, c, Military.DraftAgeHi(w));
        if (ins) Instruments.ClsMoveEnd(src, dst);
        double moved = Math.Max(0, dst.Size - before);
        soldierVac = Math.Max(0, soldierVac - moved);
        return moved;
    }

    private static double JobGate(Region r, World w, double m, double avgPerCap, Pop src, int target, int jobClass,
                                  double secular, double eliteEducationFill, Coefficients c)
    {
        if (jobClass != 1) return 1.0;
        if (target == r.ArtisanPopIndex)
            return c.PettyEntryRatePerQuarter.Value > 0 && avgPerCap > Eps && src.Size > Eps && src.Savings.Value / src.Size < avgPerCap ? 0.0 : 1.0;
        double minorityF = MinorityFactor(w, c, m, src);
        if (target == r.BureaucratPopIndex) return PoliticalQuantities.Clamp01(src.Literacy * eliteEducationFill * minorityF);
        double gateEdu = ProGateEdu(c, eliteEducationFill, src.EducationFill);
        return PoliticalQuantities.Clamp01(src.Literacy * gateEdu * secular * minorityF);
    }

    // (1578) c178dl S08-037：2 か所ずつ書いていた式を各 1 本へ（掛ける順・足す順は元の行のまま）
    private static double ProGateEdu(Coefficients c, double eliteEducationFill, double ownEducationFill)
    {
        double gate = eliteEducationFill;
        if (c.PromotionGateOwnSchooling > 0)
            gate = Math.Max(eliteEducationFill, c.PromotionGateOwnSchooling * ownEducationFill);
        return gate;
    }

    private static double MinorityFactor(World w, Coefficients c, double m, Pop from)
        => w.EthnicEnabled
            ? Math.Max(0, 1.0 - c.MinorityPromotionPenalty * (1.0 - c.MinorityPenaltyModernBlend * m) * (1.0 - from.CoreEthnicShare.Value))
            : 1.0;

    private static double AttractRatio(Pop t, double fromIncome, Coefficients c)
        => Math.Max(0, t.EarnedPerMonth.Value) / Math.Max(Eps, t.Size) / Math.Max(Eps, fromIncome * c.PromotionPremium);

    private static double AssetPerCap(Pop p)
        => p.Savings.Value / Math.Max(Eps, p.Size);

    /// <summary>(1806) c240cr 戊（設計 skeleton_1209 design_v3 §1-2）：資本家の席の値打ち＝州の席の道の作り手（Eligible）のうち持ち主が資本家の層の
    /// 民間の席（FactoryEquipment.Holdings の PrivateSeats）の和×席 1 つの値段 P（＝席 1 つの束の数×(1＋工賃の率)×州の束の費用＝Discovery の席の値打ちと同じ形）。
    /// (1817) c243cw 置きの前の州の Scale は取り分＝PlaceSlots と同じ読み口（PlaceRate の州の換算 k・PlacedSeats の置いた時の席と国営の席）で席へ直して数える＝置きの直前と直後で値が同じ（段差なし）。
    /// 頭数の立った工場が無い州（PlaceRate が偽＝置かれない）は席の部分 0。</summary>
    internal static double CapitalistSeatWorth(Region r, Coefficients c)
    {
        double seats = 0;
        bool placed = r.SlotsPlaced;
        double k = 0.0;
        bool before = !placed && FactoryEquipment.PlaceRate(r, c, out k);
        foreach (var p in r.Producers)
        {
            if (p.OwnerPopIndex != r.InvestorPopIndex) continue;
            double s;
            if (FactoryEquipment.SeatUnits(p, c, placed)) s = FactoryEquipment.Holdings(p).PrivateSeats;
            else if (before && FactoryEquipment.Eligible(p))
                s = FactoryEquipment.PlacedSeats(r, p, k, out double ns, out double nb) ? ns - Math.Min(nb, ns) : FactoryEquipment.Holdings(p).PrivateSeats;
            else continue;
            if (s > 0) seats += s;
        }
        return seats > 0 ? seats * (FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac)) * EconomyStep.BundleCost(r, c) : 0.0;
    }

    /// <summary>(1806) c240cr 戊：昇る人数（四半期）＝率×人数×x÷(1＋x)・x＝昇る層の 1 人あたりの持ち金 a ÷〈資本家の値打ちの和 W ÷（資本家の人数＋昇る層の人数 N）〉。
    /// x÷(1＋x) を a·N÷(W＋a·N) の形で書く（W が 0 に近くても無限÷無限を作らない）。a が 0 以下（NaN も）は昇らない＝0・W が 0 以下は x→∞ の極限の 1。</summary>
    internal static double RiseFlow(double rate, double size, double assetPerCap, double capitalistSize, double capitalistWorth)
    {
        if (!(assetPerCap > 0) || !(size > 0)) return 0.0;
        double an = assetPerCap * (capitalistSize + size);
        double share = capitalistWorth > 0 ? an / (capitalistWorth + an) : 1.0;
        return rate * size * share;
    }

    private static double FallAnchor(Pop p, double avgAsset, Coefficients c)
    {
        double f = c.FallAnchorReform;
        if (f <= 0) return avgAsset;
        double annualPerCap = Calendar.PerMonthToPerYear(Math.Max(0, Math.Max(p.EarnedPerMonth.Value, p.LastEarnedPerMonth.Value))) / Math.Max(Eps, p.Size);
        return (1.0 - f) * avgAsset + f * annualPerCap;
    }

    /// <summary>(1800) c238fc 転落の深さ＝(線−1 人あたりの持ち金)÷線（0〜1）。落ちる人数＝通常の率×深さ×人数で、線の所で 0 から連続に始まる
    /// （床 0.7 と破産の閾値での率の跳びは消した＝設計 skeleton_1209 乙）。借金の破綻（shock・休眠の道）は深さ 1。</summary>
    private static double FallDepth(double pc, double threshold, bool shock)
        => shock ? 1.0 : threshold > Eps ? PoliticalQuantities.Clamp01((threshold - pc) / threshold) : 1.0;

    private static double GenderAccess(World w, Region r, int targetIdx, Coefficients c)
    {
        if (targetIdx != r.MeritToIndex && targetIdx != r.BureaucratPopIndex && targetIdx != r.DoctorPopIndex) return 1.0;
        double access = (int)w.WomenRights / (double)(int)WomenRightsLaw.Suffrage * w.WomenWageRetention;
        return 1.0 - (1.0 - access);
    }

    private static void Move(Pop fromPop, Pop toPop, double flow, Coefficients c, bool selectLiteracy = false, double genderAccess = 1.0)
    {
        if (flow <= Eps || fromPop.Size <= Eps || ReferenceEquals(fromPop, toPop)) return;
        flow = Math.Min(flow, fromPop.Size);
        bool select = fromPop.Size - flow > Eps;
        double moveLit = selectLiteracy && c.PromotionLiteracySelection > 0 && select
            ? PoliticalQuantities.Clamp01(fromPop.Literacy + c.PromotionLiteracySelection * (1.0 - fromPop.Literacy)) : double.NaN;
        double femAccess = genderAccess < 1.0 && select ? genderAccess : double.NaN;
        bool ins = Instruments.On;   // 移りの前後の Size の差を計器が取る
        if (ins) Instruments.ClsMoveBegin(fromPop, toPop);
        Pop.Blend(fromPop, toPop, flow, femaleAccess: femAccess, literacy: moveLit);
        if (ins) Instruments.ClsMoveEnd(fromPop, toPop);
    }

    private static double PolityModernity(Polity p) => p switch
    {
        Polity.ConstitutionalMonarchy => 0.5,
        Polity.Republic => 0.6,
        Polity.ProletarianDictatorship => 0.7,
        Polity.BourgeoisDictatorship => 0.5,
        Polity.Despotic => 0.3,
        Polity.MilitaryDictatorship => 0.35,
        _ => 0.1,
    };
}
