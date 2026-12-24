namespace PriceOfBread.SimCore;

public static class NationalScore
{
    private const double FinancePerCapitaDivisor = 150.0;
    private const double FinanceCap = 6.0;

    public static double Of(World w) => ShareOf(w);

    public static double Standing(World w) => double.IsNaN(w.ScoreStanding) ? Of(w) : w.ScoreStanding;


    internal static void StepStanding(World w, double now)
    {
        if (double.IsNaN(w.ScoreStanding)) { w.ScoreStanding = now; return; }
        double r = PoliticalQuantities.Clamp01(w.Coef.ScoreInertiaRate);
        w.ScoreStanding = PoliticalQuantities.Toward(w.ScoreStanding, now, r);
    }
    internal readonly record struct ScoreTerms(double Soldiers, double MilitarySpend, double Iron, double Energy, double UrbanPop, double TotalPop)
    {
        internal const int Count = 6;
        internal const int IronIndex = 2;
        internal double this[int i] => i switch { 0 => Soldiers, 1 => MilitarySpend, 2 => Iron, 3 => Energy, 4 => UrbanPop, _ => TotalPop };
    }

    internal static ScoreTerms TermsOf(World w)
    {
        double soldiers = 0, urban = 0, total = 0, iron = 0, energy = 0;
        double oilToCoal = w.Coef.ColonyFuelOilEnergyRatio;
        foreach (var r in w.Regions)
        {
            if (r.Tier == RegionTier.Colonial) continue;
            foreach (var p in r.Pops)
            {
                double s = PoliticalQuantities.Pos(p.Size);
                total += s;
                if (p.IsUrban) urban += s;
                if (p.IsSoldier) soldiers += s;
            }
            var mk = r.Markets;
            if (Catalog.IronId < mk.Length) iron += PoliticalQuantities.Pos(mk[Catalog.IronId].LastProduced);
            if (Catalog.CoalId < mk.Length) energy += PoliticalQuantities.Pos(mk[Catalog.CoalId].LastSold);
            if (Catalog.CrudeOilId < mk.Length) energy += PoliticalQuantities.Pos(mk[Catalog.CrudeOilId].LastSold) * oilToCoal;
        }
        double pl = w.PriceLevel;
        double mil = !(pl > 0) ? 0 : PoliticalQuantities.Pos(PoliticalQuantities.Pos(w.LastMilitaryClaimPerMonth.Value) + PoliticalQuantities.Pos(w.LastSoldierPayPerMonth.Value)) / pl;
        return new ScoreTerms(soldiers, mil, iron, energy, urban, total);
    }

    internal static double[] ShareScores(IReadOnlyList<World> worlds, double[][]? shares = null)
    {
        var terms = new ScoreTerms[worlds.Count];
        for (int i = 0; i < terms.Length; i++) terms[i] = TermsOf(worlds[i]);
        return SharesFromTerms(terms, shares);
    }

    internal static double[] SharesFromTerms(ScoreTerms[] terms, double[][]? shares = null)
    {
        int n = terms.Length;
        var tot = new double[ScoreTerms.Count];
        for (int i = 0; i < n; i++)
            for (int t = 0; t < ScoreTerms.Count; t++) tot[t] += terms[i][t];
        var res = new double[n];
        for (int i = 0; i < n; i++)
        {
            double sum = 0; int used = 0;
            for (int t = 0; t < ScoreTerms.Count; t++)
            {
                double sh = tot[t] > 0 ? terms[i][t] / tot[t] : 0;
                if (shares is not null) shares[i][t] = sh;
                if (tot[t] > 0) { sum += sh; used++; }
            }
            res[i] = used > 0 ? 100.0 * (sum / used) : 0;
        }
        return res;
    }

    public static double[] Scores(IReadOnlyList<World> worlds) => ShareScores(worlds);

    internal static void StepStandingAll(IReadOnlyList<World> worlds)
    {
        var sc = ShareScores(worlds);
        for (int i = 0; i < worlds.Count; i++) StepStanding(worlds[i], sc[i]);
    }

    public readonly record struct ScoreLine(string Label, double Points);

    private static readonly string[] ShareLabels = ["兵の数", "軍事費", "鉄の産出", "動力の消費", "都市の人口", "総人口"];

    public static ScoreLine[][] Breakdowns(IReadOnlyList<World> worlds)
    {
        int n = worlds.Count;
        var res = new ScoreLine[n][];
        var shares = new double[n][];
        for (int i = 0; i < n; i++) shares[i] = new double[ScoreTerms.Count];
        ShareScores(worlds, shares);
        int used = 0;
        for (int t = 0; t < ScoreTerms.Count; t++)
        {
            double col = 0;
            for (int i = 0; i < n; i++) col += shares[i][t];
            if (col > 0) used++;
        }
        for (int i = 0; i < n; i++)
        {
            var l = new ScoreLine[ScoreTerms.Count];
            for (int t = 0; t < l.Length; t++) l[t] = new ScoreLine(ShareLabels[t], used > 0 ? 100.0 * shares[i][t] / used : 0);
            res[i] = l;
        }
        return res;
    }

    public static ScoreLine[] BreakdownOf(World w)
    {
        var l = NationWorldsOf(w);
        return Breakdowns(l)[l.IndexOf(w)];
    }

    public static Dictionary<int, double> ScoresByPower(Diplomacy d)
    {
        var ps = new List<Power>(); var ws = new List<World>();
        foreach (var p in d.Powers) if (p.Nation is { } nw) { ps.Add(p); ws.Add(nw); }
        var sc = Scores(ws);
        var res = new Dictionary<int, double>(ps.Count);
        for (int i = 0; i < ps.Count; i++) res[ps[i].Id] = sc[i];
        return res;
    }

    public static Dictionary<int, ScoreLine[]> BreakdownsByPower(Diplomacy d)
    {
        var ps = new List<Power>(); var ws = new List<World>();
        foreach (var p in d.Powers) if (p.Nation is { } nw) { ps.Add(p); ws.Add(nw); }
        var bd = Breakdowns(ws);
        var res = new Dictionary<int, ScoreLine[]>(ps.Count);
        for (int i = 0; i < ps.Count; i++) res[ps[i].Id] = bd[i];
        return res;
    }

    internal static List<World> NationWorldsOf(World w)
    {
        var l = new List<World>();
        var d = w.Diplomacy;
        if (d is not null) foreach (var p in d.Powers) if (p.Nation is { } nw) l.Add(nw);
        if (!l.Contains(w)) { l.Clear(); l.Add(w); }
        return l;
    }

    private static double ShareOf(World w)
    {
        var l = NationWorldsOf(w);
        return ShareScores(l)[l.IndexOf(w)];
    }

    public static double Finance(World w) =>
        w.Bank is { } b && w.TotalPopulation > 1 ? Math.Clamp(b.Loans.Value / (w.TotalPopulation * FinancePerCapitaDivisor), 0, FinanceCap) : 0;

    public static double MeanSatisfaction(World w)
    {
        double s = 0, n = 0;
        foreach (var p in w.AllPops()) if (Politics.IsMassPop(p)) { s += p.Satisfaction * p.Size; n += p.Size; }
        return n > 0 ? s / n : 0;
    }
}

public enum Doctrine { Balanced, Militarist, Industrialist, Modernizer }

public sealed class UtilityAgent : INationAgent
{
    private const double MilitaristBaseUtility = 2.5;
    private const double MilitaristEscapeThreshold = 0.5;
    private const double IndustrializationRoomTarget = 4.0;
    private const double UnrestDiscontentGate = 0.62;
    private const double UModUnrestWeight = 0.3;
    private const double UIndRoomWeight = 1.2;
    private const double UModIndRoomWeight = 0.5;
    private const double UWelUnrestWeight = 2.5;
    private const double UWelFamineWeight = 2.0;
    private const double UnrestSSPressure = 1.0;
    private const double UFisWeight = 1.2;
    private const double ColonyDefenseWeight = 0.3;
    private const double FacilityBuildMinMargin = 0.05;
    private const double FacilityBuildIdleWeight = 2.0;
    private const double FacilityBuildOutlayShare = 0.10;
    private const double AiChainStarvedFill = 0.9;
    private const double AiTariffSurgeRatio = 1.5;
    private const double AiTariffImportFloorShare = 0.001;
    private const double TensionNormalizer = 100.0;
    private const double TensionUtilityWeight = 2.0;
    private const double SurvivalRatioCap = 3.0;
    private const double IndustrialistIndBias = 1.6;
    private const double IndustrialistModBias = 1.2;
    private const double ModernizerModBias = 1.5;
    private const double ModernizerWelBias = 1.2;
    internal const double GoldLiteracyLine = 0.75;
    internal const double AntitrustUrbanLine = 1.0 / 3.0;
    internal const double TrustbustUrbanLine = 0.5;
    internal const double MinimumWageUnempLowerLine = 0.5;
    internal const double MinimumWageBindLowerMin = 0.5;
    internal const double MinimumWageUnempRaiseLine = 0.25;
    internal const double MinimumWageBindRaiseMax = 1.0 / 3.0;
    private const double CompulsoryEduBufferMult = 3.0;
    private const double IndustrializeInvestFrac = 0.15;
    private const double EngineerInviteBaseFrac = 0.08;
    public const double OpeningEngineerInviteFrac = EngineerInviteBaseFrac;
    private const double CornUrbanRepeal = 0.35;
    private const double CornAgrarianKeep = 0.15;
    private const double EmancipationRentRoom = 0.05;

    private static void StepLawToward(World w, PolicyAxis axis, int cur, int want, int max, System.Action<int> set)
    {
        want = System.Math.Clamp(want, 0, max);
        if (want == cur) return;
        int next = System.Math.Clamp(cur + (want > cur ? 1 : -1), 0, max);
        if (next == cur) return;
        var (ok, _, _) = Government.GateInfo(w, axis, want > cur, next);
        if (!ok) return;
        set(next);
    }

    private static void GateLaw(ref PolicyPreferences.Profile? shared, World w, PolicyAxis axis, int cur, int want, int max, System.Action<int> set)
    {
        want = System.Math.Clamp(want, 0, max);
        if (want == cur) { set(cur); return; }
        int next = System.Math.Clamp(cur + (want > cur ? 1 : -1), 0, max);
        var (ok, _, _) = Government.GateInfo(w, axis, want > cur, next, ref shared);
        if (ok) { set(next); return; }
        bool barred = !Government.LawPrereq(w, axis, next, w.Coef).Ok
                   || Government.BlockedByIrreversibility(w, axis, Government.Regressive(axis, want > cur));
        set(barred ? cur : next);
    }

    internal static void GateAllLawTargets(World w, NationPolicy p)
    {
        PolicyPreferences.Profile? shared = null;
        {
            long scanT0 = Instruments.On ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            w.Cost[CostLedger.AiBureaucracyScans]++;
            BureaucracyFollowsWants(w, p, ref shared);
            if (Instruments.On) Instruments.BurTime(w, System.Diagnostics.Stopwatch.GetTimestamp() - scanT0);
        }
        GateLaw(ref shared, w, PolicyAxis.EducationLaw, (int)w.EducationLaw, (int)p.EducationLaw, (int)EducationLaw.Compulsory, v => p.EducationLaw = (EducationLaw)v);
        GateLaw(ref shared, w, PolicyAxis.Suffrage, (int)w.Suffrage, (int)p.Suffrage, (int)Suffrage.Universal, v => p.Suffrage = (Suffrage)v);
        GateLaw(ref shared, w, PolicyAxis.WomenRights, (int)w.WomenRights, (int)p.WomenRights, (int)WomenRightsLaw.Suffrage, v => p.WomenRights = (WomenRightsLaw)v);
        GateLaw(ref shared, w, PolicyAxis.Censorship, (int)w.Censorship, (int)p.Censorship, (int)CensorshipLaw.FreePress, v => p.Censorship = (CensorshipLaw)v);
        GateLaw(ref shared, w, PolicyAxis.LaborUnion, (int)w.LaborUnion, (int)p.LaborUnion, (int)LaborUnionLaw.Tolerated, v => p.LaborUnion = (LaborUnionLaw)v);
        GateLaw(ref shared, w, PolicyAxis.ShorterHours, (int)w.WorkHours, (int)p.WorkHours, (int)WorkHours.Unlimited, v => p.WorkHours = (WorkHours)v);
        GateLaw(ref shared, w, PolicyAxis.ChildLabor, w.ChildLaborAllowed ? 1 : 0, p.ChildLaborAllowed ? 1 : 0, 1, v => p.ChildLaborAllowed = v != 0);
        GateLaw(ref shared, w, PolicyAxis.ConscriptionLaw, (int)w.ConscriptionLaw, (int)p.ConscriptionLaw, (int)ConscriptionLaw.Universal, v => p.ConscriptionLaw = (ConscriptionLaw)v);
        GateLaw(ref shared, w, PolicyAxis.SecretBallot, (int)w.SecretBallot, (int)p.SecretBallot, (int)SecretBallotLaw.Secret, v => p.SecretBallot = (SecretBallotLaw)v);
        GateLaw(ref shared, w, PolicyAxis.Bureaucracy, (int)w.Bureaucracy, (int)p.Bureaucracy, (int)BureaucracyLaw.Professional, v => p.Bureaucracy = (BureaucracyLaw)v);
        GateLaw(ref shared, w, PolicyAxis.Antitrust, (int)w.Antitrust, (int)p.Antitrust, (int)AntitrustLaw.Trustbust, v => p.Antitrust = (AntitrustLaw)v);
        GateLaw(ref shared, w, PolicyAxis.Inheritance, (int)w.Inheritance, (int)p.Inheritance, (int)InheritanceLaw.All, v => p.Inheritance = (InheritanceLaw)v);
        GateLaw(ref shared, w, PolicyAxis.MinimumWage, (int)w.MinimumWage, (int)p.MinimumWage, (int)MinimumWageLaw.Sufficiency, v => p.MinimumWage = (MinimumWageLaw)v);
        if (w.Coef.RebelArmsMarketEnabled > 0) GateLaw(ref shared, w, PolicyAxis.CivilianArms, w.CivilianArmsBan ? 1 : 0, p.CivilianArmsBan ? 1 : 0, 1, v => p.CivilianArmsBan = v != 0);
        GateLaw(ref shared, w, PolicyAxis.Nationalization, w.NationalizeRailways ? 1 : 0, p.NationalizeRailways ? 1 : 0, 1, v => p.NationalizeRailways = v != 0);
        GateLaw(ref shared, w, PolicyAxis.Nationalization, w.NationalizeMines ? 1 : 0, p.NationalizeMines ? 1 : 0, 1, v => p.NationalizeMines = v != 0);
        GateLaw(ref shared, w, PolicyAxis.Nationalization, w.NationalizeMilitary ? 1 : 0, p.NationalizeMilitary ? 1 : 0, 1, v => p.NationalizeMilitary = v != 0);
        GateLaw(ref shared, w, PolicyAxis.Nationalization, w.NationalizeOil ? 1 : 0, p.NationalizeOil ? 1 : 0, 1, v => p.NationalizeOil = v != 0);
        GateLaw(ref shared, w, PolicyAxis.Nationalization, w.NationalizeElectricity ? 1 : 0, p.NationalizeElectricity ? 1 : 0, 1, v => p.NationalizeElectricity = v != 0);
        GateLaw(ref shared, w, PolicyAxis.NationalizationAll, w.NationalizeAll ? 1 : 0, p.NationalizeAll ? 1 : 0, 1, v => p.NationalizeAll = v != 0);
        GateLaw(ref shared, w, PolicyAxis.CapitalMobility, w.CapitalControlLaw ? 1 : 0, p.CapitalControlTarget ? 1 : 0, 1, v => p.CapitalControlTarget = v != 0);
        // (1857) 参政権の範囲の 2 法：目標は好みの正味（プレイヤーが通る GateInfo と同じ NetSupport）で 1 段置き、門は GateLaw。
        void ScopeLaw(PolicyAxis a, int cur, int target, int max, Action<int> set)
        {
            if (w.PoliticalLockEnabled)
            {
                var e = shared ??= PolicyPreferences.Build(w);
                if (cur < max && PolicyPreferences.NetSupport(w, a, true, e) > 0) target = cur + 1;
                else if (cur > 0 && PolicyPreferences.NetSupport(w, a, false, e) > 0) target = cur - 1;
            }
            GateLaw(ref shared, w, a, cur, target, max, set);
        }
        ScopeLaw(PolicyAxis.ColonialSuffrage, (int)w.ColonialSuffrage, (int)p.ColonialSuffrage, (int)ColonialSuffrageLaw.Full, v => p.ColonialSuffrage = (ColonialSuffrageLaw)v);
        ScopeLaw(PolicyAxis.MigrantNativeSuffrage, (int)w.MigrantNativeSuffrage, (int)p.MigrantNativeSuffrage, (int)MigrantNativeSuffrageLaw.Granted, v => p.MigrantNativeSuffrage = (MigrantNativeSuffrageLaw)v);
        void GateTax(PolicyAxis a, double cur, double tgt, Action<double> set)
            => GateLaw(ref shared, w, a, Government.TaxStage(a, cur), Government.TaxStage(a, tgt), Government.TaxLawStages, v => set(Government.TaxValue(a, v)));
        GateTax(PolicyAxis.IncomeTax, w.TaxRate.Value, p.IncomeTaxTarget, v => p.IncomeTaxTarget = v);
        GateTax(PolicyAxis.ProgressiveTax, w.ProgressiveTax, p.ProgressiveTaxTarget, v => p.ProgressiveTaxTarget = v);
        GateTax(PolicyAxis.PollTax, w.PollTax, p.PollTaxTarget, v => p.PollTaxTarget = v);
        GateTax(PolicyAxis.LandTax, w.LandTax, p.LandTaxTarget, v => p.LandTaxTarget = v);
        GateTax(PolicyAxis.EducationSpending, w.EducationSpending, p.EducationSpendingTarget, v => p.EducationSpendingTarget = v);
        GateLaw(ref shared, w, PolicyAxis.Coercion, Government.MilitaryStage(w.MilitarySpending.Value), Government.MilitaryStage(p.MilitarySpendingTarget),
                Government.MilitaryLawStages, v => p.MilitarySpendingTarget = Math.Max(Government.MilitaryStageMin, v) / (double)Government.MilitaryLawStages);
    }

