using System.Collections.Generic;
using System.Runtime.CompilerServices;
namespace PriceOfBread.SimCore;

// (2254) c349pi 値段の設計の線 0 の計器 2 表：priceelas_s（年×国×財）・pebudget_s（年×国）（事前登録 measurements/m2254_20261224_prereg_pi.txt・設計 spare_1205/root1222_priceinstr.md）。
// 読むだけ：エンジンに欄・旗・係数を足さない・乱数を引かない・エンジンの式の関数を呼ばない（計器が盤面の値と係数から設計の式で独りで作る）。置き場は計器の ConditionalWeakTable（Region・World の鍵）。
// 呼び口は Instruments.On かつ Tg.Pe の中だけ（表を選ばない走りでは積算ごと飛ぶ）。助走の月は数えない（④の〈助走の終わり〉だけ最後の 1 月を別に持つ＝助走の月の終わりを PeClose の印で見分け、次の月の最初の呼びで前の月を捨てる）。
// 年の印は pclear_s と同じ＝年末の四半期の World.Year（印 Y の行は Y−1 年の 12 か月）。書く年は PcYear（10 年おきと 1913）。
public static partial class Instruments
{
    // 列の意味：clearRows＝清算の行の数・sellerRows＝着値が値段以下の売り手が居た行（取引・枠切れ・予算・量の小ささで終わった行。売れる量 0 の売り手だけの行は含めない）・
    // shortRows＝輸入を引く前の、州の清算の足りない量（m.LastShortage＝注文−前の在庫−今月の産出の正の部分・(2430) 食の財は 1 回目の注文から数える＝m2429 までの食の行と直に比べない）が正の行・dealtRows＝手取りのある行・pairs＝組の数・
    // yZeroRows＝売れる量 0 の売り手だけの行（着値が値段以下の売り手は居たが、全て売れる量 0 で外れ、取引なしで終わった行）。
    internal const string PeHeaderText = "year\tnation\tgood\thhRows\thhBoundRows\thhVal\thhElasW\thhFoodNoTVal\tothVal\tdemMoney\tratioLe1\tratio1to2\tratio2to10\tratioGt10\tratioNoSupply\toscVal\triseVal\tclearRows\tsellerRows\tshortRows\tdealtRows\tpairs\tyZeroRows\thhCornerVal";
    internal const string PebHeaderText = "year\tnation\tpopMonths\tsumB0\tsumBring\tcntLe05\tcnt05to1\tcnt1to15\tcnt15to2\tcntGt2\tbw0Le05\tbw05to1\tbw1to15\tbw15to2\tbwGt2";
    internal const int PeHhRows = 0, PeHhBound = 1, PeHhVal = 2, PeHhElasW = 3, PeFoodNoT = 4, PeOthVal = 5, PeDemMoney = 6, PeBk = 7, PeOsc = 12, PeRise = 13, PeCorner = 14, PeLen = 15;   // PeBk＝5 本（供給に対する需要の倍：≦1・1〜2・2〜10・10 超・供給 0）
    // hhCornerVal（右端）＝手元が最も安い籠の費用に近く、籠の割合が解けた姿に届かなかった層（角）の食の額。hhVal に含まれる内数で、hhElasW へは入れない（hhFoodNoTVal と同じ扱い）。
    // 角の額は別の列・最も安い財の弾力は負になりうる・値段の線 1b（席 b-pricestate）は負の値をそのまま使わない。
    // (2439) 角の見分け＝次のニュートンの 1 歩が t を動かす割合 m＝|籠の 1 単位の費用−手元÷必要|÷割合の分散 V÷t が PeCornerTol を超えた縛られた層（籠が 2 財以上）。値段の開きに依らず、式と二分法の差分の相対のずれは m のおよそ 1.3 倍（手の盤・1・1.2・1.5 と開き 1〜10% の 3 財）。
    // 許しの導き：財ごとのずれが 1% を超え始める m は開き 1〜50% の盤で 7e-3、0.8・1・2.5 の盤で 2.9e-3＝一番小さい値を下へ丸めた 2.5e-3。弾力が 0 をまたぐ財の相対のずれは、これより大きく出ることがある。世界の層の分布は測っていない。
    internal const double PeCornerTol = 2.5e-3;
    internal const int PeWin = 24;   // 往復を見る窓＝24 か月（2 年）
    internal const int PeBudLen = 13;   // [0]＝層の月数 [1]＝月初の予算の和 [2]＝持ち寄りの和 [3..7]＝比の区分ごとの数 [8..12]＝比の区分ごとの月初の予算の和
    internal const int PcL = 6;         // 清算の数え：行・売り手の居る行・品不足の行・手取りのある行・組・売れる量 0 の売り手だけの行

