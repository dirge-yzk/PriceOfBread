namespace PriceOfBread.SimCore;

// (2007) c289dz 計器 zdfill_s：需要 0 の月の配り率の旧の規則（需要 0 なら 0）と新の規則（届く量が正なら 1・0 なら 0）を、同じ盤面で両方数える。
// 世界は変えない（値を書かない・乱数を引かない）。EconomyStep の投入の充足の更新の直後に州を受け取り、市場と作り手は計器が自分で選んで読む
// （市場の LastDemand・Stock・LastRation と作り手の Inputs・Output・LastInputFill）。エンジンの配り率の局所の配列は受け取らない。
// 積算は Region と Producer を鍵にした ConditionalWeakTable（セーブに書かない）。
public static partial class Instruments
{
    internal const string ZdFillHeaderText = "year\tquarter\tnation\tregion\tmonths\tzdPos\tzdZero\tfillDiff\tfillZeroNow\twake";

    sealed class ZdFillAcc { public World? Owner; public int Months; public long ZdPos, ZdZero, FillDiff, FillZeroNow, Wake; }
    sealed class ZdFillPrev { public World? Owner; public bool Cand; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ZdFillAcc> ZdFillAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Producer, ZdFillPrev> ZdFillPrevs = new();

    static ZdFillAcc ZdFillAccOf(World w, Region r)
    {
        var a = ZdFillAccs.GetValue(r, _ => new ZdFillAcc());
        if (!ReferenceEquals(a.Owner, w)) { a.Owner = w; a.Months = 0; a.ZdPos = a.ZdZero = a.FillDiff = a.FillZeroNow = a.Wake = 0; }
        return a;
    }

    /// <summary>投入の充足の更新の直後から（INS のときだけ）。
    /// zdPos＝市場の記した需要が 0 で在庫（届く量の残り）が正の財の数・zdZero＝需要 0 で在庫も 0 の財の数（州×月で足す）。
    /// fillDiff＝投入を持つ作り手のうち、旧の規則の充足（需要 0 の投入を 0）と新の規則の充足（需要 0 の投入を在庫が正なら 1）が違う物の数。
    /// fillZeroNow＝その中でエンジンの LastInputFill が 0 の物（旧の道なら fillDiff と同じ・新の道なら 0 の見込み）。
    /// wake＝前の月に fillDiff の側で産出 0 だった作り手が、この月に産出が正（発見の門の内だけ）。</summary>
    internal static void ZdFill(World w, Region r)
    {
        if (!Wants("zdfill_s")) return;
        var a = ZdFillAccOf(w, r);
        a.Months++;
        foreach (var m in r.Markets)
        {
            if (m.LastDemand > 1e-12) continue;
            if (m.Stock > 1e-12) a.ZdPos++; else a.ZdZero++;
        }
        foreach (var s in r.Producers)
        {
            if (s.Inputs.Count == 0) continue;
            double oldF = 1.0, newF = 1.0;
            foreach (var inp in s.Inputs)
            {
                var m = r.Markets[inp.GoodId];
                double o, n;
                if (m.LastDemand > 1e-12) { o = m.LastRation.Value; n = o; }
                else { o = 0; n = m.Stock > 1e-12 ? 1.0 : 0; }
                if (o < oldF) oldF = o;
                if (n < newF) newF = n;
            }
            bool diff = oldF != newF;
            var pv = ZdFillPrevs.GetValue(s, _ => new ZdFillPrev());
            if (!ReferenceEquals(pv.Owner, w)) { pv.Owner = w; pv.Cand = false; }
            if (pv.Cand && s.Output > 0 && Discovery.Gate(r, s) > 0) a.Wake++;
            if (diff) { a.FillDiff++; if (s.LastInputFill == 0) a.FillZeroNow++; }
            pv.Cand = diff && !(s.Output > 0);
        }
    }

    static void ZdFillClear(World w)
    {
        foreach (var r in w.Regions) { ZdFillAccs.Remove(r); foreach (var s in r.Producers) ZdFillPrevs.Remove(s); }
    }

    static void ZdFillFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("zdfill_s")) return;
        string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string nation = NameOf(w);
        foreach (var r in w.Regions)
        {
            if (!ZdFillAccs.TryGetValue(r, out var a) || !ReferenceEquals(a.Owner, w) || a.Months == 0) continue;
            sk.ZdFill ??= Open("zdfill", seed);
            if (!sk.ZdFillHeader) { sk.ZdFill.WriteLine(ZdFillHeaderText); sk.ZdFillHeader = true; }
            sk.ZdFill.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + nation + "\t" + r.Name + "\t" + I(a.Months) + "\t" + I(a.ZdPos) + "\t" + I(a.ZdZero) + "\t"
                + I(a.FillDiff) + "\t" + I(a.FillZeroNow) + "\t" + I(a.Wake));
            a.Months = 0; a.ZdPos = a.ZdZero = a.FillDiff = a.FillZeroNow = a.Wake = 0;
        }
    }
}
