namespace PriceOfBread.SimCore;

// (1496) 計器 clsflow_s：国×階級（Pop.ClassId）×四半期の出生・死・社会移動の道ごとの人数・押し込み・移民の出入り。列の定義は measurements/m1496_20261201_prereg_cf.txt [2]。
// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を作らない（置き場は ConditionalWeakTable と ThreadStatic・セーブに載らない）。
// 移りの量は計器が自分で取る（移す前後の POP の Size の差）。出生と死だけは DemoPop の引数（pop_s と同じ出所）。助走中は数えない。
// (1502) 末尾の 4 列：飢えの死（DemoFamine の引数）・徴募の入りと出（Military.DrawFromPool）・兵の配り直し（Military.MoveToVacantSeats）。定義は measurements/m1502_20261201_prereg_cg.txt [2]。
// (1506) 末尾の 2 列：州の中の農村と都市の移り（PopDecision.Run の Move）の入りと出。定義は measurements/m1506_20261201_prereg_cu.txt [2]。
// 商人の破産（Meritocracy.EndUncoveredBills・商人→工場労働者）は moveInK と moveOutK に入り、道の列は持たない（人数は mbill_s の bankruptK）。
// (台帳 A179) 末尾の 6 列（兵士の行だけ・額は国の通貨）：estateDeadSav＝死んだ兵の貯蓄の分・estateTaxPaid＝払った相続税・estateMoved＝募集元へ移した額・estateSurvivorGapMax＝生き残った兵の貯蓄と〈死ぬ前の 1 人の貯蓄×残った人数〉の差÷死ぬ前の層の貯蓄の、四半期の最大。
//   Estate.Settle の計算した額を使わず、計器が兵の層の貯蓄と人数を読み直して作る。受け手の居ない州と、貯蓄が正でない兵は、額の 4 列に数えない。1e-9 の比べに使うので桁を落とさず書く（G17）。
//   estateDeadK＝決済に届いた兵の死者の人数の全部（千人）・estateSkipK＝そのうち額の 4 列に数えなかった人数。
//   読み方：estateDeadK が deathsK＋deathsFamineK より少なければ決済が呼ばれていない（多い分は遠征の病死）・estateDeadK＞estateSkipK なのに税も移した額も 0 なら働いていない・両方が等しい行は対象の外。
// 数えない物：戦の死・内戦の駐屯の残留・州の割譲・技師と研究者の越境（sizeK の四半期の差から列を引いた残りがそれに当たる）。兵の POP の出生は 0（平常の死と飢えの死はほかの層と同じ口で入る）。
public static partial class Instruments
{
    internal const string ClsflowHeaderText = "quarter\tyear\tnation\tclassId\tclassName\tsizeK\tbirthsK\tdeathsK\tmoveInK\tmoveOutK"
        + "\tdischargeOutK\tpromoOutK\tpettyOutK\tjobSearchOutK\tclergyJoinOutK\tclergyExitOutK\triseOutK"
        + "\triseFromMiddleK\triseFromMerchantK\triseFromArtisanK"
        + "\tfallOutK\tfallPlacedUpperK\tfallPlacedMiddleK\tfallForcedMiddleK\tfallForcedLowerK\tfallEmptyRegionK"
        + "\tmidFallOutK\tmidFallPlacedMiddleK\tmidFallPlacedLowerK\tmidFallForcedK\tmidFallEmptyRegionK"
        + "\tforcedDestFarmerK\tforcedDestWorkerK\tmigrationInK\tmigrationOutK\tageBand0to14MovedK"
        + "\tdeathsFamineK\tdraftInK\tdraftOutK\tsoldierRedistK"
        + "\truralUrbanInK\truralUrbanOutK"
        + "\txferOutK\txferInK"
        + "\testateDeadSav\testateTaxPaid\testateMoved\testateSurvivorGapMax\testateDeadK\testateSkipK\tphase";   // (1946) 国境の付け替えで国を移った人数の出と入り・助走の印（0＝本番・1＝助走の行）

