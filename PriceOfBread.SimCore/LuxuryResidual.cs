namespace PriceOfBread.SimCore;

/// <summary>(2242) c347lx 贅沢の財（役務を除く）と家事奉仕を、先月の手取りから税・港・船（代金と乗組）・必需・建設の払いを引いた残りで買う（全ての層に同じ式・お金の単位は自国の通貨・月）。
/// X＝max(0, E−T−H−S−B−C)（E＝荷の代金を返した後の手取り）・λ＝X÷Σw・財 i の欲しい量＝λ×必要ᵢ×(参照÷買い値)^弾力ᵢ＝欲しい額の和が X。</summary>
public static class LuxuryResidual
{
    /// <summary>切る前の値（負になりうる）。</summary>
    public static double Before(double earned, double tax, double port, double ship, double needPaid, double construction) => earned - tax - port - ship - needPaid - construction;

    /// <summary>割り当て X＝残りが無ければ買わない（お金は借りない＝買う量は負にならない・否定形＝NaN は 0）。</summary>
    public static double Allot(double before) => before > 0 ? before : 0.0;

    /// <summary>λ＝割り当て÷λ＝1 で買った時の費用（贅沢の財が無い州は 0）。</summary>
    public static double Lambda(double allot, double unitCost) => unitCost > 0 ? allot / unitCost : 0.0;

    /// <summary>残りで買う財＝贅沢の財（役務を除く）と家事奉仕。</summary>
    internal static bool IsResidualGood(Good g, bool isService) => (g.Tier == GoodTier.Luxury && !isService) || g.Id == Catalog.DomesticServiceId;
}