    sealed class PeReg
    {
        public double[] A = [], W = [], B0 = [], Bring = [], FoodEps = [];
        public bool[] FoodCorner = [];
        public float[] Ring = []; public int[] RingN = [];
        public readonly double[] Bud = new double[PeBudLen];
        public bool WarmMonthEnded; public int Gc, Np;   // WarmMonthEnded＝助走の月が終わった印（PeClose が立て・次の月の最初の PeMarket が前の月の W を捨てる）。助走は World.Tick を進めない＝Tick の替わりでは月を見分けられない
        public void Size(int gc, int np)
        {
            if (A.Length != gc * PeLen) { Gc = gc; A = new double[gc * PeLen]; W = new double[gc * 5]; Ring = new float[gc * PeWin]; RingN = new int[gc]; FoodEps = new double[np * gc]; FoodCorner = new bool[np]; }
            if (B0.Length != np) { Np = np; B0 = new double[np]; Bring = new double[np]; FoodEps = new double[np * gc]; FoodCorner = new bool[np]; }
        }
    }
    sealed class PeSink { public System.IO.StreamWriter? P, B; public bool WarmDone, PHeader, BHeader; }
    static readonly ConditionalWeakTable<Region, PeReg> PeRegs = new();
    static readonly ConditionalWeakTable<World, double[]> PeClears = new();
    static readonly ConditionalWeakTable<MultiNationSim, PeSink> PeSinks = new();

    // ───────── 設計の式（純関数・試験が手の数で突き合わせる） ─────────

    /// <summary>〈持ち寄りの和÷月初の予算〉の区分：≦0.5・≦1・≦1.5・≦2・それより上（境目は 1e-9 の幅で下の区分へ入れる＝ちょうど 1.0 倍は 2 番目）。</summary>
    internal static int PeRatioBucket(double ratio) => ratio <= 0.5 + 1e-9 ? 0 : ratio <= 1.0 + 1e-9 ? 1 : ratio <= 1.5 + 1e-9 ? 2 : ratio <= 2.0 + 1e-9 ? 3 : 4;
    /// <summary>需要の供給に対する倍の区分：≦1・≦2・≦10・10 超・供給 0（4）。需要が無ければ -1。</summary>
    internal static int PeSupplyBucket(double dem, double avail)
        => !(dem > 1e-12) ? -1 : !(avail > 1e-12) ? 4 : dem / avail <= 1.0 ? 0 : dem / avail <= 2.0 ? 1 : dem / avail <= 10.0 ? 2 : 3;
    /// <summary>家計の行の値段弾力（値段を 1% 上げた時の需要の減り÷1%）：予算に縛られた行は 1・ほかは財の弾力 elasEff（値段の冪が上の留めに当たる時は 0）。食の縛られない行は混ざりの式の微分（foodEps）。</summary>
    internal static double PeRowElas(bool bound, bool food, double foodEps, double elasEff, double selfFactor, double elasMax, bool residual)
        => bound ? 1.0 : food ? foodEps : (residual || selfFactor < elasMax) ? elasEff : 0.0;
    /// <summary>古い順の対数の値段の窓：幅（最大−最小）・向きの替わる回数（0 の動きは数えない）・下がった月が無いか。</summary>
    internal static (double Width, int Changes, bool NoDown) PeWindow(System.ReadOnlySpan<float> v)
    {
        float lo = v[0], hi = v[0]; int ch = 0, last = 0; bool noDown = true;
        for (int k = 1; k < v.Length; k++)
        {
            if (v[k] < lo) lo = v[k]; if (v[k] > hi) hi = v[k];
            double d = v[k] - v[k - 1];
            if (d < -1e-9) noDown = false;
            int s = d > 1e-9 ? 1 : d < -1e-9 ? -1 : 0;
            if (s != 0) { if (last != 0 && s != last) ch++; last = s; }
        }
        return (hi - lo, ch, noDown);
    }

