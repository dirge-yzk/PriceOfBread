using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・エンジンの欄を足さない（置き場は ConditionalWeakTable だけ）。〔履歴 InstrumentsMerch.cs#1〕
public static partial class Instruments
{
    internal const string MerchHeaderText = "quarter\tyear\tnation\tregion\ttier\tpopK\tmerchantK\tartisanK\tworkerK\tmerchantEmpty\tartisanEmpty\t"
        + "avgPerCap\tworkerSavPerCap\tmeritActive\t"
        + "merchEarnedPerCap\tworkerIncomePerCap\temptyMerchantEarnedPerMonth\tmerchantDebt\tpromotionPremium"
        + "\tmerchSavPerCapAtGate\tmerchFallGateIn\tmerchPettyIn\tartisanPettyIn\tmerchCapRiseOut\tmerchFallOut\tartisanFallOut" + RmAnchorHeader + MidHeader + MerchGoHeader;   // tmerchSavPerCapAtGate〔履歴 InstrumentsMerch.cs#2〕

    /// <summary>空の判定の閾値（エンジンの Meritocracy.Eps と同じ値の写し・係数ではない）。</summary>
    internal const double MerchEps = 1e-9;

    sealed class MerchBuf { public readonly List<string> Rows = new(); public readonly List<MerchStepAcc> Steps = new(); public readonly List<string> Tails = new(); }

    /// <summary>
    /// 道の量は実際に移った人数（移す前後の POP の Size の差）。〔履歴 InstrumentsMerch.cs#3〕
    /// </summary>
    internal sealed class MerchStepAcc
    {
        public readonly double[] Route = new double[5];
        public double SavPerCap = double.NaN, GateIn = double.NaN;
        public readonly double[] Mid = new double[MidLayers * MidCols];   // (2189) 本国の州の専門職と職人（層×列・見出し MidHeader の順・植民地格の州は nan）
        public readonly double[] MidMonth = new double[MidLayers * MidCols];   // 前の社会移動の後、月の終わりに専門職へ入った人（InK・OutK の列だけ・次の社会移動の頭で Mid へ足して空にする）
        public readonly double[] Go = new double[MerchGoCols];   // 商人の行き来（全ての格の州・見出し MerchGoHeader の順）
        public MerchStepAcc() { System.Array.Fill(Mid, double.NaN); System.Array.Fill(Go, double.NaN); }
        public void Reset() { System.Array.Clear(Route); SavPerCap = double.NaN; GateIn = double.NaN; System.Array.Fill(Mid, double.NaN); System.Array.Fill(Go, double.NaN); }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MerchStepAcc> MerchSteps = new();

    /// <summary>
    /// moved＝実際に移った人数（正）。〔履歴 InstrumentsMerch.cs#4〕
    /// </summary>
    internal static void MerchRoute(Region r, int route, double moved)
    {
        MerchSteps.GetValue(r, _ => new MerchStepAcc()).Route[route] += moved;
    }

    // ---------------------------------------------------------------- (2189) 中流の出の門と、本国の州の専門職と職人 ----------------------------------------------------------------
    internal const int MidLayers = 5, MidCols = 7, MidK = 0, MidEarn = 1, MidX = 2, MidIn = 3, MidOut = 4, MidExit = 5, MidForced = 6;
    /// <summary>(2189) merch_s の末尾の 35 列：技師 eng・教師 tea・官僚 bur・医者 doc・職人 art の順に、K＝人数・EarnPc＝1 人あたりの稼ぎ・X＝稼ぎ÷(労働者の稼ぎ×PromotionPremium)（点が 0 なら nan・専門職は、出が読んだ月の頭の比）
    /// 〔ここまで社会移動の頭・人を動かす前〕・InK／OutK＝四半期の入りと出の全部（3 か月の専門職への入り〔月の終わり・学費〕＋社会移動）・ExitK＝中流の出（x＜1）・ForcedInK＝上流からの押し込みの入り。</summary>
    internal const string MidHeader = "\tengK\tengEarnPc\tengX\tengInK\tengOutK\tengExitK\tengForcedInK\tteaK\tteaEarnPc\tteaX\tteaInK\tteaOutK\tteaExitK\tteaForcedInK"
        + "\tburK\tburEarnPc\tburX\tburInK\tburOutK\tburExitK\tburForcedInK\tdocK\tdocEarnPc\tdocX\tdocInK\tdocOutK\tdocExitK\tdocForcedInK"
        + "\tartK\tartEarnPc\tartX\tartInK\tartOutK\tartExitK\tartForcedInK";

