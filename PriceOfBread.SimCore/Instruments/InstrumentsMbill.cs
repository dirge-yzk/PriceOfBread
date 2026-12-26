namespace PriceOfBread.SimCore;

/// <summary>商人の荷の借りの表 mbill_s（州×年の 1 行）。力学の値を 1 つも書かない・乱数を引かない。
/// 額はどれも、その月の清算の頭で出した〈商人の翌月の食の代金〉で割って〈何か月分か〉にし、商人の人数を掛けて足す＝通貨の違う額を足さない。代金が 0 の月は額の列に数えない（foodMonthsK が分母）。
/// 飢えの深さ＝((床−充足)÷床)^指数×人数＝飢えの死の式（Simulation の人口の歩）と同じ形。</summary>
public static partial class Instruments
{
    /// <summary>months＝月の数・merchK popK＝人数の月ごとの和・foodMonthsK＝食の代金が正の月の商人・savF backF leftF cargoF＝返す前の貯蓄・返した額・返した後に残る借り・新しい荷の代金・otherF＝食以外の払い（どれも食の代金の何か月分×人）・
    /// leftMonths leftK over6K＝返し残した月の数・その商人・残りが 6 か月分を超える商人・noCargoK＝新しい荷が食の代金の 1% に届かない商人・ableK billCutK＝返す前の貯蓄は翌月の食の代金以上なのに翌月の頭で代金に届かない商人と、うち返しの後の残りが代金に届かない商人・priceK＝そのうち見積った代金は残っていた（値段が動いた）商人・
    /// starve billStarve＝商人の飢えの深さと、うち返しが割った分・priceStarve＝そのうち値段が動いた分・workerK workerStarve＝工場労働者の人数と飢えの深さ・priceGold＝1 人の食の代金（金建て）の月ごとの和・
    /// payableK＝返し残した商人のうち、返す前の貯蓄は借りに足りた商人（貯蓄の全部から返す形なら返し切れて、次の荷の枠は上限なし）・payableFullK shortFullK＝枠の 98% 以上まで買った商人（payableK の側と、貯蓄が借りに足りない側）・
    /// gateK gateW＝商人への入りが開いている四半期の商人と、×入りに掛かる元手の効き・gateHeldW gateShopW＝借り D から返し残した分を除いた時の効きと、D を店に残る商人の荷の値打ち（今の値段・借りまで）に替えた時の効き。</summary>
    internal const string MbillHeaderText = "year\tnation\tregion\ttier\tmonths\tmerchK\tpopK\tfoodMonthsK\tsavF\tbackF\tleftF\tcargoF\totherF\tleftMonths\tleftK\tover6K\tnoCargoK\tableK\tbillCutK\tpriceK\tstarve\tbillStarve\tpriceStarve\tworkerK\tworkerStarve\tpriceGold\tpayableK\tpayableFullK\tshortFullK\tgateK\tgateW\tgateHeldW\tgateShopW";
    internal const int MbillCols = 29;

    sealed class MbillAcc
    {
        public readonly double[] V = new double[MbillCols];
        public int Year; public bool Open;
        public double FedK, Budget, Bill;                 // この月の食の頭：商人の人数・使える額・食の代金
        public double Size, Sav, Food, Back, Left, Cargo, Frame; // この月の清算：人数・返す前の貯蓄・翌月の食の代金・返した額・残り・新しい荷・荷の枠
        public bool Cleared;
        public double PrevSav = double.NaN, PrevBack, PrevFood, PrevLeft;     // 前の月の清算（この月の食に効く側）
        public readonly System.Collections.Generic.List<string> Rows = new();
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MbillAcc> MbillAccs = new();
    static bool MbillOn => Wants("mbill_s");

    /// <summary>月の頭（稼ぎと食の欄を消す前）：前の月を締め、年が替われば行にする。</summary>
    internal static void MbillHead(World w, Region r)
    {
        if (!MbillOn || w.WarmupFrozen || r.MerchantPop is null) return;
        var a = MbillAccs.GetValue(r, _ => new MbillAcc());
        MbillCloseMonth(a, w, r);
        if (a.Open && a.Year != w.Year) MbillRow(a, w, r);
        a.Open = true; a.Year = w.Year;
    }

    /// <summary>食の頭：商人が食に使える額と、食の代金。</summary>
    internal static void MbillFood(Region r, double budget, double bill)
    {
        if (!MbillOn || !MbillAccs.TryGetValue(r, out var a) || !a.Open || r.MerchantPop is not { } m) return;
        a.FedK = m.Size; a.Budget = budget; a.Bill = bill;
    }

    /// <summary>清算の頭：商人の返す前の貯蓄・翌月の食の代金・返した額・返した後に残る借り・本体が決めた次の荷の枠。</summary>
    internal static void MbillRepay(World w, Region r, Pop m, double savings, double back, double frame)
    {
        if (!MbillOn || !MbillAccs.TryGetValue(r, out var a) || !a.Open) return;
        a.Size = m.Size; a.Sav = savings; a.Food = EconomyStep.NextFoodOf(r, w).Of(r, r.MerchantPopIndex); a.Back = back; a.Left = m.Debt.Value; a.Frame = frame; a.Cleared = true;
    }

