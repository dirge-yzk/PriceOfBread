using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// (1472) 計器 invfin_s（国×CapitalMarket.Step の呼び）・invfinr_s（州×四半期）：投資家の貯蓄の吸い口と投資の予算。
// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を作らない（積算は ConditionalWeakTable と ThreadStatic の計器の欄・試合の終わりに捨てる）。
// 額は計器が World の欄（投資家の貯蓄・外資の残高・対外資産・与信残高）を段の前後で自分で読んだ差。エンジンの局所を受けるのは distrust・want・利息・予算だけ（式を写さないため）。
// 呼びは全てエンジンの側の Instruments.On の if の中（この中では On を読まない＝外へ出した呼びは InvfinInstrumentTests が赤にする）。
public static partial class Instruments
{
    internal const string InvfinHeaderText = "quarter\tcall\tyear\tnation\tfxRate\tcapSavPreStock\tothSavPreStock\tinvSavPosPreStock\tdistrust\tdomFlightWant\tcapDomFlightGotInCall\tothDomFlightGotInCall\tabroadDomFlightStockDelta\tcapFlightGotInCall\tothFlightGotInCall\tcapDivPaidInCall\tothDivPaidInCall\tcapInFlightInCall\tothInFlightInCall\tfciInFlightStockDelta\tcapBackInCall\tothBackInCall\tcapNewFlowNetInCall\tothNewFlowNetInCall\tfciNewFlowStockDelta\tabroadNewFlowStockDelta\tcapBondIntInCall\tothBondIntInCall\tcapSavEndStock\tothSavEndStock\tinvSavPosEndStock\tcreditLentSincePrevCall\tcreditRepaidSincePrevCall\tcreditInterestPaidSincePrevCall\tcreditInterestCapitalizedSincePrevCall\tloanRatePerYearAtCall\tcapBackstopSincePrevCall\tnonCapBackstopSincePrevCall\thomeCapSavMinAtBudget\thomeBudgetCallsSincePrevCall";
    internal const string InvfinrHeaderText = "quarter\tyear\tnation\tregion\tbudgetCalls\tcapSavNonPositiveCalls\tbudgetZeroCalls\tbudgetPreChillSum\tcapSavAtBudgetMin";

    /// <summary>1 回の CapitalMarket.Step の中の欄（国の番号で引く）。C＝資本家・O＝IsInvestor の他の階級・どちらも符号つきの貯蓄の和。</summary>
    sealed class InvfinStep
    {
        public int N; public bool Live; public int PreI = -1;
        public double[] Pre0C = [], Pre0O = [], Pre0P = [], Fci0 = [], Distrust = [], Want = [];
        public double[] AC = [], AO = [], AbroadA = [], BC = [], BO = [], CC = [], CO = [], FciM = [];
        public double[] DomC = [], DomO = [], AbroadDom = [], FlC = [], FlO = [], DvC = [], DvO = [], FciDrop = [];
        public double[] EC = [], EO = [], FciE = [], GC = [], GO = [], AbroadG = [], HC = [], HO = [];
        public double[] InC = [], InO = [], FciIn = [], BackC = [], BackO = [], NewC = [], NewO = [], FciNew = [], AbroadNew = [];
        public void Size(int n)
        {
            N = n;
            foreach (var f in typeof(InvfinStep).GetFields())
                if (f.FieldType == typeof(double[])) f.SetValue(this, new double[n]);
        }
    }
    /// <summary>国ごとの、前の呼びから今の呼びまでの積算（Credit・穴埋め・首都の州の予算）。</summary>
    sealed class InvfinNat { public double Lent, Repaid, IntPaid, IntCap, BsCap, BsNon, HomeMin = double.PositiveInfinity, LoansPre = double.NaN; public int HomeCalls; }
    /// <summary>州ごとの、四半期の中の予算の呼びの積算。</summary>
    sealed class InvfinReg { public int Calls, NonPos, Zero; public double Sum, Min = double.PositiveInfinity; }
    sealed class InvfinSink { public System.IO.StreamWriter? W, WR; public bool Header, HeaderR; }

    [System.ThreadStatic] static System.Text.StringBuilder? _invfinBuf;
    [System.ThreadStatic] static object? _invfinKey;
    [System.ThreadStatic] static int _invfinCall;
    [System.ThreadStatic] static InvfinStep? _invfinStep;
    [System.ThreadStatic] static int _invfinEntries;   // 受け口に入った回数（On が切れている時に 0 のままであることを試験が見る）
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, InvfinSink> InvfinSinks = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, InvfinNat> InvfinNats = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, InvfinReg> InvfinRegs = new();

