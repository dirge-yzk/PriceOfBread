namespace PriceOfBread.SimCore;

// (1586) c180fm 計器 fslot_s：工場の器（工場に注入される労働力の分の原財）の設計の読みの材料＝州×四半期・全ての国。
// 世界は変えない（値を書かない・乱数を引かない・エンジンの関数を呼ばない）。月の値は ConsTerms・ConsRegionPaid の頭から受け取って足すだけ、
// 四半期の末に州の工場を計器が自分で走査して断面を読む。積算の入れ物は ConAcc と同じ流儀（Region を鍵にした ConditionalWeakTable・セーブに書かない）。
public static partial class Instruments
{
    internal const string FslotHeaderText = "year\tquarter\tnation\tregion\tmonths\tprivateGainsMean\tprivateLossesMean\twantMean\tdesiredUnitsMean\tbuiltUnits\tbundleCostMean\tnFactories\tscaleSum\tbuiltScaleSum\theadsSum\tslotsIfPlaced\tfactoryLayerSize\tregionPopK\tindustrialization\tinvestorPresent\tdepEstQ	occEngine	stateUnderCeil	stateUnderHalf	stateSeatGap\tstateUnderPos";

    sealed class FslotAcc { public World? Owner; public int Months; public double Gains, Losses, Want, Units, UnitMoney, Built; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, FslotAcc> FslotAccs = new();

    static FslotAcc? FslotAccOf(World w, Region r)
    {
        var a = FslotAccs.GetValue(r, _ => new FslotAcc());
        if (!ReferenceEquals(a.Owner, w)) { a.Owner = w; a.Months = 0; a.Gains = a.Losses = a.Want = a.Units = a.UnitMoney = a.Built = 0; }   // 州が国を移った時に古い積算を持ち越さない
        return a;
    }

    /// <summary>ConsTerms の頭から（挙げた国に限らない）。表を選ばない時は走らない。</summary>
    internal static void FslotTerms(World w, Region r, in FactoryEquipment.BuildMoney want, double units, double unitMoney)
    {
        if (!Wants("fslot_s")) return;
        var a = FslotAccOf(w, r)!;
        a.Months++; a.Gains += want.Gains; a.Losses += want.Losses; a.Want += want.Money; a.Units += units; a.UnitMoney += unitMoney;
    }

    /// <summary>ConsRegionPaid の頭から。</summary>
    internal static void FslotPaid(World w, Region r, double builtUnits)
    {
        if (!Wants("fslot_s")) return;
        FslotAccOf(w, r)!.Built += builtUnits;
    }

    /// <summary>助走の明け：積算を戻す。</summary>
    static void FslotClear(World w)
    {
        foreach (var r in w.Regions) FslotAccs.Remove(r);
    }

