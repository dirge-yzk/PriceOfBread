namespace PriceOfBread.SimCore;

// (1736) c219ci 計器 capvan_s：資本家が消える件の骨組みの設計が読む表。力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（置き場は計器の ConditionalWeakTable）。
// (a) 資本家の作り手の損を、他州と外国への売りの代金を載せる前と後で数える　(b) 資本家の払いのうち建設の材料と工賃
// (c) 値段＜本当の限界費用（MineralSelfCost＋InputCostPerUnit）の作り手×月と、生の Producer.MarginalCost で比べた時の食い違い
// (d) 上下水道・ガスの錠の月（産出 0・DesiredOutput＞0）と、その内訳（持ち主の残りの予算≦0・投入の配り率 0 かつ州の在庫が正）。
// 月の読みは本体の月の頭（PreEconomy＝州の清算の前）に、前の月の終わりの欄を読む。計器が自分で市場と州を選ぶ（エンジンの局所変数は受け取らない）。
public static partial class Instruments
{
    // (1920) c269cv：錠の内訳の 16 列（全ての作り手）＝先頭が候補の数・次の 7 つが重ならない内訳（イ ロ ハ ニ と 席 0 の 3 つ）・次の 7 つが各々の〈在庫あり〉・最後が在庫ありの錠が 2 か月以上続いた作り手×月。上下水道だけの同じ 16 列は末尾 Sw。
    private static readonly string[] CvLockSet =
    [
        "lkN", "lkNoWill", "lkNoOwner", "lkBudget0", "lkBudgetPos", "lkS0NoOwner", "lkS0Budget0", "lkS0BudgetPos",
        "lkNoWillStk", "lkNoOwnerStk", "lkBudget0Stk", "lkBudgetPosStk", "lkS0NoOwnerStk", "lkS0Budget0Stk", "lkS0BudgetPosStk", "lkStk2",
    ];
    internal static readonly string[] CapvanColNames =
    [
        "months", "lossOldN", "lossNewN",
        "lossOldSeat", "lossOldSvc", "lossOldRgo", "lossOldOth", "lossNewSeat", "lossNewSvc", "lossNewRgo", "lossNewOth",
        "lossOldStateReg", "lossNewStateReg",
        "capCons", "capConsBuilt", "capPaidAll", "consMonths",
        "pmN", "belowTrueN", "belowTrueOut", "belowRawN", "mismatchN",
        "lockN", "lockSewer", "lockGas", "lockBankruptN", "lockOwnerBudgetN", "lockInputBlockedN",
        // (1757) c225cv：損の分け（値段の差の項・売れ残りの項・残り）・儲けの信号の候補 s（平滑なし・あり）・ハードル h・月の振れ・門の時点の予算（右端に足した列）
        "lossGapOld", "lossUnsoldOld", "lossResidOld", "lossGapNew", "lossUnsoldNew", "lossResidNew",
        "sN", "sSeats", "sProfit", "sDen",
        "hSum", "sAboveH", "sSmAboveH", "sSwingN", "lockOwnerBudgetGateN",
        // (1787) c234sk：(1757) の工場ごとの比の 6 列（sSum・sSqSum・sSmSum・sSmSqSum・sSwing・sSwingSm）を消し、州×財で集めた信号（FactoryEquipment.SignalAdd・SignalExcess）の列と、国営の新しく建った棟の数を右端に足す
        "sigCellN", "sigSeats", "sigFillSeats", "sigProfit", "sigWant", "sigNet", "sigBelowN", "stateNewN",
        // (1920) c269cv：(a) 産出の値打ち・投入のある作り手の産出の値打ち・湧いた量の値打ち　(b) 錠の内訳（全ての作り手・上下水道は別の列）と持ち主の貯蓄の負の深さ　(c) 冷え・吸収・株式会社の掛け算が削る建設の量（金額）
        "outVal", "outValInp", "spawnVal",
        .. CvLockSet, .. CvLockSet.Select(n => n + "Sw"),
        "ownNegCandN", "ownNegCandSum", "capNegN", "capNegSum",
        "cnMonths", "cnDesired", "cnBuilt", "cnLostChill", "cnLostAbsorb", "cnLostJoint", "cnLostAll", "cnChillN", "cnSkipN",
    ];
    internal static readonly string CapvanHeaderText = "quarter\tyear\tnationUid\tnation\ttier\t" + string.Join('\t', CapvanColNames);

