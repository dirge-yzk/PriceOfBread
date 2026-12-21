namespace PriceOfBread.SimCore;

// (2036) c296pg 計器 prodguard_s：根の 1 の番人。作り手が市場の在庫へ入れた量（made）を、届いた投入で賄える量（backed）と比べて、
// 作り過ぎ（overV）・作り足りない（underV）・足りない投入（inShortV）・使わなかった投入（inUnusedV）・戻しの 3 列と帳の合いを州×四半期で数える。
// 世界は変えない（値を書かない・乱数を引かない）。エンジンから受け取るのは、在庫へ入れた量（Made）・清算の配る比と注文の合計（Market・1 回目だけ）・
// 作り手ごとに清算の比と違う比で受け取った投入の比（Recv）・戻した量（Back）・月の数え（MonthCounts）・月の締め（Close）。
// 届いた量は清算の規則そのもの（注文 s.Output×量 に、その作り手が受け取った比を掛ける＝Recv が無ければ清算の配る比）＝作り手の充足（LastInputFill）は読まない。
// 市場の公の欄（Price・LastProduced）と作り手の公の欄は計器が自分で読む。
// (2061) c303lb 線 B：列 w1Sold・w1PrevStock・w1OverMonths を消した（その月に作って売る形では前の在庫がいつも 0＝合わない）。
//   列を 2 本足した：lagProdMonths＝まだ清算していない投入を前の月の配り率で読んだ作り手×月・zeroClampQ＝清算と労働力の 2 段目で 0 に留めた量の和。
// 積算は Region を鍵にした ConditionalWeakTable（セーブに書かない）。助走の月は数えない（Close の頭で World.WarmupFrozen）。
public static partial class Instruments
{
    internal const string ProdGuardHeaderText = "year\tquarter\tnation\tregion\tmonths\tmadeV\toverV\tunderV\tinUseV\tinGotV\tinShortV\tinUnusedV\tretV\tnegRetV\tretTieV\ttrickleV\torderDiffQ\tprodBookDiffQ\tprodBookQ\tlagProdMonths\tzeroClampQ\tst2Months\tst2NegMonths\tst2MinusR1Sum\tr1DenZeroMonths\tst2OrdZeroMonths\tmerchSalesV\tmerchSalesN\tdustLoN\tdustLoV\tdustHiN\tdustHiV";
    const int PgMonths = 0, PgMade = 1, PgOver = 2, PgUnder = 3, PgUse = 4, PgGot = 5, PgShort = 6, PgUnused = 7, PgRet = 8, PgNegRet = 9, PgRetTie = 10, PgTrickle = 11, PgOrderDiff = 12, PgBookDiff = 13, PgBookQ = 14, PgLag = 15, PgClamp = 16,
        PgSt2 = 17, PgSt2Neg = 18, PgSt2Diff = 19, PgR1Den0 = 20, PgSt2Ord0 = 21, PgMerchV = 22, PgMerchN = 23, PgDustLoN = 24, PgDustLoV = 25, PgDustHiN = 26, PgDustHiV = 27, PgN = 28;

    sealed class ProdGuardAcc
    {
        public World? Owner;
        public readonly double[] Q = new double[PgN];
        public readonly Dictionary<Producer, double> Made = new(ReferenceEqualityComparer.Instance);
        public readonly Dictionary<Producer, double[]> Back = new(ReferenceEqualityComparer.Instance);
        public readonly Dictionary<Producer, double[]> Recv = new(ReferenceEqualityComparer.Instance);   // (2061) 作り手ごとの受け取った比（財ごと・NaN＝清算の配る比）
        public double[] MadeBook = [], Rho = [], Need = [], OrderSum = [];
        public bool[] Seen = [];
        public double MonthTrickleV, MonthLag, MonthClamp;
        public double MonthR1 = double.NaN, MonthR1Den0, MonthSt2Ord0;   // (2102) c314lb 労働力の 2 段の 1 段目の比 r1（エンジンが渡す）・r1 の分母 1e-12 以下の月・2 段目の注文 1e-12 以下の月
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ProdGuardAcc> ProdGuardAccs = new();

