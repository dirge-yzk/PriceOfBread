namespace PriceOfBread.SimCore;

public static class InterestGroups
{
    public static (double Traditional, double Modern, double Mass) Blocs(World w)
    {
        var k = Context(w);
        double trad = 0, modern = 0, mass = 0;
        foreach (var (_, p) in w.AllPopsWithRegion())
        {
            double pw = PopWeight(w, p, k);
            if (p.Closed) trad += pw;
            else if (p.IsModernElite) modern += pw;
            else mass += pw;
        }
        return (trad, modern, mass);
    }

    internal readonly record struct WeightContext(double TotalWealth, double TotalPop, double Beta, Suffrage Eff, double ClosedMul);

    internal static WeightContext Context(World w)
    {
        var (totalWealth, totalPop) = w.PopSums is { } win ? win.LandedTotals(w) : ComputeLandedTotals(w);
        return new WeightContext(totalWealth, totalPop, w.Coef.InterestGroupHeadcountWeight, w.Suffrage,
            1.0 + w.Coef.MilitarismClout * PoliticalQuantities.MilitaryPoliticalRatio(w));
    }

    internal static double PopWeight(World w, Pop p, in WeightContext k)
    {
        double lw = LandedWealthOf(w, p), sz = p.Size;
        double wealthShare = k.TotalWealth > 1e-9 ? lw / k.TotalWealth : 0;
        double share = k.Beta > 0 && k.TotalPop > 1e-9
            ? (1.0 - k.Beta) * wealthShare + k.Beta * (sz / k.TotalPop)
            : wealthShare;
        return share * PoliticalWeight(p, k.Eff, k.ClosedMul, w.Coef);
    }

    private static double LandedWealthOf(World w, Pop p)
        => Math.Max(0, p.Savings.Value)
            + (p.Closed && w.Coef.LandedPowerCapitalization > 0 ? w.Coef.LandedPowerCapitalization * Math.Max(0, p.LandRentPerMonth.Value) : 0);

    internal static (double Wealth, double Pop) ComputeLandedTotals(World w)
    {
        double totalWealth = 0, totalPop = 0;
        foreach (var (_, p) in w.AllPopsWithRegion())
        {
            totalWealth += LandedWealthOf(w, p); totalPop += p.Size;
        }
        return (totalWealth, totalPop);
    }

    public static double SuffrageInclusion(World w, Region r, Pop p) => SuffrageInclusion(r, p, w.ColonialSuffrage, w.MigrantNativeSuffrage);

    /// <summary>(1857) 法の段を渡して読む口（2 法の好みが 1 段先の算入を読む）。式は上の口と同じ 1 本。</summary>
    internal static double SuffrageInclusion(Region r, Pop p, ColonialSuffrageLaw colonial, MigrantNativeSuffrageLaw migrant)
    {
        double core = p.CoreEthnicShare.Value;
        if (!(core >= 0 && core <= 1)) core = 1.0;
        if (r.Tier == RegionTier.Colonial)
            return colonial switch
            {
                ColonialSuffrageLaw.Full => 1.0,
                ColonialSuffrageLaw.OwnNationals => core,
                _ => 0.0,
            };
        return migrant == MigrantNativeSuffrageLaw.Granted ? 1.0 : core;
    }

    private static double PoliticalWeight(Pop p, Suffrage s, double closedMul, Coefficients c)
        => p.Closed ? closedMul
                    : FranchiseVoice(p, s, c) / 0.5;

    /// <summary>選挙権の段による声の門（近代エリートは Census から・その他は AdultMale から）。Politics・Parliament・FranchiseVoice の同じ式。</summary>
    internal static double SuffrageGate(Suffrage s, bool modernElite, Coefficients c)
        => modernElite ? (s >= Suffrage.Census ? 1.0 : c.ModernEliteSubCensusVoice)
                       : (s >= Suffrage.AdultMale ? 1.0 : 0.0);

    public static double FranchiseVoice(Pop p, Suffrage s, Coefficients c)
    {
        double gate = p.Closed ? 1.0 : SuffrageGate(s, p.IsModernElite, c);
        if (gate == 0.0) return gate;   // 門 0 なら gate×fem は gate と同じビット（fem は 0 以上の有限）＝年齢の走査を飛ばす
        // 21 歳以上の全体と女の和を 1 回の走査で取る（Pop.AgeShareOf の 2 回の走査と同じ層の順・同じ式＝同じビット）。
        double a21 = 0, f21 = 0;
        if (s < Suffrage.Universal)
        {
            var ages = p.Ages;
            var lay = AgeLayout.OfLength(ages.Length);
            for (int b = 0; b < lay.Bands; b++)
            {
                double ov = lay.Overlap(b, 21, double.PositiveInfinity);
                if (ov > 0) { a21 += ov * (ages[2 * b] + ages[2 * b + 1]); f21 += ov * ages[2 * b + 1]; }
            }
        }
        double fem = s >= Suffrage.Universal ? 1.0 : a21 > 1e-300 ? 1.0 - f21 / a21 : 0.5;
        return gate * fem;
    }

    public static double SeatVoice(World w, Region r, Pop p, Suffrage s)
        => SeatVoice(r, p, FranchiseVoice(p, s, w.Coef), w.ColonialSuffrage, w.MigrantNativeSuffrage);

    /// <summary>(1861) 議席の声の 1 本の定義：選挙権の声 v（FranchiseVoice）に、植民地格の州だけ 2 法の段の算入を掛ける。
    /// 上の口は国の今の段で呼ぶ。2 法の好み（PolicyPreferences.ScopeCell）は段を渡してこの口だけで声を数える。</summary>
    internal static double SeatVoice(Region r, Pop p, double v, ColonialSuffrageLaw colonial, MigrantNativeSuffrageLaw migrant)
        => r.Tier == RegionTier.Colonial ? v * SuffrageInclusion(r, p, colonial, migrant) : v;
}
