namespace PriceOfBread.SimCore;

// (1607) c184fc 計器 slotcmp_s：同じ月・同じ盤面で、旧の式（旗 0 の道）と新の式（旗 1 の道）の工場の能力と産出・層 1 人あたりの産出を並べて数える。
// 世界は変えない（エンジンの配列に書かない・乱数を引かない・エンジンの関数を呼ばない）。表を選ばない時（Tg.Slotcmp が偽）は組まない。
// 旧の割り当ての比は、EconomyStep の重みの式（LaborWeight×Scale の層の和に占める比）を計器の側で同じ順に組み直す。
// 定義（紙で名乗る）：旗 0 は取り分 Scale をそのまま読む（旧の列＝本体の Capacity とビットで一致する）。旗 1 の Scale は席なので、
// 取り分は〈層の工場（Eligible・眠りでも倒産でもない）の席の和に占める比〉と読み、層の工場の取り分の和を 1 にして旧の輪へ戻す（工場以外の和は本体の式と同じ順）。
// 旧の産出＝旧の能力×同じ月の採算の比（oldDesired）と、旧の能力×同じ月の稼働（実際の産出÷実際の能力＝oldOutProxy）の 2 通り。SupplyTargetAt は 2 度呼ばない。
public static partial class Instruments
{
    internal const string SlotcmpHeaderText = "year\tq\tnation\tregion\tgood\trecipe\tlayer\tslotsOn\tlayerSize\tfacsInLayer\tscale\tl\tlam0OverL\tboost\tproductivity\toldFraction\toldHeads\toldCapacity\tnewCapacity\tactualCapacity\tactualOutput\tprofitFactor\toldDesired\toldOutProxy\tactualHeads\tperLayerHeadActual\tperLayerHeadOld";

    // 値の並び（SlotcmpHeaderText の layer 以降の数の列に対応）
    internal const int ScLayerSize = 0, ScFacs = 1, ScScale = 2, ScL = 3, ScLamOverL = 4, ScBoost = 5, ScProd = 6, ScOldFrac = 7, ScOldHeads = 8, ScOldCap = 9, ScNewCap = 10,
        ScActCap = 11, ScActOut = 12, ScPf = 13, ScOldDesired = 14, ScOldOutProxy = 15, ScActHeads = 16, ScPerHeadAct = 17, ScPerHeadOld = 18, ScN = 19;

    sealed class SlotcmpAcc { public int FirstYear = int.MinValue; public readonly Dictionary<Producer, (string Nation, string Region, string Good, string Recipe, int Layer, bool On, double[] V)> Rows = new(); }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, SlotcmpAcc> SlotcmpAccs = new();

    /// <summary>EconomyStep の産出の目標の後（頭数の控えを書いた後）から。月ごとに最後の月の値で上書きする（四半期の末の月の断面）。表を選ばない時は走らない。</summary>
    internal static void Slotcmp(World w, Region r, Producer s, double boost, double profitFactor, byte[] sleep, bool eqOn, bool slotsOn)
    {
        if (!Tg.Slotcmp) return;
        var acc = SlotcmpAccs.GetValue(w, _ => new SlotcmpAcc());
        if (acc.FirstYear == int.MinValue) acc.FirstYear = w.Year;
        if (!NgYear(w.Year + 1) && w.Year != acc.FirstYear) return;   // 書くのは年が明けた後＝札は次の年なので、次の年で選ぶ。国の最初の年は、盤の最初の年かもしれないので数えておく（書くかは SlotcmpFold が選ぶ）
        if (!FactoryEquipment.Eligible(s) || Catalog.IsLaborGood(s.GoodId)) return;
        var v = SlotcmpCompute(r, s, boost, profitFactor, sleep, eqOn, slotsOn, w.Coef);
        if (v is null) return;
        acc.Rows[s] = (NameOf(w), r.Name, Catalog.Goods[s.GoodId].Name, s.RecipeName.Length == 0 ? "(既定)" : s.RecipeName, s.LaborPopIndex, slotsOn, v);
    }