    internal static void BureaucracyFollowsWants(World w, NationPolicy p, ref PolicyPreferences.Profile? shared)
    {
        var applyNeed = w.Bureaucracy; var coef = w.Coef;
        PolicyPreferences.Profile? sh = shared;
        void Scan(PolicyAxis axis, int cur, int tgt)
        {
            if (!(tgt > cur)) return;
            int next = cur + 1;
            bool okNow = Government.LawPrereq(w, axis, next, coef).Ok;
            if (okNow && w.Bureaucracy == BureaucracyLaw.Spoils) return;
            if (Government.LawPrereq(w, axis, next, coef, BureaucracyLaw.Spoils).Ok || !Government.LawPrereq(w, axis, next, coef, BureaucracyLaw.Professional).Ok) return;
            if (okNow) return;
            var lawNeed = w.Bureaucracy;
            for (var level = w.Bureaucracy + 1; level <= BureaucracyLaw.Professional; level++)
                if (Government.LawPrereq(w, axis, next, coef, level).Ok) { lawNeed = level; break; }
            bool feasible = Government.GateInfo(w, axis, true, next, ref sh, lawNeed).Ok;
            if (feasible && lawNeed > applyNeed) applyNeed = lawNeed;
        }
        foreach (var law in Government.LevelLaws) Scan(law.Axis, law.Get(w), law.Target(w, p));
        foreach (var law in Government.RateLaws) Scan(law.Axis, Government.TaxStage(law.Axis, law.Get(w)), Government.TaxStage(law.Axis, law.Target(p)));
        shared = sh;
        if (applyNeed > w.Bureaucracy && p.Bureaucracy < applyNeed) p.Bureaucracy = applyNeed;
    }


    public static double AutoEngineerInviteFrac(World w, double fiscalStress)
    {
        double easeInd = 1 - fiscalStress;
        double indGap = w.EquipmentReturnShare();
        return System.Math.Max(0, indGap * easeInd * EngineerInviteBaseFrac);
    }

    private const double DumpingExportRatio = 1.3;
    private const double DumpingTariff = -0.10;
    internal const double RecessionDrawdownThreshold = 0.08;
    private const double PreTighteningInterestRate = 0.32;
    private const double EasingInterestRate = 0.05;
    private const double OverheatHeatThreshold = 0.7;
    private const double TighteningInterestRate = 0.45;
    private const double NeutralInterestRate = 0.22;
    private const double EducationEaseFloor = 0.3;
    private const double EducationEaseSpan = 0.7;
    private const double FiscalTaxStressMult = 0.4;
    private const double FireSaleFiscalStress = 0.7;
    private const double MobilizeOutmatchRatio = 1.2;
    private const double MobilizeLosingScore = 0.5;
    private const double AiElectionIncumbentAffinity = 0.5;
    private const double AiElectionMinPush = 0.05;

    private const double MilitaristDoctrineDegree = 0.25;

    public static Doctrine DoctrineFrom(World w)
    {
        var (trad, modern, mass) = InterestGroups.Blocs(w);
        if (trad >= modern && trad >= mass) return PoliticalQuantities.MilitaryPoliticalRatio(w) >= MilitaristDoctrineDegree ? Doctrine.Militarist : Doctrine.Balanced;
        if (modern >= mass) return Doctrine.Industrialist;
        return Doctrine.Modernizer;
    }

    internal enum Stance { Modernize, Industrialize, Welfare, Fiscal, Militarize }

    internal readonly record struct StanceBreakdown(
        double UMod, double UInd, double UWel, double UFis, double UMil,
        double MilitaristBase, double TensionTerm, double ColonyDefense, double Survival, double Tension,
        string ThreatFrom, double ThreatRatio);


    public static double FiscalBufferOf(World w)
        => ClaimBuffer(w, w.LastMilitaryClaimPerMonth);

    /// <summary>請求の緩衝（利払い＋行政＋軍の請求の FiscalStressBufferMonths か月分）。軍の請求は呼び手が渡す。</summary>
    private static double ClaimBuffer(World w, MoneyPerMonth military)
        => Math.Max(1.0, (w.Coef.FiscalStressBufferMonths * (w.LastInterestPerMonth + w.LastAdminClaimPerMonth + military)).Value);

    /// <summary>国庫の余りを使う線（<see cref="World.SpendableRevenue"/> が読む）。軍の請求は歳入の器で立つ分だけを数える＝余りで膨らんだ請求が次の月の線を上げない。
    /// 減税の線（<see cref="OpulenceLineOf"/>）とは別：減税は戦時に膨らんだ請求も国庫で払う備えを残す。</summary>
    public static double SpendLineOf(World w) => ClaimBuffer(w, Military.ClaimFromRevenue(w)) * OpulenceBufferQuarters;

    public static double OpulenceLineOf(World w)
        => (FiscalBufferOf(w) + (w.Coef.FiscalBufferSoldierPayWeight * w.Coef.FiscalStressBufferMonths * w.LastSoldierPayPerMonth).Value) * OpulenceBufferQuarters;

    public static double FiscalStressOf(World w)
    {
        double s = 1.0 - w.FiscalFundingRatio.Value;
        return s >= 0 ? (s <= 1 ? s : 1.0) : (s < 0 ? 0 : 1.0);
    }

    internal static double InterestBurdenStressOf(World w)
    {
        double interest = w.LastInterestPerMonth.Value;
        double excess = interest - w.Coef.MaxInterestShareOfRevenue.Value * w.LastRevenuePerMonth.Value;
        return excess > 0 ? excess / interest : 0.0;
    }

    internal static double SecurityShare(World w, bool army = false)
    {
        double t = army ? w.SecurityThreatArmy : w.SecurityThreat, own = w.SecurityThreatOwnMass;
        double x = t / (t + own);
        return x >= 0 && x <= 1 ? x : 0;
    }

    internal static double ArmyShareOrNaN(World w)
    {
        double x = w.SecurityThreatArmy / (w.SecurityThreatArmy + w.SecurityThreatOwnMass);
        return x >= 0 && x <= 1 ? x : double.NaN;
    }

    internal const double ConscriptionRaiseShare = 0.5;
    internal const double ConscriptionLowerMargin = 1.0 / 3.0;

    internal static ConscriptionLaw ConscriptionLowerTarget(ConscriptionLaw cur, double share, ConscriptionLaw hold)
    {
        double keep = share / ConscriptionRaiseShare + ConscriptionLowerMargin;
        if (!(PoliticalQuantities.ConscriptionDepth(cur) > keep)) return hold < cur ? cur : hold;
        var k = cur;
        while (k > ConscriptionLaw.Volunteer && PoliticalQuantities.ConscriptionDepth(k) > keep) k--;
        return k;
    }

    internal static double SecurityStageTarget(World w)
    {
        double lo = (double)Government.MilitaryStageMin / Government.MilitaryLawStages, hi = (Government.MilitaryLawStages - 1.0) / Government.MilitaryLawStages;
        return lo + (hi - lo) * SecurityShare(w);
    }

    private static Stance ChooseStance(World w) => ChooseStance(w, out _);

    /// <summary>AI の不穏＝大衆の層の不満度の平均 D̄（Politics.AvgMassDiscontent）。
    /// ChooseStance と社会保障の床の 2 か所が同じ関数を呼ぶ。</summary>
    internal static double UnrestOf(World w)
        => Politics.AvgMassDiscontent(w);

    internal static Stance ChooseStance(World w, out StanceBreakdown bd)
    {
        var doctrine = DoctrineFrom(w);
        double indRoom = IndustrializationRoomTarget * w.EquipmentReturnShare();
        double unrest = UnrestOf(w);
        double fiscalNeed = FiscalStressOf(w);

        double famine = Math.Max(0, 1.0 - w.FoodFill);
        double uMod = UModIndRoomWeight * indRoom + UModUnrestWeight * unrest;
        double uInd = UIndRoomWeight * indRoom;
        double uWel = UWelUnrestWeight * unrest + UWelFamineWeight * famine;
        double uFis = UFisWeight * fiscalNeed;
        double tension = w.Diplomacy is { } dip && w.SelfPower is { } sp ? dip.MaxTension(sp) : 0;
        double colonyUnits = w.SelfPower?.ColonyMassUnits() ?? 0;
        double colonyDefense = ColonyDefenseWeight * w.Coef.ColoniesForFullColonial
                             * Math.Min(1.0, colonyUnits / Math.Max(1.0, w.Coef.ColoniesForFullColonial));
        double survival = 0;
        string threatFrom = "-"; double threatRatio = 0;
        if (w.Diplomacy is { } dipS && w.SelfPower is { } spS)
        {
            double maxReach = 0;
            foreach (var q in dipS.Powers)
                if (q != spS && q.Nation is not null)
                {
                    double nextMax = Math.Max(maxReach, dipS.FrontPush(q, spS, w.Coef));
                    if (nextMax != maxReach) threatFrom = q.Name;
                    maxReach = nextMax;
                }
            double ratio = maxReach / Math.Max(1e-9, spS.LandPower);
            threatRatio = ratio;
            if (ratio > w.Coef.SurvivalThreatRatio)
            {
                survival = w.Coef.SurvivalMilitaryWeight * PoliticalQuantities.ClampOr(ratio - w.Coef.SurvivalThreatRatio, 0, SurvivalRatioCap, 0);
                survival *= 1.0 - (1.0 - PoliticalQuantities.Clamp01(w.Coef.SurvivalThreatRatio / ratio));
            }
        }
        double militaristBase = (doctrine == Doctrine.Militarist ? MilitaristBaseUtility : 0.0) * (1.0 - PoliticalQuantities.Clamp01((fiscalNeed - MilitaristEscapeThreshold) / MilitaristEscapeThreshold));
        double tensionTerm = TensionUtilityWeight * PoliticalQuantities.Clamp01(tension / TensionNormalizer);
        double uMil = militaristBase + tensionTerm + colonyDefense + survival;

        double revolt = Politics.AvgMassMilitancy(w) * (1.0 - w.Legitimacy);
        uWel += w.Coef.StanceRevoltWelfare * revolt;
        uMil += w.Coef.StanceRevoltCoercion * revolt;
        uFis += w.Coef.StanceDrawdownFiscal * w.GdpDrawdown.Value;

        switch (doctrine)
        {
            case Doctrine.Industrialist: uInd *= IndustrialistIndBias; uMod *= IndustrialistModBias; break;
            case Doctrine.Modernizer: uMod *= ModernizerModBias; uWel *= ModernizerWelBias; break;
        }

        Stance best = Stance.Modernize; double bestU = uMod;
        if (uInd > bestU) { best = Stance.Industrialize; bestU = uInd; }
        if (uWel > bestU) { best = Stance.Welfare; bestU = uWel; }
        if (uFis > bestU) { best = Stance.Fiscal; bestU = uFis; }
        if (uMil > bestU) { best = Stance.Militarize; bestU = uMil; }
        bd = new StanceBreakdown(uMod, uInd, uWel, uFis, uMil, militaristBase, tensionTerm, colonyDefense, survival, tension, threatFrom, threatRatio);
        return best;
    }

    private static void RaiseWomenRights(NationPolicy p, WomenRightsLaw to)
    { if (to > p.WomenRights) p.WomenRights = to; }

    internal static void DecideModernLaws(World w, NationPolicy p)
    {
        bool atWar = w.Diplomacy is { } dip && w.SelfPower is { } sp && dip.AtWarAny(sp);
        if (w.Coef.RebelArmsMarketEnabled > 0) p.CivilianArmsBan = w.Suffrage < Suffrage.AdultMale;
        var csTop = w.ConscriptionLaw == ConscriptionLaw.Universal || Government.UniversalConscriptionOpen(w) ? ConscriptionLaw.Universal : ConscriptionLaw.Selective;
        double armyShare = ArmyShareOrNaN(w);
        if (!atWar && w.ConscriptionPreWar >= 0) p.ConscriptionLaw = w.ConscriptionLaw;
        else if (armyShare >= ConscriptionRaiseShare || (atWar && w.Mobilized)) p.ConscriptionLaw = csTop;
        else if (!atWar && armyShare >= 0) p.ConscriptionLaw = ConscriptionLowerTarget(w.ConscriptionLaw, armyShare, p.ConscriptionLaw);
        else if (atWar && p.ConscriptionLaw < w.ConscriptionLaw) p.ConscriptionLaw = w.ConscriptionLaw;
        if (w.Suffrage >= Suffrage.AdultMale) p.SecretBallot = SecretBallotLaw.Secret;
        if (AntitrustTargetFromBoard(w) is { } antiTarget)
            p.Antitrust = antiTarget;
        {
            var mwChosen = MinimumWageTargetFromFloor(w);
            if (mwChosen is { } mwTarget)
                p.MinimumWage = mwTarget;
        }
        if (w.Polity == Polity.ProletarianDictatorship)
        {
            p.NationalizeRailways = p.NationalizeMines = p.NationalizeMilitary = p.NationalizeOil
                = p.NationalizeElectricity = p.NationalizeAll = true;
        }
        else if (w.GoverningParty == (int)Parliament.Party.Socialist)
            p.NationalizeRailways = p.NationalizeElectricity = true;

        {
            int immWant = (int)p.ImmigrationRestriction;
            // (1449) 締める条件の左辺＝この四半期の越境の計画の流入 D（上限で縮める前・World.LastImmigrationDemand・MultiNationSim.MigrateBetweenNations が毎四半期に書く）。
            //   縮める前の量を読む＝実際に移った量は作りの上で上限の和を超えない・技師の招聘は上限を通らないので入れない。
            //   (1＋失業) は掛けない＝上限の職の空き（JobRoom）が同じ労働の市場の過不足を読む（思想⑨）。両辺とも千人/四半期。
            double inflow = w.LastImmigrationDemand;
            if (w.ImmigrationRestriction != ImmigrationLaw.Closed && inflow > 0 && double.IsFinite(inflow))
            {
                // (1458) 段の目標＝法の率 1 の越境の上限の州の和 R（Territory.CrossBorderRecvCap・今の法に依らない＝Selective が立った次の四半期に同じ D で Closed へ連ならない）と D を比べる。
                //   D≦R は Open・D×選別の率≦R は Selective・他は Closed。目標は下げない（作者裁定 F5 2026-09-28：開くのは資本の要求か外圧だけ）。
                double capOpen = 0;
                foreach (var r in w.Regions)
                {
                    double rc = Territory.CrossBorderRecvCap(r, w.Coef, 1.0);
                    if (rc > 0) capOpen += rc;   // NaN の上限は 0 の側へ（移民の段の fail-closed と同じ向き）
                    if (capOpen >= inflow) break;   // Open が決まったら打ち切る（比べだけ）
                }
                int lawTarget = capOpen >= inflow ? (int)ImmigrationLaw.Open
                              : new Share(capOpen / inflow) >= w.Coef.ImmigrationSelectiveFrac ? (int)ImmigrationLaw.Selective   // R÷D（上限で入れられる割合）を型のまま比べる
                              : (int)ImmigrationLaw.Closed;
                immWant = System.Math.Max(immWant, lawTarget);
            }
            StepLawToward(w, PolicyAxis.ImmigrationRestriction, (int)p.ImmigrationRestriction, immWant, (int)ImmigrationLaw.Closed,
                v => p.ImmigrationRestriction = (ImmigrationLaw)v);

            if (w.Polity != Polity.ProletarianDictatorship)
            {
                int relWant = DoctrineFrom(w) switch
                {
                    Doctrine.Modernizer => (int)StateReligionLaw.ReligiousFreedom,
                    Doctrine.Industrialist => (int)StateReligionLaw.InnerFreedom,
                    _ => (int)p.StateReligion,
                };
                relWant = System.Math.Max(relWant, System.Math.Min((int)p.StateReligion, (int)StateReligionLaw.ReligiousFreedom));
                StepLawToward(w, PolicyAxis.StateReligion, (int)p.StateReligion, relWant, (int)StateReligionLaw.ReligiousFreedom,
                    v => p.StateReligion = (StateReligionLaw)v);
            }
        }
    }