    /// <summary>社会移動の頭（入りが開いている州だけ）：元手の効き own÷(own＋D) を、D＝借りの全部・返し残した分を除く・店に残る商人の荷の値打ち、の 3 通りで数える（merch_s の数えの中から呼ぶ＝merch_s を選んだ走りだけ）。返し残した分＝直前の清算の後の残り。</summary>
    internal static void MbillGate(Region r, double merchants, double owe, double own)
    {
        if (!MbillOn || !MbillAccs.TryGetValue(r, out var a) || !a.Open) return;
        double shop = 0; foreach (var g in r.Markets) shop += g.MerchantShare.Value * g.Stock * g.Price;
        double Gate(double d) => d > 0 ? own / (own + d) : 1.0;
        a.V[25] += merchants; a.V[26] += merchants * Gate(owe); a.V[27] += merchants * Gate(owe - System.Math.Min(owe, a.PrevLeft)); a.V[28] += merchants * Gate(System.Math.Min(owe, shop));
    }

    /// <summary>清算の終わり：新しい荷の代金。</summary>
    internal static void MbillCargo(Region r, double due) { if (MbillOn && MbillAccs.TryGetValue(r, out var a) && a.Open) a.Cargo += due; }

    static void MbillCloseMonth(MbillAcc a, World w, Region r)
    {
        if (!a.Open || r.MerchantPop is not { } m) return;
        var c = w.Coef; var v = a.V; double pop = 0; foreach (var p in r.Pops) pop += p.Size;
        double floor = c.FamineDeathFillFloor;
        double Deep(Pop p, double k) { double f = p.FoodFill; return f < floor ? System.Math.Pow((floor - f) / floor, c.FamineExcessMortalityExponent) * k : 0; }
        v[0] += 1; v[1] += m.Size; v[2] += pop;
        if (a.Cleared && a.Food > 0)
        {
            double k = a.Size, per = k / a.Food;
            v[3] += k; v[4] += a.Sav * per; v[5] += a.Back * per; v[6] += a.Left * per; v[7] += a.Cargo * per; v[8] += (m.PaidPerMonth.Value - a.Bill) * per;
            if (a.Left > 1e-6 * a.Food) { v[9] += 1; v[10] += k; if (a.Left > 6 * a.Food) v[11] += k; bool paid = a.Sav >= (a.Left + a.Back) * (1 - 1e-12), full = a.Cargo > 0 && a.Cargo >= .98 * a.Frame; if (paid) v[22] += k; if (full) v[paid ? 23 : 24] += k; }
            if (!(a.Cargo > .01 * a.Food)) v[12] += k;
        }
        double deep = Deep(m, a.FedK); v[16] += deep;
        if (a.Bill > 0 && a.PrevSav >= a.Bill && a.Budget < a.Bill * (1 - 1e-9))
        {
            v[13] += a.FedK;
            if (a.PrevBack > 0 && a.PrevSav - a.PrevBack < a.Bill * (1 - 1e-9)) 
            {
                v[14] += a.FedK; v[17] += deep;
                if (a.PrevSav - a.PrevBack >= a.PrevFood * (1 - 1e-9)) { v[15] += a.FedK; v[18] += deep; }
            }
        }
        if (r.MeritFromIndex >= 0) { var wk = r.Pops[r.MeritFromIndex]; v[19] += wk.Size; v[20] += Deep(wk, wk.Size); }
        if (a.Size > 0) v[21] += a.Food / a.Size * w.FxRate;
        a.PrevSav = a.Cleared ? a.Sav : double.NaN; a.PrevBack = a.Back; a.PrevFood = a.Food; a.PrevLeft = a.Left;
        a.FedK = a.Budget = a.Bill = a.Size = a.Sav = a.Food = a.Back = a.Left = a.Cargo = a.Frame = 0; a.Cleared = false;
    }

    static void MbillRow(MbillAcc a, World w, Region r)
    {
        var s = new string[MbillCols]; for (int i = 0; i < s.Length; i++) s[i] = a.V[i].ToString("G7", System.Globalization.CultureInfo.InvariantCulture);
        a.Rows.Add(string.Join('\t', a.Year.ToString(System.Globalization.CultureInfo.InvariantCulture), NameOf(w), r.Name, r.Tier.ToString(), string.Join('\t', s)));
        System.Array.Clear(a.V);
    }

    /// <summary>試験の読み口：今の年の積み（見出しの months から後の順）。</summary>
    internal static double[]? MbillGet(Region r) => MbillAccs.TryGetValue(r, out var a) ? (double[])a.V.Clone() : null;

    /// <summary>四半期の末：締まった年の行を書く。<paramref name="end"/>＝走りの終わり（最後の月を締め、途中の年も書く）。</summary>
    static void MbillFold(Sink sk, World w, bool end)
    {
        if (!MbillOn) return;
        foreach (var r in w.Regions)
        {
            if (!MbillAccs.TryGetValue(r, out var a)) continue;
            if (end && a.Open) { MbillCloseMonth(a, w, r); MbillRow(a, w, r); a.Open = false; }
            if (a.Rows.Count == 0) continue;
            if (sk.Mbill is null) { sk.Mbill = Open("mbill", sk.Seed); sk.Mbill.WriteLine(MbillHeaderText); }
            foreach (var l in a.Rows) sk.Mbill.WriteLine(l);
            a.Rows.Clear();
        }
    }
}