    static void ProdGuardMonthReset(ProdGuardAcc a, int ng)
    {
        a.Made.Clear(); a.Back.Clear(); a.Recv.Clear(); a.MonthTrickleV = 0; a.MonthLag = 0; a.MonthClamp = 0; a.MonthR1 = double.NaN; a.MonthR1Den0 = 0; a.MonthSt2Ord0 = 0;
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

    /// <summary>在庫へ入れる行から（INS のときだけ）：作り手 <paramref name="s"/> が市場の在庫へ入れた量 <paramref name="qty"/>。
    /// (2061) 投入を持たない作り手は月の初め、投入を持つ作り手は自分の財の清算の直前に呼ばれる。</summary>
    internal static void ProdGuardMade(World w, Region r, Producer s, double qty)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        if (!a.Made.TryAdd(s, qty)) { ProdGuardMonthReset(a, r.Markets.Length); a.Made[s] = qty; }   // 同じ作り手が 2 度＝前の月の締めが来なかった＝捨てて数え直す
        a.MadeBook[s.GoodId] += qty;
    }

    /// <summary>(2104) c315ss 自給を先に：豊作の余り F（作り手の行でない農家の層の作物）が市場へ出た量を作った量の帳に入れる（帳と LastProduced の差の列を保つ・計器だけ）。</summary>
    internal static void ProdGuardSurplus(World w, Region r, int g, double qty)
    {
        if (Tg.BuyShadow)
        {   // 追記 2：作り手ごとの〈その月に作った量〉の口と同じ締めで、州の財ごとの余り F も残す（読む口 SurplusOf・作り手の和＋余り＝その月に作った量）
            var m = MadeOutAccs.GetValue(r, _ => new MadeOutAcc());
            if (m.CurF.Length < r.Markets.Length) System.Array.Resize(ref m.CurF, r.Markets.Length);
            m.CurF[g] += qty;
        }
        if (!Wants("prodguard_s")) return;
        ProdGuardAccOf(w, r).MadeBook[g] += qty;
    }

    /// <summary>清算の配り率の行から（1 回目の市場だけ・INS のときだけ）：財 <paramref name="gi"/> の注文の合計・再開の注文・戻しの前の配る比。</summary>
    internal static void ProdGuardMarket(World w, Region r, int gi, double need, double trickle, double rationNow)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        a.Seen[gi] = true; a.Rho[gi] = rationNow; a.Need[gi] = need;
        a.MonthTrickleV += r.Markets[gi].Price * trickle * rationNow;
    }

