using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 learn_s（段 0 だけ・本番の枝には入れない）：専門職の入りと学費を、州×四半期の 1 行に並べる。設計 root1228_learnentry.md 版 3 §7 の数え方。
// 数えるのは実際に移った人数・実際に動いたお金・盤面の値だけ（力学の値を書かない・乱数を引かない）。助走の月は数えない。
// 版 4 の見張り（設計 root1229_learnentry4.md §5）：⑤＝InBelow1K の和÷入りの和・⑥＝maxVoteShare・⑦＝maxJumpOver・⑧＝burInNear105K の和を版 3 の腕の和で割る。x は式が読む x（版 3 の腕では出し手自身の稼ぎ、版 4 では工場労働者との良い方で割った値）。
// このファイルは段 0 の腕の木で 1 字も違わない。違うのは呼ぶ所だけ：LearnVotes を呼ばない木では、⑥⑦と、届いた割合・稼ぎ 0 の月・自分の稼ぎだけの x の列が空（nan か 0）。
public static partial class Instruments
{
    const int LnJobs = 4, LnSrc = 3, LnTo = 7;
    static readonly string[] LnJobName = ["eng", "tea", "bur", "doc"], LnSrcName = ["Worker", "Artisan", "Merchant"], LnToName = ["Worker", "Peasant", "Tea", "Bur", "Doc", "Artisan", "Other"];

    /// <summary>1 州の 1 四半期の蓄え。</summary>
    sealed class LearnAcc
    {
        public int Months;
        public readonly double[] X = new double[LnSrc * LnJobs], In = new double[LnSrc * LnJobs], AllIn = new double[LnSrc * LnJobs], Near = new double[LnJobs], Below = new double[LnJobs], Exit = new double[LnJobs], To = new double[LnTo];
        public readonly double[] JobX = new double[LnJobs], Seats = new double[LnJobs];
        public readonly double[] Want = new double[3], Bought = new double[3], Ordered = new double[3], Market = new double[3], PayRate = new double[3], Fill = new double[3];   // 月ごと
        public double BookFill, PaperFill, MedFill, ChurchMargin, ChurchMade, ChurchCap, Sales, Paid, Due, DuePaid, MoneyGap, Cut, CutQty, GapQty, LostQty, EduSold, EduRevenue;
        public readonly double[] MonthQty = new double[LnSrc];   // 今月の、出し手ごとの買えた量（月の終わりに移った人と突き合わせて空にする）
        public double MonthOrder;
        public readonly double[] OwnX = new double[LnSrc * LnJobs], OwnNear = new double[LnJobs], Ration = new double[3];   // OwnX＝出し手自身の稼ぎだけで割った x（記録）・Ration＝月の頭に読んだ、先月の教育の届いた割合
        public double VoteShare = double.NaN, JumpOver = double.NaN, ZeroMonths, ZeroIn, ZeroSeats; public bool ZeroNow;   // Zero＝工場労働者は居るのに先月の稼ぎが 0 以下の月
        public void Reset()
        {
            Months = 0; foreach (var a in new[] { OwnNear, Ration, In, AllIn, Near, Below, Exit, To, Want, Bought, Ordered, Market, PayRate, Fill }) System.Array.Clear(a);
            BookFill = PaperFill = MedFill = ChurchMargin = ChurchMade = ChurchCap = Sales = Paid = Due = DuePaid = MoneyGap = Cut = CutQty = GapQty = LostQty = EduSold = EduRevenue = 0;
            VoteShare = JumpOver = double.NaN; ZeroMonths = ZeroIn = ZeroSeats = 0;
        }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, LearnAcc> LearnAccs = new();
    sealed class LearnSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, LearnSink> LearnSinks = new();
    [System.ThreadStatic] static Region? _learnRegion;   // 社会移動と月の終わりの移りの、今の州（職への入りと出の行き先を数える間だけ）

    static LearnAcc? Learn(World w, Region r) => Wants("learn_s") && !w.WarmupFrozen ? LearnAccs.GetValue(r, _ => new LearnAcc()) : null;

    /// <summary>月の頭：今月の欄を空にする。先月の買えた量が残っていれば（払った後に月の終わりの移りが無かった＝州の持ち主が替わった）、帳に無い量として数える。</summary>
    internal static void LearnOpen(World w, Region r)
    {
        if (Learn(w, r) is not { } a) return;
        for (int s = 0; s < LnSrc; s++) { a.LostQty += a.MonthQty[s]; a.MonthQty[s] = 0; }
        a.MonthOrder = 0; a.ZeroNow = false; System.Array.Fill(a.OwnX, 1.0);
    }

