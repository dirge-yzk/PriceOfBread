namespace PriceOfBread.SimCore;

// (2036) c296pg 計器 prodguard_s：根の 1 の番人。作り手が市場の在庫へ入れた量（made）を、届いた投入で賄える量（backed）と比べて、
// 作り過ぎ（overV）・作り足りない（underV）・足りない投入（inShortV）・使わなかった投入（inUnusedV）・戻しの 3 列と帳の合いを州×四半期で数える。
// 世界は変えない（値を書かない・乱数を引かない）。エンジンから受け取るのは、在庫へ入れた量（Made）・清算の配る比と注文の合計（Market・1 回目だけ）・月の締め（Close）の 3 つだけ。
// 届いた量は清算の規則そのもの（注文 s.Output×量 に配る比を掛ける）＝作り手の充足（LastInputFill）は読まない。市場の公の欄（Price・LastProduced・LastSold・PrevStock）と作り手の公の欄は計器が自分で読む。
// 積算は Region を鍵にした ConditionalWeakTable（セーブに書かない）。助走の月は数えない（Close の頭で World.WarmupFrozen）。
public static partial class Instruments
{
    internal const string ProdGuardHeaderText = "year\tquarter\tnation\tregion\tmonths\tmadeV\toverV\tunderV\tinUseV\tinGotV\tinShortV\tinUnusedV\tretV\tnegRetV\tretTieV\ttrickleV\torderDiffQ\tprodBookDiffQ\tprodBookQ\tw1Sold\tw1PrevStock\tw1OverMonths";
    const int PgMonths = 0, PgMade = 1, PgOver = 2, PgUnder = 3, PgUse = 4, PgGot = 5, PgShort = 6, PgUnused = 7, PgRet = 8, PgNegRet = 9, PgRetTie = 10, PgTrickle = 11, PgOrderDiff = 12, PgBookDiff = 13, PgBookQ = 14, PgW1Sold = 15, PgW1Prev = 16, PgW1Over = 17, PgN = 18;

    sealed class ProdGuardAcc
    {
        public World? Owner;
        public readonly double[] Q = new double[PgN];
        public readonly Dictionary<Producer, double> Made = new(ReferenceEqualityComparer.Instance);
        public readonly Dictionary<Producer, double[]> Back = new(ReferenceEqualityComparer.Instance);
        public double[] MadeBook = [], Rho = [], Need = [], OrderSum = [];
        public bool[] Seen = [];
        public double MonthTrickleV;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ProdGuardAcc> ProdGuardAccs = new();

    static void ProdGuardMonthReset(ProdGuardAcc a, int ng)
    {
        a.Made.Clear(); a.Back.Clear(); a.MonthTrickleV = 0;
        if (a.MadeBook.Length != ng) { a.MadeBook = new double[ng]; a.Rho = new double[ng]; a.Need = new double[ng]; a.OrderSum = new double[ng]; a.Seen = new bool[ng]; }
        else { Array.Clear(a.MadeBook); Array.Clear(a.Rho); Array.Clear(a.Need); Array.Clear(a.OrderSum); Array.Clear(a.Seen); }
    }

    static ProdGuardAcc ProdGuardAccOf(World w, Region r)
    {
        var a = ProdGuardAccs.GetValue(r, _ => new ProdGuardAcc());
        if (!ReferenceEquals(a.Owner, w)) { a.Owner = w; Array.Clear(a.Q); ProdGuardMonthReset(a, r.Markets.Length); }
        else if (a.MadeBook.Length != r.Markets.Length) ProdGuardMonthReset(a, r.Markets.Length);
        return a;
    }

    /// <summary>在庫へ入れる行から（INS のときだけ）：作り手 <paramref name="s"/> が市場の在庫へ入れた量 <paramref name="qty"/>。</summary>
    internal static void ProdGuardMade(World w, Region r, Producer s, double qty)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        if (!a.Made.TryAdd(s, qty)) { ProdGuardMonthReset(a, r.Markets.Length); a.Made[s] = qty; }   // 同じ作り手が 2 度＝前の月の締めが来なかった＝捨てて数え直す
        a.MadeBook[s.GoodId] += qty;
    }

