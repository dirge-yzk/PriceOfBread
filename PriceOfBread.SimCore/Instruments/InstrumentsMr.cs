namespace PriceOfBread.SimCore;

/// <summary>計器 mr_s・mrk_s（下見の腕 arms9/gauge だけ・書き出しだけで力学の値を書かない）：輸入の荷の売り上げを商人へ渡す 3 つの分け方を、財×月ごとに並べる。
/// 今＝min(売り上げ−作った量, 先月の荷)・甲＝売り上げ×荷÷(荷＋作った量)・乙＝売り上げ×商人の持ち分÷(在庫＋作った量)。乙の持ち分はこの計器の中だけに持つ（在庫の出入りを書く全ての所で同じ比で減らし、着いた荷を足す）。
/// 数え方の細かさは 3 つ：財×月（nowOver など）・州×月＝その月の全ての財を足してから差を取る（nowOverM など。商人の財布は州に 1 つ）・州×年（集計の側で、この表の行の差を取る）。
/// 乙の始まりは 2 通り（開幕の在庫が〈商人の物 0〉と〈全部商人の物〉）。設計＝root1224_merchreceipt.md・固定した線＝同 _work/prereg.md。</summary>
public static partial class Instruments
{
    /// <summary>財×月の 1 件の数（額）。列の順は MrSplit の o と同じ。</summary>
    internal const string MrCols = "cargo\tnow\tkou\totsu\totsuAll\tnowOver\tnowShort\tkouOver\tkouShort\tnowOverAll\tnowShortAll\tkouOverAll\tkouShortAll\tnowXCargo\tkouXCargo\totsuXCargo\tsales\tleak";
    internal const int MrN = 18;
    const string MrExtra = "zeroNoMaker\tzeroIdle\tkouBelow\tholdExcess\tholdNeg\tunseen\tstock\thold\tholdAll\tevents\tinflow\tinflowMiss\treserve\tnowOverM\tnowShortM\tkouOverM\tkouShortM\tnowOverMAll\tnowShortMAll\tkouOverMAll\tkouShortMAll\tpaid\texpSales\texpOwn\tprocSales\tprocOwn\tmintSales\tmintOwn\texitPaid\tnoMerchant\tholdGap\tspoilOwn\tleftNoMaker\tleftIdle";
    const int MrX = 34;
    static bool MrOn => Wants("mr_s");   // 起動時に固めない＝試験の中で表の選びを替えても入口が閉じる（OpenStoresAreExactlyTheNamedOnes）
    static bool MrTraceOn => TablesSel is not null && TablesSel.Contains("mrraw_s");
    static readonly string[] MrBands = ["荷なし", "0-0.1", "0.1-0.2", "0.2-0.4", "0.4-0.6", "0.6-0.8", "0.8-1未満", "作らず", "荷も産も0"];
    static readonly System.Collections.Generic.HashSet<string> MrNine = ["清", "ロシア", "オスマン", "フランス", "イギリス", "プロイセン", "オーストリア", "日本", "アメリカ"];

    sealed class MrAcc
    {
        public int Year = -1, Months; public bool InRun;
        public double[] S = [], H0 = [], H1 = [], In = [];              // 見た在庫・商人の持ち分（始まり 0／始まり全部）・前の売り上げの後に持ち分（始まり 0）へ実際に入った量
        public readonly double[] V = new double[MrN + MrX];
        public readonly double[]?[] Band = new double[MrBands.Length][]; public double[]?[] Good = [];
        public readonly System.Collections.Generic.List<string> Rows = [], Trace = [];
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MrAcc> MrAccs = new();
    sealed class MrOut { public System.IO.StreamWriter? W, K, T; public readonly System.Collections.Generic.Dictionary<(int Year, string Grp, string Kind, string Key), double[]> D = new(); }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Sink, MrOut> MrOuts = new();

