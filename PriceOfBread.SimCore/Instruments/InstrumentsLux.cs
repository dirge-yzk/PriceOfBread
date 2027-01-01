namespace PriceOfBread.SimCore;

// (2242) c347lx 贅沢の割り当ての中身の表 lux_s（読むだけ・四半期×国×階級。挙げた国だけ。同じ階級の層が州に 2 つあった・非有限が出た・欲しい額の和が割り当てと合わない月があった国は、挙げていなくても出す）。
//   右端の shipCut＝その見込みで割り当てが実際に細った額（引かない割り当て−引いた割り当て・どちらも 0 で止めた後・贅沢の財が在る州だけ）。その左の shipDue＝割り当てが引いた、商船の代金と乗組の賃金の見込み（払い手の層だけ・実の払いは trnation_s の shipPaidPerYear と crewPaidPerYear）。
// お金の列は 3 か月×州の和（自国の通貨）＝3 で割ると月の額。…Months の列は州×月の数。助走の月は数えない。積算は州ごと（州が国を移ると、その四半期の分は移った先の国の行に入る）。
//   割り当ての側（EconomyStep.ResidualLambda）：earned＝先月の手取り・tax・port・needPaid・construction（発注の見込み）・conGap（建てたいが予算で切られた額）・debtRead（月の頭の借り＝並べるだけ・割り当ては読まない）・allot・cutNegative。
//   注文の側（消費の周）：luxWanted＝欲しい額・luxCutByCash＝うち手元のお金（翌月の食の代金を残した余り）で切れた額・luxOrdered＝注文した額・luxPaid＝払った額。
//   別の口：billRepaid＝清算の頭で実際に返した額（CearnBillSettle と同じ所）・billLeftMonthSum＝返した後の残高を毎月足した和（CearnImportHead と同じ所）・billLeftEnd＝四半期の末の残高・portPaid＝港へ実際に払った額（MultiNationSim）。
//   見込みの当たり：needActual＝その月に必需（残りで買う財のほか全部）へ実際に払った額（needPaid＝見込みと並べる）・taxTaken＝この月の頭の徴収が実際に取った額（税＋領主の取り分＋十分の一税・徴税の環の中で控える＝割り当てが引いた tax と同じ請求。割り当ての口を通らない）。
//   allotNoGood＝贅沢の財が 1 つも無い州の割り当て（買う物が無い）・wantGapMonths＝欲しい額の和が割り当てと合わない州×月（贅沢の財が在る州だけ）。
public static partial class Instruments
{
    internal const string LuxHeaderText = "year\tquarter\tnation\tclassId\tclassName\tpopMonths\tearned\ttax\tport\tneedPaid\tconstruction\tconGap\tdebtRead\tallot\tcutNegative\tbillRepaid\tbillLeftMonthSum\tbillLeftEnd\tportPaid\tluxWanted\tluxCutByCash\tluxOrdered\tluxPaid\tallotNoGood\tsavingsStockSum\tpopXZeroMonths\tpopDupMonths\twantGapMonths\tnonFiniteMonths\tneedActual\ttaxTaken\tshipDue\tshipCut";
    const int LuxCols = 28, LuxDup = 21, LuxGap = 22, LuxNan = 23, LuxNeedAct = 24, LuxTaxTaken = 25, LuxShipDue = 26, LuxShipCut = 27;
    sealed class LuxAcc { public readonly double[,] V = new double[NC, LuxCols]; public readonly string[] Name = new string[NC]; public readonly double[] MonAllot = new double[NC], MonWant = new double[NC], TaxNow = new double[NC]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, LuxAcc> LuxAccs = new();

