namespace PriceOfBread.SimCore;

public static class Military
{
    public static void StepSkill(World w, Coefficients c, bool atWar)
    {
        bool fighting = atWar || w.InCivilWar;
        double train = w.MilitaryTrainingFill * w.FiscalFundingRatio.Value;   // 払われた訓練＝請求の充足×国庫の支払い率。読むのは四半期の締めの月の 1 か月分（同じ月の月初の決算・ほかの 2 か月の不払いは見ない）
        w.ArmySkill = NextSkill(w.ArmySkill, train, fighting, c);
    }

    internal static void DiluteSkill(World w, double before, double after)
    {
        if (!(after > before) || !(before >= 0)) return;
        double keep = before / after;
        w.ArmySkill *= keep;
    }
    private static double NextSkill(double skill, double upkeep, bool fighting, Coefficients c)
    {
        double v = skill;
        double over = upkeep - c.SkillUpkeepThreshold;
        if (over > 0) v = PoliticalQuantities.Toward(v, 1.0, c.SkillGainRate * over);
        else v -= c.SkillDecayPerQuarter * v * Math.Min(1.0, -over / Math.Max(1e-9, c.SkillUpkeepThreshold));
        if (fighting) v = PoliticalQuantities.Toward(v, 1.0, c.SkillWarGain);
        return PoliticalQuantities.Clamp01(v);
    }

    public static double SkillCombatMultiplier(double skill, Coefficients c) => 1.0 + c.SkillCombatMax * PoliticalQuantities.Clamp01(skill);

    public static double EnvelopeOf(World w, Coefficients c) => EnvelopeAt(w, c, w.MilitarySpending);

    internal static double EnvelopeAt(World w, Coefficients c, Share level) => EnvelopeAt(w, c, level.Value);

    public static double EnvelopeAt(World w, Coefficients c, double level)
    {
        double e = level * c.MilitaryEnvelopeShare.Value * Math.Max(0, w.SpendableRevenue());
        double war = WarStageShare(w, level);
        if (war > 0 && Fiscal.BorrowGateOpen(w, c)) e += war * Fiscal.BorrowTicket(w.NominalGdpPerMonth.Value, c);
        return e > 0 ? e : 0;
    }

    internal static double WarStageShare(World w, double level)
    {
        if (!Government.WarStageOpen(w)) return 0;
        double target = Government.MilitaryTotalTarget(w, w.Policy);
        if (!(level <= target)) level = target;
        double s = (level - (Government.MilitaryLawStages - 1) / (double)Government.MilitaryLawStages) * Government.MilitaryLawStages;
        return s > 0 ? (s < 1 ? s : 1.0) : 0;
    }

    public static double EstablishmentOf(World w, Coefficients c, out double natManpower) => EstablishmentOf(w, c, out natManpower, null, out _);

    /// <summary>(1575) S10-050 <paramref name="manByRegion"/>＝州ごとの兵役の母数（w.Regions の並び・ここで 1 回数えて書く・null＝書かない）。<paramref name="level"/>＝軍事費の段（null＝今の段）。</summary>
    internal static double EstablishmentOf(World w, Coefficients c, out double natManpower, double[]? manByRegion, out double econLimit, double[]? poolMemo = null, bool[]? poolHave = null, Share? level = null)
    {
        natManpower = 0;
        double payMen = 0;   // Σ 州の兵役の母数×その州の兵 1 人の給与
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            double m = RegionManpower(r, c);
            if (manByRegion is not null) manByRegion[ri] = m;
            if (!(m > 0)) continue;
            natManpower += m;
            RecruitPool(r, c, out double bill, out double adults, out double heads); SoldierFood(r, c, w, heads, out double food, out double bought);   // 請求と同じ読み口（代金の分と食の分）
            if (poolMemo is not null && poolHave is not null) { int at = PoolMemoWidth * ri; poolMemo[at] = bill; poolMemo[at + 1] = adults; poolMemo[at + 2] = heads; poolMemo[at + 3] = food; poolMemo[at + 4] = bought; poolHave[ri] = true; }   // (1834) c248wp2 Meritocracy.Step の頭で SeatPayRate と共有（呼び手の局所の配列）
            RecruitWagesOf(bill, adults, heads, food, bought, out double regular, out double kept, out _);
            payMen += m * (keep ? kept : regular);
        }
        double manLimit = c.MaxSoldierFraction.Value * natManpower;
        double wage = natManpower > 1e-9 ? payMen / natManpower : 0;   // 定員は州へ兵役の母数の比で配る＝定員×この費用が、州ごとの請求の和になる
        double equip = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
            if (c.MilitaryGoods[b] < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[c.MilitaryGoods[b]];
        double perSoldier = wage + equip * w.CostPriceLevel;
        econLimit = perSoldier > 1e-9 ? EnvelopeAt(w, c, level ?? w.MilitarySpending) / perSoldier : 0;   // (1658) c197rc out＝戦時の徴募の目標の器（WarSeat）
        double seats = Math.Min(econLimit, manLimit);
        return seats > 0 ? seats : 0;
    }