    /// <summary>出し手 s から見た職 k の x。</summary>
    internal static void LearnX(World w, Region r, int s, int k, double x) { if (Learn(w, r) is { } a) a.X[s * LnJobs + k] = x; }

    /// <summary>職 k の、工場労働者から見た x と席（千人）。</summary>
    internal static void LearnSeat(World w, Region r, int k, double x, double seats) { if (Learn(w, r) is { } a) { a.JobX[k] = x; a.Seats[k] = seats; } }

    /// <summary>月の頭の数えの後：版 4 の見張り。⑥ 出し手の〈入ろうとする人の 4 職の和÷読める人〉の一番大きい値・⑦ 出し手×職の〈(入ろうとする人−月の率×読める人×max(0, 1−1÷x))÷読める人〉の一番大きい値（x＝先に <see cref="LearnX"/> で置いた、式が読む x）。
    /// <paramref name="able"/>＝読める人・<paramref name="pay"/>＝出し手 1 人の先月の稼ぎ・<paramref name="own"/>＝職の 1 人の稼ぎ・<paramref name="plan"/>＝入ろうとする人（出し手×職）。</summary>
    internal static void LearnVotes(World w, Region r, System.ReadOnlySpan<double> able, System.ReadOnlySpan<double> pay, System.ReadOnlySpan<double> own, double[] plan, double rate, bool zeroPay, double ration)
    {
        if (Learn(w, r) is not { } a) return;
        if (a.Months < 3) a.Ration[a.Months] = ration;
        for (int s = 0; s < LnSrc; s++)
        {
            if (!(able[s] > 0)) continue;
            double sum = 0;
            for (int k = 0; k < LnJobs; k++)
            {
                int at = s * LnJobs + k; double x = a.X[at], point = pay[s] * w.Coef.PromotionPremium; sum += plan[at];
                a.OwnX[at] = own[k] <= 1e-9 && point <= 1e-9 ? 1.0 : own[k] / System.Math.Max(1e-9, point);
                a.JumpOver = Top(a.JumpOver, (plan[at] - rate * able[s] * (x > 1 ? 1 - 1 / x : 0)) / able[s]);
            }
            a.VoteShare = Top(a.VoteShare, sum / able[s]);
        }
        if (zeroPay) { a.ZeroNow = true; a.ZeroMonths++; for (int k = 0; k < LnJobs; k++) a.ZeroSeats += a.Seats[k]; }
        static double Top(double old, double v) => double.IsNaN(old) || v > old || double.IsNaN(v) ? v : old;
    }

    /// <summary>市場へ出た学びの注文（州の和）。</summary>
    internal static void LearnOrder(World w, Region r, double qty) { if (Learn(w, r) is { } a) a.MonthOrder = qty; }

    /// <summary>教育の配り：出し手 s の買えた量と、その前後で実際に動いた額（<paramref name="paid"/>＝出し手の払いの欄の増え・<paramref name="booked"/>＝教育の売上の欄の増え）。計算の額＝量×値段×(1＋専売の率) と比べる。</summary>
    internal static void LearnPaid(World w, Region r, int s, double qty, double price, double monopoly, double paid, double booked)
    {
        if (Learn(w, r) is not { } a) return;
        double due = qty * price, duePaid = due * (1 + monopoly);
        a.MonthQty[s] += qty; a.Sales += booked; a.Paid += paid; a.Due += due; a.DuePaid += duePaid;
        a.MoneyGap += System.Math.Abs(booked - due) + System.Math.Abs(paid - duePaid);
    }

