
namespace PriceOfBread.SimCore;
public static partial class Instruments
{
    const bool MxNet = true, MxBill = true;   // 稼ぎの欄が手取りの木か・荷の代金が手形の木か
    internal const string MxHeader = "year\tnation\tregion\tmonths\tpopSumK\tarrMonths\tarrPopSumK\tarrLeft\trepaid\tdue\tearnGross\tcargo\tgot\tleak\tarrHeadSav\tarrPaid\tarrNetPosMonths\tarrNetPos\tarrNetNeg\tarrLuxWant\tarrLuxAfford\tluxWant\tluxAfford\tfoodPopK\thungryPopK\tarrFoodPopK\tarrHungryPopK\tq\tx1Q\tx1WorkerK\tx1GateQ\tgateQ\tentryK\texitK\texitCalcLast\texitCalcAvg\tsizeQ\texitCalcM2\texitCalcM23";
    const int MxN = 36;
    sealed class MxAcc { public int Year = -1; public readonly double[] V = new double[MxN]; public double Back, Left, Arr, Fx = 1, WantM, AffM; public bool Has; public double M1 = double.NaN, M2 = double.NaN, W1 = double.NaN, W2 = double.NaN; public readonly System.Collections.Generic.List<string> Rows = new(); }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MxAcc> MxAccs = new();
    sealed class MxPopAcc { public double Back, Left; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Pop, MxPopAcc> MxPops = new();
    sealed class MxOut { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Sink, MxOut> MxOuts = new();
    static bool MxOn => Wants("mx_s");
    internal static void MxRepay(Pop p, double back, double left) { if (!MxOn) return; var a = MxPops.GetValue(p, _ => new MxPopAcc()); a.Back = back; a.Left = left; }
    /// <summary>月の頭（稼ぎと食の欄を消す前）：前の月の行を締め、前の清算の後の姿を写す。</summary>
    internal static void MxHead(World w, Region r)
    {
        if (!MxOn || w.WarmupFrozen || r.MerchantPop is not { } m) return;
        var a = MxAccs.GetValue(r, _ => new MxAcc()); var v = a.V; double fx = w.FxRate, back = 0, left = 0;
        if (MxPops.TryGetValue(m, out var pa)) { back = pa.Back; left = pa.Left; pa.Back = pa.Left = 0; }
        double e = m.EarnedPerMonth.Value, net = MxNet ? e : e - back, gross = MxNet ? e + back : e;
        if (a.Has)
        {   // 前の月の中の事（食・払い・奢侈）は、前の月の頭に返し残しが在ったかで分ける
            bool arr = a.Arr > 0, hungry = m.FoodNeed > 1e-12 && m.FoodMet / m.FoodNeed < .6;
            v[18] += a.WantM * fx; v[19] += a.AffM * fx; v[20] += m.Size; if (hungry) v[21] += m.Size;
            if (arr) { v[12] += m.PaidPerMonth.Value * fx; v[16] += a.WantM * fx; v[17] += a.AffM * fx; v[22] += m.Size; if (hungry) v[23] += m.Size; }
            v[7] += gross * fx; v[5] += back * fx;
        }
        a.WantM = a.AffM = 0;
        if (a.Year != w.Year)
        {
            if (a.Year >= 0 && v[0] >= 11.5) { var s = new string[MxN]; for (int i = 0; i < MxN; i++) s[i] = v[i].ToString("G7", System.Globalization.CultureInfo.InvariantCulture); a.Rows.Add(a.Year.ToString() + "\t" + NameOf(w) + "\t" + r.Name + "\t" + string.Join('\t', s)); }
            System.Array.Clear(v); a.Year = w.Year;
        }
        a.Has = true; a.Arr = left; v[0] += 1; v[1] += m.Size;
        if (left > 0)
        {
            v[2] += 1; v[3] += m.Size; v[4] += left * fx; v[11] += m.Savings.Value * fx;
            if (net > 0) { v[13] += 1; v[14] += net * fx; } else v[15] += net * fx;
        }
        var wk = r.MeritFromIndex >= 0 ? r.Pops[r.MeritFromIndex] : null;
        a.M1 = a.M2; a.W1 = a.W2; a.M2 = m.Size > 1e-9 ? net / m.Size : double.NaN; a.W2 = wk is not null && wk.Size > 1e-9 ? wk.EarnedPerMonth.Value / wk.Size : double.NaN;
    }
    internal static void MxDue(World w, Region r, double due) { if (MxOn && !w.WarmupFrozen && MxAccs.TryGetValue(r, out var a)) a.V[6] += due * w.FxRate; }
    internal static void MxLux(Region r, double want, double afford) { if (MxOn && MxAccs.TryGetValue(r, out var a)) { a.WantM += want; a.AffM += afford; } }
    /// <summary>売り上げの分け：cargo＝先月の荷を今月の値段で数えた額・got＝商人が受け取った額・leak＝作った量と先月の荷の額を超える売り上げ（前の月までの売れ残りが売れた分＝作り手へ入る）。</summary>
    internal static void MxSales(World w, Region r, double[] revenue, double[] made, double[] price, int[] makers, double[] act)
    {
        if (!MxOn || w.WarmupFrozen || r.MerchantPop is null || !MxAccs.TryGetValue(r, out var a)) return;
        double cargo = 0, got = 0, leak = 0;
        foreach (var g in r.Goods)
        {
            int i = g.Id; if (g.Tier == GoodTier.Service || g.NonTradeable) continue;
            double iv = (r.Markets[i].PrevImport + r.Markets[i].LastImport) * price[i]; cargo += iv;
            if (makers[i] == 0 || !(act[i] > 0)) { got += revenue[i]; continue; }
            double over = System.Math.Max(0, revenue[i] - made[i] * price[i]); got += System.Math.Min(over, iv); leak += System.Math.Max(0, over - iv);
        }
        a.V[8] += cargo * w.FxRate; a.V[9] += got * w.FxRate; a.V[10] += leak * w.FxRate;
    }
    /// <summary>社会移動（人を動かす前の x）：入りの口・出の口と、出の率を最後の月の手取りと 3 か月の平均の手取りの両方で数えた物。</summary>
    internal static void MxQuarter(World w, Region r, Coefficients c, double x, bool gate)
    {
        if (!MxOn || w.WarmupFrozen || r.MerchantPop is not { } m || !MxAccs.TryGetValue(r, out var a) || !(m.Size > 1e-9)) return;
        var v = a.V; var wk = r.Pops[r.MeritFromIndex]; v[24] += 1; v[33] += m.Size; if (gate) v[28] += 1;
        if (x > 1) { v[25] += 1; v[26] += wk.Size; if (gate) v[27] += 1; }
        double N(Pop p) => (p.EarnedPerMonth.Value - (MxBill ? System.Math.Max(0, System.Math.Min(p.Debt.Value, p.Savings.Value)) : 0)) / System.Math.Max(1e-9, p.Size);
        double k = c.PromotionPremium, rate = c.MiddleExitRatePerQuarter.Value, m3 = N(m), w3 = N(wk);
        double Ex(double own, double pt) => pt > 1e-9 ? rate * System.Math.Max(0, 1 - System.Math.Max(0, own) / (System.Math.Max(0, pt) * k)) * m.Size : 0;
        v[32] += double.IsNaN(a.M1 + a.M2 + a.W1 + a.W2) ? Ex(m3, w3) : Ex((a.M1 + a.M2 + m3) / 3, (a.W1 + a.W2 + w3) / 3); v[34] += double.IsNaN(a.M2 + a.W2) ? Ex(m3, w3) : Ex(a.M2, a.W2); v[35] += double.IsNaN(a.M2 + a.W2) ? Ex(m3, w3) : Ex((a.M2 + m3) / 2, (a.W2 + w3) / 2); v[31] += Ex(m3, w3);
    }
    internal static void MxRoute(Region r, int route, double moved) { if (MxOn && MxAccs.TryGetValue(r, out var a)) { if (route == 0) a.V[29] += moved; else if (route == 3) a.V[30] += moved; } }
    /// <summary>試合の終わり（<see cref="Close"/>）：書き口を閉じる。</summary>
    static void MxClose(Sink sk) { if (MxOuts.TryGetValue(sk, out var o)) { o.W?.Dispose(); o.W = null; } }
    static void MxFold(Sink sk, ulong seed, World w)
    {
        if (!MxOn) return; var o = MxOuts.GetValue(sk, _ => new MxOut());
        foreach (var r in w.Regions)
        {
            if (!MxAccs.TryGetValue(r, out var a) || a.Rows.Count == 0) continue;
            if (o.W is null) { o.W = Open("mx", seed); o.W.WriteLine(MxHeader); }
            foreach (var l in a.Rows) o.W.WriteLine(l); a.Rows.Clear();
        }
        o.W?.Flush();
    }
}
