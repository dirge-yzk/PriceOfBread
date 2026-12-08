namespace PriceOfBread.SimCore;

// (1712) c210os 開幕の在庫と銀行の貸しの解きを、同じ盤面で旧（解く前の値）と新（計器が自分の式で解いた値）の両方で数える表 osolve_s（国ごとに 1 行・起動に 1 回）。
// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない（解く前の値は計器の WState に置く）。
// 計器はエンジンの関数（MarketFlow.TargetStockOf・Credit.TargetLoans・Credit.GoldOf）を呼ばず、同じ式を自分で書く（在庫＝需要×覆う月数・貸し＝min(準備×(乗数−1), 投資家の年の所得×年数)×信頼×意欲）。
// 計器の貸しの式は金準備の縛りと最後の貸し手を含めない＝その 2 つが効く国は旗の列（goldCoverActiveFlag・crisisFlag）で分かる。
// 旗 0 でも同じ盤面で前後を数える（after＝before）＝旗 1 の after と pred の差が解きの残差。
public static partial class Instruments
{
    internal const string OsolveHeaderText = "nation\tsolvedFlag\tregionsCount\tcolonialRegionsCount\tmarketsCount\tzeroTargetMarketsCount\t"
        + "goodsStockValueBeforeStock\tgoodsStockValuePredStock\tgoodsStockValueAfterStock\tmilitaryStockValueBeforeStock\tmilitaryStockValuePredStock\tmilitaryStockValueAfterStock\t"
        + "stockResidualMaxQty\tloansBeforeStock\tloansPredStock\tloansAfterStock\treserveCapPredStock\trepayablePredStock\tgoldPredStock\t"
        + "investorSavingsBeforeStock\tinvestorSavingsAfterStock\tnominalGdpPerYear\tinvestorIncomeZeroFlag\tgoldNonPositiveFlag\tgoldCoverActiveFlag\tcrisisFlag"
        + "\tshipSolvedFlag\tshipCapacityBeforeStock\tshipTargetPredStock\tshipCapacityPredStock\tshipCapacityAfterStock\tshipInvestorRegionsCount\trailBuyGateFlag\trailTrackBeforeStock\tshipSteamBeforeShare"
        + "\tshipGoodsStockAfterQty\tshipGoodsLastDemandQty\tshipKeepDemandPredQty"   // (1716) c212ts 海運の解きの 9 列＋船の財の在庫と保ちの需要の 3 列（追記 2）
        + "\tteSolvedFlag\tteCapacityBeforeStock\tteTargetPredStock\tteCapacityPredStock\tteCapacityAfterStock\tteInvestorRegionsCount"
        + "\tteShipStockInvBeforeQty\tteShipStockInvAfterQty\tteKeepWantPredQty\tteShipDemandBeforeQty";   // (1725) c215te 助走の終わりの解きの 10 列（呼ばれなかった行は nan）

    /// <summary>(1716) c212ts 計器が自分で書く海運の目標と不動点（Transport の関数を呼ばない）：目標＝人口×係数×(1＋脅威の重み×脅威比)×(1＋混雑の重み×州の (1−律速) の平均)・
    /// 不動点＝r×目標÷(1−(1−r)(1−d))（投資家の居る州が無ければ r＝0）。戻り値＝(目標, 不動点, 投資家の居る州の数)。</summary>
    static (double tgt, double pred, int inv) OsShipPred(World w, Coefficients c)
    {
        double tgt = w.TotalPopulation * c.TransportTargetPerPop;
        if (c.ThreatRailTargetWeight > 0 && w.SecurityThreatOwnMass > 1e-9)
        {
            double ratio = w.SecurityThreat / w.SecurityThreatOwnMass;
            if (ratio > 0 && double.IsFinite(ratio)) tgt *= 1.0 + c.ThreatRailTargetWeight * ratio;
        }
        int inv = 0; double cong = 0;
        foreach (var r in w.Regions) { if (r.InvestorPopIndex >= 0) inv++; cong += 1.0 - r.LastTradeThrottle; }
        if (c.TransportCongestionWeight > 0 && w.Regions.Count > 0) tgt *= 1.0 + c.TransportCongestionWeight * (cong / w.Regions.Count);
        double rr = inv > 0 ? c.TransportBuildRate : 0.0;
        double den = 1.0 - (1.0 - rr) * (1.0 - c.TransportDecay);
        return (tgt, den > 0 ? rr * tgt / den : double.NaN, inv);
    }

