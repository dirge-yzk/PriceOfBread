namespace PriceOfBread.SimCore;

public static class Government
{
    internal const double SliderStep = 0.05;
    internal const int TaxLawStages = 3;
    internal static double InheritanceRate(InheritanceLaw l) => l switch { InheritanceLaw.Low => 0.02, InheritanceLaw.Mid => 0.06, InheritanceLaw.High => 0.20, InheritanceLaw.All => 1.0, _ => 0.0 };
    internal const double IncomeTaxTop = 0.35;
    internal const double ProgressiveTaxTop = 0.8;
    internal const double PollTaxTop = 0.5;
    internal const double LandTaxTop = 0.4;
    internal const double EducationSpendingTop = 1.0;
    internal static double TaxLawTop(PolicyAxis a) => a switch
    {
        PolicyAxis.IncomeTax => IncomeTaxTop,
        PolicyAxis.ProgressiveTax => ProgressiveTaxTop,
        PolicyAxis.PollTax => PollTaxTop,
        PolicyAxis.LandTax => LandTaxTop,
        _ => EducationSpendingTop,
    };
    internal const int MilitaryLawStages = 4;
    internal const int MilitaryStageMin = 1;
    internal const int SocialSecurityMaxLevel = 3;

    internal static double CoercionTargetFromForce(double force, Coefficients c)
        => force / (1.0 + force / Math.Max(1e-9, c.CoercionMax));

    internal sealed record LevelLaw(PolicyAxis Axis, Func<World, int> Get, Action<World, int> Set, Func<World, NationPolicy, int> Target, int Top, int Stage = 0,
        Func<World, bool>? Open = null, Action<World, NationPolicy, int>? Enact = null, Func<World, bool>? FrontOpen = null);