    const int CvMonths = 0, CvLossOldN = 1, CvLossNewN = 2, CvLossOld0 = 3, CvLossNew0 = 7, CvLossOldSt = 11, CvLossNewSt = 12,
              CvCons = 13, CvConsBuilt = 14, CvPaidAll = 15, CvConsMonths = 16,
              CvPm = 17, CvBelowTrue = 18, CvBelowTrueOut = 19, CvBelowRaw = 20, CvMismatch = 21,
              CvLock = 22, CvLockSewer = 23, CvLockGas = 24, CvLockBankrupt = 25, CvLockBudget = 26, CvLockBlocked = 27,
              CvGapOld = 28, CvUnsoldOld = 29, CvResidOld = 30, CvGapNew = 31, CvUnsoldNew = 32, CvResidNew = 33,
              CvSN = 34, CvSSeats = 35, CvSProfit = 36, CvSDen = 37,
              CvHSum = 38, CvSAboveH = 39, CvSSmAboveH = 40, CvSwingN = 41, CvLockBudgetGate = 42,
              CvSigCellN = 43, CvSigSeats = 44, CvSigFill = 45, CvSigProfit = 46, CvSigWant = 47, CvSigNet = 48, CvSigBelowN = 49, CvStateNewN = 50,
              CvOut = 51, CvOutInp = 52, CvSpawn = 53, CvLk0 = 54, CvLkSw0 = 70, CvNegCandN = 86, CvNegCandSum = 87, CvCapNegN = 88, CvCapNegSum = 89,
              CvCnMonths = 90, CvCnDesired = 91, CvCnBuilt = 92, CvCnLostChill = 93, CvCnLostAbsorb = 94, CvCnLostJoint = 95, CvCnLostAll = 96, CvCnChillN = 97, CvCnSkipN = 98;
    static int CvLen => CapvanColNames.Length;

    sealed class CvWorld { public double[][] Acc = [new double[CapvanColNames.Length], new double[CapvanColNames.Length]]; public FactoryEquipment.SignalAcc[] Cells = new FactoryEquipment.SignalAcc[Catalog.Goods.Length]; public readonly List<int> Touched = new(); }   // [0]＝本国格・[1]＝植民地格
    sealed class CvProd { public double ShRev, ShCost, BkRev, BkCost; public bool Any; public double SmPrev; public bool SInit, BuiltPrev, BuiltInit; public int StkRun; }   // SPrev・SmPrev・SInit＝(1757) 信号の前の月の控え（月の頭の読みで消さない）
    sealed class CvPend { public double Built, Cost; }
    sealed class CvCn { public double PreChill = double.NaN, Desired, BudgetU, UnitMoney, Planned; public bool Ready; }   // (1920) c269cv：州×月の建設の望み・予算・冷えの前の予算（計器の中の控え＝シミュの状態ではない）
    sealed class CvSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, CvWorld> CvWorlds = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Producer, CvProd> CvProds = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, CvPend> CvPends = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, CvCn> CvCns = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, CvSink> CvSinks = new();

    /// <summary>試験用：今の積み（0＝本国格・1＝植民地格）の写し。</summary>
    internal static double[] CapvanAcc(World w, int tier) => CvWorlds.TryGetValue(w, out var cv) ? (double[])cv.Acc[tier].Clone() : new double[CvLen];

    static bool CvIsLockGood(int g) => g == Catalog.InfrastructureId || g == Catalog.GasId;   // (1789) c235el 電化インフラは財ごと消した（列 lockElec も消した）

    /// <summary>受け口（InternationalMarket.PaySales の生産者ごとの割りの中・Paysale の口の頭）：代金を載せた分の写し。</summary>
    internal static void CapvanAlloc(World w, Producer pr, double amt, double wages, double revBefore, double costBefore)
    {
        if (!Tg.Capvan || w.WarmupFrozen) return;
        if (!(wages >= 0)) return;   // 帳へ載せない割り（NaN を含む）は数えない
        var a = CvProds.GetValue(pr, _ => new CvProd());
        a.ShRev += amt; a.ShCost += wages; a.BkRev += pr.LastRevenue - revBefore; a.BkCost += pr.LastCost - costBefore; a.Any = true;
    }