    public static void DecideElection(World w)
    {
        var c = w.Coef;
        if (w.PendingElection is not { } ev) return;
        double margin = w.ElectionMargin;
        if (!(margin > 0)) margin = 0;
        double danger = 0;
        if (c.NoConfidenceThreshold > 1e-9 && w.GoverningParty is >= 0 and < 3)
        {
            double share = w.VoteShares[w.GoverningParty];
            double d = 1.0 - (share - c.NoConfidenceThreshold) / c.NoConfidenceThreshold;
            if (d > 1.0) d = 1.0;
            if (!(d > 0)) d = 0;
            danger = d;
        }
        double stress = FiscalStressOf(w);
        if (!(stress >= 0)) stress = 1.0;
        if (stress > 1.0) stress = 1.0;
        double spent = w.MandateSpent;
        if (!(spent > 0)) spent = 0;
        double lever = danger * (1.0 - stress) / (1.0 + spent);
        if (lever > 1.0) lever = 1.0;
        if (!(lever >= AiElectionMinPush)) { w.ResolveElection(-1, 0); return; }
        int bloc = DoctrineFrom(w) switch { Doctrine.Industrialist => 1, Doctrine.Modernizer => 2, _ => 0 };
        int bestK = -1; double bestU = 0;
        for (int k = 0; k < ev.AgendaIdeologies.Length; k++)
        {
            var (trad, modern, mass, net) = PolicyPreferences.Stance(w, ev.AgendaAxes[k], ev.AgendaIncrease[k]);
            double align = bloc == 0 ? trad : bloc == 1 ? modern : mass;
            if (PoliticalQuantities.FamilyOf(ev.AgendaIdeologies[k]) == w.GoverningParty) align += AiElectionIncumbentAffinity;
            if (!(align > 0)) continue;
            double price = net < 0 ? -net : 0;
            if (!(price <= margin)) continue;
            double afford = margin > 1e-9 ? 1.0 - price / margin : (price > 0 ? 0 : 1.0);
            if (!(afford > 0)) continue;
            double u = align * afford;
            if (u > bestU) { bestU = u; bestK = k; }
        }
        if (bestK < 0) { w.ResolveElection(-1, 0); return; }
        w.ResolveElection(ev.AgendaIdeologies[bestK], lever);
    }


    internal static bool GoldWishFromBoard(World w) => w.MonetaryLaw == MonetaryStandardLaw.Gold || PoliticalQuantities.AvgLiteracy(w, coreOnly: true) > GoldLiteracyLine;

    internal static double HomeUrbanShare(World w)
    {
        double total = 0, urban = 0;
        foreach (var r in w.Regions)
        {
            if (r.Tier == RegionTier.Colonial) continue;
            total += r.SumPopulation(); urban += r.SumUrbanPopulation();
        }
        return total > 1e-9 ? urban / total : 0.0;
    }

    internal static AntitrustLaw? AntitrustTargetFromBoard(World w)
    {
        double u = HomeUrbanShare(w);
        if (u > TrustbustUrbanLine) return AntitrustLaw.Trustbust;
        if (u > AntitrustUrbanLine) return w.Antitrust >= AntitrustLaw.CartelBan ? null : AntitrustLaw.CartelBan;
        return null;
    }

    internal static MinimumWageLaw? MinimumWageTargetFromFloor(World w)
    {
        var cost = w.Cost;
        var h = MinimumWageFloor.ReadHomeLabor(w, cost);
        double u = h.Unemployment;
        var cur = w.MinimumWage;
        double bCur = double.NaN, bNext = double.NaN;
        if (u >= MinimumWageUnempLowerLine && cur > MinimumWageLaw.None) bCur = MinimumWageFloor.BindShare(h, cur, cost);
        if (u < MinimumWageUnempRaiseLine && cur < MinimumWageLaw.Sufficiency) bNext = MinimumWageFloor.BindShare(h, cur + 1, cost);
        return MinimumWageFloorWant(cur, u, bCur, bNext);
    }

    internal static MinimumWageLaw? MinimumWageFloorWant(MinimumWageLaw cur, double unemployment, double bindCur, double bindNext)
    {
        if (double.IsNaN(unemployment)) return null;
        if (cur > MinimumWageLaw.None && unemployment >= MinimumWageUnempLowerLine && bindCur >= MinimumWageBindLowerMin) return cur - 1;
        if (cur < MinimumWageLaw.Sufficiency && unemployment < MinimumWageUnempRaiseLine && bindNext >= 0 && bindNext <= MinimumWageBindRaiseMax) return cur + 1;
        return cur;
    }

    public void DecideQuarter(World w)
    {
        bool goldWish = GoldWishFromBoard(w);
        w.Policy.MonetaryTarget = goldWish ? 2 : 1;
        w.Policy.CapitalControlTarget = w.SpecieCoverRatio() < w.Coef.GoldCoverMin.Value;
        if (w.SelfPower is { } mSelf && w.Diplomacy is { } mDip)
        {
            bool mAtWar = mDip.AtWarAny(mSelf);
            double mLosing = 0;
            double mScale = mAtWar ? mDip.WarScale(mSelf, w.Coef, out mLosing) : 0;
            if (!mAtWar) w.Mobilized = false;
            else if (mScale >= MobilizeOutmatchRatio || mLosing > MobilizeLosingScore) w.Mobilized = true;
            else if (mScale < 1.0 / MobilizeOutmatchRatio && !(mLosing > 0)) w.Mobilized = false;
            if (Instruments.On) Instruments.Mobilization(w, mAtWar, mScale, mLosing);
        }
        Apply(w, ChooseStance(w));
        if (!w.OnGoldStandard
            && Fiscal.CurrencyMemoryBroken(w.CumulativeDevaluation, w.NominalGdpPerMonth.Value, w.Coef.CurrencyMemoryLineOfMonthlyGdp)
            && w.NoDevaluationMonths >= w.Coef.CurrencyReformCalmMonths)
            w.RequestCurrencyReform(w.ExchangeRate);
        ReactProtectiveTariff(w);
        SetNavalUpkeepShare(w);
        TryBuildFacility(w);
    }

    internal static void RelieveOpulence(World w)
    {
        if (w.SelfPower is null) return;
        double buffer = OpulenceLineOf(w);
        if (!(buffer > 1e-9) || w.Treasury.Value <= buffer) return;
        double mul = Math.Max(OpulenceTaxFloor, buffer / w.Treasury.Value);
        mul = 1.0 - (1.0 - mul);
        var p = w.Policy;
        p.IncomeTaxTarget *= mul; p.PollTaxTarget *= mul;
        p.LandTaxTarget *= mul; p.ProgressiveTaxTarget *= mul; p.TariffTarget *= mul;
    }
    internal const double OpulenceBufferQuarters = 8.0;
    private const double OpulenceTaxFloor = 0.25;

    private double[]? _importEma;
    private void ReactProtectiveTariff(World w)
    {
        if (w.ImportsByGood is not { } imp) return;
        if (_importEma is not { } ema || ema.Length != imp.Length)
        {
            _importEma = (double[])imp.Clone();
            return;
        }
        double floor = (AiTariffImportFloorShare * w.NominalGdpPerMonth).Value;
        bool surge = false;
        for (int g = 0; g < imp.Length; g++)
        {
            double cur = imp[g], prev = ema[g];
            ema[g] = PoliticalQuantities.Toward(prev, cur, w.Coef.AiTariffEmaRate);
            if (surge) continue;
            if (!(cur > floor)) continue;
            if (!(prev > 1e-9)) continue;
            if (!(cur > prev * AiTariffSurgeRatio)) continue;
            if (!DomesticMarginNegative(w, g)) continue;
            surge = true;
        }
        if (!surge)
        {
            if (w.Coef.AiTariffRelaxation > 0 && w.Policy.TariffTarget > 0)
                w.Policy.TariffTarget = System.Math.Max(0, w.Policy.TariffTarget - w.Coef.TariffReactionMax * w.Coef.AiTariffRelaxation);
            return;
        }
        double want = System.Math.Min(1.0, w.Tariff + w.Coef.TariffReactionMax);
        if (want > w.Policy.TariffTarget) w.Policy.TariffTarget = want;
    }

    private static bool DomesticMarginNegative(World w, int goodId)
    {
        double num = 0, den = 0;
        foreach (var rg in w.Regions)
        {
            foreach (var pr in rg.Producers)
                if (pr.GoodId == goodId && !pr.Bankrupt)
                {
                    double sc = Math.Max(0, pr.Scale);
                    num += pr.SmoothedMargin * sc; den += sc;
                }
        }
        return den > 1e-9 && num < 0;
    }

    internal static void SetNavalUpkeepShare(World w)
    {
        if (w.SelfPower is not { } sp || w.Diplomacy is null) return;
        double share = ArmyShape.NavalSpendShareOf(sp);
        if (!(share >= 0)) return;
        var p = w.Policy;
        double total = PoliticalQuantities.Clamp01(p.ArmyUpkeepTarget + p.NavyUpkeepTarget);
        p.NavyUpkeepTarget = total * share;
        p.ArmyUpkeepTarget = total - p.NavyUpkeepTarget;
    }


    public readonly record struct FacilityBuildValue(double Score, double Excess, bool WorldOpened, double Signal = double.NaN);   // (1966) Signal＝州×財の儲けの信号の率 s（失業を掛ける前）・(1985) c285fo 埋まりを掛ける前の点数の欄は消した（点数に埋まりを掛けない＝点数と同じ値）

    public static FacilityBuildValue FacilityBuildScore(World w, Region rg, Producer pr) => FacilityBuildScore(w, rg, pr, null, null, null);

    internal static FacilityBuildValue FacilityBuildScore(World w, Region rg, Producer pr, RootSupply? rs) => FacilityBuildScore(w, rg, pr, rs, null, null);

    /// <summary>(1966) c281ss 州×財の集めに数える作り手＝同じ財・倒産でない・席（Scale）が正・家内工業の行でない。席の道の州の席の工場では FactoryEquipment.SignalCounts と同じ母集合・器の外の個体（RGO ほか＝Scale は棟）も同じ口で足す。</summary>
    private static bool BuildSignalCounts(Producer q) => !q.Bankrupt && q.Scale > 0 && q.RecipeName != Simulation.HouseholdRecipeName;

    /// <summary>(1966) c281ss 州の財ごとの集め（儲け π＝LastRevenue−LastCost を FactoryEquipment.SignalAdd で足す）を <paramref name="cells"/> へ作り直す（TryBuildFacility が州ごとに 1 回）。
    /// (1971) c282ns 集めは席の道の作り手だけ（器の外の個体は候補ごとの限界の率＝<see cref="NonSeatMarginalRate"/>）。同じ周で POP ごとの器の外の組（<see cref="NonSeatPool"/>）を <paramref name="pools"/> へ作る。</summary>
    private static void BuildSignalCells(World w, Region rg, FactoryEquipment.SignalAcc[] cells, NonSeatPool[] pools)
    {
        System.Array.Clear(cells);
        System.Array.Clear(pools, 0, rg.Pops.Count);
        long nAdd = 0;   // (1986) c285cl 計算量の台帳：器の外の作り手を組に足した回数（周の最後に 1 回だけ台帳へ・熱い周に書き込みを足さない）
        foreach (var q in rg.Producers)
        {
            if (q.GoodId >= 0 && q.GoodId < cells.Length && BuildSignalCounts(q) && FactoryEquipment.SeatUnits(q, w.Coef, rg.SlotsPlaced)) FactoryEquipment.SignalAdd(ref cells[q.GoodId], q, q.LastRevenue - q.LastCost);
            if (NonSeatLaborWeighs(q, w.Coef, rg)) { NonSeatPoolAdd(ref pools[q.LaborPopIndex], w, rg, q); nAdd++; }
        }
        var cost = w.Cost; cost[CostLedger.NonSeatPoolAdds] += nAdd; cost[CostLedger.NonSeatPoolScans] += rg.Producers.Count;   // (1986) c285cl 計算量の台帳（診断）
    }

    /// <summary>(1980) c284nv POP ごとの器の外の組＝W（重み LaborWeight×Scale の和）・WV（重み×v の和）・V（起きている作り手の v の和）・N（起きている作り手の数＝エンジンの laborCount の写し）。
    /// TryBuildFacility の局所の配列か、公の口のその場の 1 周だけで作る（保存しない・状態ではない）。</summary>
    internal struct NonSeatPool { public double W, WV, V; public int N; }

    /// <summary>(1980) c284nv 器の外の作り手 q を組に足す。眠り（EconomyStep.SleepState＝1＝エンジンの環が数えない・Scale 0 で重み 0）は足さない。</summary>
    private static void NonSeatPoolAdd(ref NonSeatPool p, World w, Region rg, Producer q)
    {
        if (EconomyStep.SleepState(rg, q, w.Coef) == 1) return;
        double wq = q.LaborWeight * q.Scale;
        double vq = NonSeatValue(w, rg, q);
        p.W += wq; p.WV += wq * vq; p.V += vq; p.N++;
    }

