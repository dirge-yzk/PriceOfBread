namespace PriceOfBread.SimCore;

internal static class FactoryEquipment
{
    internal static bool Eligible(Producer s)
        => s.BuysLabor && !s.IsRgo && s.GoodId >= 0 && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].Tier != GoodTier.Service;

    internal static bool On(Coefficients c, bool warmFrozen) => c.RecipeEquipment > 0 && !warmFrozen;

    internal static void Dismantle(Producer s, double builtBefore)
    {
        double drop = builtBefore - s.BuiltScale;
        if (drop > 0) s.Scale -= drop;
    }

    internal static double Distribute(Region r, Coefficients c, double points, double indBefore, long[]? cost)
    {
        if (!(points > 0)) return 0;
        var ps = r.Producers;
        var flags = Flags(ps.Count);
        double sumScale = 0, sumW = 0, pBefore = 0; int nCand = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            var s = ps[i];
            flags[i] = 0;
            if (!Eligible(s)) continue;
            sumScale += s.Scale;
            if (!(Discovery.Gate(r, s) > 0)) continue;
            double pr = s.Scale - s.BuiltScale; if (pr > 0) pBefore += pr;
            if (s.Bankrupt) { flags[i] = 1; continue; }
            flags[i] = 2; nCand++;
            double m = s.SmoothedMargin;
            if (m > 0) sumW += m;
        }
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += 3L * ps.Count;
        if (nCand == 0) return 0;
        double ind = indBefore > 0 ? indBefore : 0;
        double phi = points / (ind + points);
        double basis = sumScale > c.FactoryBuildScale ? sumScale : c.FactoryBuildScale;
        double add = basis * phi;
        if (!(add > 0)) return 0;
        double given = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            if (flags[i] != 2) continue;
            var s = ps[i];
            double w = sumW > 1e-12 ? (s.SmoothedMargin > 0 ? s.SmoothedMargin / sumW : 0.0) : 1.0 / nCand;
            double d = add * w;
            s.Scale += d; given += d;
        }
        if (!(pBefore > 1e-12)) return given;
        Renormalize(ps, flags, pBefore);
        return given;
    }

    internal static void Retire(Region r, Producer s, long[]? cost) => RetireMany(r, [s], cost);

    /// <summary>(1575) S05-076 同じ州・同じ月の引退をまとめて 1 回で縮め直す（引退する全ての生産者を除いた残りへ、引退の分を 1 回で配る）。</summary>
    internal static void RetireMany(Region r, List<Producer> retiring, long[]? cost)
    {
        if (retiring.Count == 0) return;
        var ps = r.Producers;
        var flags = Flags(ps.Count);
        double pBefore = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            var q = ps[i];
            flags[i] = 0;
            if (retiring.Contains(q) || !Eligible(q) || !(Discovery.Gate(r, q) > 0)) continue;
            double pr = q.Scale - q.BuiltScale; if (pr > 0) pBefore += pr;
            flags[i] = 1;
        }
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += 2L * ps.Count;
        double freed = 0;
        foreach (var s in retiring)
        {
            double f = s.Scale - s.BuiltScale; if (f > 0) freed += f;
            s.Scale = 0;
        }
        Renormalize(ps, flags, pBefore + freed);
    }

    private static void Renormalize(List<Producer> ps, byte[] flags, double target)
    {
        double pMixed = 0, pPure = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            if (flags[i] == 0) continue;
            var s = ps[i];
            if (s.BuiltScale > 1e-9) { double pr = s.Scale - s.BuiltScale; if (pr > 0) pMixed += pr; }
            else if (s.Scale > 0) pPure += s.Scale;
        }
        double need = target - pMixed;
        double k = pPure > 1e-12 && need > 0 ? need / pPure : 1.0;
        if (pPure > 1e-12 && k != 1.0)
            for (int i = 0; i < ps.Count; i++)
            {
                if (flags[i] == 0) continue;
                var s = ps[i];
                if (!(s.BuiltScale > 1e-9) && s.Scale > 0) s.Scale *= k;
            }
    }

    [ThreadStatic] private static byte[]? flagBuf;
    private static byte[] Flags(int n)
    {
        var b = flagBuf;
        if (b is null || b.Length < n) flagBuf = b = new byte[Math.Max(n, 256)];
        return b;
    }

    internal static bool InSet(Region r, Producer s) => Eligible(s) && Discovery.Gate(r, s) > 0;
}
