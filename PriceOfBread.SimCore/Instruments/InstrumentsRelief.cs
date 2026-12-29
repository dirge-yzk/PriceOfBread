namespace PriceOfBread.SimCore;

// (2277) 月初の給付の中身の表 relief_s（読むだけ・年の末に 1 度・挙げた国×州×階級。本国の州も入る）。助走の月は数えない。
// year＝積んだ月の年（折りの時には盤の年が進んでいる＝1 を引く・popyear_s などの年末の表と同じ札）。
// お金の列は、その州がその国に居た月（months）の月ごとの額の和（自国の通貨）＝months で割ると月の額。州が国を移ると、移る前の月の分は捨てる（通貨が違う）。
//   bill＝食の代金 C・held＝手持ち S（貯蓄−この月の頭に取る税の請求・0 以上）・shortfall＝max(0,C−S)（届きを掛ける前・階級の中の層ごとに足す）。
//   claimPoor＋claimUnemployment＋claimPension＝請求の和（届きを掛けた後）：手持ちで足りない分／失業保険の段が足す分／年金の段が足す分。askedTimesRate＝請求×支払い率で組んだ額（(2343) 列 paid から改名・値は同じ。払いの証拠ではない＝実の払いは fiscal_s の台帳 ledgerWelfarePerMonth・ledgerPensionPerMonth で読む＝薬代を含む）。
//   reachSum＝届き（直に治める割合×行政の足り具合）の月の和。兵士の層は受け手でない＝行を出さない。
public static partial class Instruments
{
    internal const string ReliefHeaderText = "year\tnation\tregion\ttier\tclassId\tclassName\tmonths\treachSum\tpopMonthsK\tbill\theld\tshortfall\tclaimPoor\tclaimUnemployment\tclaimPension\taskedTimesRate";
    const int RfPop = 0, RfBill = 1, RfHeld = 2, RfShort = 3, RfPoor = 4, RfUnemp = 5, RfPension = 6, RfAskedTimesRate = 7, RfCols = 8;
    sealed class ReliefAcc { public World? Owner; public int Months; public double Reach; public readonly double[,] V = new double[NC, RfCols]; public readonly string[] Name = new string[NC]; public double[] Bill = []; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ReliefAcc> ReliefAccs = new();

    static int RfClass(Pop p) => (uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1;

    /// <summary>月初の請求を出した直後（借り・切り下げ・払いの前）＝Fiscal.Relief が見たのと同じ盤。食の代金は同じ EconomyStep.FoodBills を呼び直して控える・これから取る税は計画に持たせた同じ請求の表で引く。</summary>
    internal static void ReliefMonth(World w, Fiscal.ReliefPlan plan)
    {
        if (w.WarmupFrozen || !w.FiscalEnabled || !Wants("relief_s")) return;
        int pi = 0, ri = 0;   // plan の並びは州の順×層の順
        foreach (var r in w.Regions)
        {
            var tax = plan.Taxes?.ByRegion[ri++];
            var a = ReliefAccs.GetValue(r, static _ => new ReliefAcc());
            if (!ReferenceEquals(a.Owner, w)) { a.Owner = w; a.Months = 0; a.Reach = 0; System.Array.Clear(a.V); }
            double reach = Politics.RegionStateReach(r);
            a.Months++; a.Reach += reach;
            if (a.Bill.Length < r.Pops.Count) a.Bill = new double[r.Pops.Count];
            EconomyStep.FoodBills(r, w, w.Coef, a.Bill, out _, tax);
            for (int k = 0; k < r.Pops.Count; k++)
            {
                var p = r.Pops[k]; if (p.IsSoldier) continue;
                int i = RfClass(p); a.Name[i] ??= p.ClassName;
                double bill = a.Bill[k], held = System.Math.Max(0, p.Savings.AtLeastZero - (tax is null ? 0 : tax[k])), lack = System.Math.Max(0, bill - held);
                a.V[i, RfPop] += p.Size; a.V[i, RfBill] += bill; a.V[i, RfHeld] += held; a.V[i, RfShort] += lack;
                if (pi >= plan.Pops.Count || !ReferenceEquals(plan.Pops[pi], p)) continue;
                double poor = lack * reach;
                a.V[i, RfPoor] += poor; a.V[i, RfUnemp] += plan.Welfare[pi] - poor; a.V[i, RfPension] += plan.Pension[pi]; pi++;
            }
        }
    }

    /// <summary>支払い率が決まった後：計画の順に、払う額（請求×支払い率）を控える。</summary>
    internal static void ReliefPaid(World w, Fiscal.ReliefPlan plan, double payRate)
    {
        if (plan.Empty || !Wants("relief_s")) return;
        int pi = 0;
        foreach (var r in w.Regions)
        {
            if (!ReliefAccs.TryGetValue(r, out var a)) continue;
            foreach (var p in r.Pops)
            {
                if (pi >= plan.Pops.Count) return;
                if (!ReferenceEquals(plan.Pops[pi], p)) continue;
                a.V[RfClass(p), RfAskedTimesRate] += (plan.Welfare[pi] + plan.Pension[pi]) * payRate; pi++;
            }
        }
    }

    /// <summary>この年の州の積算（行＝階級・列＝popMonthsK から）と月の数。積算が無ければ null。</summary>
    internal static (double[,] V, int Months)? ReliefRaw(Region r) => ReliefAccs.TryGetValue(r, out var a) ? (a.V, a.Months) : null;

    static void ReliefFold(Sink sk, ulong seed, World w, int q, bool picked, bool yearEnd)
    {
        if (!yearEnd || !Wants("relief_s")) return;
        string I(int x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var r in w.Regions)
        {
            if (!ReliefAccs.TryGetValue(r, out var a) || !ReferenceEquals(a.Owner, w) || a.Months == 0) continue;
            if (picked)
                for (int i = 0; i < NC; i++)
                {
                    if (!(a.V[i, RfPop] > 0)) continue;
                    if (!sk.ReliefHeader) { (sk.Relief ??= Open("relief", seed)).WriteLine(ReliefHeaderText); sk.ReliefHeader = true; }
                    var row = new string[RfCols]; for (int k = 0; k < RfCols; k++) row[k] = F(a.V[i, k]);
                    sk.Relief!.WriteLine(I(w.Year - 1) + "\t" + NameOf(w) + "\t" + r.Name + "\t" + r.Tier + "\t" + I(i) + "\t" + (a.Name[i] ?? "") + "\t" + I(a.Months) + "\t" + F(a.Reach) + "\t" + string.Join('\t', row));
                }
            a.Months = 0; a.Reach = 0; System.Array.Clear(a.V);
        }
    }
}
