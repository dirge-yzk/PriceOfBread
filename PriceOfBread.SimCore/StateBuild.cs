namespace PriceOfBread.SimCore;

/// <summary>国営の工場の着工に使えるお金の読み口（着工・着工の可否・画面・計器が同じ 1 本を読む）。
/// 余り＝国庫−緩衝（<see cref="UtilityAgent.FiscalBufferOf"/>）−工事中の全ての工事の残りの払い。1 回の工事の席は〈不足と 1 棟の小さい方〉×割合 f＝余り÷着工したい工事の払いの和（1 まで・余りが無ければ 0）。
/// ＝国営の工場は借りてまで建てない（AI もプレイヤーも同じ）。毎回導く＝状態を持たない。枝 arms10/drain〈AI の推奨・確認待ち〉。</summary>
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

    /// <summary>着工に使える余り。正でなければ、この月は 1 件も着工しない。</summary>
    internal static double Surplus(World w) => w.Treasury.Value - UtilityAgent.FiscalBufferOf(w) - Committed(w);

    /// <summary>次の 1 回の工事（不足と 1 棟の小さい方）の払いの総額。</summary>
    private static double Want(World w, Region r, Producer p)
    {
        double pay = PayPerDay(r, p.GoodId, w.Coef); World.FactoryPayPerDay(p.GoodId, w.Coef, out double days);
        return days * World.BuildRatio(p, w.Coef, r.SlotsPlaced) * pay;
    }

    /// <summary>割合 f＝買える量÷欲しい量（1 まで）。余りが正でない・NaN なら 0。</summary>
    internal static double Share(double surplus, double want) => !(surplus > 0) ? 0.0 : want > surplus ? surplus / want : 1.0;

    /// <summary>1 件だけを着工する時の f（AI の +1 棟・プレイヤーのボタン）。</summary>
    internal static double ShareOf(World w, Region r, Producer p) => Share(Surplus(w), Want(w, r, p));

    /// <summary>月の駆動の着工の並びへ足す（着工の口が掴む個体＝<see cref="World.FindFactory"/>。同じ個体は 1 回だけ）。</summary>
    internal static void Queue(ref List<(int Region, Producer P)>? starts, World w, int ri, int goodId)
    {
        if (World.FindFactory(w.Regions[ri], goodId) is not { } f || f.ConstructionLeft > 0) return;
        starts ??= [];
        for (int i = starts.Count - 1; i >= 0 && starts[i].Region == ri; i--) if (ReferenceEquals(starts[i].P, f)) return;
        starts.Add((ri, f));
    }

    /// <summary>この月に着工したい工事を全部、同じ割合 f で始める（f は輪の前で 1 回だけ出す＝同じ余りを重ねて読まない・州の並びに依らない）。</summary>
    internal static void StartAll(World w, List<(int Region, Producer P)>? starts)
    {
        if (starts is null || w.WarmupFrozen) return;
        double surplus = Surplus(w);
        if (!(surplus > 0)) return;
        double want = 0;
        foreach (var (ri, p) in starts) want += Want(w, w.Regions[ri], p);
        double f = Share(surplus, want);
        foreach (var (ri, p) in starts) w.StartFactory(ri, p.GoodId, f);
    }
}