    internal static readonly LevelLaw[] LevelLaws =
    [
        new(PolicyAxis.EducationLaw, w => (int)w.EducationLaw, (w, v) => w.EducationLaw = (EducationLaw)v, (w, p) => (int)p.EducationLaw, 3, Stage: 2),
        new(PolicyAxis.Suffrage, w => (int)w.Suffrage, (w, v) => w.Suffrage = (Suffrage)v, (w, p) => (int)p.Suffrage, 3, Stage: 2),
        new(PolicyAxis.WomenRights, w => (int)w.WomenRights, (w, v) => w.WomenRights = (WomenRightsLaw)v, (w, p) => (int)p.WomenRights, 3, Stage: 2),
        new(PolicyAxis.MonetaryStandard, w => (int)w.MonetaryLaw, (w, v) => w.MonetaryLaw = (MonetaryStandardLaw)v,
            (w, p) => Math.Clamp(p.MonetaryTarget, 0, 2), 2,
            Enact: (w, p, t) => w.MonetaryLaw = (MonetaryStandardLaw)StepLevel((int)w.MonetaryLaw, t, w, PolicyAxis.MonetaryStandard)),
        new(PolicyAxis.CapitalMobility, w => w.CapitalControlLaw ? 1 : 0, (w, v) => w.CapitalControlLaw = v == 1, (w, p) => p.CapitalControlTarget ? 1 : 0, 1),
        new(PolicyAxis.Censorship, w => (int)w.Censorship, (w, v) => w.Censorship = (CensorshipLaw)v, (w, p) => (int)p.Censorship, 2, Stage: 2),
        new(PolicyAxis.LaborUnion, w => (int)w.LaborUnion, (w, v) => w.LaborUnion = (LaborUnionLaw)v, (w, p) => (int)p.LaborUnion, 2, Stage: 2),
        new(PolicyAxis.ShorterHours, w => (int)w.WorkHours, (w, v) => w.WorkHours = (WorkHours)v, (w, p) => (int)p.WorkHours, 3, Stage: 2),
        new(PolicyAxis.ChildLabor, w => w.ChildLaborAllowed ? 1 : 0, (w, v) => w.ChildLaborAllowed = v == 1, (w, p) => p.ChildLaborAllowed ? 1 : 0, 1),
        new(PolicyAxis.CornLaws, w => (int)w.CornLaws, (w, v) => w.CornLaws = (ReformLevel)v, (w, p) => (int)p.CornLaws, 2, Stage: 2),
        new(PolicyAxis.LandReform, w => (int)w.LandReform, (w, v) => w.LandReform = (ReformLevel)v, (w, p) => (int)p.LandReform, 2, Stage: 2),
        new(PolicyAxis.SerfEmancipation, w => (int)w.SerfEmancipation, (w, v) => w.SerfEmancipation = (ReformLevel)v, (w, p) => (int)p.SerfEmancipation, 2, Stage: 2),
        new(PolicyAxis.SocialSecurity, w => (int)w.SocialSecurityLaw, (w, v) => w.SocialSecurityLaw = (SocialSecurityLaw)v,
            (w, p) => (int)SocialSecurityTargetLaw(p), SocialSecurityMaxLevel, Stage: 2,
            Enact: (w, p, t) =>
            {
                p.SocialSecurityLaw = (SocialSecurityLaw)t;
                w.SocialSecurityLaw = (SocialSecurityLaw)StepLevel((int)w.SocialSecurityLaw, t, w, PolicyAxis.SocialSecurity);
                w.SocialSecurity = (int)w.SocialSecurityLaw / (double)SocialSecurityMaxLevel;
                // (1919) 年金の写しは消した＝読み手は SocialSecurityLaw を直に読む（行数を保つ注）
            }),
        new(PolicyAxis.ConscriptionLaw, w => (int)w.ConscriptionLaw, (w, v) => w.ConscriptionLaw = (ConscriptionLaw)v, (w, p) => (int)p.ConscriptionLaw, 2, Stage: 2),
        new(PolicyAxis.SecretBallot, w => (int)w.SecretBallot, (w, v) => w.SecretBallot = (SecretBallotLaw)v, (w, p) => (int)p.SecretBallot, 1),
        new(PolicyAxis.Bureaucracy, w => (int)w.Bureaucracy, (w, v) => w.Bureaucracy = (BureaucracyLaw)v, (w, p) => (int)p.Bureaucracy, 2, Stage: 2),
        new(PolicyAxis.ImmigrationRestriction, w => (int)w.ImmigrationRestriction, (w, v) => w.ImmigrationRestriction = (ImmigrationLaw)v, (w, p) => (int)p.ImmigrationRestriction, 2, Stage: 2),
        new(PolicyAxis.StateReligion, w => (int)w.StateReligion, (w, v) => w.StateReligion = (StateReligionLaw)v, (w, p) => (int)p.StateReligion, 2, Stage: 2,
            Enact: (w, p, t) => w.StateReligion = w.Polity == Polity.ProletarianDictatorship
                ? StateReligionLaw.StateAtheism
                : (StateReligionLaw)StepLevel((int)w.StateReligion, t, w, PolicyAxis.StateReligion),
            FrontOpen: w => w.Polity != Polity.ProletarianDictatorship),
        new(PolicyAxis.Antitrust, w => (int)w.Antitrust, (w, v) => w.Antitrust = (AntitrustLaw)v, (w, p) => (int)p.Antitrust, 2, Stage: 2),
        new(PolicyAxis.MinimumWage, w => (int)w.MinimumWage, (w, v) => w.MinimumWage = (MinimumWageLaw)v, (w, p) => (int)p.MinimumWage, 3, Stage: 2),
        new(PolicyAxis.CivilianArms, w => w.CivilianArmsBan ? 1 : 0, (w, v) => w.CivilianArmsBan = v == 1, (w, p) => p.CivilianArmsBan ? 1 : 0, 1, Open: w => w.Coef.RebelArmsMarketEnabled > 0,
            Enact: (w, p, t) =>
            {
                int before = w.CivilianArmsBan ? 1 : 0;
                int after = StepLevel(before, t, w, PolicyAxis.CivilianArms);
                w.CivilianArmsBan = after == 1;
            }),
        new(PolicyAxis.Nationalization, w => w.NationalizeRailways ? 1 : 0, (w, v) => w.NationalizeRailways = v == 1, (w, p) => p.NationalizeRailways ? 1 : 0, 1),
        new(PolicyAxis.Nationalization, w => w.NationalizeMines ? 1 : 0, (w, v) => w.NationalizeMines = v == 1, (w, p) => p.NationalizeMines ? 1 : 0, 1),
        new(PolicyAxis.Nationalization, w => w.NationalizeMilitary ? 1 : 0, (w, v) => w.NationalizeMilitary = v == 1, (w, p) => p.NationalizeMilitary ? 1 : 0, 1),
        new(PolicyAxis.Nationalization, w => w.NationalizeOil ? 1 : 0, (w, v) => w.NationalizeOil = v == 1, (w, p) => p.NationalizeOil ? 1 : 0, 1),
        new(PolicyAxis.Nationalization, w => w.NationalizeElectricity ? 1 : 0, (w, v) => w.NationalizeElectricity = v == 1, (w, p) => p.NationalizeElectricity ? 1 : 0, 1),
        new(PolicyAxis.NationalizationAll, w => w.NationalizeAll ? 1 : 0, (w, v) => w.NationalizeAll = v == 1,
            (w, p) => p.NationalizeAll && (w.Polity == Polity.ProletarianDictatorship || w.NationalizeAll) ? 1 : 0, 1),
        new(PolicyAxis.ColonialSuffrage, w => (int)w.ColonialSuffrage, (w, v) => w.ColonialSuffrage = (ColonialSuffrageLaw)v, (w, p) => (int)p.ColonialSuffrage, 2, Stage: 2),
        new(PolicyAxis.MigrantNativeSuffrage, w => (int)w.MigrantNativeSuffrage, (w, v) => w.MigrantNativeSuffrage = (MigrantNativeSuffrageLaw)v, (w, p) => (int)p.MigrantNativeSuffrage, 1, Stage: 1),
        new(PolicyAxis.Inheritance, w => (int)w.Inheritance, (w, v) => w.Inheritance = (InheritanceLaw)v, (w, p) => (int)p.Inheritance, 4, Stage: 2),
    ];

    private static readonly Dictionary<PolicyAxis, LevelLaw> LevelLawByAxis = LevelLaws.GroupBy(l => l.Axis).ToDictionary(g => g.Key, g => g.First());

    internal sealed record RateLaw(PolicyAxis Axis, Func<World, double> Get, Action<World, double> Set, Func<NationPolicy, double> Target);

    internal static readonly RateLaw[] RateLaws =
    [
        new(PolicyAxis.IncomeTax, w => w.TaxRate.Value, (w, v) => w.TaxRate = new Share(v), p => p.IncomeTaxTarget),
        new(PolicyAxis.ProgressiveTax, w => w.ProgressiveTax, (w, v) => w.ProgressiveTax = v, p => p.ProgressiveTaxTarget),
        new(PolicyAxis.PollTax, w => w.PollTax, (w, v) => w.PollTax = v, p => p.PollTaxTarget),
        new(PolicyAxis.LandTax, w => w.LandTax, (w, v) => w.LandTax = v, p => p.LandTaxTarget),
        new(PolicyAxis.EducationSpending, w => w.EducationSpending, (w, v) => w.EducationSpending = v, p => p.EducationSpendingTarget),
    ];

