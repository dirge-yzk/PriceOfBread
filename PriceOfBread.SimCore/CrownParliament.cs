namespace PriceOfBread.SimCore;

public static class CrownParliament
{
    private const int RegimeFamilyCount = 4;
    internal const double CrownRollbackLegitimacyMin = 0.7;
    internal const double CrownRollbackArmyAllegianceMin = 0.3;

    /// <summary>破産による議会の召集の増分＝率×s×max(0, DebtGrip−統制力)（s＝利払い÷（歳入＋国庫÷12〔Fiscal.InterestBase〕）÷MaxInterestShareOfRevenue を 0〜1 に収めた比）。読むだけ（状態を変えない）。画面も同じ関数を読む。率が 0 なら 0。</summary>
    internal static double SummonDelta(World w, Coefficients c, out double interestShare)
    {
        interestShare = 0;
        if (!(c.SummonParliamentRate > 0)) return 0;
        double rev = Fiscal.InterestBase(w).Value;
        double x = !(rev > 0) ? 0 : w.LastInterestPerMonth.Value / rev;
        interestShare = x;
        double s = PoliticalQuantities.Clamp01(x / c.MaxInterestShareOfRevenue.Value);
        double t = PowerShares.DebtGrip(w);
        return c.SummonParliamentRate * s * System.Math.Max(0, t - w.ParliamentControl);
    }

    /// <summary>(2352) 王権の巻き返し（1907 六三クーデタ）の増分＝門が開けば −率、閉じていれば 0。読むだけ（状態を変えない）。Step と画面が同じ関数を読む。</summary>
    internal static double RollbackDelta(World w, Coefficients c)
        => c.SummonParliamentRate > 0 && w.Crown != CrownForm.None && w.CoopParliamentCrown < -0.5
           && w.Legitimacy > CrownRollbackLegitimacyMin && w.ArmyAllegiance > CrownRollbackArmyAllegianceMin
            ? -c.SummonParliamentRate : 0;

    /// <summary>(2352) 連続動学（P3b）の 3 経路が読む思想の支持（全国の思想の分布から 1 度だけ計る＝Step の中で 2 度計らない）。Crown は王権の形が在る時だけ（無ければ 0）。</summary>
    internal readonly record struct PolitySupport(double Cur, double Rep, double Inertia, double Crown, double Republic, double Monarchy);

