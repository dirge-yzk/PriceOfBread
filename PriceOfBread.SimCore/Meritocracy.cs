namespace PriceOfBread.SimCore;

public static class Meritocracy
{
    private const double Eps = 1e-9;
    private const double OnePerson = 0.001;   // 人数の単位は千人

    public static void Step(World w, Coefficients c)
    {
        bool ins = Instruments.On;
        if (ins) Instruments.ClsBegin(w);
        Span<int> targets = stackalloc int[5];
        Span<double> open = stackalloc double[ProJobs];   // 専門職の空いている席（ProSlot の順・入った人の分だけ減る）
        Span<double> xs = stackalloc double[6];   // (2189) 州の処理の頭の x（targets の順・[tn]＝職人）。昇格・小商い・中流の出が同じ値を読む。商人は x でなく merchFlow
        bool fallReform = c.FallAnchorReform > 0;
        var poolMemo = new double[Military.PoolMemoWidth * w.Regions.Count]; var poolHave = new bool[w.Regions.Count];   // (1834) c248wp2 Step の頭の 2 か所（EstablishmentOf と SeatPayRate）が同じ状態で組む州の賃金の和を共有（頭で作り終わりで捨てる）
        double seatsNat = Military.EstablishmentOf(w, c, out double seatNatMan, null, out _, poolMemo, poolHave);
        bool atWar = w.AtWarNow;
        double midRate = c.MiddleExitRatePerQuarter.Value;   // 中流の出と、商人の行き来の率
        double dischargeQ = Calendar.OverSteps(c.SoldierMigrationRatePerMonth.Value, Calendar.MonthsPerQuarter);
        double volunteers = 0; double? artisanMean = ArtisanMeanEarned(w);
        _seatRegion = null; double seatPayRate = SeatPayRate(w, c, poolMemo, poolHave);   // 社会移動の頭の国の兵の受け取りの比（州の移動の前）
        if (ins) Instruments.SoldierVacBegin(w);
        foreach (var r in w.Regions)
        {
            double openPop = 0, openAsset = 0;   // (1662) 閉じた上流（貴族・聖職者）を除く頭数と資産＝転落の物差しの母集合
            double total = 0, totalSav = 0, totalAsset = 0;
            foreach (var p in r.Pops)
            {
                total += p.Size; totalSav += Math.Max(0, NetAsset(p));
                if (fallReform) totalAsset += Math.Max(0, NetAsset(p)); if (!p.Closed) { openPop += p.Size; openAsset += Math.Max(0, NetAsset(p)); }
            }
            if (total <= Eps) continue;
            double avgPerCap = totalSav / total;
            double fallAvg = openPop > Eps ? openAsset / openPop : fallReform ? totalAsset / total : avgPerCap;   // (1662) 平民 0 の州は今の平均

            if (r.MeritFromIndex < 0 || r.MeritToIndex < 0) continue;
            var from = r.Pops[r.MeritFromIndex];

            int tn = 0;
            targets[tn++] = r.MeritToIndex;
            if (r.TeacherPopIndex >= 0) targets[tn++] = r.TeacherPopIndex;
            if (r.BureaucratPopIndex >= 0) targets[tn++] = r.BureaucratPopIndex;
            if (r.DoctorPopIndex >= 0) targets[tn++] = r.DoctorPopIndex;

            double fromIncome = from.Size > Eps ? Math.Max(0, SettledEarned(from)) / from.Size : 0;
            var desk = r.EntryDesk is { } d0 && d0.IsOpenFor(w) ? d0 : null;
            // (2189) x は人を動かす前に 1 度だけ数える：Pop.Blend は EarnedPerMonth を運ばない＝動かした後に数えると入った人で薄まり、入れた人を同じ四半期に出してしまう
            for (int i = 0; i <= tn; i++)
            {
                int idx = i < tn ? targets[i] : r.ArtisanPopIndex;
                xs[i] = idx < 0 ? 1.0 : i < tn ? desk?.X[ProSlot(r, idx)] ?? 1.0
                    : AttractRatio(r.Pops[idx].Size >= OnePerson ? EarnedPerHead(r.Pops[idx]) : artisanMean ?? EconomyStep.VacantArtisanEarned(r, w), fromIncome, c);   // 専門職は月の頭に数えた比（作業欄が無ければ動かない）。職人が 1 人もいない州は、国の職人の平均の稼ぎで、国にも 1 人もいなければ、その州で工房を開いた時の見込みで比べる
            }
            open.Clear();
            if (desk is not null) for (int i = 0; i < tn; i++) { int k = ProSlot(r, targets[i]); open[k] = Math.Max(0, desk.Seats[k] - r.Pops[targets[i]].Size); }   // 空いている席＝月の頭の席−今の人数＝学費を払ってその月に入った人は先に引かれている
            double servantShort = ServantShort(r, out double servantMin);   // 人を動かす前に 1 度だけ
            Pop? merchant = r.MerchantPop;
            double merchFlow = merchant is null ? 0 : MerchantFlow(merchant, from, MerchantEarned(r, merchant, c), fromIncome * c.PromotionPremium, midRate);   // 商人の行き来も、人を動かす前に 1 度だけ数える
            if (ins) { Instruments.MidBegin(r, c); Instruments.LearnStep(w, r); }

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
                    RouteViaPool(r, w, soldierPop, 0, dischargeQ * (soldierPop.Size - seatsR), open, c, ref noSeat, forced: true);
                }
                soldierVac = Math.Max(0, seatsR - soldierPop.Size);
                if (soldierVac > Eps) HoldSeat(w, r, soldierPop, c, seatPayRate);   // 入った志願兵の人数で席の所得が薄まらないよう、人を入れる前に 1 度だけ読む（昇格の x と同じ）
            }
            double soldierVac0 = soldierVac;
            if (ins && soldierPop is not null) Instruments.SoldierVacEnter(w, r, soldierPop, soldierVac0);

