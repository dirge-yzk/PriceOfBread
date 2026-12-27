using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1966) c281ss 線 5-3〈国営の建設の点数を州×財の儲けの信号へ替える〉の機構の番人（事前登録 measurements/m1966_20261217_prereg_ss.txt の S1・S2・S3）。
/// 盤面は試験の中で置き、四半期の DecideQuarter（AI の +1 棟の選び）を通す。期待の信号の率は試験が自分の式で数える（席の値段 P＝束の数×束の費用×(1＋工賃の率)・h＝国債の利回÷12）。
/// 突然変異（使い捨ての木）：m1 点数を値段の比へ戻す→S1・S2・S3 赤／m2 h を 0→S1・S2 赤／m3 席 0 の NaN を 0 と扱う→S3 赤（measurements/m1966_20261217/mutation.txt）。</summary>
public class StateBuildSignalTests
{
    private static bool Buildable(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    private static double SeatPrice(World w, Region rg)
        => FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);

    private static double HMonth(World w) => w.GovBondRatePerYear.Value / 12.0;

    /// <summary>盤面：同じ州の 2 財 A・B（どちらも席の工場・待ち無し）。A・B と同じ財の他の作り手は席 0。全ての値段は参照の 0.5 倍（0.05 の門の下）から始める。</summary>
    private static World NewWorld()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions)
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.StateTarget = World.StateUnits(p, w.Coef, true); }
        }
        return w;
    }

    private static (World w, Region rg, Producer A, Producer B) Board(double seatsA, double seatsB)
    {
        var w = NewWorld();
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).ToList();
            if (ok.Count < 2) continue;
            var a = ok[0]; var b = ok.First(p => p.GoodId != a.GoodId);
            foreach (var p in r.Producers)
                if (FactoryEquipment.Eligible(p) || p.GoodId == a.GoodId || p.GoodId == b.GoodId) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
            a.Scale = seatsA; a.Capacity = seatsA; a.Output = seatsA;
            b.Scale = seatsB; b.Capacity = seatsB; b.Output = seatsB;
            a.SmoothedMargin = 0.5; b.SmoothedMargin = 0.5;
            if (!ReferenceEquals(World.FindFactory(r, a.GoodId), a) || !ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
            return (w, r, a, b);
        }
        Assert.Fail("着工できる財を 2 つ持つ州が無い");
        return default;
    }

    private static void Profit(Producer p, double pi) { p.LastCost = 10.0; p.LastRevenue = 10.0 + pi; }

    /// <summary>(1966) 旧の規則（値段の比）で点数を置いた番人の盤面を新の規則へ写す口：席が正の作り手 p の儲けを π＝席×P×h×(値段÷参照)＝信号の率 s＝h×(値段÷参照−1)
    /// （州×財で p だけが席を持つ時）。値段の比の大小と符号を儲けの信号の率へそのまま写す（h 倍）。</summary>
    internal static void ProfitAsPrice(World w, Region rg, Producer p)
    {
        double k = rg.Markets[p.GoodId].Price / (Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9));
        Profit(p, p.Scale * SeatPrice(w, rg) * HMonth(w) * k);
        SteerNonSeat(w, rg, p, HMonth(w) * (k - 1.0));   // (1971) c282ns 器の外の個体は儲けの帳を読まない＝1 棟の限界の率を同じ h×(k−1) へ写す（席の当量の写しは消した）
    }

    /// <summary>(1971) c282ns 器の外の個体の盤面の置き（<see cref="SteerNonSeat"/> の前に、写す全ての個体へ先に掛ける＝後の置きが前の個体の W を動かさない）：
    /// 同じ POP の器の外の作り手（労働の財でない・席の道でない・〈倒産かつ席になる工場〉でない）の重みが 0 以下なら 1 に置き（開幕の世界は重みが未だ 0）、
    /// 席になる工場でない個体は休止を 0 に、Scale を今の下限 max(床, BuiltScale) へ下げる（1 棟の完成で下限が BuiltScale＋u へ上がり Scale が動く＝ΔS が正・何度掛けても同じ）。</summary>
    internal static void PrepNonSeat(World w, Region rg, Producer p)
    {
        var c = w.Coef;
        int lp = p.LaborPopIndex;
        if (FactoryEquipment.SeatUnits(p, c, rg.SlotsPlaced) || lp < 0 || lp >= rg.Pops.Count) return;
        foreach (var q in rg.Producers)
            if (q.LaborPopIndex == lp && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q)) && !(q.LaborWeight > 0)) q.LaborWeight = 1.0;
        if (!FactoryEquipment.Eligible(p))
        {
            p.MothballFrac = default;
            var t = UtilityAgent.NonSeatScaleTarget(w, rg, p, FactoryEquipment.UnitSeats(p, c, rg.SlotsPlaced));
            if (!(t.F1 > t.T0))
            {
                // (1975) c283ns 1 棟が Scale を動かさない盤面（棟の無い時の目標 T0 が床の後以上）：自分の費用を値段÷1.5（margin 0.5＝T0 1.5）に、
                // Scale の下限 BuiltScale を 1.5 に置く（1 棟で下限が 1.5＋u へ上がり Scale が動く＝ΔS が正）・国の目標 StateTarget は動かさない（番人の数える意志の件数を変えない）。
                double own = rg.Markets[p.GoodId].Price / 1.5 - EconomyStep.InputCostPerUnit(p, rg, rg, c);
                if (own > 0) { p.MarginalCost = 1.0; double r1 = EconomyStep.MineralSelfCost(p, rg, c, w); if (r1 > 0) p.MarginalCost = own / r1; }
                p.BuiltScale = Math.Max(p.BuiltScale, 1.5);
            }
            double fl = Math.Max(c.ScaleFloor, p.BuiltScale);
            if (p.Scale > fl) p.Scale = fl;
        }
    }

    /// <summary>(1971) c282ns 器の外の個体（席の道でない）の 1 棟の限界の率を <paramref name="rate"/> に置く写しの口（盤面の置きだけ・Assert の期待には使わない・先に <see cref="PrepNonSeat"/>）。
    /// 限界の率 s＝人数×(Δf×v−L)×rk÷U−h（(1980) L＝同じ POP の相手の減りの価値・置いた時の相手の v で数える＝後で相手を置き直すと外れる）が rate になる 1 人あたりの付加価値 v を解き、頭数の控えを 0（1 人あたりの能力＝Productivity×発見の門）にして Productivity を置く（U＝1 棟の値段）。
    /// Δf＝取り分の前と後の差（(1980) W0＞Eps ? (a＋d)÷(W0＋d)−a÷W0 : 1÷数 の写し）・d＝重み×ΔS（席になる工場は u・それ以外は (1975) max(0, F1−T0)＝SelfPlay の写し NonSeatScaleTarget・a と W0 は T0 の上・k÷(k＋h) を掛ける）。値段が mc 以下・Δf が 0 なら置けない（そのまま）。</summary>
    internal static void SteerNonSeat(World w, Region rg, Producer p, double rate) => SteerNonSeatSet(w, rg, [(p, rate)]);

    /// <summary>(1980) c284nv 器の外の個体の組を同時に置く：同じ POP の個体の率は互いの v を引き合う（新の規則 ΔV＝人数×(Δf×v_p−Σ_q α_pq×v_q)×rk）＝POP ごとに 1 次の連立を解いて v を置く
    /// （置かない相手の v は盤面のまま・置く個体の v は連立の解＝何度掛けても同じ）。α_pq＝q の前の取り分−後の取り分（W0＞Eps ? 重み÷W0 : 起きていれば 1÷数・後は W0＋d で同じ）。
    /// 解の v が正でない・有限でない個体は置けない（そのまま）。
    /// (2032) c295pa 連立が特異になる列の個体は外す：POP の起きている相手が全て組に入ると行の和が 0（取り分の和は 1）＝厳密に特異＝解が丸めで決まり 1e15 の桁へ飛んでいた。(2039) c297pz・(2043) c298pz 消去の前に、Δf（対角）が 0 の行（ΔS＝0＝零行）・有限でない行・生産性への換算の分母が正でない行を外し（零行を残すと消去の末尾の列＝別の個体が巻き添えで外れる＝試験 P2）、消去で枢軸が対角の最大の 1e-6 倍以下の列の個体を外して盤面のままにし
    /// （外した個体の v は相手の式の右辺へ）、残りを同時に置く。置けた個体は信号が目標と一致する。</summary>
    internal static void SteerNonSeatSet(World w, Region rg, IReadOnlyList<(Producer P, double Rate)> set)
    {
        var c = w.Coef;
        double h = HMonth(w);
        const double eps = 1e-9;
        bool Member(Producer q, int lp) => q.LaborPopIndex == lp && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q));
        double Val(Producer q)
        {
            if (q.Bankrupt || q.GoodId < 0 || q.GoodId >= rg.Markets.Length) return 0.0;
            double pq = rg.Markets[q.GoodId].Price, mq = EconomyStep.MineralSelfCost(q, rg, c, w) + EconomyStep.InputCostPerUnit(q, rg, rg, c);
            double v = (q.HeadsLastMonth > 0 ? q.Capacity / q.HeadsLastMonth * q.LastInputFill : q.Productivity * Discovery.Gate(rg, q)) * EconomyStep.ProfitFactor(q, pq, mq, EconomyStep.InputCostPerUnit(q, rg, rg, c), c) * (pq - mq);
            return double.IsFinite(v) && v > 0 ? v : 0.0;
        }
        var list = set.Where(t => !FactoryEquipment.SeatUnits(t.P, c, rg.SlotsPlaced) && t.P.LaborPopIndex >= 0 && t.P.LaborPopIndex < rg.Pops.Count).ToList();
        foreach (var t in list) PrepNonSeat(w, rg, t.P);
        foreach (var grp in list.GroupBy(t => t.P.LaborPopIndex))
        {
            int lp = grp.Key;
            var S = grp.GroupBy(t => t.P).Select(g => g.Last()).ToList();
            int k = S.Count;
            var mem = rg.Producers.Where(q => Member(q, lp)).ToList();
            double W = 0.0; int m = 0;
            foreach (var q in mem) { W += q.LaborWeight * q.Scale; if (EconomyStep.SleepState(rg, q, c) != 1) m++; }
            var A = new double[k, k]; var B = new double[k];
            for (int i = 0; i < k; i++)
            {
                var p = S[i].P;
                double u = FactoryEquipment.UnitSeats(p, c, rg.SlotsPlaced);
                double ds = u, s0 = p.Scale, rk = 1.0;
                if (!FactoryEquipment.Eligible(p))
                {
                    var t = UtilityAgent.NonSeatScaleTarget(w, rg, p, u);   // (1975) c283ns 効く増え ΔS＝max(0, F1−T0)・取り分は T0 の上・寄る速さ k÷(k＋h)
                    ds = Math.Max(0.0, t.F1 - t.T0); s0 = t.T0; rk = t.K / (t.K + h);
                }
                double a = p.LaborWeight * s0, d = p.LaborWeight * ds, W0 = W + p.LaborWeight * (s0 - p.Scale);
                double G0(Producer q) => W0 > eps ? q.LaborWeight * q.Scale / W0 : (EconomyStep.SleepState(rg, q, c) != 1 ? 1.0 / m : 0.0);
                double G1(Producer q) => W0 + d > eps ? q.LaborWeight * q.Scale / (W0 + d) : (EconomyStep.SleepState(rg, q, c) != 1 ? 1.0 / m : 0.0);
                double U = c.FactoryMaterialFrac.Value * Catalog.FactorySpec(p.GoodId).Cost / EconomyStep.BundleRef(c) / FactoryEquipment.SlotBundleCount(c) * SeatPrice(w, rg);
                A[i, i] = (W0 + d > eps ? (a + d) / (W0 + d) : 1.0 / m) - (W0 > eps ? a / W0 : 1.0 / m);
                B[i] = (S[i].Rate + h) * U / (rg.Pops[lp].Size * rk);
                foreach (var q in mem)
                {
                    if (ReferenceEquals(q, p)) continue;
                    double al = G0(q) - G1(q);
                    int j = S.FindIndex(x => ReferenceEquals(x.P, q));
                    if (j >= 0) A[i, j] -= al; else B[i] += al * Val(q);
                }
            }
            // (2032) c295pa 連立は〈特異に近い列の個体〉を外して解く：POP の起きている相手が全て組に入ると行の和が 0（取り分の和は 1＝1 人を増やす分は他の減り）＝連立は特異で、
            // 1 人あたりの付加価値 v が 1e15 の桁へ飛び信号が目標と合わない。
            // 消去の前（下の live）に Δf が 0（ΔS＝0＝零行）・有限でない行・分母が正でない個体を外す（外した個体の v は盤面のまま右辺へ）。そのあと部分ピボットの消去で枢軸が対角の最大の PivotTol 倍以下になった列の個体を連立から外し
            // （その v は盤面のまま＝相手の式の右辺へ）、残りを同時に置く（置けた個体は信号が目標と一致する）。外した個体は置かない（そのまま）。
            const double PivotTol = 1e-6;
            double scale = 0.0;
            for (int i = 0; i < k; i++) if (double.IsFinite(A[i, i])) scale = Math.Max(scale, Math.Abs(A[i, i]));
            double Den(Producer p)
            {
                double price = rg.Markets[p.GoodId].Price;
                double mc = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
                double den = Discovery.Gate(rg, p) * EconomyStep.ProfitFactor(p, price, mc, EconomyStep.InputCostPerUnit(p, rg, rg, c), c) * (price - mc);
                return double.IsFinite(den) ? den : 0.0;
            }
            var live = new List<int>();
            for (int i = 0; i < k; i++)
            {
                bool fin = double.IsFinite(B[i]);
                for (int j = 0; j < k && fin; j++) fin = double.IsFinite(A[i, j]);
                if (fin && A[i, i] != 0.0 && Den(S[i].P) > 0.0) live.Add(i);   // (2039) c297pz Δf＝A[i,i] が 0 の行（ΔS＝0）・生産性への換算の分母が正でない個体は置けない＝消去の前に連立から外す（外した個体の v は盤面のまま右辺へ＝消去で枢軸にならない 0 の行が別の個体を巻き添えで外さない）
            }
            var vSol = new double[k];
            while (live.Count > 0)
            {
                int n = live.Count;
                var M = new double[n, n]; var R = new double[n];
                for (int r = 0; r < n; r++)
                {
                    R[r] = B[live[r]];
                    for (int cc = 0; cc < k; cc++) if (!live.Contains(cc)) R[r] -= A[live[r], cc] * Val(S[cc].P);   // 外した個体は盤面の v
                    for (int cc = 0; cc < n; cc++) M[r, cc] = A[live[r], live[cc]];
                }
                int bad = -1;
                for (int col = 0; col < n && bad < 0; col++)   // 部分ピボットの消去
                {
                    int piv = col;
                    for (int r = col + 1; r < n; r++) if (Math.Abs(M[r, col]) > Math.Abs(M[piv, col])) piv = r;
                    if (!(Math.Abs(M[piv, col]) > PivotTol * scale)) { bad = col; break; }
                    if (piv != col) { for (int cc = 0; cc < n; cc++) (M[col, cc], M[piv, cc]) = (M[piv, cc], M[col, cc]); (R[col], R[piv]) = (R[piv], R[col]); }
                    for (int r = 0; r < n; r++)
                    {
                        if (r == col) continue;
                        double f = M[r, col] / M[col, col];
                        for (int cc = 0; cc < n; cc++) M[r, cc] -= f * M[col, cc];
                        R[r] -= f * R[col];
                    }
                }
                if (bad >= 0) { live.RemoveAt(bad); continue; }
                for (int r = 0; r < n; r++) vSol[live[r]] = R[r] / M[r, r];
                break;
            }
            foreach (int i in live)
            {
                var p = S[i].P;
                double vNeed = vSol[i];
                double price = rg.Markets[p.GoodId].Price;
                double mc = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
                double prod = vNeed / (Discovery.Gate(rg, p) * EconomyStep.ProfitFactor(p, price, mc, EconomyStep.InputCostPerUnit(p, rg, rg, c), c) * (price - mc));
                if (double.IsFinite(prod) && prod > 0) { p.Productivity = prod; p.HeadsLastMonth = 0; }
            }
        }
    }

    /// <summary>(1966) 州の財 g の席が正の作り手の儲けを π＝席×P×(h＋rate)＝州×財の信号の率 s＝rate に置く。</summary>
    internal static void ProfitRateGood(World w, Region rg, int g, double rate)
    {
        double P = SeatPrice(w, rg), h = HMonth(w);
        foreach (var p in rg.Producers) if (p.GoodId == g && p.Scale > 0) PrepNonSeat(w, rg, p);   // (1971) 置きを先に全て（後の置きが前の個体の W を動かさない）
        foreach (var p in rg.Producers) if (p.GoodId == g && p.Scale > 0) Profit(p, p.Scale * P * (h + rate));
        SteerNonSeatSet(w, rg, rg.Producers.Where(p => p.GoodId == g && p.Scale > 0).Select(p => (p, rate)).ToList());   // (1980) c284nv 同じ POP の個体は同時に置く
    }

    /// <summary>(1966) 州の席が正の全ての作り手に <see cref="ProfitAsPrice"/> を掛ける（点数を読む直前に呼ぶ＝席を置き直した後の Scale で写す）。</summary>
    internal static void ProfitAsPriceAll(World w, Region rg)
    {
        foreach (var p in rg.Producers)
            if (p.Scale > 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length) PrepNonSeat(w, rg, p);   // (1971) 置きを先に全て（後の置きが前の個体の W を動かさない）
        var set = new List<(Producer, double)>();
        foreach (var p in rg.Producers)
            if (p.Scale > 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length)
            {
                double k = rg.Markets[p.GoodId].Price / (Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9));
                Profit(p, p.Scale * SeatPrice(w, rg) * HMonth(w) * k);
                set.Add((p, HMonth(w) * (k - 1.0)));
            }
        SteerNonSeatSet(w, rg, set);   // (1980) c284nv 器の外の個体は同じ POP の相手と同時に置く（1 つずつ置くと後の置きが前の個体の率を動かす＝探りで 1332/1416 が目標と合わず）・(2032) c295pa 連立が特異な行は SteerNonSeatSet が外す
    }

    /// <summary>(2039) c297pz 前提に〈置ける候補 C（器の外で Δf≠0・分母が正・ΔS が有限）のうち置けなかった数が、POP の起きている相手が全て C に入る特異な POP の数以下〉を足した（Δf が 0 の行は消去の前に外すので巻き添えで外れない）。
    /// (2032) c295pa P1：助けの関数 <see cref="ProfitAsPriceAll"/> の連立は特異な組を外し、置けた全ての器の外の個体で信号が目標 h×(k−1) と一致する（POP の相手が全て組に入ると行の和が 0＝特異＝今までは 1 人あたりの付加価値が 1e15 の桁へ飛んだ）。
    /// 盤面：ロンドン（<see cref="NewWorld"/>＝W5 の Nation(1) と同じ置き方・値段を財ごとに参照の 0.5〜0.9 倍へずらす）。期待値は盤面から組む（目標＝h×(値段÷(参照×物価水準)−1)）・信号は州の点数の関数の読み。
    /// 置けた＝生産性か頭数の控えが置き直された個体。置けない個体（Δf が 0 ほか）は連立の外＝盤面のまま。
    /// 独立の程度：候補 C の ΔS（<see cref="FactoryEquipment.UnitSeats"/>・<see cref="UtilityAgent.NonSeatScaleTarget"/>）と分母の式は助けの関数と同じ読み口を使う＝独立なのは連立の消去と外しの部分だけ。Δf＝0 の行の外しは小さな盤 P2 が守る。</summary>
    [Fact]
    public void P1_助けの関数の連立は特異な組を外し置けた全個体の信号が目標と一致する()
    {
        var w = NewWorld();
        var rg = w.Regions[0];
        Assert.Equal("ロンドン", rg.Name);
        var c = w.Coef;
        for (int g = 0; g < rg.Markets.Length && g < Catalog.RefPrices.Length; g++) Price(rg, g, 0.5 + 0.1 * (g % 5));
        foreach (var p in rg.Producers) PrepNonSeat(w, rg, p);
        var cand = rg.Producers.Where(p => p.Scale > 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length && !FactoryEquipment.SeatUnits(p, c, rg.SlotsPlaced)).ToList();
        var before = cand.ToDictionary(p => p, p => (p.Productivity, p.HeadsLastMonth));
        // (2039) 候補 C を盤面から手で数える（助けの関数と同じ置きの後に ΔS を読む＝d＝重み×ΔS＞0 なら Δf＝(a＋d)÷(W0＋d)−a÷W0 は 0 でない＝重みが 0 の労働の財は d＝0）
        foreach (var p in cand)
        {
            double k0 = rg.Markets[p.GoodId].Price / (Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9));
            Profit(p, p.Scale * SeatPrice(w, rg) * HMonth(w) * k0);
        }
        var inC = new HashSet<Producer>();
        foreach (var p in cand)
        {
            double ds = FactoryEquipment.UnitSeats(p, c, rg.SlotsPlaced), s00 = p.Scale;
            if (!FactoryEquipment.Eligible(p)) { var t = UtilityAgent.NonSeatScaleTarget(w, rg, p, ds); ds = Math.Max(0.0, t.F1 - t.T0); s00 = t.T0; }
            // 行が有限＝取り分の前と後が数えられる（W0＞0 か、起きている相手が 1 つ以上）
            var memP = rg.Producers.Where(q => q.LaborPopIndex == p.LaborPopIndex && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q))).ToList();
            double W0t = memP.Sum(q => q.LaborWeight * q.Scale) + p.LaborWeight * (s00 - p.Scale);
            bool rowFinite = (W0t > 1e-9 && W0t + p.LaborWeight * ds > 1e-9) || memP.Any(q => EconomyStep.SleepState(rg, q, c) != 1);
            double pr = rg.Markets[p.GoodId].Price, mc0 = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
            double den = Discovery.Gate(rg, p) * EconomyStep.ProfitFactor(p, pr, mc0, EconomyStep.InputCostPerUnit(p, rg, rg, c), c) * (pr - mc0);
            if (p.LaborPopIndex >= 0 && p.LaborPopIndex < rg.Pops.Count && rowFinite && double.IsFinite(ds) && p.LaborWeight * ds > 0.0 && double.IsFinite(den) && den > 0.0) inC.Add(p);
        }
        int singularPops = 0;
        foreach (var grp in inC.GroupBy(p => p.LaborPopIndex))
        {
            var mem = rg.Producers.Where(q => q.LaborPopIndex == grp.Key && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q)) && q.LaborWeight * q.Scale > 0.0);
            if (mem.All(q => inC.Contains(q))) singularPops++;
        }
        ProfitAsPriceAll(w, rg);
        double h = HMonth(w);
        int placed = 0, unplaced = 0, unread = 0, read = 0, unplacedC = 0; double worst = 0.0, maxV = 0.0;
        foreach (var p in cand)
        {
            bool set = p.Productivity != before[p].Productivity || p.HeadsLastMonth != before[p].HeadsLastMonth;
            double pq = rg.Markets[p.GoodId].Price, mq = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
            double v = (p.HeadsLastMonth > 0 ? p.Capacity / p.HeadsLastMonth : p.Productivity * Discovery.Gate(rg, p)) * EconomyStep.ProfitFactor(p, pq, mq, EconomyStep.InputCostPerUnit(p, rg, rg, c), c) * (pq - mq);
            Assert.True(double.IsFinite(v), $"{Catalog.Goods[p.GoodId].Name} の 1 人あたりの付加価値が有限でない {v}");
            maxV = Math.Max(maxV, Math.Abs(v));
            if (!set) { unplaced++; if (inC.Contains(p)) unplacedC++; continue; }
            placed++;
            double target = h * (pq / (Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9)) - 1.0);
            double sig = UtilityAgent.FacilityBuildScore(w, rg, p).Signal;
            if (!double.IsFinite(sig)) { unread++; continue; }   // 州の点数の関数が NaN を返す個体（根の供給の道の外）は信号を読めない＝数えて前提で縛る
            Assert.True(double.IsFinite(target), $"{Catalog.Goods[p.GoodId].Name}：目標 {target}");
            read++;
            worst = Math.Max(worst, Math.Abs(sig - target));
        }
        Assert.True(placed >= 1, "前提：置けた個体が無い");
        Assert.True(read >= 5, $"前提：信号を読めた置けた個体が少ない（読めた {read}・読めない {unread}・置けた {placed}）");
        Assert.True(unplaced >= 1, "前提：置けない個体（Δf が 0 ほか）が無い＝特異な行を外す道を通らない盤面");
        Assert.True(inC.Count >= 20, $"前提：置ける候補 C が少ない（{inC.Count}）");
        Assert.True(unplacedC <= singularPops, $"置ける候補 C {inC.Count} のうち置けなかった {unplacedC} が特異な POP の数 {singularPops} を超える（置けた {placed}・置けない {unplaced}）");
        Assert.True(maxV < 1e12, $"1 人あたりの付加価値の最大 {maxV:G6} が 1e12 以上");
        Assert.True(worst <= 1e-9, $"置けた個体の信号が目標と合わない（最大の差 {worst:G6}・置けた {placed}・読めた {read}・置けない {unplaced}）");
    }

    /// <summary>(2043) c298pz P2：連立の中の Δf＝0 の行（ΔS＝max(0,F1−T0)＝0・重み＞0・分母＞0）は消去の前に外れ、同じ POP の残りの個体は巻き添えなく置かれて信号が目標と一致する（外しを戻す突然変異 μ1 で赤）。
    /// 盤面：ロンドン（<see cref="NewWorld"/>・値段は P1 と同じ）の 1 つの POP に器の外の個体 3 つ z・x・y。z だけ BuiltScale を ScaleMax に置く（F0＝F1＝T0＝ScaleMax＝ΔS が 0・<see cref="PrepNonSeat"/> は BuiltScale を下げない）。
    /// 同じ POP の他の個体は Scale＝0（連立にも右辺にも効かない）。連立の並びは z を先頭＝外しが無いと零行（Δf＝0 なら G0＝G1 が厳密に等しく α＝0）が末尾の列を巻き添えにする。
    /// 期待は盤面から手で組む：z は置かれない（連立の外）・x と y は置かれ信号が rate と一致。盤は構造の条件だけで選ぶ（POP の中の順に最初の 3 つ・結果を見て選ばない）。</summary>
    [Fact]
    public void P2_連立の中のΔfが0の行は消去の前に外れ残りの個体は巻き添えなく置かれる()
    {
        var w = NewWorld();
        var rg = w.Regions[0];
        Assert.Equal("ロンドン", rg.Name);
        var c = w.Coef;
        double h = HMonth(w);
        for (int g = 0; g < rg.Markets.Length && g < Catalog.RefPrices.Length; g++) Price(rg, g, 0.5 + 0.1 * (g % 5));
        bool Member(Producer q, int lp) => q.LaborPopIndex == lp && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q));
        double Den(Producer p)
        {
            double pr = rg.Markets[p.GoodId].Price, mc = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
            return Discovery.Gate(rg, p) * EconomyStep.ProfitFactor(p, pr, mc, EconomyStep.InputCostPerUnit(p, rg, rg, c), c) * (pr - mc);
        }
        double Ds(Producer p) { var t = UtilityAgent.NonSeatScaleTarget(w, rg, p, FactoryEquipment.UnitSeats(p, c, rg.SlotsPlaced)); return Math.Max(0.0, t.F1 - t.T0); }
        foreach (var p in rg.Producers) PrepNonSeat(w, rg, p);
        Producer? z = null, x = null, y = null; int lpSel = -1;
        foreach (var grp in rg.Producers.Where(p => p.Scale > 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length && p.LaborPopIndex >= 0 && p.LaborPopIndex < rg.Pops.Count && !FactoryEquipment.Eligible(p) && Member(p, p.LaborPopIndex))
                                   .GroupBy(p => p.LaborPopIndex))
        {
            var ok = grp.Where(p => p.LaborWeight > 0 && Den(p) > 0.0 && double.IsFinite(Den(p)) && Ds(p) > 0.0 && double.IsFinite(UtilityAgent.FacilityBuildScore(w, rg, p).Signal)).ToList();
            if (ok.Count < 3) continue;
            z = ok[0]; x = ok[1]; y = ok[2]; lpSel = grp.Key; break;
        }
        Assert.True(z is not null, "前提：同じ POP に器の外の個体が 3 つ（重み＞0・分母＞0・ΔS＞0・信号が有限）ある盤面が無い");
        foreach (var q in rg.Producers) if (Member(q, lpSel) && !ReferenceEquals(q, z) && !ReferenceEquals(q, x) && !ReferenceEquals(q, y)) q.Scale = 0.0;
        z!.BuiltScale = c.ScaleMax;
        PrepNonSeat(w, rg, z);
        Assert.True(Ds(z) == 0.0, $"前提：z の ΔS が 0 でない {Ds(z)}（BuiltScale {z.BuiltScale}・ScaleMax {c.ScaleMax}）");
        Assert.True(z.LaborWeight > 0 && Den(z) > 0.0 && z.Scale > 0, $"前提：z の重み {z.LaborWeight}・分母 {Den(z)}・Scale {z.Scale}");
        foreach (var q in new[] { x!, y! }) Assert.True(Ds(q) > 0.0 && q.LaborWeight > 0 && Den(q) > 0.0 && q.Scale > 0, $"前提：{Catalog.Goods[q.GoodId].Name} の ΔS {Ds(q)}・重み {q.LaborWeight}・分母 {Den(q)}・Scale {q.Scale}");
        var before = new[] { z, x, y }.ToDictionary(p => p, p => (p.Productivity, p.HeadsLastMonth));
        double rate = 0.5 * h;
        SteerNonSeatSet(w, rg, [(z, rate), (x!, rate), (y!, rate)]);
        Assert.Equal(before[z], (z.Productivity, z.HeadsLastMonth));   // Δf＝0 の個体は置かれない（そのまま）
        foreach (var q in new[] { x!, y! })
        {
            Assert.True(q.Productivity != before[q].Productivity || q.HeadsLastMonth != before[q].HeadsLastMonth, $"{Catalog.Goods[q.GoodId].Name} が置かれていない（Δf＝0 の行の巻き添え）");
            Assert.Equal(rate, UtilityAgent.FacilityBuildScore(w, rg, q).Signal, 9);
        }
    }

    private static (int A, int B) Decide(World w, Producer a, Producer b)
    {
        int a0 = a.StateTarget, b0 = b.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        return (a.StateTarget - a0, b.StateTarget - b0);
    }

    /// <summary>S1：A は値段が参照の 2 倍でも儲けがハードルの下（負）・B は値段が参照の 1.2 倍で儲けがハードルの 3 倍。点数の元は儲けの信号＝B を選ぶ（値段の比なら A）。</summary>
    [Fact]
    public void S1_値段が高くても儲けが負の財より値段は低いが儲けが正の財を選ぶ()
    {
        var (w, rg, a, b) = Board(4.0, 4.0);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Assert.True(P > 0 && h > 0, $"前提：P {P} h {h}");
        Price(rg, a.GoodId, 2.0); Price(rg, b.GoodId, 1.2);
        Profit(a, -0.5 * h * 4.0 * P); Profit(b, 3.0 * h * 4.0 * P);
        var va = UtilityAgent.FacilityBuildScore(w, rg, a); var vb = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(va.Excess > vb.Excess && vb.Excess > 0.05, $"前提：値段の比は A {va.Excess} > B {vb.Excess} > 0.05");
        Assert.Equal(-1.5 * h, va.Signal, 9);   // (−0.5h·4P − h·4P)÷(4P)
        Assert.Equal(2.0 * h, vb.Signal, 9);    // (3h·4P − h·4P)÷(4P)
        Assert.True(va.Score < 0 && vb.Score > 0, $"A {va.Score} B {vb.Score}");
        var d = Decide(w, a, b);
        Assert.Equal(0, d.A);
        Assert.Equal(1, d.B);
    }

    /// <summary>S2：B だけが候補（A は 0.05 の門の下）。B の儲けは正だがハードル h×Σ席×P の半分＝点数は負で選ばれない。</summary>
    [Fact]
    public void S2_儲けが正でもハードルを割る財は選ばない()
    {
        var (w, rg, a, b) = Board(4.0, 4.0);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Assert.True(P > 0 && h > 0, $"前提：P {P} h {h}");
        Price(rg, b.GoodId, 1.2);
        Profit(b, 0.5 * h * 4.0 * P);
        Assert.True(b.LastRevenue - b.LastCost > 0, "前提：儲けは正");
        var vb = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(vb.Excess > 0.05, "前提：値段の比は門を通る " + vb.Excess);
        Assert.Equal(-0.5 * h, vb.Signal, 9);
        Assert.True(vb.Score < 0, "点数 " + vb.Score);
        var d = Decide(w, a, b);
        Assert.Equal(0, d.B);
        Assert.Equal(0, d.A);
        // 対照：同じ盤面で儲けをハードルの 2 倍にすると選ぶ（盤面が選べる形であること）
        Profit(b, 2.0 * h * 4.0 * P);
        Assert.Equal(1, Decide(w, a, b).B);
    }

    /// <summary>S3：B の財は州で席 0。値段を参照の 3 倍に置き、1 席の見積もり ((値段−mc)×1 席の能力×採算−h×P)÷P が正なら選ぶ（NaN を 0 と扱うと選ばれない）。</summary>
    [Fact]
    public void S3_席0の財は1席の見積もりで点数を持つ()
    {
        var (w, rg, a, b) = Board(4.0, 0.0);
        var c = w.Coef;
        double P = SeatPrice(w, rg), h = HMonth(w);
        Price(rg, b.GoodId, 3.0);
        double price = rg.Markets[b.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(b, rg, c, w) + EconomyStep.InputCostPerUnit(b, rg, rg, c);
        double cap1 = Simulation.SlotLaborPerHead / FactoryEquipment.RawLabor(b) * EconomyStep.ProfitFactor(b, price, mc, EconomyStep.InputCostPerUnit(b, rg, rg, c), c);
        double want = ((price - mc) * cap1 - h * P) / P;
        Assert.True(b.Scale == 0 && double.IsFinite(want) && want > 0, $"前提：席 0・見積もりが正 {want}");
        var vb = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.Equal(want, vb.Signal, 9);
        Assert.True(vb.Score > 0, "点数 " + vb.Score);
        var d = Decide(w, a, b);
        Assert.Equal(1, d.B);
        Assert.Equal(0, d.A);   // A は値段が 0.05 の門の下
    }

    /// <summary>S4（(1971) c282ns で旧の当量の規則の番人を新の規則へ書き換えた・㉜ の改め）：席の道の外（置く前の州）の個体の率は、儲けの帳 π を読まず 1 棟の限界の率で読む。
    /// 同じ盤面で π を 2 通りに置いても率は同じ・値段を mc 以下に置くと 1 棟で増える産出の儲けが 0＝率は −h（1 棟の値段で割ったハードル）で選ばない。旧（席の当量の平均の率）なら π で率が動く。</summary>
    [Fact]
    public void S4_席の道の外の個体は儲けの帳でなく1棟の限界の率で読む()
    {
        var (w, rg, a, b) = Board(4.0, 4.0);
        var c = w.Coef;
        rg.SlotsPlaced = false;
        foreach (var p in rg.Producers) p.StateTarget = World.StateUnits(p, c, false);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Assert.True(P > 0 && h > 0, $"前提：P {P} h {h}");
        Assert.False(FactoryEquipment.SeatUnits(b, c, rg.SlotsPlaced), "前提：B は席の道の外");
        Price(rg, b.GoodId, 1.2);
        Profit(b, 4.0 * P * h * 5.0);
        var v1 = UtilityAgent.FacilityBuildScore(w, rg, b);
        Profit(b, -4.0 * P * h * 5.0);
        var v2 = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(v1.Excess > 0.05, "前提：値段の比は門を通る " + v1.Excess);
        Assert.True(double.IsFinite(v1.Signal), "前提：率が測れる " + v1.Signal);
        Assert.Equal(v1.Signal, v2.Signal);
        double mc = EconomyStep.MineralSelfCost(b, rg, c, w) + EconomyStep.InputCostPerUnit(b, rg, rg, c);
        rg.Markets[b.GoodId].Price = mc;
        Profit(b, 4.0 * P * h * 5.0);
        Assert.Equal(-h, UtilityAgent.FacilityBuildScore(w, rg, b).Signal, 12);
        Assert.Equal(0, Decide(w, a, b).B);
    }

    /// <summary>S5（反証の中）：上流の口の元は上流の財の信号。下流 T は値段が参照の 1.5 倍（0.05 の門の上）で投入 U の配給 0・儲けはハードルの下（s＝−1.5h）。
    /// 上流 U は値段が参照の 0.9 倍（本線の 0.05 の門の下＝本線では選ばれない）で儲けがハードルの 3 倍（s＝2h）。上流の口で U に +1・T は 0（下流の信号で上流を数えると選ばれない）。</summary>
    [Fact]
    public void S5_上流の口は上流の財の信号で選ぶ()
    {
        var w = NewWorld();
        Region? rg = null; Producer? T = null, U = null;
        foreach (var r in w.Regions)
        {
            foreach (var t in r.Producers.Where(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)))
            {
                var chain = ProductionDiag.ExplainCost(w, r, r.Producers.First(p => p.GoodId == t.GoodId));
                foreach (var it in chain.Items)
                {
                    if (it.IsLabor || !(it.Qty > 1e-9) || it.GoodId == t.GoodId) continue;
                    var u = World.FindFactory(r, it.GoodId);
                    if (u is null || !Buildable(r, u) || !new RootSupply(w).Of(u)) continue;
                    rg = r; T = t; U = u; break;
                }
                if (rg is not null) break;
            }
            if (rg is not null) break;
        }
        Assert.True(rg is not null, "投入の上流を建てられる州が無い");
        foreach (var p in rg!.Producers)
            if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
        foreach (var p in new[] { T!, U! }) { p.Scale = 4.0; p.Capacity = 4.0; p.Output = 4.0; p.SmoothedMargin = 0.5; }
        Price(rg, T!.GoodId, 1.5); Price(rg, U!.GoodId, 0.9);
        rg.Markets[U.GoodId].LastRation = new Share(0.0);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Profit(T, -0.5 * h * 4.0 * P); Profit(U, 3.0 * h * 4.0 * P);
        var vt = UtilityAgent.FacilityBuildScore(w, rg, T); var vu = UtilityAgent.FacilityBuildScore(w, rg, U);
        Assert.True(vt.Excess > 0.05 && vt.Score < 0, $"前提：下流は門の上で点数が負 {vt.Excess} {vt.Score}");
        Assert.True(vu.Excess <= 0.05, "前提：上流は本線の門の下 " + vu.Excess);
        Assert.Equal(2.0 * h, vu.Signal, 9);
        int t0 = T.StateTarget, u0 = U.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(0, T.StateTarget - t0);
        Assert.Equal(1, U.StateTarget - u0);
    }
}