    /// <summary>3 つの分け方の式（純関数・試験が同じ物を読む）。r＝売り上げの額・iq＝先月の荷の量・act＝作った量（分けの分母）・made＝作った量（値段を掛けて作り手の取り分）・h0 と h1＝商人の持ち分÷(在庫＋作った量)。</summary>
    internal static void MrSplit(double[] o, double r, double iq, double act, double made, double price, int makers, double h0, double h1)
    {
        double iv = iq * price, over = System.Math.Max(0, r - made * price); bool noMade = makers == 0 || !(act > 0);
        double now = noMade ? r : System.Math.Min(over, iv), kou = r * (act > 0 ? iq / (iq + act) : 1.0), a = r * h0, b = r * h1;
        System.Array.Clear(o); o[0] = iv; o[1] = now; o[2] = kou; o[3] = a; o[4] = b;
        MrDiff(o, 5, now, kou, a, b);
        o[13] = System.Math.Max(0, now - iv); o[14] = System.Math.Max(0, kou - iv); o[15] = System.Math.Max(0, a - iv);
        o[16] = r; o[17] = noMade ? 0 : System.Math.Max(0, over - iv);
    }
    /// <summary>今と甲が、乙（始まり 0＝a・始まり全部＝b）を超えた額と届かない額を、別々に 8 つ足す。</summary>
    internal static void MrDiff(double[] v, int at, double now, double kou, double a, double b)
    {
        v[at] += System.Math.Max(0, now - a); v[at + 1] += System.Math.Max(0, a - now); v[at + 2] += System.Math.Max(0, kou - a); v[at + 3] += System.Math.Max(0, a - kou);
        v[at + 4] += System.Math.Max(0, now - b); v[at + 5] += System.Math.Max(0, b - now); v[at + 6] += System.Math.Max(0, kou - b); v[at + 7] += System.Math.Max(0, b - kou);
    }
    /// <summary>荷の割り 荷÷(荷＋作った量) の段。</summary>
    internal static int MrBand(double iq, double act)
    {
        if (!(iq > 0)) return act > 0 ? 0 : 8;
        if (!(act > 0)) return 7;
        double s = iq / (iq + act); return s <= .1 ? 1 : s <= .2 ? 2 : s <= .4 ? 3 : s <= .6 ? 4 : s <= .8 ? 5 : 6;
    }
    static bool MrSkip(Good g) => g.Tier == GoodTier.Service || g.NonTradeable;
    /// <summary>出来事の生の行（表 mrraw_s を名指した時だけ・9 か国の最初の州だけ）：外の台本が持ち分を数え直すため。</summary>
    static void MrTr(MrAcc a, World w, Region r, string kind, int g, double before, double after, double q, double extra = 0, double price = 0)
    {
        if (!MrTraceOn || !MrNine.Contains(NameOf(w)) || !ReferenceEquals(w.Regions[0], r)) return;
        string F(double x) => x.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
        a.Trace.Add($"{NameOf(w)}\t{r.Name}\t{w.Year}\t{kind}\t{g}\t{F(before)}\t{F(after)}\t{F(q)}\t{F(extra)}\t{F(price)}\t{F(a.H0[g])}\t{F(a.H1[g])}\t{F(w.FxRate)}");
    }