    // ───────── 受け口 ─────────

    /// <summary>主食の頭（StapleTwoTierHead の層のループ・b の行の直後）：月初の予算 b を層ごとに控え、持ち寄りの和を 0 に戻す。</summary>
    internal static void PeHead(Region r, int popIdx, double b)
    {
        var a = PeRegs.GetValue(r, static _ => new PeReg()); a.Size(r.Markets.Length, r.Pops.Count);
        if ((uint)popIdx >= (uint)a.B0.Length) return;
        a.B0[popIdx] = b; a.Bring[popIdx] = 0;
    }

    /// <summary>主食の頭（混ざりの割合が出た後）：食の財ごとの値段弾力。列の意味＝〈手元 bf を止めた時の、その財の弾力〉の 1 つ。
    /// 縛られない層（量＝必要で費用＜手元）は混ざりの式（割合 s_j ∝ e_j exp(−(p_j−p_min)t)）の自己の微分 t·p_j·(1−s_j)。t は割合の 2 つの大きい財から ln(s/e) の差と値段の差で独りで作る（作れない層は NaN＝呼んだ行で〈t が作れない額〉に分ける）。
    /// 縛られた層（(2439) エンジンが予算で割合を解いた層 solved か、最も安い籠にも届かない層 below）で籠が 2 財以上・値段に差がある時は、bf を止めて割合を解き直した差分の式 ε_j＝p_j×[t(1−s_j)＋(p_j−P)s_j(1−t(p_j−P))÷V]（P＝Σs p・V＝Σs(p−P)²）。
    /// 最も安い 1 財だけを買う層（V＝0・量＜必要）は 1。値段が全て同じで量が必要どおり・月初の予算 B0 が bf より大きい層は縛られていない＝縛られない側の決まり（t は作れず NaN か 0）。
    /// 角（縛られて値段に差があり、次の 1 歩が t を動かす割合が PeCornerTol を超えた層）は FoodCorner に印を付ける（式の値 FoodEps は今のまま書く＝最も安い財は負になりうる）。PeRow が角の額を hhCornerVal へ分け、hhElasW へは入れない。
    /// solved と below はエンジンの分岐の印（StapleTwoTierHead）で、読むのはこの計器だけ。
    /// bf が床か翌月の残し分で決まる層では、値段が動くと bf も少し動く。その分はこの列に入らない（床の値を渡すには EconomyStep.cs が要る）。</summary>
    internal static void PeFood(Region r, int popIdx, int n, double[] q, int off, double[] e, double[] bp, Good[] order, double mNeed, double bf, bool solved, bool below)
    {
        var a = PeRegs.GetValue(r, static _ => new PeReg()); a.Size(r.Markets.Length, r.Pops.Count);
        if ((uint)popIdx >= (uint)a.Np) return;
        double sum = 0; for (int j = 0; j < n; j++) sum += q[off + j];
        // (2439) 縛られた層＝エンジンが予算で割合を解いた層（solved）か、最も安い籠にも届かない層（below）。印はエンジンの分岐そのものから受け取る（費用が手元に届いたかを丸めの幅で推し量らない＝解いた後の丸めで費用が手元より少し下でも縛られた側）。
        // 混ざりの単価は渡された割合 q と買い値 bp から作る（sum＞0 の時）。
        double unit = 0, pv = 0; if (sum > 0) { for (int j = 0; j < n; j++) unit += q[off + j] * bp[order[j].Id]; unit /= sum; pv = unit; }
        double vv = 0; if (sum > 0) for (int j = 0; j < n; j++) { double d = bp[order[j].Id] - pv; vv += q[off + j] / sum * d * d; }
        bool flat = !(vv > 1e-18 * pv * pv);   // 値段の差が無い（割り算の守り）
        bool bound = solved || below;
        if (bound && flat && !below && a.B0[popIdx] > bf * (1.0 + 1e-9)) bound = false;   // 値段が全て同じで手元が余る＝縛られていない（額は t が作れない側へ）
        int ja = -1, jb = -1;
        for (int j = 0; j < n; j++)
        {
            int id = order[j].Id; if (!(q[off + j] > 1e-12) || !(e[id] > 0)) continue;
            if (ja < 0 || q[off + j] > q[off + ja]) { jb = ja; ja = j; } else if (jb < 0 || q[off + j] > q[off + jb]) jb = j;
        }
        double t = double.NaN;
        if (ja >= 0 && jb >= 0)
        {
            int ia = order[ja].Id, ib = order[jb].Id; double dp = bp[ib] - bp[ia];
            if (System.Math.Abs(dp) > 1e-12) t = (DetMath.Log(q[off + ja] / sum / e[ia]) - DetMath.Log(q[off + jb] / sum / e[ib])) / dp;
        }
        a.FoodCorner[popIdx] = bound && !flat && mNeed > 0 && System.Math.Abs(pv - bf / mNeed) / vv / t > PeCornerTol;   // 角＝割合が解けた姿に届かない（t が作れない層は NaN＝角にしない）
        for (int j = 0; j < n; j++)
        {
            int id = order[j].Id; double s = sum > 0 ? q[off + j] / sum : 0, p = bp[id];
            double eps;
            if (bound)
                eps = flat ? 1.0 : double.IsNaN(t) ? double.NaN : p * (t * (1.0 - s) + (p - pv) * s * (1.0 - t * (p - pv)) / vv);
            else
                eps = double.IsNaN(t) ? (s > 0 && s < 1 ? double.NaN : 0.0) : t * p * (1.0 - s);
            a.FoodEps[popIdx * a.Gc + id] = eps;
        }
    }

