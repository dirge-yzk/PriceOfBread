namespace PriceOfBread.SimCore;

/// <summary>計器（読むだけ）：国の苦しさ。月初に読む国営の差し引き・先に決まる払い・引いた後の残り（符号つき）・福祉の要る請求と、月ごとの印（国庫が歳入 1 か月分より少ない月・福祉が歳入の 1% 未満の月とその続き）を fiscal_s に出す（通貨の記憶の 4 列の前）。
/// 数はここで自分で数える（エンジンの同じ役の関数を呼ばない）＝線の無い枝でも同じ列が出る。枝 arms12〈AI の推奨・確認待ち〉。</summary>
public static partial class Instruments
{
    /// <summary>国営の差し引き＝Σ 国の取り分×（先月の売り上げ−費用）。国の取り分＝国が建てた席の割合＋残りの席の王の土地の割合。</summary>
    static double TightNetOf(Region r)
    {
        double net = 0;
        foreach (var p in r.Producers)
        {
            double f = p.BuiltScale > 1e-9 ? Math.Min(1.0, p.BuiltScale / Math.Max(p.Scale, 1e-9)) : 0.0;
            if (p.LandShares is { Length: 5 } ls) f += (1.0 - f) * ls[4];
            net += f * (p.LastRevenue - p.LastCost);
        }
        return net;
    }

    /// <summary>国営の差し引きの台帳を、月初から翌月初まで（州の外への売り上げの清算まで済んだ境）で切った額＝作り手の帳から読む差し引きと同じ月の範囲。</summary>
    static void TightLedger(World w, WState st) { double v = w.TreasuryLedger[(int)TreasuryCat.StateFactory]; st.TightLed = v - st.TightLed0; st.TightLed0 = v; }

    /// <summary>軍の器のうち、戦時の借入の枠から来る額（戦時段の割合×借入 1 件の額・借りられない月は 0）。月初の請求の位置で読む。</summary>
    static double TightWarOf(World w) => Fiscal.BorrowGateOpen(w, w.Coef) ? Military.WarStageShare(w, w.MilitarySpending.Value) * Fiscal.BorrowTicket(w.NominalGdpPerMonth.Value, w.Coef) : 0;

    static bool WelfareLaw(World w) => w.SocialSecurity > 1e-9;
    static bool WelfareLow(World w) => WelfareLaw(w) && w.LastWelfareCostPerMonth < 0.01 * w.LastRevenuePerMonth;

    /// <summary>月の決算の終わり：福祉が歳入の 1% 未満の月の続きを数える（法が無い月で切る）。</summary>
    static void TightMonth(World w, WState st) => st.WelLowRun = WelfareLow(w) ? st.WelLowRun + 1 : 0;

    static void TightCols(World w, WState st, Action<string, double> C)
    {
        double due = st.Claim[(int)Item.SoldierPay] + st.Claim[(int)Item.LastEducation] + st.Claim[(int)Item.LastWelfare] + st.Claim[(int)Item.LastSubsidy] + st.Claim[(int)Item.ColonialUpkeep]
            + st.TightTribute / Calendar.MonthsPerQuarter - st.TightNet, rev = w.LastRevenuePerMonth.Value;
        // 線が残りから引く額＝先払いのうち、国庫の余りから月に使える額（月初の行政の予算が読んだ使える歳入−先月の歳入）で足りない分。兵の給与は、戦時の借入の枠で払える分を除く。
        double pay = st.Claim[(int)Item.SoldierPay], cut = Math.Max(0, due - Math.Min(st.TightWar, pay) - (st.BudSpendable - st.BudLastRev));
        double room = rev - w.LastInterestPerMonth.Value - w.LastAdminClaimPerMonth.Value - Math.Max(0, w.LastMilitaryClaimPerMonth.Value);   // 今の残り（符号つき）
        C("stateNetAtClaimPerMonth", st.TightNet); C("committedNetAtClaimPerMonth", due); C("committedCutPerMonth", cut); C("remainderAfterCommittedPerMonth", room - cut); C("fiscalCapacityPerMonth", w.FiscalCapacityPerMonth.Value);
        C("treasuryBelowMonthFlag", w.Treasury.Value < rev ? 1 : 0); C("welfareLawFlag", WelfareLaw(w) ? 1 : 0); C("welfareRequestPerMonth", w.LastWelfareCostPerMonth.Value);
        C("welfareBelow1PctFlag", WelfareLow(w) ? 1 : 0); C("welfareBelow1PctRunMonths", st.WelLowRun); C("stateFactoryLedgerAtClaimPerMonth", st.TightLed);
    }
}
