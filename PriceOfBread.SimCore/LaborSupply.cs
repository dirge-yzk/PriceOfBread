namespace PriceOfBread.SimCore;

public static class LaborSupply
{
    private static bool HasSchool(Region r) => Catalog.EducationId < r.Markets.Length;

    private static double Need(double supplyFill) => PoliticalQuantities.Clamp01(1.0 - supplyFill);

    public static double FemaleParticipation(Region r, Coefficients c, double supplyFill)
        => PoliticalQuantities.Clamp01(r.FemaleParticipation + c.FemaleNeedWeight * Need(supplyFill) * r.WomenWageRetention);

    public static double ChildLaborRate(Pop p, Region r, Coefficients c, double supplyFill)
    {
        double schoolAttend = HasSchool(r) ? p.EducationFill * (1.0 - Need(supplyFill)) : 0.0;
        return PoliticalQuantities.Clamp01(r.ChildLaborLegal * (1.0 - schoolAttend));
    }

    /// <summary>大人の働き手（人口 1 人あたり・成人男性に直した人数）＝15〜64 歳の男＋女×参加×女の重み＋老いの割引×（65 歳以上の同じ和）。</summary>
    internal static double AdultWork(double[] ages, Coefficients c, double part, double wF)
        => Pop.AgeShareOfSpan(ages, AgeSpan.Work15To65, 0) + Pop.AgeShareOfSpan(ages, AgeSpan.Work15To65, 1) * part * wF
         + c.OldLaborFactor * (Pop.AgeShareOfSpan(ages, AgeSpan.Old65Up, 0) + Pop.AgeShareOfSpan(ages, AgeSpan.Old65Up, 1) * part * wF);

    // (2210) c340lb 労働の基準＝世界の定数（台帳 A143 の線 1）。標準の人口・動力 0・子の労働 0 の働き手で割る＝能力の 1 は〈標準の人口〉。
    // 兵士を抜かれた層・戦死で男が減った層は 1 を下回り、機械と子の労働で上回る。基準に子の労働 0 を取るので、子が全員働くと 9.3% 上ぶれる（作り方の 7.0 の水準と一緒に農の手間の線で決める）。
    /// <summary>技師の標準の人口の、大人の女の割合。Simulation が開幕の技師に置く値と同じ（ずれは LaborBaseTests が見る）。</summary>
    internal const double EngineerAdultFemaleShare = 0.02;
    private static readonly double[] EngineerAges = StdEngineerAges();

    private static double[] StdEngineerAges()
    {
        var p = new Pop();
        p.SetAdultFemaleShare(EngineerAdultFemaleShare);
        return p.Ages;
    }

    /// <summary>手作業の基準（工場労働力か農業労働力を売る層）。</summary>
    internal static double HandLaborBase(Coefficients c) => AdultWork(Pop.StdAgesRef, c, c.FemalePartBase, c.FemaleHandLaborWeight);

    /// <summary>技師の基準（高度労働力だけを売る層）。</summary>
    internal static double EngineerLaborBase(Coefficients c) => AdultWork(EngineerAges, c, c.FemalePartBase, 1.0);

    /// <summary>1 週の出来が一番多い時間。法の無い工場はこの時間まで働く（これより長くは疲れで出来が減る）。</summary>
    internal const double PeakWeekHours = 63.0;
    private const double WorkDaysPerWeek = 6.0;

    /// <summary>週 <paramref name="hours"/> 時間働いた 1 人の出来（疲れの無い時間に直した数）＝h÷(1＋(h÷63)の 8 乗÷7)。</summary>
    internal static double WeekOutput(double hours)
    {
        double x = hours / PeakWeekHours, x2 = x * x, x4 = x2 * x2;
        return hours / (1.0 + x4 * x4 / 7.0);
    }

    /// <summary>労働時間の法が全員に届いた時の、工場の働き手の出来の倍（法が無い時を 1）。無制限と 12 時間は 1＝縛らない。</summary>
    internal static double LawHoursOutput(WorkHours law)
        => WeekOutput(System.Math.Min(PeakWeekHours, law.Hours() * WorkDaysPerWeek)) / WeekOutput(PeakWeekHours);
}
