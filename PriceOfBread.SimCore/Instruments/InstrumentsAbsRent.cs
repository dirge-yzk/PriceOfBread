namespace PriceOfBread.SimCore;

// (2003) c288pi 計器 absrent_s：不在地主の産地（植民地格の州の輸出作物の産地・首都の投資家が居る）の再点火の請求と、首都へ送る地代の正味を州ごとに数える。
// 世界は変えない（値を書かない・乱数を引かない）。請求は EconomyStep の再点火の請求の行から（1 回の呼びに作り手と額を受け取る）、正味は RemitAbsenteeRent の頭から
// 配列を読むだけ。B′ の道かどうかは計器が自分で決める（植民地格・RGO・輸出作物・州の資源・首都の投資家が居る）＝エンジンの absBill の有無は読まない。
// 積算は Region を鍵にした ConditionalWeakTable（セーブに書かない）。
public static partial class Instruments
{
    internal const string AbsRentHeaderText = "year\tquarter\tnation\tregion\tmonths\tbillAbs\tbillLocal\tsentNet\tfilledByCapital\tnAbsProducers";

    sealed class AbsRentAcc { public World? Owner; public int Months; public double BillAbs, BillLocal, Sent, Filled; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, AbsRentAcc> AbsRentAccs = new();

    static AbsRentAcc AbsRentAccOf(World w, Region r)
    {
        var a = AbsRentAccs.GetValue(r, _ => new AbsRentAcc());
        if (!ReferenceEquals(a.Owner, w)) { a.Owner = w; a.Months = 0; a.BillAbs = a.BillLocal = a.Sent = a.Filled = 0; }
        return a;
    }

    /// <summary>不在地主の産地か（計器の読み）：植民地格の州の RGO で、輸出作物（主食と穀物の連鎖の外）で、州の資源に入っていて、首都の投資家が居る。</summary>
    internal static bool AbsRentIsAbsentee(World w, Region r, Producer s)
    {
        if (r.Tier != RegionTier.Colonial || !s.IsRgo || s.GoodId < 0 || s.GoodId >= Catalog.Goods.Length) return false;
        var g = Catalog.Goods[s.GoodId];
        if (g.Tier == GoodTier.Staple || g.GrainChain || Array.IndexOf(r.Resources, s.GoodId) < 0) return false;
        var cap = w.Region;
        return !ReferenceEquals(cap, r) && cap.InvestorPopIndex >= 0 && cap.InvestorPopIndex < cap.Pops.Count;
    }

    /// <summary>再点火の請求の行から（INS のときだけ）：1 つの作り手の請求 <paramref name="bill"/>。</summary>
    internal static void AbsRentBill(World w, Region r, Producer s, double bill)
    {
        if (!Wants("absrent_s") || !(bill > 0)) return;
        var a = AbsRentAccOf(w, r);
        if (AbsRentIsAbsentee(w, r, s)) a.BillAbs += bill; else a.BillLocal += bill;
    }

    /// <summary>RemitAbsenteeRent の頭から：送る正味の配列（層ごと）。正は首都へ送る額・負は首都の投資家が埋める額。</summary>
    internal static void AbsRentNet(World w, Region r, double[] net)
    {
        if (!Wants("absrent_s")) return;
        var a = AbsRentAccOf(w, r);
        a.Months++;
        foreach (double v in net) { if (v > 0) a.Sent += v; else if (v < 0) a.Filled += -v; }
    }

    static void AbsRentClear(World w)
    {
        foreach (var r in w.Regions) AbsRentAccs.Remove(r);
    }

    internal static string[] AbsRentCells(World w, Region r)
    {
        AbsRentAccs.TryGetValue(r, out var a);
        if (a is not null && !ReferenceEquals(a.Owner, w)) a = null;
        int n = 0; foreach (var p in r.Producers) if (AbsRentIsAbsentee(w, r, p)) n++;
        return [(a?.Months ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture), F(a?.BillAbs ?? 0), F(a?.BillLocal ?? 0), F(a?.Sent ?? 0), F(a?.Filled ?? 0),
            n.ToString(System.Globalization.CultureInfo.InvariantCulture)];
    }

    static void AbsRentFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("absrent_s")) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string nation = NameOf(w);
        foreach (var r in w.Regions)
        {
            if (!AbsRentAccs.TryGetValue(r, out var a) || !ReferenceEquals(a.Owner, w)) continue;
            if (a.Months == 0 && a.BillAbs == 0 && a.BillLocal == 0) continue;
            sk.AbsRent ??= Open("absrent", seed);
            if (!sk.AbsRentHeader) { sk.AbsRent.WriteLine(AbsRentHeaderText); sk.AbsRentHeader = true; }
            sk.AbsRent.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + nation + "\t" + r.Name + "\t" + string.Join('\t', AbsRentCells(w, r)));
            a.Months = 0; a.BillAbs = a.BillLocal = a.Sent = a.Filled = 0;
        }
    }
}