    static bool InvfinWanted() => Tg.Invfin;   // 2 表とも選ばれなければ入口で積算ごと飛ぶ（(1478) 選びの真偽は Tg の 1 か所＝他の群と同じ）
    static string InvfinR(double v) => double.IsNaN(v) ? "na" : v.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
    static string InvfinI(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
    // 型の外への取り出しはこの 5 か所だけ（ValueCountRatchetTests の "Instruments" の数）。
    static double InvfinSav(Pop p) => p.Savings.Value;
    static double InvfinFci(World w) => w.ForeignCapitalIn.Value;
    static double InvfinAbroad(World w) => w.CapitalAbroad.Value;
    static double InvfinLoans(World w) => w.Bank is { } b ? b.Loans.Value : 0;
    static double InvfinLoanRate(World w) => w.LoanRatePerYear.Value;

    /// <summary>試験用：溜めた invfin_s の行（quarter の列を付ける前）。</summary>
    internal static string InvfinPeek() => _invfinBuf?.ToString() ?? "";
    /// <summary>試験用：溜めた行と呼びの数えを捨てる。</summary>
    internal static void InvfinReset() { _invfinBuf = null; _invfinKey = null; _invfinCall = 0; _invfinStep = null; _invfinEntries = 0; }
    /// <summary>試験用：受け口に入った回数。</summary>
    internal static int InvfinEntries => _invfinEntries;

    /// <summary>国の投資家（CapitalMarket.IsInvestor）の貯蓄の和：資本家・他の階級（符号つき）と max(0, 貯蓄) の和。</summary>
    static void InvfinScan(World w, out double cap, out double oth, out double pos)
    {
        cap = 0; oth = 0; pos = 0;
        foreach (var (_, p) in w.AllPopsWithRegion())
        {
            if (!CapitalMarket.IsInvestor(p)) continue;
            double s = InvfinSav(p);
            if (p.ClassId == PopClass.Capitalist) cap += s; else oth += s;
            pos += System.Math.Max(0, s);
        }
    }

    /// <summary>呼びの頭（最初の国の最初の受け口）：全ての国の Step の前の値を読む。国 <paramref name="i"/> の自分の番の前の値も読む。</summary>
    static InvfinStep? InvfinOpen(IReadOnlyList<Simulation> nations, int i)
    {
        var st = _invfinStep;
        if (i == 0 && (st is null || !st.Live || st.PreI != 0))
        {
            var key = nations[0].World.Diplomacy;
            if (!ReferenceEquals(key, _invfinKey) || _invfinBuf is null) { _invfinBuf = new(); _invfinKey = key; _invfinCall = 0; }
            _invfinCall++;
            st = _invfinStep ??= new InvfinStep();
            st.Size(nations.Count); st.Live = true; st.PreI = -1;
            for (int h = 0; h < st.N; h++)
            {
                var wh = nations[h].World;
                InvfinScan(wh, out st.Pre0C[h], out st.Pre0O[h], out st.Pre0P[h]);
                st.Fci0[h] = InvfinFci(wh); st.Distrust[h] = double.NaN; st.Want[h] = double.NaN;
            }
        }
        if (st is null || !st.Live || st.N != nations.Count || i >= st.N) return null;
        if (st.PreI != i)
        {
            st.PreI = i;
            InvfinScan(nations[i].World, out st.AC[i], out st.AO[i], out _);
            st.AbroadA[i] = InvfinAbroad(nations[i].World);
        }
        return st;
    }

    /// <summary>CapitalMarket.Step の distrust の行の直後：エンジンの局所の不信を受ける（国内の逃避の前＝自分の番の前の値もここで読む）。</summary>
    internal static void InvfinDistrust(IReadOnlyList<Simulation> nations, int i, double distrust)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (InvfinOpen(nations, i) is { } st) st.Distrust[i] = distrust;
    }