    /// <summary>道の札（Meritocracy.Step の移りの場所ごと）。</summary>
    internal const int ClsRtNone = 0, ClsRtDischarge = 1, ClsRtPromo = 2, ClsRtPetty = 3, ClsRtJobSearch = 5, ClsRtClergyJoin = 6, ClsRtClergyExit = 7,
        ClsRtRiseMiddle = 8, ClsRtRiseMerchant = 9, ClsRtRiseArtisan = 10, ClsRtUpperFall = 11, ClsRtMidFall = 12;

    /// <summary>段の札（RouteViaPool の中）：0＝直の Move・1＝FillJobs 同じ階級・2＝FillJobs 1 つ下・3＝席を読まない押し込み・4＝住民 0 の州の行き先。</summary>
    internal const int ClsStDirect = 0, ClsStFillSame = 1, ClsStFillLower = 2, ClsStForced = 3, ClsStEmpty = 4;

    /// <summary>列の添字（sizeK の後ろ・見出しと同じ順）。</summary>
    internal const int ClsBirths = 0, ClsDeaths = 1, ClsMoveIn = 2, ClsMoveOut = 3,
        ClsDischargeOut = 4, ClsPromoOut = 5, ClsPettyOut = 6, ClsJobSearchOut = 7, ClsClergyJoinOut = 8, ClsClergyExitOut = 9, ClsRiseOut = 10,
        ClsRiseFromMiddle = 11, ClsRiseFromMerchant = 12, ClsRiseFromArtisan = 13,
        ClsFallOut = 14, ClsFallPlacedUpper = 15, ClsFallPlacedMiddle = 16, ClsFallForcedMiddle = 17, ClsFallForcedLower = 18, ClsFallEmpty = 19,
        ClsMidFallOut = 20, ClsMidPlacedMiddle = 21, ClsMidPlacedLower = 22, ClsMidForced = 23, ClsMidEmpty = 24,
        ClsForcedFarmer = 25, ClsForcedWorker = 26, ClsMigIn = 27, ClsMigOut = 28, ClsChildMoved = 29,
        ClsDeathsFamine = 30, ClsDraftIn = 31, ClsDraftOut = 32, ClsSoldierRedist = 33,
        ClsRuralUrbanIn = 34, ClsRuralUrbanOut = 35,
        ClsXferOut = 36, ClsXferIn = 37,
        ClsEstDead = 38, ClsEstTax = 39, ClsEstMoved = 40, ClsEstGapMax = 41, ClsEstDeadK = 42, ClsEstSkipK = 43, ClsCols = 44;

    /// <summary>国ごとの四半期の蓄え（階級×列・行を書いたら 0 へ戻す）。</summary>
    internal sealed class ClsAcc
    {
        public readonly double[] V = new double[NC * ClsCols];
        public void Add(int cls, int col, double v) => V[cls * ClsCols + col] += v;
        public void Max(int cls, int col, double v) { if (!(v <= V[cls * ClsCols + col])) V[cls * ClsCols + col] = v; }   // 否定形＝数でない値も残す
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, ClsAcc> ClsAccs = new();
    /// <summary>(1946) 助走中（World.WarmupFrozen）の蓄え。本番の蓄え ClsAccs へ混ぜない（最初の本番の四半期へ持ち越さない）。最初の本番の表の頭で phase=1 の行として書き、空にする。</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, ClsAcc> ClsWarm = new();
    static ClsAcc ClsAccFor(World w) => w.WarmupFrozen ? ClsWarm.GetValue(w, _ => new ClsAcc()) : ClsAccs.GetValue(w, _ => new ClsAcc());
    sealed class ClsSink { public System.IO.StreamWriter? W; public readonly System.Collections.Generic.List<string> Peek = new(); }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, ClsSink> ClsSinks = new();