    private static readonly Dictionary<PolicyAxis, RateLaw> RateLawByAxis = RateLaws.ToDictionary(l => l.Axis);

    internal static double LevelPosition(World w, PolicyAxis a)
        => RateLawByAxis.TryGetValue(a, out var rate) ? TaxStage(a, rate.Get(w)) / (double)TaxLawStages
         : LevelLawByAxis.TryGetValue(a, out var law) ? Math.Min(law.Get(w), law.Top) / (double)law.Top : 0.5;

    public static void Step(World w, Coefficients c)
    {
        var p = w.Policy;

        w.PoliticalPushBudget = 1.0;
        if (c.PoliticalBudgetGate > 0)
        {
            int fronts = CountOpenFronts(w, p);
            if (Instruments.On) Instruments.PushFronts(w, fronts);
            if (fronts > 1) w.PoliticalPushBudget = DetMath.Pow(1.0 / fronts, c.PoliticalBudgetGate);
        }

        w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w);

        double austGdp = w.FiscalEnabled && w.GovDebt.Value > 0 ? w.NominalGdpPerMonth.Value : 0;
        double austerity = austGdp > 1e-9
            ? PoliticalQuantities.Clamp01((Calendar.ToGdpYear(w.GovDebt, Calendar.PerMonthToPerYear(new MoneyPerMonth(austGdp))) - c.AusterityStartDebt) / c.AusterityRange) : 0;

        if (w.WarmupFrozen) { w.AusterityIntensity = austerity; return; }

        if (w.AtWarNow) { if (w.ConscriptionPreWar < 0) w.ConscriptionPreWar = (int)w.ConscriptionLaw; }
        else if (w.ConscriptionPreWar >= 0)
        {
            if ((int)w.ConscriptionLaw > w.ConscriptionPreWar) { w.ConscriptionLaw = (ConscriptionLaw)w.ConscriptionPreWar; p.ConscriptionLaw = w.ConscriptionLaw; }
            w.ConscriptionPreWar = -1;
        }

        int stepIdx = -1;
        if (Instruments.On) { Instruments.StockAtLevelHead(w); Instruments.LawstepHead(w); }
        foreach (var law in LevelLaws)
        {
            stepIdx++;
            if (Instruments.On) { Instruments.LevelBegin(w, stepIdx); Instruments.LawstepBegin(w, law); }
            if (law.Open != null && !law.Open(w)) continue;
            int target = law.Target(w, p);
            if (law.Enact != null) law.Enact(w, p, target);
            else law.Set(w, StepLevel(law.Get(w), target, w, law.Axis));
        }

        var prefShare = new PrefShare();   // (1575) S06-098 率の法の Move の列で PolicyPreferences.Build を 1 回（:401 の shared の形・Step をまたいで持ち越さない）
        foreach (var law in RateLaws) law.Set(w, Move(law.Get(w), Q4(law.Axis, law.Target(p)), c, w, law.Axis, share: prefShare));
        if (w.CoercionFollowsForce)
            p.CoercionTarget = CoercionTargetFromForce(w.SoldierSizeK() * w.MilitaryReadiness * c.CoercionPerSoldier, c);
        w.BaseCoercion      = Move(w.BaseCoercion,      p.CoercionTarget,          c, w, PolicyAxis.Coercion, c.CoercionMax, mandate: !w.CoercionFollowsForce, share: prefShare);
        double milArmyQ = Q5(p.ArmyUpkeepTarget), milNavyQ = Q5(p.NavyUpkeepTarget);
        double milRawTotal = milArmyQ + milNavyQ;
        double milTotalTarget = MilitaryTotalTarget(w, p);
        double milFrom = w.MilitarySpending.Value, milHigh = (MilitaryLawStages - 1) / (double)MilitaryLawStages;
        if (!WarStageOpen(w) && !(milFrom <= milHigh)) milFrom = milHigh;
        if (Instruments.On && !(milFrom == w.MilitarySpending.Value)) Instruments.MilitaryExpiry(w);
        double milTotal = Move(milFrom, milTotalTarget, c, w, PolicyAxis.Coercion, fullPush: WarStageOpen(w), share: prefShare);
        double navRawA = p.ArmyUpkeepTarget, navRawN = p.NavyUpkeepTarget;
        double navShareTarget = navRawA + navRawN > 1e-9 ? navRawN / (navRawA + navRawN) : w.NavalSpendShare.Value;
        w.SetMilitarySpending(new Share(milTotal), new Share(navShareTarget));
        if (MilitaryStage(milRawTotal) > MilitaryStage(milTotalTarget)) p.MilitarySpendingTarget = milTotalTarget;
        w.Tariff            = Move(w.Tariff,            TariffTargetFloored(p, w, c), c, w, PolicyAxis.Tariff, share: prefShare);
        double rateTarget = Q5(PoliticalQuantities.Clamp01(p.InterestRateTarget));
        if (w.OnGoldStandard && !w.CapitalControlLaw && w.GoldStandardLaw)
        {
            double coverage = w.SpecieCoverRatio();
            double coverTarget = c.GoldCoverMin.Value * c.GoldRejoinCoverMargin;
            double gap = coverTarget > 1e-9 ? (coverTarget - coverage) / coverTarget : 0;
            gap = Math.Clamp(gap, -1, 1);
            if (!(gap >= -1 && gap <= 1)) gap = 0;
            rateTarget = PoliticalQuantities.Clamp01(w.InterestRate + c.TrilemmaRateResponse * gap);
        }
        w.InterestRate = PoliticalQuantities.Toward(w.InterestRate, rateTarget, c.PolicyBaseSpeed);
        w.AdminSpending = PoliticalQuantities.Toward(w.AdminSpending, Q5(PoliticalQuantities.Clamp01(p.AdminSpendingTarget)), c.PolicyBaseSpeed);

