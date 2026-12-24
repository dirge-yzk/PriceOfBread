namespace PriceOfBread.SimCore;

/// <summary>国営の工場の着工に使えるお金の読み口（着工・着工の可否・画面・計器が同じ 1 本を読む）。
/// 使える余り＝国庫−工事中の全ての工事の残りの払い。1 回の工事（不足と 1 棟の小さい方）は、払いの総額が余りに収まる時だけ、満額で始める（AI もプレイヤーも同じ）。見るのは着工の月だけ＝着工の後に国庫が割れたら、続きは借りて払う。
/// 収まらない工事は意志（目標）を残して待つ＝AI の月の枠は待ちを満額で数えるので、お金が足りない国で目標が先に積もらない。毎回導く＝状態を持たない〈AI の推奨・確認待ち〉。</summary>
internal static class StateBuild
{
    /// <summary>満額（比 1）の工事が採算率 1 で 1 か月に買う資材の束の数と、束の今の値段（建てる州）。資材の市場が州に無い最小の世界は 0。</summary>
    internal static (double Units, double Price) MaterialPerMonth(Region r, int goodId, Coefficients c)
    {
        int nm = r.Markets.Length;
        if (!(c.SteelGoodId < nm && c.MachineGoodId < nm && c.CementGoodId < nm && c.LumberGoodId < nm)) return (0, 0);
        double cpuRef = EconomyStep.BundleRef(c);
        if (!(cpuRef > 1e-9)) return (0, 0);
        double cpuNow = EconomyStep.BundleCost(r, c);   // 建設の資材の束の1本（建てる州の価格）
        if (!(cpuNow >= 0)) return (0, 0);
        var fs = Catalog.FactorySpec(goodId);
        double conMonths = Math.Max(1.0, fs.Quarters * (double)Calendar.MonthsPerQuarter);
        return (c.FactoryMaterialFrac.Value * fs.Cost / conMonths / cpuRef, cpuNow);
    }

    /// <summary>満額（比 1）の工事が 1 日ぶん進む時の払い（工賃＋材料・今の値段）。採算率と支払い率は進みと払いを同じだけ細らせるので、残りの払い＝残りの日数×これ×比。</summary>
    internal static double PayPerDay(Region r, int goodId, Coefficients c)
    {
        var (units, price) = MaterialPerMonth(r, goodId, c);
        return World.FactoryPayPerDay(goodId, c, out _) + Calendar.PerMonthToPerDay(units * price);
    }

    /// <summary>工事中の全ての工事の残りの払い（着工で約束した額のうち、まだ払っていない分）。</summary>
    internal static double Committed(World w)
    {
        double sum = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
                if (p.ConstructionLeft > 0) sum += p.ConstructionLeft * World.ConstructionRatio(p, w.Coef) * PayPerDay(r, p.GoodId, w.Coef);
        return sum;
    }

    /// <summary>着工に使える余り。</summary>
    internal static double Surplus(World w) => w.Treasury.Value - Committed(w);

    /// <summary>次の 1 回の工事（不足と 1 棟の小さい方）の払いの総額。</summary>
    internal static double Want(World w, Region r, Producer p)
    {
        World.FactoryPayPerDay(p.GoodId, w.Coef, out double days);
        return days * World.BuildRatio(p, w.Coef, r.SlotsPlaced) * PayPerDay(r, p.GoodId, w.Coef);
    }

    /// <summary>着工の並びへ足す（着工の口が掴む個体＝<see cref="World.FindFactory"/>。同じ個体は 1 回だけ）。</summary>
    internal static void Queue(ref List<(int Region, Producer P)>? starts, World w, int ri, int goodId)
    {
        if (World.FindFactory(w.Regions[ri], goodId) is not { } f || f.ConstructionLeft > 0) return;
        starts ??= [];
        for (int i = starts.Count - 1; i >= 0 && starts[i].Region == ri; i--) if (ReferenceEquals(starts[i].P, f)) return;
        starts.Add((ri, f));
    }

    /// <summary>着工したい工事を始める（着工の口は <see cref="World.StartWaiting"/> の 1 つ）。余りが全部の払いに足りない時は、建てる先の点数（AI の +1 棟と全国の目標が読む <see cref="UtilityAgent.FacilityBuildScore(World, Region, Producer, RootSupply)"/>）の高い順に、残りの余りに収まる物だけを始める。高い工事が収まらなければ飛ばして次を見る＝高い 1 件は、余りがその払いに届くまで待つ。</summary>
    internal static void StartAll(World w, List<(int Region, Producer P)>? starts)
    {
        if (starts is null || w.WarmupFrozen) return;
        double left = Surplus(w), all = 0;
        if (!(left > 0)) return;
        foreach (var (ri, p) in starts) all += Want(w, w.Regions[ri], p);
        if (!(all <= left)) starts = ByScore(w, starts);
        foreach (var (ri, p) in starts) w.StartFactory(ri, p.GoodId, ref left);
    }

    /// <summary>点数の高い順（測れない＝NaN は最後・同じ点数は並びの順）。</summary>
    private static List<(int Region, Producer P)> ByScore(World w, List<(int Region, Producer P)> starts)
    {
        var roots = new RootSupply(w);
        return [.. starts.OrderByDescending(s => UtilityAgent.FacilityBuildScore(w, w.Regions[s.Region], s.P, roots).Score is var v && double.IsNaN(v) ? double.NegativeInfinity : v)];
    }
}