    [System.ThreadStatic] static ClsAcc? _clsCur;                 // 社会移動の区間の国の蓄え（区間の外・助走中・表を選んでいない時は null）
    [System.ThreadStatic] static int _clsRoute, _clsStage, _clsStageCls;
    [System.ThreadStatic] static double _clsF0, _clsT0, _clsChild0;   // 移す前の出し手・受け手の Size と出し手の 0〜14 歳の人数
    [System.ThreadStatic] static double _clsMigS0, _clsMigD0;
    [System.ThreadStatic] static bool _clsMigLive;
    [System.ThreadStatic] static double _clsMilF0, _clsMilT0;   // (1502) 徴募と配り直しの移す前の出し手・受け手の Size
    [System.ThreadStatic] static Pop? _clsUrbRural, _clsUrbUrban;   // (1506) 農村と都市の対（PopDecision.Run の前に取り、後で放す）
    [System.ThreadStatic] static double _clsUrbR0, _clsUrbU0;       // (1506) 移す前の農村・都市の POP の Size

    static int ClsId(Pop p) => (uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1;
    static double ClsChild(Pop p) => p.Size > 0 ? p.AgeShare(0, 15) * p.Size : 0;

    // ---------------------------------------------------------------- 本体の位置から呼ばれる口（呼び手が Instruments.On を読む・移民の 2 本だけは中で読む） ----------------------------------------------------------------

    /// <summary>社会移動（Meritocracy.Step）の頭：この国の蓄えを区間の間だけ立てる。</summary>
    internal static void ClsBegin(World w)
    {
        _clsCur = Wants("clsflow_s") ? ClsAccFor(w) : null;
        _clsRoute = ClsRtNone; _clsStage = ClsStDirect;
        _midRegion = null; _midAcc = null;
    }

    /// <summary>社会移動の末：区間を閉じる。</summary>
    internal static void ClsEnd() { _clsCur = null; _midRegion = null; _midAcc = null; _merchPop = null; }

    /// <summary>道の札を置く（段は直の Move へ戻す）。</summary>
    internal static void ClsRoute(int route) { _clsRoute = route; _clsStage = ClsStDirect; }

    /// <summary>RouteViaPool の段の札。<paramref name="cls"/>＝押し込みの受け手の階級の段（0＝下の層・1＝中流）。</summary>
    internal static void ClsStage(int stage, int cls = 0) { _clsStage = stage; _clsStageCls = cls; }

    /// <summary>1 本の移りの前：出し手と受け手の Size を置く。</summary>
    internal static void ClsMoveBegin(Pop from, Pop to)
    {
        if (_clsCur is null && _midAcc is null) return;
        _clsF0 = from.Size; _clsT0 = to.Size; _clsChild0 = ClsChild(from);
    }

    /// <summary>1 本の移りの後：前後の Size の差を、出し手の階級の行（出）と受け手の階級の行（入り）へ道と段の札で足す。</summary>
    internal static void ClsMoveEnd(Pop from, Pop to)
    {
        var a = _clsCur;
        if (a is null && _midAcc is null) return;
        double outK = _clsF0 - from.Size, inK = to.Size - _clsT0;
        if (outK == 0 && inK == 0) return;
        MidMove(from, to, outK, inK);   // (2189) merch_s の末尾の列
        if (a is null) return;
        int fc = ClsId(from), tc = ClsId(to);
        a.Add(fc, ClsMoveOut, outK); a.Add(tc, ClsMoveIn, inK);
        double child = _clsChild0 - ClsChild(from);
        if (double.IsFinite(child)) a.Add(fc, ClsChildMoved, child);
        switch (_clsRoute)
        {
            case ClsRtDischarge: a.Add(fc, ClsDischargeOut, outK); break;
            case ClsRtPromo: a.Add(fc, ClsPromoOut, outK); break;
            case ClsRtPetty: a.Add(fc, ClsPettyOut, outK); break;
            case ClsRtJobSearch: a.Add(fc, ClsJobSearchOut, outK); break;
            case ClsRtClergyJoin: a.Add(fc, ClsClergyJoinOut, outK); break;
            case ClsRtClergyExit: a.Add(fc, ClsClergyExitOut, outK); break;
            case ClsRtRiseMiddle: a.Add(fc, ClsRiseOut, outK); a.Add(tc, ClsRiseFromMiddle, inK); break;
            case ClsRtRiseMerchant: a.Add(fc, ClsRiseOut, outK); a.Add(tc, ClsRiseFromMerchant, inK); break;
            case ClsRtRiseArtisan: a.Add(fc, ClsRiseOut, outK); a.Add(tc, ClsRiseFromArtisan, inK); break;
            case ClsRtUpperFall:
                a.Add(fc, ClsFallOut, outK);
                if (_clsStage == ClsStFillSame) a.Add(fc, ClsFallPlacedUpper, outK);
                else if (_clsStage == ClsStFillLower) a.Add(fc, ClsFallPlacedMiddle, outK);
                else if (_clsStage == ClsStForced) { a.Add(fc, _clsStageCls >= 1 ? ClsFallForcedMiddle : ClsFallForcedLower, outK); ClsForcedDest(a, fc, to, outK); }
                else if (_clsStage == ClsStEmpty) a.Add(fc, ClsFallEmpty, outK);
                break;
            case ClsRtMidFall:
                a.Add(fc, ClsMidFallOut, outK);
                if (_clsStage == ClsStFillSame) a.Add(fc, ClsMidPlacedMiddle, outK);
                else if (_clsStage == ClsStFillLower) a.Add(fc, ClsMidPlacedLower, outK);
                else if (_clsStage == ClsStForced) { a.Add(fc, ClsMidForced, outK); ClsForcedDest(a, fc, to, outK); }
                else if (_clsStage == ClsStEmpty) a.Add(fc, ClsMidEmpty, outK);
                break;
        }
    }

    static void ClsForcedDest(ClsAcc a, int fc, Pop to, double outK)
    {
        if (to.ClassId == PopClass.Peasant) a.Add(fc, ClsForcedFarmer, outK);
        else if (to.ClassId == PopClass.Worker) a.Add(fc, ClsForcedWorker, outK);
    }

    /// <summary>出生と死（DemoPop の中から・兵士も含む POP ごと・平常の死・兵士の出生は 0）。</summary>
    static void ClsDemo(World w, Pop p, double births, double deaths)
    {
        if (!Wants("clsflow_s")) return;
        var a = ClsAccFor(w);
        int c = ClsId(p);
        a.Add(c, ClsBirths, births); a.Add(c, ClsDeaths, deaths);
    }

    /// <summary>(1502) 飢えの超過死亡（DemoFamine の中から・その POP の階級の行）。</summary>
    static void ClsFamine(World w, Pop p, double d)
    {
        if (!Wants("clsflow_s")) return;
        ClsAccFor(w).Add(ClsId(p), ClsDeathsFamine, d);
    }

    /// <summary>(1502) 軍の MoveCohort（徴募・兵の配り直し）の前：出し手と受け手の Size を置く。呼び手が Instruments.On を読む。</summary>
    internal static void ClsMilBegin(Pop? from, Pop? to)
    {
        _clsMilF0 = from?.Size ?? 0; _clsMilT0 = to?.Size ?? 0;
    }

    /// <summary>(1502) 軍の MoveCohort の後：受け手が兵で出し手が兵でない＝徴募（出し手の階級の行の出・兵の階級の行の入り）、両方が兵＝配り直し（兵の階級の行・出し手の減り）。</summary>
    internal static void ClsMilEnd(World w, Pop? from, Pop? to)
    {
        if (from is null || to is null || !Wants("clsflow_s")) return;
        double outK = _clsMilF0 - from.Size, inK = to.Size - _clsMilT0;
        if (outK == 0 && inK == 0) return;
        var a = ClsAccFor(w);
        if (to.IsSoldier && !from.IsSoldier) { a.Add(ClsId(from), ClsDraftOut, outK); a.Add(ClsId(to), ClsDraftIn, inK); }
        else if (to.IsSoldier && from.IsSoldier) a.Add(ClsId(from), ClsSoldierRedist, outK);
    }

    /// <summary>(1506) 州の中の農村と都市の移り（PopDecision.Run）の前：対の 2 つの POP と Size を置く。呼び手が Instruments.On を読む。</summary>
    internal static void ClsUrbBegin(Region region)
    {
        _clsUrbRural = _clsUrbUrban = null;
        if (!Wants("clsflow_s")) return;
        var (rural, urban) = PopDecision.MigrationPair(region);
        if (rural is null || urban is null) return;
        _clsUrbRural = rural; _clsUrbUrban = urban; _clsUrbR0 = rural.Size; _clsUrbU0 = urban.Size;
    }

    /// <summary>(1506) PopDecision.Run の後：前後の Size の差の符号で向きを決め、出し手の階級の行（出）と受け手の階級の行（入り）へ足す。</summary>
    internal static void ClsUrbEnd(World w)
    {
        Pop? rural = _clsUrbRural, urban = _clsUrbUrban;
        _clsUrbRural = _clsUrbUrban = null;
        if (rural is null || urban is null || !Wants("clsflow_s")) return;
        double dR = rural.Size - _clsUrbR0, dU = urban.Size - _clsUrbU0;
        if (dR == 0 && dU == 0) return;
        var a = ClsAccFor(w);
        if (dU > 0) { a.Add(ClsId(rural), ClsRuralUrbanOut, -dR); a.Add(ClsId(urban), ClsRuralUrbanIn, dU); }
        else { a.Add(ClsId(urban), ClsRuralUrbanOut, -dU); a.Add(ClsId(rural), ClsRuralUrbanIn, dR); }
    }

    /// <summary>越境の移民（MoveMigrants）の移す前：出し手と受け手の Size を置く。呼び手は On を読まずに呼んでよい。</summary>
    internal static void ClsMigBegin(Pop sp, Pop dp)
    {
        if (!On) return;
        _clsMigS0 = sp.Size; _clsMigD0 = dp.Size; _clsMigLive = true;
    }

    /// <summary>越境の移民の移した後：出し手の国の階級の行（出）と受け手の国の階級の行（入り）へ前後の Size の差を足す。呼び手は On を読まずに呼んでよい。</summary>
    internal static void ClsMigEnd(World src, World dst, Pop sp, Pop dp)
    {
        if (!On || !_clsMigLive) return;
        _clsMigLive = false;
        if (!Wants("clsflow_s")) return;
        double outK = _clsMigS0 - sp.Size, inK = dp.Size - _clsMigD0;
        if (outK == 0 && inK == 0) return;
        ClsAccFor(src).Add(ClsId(sp), ClsMigOut, outK);
        ClsAccFor(dst).Add(ClsId(dp), ClsMigIn, inK);
    }

    /// <summary>(1946) 州の付け替え（Territory.TransferRegion の頭）：付け替える州の POP の人数（移す前の Size）を、出し手の国の階級の行（出）と受け手の国の階級の行（入り）へ足す。受け手が無ければ出だけ。呼び手が Instruments.On を読む。</summary>
    internal static void ClsXferIfOn(World from, World? to, Region r) { if (On) ClsXfer(from, to, r); }

    internal static void ClsXfer(World from, World? to, Region r)
    {
        if (!Wants("clsflow_s")) return;
        var af = ClsAccFor(from);
        var at = to is null ? null : ClsAccFor(to);
        foreach (var p in r.Pops)
        {
            af.Add(ClsId(p), ClsXferOut, p.Size);
            at?.Add(ClsId(p), ClsXferIn, p.Size);
        }
    }

    [System.ThreadStatic] static double[]? _clsEst0, _clsEst1;   // (台帳 A179) 遺産の前と、相続税の後の層の貯蓄

    /// <summary>(台帳 A179) 遺産の決済（Estate.Settle）の前：死んだ層の貯蓄を控える。呼び手が Instruments.On を読む。</summary>
    internal static void ClsEstBegin(System.Collections.Generic.List<Estate.Dead> dead) { _clsEst0 = Wants("clsflow_s") ? ClsEstRead(dead) : null; _clsEst1 = null; }
    /// <summary>相続税を国庫へ移した後・遺産を渡す前。</summary>
    internal static void ClsEstTaxed(System.Collections.Generic.List<Estate.Dead> dead) { if (_clsEst0 is not null) _clsEst1 = ClsEstRead(dead); }
    static double[] ClsEstRead(System.Collections.Generic.List<Estate.Dead> dead) { var v = new double[dead.Count]; for (int i = 0; i < v.Length; i++) v[i] = dead[i].P.Savings.Value; return v; }

    /// <summary>遺産を渡した後：兵の層ごとに、控えた貯蓄と今の貯蓄・人数から会計の 6 列を作る。</summary>
    internal static void ClsEstEnd(World w, System.Collections.Generic.List<Estate.Dead> dead)
    {
        double[]? v0 = _clsEst0, v1 = _clsEst1; _clsEst0 = _clsEst1 = null;
        if (v0 is null || v1 is null) return;
        var a = ClsAccFor(w); var v2 = ClsEstRead(dead);
        for (int i = 0; i < v0.Length; i++)
        {
            var p = dead[i].P;
            if (!p.IsSoldier) continue;
            double s0 = dead[i].S0, now = v2[i]; int c = ClsId(p);
            a.Add(c, ClsEstDeadK, s0 - p.Size);
            bool heir = false; foreach (var q in dead[i].R.Pops) if (!q.IsSoldier && q.Size > 1e-12) { heir = true; break; }
            if (!heir || !(v0[i] > 0)) { a.Add(c, ClsEstSkipK, s0 - p.Size); continue; }
            a.Add(c, ClsEstDead, v0[i] * ((s0 - p.Size) / s0)); a.Add(c, ClsEstTax, v0[i] - v1[i]); a.Add(c, ClsEstMoved, v1[i] - now);
            a.Max(c, ClsEstGapMax, System.Math.Abs(now - v0[i] / s0 * p.Size) / v0[i]);
        }
    }

    // ---------------------------------------------------------------- 試験の読み口と表 ----------------------------------------------------------------

    /// <summary>試験の読み口：この国の今の蓄えの写し（階級×列・無ければ null）。</summary>
    internal static double[]? ClsflowSnapshot(World w) => ClsAccs.TryGetValue(w, out var a) ? (double[])a.V.Clone() : null;
    /// <summary>試験の読み口：蓄えを白紙へ。</summary>
    internal static void ClsflowReset(World w) { ClsAccs.Remove(w); ClsWarm.Remove(w); }
    /// <summary>(1946) 試験の読み口：この国の助走の蓄えの写し（無ければ null）。</summary>
    internal static double[]? ClsflowWarmSnapshot(World w) => ClsWarm.TryGetValue(w, out var a) ? (double[])a.V.Clone() : null;
    /// <summary>試験の読み口：直前の四半期に書いた行。</summary>
    internal static System.Collections.Generic.IReadOnlyList<string> ClsflowPeek(MultiNationSim sim) => ClsSinks.GetValue(sim, _ => new ClsSink()).Peek;

    static string ClsText(int col, double v) => col >= ClsEstDead && double.IsFinite(v) ? v.ToString("G17", System.Globalization.CultureInfo.InvariantCulture) : F(v);

    static void ClsflowTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Wants("clsflow_s") || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = ClsSinks.GetValue(sim, _ => new ClsSink());
        sk.Peek.Clear();
        if (sk.W is null) { sk.W = Open("clsflow", seed); sk.W.WriteLine(ClsflowHeaderText); }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string qs = q.ToString(inv), ys = sim.Nations[0].World.Year.ToString(inv);
        var size = new double[NC]; var names = new string?[NC];
        var sb = new System.Text.StringBuilder();
        // (1946) 助走の行（phase=1・quarter=-1）：本番の最初の呼びの頭で別の行として書き、助走の蓄えを空にする（本番の行へ混ぜない）。
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!ClsWarm.TryGetValue(w, out var wa)) continue;
            System.Array.Clear(size); System.Array.Clear(names);
            foreach (var r in w.Regions) foreach (var p in r.Pops) { int c = ClsId(p); size[c] += p.Size; names[c] ??= p.ClassName; }
            string wname = NameOf(w);
            for (int c = 0; c < NC; c++)
            {
                bool any = size[c] != 0;
                if (!any) for (int k = 0; k < ClsCols; k++) if (wa.V[c * ClsCols + k] != 0) { any = true; break; }
                if (!any) continue;
                sb.Clear();
                sb.Append("-1").Append('\t').Append(ys).Append('\t').Append(wname).Append('\t').Append(c.ToString(inv)).Append('\t').Append(names[c] ?? "").Append('\t').Append(F(size[c]));
                for (int k = 0; k < ClsCols; k++) sb.Append('\t').Append(ClsText(k, wa.V[c * ClsCols + k]));
                sb.Append("\t1");
                sk.W.WriteLine(sb.ToString());
            }
            ClsWarm.Remove(w);
        }
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            System.Array.Clear(size); System.Array.Clear(names);
            foreach (var r in w.Regions) foreach (var p in r.Pops) { int c = ClsId(p); size[c] += p.Size; names[c] ??= p.ClassName; }
            ClsAccs.TryGetValue(w, out var a);
            string name = NameOf(w);
            for (int c = 0; c < NC; c++)
            {
                bool any = size[c] != 0;
                if (!any && a is not null) for (int k = 0; k < ClsCols; k++) if (a.V[c * ClsCols + k] != 0) { any = true; break; }
                if (!any) continue;
                sb.Clear();
                sb.Append(qs).Append('\t').Append(ys).Append('\t').Append(name).Append('\t').Append(c.ToString(inv)).Append('\t').Append(names[c] ?? "").Append('\t').Append(F(size[c]));
                for (int k = 0; k < ClsCols; k++) sb.Append('\t').Append(ClsText(k, a is null ? 0 : a.V[c * ClsCols + k]));
                sb.Append("\t0");
                string line = sb.ToString();
                sk.W.WriteLine(line); sk.Peek.Add(line);
            }
            if (a is not null) System.Array.Clear(a.V);
        }
    }

    // ---------------------------------------------------------------- (1946) 流れの速さの物差し（報告の側の定数・シミュは読まない・Coefficients と POB_COEF には置かない） ----------------------------------------------------------------

    /// <summary>史実の極端の何倍を越えたら赤か（作者 12-16・設計 fast_flows_1216 §5）。</summary>
    internal const double ClsTenfold = 10.0;

    /// <summary>流れごとの史実の極端（人口に対する年の割合・設計 §2-1 の記憶・中）。列は ClsflowSnapshot の列の添字。</summary>
    internal static readonly (string Name, int Col, double Extreme)[] ClsExtremes =
    {
        ("農村と都市の移り（総量）", ClsRuralUrbanOut, 0.012),
        ("国外への移民の出", ClsMigOut, 0.03),
        ("出生", ClsBirths, 0.055),
        ("死亡", ClsDeaths, 0.08),
        ("飢えの死", ClsDeathsFamine, 0.08),
    };

    /// <summary>蓄え（階級×列・<paramref name="periodsPerYear"/> 回で 1 年分になる長さ）と国の人口（千人）から、史実の極端の 10 倍を越える流れの名を返す（上の側だけ・1/10 未満の側は助走では移民が凍結なので数えない）。</summary>
    internal static System.Collections.Generic.List<string> ClsOverTenfold(double[] snap, double popK, double periodsPerYear)
    {
        var names = new System.Collections.Generic.List<string>();
        if (!(popK > 0)) return names;
        foreach (var (name, col, ext) in ClsExtremes)
        {
            double s = 0; for (int c = 0; c < NC; c++) s += snap[c * ClsCols + col];
            if (s / popK * periodsPerYear > ext * ClsTenfold) names.Add(name);
        }
        return names;
    }

    /// <summary>行って戻る量：Σ|年の純| − |Σ 年の純|（設計 §2-3・5 年の窓に使う）。</summary>
    internal static double ClsWindowCancel(System.ReadOnlySpan<double> nets)
    {
        double sa = 0, sn = 0;
        foreach (var x in nets) { sa += System.Math.Abs(x); sn += x; }
        return sa - System.Math.Abs(sn);
    }

    static void ClsflowClose(MultiNationSim sim) { if (ClsSinks.TryGetValue(sim, out var s)) { s.W?.Dispose(); s.W = null; } }
}
