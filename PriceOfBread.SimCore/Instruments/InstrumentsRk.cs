namespace PriceOfBread.SimCore;

// (1235) c125rk 計器（支配の力の段 E・P・F・G の前の恒等の線）：0a 外国の請求の列・鉄道の取り分の基底。
// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（置き場は計器の ConditionalWeakTable）。計器が切れている間（!On）は何も計算しない。
public static partial class Instruments
{
    // ---- 0a：国の表 nation_s の末尾に足す 5 列（displayName の後ろ） ----
    internal const string NationRkHeaderText = "foreignDebt\tforeignCapitalIn\tforeignBondClaims\tcapitalAbroad\te_n";

    /// <summary>外国の請求の比 e_n＝F÷(F＋年間の名目 GDP)・F＝外国人が持つ請求（公債の外国の分＋この国にある外資）。0〜1 の比で、F が正でない・非有限・GDP が負なら 0（否定形）。
    /// 分母の物差しは AI の案（確証なし）＝段 P の e の定義は 0a の実測の後に確かめる。</summary>
    internal static double ForeignClaimShare(double foreignDebt, double foreignCapitalIn, double nominalGdpPerYear)
    {
        double f = foreignDebt + foreignCapitalIn;
        if (!(f > 0) || !double.IsFinite(f) || !(nominalGdpPerYear >= 0) || !double.IsFinite(nominalGdpPerYear)) return 0.0;
        return f / (f + nominalGdpPerYear);
    }

    /// <summary>nation_s の行の末尾へ足す 5 列（見出しは <see cref="NationRkHeaderText"/>）。読むだけ。</summary>
    static void NationRkCols(World w, List<string> cols)
    {
        if (!Tg.Rk) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        double fd = w.ForeignDebt.Value, fci = w.ForeignCapitalIn.Value;
        cols.Add(F(fd)); cols.Add(F(fci)); cols.Add(F(w.ForeignBondClaims.Value)); cols.Add(F(w.CapitalAbroad.Value));
        cols.Add(F(ForeignClaimShare(fd, fci, Calendar.PerMonthToPerYear(w.NominalGdpPerMonth).Value)));
    }

    /// <summary>鉄道の need の州の取り分の基底（清算と同じ Transport.RailNeedShare に渡す）。旗 1 は州の産出の控え（Region.GdpOutputMemo）の和＝GdpPerMonth を読まない（計算量の台帳を増やさない）。</summary>
    static (double Even, double TotalPot) RailBasisNoScan(World w, Coefficients c)
    {
        if (!(c.RailNeedByOutput > 0)) return Transport.RailNeedBasis(w, c);
        double tot = 0; foreach (var r in w.Regions) tot += r.GdpOutputMemo;
        return (w.Regions.Count > 0 ? 1.0 / w.Regions.Count : 1.0, tot);
    }
}
