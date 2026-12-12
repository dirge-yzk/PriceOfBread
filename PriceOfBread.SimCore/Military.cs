namespace PriceOfBread.SimCore;

public static class Military
{
    public static void StepSkill(World w, Coefficients c, bool atWar)
    {
        bool fighting = atWar || w.InCivilWar;
        double train = w.MilitaryTrainingFill;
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

    public static double EnvelopeOf(World w, Coefficients c) => EnvelopeAt(w, c, w.MilitarySpending.Value);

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

    /// <summary>(1575) S10-050 <paramref name="manByRegion"/>＝州ごとの兵役の母数（w.Regions の並び・ここで 1 回数えて書く・null＝書かない）。</summary>
    internal static double EstablishmentOf(World w, Coefficients c, out double natManpower, double[]? manByRegion, out double econLimit, double[]? poolMemo = null, bool[]? poolHave = null)
    {
        natManpower = 0;
        double poolEarn = 0, poolSize = 0;
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            double m = RegionManpower(r, c);
            if (manByRegion is not null) manByRegion[ri] = m;
            if (!(m > 0)) continue;
            natManpower += m;
            RecruitPool(r, c, out double bill, out double adults, out double heads);   // (1826) c246rw 請求と同じ読み口（人力の労働の売れた量×州の値段）
            if (poolMemo is not null && poolHave is not null) { poolMemo[3 * ri] = bill; poolMemo[3 * ri + 1] = adults; poolMemo[3 * ri + 2] = heads; poolHave[ri] = true; }   // (1834) c248wp2 Meritocracy.Step の頭で SeatPayRate と共有（呼び手の局所の配列）
            poolEarn += bill; poolSize += keep ? heads : adults;
        }
        double manLimit = c.MaxSoldierFraction.Value * natManpower;
        double wage = poolSize > 1e-9 ? poolEarn / poolSize : 0;
        double equip = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
            if (c.MilitaryGoods[b] < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[c.MilitaryGoods[b]];
        double perSoldier = wage * c.SoldierPayMult + equip * w.CostPriceLevel;
        econLimit = perSoldier > 1e-9 ? EnvelopeOf(w, c) / perSoldier : 0;   // (1658) c197rc out＝戦時の徴募の目標の器（WarSeat）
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
    /// 労働の量→値段→給与の順に読む＝所得の欄（港と運河の払い・地代・補助が混ざる）を読まない。LastProduced が 0 の市場の作り手は 0。</summary>
    internal static void RecruitPool(Region r, Coefficients c, out double bill, out double adults, out double heads)
    {
        bill = 0; adults = 0; heads = 0;
        foreach (var p in r.Pops)
            if (!p.IsSoldier && (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB))
            { adults += WorkingAdults(p); heads += p.Size; }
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

    /// <summary>(1826) c246rw 州の兵 1 人の月の給与の単価（<see cref="RecruitPool"/> の賃金の和÷働き盛り・keep なら頭数）。</summary>
    internal static double RecruitWage(Region r, Coefficients c, bool keep = false)
    {
        RecruitWages(r, c, out double regular, out double kept);
        return keep ? kept : regular;
    }

    /// <summary>(1826) c246rw 規定の給与（働き盛り 1 人あたり）と徴兵の手当（頭数あたり）を 1 回の走査で。</summary>
    internal static void RecruitWages(Region r, Coefficients c, out double regular, out double keep)
    {
        RecruitPool(r, c, out double bill, out double adults, out double heads);
        regular = adults > 1e-9 ? bill / adults : 0;
        keep = heads > 1e-9 ? bill / heads : 0;
    }

    /// <summary>(1834) c248wp2 <see cref="RecruitWage"/> と同じ式を、組み済みの (bill, adults, heads) から（足す順・割る順は同じ）。</summary>
    internal static double RecruitWageOf(double bill, double adults, double heads, bool keep) => keep ? (heads > 1e-9 ? bill / heads : 0) : (adults > 1e-9 ? bill / adults : 0);

    internal static double SoldierPayFull(World w, Coefficients c)
    {
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double pay = 0;
        foreach (var r in w.Regions)
        {
            if (r.SoldierPopIndex < 0) continue;
            pay += r.Pops[r.SoldierPopIndex].Size * RecruitWage(r, c, keep: keep) * c.SoldierPayMult;
        }
        return pay;
    }

    public static void Step(World w, Coefficients c, bool atWar)
    {
        double conscriptFrac = c.ConscriptionFraction.Value;   // (1676) c201cd 戦時の割合は深さ（戦線・敵の比・厭戦）も床も掛けない＝戦争の深さは総動員（0.22）と軍事費の段（器＝WarSeat の min）だけが持つ
        if (atWar && w.Mobilized) conscriptFrac = Math.Max(conscriptFrac, c.MobilizationConscriptFrac.Value);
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

        NavalFuelStep(w, c);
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

    public static void NavalFuelStep(World w, Coefficients c)
    {
        if (!(c.NavalFuelPerGauge > 0)) return;
        var r = w.Region;
        double gauge = w.SelfPower?.FleetGauge ?? 0;
        double steamGate = Discovery.GoodGate(r, c.ShipTier2GoodId);
        double coalWant = c.NavalFuelPerGauge * gauge * PoliticalQuantities.Clamp01(w.NavyUpkeep.Value) * steamGate;
        double fill = 1.0;
        if (coalWant > 1e-9 && Catalog.CoalId < r.Markets.Length)
        {
            var (fuelG, want) = Colonial.ChooseFuelGood(r, c, coalWant);
            double got = Colonial.BuyUpkeepGood(w, r, fuelG, want, TreasuryCat.Navy);
            fill = want > 1e-9 ? got / want : 1.0;
            if (!(fill >= 0 && fill <= 1)) fill = 1.0;
        }
        double a = PoliticalQuantities.Clamp01(c.NavalFuelFillSmoothing);
        w.NavalFuelFillEma = (1.0 - a) * w.NavalFuelFillEma + a * fill;
        if (!(w.NavalFuelFillEma >= 0 && w.NavalFuelFillEma <= 1)) w.NavalFuelFillEma = 1.0;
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
        double insMa0 = insOn ? (a?.Militancy ?? 0) : 0, insMb0 = insOn ? (b?.Militancy ?? 0) : 0;   // (1206) 計器 soldiervac_s の強制の徴募の列（On の時だけ）
        if (conscription && c.ConscriptGrievanceRate > 0)
        {
            if (a is not null && sa > 1e-9 && da > 1e-12) a.Militancy = Math.Min(1, a.Militancy + c.ConscriptGrievanceRate * (da / sa));
            if (b is not null && sb > 1e-9 && db > 1e-12) b.Militancy = Math.Min(1, b.Militancy + c.ConscriptGrievanceRate * (db / sb));
        }
        if (insOn) Instruments.SoldierVacDraw(w, r, conscription, da + db, (a is null ? 0 : (a.Militancy - insMa0) * a.Size) + (b is null ? 0 : (b.Militancy - insMb0) * b.Size));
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
}