    internal static PolitySupport PolitySupportOf(World w, Coefficients c)
    {
        var agg = Ideologies.National(w);
        double S(Polity p) => Ideologies.SupportAt(agg, Ideologies.BasePolityCoord(p), c.IdeologyAffinitySlope);
        double cur = Ideologies.SupportAt(agg, PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c), c.IdeologyAffinitySlope);
        double mon = S(Polity.ConstitutionalMonarchy), rpb = S(Polity.Republic);
        double crown = w.Crown != CrownForm.None
            ? System.Math.Max(S(Polity.Absolutist), System.Math.Max(S(Polity.Despotic), S(Polity.Shogunate))) : 0;
        return new PolitySupport(cur, System.Math.Max(mon, rpb), c.PolityInertia * w.Legitimacy, crown, rpb, mon);
    }

    /// <summary>(2352) 議会の圧力（漸進の立憲化）の門と増分＝率×(代議制の支持−現政体の支持)。門＝率が正・差が慣性を超える・動員が実効の治安維持力を超える。閉じていれば false・delta 0。読むだけ。challenge と coerce は画面の字用（門が差で閉じた時 coerce は 0）。</summary>
    internal static bool TryParliamentPressure(World w, Coefficients c, in PolitySupport s, out double delta, out double challenge, out double coerce)
    {
        delta = 0; coerce = 0;
        challenge = w.ReformistPower + w.RadicalPower;
        if (!(c.ParliamentPressureRate > 0 && s.Rep - s.Cur > s.Inertia)) return false;
        coerce = PoliticalQuantities.EffectiveCoerce(w, c);
        if (!(challenge > coerce)) return false;
        delta = c.ParliamentPressureRate * (s.Rep - s.Cur);
        return true;
    }

    /// <summary>(2352) 王権の圧力（反動の常時項）の門と割合 k＝率×(王権の形の支持−代議制の支持)×正統性。Step は統制力×(1−k) の掛け算のまま（足す形へ替えるとビットがずれる）。閉じていれば false・k 0。読むだけ。</summary>
    internal static bool TryCrownPressure(World w, Coefficients c, in PolitySupport s, out double share)
    {
        share = 0;
        if (!(c.ParliamentPressureRate > 0 && w.Crown != CrownForm.None && s.Crown > s.Rep)) return false;
        share = c.ParliamentPressureRate * (s.Crown - s.Rep) * w.Legitimacy;
        return true;
    }

    /// <summary>(2352) 軍の圧力（統帥権）の門と減分＝率×兵士の思想の傾き×軍の政治力。門＝率が正・傾きが正。閉じていれば false・amount 0。読むだけ。</summary>
    internal static bool TryArmyPressure(World w, Coefficients c, double lean, out double amount, out double armyPower)
    {
        amount = 0; armyPower = 0;
        if (!(c.ArmyPcPressure > 0 && lean > 0)) return false;
        armyPower = PolicyPreferences.ArmyPower(w);
        amount = c.ArmyPcPressure * lean * armyPower;
        return true;
    }

    public static void Step(World w, Coefficients c)
    {
        double target = ParliamentControlTarget(w.Polity);
        if (w.ParliamentControl < 0)
            w.ParliamentControl = target;
        if (c.SummonParliamentRate > 0)
        {
            w.ParliamentControl = w.ParliamentControl + SummonDelta(w, c, out _);
        }
        double rollback = RollbackDelta(w, c);
        if (rollback != 0)
            w.ParliamentControl = System.Math.Max(0, w.ParliamentControl + rollback);   // + (−率) は − 率とビットが同じ

        bool hasLegislature = PolicyPreferences.HasLegislature(w.Polity);
        if (hasLegislature && w.ParliamentEnabled)
        {
            double classAffinity = w.Crown != CrownForm.None ? w.PartySeats[0] - w.PartySeats[2] : 0.0;
            double policyDist = PolicyDistance(w);
            double memory = System.Math.Min(1.0, w.MandateSpent);
            w.CoopParliamentCrown =
                c.CoopClassAffinityWeight * classAffinity - c.CoopPolicyGapWeight * policyDist - c.CoopConflictMemoryWeight * memory;
        }
        else w.CoopParliamentCrown = 0;

        double lean = SoldierCrownLean(w);
        double milAff = c.ArmyMilitarismAffinity * PoliticalQuantities.OfficerAppointmentCrownward(w);

        w.CoopPublicRegime = System.Math.Clamp(-c.WantWeight * Politics.AvgMassLivingWant(w) - Politics.AvgMassMilitancy(w), -1, 1);   // (1746) 満足の項を大衆の符号つきの不満度へ付け替えた（中立点＝参照点・台帳 B018）＝正の側が残る（政体の実績が負に張り付かない）

        if (w.Seizure == SeizureForm.None)
        {
            var sup = PolitySupportOf(w, c);
            if (TryParliamentPressure(w, c, sup, out double pressure, out _, out _))
                w.ParliamentControl = PoliticalQuantities.Clamp01(w.ParliamentControl + pressure);
            if (TryCrownPressure(w, c, sup, out double crownShare))
                w.ParliamentControl = w.ParliamentControl * (1.0 - crownShare);
            if (TryArmyPressure(w, c, lean, out double armyCut, out _))
                w.ParliamentControl = System.Math.Max(0, w.ParliamentControl - armyCut);
            if (w.Crown != CrownForm.None && w.Seizure == SeizureForm.None
                && w.ParliamentControl >= c.ConstitutionalControlFloor
                && sup.Republic - sup.Monarchy > sup.Inertia)
            {
                w.Crown = CrownForm.None;
                Instruments.CrownSourceIfOn(w, 4);
                w.LogAdd(EventForm.CrownAbolished, w.Year, [EventRef.Actor(w.SelfPower)]);
            }
            if (w.Seizure == SeizureForm.None)
            {
                if (w.Crown == CrownForm.Shogunate)
                {
                    double tension = w.Diplomacy is { } sdip && w.SelfPower is { } ssp ? sdip.MaxTension(ssp) : 0;
                    double mil = Politics.AvgMassMilitancy(w);
                    bool external = tension > c.ShogunateEndTension;
                    bool fromBelow = mil > c.ShogunateEndMilitancy;
                    if (external || fromBelow)
                    {
                        w.Crown = CrownForm.Absolutist;
                        Instruments.CrownSourceIfOn(w, 5);
                        if (fromBelow && mil >= tension / Diplomacy.TensionMax)
                        {
                            w.ParliamentControl = System.Math.Max(w.ParliamentControl, c.ConstitutionalControlFloor);
                            w.LogAdd(EventForm.ShogunateToParliament, w.Year, [EventRef.Actor(w.SelfPower)]);
                        }
                        else w.LogAdd(EventForm.ShogunateToDirectRule, w.Year, [EventRef.Actor(w.SelfPower)]);
                    }
                }
            }
        }

        {
            var derived = LabelFromAxes(w, c);
            if (derived != w.Polity)
            {
                w.RegimeTenureQuarters = 0;
                w.Polity = derived;
                Politics.RaiseFoundingInstitutions(w, allowRevoke: true);
                w.LogAdd(EventForm.GovernanceChanged, w.Year, [EventRef.Actor(w.SelfPower)], PlayText.PolityRegimeJa(derived));
            }
        }

        w.ArmyAllegiance = System.Math.Clamp(lean + milAff, -1, 1);

        w.RegimeTenureQuarters++;
        for (int i = 0; i < RegimeFamilyCount; i++) w.RegimeTrackRecord[i] *= 1.0 - c.RegimeRecordDecay;
        w.RecentRegimeChanges *= 1.0 - w.ReplacementRate(Calendar.MonthsPerQuarter);
        double record = w.CoopPublicRegime;
        if (record > 0)
            record *= PoliticalQuantities.Clamp01(w.RegimeTenureQuarters / (Calendar.QuartersPerYear * System.Math.Max(1.0, c.RegimeRecordSuccessTenureGate)));
        int fam = RegimeFamily(w.Polity);
        w.RegimeTrackRecord[fam] = PoliticalQuantities.ClampOr(w.RegimeTrackRecord[fam] + c.RegimeRecordAccumRate * record, -1, 1, 0);
    }

    internal static int RegimeFamily(Polity p) => p switch
    {
        Polity.Absolutist or Polity.Despotic or Polity.Shogunate => 0,
        Polity.ConstitutionalMonarchy or Polity.Republic => 1,
        Polity.MilitaryDictatorship or Polity.BourgeoisDictatorship => 2,
        _ => 3,
    };

    public static void ApplyRegime(World w, Coefficients c, Polity target)
    {
        switch (target)
        {
            case Polity.Republic: w.Crown = CrownForm.None; w.Seizure = SeizureForm.None; break;
            case Polity.ProletarianDictatorship: w.Crown = CrownForm.None; w.Seizure = SeizureForm.Proletarian; break;
            case Polity.ConstitutionalMonarchy: if (w.Crown == CrownForm.None) w.Crown = CrownForm.Absolutist; w.Seizure = SeizureForm.None; break;
            case Polity.Absolutist: w.Crown = CrownForm.Absolutist; w.Seizure = SeizureForm.None; break;
            case Polity.Despotic: w.Crown = CrownForm.Despotic; w.Seizure = SeizureForm.None; break;
            case Polity.Shogunate: w.Crown = CrownForm.Shogunate; w.Seizure = SeizureForm.None; break;
            case Polity.BourgeoisDictatorship: w.Seizure = SeizureForm.Bourgeois; break;
            case Polity.MilitaryDictatorship: w.Seizure = SeizureForm.Military; break;
            case Polity.Anarchy: w.Seizure = SeizureForm.Anarchy; break;
        }
        if (w.Polity != target)
        {
            w.RegimeTenureQuarters = 0;
            w.RecentRegimeChanges += 1;
        }
        w.Polity = target;
        w.ParliamentControl = ParliamentControlTarget(target);
    }

    public static Polity LabelFromAxes(World w, Coefficients c)
    {
        switch (w.Seizure)
        {
            case SeizureForm.Anarchy: return Polity.Anarchy;
            case SeizureForm.Military: return Polity.MilitaryDictatorship;
            case SeizureForm.Proletarian: return Polity.ProletarianDictatorship;
            case SeizureForm.Bourgeois: return Polity.BourgeoisDictatorship;
        }
        double floor = PolicyPreferences.HasLegislature(w.Polity)
            ? c.ConstitutionalControlExit : c.ConstitutionalControlFloor;
        if (w.ParliamentControl >= floor)
            return w.Crown == CrownForm.None ? Polity.Republic : Polity.ConstitutionalMonarchy;
        if (w.Crown == CrownForm.None) return Polity.Republic;
        return w.Crown switch
        {
            CrownForm.Absolutist => Polity.Absolutist,
            CrownForm.Despotic => Polity.Despotic,
            CrownForm.Shogunate => Polity.Shogunate,
            _ => Polity.BourgeoisDictatorship,
        };
    }

    private static double ParliamentControlTarget(Polity p) => p switch
    {
        Polity.Republic => 1.0,
        Polity.ConstitutionalMonarchy => 0.65,
        Polity.BourgeoisDictatorship => 0.30,
        Polity.ProletarianDictatorship => 0.20,
        Polity.MilitaryDictatorship => 0.10,
        _ => 0.0,
    };

    internal static double SoldierCrownLean(World w)
    {
        double sum = 0, size = 0;
        foreach (var p in w.AllPops())
        {
            if (!p.IsSoldier) continue;
            var s = p.IdeologyShares;
            double crown = 0, anti = 0;
            for (int i = 0; i < Ideologies.Count; i++)
                if (PoliticalQuantities.FamilyOf(i) == 0) crown += s[i]; else anti += s[i];
            sum += (crown - anti) * p.Size;
            size += p.Size;
        }
        return size > 1e-9 ? sum / size : 0.0;
    }

    private static class EnumSpan<T> where T : struct, System.Enum
    {
        internal static readonly int Range = System.Enum.GetValues<T>().Length - 1;
    }

    private static double PolicyDistance(World w)
    {
        var p = w.Policy;
        double sum = 0; int n = 0;
        void Enum2<T>(T cur, T tgt) where T : struct, System.Enum
        {
            int range = EnumSpan<T>.Range;   // (1589) S11-053 列挙の幅は型ごとに 1 回
            if (range <= 0) return;
            sum += System.Math.Abs(System.Convert.ToInt32(tgt) - System.Convert.ToInt32(cur)) / (double)range; n++;
        }
        void Slider(double cur, double tgt) { sum += PoliticalQuantities.Clamp01(System.Math.Abs(tgt - cur)); n++; }

        Enum2(w.Suffrage, p.Suffrage);
        Enum2(w.EducationLaw, p.EducationLaw);
        Enum2(w.Censorship, p.Censorship);
        Enum2(w.LaborUnion, p.LaborUnion);
        Enum2(w.WorkHours, p.WorkHours);
        Enum2(w.CornLaws, p.CornLaws);
        Enum2(w.LandReform, p.LandReform);
        Enum2(w.SerfEmancipation, p.SerfEmancipation);
        Enum2(w.WomenRights, p.WomenRights);
        Slider(w.Tariff, p.TariffTarget);
        Slider(w.SocialSecurity, p.SocialSecurityTarget);
        Slider(w.ProgressiveTax, p.ProgressiveTaxTarget);
        Slider(w.TaxRate.Value, p.IncomeTaxTarget);
        return n > 0 ? sum / n : 0.0;
    }
}
