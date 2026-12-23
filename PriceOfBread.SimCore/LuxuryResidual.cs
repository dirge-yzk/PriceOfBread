namespace PriceOfBread.SimCore;

/// <summary>下見の腕 arms6/lux（採る形ではない）：贅沢と家事奉仕を、先月の稼ぎの残りから配る形（設計 root1223_luxdemand.md 版 5 §3）。
/// X＝max(0, E−T−H−B−C−D)・λ＝X÷Σw・財 i の欲しい量＝λ×必要ᵢ×(参照÷買い値)^弾力ᵢ。お金の単位は自国の通貨・月。</summary>
public static class LuxuryResidual
{
    /// <summary>切る前の値（負になりうる）。d＝今の借り（月の頭の Pop.Debt＝これから返す荷の代金と、返し残し）。</summary>
    public static double Before(double e, double t, double h, double b, double c, double d) => e - t - h - b - c - d;

    /// <summary>割り当て X＝残りが無ければ買わない（否定形＝NaN は 0）。</summary>
    public static double Allot(double before) => before > 0 ? before : 0.0;

    public static double Lambda(double x, double w) => w > 0 ? x / w : 0.0;

    /// <summary>贅沢の財（役務を除く）と家事奉仕。</summary>
    internal static bool IsResidualGood(Good g, bool isService) => (g.Tier == GoodTier.Luxury && !isService) || g.Id == Catalog.DomesticServiceId;
}
