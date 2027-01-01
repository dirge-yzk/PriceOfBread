using TrEntry = (int nation, PriceOfBread.SimCore.Region r, double lat, double lon, double landKm, int pool, bool linked, double ownLat, double ownLon, bool seaOk);

namespace PriceOfBread.SimCore;

public sealed partial class InternationalMarket
{
    internal static long CntIdleSkips;
    [System.NonSerialized] private long[]? _cost;
    internal long[] Cost => _cost ??= new long[CostLedger.Count];
    internal long[]? CostOrNull => _cost;
    internal static bool DealConstAlwaysStale;
    [System.NonSerialized] internal long DealCount;   // 成約の数（試験と計器が読む・結果に入らない）
    [System.ThreadStatic] internal static bool LazyFillOff;   // 試験用：着値の充填の後回しを切る（旧の形）

    /// <summary>(1392) 参照価格の金建て＝財の参照価格×州の PriceLevel×為替（掛ける順はこのまま）。買い手の州・売り手の州のどちらにも使う。</summary>
    private static double RefGold(Good gd, Region r, double exRate) => gd.RefPrice * r.PriceLevel * exRate;

    private const int RolloverGuardMax = 400;
    private const byte RoadSea = 0, RoadLand = 1, RoadLandFromSea = 2;   // 候補の道：海・陸・海が使えずに陸の着値で入れ直した陸
    // (1845) c251ik 休眠の探しの順番の札の鍵＝名の FNV-1a 32（州の鍵と財の鍵が同じ式）。財の鍵は財の名から作る＝財の番号を詰めても各財の番の四半期は変わらない
    internal static uint IdleNameKey(string name) { uint h = 2166136261u; foreach (char ch in name) h = (h ^ ch) * 16777619u; return h; }
    internal static void FillIdleGoodKeys(Good?[] goodById, int gc, uint[] keys) { for (int g = 0; g < gc; g++) keys[g] = goodById[g] is { } gd ? IdleNameKey(gd.Name) : 0u; }
    public double[][]? PairFlowQ;
    public double[][]? LastPairFlow;   // 前の四半期の国×国の取引額＝状態変数の例外（読み手は画面の地図の海路だけ・シミュは読まない・Market は SaveGame.FieldsOf でセーブに載る。国が消える時は詰め直し・取引の無い四半期は null）
    public double[]? DiscoveryGoodFlowQ;
    [System.NonSerialized] private int[][]? _discCarriers, _discRowsByCarrier;
    internal int[][] DiscoveryCarriers(IReadOnlyList<Simulation> nations, Coefficients c)
    {
        if (_discCarriers is null)
        {
            var ws = new List<World>(nations.Count);
            foreach (var n in nations) ws.Add(n.World);
            _discCarriers = Discovery.CarriersByRow(ws);
            _discRowsByCarrier = Discovery.RowsByCarrier(_discCarriers);
        }
        return _discCarriers;
    }
    internal void AccumulateDiscovery(IReadOnlyList<Simulation> nations, Coefficients c, int seller, int buyer, int g, double value)
    {
        var gf = DiscoveryGoodFlowQ ??= new double[Catalog.Goods.Length];
        if (g < 0 || g >= gf.Length || !(value > 0)) return;
        gf[g] += value;
        DiscoveryCarriers(nations, c);
        var rows = _discRowsByCarrier![g];
        if (rows.Length == 0) return;
        var ks = nations[seller].World.Discovered; var wb = nations[buyer].World; var kb = wb.Discovered;
        foreach (int r in rows)
            if (Discovery.Known(ks, r) && !Discovery.Known(kb, r))
            {
                (wb.DiscoveryImportQ ??= new double[Catalog.Discoveries.Length])[r] += value;
                if (Instruments.On) Instruments.DiscoveryContact(wb, nations[seller].World, r, g, value);
            }
    }
    private void AccumulatePairFlow(int seller, int buyer, double value, int n)
    {
        if (PairFlowQ is null || PairFlowQ.Length != n)
        {
            PairFlowQ = new double[n][];
            for (int i2 = 0; i2 < n; i2++) PairFlowQ[i2] = new double[n];
        }
        PairFlowQ[seller][buyer] += value;
    }

    [System.NonSerialized] private int _scopeStamp;
    internal static double PairKmCore(TrEntry[] tr, int[] seaNodeOf, double[] seaHalf, bool[] suezOkN, bool[] panOkN, double[] terrCost, double[] landRatio, int[] landNode, double[] landGraft, int a, int b, out bool land)
    {
        double viaSea = double.PositiveInfinity;
        if (tr[a].seaOk && tr[b].seaOk)
        {
            double sea = SeaGraph.SeaDistanceKmFromNodes(seaNodeOf[a], seaNodeOf[b], seaHalf[a] + seaHalf[b], tr[a].lat, tr[a].lon, tr[b].lat, tr[b].lon, suezOkN[tr[a].nation] && suezOkN[tr[b].nation], panOkN[tr[a].nation] && panOkN[tr[b].nation]);
            viaSea = sea + tr[a].landKm * terrCost[a] * landRatio[a] + tr[b].landKm * terrCost[b] * landRatio[b];
        }
        land = false;
        // (1915) 旗 LandRouteEnabled は焼き込んだ（陸路の直行の道だけが残る・行数を保つ）
        int na = landNode[a], nb = landNode[b];
        if (na < 0 || nb < 0) return viaSea;
        double raw = PathGraph.LandMatrix()[na * PathGraph.Nodes.Length + nb];
        if (double.IsPositiveInfinity(raw)) return viaSea;
        double viaLand = (raw + landGraft[a] + landGraft[b]) * 0.5 * (terrCost[a] * landRatio[a] + terrCost[b] * landRatio[b]);
        land = viaLand < viaSea;
        return Math.Min(viaSea, viaLand);
    }

    /// <summary>(2229) 着値の割増＝口銭×(1＋距離÷基準)＋重さ×(距離÷基準)＋危険（左から足す）。清算の 3 か所（最良の再走査・下界・本走査）と外の読み手が同じ式を読む。</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static double Surcharge(double margin, double weightAdd, double km, double risk) => Surcharge(margin, weightAdd, km, km, risk);
    /// <summary>同じ式で、重さの割増を掛ける距離 kmW を分けた物。海を自分で走る船（Catalog.SeaWeight＝0）は、海の道では陸の脚の分だけ。ほかの荷は kmW＝km。</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static double Surcharge(double margin, double weightAdd, double km, double kmW, double risk)
        => margin * (1.0 + km / Diplomacy.DistanceNormKm) + weightAdd * (kmW / Diplomacy.DistanceNormKm) + risk;

    /// <summary>(2229) 着値の倍＝1＋割増＋関税の側＋封鎖（左から足す）。着値＝売り値×倍。</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static double FareFactor(double surcharge, double wedge, double block) => 1 + surcharge + wedge + block;

    internal const byte KmStDone = 1, KmStSea = 2, KmStLand = 4;

    internal static byte PairKmParts(TrEntry[] tr, int[] seaNodeOf, double[] seaHalf, bool[] suezOkN, bool[] panOkN, int[] landNode, double[] landGraft, int a, int b, out double sea, out double landHalf)
    {
        byte st = KmStDone; sea = 0; landHalf = 0;
        if (tr[a].seaOk && tr[b].seaOk)
        {
            sea = SeaGraph.SeaDistanceKmFromNodes(seaNodeOf[a], seaNodeOf[b], seaHalf[a] + seaHalf[b], tr[a].lat, tr[a].lon, tr[b].lat, tr[b].lon, suezOkN[tr[a].nation] && suezOkN[tr[b].nation], panOkN[tr[a].nation] && panOkN[tr[b].nation]);
            st |= KmStSea;
        }
        // (1915) 旗 LandRouteEnabled は焼き込んだ（陸路の直行の道だけが残る・行数を保つ）
        int na = landNode[a], nb = landNode[b];
        if (na < 0 || nb < 0) return st;
        double raw = PathGraph.LandMatrix()[na * PathGraph.Nodes.Length + nb];
        if (double.IsPositiveInfinity(raw)) return st;
        landHalf = (raw + landGraft[a] + landGraft[b]) * 0.5;
        return (byte)(st | KmStLand);
    }

    /// <summary>海の荷を続けて運べる残りか（容量の残り〔帆船の時間〕÷重さが 1e-12 を超える）。船の力を使わない荷（海の重さ 0＝自分で走る船）は残り 0 でも運べる。凍った港の残りは −1＝何も運べない。海の残りを見る全ての箇所がこの 1 本を読む。</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static bool SeaOpen(double left, double weight) => weight > 0 ? left > 1e-12 * Math.Max(1e-9, weight) : left >= 0;

    /// <summary>2 つの州の間で海の荷を運べるか：どちらの港も凍っておらず（凍った港の残りの番号＝ice）、両端のどちらかの国に船の残りが在る。どちらの国の船でも運べる（両方が在れば半分ずつ・片方だけならその国が全部）。</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static bool SeaPair(double[] left, int ice, int a, int b, double weight) => a != ice && b != ice && (SeaOpen(left[a], weight) || SeaOpen(left[b], weight));

    internal static double ComposeKm(byte st, double sea, double landHalf, double ea, double eb, double ka, double kb, out bool land)
    {
        double viaSea = (st & KmStSea) != 0 ? sea + ea + eb : double.PositiveInfinity;
        land = false;
        if ((st & KmStLand) == 0) return viaSea;
        double viaLand = landHalf * (ka + kb);
        land = viaLand < viaSea;
        return Math.Min(viaSea, viaLand);
    }

    [System.NonSerialized] internal int ClearingSerial;