    /// <summary>merch_s の末尾の 7 列（社会移動の頭・人を動かす前の盤から計器が自分で数える。額は国の通貨）：商人の先月の手取りの総額（商人 0 人の州は、入れば受ける流通の取り分）・工場労働者 1 人の先月の手取り・
    /// 商人の行き先の人数＝(商人＋工場労働者)×手取り÷(手取り＋点×工場労働者)・入りに掛かる元手の効き（0〜1）・中流の出で商人を出た人の行き先（工場労働者・農民・ほか）。</summary>
    internal const string MerchGoHeader = "\tmerchSettledPerMonth\tworkerSettledPerCap\tmerchTargetK\tmerchCapitalShare\tmerchToWorkerK\tmerchToPeasantK\tmerchToOtherK";
    internal const int MerchGoCols = 7;

    [System.ThreadStatic] static Pop? _merchPop;          // 社会移動の区間の今の州の商人（全ての格・ClsEnd で放す）
    [System.ThreadStatic] static Region? _midRegion;      // 社会移動の区間の今の州（本国格＝Core・Integrated の州だけ・ClsEnd で放す）
    [System.ThreadStatic] static MerchStepAcc? _midAcc;

    static int MidIndex(Region r, int layer) => layer switch { 0 => r.MeritToIndex, 1 => r.TeacherPopIndex, 2 => r.BureaucratPopIndex, 3 => r.DoctorPopIndex, _ => r.ArtisanPopIndex };

    /// <summary>
    /// (2189) 州の処理の頭（人を動かす前）：商人の門＝1 人あたりの稼ぎが点（労働者の 1 人あたりの稼ぎ×PromotionPremium）より小さい、と本国の州の 5 層の人数・稼ぎ・x を、
    /// 盤面の数から計器が自分で数える（エンジンの x を受け取らない）。〔履歴 InstrumentsMerch.cs#5〕
    /// </summary>
    internal static void MidBegin(Region r, Coefficients c)
    {
        _midRegion = null; _midAcc = null; _merchPop = null;
        if (!Wants("merch_s")) return;
        var a = MerchSteps.GetValue(r, _ => new MerchStepAcc());
        var worker = r.Pops[r.MeritFromIndex];
        double point = worker.Size > MerchEps ? System.Math.Max(0, Net(worker)) / worker.Size * c.PromotionPremium : 0;
        static double Net(Pop p) => p.LastEarnedPerMonth.Value;   // 清算まで済んだ先月の手取り（エンジンの職の選びと同じ欄）
        static double Earn(Pop p) => p.Size > MerchEps ? System.Math.Max(0, Net(p)) / p.Size : double.NaN;
        if (r.MerchantPopIndex >= 0)
        {
            var mt = r.Pops[r.MerchantPopIndex];
            a.SavPerCap = mt.Size > MerchEps ? mt.Savings.Value / mt.Size : double.NaN;
            a.GateIn = point > MerchEps && Earn(mt) < point ? 1 : 0;
            double take = mt.Size > 1e-12 ? Net(mt) : EconomyStep.VacantMerchantEarned(r, c), sales = System.Math.Max(0, take), crowd = point * worker.Size, all = mt.Size + worker.Size, owe = mt.Debt.Value;
            double own = worker.Size > MerchEps ? System.Math.Max(0, NetOf(worker)) / worker.Size * all : 0;
            a.Go[0] = take; a.Go[1] = worker.Size > MerchEps ? Net(worker) / worker.Size : double.NaN;
            a.Go[2] = sales + crowd > 0 ? all - all * crowd / (sales + crowd) : mt.Size;
            a.Go[3] = owe > 0 ? 1.0 - owe / (owe + own) : 1.0;
            if (a.Go[2] > mt.Size) MbillGate(r, mt.Size, owe, own);
            a.Go[4] = a.Go[5] = a.Go[6] = 0;
            _merchPop = mt; _midAcc = a;
        }
        if (r.Tier == RegionTier.Colonial) return;
        for (int k = 0; k < MidLayers; k++)
        {
            int idx = MidIndex(r, k), at = k * MidCols;
            if (idx < 0) continue;
            var p = r.Pops[idx];
            double e = Earn(p);
            a.Mid[at + MidK] = p.Size; a.Mid[at + MidEarn] = e; a.Mid[at + MidX] = k < 4 && r.EntryDesk is { } d && d.Seats[k] > 0 ? d.X[k] : point > MerchEps ? e / point : double.NaN;   // 専門職は月の頭に数えた比（先月の頭数で割る）＝その頭数はもう今月の値に書き直されていて、ここでは数え直せない
            for (int j = MidIn; j < MidCols; j++) { a.Mid[at + j] = a.MidMonth[at + j]; a.MidMonth[at + j] = 0; }
        }
        _midRegion = r; _midAcc = a;
    }