    /// <summary>家計の行（消費のループで demand を出した直後・1 回目だけ）：行・縛られた行・額（需要×買い値）・弾力の重み・持ち寄りの和。</summary>
    internal static void PeRow(World w, Region r, Coefficients c, Good gd, int pIdx, double demand, double desired, double buyerPrice, bool food, bool residual)
    {
        if (!Tg.Pe || w.WarmupFrozen || !(desired > 0)) return;
        var a = PeRegs.GetValue(r, static _ => new PeReg()); a.Size(r.Markets.Length, r.Pops.Count);
        int g = gd.Id, o = g * PeLen; double val = demand * buyerPrice;
        if ((uint)pIdx < (uint)a.Bring.Length) a.Bring[pIdx] += val;
        bool bound = demand < desired - 1e-12;
        double elasEff = food ? 0.0 : gd.Elasticity, elasMax = g == Catalog.EducationId ? 1.0 : gd.Tier == GoodTier.Daily ? c.DemandElasticityMaxDaily : c.PriceFactorMax;   // (2258) 授業は必要（全員が通う量）を超えて買わない＝因子は 1 まで
        double self = food ? 1.0 : DetMath.Pow(gd.RefPrice / buyerPrice, elasEff);
        double fe = food && (uint)(pIdx * a.Gc + g) < (uint)a.FoodEps.Length ? a.FoodEps[pIdx * a.Gc + g] : 0.0;
        bool corner = food && !bound && (uint)pIdx < (uint)a.FoodCorner.Length && a.FoodCorner[pIdx];   // 角の層の行（予算に縛られた行は弾力 1 のまま）
        bool noT = food && !bound && !corner && double.IsNaN(fe);
        double eps = PeRowElas(bound, food, noT ? 0.0 : fe, elasEff, self, elasMax, residual);
        a.A[o + PeHhRows] += 1; if (bound) a.A[o + PeHhBound] += 1;
        a.A[o + PeHhVal] += val; if (corner) a.A[o + PeCorner] += val; else a.A[o + PeHhElasW] += val * eps; if (noT) a.A[o + PeFoodNoT] += val;
    }

