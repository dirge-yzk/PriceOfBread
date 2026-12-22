namespace PriceOfBread.SimCore;

public static class Crime
{
    public static void Step(World w, Coefficients c)
    {
        if (!w.PoliticsEnabled) { w.PublicOrder = 1.0; w.CrimeRate = 0; return; }
        double pop = w.TotalPopulation;
        if (pop < 1e-9) return;

        double effCoerce = PoliticalQuantities.EffectiveCoerce(w, c);
        double order = PoliticalQuantities.Clamp01(effCoerce / Math.Max(1e-9, pop * c.CrimeOrderPerPop));
        w.PublicOrder = order;
        double worstRate = 0;

        foreach (var r in w.Regions)
        {
            double regionPop = r.SumPopulation();
            if (regionPop < 1e-9) continue;

            double criminal = 0;
            foreach (var p in r.Pops)
                if (Politics.IsMassPop(p)) criminal += p.Size * p.Militancy;   // (1746) 満足度の項を消した＝母体は大衆の規模×闘争度（旧の (1−s) は上層の重みをほぼ 0 にしていた＝上層は母体に入れない）
            double urbanShare = r.SumUrbanPopulation() / regionPop;
            double crimeRate = c.CrimeBase * (1.0 - order) * PoliticalQuantities.Clamp01(c.CrimeMilitancyWeight * criminal / regionPop) * (1.0 + c.CrimeUrbanWeight * urbanShare);
            r.CrimeRate = crimeRate;   // (1849) 窃盗の移し（被害→困窮した大衆）は消した（台帳 A079）＝犯罪率は治安の悪さの量として地図が読む（移住は読まない＝(2198) 台帳 A138）
            worstRate = Math.Max(worstRate, crimeRate);
        }
        w.CrimeRate = worstRate;
    }
}