    /// <summary>月の終わりの専門職の入り（Meritocracy.EnterProfessions）の頭：この州の移りを、次の社会移動の列へ持ち越す側に数える。</summary>
    internal static void MidMonthBegin(Region r)
    {
        if (!Wants("merch_s") || r.Tier == RegionTier.Colonial) return;
        _midRegion = r; _midAcc = MerchSteps.GetValue(r, _ => new MerchStepAcc()); _midMonth = true;
    }
    [System.ThreadStatic] static bool _midMonth;

    /// <summary>(2189) 1 本の移りの後（ClsMoveEnd から）：出し手と受け手が 5 層のどれかなら、実際に移った人数を足す。</summary>
    static void MidMove(Pop from, Pop to, double outK, double inK)
    {
        var r = _midRegion; var a = _midAcc;
        if (a is not null && _clsRoute == ClsRtMidFall && ReferenceEquals(from, _merchPop)) a.Go[to.ClassId == PopClass.Worker ? 4 : to.ClassId == PopClass.Peasant ? 5 : 6] += outK;
        if (r is null || a is null) return;
        var mid = _midMonth ? a.MidMonth : a.Mid;
        for (int k = 0; k < MidLayers; k++)
        {
            int idx = MidIndex(r, k), at = k * MidCols;
            if (idx < 0) continue;
            var p = r.Pops[idx];
            if (ReferenceEquals(p, from)) { mid[at + MidOut] += outK; if (_clsRoute == ClsRtMidFall) mid[at + MidExit] += outK; }
            if (ReferenceEquals(p, to)) { mid[at + MidIn] += inK; if (_clsRoute == ClsRtUpperFall && _clsStage == ClsStForced) mid[at + MidForced] += inK; }
        }
    }

    /// <summary>(2189) 試験の読み口：この州の 35 列の写し。</summary>
    internal static double[]? MidGet(Region r) => MerchSteps.TryGetValue(r, out var a) ? (double[])a.Mid.Clone() : null;

    /// <summary>
    /// 〔履歴 InstrumentsMerch.cs#6〕
    /// </summary>
    internal static (double[] Route, double SavPerCap, double GateIn) MerchStepGet(Region r)
        => MerchSteps.TryGetValue(r, out var a) ? ((double[])a.Route.Clone(), a.SavPerCap, a.GateIn) : (new double[5], double.NaN, double.NaN);
    sealed class MerchSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, MerchBuf> MerchBufs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, MerchSink> MerchSinks = new();

    /// <summary>試験の読み口：この州の商人の行き来の 7 列の写し。</summary>
    internal static double[]? MerchGoGet(Region r) => MerchSteps.TryGetValue(r, out var a) ? (double[])a.Go.Clone() : null;

    /// <summary>1 つの州の再計算の結果（純関数の返り値）。</summary>
    internal readonly record struct MerchLocksRow(double PopK, double MerchantK, double ArtisanK, double WorkerK, bool MerchantEmpty, bool ArtisanEmpty,
        double AvgPerCap, double WorkerSavPerCap, bool MeritActive, double MerchEarnedPerCap, double WorkerIncomePerCap, double EmptyMerchantEarned, double MerchantDebt);