            if (merchant is not null && merchFlow > 0)
            {
                double szM0 = ins ? merchant.Size : 0; MoneyStock svM0 = merchant.Savings;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtPetty);
                Move(from, merchant, merchFlow, c);
                if (ins) { Instruments.MerchRoute(r, 0, merchant.Size - szM0); Instruments.MbillEnter(w, r, merchant.Size - szM0, merchant.Savings - svM0); }
            }
            if (r.ArtisanPopIndex >= 0)   // 職人の入りに条件は無い（台帳 A155）。出し手の人数は、商人へ移った後の残り
            {
                var t = r.Pops[r.ArtisanPopIndex];
                double entry = ArtisanEntry(from.Size, t.Size, xs[tn], midRate);
                double szA0 = ins ? t.Size : 0;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtPetty);
                Move(from, t, entry, c);
                if (ins) Instruments.MerchRoute(r, 1, t.Size - szA0);
            }

            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (p.Closed || p.Size <= Eps) continue;
                double u = i == r.ServantPopIndex ? servantShort : c.JobSearchUsesEma > 0 && p.UnemploymentEma.Value >= 0 ? p.UnemploymentEma.Value : p.UnemploymentRate.Value;
                if (u <= Eps) continue;
                int cls = ClassOf(r, i);
                if (cls < 0) continue;
                double eff = c.JobSearchRatePerQuarter.Value;   // 職探しの率は識字に依らない
                double poolFlow = eff * u * p.Size;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtJobSearch);
                if (i == r.ServantPopIndex) { FillJobs(r, w, p, 0, poolFlow, servantMin, open, ref soldierVac, c); continue; }
                RouteViaPool(r, w, p, cls, poolFlow, open, c, ref soldierVac, forced: p.IsSoldier);
            }

            if (w.EducationLaw == EducationLaw.Religious && r.ClergyPopIndex >= 0 && avgPerCap > Eps)
            {
                var clergy = r.Pops[r.ClergyPopIndex];
                double clergyPerCap = clergy.Size > Eps ? AssetPerCap(clergy) : 0;
                double attract = clergyPerCap / avgPerCap;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtClergyJoin);
                if (attract > c.ClergyAttractThreshold)
                    Move(from, clergy, c.ClergyJoinRatePerQuarter.Value * from.Literacy * from.Size * Math.Min(1.0, attract / c.ClergyAttractThreshold - 1.0), c, readersOnly: true);
            }

            if (c.ClergyExitRatePerQuarter.Value > 0 && r.ClergyPopIndex >= 0 && avgPerCap > Eps)
            {
                var clergyOut = r.Pops[r.ClergyPopIndex];
                if (clergyOut.Size > Eps)
                {
                    double poverty = 1.0 - Math.Max(0, AssetPerCap(clergyOut)) / avgPerCap;   // 貧しさは 0〜1（借りが貯蓄を超えた人は持ち金 0 と同じ＝平均の側と同じ）
                    if (poverty > 0)
                    {
                        Pop? dest = null;   // 教師にはならない（専門職へは学費を払って入る＝台帳 A157）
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
                    Move(t, capitalist, RiseFlow(riseRate, t.Size, AssetPerCap(t), capitalist.Size, NetAsset(capitalist) + seatWorth), c);
                }
                {
                    for (int pi = 0; pi < 2; pi++)
                    {
                        int idx = pi == 0 ? r.MerchantPopIndex : r.ArtisanPopIndex;
                        if (idx < 0) continue;
                        var t = r.Pops[idx];
                        if (t.Size <= Eps) continue;
                        double riseFlow = RiseFlow(riseRate, t.Size, AssetPerCap(t), capitalist.Size, NetAsset(capitalist) + seatWorth);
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
                EconomyStep.NextFood food = default;   // 翌月の食の代金（借りの在る上の層が居る州だけ 1 回）
                for (int pi = 0; pi < r.Pops.Count; pi++)
                {
                    var p = r.Pops[pi];
                    bool isCapitalist = r.InvestorPopIndex >= 0 && p == r.Pops[r.InvestorPopIndex];
                    bool upper = p.Closed || isCapitalist;
                    if (!upper || p.IsSoldier || p.Size <= Eps) continue;
                    if (r.ClergyPopIndex >= 0 && p == r.Pops[r.ClergyPopIndex] && p.Size <= c.ClergyFloorShare.Value * total) continue;
                    double pc = AssetPerCap(p);
                    if (p.BillDue > 0 && !food.Known) food = EconomyStep.NextFoodOf(r, w);
                    double anchor = FallAnchor(p, fallAvg, food.Known ? food.Of(r, pi) : 0, c);
                    if (pc >= c.UpperFallThreshold * anchor) continue;
                    double depth = FallDepth(pc, c.UpperFallThreshold * anchor);
                    if (ins) Instruments.ClsRoute(Instruments.ClsRtUpperFall);
                    RouteViaPool(r, w, p, 2, c.UpperFallRatePerQuarter.Value * depth * p.Size, open, c, ref soldierVac, forced: true);
                }
            }

            // (2189) 中流の出（台帳 A101）：出＝率×(1−x)×人数（x＜1 の時だけ）。範囲は技師・教師・官僚・医者・職人。商人は merchFlow の負の側＝同じ道で出る
            for (int i = 0; i < tn + 2; i++)
            {
                int idx = i < tn ? targets[i] : i == tn ? r.MerchantPopIndex : r.ArtisanPopIndex;
                if (idx < 0) continue;
                var t = r.Pops[idx];
                double exit = i == tn ? -merchFlow : midRate * (1.0 - xs[Math.Min(i, tn)]) * t.Size;
                if (t.Size <= Eps || !(exit > 0)) continue;
                double szE0 = ins ? t.Size : 0;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtMidFall);
                RouteViaPool(r, w, t, 1, exit, open, c, ref soldierVac, forced: true);
                if (ins && i >= tn) Instruments.MerchRoute(r, i == tn ? 3 : 4, szE0 - t.Size);
            }

            volunteers += Math.Max(0, soldierVac0 - soldierVac);
            if (ins && soldierPop is not null) Instruments.SoldierVacExit(w, r, soldierPop);
        }
        foreach (var r in w.Regions) r.EntryDesk?.Close();   // 月の頭に出した比と席は、ここで使い終わり
        if (volunteers > Eps) { double sEnd = w.SoldierSizeK(); Military.DiluteSkill(w, sEnd - volunteers, sEnd); }
        if (ins) Instruments.MbillQuarter(w);
        EndUncoveredBills(w, ins);   // 段の最後：破産した人は稼ぎを持たずに工場労働者へ入る＝先に入れると、上の比（工場労働者 1 人の稼ぎ・職探しの所得）がその人数で薄まり、同じ四半期に嘘の入りが出る
        if (ins) Instruments.ClsEnd();
        _seatRegion = null;
    }

    /// <summary>使用人が職探しに出る割合＝1−自分の暮らし÷ほかの下の職（兵の席を除く）の一番良い暮らし（0 以下なら出ない）。下の職どうしに資格の壁は無い＝割増は掛けない。候補の条件は FillJobs の下の職と同じ集まり（直す時は両方）。兵の席は比べには入れず、行き先には入る（空きの数まで）。
    /// 〔例外 転職の規則は 1 本 A155〕使用人だけ売れ残りでなく暮らしの差を読む：家事奉仕は値が下がって売り切れるので、売れ残りでは安くて飢えていても出られない（工場労働者は月の道 PopDecision が暮らしを読む）。転職の規則 1 本が入る時にこの関数ごと消す〈AI の推奨・確認待ち〉</summary>
    internal static double ServantShort(Region r, out double min)
    {
        min = 0;
        if (r.ServantPopIndex < 0 || !(r.Pops[r.ServantPopIndex].Size > Eps)) return 0.0;
        var s = r.Pops[r.ServantPopIndex]; double best = 0;
        min = LivingIncomePerHead(s, SettledEarned(s));
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var t = r.Pops[i];
            if (i == r.ServantPopIndex || t.Closed || t.IsSoldier || i == r.CriminalPopIndex || !(t.Size > Eps) || ClassOf(r, i) != 0) continue;
            best = Math.Max(best, JobIncome(t, s));
        }
        return best > min ? 1.0 - min / best : 0.0;
    }

    /// <summary>商人の返せない借りを終わらせる（四半期に 1 度・社会移動の最後）。覆えない額 L＝max(0, 借り−貯蓄−店に在る商人の荷の値打ち)。国の全ての州の L を足し、和を国の資本家の貯蓄から貯蓄の比で 1 回だけ取って消す
    /// （企業への貸しの出し入れ＝Credit.MoveLoans が触れるのは首都の州の資本家だけ。破産の損は、店の借りが国のどの州にも在るので、国の全ての州の資本家で分ける）。足りなければどの州も同じ割りだけ消す＝州の並びに依らない。手形と同じ額が貯蓄から消える＝基礎の貨幣は動かない。
    /// 商人のうち 消した額÷借り の割合が、お金も借りも国債も持たずに工場労働者へ移る。手元の国債は覆いに数えない（売って返す道が無い）。商人の居ない州の借りには触れない。</summary>
    internal static void EndUncoveredBills(World w, bool ins = false)
    {
        List<(Region At, Pop Merchant, MoneyStock Bare)>? bad = null; MoneyStock sum = default;
        foreach (var r in w.Regions)
        {
            if (r.MerchantPop is not { Size: > 1e-12 } m || r.MeritFromIndex < 0) continue;
            var bare = UncoveredBill(r, m);
            if (bare > default(MoneyStock)) { (bad ??= []).Add((r, m, bare)); sum += bare; }
        }
        if (bad is null) return;
        double due = sum.Value;
        var lenders = new List<Pop>();   // 資本家の層だけ。CapitalMarket.Investors（商人・技師・医者なども含む）から取ると、破産した商人が自分の損を払う
        MoneyStock held = default;
        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) { var p = r.Pops[r.InvestorPopIndex]; lenders.Add(p); if (p.Savings > default(MoneyStock)) held += p.Savings; }
        double paid = World.Transfer((w, lenders), (null, null, null), due, outside: World.Outside.HouseholdCredit);
        if (!(paid > 0)) return;
        double borne = held >= sum ? 1.0 : paid / due;   // 足りる時は丸めの端数を挟まない＝覆えない額が丸ごと消える
        foreach (var (r, m, bare) in bad)
        {
            var lost = bare * borne; double had = m.Size, gone = had * (lost / m.Debt);
            m.Debt -= lost;
            var worker = r.Pops[r.MeritFromIndex];
            if (ins) { Instruments.ClsRoute(Instruments.ClsRtNone); Instruments.ClsMoveBegin(m, worker); }
            Pop.Blend(m, worker, gone, money: false);
            if (ins) { Instruments.ClsMoveEnd(m, worker); Instruments.MbillBankrupt(w, r, had, had - m.Size, lost); }
        }
    }

    /// <summary>商人の借りのうち、貯蓄と、店に在る商人の荷の今の値打ちで覆えない額。</summary>
    internal static MoneyStock UncoveredBill(Region r, Pop merchant)
    {
        MoneyStock none = default, cover = merchant.Savings > none ? merchant.Savings : none;
        foreach (var g in r.Markets) cover += g.MerchantShare * new MoneyStock(g.Stock * g.Price);
        return merchant.Debt > cover ? merchant.Debt - cover : none;
    }

    internal static int ClassOf(Region r, int i)
    {
        var p = r.Pops[i];
        if (p.Closed || i == r.InvestorPopIndex) return 2;
        if (i == r.MeritToIndex || i == r.TeacherPopIndex || i == r.BureaucratPopIndex
            || i == r.DoctorPopIndex || i == r.MerchantPopIndex || i == r.ArtisanPopIndex) return 1;
        return 0;
    }

    internal static void RouteViaPool(Region r, World w, Pop src, int srcClass, double flow,
                                     Span<double> open, Coefficients c, ref double soldierVac, bool forced = false)
    {
        if (flow <= Eps || srcClass < 0 || src.Size <= Eps) return;
        double srcInc = LivingIncomePerHead(src, SettledEarned(src));
        double remaining = Math.Min(flow, src.Size);
        bool ins = Instruments.On;   // 段の札
        if (ins) Instruments.ClsStage(Instruments.ClsStFillSame);
        remaining = FillJobs(r, w, src, srcClass, remaining, srcInc * c.PromotionPremium, open, ref soldierVac, c);
        if (ins) Instruments.ClsStage(Instruments.ClsStFillLower);
        if (remaining > Eps && srcClass > 0)
            remaining = FillJobs(r, w, src, srcClass - 1, remaining, -1.0, open, ref soldierVac, c);
        if (forced && remaining > Eps)
            for (int cls = Math.Max(0, srcClass - 1); cls >= 0 && remaining > Eps; cls--)
            {
                int best = -1; double bestInc = -1;
                for (int i = 0; i < r.Pops.Count; i++)
                {
                    var t = r.Pops[i];
                    if (ReferenceEquals(t, src) || t.Closed || t.IsSoldier || t.Size <= Eps) continue;
                    if (i == r.InvestorPopIndex || i == r.MerchantPopIndex || i == r.CriminalPopIndex || ProSlot(r, i) >= 0) continue;   // 専門職へは押し込まない（学識が要る）
                    if (ClassOf(r, i) != cls) continue;
                    double inc = JobIncome(t, src);
                    if (inc > bestInc) { bestInc = inc; best = i; }
                }
                if (ins) Instruments.ClsStage(Instruments.ClsStForced, cls);
                if (best >= 0) { Move(src, r.Pops[best], remaining, c); remaining = 0; }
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
            if (to >= 0) Move(src, r.Pops[to], remaining, c);
        }
    }

    private static double FillJobs(Region r, World w, Pop src, int jobClass, double amount, double minIncome,
                                   Span<double> open, ref double soldierVac, Coefficients c)
    {
        double canRead = PoliticalQuantities.Clamp01(src.Literacy);   // 移る前の割合：専門職へは字の読める人だけが行く
        bool learned = IsPro(r, src);   // 専門職どうしの移りだけに学識が在る。ほかの層はここから専門職へ入れない（入り口は OpenEntryDesk の 1 本）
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
            if (i == r.InvestorPopIndex || i == r.MerchantPopIndex || i == r.CriminalPopIndex || (!learned && ProSlot(r, i) >= 0)) continue;
            if (ClassOf(r, i) != jobClass) continue;
            double inc = t.IsSoldier ? SeatIncome(w, r, t, src, c) : JobIncome(t, src);
            if (inc <= minIncome) continue;
            share[i] = 1.0; if (inc > incMax) incMax = inc;
        }
        if (incMax == double.NegativeInfinity) return amount;
        double sumW = 0;
        for (int i = 0; i < n; i++)
            if (share[i] > 0)
            {
                var t = r.Pops[i];
                double inc = t.IsSoldier ? SeatIncome(w, r, t, src, c) : JobIncome(t, src);
                share[i] = DetMath.Exp(Math.Max((inc - incMax) / temperature, -40));
                sumW += share[i];
            }
        double placed = 0;
        for (int i = 0; i < n; i++)
            if (share[i] > 0)
            {
                var t = r.Pops[i];
                int pro = ProSlot(r, i);
                double vacancy = Math.Max(0, 1.0 - t.UnemploymentRate.Value);
                double f = amount * (share[i] / sumW) * (pro >= 0 ? canRead : 1.0) * vacancy;
                if (t.IsSoldier) f = Math.Min(f, soldierVac);
                else if (pro >= 0) f = Math.Min(f, open[pro]);   // 兵の席と同じ：空いている数まで
                if (f <= Eps) continue;
                f = MoveToJob(w, r, i, src, t, f, c, ref soldierVac);
                TakeSeat(open, r, i, f);
                placed += f;
            }
        return amount - placed;
    }

    /// <summary>(2114) c317hj 1 人あたりの暮らしの所得＝現金の稼ぎ÷大きさ＋自給の値÷大きさ（それぞれ 0 以下と NaN を 0）。
    /// 職探しの比べ（出どころ <see cref="RouteViaPool"/>・行き先 <see cref="JobIncome"/> と兵の席の <see cref="SeatIncome"/>）が読む定義。<see cref="PopDecision.MigrationValues"/> も同じ式を読むが、農村→町の流れの本体は現金だけで比べる（一本化は 2 の 95）。
    /// 自給の値は自分の畑で食べた量の値（EconomyStep の自給の段）＝現金の外の所得。三項の形は NaN を 0 にする（Math.Max は NaN を通す）。</summary>
    internal static double LivingIncomePerHead(Pop p) => LivingIncomePerHead(p, p.EarnedPerMonth.Value);   // 農村と都市の流れは月の決算の直後に両側とも今月の稼ぎで比べる

    /// <summary>同じ式で、稼ぎの月を読み手が決める形（社会移動＝<see cref="SettledEarned"/>）。</summary>
    private static double LivingIncomePerHead(Pop p, double earned)
    {
        if (!(p.Size > Eps)) return 0.0;
        double e = earned / p.Size;
        double s = p.SubsistenceValuePerMonth.Value / p.Size;
        return (e > 0 ? e : 0.0) + (s > 0 ? s : 0.0);
    }

    /// <summary>行き先が民の職の所得（兵の席は <see cref="SeatIncome"/>）。民が比べる時は世帯の 1 人あたり。兵が比べる時は、現金の稼ぎだけを働き手 1 人が得る額（÷働き盛り）にして
    /// 送り手の働き盛りの割合を掛け、自給の値は 1 人が食べる分（÷頭数）のまま足す＝兵の席と同じ規則（割合を掛けるのは働き手 1 人あたりで数えた分だけ）。</summary>
    internal static double JobIncome(Pop t, Pop src)
    {
        if (!src.IsSoldier) return LivingIncomePerHead(t, SettledEarned(t));
        double wa = Military.WorkingAdults(t), earned = SettledEarned(t), sub = t.SubsistenceValuePerMonth.Value;
        double cash = wa > Eps && earned > 0 ? earned / wa * WorkerShare(src) : 0.0;
        return cash + (t.Size > Eps && sub > 0 ? sub / t.Size : 0.0);
    }

    /// <summary>送り手の世帯の働き盛り÷頭数。</summary>
    private static double WorkerShare(Pop src) => src.Size > Eps ? Military.WorkingAdults(src) / src.Size : 0.0;

    /// <summary>兵の席の所得＝兵 1 人の受け取り×（1−働き手の分の比×（1−送り手の働き盛り÷頭数））。
    /// 受け取り＝兵が居れば先月の手取り÷人数、居なければ州の満額（<see cref="SeatUnit"/>）×国の兵が実際に受け取る比（<see cref="SeatPayRate"/>）。
    /// 割合を掛けるのは働き手 1 人あたりで数えた分（志願の代金の分と幹部の給与）だけ。食の分と徴兵の手当は初めから 1 人あたりの値なので掛けない。
    /// 満額が 0 の州は受け取りの全部に掛ける。賃金で食を買い切れる州で、幹部の給与 0・満額の支払い・送り手の割合が募集元と同じなら、席の所得は志願でも徴兵でも募集元の 1 人あたりの暮らしに等しい。</summary>
    internal static double SeatIncome(World w, Region r, Pop t, Pop src, Coefficients c)
    {
        double pay, workShare;
        if (ReferenceEquals(_seatRegion, r)) { pay = _seatPay; workShare = _seatWorkShare; }
        else SeatQuote(w, r, t, c, null, out pay, out workShare);
        return pay * (1.0 - workShare * (1.0 - WorkerShare(src)));
    }

    /// <summary>州の兵 1 人の受け取り <paramref name="pay"/> と、満額のうち働き手 1 人あたりで数えた分の比 <paramref name="workShare"/>（送り手に依らない部分）。<paramref name="payRate"/>＝組み済みの <see cref="SeatPayRate"/>（null＝要る時に組む）。
    /// 社会移動の時点では四半期の最後の月の作り手と市場を読む＝その月の請求が読んだ前の月の値と 1 か月ずれる・比 SeatPayRate も同じ単価で割る＝国の中で同じ割合の動きは打ち消す。</summary>
    private static void SeatQuote(World w, Region r, Pop t, Coefficients c, double? payRate, out double pay, out double workShare)
    {
        Military.RecruitWages(r, c, w, out double regular, out double kept, out double cash);
        double full = SeatUnit(w, c, regular, kept, cash), work = SeatUnit(w, c, cash, 0.0, cash);
        pay = t.Size > Eps ? LivingIncomePerHead(t, SettledEarned(t)) : full * (payRate ?? SeatPayRate(w, c));
        workShare = full > 0 ? work / full : 1.0;
    }

    /// <summary>社会移動の州の処理の頭で、人を入れる前の兵の席を 1 度だけ読んで控える。Pop.Blend は稼ぎの欄を運ばない＝入れた後に数えると、先に入った志願兵の人数で 1 人の受け取りが薄まり、後の送り手ほど安い席を見る。</summary>
    internal static void HoldSeat(World w, Region r, Pop t, Coefficients c, double payRate)
    {
        SeatQuote(w, r, t, c, payRate, out _seatPay, out _seatWorkShare);
        _seatRegion = r;
    }

    [ThreadStatic] private static Region? _seatRegion;   // Step の中だけ：兵の席を控えた州（Step の頭と終わりで外す＝持ち越さない）
    [ThreadStatic] private static double _seatPay, _seatWorkShare;

    /// <summary>(2199) 州の兵 1 人の受け取りの満額＝基本の単価＋t×代金の単価。t＝幹部の給与の充足×割合（Simulation の月の決算の trainShare と同じ値）。
    /// 幹部の給与に食の分は入らない＝食の値が違う州の間でも、受け取り÷満額 が国で 1 つの比になる（基本の充足が 1 を割る月は器の残りが 0 で t も 0）。</summary>
    private static double SeatUnit(World w, Coefficients c, double regular, double kept, double cash)
        => (w.ConscriptionLaw >= ConscriptionLaw.Selective ? kept : regular) + w.MilitaryTrainingFill * c.MilitaryCadrePayRatio * cash;

    /// <summary>国の大きさ＞0 の兵が実際に受け取った比＝Σ兵の EarnedPerMonth ÷ Σ（兵の大きさ×州の満額 <see cref="SeatUnit"/>）。
    /// 兵の給与（Simulation.cs の SoldierPayBudget＝満額×充足＋幹部の給与・×payRate）を、大きさ 0 の席の読みと同じ単価で割った物＝分子と分母を同じ規則で。
    /// 大きさ＞0 の兵がいなければ 0（誰も受け取っていない）。</summary>
    private static double SeatPayRate(World w, Coefficients c, double[]? poolMemo = null, bool[]? poolHave = null)
    {
        double num = 0, den = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            if (r.SoldierPopIndex < 0 || r.SoldierPopIndex >= r.Pops.Count) continue;
            var s = r.Pops[r.SoldierPopIndex];
            if (!s.IsSoldier || !(s.Size > Eps)) continue;
            num += Math.Max(0, s.EarnedPerMonth.Value);
            double regular, kept, cash; int at = Military.PoolMemoWidth * ri;
            if (poolMemo is not null && poolHave is not null && poolHave[ri]) Military.RecruitWagesOf(poolMemo[at], poolMemo[at + 1], poolMemo[at + 2], poolMemo[at + 3], poolMemo[at + 4], out regular, out kept, out cash);
            else Military.RecruitWages(r, c, w, out regular, out kept, out cash);
            den += s.Size * SeatUnit(w, c, regular, kept, cash);
        }
        return den > 1e-9 ? num / den : 0;
    }

    private static double MoveToJob(World w, Region r, int idx, Pop src, Pop dst, double f, Coefficients c, ref double soldierVac)
    {
        if (!dst.IsSoldier) { Move(src, dst, f, c, readersOnly: ProSlot(r, idx) >= 0, genderAccess: GenderAccess(w, r, idx, c)); return f; }
        double before = dst.Size;
        bool ins = Instruments.On;   // 兵の席の移りの前後
        if (ins) Instruments.ClsMoveBegin(src, dst);
        Military.MoveCohort(src, dst, f, c, Military.DraftAgeHi(w));
        if (ins) Instruments.ClsMoveEnd(src, dst);
        double moved = Math.Max(0, dst.Size - before);
        soldierVac = Math.Max(0, soldierVac - moved);
        return moved;
    }

    private const int ProJobs = 4;
    /// <summary>読み書きの要る職の番号（技師 0・教師 1・官僚 2・医者 3）。ほかは −1。</summary>
    private static int ProSlot(Region r, int idx)
        => idx < 0 ? -1 : idx == r.MeritToIndex ? 0 : idx == r.TeacherPopIndex ? 1 : idx == r.BureaucratPopIndex ? 2 : idx == r.DoctorPopIndex ? 3 : -1;

    private static int ProIndex(Region r, int slot) => slot switch { 0 => r.MeritToIndex, 1 => r.TeacherPopIndex, 2 => r.BureaucratPopIndex, _ => r.DoctorPopIndex };

    private static bool IsPro(Region r, Pop p)
    {
        for (int k = 0; k < ProJobs; k++) if (ProIndex(r, k) is >= 0 and var i && ReferenceEquals(r.Pops[i], p)) return true;
        return false;
    }

    /// <summary>専門職の出し手 <paramref name="s"/>＝工場労働者・職人・商人（<see cref="ProfessionDesk.Sources"/> の順）。居ない州は null。</summary>
    internal static Pop? EntrySource(Region r, int s)
    {
        int i = s switch { 0 => r.MeritFromIndex, 1 => r.ArtisanPopIndex, _ => r.MerchantPopIndex };
        return i >= 0 ? r.Pops[i] : null;
    }

    /// <summary>学費が要るか。職人から技師へだけは要らない＝修業で代える（台帳 A157）。</summary>
    internal static bool PaysTuition(int source, int job) => !(source == 1 && job == 0);

    /// <summary>月の頭：専門職（技師・教師・官僚・医者）の稼ぎの比 x と席を先月の値から 1 度だけ出し、出し手（工場労働者・職人・商人）ごとに今月入ろうとする人数を数える。人は動かさない。
    /// 呼ぶ所は EconomyStep.Run の、先月の稼ぎを写した後・先月の不足を 0 に戻す前だけ＝稼ぎ・不足・作り手の頭数の 3 つが同じ先月の値になるのはその間だけ。
    /// 1 人の稼ぎは、稼いだ月の頭数（<see cref="Producer.HeadsLastMonth"/>）で割る＝月の終わりに入った人で薄めない。席＝その頭数＋足りなかった量で養える人数。
    /// 条件は読み書きと学識（台帳 A155・A157）。学識は <see cref="PaysTuition"/> の人が教育の市場で買う（EconomyStep.ReserveTuition）。
    /// 比べる相手＝自分の稼ぎと工場労働者の稼ぎの良い方：稼ぎの無い人にも工場で働く道は在る＝出の点（工場労働者の稼ぎ×PromotionPremium・〔例外 ② A101〕）に届かない職へは、どの出し手も入らない。1 人は 1 票（<see cref="SplitVotes"/>）。</summary>
    internal static void OpenEntryDesk(Region r, World w)
    {
        var d = r.EntryDesk ??= new ProfessionDesk();
        d.Reset(w); if (Instruments.On) Instruments.LearnOpen(w, r);
        if (r.MeritFromIndex < 0 || r.MeritToIndex < 0) return;
        var c = w.Coef; var from = r.Pops[r.MeritFromIndex];
        double fromIncome = from.Size > Eps ? EarnedPerHead(from) : 0;
        Span<double> able = stackalloc double[ProfessionDesk.Sources], pay = stackalloc double[ProfessionDesk.Sources], own = stackalloc double[ProJobs], room = stackalloc double[ProJobs], weight = stackalloc double[ProJobs];
        Span<double> hands = stackalloc double[ProfessionDesk.Sources * ProJobs], x = stackalloc double[ProfessionDesk.Sources * ProJobs];
        for (int s = 0; s < ProfessionDesk.Sources; s++)
        {
            able[s] = pay[s] = 0;
            if (EntrySource(r, s) is not { } p || !(p.Size > Eps)) continue;
            able[s] = p.Size * PoliticalQuantities.Clamp01(p.Literacy); pay[s] = EarnedPerHead(p);
            d.Adults[s] = p.AgeShareSpan(AgeSpan.Work15To65) + p.AgeShareSpan(AgeSpan.Old65Up);
        }
        double rate = Calendar.FractionPerQuarterToPerMonth(new FractionPerQuarter(c.MiddleExitRatePerQuarter.Value)).Value;   // 3 か月続けて四半期の 3%
        for (int k = 0; k < ProJobs; k++)
        {
            int idx = ProIndex(r, k);
            if (idx < 0) continue;
            double heads = JobMaker(r, idx)?.HeadsLastMonth ?? 0.0;
            own[k] = heads >= OnePerson ? Math.Max(0, SettledEarned(r.Pops[idx])) / heads : VacantJobEarned(r, w, idx);   // 先月 1 人も居なかった職は、その州で 1 人が受ける見込みで比べる
            d.X[k] = AttractRatio(own[k], fromIncome, c);
            d.Seats[k] = heads + OpenSeats(r, idx, c);
            if (Instruments.On) Instruments.LearnSeat(w, r, k, d.X[k], d.Seats[k]);
        }
        double learned = c.LearnedJobStudyMonths == 0 ? 1.0 : r.Markets[Catalog.EducationId].LastRation.Value;   // 学費の要る職で学べる見込み＝先月の教育の届いた割合（学ぶ月数 0 は学費の無い世界）
        for (int s = 0; s < ProfessionDesk.Sources; s++)
        {
            for (int k = 0; k < ProJobs; k++)
            {
                int idx = ProIndex(r, k), at = s * ProJobs + k;
                x[at] = idx >= 0 && able[s] > Eps ? AttractRatio(own[k], Math.Max(pay[s], fromIncome), c) : 1.0;
                room[k] = idx >= 0 ? JobRoom(r.Pops[idx].Size, d.Seats[k], x[at]) : 0.0;
                weight[k] = PaysTuition(s, k) ? room[k] * learned : room[k];
            }
            SplitVotes(able[s], x.Slice(s * ProJobs, ProJobs), room, weight, hands.Slice(s * ProJobs, ProJobs));
        }
        for (int k = 0; k < ProJobs; k++)
        {
            int idx = ProIndex(r, k);
            if (idx < 0) continue;
            double all = 0;
            for (int s = 0; s < ProfessionDesk.Sources; s++) all += hands[s * ProJobs + k];
            for (int s = 0; s < ProfessionDesk.Sources; s++)
            {
                int at = s * ProJobs + k; double n = JobEntry(hands[at], all, r.Pops[idx].Size, d.Seats[k], x[at], rate);
                if (Instruments.On) Instruments.LearnX(w, r, s, k, x[at]);
                d.Plan[at] = n > Eps ? n : 0.0;   // 移す下限より小さい人数は、初めから学費も買わない
            }
        }
        if (Instruments.On) Instruments.LearnVotes(w, r, able, pay, own, d.Plan, rate, from.Size > Eps && !(fromIncome > 0), r.Markets[Catalog.EducationId].LastRation.Value);
    }

    /// <summary>1 つの出し手の読める人 <paramref name="able"/> の手挙げを、4 職へ 1 人 1 票で分ける（<paramref name="hands"/>＝職ごとの票）。
    /// 職 k を受ける人の割合は 1−1÷x（<see cref="Willing"/>）＝少しの差で動く人は 4 職のどれでもよく、大きな差が要る人は一番良い職だけを受ける。上から j 番目までの職なら受ける人（割合の差の分）を、その j 個の職へ <paramref name="weight"/> の比で分ける。
    /// 重みの和が 0 の組（学費の要る職だけで、教育が届かない州）は空き <paramref name="room"/> の比＝届く割合が 0 へ寄る時の行き先と同じ。空きの無い職は票を取らない。同じ職を 2 つに割っても和は変わらない。</summary>
    internal static void SplitVotes(double able, ReadOnlySpan<double> x, ReadOnlySpan<double> room, ReadOnlySpan<double> weight, Span<double> hands)
    {
        Span<int> order = stackalloc int[ProJobs]; int n = 0;
        hands.Clear();
        if (!(able > Eps)) return;
        for (int k = 0; k < ProJobs; k++)
        {
            if (!(x[k] > 1.0 && room[k] > 0)) continue;
            int at = n++;
            while (at > 0 && x[order[at - 1]] < x[k]) { order[at] = order[at - 1]; at--; }
            order[at] = k;
        }
        double rooms = 0, weights = 0;
        for (int j = 0; j < n; j++)
        {
            rooms += room[order[j]]; weights += weight[order[j]];
            double band = Willing(x[order[j]]) - (j + 1 < n ? Willing(x[order[j + 1]]) : 0.0);
            for (int i = 0; i <= j; i++) { int k = order[i]; hands[k] += able * band * (weights > 0 ? weight[k] / weights : room[k] / rooms); }
        }
    }

    /// <summary>月の終わり：学費を買えた割合だけ、専門職へ移す（農村と都市の移りの直前）。人数は出し直さない。途中で徴兵が出し手を減らした時は、残った読める人の数まで（学んだ人が兵に取られた＝払いは戻さない）。
    /// 四半期の末の月は、社会移動が同じ比と席を読むまで作業欄を開けておく。</summary>
    internal static void EnterProfessions(Region r, World w)
    {
        if (r.EntryDesk is not { } d || !d.IsOpenFor(w)) return;
        var c = w.Coef; bool ins = Instruments.On;
        if (ins) { Instruments.ClsBegin(w); Instruments.ClsRoute(Instruments.ClsRtPromo); Instruments.MidMonthBegin(r); }
        for (int s = 0; s < ProfessionDesk.Sources; s++)
        {
            if (EntrySource(r, s) is not { } from) continue;
            double all = 0;
            for (int k = 0; k < ProJobs; k++) all += d.Heads(s, k);
            double unit = d.Adults[s] * c.EduPerChild * c.LearnedJobStudyMonths;
            if (ins) { double paying = 0; for (int k = 0; k < ProJobs; k++) if (PaysTuition(s, k)) paying += d.Heads(s, k); Instruments.LearnSource(w, r, s, d.Study(s, c), paying, all, unit); }
            if (!(all > 0)) continue;
            double readers = from.Size * PoliticalQuantities.Clamp01(from.Literacy), left = all > readers ? readers / all : 1.0;
            for (int k = 0; k < ProJobs; k++)
                if (d.Heads(s, k) is > 0 and var n)
                {
                    double size0 = r.Pops[ProIndex(r, k)].Size;
                    Move(from, r.Pops[ProIndex(r, k)], n * left, c, readersOnly: true, genderAccess: GenderAccess(w, r, ProIndex(r, k), c), least: 1e-12);
                    if (ins) Instruments.LearnEnter(w, r, s, k, r.Pops[ProIndex(r, k)].Size - size0, PaysTuition(s, k) ? unit : 0);
                }
        }
        if (ins) { Instruments.LearnMonthEnd(w, r); Instruments.ClsEnd(); }
        if (!w.IsQuarterEndMonth) d.Close();
    }

    private static void TakeSeat(Span<double> open, Region r, int idx, double heads)
    {
        int k = ProSlot(r, idx);
        if (k >= 0) open[k] = Math.Max(0, open[k] - heads);
    }

    /// <summary>専門職の役務の作り手（技師＝高度労働力・教師＝教育・官僚＝行政・医者＝医療）。居なければ null。</summary>
    private static Producer? JobMaker(Region r, int idx)
    {
        foreach (var s in r.Producers) if (s.LaborPopIndex == idx && !s.Bankrupt && Catalog.Goods[s.GoodId].Tier == GoodTier.Service) return s;
        return null;
    }

    /// <summary>1 人が 1 か月に作る役務の量＝EconomyStep.Run の役務の能力の 1 人あたり（生産性×発見の門×内戦の混乱）。技師の年齢と男女の構成の分は入らない（1 に近い）。</summary>
    internal static double OutputPerHead(Region r, Producer s, Coefficients c)
        => s.Productivity * Discovery.Gate(r, s) * (c.CivilWarEconomyDisruption > 0 && r.CivilWarActive ? 1.0 - c.CivilWarEconomyDisruption : 1.0);

    /// <summary>専門職の空いている席（千人）＝先月その役務の足りなかった量÷1 人が作る量。払われる注文だけが数に入る（家と国の払える分）。材料が届かないか割に合わずに作れなかった分も入る＝人の足りない数とは限らない。聖職者の学校が作った分は初めから引かれている。</summary>
    internal static double OpenSeats(Region r, int idx, Coefficients c)
    {
        if (JobMaker(r, idx) is not { } s) return 0.0;
        double per = OutputPerHead(r, s, c), lack = r.Markets[s.GoodId].LastShortage;
        return per > 0 && lack > 0 ? lack / per : 0.0;
    }

    /// <summary>専門職が 1 人もいない州で、1 人が受ける月の稼ぎの見込み＝1 人の作る量×採算×先月の投入の届き×(受け取る値段−投入の費用)。採算は Run の供給①と同じ関数。
    /// 行政だけは国が遠さの割増を付けて買う（Run の行政の決済と同じ <see cref="Fiscal.AdminDistanceMul"/>）。状態は書かない。</summary>
    internal static double VacantJobEarned(Region r, World w, int idx)
    {
        if (JobMaker(r, idx) is not { } s) return 0.0;
        var c = w.Coef; double price = r.Markets[s.GoodId].Price, cost = EconomyStep.InputCostPerUnit(s, r, r, c);
        double paid = s.GoodId == Catalog.AdminId ? price * Fiscal.AdminDistanceMul(w, r) : price;
        double e = OutputPerHead(r, s, c) * EconomyStep.ProfitFactor(s, price, EconomyStep.MineralSelfCost(s, r, c, w) + cost, c) * s.LastInputFill * (paid - cost);
        return e > 0 ? e : 0.0;
    }

    /// <summary>(2189) x＝その層の 1 人あたりの稼ぎ y÷点 P（P＝出し手の 1 人あたりの稼ぎ×PromotionPremium）。入り（x＞1）と中流の出（x＜1）が同じ x を読む。
    /// P が 0 なら行き先がより良いと言えない＝出は 0：y も 0 なら 1（どちらへも動かない）・y が正なら大きな値。</summary>
    private static double AttractRatio(double own, double fromIncome, Coefficients c)
    {
        double point = fromIncome * c.PromotionPremium;
        if (own <= Eps && point <= Eps) return 1.0;
        return own / Math.Max(Eps, point);
    }

    /// <summary>商人の行き来（四半期の人数・正＝工場労働者から入る・負＝出る）。商人と工場労働者の人数の割りを、稼ぎの割りへ寄せる。
    /// 行き先の人数＝(M＋N)×E÷(E＋P×N)：M・N＝商人と工場労働者の人数・E＝商人の先月の手取りの総額 <paramref name="earned"/>（<see cref="MerchantEarned"/>・赤字の月は 0）・P＝出の点 <paramref name="point"/>（<see cref="AttractRatio"/> と同じ＝工場労働者の 1 人の稼ぎ×PromotionPremium）。止まる所は商人 1 人の手取り＝P。
    /// 入りだけ元手の効き a(M＋N)÷(a(M＋N)＋D) を掛ける：a＝工場労働者 1 人の純資産（受け取った給料込み）・D＝荷の借りの残り＝店に着く人が立て替える額。借りが無ければ 1。
    /// 商人が 0 人でも、入れば受ける流通の取り分（E）が在れば入る（荷の借りは州の人が負っている＝D は 0）。工場労働者が 0 人の州では動かない。
    /// 〔例外 ② A101〕率は中流の出の 3% を入りにも使う。</summary>
    internal static double MerchantFlow(Pop merchant, Pop worker, double earned, double point, double rate)
    {
        double e = earned > 0 ? earned : 0.0;
        double settled = point * worker.Size, both = merchant.Size + worker.Size;
        if (!(e + settled > 0)) return 0.0;
        double gap = TowardShare(merchant.Size, both, e, settled, rate);
        return gap > 0 ? gap * ShareOf(Math.Max(0, AssetPerCap(worker)) * both, merchant.Debt.Value) : gap;
    }

    /// <summary>商人の先月の手取りの総額。商人が居ない州の口座は 0（州の人の居る層が受ける＝<see cref="EmptyPopEstate.PassIncome"/>）なので、入れば受ける流通の取り分を売り買いから数える。</summary>
    private static double MerchantEarned(Region r, Pop merchant, Coefficients c)
        => EmptyPopEstate.Lives(merchant) ? SettledEarned(merchant) : EconomyStep.VacantMerchantEarned(r, c);

    /// <summary>工場労働者との人数の割りを、稼ぎの割りへ寄せる四半期の人数＝率×(2 つの層の人数 <paramref name="both"/>×<paramref name="earned"/>÷(<paramref name="earned"/>＋<paramref name="settled"/>)−今の人数 <paramref name="heads"/>)。商人と職人の入りが読む 1 本。
    /// settled＝出の点×工場労働者の人数（earned と同じ単位なら何でもよい）。</summary>
    private static double TowardShare(double heads, double both, double earned, double settled, double rate) => rate * (both * ShareOf(earned, settled) - heads);

    /// <summary>自分の分÷(相手の分＋自分の分)。相手が 0 以下なら 1（無限÷無限を作らない）。</summary>
    private static double ShareOf(double own, double rest) => rest > 0 ? own / (rest + own) : 1.0;

    /// <summary>層の 1 人あたりの先月の稼ぎ（赤字は 0）。</summary>
    private static double EarnedPerHead(Pop t) => Math.Max(0, SettledEarned(t)) / Math.Max(Eps, t.Size);

    /// <summary>国の職人 1 人の先月の稼ぎ（州の職人の人数で重み）。国に職人が 1 人もいなければ null（0 と読むと、職人のいない国に職人が二度と生まれない）。</summary>
    private static double? ArtisanMeanEarned(World w)
    {
        double earned = 0, heads = 0;
        foreach (var r in w.Regions)
        {
            if (r.ArtisanPopIndex < 0 || !(r.Pops[r.ArtisanPopIndex].Size > Eps)) continue;
            var a = r.Pops[r.ArtisanPopIndex];
            earned += Math.Max(0, SettledEarned(a)); heads += a.Size;
        }
        return heads > 0 ? earned / heads : null;
    }

    /// <summary>工場労働者から職人への入り（四半期の人数）＝<see cref="JobEntry"/> を、席＝今の人数＝職人の人数＋1 人（0 人の州も 1 人目から開く）で読む＝率×F×N(x−1)÷(F＋xN)。
    /// 職人が少なければ率×N(x−1)＝中流の出（率×(1−x)×人数）の裏返し、x がどれだけ大きくても率×F まで。商人の入り（<see cref="MerchantFlow"/>・荷の借りが無い時）と同じ値。
    /// 〔例外 ② A101〕率は中流の出の 3% を入りにも使う（入りと出の率が違うと、稼ぎの月ごとの揺れだけで人数が片方へ寄る）。</summary>
    internal static double ArtisanEntry(double workers, double artisans, double x, double rate)
    {
        double hands = Hands(workers, x), heads = artisans + OnePerson;
        return JobEntry(hands, hands, heads, heads, x, rate);
    }

    /// <summary>手を挙げる人＝F×(1−1÷x)：条件を満たす出し手 F のうち、移って得になる分（稼ぎが点の 1.05 倍なら 5%・2 倍なら半分）。x が 1 以下（NaN も）は 0。</summary>
    internal static double Hands(double able, double x) => able > Eps ? able * Willing(x) : 0.0;

    /// <summary>移って得になる人の割合＝1−1÷x。x が 1 以下（NaN も）は 0。</summary>
    private static double Willing(double x) => x > 1.0 ? 1.0 - 1.0 / x : 0.0;

    /// <summary>職の空き V＝x×席−今の人数＝席の注文で、点の稼ぎで養える人数の残り。</summary>
    private static double JobRoom(double heads, double seats, double x) => x * seats - heads;

    /// <summary>職への入りの 1 本の式（1 刻みの人数）＝率×A×V÷(ΣA＋V)。A＝この出し手の手を挙げる人 <paramref name="hands"/>・ΣA＝全ての出し手の和 <paramref name="allHands"/>・
    /// V＝<see cref="JobRoom"/>。少ない方に近い数が、差の率だけ移る。x が 1 をまたぐ所でつながり、出し手が増えて入りの和が減る事は無い（席を、手を挙げる人の比で分ける）。
    /// 席が 0 なら 0＝注文の無い職は開かない。</summary>
    internal static double JobEntry(double hands, double allHands, double heads, double seats, double x, double rate)
    {
        double room = JobRoom(heads, seats, x);
        return hands > 0 && room > 0 ? rate * hands / (1.0 + allHands / room) : 0.0;   // 否定形＝NaN は 0。x が限りなく大きい時は率×A
    }

    /// <summary>(2237) 層の純資産＝貯蓄−債務。社会移動の時点の商人の貯蓄には、次の清算の頭で返す荷の代金が乗っている。1 人の資産・州の平均・昇りの相手は全てこれを読む。</summary>
    private static double NetAsset(Pop p) => (p.Savings - p.Debt).Value;

    /// <summary>職の選び（入りと出の x・転職の比べ）が読む稼ぎ＝国際市場の清算まで済んだ先月の手取り。社会移動は四半期の末の清算より前に走る＝今月の欄には荷の売り上げが丸ごと入り、
    /// 清算の中で入る輸出の代金・口銭・運賃はまだ入っていない。先月の欄は返した荷の代金が引かれ、清算の受け取りも入った 1 か月分（税と主食の読み手と同じ欄）。</summary>
    private static double SettledEarned(Pop p) => p.LastEarnedPerMonth.Value;

    /// <summary>層の今月の手取り＝稼ぎ−この後の清算の頭で返す荷の代金（<see cref="Pop.BillBack"/>）。上の層の貧しさの物差し（今月と先月の高い方）だけが読む。</summary>
    private static double NetEarned(Pop p, double nextFood) => p.EarnedPerMonth.Value - p.BillBack(nextFood);

    private static double AssetPerCap(Pop p) => NetAsset(p) / Math.Max(Eps, p.Size);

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
        return rate * size * ShareOf(assetPerCap * (capitalistSize + size), capitalistWorth);
    }

    private static double FallAnchor(Pop p, double avgAsset, double nextFood, Coefficients c)
    {
        double f = c.FallAnchorReform;
        if (f <= 0) return avgAsset;
        double annualPerCap = Calendar.PerMonthToPerYear(Math.Max(0, Math.Max(NetEarned(p, nextFood), p.LastEarnedPerMonth.Value))) / Math.Max(Eps, p.Size);
        return (1.0 - f) * avgAsset + f * annualPerCap;
    }

    /// <summary>(1800) c238fc 転落の深さ＝(線−1 人あたりの持ち金)÷線（0〜1）。落ちる人数＝通常の率×深さ×人数で、線の所で 0 から連続に始まる
    /// （床 0.7 と破産の閾値での率の跳びは消した＝設計 skeleton_1209 乙）。借金の破綻（shock・休眠の道）は深さ 1。</summary>
    private static double FallDepth(double pc, double threshold)
        => threshold > Eps ? PoliticalQuantities.Clamp01((threshold - pc) / threshold) : 1.0;

    private static double GenderAccess(World w, Region r, int targetIdx, Coefficients c)
    {
        if (targetIdx != r.MeritToIndex && targetIdx != r.BureaucratPopIndex && targetIdx != r.DoctorPopIndex) return 1.0;
        double access = (int)w.WomenRights / (double)(int)WomenRightsLaw.Suffrage * w.WomenWageRetention;
        return 1.0 - (1.0 - access);
    }

    /// <param name="readersOnly">移るのは字の読める人だけ（出し手の読める人がその数だけ減る＝州の読める人の和は同じ）。</param>
    /// <param name="least">これ以下の人数は移さない。学費を払った人は下限を Pop.Blend の下限まで下げる＝払ったのに移らない人を作らない。</param>
    private static void Move(Pop fromPop, Pop toPop, double flow, Coefficients c, bool readersOnly = false, double genderAccess = 1.0, double least = Eps)
    {
        if (flow <= least || fromPop.Size <= Eps || ReferenceEquals(fromPop, toPop)) return;
        flow = Math.Min(flow, fromPop.Size);
        bool select = fromPop.Size - flow > Eps;
        double moveLit = readersOnly && select ? 1.0 : double.NaN;
        double femAccess = genderAccess < 1.0 && select ? genderAccess : double.NaN;
        bool ins = Instruments.On;   // 移りの前後の Size の差を計器が取る
        if (ins) Instruments.ClsMoveBegin(fromPop, toPop);
        Pop.Blend(fromPop, toPop, flow, femaleAccess: femAccess, literacy: moveLit);
        if (ins) Instruments.ClsMoveEnd(fromPop, toPop);
    }
}

