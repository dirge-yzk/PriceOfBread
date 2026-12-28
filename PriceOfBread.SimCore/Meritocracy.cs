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
        Span<double> open = stackalloc double[ProJobs], enter = stackalloc double[ProJobs];   // 専門職の空いている席（ProSlot の順・入った人の分だけ減る）と、工場労働者からの入り（targets の順）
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
            // (2189) x は人を動かす前に 1 度だけ数える：Pop.Blend は EarnedPerMonth を運ばない＝動かした後に数えると入った人で薄まり、入れた人を同じ四半期に出してしまう
            for (int i = 0; i <= tn; i++)
            {
                int idx = i < tn ? targets[i] : r.ArtisanPopIndex;
                xs[i] = idx < 0 ? 1.0 : AttractRatio(r.Pops[idx].Size >= OnePerson ? EarnedPerHead(r.Pops[idx]) : i < tn ? VacantJobEarned(r, w, idx) : artisanMean ?? EconomyStep.VacantArtisanEarned(r, w), fromIncome, c);   // 専門職が 1 人もいない州は、その州で 1 人が受ける見込みで比べる。職人が 1 人もいない州は、国の職人の平均の稼ぎで、国にも 1 人もいなければ、その州で工房を開いた時の見込みで比べる
            }
            open.Clear();
            for (int i = 0; i < tn; i++) open[ProSlot(r, targets[i])] = OpenSeats(r, targets[i], c);   // 空いている席も、人を動かす前に 1 度だけ
            double servantShort = ServantShort(r, out double servantMin);   // 人を動かす前に 1 度だけ
            Pop? merchant = r.MerchantPop;
            double merchFlow = merchant is null ? 0 : MerchantFlow(merchant, from, MerchantEarned(r, merchant, c), fromIncome * c.PromotionPremium, midRate);   // 商人の行き来も、人を動かす前に 1 度だけ数える
            if (ins)
            {
                Instruments.MidBegin(r, c); Instruments.LearnStep(w, r);
                for (int i = 0; i < tn; i++)
                {
                    double vacant = 0; int k = LnSlot(r, targets[i]);
                    foreach (var s in r.Producers)
                    {
                        if (s.LaborPopIndex != targets[i] || s.Bankrupt || Catalog.Goods[s.GoodId].Tier != GoodTier.Service) continue;
                        double each = s.Productivity * Discovery.Gate(r, s) * (r.CivilWarActive ? 1.0 - c.CivilWarEconomyDisruption : 1.0), lack = r.Markets[s.GoodId].LastShortage;
                        if (each > 0 && lack > 0) vacant = lack / each;
                        break;
                    }
                    Instruments.LearnX(w, r, 0, k, xs[i]); Instruments.LearnSeat(w, r, k, xs[i], r.Pops[targets[i]].Size + vacant);
                }
            }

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

            // 専門職の入り（台帳 A155）：条件は読み書きだけ＝出し手は字の読める工場労働者。入る人数は稼ぎの比 x が 1 を超える分だけで、席の数（今の人数＋空いている席）は大きさを決める＝x が 1 に近ければ、席が空いていても入りは 0 に近い。4 職の分を、人を動かす前に数えてから移す
            double readers = from.Size * from.Literacy;
            for (int i = 0; i < tn; i++) enter[i] = JobEntry(readers, r.Pops[targets[i]].Size + open[ProSlot(r, targets[i])], xs[i], midRate);
            for (int i = 0; i < tn; i++)
            {
                if (!(enter[i] > Eps)) continue;
                if (ins) Instruments.ClsRoute(Instruments.ClsRtPromo);   // (1496) clsflow_s
                double learn0 = r.Pops[targets[i]].Size; Move(from, r.Pops[targets[i]], enter[i], c, readersOnly: true, genderAccess: GenderAccess(w, r, targets[i], c)); if (ins) Instruments.LearnEnter(w, r, 0, LnSlot(r, targets[i]), r.Pops[targets[i]].Size - learn0, 0);
                TakeSeat(open, r, targets[i], enter[i]);
            }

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

    private static int LnSlot(Region r, int idx) => idx == r.MeritToIndex ? 0 : idx == r.TeacherPopIndex ? 1 : idx == r.BureaucratPopIndex ? 2 : 3;   // 計器 learn_s の職の番号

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
                    if (i == r.InvestorPopIndex || i == r.MerchantPopIndex || i == r.CriminalPopIndex) continue;
                    if (ClassOf(r, i) != cls) continue;
                    double inc = JobIncome(t, src);
                    if (inc > bestInc) { bestInc = inc; best = i; }
                }
                if (ins) Instruments.ClsStage(Instruments.ClsStForced, cls);
                if (best >= 0) { Move(src, r.Pops[best], remaining, c, genderAccess: GenderAccess(w, r, best, c)); TakeSeat(open, r, best, remaining); remaining = 0; }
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

    private static double FillJobs(Region r, World w, Pop src, int jobClass, double amount, double minIncome,
                                   Span<double> open, ref double soldierVac, Coefficients c)
    {
        double canRead = PoliticalQuantities.Clamp01(src.Literacy);   // 移る前の割合：専門職へは字の読める人だけが行く（工場労働者からの入りと同じ条件）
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

    /// <summary>工場労働者から職人への入り（四半期の人数）。中流の出（率×(1−x)×人数）の裏返し＝今の稼ぎの総額が点の稼ぎで養える人数 x×N へ、出と同じ率で寄る。
    /// N＝職人の人数＋1 人（0 人の州も 1 人目から開く）・F＝<paramref name="workers"/>。入り＝率×F×N(x−1)÷(F＋xN)：職人が少なければ率×N(x−1)、x がどれだけ大きくても率×F まで（工場労働者の側の人数で決まる）。商人の入り（<see cref="MerchantFlow"/>・荷の借りが無い時）と同じ 1 本の式。
    /// 〔例外 ② A101〕率は中流の出の 3% を入りにも使う（入りと出の率が違うと、稼ぎの月ごとの揺れだけで人数が片方へ寄る）。</summary>
    internal static double ArtisanEntry(double workers, double artisans, double x, double rate) => JobEntry(workers, artisans + OnePerson, x, rate);

    /// <summary>工場労働者から職への入りの 1 本の式（四半期の人数）＝率×F×N(x−1)÷(F＋xN)。F＝条件を満たす工場労働者 <paramref name="able"/>（職人＝全員・専門職＝字の読める人）・
    /// N＝<paramref name="places"/>（職人＝人数＋1 人・専門職＝席＝今の人数＋空いている席 <see cref="OpenSeats"/>）。席が 0 なら 0＝注文の無い職は開かない。</summary>
    internal static double JobEntry(double able, double places, double x, double rate)
        => x > 1.0 && able > Eps && places > 0 ? TowardShare(places, places + able, x * places, able, rate) : 0.0;   // 点で割った単位（稼ぎ x×N・点×F）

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
    private static void Move(Pop fromPop, Pop toPop, double flow, Coefficients c, bool readersOnly = false, double genderAccess = 1.0)
    {
        if (flow <= Eps || fromPop.Size <= Eps || ReferenceEquals(fromPop, toPop)) return;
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
