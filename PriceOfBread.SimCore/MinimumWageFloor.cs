namespace PriceOfBread.SimCore;

public static class MinimumWageFloor
{
    private const double Eps = 1e-9;

    internal static bool Applies(MinimumWageLaw law, int laborGoodId)
        => law != MinimumWageLaw.None && (laborGoodId == Catalog.LaborId || laborGoodId == Catalog.FarmLaborId);

    internal static bool InBasket(MinimumWageLaw law, GoodTier tier) => tier switch
    {
        GoodTier.Staple => law >= MinimumWageLaw.Subsistence,
        GoodTier.Daily => law >= MinimumWageLaw.Living,
        GoodTier.Luxury => law >= MinimumWageLaw.Sufficiency,
        _ => false,
    };

    internal static double BasketPerPerson(Region region, MinimumWageLaw law)
    {
        double sum = 0;
        foreach (var g in region.Goods)
        {
            if (!InBasket(law, g.Tier)) continue;
            if (!(g.BaseNeed > 0) || g.Id < 0 || g.Id >= region.Markets.Length) continue;
            var m = region.Markets[g.Id];
            if (!(m.LastDemand > 0)) continue;
            double px = m.Price;
            if (px > 0) sum += g.BaseNeed * px;
        }
        return sum;
    }

    internal static double PerUnit(Region region, int laborGoodId, MinimumWageLaw law)
    {
        if (law == MinimumWageLaw.None || laborGoodId < 0 || laborGoodId >= region.Markets.Length) return 0;
        double cap = LaborSupply(region, laborGoodId, out int lp, out double heads);
        if (lp < 0 || lp >= region.Pops.Count) return 0;
        if (!(cap > Eps)) return 0;
        // (1766) c227mw 人の単位の床：分子は分母と同じ作り手の頭数の控え（HeadsLastMonth＝Size×配りの因子・能力と同じ因子と同じ時に書かれる）＝頭数の配りを動かしても床は変わらない
        double f = BasketPerPerson(region, law) * heads / cap;
        return f > 0 ? f : 0;
    }

    internal static double LaborSupply(Region region, int laborGoodId, out int lp) => LaborSupply(region, laborGoodId, out lp, out _);

    /// <summary>(1766) c227mw 人力の能力の和と、同じ作り手の頭数の控えの和（床の分子と分母を同じ集合で数える）。</summary>
    internal static double LaborSupply(Region region, int laborGoodId, out int lp, out double heads)
    {
        lp = -1; heads = 0;
        double cap = 0;
        foreach (var s in region.Producers)
            if (s.GoodId == laborGoodId && EconomyStep.IsHumanLaborSupply(s) && !s.Bankrupt)
            {
                if (lp < 0) lp = s.LaborPopIndex;
                if (s.LaborPopIndex == lp) { cap += s.Capacity; heads += s.HeadsLastMonth; }
            }
        return cap;
    }

    internal static double AbsFloor(Region region, int laborGoodId, double ceiling, MinimumWageLaw law)
    {
        double f = PerUnit(region, laborGoodId, law);
        return f > 0 ? System.Math.Min(f, ceiling) : 0;
    }


    internal const double NearFloorMargin = 1.05;

    internal sealed class HomeLabor
    {
        internal Region[] Regions = [];
        internal int[] Lp = [];
        internal double[] Cap = [];
        internal double[] Heads = [];   // (1766) c227mw 床の分子（LaborSupply の頭数の控え）
        internal double[] Price = [];
        internal int N;
        internal double Unemployment = double.NaN;
    }

    internal static HomeLabor ReadHomeLabor(World w, long[]? cost = null)
    {
        var h = new HomeLabor();
        int n = w.Regions.Count;
        h.Regions = new Region[n]; h.Lp = new int[n]; h.Cap = new double[n]; h.Heads = new double[n]; h.Price = new double[n];
        double unW = 0, den = 0;
        foreach (var r in w.Regions)
        {
            if (r.Tier == RegionTier.Colonial) continue;
            if (Catalog.LaborId >= r.Markets.Length) continue;
            if (cost is not null) cost[CostLedger.MinimumWageBasketScans] += r.Producers.Count;
            double cap = LaborSupply(r, Catalog.LaborId, out int lp, out double heads);
            if (lp < 0 || lp >= r.Pops.Count) continue;
            if (!(cap > Eps)) continue;
            double price = r.Markets[Catalog.LaborId].Price;
            if (!(price > 0)) continue;
            var pop = r.Pops[lp];
            h.Regions[h.N] = r; h.Lp[h.N] = lp; h.Cap[h.N] = cap; h.Heads[h.N] = heads; h.Price[h.N] = price; h.N++;
            unW += pop.Size * pop.UnemploymentRate.Value; den += pop.Size;
        }
        if (den > Eps) h.Unemployment = unW / den;
        return h;
    }

    internal static double BindShare(HomeLabor h, MinimumWageLaw level, long[]? cost = null)
    {
        if (level == MinimumWageLaw.None || h.N == 0) return double.NaN;
        double bound = 0, total = 0;
        for (int i = 0; i < h.N; i++)
        {
            var r = h.Regions[i];
            if (cost is not null) cost[CostLedger.MinimumWageBasketScans] += r.Goods.Count;
            double f = BasketPerPerson(r, level) * h.Heads[i] / h.Cap[i];   // (1766) PerUnit と同じ人の単位の床
            total += h.Cap[i];
            if (f > 0 && h.Price[i] <= NearFloorMargin * f) bound += h.Cap[i];
        }
        return total > Eps ? bound / total : double.NaN;
    }
}
