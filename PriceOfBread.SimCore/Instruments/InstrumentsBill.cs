namespace PriceOfBread.SimCore;

// 〔試しの枝 arms22/bill だけ・main へ入れない〕食の代金の割り振りの測り bill_s（読むだけ・年の末に 1 度・挙げた国×州の種類×階級。州は国の中で足す）。設計 root1225_whyhungry.md §2-2 線 2・root1225_whyhungry_method.md §5。
// 助走の月と、財政が閉じた国は数えない。year＝積んだ月の年（relief_s と同じ札）。兵士の層は受け手でない＝行を出さない（在庫を分け合う相手としては盤に入る）。
// 月初（給付の計画と同じ盤）に、層ごとに 必要 M・手持ち S・今の数え方の代金 C・案の代金 C' を控え、その月の買い物の後に、食べられなかった量 U＝FoodNeed−FoodMet と食の払いを見る。お金の列は自国の通貨の月ごとの額の和。
//   lack＝max(0,C−S)・lackPlan＝max(0,C'−S)・lackPlanIn＝lackPlan のうち S＜C の層の分。lackMonths・lackPlanMonths＝不足が正の層×月の数。
//   **条件を判じる列＝FitIn（missNowFitIn・missPlanFitIn）**：S＜C でお金が尽きた層の、U から州に物が無くて誰も食べられない分 M×(1−届く割合) を引いた量×縮めない単価（代金÷（M×届く割合））。
//     代金 C は M×届く割合 の分の費用なので、C−S を単価で割ると〈届く分のうち買えないと数えた量〉になる＝同じ物どうしの比べ（お金で届いた分だけ買えた層で、ちょうど 1）。
//   ほかの実際の側は記録だけ。Cash と Raw の単価＝その数え方の代金÷必要（Now＝C÷M・Plan＝C'÷M）＝物が足りない月は縮んだ単価。U には物が無い分も入るので、物が足りない月は正しい割り振りでも比が 1 を割る。
//   In＝S＜C の層だけ／All＝全ての層。Cash＝お金が尽きた層だけ（食の後に残った手持ちが、必要の全部を買う代金の 2% 未満＝決めた時の短い走りと同じ線）／Raw＝絞らない。
//   Full＝Cash で、縮めない単価＝州に物が無くて食べられない分も丸ごと実際に入る。
//   Fit＝Cash で、上の FitIn と同じ量と単価。Paid＝Fit と同じ量に、その層がその月に食に払った平均の単価（買えなかった層は案の単価）。
//   scarceMonths＝物が必要に届かない層×月の数・foodPaid と boughtQty＝その月に食に払った額と買えた量。
public static partial class Instruments
{
    internal const string BillHeaderText = "year\tnation\ttier\tclassId\tclassName\tlayerMonths\tpopMonthsK\tneedQty\tbill\tbillPlan\theld\tlack\tlackPlan\tlackMonths\tlackPlanMonths\tlackPlanIn\tmissQty\tmissInQty"
        + "\tmissNowCashIn\tmissPlanCashIn\tmissNowCashAll\tmissPlanCashAll\tmissNowFullIn\tmissPlanFullIn\tmissPaidIn\tmissNowRawAll\tmissPlanRawAll\tmissNowFitAll\tmissPlanFitAll\tscarceMonths\tfoodPaid\tboughtQty\tmissNowFitIn\tmissPlanFitIn";
    internal const int BlCols = 29, BlTiers = 3;
    sealed class BillAcc
    {
        public World? Owner; public bool Live; public double Fit; public Pop[] Who = [];
        public double[] Need = [], Held = [], Now = [], Plan = [], Pay = [], Qty = [];
        public readonly double[,] V = new double[NC, BlCols]; public readonly string[] Name = new string[NC];
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, BillAcc> BillAccs = new();

    /// <summary>月初：給付の計画と同じ盤で、今の割り振りと案の割り振りを控える。</summary>
    internal static void BillMonth(World w)
    {
        if (!Tg.Bill || w.WarmupFrozen || !w.FiscalEnabled) return;
        foreach (var r in w.Regions)
        {
            var a = BillAccs.GetValue(r, static _ => new BillAcc()); int np = r.Pops.Count;
            if (!ReferenceEquals(a.Owner, w)) { a.Owner = w; System.Array.Clear(a.V); }
            if (a.Who.Length < np) { a.Who = new Pop[np]; a.Need = new double[np]; a.Held = new double[np]; a.Now = new double[np]; a.Plan = new double[np]; a.Pay = new double[np]; a.Qty = new double[np]; }
            a.Fit = EconomyStep.FoodBillsTrial(r, w, w.Coef, a.Need, a.Held, a.Now, a.Plan); a.Live = true;
            for (int k = 0; k < np; k++) { a.Who[k] = r.Pops[k]; a.Pay[k] = 0; a.Qty[k] = 0; }
        }
    }