    internal static double RegionManpower(Region r, Coefficients c)
    {
        double m = 0; bool sld = false;
        foreach (var p in r.Pops)
        {
            if (p.IsSoldier) { sld = true; m += RecruitMen(p); }
            else if (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB) m += RecruitMen(p);
        }
        return sld ? m * Politics.RuleDelivery(r, c) : 0;
    }

    internal static double WorkingAdults(Pop p) => p.Size * p.AgeShare(16, 60);

    /// <summary>(1826) c246rw 兵の給与の単価の読み口（1 つ）：州の募集の 2 階級（兵でない SoldierRecruitClassA・B）の
    /// 人力の労働の賃金の和 <paramref name="bill"/>＝Σ（その POP を LaborPopIndex に持つ人力の労働の作り手〔労働力か農業労働力・<see cref="EconomyStep.IsHumanLaborSupply"/>・倒産でない〕の
    /// 売れた量〔産出×州の市場の LastSold÷LastProduced〕×州のその財の値段）と、同じ POP の働き盛りの和・頭数の和。
    /// 労働の量→値段→給与の順に読む＝所得の欄（港と運河の払い・地代・補助が混ざる）を読まない。LastProduced が 0 の市場の作り手は 0。
    /// お金は動かない＝単価の物差しとして読むだけ。</summary>
    internal static void RecruitPool(Region r, Coefficients c, out double bill, out double adults, out double heads)
    {
        bill = 0; adults = 0; heads = 0;
        foreach (var p in r.Pops)
            if (!p.IsSoldier && (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB)) { adults += WorkingAdults(p); heads += p.Size; }
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.LaborId && s.GoodId != Catalog.FarmLaborId) continue;
            if (s.Bankrupt || !EconomyStep.IsHumanLaborSupply(s) || (uint)s.LaborPopIndex >= (uint)r.Pops.Count || s.GoodId >= r.Markets.Length) continue;
            var lp = r.Pops[s.LaborPopIndex];
            if (lp.IsSoldier || (lp.ClassId != c.SoldierRecruitClassA && lp.ClassId != c.SoldierRecruitClassB)) continue;
            var m = r.Markets[s.GoodId];
            double sold = m.LastProduced > 1e-12 ? s.Output * (m.LastSold / m.LastProduced) : 0;
            if (sold > 0 && m.Price > 0) bill += sold * m.Price;   // 否定形でない比べ＝NaN は足さない側
        }
    }

    /// <summary>兵 1 人の 1 か月の食の費用 <paramref name="food"/>＝1 人の主食の必要×居る州の今の安い食の単価（<see cref="EconomyStep.CheapFoodUnit"/>）と、
    /// そのうち募集の 2 階級が賃金で買う分 <paramref name="bought"/>＝費用−先月に自分の畑で食べた量（頭数あたり）×同じ単価。</summary>
    internal static void SoldierFood(Region r, Coefficients c, World w, double heads, out double food, out double bought)
    {
        double unit = EconomyStep.CheapFoodUnit(r, c, w, out double need);
        food = need * unit;
        bought = food - (heads > 1e-9 && r.LastSubsistenceOutput > 0 ? r.LastSubsistenceOutput / heads * unit : 0);
    }

    /// <summary>州ごとの控え（<see cref="RecruitPool"/> の bill・adults・heads と <see cref="SoldierFood"/> の food・bought）の幅。</summary>
    internal const int PoolMemoWidth = 5;

    /// <summary>(1826) c246rw 州の兵 1 人の月の基本の給与の単価（<see cref="RecruitWages"/> の regular・keep なら徴兵の手当）。</summary>
    internal static double RecruitWage(Region r, Coefficients c, World w, bool keep = false)
    {
        RecruitWages(r, c, w, out double regular, out double kept, out _);
        return keep ? kept : regular;
    }

    /// <summary>州の兵 1 人の月の給与＝食の分（<see cref="SoldierFood"/>・居る州の今月の値段で 1 人の必要の全部）＋募集の 2 階級の賃金が食を買った後に残す分。
    /// <paramref name="regular"/>＝志願（賃金は働き盛り 1 人あたり）・<paramref name="keep"/>＝徴兵の手当（頭数あたり）・<paramref name="cash"/>＝代金÷働き盛り（幹部の給与の物差し・食は基本の給与が払う）。
    /// 賃金の中の食を引くのは、同じ食を 2 回払わないため。賃金で食を買い切れる州では〈賃金＋自給の分〉と同じ額になる。</summary>
    internal static void RecruitWages(Region r, Coefficients c, World w, out double regular, out double keep, out double cash)
    {
        RecruitPool(r, c, out double bill, out double adults, out double heads); SoldierFood(r, c, w, heads, out double food, out double bought);
        RecruitWagesOf(bill, adults, heads, food, bought, out regular, out keep, out cash);
    }

    /// <summary>(1834) c248wp2 <see cref="RecruitWages"/> の式（組み済みの和から）。</summary>
    internal static void RecruitWagesOf(double bill, double adults, double heads, double food, double bought, out double regular, out double keep, out double cash)
    {
        cash = adults > 1e-9 ? bill / adults : 0;
        regular = food + LeftAfterFood(cash, bought);
        keep = food + LeftAfterFood(heads > 1e-9 ? bill / heads : 0, bought);
    }

    /// <summary>州 <paramref name="ri"/> の単価＝組み済みの控えが在ればそこから、無ければ <see cref="RecruitWages"/>。</summary>
    internal static void RecruitWagesAt(World w, Coefficients c, int ri, double[]? memo, bool[]? have, out double regular, out double keep, out double cash)
    {
        int at = PoolMemoWidth * ri;
        if (memo is not null && have is not null && have[ri]) RecruitWagesOf(memo[at], memo[at + 1], memo[at + 2], memo[at + 3], memo[at + 4], out regular, out keep, out cash);
        else RecruitWages(w.Regions[ri], c, w, out regular, out keep, out cash);
    }

    /// <summary>志願制の州の基本の給与の倍＝max(1, 州の席÷兵)。州は〈席の数×1 人分〉の給与を出し、今いる兵で分ける＝空席の間だけ 1 人の給与が上がり、埋まれば 1 人分に戻る（総額＝max(席, 兵)×1 人分）。
    /// 兵が 1 人に満たない州は 1 人で割る（0 で割らない・最初の 1 人が受け取る額と同じ）。徴兵制は強制で席を埋める＝1。数でない値は 1。</summary>
    internal static double VolunteerPayMultiple(World w, double seat, double soldiers)
    {
        if (w.ConscriptionLaw >= ConscriptionLaw.Selective) return 1.0;
        double k = seat / Math.Max(soldiers, Meritocracy.OnePerson);
        return k > 1 ? k : 1.0;
    }

    /// <summary>賃金が食を買った後に残す分（買い切れない賃金は何も残さない）。</summary>
    private static double LeftAfterFood(double wage, double bought) => wage > bought ? wage - bought : 0;

    /// <summary>(2234) 給与の後に残る器のうち陸の側（残り×（1−海の割合））。本体の割り当てと軍事費の予測が同じ 1 本を呼ぶ。</summary>
    internal static double LandRoom(double room, double seaShare) => room * (1.0 - seaShare);

    /// <summary>(2234) 陸の割り当て＝陸の側を陸の必要額で切る。</summary>
    internal static double LandAllocation(double room, double seaShare, double need) => Math.Min(LandRoom(room, seaShare), need);

    /// <summary>(2234) 海の割り当て＝海の側（残り×海の割合）を海の必要額で切る。陸の余りは海へ回らない。</summary>
    internal static double NavalAllocation(double room, double seaShare, double need) => Math.Min(room * seaShare, need);

    /// <summary>(2234) 1 か月の軍事費の請求の予測（給与＋陸＋海＋幹部）。枠 <paramref name="envelope"/>→給与（満額と枠の小さい方）→残りを海の割合で陸と海に分けて別々に必要額で切る→余りから幹部の給与（満額×払う比まで）。
    /// 本体（Simulation の兵の給与の請求と装備の予算の割り当て）と同じ順・同じ関数。</summary>
    internal static double MonthlyClaimForecast(double envelope, double payFull, double seaShare, double landNeed, double navalNeed, double cadreNeed)
    {
        double pay = Math.Min(envelope, payFull);
        double room = Math.Max(0, envelope - pay);
        double land = LandAllocation(room, seaShare, landNeed);
        double sea = NavalAllocation(room, seaShare, navalNeed);
        double cadre = Math.Min(Math.Max(0, room - land - sea), cadreNeed);
        return pay + land + sea + cadre;
    }

    /// <summary>(2234) 目標の段 <paramref name="level"/> の軍事費の予測（月・世界の今の値から必要額を読む）。</summary>
    internal static double MonthlyClaimForecast(World w, Coefficients c, double level)
    {
        double seaShare = w.NavalSpendShare.Value;
        if (!(seaShare >= 0)) seaShare = 0; else if (seaShare > 1) seaShare = 1;   // 本体と同じ守り（否定形＝NaN は陸へ）
        var cap = w.Regions.Find(r => r.Id == 0);
        double landNeed = cap is null ? 0 : EconomyStep.MilitaryProcurementNeed(cap, c);
        var share = new double[w.Regions.Count]; var budShare = new double[w.Regions.Count];
        var at = new Share(level);
        double payFull = SoldierPay(w, c, at, out double cashFull);   // 志願制の席も艦に使える額も、比べる段の枠で数える
        EconomyStep.NavalPortSplit(w, c, share, budShare, out double navalNeed, payFull, at);
        return MonthlyClaimForecast(EnvelopeAt(w, c, at), payFull, seaShare, landNeed, navalNeed, cashFull * c.MilitaryCadrePayRatio);
    }

    internal static double SoldierPayFull(World w, Coefficients c, Share? level = null) => SoldierPay(w, c, level ?? w.MilitarySpending, out _);

    /// <summary>国の兵の基本の給与の月の請求（枠と支払い率を掛ける前）＝Σ州 兵×1 人分×<see cref="VolunteerPayMultiple"/>。月の決算・艦の予算・軍事費の予測が同じ 1 本を読む。
    /// <paramref name="level"/>＝席を数える軍事費の段・<paramref name="cashFull"/>＝代金の分の和（幹部の給与＝質の物差し）・<paramref name="basePay"/>・<paramref name="cashPay"/>＝州ごとの額（w.Regions の並び・null＝書かない）。</summary>
    internal static double SoldierPay(World w, Coefficients c, Share level, out double cashFull, double[]? basePay = null, double[]? cashPay = null)
    {
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        int n = w.Regions.Count;
        double pay = 0, seatsNat = 0, natMan = 0; cashFull = 0;
        double[]? man = null, memo = null; bool[]? have = null;
        if (!keep) seatsNat = EstablishmentOf(w, c, out natMan, man = new double[n], out _, memo = new double[PoolMemoWidth * n], have = new bool[n], level);   // 徴兵制は席を読まない
        for (int ri = 0; ri < n; ri++)
        {
            var r = w.Regions[ri];
            if (r.SoldierPopIndex < 0) continue;
            double size = r.Pops[r.SoldierPopIndex].Size;
            RecruitWagesAt(w, c, ri, memo, have, out double regular, out double kept, out double cash);
            double seat = man is not null && natMan > 1e-9 ? seatsNat * (man[ri] / natMan) : 0;
            double b = size * (keep ? kept : regular) * VolunteerPayMultiple(w, seat, size);
            if (basePay is not null) basePay[ri] = b;
            if (cashPay is not null) cashPay[ri] = size * cash;
            pay += b; cashFull += size * cash;
        }
        return pay;
    }

    /// <summary>(2165) 戦時の徴兵の割合（読むだけ）。(1676) c201cd 戦時の割合は深さ（戦線・敵の比・厭戦）も床も掛けない＝戦争の深さは総動員（0.22）と軍事費の段（器＝WarSeat の min）だけが持つ。Step と画面が同じ 1 本を読む。</summary>
    internal static double ConscriptFracOf(World w, Coefficients c, bool atWar)
    {
        double conscriptFrac = c.ConscriptionFraction.Value;
        if (atWar && w.Mobilized) conscriptFrac = Math.Max(conscriptFrac, c.MobilizationConscriptFrac.Value);
        return conscriptFrac;
    }

    public static void Step(World w, Coefficients c, bool atWar)
    {
        double conscriptFrac = ConscriptFracOf(w, c, atWar);
        var manR = new double[w.Regions.Count];   // (1575) S10-050 州ごとの兵役の母数を 1 回数え、配り直しと徴募が使う（配り直しで兵が動いた後も頭の値）
        double seatsNat = EstablishmentOf(w, c, out double natManpower, manR, out double econNat);
        bool lawConscripts = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double soldiersBefore = lawConscripts ? w.SoldierSizeK() : 0;
        // (1271) 徴募の前に、席を超える州の兵を空席の州へ（NaN は旧の形へ倒れる）
        MoveToVacantSeats(w, c, seatsNat, natManpower,
                atWar && lawConscripts ? conscriptFrac : double.NaN, manR, econNat);   // (1676) 法の倍率を掛けない（選抜と皆兵の差は年齢の端 DraftAgeHi）
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            if (!lawConscripts) continue;   // (1589) S10-051 徴兵の法が無い国は POP の走査へ入らない（走査は局所の値だけを作る）
            var r = w.Regions[ri];

            Pop? soldier = null, poolA = null, poolB = null;
            foreach (var p in r.Pops)
            {
                if (p.IsSoldier) soldier ??= p;
                else if (p.ClassId == c.SoldierRecruitClassA) poolA ??= p;
                else if (p.ClassId == c.SoldierRecruitClassB) poolB ??= p;
            }
            if (soldier == null) continue;

            double manpower = ri < manR.Length ? manR[ri] : RegionManpower(r, c);   // (1575) S10-050

            double seats = natManpower > 1e-9 ? seatsNat * (manpower / natManpower) : 0;
            double desired = seats, rate = c.SoldierMigrationRatePerMonth.Value;
            bool wartimeConscript = atWar;
            if (wartimeConscript) { desired = WarSeat(desired, conscriptFrac * manpower, natManpower > 1e-9 ? econNat * (manpower / natManpower) : 0); rate = c.ConscriptionRatePerMonth.Value; }   // (1658) c197rc 目標＝WarSeat
            double delta = rate * (desired - soldier.Size);
            if (!(delta > 0)) continue;
            DrawFromPool(soldier, poolA, poolB, delta, c, wartimeConscript, DraftAgeHi(w), w, r);
        }

        double sSize = w.SoldierSizeK();
        if (lawConscripts) DiluteSkill(w, soldiersBefore, sSize);
        double moraleFill = PowerShares.SoldierWelfare(w);
        double equipFillEff = w.Region.MilitaryEquipFill;
        w.MilitaryReadiness = PoliticalQuantities.Clamp01(moraleFill * equipFillEff);
    }

    /// <summary>(1271) 同じ国の中で、兵が席を超える州の〈超過×SoldierMigrationRatePerMonth〉を、席の空いた州へ空席の比で移す。
    /// 席＝下の徴募のループの目標と同じ式（平時＝国の定員×州の兵役の母数の比・徴兵の法がある国の戦時＝その値と warFrac×母数の大きい方）。
    /// 移す総量＝min(率×Σ超過, Σ空席)＝兵の総数は保存（移すだけ）。お金・年齢・思想は MoveCohort（Pop.Blend）のまま・熟練は国の値（ArmySkill）で動かない。
    /// 徴兵の法に依らない（駐屯の配置は徴募の法と別）・戦時も同じ式。移し元と移し先の組は州の順の北西隅の規則（組の数は州の数−1 以下）。</summary>
    internal static void MoveToVacantSeats(World w, Coefficients c, double seatsNat, double natManpower, double warFrac, double[]? manByRegion = null, double econNat = double.PositiveInfinity)
    {
        if (!(natManpower > 1e-9)) return;
        int n = w.Regions.Count;
        var pops = new Pop?[n]; var gap = new double[n];
        double over = 0, vacant = 0;
        for (int i = 0; i < n; i++)
        {
            var r = w.Regions[i];
            Pop? s = null;
            foreach (var p in r.Pops) if (p.IsSoldier) { s = p; break; }
            if (s is null) continue;
            double manpower = manByRegion is not null && i < manByRegion.Length ? manByRegion[i] : RegionManpower(r, c);   // (1575) S10-050 頭で数えた値
            double seat = seatsNat * (manpower / natManpower);
            if (warFrac > 0) seat = WarSeat(seat, warFrac * manpower, econNat * (manpower / natManpower));   // (1658) c197rc 徴募と同じ口
            double g = seat - s.Size;
            if (!double.IsFinite(g)) continue;
            pops[i] = s; gap[i] = g;
            if (g < 0) over -= g; else vacant += g;
        }
        double move = Math.Min(c.SoldierMigrationRatePerMonth.Value * over, vacant);
        if (!(move > 1e-12)) return;
        double outScale = move / over, inScale = move / vacant;
        bool insOn = Instruments.On;
        int j = -1; double need = 0;
        for (int i = 0; i < n; i++)
        {
            if (pops[i] is not { } src || !(gap[i] < 0)) continue;
            double give = -gap[i] * outScale;
            while (give > 1e-12)
            {
                if (!(need > 1e-12))
                {
                    do j++; while (j < n && !(pops[j] is not null && gap[j] > 0));
                    if (j >= n) return;
                    need = gap[j] * inScale;
                    continue;
                }
                double amt = Math.Min(give, need), s0 = src.Size;
                if (insOn) Instruments.ClsMilBegin(src, pops[j]);   // (1502) clsflow_s の soldierRedistK
                MoveCohort(src, pops[j], amt, c);
                if (insOn) Instruments.ClsMilEnd(w, src, pops[j]);
                if (insOn) Instruments.PopMove(Instruments.PopMoveKind.Garrison, w.Regions[i], w.Regions[j], s0 - src.Size);   // (1271) popclose_s の garrisonInK／OutK
                give -= amt; need -= amt;
            }
        }
    }

    private static void DrawFromPool(Pop soldier, Pop? a, Pop? b, double amount, Coefficients c, bool conscription, double draftHi, World w, Region r)
    {
        double sa = a?.Size ?? 0, sb = b?.Size ?? 0, pool = sa + sb;
        if (pool < 1e-9) return;
        amount = Math.Min(amount, pool * 0.5);
        double da = Math.Min(amount * (sa / pool), sa), db = Math.Min(amount * (sb / pool), sb);
        bool insOn = Instruments.On;
        if (insOn) Instruments.ClsMilBegin(a, soldier);   // (1502) clsflow_s の draftInK／OutK
        MoveCohort(a, soldier, da, c, draftHi);
        if (insOn) { Instruments.ClsMilEnd(w, a, soldier); Instruments.ClsMilBegin(b, soldier); }
        MoveCohort(b, soldier, db, c, draftHi);
        if (insOn) Instruments.ClsMilEnd(w, b, soldier);
        if (insOn) Instruments.SoldierVacDraw(w, r, conscription, da + db, 0.0);   // (1984) 徴兵の闘争度の足しを消した（喪失の項＝Politics.MilitancyTargetTerms の徴兵の水準へ）＝計器の列は 0
    }



    public static void MoveCohort(Pop? from, Pop? to, double amount, Coefficients c, double draftHi = 40)
    {
        if (from == null || to == null || amount < 1e-12 || from.Size < 1e-12) return;
        amount = Math.Min(amount, from.Size);
        bool draft = to.IsSoldier && !from.IsSoldier;
        if (draft)
        {
            amount = Math.Min(amount, from.Size * from.AgeShare(20, draftHi, 0));
            if (amount < 1e-12) return;
        }
        Pop.Blend(from, to, amount, draft: draft, draftLo: 20, draftHi: draftHi);
    }

    internal static double DraftAgeHi(World w) => w.ConscriptionLaw == ConscriptionLaw.Universal ? 50 : 40;

    internal static double RecruitMen(Pop? p) => p is null ? 0 : p.Size * p.AgeShare(16, 60, 0);

    internal static readonly double WorkingMenStdShare = Pop.StdShare(16, 60, 0);

    internal static double PeaceCapShareOfPop(Coefficients c) => c.MaxSoldierFraction.Value * WorkingMenStdShare;

    /// <summary>(1658) c197rc 戦時の徴募の州の目標（Step の徴募のループと MoveToVacantSeats の州の席が読む 1 本）。max(席, min(器, 割合の項))＝割合×法の倍率×母数を、
    /// 器（EnvelopeOf÷1 人の費用＝EstablishmentOf の経済の側・州の母数の比で按分）で押さえる＝給与と装備を払える数まで。
    /// 比べは〈器＜割合の項〉の形＝器が NaN か +∞（試験が器を渡さない呼び）なら割合の項へ倒れる。事前登録 measurements/m1658_20261206_prereg_rc.txt [4]。</summary>
    internal static double WarSeat(double seat, double warMan, double econ)
    {
        return Math.Max(seat, econ < warMan ? econ : warMan);
    }

    /// <summary>(1658) c197rc 4 引数の内部の口（器を受け取らない呼び手＝試験）。本体は 5 引数（器 econLimit を out で返す）。</summary>
    internal static double EstablishmentOf(World w, Coefficients c, out double natManpower, double[]? manByRegion) => EstablishmentOf(w, c, out natManpower, manByRegion, out _);

    /// <summary>(1674) T19 読むだけ：戦時の徴募の目標の器（経済の側の定員 econLimit）。状態は変えない＝EstablishmentOf の out を返すだけ。</summary>
    public static double EconLimitOf(World w, Coefficients c) { EstablishmentOf(w, c, out _, null, out double econLimit); return econLimit; }

    /// <summary>(2280) c354pm 読むだけ：州ごとの徴募の目標（Step の徴募のループと同じ式）の国の和。平時＝国の定員×州の兵役の母数の比（志願制の国でも席の数は出す）・
    /// <paramref name="wartime"/> なら WarSeat(席, <paramref name="warFrac"/>×母数, 器×母数の比)＝割合×母数を器で押さえ、席を下回らない。法の倍率は掛けない（選抜と皆兵の差は年齢の端だけ）。
    /// 兵の層が無い州（RegionManpower が 0）は数えない（Step の soldier==null と同じ）。<paramref name="soldiersNow"/>＝数えた州の今の兵・<paramref name="manpowerTotal"/>＝数えた州の母数の和。
    /// 状態は変えない・Step の式と足す順は変えない。画面の兵の目標と総動員時の兵数が 1 本で読む。</summary>
    internal static double SeatsTotal(World w, Coefficients c, bool wartime, double warFrac, out double sustainNat, out double manpowerTotal, out double soldiersNow)
    {
        sustainNat = EstablishmentOf(w, c, out double natMan, null, out double econNat);
        double total = 0; manpowerTotal = 0; soldiersNow = 0;
        foreach (var rg in w.Regions)
        {
            double manpower = RegionManpower(rg, c);
            if (!(manpower > 0)) continue;
            double sld = 0; foreach (var p in rg.Pops) if (p.IsSoldier) sld += p.Size;
            soldiersNow += sld; manpowerTotal += manpower;
            double desired = natMan > 1e-9 ? sustainNat * (manpower / natMan) : 0;
            if (wartime) desired = WarSeat(desired, warFrac * manpower, natMan > 1e-9 ? econNat * (manpower / natMan) : 0);
            total += desired;
        }
        return total;
    }
}