/// <summary>州の、専門職の入りの作業欄（その月の中だけ）。出し手×職の人数と、学費を買えた割合。</summary>
internal sealed class ProfessionDesk
{
    /// <summary>出し手の数（工場労働者・職人・商人）。</summary>
    internal const int Sources = 3;
    private const int Jobs = 4;
    /// <summary>職ごとの、工場労働者から見た稼ぎの比 x（1＝動かない）と席（先月の頭数＋足りなかった量で養える人数）。技師・教師・官僚・医者の順。四半期末の出と横の移りが読む。</summary>
    internal readonly double[] X = new double[Jobs], Seats = new double[Jobs];
    /// <summary>今月入ろうとする人数（出し手×職・千人）。</summary>
    internal readonly double[] Plan = new double[Sources * Jobs];
    /// <summary>出し手ごとの、月の頭の大人（15 歳以上）の割合と、学費を買えた割合。</summary>
    internal readonly double[] Adults = new double[Sources], Bought = new double[Sources];
    private World? _of;

    internal void Reset(World w)
    {
        _of = w; Array.Fill(X, 1.0); Array.Clear(Seats); Array.Clear(Plan); Array.Clear(Adults); Array.Clear(Bought);
    }

    internal void Close() => _of = null;

    /// <summary>この国の、この月の値が入っているか。月の途中で持ち主が替わった州の欄は読まない。</summary>
    internal bool IsOpenFor(World w) => ReferenceEquals(_of, w);

    /// <summary>月の終わりに移す人数＝入ろうとする人数×学費を買えた割合（学費の要らない道は全員）。</summary>
    internal double Heads(int s, int k) => Plan[s * Jobs + k] * (Meritocracy.PaysTuition(s, k) ? Bought[s] : 1.0);

    /// <summary>学びの量（教育の単位）＝学費の要る人数×大人の割合×大人 1 人の量。子は連れて動くだけで学ばない。</summary>
    internal double Study(int s, Coefficients c)
    {
        double n = 0;
        for (int k = 0; k < Jobs; k++) if (Meritocracy.PaysTuition(s, k)) n += Plan[s * Jobs + k];
        return n * Adults[s] * c.EduPerChild * c.LearnedJobStudyMonths;
    }
}