    /// <summary>受け口（ConsRegionPaid の頭）：その月の建設の払い（材料＋工賃）と建てた量。州ごとに置き、次の月の頭に払いの全体と同じ月として足す。</summary>
    internal static void CapvanBuild(World w, Region r, double builtUnits, double cost)
    {
        if (!Tg.Capvan || w.WarmupFrozen) return;
        var p = CvPends.GetValue(r, _ => new CvPend());
        p.Built += builtUnits; p.Cost += cost;
    }

    // (1920) c269cv (c)：投資の予算の行（冷えを掛ける前）→望みと予算（ConsRegion）→吸収と株式会社の因子（ConsTerms）の順に同じ州×月の値を受け、掛け算を 1 つずつ外した時の建った量（min(望み, 予算)）と比べる。
    internal static void CapvanBudget(World w, Region r, double budgetPreChill)
    {
        if (!Tg.Capvan || w.WarmupFrozen) return;
        var s = CvCns.GetValue(r, _ => new CvCn());
        s.PreChill = budgetPreChill; s.Ready = false;
    }

    internal static void CapvanConsRegion(World w, Region r, double desiredUnits, double budgetUnits, double unitMoney, double plannedUnits)
    {
        if (!Tg.Capvan || w.WarmupFrozen) return;
        var s = CvCns.GetValue(r, _ => new CvCn());
        s.Desired = desiredUnits; s.BudgetU = budgetUnits; s.UnitMoney = unitMoney; s.Planned = plannedUnits; s.Ready = true;
    }

    internal static void CapvanConsTerms(World w, Region r, double joint, double absorb)
    {
        if (!Tg.Capvan || w.WarmupFrozen) return;
        if (!CvCns.TryGetValue(r, out var s) || !s.Ready) return;
        s.Ready = false;
        var a = CvWorlds.GetValue(w, _ => new CvWorld()).Acc[r.Tier == RegionTier.Colonial ? 1 : 0];
        double u = s.UnitMoney, d = s.Desired, bu = s.BudgetU, built = s.Planned, pre = s.PreChill / u;
        if (!(u > 0) || !double.IsFinite(d) || !double.IsFinite(bu) || !double.IsFinite(built)) { a[CvCnSkipN] += 1; return; }
        a[CvCnMonths] += 1; a[CvCnDesired] += d * u; a[CvCnBuilt] += built * u;
        if (r.SeizureChill > 0) a[CvCnChillN] += 1;
        if (!double.IsFinite(pre) || !(absorb > 0) || !double.IsFinite(absorb) || !(joint > 0) || !double.IsFinite(joint)) { a[CvCnSkipN] += 1; return; }
        a[CvCnLostChill] += (Math.Min(d, pre) - built) * u;
        a[CvCnLostAbsorb] += (Math.Min(d / absorb, bu) - built) * u;
        a[CvCnLostJoint] += (Math.Min(d / joint, bu) - built) * u;
        a[CvCnLostAll] += (Math.Min(d / (absorb * joint), pre) - built) * u;
    }

    /// <summary>(1920) c269cv 〈在庫あり〉＝投入のどれかが配り率 0 かつ州の在庫が正（既存の lockInputBlockedN と同じ式）。</summary>
    static bool CvStockBlocked(Region r, Producer p)
    {
        foreach (var inp in p.Inputs)
        {
            if ((uint)inp.GoodId >= (uint)r.Markets.Length) continue;
            var m = r.Markets[inp.GoodId];
            if (m.LastRation.Value == 0 && m.Stock > 0) return true;
        }
        return false;
    }

    /// <summary>(1920) c269cv 再点火の門の時点の持ち主の予算＝月の頭の貯蓄（EconomyStep.cs:762）・投資家の層は投資の枠を引いた後（:778）。反乱の武器の払い（:1178）は引かない＝小さい差。</summary>
    static double CvGateBudget(Region r, Coefficients c, int owner)
    {
        double gb = r.Pops[owner].Savings.Value;
        if (owner == r.InvestorPopIndex && r.CapitalEnabled && c.MachineGoodId < r.Markets.Length && c.CementGoodId < r.Markets.Length) gb = c.IndInvestmentFrac.Remaining(gb);
        return gb;
    }