    /// <summary>清算の配り率の行から（1 回目の市場だけ・INS のときだけ）：財 <paramref name="gi"/> の注文の合計・再開の注文・戻しの前の配る比。</summary>
    internal static void ProdGuardMarket(World w, Region r, int gi, double need, double trickle, double rationNow)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        a.Seen[gi] = true; a.Rho[gi] = rationNow; a.Need[gi] = need;
        a.MonthTrickleV += r.Markets[gi].Price * trickle * rationNow;
    }

    /// <summary>戻しの行から（恒等の線ではエンジンは呼ばない・試験 G7 だけが呼ぶ）：実際に売り手の在庫へ戻した量（符号つき・切らない）。</summary>
    internal static void ProdGuardBack(World w, Region r, Producer s, int gi, double qty)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        if (!a.Back.TryGetValue(s, out var arr)) a.Back[s] = arr = new double[r.Markets.Length];
        arr[gi] += qty;
    }

    /// <summary>月の締め（Instruments.ZdFill と同じ行）から：州の全ての作り手を回して量を出し、四半期の積みへ足し、月の一覧を空にする。助走の月は数えない。</summary>
    internal static void ProdGuardClose(World w, Region r)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        if (w.WarmupFrozen) { ProdGuardMonthReset(a, r.Markets.Length); return; }
        double madeV = 0, overV = 0, underV = 0, useV = 0, gotV = 0, shortV = 0, unusedV = 0, retV = 0, negRetV = 0, retTieV = 0;
        foreach (var s in r.Producers)
        {
            double made = a.Made.TryGetValue(s, out var mq) ? mq : 0;
            double pOut = r.Markets[s.GoodId].Price;
            double minRho = double.PositiveInfinity;
            a.Back.TryGetValue(s, out var back);
            foreach (var inp in s.Inputs)
            {
                int j = inp.GoodId; double qj = inp.QtyPerOutput;
                a.OrderSum[j] += s.Output * qj;
                if (!a.Seen[j]) continue;
                double rho = a.Rho[j]; if (rho < minRho) minRho = rho;
                double pj = r.Markets[j].Price;
                double n = made * qj, got = s.Output * qj * rho;
                double ret = back is null ? 0 : back[j];
                useV += pj * n; gotV += pj * got;
                shortV += pj * Math.Max(0, n - got); unusedV += pj * Math.Max(0, got - n);
                retV += pj * ret; negRetV += pj * Math.Max(0, -ret); retTieV += pj * Math.Abs(got - n - ret);
            }
            double backed = double.IsPositiveInfinity(minRho) ? made : s.Output * minRho;
            madeV += pOut * made; overV += pOut * Math.Max(0, made - backed); underV += pOut * Math.Max(0, backed - made);
        }
        double orderDiff = 0, bookDiff = 0, bookQ = 0;
        for (int g = 0; g < r.Markets.Length; g++)
        {
            if (a.Seen[g]) orderDiff += Math.Abs(a.OrderSum[g] - a.Need[g]);
            double lp = r.Markets[g].LastProduced;
            bookDiff += Math.Abs(a.MadeBook[g] - lp); bookQ += lp;
        }
        double w1Sold = 0, w1Prev = 0, w1Over = 0;
        foreach (var gd in r.Goods)
        {
            if (!(gd.WearRatePerMonth >= 1)) continue;
            var m = r.Markets[gd.Id];
            w1Sold += m.LastSold; w1Prev += m.PrevStock;
            if (m.LastSold > m.PrevStock + 1e-9 * (1 + m.PrevStock)) w1Over++;
        }
        var q = a.Q;
        q[PgMonths]++; q[PgMade] += madeV; q[PgOver] += overV; q[PgUnder] += underV; q[PgUse] += useV; q[PgGot] += gotV; q[PgShort] += shortV; q[PgUnused] += unusedV;
        q[PgRet] += retV; q[PgNegRet] += negRetV; q[PgRetTie] += retTieV; q[PgTrickle] += a.MonthTrickleV; q[PgOrderDiff] += orderDiff;
        q[PgBookDiff] += bookDiff; q[PgBookQ] += bookQ; q[PgW1Sold] += w1Sold; q[PgW1Prev] += w1Prev; q[PgW1Over] += w1Over;
        ProdGuardMonthReset(a, r.Markets.Length);
    }

    static void ProdGuardClear(World w)
    {
        foreach (var r in w.Regions) ProdGuardAccs.Remove(r);
    }

    /// <summary>試験の読み口：四半期の積みの写し（months から w1OverMonths まで 18 個・数の字）。</summary>
    internal static string[] ProdGuardCells(World w, Region r)
    {
        var q = ProdGuardRaw(w, r);
        var o = new string[PgN];
        for (int i = 0; i < PgN; i++) o[i] = (i == PgMonths || i == PgW1Over) ? ((long)q[i]).ToString(System.Globalization.CultureInfo.InvariantCulture) : F(q[i]);
        return o;
    }

    /// <summary>試験の読み口（丸めなし）：四半期の積みの写し（18 個）。</summary>
    internal static double[] ProdGuardRaw(World w, Region r)
    {
        ProdGuardAccs.TryGetValue(r, out var a);
        var o = new double[PgN];
        if (a is not null && ReferenceEquals(a.Owner, w)) Array.Copy(a.Q, o, PgN);
        return o;
    }

    static void ProdGuardFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("prodguard_s")) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string nation = NameOf(w);
        foreach (var r in w.Regions)
        {
            if (!ProdGuardAccs.TryGetValue(r, out var a) || !ReferenceEquals(a.Owner, w) || a.Q[PgMonths] == 0) continue;
            sk.ProdGuard ??= Open("prodguard", seed);
            if (!sk.ProdGuardHeader) { sk.ProdGuard.WriteLine(ProdGuardHeaderText); sk.ProdGuardHeader = true; }
            sk.ProdGuard.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + nation + "\t" + r.Name + "\t" + string.Join('\t', ProdGuardCells(w, r)));
            Array.Clear(a.Q);
        }
    }
}