    static double NetOf(Pop p) => (p.Savings - p.Debt).Value;   // (2237) 貯蓄−借り。エンジンの Meritocracy.NetAsset を呼ばずにここで数える（同じ向きに壊れない）

    /// <summary>州の POP から人数・1 人あたりの純資産・稼ぎを数える（読むだけ・エンジンの関数は呼ばない）。</summary>
    internal static MerchLocksRow MerchLocks(Region r)
    {
        double total = 0, totalSav = 0;
        foreach (var p in r.Pops) { total += p.Size; totalSav += System.Math.Max(0, NetOf(p)); }
        double avgPerCap = total > 0 ? totalSav / total : 0;
        Pop? merchant = r.MerchantPopIndex >= 0 && r.MerchantPopIndex < r.Pops.Count ? r.Pops[r.MerchantPopIndex] : null;
        Pop? artisan = r.ArtisanPopIndex >= 0 && r.ArtisanPopIndex < r.Pops.Count ? r.Pops[r.ArtisanPopIndex] : null;
        Pop? worker = r.MeritFromIndex >= 0 && r.MeritFromIndex < r.Pops.Count ? r.Pops[r.MeritFromIndex] : null;
        double mk = merchant?.Size ?? 0, ak = artisan?.Size ?? 0, wk = worker?.Size ?? 0;
        bool mEmpty = !(mk > MerchEps), aEmpty = !(ak > MerchEps);
        double wSavPc = wk > MerchEps ? NetOf(worker!) / wk : double.NaN;
        bool meritActive = total > MerchEps && r.MeritFromIndex >= 0 && r.MeritToIndex >= 0;
        double mEarn = merchant is null ? 0 : merchant.EarnedPerMonth.Value;
        return new MerchLocksRow(total, mk, ak, wk, mEmpty, aEmpty, avgPerCap, wSavPc, meritActive,
            mk > MerchEps ? mEarn / mk : double.NaN, wk > MerchEps ? worker!.EarnedPerMonth.Value / wk : double.NaN,
            mEmpty ? mEarn : double.NaN, merchant?.Debt.Value ?? 0);
    }

    /// <summary>(1662) c198rm：merch_s の末尾の 14 列（社会移動のアンカーの旧〔全 POP の平均〕と新〔閉じた上流＝貴族・聖職者を除く平均〕）。</summary>
    internal const string RmAnchorHeader = "\tclosedK\tclosedSavPerCap\topenK\topenAvgPerCap\tcapitalistK\tcapitalistSavPerCap\tcapAnchorOld\tcapAnchorNew"
        + "\tcapBelowFallOld\tcapBelowFallNew\tcapFallStepK\tcapFallContK\triseOldRuleK\triseNewRuleK";

    /// <summary>(1806) c240cr 旧の昇格の閾値の倍率（消した係数の値をここに写した・エンジンは読まない）。</summary>
    private const double OldRiseMultiple = 8.0;