    private static double PayRailFreight(IReadOnlyList<Simulation> nations, TrEntry[] tr, int tc, double[] railRecv, double[] exRate, ref double fxIntended)
    {
        bool ins = Instruments.On;
        double back = 0;
        Dictionary<string, int>? keyOf = null;
        List<Pop>?[]? invOf = null;
        for (int t = 0; t < tc; t++)
        {
            double g = railRecv[t];
            if (!(g > 0)) continue;
            var r = tr[t].r; int n = tr[t].nation; var W = nations[n].World;
            double sumF = 0;
            for (int k = 0; k < r.ForeignShares.Length; k++) if (r.ForeignShares[k] > 0) sumF += r.ForeignShares[k];
            double scale = sumF > 1.0 ? 1.0 / sumF : 1.0;
            double dom = g;
            if (sumF > 0)
                for (int k = 0; k < r.ForeignShares.Length && k < r.ForeignRulers.Length; k++)
                {
                    double x = r.ForeignShares[k];
                    if (!(x > 0)) continue;
                    if (keyOf is null)
                    {
                        keyOf = new Dictionary<string, int>(StringComparer.Ordinal);
                        for (int i2 = 0; i2 < nations.Count; i2++)
                            if (nations[i2].World.SelfPower is { } sp) keyOf.TryAdd(sp.BaseName.Length > 0 ? sp.BaseName : sp.Name, i2);
                        invOf = new List<Pop>?[nations.Count];
                    }
                    if (!keyOf.TryGetValue(r.ForeignRulers[k], out int f) || f == n) continue;
                    var inv = invOf![f];
                    if (inv is null)
                    {
                        inv = new List<Pop>();
                        foreach (var r2 in nations[f].World.Regions) if (r2.InvestorPopIndex >= 0 && r2.InvestorPopIndex < r2.Pops.Count) inv.Add(r2.Pops[r2.InvestorPopIndex]);
                        invOf[f] = inv;
                    }
                    double sz = 0; foreach (var p2 in inv) sz += p2.Size;
                    if (!(sz > 1e-9)) continue;
                    double gf = g * x * scale;
                    dom -= gf;
                    double amtF = gf / exRate[f];
                    fxIntended += amtF;
                    World.Transfer((null, null), (nations[f].World, inv, null), amtF, TreasuryCat.OtherIn, income: true);
                    if (ins) Instruments.RailFreightPaid(r, nations[f].World, gf);
                }
            if (!(dom > 0)) continue;
            List<Pop>? rec = null;
            if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count && r.Pops[r.InvestorPopIndex].Size > 1e-9) rec = [r.Pops[r.InvestorPopIndex]];
            else { double szR = 0; foreach (var p2 in r.Pops) szR += p2.Size; if (szR > 1e-9) rec = r.Pops; }
            if (rec is null) { back += dom; continue; }
            double amt = dom / exRate[n];
            fxIntended += amt;
            World.Transfer((null, null), (W, rec, null), amt, TreasuryCat.OtherIn, income: true);
            if (ins) Instruments.RailFreightPaid(r, W, dom);
        }
        return back;
    }


    private readonly struct Seller(int node, double price, double stock)
    {
        public readonly int Node = node;
        public readonly double Price = price;
        public readonly double Stock = stock;
    }

    private static void RecordPartner(string[]? slot, int g, string name, double value, double[] top)
    {
        if (slot is null || !(value > top[g])) return;
        top[g] = value; slot[g] = name;
    }

    internal sealed class KmScratch
    {
        public int Tc = -1;
        public double RiskLambda = double.NaN;
        public double[] Km = [], Risk = [];
        public double[] Sea = [], LandHalf = [];
        public byte[] St = [];
        public double[] E = [], K = [];
        public bool[] Land = [];
        public long[] Sig = [], SigNext = [], RSig = [], RSigNext = [];
        public double[] LbKm = [];
        public int[] NatOff = [], NatSt = [], NatCur = [];
        // (2229) 距離の読み口：清算の中の KmOf・LbKmOf と外の読み手が同じ 1 本（Pair）を読む。Bind が要る値を自分の配列へ写す＝清算の作業場（Release が Tr を消す）を参照で持たない
        public TrEntry[] Tr = [];
        public int[] SeaNodeOf = [], LandNode = [];
        public double[] SeaHalf = [], LandGraft = [];
        public bool[] SuezOkN = [], PanOkN = [];
        public long NRaw, NComp;
        // 読んでよい時の照らし：Bind した市場と清算の番号（別の試合・古い清算の値は例外）
        public WeakReference<InternationalMarket>? Owner; public int Serial = -1;
        public void Alloc(int tc, double riskLambda)
        {
            Tc = tc; RiskLambda = riskLambda;
            Km = new double[tc * tc]; System.Array.Fill(Km, -1.0); Land = new bool[tc * tc];
            Sea = new double[tc * tc]; LandHalf = new double[tc * tc]; St = new byte[tc * tc];
            Risk = new double[tc * tc]; System.Array.Fill(Risk, -1.0);
        }
        public void Bind(InternationalMarket owner, int serial, TrEntry[] tr, int tc, int[] seaNodeOf, double[] seaHalf, bool[] suezOkN, bool[] panOkN, int[] landNode, double[] landGraft, double[] terrCost, double[] landRatio)
        {
            if (Owner is null || !Owner.TryGetTarget(out var o) || !ReferenceEquals(o, owner)) Owner = new WeakReference<InternationalMarket>(owner);
            Serial = serial;
            if (Tr.Length < tc) Tr = new TrEntry[tc];
            for (int t0 = 0; t0 < tc; t0++) { var e = tr[t0]; Tr[t0] = (e.nation, null!, e.lat, e.lon, e.landKm, 0, false, 0.0, 0.0, e.seaOk); }   // PairKmParts が読む 5 欄だけ写す（州への参照は持たない）
            CopyOwn(ref SeaNodeOf, seaNodeOf, tc); CopyOwn(ref SeaHalf, seaHalf, tc); CopyOwn(ref LandNode, landNode, tc); CopyOwn(ref LandGraft, landGraft, tc);
            CopyOwn(ref SuezOkN, suezOkN, suezOkN.Length); CopyOwn(ref PanOkN, panOkN, panOkN.Length);
            if (E.Length < tc) { E = new double[tc]; K = new double[tc]; }
            for (int t0 = 0; t0 < tc; t0++) { E[t0] = tr[t0].landKm * terrCost[t0] * landRatio[t0]; K[t0] = terrCost[t0] * landRatio[t0]; }
        }
        static void CopyOwn<T>(ref T[] dst, T[] src, int n)
        {
            if (dst.Length < n) dst = new T[n];
            System.Array.Copy(src, dst, n);
        }
        public double Pair(int a, int b, int ix, out bool landOut)
        {
            byte st = St[ix]; double sea, lh;
            if (st == 0) { st = PairKmParts(Tr, SeaNodeOf, SeaHalf, SuezOkN, PanOkN, LandNode, LandGraft, a, b, out sea, out lh); St[ix] = st; Sea[ix] = sea; LandHalf[ix] = lh; NRaw++; }
            else { sea = Sea[ix]; lh = LandHalf[ix]; NComp++; }
            double km = ComposeKm(st, sea, lh, E[a], E[b], K[a], K[b], out bool land);
            landOut = land;
            return km;
        }
        /// <summary>海を自分で走る船の道の選び：海と陸の両方でつながる組は、着値の割増（口銭×km＋重さの割増×kmW）の安い方。同じ値なら km の選び（Pair）のまま。戻り値＝道の換算 km・kmW＝重さの割増が掛かる km（海の道は両端の陸の脚・陸の道は全部）。</summary>
        public double ShipPair(int a, int b, int ix, double margin, double weightAdd, out bool land, out double kmW)
        {
            double km = Pair(a, b, ix, out land); byte st = St[ix]; double legs = E[a] + E[b];
            if ((st & KmStSea) != 0 && (st & KmStLand) != 0)
            {
                double sea = Sea[ix] + E[a] + E[b], road = LandHalf[ix] * (K[a] + K[b]);
                double bySea = margin * sea + weightAdd * legs, byRoad = (margin + weightAdd) * road;
                if (byRoad != bySea) { land = byRoad < bySea; km = land ? road : sea; }
            }
            kmW = land ? km : legs;
            return km;
        }
        /// <summary>売り手 a・買い手 b の陸の道の片側の実の km（道の距離÷2）。陸でつながらなければ false。陸の着値の距離＝half×(K[a]＋K[b])。</summary>
        public bool LandHalfKm(int a, int b, int ix, out double half)
        {
            if (St[ix] == 0) Pair(a, b, ix, out _);
            half = LandHalf[ix];
            return (St[ix] & KmStLand) != 0;
        }
        /// <summary>海の道の海の実の km（港から港・陸の脚は入らない）。両端が海へ出られる組だけに呼ぶ。</summary>
        public double SeaKm(int a, int b, int ix)
        {
            if (St[ix] == 0) Pair(a, b, ix, out _);
            return Sea[ix];
        }
        // 外の読み手：表・数えのどちらにも書かない（次の清算の結果と件数を変えない）。Bind した盤面を読む
        public double Read(int a, int b, out bool landOut)
        {
            int ix = b * Tc + a; byte st = St[ix]; double sea, lh;
            if (st == 0) st = PairKmParts(Tr, SeaNodeOf, SeaHalf, SuezOkN, PanOkN, LandNode, LandGraft, a, b, out sea, out lh);
            else { sea = Sea[ix]; lh = LandHalf[ix]; }
            return ComposeKm(st, sea, lh, E[a], E[b], K[a], K[b], out landOut);
        }
    }
    /// <summary>(2229) 市場 m の直前の清算の盤面での距離（PairKmCore と全ビット一致）。読んでよいのは m の清算 1 回が済んでから、次の清算が始まる前まで（清算の番号と市場が違えば例外）。清算がまだ無ければ NaN。</summary>
    internal static double RouteKm(InternationalMarket m, int a, int b, out bool land)
    {
        land = false; var ks = _kmScratch;
        if (ks is null || ks.Tc <= 0 || ks.Owner is null) return double.NaN;
        if (!ks.Owner.TryGetTarget(out var o) || !ReferenceEquals(o, m) || ks.Serial != m.ClearingSerial)
            throw new InvalidOperationException("RouteKm：別の市場か古い清算の値（読んでよいのは自分の直前の清算の後から次の清算の前まで）");
        if ((uint)a >= (uint)ks.Tc || (uint)b >= (uint)ks.Tc) return double.NaN;
        return ks.Read(a, b, out land);
    }
    internal delegate void KmBindProbeFn(TrEntry[] tr, int tc, int[] seaNodeOf, double[] seaHalf, bool[] suezOkN, bool[] panOkN, double[] terrCost, double[] landRatio, int[] landNode, double[] landGraft);
    [System.ThreadStatic] internal static KmBindProbeFn? KmBindProbe;
    [System.ThreadStatic] internal static bool LbOffForTest;
    internal delegate void LbAuditFn(double delLB, double del2, double lp, int buyer, int seller);
    [System.ThreadStatic] internal static LbAuditFn? LbAudit;
    internal static bool LbSkip(double delLB, double lp) => delLB >= lp;
    [System.ThreadStatic] private static KmScratch? _kmScratch;
    internal static KmScratch? DebugKmScratch => _kmScratch;   // 試験の読み口

    private sealed class ClearScratch
    {
        public int[] A1St = []; public Producer[] A1Pr = [];   // (1144) A-1：買い手の州×財の生産者の一覧（CSR・清算ごとに作り直す作業領域）
        public Dictionary<Region, double> PortStart = new();
        public readonly MarketFlow.Ahead Ahead = new(); public MarketFlow.GoodsK[] GoodsKOf = [];
        public Dictionary<string, int> TransitPortOwner = new();
        public List<(int user, int owner, Region r)> TransitUses = [];
        public Good?[] GoodById = [];
        public double[] ExRate = [], Tar = [], Corn = [], ShipShare = [], ShipRecv = [], ImportVal = [], ExportVal = [], PartnerStd = [], PartnerBal = [], PartnerTot = [];
        public bool[] Thaw = [], NatAnyHostile = [], SuezOkN = [], PanOkN = [], Ok = [], EnemyPair = [];
        public double[][] NatHostility = [], ImpTop = [], ExpTop = [], ExpByGood = [], ImpByGood = [];
        public TrEntry[] Tr = new TrEntry[512];
        public int[] SeaNodeOf = [], LandNode = [], NextS = [], CandS = [], PendS = [], RmS = [];
        public byte[] CandR = [], RmSeen = [];   // CandR＝候補の道（RoadSea・RoadLand・RoadLandFromSea）・Rm〜＝海が使えずに外した荷（この行だけ）
        public double[] SeaHalf = [], TerrCost = [], LandRatio = [], LandGraft = [], RmD = [], RmK = [], SeaWant = [], SeaOwnW = [], SeaWantW = [], SeaWantH = [], SeaOut = [], SeaWait = [], SeaHaulNew = [], CutPot = [], CutHaul = [], LandPotNew = [], LandHaulNew = [], Budget = [], PayHouse = [], PortRecv = [], PayTariff = [],
            Rev = [], RevX = [], ExpReg = [], PotNew = [], SeaLeft = [], LpOf = [], Left = [], CandD = [], CandK = [], CandF = [], PendLB = [];
        public List<Pop>?[] PayerOf = [];
        public List<Pop>?[] ShipOwners = [];
        public Pop?[] PortOwner = [];
        public Market[] MktOf = [];
        public double[] RailFrac = [], RailRecv = [], RailTgtN = [], RailEvenN = [], RailPotN = [];
        public Region[] DealtTmp = [];
        public int[] Member = [];
        public uint[] IdleKey = [], IdleGoodKey = [];
        public List<Seller> Sellers = [];
        public List<(int Node, double Price)> Buyers = [];

        public static T[] Fit<T>(ref T[] a, int n) { if (a.Length < n) a = new T[n]; return a; }
        public static T[] FitZero<T>(ref T[] a, int n) { if (a.Length < n) a = new T[n]; else Array.Clear(a, 0, n); return a; }
        // (1575) S07-053 清算の並べ替えの同値の比べ＝州の名の文字の順位（同じ名は同じ順位＝名の比べと同じ符号）。名の並びが前の清算と同じ参照なら作り直さない
        public int[] NameRank = []; public string?[] NameRankOf = []; public int NameRankCount = -1;
        public int[] NameRanks(TrEntry[] tr, int tc)
        {
            bool same = NameRankCount == tc;
            for (int t = 0; same && t < tc; t++) same = ReferenceEquals(NameRankOf[t], tr[t].r.Name);
            if (same) return NameRank;
            var names = Fit(ref NameRankOf, tc); var rank = Fit(ref NameRank, tc);
            var idx = new int[tc];
            for (int t = 0; t < tc; t++) { idx[t] = t; names[t] = tr[t].r.Name; }
            Array.Sort(idx, (x, y) => string.CompareOrdinal(names[x], names[y]));
            for (int k = 0, rk = 0; k < tc; k++)
            {
                if (k > 0 && string.CompareOrdinal(names[idx[k]], names[idx[k - 1]]) != 0) rk = k;
                rank[idx[k]] = rk;
            }
            NameRankCount = tc;
            return rank;
        }
        public static double[][] FitRows(ref double[][] a, int n, int gc)
        {
            if (a.Length < n) { var b = new double[n][]; Array.Copy(a, b, a.Length); a = b; }
            for (int i = 0; i < n; i++) { if (a[i] is null || a[i].Length != gc) a[i] = new double[gc]; else Array.Clear(a[i]); }
            return a;
        }
        public void Release(int tc, int nn, int gc)
        {
            Array.Clear(Tr, 0, tc); Array.Clear(PayerOf, 0, tc); Array.Clear(PortOwner, 0, tc); Array.Clear(MktOf, 0, tc);
            Array.Clear(ShipOwners, 0, nn); Array.Clear(GoodById, 0, gc);
            Array.Clear(NatHostility, 0, nn); Array.Clear(ExpByGood, 0, nn); Array.Clear(ImpByGood, 0, nn);
            Sellers.Clear(); Buyers.Clear(); PortStart.Clear(); TransitPortOwner.Clear(); TransitUses.Clear();
            Array.Clear(DealtTmp);
        }
    }
    [System.ThreadStatic] private static ClearScratch? _clearScratch;
    /// <summary>海が使えない組（売り手 s・買い手 b）を陸の道で見積もり直す：距離＝道の実の km の半分×両端の陸の倍率の和、着値の倍＝同じ式（海の危険と主食の封鎖は海の道の費用＝陸には掛けない）。陸でつながらなければ false。</summary>
    private static bool LandFare(KmScratch ks, int s, int b, int ix, double margin, double weightAdd, double wedge, out double km, out double fac)
    {
        km = fac = 0;
        if (!ks.LandHalfKm(s, b, ix, out double half)) return false;
        km = half * (ks.K[s] + ks.K[b]);
        fac = FareFactor(Surcharge(margin, weightAdd, km, 0.0), wedge, 0.0);
        return true;
    }
    /// <summary>候補 k を消す（末尾を詰める）。戻り値＝新しい候補の数。</summary>
    private static int DropCand(ClearScratch sc, int n, int k)
    {
        n--; sc.CandS[k] = sc.CandS[n]; sc.CandD[k] = sc.CandD[n]; sc.CandK[k] = sc.CandK[n]; sc.CandF[k] = sc.CandF[n]; sc.CandR[k] = sc.CandR[n];
        return n;
    }
    /// <summary>海が使えずに外した荷を控える（売り手の番号・海の着値・その距離）。1 行で売り手 1 つにつき 1 度だけ＝相手を絞った探しで控えた先頭の seen 個は、全部の売り手を見直す時にもう 1 度控えない。戻り値＝新しい数。</summary>
    private static int AddCut(ClearScratch sc, int n, int seen, int s, double landed, double km) { for (int k = 0; k < seen; k++) if (sc.RmS[k] == s) return n; sc.RmS[n] = s; sc.RmD[n] = landed; sc.RmK[n] = km; sc.RmSeen[n] = 0; return n + 1; }

    /// <summary>(1144) A-1：繋がった買い手の州×財の生産者の一覧（CSR・鍵＝t×gc＋財・並びは r.Producers の順）。返り値＝並べた生産者の数（台帳の件数）。</summary>
    private static long A1Index(TrEntry[] tr, int tc, int gc, ClearScratch sc)
    {
        int n = tc * gc;
        if (sc.A1St.Length < n + 1) sc.A1St = new int[n + 1];
        var st = sc.A1St; st[0] = 0;   // (1643) d7：州 t の欄 st[t*gc+1..t*gc+gc] は下の数えが州ごとに 0 へ戻す（全体を消すのと同じ値）
        PrepRegions(tc, t =>   // (1643) 州ごとに数える（各州は自分の欄だけを書く）
        {
            Array.Clear(st, t * gc + 1, gc); if (!tr[t].linked) return;
            foreach (var p in tr[t].r.Producers) if ((uint)p.GoodId < (uint)gc) st[t * gc + p.GoodId + 1]++;
        });
        for (int i = 0; i < n; i++) st[i + 1] += st[i];
        int tot = st[n];   // (1643) 繋がった州の、財の番号が範囲の中の生産者の数（今までの数えと同じ整数）
        if (sc.A1Pr.Length < tot) sc.A1Pr = new Producer[Math.Max(64, tot * 2)];
        var pr = sc.A1Pr;
        PrepRegions(tc, t =>   // (1643) 州ごとに詰める（州 t の位置は累積の st[t*gc+g] から＝州の順と州の中の生産者の順のまま）
        {
            if (!tr[t].linked) return;
            var cur = _a1Cur is { } cb && cb.Length >= gc ? cb : (_a1Cur = new int[gc]); Array.Copy(st, t * gc, cur, 0, gc);
            foreach (var p in tr[t].r.Producers) if ((uint)p.GoodId < (uint)gc) pr[cur[p.GoodId]++] = p;
        });
        return tot;
    }

    /// <summary>(1144) A-1 の P̂(p)＝州×財の生産者の〈供給①を値段 p で読み直した来月の産出〉の和（写し T1OutPrev・T1Base・T1Mc から・目標＝T1Base×採算・Toward・負の切り捨て・床）。
    /// 写しが無い生産者（3 つとも 0＝眠り・倒産・その月に供給①を通らない）は今の産出のまま（退かない）・未発明（T1Base＜0）は 0。<paramref name="cnt"/>＝見た生産者の数（台帳）。</summary>
    internal static double A1PHat(Producer[] pr, int[] st, int key, double pLoc, Coefficients cn, ref long cnt)
    {
        int lo = st[key], hi = st[key + 1];
        cnt += hi - lo;
        double sum = 0;
        for (int k = lo; k < hi; k++)
        {
            var p = pr[k];
            double b = p.T1Base, o0 = p.T1OutPrev, mc = p.T1Mc;
            if (b == 0 && o0 == 0 && mc == 0) { sum += p.MadeOutput; continue; }   // (b1219 board2 L1) 来月に作る量の見込み＝計画×その月の充足
            if (b < 0) continue;
            double target = b * EconomyStep.ProfitFactor(p, pLoc, mc, cn);
            double o = PoliticalQuantities.Toward(o0, target, cn.SupplyAdjustSpeed);
            if (o < 0) o = 0;
            else if (!(target > 0) && o < cn.TargetStockFloor) o = 0;
            sum += o * p.LastInputFill;   // (b1219 board2 L1)
        }
        return sum;
    }

    /// <summary>(1144→1159) A-1 の写しを 0 へ戻す＝この清算で並べた生産者（A1Index の一覧の先頭 n 本）だけ。並べていない生産者の写しは清算が読まない・
    /// 次の月の供給①が全ての生産者の写しを書き直す（眠り・倒産で飛ばす生産者は供給①が 0 へ戻す＝EconomyStep の ① の 2 つの continue）。返り値＝戻した数（台帳）。</summary>
    private static long A1Invalidate(Producer[] pr, long n)
    {
        for (long k = 0; k < n; k++) { var p = pr[k]; p.T1OutPrev = 0; p.T1Base = 0; p.T1Mc = 0; }
        return n;
    }

    private void StepBilateral(IReadOnlyList<Simulation> nations, Coefficients c, int clearingQuarter, bool firstClearingOfQuarter, int clearingOfQuarter)
    {
        int gc = _price.Length, nn = nations.Count;
        if (nn == 0) return;
        var sc = _clearScratch ??= new ClearScratch();
        var portStart = sc.PortStart; portStart.Clear();
        var goodById = ClearScratch.FitZero(ref sc.GoodById, gc);
        foreach (var g in nations[0].World.Region.Goods) goodById[g.Id] = g;

        var exRate = ClearScratch.Fit(ref sc.ExRate, nn); var tar = ClearScratch.Fit(ref sc.Tar, nn); var corn = ClearScratch.Fit(ref sc.Corn, nn);
        for (int i = 0; i < nn; i++)
        {
            var w0 = nations[i].World;
            exRate[i] = w0.FxRate;
            tar[i] = TariffRate(w0, c);
            corn[i] = CornFactor(w0.CornLaws);
        }

        var dip = nations[0].World.Diplomacy;
        Chokepoint? Cp(string id) { if (dip is not null) foreach (var c2 in dip.Chokepoints) if (c2.Id == id) return c2; return null; }
        var suez = Cp(Diplomacy.SuezId); var pan = Cp(Diplomacy.PanamaId);
        bool Blocked(World w, Chokepoint? cp) => cp is { Owner.Nation: not null } && cp.Owner != w.SelfPower && dip is { } d && w.SelfPower is { } sp && d.IsAtWar(sp, cp.Owner!);

        // 敵の組の表（買い手の国×売り手の国・清算ごとに作り直す）。戦争が無いか敵の組が無ければ null＝走査はそのまま
        var enemy = dip is { Wars.Count: > 0 } ? ClearScratch.FitZero(ref sc.EnemyPair, nn * nn) : null;
        if (enemy is not null && !dip!.FillEnemyPairs(nations, enemy)) enemy = null;
        var tr = sc.Tr; int tc = 0;
        var transitPortOwner = sc.TransitPortOwner; transitPortOwner.Clear();
        for (int i2 = 0; i2 < nn; i2++)
            foreach (var r2 in nations[i2].World.Regions)
                if (r2.IsPort) transitPortOwner.TryAdd(r2.Name, i2);
        var transitUses = sc.TransitUses; transitUses.Clear();
        var natHostility = ClearScratch.Fit(ref sc.NatHostility, nn);
        var natAnyHostile = ClearScratch.Fit(ref sc.NatAnyHostile, nn);
        var suezOkN = ClearScratch.Fit(ref sc.SuezOkN, nn); var panOkN = ClearScratch.Fit(ref sc.PanOkN, nn);
        var railTgtN = ClearScratch.Fit(ref sc.RailTgtN, nn);
        var railEvenN = ClearScratch.Fit(ref sc.RailEvenN, nn); var railPotN = ClearScratch.Fit(ref sc.RailPotN, nn); var seaLeft = ClearScratch.Fit(ref sc.SeaLeft, nn + 1); seaLeft[nn] = -1.0;   // seaLeft＝海の残り（帆船の時間）：国ごとに 1 つ＋凍った港の州が指す、いつも −1 の 1 つ（自分で走る船にも閉じている）
        ClearingSerial++; var rowOff = PrepRowOffsets(nations, ref sc.Tr); tr = sc.Tr; tc = rowOff[nn]; var usesN = PrepUseLists(nn); var seaWait = ClearScratch.Fit(ref sc.SeaWait, tc);   // seaWait＝州の港の待ちの割合（清算の頭で 1 度だけ・前の四半期の荷で読む）
        PrepNations(nations, RowsOf); PrepJoinRows(tr, tc, portStart, transitUses, usesN, nn); void RowsOf(int i)   // (1643) a：国 i の州の行は tr[rowOff[i]..] に書く（国ごとの糸）
        {
            int tcA = rowOff[i]; var usesA = usesN[i]; var W = nations[i].World;
            suezOkN[i] = suez is { IsOpen: true } && !Blocked(W, suez);
            panOkN[i] = pan is { IsOpen: true } && !Blocked(W, pan);
            natHostility[i] = dip is { } dH && W.SelfPower is { } spH ? dH.BasinHostility(spH) : new double[Basins.Count];
            bool any = false; foreach (var hv in natHostility[i]) if (hv > 1e-9) { any = true; break; }
            natAnyHostile[i] = any;
            railTgtN[i] = Transport.RailTarget(W); railEvenN[i] = W.Regions.Count > 0 ? 1.0 / W.Regions.Count : 1.0; railPotN[i] = double.NaN;   // (1137) 鉄道の need の産出の和は下の φ で線路のある州が初めて読むときに取る
            seaLeft[i] = Transport.ShipPower(W, c);   // 清算ごとに国の船の力で満たす。国の全ての港が同じ 1 つの残りを使う＝〔例外 比率 台帳番号待ち〕足りない四半期は財の並び（値段÷重さ・同じ値は財の番号の順）の前から使う。両端の国の船で運ぶので、船の余る国の残りは、値段÷重さの大きい外国の荷と、同じ財なら値段の高い外国の買い手も先に使う＝自国の主食と材料は後ろで切られうる
            foreach (var r in W.Regions)
            {
                if (firstClearingOfQuarter) { r.LastPortThroughput = 0; r.LastLandPartnerName = ""; r.LastLandPartnerFlow = 0; }
                // (1643) portStart（Dictionary）は PrepJoinRows が tr の順に入れる（糸に分けない）
                var cc = Climate.CityCoord(r.Name);
                double lat = cc.Lat, lon = cc.Lon, landKm = 0; bool linked = r.IsPort;
                r.LastTransitPortName = "";
                // 海へ出る港＝借りる外国の港（近い順・港の持ち主と交戦中なら次）→ 自国の港。
                // 候補の並びは Region.PortLink の 1 本。
                // 借りる候補が在るのは、港の無い国の州と、自国の港へ陸で届かない州（WireTransitPorts）。
                for (int k = 0; !r.IsPort && k < 3; k++)
                {
                    var (pName, pKm) = r.PortLink(k);
                    if (pName.Length == 0) continue;
                    int oi = i;
                    if (k < 2)
                    {
                        if (!transitPortOwner.TryGetValue(pName, out oi)) continue;
                        if (oi != i && dip is { } dT && W.SelfPower is { } spT && nations[oi].World.SelfPower is { } opT && dT.IsAtWar(spT, opT)) continue;
                    }
                    var pc = Climate.CityCoord(pName);
                    if (pc.Lat == 0 && pc.Lon == 0) continue;
                    lat = pc.Lat; lon = pc.Lon;
                    landKm = pKm; linked = true;
                    if (k < 2) r.LastTransitPortName = pName;
                    if (oi != i) usesA.Add((i, oi, r));
                    break;
                }
                if (lat == 0 && lon == 0) linked = false;
                r.LastPortFrozen = linked && Climate.PortFrozen(lat, lon, clearingQuarter % Calendar.QuartersPerYear);
                // 凍った港は海の道を持たない。助走だけは道を残して容量を 0 にする：暦が冬で止まり季節が来ないので、海で運びたい荷を〈通らなかった量〉として潜在量に立てる（成約は陸だけ）
                bool seaOk = linked && (!r.LastPortFrozen || W.WarmupFrozen);
                if (cc.Lat != 0 || cc.Lon != 0) linked = true;
                // (1643) tr の大きさは PrepRowOffsets が先に整える
                seaWait[tcA] = Transport.WaitShare(r); tr[tcA++] = (i, r, lat, lon, landKm, r.LastPortFrozen ? nn : i, linked, cc.Lat, cc.Lon, seaOk);   // pool＝海の残りの番号（凍った港の州は船を使わない）
            }
        }
        var seaNodeOf = ClearScratch.Fit(ref sc.SeaNodeOf, tc); var seaHalf = ClearScratch.Fit(ref sc.SeaHalf, tc);
        for (int t0 = 0; t0 < tc; t0++)
        {
            int sn = SeaGraph.NearestSeaNode(tr[t0].lat, tr[t0].lon);
            seaNodeOf[t0] = sn;
            seaHalf[t0] = Geo.DistanceKm(tr[t0].lat, tr[t0].lon, SeaGraph.Nodes[sn].Lat, SeaGraph.Nodes[sn].Lon);
        }
        var terrCost = ClearScratch.Fit(ref sc.TerrCost, tc);
        var landRatio = ClearScratch.Fit(ref sc.LandRatio, tc);
        var railFrac = ClearScratch.Fit(ref sc.RailFrac, tc);
        double rcf01 = PoliticalQuantities.Clamp01(c.RailCostFraction);
        for (int t0 = 0; t0 < tc; t0++)
        {
            int nt0 = tr[t0].nation;
            var rr = tr[t0].r; int tiR = (int)rr.Terrain;
            double bh = tiR < c.TerrainHorseCost.Length ? c.TerrainHorseCost[tiR] : 1.0;
            double br = (tiR < c.TerrainRailCost.Length ? c.TerrainRailCost[tiR] : 1.0) * rcf01;
            if (rr.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) { bh = c.TerrainWaterMajorCost; br = bh * rcf01; }
            else if (rr.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0) { bh = c.TerrainWaterMinorCost; br = bh * rcf01; }
            var wR = nations[nt0].World;
            if (double.IsNaN(railPotN[nt0]) && rr.RailTrack > 0) railPotN[nt0] = wR.GdpPerMonth.Value;   // (1137) T＝0 の州は φ＝0 で取り分を読まない＝線路の無い国は和を取らない
            double phi = Transport.RailPhi(rr.RailTrack, railTgtN[nt0] * Transport.RailNeedShare(wR, (railEvenN[nt0], railPotN[nt0]), rr));
            double m1 = (1.0 - phi) * bh + phi * br;
            terrCost[t0] = m1;
            landRatio[t0] = c.LandSeaCostRatio;
            railFrac[t0] = phi > 0 && m1 > 0 ? phi * br / m1 : 0.0;
        }
        var landNode = ClearScratch.Fit(ref sc.LandNode, tc); var landGraft = ClearScratch.FitZero(ref sc.LandGraft, tc);
        // (1915) 旗 LandRouteEnabled は焼き込んだ（陸路の直行の道だけが残る・行数を保つ）
        for (int t0 = 0; t0 < tc; t0++)
        {
            int nd = PathGraph.NearestNode(tr[t0].ownLat, tr[t0].ownLon);
            landNode[t0] = nd;
            landGraft[t0] = nd >= 0 ? Geo.DistanceKm(tr[t0].ownLat, tr[t0].ownLon, PathGraph.Nodes[nd].Lat, PathGraph.Nodes[nd].Lon) : 0;
        }

        var ks = _kmScratch ??= new KmScratch();
        {
            const int KS = 10, KR = 4 + Basins.Count;
            if (ks.SigNext.Length < tc * KS) ks.SigNext = new long[tc * KS];
            if (ks.RSigNext.Length < tc * KR) ks.RSigNext = new long[tc * KR];
            var sg = ks.SigNext; var rg = ks.RSigNext;
            for (int t0 = 0; t0 < tc; t0++)
            {
                var e = tr[t0]; int o = t0 * KS;
                sg[o] = e.seaOk ? 1 : 0; sg[o + 1] = BitConverter.DoubleToInt64Bits(e.lat); sg[o + 2] = BitConverter.DoubleToInt64Bits(e.lon);
                sg[o + 3] = suezOkN[e.nation] ? 1 : 0; sg[o + 4] = panOkN[e.nation] ? 1 : 0; sg[o + 5] = BitConverter.DoubleToInt64Bits(e.landKm);
                sg[o + 6] = BitConverter.DoubleToInt64Bits(terrCost[t0]); sg[o + 7] = BitConverter.DoubleToInt64Bits(landRatio[t0]);
                sg[o + 8] = landNode[t0]; sg[o + 9] = BitConverter.DoubleToInt64Bits(landGraft[t0]);
                int r0 = t0 * KR; var hv0 = natHostility[e.nation];
                rg[r0] = BitConverter.DoubleToInt64Bits(e.lat); rg[r0 + 1] = BitConverter.DoubleToInt64Bits(e.lon);
                rg[r0 + 2] = suezOkN[e.nation] ? 1 : 0; rg[r0 + 3] = panOkN[e.nation] ? 1 : 0;
                for (int b = 0; b < Basins.Count; b++) rg[r0 + 4 + b] = BitConverter.DoubleToInt64Bits(hv0[b]);
            }
            static void Drop(double[] tab, long[] sOld, long[] sNew, int k, int n)
            {
                var chg = PrepRowList(ref _dropChg, n); int nc = 0;   // (1643) b4：変わった行の番号（番号の順）→ 行ごとに自分の行だけを書く
                for (int a = 0; a < n; a++)
                {
                    int o = a * k; bool same = true;
                    for (int q = 0; q < k; q++) if (sOld[o + q] != sNew[o + q]) { same = false; break; }
                    if (!same) chg[nc++] = a;
                }
                DropRows(tab, null, chg, nc, chg, 0, n);   // 升 (a,j) は a か j が変わった時だけ −1（今までの行と列の塗りと同じ値）
            }
            static void DropKm(double[] tab, byte[] st, long[] sOld, long[] sNew, int k, int n)
            {
                var chg = PrepRowList(ref _dropChg, n); int nc = 0; var gch = PrepRowList(ref _dropGeo, n); int ng = 0;   // (1643) b4：変わった行と、geo の変わった行
                for (int a = 0; a < n; a++)
                {
                    int o = a * k; bool geo = sOld[o] == sNew[o] && sOld[o + 1] == sNew[o + 1] && sOld[o + 2] == sNew[o + 2] && sOld[o + 3] == sNew[o + 3] && sOld[o + 4] == sNew[o + 4] && sOld[o + 8] == sNew[o + 8] && sOld[o + 9] == sNew[o + 9];
                    bool cost = sOld[o + 5] == sNew[o + 5] && sOld[o + 6] == sNew[o + 6] && sOld[o + 7] == sNew[o + 7];
                    if (geo && cost) continue;
                    chg[nc++] = a;
                    if (!geo) gch[ng++] = a;
                }
                DropRows(tab, st, chg, nc, gch, ng, n);
                // 升 (a,j) は a か j が変わった時だけ −1、geo が変わった時だけ st を 0（今までの行と列の塗りと同じ値）
                // (1643) 行の数を今までと同じに保つ（:799 より後の呼び手の行を動かさない）
            }
            if (ks.Tc != tc)
            {
                ks.Alloc(tc, c.RiskLambda);
            }
            else
            {
                // (1915) 旗 LandRouteEnabled は焼き込んだ（陸路の直行の道だけが残る・行数を保つ）
                DropKm(ks.Km, ks.St, ks.Sig, sg, KS, tc);
                if (BitConverter.DoubleToInt64Bits(ks.RiskLambda) != BitConverter.DoubleToInt64Bits(c.RiskLambda)) { ks.RiskLambda = c.RiskLambda; System.Array.Fill(ks.Risk, -1.0); }
                else Drop(ks.Risk, ks.RSig, rg, KR, tc);
            }
            (ks.Sig, ks.SigNext) = (sg, ks.Sig);
            (ks.RSig, ks.RSigNext) = (rg, ks.RSig);
        }
        var kmTab = ks.Km;
        ks.Bind(this, ClearingSerial, tr, tc, seaNodeOf, seaHalf, suezOkN, panOkN, landNode, landGraft, terrCost, landRatio);
        KmBindProbe?.Invoke(tr, tc, seaNodeOf, seaHalf, suezOkN, panOkN, terrCost, landRatio, landNode, landGraft);   // 試験が清算の入力を控える口（普段は null）
        var kE = ks.E; var kK = ks.K;
        ks.NRaw = 0; ks.NComp = 0;
        var kmLand = ks.Land;
        double KmOf(int a, int b)
        {
            int ix = b * tc + a;
            double v = kmTab[ix];
            if (v >= 0) return v;
            v = PairKm(a, b, ix, out bool pairLand);
            kmTab[ix] = v;
            kmLand[ix] = pairLand;
            return v;
        }
        int nnLb = nn;
        var lbTab = ks.LbKm; var natOff = ks.NatOff; var natSt = ks.NatSt;
        {
            if (lbTab.Length < tc * nnLb) lbTab = ks.LbKm = new double[tc * nnLb];
            System.Array.Fill(lbTab, -1.0, 0, tc * nnLb);
            if (natOff.Length < nnLb + 1) natOff = ks.NatOff = new int[nnLb + 1];
            if (ks.NatCur.Length < nnLb) ks.NatCur = new int[nnLb];
            if (natSt.Length < tc) natSt = ks.NatSt = new int[tc];
            System.Array.Clear(natOff, 0, nnLb + 1);
            for (int s0 = 0; s0 < tc; s0++) natOff[tr[s0].nation + 1]++;
            for (int n0 = 0; n0 < nnLb; n0++) { natOff[n0 + 1] += natOff[n0]; ks.NatCur[n0] = natOff[n0]; }
            for (int s0 = 0; s0 < tc; s0++) natSt[ks.NatCur[tr[s0].nation]++] = s0;
        }
        double LbKmOf(int t, int nat)
        {
            int li = t * nnLb + nat; double v = lbTab[li];
            if (v >= 0) return v;
            double mn = double.PositiveInfinity;
            for (int q = natOff[nat]; q < natOff[nat + 1]; q++)
            {
                int s = natSt[q]; int ix = t * tc + s; double k = kmTab[ix];
                if (!(k >= 0)) { k = PairKm(s, t, ix, out bool pairLand); kmTab[ix] = k; kmLand[ix] = pairLand; }
                mn = Math.Min(mn, k);
            }
            lbTab[li] = mn;
            return mn;
        }
        var landMat = PathGraph.LandMatrix(); int landNodes = PathGraph.Nodes.Length;
        bool LandLinked(int a, int b) => landNode[a] >= 0 && landNode[b] >= 0 && !double.IsPositiveInfinity(landMat[landNode[a] * landNodes + landNode[b]]);
        double PairKm(int a, int b, int ix, out bool landOut) => ks.Pair(a, b, ix, out landOut);
        Instruments.TrRoute RouteParts(int a, int b, bool sea, double eqBook)
        {
            var rt = new Instruments.TrRoute { Sea = sea, EqBook = eqBook, TerrSeller = terrCost[a], TerrBuyer = terrCost[b], RatioSeller = landRatio[a], RatioBuyer = landRatio[b] };
            if (sea)
            {
                rt.RealSeaKm = SeaGraph.SeaDistanceKmFromNodes(seaNodeOf[a], seaNodeOf[b], seaHalf[a] + seaHalf[b], tr[a].lat, tr[a].lon, tr[b].lat, tr[b].lon, suezOkN[tr[a].nation] && suezOkN[tr[b].nation], panOkN[tr[a].nation] && panOkN[tr[b].nation]);
                rt.EqSea = rt.RealSeaKm;
                rt.RealLandKm = tr[a].landKm + tr[b].landKm; rt.RealLandSellerKm = tr[a].landKm; rt.RealLandBuyerKm = tr[b].landKm;
                rt.EqLand = tr[a].landKm * terrCost[a] * landRatio[a] + tr[b].landKm * terrCost[b] * landRatio[b]; rt.EqLandSeller = tr[a].landKm * terrCost[a] * landRatio[a]; rt.EqLandBuyer = tr[b].landKm * terrCost[b] * landRatio[b];
            }
            else
            {
                double raw = PathGraph.LandMatrix()[landNode[a] * PathGraph.Nodes.Length + landNode[b]];
                rt.RealLandKm = raw + landGraft[a] + landGraft[b]; rt.RealLandSellerKm = rt.RealLandKm * 0.5; rt.RealLandBuyerKm = rt.RealLandKm * 0.5;
                rt.EqLand = rt.RealLandKm * 0.5 * (terrCost[a] * landRatio[a] + terrCost[b] * landRatio[b]); rt.EqLandSeller = rt.RealLandKm * 0.5 * (terrCost[a] * landRatio[a]); rt.EqLandBuyer = rt.RealLandKm * 0.5 * (terrCost[b] * landRatio[b]);
            }
            return rt;
        }
        var riskTab = ks.Risk;
        double PairRisk(int seller, int buyer)
        {
            int bi = tr[buyer].nation;
            if (!natAnyHostile[bi]) return 0;
            double cached = riskTab[buyer * tc + seller];
            if (cached >= 0) return cached;
            var kmB = SeaGraph.RouteBasinKm(seaNodeOf[seller], seaNodeOf[buyer], suezOkN[bi], panOkN[bi]);
            double integral = 0;
            for (int b = 0; b < Basins.Count; b++) integral += natHostility[bi][b] * kmB[b];
            double risk = 1.0 - DetMath.Exp(-c.RiskLambda * integral / Diplomacy.DistanceNormKm);
            riskTab[buyer * tc + seller] = risk;
            return risk;
        }

        var impTop = ClearScratch.FitRows(ref sc.ImpTop, nn, gc); var expTop = ClearScratch.FitRows(ref sc.ExpTop, nn, gc);
        for (int i = 0; i < nn; i++)
        {
            var w0 = nations[i].World;
            if (w0.ImportFromByGood is null || w0.ImportFromByGood.Length != gc) { w0.ImportFromByGood = new string[gc]; w0.ExportToByGood = new string[gc]; }
            else { Array.Fill(w0.ImportFromByGood, null!); Array.Fill(w0.ExportToByGood!, null!); }
        }

        var expByGood = ClearScratch.Fit(ref sc.ExpByGood, nn); var impByGood = ClearScratch.Fit(ref sc.ImpByGood, nn);
        for (int i = 0; i < nn; i++)
        {
            var w0 = nations[i].World;
            if (w0.ExportsByGood is not { } eg0 || eg0.Length != gc) { w0.ExportsByGood = new double[gc]; w0.ImportsByGood = new double[gc]; }
            else { Array.Clear(eg0); Array.Clear(w0.ImportsByGood!); }
            expByGood[i] = w0.ExportsByGood!; impByGood[i] = w0.ImportsByGood!;
        }
        Instruments.NgHead(this, nations, gc, tar, exRate);
        var ts = Instruments.TsBegin(this, nations, gc, firstClearingOfQuarter, Cost[CostLedger.ClearingRows], tar, exRate);
        Instruments.RpSnapshot(firstClearingOfQuarter, nations, tr, tc, seaNodeOf, seaHalf, suezOkN, panOkN, terrCost, landRatio, landNode, landGraft);

        var importVal = ClearScratch.FitZero(ref sc.ImportVal, nn); var exportVal = ClearScratch.FitZero(ref sc.ExportVal, nn);
        var partnerStd = ClearScratch.Fit(ref sc.PartnerStd, nn); var partnerBal = ClearScratch.FitZero(ref sc.PartnerBal, nn); var partnerTot = ClearScratch.FitZero(ref sc.PartnerTot, nn);
        for (int i = 0; i < nn; i++) partnerStd[i] = nations[i].World.MonetaryLaw switch { MonetaryStandardLaw.Gold => 1.0, MonetaryStandardLaw.Silver => -1.0, _ => 0.0 };
        double freightPool = 0;
        var railRecv = ClearScratch.FitZero(ref sc.RailRecv, tc);
        var shipShare = ClearScratch.FitZero(ref sc.ShipShare, nn); var shipRecv = ClearScratch.FitZero(ref sc.ShipRecv, nn);   // shipRecv＝国の船が運んだ海の荷の運賃（金・線路の分を除く。陸の荷と、海を自分で走る船の運賃は、運んだ船の時間が無い＝freightPool）
        var shipOwners = ClearScratch.FitZero(ref sc.ShipOwners, nn);
        double freightRate = 0;
        if (c.FreightRatePer10Mm > 1e-12)
        {
            double shipSum = 0; int eligible = 0;
            var ok = ClearScratch.FitZero(ref sc.Ok, nn);
            for (int i2 = 0; i2 < nn; i2++)
            {
                var so = new List<Pop>();
                foreach (var r2 in nations[i2].World.Regions)
                    if (r2.MerchantPop is { } merchSo) so.Add(merchSo);
                if (so.Count == 0) foreach (var r2 in nations[i2].World.Regions) so.AddRange(r2.Pops);
                double sz = 0; foreach (var p2 in so) sz += p2.Size;
                if (!(sz > 1e-9)) continue;   // 受け手の居ない国（shipOwners は null のまま）。商人の層が在って人数の和が 0 の国も入る
                shipOwners[i2] = so;
                ok[i2] = true; eligible++;
                shipShare[i2] = Math.Max(0, Transport.ShipPower(nations[i2].World, c)); shipSum += shipShare[i2];   // 陸の荷と自分で走る船の運賃（と、運んだ国に受け手の居ない海の荷の運賃）の袋を配る比
            }
            if (shipSum > 1e-9) for (int i2 = 0; i2 < nn; i2++) shipShare[i2] /= shipSum;
            else for (int i2 = 0; i2 < nn; i2++) shipShare[i2] = ok[i2] ? 1.0 / eligible : 0.0;
            if (eligible > 0) freightRate = c.FreightRatePer10Mm;
        }

        double WeightMarginAdd(int g)
        {
            if (c.TransportWeightMarginScale <= 0) return 0.0;
            double rp = goodById[g] is { } gd0 ? gd0.RefPrice : 0.0;
            return rp > 1e-9 ? c.TransportWeightMarginScale * Catalog.TransportWeight(g) / rp : 0.0;
        }

        var ahead = sc.Ahead; ahead.Steps = 0; ahead.Solves = 0;   // 買い手の先読み（行ごとに Begin で始める）
        var goodsK = ClearScratch.Fit(ref sc.GoodsKOf, nn); for (int i2 = 0; i2 < nn; i2++) goodsK[i2] = new MarketFlow.GoodsK(nations[i2].World.Coef);
        int[] nextS = sc.NextS;
        int[] candS = sc.CandS; double[] candD = sc.CandD; double[] candK = sc.CandK; double[] candF = sc.CandF; byte[] candR = sc.CandR;
        int[] rmS = sc.RmS; double[] rmD = sc.RmD; double[] rmK = sc.RmK; byte[] rmSeen = sc.RmSeen;
        int[] pendS = sc.PendS; double[] pendLB = sc.PendLB;
        var payerOf = ClearScratch.FitZero(ref sc.PayerOf, tc);
        var budget = ClearScratch.FitZero(ref sc.Budget, tc);
        PrepNations(nations, BudgetOf); void BudgetOf(int i) { double? titheOf = null; for (int t2 = rowOff[i]; t2 < rowOff[i + 1]; t2++)   // (1643) c：国ごとに 1 本の糸（国の中は州の順＝Bank.Lend の和の順のまま）
        {
            var r2 = tr[t2].r; bool ins2 = Instruments.On; var merchPay = r2.MerchantPop; double merchBack = 0, merchRoom = 0; Fiscal.BillKeep keep = default;   // merchBack＝商人がこの清算の頭で返した額（計器だけが読む）・merchRoom＝返す前の貯蓄で払えた借り・keep＝手元へ残す翌月の食の代金と次の税（借りの在る州だけ 1 回）。(2237) 返した荷の代金はその月の稼ぎから引く（借りの出どころは荷の代金だけ＝誰が返しても仕入れ値・売り上げと同じ月）
            var w2 = nations[tr[t2].nation].World; double merchSav = merchPay?.Savings.Value ?? 0;
            for (int k2 = 0; k2 < r2.Pops.Count; k2++)
            {
                var p2 = r2.Pops[k2]; if (!(p2.Debt.Value > 0)) continue;
                if (!keep.Known) keep = Fiscal.BillKeep.Of(w2, r2, titheOf ??= Fiscal.TitheNow(w2, w2.Coef).Rate);
                if (ReferenceEquals(p2, merchPay)) merchRoom = p2.BillDue;
                double back = keep.Back(w2, r2, k2); if (back > 0) { double debt0 = p2.Debt.Value; Bank.Lend(w2, p2, -back); back = debt0 - p2.Debt.Value; p2.EarnedPerMonth -= new MoneyPerMonth(back); if (ReferenceEquals(p2, merchPay)) merchBack = back; if (ins2) Instruments.CearnBillSettle(r2, p2, back); }
            }
            // (2237) 手形の枠：前の手形を返し切った商人は積荷を担保に上限なし・返し残せば、食と次の税の分を残さなければ返せた額（返す前の min(借り, 貯蓄)）まで＝商いは止まらず、借りは 1 か月に食の代金と税の分まで増えうる。商人の居ない州は、人の居る層が自分の〈貯蓄−借り〉まで引き受ける
            var who = payerOf[t2] = EmptyPopEstate.CargoPayers(r2);
            if (merchPay is not null && EmptyPopEstate.Lives(merchPay)) budget[t2] = merchPay.Debt.Value > 0 ? merchRoom : double.PositiveInfinity;
            else foreach (var p2 in who) budget[t2] += p2.CargoRoom;
            if (ins2) { Instruments.CearnImportHead(r2, budget[t2]); if (merchPay is not null) Instruments.MbillRepay(w2, r2, merchPay, merchSav, merchBack, budget[t2]); }
        } }
        var payHouse = ClearScratch.FitZero(ref sc.PayHouse, tc);
        var portOwner = ClearScratch.FitZero(ref sc.PortOwner, tc);
        var portRecv = ClearScratch.FitZero(ref sc.PortRecv, tc);
        for (int t2 = 0; t2 < tc; t2++)
        {
            var r2 = tr[t2].r;
            if (c.PortFeeRate > 0 && r2.IsPort && r2.InvestorPopIndex >= 0 && r2.InvestorPopIndex < r2.Pops.Count && r2.Pops[r2.InvestorPopIndex].Size > 1e-9) portOwner[t2] = r2.Pops[r2.InvestorPopIndex];
        }
        var payTariff = ClearScratch.FitZero(ref sc.PayTariff, tc);
        var rev = ClearScratch.FitZero(ref sc.Rev, tc); var revX = ClearScratch.FitZero(ref sc.RevX, tc);
        var expReg = ClearScratch.FitZero(ref sc.ExpReg, tc);
        double fxIntended = 0;
        var potNew = ClearScratch.FitZero(ref sc.PotNew, tc); var seaHaulNew = ClearScratch.FitZero(ref sc.SeaHaulNew, tc);   // 海の潜在量と海の運び（荷×海の km の半分）
        var landPotNew = ClearScratch.FitZero(ref sc.LandPotNew, tc); var landHaulNew = ClearScratch.FitZero(ref sc.LandHaulNew, tc);   // 陸の潜在量と陸の運び（荷×実の km）
        var cutPot = ClearScratch.FitZero(ref sc.CutPot, tc); var cutHaul = ClearScratch.FitZero(ref sc.CutHaul, tc);   // 両端のどちらの国の船も尽きて海で通らなかった荷の分（potNew と seaHaulNew の内）。律速率だけが読む
        var ls = Instruments.SeaLandBegin(this, nations, tr, tc, firstClearingOfQuarter);
        bool thin = !firstClearingOfQuarter;
        int scopeK = (int)Math.Min(Math.Max(c.ClearingPartnerScope, 1), Math.Max(tc, 1));
        int[] member = ClearScratch.FitZero(ref sc.Member, tc);
        int rowStamp = 0;
        Region[] dealtTmp = ClearScratch.Fit(ref sc.DealtTmp, scopeK);
        if (!thin)
            PrepNations(nations, i => {   // (1643) d3：国ごと（市場ごとに定数を書くだけ）
                foreach (var rC in nations[i].World.Regions)
                    foreach (var mC in rC.Markets) { mC.ClearFailLp = 0; mC.ClearPartners = null; } });

        var sellers = sc.Sellers;
        var buyers = sc.Buyers;
        var nameRank = sc.NameRanks(tr, tc);   // (1575) S07-053 並べ替えの同値の比べ（州の名の文字の順位）
        var mktOf = ClearScratch.Fit(ref sc.MktOf, tc); var lpOf = ClearScratch.Fit(ref sc.LpOf, tc);

        int idleN = c.ClearingIdleSearchQuarters >= 2 && !nations[0].World.WarmupFrozen ? (int)Math.Min(c.ClearingIdleSearchQuarters, 1e6) : 0;
        uint idleQ = 0; uint[] idleKey = sc.IdleKey, idleGoodKey = sc.IdleGoodKey; bool[] thaw = ClearScratch.Fit(ref sc.Thaw, tc);   // thaw＝使う港が前の四半期の季節で凍っていて、今の四半期は海が開いている州（凍りの式から導く）
        if (idleN > 0)
        {
            idleQ = (uint)clearingQuarter;
            idleKey = ClearScratch.Fit(ref sc.IdleKey, tc);
            for (int t0 = 0; t0 < tc; t0++) { idleKey[t0] = IdleNameKey(tr[t0].r.Name); thaw[t0] = tr[t0].seaOk && Climate.PortFrozen(tr[t0].lat, tr[t0].lon, (clearingQuarter + Calendar.QuartersPerYear - 1) % Calendar.QuartersPerYear); }
            idleGoodKey = ClearScratch.Fit(ref sc.IdleGoodKey, gc);
            FillIdleGoodKeys(goodById, gc, idleGoodKey);
        }

        var gOrder = new int[gc];
        for (int gi0 = 0; gi0 < gc; gi0++) gOrder[gi0] = gi0;
        {
            var dens = new double[gc];
            for (int gi0 = 0; gi0 < gc; gi0++) dens[gi0] = goodById[gi0] is { } gdd ? gdd.RefPrice / Math.Max(1e-9, Catalog.TransportWeight(gi0)) : 0.0;
            Array.Sort(gOrder, (a, b) => dens[b] != dens[a] ? dens[b].CompareTo(dens[a]) : a.CompareTo(b));
        }
        long nA1 = 0, a1Tot = A1Index(tr, tc, gc, sc);   // (1144) T1 A-1
        nA1 += a1Tot;
        var a1St = sc.A1St; var a1Pr = sc.A1Pr;
        for (int gIdx = 0; gIdx < gc; gIdx++)
        {
            int g = gOrder[gIdx];
            var gd = goodById[g];
            bool stapleG = gd is not null && (gd.Tier == GoodTier.Staple || gd.GrainChain);
            _volume[g] = 0;
            if (gd is null || gd.NonTradeable) continue;

            double sum = 0, qty = 0; bool anyPrice = false;
            for (int t = 0; t < tc; t++)
            {
                if (!tr[t].linked) continue;
                var mk0 = tr[t].r.Markets[g];
                double lp0 = mk0.Price * exRate[tr[t].nation];
                mktOf[t] = mk0; lpOf[t] = lp0;
                if (lp0 > 1e-9) { double w0 = mk0.LastDemand + mk0.LastProduced; sum += lp0 * w0; qty += w0; anyPrice = true; }
            }
            if (!anyPrice) continue;   // つながる州に正の値段が 1 つも無い財は清算しない（量は問わない）
            // (2355) c370pw 世界の値段の平均＝金建ての州の値段を、その州の需要＋産出で重くする（台帳 A133＝参照の値段の 0.1〜10 倍の切りは消した）。
            // どの州も需要と産出が 0 の財は前の値のまま（割り算の守りはこの 1 つだけ）
            if (qty > 0) _price[g] = sum / qty;

            double weightAdd = WeightMarginAdd(g);
            double Wg = Catalog.TransportWeight(g), Ws = Catalog.SeaWeight(g); bool selfHaul = !(Ws > 0);   // Ws＝海で運び手の船の力を使う重さ・selfHaul＝海を自分で走る船（財の並びは Wg のまま）

            sellers.Clear();
            for (int t = 0; t < tc; t++)
            {
                if (!tr[t].linked) continue;
                var m = mktOf[t];
                double lp = lpOf[t];
                if (lp <= 1e-9 || m.Stock <= 1e-9) continue;
                double availS = m.Stock - m.TargetStock;
                if (!(availS > 1e-12)) continue;
                sellers.Add(new Seller(t, lp, availS));
            }
            if (sellers.Count == 0) { ts?.NoSellers(g); continue; }
            sellers.Sort((a, b) => a.Price != b.Price ? a.Price.CompareTo(b.Price) : nameRank[a.Node].CompareTo(nameRank[b.Node]));   // (1575) S07-053 同値は州の名の文字の順位で比べる（名の比べと同じ符号＝順は旧のまま）
            if (ts is not null) { ts.GoodBegin(sellers.Count); for (int s0 = 0; s0 < sellers.Count; s0++) ts.AddSeller(sellers[s0].Node, sellers[s0].Price); ts.SellerSide(tr, tc, lpOf, mktOf, g); }

            // 売り手ごとの〈海で望まれて通らなかった量〉（SeaWant＝全部・締めの比だけが読む）・その内の売り手の側に立つ分（SeaOwnW と、×海の km の SeaWantH・休眠の倍を掛けた SeaWantW は計器だけが読む。相手の港だけが凍った荷は入らない）・〈海で出た量〉。どの清算でも数える。財の終わりに出せた量で締めて潜在量へ書く
            double[] seaWant = ClearScratch.FitZero(ref sc.SeaWant, sellers.Count), seaOwnW = ClearScratch.FitZero(ref sc.SeaOwnW, sellers.Count), seaWantW = ClearScratch.FitZero(ref sc.SeaWantW, sellers.Count), seaWantH = ClearScratch.FitZero(ref sc.SeaWantH, sellers.Count), seaOut = ClearScratch.FitZero(ref sc.SeaOut, sellers.Count);
            var left = ClearScratch.Fit(ref sc.Left, sellers.Count);
            for (int s = 0; s < sellers.Count; s++) left[s] = sellers[s].Stock;
            int headS = 0;
            if (nextS.Length < sellers.Count) nextS = sc.NextS = new int[Math.Max(64, sellers.Count * 2)];
            for (int s = 0; s < sellers.Count; s++) nextS[s] = s + 1;
            int gStamp = 0;
            { gStamp = ++_scopeStamp; for (int s = 0; s < sellers.Count; s++) { var sr0 = tr[sellers[s].Node].r; sr0.ClearSellerPos = s; sr0.ClearSellerStamp = gStamp; } }

            buyers.Clear();
            for (int t = 0; t < tc; t++)
            {
                if (!tr[t].linked) continue;
                double lpB = lpOf[t];
                if (lpB > 1e-9) buyers.Add((t, lpB));
            }
            if (buyers.Count == 0) continue;
            buyers.Sort((x, y) => x.Price != y.Price ? y.Price.CompareTo(x.Price) : nameRank[x.Node].CompareTo(nameRank[y.Node]));   // (1575) S07-053 同上
            var costC = Cost; costC[CostLedger.ClearingRows] += buyers.Count;
            long nEvalLB = 0;
            bool lbAuditOn = LbAudit is not null;
            bool lbOn = c.TransportMargin >= 0 && weightAdd >= 0 && c.BlockadeStapleBias >= 0 && c.RiskLambda >= 0 && !LbOffForTest;
            long nFill = 0;
            foreach (var (t, lp) in buyers)
            {
                if (ts is not null) ts.Row(tr[t].nation, g, tr[t].r, mktOf[t]);
                var m = mktOf[t];
                if (thin && !(m.PrevImport > 0) && !(m.LastShortage > 0)) continue;
                if (thin && !(m.PrevImport > 0) && m.ClearFailLp > 0 && !(lp > m.ClearFailLp)) continue;
                double potW = 1.0; ls?.Row(0);
                if (idleN > 0 && !thin && !(m.PrevImport > 0) && (!(m.LastShortage > 0) || !stapleG))
                {
                    uint hh = idleKey[t] ^ (idleGoodKey[g] * 0x9E3779B1u); hh ^= hh >> 15; hh *= 0x2C1B3C6Du; hh ^= hh >> 12;   // (1845) 順番の札の財の項は財の名の鍵（FillIdleGoodKeys）＝財の番号に依らない
                    bool inTurn = (hh + idleQ) % (uint)idleN == 0;
                    bool wakeThr = !(tr[t].r.LastTradeThrottle >= 1.0) || thaw[t];   // 前の四半期に海の容量で詰まった州か、港の氷が解けた州（凍った四半期の律速率は 1）は、番でない行も探す
                    if (!inTurn && !wakeThr) { if (MultiNationSim.TimeOn) CntIdleSkips++; if (ts is not null) ts.Outcome(Instruments.TsOutIdle); m.ClearFailLp = lp; continue; }
                    ls?.Row(inTurn ? 1 : 2); if (inTurn && !wakeThr) potW = idleN;   // 休眠の倍＝陸の潜在量だけ。海の荷は 1 倍（番でない行の荷は、その四半期には動かない）
                }
                bool restrict = false; int dealtN = 0;
                if (thin && m.ClearPartners is { } pmem)
                {
                    restrict = true; rowStamp++;
                    foreach (var pr in pmem) if (pr.ClearSellerStamp == gStamp) member[pr.ClearSellerPos] = rowStamp;
                }
                bool scopeFell = false, tbOn = false;
                if (Instruments.On) tbOn = true;
                m.ClearFailLp = 0;
                int ni = tr[t].nation;
                double protect = Math.Max(0, tar[ni]);
                double cornPen = gd.Tier == GoodTier.Staple || gd.GrainChain ? corn[ni] * c.CornLawImportPenalty : 0;
                double duty = protect + cornPen;
                double wedge = duty;   // (1823) c245tb 売買方針〈高く買う〉の楔（−0.25）を消した（台帳 A076）＝越境の楔は関税と穀物法だけ・同じ国の売り手の楔は 0

                if (tbOn) { double tbBm = 1 + c.TransportMargin, tbLb = tbBm + Math.Min(wedge, 0.0); Instruments.TbRow(this, nations[ni].World, tr[t].r, g, m, c, lp, RefGold(gd, tr[t].r, exRate[ni]), headS < sellers.Count ? sellers[headS].Price : double.NaN, Math.Min(1.0, tbLb), exRate[ni]); }   // T0b：行の門の 6 区分（読むだけ）
                bool rowSkip; double a1Ph0 = double.NaN;
                {   // (1144) A-1 の行の門＝真の上界 TS＋D×(rpT÷u_min)^ε−min(P, P̂(u_min))−S が 0 以下なら飛ばす（u_min≦どの成約の u′＝飛ばした行は成約できない）。P̂ は B-b の上界が 0 以下の行だけ評価する（Q≦P＝B-b が正なら A-1 も正）。
                    double a1Bm = 1 + c.TransportMargin, a1Lb = a1Bm + Math.Min(wedge, 0.0);
                    double a1LbMin = Math.Min(1.0, a1Lb);
                    double rpT0 = RefGold(gd, tr[t].r, exRate[ni]), uMin = lp;
                    if (headS < sellers.Count) { double hm = sellers[headS].Price * a1LbMin; if (hm < uMin) uMin = hm; }
                    double ub;
                    if (!(rpT0 > 1e-9) || !(uMin > 1e-9) || double.IsInfinity(uMin)) ub = m.TargetStock + m.LastDemand - m.LastProduced - m.Stock;   // 上界を作れない行は旧の門
                    else
                    {
                        double root0 = DetMath.Pow(rpT0 / uMin, c.PriceElasticity);
                        ub = m.TargetStock + m.LastDemand * root0 - m.LastProduced - m.Stock;
                        if (!(ub > 0))
                        {
                            a1Ph0 = A1PHat(a1Pr, a1St, t * gc + g, uMin / exRate[ni], nations[ni].World.Coef, ref nA1);
                            double q0 = Math.Min(m.LastProduced, a1Ph0); if (!(q0 >= 0)) q0 = m.LastProduced;
                            ub = m.TargetStock + m.LastDemand * root0 - q0 - m.Stock;
                        }
                    }
                    rowSkip = !(ub > 0);
                }
                if (tbOn) { double t1Bm = 1 + c.TransportMargin, t1Lb = t1Bm + Math.Min(wedge, 0.0); Instruments.T1Row(this, nations[ni].World, tr[t].r, g, m, lp, RefGold(gd, tr[t].r, exRate[ni]), headS < sellers.Count ? sellers[headS].Price : double.NaN, Math.Min(1.0, t1Lb), exRate[ni], true, rowSkip, a1Ph0); }   // (1144) t1buy_s：W2(a) の母集合と門の照合（読むだけ）
                if (rowSkip) { if (ts is not null) { ts.Outcome(Instruments.TsOutNoNeed); ts.SkipNeed(m, gd.RefPrice, tr[t].r.PriceLevel, exRate[ni], headS, c.PriceElasticity); } continue; }
                if (!(RefGold(gd, tr[t].r, exRate[ni]) > 1e-9)) { if (ts is not null) ts.Outcome(Instruments.TsOutNoNeed); continue; }
                if (!(m.LastDemand > 0) && !(m.LastProduced + m.LastImport < 0)) { if (ts is not null) ts.Outcome(Instruments.TsOutNoNeed); continue; }
                if (!(budget[t] > 0)) { if (ts is not null) ts.Outcome(Instruments.TsOutBudget0); continue; }
                if (candS.Length < sellers.Count) { int cn0 = Math.Max(64, sellers.Count * 2); candR = sc.CandR = new byte[cn0]; rmS = sc.RmS = new int[cn0]; rmD = sc.RmD = new double[cn0]; rmK = sc.RmK = new double[cn0]; rmSeen = sc.RmSeen = new byte[cn0]; candS = sc.CandS = new int[cn0]; candD = sc.CandD = new double[cn0]; candK = sc.CandK = new double[cn0]; candF = sc.CandF = new double[cn0]; pendS = sc.PendS = new int[cn0]; pendLB = sc.PendLB = new double[cn0]; }
                int rowBase = t * tc; bool hostileRow = natAnyHostile[ni];
                double tMargin = c.TransportMargin, blockStaple = c.BlockadeStapleBias; bool stapleTier = gd.Tier == GoodTier.Staple;
                int poolT = tr[t].pool; bool seaCut = false;   // seaCut＝海が使えず陸でもつながらない売り手を捨てた（計器の出口の理由だけが読む）
                int rmN = 0, rmScope = 0; bool cutFull = false; double cutQ = 0, cutPay = 0, cutOwn = 0, cutKm = 0, landQ = 0, landPay = 0, backQ = 0, backPay = 0, wantStock = double.NaN;   // 外した荷の数・相手を絞った探しで控えた数・通らなかった量をもう立てられないか・この行で通らなかった量とその払いと、その内の買い手の側に立つ量（売り手の港だけが凍った荷は入らない）と（その量×海の km）・立てた後に陸で買った量と払い・（back〜＝その内の、海から陸へ替わって着いた量とその払い）・海が使えたら買いたかった所の在庫（行で 1 度）
                bool insOnC = Instruments.On;
                double baseMul = 1 + c.TransportMargin;
                double lbMul = baseMul + Math.Min(wedge, 0.0);
                int candN = 0, resS = headS, resPrev = -1, pendN = 0;
                bool lazyOn = lbOn && !lbAuditOn && ts is null && !LazyFillOff;   // 下界が最良を超える売り手の充填を、選び直しで要るまで後回しにする
                int bestA = -1, bestPos = -1; double bestDelA = double.MaxValue, secondDelA = double.MaxValue, bestKmA = 0;
                bool keepBest = false;
                bool dealConstStale = true;
                double unitA = 0, rpT = 0, rpS = 0, frA = 0, sA = 0, dutyA = 0, portT = 0, portS = 0, costA = 0, seaKmA = 0, useT = 0, useS = 0;   // useT と useS＝この成約の荷 1 単位が、買い手の国と売り手の国の海の残りから引く帆船の時間（陸の荷は 0）
                int snA = 0, siA = 0, poolS = 0; Market msA = null!; bool crossA = false, seaA = false; int ixA = 0;
                bool dealtRow = false; long nFill0 = nFill;   // (2254) nFill0＝行の始めの組の数（priceelas_s）
                double a1Q = m.LastProduced, a1Root = 1.0;   // (1144) A-1 の〈来月の国内の見込み〉と需要の倍率（決まり直しごとに u′ で読み直す）
                bool aheadOn = false; double aheadStock = 0, aheadPay = double.NaN, aheadNeed = double.NaN;   // 先読みの止まる在庫 S* と、それを覚える鍵（払い・必要の側の在庫）
                int guard = 0; var tsWhy = Instruments.TsExit.None; bool yRemoved = false;
                if (ts is not null) ts.Scan(tr, t, lp, left, seaLeft, baseMul, wedge, duty, cornPen, enemy);
                while (true)
                {
                    if (++guard > RolloverGuardMax) { tsWhy = Instruments.TsExit.Guard; break; }
                    if (!keepBest)
                    {
                        dealConstStale = true;
                        bestA = -1; bestPos = -1; bestDelA = double.MaxValue; secondDelA = double.MaxValue;
                        for (int k = 0; k < candN; k++)
                        {
                            double dk = candD![k]; int sk = candS[k];
                            if (dk < bestDelA || (dk == bestDelA && sk < bestA)) { secondDelA = bestDelA; bestDelA = dk; bestA = sk; bestPos = k; }
                            else if (dk < secondDelA) secondDelA = dk;
                        }
                        int s2 = resS, prevS = resPrev;
                        var sellSpan = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(sellers);
                        var trL = tr; var kmTabL = kmTab; var kmLandL = kmLand; var riskTabL = riskTab;
                        if (pendN > 0)
                        {   // 後回しの売り手：下界が（充填済みの）二番目より小さい物と、最良以下の物（同点の割り方が変わりうる）だけ充填する。残りは下界≦着値で、最良・二番目を変えない。
                            int pw = 0;
                            for (int pi = 0; pi < pendN; pi++)
                            {
                                int ps = pendS[pi]; double plb = pendLB[pi];
                                if (!(plb < secondDelA || plb <= bestDelA)) { pendS[pw] = ps; pendLB[pw] = plb; pw++; continue; }
                                ref readonly var pse = ref sellSpan[ps];
                                int psn = pse.Node; double pselP = pse.Price;
                                int pNat = trL[psn].nation;
                                double pw2 = pNat == ni ? 0.0 : wedge;
                                nFill++;
                                int pix = rowBase + psn;
                                double pkm = kmTabL[pix];
                                if (!(pkm >= 0)) pkm = KmOf(psn, t);
                                bool pLand = kmLandL[pix]; double pkmW = pkm; if (selfHaul) pkm = ks.ShipPair(psn, t, pix, tMargin, weightAdd, out pLand, out pkmW);
                                byte proad = pLand ? RoadLand : RoadSea; double prisk = 0;   // 海の危険と主食の封鎖は海の道だけに掛かる
                                if (hostileRow && proad == RoadSea) { double rc = riskTabL[pix]; prisk = rc >= 0 ? rc : PairRisk(psn, t); }
                                double pbb = stapleTier ? blockStaple * prisk : 0.0;
                                double pfac = FareFactor(Surcharge(tMargin, weightAdd, pkm, pkmW, prisk), pw2, pbb);
                                if (prisk > 0 && LandFare(ks, psn, t, pix, tMargin, weightAdd, pw2, out double pkmR, out double pfacR) && pfacR < pfac) { proad = RoadLand; pkm = pkmR; pfac = pfacR; }   // 危険を足した海より陸が安ければ、初めから陸の道
                                double pdel = pselP * pfac;
                                if (proad == RoadSea && !SeaPair(seaLeft, nn, poolT, trL[psn].pool, Ws))
                                {
                                    if (!selfHaul && pdel < double.MaxValue) rmN = AddCut(sc, rmN, rmScope, ps, pdel, pkm);
                                    if (LandFare(ks, psn, t, pix, tMargin, weightAdd, pw2, out double pkmL, out double pfacL)) { proad = RoadLandFromSea; pkm = pkmL; pfac = pfacL; pdel = pselP * pfac; }
                                    else { if (pdel < lp) seaCut = true; pdel = double.MaxValue; }
                                }
                                if (pdel < double.MaxValue)
                                {
                                    candS[candN] = ps; candD![candN] = pdel; candK![candN] = pkm; candF![candN] = pfac; candR[candN] = proad;
                                    if (pdel < bestDelA || (pdel == bestDelA && ps < bestA)) { secondDelA = bestDelA; bestDelA = pdel; bestA = ps; bestPos = candN; }
                                    else if (pdel < secondDelA) secondDelA = pdel;
                                    candN++;
                                }
                            }
                            pendN = pw;
                        }
                        var lbTabL = lbTab; int lbRow = t * nnLb;   // 下界の距離の表を行の頭で写す（表は清算の頭で 1 度だけ取り替わる＝ここでは同じ参照）・添字は LbKmOf と同じ t×国の数＋国
                        while (s2 < sellSpan.Length)
                        {
                            if (left[s2] <= 1e-12)
                            {
                                int nxS = nextS![s2];
                                if (prevS < 0) headS = nxS; else nextS[prevS] = nxS;
                                s2 = nxS; continue;
                            }
                            ref readonly var sel = ref sellSpan[s2];
                            int sn = sel.Node;
                            // 〔例外 崖の決まり 3 A146〕敵の組の売り手は飛ばす。一覧からは外さない（次の中立の買い手が買う）・海の残りの判定より前（買えるはずの無い荷を潜在量に立てない）
                            if (enemy is not null && enemy[ni * nn + trL[sn].nation]) { prevS = s2; s2 = nextS![s2]; continue; }
                            double selP = sel.Price;
                            double lbv = selP * lbMul;
                            if (lbv >= bestDelA) break;
                            if (lbv >= lp) { break; }
                            if (restrict && member[s2] != rowStamp) { prevS = s2; s2 = nextS![s2]; continue; }
                            int sNat = trL[sn].nation;
                            double wS2 = sNat == ni ? 0.0 : wedge;
                            if (selP * (baseMul + wS2) >= lp) { prevS = s2; s2 = nextS![s2]; continue; }
                            if (cutFull && !SeaPair(seaLeft, nn, poolT, trL[sn].pool, Ws) && !LandLinked(sn, t)) { seaCut = true; prevS = s2; s2 = nextS![s2]; continue; }   // 両端のどちらの国の船も尽きた組で、通らなかった量をもう立てられない行＝着値を計算しない（成約も潜在量も同じ）
                            double lbAud = double.NaN;
                            if (lbOn && selP >= 0)
                            {   nEvalLB++;
                                double kmL = lbTabL[lbRow + sNat];   // 当たり＝LbKmOf の頭と同じ表・同じ添字・同じ判定（0 以上）
                                if (!(kmL >= 0)) kmL = LbKmOf(t, sNat);   // 外れ（−1・非数）＝元の関数が同じ値を計算して表へ書く
                                double facL = FareFactor(Surcharge(tMargin, selfHaul ? 0.0 : weightAdd, kmL, 0.0), wS2, 0.0);   // 自分で走る船は、海の道の重さの割増が陸の脚だけ＝下界は 0 で数える
                                if (lbAuditOn) lbAud = selP * facL;
                                else if (LbSkip(selP * facL, lp)) { prevS = s2; s2 = nextS![s2]; continue; }
                                else if (lazyOn)
                                {
                                    double lbF = selP * facL;
                                    if (lbF >= secondDelA)
                                    {   // 下界が二番目以上なら着値は下界以上＝最良も二番目も変えない（同点は走査の後ろ＝番号の大きい側が負ける）。充填は選び直しで要る時まで後回し。
                                        pendS[pendN] = s2; pendLB[pendN] = lbF; pendN++;
                                        prevS = s2; s2 = nextS![s2]; continue;
                                    }
                                }
                            }
                            nFill++;
                            int ix = rowBase + sn;
                            double km2 = kmTabL[ix];
                            if (!(km2 >= 0)) km2 = KmOf(sn, t);
                            bool land2 = kmLandL[ix]; double km2W = km2; if (selfHaul) km2 = ks.ShipPair(sn, t, ix, tMargin, weightAdd, out land2, out km2W);
                            byte road2 = land2 ? RoadLand : RoadSea; double risk2 = 0;   // 海の危険と主食の封鎖は海の道だけに掛かる
                            if (hostileRow && road2 == RoadSea) { double rc = riskTabL[ix]; risk2 = rc >= 0 ? rc : PairRisk(sn, t); }
                            double bb2 = stapleTier ? blockStaple * risk2 : 0.0;
                            double fac2 = FareFactor(Surcharge(tMargin, weightAdd, km2, km2W, risk2), wS2, bb2);
                            if (risk2 > 0 && LandFare(ks, sn, t, ix, tMargin, weightAdd, wS2, out double km2R, out double fac2R) && fac2R < fac2) { road2 = RoadLand; km2 = km2R; fac2 = fac2R; }   // 危険を足した海より陸が安ければ、初めから陸の道（海で運びたかった荷ではない）
                            double del2 = selP * fac2;
                            if (lbAuditOn && !double.IsNaN(lbAud)) LbAudit(lbAud, del2, lp, t, sn);
                            if (road2 == RoadSea && !SeaPair(seaLeft, nn, poolT, trL[sn].pool, Ws))
                            {   // 海が使えない：海の着値を外した荷へ控え、陸でつながれば陸の着値で候補に入れる（陸の着値≧海の着値≧下界＝打ち切りはそのまま正しい）
                                if (!selfHaul && del2 < double.MaxValue) rmN = AddCut(sc, rmN, rmScope, s2, del2, km2);
                                if (LandFare(ks, sn, t, ix, tMargin, weightAdd, wS2, out double km2L, out double fac2L)) { road2 = RoadLandFromSea; km2 = km2L; fac2 = fac2L; del2 = selP * fac2; }
                                else { if (del2 < lp) seaCut = true; del2 = double.MaxValue; }
                            }
                            if (del2 < double.MaxValue)
                            {
                                candS[candN] = s2; candD![candN] = del2; candK![candN] = km2; candF![candN] = fac2; candR[candN] = road2;
                                if (del2 < bestDelA) { secondDelA = bestDelA; bestDelA = del2; bestA = s2; bestPos = candN; }
                                else if (del2 < secondDelA) secondDelA = del2;
                                candN++;
                            }
                            prevS = s2; s2 = nextS![s2];
                        }
                        resS = s2; resPrev = prevS;
                        bestKmA = bestPos >= 0 ? candK![bestPos] : 0;
                        if (rmN > 0)
                        {   // 海が使えずに通らなかった量（どの清算でも）：外した荷のうち海の着値が〈選んだ最良の着値と買い手の値段の小さい方〉より安い物を、安い順（同じなら番号の順）に見る。陸の方が安ければ海で運びたかった荷は無い。
                            // 売り手の側の望まれた量へ足す（財の終わりに出せた量で締める）。行の和は欲しい量 want を超えず、払いの和は残りの予算を超えない。1 度見た物は見直さない。買い手の側は行の終わりに書く。
                            double lim = Math.Min(bestDelA, lp), feeB = portOwner[t] is not null ? c.PortFeeRate : 0.0;
                            if (double.IsNaN(wantStock))
                            {   // 欲しい所の在庫：必要の側（自分の値段で読む）と、外した荷のうち一番安い払いで止まる在庫（成約と同じ先読み）の小さい方
                                double payMin = double.PositiveInfinity;
                                for (int k = 0; k < rmN; k++)
                                    if (rmD[k] < lim) { int kn = sellers[rmS[k]].Node; payMin = Math.Min(payMin, CutPay(sellers[rmS[k]].Price, tr[kn].nation != ni ? duty : 0.0, freightRate, rmK[k], feeB, portOwner[kn] is not null ? c.PortFeeRate : 0.0, exRate[ni])); }
                                if (payMin < double.PositiveInfinity)
                                {
                                    wantStock = m.TargetStock + m.LastDemand * DetMath.Pow(RefGold(gd, tr[t].r, exRate[ni]) / lp, c.PriceElasticity) - m.LastProduced;
                                    if (wantStock > m.Stock) { if (!aheadOn) { ahead.Begin(goodsK[ni], m, gd.RefPrice * tr[t].r.PriceLevel); aheadOn = true; } wantStock = ahead.StockAt(m.Stock, wantStock, payMin); }
                                }
                            }
                            double want = Math.Max(0, wantStock - (m.Stock - backQ));   // 陸へ替わって着いた荷はもう立っている＝在庫と予算から 2 度引かない。選べる荷が 1 つも無い間は NaN＝下の比べは全て偽
                            while (true)
                            {
                                if (!(want - cutQ > 0)) break;
                                int pick = -1;
                                for (int k = 0; k < rmN; k++)
                                {
                                    if (!(rmD[k] < lim) || rmSeen[k] != 0) continue;
                                    if (pick < 0 || rmD[k] < rmD[pick] || (rmD[k] == rmD[pick] && rmS[k] < rmS[pick])) pick = k;
                                }
                                if (pick < 0) break;
                                rmSeen[pick] = 1; int ps = rmS[pick], pn = sellers[ps].Node;
                                double unitP = CutPay(sellers[ps].Price, tr[pn].nation != ni ? duty : 0.0, freightRate, rmK[pick], feeB, portOwner[pn] is not null ? c.PortFeeRate : 0.0, exRate[ni]);
                                double q = Math.Min(Math.Min(left[ps], (budget[t] + backPay - cutPay) / unitP), want - cutQ);
                                if (q > 0)
                                {   // 片方の港だけが凍った荷（海の道が凍った港へ残る助走だけ）は、凍った側だけに立てる＝凍っていない側の国は、船を増やしてもこの荷を運べない。どちらも凍らない荷（両国の船が尽きた）と、どちらも凍った荷は、両側に立てる
                                    double hQ = q * ks.SeaKm(pn, t, rowBase + pn); bool iceT = poolT == nn, iceP = tr[pn].pool == nn; seaWant[ps] += q; cutQ += q; cutPay += q * unitP; ls?.Pick(t, pn, q * Ws, g);
                                    if (iceP || !iceT) { seaOwnW[ps] += q; seaWantW[ps] += q * potW; seaWantH[ps] += hQ; }
                                    if (iceT || !iceP) { cutOwn += q; cutKm += hQ; }
                                }
                            } cutFull = !double.IsNaN(want) && (!(want - cutQ > 0) || !(budget[t] + backPay - cutPay > 0));
                        }
                    }
                    keepBest = false;
                    if (insOnC) Instruments.PcLanded(nations[ni].World, g, guard, scopeFell, bestA, bestDelA, lp, restrict, (bestA < 0 || !(lp > bestDelA)) && restrict && budget[t] > 1e-12);   // (1483) 最良の着値の記録（読むだけ）
                    if (bestA < 0 || !(lp > bestDelA))
                    {
                        if (restrict && budget[t] > 1e-12) { restrict = false; scopeFell = true; rmScope = rmN; candN = 0; pendN = 0; resS = headS; resPrev = -1; continue; }
                        tsWhy = seaCut ? Instruments.TsExit.CapMid : dealtRow ? Instruments.TsExit.Dealt : yRemoved ? Instruments.TsExit.YZero : Instruments.TsExit.PriceHigh;
                        break;
                    }
                    bool repick = dealConstStale || DealConstAlwaysStale;
                    if (repick)
                    {
                        dealConstStale = false;
                        unitA = Math.Min(lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);
                        unitA = Math.Max(unitA, sellers[bestA].Price);
                        snA = sellers[bestA].Node; siA = tr[snA].nation;
                        msA = mktOf[snA];
                        rpT = RefGold(gd, tr[t].r, exRate[ni]);
                        rpS = RefGold(gd, tr[snA].r, exRate[siA]);
                        frA = freightRate > 1e-12 ? freightRate * bestKmA / Diplomacy.DistanceNormKm : 0.0;
                        crossA = siA != ni;
                        sA = unitA / candF![bestPos];
                        dutyA = crossA ? duty : 0.0;
                        seaA = candR[bestPos] == RoadSea; ixA = rowBase + snA;
                        if (seaA) { seaKmA = ks.SeaKm(snA, t, ixA); useT = Transport.SailTimeOf(Ws, seaKmA, seaWait[t], c); useS = Transport.SailTimeOf(Ws, seaKmA, seaWait[snA], c); poolS = tr[snA].pool;
                            // 引く端：国内の荷と、売り手の国の船が尽きた荷は、買い手の国が両端の分を引く。買い手の国の船が尽きた荷は、売り手の国が両端の分を引く。両方に在れば端ごと
                            if (poolS == poolT || !SeaOpen(seaLeft[poolS], Ws)) { useT += useS; useS = 0; } else if (!SeaOpen(seaLeft[poolT], Ws)) { useS += useT; useT = 0; } }
                        else useT = useS = 0;
                        portT = seaA && portOwner[t] is not null ? c.PortFeeRate : 0.0; portS = seaA && portOwner[snA] is not null ? c.PortFeeRate : 0.0;
                        costA = sA * (1 + dutyA + frA + portT + portS) / exRate[ni];
                        {   // (1144) A-1：u′＝min(unitA, lp)・Q＝min(P, P̂(u′))・需要の倍率 (rpT÷u′)^ε
                            double uP = Math.Min(unitA, lp);
                            if (rpT > 1e-9 && uP > 1e-9)
                            {
                                a1Root = DetMath.Pow(rpT / uP, c.PriceElasticity);
                                double ph = A1PHat(a1Pr, a1St, t * gc + g, uP / exRate[ni], nations[ni].World.Coef, ref nA1);
                                a1Q = Math.Min(m.LastProduced, ph); if (!(a1Q >= 0)) a1Q = m.LastProduced;
                            }
                            else { a1Root = 1.0; a1Q = m.LastProduced; }
                        }
                    }
                    // 買う量＝必要の側の量と、〈売る月の値段が払いを割らない所〉までの量の小さい方。売り手の側・残り・お金・船のどれかが 0 の売り手には先読みを求めない（ほとんどの決まり直しは、売り手の側の量が 0 の売り手を外す回）
                    double needStock = m.TargetStock + m.LastDemand * a1Root - a1Q, xNeed = needStock - m.Stock;
                    double yPrice = rpS > 1e-9 ? (msA.LastProduced + msA.LastImport) * unitA / rpS - msA.LastDemand - msA.LastExport : 0.0;
                    double Y = Math.Max(0, Math.Min(yPrice, left[bestA])), affordQ = budget[t] / Math.Max(1e-12, costA);
                    double seaRoom = seaA ? Math.Min(SeaRoom(seaLeft[poolT], useT), SeaRoom(seaLeft[poolS], useS)) : double.PositiveInfinity;   // 引く国ごとに、残りを 1 単位の時間で割ってから小さい方（引かない国は切らない）。陸の荷は量で切らない（減らすのは値段だけ）
                    double qY = Math.Min(Math.Min(Y, affordQ), seaRoom), X = Math.Max(0, xNeed); bool byAhead = false;
                    if (X > 1e-12 && qY > 1e-12)
                    {
                        if (!(costA == aheadPay && needStock == aheadNeed))
                        {   // 鍵は〈払い〉と〈必要の側の在庫〉の 2 つ：同じ売り手・同じ単価でも、海から陸へ替わると払いが変わる。求めた組（在庫と値段）は払いに依らないので行の間は残る
                            if (!aheadOn) { ahead.Begin(goodsK[ni], m, gd.RefPrice * tr[t].r.PriceLevel); aheadOn = true; }
                            aheadStock = ahead.StockAt(m.Stock, needStock, costA); aheadPay = costA; aheadNeed = needStock;
                        }
                        if (aheadStock < needStock) { X = Math.Max(0, aheadStock - m.Stock); byAhead = true; }
                    }
                    if (ts is not null) { if (repick) ts.Repick(m, gd.RefPrice, tr[t].r.PriceLevel, exRate[ni], unitA, c.PriceElasticity, byAhead ? aheadStock : double.PositiveInfinity); ts.Iter(X, Y, left[bestA], affordQ, seaRoom); }
                    double qA = Math.Min(X, qY);
                    if (!(qA > 1e-12))
                    {
                        // 買い手の側の量が 0 なら行を閉じる。必要の側が 0 なら正しい。先読みが 0 の時は計算を減らす近道：次の売り手の着値の単価は必ず高いが、払いは下がる事が在る（遠い売り手ほど、着値のうち払いでない分〔口銭と危険〕が大きい）
                        if (!(X > 1e-12)) { tsWhy = dealtRow ? Instruments.TsExit.Dealt : byAhead ? Instruments.TsExit.XPriceSmall : Instruments.TsExit.XNeedSmall; if (ts is not null) Instruments.TsExitProbe?.Invoke(byAhead ? aheadStock - m.Stock : double.PositiveInfinity, xNeed, tsWhy); break; }
                        if (!(budget[t] > 1e-12)) { tsWhy = Instruments.TsExit.Budget; break; }
                        yRemoved = true; if (ts is not null) ts.IterRemove();
                        candN = DropCand(sc, candN, bestPos);
                        continue;
                    }
                    dealtRow = true; DealCount++;
                    if (!thin && dealtN < scopeK)
                    {
                        var dr = tr[snA].r; bool dup = false;
                        for (int di = 0; di < dealtN; di++) if (ReferenceEquals(dealtTmp[di], dr)) { dup = true; break; }
                        if (!dup) dealtTmp[dealtN++] = dr;
                    }
                    double vA = qA * sA;
                    double frG = vA * frA;
                    {   // 通った荷の潜在量：海の道は両端の海へ（どの清算でも・1 倍）。内陸の端の陸の脚と陸の道は両端の陸へ（四半期の最初の清算だけ・休眠の倍）
                        double wA = qA * Wg * potW;
                        if (seaA)
                        {
                            double wSea = qA * Ws; potNew[t] += wSea; potNew[snA] += wSea; double hS = wSea * seaKmA * 0.5; seaHaulNew[t] += hS; seaHaulNew[snA] += hS; seaOut[bestA] += qA;
                            if (!thin && !tr[t].r.IsPort) { landPotNew[t] += wA; landHaulNew[t] += wA * tr[t].landKm; }
                            if (!thin && !tr[snA].r.IsPort) { landPotNew[snA] += wA; landHaulNew[snA] += wA * tr[snA].landKm; }
                        }
                        else if (!thin)
                        {
                            ks.LandHalfKm(snA, t, ixA, out double halfA);
                            landPotNew[t] += wA; landPotNew[snA] += wA; landHaulNew[t] += wA * halfA; landHaulNew[snA] += wA * halfA;
                        }
                    }
                    left[bestA] -= qA;
                    msA.Stock -= qA; msA.LastExport += qA;
                    double aheadTop = byAhead ? aheadStock : double.PositiveInfinity;   // 計器だけが読む
                    m.ReceiveCargo(qA); if (byAhead && qA >= X) aheadStock = m.Stock;   // 先読みで決まった量を買い切った＝止まる所は今の在庫（足し引きの丸めで小さな成約が続くのを防ぐ）
                    if (c.DiffusionWeight > 0 && crossA) AccumulatePairFlow(siA, ni, vA, nn);
                    if (crossA) AccumulateDiscovery(nations, c, siA, ni, g, vA);
                    double payA = (vA + frG) / exRate[ni]; double frShip = frG, useSum = useT + useS, byT = useSum > 0 ? useT / useSum : 0.0;   // frShip＝線路の分を除いた運賃・byT＝買い手の国の船が運んだ分
                    double dutyPay = vA * dutyA / exRate[ni];
                    double feePay = vA * (portT + portS) / exRate[ni];
                    payHouse[t] += payA + feePay; payTariff[t] += dutyPay; budget[t] -= payA + dutyPay + feePay;
                    double recvA = vA / exRate[siA];
                    rev[snA] += recvA;
                    if (crossA) { revX[snA] += recvA; expReg[snA] += recvA; }
                    fxIntended += recvA - payA;
                    if (portT > 0) portRecv[t] += vA * portT / exRate[ni];
                    if (portS > 0) { double rS = vA * portS / exRate[siA]; portRecv[snA] += rS; fxIntended += rS - vA * portS / exRate[ni]; }
                    if (railFrac[snA] > 0 || railFrac[t] > 0)
                    {
                        double rS = 0, rB = 0;
                        if (seaA) { if (bestKmA > 0 && double.IsFinite(bestKmA)) { rS = frG * kE[snA] * railFrac[snA] / bestKmA; rB = frG * kE[t] * railFrac[t] / bestKmA; } }
                        else { double kSum = kK[snA] + kK[t]; if (kSum > 0) { rS = frG * kK[snA] * railFrac[snA] / kSum; rB = frG * kK[t] * railFrac[t] / kSum; } }
                        if (!(rS >= 0)) rS = 0; if (!(rB >= 0)) rB = 0;
                        railRecv[snA] += rS; railRecv[t] += rB;
                        frShip = frG - rS - rB;
                    }
                    if (useSum > 0)
                    {   // 海の荷の運賃は、運んだ船の国の船主へ（引いた船の時間の比）。その国に受け手が居なければ袋へ
                        double fT = frShip * byT, fS = frShip - fT;
                        if (shipOwners[ni] is null) freightPool += fT; else shipRecv[ni] += fT;
                        if (shipOwners[siA] is null) freightPool += fS; else shipRecv[siA] += fS;
                    }
                    else freightPool += frShip;
                    if (Instruments.On) { Instruments.TbDeal(this, nations[ni].World, nations[siA].World, tr[t].r, tr[snA].r, g, m, c, lp, unitA, rpT, qA, crossA, exRate[ni]); Instruments.T1Deal(this, nations[ni].World, tr[t].r, g, m, lp, unitA, rpT, qA, crossA, vA, exRate[ni], a1Q, aheadTop); }   // T0b：成約の上界の越え（成約の後の台帳・m.Stock はここまで動かない）・(1144) t1buy_s：U1 と W2(a) の成約
                    bool insDeal = Instruments.On; var routeA = insDeal || ls is not null ? RouteParts(snA, t, seaA, bestKmA) : default;   // 台帳 ls が在れば必ず道の表から引く（On を 2 度読まない）
                    ls?.Deal(t, snA, routeA, qA * Wg, qA * Ws, potW, candR[bestPos] == RoadLandFromSea, g);
                    if (insDeal) Instruments.TradeDeal(this, nations[ni].World, nations[siA].World, tr[snA].r, tr[t].r, Wg, qA, vA, frG, routeA, crossA, useSum > 0 ? (siA == ni ? 1.0 : 1.0 - byT) : shipShare[siA], useSum > 0 ? byT : shipShare[ni], g, crossA ? vA * protect / exRate[ni] : 0.0, crossA ? vA * cornPen / exRate[ni] : 0.0);
                    if (ts is not null) ts.Deal(crossA);
                    if (crossA) { importVal[ni] += vA + frG; impByGood[ni][g] += vA + frG; exportVal[siA] += vA; expByGood[siA][g] += vA; }
                    if (crossA) { partnerBal[ni] += partnerStd[siA] * vA; partnerTot[ni] += vA; partnerBal[siA] += partnerStd[ni] * vA; partnerTot[siA] += vA; }
                    if (seaA) { tr[t].r.LastPortThroughput += vA; tr[snA].r.LastPortThroughput += vA; }
                    _volume[g] += qA;
                    RecordPartner(nations[ni].World.ImportFromByGood, g, tr[snA].r.Name, vA, impTop[ni]);
                    RecordPartner(nations[siA].World.ExportToByGood, g, tr[t].r.Name, vA, expTop[siA]);
                    if (!seaA)
                    {
                        if (vA > tr[t].r.LastLandPartnerFlow) { tr[t].r.LastLandPartnerFlow = vA; tr[t].r.LastLandPartnerName = tr[snA].r.Name; }
                        if (vA > tr[snA].r.LastLandPartnerFlow) { tr[snA].r.LastLandPartnerFlow = vA; tr[snA].r.LastLandPartnerName = tr[t].r.Name; }
                    }
                    if (seaA) { seaLeft[poolT] = SeaLeft(seaLeft[poolT], useT, qA); seaLeft[poolS] = SeaLeft(seaLeft[poolS], useS, qA); }   // 海の残りを減らすのは海の成約だけ
                    else if (cutQ > 0) { landQ += qA; landPay += payA + dutyPay + feePay; if (candR[bestPos] == RoadLandFromSea) { backQ += qA; backPay += payA + dutyPay + feePay; } }
                    bool gone = left[bestA] <= 1e-12, shipOut = useT > 0 && !SeaOpen(seaLeft[poolT], Ws) || useS > 0 && !SeaOpen(seaLeft[poolS], Ws);   // shipOut＝この成約で、引いた国の船が尽きた＝引く端を決め直す（残る国の船で続ける）
                    if (!gone && !shipOut) { keepBest = true; continue; }
                    if (gone) candN = DropCand(sc, candN, bestPos);
                    if (shipOut)
                        for (int k = candN - 1; k >= 0; k--)
                        {   // 両端のどちらの国の船も尽きた海の候補を、1 回でまとめて外す。外した荷へ控え、陸でつながれば陸の着値の候補に替える
                            if (candR[k] != RoadSea || SeaPair(seaLeft, nn, poolT, tr[sellers[candS[k]].Node].pool, Ws)) continue;
                            int s3 = candS[k], sn3 = sellers[s3].Node, ix3 = rowBase + sn3;
                            rmN = AddCut(sc, rmN, rmScope, s3, candD![k], candK![k]);
                            // 海の候補は〈危険を足した海の着値≦陸の着値〉の組だけ＝替えた後の着値は下がらない
                            if (!LandFare(ks, sn3, t, ix3, tMargin, weightAdd, tr[sn3].nation == ni ? 0.0 : wedge, out double km3, out double fac3)) { if (candD![k] < lp) seaCut = true; candN = DropCand(sc, candN, k); continue; }
                            candK![k] = km3; candF![k] = fac3; candD![k] = sellers[s3].Price * fac3; candR[k] = RoadLandFromSea;
                        }
                }
                if (cutOwn > 0)
                {   // 買い手の側の通らなかった量＝この行で通らなかった量のうち、行の終わりにまだ足りない分まで（ほかの国の船で届いた分は通った荷に入っている。陸で代えた分は、海で運びたかった荷のまま）
                    double kB = Math.Max(0, Math.Min(1.0, Math.Min((wantStock - m.Stock + landQ) / cutQ, (budget[t] + landPay) / cutPay))), wC = kB * cutOwn * Ws, hC = kB * cutKm * Ws * 0.5;
                    potNew[t] += wC; seaHaulNew[t] += hC; cutPot[t] += wC; cutHaul[t] += hC; ls?.BuyerCut(t, wC, wC * potW, cutKm / cutOwn, g);
                }
                if (ts is not null) ts.Exit(tsWhy);
                if (insOnC) { Instruments.PcRowExit(nations[ni].World, g, tsWhy, m.LastShortage); Instruments.PeRowExit(nations[ni].World, g, tsWhy, dealtRow, m.LastShortage, nFill - nFill0); }   // (1483) 枠切れと予算で終わった行の数え（読むだけ）
                if (!thin && dealtN > 0) { var keep = new Region[dealtN]; Array.Copy(dealtTmp, keep, dealtN); m.ClearPartners = keep; }
                if (!dealtRow && !(cutQ > 0)) m.ClearFailLp = lp;   // 欲しい荷が海で通らずに 1 つも届かなかった行は、値段が上がらなくても次の月に探し直す（船の力は月ごとに満ちる）
            }
            for (int s = 0; s < sellers.Count; s++)
            {   // 売り手の側の締め：通らなかった量どうし（買い手の行ごとに足した seaWant の和）を、出せた量から海で出た量を引いた残りで切る＝同じ在庫を買い手の行の数だけ数えず、海で通った量と合わせても、清算の頭に出せた量を超えない（海で通らず陸へ替えた荷は、海と陸の潜在量に 1 度ずつ立つ）
                if (!(seaOwnW[s] > 0)) continue;
                double kS = Math.Min(seaWant[s], Math.Max(0, sellers[s].Stock - seaOut[s])) * Ws / seaWant[s], wS = kS * seaOwnW[s], hS = kS * seaWantH[s] * 0.5; int nS = sellers[s].Node;
                potNew[nS] += wS; seaHaulNew[nS] += hS; cutPot[nS] += wS; cutHaul[nS] += hS; ls?.SellerCut(nS, wS, kS * seaWantW[s], seaWantH[s] / seaOwnW[s], g);
            }
            costC[CostLedger.ClearingAheadSteps] += ahead.Steps; costC[CostLedger.ClearingAheadSolves] += ahead.Solves; ahead.Steps = 0; ahead.Solves = 0;
            costC[CostLedger.ClearingFills] += nFill; costC[CostLedger.ClearingSkipsLB] += nEvalLB;
            for (int t = 0; t < tc; t++)
            {
                if (!(rev[t] > 0)) continue;
                var rS = tr[t].r; var wS = nations[tr[t].nation].World;
                double comm = 0;
                if (revX[t] > 0 && rS.MerchantPop is { } merchComm)
                {
                    double due = revX[t] * c.MerchantTradeMargin.Value; var to = new List<Pop>(); var wt = new List<double>();
                    EmptyPopEstate.AddReceiver(to, wt, rS, merchComm, due);
                    comm = World.Transfer((null, null), (wS, to, wt), due, TreasuryCat.OtherIn, income: true);
                }
                PaySales((null, null), rS, g, rev[t] - comm, wS);
                rev[t] = 0; revX[t] = 0;
            }
        }

        for (int t = 0; t < tc; t++)
        {
            double potential = potNew[t];
            double potTime = seaHaulNew[t] / c.ShipSailKmPerMonth + potential * seaWait[t] * c.ShipSailPortMonths * 0.5, cutTime = cutHaul[t] / c.ShipSailKmPerMonth + cutPot[t] * seaWait[t] * c.ShipSailPortMonths * 0.5;   // 望んだ荷と、その内の通らなかった荷の、帆船の時間（同じ式で 1 度だけ時間へ直す＝全部通らなければ差はちょうど 0。通らなかった和は望んだ和の一部を同じ順で足した物＝足し算 1 回ごとに望んだ和以下）
            {   // 海の潜在量と海の運び＝この四半期のここまでの清算の平均（1 回目は書き直し）。律速率と陸の 2 つは、四半期の最初の清算だけが書く
                // 港が凍った州は海の荷を測れない＝海の潜在量と海の運びは前の値を残す（Diplomacy.SyncBasinPresence の凍った海盆と同じ扱い）。0 を書くと、船の目標と港の待ちが冬ごとに落ちる。
                // 律速率は 1（船の詰まりではない）。助走は季節が来ないので、通らなかった量をそのまま書く
                bool ice = tr[t].r.LastPortFrozen;
                if (!thin) tr[t].r.LastTradeThrottle = !ice && cutTime > 0 ? (potTime - cutTime) / potTime : 1.0;   // 1−両端のどちらの国の船も尽きて通らなかった時間÷望んだ時間。どちらかの国の船が足りればちょうど 1
                if (!ice || nations[tr[t].nation].World.WarmupFrozen) { tr[t].r.LastTradePotential = MeanOf(tr[t].r.LastTradePotential, potential, clearingOfQuarter); tr[t].r.LastSeaHaul = MeanOf(tr[t].r.LastSeaHaul, seaHaulNew[t], clearingOfQuarter); }
                if (!thin) { tr[t].r.LastLandPotential = landPotNew[t]; tr[t].r.LastLandHaul = landHaulNew[t]; }
            }
        }
        ls?.End(seaLeft, potNew, seaHaulNew, landPotNew, landHaulNew);

        freightPool += PayRailFreight(nations, tr, tc, railRecv, exRate, ref fxIntended);
        for (int i = 0; i < nn; i++)
        {
            double gold = shipRecv[i] + Math.Max(0, freightPool) * shipShare[i], amt = gold / exRate[i];
            if (!(gold > 0)) continue;
            if (Instruments.On) Instruments.TradeFreightReceived(this, nations[i].World, gold, shipRecv[i]);
            fxIntended += amt;
            World.Transfer((null, null), (nations[i].World, shipOwners[i], null), amt, TreasuryCat.OtherIn, income: true);
        }
        for (int t = 0; t < tc; t++)
            if (portRecv[t] > 0 && portOwner[t] is { } po) World.Transfer((null, null), (nations[tr[t].nation].World, [po], null), portRecv[t], TreasuryCat.OtherIn, income: true);
        for (int i = 0; i < nn; i++) nations[i].World.LastTariffRevenuePerClearing = 0;
        for (int t = 0; t < tc; t++)
        {
            var w0 = nations[tr[t].nation].World; if (Instruments.On) Instruments.CearnImportPayRegion(tr[t].r);
            double due = payTariff[t] + payHouse[t];   // (2237) 荷の代金（関税・運賃・港の料金込み）は全額を手形で払う＝商人（居なければ州の人）の貯蓄は翌月の暮らしに残り、次の清算の頭で返す
            if (!(due > 0) || payerOf[t] is not { Count: > 0 } who) continue;
            if (Instruments.On && ReferenceEquals(who[0], tr[t].r.MerchantPop)) Instruments.MbillCargo(tr[t].r, due);
            var part = EmptyPopEstate.SplitCargo(who, due);
            for (int k = 0; k < who.Count; k++)
            {
                if (!(part[k] > 0)) continue;
                double f = part[k] / due, duty = payTariff[t] * f, load = payHouse[t] * f; List<Pop> payer = [who[k]];
                Bank.Lend(w0, who[k], duty + load);
                if (duty > 0) w0.LastTariffRevenuePerClearing += World.Transfer((w0, payer), (w0, null, null), duty, TreasuryCat.Tariff);
                if (load > 0) World.Transfer((w0, payer), (null, null, null), load);
            }
        }
        Cost[CostLedger.ClearingKmCompose] += ks.NComp; Cost[CostLedger.ClearingKmRaw] += ks.NRaw;
        Cost[CostLedger.ClearingA1Eval] += nA1;
        Cost[CostLedger.ClearingA1Invalidate] += A1Invalidate(a1Pr, a1Tot);   // 写しはその月の清算だけが読む＝並べた生産者だけ 0 へ戻す
        if (Instruments.On) Instruments.CearnImportPayRegion(null); ts?.End(Cost[CostLedger.ClearingRows]); if (dip is not null) dip.CumulativeFxResidual += fxIntended;
        for (int i = 0; i < nn; i++)
        {
            var w0 = nations[i].World;
            w0.LastImportValue = importVal[i];
            w0.LastExportValue = exportVal[i];
            w0.TradePartnerStandardBalance = partnerTot[i] > 1e-12 ? partnerBal[i] / partnerTot[i] : 0;
            if (tar[i] < 0 && exportVal[i] > 0)
            {
                var ms = new List<Pop>(); var mw = new List<double>();
                for (int t = 0; t < tc; t++)
                    if (tr[t].nation == i && expReg[t] > 0 && tr[t].r.MerchantPop is { } merchTar)
                        EmptyPopEstate.AddReceiver(ms, mw, tr[t].r, merchTar, expReg[t]);
                w0.LastTariffRevenuePerClearing -= World.Transfer((w0, null), (w0, ms, mw), exportVal[i] / exRate[i] * Math.Abs(tar[i]) * w0.FiscalFundingRatio.Value, TreasuryCat.Tariff);
            }
        }
        if (transitUses is { Count: > 0 } && c.TransitTollShare.Value > 1e-12)
        {
            var owed = new Dictionary<(int U, int O), double>();
            var order = new List<(int U, int O)>();
            var totalByUser = new double[nn];
            foreach (var (u, o, r) in transitUses)
            {
                double amt = c.TransitTollShare.Value * (r.LastPortThroughput - (portStart.TryGetValue(r, out double ps0) ? ps0 : 0.0));
                if (amt <= 1e-12) continue;
                var k = (u, o);
                if (owed.TryGetValue(k, out double cur)) owed[k] = cur + amt; else { owed[k] = amt; order.Add(k); }
                totalByUser[u] += amt;
            }
            foreach (var k in order)
            {
                double toll = owed[k] / exRate[k.U] * nations[k.U].World.FiscalFundingRatio.Value;
                if (toll <= 1e-12) continue;
                World.Transfer((nations[k.U].World, null), (nations[k.O].World, null, null), toll, TreasuryCat.OtherOut, toCat: TreasuryCat.OtherIn);
            }
        }
        sc.Release(tc, nn, gc);
    }

    /// <summary>海の残り left（帆船の時間）で運べる量＝残り÷1 単位の時間。時間の要らない荷（同じ港で待ちも無い）は量で切らない。</summary>
    private static double MeanOf(double mean, double x, int k) => k <= 1 ? x : mean + (x - mean) / k;   // 四半期の k 回目までの清算の平均
    private static double SeaRoom(double left, double use) => use > 0 ? left / use : double.PositiveInfinity;

    /// <summary>海の荷 q が通った後の海の残り。この荷の量を決めた端（同じ荷をもう 1e-12 単位を超えて運べない端）は 0 と書く：割って掛けた丸めの塵が残ると、SeaOpen（重さで割る）は開いていると見るのに運べる量（時間で割る）は 0 で、
    /// 売り手が陸の道へ替わらず、通らなかった荷にも立たずに外れる。</summary>
    private static double SeaLeft(double left, double use, double q) => q >= SeaRoom(left, use) - 1e-12 ? 0.0 : left - q * use;

    /// <summary>海が使えずに外した荷 1 単位の払い（海の道の運賃と両端の港の料金・自国の通貨）。</summary>
    private static double CutPay(double price, double duty, double freightRate, double km, double portT, double portS, double fx)
        => Math.Max(1e-12, price * (1 + duty + (freightRate > 1e-12 ? freightRate * km / Diplomacy.DistanceNormKm : 0.0) + portT + portS) / fx);

    // ---- (1643) 清算の前準備の配り方（行の番号を前へずらさないよう、クラスの末に置く＝:799 より後の呼び手の行を鍵にする計器の表の鍵を変えない） ----

    /// <summary>(1643) 清算の前準備（StepBilateral の財のループの前）の配り方。試験と腕のための口で、係数ではない（結果に入らない）。
    /// 0＝番号順に逐次・1＝国ごと・州ごとに並列（既定）・2＝重い順を逆にして並列・3＝逆の順に逐次（順に依るかの検査）。環境変数 POB_PARPREP（0・1・2・3）。</summary>
    internal static int PrepMode = System.Environment.GetEnvironmentVariable("POB_PARPREP") switch { "0" => 0, "2" => 2, "3" => 3, _ => 1 };
    internal static long ParallelPrepCount;   // 並列の道を通った前準備の配りの回数（試験の対照＝SettlePrepParallelTests が読む・プロセスで 1 つ）
    [System.ThreadStatic] private static int[]? _a1Cur;   // A1Index の州ごとの詰めの位置（糸ごと＝糸をまたいで共有しない）
    [System.ThreadStatic] private static int[]? _dropChg, _dropGeo;   // b4 の変わった行の番号（呼ぶ糸の物）
    [System.ThreadStatic] private static List<(int user, int owner, Region r)>[]? _usesN;   // a の国ごとの通過の行（呼ぶ糸の物・国の順につなぐ）

    /// <summary>(1643) 並べてよいか：日次の並列と同じ条件（POB_PAR≠0・!ConservationProbe）に加え、口が 1 か 2。</summary>
    private static bool PrepParallel() => PrepMode is 1 or 2 && MultiNationSim.ParallelDays && !Simulation.ConservationProbe;

    /// <summary>(1643) 国ごとの仕事を配る。並列なら重い国（州の数の多い順・同じなら番号の順）から 1 国ずつ空いた糸へ（口 2 は逆の順）。
    /// 各国の仕事は自分の国の欄・自分の州の行だけを書く＝配る順は結果に入らない。逐次の口は番号の順（口 3 は逆の順）。</summary>
    private static void PrepNations(IReadOnlyList<Simulation> nations, Action<int> body)
    {
        int n = nations.Count;
        if (n > 1 && PrepParallel())
        {
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            Array.Sort(order, (a, b) => nations[b].World.Regions.Count != nations[a].World.Regions.Count ? nations[b].World.Regions.Count.CompareTo(nations[a].World.Regions.Count) : a.CompareTo(b));
            if (PrepMode == 2) Array.Reverse(order);
            var part = System.Collections.Concurrent.Partitioner.Create(order, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering);
            PrepRun(() => System.Threading.Tasks.Parallel.ForEach(part, body));
        }
        else if (PrepMode == 3) for (int i = n - 1; i >= 0; i--) body(i);
        else for (int i = 0; i < n; i++) body(i);
    }

    /// <summary>(1643) 州（または表の行）ごとの仕事を配る。各州の仕事は自分の欄・自分の行だけを書く。逐次の口は番号の順（口 3 は逆の順）。</summary>
    private static void PrepRegions(int n, Action<int> body)
    {
        if (n > 1 && PrepParallel())
        {
            if (PrepMode == 2) PrepRun(() => System.Threading.Tasks.Parallel.For(0, n, k => body(n - 1 - k)));
            else PrepRun(() => System.Threading.Tasks.Parallel.For(0, n, body));
        }
        else if (PrepMode == 3) for (int t = n - 1; t >= 0; t--) body(t);
        else for (int t = 0; t < n; t++) body(t);
    }

    /// <summary>(1643) 並列の呼びを数え、糸の中の例外を 1 つなら包まずに投げ直す（逐次の道と同じ型の例外を呼び手へ返す）。</summary>
    private static void PrepRun(Action run)
    {
        System.Threading.Interlocked.Increment(ref ParallelPrepCount);
        try { run(); }
        catch (AggregateException ae) when (ae.InnerExceptions.Count == 1) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ae.InnerExceptions[0]).Throw(); }
    }

    /// <summary>(1643) a：国 i の州の行の始まり（州の数の累積＝逐次で付く位置と同じ）。tr の大きさを先に整える（倍にしていく＝今までと同じ伸び方）。</summary>
    private static int[] PrepRowOffsets(IReadOnlyList<Simulation> nations, ref TrEntry[] tr)
    {
        int n = nations.Count; var off = new int[n + 1];
        for (int i = 0; i < n; i++) off[i + 1] = off[i] + nations[i].World.Regions.Count;
        while (tr.Length < off[n]) Array.Resize(ref tr, Math.Max(16, tr.Length * 2));
        return off;
    }

    /// <summary>(1643) a：国ごとの通過の行の入れ物（空にして返す）。</summary>
    private static List<(int user, int owner, Region r)>[] PrepUseLists(int n)
    {
        var a = _usesN;
        if (a is null || a.Length < n) _usesN = a = new List<(int user, int owner, Region r)>[n];
        for (int i = 0; i < n; i++) (a[i] ??= []).Clear();
        return a;
    }

    /// <summary>(1643) a の後：portStart を tr の順に入れ、通過の行を国の順につなぐ（今までの入れる順と同じ）。</summary>
    private static void PrepJoinRows(TrEntry[] tr, int tc, Dictionary<Region, double> portStart, List<(int user, int owner, Region r)> uses, List<(int user, int owner, Region r)>[] usesN, int n)
    {
        for (int t = 0; t < tc; t++) portStart[tr[t].r] = tr[t].r.LastPortThroughput;
        for (int i = 0; i < n; i++) uses.AddRange(usesN[i]);
    }

    /// <summary>(1643) b4：変わった行の番号の入れ物（呼ぶ糸の物）。</summary>
    private static int[] PrepRowList(ref int[]? buf, int n) => buf is { } b && b.Length >= n ? b : (buf = new int[Math.Max(16, n)]);

    /// <summary>(1643) b4：距離・危険の表の捨て。行 a ごとに自分の行だけを書く：a が変わった→行を全て −1（geo の変わりなら st も 0）／
    /// 変わっていない→変わった列の升だけ −1（st も同じ）。升の最後の値は今までの〈変わった行と列を塗る〉と同じ（書くのは定数だけ）。</summary>
    private static void DropRows(double[] tab, byte[]? st, int[] chg, int nc, int[] gch, int ng, int n)
    {
        if (nc == 0) return;
        var isChg = new bool[n]; for (int q = 0; q < nc; q++) isChg[chg[q]] = true;
        var isGeo = new bool[n]; for (int q = 0; q < ng; q++) isGeo[gch[q]] = true;
        PrepRegions(n, a =>
        {
            int o = a * n;
            if (isChg[a]) Array.Fill(tab, -1.0, o, n); else for (int q = 0; q < nc; q++) tab[o + chg[q]] = -1.0;
            if (st is null) return;
            if (isGeo[a]) Array.Clear(st, o, n); else for (int q = 0; q < ng; q++) st[o + gch[q]] = 0;
        });
    }
}