    /// <summary>(1971) c282ns 州の POP の労働を重みで分ける器の外の作り手（EconomyStep.cs の prodW と laborTotalW の母集合の写し）＝労働の財でない・席の道でない・〈倒産かつ席になる工場〉でない・POP の番号が州の中。
    /// 眠りの作り手（EconomyStep.SleepState が眠りを返すのは Scale＝0 かつ Output＝0 の時だけ）は重み LaborWeight×Scale が 0＝数えても W は engine の laborTotalW と同じ。</summary>
    private static bool NonSeatLaborWeighs(Producer q, Coefficients c, Region rg)
        => q.LaborPopIndex >= 0 && q.LaborPopIndex < rg.Pops.Count && !Catalog.IsLaborGood(q.GoodId)
           && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q));

    /// <summary>(1971) c282ns 器の外の作り手 q の 1 人あたりの月の付加価値 v＝1 人あたりの能力×採算×(値段−mc)。
    /// 1 人あたりの能力＝前の月の Capacity÷HeadsLastMonth（＝Productivity×その月の倍率〔boost×収穫×鉱床の品位×土地の逓減・発見の門を含む〕・EconomyStep の能力の式の控え）。
    /// 頭数の控えが 0（Scale 0・眠り・未だ月を通っていない）なら Productivity×発見の門（倍率の他の因子は 1＝席 0 の見積もり SeatZeroOrderBase と同じ近似）。倒産は産出 0＝v＝0。非有限・負は 0。
    /// (1996) c287fi 頭数の控えが正の枝は 1 人あたりの能力に前の月の投入の充足 LastInputFill を掛ける＝エンジンの産出の目標（SupplyTargetAt＝能力×LastInputFill×採算）と同じ 1 人あたりの量（Capacity は投入の不足の前の量）。
    /// 頭数の控えが正⇔その月に能力の式を通った（眠りでない）⇔LastInputFill がその月に書かれた。控えが 0 の枝は他の倍率と同じく 1 の近似のまま（眠りの充足は書かれず古い値）＝新しい場合分けは足さない。
    /// 限界と平均：投入は州の配り率 ration で全ての買い手に同じ割合で配られる＝新しい 1 棟の足しの需要も同じ率で満たされる（1 次）＝限界の充足＝平均の充足。1 棟の需要が配り率を下げる 2 次の分は読まない。</summary>
    private static double NonSeatValue(World w, Region rg, Producer q)
    {
        if (q.Bankrupt || q.GoodId < 0 || q.GoodId >= rg.Markets.Length) return 0.0;
        var c = w.Coef;
        double price = rg.Markets[q.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(q, rg, c, w) + EconomyStep.InputCostPerUnit(q, rg, rg, c);
        double perHead = q.HeadsLastMonth > 0 ? q.Capacity / q.HeadsLastMonth * q.LastInputFill : q.Productivity * Discovery.Gate(rg, q);
        double v = perHead * EconomyStep.ProfitFactor(q, price, mc, c) * (price - mc);
        return double.IsFinite(v) && v > 0 ? v : 0.0;
    }

    /// <summary>(1980) c284nv 公の口（集めの配列なし）の組＝候補 <paramref name="pr"/> の POP の器の外の組（その州の作り手を 1 周）。</summary>
    private static NonSeatPool NonSeatPoolOf(World w, Region rg, Producer pr)
    {
        var p = default(NonSeatPool);
        long nAdd = 0;   // (1986) c285cl 計算量の台帳：公の口の周で組に足した回数
        foreach (var q in rg.Producers)
            if (q.LaborPopIndex == pr.LaborPopIndex && NonSeatLaborWeighs(q, w.Coef, rg)) { NonSeatPoolAdd(ref p, w, rg, q); nAdd++; }
        var cost = w.Cost; cost[CostLedger.NonSeatPoolAdds] += nAdd; cost[CostLedger.NonSeatPoolScans] += rg.Producers.Count;   // (1986) c285cl 計算量の台帳（診断）
        return p;
    }

    /// <summary>(1966) c281ss 国営の建設の点数の元＝州×財の儲けの信号の率 s（1 席・1 か月の超過の儲け÷席の値段）。
    /// 席のある財＝SignalExcess(集め, P, h)÷(Σ席×P)。席 0 の財（SignalExcess が NaN）＝((値段−mc)×1 席の能力×採算−h×P)÷P（1 席の能力×採算＝EconomyStep.SeatZeroOrderBase・倍率 1・−1 なら 0）。
    /// h＝国債の利回りの月の率・P＝席の値段（計器 capvan と同じ）。P が正でなければ NaN（選ばれない）。
    /// (1971) c282ns 候補が器の外（席の道でない＝RGO・採掘・置く前の州）なら 1 棟の限界の率（<see cref="NonSeatMarginalRate"/>・<paramref name="pool"/>＝候補の POP の組）。</summary>
    private static double BuildSignalRate(World w, Region rg, Producer pr, in FactoryEquipment.SignalAcc cell, in NonSeatPool pool)
    {
        var c = w.Coef;
        double seatP = FactoryEquipment.BundlesPerSlot(pr, c) * EconomyStep.BundleCost(rg, c) * (1.0 + c.ConstructionLaborWageFrac);
        if (!(seatP > 0)) return double.NaN;
        double hMonth = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, in pool);
        double e = FactoryEquipment.SignalExcess(in cell, seatP, hMonth);
        if (!double.IsNaN(e)) return e / (cell.Seats * seatP);
        double price = rg.Markets[pr.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(pr, rg, c, w) + EconomyStep.InputCostPerUnit(pr, rg, rg, c);
        double cap1 = EconomyStep.SeatZeroOrderBase(pr, rg.SlotsPlaced, Discovery.Gate(rg, pr), 1.0, EconomyStep.ProfitFactor(pr, price, mc, c));
        if (!(cap1 >= 0)) cap1 = 0.0;
        return ((price - mc) * cap1 - hMonth * seatP) / seatP;
    }

    /// <summary>(1971) c282ns 器の外の個体の 1 棟の限界の率 s＝(ΔV−h×(u×P))÷(u×P)（u×P＝1 棟の値段・u＝1 棟が買う材料の束の席）。
    /// ΔV＝1 棟で州の付加価値が増える量（州の能力の式＝人数×取り分×1 人あたりの能力・取り分はエンジンの式 W＞Eps ? 重み÷W : 1÷N〔EconomyStep.cs の fraction〕）。
    /// (1980) c284nv 同じ POP の器の外の相手の取り分の減りを引く（POP の労働は取り分の和 1）＝ΔV＝人数×(Δf_B×v_B−L)×rk（v＝<see cref="NonSeatValue"/>）・
    /// Δf_B＝sh1−sh0（sh0＝w0＞Eps ? a÷w0 : 1÷N・sh1＝w0＋d＞Eps ? (a＋d)÷(w0＋d) : 1÷N・a＝重み×s0・d＝重み×ΔS・N＝起きている作り手の数〔B を含む〕）・
    /// L＝相手の減りの価値＝G(w0)−G(w0＋d)・G(t)＝t＞Eps ? WV_o÷t : V_o÷N（WV_o・V_o＝組から B の分を引いた和）＝人数×Δf×(v_B−v̄)（v̄＝減りで重みを付けた相手の平均）と同じ量・v̄ の割り算はしない。
    /// 相手がいない（N＝1・W＝0）なら Δf＝0＝ΔV＝0（エンジンは B に全員分を既に配っている＝旧の〈W＝0 なら旧の取り分 0＝全員分〉の枝を消した）。v_B＜v̄ なら ΔV は負のまま（0 で切らない＝新しい下限を作らない）。
    /// ΔS＝1 棟で実際に増える Scale：席になる工場（置く前の州・Eligible）は完成で Scale に u を足す（World の完成の処理）＝ΔS＝u・取り分の前後は今の Scale の上。
    /// それ以外（RGO ほか）は完成が BuiltScale（Scale の下限）を上げるだけ＝(1975) c283ns ΔS＝max(0, F1−T0)（F1＝床の後・T0＝棟の無い時にエンジンが寄せる目標＝max(今の下限, 民間の目標)＝<see cref="NonSeatScaleTarget"/>）・
    /// 取り分の前後は T0 の上（a＝重み×T0・W0＝W＋重み×(T0−Scale)＝追いつきの途中の分を二重に数えない）・Scale は月に k ずつ寄る＝ΔV に k÷(k＋h) を掛けて永続の流れの尺へ直す。
    /// 候補が W に入らない（労働の財は取り分が Scale に依らない・〈倒産かつ席になる工場〉・POP の外）なら ΔV＝0（s＝−h）。</summary>
    private static double NonSeatMarginalRate(World w, Region rg, Producer pr, double seatP, double hMonth, in NonSeatPool pool)
    {
        var c = w.Coef;
        double unitP = FactoryEquipment.SeatsOfBundles(pr, c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(pr.GoodId).Cost / EconomyStep.BundleRef(c)) * seatP;
        double dv = 0.0;
        if (NonSeatLaborWeighs(pr, c, rg))
        {
            double u = FactoryEquipment.UnitSeats(pr, c, rg.SlotsPlaced);
            double ds = u, s0 = pr.Scale, rk = 1.0;
            if (!FactoryEquipment.Eligible(pr))
            {
                var (_, f1, t0, k) = NonSeatScaleTarget(w, rg, pr, u);
                ds = Math.Max(0.0, f1 - t0); s0 = t0;
                rk = k + hMonth > 0 ? k / (k + hMonth) : 0.0;
            }
            double a = pr.LaborWeight * s0;
            double w0 = pool.W + pr.LaborWeight * (s0 - pr.Scale);
            double d = pr.LaborWeight * ds;
            double vB = NonSeatValue(w, rg, pr);
            double wvo = pool.WV - pr.LaborWeight * pr.Scale * vB, vo = pool.V - vB;   // 組から B の分を引く（組の足しと同じ積の順＝B だけの組なら 0 に戻る）
            int m = pool.N;
            double sh0 = w0 > NonSeatShareEps ? a / w0 : 1.0 / m;
            double sh1 = w0 + d > NonSeatShareEps ? (a + d) / (w0 + d) : 1.0 / m;
            double lost = (w0 > NonSeatShareEps ? wvo / w0 : vo / m) - (w0 + d > NonSeatShareEps ? wvo / (w0 + d) : vo / m);
            dv = rg.Pops[pr.LaborPopIndex].Size * ((sh1 - sh0) * vB - lost) * rk;
        }
        if (!double.IsFinite(dv)) dv = 0.0;
        return (dv - hMonth * unitP) / unitP;
    }

    /// <summary>(1975) c283ns EconomyStep の規模の更新（EconomyStep.cs の catSpeed・floor・scaleTarget の 3 行）の写し＝器の外の個体 q に 1 棟（u）が乗る前と後の Scale の下限と、棟の無い時の目標。
    /// F0＝今の下限 min(max(ScaleFloor, BuiltScale×(1−休止)), ScaleMax)・F1＝床の後（BuiltScale＋u）・T0＝clamp(1＋margin＋外挿, F0, ScaleMax)・K＝寄る速さ（RGO で魚でなければ ×RgoScaleSpeedFactor）。
    /// margin はエンジンと同じ式（補助の率×国の資金の割合×民間の持分を値段に乗せる・mc＞1e-9 の時だけ）・値段は市場の値段（エンジンはその月の清算の値段＝近似）。
    /// エンジンの式が変われば試験 StateBuildMarginalTests.N7 が赤＝この写しを直す。</summary>
    /// <summary>(1980) c284nv エンジンの取り分の式の分母の閾（EconomyStep.cs の Eps＝laborTotalW＞Eps の写し）。</summary>
    private const double NonSeatShareEps = 1e-9;

    internal static (double F0, double F1, double T0, double K) NonSeatScaleTarget(World w, Region rg, Producer q, double u)
    {
        var c = w.Coef;
        double catMax = c.ScaleMax, k = c.ScaleAdjustSpeed;
        if (q.IsRgo && q.GoodId != Catalog.FishId) k = c.ScaleAdjustSpeed * c.RgoScaleSpeedFactor;
        double f0 = Math.Min(Math.Max(c.ScaleFloor, q.BuiltScale * (1.0 - q.MothballFrac.Value)), catMax);
        double f1 = Math.Min(Math.Max(c.ScaleFloor, (q.BuiltScale + u) * (1.0 - q.MothballFrac.Value)), catMax);
        double price = rg.Markets[q.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(q, rg, c, w) + EconomyStep.InputCostPerUnit(q, rg, rg, c);
        double subEff = q.SubsidyRate.Value * w.FiscalFundingRatio.Value * (1.0 - World.StateProfitShare(q));
        double margin = mc > 1e-9 ? (price * (1.0 + subEff) - mc) / mc : 0;
        double t0 = Math.Clamp(1.0 + margin + (q.BuysLabor ? c.InvestExtrapolationWeight * (margin - q.SmoothedMargin) : 0.0), f0, catMax);
        return (f0, f1, t0, k);
    }

    internal static FacilityBuildValue FacilityBuildScore(World w, Region rg, Producer pr, RootSupply? rs, FactoryEquipment.SignalAcc[]? cells, NonSeatPool[]? pools)
    {
        if (pr.GoodId < 0 || pr.GoodId >= Catalog.RefPrices.Length || pr.GoodId >= rg.Markets.Length) return new(double.NaN, double.NaN, false);
        if (pr.RecipeName == Simulation.HouseholdRecipeName) return new(double.NaN, double.NaN, false);
        if (!(Discovery.Gate(rg, pr) > 0)) return new(double.NaN, double.NaN, false);
        double rp = Catalog.RefPrices[pr.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        if (!(rp > 1e-9)) return new(double.NaN, double.NaN, false);
        double eff = rg.Markets[pr.GoodId].Price / rp - 1.0;
        bool worldOpened = false;
        if (w.WorldGoodsPrices is { } wgp && pr.GoodId < wgp.Length)
        {
            double worldRel = wgp[pr.GoodId] / rp - 1.0 - w.Coef.TransportMargin;
            if (worldRel > eff) { eff = worldRel; worldOpened = true; }
        }
        double idle = 0;
        if (pr.LaborPopIndex >= 0 && pr.LaborPopIndex < rg.Pops.Count)
        {
            var lp = rg.Pops[pr.LaborPopIndex];
            if (lp.Size > 1e-9) idle = PoliticalQuantities.Clamp01(lp.UnemploymentRate.Value);
        }
        rs ??= new RootSupply(w);
        if (!rs.Of(pr)) return new(double.NaN, eff, worldOpened);
        FactoryEquipment.SignalAcc cell = default;   // (1966) c281ss 点数の元を値段の比 eff から州×財の儲けの信号の率 s へ替えた（eff は 0.05 の門・世界の値段・SmoothedMargin の門の水準の読みに残す）
        if (cells is not null && pr.GoodId < cells.Length) cell = cells[pr.GoodId];
        else foreach (var q in rg.Producers) if (q.GoodId == pr.GoodId && BuildSignalCounts(q) && FactoryEquipment.SeatUnits(q, w.Coef, rg.SlotsPlaced)) FactoryEquipment.SignalAdd(ref cell, q, q.LastRevenue - q.LastCost);   // (1971) c282ns 集めは席の道の作り手だけ
        var pool = FactoryEquipment.SeatUnits(pr, w.Coef, rg.SlotsPlaced) ? default : pools is not null && pr.LaborPopIndex >= 0 && pr.LaborPopIndex < rg.Pops.Count ? pools[pr.LaborPopIndex] : NonSeatPoolOf(w, rg, pr);   // (1971) 器の外の候補の POP の組（集めの配列が無い公の口はその場で 1 周）・(1980) W から組へ
        double sig = BuildSignalRate(w, rg, pr, in cell, in pool);
        double score = sig * (1.0 + FacilityBuildIdleWeight * idle);
        return new(score, eff, worldOpened, sig);   // (1985) c285fo 正の点数に埋まり FillOf を掛けない＝s が π（埋まりの低い工場は産出と収入が低い）と空いた席を含む分母で埋まりを既に読む（(1614)(1621) の掛けは二重計上）
    }

    private static void TryBuildFacility(World w)
    {
        if (w.SelfPower is null) return;
        if (!(w.FiscalFundingRatio.Value >= 1)) { if (Instruments.On) Instruments.AiBuildReturn(w, funding: true); return; }
        double buffer = FiscalBufferOf(w);
        double monthlyBuild = 0;
        var pendingRegion = new double[w.Regions.Count];
        double Pending(Region rg1, Producer pr1) { double u1 = FactoryEquipment.UnitSeats(pr1, w.Coef, rg1.SlotsPlaced); return Math.Max(0, World.StateGap(pr1.StateTarget, pr1.BuiltScale, u1)) / u1; }   // (1953) 国営の待ち＝不足÷1 棟の u（小数の棟）＝月の枠の数えと待ちの財の比で同じ式
        for (int ri0 = 0; ri0 < w.Regions.Count; ri0++)
        {
            var rg0 = w.Regions[ri0];
            foreach (var pr0 in rg0.Producers)
            {
                if (pr0.ConstructionLeft > 0)
                {
                    monthlyBuild += Calendar.PerDayToPerMonth(pr0.ConstructionPayPerDay);
                    monthlyBuild += World.ConstructionMaterialPerMonth(rg0, pr0, w.Coef);
                }
                double pw = Pending(rg0, pr0);
                if (pw > 0 && pr0.ConstructionLeft <= 0) { double e0 = NewFacilityOutlayPerMonth(w, rg0, pr0); monthlyBuild += e0 > 0 ? e0 : 0; }
                pendingRegion[ri0] += pw;
            }
        }
        double outlayCap = FacilityBuildOutlayShare * buffer;
        if (Instruments.On) Instruments.AiBuildEnter(w, outlayCap - monthlyBuild, buffer);
        if (monthlyBuild > outlayCap) { if (Instruments.On) Instruments.AiBuildReturn(w, funding: false); return; }
        var bestGr = new int[w.Regions.Count]; var bestScoreR = new double[w.Regions.Count]; for (int i = 0; i < bestGr.Length; i++) bestGr[i] = -1;
        // (1953) c278fb 待ちのある財を +1 棟の候補から外さず、点数に max(0, 1−待ち)（待ち＝その州のその財の不足÷1 棟の u）を掛ける＝傷みで不足が少し正の財も候補に残る（片方向の錠を避ける比例）・待ちが 1 棟以上なら 0＝選ばれない。
        var pendGood = new double[Catalog.Goods.Length];   // 今の州の財ごとの待ち（州ごとに作り直す）
        double PendFactor(int bri, int gid) => pendingRegion[bri] > 0 && gid >= 0 && gid < pendGood.Length ? Math.Max(0, 1.0 - pendGood[gid]) : 1.0;
        void Consider(int cri, int gid, double sc)
        {
            sc *= PendFactor(cri, gid);
            if (sc > bestScoreR[cri]) { bestScoreR[cri] = sc; bestGr[cri] = gid; }
        }
        int[]? oldGr = null; double[]? oldScoreR = null;   // 計器 aib_s の旧の選び（(1985) 埋まりを掛けた旧の規則の点数・FindFactory の絞りは新と同じ）＝Instruments.On の時だけ・世界へは返さない
        if (Instruments.On) { oldGr = new int[w.Regions.Count]; oldScoreR = new double[w.Regions.Count]; for (int i = 0; i < oldGr.Length; i++) oldGr[i] = -1; }
        var firstOf = new Producer?[Catalog.Goods.Length];
        var sigCells = new FactoryEquipment.SignalAcc[Catalog.Goods.Length];
        var pools = new NonSeatPool[0];   // (1971) c282ns 州の POP ごとの器の外の組（(1980) W・WV・V・N・州ごとに作り直す・足りなければ伸ばす）
        var rootSupply = new RootSupply(w);
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var rg = w.Regions[ri];
            if (pendingRegion[ri] > 0)
            {
                // (1951) 待ちのある州を丸ごと外す旧の道は消した
                System.Array.Clear(pendGood);
                foreach (var pq in rg.Producers) if (pq.GoodId >= 0 && pq.GoodId < pendGood.Length) pendGood[pq.GoodId] += Pending(rg, pq);
            }
            bool vac = FactoryEquipment.SeesVacancy(w.Coef, rg);   // (1614) 置き済みの州＝財の点数は建てる先の個体（FindFactory）の点数に限る・(1985) 点数に埋まりは掛けない（計器 aib_s の旧の選びだけが埋まりを掛けた旧の規則を数える）
            if (pools.Length < rg.Pops.Count) pools = new NonSeatPool[rg.Pops.Count];
            BuildSignalCells(w, rg, sigCells, pools);   // (1966) c281ss 州×財の儲けの集め（州ごとに 1 回）
            if (oldGr is not null) Instruments.NsrateRegion(w, rg);   // (1980) c284nv nsrate_s：計器の州ごとの集めを消す（計器は州で 1 回だけ作り手を回る・Instruments.On は環の前の 1 回の読み〔oldGr〕を使う＝二重読みの番人）
            System.Array.Clear(firstOf);
            foreach (var pr in rg.Producers)
            {
                if (pr.GoodId >= 0 && pr.GoodId < firstOf.Length) firstOf[pr.GoodId] ??= pr;
                if (pr.Bankrupt) continue;   // (1957) c279fb 工事中の作り手も +1 棟の候補（選ばれたら目標だけ上げる・次の工事は今の工事の完成の後）
                if (pr.GoodId < 0 || pr.GoodId >= Catalog.Goods.Length) continue;
                if (Catalog.Goods[pr.GoodId].Tier == GoodTier.Service) continue;
                var val = FacilityBuildScore(w, rg, pr, rootSupply, sigCells, pools);
                if (double.IsNaN(val.Score))
                {
                    if (Instruments.On && val.Excess > FacilityBuildMinMargin) Instruments.AiBuildRootDropped(w, pr.GoodId, rootSupply.Blocker);
                    continue;
                }
                if (oldGr is not null && !FactoryEquipment.SeatUnits(pr, w.Coef, rg.SlotsPlaced)) Instruments.NsrateRow(w, rg, pr);   // (1980) c284nv nsrate_s：器の外の候補の旧と新の率（計器が自分で数える）
                double eff = val.Excess;
                bool worldOpened = val.WorldOpened;
                if (eff > FacilityBuildMinMargin)
                {
                    var chain = ProductionDiag.ExplainCost(w, rg, firstOf[pr.GoodId]!);
                    int starved = -1; double minFill = AiChainStarvedFill;
                    foreach (var it in chain.Items)
                        if (!it.IsLabor && it.Qty > 1e-9 && it.Fill < minFill) { minFill = it.Fill; starved = it.GoodId; }
                    if (starved >= 0 && starved < Catalog.Goods.Length && starved < Catalog.RefPrices.Length
                        && Catalog.Goods[starved].Tier != GoodTier.Service
                        && World.FindFactory(rg, starved) is { Bankrupt: false } upstream && Discovery.Gate(rg, upstream) > 0
                        && rootSupply.Of(upstream))
                    {
                        double us = BuildSignalRate(w, rg, upstream, in sigCells[starved], upstream.LaborPopIndex >= 0 && upstream.LaborPopIndex < rg.Pops.Count ? pools[upstream.LaborPopIndex] : default(NonSeatPool)) * (1.0 + (1.0 - minFill));   // (1966) c281ss 上流の口の元は上流の財の州×財の信号の率 s（下流の不足→上流の値段と儲け→上流の信号の順＝反証の中・本線の Score と同じ尺）
                        if (oldGr is not null && (vac ? us * FactoryEquipment.FillOf(upstream) : us) * PendFactor(ri, starved) is var uo && uo > oldScoreR![ri]) { oldScoreR[ri] = uo; oldGr[ri] = starved; }   // (1985) 計器の旧の選び＝(1614)(1621) の旧の規則（上流の口に建てる先の埋まりを掛ける・待ちの比は掛ける）＝世界へは返さない
                        Consider(ri, starved, us);
                    }
                }
                if (!(eff > FacilityBuildMinMargin)) continue;
                if (!worldOpened && !(pr.SmoothedMargin > 0)) continue;
                if (Instruments.On && Catalog.FactorySpec(pr.GoodId).Cost > buffer) Instruments.AiBuildOverCap(w, pr.GoodId);
                if (vac && !ReferenceEquals(World.FindFactory(rg, pr.GoodId), pr)) continue;   // (1614) 棟は FindFactory の個体に載る＝その個体の点数だけが財を選ぶ
                if (oldGr is not null && (val.Score > 0 && vac ? val.Score * FactoryEquipment.FillOf(pr) : val.Score) * PendFactor(ri, pr.GoodId) is var so && so > oldScoreR![ri]) { oldScoreR[ri] = so; oldGr[ri] = pr.GoodId; }   // (1985) 計器の旧の選び＝(1614)(1621) の旧の規則（正の点数に埋まりを掛ける・絞りの後・待ちの比は掛ける）＝世界へは返さない
                Consider(ri, pr.GoodId, val.Score);
            }
        }
        if (oldGr is not null)   // 計器の読み（確保した時の On のまま＝On の読みを増やさず、途中で On が変わっても確保と使用がずれない）
        {
            for (int ri = 0; ri < w.Regions.Count; ri++)
            {
                if (oldGr[ri] >= 0 || bestGr[ri] >= 0) Instruments.AiBuildPick(w, w.Regions[ri], oldGr[ri], bestGr[ri], pendingRegion[ri] > 0);
                if (bestGr[ri] < 0) continue;
                var bq = World.FindFactory(w.Regions[ri], bestGr[ri]);
                Instruments.AiBuildBest(w, bestGr[ri], bq is not null && !rootSupply.Of(bq));
            }
        }
        List<(int Region, Producer P, double Est)>? raised = null;   // 計器：上げた 1 棟（着工したかは輪の後に読む）
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            if (bestGr[ri] < 0) continue;
            if (monthlyBuild > outlayCap) break;
            var bp = World.FindFactory(w.Regions[ri], bestGr[ri]);
            if (bp is null) continue;
            int target1 = Math.Max(bp.StateTarget, World.FloorUnits(bp, w.Coef, w.Regions[ri].SlotsPlaced)) + 1;   // (1957) 今の目標か切り捨ての棟の大きい方から 1 棟上げる
            double est = NewFacilityOutlayPerMonth(w, w.Regions[ri], bp, target1);   // (1953) 上げた後の目標の ρ で数える
            if (!(monthlyBuild + est <= outlayCap)) { if (Instruments.On) Instruments.AiBuildSkipRoom(w, bestGr[ri]); continue; }
            bool inBuild = bp.ConstructionLeft > 0;   // (1957) 工事中の作り手は目標だけ上がる＝今の工事は入口の数え（上の輪）に入っている・上げた分は今の工事の完成の後に着工する
            w.AimStateTarget(ri, bestGr[ri], target1);   // 目標だけを上げる＝着工は輪の後の 1 つの並び（州の番号の若い工事が、待っている点数の高い工事より先に余りを取らない）
            if (Instruments.On) { if (inBuild) Instruments.AiBuildRaisedInBuild(w); else (raised ??= []).Add((ri, bp, est)); }
            monthlyBuild += est > 0 ? est : 0;   // (1957) 足すのは上げた 1 棟の見込み est（工事中でない作り手の待ちの e0 と同じ式。今の工事は入口の輪で数えた）＝同じ四半期の上げも枠を通る（腕の前の反証役の中 2）
        }
        w.StartWaiting();
        if (raised is not null) foreach (var (ri, bp, est) in raised) Instruments.AiBuildTried(w, bp.GoodId, est, bp.ConstructionLeft > 0, Catalog.FactorySpec(bp.GoodId).Cost > buffer, pendingRegion[ri] > 0);
    }

    internal static double NewFacilityOutlayPerMonth(World w, Region rg, Producer bp) => NewFacilityOutlayPerMonth(w, rg, bp, bp.StateTarget);
    internal static double NewFacilityOutlayPerMonth(World w, Region rg, Producer bp, int target)
    {
        double rho = World.BuildRatio(bp, w.Coef, rg.SlotsPlaced, target);   // (1953) 次の着工の ρ＝k÷u（目標 target の時）
        double payPerDay = World.FactoryPayPerDay(bp.GoodId, w.Coef, out _) * rho;
        return Calendar.PerDayToPerMonth(payPerDay) + World.ConstructionMaterialPerMonth(rg, bp, w.Coef, rho);   // 材料も同じ ρ
    }

    internal static void Apply(World w, Stance s)
    {
        var p = w.Policy;
        p.CoercionTarget = 400;
        int stateMonopTier = 0;
        p.MilitarySpendingTarget = SecurityStageTarget(w);
        p.Censorship = CensorshipLaw.FreePress;
        p.LaborUnion = LaborUnionLaw.Tolerated;
        p.WorkHours = WorkHours.Twelve;
        switch (s)
        {
            case Stance.Modernize:
                p.EducationLaw = EducationLaw.Public;
                if (w.EducationLaw >= EducationLaw.Public && w.Treasury.Value > CompulsoryEduBufferMult * FiscalBufferOf(w))
                    p.EducationLaw = EducationLaw.Compulsory;
                p.EducationSpendingTarget = Government.EducationSpendingTop;
                p.AdminSpendingTarget = 0.6;
                p.IncomeTaxTarget = 0.25;
                p.LandTaxTarget = Government.LandTaxTop; p.ProgressiveTaxTarget = 0.3; p.PollTaxTarget = 0;
                stateMonopTier = 1;
                p.SocialSecurityTarget = 0.3;
                p.ChildLaborAllowed = false;
                RaiseWomenRights(p, WomenRightsLaw.Suffrage);
                if (p.Suffrage < Suffrage.Census) p.Suffrage = Suffrage.Census;
                break;
            case Stance.Industrialize:
                p.EducationLaw = w.EducationLaw > EducationLaw.Public ? w.EducationLaw : EducationLaw.Public;
                p.EducationSpendingTarget = 0.6;
                p.AdminSpendingTarget = 0.5;
                p.IncomeTaxTarget = 0.15; p.TariffTarget = 0.2;
                p.LandTaxTarget = 0.3; p.PollTaxTarget = 0;
                stateMonopTier = 2;
                break;
            case Stance.Welfare:
                p.SocialSecurityTarget = 0.6; p.EducationSpendingTarget = 0.5;
                p.AdminSpendingTarget = 0.5;
                RaiseWomenRights(p, WomenRightsLaw.Suffrage);
                p.IncomeTaxTarget = 0.2;
                p.ProgressiveTaxTarget = 0.6; p.LandTaxTarget = Government.LandTaxTop; p.PollTaxTarget = 0;
                stateMonopTier = 1;
                p.WorkHours = WorkHours.Ten;
                p.ChildLaborAllowed = false;
                break;
            case Stance.Fiscal:
                p.IncomeTaxTarget = Government.IncomeTaxTop; p.EducationSpendingTarget = 0.2;
                p.AdminSpendingTarget = 0.3;
                p.PollTaxTarget = 0.3; p.LandTaxTarget = Government.LandTaxTop; p.ProgressiveTaxTarget = 0.4;
                stateMonopTier = 3;
                p.SocialSecurityTarget = 0.1;
                break;
            case Stance.Militarize:
                p.CoercionTarget = 4000;
                p.AdminSpendingTarget = 0.5;
                p.IncomeTaxTarget = 0.25;
                p.PollTaxTarget = 0.4;
                stateMonopTier = 2;
                p.LandTaxTarget = Math.Max(p.LandTaxTarget, Government.LandTaxTop);
                p.TariffTarget = Math.Max(p.TariffTarget, 0.3);
                p.EducationLaw = w.EducationLaw > EducationLaw.Public ? w.EducationLaw : EducationLaw.Public;
                p.EducationSpendingTarget = Math.Max(p.EducationSpendingTarget, 0.4);
                p.Censorship = CensorshipLaw.StatePressOnly;
                p.LaborUnion = LaborUnionLaw.Illegal;
                if (PolicyPreferences.HasLegislature(w.Polity) && DoctrineFrom(w) == Doctrine.Militarist)
                    p.Suffrage = Suffrage.Census;
                break;
        }
        if (w.Polity == Polity.ProletarianDictatorship)
        {
            stateMonopTier = World.StateMonopolyMaxTier;
            p.ProgressiveTaxTarget = Math.Max(p.ProgressiveTaxTarget, Government.ProgressiveTaxTop);
            p.SocialSecurityTarget = Math.Max(p.SocialSecurityTarget, 1.0);
            p.SocialSecurityLaw = SocialSecurityLaw.Pension;
        }
        if (Government.WarStageOpen(w))
        {
            p.MilitarySpendingTarget = Government.MilitaryLawStages / (double)Government.MilitaryLawStages;
            if (Instruments.On) Instruments.WarStagePicked(w);
        }

        {
            double unrestNow = UnrestOf(w);
            double ssFloor = Math.Min(1.0, UnrestSSPressure * unrestNow / UnrestDiscontentGate);
            if (ssFloor > p.SocialSecurityTarget) p.SocialSecurityTarget = ssFloor;
        }

        if (Politics.AvgMassMilitancy(w) > w.Coef.RiotMilitancyThreshold && p.Suffrage < Suffrage.AdultMale)
            p.Suffrage = Suffrage.AdultMale;

        if (w.ParliamentEnabled && w.PoliticsEnabled && !w.InCivilWar
            && PolicyPreferences.HasLegislature(w.Polity))
        {
            if (w.GoverningParty == (int)Parliament.Party.Liberal)
            {
                if (p.EducationLaw < EducationLaw.Public) p.EducationLaw = EducationLaw.Public;
                if (p.Suffrage < Suffrage.Census) p.Suffrage = Suffrage.Census;
                if (p.WorkHours > WorkHours.Ten) p.WorkHours = WorkHours.Ten;
            }
            else if (w.GoverningParty == (int)Parliament.Party.Socialist)
            {
                if (p.EducationLaw < EducationLaw.Public) p.EducationLaw = EducationLaw.Public;
                if (p.Suffrage < Suffrage.AdultMale) p.Suffrage = Suffrage.AdultMale;
                p.LaborUnion = LaborUnionLaw.Tolerated;
                p.WorkHours = WorkHours.Eight;
            }
        }

        DecideModernLaws(w, p);

        double drawdown = w.GdpDrawdown.Value;
        double heat = w.FinancialHeat;
        if (drawdown > RecessionDrawdownThreshold) p.InterestRateTarget = EasingInterestRate;
        else if (heat > OverheatHeatThreshold) p.InterestRateTarget = TighteningInterestRate;
        else if (heat > OverheatHeatThreshold * w.Coef.PreTightenHeatFrac.Value) p.InterestRateTarget = PreTighteningInterestRate;
        else p.InterestRateTarget = NeutralInterestRate;

        double fiscalStress = FiscalStressOf(w);
        if (Instruments.On) Instruments.FiscalStress(w, fiscalStress);
        if (fiscalStress > 0)
        {
            double stressEff = drawdown > RecessionDrawdownThreshold ? fiscalStress * w.Coef.CrisisAusterityRelief : fiscalStress;
            double ease = 1 - stressEff;
            p.SocialSecurityTarget *= ease;
            p.EducationSpendingTarget = Math.Min(p.EducationSpendingTarget, EducationEaseFloor + EducationEaseSpan * ease);
            p.AdminSpendingTarget = Math.Max(p.AdminSpendingTarget, 0.5);
            p.PollTaxTarget = Math.Max(p.PollTaxTarget, FiscalTaxStressMult * stressEff);
        }
        if (!w.WarmupFrozen)
        {
            int curTier = w.StateMonopolyTier;
            if (Instruments.On) Instruments.MonopolyPush(w, InterestBurdenStressOf(w), double.NaN, double.NaN, false);   // p・u は NaN・当たりは 0 を書く
            if (fiscalStress > 0) stateMonopTier = Math.Max(stateMonopTier, curTier + 1);
            else if (w.Treasury.Value > FiscalBufferOf(w)) stateMonopTier = Math.Max(stateMonopTier, curTier - 1);
            else stateMonopTier = Math.Max(stateMonopTier, curTier);
        }
        else if (w.OpeningStateMonopolyTier > 0) stateMonopTier = Math.Max(stateMonopTier, w.OpeningStateMonopolyTier);
        if (Instruments.On) Instruments.MonopolyDecision(w, w.StateMonopolyTier, Math.Clamp(stateMonopTier, 0, World.StateMonopolyMaxTier));
        w.SetStateMonopolyTier(stateMonopTier);



        {
            bool famine = !(w.FoodFill >= w.Coef.DynMandateFoodAnchor);
            int cornWant = famine || w.UrbanShare > CornUrbanRepeal ? 0
                         : w.UrbanShare < CornAgrarianKeep ? 2 : (int)p.CornLaws;
            StepLawToward(w, PolicyAxis.CornLaws, (int)p.CornLaws, cornWant, 2, v => p.CornLaws = (ReformLevel)v);

            double rentRoom = 0; int rentN = 0;
            foreach (var rg in w.Regions)
            {
                foreach (var pr in rg.Producers)
                {
                    if (!pr.IsRgo) continue;
                    rentN++;
                    if (pr.RentShare.Value > rg.FarmRentCap.Value) rentRoom += pr.RentShare.Value - rg.FarmRentCap.Value;
                }
            }
            double room = rentN > 0 ? rentRoom / rentN : 0;
            StepLawToward(w, PolicyAxis.SerfEmancipation, (int)p.SerfEmancipation, (int)p.SerfEmancipation + 1, 2, v => p.SerfEmancipation = (ReformLevel)v);
            if (room > EmancipationRentRoom || famine)
                StepLawToward(w, PolicyAxis.LandReform, (int)p.LandReform, (int)p.LandReform + 1, 2, v => p.LandReform = (ReformLevel)v);
        }

        if (w.SelfPower is { } spv && w.Diplomacy is { } dipv)
        {
            double easeInd = 1 - fiscalStress;
            double retShare = w.EquipmentReturnShare();
            double indGap = retShare;
            w.EngineerInviteFrac = indGap * easeInd * s switch
            {
                Stance.Industrialize => IndustrializeInvestFrac,
                Stance.Modernize => EngineerInviteBaseFrac,
                Stance.Militarize => EngineerInviteBaseFrac,
                _ => 0,
            };
            if (s == Stance.Industrialize && fiscalStress <= 1e-9 && w.LastExportValue > w.LastImportValue * DumpingExportRatio
                && retShare > 0)
                p.TariffTarget = DumpingTariff;
            else if (p.TariffTarget < 0)
                p.TariffTarget = 0;
            bool atWar = dipv.Wars.Exists(war => war.A == spv || war.B == spv);
            for (int ri = 0; ri < w.Regions.Count; ri++)
            {
                var rg = w.Regions[ri];
                foreach (var pr in rg.Producers)
                {
                    if (Catalog.Goods[pr.GoodId].Tier == GoodTier.Service) continue;
                    if (Catalog.FactorySpec(pr.GoodId).Category == "軍需")
                    {
                        // (1918) c269sb 条件が立つ決めの度に今の赤字の割合（1−値段÷mc）を書き直す＝比例・上乗せを含む採算は読まない（点けて消すの往復を作らない）。
                        //   発展の補助の枝と旗 AiDevelopmentalSubsidy は枝ごと消した（既定 0 で効き 0）。
                        bool want = atWar && fiscalStress < 0.5, was = pr.Subsidized;
                        if (want || was) w.SetSubsidy(ri, pr.GoodId, want);
                        // (1929) c271tq 計器 SubsidyWrite の呼びは消した（常に 0 の列ごと・行数を保つ）
                    }
                }
            }
            if (Instruments.On && fiscalStress > FireSaleFiscalStress) Instruments.FireSaleRun(w);
            if (fiscalStress > FireSaleFiscalStress)
                for (int ri = 0; ri < w.Regions.Count; ri++)
                {
                    var rg = w.Regions[ri];
                    bool sold = false;
                    foreach (var pr in rg.Producers)
                    {
                        if (Instruments.On && pr.BuiltScale > 1e-9) Instruments.FireSaleSeen(w, rg, pr);
                        if (pr.BuiltScale > 1e-9 && w.CanSellFactory(ri, pr.GoodId).Ok)
                        {
                            if (Instruments.On) Instruments.FireSaleFired(w, rg, pr);
                            w.SetStateTarget(ri, pr.GoodId, Math.Max(0, World.FloorUnits(pr, w.Coef, rg.SlotsPlaced) - 1)); sold = true; break;   // (1957) 切り捨ての棟から 1 棟（持ち過ぎ 1 棟か持分の全部＝売りの規則に入る）
                        }
                    }
                    if (sold) break;
                }

        }


        RelieveOpulence(w);
        Parliament.TargetCrisisDemands(w);
        GateAllLawTargets(w, p);
    }
}