    static int LuxClass(Pop p) => (uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1;

    /// <summary>先月の〈割り当て＝欲しい額の和〉を確かめて閉じる。</summary>
    static void LuxCloseMonth(LuxAcc a)
    {
        for (int i = 0; i < NC; i++)
        {
            if (!(System.Math.Abs(a.MonAllot[i] - a.MonWant[i]) <= 1e-9 * a.MonAllot[i])) a.V[i, LuxGap]++;
            a.MonAllot[i] = a.MonWant[i] = 0;
        }
    }

    /// <summary>州の月の頭（割り当ての前）。助走の月は積算を作らない＝下の口は積算の在る州だけに足す。</summary>
    internal static void LuxMonth(World w, Region r)
    {
        if (w.WarmupFrozen || !Wants("lux_s")) return;
        LuxCloseMonth(LuxAccs.GetValue(r, static _ => new LuxAcc()));
    }

    internal static void LuxPop(Region r, Pop p, double earned, double tax, double port, double needPaid, double construction, double conGap, double unitCost, double before, bool dup, double ship)
    {
        if (!LuxAccs.TryGetValue(r, out var a)) return;
        int i = LuxClass(p); a.Name[i] ??= p.ClassName;
        double x = before > 0 ? before : 0;
        void S(int col, double v) => a.V[i, col] += v;
        S(0, 1); S(1, earned); S(2, tax); S(3, port); S(4, needPaid); S(5, construction); S(6, conGap); S(7, p.Debt.Value); S(8, x); S(9, before < 0 ? -before : 0);
        S(LuxShipDue, ship); S(LuxShipCut, unitCost > 0 ? LuxuryResidual.Allot(before + ship) - x : 0); S(18, unitCost > 0 ? 0 : x); S(19, p.Savings.Value); S(20, p.Size > 0 && !(x > 0) ? 1 : 0); S(LuxDup, dup ? 1 : 0); S(LuxNan, double.IsFinite(before) && double.IsFinite(unitCost) ? 0 : 1);
        if (unitCost > 0) a.MonAllot[i] += x;
        S(LuxTaxTaken, a.TaxNow[i]); a.TaxNow[i] = 0;   // この月の頭に取った額をこの月の行へ（同じ階級の 2 つ目の層は 0）
    }

    /// <summary>清算の頭で、借りのあった層が実際に返した額。</summary>
    internal static void LuxRepaid(Region r, Pop p, double back) { if (LuxAccs.TryGetValue(r, out var a)) a.V[LuxClass(p), 10] += back; }
    /// <summary>清算の頭で返した後に残った借り（返す額が 0 の月も数える）。</summary>
    internal static void LuxBillLeft(Region r) { if (LuxAccs.TryGetValue(r, out var a)) foreach (var p in r.Pops) a.V[LuxClass(p), 11] += p.Debt.Value; }
    /// <summary>四半期の末に投資家が港へ実際に払った額。</summary>
    internal static void LuxPortPaid(Region r, Pop p, double paid) { if (LuxAccs.TryGetValue(r, out var a)) a.V[LuxClass(p), 13] += paid; }
    /// <summary>贅沢の財と家事奉仕：層の欲しい額・注文した額（手元のお金で切った後）・払った額（どれも買い値）。</summary>
    internal static void LuxOrder(Region r, Pop p, double wanted, double ordered, double paid)
    {
        if (!LuxAccs.TryGetValue(r, out var a)) return;
        int i = LuxClass(p);
        a.V[i, 14] += wanted; a.V[i, 15] += wanted - ordered; a.V[i, 16] += ordered; a.V[i, 17] += paid; a.MonWant[i] += wanted;
    }

    /// <summary>必需（残りで買う財のほか）へ実際に払った額。</summary>
    internal static void LuxNeed(Region r, Pop p, double paid) { if (LuxAccs.TryGetValue(r, out var a)) a.V[LuxClass(p), LuxNeedAct] += paid; }
    /// <summary>徴税の環が層ごとに取った額を控える入れ物（計器の無い走り・lux_s を選ばない走りは null）。</summary>
    internal static double[]? LuxTaxBuffer(int pops) => On && Wants("lux_s") ? new double[pops] : null;
    /// <summary>徴税が層から実際に取った額（<paramref name="taken"/> は州の並び×POP の並び）。同じ月の割り当ての行に入る。</summary>
    internal static void LuxTax(World w, double[] taken)
    {
        if (w.WarmupFrozen) return;   // 助走の月は積算を作らない（LuxMonth と同じ）。徴収は割り当ての前＝助走の後の最初の月は、積算をここで作る
        int k = 0;
        foreach (var r in w.Regions)
        {
            var a = LuxAccs.GetValue(r, static _ => new LuxAcc());
            System.Array.Clear(a.TaxNow);
            foreach (var p in r.Pops) a.TaxNow[LuxClass(p)] += taken[k++];
        }
    }

    /// <summary>この四半期の州の積算（行＝階級・列＝LuxHeaderText の popMonths から）。積算が無ければ null。</summary>
    internal static double[,]? LuxRaw(Region r) => LuxAccs.TryGetValue(r, out var a) ? a.V : null;

    static void LuxFold(Sink sk, ulong seed, World w, int q, bool picked)
    {
        if (!Wants("lux_s")) return;
        var v = new double[NC, LuxCols]; var name = new string[NC]; bool any = false;
        foreach (var r in w.Regions)
        {
            if (!LuxAccs.TryGetValue(r, out var a)) continue;
            LuxCloseMonth(a); any = true;
            foreach (var p in r.Pops) a.V[LuxClass(p), 12] += p.Debt.Value;
            for (int i = 0; i < NC; i++) { name[i] ??= a.Name[i]; for (int k = 0; k < LuxCols; k++) v[i, k] += a.V[i, k]; }
            System.Array.Clear(a.V);
        }
        if (!any) return;
        string I(int x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (int i = 0; i < NC; i++)
        {
            if (!(v[i, 0] > 0) || (!picked && !(v[i, LuxDup] > 0) && !(v[i, LuxGap] > 0) && !(v[i, LuxNan] > 0))) continue;
            sk.Lux ??= Open("lux", seed);
            if (!sk.LuxHeader) { sk.Lux.WriteLine(LuxHeaderText); sk.LuxHeader = true; }
            var row = new string[LuxCols];
            for (int k = 0; k < LuxCols; k++) row[k] = F(v[i, k]);
            sk.Lux.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + NameOf(w) + "\t" + I(i) + "\t" + (name[i] ?? "") + "\t" + string.Join('\t', row));
        }
    }
}