    /// <summary>
    /// (1662) c198rm：同じ盤面（社会移動の直前）で旧と新の物差しを両方数える（旗を読まない・Meritocracy の関数を呼ばない・読むのは州の POP だけ）。
    /// 新の平均は平民（!Closed）の人数が 0 なら全 POP の平均。アンカー＝FallAnchorReform ≦0 なら平均・＞0 なら (1−f)×平均＋f×その POP の年所得÷人数。
    /// (1800) c238fc：capFallStepK・capFallContK＝同じ盤面の資本家に、旧の転落の規則（深さの床 (1−f)＋f×深さ・1 人あたりの持ち金が 0.1×物差し未満なら率 0.15）と
    /// 新の規則（UpperFallRatePerQuarter×深さ）を当てた落ちる人数（千人・物差しは新〔平民の平均〕・線は UpperFallThreshold×物差し・借金の道は休眠なので数えない）。
    /// 旧の 2 つの数は消した係数の値をここに写した（エンジンは読まない）。
    /// (1806) c240cr：riseOldRuleK・riseNewRuleK＝昇格の候補の席（技師・教師・官僚・医者・商人・職人）に、同じ盤面で旧の規則（貯蓄/人 ＞ 8×アンカー〔新の平均〕なら
    /// 率×人数）と新の規則（率×人数×a·N÷(W＋a·N)・a＝貯蓄/人・N＝資本家の人数＋その席の人数・W＝資本家の貯蓄＋資本家の民間の席×P）を当てた昇る人数の和（千人）。
    /// 席の値打ちは (1817) c243cw からエンジンの Meritocracy.CapitalistSeatWorth を読む（定義を 1 つにする）。順の移りは数えない（全ての席を移す前の盤面で当てる）。
    /// </summary>
    internal static string RmAnchorTail(World w, Region r)
    {
        var c = w.Coef; EconomyStep.NextFood food = default;
        double total = 0, sav = 0, cK = 0, cSav = 0, oK = 0, oSav = 0;
        foreach (var p in r.Pops)
        {
            double s = System.Math.Max(0, NetOf(p));
            total += p.Size; sav += s;
            if (p.Closed) { cK += p.Size; cSav += s; } else { oK += p.Size; oSav += s; }
        }
        double avg = total > MerchEps ? sav / total : double.NaN;
        double open = oK > MerchEps ? oSav / oK : avg;
        double f = c.FallAnchorReform;
        double Anchor(double mean, Pop p) => f <= 0 ? mean
            : (1.0 - f) * mean + f * (Calendar.PerMonthToPerYear(System.Math.Max(0, System.Math.Max(p.EarnedPerMonth.Value - Back(p), p.LastEarnedPerMonth.Value))) / System.Math.Max(MerchEps, p.Size));
        double Back(Pop p)   // この後の清算の頭で返す荷の代金（翌月の食の分を残す）
        {
            if (!(p.Debt.Value > 0)) return 0;
            if (!food.Known) food = EconomyStep.NextFoodOf(r, w);
            return p.BillBack(food.Of(r, r.Pops.IndexOf(p)));
        }
        Pop? cap = r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count ? r.Pops[r.InvestorPopIndex] : null;
        double capK = cap?.Size ?? 0;
        bool hasCap = cap is not null && capK > MerchEps;
        double capPc = hasCap ? NetOf(cap!) / capK : double.NaN;
        double aOld = hasCap ? Anchor(avg, cap!) : double.NaN, aNew = hasCap ? Anchor(open, cap!) : double.NaN;
        double riseOld = 0, riseNew = 0;
        if (cap is not null && avg > MerchEps)
        {
            double capWorth = NetOf(cap) + Meritocracy.CapitalistSeatWorth(r, c);   // (1817) c243cw 席の値打ちはエンジンと同じ読み口（置きの前の州も PlaceSlots の換算で席に直す）
            double rate = c.CapitalRiseRatePerQuarter.Value;
            System.Span<int> seats = stackalloc int[] { r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex, r.MerchantPopIndex, r.ArtisanPopIndex };
            foreach (int i in seats)
            {
                if (i < 0 || i >= r.Pops.Count) continue;
                var t = r.Pops[i];
                if (!(t.Size > MerchEps)) continue;
                double pc = NetOf(t) / t.Size;
                if (pc > OldRiseMultiple * Anchor(open, t)) riseOld += rate * t.Size;
                if (pc > 0)
                {
                    double aN = pc * (capK + t.Size);
                    riseNew += rate * t.Size * (capWorth > 0 ? aN / (capWorth + aN) : 1.0);
                }
            }
        }
        string B(bool v) => v ? "1" : "0";
        return string.Join("\t", F(cK), F(cK > MerchEps ? cSav / cK : double.NaN), F(oK), F(oK > MerchEps ? oSav / oK : double.NaN), F(capK), F(capPc), F(aOld), F(aNew),
            B(hasCap && capPc < c.UpperFallThreshold * aOld), B(hasCap && capPc < c.UpperFallThreshold * aNew),
            F(FallStepK(hasCap, capK, capPc, aNew, f, c)), F(FallContK(hasCap, capK, capPc, aNew, c)), F(riseOld), F(riseNew));
    }

    private const double OldInsolventShare = 0.10, OldBankruptRatePerQuarter = 0.15;   // (1800) 消した旧の規則の値（計器の旧の側だけが読む）