public sealed record NationStanding(
    string Name, double Score, double Industrialization, double Satisfaction, int Colonies, double Gdp,
    double Population, double Military, Polity Polity, double WarDead, double Tariff,
    Suffrage Suffrage = Suffrage.None, EducationLaw Education = EducationLaw.None, CensorshipLaw Censorship = CensorshipLaw.StatePressOnly,
    LaborUnionLaw Union = LaborUnionLaw.Illegal, WorkHours WorkHours = WorkHours.Unlimited, ReformLevel CornLaws = ReformLevel.None,
    ReformLevel LandReform = ReformLevel.None, ReformLevel Serf = ReformLevel.None, ReformLevel Pension = ReformLevel.None,
    double Militarism = 0, ConscriptionLaw Conscription = ConscriptionLaw.Selective,
    string Nation = "", string Suzerain = "", string DisplayName = "",
    double PopGrowth = 0,
    int HomeProvinces = 0,
    double NavalPower = 0, double LandPower = 0, double FleetStock = 0,
    double TradeGdp = 0,
    double MilPush = 0, double MilValve = 0, double MilCourt = 0, double MilLegitimacy = 0,
    Polity DerivedPolity = Polity.Absolutist,
    double PopGrowthGross = 0,
    double ColonyMass = 0);

public sealed record MatchResult(
    ulong Seed, int Quarters, string Winner, double WinnerScore, int DecisionQuarter,
    IReadOnlyList<NationStanding> Standings, IReadOnlyList<string> Events,
    IReadOnlyList<string> Anomalies, bool Completed,
    int HarnessPass, int HarnessWarn, int HarnessFail, double MaxLossFinanced,
    IReadOnlyList<string> HarnessIssues,
    double MaxDrawdown, int DepressionEpisodes, int OverheatDepressions, int HarvestDepressions,
    int LeadChanges = 0,
    int GoldSuspensions = 0, int GoldCoverSuspensions = 0,
    int BornNations = 0, int RemovedNations = 0, int Formations = 0,
    int CivilWarSplits = 0,
    IReadOnlyList<NationStanding>? StandingsAt1914 = null,
    bool Deadlocked = false,
    double WorstLossRate = 0,
    string WorstLossNation = "", double WorstLossGdpQ = 0, int WorstLossQuarter = -1,
    int WarMaxRepeat = 0, int WarPairsGe3 = 0, int WarPairs = 0, string WarWorstPair = "",
    int InterveneChances = 0, int PeaceOffers = 0, int PeaceBlank = 0, int PeaceRefused = 0,
    int ElectionsHeld = 0, int ElectionQuarters = 0,
    double TradeGdpMajors = 0,
    int MajorDepressionEpisodes = 0, double MajorMaxDrawdown = 0, string MajorDdNote = "",
    IReadOnlyList<string>? JumpsRank = null, IReadOnlyList<string>? JumpsPolity = null, IReadOnlyList<string>? JumpsPop = null,
    IReadOnlyList<(int Year, double Output)>? WorldOutputs = null,
    IReadOnlyList<NationStanding>? StandingsAt1820 = null, IReadOnlyList<NationStanding>? StandingsAt1870 = null,
    IReadOnlyList<NationStanding>? StandingsAt1920 = null,
    IReadOnlyList<NationStanding>? StandingsAt1950 = null,
    long[]? Cost = null);