    /// <summary>1 州の 1 行（列の順は FslotHeaderText）。nation と year と quarter は呼び手が付ける。積算は読むだけ（戻すのは呼び手）。</summary>
    internal static string[] FslotCells(World w, Region r)
    {
        FslotAccs.TryGetValue(r, out var a);
        if (a is not null && !ReferenceEquals(a.Owner, w)) a = null;
        int months = a?.Months ?? 0;
        string Mean(double? s) => months == 0 || s is null ? "nan" : F(s.Value / months);
        double lam0 = double.NaN;   // λ0＝州の労働力の生産者（畜力などの別の製法を除く）の Productivity
        foreach (var p in r.Producers) if (p.GoodId == Catalog.LaborId && p.RecipeName.Length == 0) { lam0 = p.Productivity; break; }
        int nFac = 0; double scale = 0, built = 0, heads = 0, slots = 0, layer = 0, pop = 0;
        var seenLayer = new HashSet<int>();
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p)) continue;
            nFac++; scale += p.Scale; built += p.BuiltScale; heads += p.HeadsLastMonth;
            double l = 0; foreach (var inp in p.Inputs) if (inp.GoodId == Catalog.LaborId) l += inp.QtyPerOutput;
            slots += p.HeadsLastMonth * p.Productivity * l / lam0;
            if (p.LaborPopIndex >= 0 && p.LaborPopIndex < r.Pops.Count && seenLayer.Add(p.LaborPopIndex)) layer += r.Pops[p.LaborPopIndex].Size;
        }
        foreach (var p in r.Pops) pop += p.Size;
        // (1630) 国営の目標の棟と席：旧の規則（切り上げの棟＜目標）と新の規則（目標の席−国営の席＞半棟）を同じ盤面で数える。席の道（置き済み・旗 FactorySlots と RecipeEquipment・Eligible）の目標が正の個体だけ。1 棟の席は FactoryEquipment.UnitSeats（純関数）を読む。
        // (1953) c278fb 新の規則（差＞0＝比例で建てる・丸めの守りは相対 1e-9）も同じ盤面で数える（underPos）。
        int underCeil = 0, underHalf = 0, underPos = 0; double seatGap = 0;
        if (r.SlotsPlaced)
            foreach (var p in r.Producers)
            {
                if (!FactoryEquipment.Eligible(p) || p.StateTarget <= 0) continue;
                double u = FactoryEquipment.UnitSeats(p, w.Coef, true), want = p.StateTarget * u;
                if (Math.Ceiling(p.BuiltScale / u - 1e-9) < p.StateTarget) underCeil++;
                if (want - p.BuiltScale > 0.5 * u) underHalf++;
                if (want - p.BuiltScale > 1e-9 * u) underPos++;
                seatGap += want - p.BuiltScale;
            }
        double dep = Math.Max(0, scale - built) * w.Coef.IndDepreciation * 3;
        return [Mean(a?.Gains), Mean(a?.Losses), Mean(a?.Want), Mean(a?.Units), F(a?.Built ?? 0), Mean(a?.UnitMoney),
            nFac.ToString(System.Globalization.CultureInfo.InvariantCulture), F(scale), F(built), F(heads), F(slots), F(layer), F(pop), F(r.Industrialization),
            r.InvestorPopIndex >= 0 ? "1" : "0", F(dep),
            F(OccupancyOf(r)), underCeil.ToString(System.Globalization.CultureInfo.InvariantCulture), underHalf.ToString(System.Globalization.CultureInfo.InvariantCulture), F(seatGap), underPos.ToString(System.Globalization.CultureInfo.InvariantCulture)];   // occEngine＝州の工場の埋まり（OccupancyOf）。紙の headsSum÷scaleSum は Eligible だけで足す＝倒産と門の閉じた工場を含む別の量
    }

    /// <summary>州の工場の埋まり＝Σ注入された人数÷Σスロット（スロットの配りの候補と同じ集合＝工場・門が開いた・倒産していない・スロットが正。国営のスロットも含む）。スロットの和が 0 か NaN なら 1。本体は読まない（民間の建設は売れた量＝儲けを読む）。</summary>
    internal static double OccupancyOf(Region r)
    {
        double heads = 0, slots = 0;
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p) || !(p.Scale > 0) || p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;
            heads += FactoryEquipment.InjectedHeads(p); slots += p.Scale;
        }
        if (!(slots > 0)) return 1.0;
        double o = heads / slots;
        return o >= 0 ? o : 1.0;
    }

    static void FslotFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("fslot_s")) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string nation = NameOf(w);
        foreach (var r in w.Regions)
        {
            var c = FslotCells(w, r);
            if (c[0] == "nan" && c[6] == "0") continue;   // 月も工場も無い州は行を出さない
            sk.Fslot ??= Open("fslot", seed);
            if (!sk.FslotHeader) { sk.Fslot.WriteLine(FslotHeaderText); sk.FslotHeader = true; }
            // 列 months は c の前に置く（積算の月数）
            FslotAccs.TryGetValue(r, out var a);
            int months = a is not null && ReferenceEquals(a.Owner, w) ? a.Months : 0;
            sk.Fslot.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + nation + "\t" + r.Name + "\t" + I(months) + "\t" + string.Join('\t', c));
            if (a is not null) { a.Months = 0; a.Gains = a.Losses = a.Want = a.Units = a.UnitMoney = a.Built = 0; }
        }
    }
}
