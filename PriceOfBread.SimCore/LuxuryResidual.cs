namespace PriceOfBread.SimCore;

/// <summary>下見の腕 arms4/lux（採る形ではない）：贅沢と家事奉仕を、先月の稼ぎの残りから配る形（版 3・設計 root1223_luxdemand.md §2）。
/// X＝max(0, E−T−H−M−B−C＋U)・λ＝X÷Σw・財 i の欲しい量＝λ×必要ᵢ×(参照÷買い値)^弾力ᵢ。お金の単位は自国の通貨・月。</summary>
public static class LuxuryResidual
{
    /// <summary>腕 luxnou と bothnou だけ偽（使い残し U を足さない。ほかの項は同じ）。</summary>
    public static readonly bool AddUnfilled = false;

    /// <summary>1 つの層の、贅沢の財を足し込む器。w＝λ＝1 の時の費用（今月の買い値）・wPrev＝同じ物を先月の買い値で。r＝先月の届いた割合。W のほかは全て先月の買い値で数える。</summary>
    public struct Basket
    {
        /// <summary>Σ(r>0) 先月買った額÷r（先月の注文）・Σ(r>0) 買った額×(1−r)÷r・Σ(r>0) wPrev・Σ(r＝0 で先月の注文があった財) wPrev・Σ w。</summary>
        public double Ordered, Short, WSeen, WZero, W;
        public void Add(double boughtMoney, double r, double w, double wPrev, bool orderedLastMonth)
        {
            W += w;
            if (r > 0) { Ordered += boughtMoney / r; Short += boughtMoney * (1.0 - r) / r; WSeen += wPrev; }
            else if (orderedLastMonth) WZero += wPrev;
        }
        /// <summary>まったく届かなかった財（r＝0）の分＝先月と同じ λ で注文したと見た額。届いた財が 1 つも無ければ 0。</summary>
        public readonly double UnfilledZero => WSeen > 0 ? Ordered / WSeen * WZero : 0.0;
        public readonly double Unfilled => Short + UnfilledZero;
    }

    /// <summary>切る前の値（負になりうる）。</summary>
    public static double Before(double e, double t, double h, double m, double b, double c, double u) => e - t - h - m - b - c + u;

    /// <summary>割り当て X＝残りが無ければ買わない（否定形＝NaN は 0）。</summary>
    public static double Allot(double before) => before > 0 ? before : 0.0;

    public static double Lambda(double x, double w) => w > 0 ? x / w : 0.0;

    /// <summary>贅沢の財（役務を除く）と家事奉仕。</summary>
    internal static bool IsResidualGood(Good g, bool isService) => (g.Tier == GoodTier.Luxury && !isService) || g.Id == Catalog.DomesticServiceId;
}