public sealed record BatchSummary(
    int N, int Breakdowns, double AvgDecisionQuarter, IReadOnlyList<(string Nation, int Wins)> WinnerCounts,
    int Deadlocks, int LateDecisions, int TotalAnomalies, int HarnessFailMatches, IReadOnlyList<string> Flags,
    IReadOnlyList<(Polity Polity, int Count)> PolityDistribution,
    IReadOnlyList<(Polity Polity, int Plays)> PolityPlayCount,
    double AvgMaxDrawdown, int GreatDepressionMatches, double AvgDepressionEpisodes,
    double OverheatShare, double HarvestShare,
    double AvgLeadChanges = 0,
    IReadOnlyList<(string Axis, double MaxShare, string Dist)>? LawDiversity = null,
    IReadOnlyList<NationFidelity>? Fidelity = null,
    int GoldSuspensions = 0, int GoldCoverSuspensions = 0, int GoldSuspensionMatches = 0,
    int BornNations = 0, int RemovedNations = 0, int Formations = 0,
    int CivilWarSplits = 0,
    IReadOnlyList<string>? JumpLines = null,
    IReadOnlyList<(int Year, double Output, int Seeds)>? WorldOutputMeans = null,
    IReadOnlyList<string>? HarnessIssueLines = null,
    double AvgWarMaxRepeat = 0, double AvgWarPairsGe3 = 0, double AvgWarPairs = 0, string WarWorstPair = "",
    double AvgInterveneChances = 0, double AvgPeaceOffers = 0, double AvgPeaceBlank = 0, double AvgPeaceRefused = 0,
    IReadOnlyList<(string Nation, double Naval, double Land)>? NavalRanking = null,
    double AvgElections = 0, double AvgElectionIntervalQ = 0,
    double AvgTradeGdpMajors = 0,
    double AvgMajorDepressionEpisodes = 0, double MaxMajorDrawdown = 0, string MaxMajorDdNote = "",
    long[]? CostTotals = null,
    IReadOnlyList<(ulong Seed, double Exact, double Near)>? SeedFidelity = null);

public static class SelfPlayMatch
{
    private const double LossRateMinOutputShare = 0.001;
    private const double LossFinancedRateThreshold = 0.35;
    private const int DeadlockFrozenQuarters = 20;
    public const double DepressionEnterDrawdown = 0.20;
    public const double DepressionExitDrawdown = 0.08;
    public const double GreatDepressionDrawdown = 0.25;
    public static bool InDepression(bool wasIn, double drawdownPerCapita) => wasIn ? drawdownPerCapita > DepressionExitDrawdown : drawdownPerCapita > DepressionEnterDrawdown;
    public static bool IsGreatDepression(double drawdownPerCapita) => drawdownPerCapita > GreatDepressionDrawdown;
    public static string DepressionWord(double drawdownPerCapita) => IsGreatDepression(drawdownPerCapita) ? "恐慌" : "景気後退";
    private const double LateDecisionQuarterFraction = 0.9;
    private const double HeatPeakDecay = 0.97;
    private const double HarvestBadDecay = 0.9;

