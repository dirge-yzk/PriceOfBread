namespace PriceOfBread.SimCore;

// (2143) c324sw 計器 slotw_s：席の配りの重み（FactoryEquipment.SlotWeight）の旧の規則と新の規則を、同じ月・同じ盤面で並べて数える。
// 旧＝儲け×前の月の比×埋まり（比を読み手がもう 1 回掛ける）・新＝席が正なら儲け×埋まり、席 0 なら儲け×前の月の比（比を 1 回だけ読む）。
// 世界は変えない（値を書かない・乱数を引かない）。重みと埋まりはエンジンの関数を呼ばずに計器が自分で組む（候補の選びも計器の側＝置き済みの州・Eligible・門が開いた・倒産していない）。
// 断面は四半期の末（NgYear の年だけ）。この時刻の LastInputFill はその月の比（配りの時刻では前の月の比）＝両方の規則を同じ断面で数える読み。
public static partial class Instruments
{
    internal const string SlotwHeaderText = "year\tquarter\tnation\tregion\tnCand\tnPos\tnZero\twOld\twNew\tlowOld\tlowNew\tzeroOld\tzeroNew\tdis";

    /// <summary>計器の側の埋まり：席が正なら min(1, 産出×比÷能力)（能力 0 は 0・負と NaN は 1）、席 0 と NaN の席は 1。</summary>
    static double SlotwFill(Producer s)
    {
        double sc = s.Scale;
        if (!(sc > 0)) return 1.0;
        double cap = s.Capacity;
        double u = cap > 0 ? s.Output * s.LastInputFill / cap : 0.0;
        double h = sc * (u < 1.0 ? u : 1.0);
        if (!(h > 0)) h = 0.0;
        double o = h / sc;
        return o >= 0 ? o : 1.0;
    }

    /// <summary>1 州の値（並び：nCand nPos nZero wOld wNew lowOld lowNew zeroOld zeroNew dis）。候補が無い州は null。
    /// low＝前の月の比が 0.999 未満の工場の分けの和・zero＝席 0 の工場の分けの和・dis＝旧と新の分けの差の L1 の半分。重みの和が 0 の側は等分。</summary>
    internal static double[]? SlotwCells(Region r)
    {
        if (!r.SlotsPlaced) return null;
        var cand = new List<Producer>();
        foreach (var p in r.Producers)
            if (FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt) cand.Add(p);
        int n = cand.Count;
        if (n == 0) return null;
        var wo = new double[n]; var wn = new double[n];
        double so = 0, sn = 0; int nPos = 0;
        for (int i = 0; i < n; i++)
        {
            var p = cand[i];
            double m = p.SmoothedMargin, f = p.LastInputFill, fill = SlotwFill(p);
            bool pos = p.Scale > 0;
            if (pos) nPos++;
            double o = m > 0 && f > 0 ? m * f : 0.0;
            o *= fill;
            double g = pos ? fill : f;
            double x = m > 0 && g > 0 ? m * g : 0.0;
            wo[i] = o; wn[i] = x; so += o; sn += x;
        }
        double lowO = 0, lowN = 0, zeroO = 0, zeroN = 0, dis = 0;
        for (int i = 0; i < n; i++)
        {
            double a = so > 1e-12 ? wo[i] / so : 1.0 / n, b = sn > 1e-12 ? wn[i] / sn : 1.0 / n;
            if (cand[i].LastInputFill < 0.999) { lowO += a; lowN += b; }
            if (!(cand[i].Scale > 0)) { zeroO += a; zeroN += b; }
            dis += Math.Abs(a - b);
        }
        return [n, nPos, n - nPos, so, sn, lowO, lowN, zeroO, zeroN, 0.5 * dis];
    }

    static void SlotwFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("slotw_s")) return;
        if (!NgYear(w.Year)) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string nation = NameOf(w);
        foreach (var r in w.Regions)
        {
            var v = SlotwCells(r);
            if (v is null) continue;
            sk.Slotw ??= Open("slotw", seed);
            if (!sk.SlotwHeader) { sk.Slotw.WriteLine(SlotwHeaderText); sk.SlotwHeader = true; }
            var cells = new List<string> { I(w.Year), I(q), nation, r.Name, I((int)v[0]), I((int)v[1]), I((int)v[2]) };
            for (int k = 3; k < v.Length; k++) cells.Add(FR(v[k]));
            sk.Slotw.WriteLine(string.Join('\t', cells));
        }
    }
}
