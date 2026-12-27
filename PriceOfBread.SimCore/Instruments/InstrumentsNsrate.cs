namespace PriceOfBread.SimCore;

// (1980) c284nv 計器 nsrate_s：器の外（RGO・採掘・置く前の州）の国営の候補ごとに、同じ盤面で旧の率（同じ POP の相手の減りを引かない・w0＝0 で旧の取り分 0）と
// 新の率（エンジンの取り分の式 fraction＝W＞Eps ? 重み÷W : 1÷数 で B と相手の両方の前と後を数え、相手の減りの価値を引く）を 1 行に書く（事前登録 measurements/m1980_20261217_prereg_nv.txt §1 ③）。
// 計器は SelfPlay の率の関数を呼ばない：州の作り手を自分で 1 周して W・WV・V・m を数え、旧の式と新の式を自分で書く。v と ΔS・T0 は盤面の読みの口（MineralSelfCost・InputCostPerUnit・ProfitFactor・NonSeatScaleTarget）を呼ぶ。
// 行を書くのは旧の率＞0 か新の率＞0 か w0≦Eps の候補だけ。表を選ばない時は何も数えない・溜めない。力学の値を書かない・乱数を引かない。
public static partial class Instruments
{
    internal const string NsrateHeaderText = "quarter\tyear\tnationUid\tnation\tregion\tgood\trgo\teligible\tscale\tbuiltScale\tdS\tt0\tm\twOther\tvB\tvBar\tfallback\toldRate\tnewRate";

    internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, List<string>> NsrateRows = new();   // 試験 R1 が読む

    // 州ごとの集め（腕の前の反証役の中 1 の (a)）：州の 1 周の初めに NsrateRegion が印を消し、最初の候補で州の作り手を 1 周して POP ごとの W・WV・V・m を溜める。
    // 候補ごとの数えは候補の分だけになる（州×四半期で作り手の 1 周は 1 回）。POP ごとの足す順は前の形（候補ごとに州を 1 周）と同じ＝値は同じ。
    sealed class NsrateAgg { public Region? Rg; public double[] W = [], WV = [], V = []; public int[] M = []; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, NsrateAgg> NsrateAggs = new();

    /// <summary>TryBuildFacility の州の 1 周の初めに呼ぶ：その州の集めを消す（作り手は州の候補の環の中で変わらない）。</summary>
    internal static void NsrateRegion(World w, Region rg)
    {
        if (!Wants("nsrate_s")) return;
        NsrateAggs.GetOrCreateValue(w).Rg = null;
    }

    /// <summary>(2020) c291ns 器の外の作り手の 1 人あたりの月の付加価値 v（エンジン UtilityAgent.NonSeatValue と同じ式＝頭数の控えが正の枝は能力÷頭数×前の月の投入の充足 LastInputFill・控えが 0 の枝は Productivity×発見の門）。試験から呼ぶ口。</summary>
    internal static double NsrateV1(World w, Region rg, Coefficients c, Producer q)
    {
        if (q.Bankrupt || q.GoodId < 0 || q.GoodId >= rg.Markets.Length) return 0.0;
        double price = rg.Markets[q.GoodId].Price;
        double materials = EconomyStep.InputCostPerUnit(q, rg, rg, c), mc = EconomyStep.MineralSelfCost(q, rg, c, w) + materials;
        double ph = q.HeadsLastMonth > 0 ? q.Capacity / q.HeadsLastMonth * q.LastInputFill : q.Productivity * Discovery.Gate(rg, q);
        double v = ph * EconomyStep.ProfitFactor(q, price, mc, materials, c) * (price - mc);
        return double.IsFinite(v) && v > 0 ? v : 0.0;
    }

