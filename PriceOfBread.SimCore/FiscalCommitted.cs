namespace PriceOfBread.SimCore;

/// <summary>福祉より先に決まる払いのうち、福祉・年金・上下水道・港・選挙の費用が読む残り（<see cref="World.FiscalCapacityPerMonth"/>＝歳入から利払い・行政・軍の装備を引いた額）から引く分。
/// 満額で先に払うと決まっているお金を、福祉へも約束しない（AI もプレイヤーも同じ）。先に決まる払いには歳入の外のお金を先に充てる：国庫の余りから月に使える額（軍と行政の予算が読む <see cref="World.SpendableRevenue"/> の上乗せ）と、兵の給与には戦時の借入の枠。
/// ＝国庫に余りの在る国の福祉は変わらず、余りの無い国だけ、足りない分が福祉の残りから減る。歳入の外のお金は先に決まる払いにだけ充て、福祉を増やす元には数えない。国営の工事は選んで建てる物なので引かない（順＝決まっている払い→法の福祉→選ぶ工事）。
/// 引いた残りが無い月に福祉の請求が 0 へ向かっても、法と法の約した額は残り、残りが戻れば請求もならしの速さで戻る。毎月導く＝状態を持たない。枝 arms12/tight〈AI の推奨・確認待ち〉。</summary>
internal static class FiscalCommitted
{
    /// <summary>国営の差し引き（先月）＝Σ 全部の作り手の 国の取り分×（売り上げ−費用）。州の外へ売った代金と王領の地代も作り手の帳に載っている。席の一覧 Region.StateSites は席を持たない王領を落とすので使わない。</summary>
    internal static double StateNet(World w)
    {
        double net = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                double profit = p.LastRevenue - p.LastCost;
                if (profit != 0) net += World.StateProfitShare(p) * profit;
            }
        return net;
    }

    /// <summary>兵の給与・植民地の維持・貢納（月割り）・教育・健康保険・補助の和から、国営の差し引きと <paramref name="hoard"/>（国庫の余りから月に使える額）を引いた額。国営の利も先に決まる払いに充てる（足りる月は 0＝超えた分を福祉へは足さない）。
    /// 教育・保険・補助は月初の請求と同じ〈先月の払い÷先月の支払い率〉（<paramref name="regrow"/>＝その逆数）。</summary>
    internal static double BeforeWelfare(World w, double regrow, double hoard)
    {
        double pay = w.LastSoldierPayPerMonth.Value, war = Military.WarBorrowRoom(w, w.Coef, w.MilitarySpending.Value);   // 兵の給与は器の内＝戦時の借入の枠で払える分は歳入から出ない
        double due = pay - Math.Min(pay, war) + w.LastColonialUpkeepPerMonth.Value + Calendar.PerQuarterToPerMonth(w.LastTributeOutPerQuarter) - StateNet(w) - hoard;
        foreach (var r in w.Regions)
            due += regrow * (Math.Max(0, r.StateSpent[(int)TreasuryCat.Education]) + Math.Max(0, r.StateSpent[(int)TreasuryCat.Welfare]) + Math.Max(0, r.StateSpent[(int)TreasuryCat.Subsidy]));
        return due > 0 ? due : 0;
    }
}