    public static MatchResult Run(ulong seed, int quarters = Coefficients.GameQuarters, double? interestRate = null, bool lean = false)
    {
        NationConfig[] configs = WorldData.Nations();
        if (interestRate is { } ir)
            configs = [.. configs.Select(cfg => { var c2 = cfg.ShallowClone(); c2.InitialInterestRate = ir; return c2; })];
        var sim = new MultiNationSim(configs, seed, _ => new UtilityAgent());
        foreach (var nsim in sim.Nations) nsim.TelemetryEnabled = false;
        if (lean) sim.Diplomacy.Log.Enabled = false;
        if (Instruments.On) Instruments.Phase(sim, seed, "open");
        sim.StartWarmup();
        if (Instruments.On) Instruments.Phase(sim, seed, "warm");
        var anomalies = new BoundedList(AnomalySampleCap);
        string lastLeader = "";
        int decisionQ = 0, leadChanges = 0;
        var tally = new MatchTally();
        tally.Open(sim.Nations.ConvertAll(sn => sn.World));
        List<NationStanding>? standings1914 = null;
        List<NationStanding>? standings1820 = null, standings1870 = null, standings1920 = null, standings1950 = null;
        var opening = CaptureOpeningPopulation(sim);
        static int HomeProvinceCount(World w)
        {
            int n = 0;
            foreach (var r in w.Regions) if (r.Tier != RegionTier.Colonial) n++;
            return n;
        }
        List<NationStanding> BuildStandings() => sim.Nations
            .Select(n =>
            {
                var w = n.World;
                string bn = w.SelfPower?.BaseName ?? w.Region.Name;
                double growthGross = opening.Pop.TryGetValue(bn, out var p0g) && p0g > 1e-9 ? w.TotalPopulation / p0g : 0;
                double growth = PopGrowthOf(w, opening);
                return new NationStanding(w.Region.Name, NationalScore.Standing(w),
                    w.MeanIndustrialization, NationalScore.MeanSatisfaction(w), w.SelfPower?.Colonies ?? 0, w.GdpPerMonth.Value,
                    w.TotalPopulation, w.SelfPower?.Military ?? 0, w.Polity, w.WarDeadCumulative, w.Tariff,
                    w.Suffrage, w.EducationLaw, w.Censorship, w.LaborUnion, w.WorkHours, w.CornLaws, w.LandReform, w.SerfEmancipation, w.SocialSecurityLaw == SocialSecurityLaw.Pension ? ReformLevel.Full : ReformLevel.None,
                    PoliticalQuantities.MilitaryPoliticalRatio(w), w.ConscriptionLaw,
                    w.SelfPower?.BaseName ?? w.Region.Name,
                    (w.SelfPower is { } sp2 ? sim.Diplomacy.Suzerain(sp2)?.BaseName : null) ?? "",
                    w.SelfPower?.Name ?? "",
                    growth,
                    HomeProvinceCount(w),
                    w.SelfPower?.NavalPower ?? 0, w.SelfPower?.LandPower ?? 0, EconomyStep.FleetPowerValue(w),
                    TradeOverGdp(w),
                    PoliticalQuantities.MilitaryPush(w), PoliticalQuantities.CivilianValve(w),
                    PoliticalQuantities.AppointmentAtCourt(w), w.Legitimacy,
                    PowerAffinity.PolityFromShares(w),
                    growthGross,
                    (w.SelfPower?.ColonyMassUnits() ?? 0));
            })
            .OrderByDescending(s => s.Score).ToList();
        try
        {
            for (int q = 0; q < quarters; q++)
            {
                sim.StepQuarter();
                if (Instruments.On) Instruments.Quarter(sim, seed, q);
                var worlds = sim.Nations.ConvertAll(sn => sn.World);
                var scores = new double[worlds.Count];
                var scoresNow = NationalScore.Scores(worlds);
                for (int i = 0; i < worlds.Count; i++)
                {
                    var w = worlds[i];
                    double sc = scoresNow[i];
                    scores[i] = NationalScore.Standing(w);
                    if (double.IsNaN(sc) || double.IsInfinity(sc) || double.IsNaN(scores[i]) || double.IsInfinity(scores[i]))
                        anomalies.Add($"Q{q + 1} {w.Region.Name}: スコアが NaN/∞");
                    if (!(w.Region.TotalIndustrialization is >= 0 and <= 10))
                        anomalies.Add($"Q{q + 1} {w.Region.Name}: 工業化度が異常（{w.Region.TotalIndustrialization:F2}）");
                    if (Validation.LawOutOfRange(w) is { } bad) anomalies.Add($"Q{q + 1} {w.Region.Name}: 法の値が定義域外（{bad}）");
                }
                tally.Quarter(worlds, q, scores);   // 国ごとの控えは World の個体が鍵（国が消えても後ろの国の前の値がずれない）
                if (q + 1 == Coefficients.FidelityQuarters && quarters > Coefficients.FidelityQuarters)
                    standings1914 = BuildStandings();
                if (q + 1 == Coefficients.FidelityQuarters1820 && quarters > Coefficients.FidelityQuarters1820) standings1820 = BuildStandings();
                if (q + 1 == Coefficients.FidelityQuarters1870 && quarters > Coefficients.FidelityQuarters1870) standings1870 = BuildStandings();
                if (q + 1 == Coefficients.FidelityQuarters1920 && quarters > Coefficients.FidelityQuarters1920) standings1920 = BuildStandings();
                if (q + 1 == Coefficients.FidelityQuarters1950) standings1950 = BuildStandings();
                int lead = 0;
                for (int i = 1; i < scores.Length; i++) if (scores[i] > scores[lead]) lead = i;
                string leader = sim.Nations[lead].World.SelfPower?.BaseName ?? sim.Nations[lead].World.Region.Name;
                if (leader != lastLeader) { decisionQ = q + 1; if (lastLeader.Length > 0) leadChanges++; lastLeader = leader; }
            }
        }
        catch (OutOfMemoryException) { throw; }
        catch (Exception ex)
        {
            anomalies.Add($"例外/保存則違反: {ex.GetType().Name}: {ex.Message}");
            return new MatchResult(seed, quarters, "(中断)", 0, -1, [], [.. sim.Diplomacy.Log], anomalies, false, 0, 0, 0, 0, [], tally.WorstDrawdown, tally.DepressionEpisodes, tally.OverheatDepressions, tally.HarvestDepressions, Cost: sim.CostTotals());
        }
        finally { if (Instruments.On) Instruments.Close(sim); }

        bool deadlocked = tally.Frozen > DeadlockFrozenQuarters;
        if (deadlocked) anomalies.Add($"デッドロックの疑い：スコアが{tally.Frozen}四半期不変");

        var standings = BuildStandings();


        var hm = Metrics.Compute(sim);
        var hc = Validation.Evaluate(hm);
        int hp = Validation.Count(hc, Verdict.Pass), hw = Validation.Count(hc, Verdict.Warn), hf = Validation.Count(hc, Verdict.Fail);
        var harnessIssues = hc.Where(ch => ch.Verdict != Verdict.Pass)
            .Select(ch => $"{(ch.Verdict == Verdict.Fail ? "×" : "△")} {ch.Name}：実測{ch.Value}（目標{ch.Target}）").ToList();

        double maxLoss = sim.Nations.Max(n => n.World.LossFinanced);
        if (tally.WorstLossRate > LossFinancedRateThreshold)
            anomalies.Add($"損失financing率が高い：ピーク{tally.WorstLossRate:P1}（{tally.WorstLossNation}・Q{tally.WorstLossQuarter}・その四半期の名目産出{tally.WorstLossGdpQ:F0}）");
        if (tally.LossRateSkipped > 0)
            harnessIssues.Add($"（参考）損失financingの計上外：{tally.LossRateSkipped}件が産出の床未満＝残骸国家（例 {tally.LossRateSkipWorst}）");

        var wrs = sim.Diplomacy.WarRepeatStats();
        return new MatchResult(seed, quarters, standings[0].Nation, standings[0].Score, decisionQ,
            standings, [.. sim.Diplomacy.Log], anomalies, true, hp, hw, hf, maxLoss, harnessIssues, tally.WorstDrawdown, tally.DepressionEpisodes, tally.OverheatDepressions, tally.HarvestDepressions, leadChanges,
            sim.Nations.Sum(n => n.World.GoldSuspensions), sim.Nations.Sum(n => n.World.GoldCoverSuspensions),
            tally.Born, tally.RemovedAt(sim.Nations.Count), sim.Diplomacy.Powers.Count(p => p.FormationTier > 0),
            sim.Nations.Sum(n => n.World.CivilWarSplitCount),
            standings1914,
            deadlocked,
            tally.WorstLossRate,
            tally.WorstLossNation, tally.WorstLossGdpQ, tally.WorstLossQuarter,
            wrs.MaxRepeat, wrs.PairsGe3, wrs.Pairs, wrs.Worst,
            sim.Diplomacy.InterventionChances, sim.Diplomacy.PeaceOffersMade,
            sim.Diplomacy.PeaceOffersBlank, sim.Diplomacy.PeaceOffersRefused,
            sim.Nations.Sum(n => n.World.ElectionsHeld), sim.Nations.Sum(n => n.World.QuartersWithElections),
            MajorsTradeGdp(sim),
            MajorDepressionEpisodes: tally.MajorDepressionEpisodes, MajorMaxDrawdown: tally.MajorMaxDrawdown, MajorDdNote: tally.MajorDdNote,
            JumpsRank: tally.JumpsRank, JumpsPolity: tally.JumpsPolity, JumpsPop: tally.JumpsPop, WorldOutputs: tally.WorldOutputs, StandingsAt1820: standings1820, StandingsAt1870: standings1870, StandingsAt1920: standings1920, StandingsAt1950: standings1950,
            Cost: sim.CostTotals());
    }

    private static readonly string[] TradeGdpMajorNames = ["イギリス", "フランス", "ロシア", "プロイセン", "清", "アメリカ"];
    internal static double MajorsTradeGdpRef1913()
    {
        double s = 0; int n = 0;
        foreach (var name in TradeGdpMajorNames)
            foreach (var (tn, op) in HistoricalReference.TradeOpenness1913)
                if (tn == name) { s += op; n++; break; }
        return n > 0 ? s / n : 0;
    }
    private static double MajorsTradeGdp(MultiNationSim sim)
    {
        double sum = 0; int n = 0;
        foreach (var nation in sim.Nations)
        {
            var w = nation.World; var p = w.SelfPower; if (p is null) continue;
            if (System.Array.IndexOf(TradeGdpMajorNames, p.BaseName.Length > 0 ? p.BaseName : p.Name) < 0) continue;
            sum += TradeOverGdp(w); n++;
        }
        return n > 0 ? sum / n : 0;
    }

    /// <summary>(1578) 貿易÷名目 GDP＝（輸出の和＋輸入の和）×年の清算の回数÷名目 GDP（年）。和は前から順に足す。</summary>
    private static double TradeOverGdp(World w)
    {
        double ex = 0, im = 0;
        if (w.ExportsByGood is { } eg) foreach (var v in eg) ex += v;
        if (w.ImportsByGood is { } ig) foreach (var v in ig) im += v;
        return Calendar.PerMonthToPerYear(ex + im) / System.Math.Max(1.0, Calendar.PerMonthToPerYear(w.NominalGdpPerMonth).Value);
    }

    private const int JumpRankSteps = 10;
    /// <summary>〔(2244) c347pg〕成績表の人口の伸び＝総人口÷今持つ州の分母の和。分母は <see cref="PopGrowthDenominator"/>。分母が 1e-9 以下は 0。</summary>
    internal static double PopGrowthRatio(double totalPopulation, double denominator)
        => denominator > 1e-9 ? totalPopulation / denominator : 0;

    /// <summary>開幕の控え（国の BaseName が鍵・先に出た国を採る）。成績表の組み立てと試験が同じ口で読む。州は Region の個体が鍵
    /// （Territory.TransferRegion は同じ Region を移す＝移っても同じ個体）。計器の側だけ・World と Region に欄を足さない・セーブに載せない。</summary>
    internal sealed class OpeningPopulation
    {
        public readonly Dictionary<string, double> Pop = new();
        public readonly Dictionary<Region, OpeningRegion> Regions = new(ReferenceEqualityComparer.Instance);
    }

    /// <summary>開幕の州の控え＝開幕の持ち主（国の BaseName）・開幕の人口（州の人口の和）・開幕の持ち込み。</summary>
    internal readonly record struct OpeningRegion(string Owner, double Pop, double Baggage);

    internal static OpeningPopulation CaptureOpeningPopulation(MultiNationSim sim)
    {
        var o = new OpeningPopulation();
        foreach (var n0 in sim.Nations)
        {
            string key0 = n0.World.SelfPower?.BaseName ?? n0.World.Region.Name;
            if (o.Pop.ContainsKey(key0)) continue;
            o.Pop[key0] = n0.World.TotalPopulation;
            foreach (var r in n0.World.Regions) o.Regions[r] = new OpeningRegion(key0, r.SumPopulation(), r.AnnexBaggage);
        }
        return o;
    }

    /// <summary>今持つ州の分母の和。開幕に自国だった州＝開幕の人口＋合流で増えた持ち込み（今の持ち込み−開幕の持ち込み・負は 0＝故地へ戻って持ち込みが 0 になった分は引かない）。
    /// ほかの州（開幕に他国・開幕に無い州）＝今の持ち込み。開幕の人口が無い国（途中で生まれた国）は 0。</summary>
    internal static double PopGrowthDenominator(World w, OpeningPopulation o)
    {
        string bn = w.SelfPower?.BaseName ?? w.Region.Name;
        if (!o.Pop.TryGetValue(bn, out var p0) || !(p0 > 1e-9)) return 0;
        double denom = 0;
        foreach (var r in w.Regions)
        {
            if (o.Regions.TryGetValue(r, out var o0) && o0.Owner == bn) denom += o0.Pop + System.Math.Max(0.0, r.AnnexBaggage - o0.Baggage);
            else denom += r.AnnexBaggage;
        }
        return denom;
    }

    internal static double PopGrowthOf(World w, OpeningPopulation o) => PopGrowthRatio(w.TotalPopulation, PopGrowthDenominator(w, o));

    private const double JumpPopGrowthMax = 0.10;
    private const int AnomalySampleCap = 64;

    internal sealed class BoundedList(int cap) : IReadOnlyList<string>
    {
        private readonly List<string> _kept = [];
        private int _total;
        private string _last = "";   // (2215) 最後の 1 行は別に持つ＝Anomalies[^1]（中断の理由は最後に足される）が 65 件目以降でも最後の行を返す
        public void Add(string line) { _total++; _last = line; if (_kept.Count < cap) _kept.Add(line); }
        public int Count => _total;
        public string this[int i] => _total > 0 && i == _total - 1 ? _last : _kept.Count == 0 ? "" : _kept[System.Math.Clamp(i, 0, _kept.Count - 1)];
        public IEnumerator<string> GetEnumerator() => _kept.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _kept.GetEnumerator();
    }

    public static BatchSummary RunBatch(int n, int quarters = Coefficients.GameQuarters, double? interestRate = null, int? parallel = null, ulong seedBase = 1)
        => Summarize(RunMatches(n, quarters, interestRate, parallel, seedBase), quarters);