    /// <summary>市場の 1 回目（m.LastDemand を書く直後・2 回目は呼ばれない／呼ばれても数えない）：家計の外の需要の額・需要の額の供給に対する倍の区分・往復と上がり続け。</summary>
    internal static void PeMarket(World w, Region r, int g, double price, double popDemand, double otherQty, double available, bool p2)
    {
        if (!Tg.Pe || p2) return;
        var a = PeRegs.GetValue(r, static _ => new PeReg()); a.Size(r.Markets.Length, r.Pops.Count);
        if ((uint)g >= (uint)r.Markets.Length) return;
        double dem = popDemand + otherQty, money = dem * price; int bk = PeSupplyBucket(dem, available);
        if (w.WarmupFrozen)
        {
            if (a.WarmMonthEnded) { System.Array.Clear(a.W); a.WarmMonthEnded = false; }
            if (bk >= 0) a.W[g * 5 + bk] += money;
            return;
        }
        int o = g * PeLen;
        if (bk >= 0) { a.A[o + PeBk + bk] += money; a.A[o + PeDemMoney] += money; if (otherQty > 0) a.A[o + PeOthVal] += otherQty * price; }
        a.Ring[g * PeWin + a.RingN[g] % PeWin] = (float)DetMath.Log(System.Math.Max(price, 1e-9)); a.RingN[g]++;
        if (bk < 0 || a.RingN[g] < PeWin) return;
        System.Span<float> v = stackalloc float[PeWin];
        for (int k = 0; k < PeWin; k++) v[k] = a.Ring[g * PeWin + (a.RingN[g] - PeWin + k) % PeWin];
        var (width, changes, noDown) = PeWindow(v);
        if (width > 1.0 && changes >= 2) a.A[o + PeOsc] += money;
        else if (width > 1.0 && noDown) a.A[o + PeRise] += money;
    }

    /// <summary>州の月の終わり（精算の後）：層ごとの〈持ち寄りの和÷月初の予算〉の区分（月初の予算が正の層だけ）。</summary>
    internal static void PeClose(World w, Region r)
    {
        if (!Tg.Pe || !PeRegs.TryGetValue(r, out var a)) return;
        if (w.WarmupFrozen) { a.WarmMonthEnded = true; return; }   // 助走の月の終わり＝次の月の最初の PeMarket が前の月の W を捨てる
        for (int i = 0; i < a.Np && i < r.Pops.Count; i++)
        {
            if (!(r.Pops[i].Size > 0) || !(a.B0[i] > 0)) continue;
            int k = PeRatioBucket(a.Bring[i] / a.B0[i]);
            a.Bud[0] += 1; a.Bud[1] += a.B0[i]; a.Bud[2] += a.Bring[i]; a.Bud[3 + k] += 1; a.Bud[8 + k] += a.B0[i];
        }
    }

    /// <summary>清算の行の出口（insOnC の中・PcRowExit の隣）：行・着値が値段以下の売り手が居た行・品不足の行・手取りのある行・組の数。売り手が居た＝取引か、売り手を見つけた後の出口（枠切れ・予算・量の小ささ）。</summary>
    internal static void PeRowExit(World buyer, int g, TsExit why, bool dealt, double shortage, long pairs)
    {
        if (!Tg.Pe || buyer.WarmupFrozen || (uint)g >= (uint)Catalog.Goods.Length) return;
        var a = PeClears.GetValue(buyer, static _ => new double[Catalog.Goods.Length * PcL]);
        int o = g * PcL; a[o] += 1;
        if (dealt || why == TsExit.CapMid || why == TsExit.Budget || why == TsExit.XPriceSmall || why == TsExit.XNeedSmall) a[o + 1] += 1;
        if (shortage > 0) a[o + 2] += 1;
        if (dealt) a[o + 3] += 1;
        a[o + 4] += pairs;
        if (why == TsExit.YZero) a[o + 5] += 1;   // 出口が YZero＝取引なし（取引があれば出口は Dealt）
    }

    /// <summary>試験の口：州の積算（財ごとに PeLen 本）と予算の欄。</summary>
    internal static (double[] A, double[] Bud, double[] W)? PeRegPeek(Region r) => PeRegs.TryGetValue(r, out var a) ? (a.A, a.Bud, a.W) : null;
    internal static double[]? PeFoodEpsPeek(Region r) => PeRegs.TryGetValue(r, out var a) ? a.FoodEps : null;
    internal static double[]? PeClearPeek(World w) => PeClears.TryGetValue(w, out var a) ? a : null;

    // ───────── 書く ─────────