    /// <summary>(2061) c303lb 作る行から（INS のときだけ）：作り手 <paramref name="s"/> が投入 <paramref name="gi"/> を清算の配る比でなく <paramref name="ratio"/> で受け取った
    /// （労働力の 2 段の 1 段目＝輪の財の作り手の労働力）。受け取った量＝s.Output×量×比。呼ばれない作り手と投入は清算の配る比（ProdGuardMarket）。</summary>
    internal static void ProdGuardRecv(World w, Region r, Producer s, int gi, double ratio)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        if (!a.Recv.TryGetValue(s, out var arr)) { a.Recv[s] = arr = new double[r.Markets.Length]; Array.Fill(arr, double.NaN); }
        arr[gi] = ratio;
    }

    /// <summary>戻しの行から（INS のときだけ）：実際に売り手の在庫へ戻した量（符号つき・切らない）。</summary>
    internal static void ProdGuardBack(World w, Region r, Producer s, int gi, double qty)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        if (!a.Back.TryGetValue(s, out var arr)) a.Back[s] = arr = new double[r.Markets.Length];
        arr[gi] += qty;
    }

    /// <summary>(2061) c303lb 清算の環の後から（INS のときだけ）：その月に前の月の配り率で投入を読んだ作り手の数と、0 に留めた量の和。</summary>
    internal static void ProdGuardMonthCounts(World w, Region r, long lagProducers, double clampQ)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        a.MonthLag += lagProducers; a.MonthClamp += clampQ;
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
            a.Recv.TryGetValue(s, out var recv);
            foreach (var inp in s.Inputs)
            {
                int j = inp.GoodId; double qj = inp.QtyPerOutput;
                a.OrderSum[j] += s.Output * qj;
                if (!a.Seen[j]) continue;
                double rho = recv is not null && !double.IsNaN(recv[j]) ? recv[j] : a.Rho[j]; if (rho < minRho) minRho = rho;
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
        var q = a.Q;
        q[PgMonths]++; q[PgMade] += madeV; q[PgOver] += overV; q[PgUnder] += underV; q[PgUse] += useV; q[PgGot] += gotV; q[PgShort] += shortV; q[PgUnused] += unusedV;
        q[PgRet] += retV; q[PgNegRet] += negRetV; q[PgRetTie] += retTieV; q[PgTrickle] += a.MonthTrickleV; q[PgOrderDiff] += orderDiff;
        q[PgBookDiff] += bookDiff; q[PgBookQ] += bookQ; q[PgLag] += a.MonthLag; q[PgClamp] += a.MonthClamp;
        if (!double.IsNaN(a.MonthR1))
        {   // (2102) c314lb 2 段目の比（輪の外の買い手の労働の配り率＝市場の公の欄 LastRation を計器が自分で読む）−r1。負＝機械の労働力が作れず輪の外が r1 より低い月（版 3 の 2-3・止める線〈負の州×月が 0〉）
            double st2 = r.Markets[Catalog.LaborId].LastRation.Value, d = st2 - a.MonthR1;
            q[PgSt2]++; if (d < 0) q[PgSt2Neg]++; q[PgSt2Diff] += d;
        }
        q[PgR1Den0] += a.MonthR1Den0; q[PgSt2Ord0] += a.MonthSt2Ord0;
        ProdGuardMonthReset(a, r.Markets.Length);
    }

    /// <summary>(2102) c314lb 労働力の 2 段の 1 段目の比を決めた行から（INS のときだけ）：r1 と、分母が 1e-12 以下で r1＝1 にしたか。</summary>
    internal static void ProdGuardR1(World w, Region r, double r1, bool denZero)
    {
        if (!Wants("prodguard_s")) return;
        var a = ProdGuardAccOf(w, r);
        a.MonthR1 = r1; if (denZero) a.MonthR1Den0++;
    }

    /// <summary>(2102) c314lb 労働力の 2 段目の注文（輪の外）が 1e-12 以下で、式を解かず普通の清算の留めに任せた月（INS のときだけ）。</summary>
    internal static void ProdGuardSt2OrdZero(World w, Region r)
    {
        if (!Wants("prodguard_s")) return;
        ProdGuardAccOf(w, r).MonthSt2Ord0++;
    }

    /// <summary>(2102) c314lb 売上の分け（PaySales・州の道）から（INS のときだけ）：作った量の和 totalOut と代金。
    /// totalOut が 0 なら商人の層（空なら州の全ての層）へ回した売上（版 5 の 4-2 の (1)(2)）・0＜totalOut≦1e-9 は (4a)・1e-9＜totalOut≦1e-6 は (4b)。回数は呼びの数。</summary>
    internal static void ProdGuardSales(World w, Region r, double totalOut, double amount)
    {
        if (!Wants("prodguard_s") || w.WarmupFrozen) return;
        var q = ProdGuardAccOf(w, r).Q;
        if (!(totalOut > 0)) { q[PgMerchV] += amount; q[PgMerchN]++; }
        else if (totalOut <= 1e-9) { q[PgDustLoV] += amount; q[PgDustLoN]++; }
        else if (totalOut <= 1e-6) { q[PgDustHiV] += amount; q[PgDustHiN]++; }
    }

    static void ProdGuardClear(World w)
    {
        foreach (var r in w.Regions) ProdGuardAccs.Remove(r);
    }

    /// <summary>試験の読み口：四半期の積みの写し（months から dustHiV まで PgN＝28 個・数の字）。</summary>
    internal static string[] ProdGuardCells(World w, Region r)
    {
        var q = ProdGuardRaw(w, r);
        var o = new string[PgN];
        for (int i = 0; i < PgN; i++) o[i] = (i == PgMonths || i == PgLag || i == PgSt2 || i == PgSt2Neg || i == PgR1Den0 || i == PgSt2Ord0 || i == PgMerchN || i == PgDustLoN || i == PgDustHiN) ? ((long)q[i]).ToString(System.Globalization.CultureInfo.InvariantCulture) : F(q[i]);
        return o;
    }

    /// <summary>試験の読み口（丸めなし）：四半期の積みの写し（PgN＝28 個）。</summary>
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
    // (2065) c304lb2 作り手ごとの〈その月に作った量〉の口（計器だけ・世界は変えない）。線 B で作った量は計画 s.Output と違う＝prodcap_s・recipeout_s が作り手ごとに読む。
    // 書く口 MadeOut は ProdGuardMade と同じ 2 か所（投入なしの月の初め・ProduceAtClearing）、月の締め MadeOutClose は ProdGuardClose と同じ行。読む口 MadeOf は最後に締めた月の量（作らなかった作り手は 0）。
    // 置き場は Region を鍵にした ConditionalWeakTable（セーブに書かない・州と国の欄に足さない）。表 prodcap_s・recipeout_s・nationgood_s ほか（Tg.BuyShadow）が選ばれた時だけ書く。
    sealed class MadeOutAcc
    {
        public Dictionary<Producer, double> Cur = new(ReferenceEqualityComparer.Instance), Last = new(ReferenceEqualityComparer.Instance);
        public double[] CurF = [], LastF = [];   // (2104) c315ss 州の財ごとの豊作の余り F（作り手の行でない農家の層の作物）
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MadeOutAcc> MadeOutAccs = new();

    /// <summary>在庫へ入れる行から（INS のときだけ）：作り手 <paramref name="s"/> がその月に作った量 <paramref name="qty"/>。</summary>
    internal static void MadeOut(World w, Region r, Producer s, double qty)
    {
        if (!Tg.BuyShadow) return;
        var a = MadeOutAccs.GetValue(r, _ => new MadeOutAcc());
        a.Cur[s] = a.Cur.GetValueOrDefault(s) + qty;
    }

    /// <summary>州の月の締め（INS のときだけ）：その月の量を〈最後に締めた月〉へ移す。</summary>
    internal static void MadeOutClose(World w, Region r)
    {
        if (!Tg.BuyShadow) return;
        var a = MadeOutAccs.GetValue(r, _ => new MadeOutAcc());
        (a.Last, a.Cur) = (a.Cur, a.Last);
        a.Cur.Clear();
        (a.LastF, a.CurF) = (a.CurF, a.LastF);
        System.Array.Clear(a.CurF);
    }

    /// <summary>作り手 <paramref name="p"/> が最後に締めた月に作った量（作らなかった・まだ締めていない作り手は 0）。</summary>
    internal static double MadeOf(Region r, Producer p)
        => MadeOutAccs.TryGetValue(r, out var a) ? a.Last.GetValueOrDefault(p) : 0.0;

    /// <summary>(2104) c315ss 州 <paramref name="r"/> の財 <paramref name="g"/> の豊作の余り F の、最後に締めた月の量（余りの無い財・まだ締めていない州は 0）。作り手の MadeOf の和＋これ＝その月に作った量（市場の LastProduced）。</summary>
    internal static double SurplusOf(Region r, int g)
        => MadeOutAccs.TryGetValue(r, out var a) && g >= 0 && g < a.LastF.Length ? a.LastF[g] : 0.0;
}