    /// <summary>CapitalMarket.Step の want の行の直後（TakeGold の前）：エンジンの局所の請求を受ける。</summary>
    internal static void InvfinWant(IReadOnlyList<Simulation> nations, int i, double want)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (InvfinOpen(nations, i) is { } st) st.Want[i] = want;
    }

    /// <summary>国 <paramref name="i"/> の番の中の印：slot 1＝国内の逃避の後・2＝外資の逃避の後・3＝配当と落としの後。前の印からの貯蓄の減りを取られた額として読む。</summary>
    internal static void InvfinMark(IReadOnlyList<Simulation> nations, int i, int slot)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (InvfinOpen(nations, i) is not { } st) return;
        var w = nations[i].World;
        InvfinScan(w, out double c, out double o, out _);
        if (slot == 1)
        {
            st.BC[i] = c; st.BO[i] = o; st.DomC[i] = st.AC[i] - c; st.DomO[i] = st.AO[i] - o;
            st.AbroadDom[i] = InvfinAbroad(w) - st.AbroadA[i]; st.FciM[i] = InvfinFci(w);
        }
        else if (slot == 2) { st.CC[i] = c; st.CO[i] = o; st.FlC[i] = st.BC[i] - c; st.FlO[i] = st.BO[i] - o; }
        else { st.DvC[i] = st.CC[i] - c; st.DvO[i] = st.CO[i] - o; st.FciDrop[i] = st.FciM[i] - InvfinFci(w); }
    }

    /// <summary>国のループの外の段：phase 0＝ループの後（他国の逃避の受け）・1＝還流の後・2＝新規の流れの後・3＝Step の末（外債の利子の後・行を溜める）。</summary>
    internal static void InvfinStage(IReadOnlyList<Simulation> nations, int phase)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        var st = _invfinStep;
        if (st is null || !st.Live || st.N != nations.Count) return;
        for (int i = 0; i < st.N; i++)
        {
            var w = nations[i].World;
            InvfinScan(w, out double c, out double o, out double p);
            if (phase == 0)
            {
                st.EC[i] = c; st.EO[i] = o; st.FciE[i] = InvfinFci(w);
                // InFlight の 2 列（cap・oth）は残りで取った列＝国のループの前後の投資家の貯蓄の差に、自国の 3 つの取り（国内の逃避・外資の逃避・配当）を足し戻した額。
                // 投資家の居ない国では受けが国庫へ入る（CapitalMarket.GiveGold）＝この 2 列は 0 のままで、外資の残高の側（fciInFlightStockDelta）だけが増える。
                st.InC[i] = c - st.Pre0C[i] + st.DomC[i] + st.FlC[i] + st.DvC[i];
                st.InO[i] = o - st.Pre0O[i] + st.DomO[i] + st.FlO[i] + st.DvO[i];
                st.FciIn[i] = st.FciE[i] - st.Fci0[i] + st.FciDrop[i];
            }
            else if (phase == 1) { st.GC[i] = c; st.GO[i] = o; st.AbroadG[i] = InvfinAbroad(w); st.BackC[i] = c - st.EC[i]; st.BackO[i] = o - st.EO[i]; }
            else if (phase == 2)
            {
                st.HC[i] = c; st.HO[i] = o; st.NewC[i] = c - st.GC[i]; st.NewO[i] = o - st.GO[i];
                st.FciNew[i] = InvfinFci(w) - st.FciE[i]; st.AbroadNew[i] = InvfinAbroad(w) - st.AbroadG[i];
            }
            else InvfinRow(st, w, i, c, o, p);
        }
        if (phase == 3) st.Live = false;
    }

    static void InvfinRow(InvfinStep st, World w, int i, double endC, double endO, double endP)
    {
        var a = InvfinNats.GetValue(w, _ => new InvfinNat());
        var b = _invfinBuf ??= new();
        b.Append(InvfinI(_invfinCall)).Append('\t').Append(InvfinI(w.Year)).Append('\t').Append(NameOf(w)).Append('\t').Append(InvfinR(w.FxRate));
        void A(double v) => b.Append('\t').Append(InvfinR(v));
        A(st.Pre0C[i]); A(st.Pre0O[i]); A(st.Pre0P[i]); A(st.Distrust[i]); A(st.Want[i]);
        A(st.DomC[i]); A(st.DomO[i]); A(st.AbroadDom[i]); A(st.FlC[i]); A(st.FlO[i]); A(st.DvC[i]); A(st.DvO[i]);
        A(st.InC[i]); A(st.InO[i]); A(st.FciIn[i]); A(st.BackC[i]); A(st.BackO[i]);
        A(st.NewC[i]); A(st.NewO[i]); A(st.FciNew[i]); A(st.AbroadNew[i]);
        A(endC - st.HC[i]); A(endO - st.HO[i]); A(endC); A(endO); A(endP);
        A(a.Lent); A(a.Repaid); A(a.IntPaid); A(a.IntCap); A(InvfinLoanRate(w)); A(a.BsCap); A(a.BsNon);
        A(a.HomeCalls > 0 ? a.HomeMin : double.NaN); b.Append('\t').Append(InvfinI(a.HomeCalls)).Append('\n');
        a.Lent = a.Repaid = a.IntPaid = a.IntCap = a.BsCap = a.BsNon = 0; a.HomeMin = double.PositiveInfinity; a.HomeCalls = 0;
    }

    /// <summary>Credit.Step の貸しの段の前（slot 0）と後（1）：与信残高の増えを貸し・減りを縮めに積む。助走の日は数えない。</summary>
    internal static void InvfinCredit(World w, int slot)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (w.WarmupFrozen) return;
        var a = InvfinNats.GetValue(w, _ => new InvfinNat());
        if (slot == 0) { a.LoansPre = InvfinLoans(w); return; }
        if (double.IsNaN(a.LoansPre)) return;
        double d = InvfinLoans(w) - a.LoansPre; a.LoansPre = double.NaN;
        if (d > 0) a.Lent += d; else if (d < 0) a.Repaid -= d;
    }

    /// <summary>Credit.Step の利息の段：エンジンの局所の払いと繰り入れを積む。</summary>
    internal static void InvfinInterest(World w, double paid, double capitalized)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (w.WarmupFrozen) return;
        var a = InvfinNats.GetValue(w, _ => new InvfinNat());
        a.IntPaid += paid; a.IntCap += capitalized;
    }

    /// <summary>BackstopNegativeSavings の移しの前：負の貯蓄の大きさを資本家とそれ以外に積む。</summary>
    internal static void InvfinBackstop(World w, Pop p)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (w.WarmupFrozen) return;
        var a = InvfinNats.GetValue(w, _ => new InvfinNat());
        double need = -InvfinSav(p);
        if (p.ClassId == PopClass.Capitalist) a.BsCap += need; else a.BsNon += need;
    }

    /// <summary>EconomyStep の投資の予算の行の直後：<paramref name="budgetPreChill"/>＝エンジンの局所（接収の冷えを掛ける前）。貯蓄は州の投資家の POP を自分で読む。</summary>
    internal static void InvfinBudget(World w, Region r, double budgetPreChill)
    {
        _invfinEntries++;
        if (!InvfinWanted()) return;
        if (w.WarmupFrozen) return;
        if (r.InvestorPopIndex < 0 || r.InvestorPopIndex >= r.Pops.Count) return;
        double sav = InvfinSav(r.Pops[r.InvestorPopIndex]);
        var g = InvfinRegs.GetValue(r, _ => new InvfinReg());
        g.Calls++; if (!(sav > 0)) g.NonPos++; if (!(budgetPreChill > 0)) g.Zero++;
        g.Sum += budgetPreChill; if (sav < g.Min) g.Min = sav;
        if (!ReferenceEquals(r, w.Region)) return;
        var a = InvfinNats.GetValue(w, _ => new InvfinNat());
        a.HomeCalls++; if (sav < a.HomeMin) a.HomeMin = sav;
    }

    /// <summary>四半期の末（<see cref="Quarter"/>）：溜めた国の行を追記し、州の積算を行にして戻す。</summary>
    static void InvfinTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!InvfinWanted()) return;
        var sk = InvfinSinks.GetValue(sim, _ => new InvfinSink());
        var qs = InvfinI(q);
        if (_invfinBuf is { Length: > 0 } buf)
        {
            if (ReferenceEquals(sim.Nations.Count > 0 ? sim.Nations[0].World.Diplomacy : null, _invfinKey))
            {
                sk.W ??= Open("invfin", seed);
                if (!sk.Header) { sk.W.WriteLine(InvfinHeaderText); sk.Header = true; }
                foreach (var line in buf.ToString().Split('\n', System.StringSplitOptions.RemoveEmptyEntries)) sk.W.WriteLine(qs + "\t" + line);
            }
            buf.Clear();
        }
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            foreach (var r in w.Regions)
            {
                if (!InvfinRegs.TryGetValue(r, out var g) || g.Calls == 0) continue;
                sk.WR ??= Open("invfinr", seed);
                if (!sk.HeaderR) { sk.WR.WriteLine(InvfinrHeaderText); sk.HeaderR = true; }
                sk.WR.WriteLine(string.Join('\t', qs, InvfinI(w.Year), NameOf(w), r.Name, InvfinI(g.Calls), InvfinI(g.NonPos), InvfinI(g.Zero), InvfinR(g.Sum), InvfinR(g.Min)));
                g.Calls = g.NonPos = g.Zero = 0; g.Sum = 0; g.Min = double.PositiveInfinity;
            }
        }
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void InvfinClose(MultiNationSim sim)
    {
        if (InvfinSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; sk.WR?.Dispose(); sk.WR = null; }
    }
}