    internal static void PeTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Pe) return;
        bool yearEnd = q % Calendar.QuartersPerYear == Calendar.QuartersPerYear - 1;
        if (!yearEnd || sim.Nations.Count == 0) return;
        int year = sim.Nations[0].World.Year;
        var sk = PeSinks.GetValue(sim, static _ => new PeSink());
        string I(long x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        bool write = PcYear(year);
        var sum = new double[Catalog.Goods.Length * PeLen]; var warm = new double[Catalog.Goods.Length * 5];
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nation = NameOf(w);
            System.Array.Clear(sum); System.Array.Clear(warm); var bud = new double[PeBudLen];
            foreach (var r in w.Regions)
            {
                if (!PeRegs.TryGetValue(r, out var a)) continue;
                for (int k = 0; k < a.A.Length && k < sum.Length; k++) sum[k] += a.A[k];
                for (int k = 0; k < a.W.Length && k < warm.Length; k++) warm[k] += a.W[k];
                for (int k = 0; k < PeBudLen; k++) bud[k] += a.Bud[k];
                System.Array.Clear(a.A); System.Array.Clear(a.Bud); if (!sk.WarmDone) System.Array.Clear(a.W);
            }
            PeClears.TryGetValue(w, out var cl);
            if (write)
            {
                sk.P ??= Open("priceelas", seed);
                if (!sk.PHeader) { sk.P.WriteLine(PeHeaderText); sk.PHeader = true; }
                for (int g = 0; g < Catalog.Goods.Length; g++)
                {
                    int o = g * PeLen, c = g * PcL; bool any = false;
                    for (int k = 0; k < PeLen; k++) if (sum[o + k] != 0) { any = true; break; }
                    if (!any && cl is not null) for (int k = 0; k < PcL; k++) if (cl[c + k] != 0) { any = true; break; }
                    if (!any) continue;
                    sk.P.WriteLine(string.Join('\t', I(year), nation, Catalog.Goods[g].Name,
                        F(sum[o + PeHhRows]), F(sum[o + PeHhBound]), F(sum[o + PeHhVal]), F(sum[o + PeHhElasW]), F(sum[o + PeFoodNoT]), F(sum[o + PeOthVal]), F(sum[o + PeDemMoney]),
                        F(sum[o + PeBk]), F(sum[o + PeBk + 1]), F(sum[o + PeBk + 2]), F(sum[o + PeBk + 3]), F(sum[o + PeBk + 4]), F(sum[o + PeOsc]), F(sum[o + PeRise]),
                        F(cl?[c] ?? 0), F(cl?[c + 1] ?? 0), F(cl?[c + 2] ?? 0), F(cl?[c + 3] ?? 0), F(cl?[c + 4] ?? 0), F(cl?[c + 5] ?? 0), F(sum[o + PeCorner])));
                }
                sk.B ??= Open("pebudget", seed);
                if (!sk.BHeader) { sk.B.WriteLine(PebHeaderText); sk.BHeader = true; }
                sk.B.WriteLine(string.Join('\t', I(year), nation, F(bud[0]), F(bud[1]), F(bud[2]), F(bud[3]), F(bud[4]), F(bud[5]), F(bud[6]), F(bud[7]), F(bud[8]), F(bud[9]), F(bud[10]), F(bud[11]), F(bud[12])));
            }
            if (!sk.WarmDone)   // 助走の終わりの 1 月（最初の年末の折りに 1 回だけ）
            {
                sk.P ??= Open("priceelas", seed);
                if (!sk.PHeader) { sk.P.WriteLine(PeHeaderText); sk.PHeader = true; }
                for (int g = 0; g < Catalog.Goods.Length; g++)
                {
                    int o = g * 5; double t = 0; for (int k = 0; k < 5; k++) t += warm[o + k];
                    if (t == 0) continue;
                    sk.P.WriteLine(string.Join('\t', "warm", nation, Catalog.Goods[g].Name, "0", "0", "0", "0", "0", "0", F(t), F(warm[o]), F(warm[o + 1]), F(warm[o + 2]), F(warm[o + 3]), F(warm[o + 4]), "0", "0", "0", "0", "0", "0", "0", "0", "0"));
                }
            }
            if (cl is not null) System.Array.Clear(cl);
        }
        sk.WarmDone = true;
    }

    internal static void PeShut(MultiNationSim sim)
    {
        if (PeSinks.TryGetValue(sim, out var sk)) { sk.P?.Dispose(); sk.P = null; sk.B?.Dispose(); sk.B = null; }
    }
}