    /// <summary>受け口（PreEconomy の頭＝州の清算の前・前の月の終わりの欄を読む）。</summary>
    static void CapvanMonth(World w, Region r)
    {
        if (!Tg.Capvan || w.WarmupFrozen) return;
        var a = CvWorlds.GetValue(w, _ => new CvWorld()).Acc[r.Tier == RegionTier.Colonial ? 1 : 0];
        var c = w.Coef;
        a[CvMonths] += 1;
        bool stateReg = false;
        foreach (var p in r.Producers) if (w.StateUnitsOf(p, r) > 0) { stateReg = true; break; }
        double seatP = double.NaN;   // (1757) 席の値段 P（州の月に 1 回・席の工場が出た時だけ）
        double hMonth = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        // (1787) 州×財の信号：代金を載せた後の儲け π（CvProds の控えは下の周回で 0 へ戻す前に読む）を FactoryEquipment.SignalAdd で集め、SignalExcess で e を出す
        var cv = CvWorlds.GetValue(w, _ => new CvWorld());
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.SignalCounts(p, c, r.SlotsPlaced)) continue;
            double pi = p.LastRevenue - p.LastCost;
            if (CvProds.TryGetValue(p, out var q0) && q0.Any) pi = (p.LastRevenue - q0.BkRev) - (p.LastCost - q0.BkCost) + q0.ShRev - q0.ShCost;
            if (double.IsNaN(seatP)) seatP = FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(r, c) * (1.0 + c.ConstructionLaborWageFrac);
            if (cv.Cells[p.GoodId].N == 0) cv.Touched.Add(p.GoodId);
            FactoryEquipment.SignalAdd(ref cv.Cells[p.GoodId], p, pi);
        }
        foreach (int g in cv.Touched)
        {
            ref var cell = ref cv.Cells[g];
            double e = FactoryEquipment.SignalExcess(in cell, seatP, hMonth);
            if (!double.IsNaN(e))
            {
                a[CvSigCellN] += 1; a[CvSigSeats] += cell.Seats; a[CvSigFill] += cell.FillSeats; a[CvSigProfit] += cell.Profit;
                a[CvSigWant] += e > 0 ? e : 0.0; a[CvSigNet] += e; if (e < 0) a[CvSigBelowN] += 1;
            }
            cell = default;
        }
        cv.Touched.Clear();
        foreach (var p in r.Producers)
        {
            {   // (1787) 国営の工場が新しく建った件数（棟の 0→1）：前の月に国営の席が無く、今の月にある（最初に見た月は数えない）
                var zb = CvProds.GetValue(p, _ => new CvProd());
                bool built = p.BuiltScale > 1e-9;
                if (zb.BuiltInit && built && !zb.BuiltPrev) a[CvStateNewN] += 1;
                zb.BuiltPrev = built; zb.BuiltInit = true;
            }
            int g = p.GoodId;
            bool gOk = g >= 0 && g < Catalog.Goods.Length;
            // (a) 資本家の作り手の損（代金を載せる前と後）
            if (!p.Bankrupt && (uint)p.OwnerPopIndex < (uint)r.Pops.Count && r.Pops[p.OwnerPopIndex].ClassId == PopClass.Capitalist)
            {
                double pOld = p.LastRevenue - p.LastCost, pNew = pOld;
                if (CvProds.TryGetValue(p, out var sh) && sh.Any) { pOld = (p.LastRevenue - sh.BkRev) - (p.LastCost - sh.BkCost); pNew = pOld + sh.ShRev - sh.ShCost; }
                int kind = p.IsRgo ? 2 : gOk && Catalog.Goods[g].Tier == GoodTier.Service ? 1 : FactoryEquipment.SeatUnits(p, c, r.SlotsPlaced) ? 0 : 3;
                if (pOld < 0) { a[CvLossOldN] += 1; a[CvLossOld0 + kind] += -pOld; if (stateReg) a[CvLossOldSt] += -pOld; }
                if (pNew < 0) { a[CvLossNewN] += 1; a[CvLossNew0 + kind] += -pNew; if (stateReg) a[CvLossNewSt] += -pNew; }
                if (pOld < 0 || pNew < 0)
                {   // (1757) 損の分け＝(mc−値段)×売れた量＋(作った量−売れた量)×mc＋残り。売れた量＝州の売れ行き（LastSold÷LastProduced）×産出・後は載せた売上÷値段を足す。
                    double mcL = 0, soldOld = 0, soldNew = 0, price0 = 0;
                    if (gOk && p.Output > 0)
                    {
                        var mk = r.Markets[g]; price0 = mk.Price;
                        mcL = EconomyStep.MineralSelfCost(p, r, c, w) + EconomyStep.InputCostPerUnit(p, r, r, c);
                        soldOld = p.Output * (mk.LastProduced > 0 ? Math.Min(1.0, mk.LastSold / mk.LastProduced) : 0.0);
                        double shipped = sh2Any(p) && price0 > 0 ? CvProds.GetValue(p, _ => new CvProd()).ShRev / price0 : 0.0;
                        soldNew = Math.Min(p.Output, soldOld + shipped);
                    }
                    if (pOld < 0) { double gap = (mcL - price0) * soldOld, uns = (p.Output - soldOld) * mcL; a[CvGapOld] += gap; a[CvUnsoldOld] += uns; a[CvResidOld] += -pOld - gap - uns; }
                    if (pNew < 0) { double gap = (mcL - price0) * soldNew, uns = (p.Output - soldNew) * mcL; a[CvGapNew] += gap; a[CvUnsoldNew] += uns; a[CvResidNew] += -pNew - gap - uns; }
                }
                // (1757) 儲けの信号の候補 s＝(売上−費用)÷(席×席の値段)（席の道の工場だけ）と、平滑あり sm・ハードル h・前の月との振れ
                if (kind == 0 && p.Scale > 0)
                {
                    if (double.IsNaN(seatP)) seatP = FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(r, c) * (1.0 + c.ConstructionLaborWageFrac);
                    if (seatP > 0)
                    {
                        var z2 = CvProds.GetValue(p, _ => new CvProd());
                        double den = p.Scale * seatP, sv = (p.LastRevenue - p.LastCost) / den;
                        double sm = z2.SInit ? PoliticalQuantities.Toward(z2.SmPrev, sv, c.FactoryMarginSmoothing) : sv;
                        a[CvSN] += 1; a[CvSSeats] += p.Scale; a[CvSProfit] += p.LastRevenue - p.LastCost; a[CvSDen] += den;
                        a[CvHSum] += hMonth; if (sv > hMonth) a[CvSAboveH] += 1; if (sm > hMonth) a[CvSSmAboveH] += 1;
                        if (z2.SInit) a[CvSwingN] += 1;
                        z2.SmPrev = sm; z2.SInit = true;
                    }
                }
            }
            if (CvProds.TryGetValue(p, out var z)) { z.ShRev = z.ShCost = z.BkRev = z.BkCost = 0; z.Any = false; }
            if (!gOk) continue;
            // (c) 値段＜本当の限界費用
            if (!p.Bankrupt && p.Output > 0)
            {
                double price = r.Markets[g].Price;
                double trueMc = EconomyStep.MineralSelfCost(p, r, c, w) + EconomyStep.InputCostPerUnit(p, r, r, c);
                bool belowTrue = price < trueMc, belowRaw = price < p.MarginalCost;
                a[CvPm] += 1;
                if (belowTrue) { a[CvBelowTrue] += 1; a[CvBelowTrueOut] += p.Output * price; }
                if (belowRaw) a[CvBelowRaw] += 1;
                if (belowTrue != belowRaw) a[CvMismatch] += 1;
            }
            // (d) 錠の月
            if (CvIsLockGood(g) && p.Output == 0 && p.DesiredOutput > 0)
            {
                if (p.Bankrupt) { a[CvLockBankrupt] += 1; continue; }
                a[CvLock] += 1;
                a[g == Catalog.InfrastructureId ? CvLockSewer : CvLockGas] += 1;
                if ((uint)p.OwnerPopIndex < (uint)r.Pops.Count && r.Pops[p.OwnerPopIndex].RemainingBudget <= 0) a[CvLockBudget] += 1;
                if ((uint)p.OwnerPopIndex < (uint)r.Pops.Count)
                {   // (1757) 0 の 61：再点火の門の時点の持ち主の予算（(1920) 関数 CvGateBudget へ寄せた＝同じ式）
                    if (!(CvGateBudget(r, c, p.OwnerPopIndex) > 0)) a[CvLockBudgetGate] += 1;
                }
                bool blocked = CvStockBlocked(r, p);
                if (blocked) a[CvLockBlocked] += 1;
            }
        }
        // (1920) c269cv (a) 湧いた量・(b) 錠の内訳（全ての作り手）・持ち主の貯蓄の負の深さ。月の頭に前の月の終わりの欄だけを読む（エンジンの局所変数は受け取らない）。
        bool slotsOn = FactoryEquipment.SlotsActive(c, r);
        foreach (var p in r.Producers)
        {
            int g = p.GoodId;
            var zl = CvProds.GetValue(p, _ => new CvProd());
            if (g < 0 || g >= Catalog.Goods.Length) { zl.StkRun = 0; continue; }
            if (p.Output > 0)
            {
                double pv = p.Output * r.Markets[g].Price;
                a[CvOut] += pv; if (p.Inputs.Count > 0) a[CvOutInp] += pv;
                a[CvSpawn] += p.Output * (1.0 - p.LastInputFill) * r.Markets[g].Price;
            }
            if (!(p.Inputs.Count > 0 && p.Output == 0 && !p.Bankrupt && Discovery.Gate(r, p) > 0)) { zl.StkRun = 0; continue; }
            bool seat0 = slotsOn && p.Scale == 0 && FactoryEquipment.Eligible(p);
            bool hasOwner = (uint)p.OwnerPopIndex < (uint)r.Pops.Count;
            int k;
            if (!seat0 && !(p.DesiredOutput > 0)) k = 1;
            else if (!hasOwner) k = seat0 ? 5 : 2;
            else { bool b0 = !(CvGateBudget(r, c, p.OwnerPopIndex) > 0); k = seat0 ? (b0 ? 6 : 7) : (b0 ? 3 : 4); }
            bool stk = CvStockBlocked(r, p);
            zl.StkRun = stk ? zl.StkRun + 1 : 0;
            for (int s = 0; s < 2; s++)
            {
                if (s == 1 && g != Catalog.InfrastructureId) break;
                int o = s == 0 ? CvLk0 : CvLkSw0;
                a[o] += 1; a[o + k] += 1;
                if (stk) { a[o + 7 + k] += 1; if (zl.StkRun >= 2) a[o + 15] += 1; }
            }
            if (hasOwner)
            {
                var op = r.Pops[p.OwnerPopIndex]; double sv = InvfinSav(op);
                if (sv < 0 && op.Size > 0) { a[CvNegCandN] += 1; a[CvNegCandSum] += -sv / op.Size; }
            }
        }
        foreach (var cp in r.Pops)
        {
            if (cp.ClassId != PopClass.Capitalist) continue;
            double sv = InvfinSav(cp);
            if (sv < 0 && cp.Size > 0) { a[CvCapNegN] += 1; a[CvCapNegSum] += -sv / cp.Size; }
        }
        // (b) 前の月の建設の払いと、資本家の層の払いの全体
        if (CvPends.TryGetValue(r, out var pend))
        {
            if (pend.Cost > 0) a[CvConsMonths] += 1;
            a[CvCons] += pend.Cost; a[CvConsBuilt] += pend.Built; pend.Built = pend.Cost = 0;
        }
        int ip = r.InvestorPopIndex;
        if (ip >= 0 && ip < r.Pops.Count) a[CvPaidAll] += r.Pops[ip].PaidPerMonth.Value;
    }

    static bool sh2Any(Producer p) => CvProds.TryGetValue(p, out var q) && q.Any;

    /// <summary>四半期の末：挙げた国は毎四半期・全ての国は年末に、積んだ月のある層の 1 行。書いた後に和を 0 へ戻す（書かない四半期は持ち越す）。</summary>
    static void CapvanTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Capvan || !Wants("capvan_s")) return;
        bool yearEnd = q % Calendar.QuartersPerYear == Calendar.QuartersPerYear - 1;
        var sk = CvSinks.GetValue(sim, _ => new CvSink());
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var nat in sim.Nations)
        {
            var w = nat.World;
            if (!CvWorlds.TryGetValue(w, out var cv)) continue;
            if (!(yearEnd || IsPicked(w, S(w)))) continue;
            for (int t = 0; t < 2; t++)
            {
                var a = cv.Acc[t];
                if (!(a[CvMonths] > 0)) continue;
                sk.W ??= Open("capvan", seed);
                if (!sk.Header) { sk.W.WriteLine(CapvanHeaderText); sk.Header = true; }
                sk.W.WriteLine(I(q) + "\t" + I(w.Year) + "\t" + I(S(w).Uid) + "\t" + NameOf(w) + "\t" + (t == 0 ? "home" : "colonial") + "\t" + string.Join('\t', a.Select(F)));
                System.Array.Clear(a);
            }
        }
    }

    static void CapvanClose(MultiNationSim sim) { if (CvSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