    /// <summary>1 工場の 1 か月の値（並びは Sc* の定数）。畑の型（IsRgo か投入が無い）・層の無い行は null。</summary>
    internal static double[]? SlotcmpCompute(Region r, Producer s, double boost, double profitFactor, byte[] sleep, bool eqOn, bool slotsOn, Coefficients c)
    {
        int lp = s.LaborPopIndex;
        if (lp < 0 || lp >= r.Pops.Count) return null;
        if (s.IsRgo || s.Inputs.Count == 0) return null;   // 畑の型は旧の式に収穫の倍率が乗る＝この表の対象（工場）の外
        var ps = r.Producers;
        // 層の和：本体の式と同じ順（producer の並び順・眠りと倒産と労働財を除く）
        double total = 0; int count = 0;
        for (int j = 0; j < ps.Count; j++)
        {
            var p = ps[j];
            if (p.LaborPopIndex != lp) continue;
            if (sleep[j] == 1) continue;
            bool elig = FactoryEquipment.Eligible(p);
            if (eqOn && p.Bankrupt && elig) continue;
            if (slotsOn && elig) continue;
            if (Catalog.IsLaborGood(p.GoodId)) continue;
            total += p.LaborWeight * p.Scale; count++;
        }
        int facs = 0; double sumScale = 0;
        if (slotsOn)
        {
            for (int j = 0; j < ps.Count; j++)
            {
                var p = ps[j];
                if (p.LaborPopIndex != lp || sleep[j] == 1 || p.Bankrupt || !FactoryEquipment.Eligible(p) || Catalog.IsLaborGood(p.GoodId)) continue;
                sumScale += p.Scale; facs++;
            }
            for (int j = 0; j < ps.Count; j++)
            {
                var p = ps[j];
                if (p.LaborPopIndex != lp || sleep[j] == 1 || p.Bankrupt || !FactoryEquipment.Eligible(p) || Catalog.IsLaborGood(p.GoodId)) continue;
                total += p.LaborWeight * (sumScale > 1e-300 ? p.Scale / sumScale : 0.0); count++;
            }
        }
        double share = slotsOn ? (sumScale > 1e-300 ? s.Scale / sumScale : 0.0) : s.Scale;
        double prodW = s.LaborWeight * share;
        double fraction = total > 1e-9 ? prodW / total : count > 0 ? 1.0 / count : 1.0;
        double size = r.Pops[lp].Size;
        double mineralMul = Catalog.IsMineral(s.GoodId) ? r.MineralGrade(s.GoodId, c) : 1.0;
        double oldHeads = size * fraction;
        double oldCap = size * fraction * s.Productivity * boost * 1.0 * mineralMul;
        double l = 0; bool found = false;
        foreach (var inp in s.Inputs) if (inp.GoodId == Catalog.LaborId && inp.QtyPerOutput > 0) { l = inp.QtyPerOutput; found = true; break; }
        if (!found) l = Catalog.LaborPerOutputOf(s.GoodId);
        double lam0OverL = Simulation.SlotLaborPerHead / l;
        double newCap = slotsOn ? s.Scale * Simulation.SlotLaborPerHead / l * boost : double.NaN;
        double u = s.Capacity > 0 ? s.Output / s.Capacity : 0.0;
        var v = new double[ScN];
        v[ScLayerSize] = size; v[ScFacs] = facs; v[ScScale] = s.Scale; v[ScL] = l; v[ScLamOverL] = lam0OverL; v[ScBoost] = boost; v[ScProd] = s.Productivity;
        v[ScOldFrac] = fraction; v[ScOldHeads] = oldHeads; v[ScOldCap] = oldCap; v[ScNewCap] = newCap;
        v[ScActCap] = s.Capacity; v[ScActOut] = s.Output; v[ScPf] = profitFactor;
        v[ScOldDesired] = oldCap * profitFactor; v[ScOldOutProxy] = oldCap * u; v[ScActHeads] = s.HeadsLastMonth;
        v[ScPerHeadAct] = size > 1e-9 ? s.Output / size : double.NaN;
        v[ScPerHeadOld] = size > 1e-9 ? oldCap * u / size : double.NaN;
        return v;
    }

    /// <summary>助走の明け：積算を戻す。</summary>
    static void SlotcmpClear(World w) { SlotcmpAccs.Remove(w); }

    static void SlotcmpFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Tg.Slotcmp) return;
        if (!SlotcmpAccs.TryGetValue(w, out var acc)) return;
        bool yearEnd = q % Calendar.QuartersPerYear == Calendar.QuartersPerYear - 1;
        if (yearEnd && sk.SlotcmpFirstYear == int.MinValue) sk.SlotcmpFirstYear = w.Year;
        if (yearEnd && acc.Rows.Count > 0 && (NgYear(w.Year) || w.Year == sk.SlotcmpFirstYear))   // prodcap_s と同じ：NgYear の年と、盤で最初に書く年（途中で生まれた国の最初の年は書かない）
        {
            string I(int x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
            sk.Slotcmp ??= Open("slotcmp", seed);
            if (!sk.SlotcmpHeader) { sk.Slotcmp.WriteLine(SlotcmpHeaderText); sk.SlotcmpHeader = true; }
            foreach (var kv in acc.Rows)
            {
                var x = kv.Value; var v = x.V;
                var cells = new List<string> { I(w.Year), I(q), x.Nation, x.Region, x.Good, x.Recipe, I(x.Layer), x.On ? "1" : "0" };
                foreach (double d in v) cells.Add(FR(d));
                sk.Slotcmp.WriteLine(string.Join('\t', cells));
            }
        }
        acc.Rows.Clear();   // 四半期ごとに空にする（最後の月の断面だけを残す）
    }
}
