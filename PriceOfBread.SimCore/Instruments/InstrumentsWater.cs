using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 water_s（国×年）：国の水の予算の線（fx/waterbudget・設計 root1229_waterbudget 版 2 §8 の〈足す表〉）。本番の枝には入れない。
// 盤面の値だけを数える（力学の値を書かない・乱数を引かない・Fiscal.WaterBudget を呼ばない＝枝を切った時の main にも同じファイルを当てられる）。助走の月は数えない。
// 受け口は 2 つ：請求の行（Instruments.ClaimRegion の頭＝支払い率を掛ける前）と、州の月の後（Simulation の SettleStateSpent と同じ行）。
public static partial class Instruments
{
    static readonly int[] WaterMats = [Catalog.CementId, Catalog.SteelId];

    sealed class WaterAcc
    {
        public readonly Dictionary<Region, (double Need, double Claim)> Now = new(ReferenceEqualityComparer.Instance);
        public int RegionMonths, BoundMonths, OverMonths, BadMonths, Months, ThinMonths;
        public double Urban, Need, Order, Made, Sold, Claim, Budget, Paid, Loss, Revenue, Price;
        public readonly double[] MatMade = new double[2], MatDemand = new double[2], MatWaterMade = new double[2], MatWaterDemand = new double[2];
    }
    sealed class WaterSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, WaterAcc> WaterAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, WaterSink> WaterSinks = new();
    static WaterAcc? WaterOf(World w) => Wants("water_s") && !w.WarmupFrozen ? WaterAccs.GetValue(w, _ => new WaterAcc()) : null;

    /// <summary>月初の請求（支払い率を掛ける前）：都市の必要と、財布が必要の額より小さい月。水道局の無い州は 0 の必要として飛ばす。</summary>
    static void WaterClaim(World w, Region r)
    {
        if (WaterOf(w) is not { } a) return;
        double urban = 0; foreach (var p in r.Pops) if (p.IsUrban) urban += p.Size;
        double need = w.Coef.InfraNeedPerUrban * urban, whole = need * r.Markets[Catalog.InfrastructureId].Price;
        a.Now[r] = (need, r.InfraBudget); a.Urban += urban; a.Need += need; a.Claim += r.InfraBudget;
        if (!(need > 0)) return;
        a.RegionMonths++; if (r.InfraBudget < whole * (1 - 1e-9)) a.BoundMonths++;
    }

    /// <summary>州の月の後：注文・作った量・売れた量・払い・水道局の損・セメントと鋼（世界の分と水の分）。</summary>
    internal static void WaterMonth(World w, Region r)
    {
        if (WaterOf(w) is not { } a || !a.Now.Remove(r, out var x)) return;
        var m = r.Markets[Catalog.InfrastructureId]; double paid = m.LastSold * m.Price;
        a.Order += m.LastDemand; a.Made += m.LastProduced; a.Sold += m.LastSold; a.Budget += r.InfraBudget; a.Paid += paid; a.Price += m.Price * x.Need;
        if (paid > r.InfraBudget * (1 + 1e-9) + 1e-12) a.OverMonths++;
        if (!double.IsFinite(x.Claim) || x.Claim < 0 || !double.IsFinite(paid) || paid < 0 || !double.IsFinite(r.InfraFill) || r.InfraFill < 0) a.BadMonths++;
        for (int i = 0; i < 2; i++) { var q = r.Markets[WaterMats[i]]; a.MatMade[i] += q.LastProduced; a.MatDemand[i] += q.LastDemand; }
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.InfrastructureId) continue;
            a.Loss += System.Math.Max(0, s.LastCost - s.LastRevenue);
            foreach (var n in s.Inputs) for (int i = 0; i < 2; i++) if (n.GoodId == WaterMats[i]) { a.MatWaterMade[i] += n.QtyPerOutput * s.MadeOutput; a.MatWaterDemand[i] += n.QtyPerOutput * s.Output; }
        }
        if (!ReferenceEquals(r, w.Regions[0])) return;   // 国の月は首都の州で 1 度
        a.Months++; a.Revenue += w.LastRevenuePerMonth.Value; if (w.Treasury.Value < 3 * w.LastRevenuePerMonth.Value) a.ThinMonths++;
    }

    internal const string WaterHeaderText = "year\tnation\tregionMonthsCount\tpurseBoundRegionMonthsCount\toverPaidRegionMonthsCount\tbadRegionMonthsCount\turbanMeanK\tneedQty\torderQty\tmadeQty\tsoldQty\tclaimSum\tbudgetSum\tpaidSum\townerLossSum\trevenueSum"
        + "\tpriceNeedWeighted\tcementMadeQty\tcementDemandQty\tcementWaterMadeQty\tcementWaterDemandQty\tsteelMadeQty\tsteelDemandQty\tsteelWaterMadeQty\tsteelWaterDemandQty\tpriceLevelEnd\tmonthsCount\tthinTreasuryMonthsCount\ttreasuryMonthsEnd";

    /// <summary>年の末：全ての国の行を書き、数えを始め直す。</summary>
    static void WaterTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Wants("water_s") || q % Calendar.QuartersPerYear != Calendar.QuartersPerYear - 1) return;
        var sk = WaterSinks.GetValue(sim, _ => new WaterSink());
        if (sk.W is null) { sk.W = Open("water", seed); sk.W.WriteLine(WaterHeaderText); }
        string year = (1783 + q / Calendar.QuartersPerYear).ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!WaterAccs.TryGetValue(w, out var a) || a.Months == 0) continue;
            double[] v = [a.RegionMonths, a.BoundMonths, a.OverMonths, a.BadMonths, a.Urban / a.Months, a.Need, a.Order, a.Made, a.Sold, a.Claim, a.Budget, a.Paid, a.Loss, a.Revenue, a.Need > 0 ? a.Price / a.Need : 0,
                a.MatMade[0], a.MatDemand[0], a.MatWaterMade[0], a.MatWaterDemand[0], a.MatMade[1], a.MatDemand[1], a.MatWaterMade[1], a.MatWaterDemand[1],
                w.PriceLevel, a.Months, a.ThinMonths, w.LastRevenuePerMonth.Value > 0 ? w.Treasury.Value / w.LastRevenuePerMonth.Value : 0];
            sk.W.WriteLine(year + "\t" + NameOf(w) + "\t" + string.Join('\t', System.Array.ConvertAll(v, F)));
            WaterAccs.Remove(w);
        }
    }

    static void WaterClose(MultiNationSim sim) { if (WaterSinks.TryGetValue(sim, out var s)) { s.W?.Dispose(); s.W = null; } }
}