    /// <summary>月の頭（在庫が傷む前）：年の行を締め、見た在庫と今の在庫が違えば unseen に数える（書き手の見落としの番人）。初めての州は 2 通りの始まりを置く。</summary>
    internal static void MrHead(World w, Region r)
    {
        if (!MrOn || w.WarmupFrozen) return;
        var a = MrAccs.GetValue(r, _ => new MrAcc()); bool first = a.S.Length == 0; double fx = w.FxRate;
        if (first) { int n = r.Markets.Length; a.S = new double[n]; a.H0 = new double[n]; a.H1 = new double[n]; a.In = new double[n]; a.Good = new double[n][]; }
        if (a.Year != w.Year)
        {
            if (a.Year >= 0)
            {
                var s = new string[MrN + MrX]; for (int i = 0; i < s.Length; i++) s[i] = a.V[i].ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
                a.Rows.Add($"{a.Year}\t{NameOf(w)}\t{r.Name}\t{a.Months}\t" + string.Join("\t", s));
            }
            System.Array.Clear(a.V); a.Months = 0; a.Year = w.Year;
        }
        a.Months++; a.InRun = true;
        foreach (var gd in r.Goods)
        {
            if (MrSkip(gd)) continue;
            int g = gd.Id; double s = r.Markets[g].Stock;
            if (first) { a.S[g] = s; a.H0[g] = r.Markets[g].MerchantShare.Value * s; a.H1[g] = s; a.In[g] = r.Markets[g].LastImport; MrTr(a, w, r, "first", g, s, s, a.In[g]); continue; }
            double e = a.S[g];
            if (e != s) { a.V[MrN + 5] += System.Math.Abs(s - e) * r.Markets[g].Price * fx; MrDown(a, g, s); }
        }
    }
    /// <summary>在庫が s へ減った：商人の持ち分も同じ比で減る（混ぜて出す）。増えた分は商人の物に数えない。</summary>
    static void MrDown(MrAcc a, int g, double s)
    {
        double e = a.S[g];
        if (e > 0) { if (s < e) { double f = s / e; a.H0[g] *= f; a.H1[g] *= f; } } else { a.H0[g] = 0; a.H1[g] = 0; }
        a.S[g] = s;
    }
    /// <summary>傷んだ後。spoilOwn＝傷んだ商人の荷の額。</summary>
    internal static void MrSpoil(World w, Region r)
    {
        if (!MrOn || w.WarmupFrozen || !MrAccs.TryGetValue(r, out var a)) return;
        foreach (var gd in r.Goods) if (!MrSkip(gd)) { double e = a.S[gd.Id], own = a.H0[gd.Id]; MrDown(a, gd.Id, r.Markets[gd.Id].Stock); if (r.MerchantPop is not null) a.V[MrN + 31] += (own - a.H0[gd.Id]) * r.Markets[gd.Id].Price * w.FxRate; MrTr(a, w, r, "spoil", gd.Id, e, a.S[gd.Id], 0); }
    }
    /// <summary>売り上げの分けの直前（清算と投入の戻しが済み、商人へ渡す前の revenue）。</summary>
    internal static void MrSales(World w, Region r, double[] revenue, double[] made, double[] price, int[] makers, double[] act)
    {
        if (!MrOn || w.WarmupFrozen || !MrAccs.TryGetValue(r, out var a)) return;
        a.InRun = false; bool mer = r.MerchantPop is not null; double fx = w.FxRate; var v = a.V; var o = new double[MrN]; double mNow = 0, mKou = 0, mA = 0, mB = 0;
        foreach (var gd in r.Goods)
        {
            if (MrSkip(gd)) continue;
            int g = gd.Id; var m = r.Markets[g]; double s0 = a.S[g], av = s0 + made[g], h0 = av > 0 ? a.H0[g] / av : 0, h1 = av > 0 ? a.H1[g] / av : 0, end = m.Stock, p = price[g];
            double iq = m.PrevImport + m.LastImport; if (av > 0) v[MrN + 30] += System.Math.Abs(a.H0[g] - m.MerchantShare.Value * s0) * p * fx;   // 本体の割合と、出入りを 1 件ずつ追うこの帳の差
            if (!mer) v[MrN + 29] += revenue[g] * fx;
            if (mer)
            {
                MrSplit(o, revenue[g], iq, act[g], made[g], p, makers[g], h0, h1);
                int b = MrBand(iq, act[g]); var kb = a.Band[b] ??= new double[MrN]; var kg = a.Good[g] ??= new double[MrN];
                for (int i = 0; i < MrN; i++) { double x = o[i] * fx; v[i] += x; kb[i] += x; kg[i] += x; }
                if (makers[g] == 0 || !(act[g] > 0)) v[MrN + (makers[g] == 0 ? 32 : 33)] += (o[1] - o[3]) * fx;   // 誰も作らなかった月に売れた作り手の物の代金：作り手が 1 人も居ない財／居るが作らなかった財
                if (b == 8) v[MrN + (makers[g] == 0 ? 0 : 1)] += o[16] * fx;
                v[MrN + 2] += System.Math.Max(0, o[1] - o[2]) * fx; mNow += o[1] * fx; mKou += o[2] * fx; mA += o[3] * fx; mB += o[4] * fx;
                v[MrN + 10] += a.In[g] * p * fx; v[MrN + 11] += System.Math.Abs(a.In[g] - iq) * p * fx;   // 持ち分へ入った荷と、売り上げを分ける荷（iq）の突き合わせ
            }
            v[MrN + 5] += System.Math.Abs(av - m.LastSold - end) * p * fx;   // 在庫の帳（前の在庫＋作った量−売れた量＝今の在庫）が合わない分も番人へ
            a.H0[g] = h0 * end; a.H1[g] = h1 * end; a.S[g] = end; a.In[g] = 0;
            v[MrN + 3] += (System.Math.Max(0, a.H0[g] - end) + System.Math.Max(0, a.H1[g] - end)) * p * fx; v[MrN + 4] += (System.Math.Max(0, -a.H0[g]) + System.Math.Max(0, -a.H1[g])) * p * fx;
            v[MrN + 6] += end * p * fx; v[MrN + 7] += a.H0[g] * p * fx; v[MrN + 8] += a.H1[g] * p * fx; v[MrN + 9] += 1;
            if (MrTraceOn) { MrTr(a, w, r, "sale", g, s0, end, made[g], revenue[g], p); MrTr(a, w, r, "saleI", g, iq, act[g], makers[g], mer ? 1 : 0, p); }
        }
        if (mer) MrDiff(v, MrN + 13, mNow, mKou, mA, mB);
    }
    /// <summary>州と州の取引 1 件（在庫を書いた後に呼ぶ）：売り手は同じ比で減り、買い手に着いた荷は商人の物。</summary>
    internal static void MrDeal(World ws, Region seller, World wb, Region buyer, int g, double q) { MrOutflow(ws, seller, g, q, 0); MrArrive(wb, buyer, g, q); }
    internal static void MrArrive(World w, Region r, int g, double q, bool reserve = false)
    {
        if (!MrOn || w.WarmupFrozen || !MrAccs.TryGetValue(r, out var a) || r.GoodOf(g) is not { } gd || MrSkip(gd)) return;
        double e = a.S[g], s = r.Markets[g].Stock; if (System.Math.Abs(s - e - q) > 1e-9 * (System.Math.Abs(s) + q)) a.V[MrN + 5] += System.Math.Abs(s - e - q) * r.Markets[g].Price * w.FxRate;
        double was = a.H0[g]; a.H0[g] += q; a.H1[g] += q; a.S[g] = s; a.In[g] += a.H0[g] - was; if (reserve) a.V[MrN + 12] += q * r.Markets[g].Price * w.FxRate; MrTr(a, w, r, "in", g, e, s, q);
    }
    /// <summary>在庫から出た（輸出・造幣の買い・国や船の買い）。月の流れの中は、締めの MrSales がまとめて同じ比で引くので何もしない。</summary>
    internal static void MrOutflow(World w, Region r, int g, double q, int kind)
    {
        if (!MrOn || w.WarmupFrozen || !MrAccs.TryGetValue(r, out var a) || a.InRun || r.GoodOf(g) is not { } gd || MrSkip(gd)) return;
        double e = a.S[g], s = r.Markets[g].Stock; if (System.Math.Abs(e - s - q) > 1e-9 * (System.Math.Abs(e) + q)) a.V[MrN + 5] += System.Math.Abs(e - s - q) * r.Markets[g].Price * w.FxRate;
        double ov = q * r.Markets[g].Price * w.FxRate; a.V[MrN + 22 + 2 * kind] += ov; if (e > 0) a.V[MrN + 23 + 2 * kind] += ov * a.H0[g] / e;   // kind：0 州の外・1 国と船の買い・2 造幣
        MrDown(a, g, s); MrTr(a, w, r, "out", g, e, s, q);
    }
    /// <summary>実際に商人へ渡った額（国内の売り上げの分け・exit＝州の外と国と船と造幣へ売れた分）。式でなく本体が動かした額を足す。</summary>
    internal static void MrPaid(World w, Region r, int g, double x, bool exit = false)
    {
        if (!MrOn || w.WarmupFrozen || !MrAccs.TryGetValue(r, out var a) || r.GoodOf(g) is not { } gd || MrSkip(gd)) return;
        a.V[MrN + (exit ? 28 : 21)] += x * w.FxRate;
    }
    /// <summary>試合の終わり（<see cref="Close"/>）：書き口を閉じる（閉じないと、同じファイルを読む試験が〈使用中〉で止まる）。</summary>
    static void MrClose(Sink sk) { if (MrOuts.TryGetValue(sk, out var o)) { o.W?.Dispose(); o.K?.Dispose(); o.T?.Dispose(); o.W = o.K = o.T = null; } }
    static void MrFold(Sink sk, ulong seed, World w)
    {
        if (!MrOn) return; var o = MrOuts.GetValue(sk, _ => new MrOut()); string na = NameOf(w), grp = na == "清" ? "清" : MrNine.Contains(na) ? "残り8国" : "ほか"; int top = -1;
        void Put((int, string, string, string) k, double[] x) { if (!o.D.TryGetValue(k, out var d)) o.D[k] = x; else for (int i = 0; i < MrN; i++) d[i] += x[i]; }
        foreach (var r in w.Regions)
        {
            if (!MrAccs.TryGetValue(r, out var a)) continue;
            if (a.Rows.Count > 0) { if (o.W is null) { o.W = Open("mr", seed); o.W.WriteLine("year\tnation\tregion\tmonths\t" + MrCols + "\t" + MrExtra); } foreach (var l in a.Rows) o.W.WriteLine(l); a.Rows.Clear(); }
            if (a.Trace.Count > 0) { if (o.T is null) { o.T = Open("mrraw", seed); o.T.WriteLine("nation\tregion\tyear\tkind\tgood\tbefore\tafter\tq\textra\tprice\thold\tholdAll\tfx"); } foreach (var l in a.Trace) o.T.WriteLine(l); a.Trace.Clear(); }
            if (a.Year < 0) continue; top = System.Math.Max(top, a.Year);
            for (int b = 0; b < a.Band.Length; b++) if (a.Band[b] is { } x) { Put((a.Year, grp, "band", MrBands[b]), x); a.Band[b] = null; }
            for (int g = 0; g < a.Good.Length; g++) if (a.Good[g] is { } y) { Put((a.Year, grp, "good", Catalog.Goods[g].Name), y); a.Good[g] = null; }
        }
        var old = o.D.Keys.Where(k => k.Year < top).OrderBy(k => k.Year).ThenBy(k => k.Grp, StringComparer.Ordinal).ThenBy(k => k.Kind, StringComparer.Ordinal).ThenBy(k => k.Key, StringComparer.Ordinal).ToList();
        if (old.Count > 0)
        {   // 年が進んだら、前の年までの行を書く
            if (o.K is null) { o.K = Open("mrk", seed); o.K.WriteLine("year\tgrp\tkind\tkey\t" + MrCols); }
            foreach (var k in old) { o.K.WriteLine($"{k.Year}\t{k.Grp}\t{k.Kind}\t{k.Key}\t" + string.Join("\t", o.D[k].Select(x => x.ToString("G9", System.Globalization.CultureInfo.InvariantCulture)))); o.D.Remove(k); }
        }
        o.W?.Flush(); o.K?.Flush(); o.T?.Flush();
    }
}
