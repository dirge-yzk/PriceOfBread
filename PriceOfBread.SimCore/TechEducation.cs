namespace PriceOfBread.SimCore;

public static class TechEducation
{
    internal static double MotherLiteracyRatio(Coefficients c, double womenWageRetention) => c.FemaleLitFloor + (1.0 - c.FemaleLitFloor) * womenWageRetention;

    private const double LiteracyRateNone = 0.0001;
    private const double LiteracyRateReligious = 0.004;
    private const double LiteracyRatePublic = 0.005;
    private const double LiteracyRateCompulsory = 0.007;

    /// <summary>投資の吸収＝平均の識字÷満額の識字（0〜1）。読める人の割合だけで決まり、報道と教育の法は読まない（台帳 A150・(2228)）。
    /// <paramref name="avgLiteracy"/>＝呼び手が月の頭に数えた国の平均の識字（州ごとの数え直しを避ける）。渡さなければここで数える。</summary>
    internal static double AbsorptionOf(World w, Coefficients c, double? avgLiteracy = null)
        => PoliticalQuantities.Clamp01((avgLiteracy ?? PoliticalQuantities.AvgLiteracy(w)) / c.EliteForFullTech);

    public static void GrowLiteracy(World w, Coefficients c)
    {
        double baseSpeed = w.WarmupFrozen ? 0 : LiteracyRate(w.EducationLaw);
        double motherLit = MotherLiteracyRatio(c, w.WomenWageRetention), schoolNow = Politics.ConsciousnessConversion(w.EducationLaw);
        if (baseSpeed > 0)
            foreach (var r in w.Regions)
            {
                foreach (var p in r.Pops)
                {
                    if (p.IsCriminal) continue;
                    double lit0 = p.Literacy;
                    if (p.Literacy < p.EducationFill)
                    {
                        double litFactor = 1.0 + c.ChildLaborLiteracyPenalty * (1.0 - LaborSupply.ChildLaborRate(p, r, c, p.SupplyFill));
                        p.Literacy = PoliticalQuantities.Toward(p.Literacy, p.EducationFill, baseSpeed * litFactor);
                    }
                    else if (p.Literacy > p.EducationFill)
                        p.Literacy = p.GenerationalMix(p.Literacy, Math.Max(p.EducationFill, motherLit * p.Literacy), 1);
                    if (p.Literacy > 0)
                    {
                        // 前の中身のまま＝残った読み手と、若者のうち就学を超えて母から字を覚えた人（親の中身を継ぐ）。残りの読み手は今の法の学校で字を覚えた人
                        double enter = p.GenerationalMix(0, 1, 1), kept = (1.0 - enter) * lit0 + enter * Math.Max(0, motherLit * lit0 - p.EducationFill);
                        p.SchoolingConvStock = schoolNow + (p.SchoolingConvStock - schoolNow) * kept / p.Literacy;
                    }
                }
            }
    }

    private static double LiteracyRate(EducationLaw law) => law switch
    {
        EducationLaw.None => LiteracyRateNone,
        EducationLaw.Religious => LiteracyRateReligious,
        EducationLaw.Public => LiteracyRatePublic,
        EducationLaw.Compulsory => LiteracyRateCompulsory,
        _ => 0.0,
    };
}