    /// <summary>候補 <paramref name="pr"/>（席の道でない）の旧と新の率を数え、書く行なら溜める（四半期の末に <see cref="NsrateFold"/> が書く）。</summary>
    internal static void NsrateRow(World w, Region rg, Producer pr)
    {
        if (!Wants("nsrate_s")) return;
        var c = w.Coef;
        int lp = pr.LaborPopIndex;
        if (lp < 0 || lp >= rg.Pops.Count || pr.GoodId < 0 || pr.GoodId >= rg.Markets.Length) return;
        bool Member(Producer q) => q.LaborPopIndex == lp && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q));
        if (!Member(pr)) return;
        double V1(Producer q) => NsrateV1(w, rg, c, q);
        double seatP = FactoryEquipment.BundlesPerSlot(pr, c) * EconomyStep.BundleCost(rg, c) * (1.0 + c.ConstructionLaborWageFrac);
        if (!(seatP > 0)) return;
        double h = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        double unitP = FactoryEquipment.SeatsOfBundles(pr, c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(pr.GoodId).Cost / EconomyStep.BundleRef(c)) * seatP;
        double u = FactoryEquipment.UnitSeats(pr, c, rg.SlotsPlaced);
        double ds = u, s0 = pr.Scale, rk = 1.0;
        bool elig = FactoryEquipment.Eligible(pr);
        if (!elig)
        {
            var (_, f1s, t0s, k) = UtilityAgent.NonSeatScaleTarget(w, rg, pr, u);
            ds = Math.Max(0.0, f1s - t0s); s0 = t0s;
            rk = k + h > 0 ? k / (k + h) : 0.0;
        }
        var ag = NsrateAggs.GetOrCreateValue(w);
        if (!ReferenceEquals(ag.Rg, rg))
        {
            int np = rg.Pops.Count;
            if (ag.W.Length < np) { ag.W = new double[np]; ag.WV = new double[np]; ag.V = new double[np]; ag.M = new int[np]; }
            System.Array.Clear(ag.W); System.Array.Clear(ag.WV); System.Array.Clear(ag.V); System.Array.Clear(ag.M);
            foreach (var q in rg.Producers)
            {
                int lq = q.LaborPopIndex;
                if (lq < 0 || lq >= np) continue;
                if (Catalog.IsLaborGood(q.GoodId) || FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) || (q.Bankrupt && FactoryEquipment.Eligible(q))) continue;
                double wq = q.LaborWeight * q.Scale;
                double vq = V1(q);
                ag.W[lq] += wq; ag.WV[lq] += wq * vq;
                if (EconomyStep.SleepState(rg, q, c) != 1) { ag.V[lq] += vq; ag.M[lq]++; }
            }
            ag.Rg = rg;
        }
        double sumW = ag.W[lp], sumWV = ag.WV[lp], sumV = ag.V[lp]; int m = ag.M[lp];
        double vB = V1(pr), n = rg.Pops[lp].Size;
        double a = pr.LaborWeight * s0, w0 = sumW + pr.LaborWeight * (s0 - pr.Scale), d = pr.LaborWeight * ds;
        // 旧の式（5d290c6af の NonSeatMarginalRate）
        double den = w0 + d;
        double dfOld = den > 0 ? (a + d) / den - (w0 > 0 ? a / w0 : 0.0) : 0.0;
        double dvOld = dfOld > 0 ? n * dfOld * vB * rk : 0.0;
        if (!double.IsFinite(dvOld)) dvOld = 0.0;
        // 新の式（エンジンの取り分の式の写し・Eps＝1e-9）
        const double eps = 1e-9;
        double wo = sumW - pr.LaborWeight * pr.Scale, wvo = sumWV - pr.LaborWeight * pr.Scale * vB, vo = sumV - vB;
        double f0 = w0 > eps ? a / w0 : 1.0 / m, f1 = w0 + d > eps ? (a + d) / (w0 + d) : 1.0 / m;
        double lost = (w0 > eps ? wvo / w0 : vo / m) - (w0 + d > eps ? wvo / (w0 + d) : vo / m);
        double dvNew = n * ((f1 - f0) * vB - lost) * rk;
        if (!double.IsFinite(dvNew)) dvNew = 0.0;
        double oldRate = (dvOld - h * unitP) / unitP, newRate = (dvNew - h * unitP) / unitP;
        bool fb = !(w0 > eps);
        if (!(oldRate > 0 || newRate > 0 || fb)) return;
        double vBar = f1 - f0 > 0 ? lost / (f1 - f0) : double.NaN;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        NsrateRows.GetOrCreateValue(w).Add(string.Join('\t', I(w.Year), I(S(w).Uid), NameOf(w), I(w.Regions.IndexOf(rg)), Catalog.Goods[pr.GoodId].Name,
            pr.IsRgo ? "1" : "0", elig ? "1" : "0", F(pr.Scale), F(pr.BuiltScale), F(ds), F(s0), I(m), F(wo), F(vB), F(vBar), fb ? "1" : "0", F(oldRate), F(newRate)));
    }

    static void NsrateFold(Sink sk, ulong seed, World w, int q)
    {
        if (!NsrateRows.TryGetValue(w, out var rows) || rows.Count == 0) return;
        sk.Nsrate ??= Open("nsrate", seed);
        if (!sk.NsrateHeader) { sk.Nsrate.WriteLine(NsrateHeaderText); sk.NsrateHeader = true; }
        string qs = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var r in rows) sk.Nsrate.WriteLine(qs + "\t" + r);
        rows.Clear();
    }
}