    static (double all, double mil) OsStockValue(World w)
    {
        var c = w.Coef; double all = 0, mil = 0;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length; g++)
            {
                var m = r.Markets[g]; double v = m.Price * m.Stock;
                all += v; if (System.Array.IndexOf(c.MilitaryGoods, g) >= 0) mil += v;
            }
        return (all, mil);
    }

    static double OsInvestorSavings(World w)
    {
        var home = w.Region;
        if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count) return home.Pops[home.InvestorPopIndex].Savings.Value;
        double s = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) s += p.Savings.Value; return s;
    }

    /// <summary>解きの前（Simulation.SolveOpeningStockCredit の頭）：解く前の値と、計器が自分の式で解いた値を数えて WState に置く。</summary>
    internal static void OsolveBefore(World w)
    {
        if (!Tg.Osolve) return;   // 書く表が選ばれていなければ飛ぶ
        var c = w.Coef; var bank = w.Bank;
        int regions = 0, colonial = 0, markets = 0, zero = 0;
        double predAll = 0, predMil = 0;
        foreach (var r in w.Regions)
        {
            regions++; if (r.Tier == RegionTier.Colonial) colonial++;
            for (int g = 0; g < r.Markets.Length; g++)
            {
                var m = r.Markets[g]; markets++;
                double t = c.TargetStockBuffer * m.LastDemand;
                if (!(t > 0)) zero++;
                double v = m.Price * t; predAll += v; if (System.Array.IndexOf(c.MilitaryGoods, g) >= 0) predMil += v;
            }
        }
        var (bAll, bMil) = OsStockValue(w);
        double loans = bank is null ? double.NaN : bank.Loans.Value;
        double gold = double.NaN, reserve = double.NaN, repay = double.NaN, predLoans = double.NaN;
        bool incZero = false, goldNonPos = false, gcActive = false, crisis = false;
        if (bank is not null)
        {
            double hoard = c.CurrencyHoldingRatio.Value * (1.0 + c.HoardPanicWeight * (1.0 - bank.Confidence));
            if (!double.IsFinite(hoard)) hoard = c.CurrencyHoldingRatio.Value; else if (hoard < 0) hoard = 0;
            gold = System.Math.Max(0, w.BaseMoney.Value) * (1.0 - hoard);
            goldNonPos = !(gold > 0);
            reserve = gold * (c.CreditMultiplier - 1);
            var home = w.Region;
            repay = double.PositiveInfinity;
            if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
            {
                double inc = System.Math.Max(0, home.Pops[home.InvestorPopIndex].LastEarnedPerMonth.Value);
                incZero = !(inc > 0);
                repay = 12.0 * inc * c.CreditRepayableYears;
            }
            double appetite = System.Math.Clamp(1.0 - c.InterestRateEffect * w.InterestRate, 0, 1);
            predLoans = System.Math.Min(reserve, repay) * bank.Confidence * appetite;
            gcActive = c.GoldCoverCreditRestraint > 0 && w.OnGoldStandard && w.GoldStandardLaw;
            crisis = bank.Heat > c.LolrHeatTrigger;
        }
        var (shipTgt, shipPred, shipInv) = OsShipPred(w, c);
        double track = 0; foreach (var r in w.Regions) track += r.RailTrack;
        var st = S(w);
        st.OsBefore = [regions, colonial, markets, zero, bAll, predAll, bMil, predMil, loans, predLoans, reserve, repay, gold, OsInvestorSavings(w),
            12.0 * w.NominalGdpPerMonth.Value, incZero ? 1 : 0, goldNonPos ? 1 : 0, gcActive ? 1 : 0, crisis ? 1 : 0,
            w.ShipCapacity, shipTgt, shipPred, shipInv, Discovery.RailTransport(w.WorldDiscovered ?? w.Discovered) ? 1 : 0, track, w.ShipSteamShare.Value];   // (1716) [19]〜[25]
    }

    /// <summary>解きの後（Simulation.SolveOpeningStockCredit の末）：実際に移った量（市場の在庫・銀行の貸し・投資家の貯蓄）を読んで行を作る。</summary>
    internal static void OsolveAfter(World w)
    {
        if (!Tg.Osolve) return;
        var st = S(w);
        if (st.OsBefore is not { } b) return;
        st.OsBefore = null;
        var c = w.Coef;
        double resid = 0;
        foreach (var r in w.Regions) foreach (var m in r.Markets) resid = System.Math.Max(resid, System.Math.Abs(m.Stock - c.TargetStockBuffer * m.LastDemand));
        var (aAll, aMil) = OsStockValue(w);
        double loansAfter = w.Bank is null ? double.NaN : w.Bank.Loans.Value;
        // (1716) 追記 2：船の財（帆船・汽船）の在庫の解きの後の在庫と、在庫の解きが読んだ前の月の需要（国の全ての州の和）・解いた容量の保ちの買い（減耗×不動点÷1 単位の容量）
        double shipStock = 0, shipDemand = 0;
        foreach (var r in w.Regions)
            foreach (int gi in c.ShipGoodIds)
                if (gi >= 0 && gi < r.Markets.Length) { shipStock += r.Markets[gi].Stock; shipDemand += r.Markets[gi].LastDemand; }
        double keepPred = c.TransportDecay * b[21] / c.TransportCapPerUnit;
        string I(double v) => ((long)v).ToString(System.Globalization.CultureInfo.InvariantCulture);
        st.OsRow = string.Join('\t', NameOf(w), I(c.OpeningStockCreditSolved > 0 ? 1 : 0), I(b[0]), I(b[1]), I(b[2]), I(b[3]),
            F(b[4]), F(b[5]), F(aAll), F(b[6]), F(b[7]), F(aMil),
            F(resid), F(b[8]), F(b[9]), F(loansAfter), F(b[10]), F(b[11]), F(b[12]),
            F(b[13]), F(OsInvestorSavings(w)), F(b[14]), I(b[15]), I(b[16]), I(b[17]), I(b[18]),
            I(c.OpeningTransportSolved > 0 ? 1 : 0), F(b[19]), F(b[20]), F(b[21]), F(w.ShipCapacity), I(b[22]), I(b[23]), F(b[24]), F(b[25]),
            F(shipStock), F(shipDemand), F(keepPred));   // (1716) 海運の解きの 9 列（After＝実際に置かれた値）
    }

    /// <summary>(1725) c215te 助走の終わりの解きの前（Simulation.SolveOpeningTransport の頭）：解く前の容量・計器の自前の目標と不動点（OsShipPred）・
    /// 投資家の居る州の船の財の在庫の和・保ちの買い（減耗×計器の不動点÷1 単位の容量＝計器の式）・全ての州の船の財の需要の和を WState に置く。旗 0 でも数える。</summary>
    internal static void TeBefore(World w)
    {
        if (!Tg.Osolve) return;
        var c = w.Coef;
        var (tgt, pred, inv) = OsShipPred(w, c);
        double stock = 0, dem = 0;
        foreach (var r in w.Regions)
            foreach (int gi in c.ShipGoodIds)
                if (gi >= 0 && gi < r.Markets.Length) { dem += r.Markets[gi].LastDemand; if (r.InvestorPopIndex >= 0) stock += r.Markets[gi].Stock; }
        S(w).TeB = [w.ShipCapacity, tgt, pred, inv, stock, c.TransportDecay * pred / c.TransportCapPerUnit, dem];
    }

    /// <summary>(1725) c215te 助走の終わりの解きの後：実際に置かれた容量と、投資家の居る州の船の財の在庫の和を読んで 10 列を作る（osolve_s の行の末に足す）。</summary>
    internal static void TeAfter(World w)
    {
        if (!Tg.Osolve) return;
        var st = S(w);
        if (st.TeB is not { } b) return;
        st.TeB = null;
        var c = w.Coef;
        double stock = 0;
        foreach (var r in w.Regions)
            if (r.InvestorPopIndex >= 0)
                foreach (int gi in c.ShipGoodIds)
                    if (gi >= 0 && gi < r.Markets.Length) stock += r.Markets[gi].Stock;
        string I(double v) => ((long)v).ToString(System.Globalization.CultureInfo.InvariantCulture);
        st.TeRow = string.Join('\t', I(c.OpeningTransportSolved > 0 && c.OpeningTransportAtWarmupEnd > 0 ? 1 : 0), F(b[0]), F(b[1]), F(b[2]), F(w.ShipCapacity), I(b[3]),
            F(b[4]), F(stock), F(b[5]), F(b[6]));
    }

    /// <summary>助走の直後の断面（Phase の warm）で、解きの行を国ごとに 1 行書く。</summary>
    static void OsolveFlush(Sink sk, ulong seed, MultiNationSim sim)
    {
        if (!Tg.Osolve) return;
        foreach (var n in sim.Nations)
        {
            var st = S(n.World);
            if (st.OsRow is not { } row) continue;
            st.OsRow = null;
            row += "\t" + (st.TeRow ?? string.Join('\t', System.Linq.Enumerable.Repeat(F(double.NaN), 10)));   // (1725) c215te 助走の終わりの解きの 10 列
            st.TeRow = null;
            sk.Osolve ??= Open("osolve", seed);
            if (!sk.OsolveHeader) { sk.Osolve.WriteLine(OsolveHeaderText); sk.OsolveHeader = true; }
            sk.Osolve.WriteLine(row);
        }
    }
}