        if (Instruments.On) { Instruments.StockAtStepEnd(w); Instruments.LawstepEnd(w); }
        w.AusterityIntensity = austerity;
    }

    private static double TariffTargetFloored(NationPolicy p, World w, Coefficients co) => PoliticalQuantities.ClampOr(Q5(p.TariffTarget), co.TariffFloor, 1, w.Tariff);

    internal static double Q5(double x) => Math.Round(x / SliderStep, MidpointRounding.AwayFromZero) * SliderStep;

    internal static int TaxStage(PolicyAxis a, double x) => Math.Clamp((int)Math.Round(Q5(x) / TaxLawTop(a) * TaxLawStages, MidpointRounding.AwayFromZero), 0, TaxLawStages);

    internal static double TaxValue(PolicyAxis a, double stage)
    {
        double s = !(stage >= 0.0) ? 0.0 : Math.Min(stage, (double)TaxLawStages);
        return s == TaxLawStages ? TaxLawTop(a) : s * TaxLawTop(a) / TaxLawStages;
    }

    internal static int MilitaryStage(double x) => Math.Clamp((int)Math.Round(x * MilitaryLawStages, MidpointRounding.AwayFromZero), MilitaryStageMin, MilitaryLawStages);

    internal static double Q4(PolicyAxis a, double x) => TaxValue(a, TaxStage(a, x));

    internal static bool WarStageOpen(World w) => w.AtWarNow && w.Mobilized;

    internal static double MilitaryTotalTarget(World w, NationPolicy p)
    {
        double raw = Q5(p.ArmyUpkeepTarget) + Q5(p.NavyUpkeepTarget);
        int stage = Math.Min(MilitaryStage(raw), WarStageOpen(w) ? MilitaryLawStages : MilitaryLawStages - 1);
        return stage / (double)MilitaryLawStages;
    }

    private static int AusterityStage(World w, Coefficients c, PolicyAxis a)
        => (int)Math.Ceiling(PoliticalQuantities.Clamp01(Math.Min(1.0, w.AusterityIntensity * c.AusterityTaxHike) / TaxLawTop(a)) * TaxLawStages);

    private static bool FiscalStagedAxis(PolicyAxis a) => RateLawByAxis.ContainsKey(a) || a == PolicyAxis.Coercion;

    private static double MandateMargin(World w, PolicyAxis a, int targetLevel)
    {
        if (!w.PoliticsEnabled) return 0;
        return IsConstitutional(a, targetLevel) ? 0 : double.PositiveInfinity;
    }

    private static bool IsConstitutional(PolicyAxis a, int targetLevel) =>
        a is PolicyAxis.Suffrage or PolicyAxis.SecretBallot
        or PolicyAxis.ColonialSuffrage or PolicyAxis.MigrantNativeSuffrage
        || (a == PolicyAxis.WomenRights && targetLevel >= (int)WomenRightsLaw.Suffrage);

    internal static int NextStage(World w, PolicyAxis a, bool increasing)
    {
        int cur = CurrentStage(w, a);
        return cur == int.MaxValue ? (increasing ? 1 : 0) : cur + (increasing ? 1 : -1);
    }

    internal static bool AtTopStage(World w, PolicyAxis a)
        => RateLawByAxis.TryGetValue(a, out var rate) ? TaxStage(a, rate.Get(w)) >= TaxLawStages
         : a == PolicyAxis.Coercion ? MilitaryStage(w.MilitarySpending.Value) >= MilitaryLawStages
         : LevelLawByAxis.TryGetValue(a, out var law) && law.Get(w) >= law.Top;

    /// <summary>その向きの端の段にいる（次の段が無い）。段を持たない軸は偽。</summary>
    internal static bool AtEndStage(World w, PolicyAxis a, bool increasing)
        => increasing ? AtTopStage(w, a)
         : RateLawByAxis.TryGetValue(a, out var rate) ? TaxStage(a, rate.Get(w)) <= 0
         : a == PolicyAxis.Coercion ? MilitaryStage(w.MilitarySpending.Value) <= MilitaryStageMin
         : LevelLawByAxis.TryGetValue(a, out var law) && law.Get(w) <= 0;

    private static int CountOpenFronts(World w, NationPolicy p)
    {
        int n = 0;
        if (Instruments.On) Instruments.FrontsBegin(w);
        void Front(double cur, double target, char kind, int idx, PolicyAxis axis) { if (Math.Abs(target - cur) > 0.026) { n++; if (Instruments.On) Instruments.FrontCounted(w, kind, idx, axis, cur, target); } }
        int levelIdx = 0;
        foreach (var law in LevelLaws)
        {
            if ((law.FrontOpen ?? law.Open)?.Invoke(w) != false)
            {
                int lc = law.Get(w), lt = law.Target(w, p);
                if (lc != lt) { n++; if (Instruments.On) Instruments.FrontCounted(w, 'L', levelIdx, law.Axis, lc, lt); }
            }
            levelIdx++;
        }
        int rateIdx = 0;
        foreach (var law in RateLaws) Front(law.Get(w), Q4(law.Axis, law.Target(p)), 'R', rateIdx++, law.Axis);
        Front(w.MilitarySpending.Value, MilitaryTotalTarget(w, p), 'M', 0, PolicyAxis.Coercion);
        if (!w.CoercionFollowsForce) Front(w.BaseCoercion / Math.Max(1e-9, w.Coef.CoercionMax), Q5(p.CoercionTarget / Math.Max(1e-9, w.Coef.CoercionMax)), 'C', 0, PolicyAxis.Coercion);
        Front(w.Tariff, Q5(TariffTargetFloored(p, w, w.Coef)), 'T', 0, PolicyAxis.Tariff);
        return n;
    }

    /// <summary>委任の門の判定（実行の MandateGate）。画面の予告は同じ式の <see cref="GateInfo(World, PolicyAxis, bool, int)"/>。副作用なし。
    /// 1＝余白で止まる・2＝政治資本が足りず止まる・3＝費用なしで通る・4＝政治資本を払って通る。</summary>
    private static int MandateVerdict(World w, PolicyAxis a, bool increasing, int targetLevel, out double net, out double cost)
    {
        net = w.PoliticalLockEnabled ? PolicyPreferences.NetSupport(w, a, increasing) : 1.0;
        cost = 0;
        if (!(net > -MandateMargin(w, a, targetLevel))) return 1;
        if (!(net < 0)) return 3;
        cost = -net * w.Coef.MandateSpendRate;
        return PoliticalCapitalAffords(w, cost) ? 4 : 2;
    }

    private static bool MandateGate(World w, PolicyAxis a, bool increasing, int targetLevel)
    {
        int v = MandateVerdict(w, a, increasing, targetLevel, out double net, out double cost);
        if (v == 1) { if (Instruments.On) Instruments.GateResult(w, 1, net); return false; }
        if (net < 0)
        {
            if (Instruments.On) Instruments.Priced(w, cost);
            if (v == 2) { if (Instruments.On) { Instruments.GateResult(w, 2, net); Instruments.RfBlocked(w, true, cost); } return false; }
            if (Instruments.On) Instruments.WallPass(w, cost, true, a);
            Spend(w, cost);
        }
        if (Instruments.On) Instruments.GateResult(w, net < 0 ? 4 : 3, net);
        return true;
    }

    internal static bool PoliticalCapitalAffords(World w, double cost)
    {
        if (w.MandateSpent + cost <= w.PoliticalCapitalMax) return true;
        return w.MandateSpent <= 0 && LegitimacyCovers(w, cost);
    }

    /// <summary>(2234) 道二＝正統性が額を払える（（正統性−今期の請求）の指数乗が額以上）。使った量は見ない（満タンまで待てば開くかを判じる側が使う）。指数が 0 以下なら偽（壁を閉じた世界）。</summary>
    internal static bool LegitimacyCovers(World w, double cost)
    {
        double power = w.Coef.MandateOverStockLegitPower;
        if (!(power > 0)) return false;
        double avail = LegitimacyAvail(w);
        return avail > 0 && cost <= DetMath.Pow(avail, power);
    }

    /// <summary>(2234) 正統性のうち今期まだ請求されていない分（道二が払える量の元）。読み口は 1 か所（導く元を寄せる＝設計思想⑪）。</summary>
    private static double LegitimacyAvail(World w) => w.Legitimacy - w.MandateSpentNew;

    /// <summary>(2234) 道二に足りない正統性（額の（1/指数）乗−今の払える量）。指数が 0 以下（壁を閉じた世界）では意味が無い＝呼び手は <see cref="StockReason"/> が正統性を返した時だけ呼ぶ。</summary>
    internal static double LegitimacyShortfall(World w, double cost) => DetMath.Pow(cost, 1.0 / w.Coef.MandateOverStockLegitPower) - LegitimacyAvail(w);

    /// <summary>(2234) 額が止まる理由。額が上限を超え・道二も届かないなら〈正統性が不足〉（使った量が 0 でなくても、満タンまで待っても開かない）。ほかは〈政治資本の残りが不足〉。</summary>
    internal static string StockReason(World w, double cost)
        => w.Coef.MandateOverStockLegitPower > 0 && cost > w.PoliticalCapitalMax && !LegitimacyCovers(w, cost) ? ReasonNoLegitimacy : ReasonNoCapitalStock;


    public static bool CanStep(World w, PolicyAxis a, bool increasing)
        => !AtEndStage(w, a, increasing) && GateInfo(w, a, increasing, NextStage(w, a, increasing)).Ok;   // 前提・後退不能・賛成・政治資本＝法の頁の釦と同じ門

    internal static bool UniversalConscriptionOpen(World w) => Privileges.SeigneurialDegree(w) <= 0;

    public static (bool Ok, string Reason) LawPrereq(World w, PolicyAxis a, int targetLevel, Coefficients c, BureaucracyLaw? bur = null)
    {
        if (StagedAxis(a) && targetLevel > CurrentStage(w, a) + 1)
            return (false, "前段階が必要");
        switch (a)
        {
            case PolicyAxis.IncomeTax:
                if (targetLevel >= 1 && targetLevel > CurrentStage(w, a) && !(w.TaxRate.Value > 0) && !(w.FiscalFundingRatio.Value < 1.0)) return (false, "払えない請求が前提");
                break;
            case PolicyAxis.EducationSpending:
                if (targetLevel >= 1 && w.EducationLaw < EducationLaw.Public && targetLevel > CurrentStage(w, a)) return (false, "教育法（公教育以上）が前提");
                break;
            case PolicyAxis.PollTax:
                if (targetLevel < AusterityStage(w, c, a)) return (false, "緊縮の下限");
                break;
            case PolicyAxis.Coercion:
                if (targetLevel >= MilitaryLawStages && !WarStageOpen(w)) return (false, "総動員が前提");
                if (targetLevel < MilitaryStageMin) return (false, "軍事費に「なし」は無い");
                if (w.AtWarNow && c.WartimeUpkeepFloor.Value > 0 && targetLevel < MilitaryStage(w.MilitarySpending.Value * c.WartimeUpkeepFloor.Value))
                    return (false, "戦争中は軍を解散できない");
                break;
            case PolicyAxis.SocialSecurity:
                if (targetLevel > (int)Math.Floor(PoliticalQuantities.Clamp01(1.0 - w.AusterityIntensity) * SocialSecurityMaxLevel)
                    && targetLevel > CurrentStage(w, a)) return (false, "緊縮の上限");
                break;
        }
        switch (a)
        {
            case PolicyAxis.Suffrage:
                if (targetLevel >= (int)Suffrage.Universal && !w.WomenSuffrage) return (false, "女性の権利（選挙権）が前提");
                break;
            case PolicyAxis.ConscriptionLaw:
                if (targetLevel >= (int)ConscriptionLaw.Universal && targetLevel > CurrentStage(w, a) && !UniversalConscriptionOpen(w)) return (false, "農奴解放（全面）が前提");
                break;
            case PolicyAxis.SecretBallot:
                if (targetLevel >= (int)SecretBallotLaw.Secret && w.Suffrage < Suffrage.Census) return (false, "参政権（制限選挙以上）が前提");
                break;
            case PolicyAxis.ColonialSuffrage:
            case PolicyAxis.MigrantNativeSuffrage:
                if (targetLevel >= 1 && w.Suffrage < Suffrage.Census) return (false, "参政権（制限選挙以上）が前提");
                break;
            case PolicyAxis.SocialSecurity:
                if (targetLevel >= (int)SocialSecurityLaw.Unemployment && (bur ?? w.Bureaucracy) < BureaucracyLaw.MeritExam) return (false, "官僚制度（資格任用以上）が前提");
                break;
            case PolicyAxis.Antitrust:
                if (targetLevel >= (int)AntitrustLaw.CartelBan && (bur ?? w.Bureaucracy) < BureaucracyLaw.MeritExam) return (false, "官僚制度（資格任用以上）が前提");
                break;
            case PolicyAxis.Nationalization:
            case PolicyAxis.NationalizationAll:
                if (targetLevel >= 1 && (bur ?? w.Bureaucracy) < BureaucracyLaw.MeritExam) return (false, "官僚制度（資格任用以上）が前提");
                if (a == PolicyAxis.NationalizationAll && w.Polity != Polity.ProletarianDictatorship) return (false, "プロレタリア独裁のみ");
                break;
            case PolicyAxis.ProgressiveTax:
                if (targetLevel >= 1 && targetLevel > CurrentStage(w, a) && (bur ?? w.Bureaucracy) < BureaucracyLaw.MeritExam) return (false, "官僚制度（資格任用以上）が前提");
                break;
            case PolicyAxis.WomenRights:
                if (targetLevel >= (int)WomenRightsLaw.Suffrage && w.Suffrage < Suffrage.AdultMale) return (false, "男性普通選挙が前提");
                break;
            case PolicyAxis.StateReligion:
                if (targetLevel >= (int)StateReligionLaw.StateAtheism && w.Polity != Polity.ProletarianDictatorship) return (false, "プロレタリア独裁のみ");
                break;
        }
        return (true, "");
    }

    private static bool StagedAxis(PolicyAxis a)
        => LevelLawByAxis.TryGetValue(a, out var law) && law.Stage == 2
        || FiscalStagedAxis(a);

    private static int CurrentStage(World w, PolicyAxis a) => a switch
    {
        PolicyAxis.Coercion => MilitaryStage(w.MilitarySpending.Value),
        _ => RateLawByAxis.TryGetValue(a, out var rate) ? TaxStage(a, rate.Get(w))
           : LevelLawByAxis.TryGetValue(a, out var law) && law.Stage > 0 ? law.Get(w) : int.MaxValue,
    };

    internal static bool EnactingStage(World w, PolicyAxis a, bool increasing)
    {
        var p = w.Policy;
        int t = RateLawByAxis.TryGetValue(a, out var rate) ? TaxStage(a, rate.Target(p)) : -1;
        if (t < 0) return false;
        int cur = CurrentStage(w, a);
        if (increasing ? t <= cur : t >= cur) return false;
        return GateInfo(w, a, increasing, NextStage(w, a, increasing)).Ok;
    }

    public static (bool Ok, double Cost, string Reason) GateInfo(World w, PolicyAxis a, bool increasing, int targetLevel)
    {
        PolicyPreferences.Profile? none = null;
        return GateInfo(w, a, increasing, targetLevel, ref none);
    }

    internal static (bool Ok, double Cost, string Reason) GateInfo(World w, PolicyAxis a, bool increasing, int targetLevel, ref PolicyPreferences.Profile? shared, BureaucracyLaw? bur = null)
    {
        var g = GatePrefix(w, a, increasing, targetLevel, ref shared, bur, out bool priced);
        if (g.Ok && priced && !PoliticalCapitalAffords(w, g.Cost)) return (false, g.Cost, StockReason(w, g.Cost));
        return g;
    }

    /// <summary>(2234) 門の前半（前提・後退不能・賛成。政治資本の在庫は見ない）。<paramref name="priced"/>＝通る見込みで代価を払う（純支持が負）。</summary>
    private static (bool Ok, double Cost, string Reason) GatePrefix(World w, PolicyAxis a, bool increasing, int targetLevel, ref PolicyPreferences.Profile? shared, BureaucracyLaw? bur, out bool priced)
    {
        priced = false;
        if (increasing || FiscalStagedAxis(a))
        {
            var (pok, preq) = LawPrereq(w, a, targetLevel, w.Coef, bur);
            if (!pok) return (false, 0, preq);
        }
        if (BlockedByIrreversibility(w, a, Regressive(a, increasing)))
            return (false, 0, "後退不能（支持層が確立済み）");
        double net = w.PoliticalLockEnabled ? PolicyPreferences.NetSupport(w, a, increasing, shared ??= PolicyPreferences.Build(w)) : 1.0;
        double cost = net < 0 ? -net * w.Coef.MandateSpendRate : 0;
        bool ok = net > -MandateMargin(w, a, targetLevel);
        priced = ok && net < 0;
        return (ok, cost, ok ? "" : ReasonNoMandate);
    }

    /// <summary>(2234) 1 つの一歩の問い合わせの答え。<paramref name="Gate"/>＝門に掛ける額（可否・理由・不足の量はここから）・<paramref name="Total"/>＝計（消費する正統性と画面の〈計〉はここから）。
    /// 段の法は Gate＝Total。率の軸（税 4 本・教育費・軍事費・関税）は Gate＝Total×1 四半期の速さ（<paramref name="PerQuarter"/>＝真）。</summary>
    public readonly record struct StepQuote(bool Ok, double Gate, double Total, string Reason, bool PerQuarter);

    /// <summary>(2234) 画面の 1 段の幅（関税。下端 −0.25〜上端 0.75 の 5 段）。関税は議会の段を持たないので、今の率からこの幅を動かす一歩で見る。</summary>
    internal const double TariffScreenStep = 0.25;

    internal static bool IsRateAxis(PolicyAxis a) => RateLawByAxis.ContainsKey(a) || a is PolicyAxis.Coercion or PolicyAxis.Tariff;

    /// <summary>(2234) 次の一歩の可否・額・理由（読むだけ・副作用なし）。段の法は次の 1 段の <see cref="GateInfo"/> のまま（Gate＝Total）。
    /// 率の軸は前提・後退不能・賛成不足を行き先の段の門から写し、Total＝門の代価×（行き先の率−今の率）の絶対値・Gate＝Total×<see cref="MoveSpeed"/>・可否＝<see cref="PoliticalCapitalAffords"/>(Gate)・理由＝<see cref="StockReason"/>(Gate)。
    /// <paramref name="destStage"/>＝行き先の段（関税は見ない）。</summary>
    public static StepQuote StepInfo(World w, PolicyAxis a, bool increasing, int destStage)
    {
        PolicyPreferences.Profile? shared = null;
        if (!IsRateAxis(a))
        {
            var (ok, cost, reason) = GateInfo(w, a, increasing, destStage, ref shared);
            return new StepQuote(ok, cost, cost, reason, false);
        }
        int level = a == PolicyAxis.Tariff ? (increasing ? 1 : 0) : destStage;
        var g = GatePrefix(w, a, increasing, level, ref shared, null, out bool priced);
        if (!g.Ok) return new StepQuote(false, 0, 0, g.Reason, true);
        if (!priced) return new StepQuote(true, 0, 0, "", true);
        double from, to;
        if (a == PolicyAxis.Tariff) { from = w.Tariff; to = from + (increasing ? TariffScreenStep : -TariffScreenStep); }
        else if (a == PolicyAxis.Coercion)
        {
            double milHigh = (MilitaryLawStages - 1) / (double)MilitaryLawStages;
            from = w.MilitarySpending.Value;
            if (!WarStageOpen(w) && !(from <= milHigh)) from = milHigh;   // Step の milFrom と同じ形
            to = destStage / (double)MilitaryLawStages;
        }
        else { from = RateLawByAxis[a].Get(w); to = TaxValue(a, destStage); }
        double total = g.Cost * Math.Min(1.0, Math.Abs(to - from));
        double gate = total * MoveSpeed(w, w.Coef, a, increasing, shared ?? PolicyPreferences.Build(w), true, a == PolicyAxis.Coercion && WarStageOpen(w), out _);
        bool affordable = PoliticalCapitalAffords(w, gate);
        return new StepQuote(affordable, gate, total, affordable ? "" : StockReason(w, gate), true);
    }

    public const string ReasonNoMandate = "賛成不足";
    public const string ReasonNoCapitalStock = "政治資本の残りが不足";
    public const string ReasonNoLegitimacy = "正統性が不足";

    public static bool IsPoliticalGateReason(string reason) => reason == ReasonNoMandate || reason == ReasonNoCapitalStock || reason == ReasonNoLegitimacy;

    private static void Spend(World w, double amount)
    {
        double applied = amount;
        if (!(w.MandateSpent + amount <= w.PoliticalCapitalMax))
            applied = w.PoliticalCapitalMax > w.MandateSpent ? w.PoliticalCapitalMax - w.MandateSpent : 0;
        if (Instruments.On) Instruments.SpendApplied(w, amount, applied);
        w.MandateSpent += applied;
        w.MandateSpentNew += amount;
    }

    /// <summary>(1575) S06-098 Government.Step の 1 回の Move の列が共有する PolicyPreferences の表（最初の Move で作る・列の中で法が動いても作り直さない・Step ごとに新しい器）。セーブに載らない。</summary>
    internal sealed class PrefShare { internal PolicyPreferences.Profile? Profile; }
    internal static PolicyPreferences.Profile PrefFor(World w, PrefShare? share) => share is null ? PolicyPreferences.Build(w) : share.Profile ??= PolicyPreferences.Build(w);

    /// <summary>(2234) Move の 1 四半期の速さ（反対の力＋予算闘争の加算＋押す予算まで）。Move と StepInfo が同じ 1 本を呼ぶ。<paramref name="resist"/>＝反対の力（予算闘争の加算を含む）。</summary>
    internal static double MoveSpeed(World w, Coefficients c, PolicyAxis a, bool increasing, PolicyPreferences.Profile e, bool mandate, bool fullPush, out double resist)
    {
        resist = PolicyPreferences.OpposingPower(w, a, increasing, e);
        if (w.Coef.ParliamentBudgetVeto > 0 && (a == PolicyAxis.IncomeTax
            || a is PolicyAxis.PollTax or PolicyAxis.LandTax or PolicyAxis.ProgressiveTax))   // 予算闘争→法ゲートの抵抗への加算（★専売は Move を持たない。門は World.SetStateMonopolyOn 側の GateInfo）
            resist += w.Coef.ParliamentBudgetVeto * Math.Max(0, w.ParliamentControl) * Math.Max(0, -w.CoopParliamentCrown);
        return c.PolicyBaseSpeed / (1.0 + c.PolicyResistanceWeight * resist) * (mandate && !fullPush ? w.PoliticalPushBudget : 1.0);
    }

    private static double Move(double cur, double target, Coefficients c, World w, PolicyAxis a, double spendScale = 1.0, bool mandate = true, bool fullPush = false, PrefShare? share = null)
    {
        bool milProbe = Instruments.On && a == PolicyAxis.Coercion && spendScale == 1.0;
        if (Math.Abs(target - cur) < 1e-12) { if (milProbe) Instruments.MilitaryMove(w, cur, target, double.NaN, double.NaN, double.NaN, 0, default, false); if (Instruments.On) Instruments.MoveResult(w, a, spendScale, 0, cur, target, cur, double.NaN, double.NaN); return cur; }
        bool increasing = target > cur;
        var e = PrefFor(w, share);   // (1575) S06-098
        double net = w.PoliticalLockEnabled ? PolicyPreferences.NetSupport(w, a, increasing, e) : 1.0;
        if (!(net > -(mandate ? MandateMargin(w, a, -1) : 0))) { if (milProbe) Instruments.MilitaryMove(w, cur, target, net, double.NaN, double.NaN, 1, e, increasing); if (Instruments.On) Instruments.MoveResult(w, a, spendScale, 1, cur, target, cur, net, double.NaN); return cur; }
        double speed = MoveSpeed(w, c, a, increasing, e, mandate, fullPush, out double resist);
        double next = cur + speed * (target - cur);
        if (mandate && net < 0)
        {
            double moved = Math.Min(1.0, Math.Abs(next - cur) / spendScale);
            double cost = -net * w.Coef.MandateSpendRate * moved;
            if (Instruments.On) Instruments.Priced(w, cost);
            if (!PoliticalCapitalAffords(w, cost)) { if (milProbe) Instruments.MilitaryMove(w, cur, target, net, resist, speed, 2, e, increasing); if (Instruments.On) { Instruments.MoveResult(w, a, spendScale, 2, cur, target, cur, net, speed); Instruments.RfBlocked(w, false, cost); } return cur; }
            if (Instruments.On) Instruments.WallPass(w, cost, false, a);
            Spend(w, cost);
        }
        if (milProbe) Instruments.MilitaryMove(w, cur, target, net, resist, speed, mandate && net < 0 ? 4 : 3, e, increasing);
        if (Instruments.On) Instruments.MoveResult(w, a, spendScale, mandate && net < 0 ? 4 : 3, cur, target, next, net, speed);
        return next;
    }

    internal static bool Regressive(PolicyAxis a, bool increasing) =>
        a is PolicyAxis.ShorterHours or PolicyAxis.ChildLabor ? increasing : !increasing;

    internal static bool BlockedByIrreversibility(World w, PolicyAxis a, bool regressive)
    {
        if (!regressive) return false;
        return a is PolicyAxis.SerfEmancipation or PolicyAxis.LandReform;
    }

    internal static bool AtWar(World w)
    {
        return w.AtWarNow;   // World.AtWarNow と同じ（Diplomacy.AtWarAny）
    }

    private static int StepLevel(int ci, int ti, World w, PolicyAxis a)
    {
        if (ci == ti) { if (Instruments.On) Instruments.LevelResult(w, 0, ci, ti, ci); return ci; }
        bool increasing = ti > ci;
        bool regressive = Regressive(a, increasing);
        if (BlockedByIrreversibility(w, a, regressive)) { if (Instruments.On) Instruments.LevelResult(w, 5, ci, ti, ci); return ci; }
        if (increasing && !LawPrereq(w, a, ci + 1, w.Coef).Ok) { if (Instruments.On) Instruments.LevelResult(w, 6, ci, ti, ci); return ci; }
        if (MandateGate(w, a, increasing, ci + (increasing ? 1 : -1)))
        {
            if (Instruments.On) Instruments.LevelResult(w, -1, ci, ti, ci + (increasing ? 1 : -1));
            return ci + (increasing ? 1 : -1);
        }
        if (Instruments.On) Instruments.LevelResult(w, -1, ci, ti, ci);
        return ci;
    }

    /// <summary>社会保障の目標（0〜1）が指す法の段。制定・法の一覧・予算表の予測が同じ 1 本を読む。</summary>
    internal static SocialSecurityLaw SocialSecurityTargetLaw(NationPolicy p)
        => (SocialSecurityLaw)Math.Clamp((int)Math.Round(Q5(p.SocialSecurityTarget) * SocialSecurityMaxLevel), 0, SocialSecurityMaxLevel);
}
