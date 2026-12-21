namespace PriceOfBread.SimCore;

public static class Privileges
{
    public const int Tithe = 0;
    public const int TaxExemption = 1;
    public const int VestedOffice = 2;
    public const int Seigneurial = 3;
    public const int Monopoly = 4;
    public const int Count = 5;
    public static readonly string[] Names = ["十分の一税", "身分制免税", "既得の官職", "領主権", "特許会社"];
    public static readonly int[] Beneficiary = [PopClass.Clergy, PopClass.Noble, PopClass.Bureaucrat, PopClass.Noble, PopClass.Capitalist];

    public static double EstateDegree(World w) => EstateDegreeFor(w.Bureaucracy);
    public static double EstateDegreeFor(BureaucracyLaw b) => b switch { BureaucracyLaw.Spoils => 1.0, BureaucracyLaw.MeritExam => 0.5, _ => 0.0 };
    public static double LandReformDegreeFor(ReformLevel lr) => lr switch { ReformLevel.None => 1.0, ReformLevel.Limited => 0.5, _ => 0.0 };
    public static double SeigneurialDegree(World w) => LandReformDegreeFor(w.SerfEmancipation);
    public static double IntermediaryDegree(World w) => IntermediaryDegreeFor(w.Bureaucracy, w.LandReform);
    public static double IntermediaryDegreeFor(BureaucracyLaw b, ReformLevel lr) => System.Math.Max(EstateDegreeFor(b), LandReformDegreeFor(lr));

    public static double TitheDegree(World w, Coefficients c) => TitheDegreeFor(w.StateReligion, c);
    public static double TitheDegreeFor(StateReligionLaw s, Coefficients c)
        => !(c.TitheRate.Value > 0) ? 0.0
         : s switch { StateReligionLaw.InnerFreedom => c.InnerFreedomTithe, StateReligionLaw.ReligiousFreedom => c.ReligiousFreedomTithe, StateReligionLaw.StateAtheism => 0.0, _ => 1.0 };

    public static double TaxExemptionDegree(World w, Coefficients c)
        => !(c.PrivilegeTaxDiscount.Value > 0) ? 0.0
         : (w.Polity is Polity.Absolutist or Polity.Despotic or Polity.Shogunate ? c.PrivilegeTaxDiscount.Value : 0.0);

    public static double MonopolyDegree(World w, Coefficients c)
    {
        double best = 0;
        foreach (var r in w.Regions)
        {
            double d = EconomyStep.MonopolyDegree(r, c, 1.0);
            if (d > best) best = d;
        }
        return best;
    }

    public static double Degree(World w, Coefficients c, int kind) => kind switch
    {
        Tithe => TitheDegree(w, c),
        TaxExemption => TaxExemptionDegree(w, c),
        VestedOffice => EstateDegree(w),
        Seigneurial => SeigneurialDegree(w),
        Monopoly => MonopolyDegree(w, c),
        _ => 0.0,
    };

    public static bool Enabled(Coefficients c, int kind) => kind switch
    {
        Tithe => c.TitheRate.Value > 0,
        TaxExemption => c.PrivilegeTaxDiscount.Value > 0,
        VestedOffice => true,
        Seigneurial => true,
        Monopoly => c.MonopolyRentPremium > 0,
        _ => false,
    };

    public static bool HeldBy(int kind, int classId)
        => kind == TaxExemption ? classId is PopClass.Noble or PopClass.Clergy : Beneficiary[kind] == classId;

    public static double TaxAssessment(World w, Coefficients c, Pop p)
        => p.Closed && !p.IsSoldier ? 1.0 - TaxExemptionDegree(w, c) : 1.0;
}
