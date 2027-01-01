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
    /// gateK gateW＝商人への入りが開いている四半期の商人と、×入りに掛かる元手の効き・gateHeldW gateShopW＝借り D から返し残した分を除いた時の効きと、D を店に残る商人の荷の値打ち（今の値段・借りまで）に替えた時の効き・
    /// netF＝清算まで済んだその月の手取り（赤字の月は負）・uncoverF＝返した後に残る借りのうち、手元の貯蓄と店の荷の値打ちで覆えない分・bondF＝持つ国債（ここまで月ごと・食の代金が正の月）・
    /// ここから四半期ごと（社会移動の最後・破産の直前の盤。enterK enterSavF だけは同じ社会移動の中の入り）：quarters liveQ lowQ＝州×四半期の数・うち商人が居る数・うち商人が 1 人に満たない数（0 人も）・merchQ foodQ＝商人の人数・うち食の代金が正の州の商人（下の 5 列の分母）・
    /// debtQF savQF shopQF holeQF lossQF＝借り・貯蓄・店に在る商人の荷の値打ち・覆えない額・破産で消えた借り・bankruptK halfQ＝破産して工場労働者へ移った商人と、1 四半期に商人の半分を超えた州×四半期・enterK enterSavF＝工場労働者から入った人数と、持ち込んだ貯蓄・allQ＝商人の全員が破産した州×四半期（商人 0 人の州になる＝次の荷は州の人が自分の〈貯蓄−借り〉まで引き受ける）。</summary>
    internal const string MbillHeaderText = "year\tnation\tregion\ttier\tmonths\tmerchK\tpopK\tfoodMonthsK\tsavF\tbackF\tleftF\tcargoF\totherF\tleftMonths\tleftK\tover6K\tnoCargoK\tableK\tbillCutK\tpriceK\tstarve\tbillStarve\tpriceStarve\tworkerK\tworkerStarve\tpriceGold\tpayableK\tpayableFullK\tshortFullK\tgateK\tgateW\tgateHeldW\tgateShopW\tnetF\tuncoverF\tbondF\tquarters\tliveQ\tlowQ\tmerchQ\tfoodQ\tdebtQF\tsavQF\tshopQF\tholeQF\tlossQF\tbankruptK\thalfQ\tenterK\tenterSavF\tallQ";
    internal const int MbillCols = 47;

    sealed class MbillAcc
    {
        public readonly double[] V = new double[MbillCols];
        public int Year; public bool Open;
        public double FedK, Budget, Bill;                 // この月の食の頭：商人の人数・使える額・食の代金
        public double Size, Sav, Food, Back, Left, Cargo, Frame, Bare; // この月の清算：人数・返す前の貯蓄・翌月の食の代金・返した額・残り・新しい荷・荷の枠・残りのうち覆えない分
        public double QFood;                              // この四半期の破産の直前：1 人の翌月の食の代金
        public bool Cleared;
        public double PrevSav = double.NaN, PrevBack, PrevFood, PrevLeft;     // 前の月の清算（この月の食に効く側）
        public readonly System.Collections.Generic.List<string> Rows = new();
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MbillAcc> MbillAccs = new();
    static bool MbillOn => Wants("mbill_s");

    /// <summary>月の頭（稼ぎと食の欄を消す前）：前の月を締め、年が替われば行にする。</summary>
    internal static void MbillHead(World w, Region r)
    {
        ArmsHead(w, r);   // (2438) armsfill_s：決算が使う値段の控え（決算の頭の口はこの 1 か所）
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
        a.Size = m.Size; a.Sav = savings; a.Food = EconomyStep.NextFoodOf(r, w).Of(r, r.MerchantPopIndex); a.Back = back; a.Left = m.Debt.Value; a.Frame = frame; a.Bare = Uncovered(m, ShopOf(r)); a.Cleared = true;
    }

    /// <summary>社会移動の頭（入りが開いている州だけ）：元手の効き own÷(own＋D) を、D＝借りの全部・返し残した分を除く・店に残る商人の荷の値打ち、の 3 通りで数える（merch_s の数えの中から呼ぶ＝merch_s を選んだ走りだけ）。返し残した分＝直前の清算の後の残り。</summary>
    internal static void MbillGate(Region r, double merchants, double owe, double own)
    {
        if (!MbillOn || !MbillAccs.TryGetValue(r, out var a) || !a.Open) return;
        double shop = ShopOf(r);
        double Gate(double d) => d > 0 ? own / (own + d) : 1.0;
        a.V[25] += merchants; a.V[26] += merchants * Gate(owe); a.V[27] += merchants * Gate(owe - System.Math.Min(owe, a.PrevLeft)); a.V[28] += merchants * Gate(System.Math.Min(owe, shop));
    }

    /// <summary>店に在る商人の荷の、今の値段での値打ち。</summary>
    static double ShopOf(Region r) { double shop = 0; foreach (var g in r.Markets) shop += g.MerchantShare.Value * g.Stock * g.Price; return shop; }

    /// <summary>借りのうち、手元の貯蓄と店の荷の値打ちで覆えない分。</summary>
    static double Uncovered(Pop m, double shop) => System.Math.Max(0, m.Debt.Value - System.Math.Max(0, m.Savings.Value) - shop);

    /// <summary>商人 1 人の翌月の食の代金（商人が居なければ 0）。</summary>
    static double FoodPerMerchant(World w, Region r, Pop m) { double food = m.Size > 1e-12 ? EconomyStep.NextFoodOf(r, w).Of(r, r.MerchantPopIndex) : 0; return food > 0 ? food / m.Size : 0; }

    /// <summary>社会移動の最後（四半期に 1 度・破産の直前）：国の全ての州の、商人の借り・貯蓄・店の荷・覆えない額を盤から自分で数える。</summary>
    internal static void MbillQuarter(World w)
    {
        if (!MbillOn || w.WarmupFrozen) return;
        var n = MbillNations.GetValue(w, _ => new MbillNation()); n.Year = w.Year; var s = n.V; double hole = 0, debt = 0;
        foreach (var r in w.Regions)
        {
            if (r.MerchantPop is not { } m) continue;
            double shop = ShopOf(r), bare = m.Size > 1e-12 ? Uncovered(m, shop) : 0; hole += bare; debt += m.Debt.Value;
            if (r.DoctorPopIndex >= 0) s[17] += r.Pops[r.DoctorPopIndex].Size;
            if (!MbillAccs.TryGetValue(r, out var a) || !a.Open) continue;
            var v = a.V; v[32] += 1; if (m.Size > 1e-12) v[33] += 1; if (m.Size < 1e-3) v[34] += 1; v[35] += m.Size;
            a.QFood = FoodPerMerchant(w, r, m);
            if (!(a.QFood > 0)) continue;
            v[36] += m.Size; v[37] += m.Debt.Value / a.QFood; v[38] += m.Savings.Value / a.QFood; v[39] += shop / a.QFood; v[40] += bare / a.QFood;
        }
        double sav = 0; foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) { var p = r.Pops[r.InvestorPopIndex]; sav += System.Math.Max(0, p.Savings.Value); s[2] += p.Size; }   // 資本家の層だけ（CapitalMarket.Investors は商人・技師・医者なども含む）
        foreach (var r in w.Regions)
        {
            var lux = LuxRaw(r);   // 建設の発注（lux_s も選んだ走りだけ・無ければ 0）
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i]; int k = LuxClass(p);
                n.C[k, 0] += p.Size; n.C[k, 1] += p.EarnedPerMonth.Value; n.C[k, 2] += p.PaidPerMonth.Value; n.C[k, 3] += p.Savings.Value; n.C[k, 4] += p.Debt.Value;
            }
            if (lux is not null) for (int k = 0; k < NC; k++) { n.C[k, 5] += lux[k, 5]; n.C[k, 6] += lux[k, 6]; }
        }
        n.Investor = sav; n.Loss = 0;
        s[0] += 1; s[1] += w.TotalPopulation; s[3] += sav; s[4] += debt; s[5] += hole; s[9] += w.BroadMoney.Value; s[10] += w.BaseMoney.Value; s[11] += w.Bank?.HouseholdLoans.Value ?? 0; s[12] += w.Bank?.Loans.Value ?? 0;
        s[13] += w.OnGoldStandard ? 1 : 0; s[14] += w.DiagCapacity; s[15] += w.DiagCapacityBaseline; s[16] += w.UrbanShare * w.TotalPopulation; s[18] += w.DiagDoctorCare; s[19] += w.DiagHealthcare; s[20] += w.Bank?.Confidence ?? 0; s[21] += w.InterestRate;
    }

    /// <summary>破産の後：前に居た商人・工場労働者へ移った商人・資本家の貯蓄から消した額（州ごと）。</summary>
    internal static void MbillBankrupt(World w, Region r, double had, double gone, MoneyStock lost)
    {
        if (!MbillOn || w.WarmupFrozen) return;
        double loss = lost.Value;
        if (MbillNations.TryGetValue(w, out var n))
        {
            double was = n.Loss; n.Loss += loss; n.V[6] += loss;
            if (n.Investor > 0) { n.V[7] = System.Math.Max(n.V[7], n.Loss / n.Investor); if (was <= .01 * n.Investor && n.Loss > .01 * n.Investor) n.V[8] += 1; }
        }
        if (!MbillAccs.TryGetValue(r, out var a) || !a.Open) return;
        a.V[42] += gone; if (gone > .5 * had) a.V[43] += 1; if (gone >= had) a.V[46] += 1; if (a.QFood > 0) a.V[41] += loss / a.QFood;
    }

    /// <summary>社会移動で工場労働者から商人へ入った人数と、持ち込んだ貯蓄（移す前後の商人の差）。</summary>
    internal static void MbillEnter(World w, Region r, double people, MoneyStock savings)
    {
        if (!MbillOn || !MbillAccs.TryGetValue(r, out var a) || !a.Open) return;
        double food = r.MerchantPop is { } m ? FoodPerMerchant(w, r, m) : 0; a.V[44] += people; if (food > 0) a.V[45] += savings.Value / food;
    }

    // ---- 国×年の表 mbilln_s（積むのは mbill_s を選んだ走りだけ・書くのは mbilln_s も選んだ走りだけ）----
    /// <summary>quarters＝四半期の数。ほかはどれも四半期ごと（社会移動の最後・破産の直前）の和で、割って平均にする。人は千人・額は国の通貨。investorSavQ＝国の資本家の貯蓄・merchDebtQ holeQ＝商人の借りと覆えない額・lossQ＝資本家の貯蓄から消した額・
    /// lossShareMax over1Q＝1 四半期の損÷その時の資本家の貯蓄の最大と、1% を超えた四半期の数・broadQ baseQ hhLoansQ bankLoansQ＝広義の貨幣・基礎の貨幣・家計の与信・企業の与信・goldQ＝金本位の四半期の数・
    /// capacityQ capacityBaseQ＝扶養力と、医療などを掛ける前の扶養力・urbanK doctorK＝都市の人と医者・doctorCareQ＝医者の役務の足り具合・healthcareQ＝扶養力の医療の項そのもの（(2406) から。前は 0.5×充足で、式が 1.2 を掛けていた）・confidenceQ＝銀行の信頼（Bank.Confidence・銀行が無ければ 0）・policyRateQ＝政策金利（World.InterestRate）。</summary>
    internal const string MbillNationHeaderText = "year\tnation\tquarters\tpopK\tinvestorK\tinvestorSavQ\tmerchDebtQ\tholeQ\tlossQ\tlossShareMax\tover1Q\tbroadQ\tbaseQ\thhLoansQ\tbankLoansQ\tgoldQ\tcapacityQ\tcapacityBaseQ\turbanK\tdoctorK\tdoctorCareQ\thealthcareQ\tconfidenceQ\tpolicyRateQ";
    /// <summary>国×年×階級の表 mbillc_s（全ての国・四半期の和）：sizeK＝人数・earnedQ paidQ＝四半期の末の月の稼ぎと払い（清算の前）・savQ debtQ＝貯蓄と借り・investQ gapQ＝その四半期の 3 か月の建設の発注と、お金が足りず切った額（lux_s の construction と conGap）。</summary>
    internal const string MbillClassHeaderText = "year\tnation\tclassId\tsizeK\tearnedQ\tpaidQ\tsavQ\tdebtQ\tinvestQ\tgapQ";
    sealed class MbillNation { public readonly double[] V = new double[22]; public readonly double[,] C = new double[NC, 7]; public int Year; public double Investor, Loss; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, MbillNation> MbillNations = new();

    static void MbillNationRow(Sink sk, World w, bool end)
    {
        if (!MbillNations.TryGetValue(w, out var n) || !(n.V[0] > 0) || (!end && n.Year == w.Year)) return;
        if (sk.MbillN is null) { sk.MbillN = Open("mbilln", sk.Seed); sk.MbillN.WriteLine(MbillNationHeaderText); }
        var s = new string[n.V.Length]; for (int i = 0; i < s.Length; i++) s[i] = n.V[i].ToString("G7", System.Globalization.CultureInfo.InvariantCulture);
        sk.MbillN.WriteLine(string.Join('\t', n.Year.ToString(System.Globalization.CultureInfo.InvariantCulture), NameOf(w), string.Join('\t', s)));
        System.Array.Clear(n.V);
        if (sk.MbillC is null) { sk.MbillC = Open("mbillc", sk.Seed); sk.MbillC.WriteLine(MbillClassHeaderText); }
        for (int k = 0; k < NC; k++)
        {
            if (!(n.C[k, 0] > 0)) continue;
            var x = new string[7]; for (int i = 0; i < x.Length; i++) x[i] = n.C[k, i].ToString("G7", System.Globalization.CultureInfo.InvariantCulture);
            sk.MbillC.WriteLine(string.Join('\t', n.Year.ToString(System.Globalization.CultureInfo.InvariantCulture), NameOf(w), k.ToString(System.Globalization.CultureInfo.InvariantCulture), string.Join('\t', x)));
        }
        System.Array.Clear(n.C);
    }

    /// <summary>試験の読み口：今の年の国の積み（見出しの quarters から後の順）。</summary>
    internal static double[]? MbillNationGet(World w) => MbillNations.TryGetValue(w, out var n) ? (double[])n.V.Clone() : null;

    /// <summary>清算の終わり：新しい荷の代金。</summary>
    internal static void MbillCargo(Region r, double due) { if (MbillOn && MbillAccs.TryGetValue(r, out var a) && a.Open) a.Cargo += due; }

    static void MbillCloseMonth(MbillAcc a, World w, Region r)
    {
        if (!a.Open || r.MerchantPop is not { } m) return;
        var c = w.Coef; var v = a.V; double pop = 0; foreach (var p in r.Pops) pop += p.Size;
        double floor = c.FamineDeathFillFloor;
        double Deep(Pop p, double k) { double f = p.FoodFill; return f < floor ? DetMath.Pow((floor - f) / floor, c.FamineExcessMortalityExponent) * k : 0; }
        v[0] += 1; v[1] += m.Size; v[2] += pop;
        if (a.Cleared && a.Food > 0)
        {
            double k = a.Size, per = k / a.Food;
            v[3] += k; v[4] += a.Sav * per; v[5] += a.Back * per; v[6] += a.Left * per; v[7] += a.Cargo * per; v[8] += (m.PaidPerMonth.Value - a.Bill) * per;
            if (a.Left > 1e-6 * a.Food) { v[9] += 1; v[10] += k; if (a.Left > 6 * a.Food) v[11] += k; bool paid = a.Sav >= (a.Left + a.Back) * (1 - 1e-12), full = a.Cargo > 0 && a.Cargo >= .98 * a.Frame; if (paid) v[22] += k; if (full) v[paid ? 23 : 24] += k; }
            if (!(a.Cargo > .01 * a.Food)) v[12] += k;
            v[29] += m.EarnedPerMonth.Value * per; v[30] += a.Bare * per; v[31] += m.BondHoldings.Value * per;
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
        a.FedK = a.Budget = a.Bill = a.Size = a.Sav = a.Food = a.Back = a.Left = a.Cargo = a.Frame = a.Bare = 0; a.Cleared = false;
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
        MbillNationRow(sk, w, end);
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