    /// <summary>食の財の買い物の 1 行：層の払いと量。</summary>
    internal static void BillFood(Region r, int k, double pay, double qty)
    {
        if (!Tg.Bill || !BillAccs.TryGetValue(r, out var a) || !a.Live) return;
        a.Pay[k] += pay; a.Qty[k] += qty;
    }

    /// <summary>州の買い物の後（貯蓄の精算の前＝手持ちは月初の買い物の予算のまま）：食べられなかった量を階級へ積む。</summary>
    internal static void BillTail(Region r)
    {
        if (!Tg.Bill || !BillAccs.TryGetValue(r, out var a) || !a.Live) return;
        a.Live = false;
        for (int k = 0; k < r.Pops.Count; k++)
        {
            var p = r.Pops[k]; if (p.IsSoldier) continue;
            if (!ReferenceEquals(a.Who[k], p)) throw new System.InvalidOperationException("bill_s：月初と買い物の後で層の並びが違う");
            double m = a.Need[k]; if (!(m > 0) && !(p.FoodNeed > 0)) continue;   // 先月の自給が足りていた農家は M＝0（代金 0）でも、今月食べられなかった量は数える
            int i = RfClass(p); a.Name[i] ??= p.ClassName;
            double[] v = BillRow(p.Size, m, a.Held[k], a.Now[k], a.Plan[k], a.Fit, System.Math.Max(0, p.FoodNeed - p.FoodMet), p.Savings.AtLeastZero - a.Pay[k], a.Pay[k], a.Qty[k]);
            for (int c = 0; c < BlCols; c++) a.V[i, c] += v[c];
        }
    }

    /// <summary>1 つの層×月の列（見出し BillHeaderText の layerMonths からの順）。size 人数・m 必要 M・s 月初の手持ち S・now 今の代金 C・plan 案の代金 C'・reach 物が必要に届く割合・miss 食べられなかった量 U・left 食の後に残った手持ち・pay と qty その月の食の払いと量。</summary>
    internal static double[] BillRow(double size, double m, double s, double now, double plan, double reach, double miss, double left, double pay, double qty)
    {
        double got = m * reach;
        double uNow = m > 0 ? now / m : 0, uPlan = m > 0 ? plan / m : 0, fNow = got > 0 ? now / got : 0, fPlan = got > 0 ? plan / got : 0, uPaid = qty > 0 ? pay / qty : fPlan;
        double fit = System.Math.Max(0, miss - m * (1 - reach));
        bool inn = s < now, cash = left < 0.02 * fNow * m;
        return [1, size, m, now, plan, s, System.Math.Max(0, now - s), System.Math.Max(0, plan - s), inn ? 1 : 0, s < plan ? 1 : 0, inn ? System.Math.Max(0, plan - s) : 0, miss, inn ? miss : 0,
            inn && cash ? miss * uNow : 0, inn && cash ? miss * uPlan : 0, cash ? miss * uNow : 0, cash ? miss * uPlan : 0, inn && cash ? miss * fNow : 0, inn && cash ? miss * fPlan : 0, inn && cash ? fit * uPaid : 0,
            miss * uNow, miss * uPlan, cash ? fit * fNow : 0, cash ? fit * fPlan : 0, reach < 1 ? 1 : 0, pay, qty, inn && cash ? fit * fNow : 0, inn && cash ? fit * fPlan : 0];
    }

    /// <summary>試験用：この年の州の積算（行＝階級・列＝layerMonths から）。</summary>
    internal static double[,]? BillRaw(Region r) => BillAccs.TryGetValue(r, out var a) ? a.V : null;

    static void BillFold(Sink sk, ulong seed, World w, bool picked, bool yearEnd)
    {
        if (!yearEnd || !Tg.Bill) return;
        var sum = new double[BlTiers, NC, BlCols]; var name = new string?[NC];
        foreach (var r in w.Regions)
        {
            if (!BillAccs.TryGetValue(r, out var a) || !ReferenceEquals(a.Owner, w)) continue;
            for (int i = 0; i < NC; i++) { name[i] ??= a.Name[i]; for (int c = 0; c < BlCols; c++) sum[(int)r.Tier, i, c] += a.V[i, c]; }
            System.Array.Clear(a.V);
        }
        if (!picked) return;
        string I(int x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (int t = 0; t < BlTiers; t++)
            for (int i = 0; i < NC; i++)
            {
                if (!(sum[t, i, 0] > 0)) continue;
                if (sk.Bill is null) { sk.Bill = Open("bill", seed); sk.Bill.WriteLine(BillHeaderText); }
                var row = new string[BlCols]; for (int c = 0; c < BlCols; c++) row[c] = F(sum[t, i, c]);
                sk.Bill.WriteLine(I(w.Year - 1) + "\t" + NameOf(w) + "\t" + (RegionTier)t + "\t" + I(i) + "\t" + (name[i] ?? "") + "\t" + string.Join('\t', row));
            }
    }
}