    /// <summary>月の終わりの移りの前：その月の市場と国の払いの比。</summary>
    internal static void LearnMonth(World w, Region r)
    {
        if (Learn(w, r) is not { } a || a.Months >= 3) return;
        int m = a.Months++; var c = w.Coef;
        double need = 0, met = 0;
        foreach (var p in r.Pops) if (Politics.IsMassPop(p)) { double n = p.AgeShare(5, 15) * p.Size; need += n; met += n * p.EducationFill; }
        a.Fill[m] = need > 0 ? met / need : double.NaN; a.PayRate[m] = w.FiscalFundingRatio.Value; a.Ordered[m] = a.MonthOrder;
        for (int s = 0; s < LnSrc; s++) a.Bought[m] += a.MonthQty[s];
        var em = r.Markets[Catalog.EducationId]; a.Market[m] = em.LastDemand; a.EduSold += em.LastSold * em.Price;
        a.BookFill += r.Markets[Catalog.BookId].LastRation.Value / 3; a.PaperFill += r.Markets[Catalog.PaperId].LastRation.Value / 3; a.MedFill += r.Markets[c.MedicalGoodId].LastRation.Value / 3;
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.EducationId) continue;
            a.EduRevenue += s.LastRevenue;
            if (s.LaborPopIndex != r.ClergyPopIndex) continue;
            double cost = s.MarginalCost * w.CostPriceLevel; foreach (var i in s.Inputs) cost += i.QtyPerOutput * r.Markets[i.GoodId].Price;
            a.ChurchMargin += (em.Price - cost) / 3; a.ChurchMade += s.MadeOutput / 3; a.ChurchCap += s.Capacity / 3;
        }
    }

    /// <summary>月の終わりの移りの、出し手 s の頭：学費の要る人が買いたかった量と、徴兵で切る人数。切る人数は計器が自分で数える＝max(0, 移すはずの人数の和 <paramref name="all"/>−今の読める人)。
    /// そのうち学費を払った人の分は、払った人 <paramref name="paying"/> の割り。<paramref name="unit"/>＝払った 1 人の学びの量。</summary>
    internal static void LearnSource(World w, Region r, int s, double want, double paying, double all, double unit)
    {
        if (Learn(w, r) is not { } a || a.Months < 1) return;
        a.Want[a.Months - 1] += want; _learnRegion = r;
        var from = s switch { 0 => r.MeritFromIndex, 1 => r.ArtisanPopIndex, _ => r.MerchantPopIndex } is >= 0 and var i ? r.Pops[i] : null;
        double readers = from is null ? 0 : from.Size * PoliticalQuantities.Clamp01(from.Literacy), cut = System.Math.Max(0, all - readers);
        if (!(all > 0)) return;
        double q = cut * (paying / all) * unit; a.Cut += cut; a.CutQty += q; a.MonthQty[s] -= q;
    }

    /// <summary>1 つの出し手→職の入り（入りの式の 1 本）：実際に受け手で増えた人数 <paramref name="moved"/>。<paramref name="unit"/>＝学費を払った 1 人の学びの量（要らない道は 0）。</summary>
    internal static void LearnEnter(World w, Region r, int s, int k, double moved, double unit)
    {
        if (Learn(w, r) is not { } a) return;
        a.In[s * LnJobs + k] += moved;
        if (a.X[s * LnJobs + k] < 1.05) a.Near[k] += moved;
        if (a.OwnX[s * LnJobs + k] < 1.05) a.OwnNear[k] += moved;
        if (a.JobX[k] < 1.0) a.Below[k] += moved;
        if (a.ZeroNow) a.ZeroIn += moved;
        a.MonthQty[s] -= moved * unit;
    }

    /// <summary>月の終わりの移りの後：買えた量−(移った人＋徴兵で切った人)×大人の割合×大人 1 人の量 の絶対値を足す（州×月×出し手）。</summary>
    internal static void LearnMonthEnd(World w, Region r)
    {
        _learnRegion = null;
        if (Learn(w, r) is not { } a) return;
        for (int s = 0; s < LnSrc; s++) { a.GapQty += System.Math.Abs(a.MonthQty[s]); a.MonthQty[s] = 0; }
    }

    /// <summary>社会移動の州の頭。</summary>
    internal static void LearnStep(World w, Region r) => _learnRegion = Learn(w, r) is null ? null : r;

    /// <summary>1 本の移りの後（ClsMoveEnd から）：3 つの出し手から職への入り（全ての道）と、専門職の中流の出と、技師から出た人の行き先。</summary>
    static void LearnMove(Pop from, Pop to, double outK)
    {
        if (_learnRegion is not { } r || !LearnAccs.TryGetValue(r, out var a)) return;
        int src = Is(r.MeritFromIndex, from) ? 0 : Is(r.ArtisanPopIndex, from) ? 1 : Is(r.MerchantPopIndex, from) ? 2 : -1, dst = -1;
        for (int k = 0; k < LnJobs; k++) { if (Is(MidIndex(r, k), to)) dst = k; if (_clsRoute == ClsRtMidFall && Is(MidIndex(r, k), from)) a.Exit[k] += outK; }
        if (src >= 0 && dst >= 0) a.AllIn[src * LnJobs + dst] += outK;
        if (!Is(r.MeritToIndex, from)) return;
        a.To[to.ClassId == PopClass.Worker ? 0 : to.ClassId == PopClass.Peasant ? 1 : dst > 0 ? dst + 1 : Is(r.ArtisanPopIndex, to) ? 5 : 6] += outK;
        bool Is(int i, Pop p) => i >= 0 && ReferenceEquals(r.Pops[i], p);
    }

    internal static string LearnHeaderText { get; } = LearnHead();
    static string LearnHead()
    {
        var h = new List<string> { "quarter", "year", "nation", "region", "tier", "popK", "priceLevel", "months" };
        foreach (string s in new[] { "payRate", "massSchoolFill", "eduDemand", "studyWant", "studyOrder", "studyBought" }) for (int m = 1; m <= 3; m++) h.Add(s + "M" + m);
        h.AddRange(["studySales", "studyPaid", "studyDueSales", "studyDuePaid", "studyMoneyGap", "studyCutK", "studyCutQty", "studyGapQty", "studyLostQty", "eduSoldValue", "eduRevenue", "bookFill", "paperFill", "medicineFill", "churchMarginPerUnit", "churchMade", "churchCapacity"]);
        foreach (string j in LnJobName) { h.Add(j + "K"); h.Add(j + "X"); h.Add(j + "SeatsK"); foreach (string s in LnSrcName) h.Add(j + "In" + s + "K"); foreach (string s in LnSrcName) h.Add(j + "AllIn" + s + "K"); h.Add(j + "InNear105K"); h.Add(j + "InBelow1K"); h.Add(j + "ExitK"); }
        foreach (string t in LnToName) h.Add("engTo" + t + "K");
        for (int m = 1; m <= 3; m++) h.Add("eduRationM" + m);
        h.AddRange(["maxVoteShare", "maxJumpOver", "zeroPayMonths", "zeroPayInK", "zeroPaySeatsK"]);
        foreach (string j in LnJobName) h.Add(j + "InOwnNear105K");
        return string.Join('\t', h);
    }

    static string LearnRow(Region r, LearnAcc a)
    {
        double pop = 0; foreach (var p in r.Pops) pop += p.Size;
        var v = new List<string> { r.Name, r.Tier.ToString(), F(pop), F(r.PriceLevel), F(a.Months) };
        void Add(params double[] xs) { foreach (double x in xs) v.Add(F(x)); }
        Add(a.PayRate); Add(a.Fill); Add(a.Market); Add(a.Want); Add(a.Ordered); Add(a.Bought);
        Add(a.Sales, a.Paid, a.Due, a.DuePaid, a.MoneyGap, a.Cut, a.CutQty, a.GapQty, a.LostQty, a.EduSold, a.EduRevenue, a.BookFill, a.PaperFill, a.MedFill, a.ChurchMargin, a.ChurchMade, a.ChurchCap);
        for (int k = 0; k < LnJobs; k++)
        {
            int i = MidIndex(r, k); Add(i >= 0 ? r.Pops[i].Size : 0, a.JobX[k], a.Seats[k]);
            for (int s = 0; s < LnSrc; s++) Add(a.In[s * LnJobs + k]);
            for (int s = 0; s < LnSrc; s++) Add(a.AllIn[s * LnJobs + k]);
            Add(a.Near[k], a.Below[k], a.Exit[k]);
        }
        Add(a.To); Add(a.Ration); Add(a.VoteShare, a.JumpOver, a.ZeroMonths, a.ZeroIn, a.ZeroSeats); Add(a.OwnNear);
        return string.Join('\t', v);
    }

    /// <summary>試験の読み口：この州の、書く前の 1 行（列の名→値）。</summary>
    internal static Dictionary<string, double>? LearnPeek(Region r)
    {
        if (!LearnAccs.TryGetValue(r, out var a)) return null;
        string[] h = LearnHeaderText.Split('\t'), v = LearnRow(r, a).Split('\t'); var o = new Dictionary<string, double>();
        for (int i = 2; i < v.Length; i++) o[h[i + 3]] = v[i] == "nan" ? double.NaN : double.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
        return o;
    }

    static void LearnTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Wants("learn_s") || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = LearnSinks.GetValue(sim, _ => new LearnSink());
        if (sk.W is null) { sk.W = Open("learn", seed); sk.W.WriteLine(LearnHeaderText); }
        string head = q.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t" + (1783 + q / 4).ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t";
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                if (LearnAccs.TryGetValue(r, out var a) && a.Months > 0) { sk.W.WriteLine(head + NameOf(n.World) + "\t" + LearnRow(r, a)); a.Reset(); }
    }

    static void LearnClose(MultiNationSim sim) { if (LearnSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