    private static double FallDepthOf(double pc, double line) => line > MerchEps ? System.Math.Clamp((line - pc) / line, 0.0, 1.0) : 1.0;

    private static double FallStepK(bool hasCap, double capK, double capPc, double anchor, double f, Coefficients c)
    {
        double line = c.UpperFallThreshold * anchor;
        if (!hasCap || !(capPc < line)) return 0;
        double rate = capPc < OldInsolventShare * anchor ? OldBankruptRatePerQuarter : c.UpperFallRatePerQuarter.Value;
        double depth = f <= 0 ? 1.0 : (1.0 - f) + f * FallDepthOf(capPc, line);
        return rate * depth * capK;
    }

    private static double FallContK(bool hasCap, double capK, double capPc, double anchor, Coefficients c)
    {
        double line = c.UpperFallThreshold * anchor;
        return hasCap && capPc < line ? c.UpperFallRatePerQuarter.Value * FallDepthOf(capPc, line) * capK : 0;
    }

    /// <summary>社会移動の区間の前（<see cref="Simulation"/>）：この国の全ての州の行を置く（直近の 1 四半期ぶんだけ・次の呼びで置き換える）。助走中は何もしない。</summary>
    internal static void MerchEnter(World w)
    {
        if (!On || w.WarmupFrozen) return;
        var buf = MerchBufs.GetValue(w, _ => new MerchBuf());
        buf.Rows.Clear(); buf.Steps.Clear(); buf.Tails.Clear();
        string nation = NameOf(w); double premium = w.Coef.PromotionPremium;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string B(bool v) => v ? "1" : "0";
        foreach (var r in w.Regions)
        {
            var m = MerchLocks(r);
            var stepAcc = MerchSteps.GetValue(r, _ => new MerchStepAcc()); stepAcc.Reset(); buf.Steps.Add(stepAcc);   // stepAcc〔履歴 InstrumentsMerch.cs#7〕
            buf.Rows.Add(string.Join("\t", I(w.Year), nation, r.Name, r.Tier.ToString(), F(m.PopK), F(m.MerchantK), F(m.ArtisanK), F(m.WorkerK), B(m.MerchantEmpty), B(m.ArtisanEmpty),
                F(m.AvgPerCap), F(m.WorkerSavPerCap), B(m.MeritActive),
                F(m.MerchEarnedPerCap), F(m.WorkerIncomePerCap), F(m.EmptyMerchantEarned), F(m.MerchantDebt), F(premium)));
            buf.Tails.Add(RmAnchorTail(w, r));   // (1662) c198rm
        }
    }

    /// <summary>四半期の末（<see cref="Quarter"/>）：置いてあった行に q を付けて書き、空にする。</summary>
    static void MerchTable(MultiNationSim sim, ulong seed, int q)
    {
        var sk = MerchSinks.GetValue(sim, _ => new MerchSink());
        sk.W ??= Open("merch", seed);
        if (!sk.Header) { sk.W.WriteLine(MerchHeaderText); sk.Header = true; }
        string qs = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var n in sim.Nations)
        {
            if (!MerchBufs.TryGetValue(n.World, out var buf)) continue;
            for (int i = 0; i < buf.Rows.Count; i++)
            {
                var st = buf.Steps[i];
                sk.W.Write(qs); sk.W.Write('\t'); sk.W.Write(buf.Rows[i]);
                sk.W.Write('\t'); sk.W.Write(F(st.SavPerCap)); sk.W.Write('\t'); sk.W.Write(F(st.GateIn));
                foreach (double v in st.Route) { sk.W.Write('\t'); sk.W.Write(F(v)); }
                sk.W.Write('\t'); sk.W.Write(buf.Tails[i]);   // (1662) c198rm
                foreach (double v in st.Mid) { sk.W.Write('\t'); sk.W.Write(F(v)); }   // (2189)
                foreach (double v in st.Go) { sk.W.Write('\t'); sk.W.Write(F(v)); }
                sk.W.WriteLine();
            }
            buf.Rows.Clear(); buf.Steps.Clear(); buf.Tails.Clear();
        }
    }

    static void MerchClose(MultiNationSim sim)
    {
        if (MerchSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