    public static MatchResult[] RunMatches(int n, int quarters = Coefficients.GameQuarters, double? interestRate = null, int? parallel = null, ulong seedBase = 1)
    {
        var arr = new MatchResult[n];
        _ = WorldData.Nations();
        var opts = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = parallel ?? Math.Clamp(Environment.ProcessorCount, 2, Math.Max(2, n)) };
        System.Threading.Tasks.Parallel.For(0, n, opts, i => arr[i] = Run(seedBase + (ulong)i, quarters, interestRate, lean: true));
        return arr;
    }

    public static BatchSummary Summarize(IReadOnlyList<MatchResult> arr, int quarters = Coefficients.GameQuarters)
    {
        int n = arr.Count;
        var results = new List<MatchResult>(arr);

        int breakdowns = results.Count(r => !r.Completed);
        var completed = results.Where(r => r.Completed).ToList();
        double avgDec = completed.Count > 0 ? completed.Average(r => r.DecisionQuarter) : 0;
        var winCounts = completed.GroupBy(r => r.Winner).Select(g => (g.Key, g.Count()))
            .OrderByDescending(x => x.Item2).ToList();
        int deadlocks = results.Count(r => r.Deadlocked);
        int late = completed.Count(r => r.DecisionQuarter > quarters * LateDecisionQuarterFraction);
        int totalAnom = results.Sum(r => r.Anomalies.Count);
        int harnessFail = results.Count(r => !r.Completed || r.HarnessFail > 0);
        int lossFin = results.Count(r => r.WorstLossRate > LossFinancedRateThreshold);

        var flags = new List<string>();
        if (breakdowns > 0) flags.Add($"破綻：{breakdowns}/{n} が未完走（実装バグの疑い）");
        foreach (var r in results.Where(x => !x.Completed))
            flags.Add($"  └ seed={r.Seed}: {(r.Anomalies.Count > 0 ? r.Anomalies[^1] : "不明")}");
        foreach (var (nation, wins) in winCounts)
            if (wins > n * 0.5) flags.Add($"常勝の疑い：{nation} が {wins}/{n} 勝");
        foreach (var g in completed.GroupBy(r => r.Standings[^1].Nation))
            if (g.Count() > n * 0.5) flags.Add($"即死/低迷の疑い：{g.Key} が {g.Count()}/{n} で最下位");
        if (lossFin > 0)
        {
            var wl = results.OrderByDescending(r => r.WorstLossRate).First();
            flags.Add($"損失financing率が高い：{lossFin}/{n} 試合（ピーク率の最大 {wl.WorstLossRate:P1}＝seed{wl.Seed} {wl.WorstLossNation} Q{wl.WorstLossQuarter}・その四半期の名目産出 {wl.WorstLossGdpQ:F0}）");
        }
        var harnessLines = results.SelectMany(r => r.HarnessIssues.Select(i => (r.Seed, Issue: i)))
            .GroupBy(x => x.Issue.Split('：')[0])
            .OrderByDescending(x => x.Count())
            .Select(g => $"{g.Key}：{g.Count()}/{n}　" + string.Join("　", g.Select(x => $"seed{x.Seed}={x.Issue[(x.Issue.IndexOf('：') + 1)..]}")))
            .ToList();

        // 〔(2239) c346ni〕型は控えの型で分ける（文の中の語で分けない）。件数は控えの Count＝切る前の総数（残る行は 64 まで）。0 件の型も出す。同数の順は 順位・政変・人口。
        var jumpKinds = new (string Label, Func<MatchResult, IReadOnlyList<string>?> Pick)[]
        {
            ("順位の跳躍", r => r.JumpsRank), ("10年内に政変3回", r => r.JumpsPolity), ("人口の物理上限超", r => r.JumpsPop),
        };
        var jumpLines = jumpKinds
            .Select(k => (k.Label, Total: results.Sum(r => k.Pick(r)?.Count ?? 0), Rows: results.SelectMany(r => (k.Pick(r) ?? []).Select(j => (r.Seed, Jump: j))).Take(6).ToList()))
            .OrderByDescending(k => k.Total)
            .Select(k => $"{k.Label}：{k.Total}件　" + string.Join("　", k.Rows.Select(x => $"seed{x.Seed} {x.Jump}")))
            .ToList();
        var outputMeans = new List<(int Year, double Output, int Seeds)>();
        foreach (int oy in MatchTally.OutputYears)
        {
            var got = completed.Select(r => r.WorldOutputs?.Where(o => o.Year == oy).Select(o => (double?)o.Output).FirstOrDefault()).Where(v => v.HasValue).Select(v => v!.Value).ToList();
            if (got.Count > 0) outputMeans.Add((oy, got.Average(), got.Count));
        }

        double avgDrawdown = completed.Count > 0 ? completed.Average(r => r.MaxDrawdown) : 0;
        int greatDep = completed.Count(r => r.MaxDrawdown > GreatDepressionDrawdown);
        double avgDepEp = completed.Count > 0 ? completed.Average(r => r.DepressionEpisodes) : 0;
        int totalDep = completed.Sum(r => r.DepressionEpisodes);
        int totalOverheat = completed.Sum(r => r.OverheatDepressions);
        int totalHarvest = completed.Sum(r => r.HarvestDepressions);
        double overheatShare = totalDep > 0 ? (double)totalOverheat / totalDep : 0;
        double harvestShare = totalDep > 0 ? (double)totalHarvest / totalDep : 0;

        var polityDist = completed.SelectMany(r => r.Standings).GroupBy(s => s.Polity)
            .Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ToList();
        var polityPlays = completed.SelectMany(r => r.Standings.Select(s => s.Polity).Distinct())
            .GroupBy(p => p).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ToList();

        double avgLeadChanges = completed.Count > 0 ? completed.Average(r => r.LeadChanges) : 0;
        var lawDiv = new List<(string Axis, double MaxShare, string Dist)>();
        var lawSamples = completed.SelectMany(r => r.Standings).ToList();
        if (lawSamples.Count > 0)
        {
            void Axis<T>(string name, Func<NationStanding, T> pick) where T : notnull
            {
                var groups = lawSamples.GroupBy(pick).Select(g => (Val: g.Key.ToString() ?? "", Cnt: g.Count()))
                    .OrderByDescending(x => x.Cnt).ToList();
                double maxShare = (double)groups[0].Cnt / lawSamples.Count;
                string dist = string.Join(" ", groups.Select(g => $"{g.Val}{(double)g.Cnt / lawSamples.Count:P0}"));
                lawDiv.Add((name, maxShare, dist));
            }
            Axis("参政権", s => s.Suffrage);
            Axis("教育法", s => s.Education);
            Axis("報道", s => s.Censorship);
            Axis("労組", s => s.Union);
            Axis("労働時間", s => s.WorkHours);
            Axis("穀物法", s => s.CornLaws);
            Axis("土地改革", s => s.LandReform);
            Axis("農奴解放", s => s.Serf);
            Axis("年金", s => s.Pension);
            Axis("徴兵法", s => s.Conscription);
        }

        var fidelity = HistoricalReference.Evaluate(completed);
        var seedFid = completed.Select(r =>
        {
            var f1 = HistoricalReference.Evaluate([r]);
            return (r.Seed, f1.Select(x => x.Exact).Where(v => !double.IsNaN(v)).DefaultIfEmpty(double.NaN).Average(),
                    f1.Select(x => x.Near).Where(v => !double.IsNaN(v)).DefaultIfEmpty(double.NaN).Average());
        }).ToList();

        int goldSusp = completed.Sum(r => r.GoldSuspensions);
        int goldCoverSusp = completed.Sum(r => r.GoldCoverSuspensions);
        int goldSuspMatches = completed.Count(r => r.GoldSuspensions > 0);

        int bornNations = completed.Sum(r => r.BornNations), removedNations = completed.Sum(r => r.RemovedNations);
        int formations = completed.Sum(r => r.Formations);
        int civilSplits = completed.Sum(r => r.CivilWarSplits);

        return new BatchSummary(n, breakdowns, avgDec, winCounts, deadlocks, late, totalAnom, harnessFail, flags, polityDist, polityPlays,
            avgDrawdown, greatDep, avgDepEp, overheatShare, harvestShare, avgLeadChanges, lawDiv, fidelity, goldSusp, goldCoverSusp, goldSuspMatches,
            bornNations, removedNations, formations, civilSplits, JumpLines: jumpLines, WorldOutputMeans: outputMeans, HarnessIssueLines: harnessLines,
            completed.Count > 0 ? completed.Average(r => r.WarMaxRepeat) : 0,
            completed.Count > 0 ? completed.Average(r => r.WarPairsGe3) : 0,
            completed.Count > 0 ? completed.Average(r => r.WarPairs) : 0,
            completed.OrderByDescending(r => r.WarMaxRepeat).FirstOrDefault() is { } wr ? $"{wr.WarWorstPair}（{wr.WarMaxRepeat}回・seed{wr.Seed}）" : "",
            completed.Count > 0 ? completed.Average(r => r.InterveneChances) : 0,
            completed.Count > 0 ? completed.Average(r => r.PeaceOffers) : 0,
            completed.Count > 0 ? completed.Average(r => r.PeaceBlank) : 0,
            completed.Count > 0 ? completed.Average(r => r.PeaceRefused) : 0,
            completed.SelectMany(r => r.StandingsAt1914 ?? r.Standings)
                .GroupBy(s2 => string.IsNullOrEmpty(s2.Nation) ? s2.Name : s2.Nation)
                .Select(g => (Nation: g.Key, Naval: g.Average(x => x.NavalPower), Land: g.Average(x => x.FleetStock)))
                .OrderByDescending(x => x.Naval).ToList(),
            completed.Count > 0 ? completed.Average(r => r.ElectionsHeld) : 0,
            completed.Sum(r => (long)r.ElectionsHeld) > 0 ? completed.Sum(r => (double)r.ElectionQuarters) / completed.Sum(r => (double)r.ElectionsHeld) : 0,
            completed.Count > 0 ? completed.Average(r => r.TradeGdpMajors) : 0,
            completed.Count > 0 ? completed.Average(r => r.MajorDepressionEpisodes) : 0,
            completed.Count > 0 ? completed.Max(r => r.MajorMaxDrawdown) : 0,
            completed.OrderByDescending(r => r.MajorMaxDrawdown).FirstOrDefault() is { } mdd ? $"{mdd.MajorDdNote}・seed{mdd.Seed}" : "",
            CostTotals: SumCost(results),
            SeedFidelity: seedFid);
    }

    private static long[] SumCost(IEnumerable<MatchResult> results)
    {
        var t = new long[CostLedger.Count];
        foreach (var r in results) CostLedger.AddInto(t, r.Cost);
        return t;
    }

    /// <summary>〔(2239) c346ni〕国ごとの成績表の控え。鍵は World の個体（番号でも名でも nationUid でもない）＝国が消えても後ろの国が前の国の値と比べられない。
    /// 開幕の国だけ政変・順位・人口の跳躍を数える（途中で生まれた国は数えない）。</summary>
    internal sealed class NationTrack
    {
        public bool IsOpening, IsMajor;
        public double PrevScore, PrevLoss, LossRate;
        public double GdpTrend, GdpPeak, PcTrend, PcPeak, HeatPeak, HarvestBad;
        public bool InDepression, InMajorDepression;
        public Polity PolityPrev;
        public readonly List<int> FlipQuarters = [];
        public int RankPrev = -1;
        public double PopPrev;
    }

    /// <summary>〔(2239) c346ni〕1 試合の成績表の数え（損失・傾向と山・恐慌・跳躍・世界の産出）。四半期ごとに <see cref="Quarter"/> へ、その時に居る国の並びと国ごとの順位の点を渡す。</summary>
    internal sealed class MatchTally
    {
        private const double WarmupQuarters = 12, OverheatMark = 0.55, HarvestMark = 0.12, LossRateSmooth = 0.18;
        /// <summary>世界の実質の産出を測る年末（通しの四半期 272・392・524 番目＝1850・1880・1913 年末）。</summary>
        internal static readonly int[] OutputYears = [1850, 1880, 1913];
        private static readonly int[] OutputQuarters = [272, 392, Coefficients.FidelityQuarters];

        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, NationTrack> _tracks = new();
        private readonly HashSet<string> _majorSet = [];
        private double _worldOutPrev, _worldOutThis, _worldTrendPrev, _worldTrendThis;
        private readonly List<(int Year, double Output)> _outputs = [];

        public int OpeningCount { get; private set; }
        public int Born { get; private set; }
        public int Frozen { get; private set; }
        /// <summary>消えた国の数＝開幕＋生まれた−終わりに居る数。同じ四半期の内に生まれて消えた国は、どちらにも数えない（四半期の終わりに居なかった国は控えを持たない）。</summary>
        public int RemovedAt(int endCount) => OpeningCount + Born - endCount;
        public double WorstLossRate; public string WorstLossNation = ""; public double WorstLossGdpQ; public int WorstLossQuarter = -1;
        public int LossRateSkipped; public string LossRateSkipWorst = "";
        public double WorstDrawdown; public int DepressionEpisodes, OverheatDepressions, HarvestDepressions;
        public double MajorMaxDrawdown; public int MajorDepressionEpisodes; public string MajorDdNote = "";
        public readonly BoundedList JumpsRank = new(AnomalySampleCap), JumpsPolity = new(AnomalySampleCap), JumpsPop = new(AnomalySampleCap);
        public IReadOnlyList<(int Year, double Output)> WorldOutputs => _outputs;

        public MatchTally()
        {
            foreach (var he in HistoricalReference.Table) if (he.GdpRank1913 is not null) _majorSet.Add(he.Nation);
        }

        /// <summary>開幕の国の控えを作る（助走の後・最初の四半期の前）。</summary>
        public void Open(IReadOnlyList<World> worlds)
        {
            OpeningCount = worlds.Count;
            foreach (var w in worlds)
            {
                var t = Track(w, out _);
                t.IsOpening = true;
                t.IsMajor = w.SelfPower is { } mp && _majorSet.Contains(mp.BaseName.Length > 0 ? mp.BaseName : mp.Name);
            }
            Born = 0;
        }

        private NationTrack Track(World w, out bool born)
        {
            if (_tracks.TryGetValue(w, out var t)) { born = false; return t; }
            t = new NationTrack { PolityPrev = w.Polity };
            _tracks.Add(w, t);
            Born++;
            born = true;
            return t;
        }

        /// <summary>1 四半期の数え。scores[i] は worlds[i] の順位の点（呼び手が異常の検査と共有して 1 回だけ出す）。</summary>
        public void Quarter(IReadOnlyList<World> worlds, int q, double[] scores)
        {
            int n = worlds.Count;
            var tracks = new NationTrack[n]; var fresh = new bool[n];
            for (int i = 0; i < n; i++) tracks[i] = Track(worlds[i], out fresh[i]);
            _worldOutPrev = _worldOutThis; _worldOutThis = 0;
            _worldTrendPrev = _worldTrendThis; _worldTrendThis = 0;
            for (int i = 0; i < n; i++)
            {
                var w = worlds[i]; var t = tracks[i];
                double gdp = w.GdpPerMonth.Value;
                double PerHead() => (w.GdpPerMonth / System.Math.Max(1.0, w.TotalPopulation)).Value;
                double dLoss = System.Math.Max(0, w.LossFinanced - t.PrevLoss);
                t.PrevLoss = w.LossFinanced;
                double outQ = (w.NominalGdpPerMonth * Calendar.MonthsPerQuarter).Value;
                _worldOutThis += outQ;
                if (q >= WarmupQuarters)
                {
                    double floorOut = _worldOutPrev > 0 ? _worldOutPrev / System.Math.Max(1, n) * LossRateMinOutputShare : 1.0;
                    if (outQ <= floorOut) { if (dLoss > 0) { LossRateSkipped++; if (LossRateSkipWorst.Length == 0) LossRateSkipWorst = $"{w.SelfPower?.Name}(Q{q + 1}・産出{outQ:F0})"; } }
                    else
                    {
                        t.LossRate = PoliticalQuantities.Toward(t.LossRate, dLoss / outQ, LossRateSmooth);
                        if (t.LossRate > WorstLossRate)
                        {
                            WorstLossRate = t.LossRate;
                            WorstLossNation = w.SelfPower?.Name ?? w.Region.Name;
                            WorstLossGdpQ = outQ; WorstLossQuarter = q + 1;
                        }
                    }
                }
                if (q >= WarmupQuarters)
                {
                    if (fresh[i])
                    {
                        // 途中で生まれた国は生まれた四半期の値から始める（0 から寄せない）
                        t.GdpTrend = gdp; t.GdpPeak = gdp;
                        double pcb = PerHead(); t.PcTrend = pcb; t.PcPeak = pcb;
                    }
                    else
                    {
                        t.GdpTrend = PoliticalQuantities.Toward(t.GdpTrend, gdp, w.Coef.GdpTrendSmoothing);
                        if (t.GdpTrend > t.GdpPeak) t.GdpPeak = t.GdpTrend;
                    }
                    _worldTrendThis += t.GdpTrend;
                    double ddFloor = _worldTrendPrev > 0 ? _worldTrendPrev / System.Math.Max(1, n) * LossRateMinOutputShare : 1.0;
                    double dd = t.GdpPeak > ddFloor ? 1.0 - t.GdpTrend / t.GdpPeak : 0;
                    if (dd > WorstDrawdown) WorstDrawdown = dd;
                    if (t.IsMajor)
                    {
                        double pc = PerHead();
                        t.PcTrend = PoliticalQuantities.Toward(t.PcTrend, pc, w.Coef.GdpTrendSmoothing);
                        if (t.PcTrend > t.PcPeak) t.PcPeak = t.PcTrend;
                        double ddPc = t.PcPeak > 0 && t.GdpPeak > ddFloor ? 1.0 - t.PcTrend / t.PcPeak : 0;
                        if (ddPc > MajorMaxDrawdown)
                        {
                            MajorMaxDrawdown = ddPc;
                            MajorDdNote = $"{w.SelfPower?.Name ?? w.Region.Name}・Q{q + 1}{(w.AtWarNow ? "・戦時" : "")}";
                        }
                        if (!t.InMajorDepression && ddPc > DepressionEnterDrawdown) { t.InMajorDepression = true; MajorDepressionEpisodes++; }
                        else if (t.InMajorDepression && ddPc < DepressionExitDrawdown) t.InMajorDepression = false;
                    }
                    t.HeatPeak = Math.Max(w.FinancialHeat, t.HeatPeak * HeatPeakDecay);
                    t.HarvestBad = Math.Max(1.0 - w.HarvestFactor, t.HarvestBad * HarvestBadDecay);
                    if (!t.InDepression && dd > DepressionEnterDrawdown)
                    {
                        t.InDepression = true; DepressionEpisodes++;
                        if (t.HeatPeak > OverheatMark) OverheatDepressions++;
                        if (t.HarvestBad > HarvestMark) HarvestDepressions++;
                    }
                    else if (t.InDepression && dd < DepressionExitDrawdown) t.InDepression = false;
                }
                else { t.GdpTrend = gdp; t.GdpPeak = gdp; double pc0 = PerHead(); t.PcTrend = pc0; t.PcPeak = pc0; }
            }
            for (int i = 0; i < n; i++)
            {
                var jw = worlds[i]; var t = tracks[i];
                if (!t.IsOpening || jw.Polity == t.PolityPrev) continue;
                t.PolityPrev = jw.Polity;
                t.FlipQuarters.Add(q);
                int within = 0; foreach (var fq in t.FlipQuarters) if (q - fq <= Calendar.QuartersPerYear * 10) within++;
                if (within == 3)
                    JumpsPolity.Add($"Q{q + 1} {jw.SelfPower?.BaseName ?? jw.Region.Name}：10年内に政変3回");
            }
            if ((q + 1) % Calendar.QuartersPerYear == 0)
            {
                for (int i = 0; i < n; i++)
                {
                    var t = tracks[i];
                    if (!t.IsOpening) continue;
                    int rank = 1;
                    for (int jj = 0; jj < scores.Length; jj++) if (scores[jj] > scores[i]) rank++;
                    var jw = worlds[i];
                    string jn = jw.SelfPower?.BaseName ?? jw.Region.Name;
                    if (t.RankPrev > 0 && System.Math.Abs(rank - t.RankPrev) >= JumpRankSteps)
                        JumpsRank.Add($"Q{q + 1} {jn}：順位{t.RankPrev}位→{rank}位（1年で{System.Math.Abs(rank - t.RankPrev)}ランク）");
                    t.RankPrev = rank;
                    double popNow = jw.TotalPopulation;
                    if (t.PopPrev > 1e-9 && popNow > t.PopPrev * (1.0 + JumpPopGrowthMax))
                        JumpsPop.Add($"Q{q + 1} {jn}：人口が1年で{(popNow / t.PopPrev - 1.0):P0}増（併合を含む・物理上限{JumpPopGrowthMax:P0}超）");
                    t.PopPrev = popNow;
                }
            }
            if (System.Array.IndexOf(OutputQuarters, q + 1) is var oi and >= 0)
            {
                double sum = 0;
                foreach (var w in worlds) sum += Calendar.PerMonthToPerYear(w.GdpPerMonth.Value);
                _outputs.Add((OutputYears[oi], sum));
            }
            if (q > 0)
            {
                bool same = true;
                for (int i = 0; i < n; i++) if (Math.Abs(scores[i] - tracks[i].PrevScore) > 1e-6) { same = false; break; }
                Frozen = same ? Frozen + 1 : 0;
            }
            for (int i = 0; i < n; i++) tracks[i].PrevScore = scores[i];
        }
    }
}
