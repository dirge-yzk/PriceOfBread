namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない （蓄えは InternationalMarket の外＝ConditionalWeakTable・セーブに載らない）。〔履歴 InstrumentsTransport.cs#1〕
public static partial class Instruments
{
    /// <summary>経路の分解（hook が BilateralMarket の側で PairKm の式から書き直す）。海経由＝海脚 <see cref="RealSeaKm"/>＋両端の陸脚 <see cref="RealLandKm"/>（売り手側と買い手側の和）・
    /// 陸直行＝陸グラフの最短路＋接ぎ木の km の 1 本。換算 km＝<see cref="EqSea"/>＋<see cref="EqLand"/>（PairKm の戻り値＝<see cref="EqBook"/> に合う）。
    /// <see cref="EqBook"/>＝運賃の計算に使われた換算 km（BilateralMarket の bestKmA）＝分解の突き合わせ先。</summary>
    internal struct TrRoute
    {
        public bool Sea;
        public double EqBook, RealSeaKm, RealLandKm, EqSea, EqLand, TerrSeller, TerrBuyer, RatioSeller, RatioBuyer;
        /// <summary>
        /// 陸直行は実 km を半分ずつ・換算は各端の係数で。〔履歴 InstrumentsTransport.cs#2〕
        /// </summary>
        public double RealLandSellerKm, RealLandBuyerKm, EqLandSeller, EqLandBuyer;
    }

    sealed class TrPair
    {
        public string SellerNation = "", BuyerNation = "";
        public TrRoute Route;
        public long Deals; public double Value, Weight, Freight, FreightLand;
        public double FreightLandSeller, FreightLandBuyer, ValueEqLandSeller, ValueEqLandBuyer;   // ValueEqLandBuyer〔履歴 InstrumentsTransport.cs#4〕
        public double ValueSea, ValueEqBook, ValueEqSea, ValueEqLand;   // 成約の額で重みを付けた換算 km の和（凍る港で経路が季節ごとに変わる組があるので、運賃の突き合わせは最後の成約の km でなくこの和で行う）
    }
    sealed class TrNat
    {
        public double Paid, PaidLand, PaidDomestic, PaidLandDomestic, Received, ReceivedSea, WKmReal;
        public double LandSellerSideIn, LandBuyerSideIn, LandInToOwnCarriers;   // LandInToOwnCarriers〔履歴 InstrumentsTransport.cs#5〕
        public double LandInMonthWeighted, PendLand, PendRecv;   // (1924) 月の重み：清算 1 回ごとの〈国の中の陸脚の運賃×その国の受け取り÷世界の受け取り〉の年の和（海の荷の運賃は運んだ国へ直に渡るので、LandInToOwnCarriers とは一致しない＝腕の木どうしの比べだけに使う）・Pend＝今の清算の溜め
        public bool InPend;
        public double LocoImport;   // (1477) 越境の機関車の成約の量（買い手の国・年の和）
    }
    /// <summary>(1477) 国の線路の財の産出の蓄え＝今その国にある州の RailAcc.RailProducedYr の和（月の輸送の段の頭で Market.LastProduced を写した年の和・新しい置き場は作らない）。
    /// 年の途中で持ち主が替わった州の分は、年の終わりの持ち主の国に数える。年の書き出しと助走の後に 0 へ戻す。</summary>
    internal static double RailGoodProducedAcc(World w) { double s = 0; foreach (var r in w.Regions) if (RailAccs.TryGetValue(r, out var x)) s += x.RailProducedYr; return s; }
    /// <summary>(1477) 番人用：国の越境の機関車の成約の量の蓄え（行が無ければ 0）。</summary>
    internal static double LocoImportAcc(InternationalMarket m, string nation) => TrAccs.TryGetValue(m, out var a) && a.Nats.TryGetValue(nation, out var n) ? n.LocoImport : 0.0;
    sealed class TrAcc
    {
        public readonly Dictionary<(Region S, Region B, string SN, string BN), TrPair> Pairs = new();   // Pairs〔履歴 InstrumentsTransport.cs#7〕
        public readonly Dictionary<string, TrNat> Nats = new();
        public int FoldedQuarters;
        public readonly List<TrNat> Pend = new(); public bool PendRecvOpen; public double PendRecvSum;   // (1924) 今の清算の溜め（計器の中だけ・エンジンの状態とセーブに入れない）
        public void FlushPend()
        {
            foreach (var n in Pend)
            {
                if (PendRecvSum > 0) n.LandInMonthWeighted += n.PendLand * n.PendRecv / PendRecvSum;
                n.PendLand = 0; n.PendRecv = 0; n.InPend = false;
            }
            Pend.Clear(); PendRecvOpen = false; PendRecvSum = 0;
        }
        // 戦時の売り買いの照合（年の和）。敵の組は計器が戦争の一覧と宗主から自分で組む（エンジンの表は読まない）＝敵の組の成約は 0 のはず・残りの 3 つは空の合格を防ぐ対照
        public long EnemyPairDeals, ThirdDeals, HomeDeals, EnemyClearings; public double EnemyPairWeight, ThirdWeight, HomeWeight;
        int enemySerial = -1; readonly HashSet<(Power, Power)> enemyPairs = []; readonly HashSet<Power> hasEnemy = [];
        public void EnemyDeal(int serial, World buyer, World seller, bool cross, double w)
        {
            if (serial != enemySerial) { enemySerial = serial; EnemyRefresh(buyer.Diplomacy); if (enemyPairs.Count > 0) EnemyClearings++; }
            if (enemyPairs.Count == 0 || buyer.SelfPower is not { } b || seller.SelfPower is not { } s) return;
            if (!cross) { if (hasEnemy.Contains(b)) { HomeDeals++; HomeWeight += w; } }
            else if (enemyPairs.Contains((b, s))) { EnemyPairDeals++; EnemyPairWeight += w; }
            else if (hasEnemy.Contains(b) || hasEnemy.Contains(s)) { ThirdDeals++; ThirdWeight += w; }
        }
        void EnemyRefresh(Diplomacy? dip)
        {
            enemyPairs.Clear(); hasEnemy.Clear();
            if (dip is null || dip.Wars.Count == 0) return;
            bool War(Power x, Power y) { foreach (var v in dip.Wars) if ((v.A == x && v.B == y) || (v.A == y && v.B == x)) return true; return false; }
            var ps = new List<Power>(); var up = new List<HashSet<Power>>();
            foreach (var p in dip.Powers)
            {
                if (p.Nation is null) continue;
                var h = new HashSet<Power> { p }; var u = dip.Suzerain(p);
                while (u is not null && !h.Any(q => War(u, q)) && h.Add(u)) u = dip.Suzerain(u);
                ps.Add(p); up.Add(h);
            }
            for (int i = 0; i < ps.Count; i++)
                for (int j = i + 1; j < ps.Count; j++)
                    if (dip.Wars.Exists(v => (up[i].Contains(v.A) && up[j].Contains(v.B)) || (up[i].Contains(v.B) && up[j].Contains(v.A))))
                    { enemyPairs.Add((ps[i], ps[j])); enemyPairs.Add((ps[j], ps[i])); hasEnemy.Add(ps[i]); hasEnemy.Add(ps[j]); }
        }
        // 名前の文字列が同じ物のときだけ使う＝外れれば表を引く（結果は同じ）〔履歴 InstrumentsTransport.cs#8〕
        public string? LastBName, LastSName; public TrNat? LastB, LastS;
        public void Clear() { EnemyPairDeals = ThirdDeals = HomeDeals = EnemyClearings = 0; EnemyPairWeight = ThirdWeight = HomeWeight = 0; enemySerial = -1; Pend.Clear(); PendRecvOpen = false; PendRecvSum = 0; Pairs.Clear(); Nats.Clear(); LastBName = LastSName = null; LastB = LastS = null; }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<InternationalMarket, TrAcc> TrAccs = new();
    [ThreadStatic] static InternationalMarket? trLastM;   // trLastM〔履歴 InstrumentsTransport.cs#9〕
    [ThreadStatic] static TrAcc? trLastA;
    static TrAcc TrOf(InternationalMarket m)
    {
        if (ReferenceEquals(m, trLastM) && trLastA is not null) return trLastA;
        var a = TrAccs.GetValue(m, _ => new TrAcc());
        trLastM = m; trLastA = a;
        return a;
    }
    static TrNat TrNatOf(TrAcc a, string name) { if (!a.Nats.TryGetValue(name, out var n)) a.Nats[name] = n = new TrNat(); return n; }

    /// <summary>番人用：戦時の売り買いの照合の件数（敵の組・交戦国と第三国・敵の居る国の国内・敵の組が在った清算）。</summary>
    internal static (long EnemyPair, long Third, long Home, long Clearings) EnemyTradePeek(InternationalMarket m) => TrAccs.TryGetValue(m, out var a) ? (a.EnemyPairDeals, a.ThirdDeals, a.HomeDeals, a.EnemyClearings) : (0, 0, 0, 0);

    /// <summary>成約 1 件（<c>BilateralMarket</c> の記帳の位置・読むだけ）。<paramref name="freight"/>＝その成約の運賃（金建て・<c>freightPool</c> へ足す額）・<paramref name="weight"/>＝財 1 単位の輸送重量。</summary>
    internal static void TradeDeal(InternationalMarket m, World buyer, World seller, Region sellerR, Region buyerR, double weight, double qty, double value, double freight, in TrRoute rt, bool cross, double shipShareSeller, double shipShareBuyer, int good, double dutyT = 0.0, double dutyC = 0.0)
    {
        NgDeal(m, buyer, seller, good, qty, value, freight, cross, dutyT, dutyC);   // NgDeal〔履歴 InstrumentsTransport.cs#10〕
        var a = TrOf(m);
        if (a.PendRecvOpen) a.FlushPend();   // (1924) 配りの後の最初の成約＝次の清算
        double w = qty * weight, eq = rt.EqSea + rt.EqLand;
        a.EnemyDeal(m.ClearingSerial, buyer, seller, cross, w);
        double frLand = eq > 0 ? freight * rt.EqLand / eq : 0.0;
        double frLandS = eq > 0 ? freight * rt.EqLandSeller / eq : 0.0, frLandB = eq > 0 ? freight * rt.EqLandBuyer / eq : 0.0;   // frLandS〔履歴 InstrumentsTransport.cs#11〕
        double realKm = rt.RealSeaKm + rt.RealLandKm;
        string bName = NameOf(buyer);
        var nb = ReferenceEquals(bName, a.LastBName) && a.LastB is not null ? a.LastB : (a.LastB = TrNatOf(a, a.LastBName = bName));
        nb.Paid += freight; nb.PaidLand += frLand; nb.WKmReal += w * realKm;
        if (!cross) { nb.PaidDomestic += freight; nb.PaidLandDomestic += frLand; }
        else if (good == buyer.Coef.LocoGoodId) nb.LocoImport += qty;   // (1477)
        string sName = NameOf(seller);
        var ns = ReferenceEquals(sName, a.LastSName) && a.LastS is not null ? a.LastS : (a.LastS = TrNatOf(a, a.LastSName = sName));   // 戻る額＝この荷の運賃のうち自国の船主が受け取る割合（海の荷は運んだ船の時間の比・陸の荷は船の力の比＝清算の配りと同じ値）〔履歴 InstrumentsTransport.cs#12〕
        ns.LandSellerSideIn += frLandS; ns.LandInToOwnCarriers += frLandS * shipShareSeller;
        nb.LandBuyerSideIn += frLandB; nb.LandInToOwnCarriers += frLandB * shipShareBuyer;
        ns.PendLand += frLandS; nb.PendLand += frLandB;   // (1924) 月の重み用の溜め（TradeDeal の shipShare を写さない）
        if (!ns.InPend) { ns.InPend = true; a.Pend.Add(ns); }
        if (!nb.InPend) { nb.InPend = true; a.Pend.Add(nb); }
        if (!a.Pairs.TryGetValue((sellerR, buyerR, sName, bName), out var p)) a.Pairs[(sellerR, buyerR, sName, bName)] = p = new TrPair { SellerNation = sName, BuyerNation = bName };
        p.Route = rt; p.Deals++; p.Value += value; p.Weight += w; p.Freight += freight; p.FreightLand += frLand;
        p.FreightLandSeller += frLandS; p.FreightLandBuyer += frLandB; p.ValueEqLandSeller += value * rt.EqLandSeller; p.ValueEqLandBuyer += value * rt.EqLandBuyer;
        if (rt.Sea) p.ValueSea += value;
        p.ValueEqBook += value * rt.EqBook; p.ValueEqSea += value * rt.EqSea; p.ValueEqLand += value * rt.EqLand;
        RailDealSide(m, seller, sellerR, rt.TerrSeller * rt.RatioSeller, rt.EqBook > 0 ? freight * rt.EqLandSeller / rt.EqBook : 0.0);   // RailDealSide〔履歴 InstrumentsTransport.cs#13〕
        RailDealSide(m, buyer, buyerR, rt.TerrBuyer * rt.RatioBuyer, rt.EqBook > 0 ? freight * rt.EqLandBuyer / rt.EqBook : 0.0);
    }

    /// <summary>番人用：国の、買い手として払った運賃・船主の受け取り・その内の自国の船が運んだ海の荷の分（金・年の途中の和）。</summary>
    internal static (double Paid, double Received, double Sea) FreightPeek(InternationalMarket m, World w) => TrAccs.TryGetValue(m, out var a) && a.Nats.TryGetValue(NameOf(w), out var n) ? (n.Paid, n.Received, n.ReceivedSea) : (0, 0, 0);

    /// <summary>清算の終わりに船主へ渡した運賃（金建て・国ごと。sea＝その内、自国の船が運んだ海の荷の分。残りは陸の荷の袋を船の力の比で配った分）。<c>BilateralMarket</c> の <c>World.Transfer</c> の直前・読むだけ。</summary>
    internal static void TradeFreightReceived(InternationalMarket m, World owner, double gold, double sea)
    {
        var a = TrOf(m); var n = TrNatOf(a, NameOf(owner)); n.ReceivedSea += sea;
        if (n.PendRecv > 0) a.FlushPend();   // (1924) 同じ国の 2 度目の配り＝次の清算（運賃が線路の分だけの清算も区切る）
        n.Received += gold; n.PendRecv += gold; a.PendRecvSum += gold; a.PendRecvOpen = true;
        if (!n.InPend) { n.InPend = true; a.Pend.Add(n); }
    }

    /// <summary>番人用：この試合の市場に蓄えがあるか（計器を切っている間は作られない＝hook が 1 命令も走らない）。</summary>
    internal static bool TrAccExists(MultiNationSim sim) => TrAccs.TryGetValue(sim.Market, out _);

    /// <summary>助走の直後：助走の月の成約を数えない。</summary>
    internal static void TrClear(MultiNationSim sim) { if (TrAccs.TryGetValue(sim.Market, out var a)) a.Clear(); RailNatClear(sim); }
    static void RailNatClear(MultiNationSim sim) { foreach (var n in sim.Nations) { TgtMonth.Remove(n.World); ShipBuys.Remove(n.World); foreach (var r in n.World.Regions) if (RailAccs.TryGetValue(r, out var x)) x.RailProducedYr = 0; } }

    /// <summary>(1881) c260tt 国の計器の目標の年の中の月の頭の最小と最大（RailMonthBegin が書く・年の書き出しで消す）。</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, double[]> TgtMonth = new();

    /// <summary>(1881) c260tt trnation_s の末尾 4 列：inlandPotentialShare（年の終わりの港でない州の潜在量÷全ての州の潜在量）・targetMonthMinMaxShare（月の頭の計器の目標の年の中の最小÷最大）・
    /// throttleMeanShare（年の終わりの州の LastTradeThrottle の平均）・portGateOpenCount（年の終わりに、港の得が費用を超え、設備が潜在量に足りない港の州の数）・
    /// throttleInlandMeanShare・throttlePortMeanShare（同じ平均を港でない州と港の州に分けた物・州が無ければ nan＝反証役の高：容量が目標の 0.898 倍で止まる張り付きを分けて読む）。国が見つからない行は nan。</summary>
    static string TargetNatCols(World? w)
    {
        if (w is null || w.Regions.Count == 0) return "nan\tnan\tnan\tnan\tnan\tnan";
        double all = 0, inland = 0, thr = 0, thrIn = 0, thrPort = 0; long gate = 0, nIn = 0, nPort = 0; var ports = Transport.ViewPorts(w, w.Coef, w.WarmupFrozen);
        foreach (var r in w.Regions)
        {
            double p = r.LastTradePotential > 0 ? r.LastTradePotential : 0.0;
            all += p; if (!r.IsPort) inland += p;
            thr += r.LastTradeThrottle;
            if (r.IsPort) { thrPort += r.LastTradeThrottle; nPort++; } else { thrIn += r.LastTradeThrottle; nIn++; }
            if (r.IsPort && Transport.PortBillOf(w, r, w.Coef, ports, new Share(1.0)).Units > 0) gate++;
        }
        double mm = TgtMonth.TryGetValue(w, out var t) && t[1] > 0 ? t[0] / t[1] : double.NaN;
        return F(all > 0 ? inland / all : double.NaN) + "\t" + F(mm) + "\t" + F(thr / w.Regions.Count) + "\t" + L(gate)
            + "\t" + F(nIn > 0 ? thrIn / nIn : double.NaN) + "\t" + F(nPort > 0 ? thrPort / nPort : double.NaN);
    }

    // ---------------------------------------------------------------- 書き出し（Quarter の末尾から） ----------------------------------------------------------------

    /// <summary>経路の行と州の断面の行を出す年の間隔（年の数字がこの数の倍数の年の終わり）。既定 10。番人だけが 1 にする。</summary>
    internal static int TrSnapEveryYears = 10;

    const string TrRouteHeader = "year\tsellerRegion\tbuyerRegion\tsellerNation\tbuyerNation\tsellerTerrainCode\tbuyerTerrainCode\trouteCode\trealSeaKm\trealLandKm\teqSeaKm\teqLandKm\teqBookKm\tterrainCostSeller\tterrainCostBuyer\t"
        + "landSeaRatioSeller\tlandSeaRatioBuyer\tdealsCountPerYear\tvalueGoldPerYear\tweightUnitsPerYear\tfreightGoldPerYear\tfreightLandPartGoldPerYear\tvalueSeaRouteGoldPerYear\tvalueTimesEqBookKmGoldPerYear\tvalueTimesEqSeaKmGoldPerYear\tvalueTimesEqLandKmGoldPerYear\t"
        + "realLandSellerSideKm\trealLandBuyerSideKm\teqLandSellerSideKm\teqLandBuyerSideKm\tfreightLandSellerSidePartGoldPerYear\tfreightLandBuyerSidePartGoldPerYear\tvalueTimesEqLandSellerSideKmGoldPerYear\tvalueTimesEqLandBuyerSideKmGoldPerYear";
    internal const string TrNatHeader = "year\tnation\trailGateFlag\tfreightPaidGoldPerYear\tfreightPaidLandPartGoldPerYear\tfreightPaidDomesticGoldPerYear\tfreightPaidLandPartDomesticGoldPerYear\tfreightReceivedGoldPerYear\tweightKmRealPerYear\t"
        + "freightLandSellerSideInNationGoldPerYear\tfreightLandBuyerSideInNationGoldPerYear\tfreightLandInNationToOwnCarriersGoldPerYear\trailTargetIndex\trailFillShare"
        + "\trailGateWorldFlag\trailGoodProducedQtyPerYear\tlocoImportQtyPerYear\trailGoodStockEnd\tlocoStockEnd"   // (1477)
        + "\tshipCapacityEnd\tshipFillShare"   // (1716) c212ts 年の終わりの海運の容量・÷計器の目標（RailInsTarget）
        + "\tinlandPotentialShare\ttargetMonthMinMaxShare\tthrottleMeanShare\tportGateOpenCount\tthrottleInlandMeanShare\tthrottlePortMeanShare"   // (1881) c260tt 目標を潜在量の和にした線の機構の 4 列
        + "\tshipTargetIndex\tlandHaulKmIndex"   // 計器の船の目標（海の潜在量の和）・陸の運び（荷×実の km）の和（÷railTargetIndex＝荷 1 単位の陸の脚）
        + "\tfreightLandInNationMonthShareWeightedGoldPerYear"   // (1924) c270tr 戻る額の突き合わせ先＝清算ごとの受け取りの比で重みづけた国の中の陸脚の運賃
        + "\tshipWantCapPerYear\tshipOrderCapPerYear\tshipReservedCapPerYear\tshipShortMoneyCapPerYear\tshipShortStockCapPerYear\tshipBoughtSailCapPerYear\tshipBoughtSteamCapPerYear"   // 商船の注文と買い（ShipBuy・船の力＝帆船の時間の単位）
        + "\tshipPowerSailTimeEnd\tshipSteamMultEnd\tseaPotentialWeightEnd\tseaHaulKmIndex\tseaPortWaitShareEnd"
        + "\tshipPaidPerYear\tsailInlandRegionMonths\tsailInlandLowRegionMonths\tsailInlandHighRegionMonths\tsailPortRegionMonths\tsailPortLowRegionMonths\tsailPortHighRegionMonths\tsailFellRegionMonths\tsailFellOrderPerStockSum"
        + "\tcrewWantLaborPerYear\tcrewGotLaborPerYear\tcrewPaidPerYear\tcrewFillShareEnd"
        + "\tfreightReceivedSeaGoldPerYear";   // 自国の船が運んだ海の荷の運賃（freightReceivedGoldPerYear の内。残りは陸の荷の袋の分）
    // 右端の列の内：年の終わりの船の力・汽船の倍・海の潜在量の和・海の運びの和（×2÷潜在量＝荷の平均の海の km）・港で待つ重さの割合
    const string TrStatHeader = "scope\tyear\tnation\tregion\tterrainCode\tlat\tlon\tareaKm2\tareaWithin1000KmKm2\tmeanHaulKm\tmeanHaulWithin1000KmKm\tportFlag\tpopulationK\turbanPopulationK\t"
        + "factoryOutputValuePerMonth\tgatherOutputValuePerMonth\toutputWeightPerMonth\tname\tvalue\trefValue";

    static string TrI(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    static void TransportFold(Sink sk, ulong seed, int q, MultiNationSim sim)
    {
        var a = TrOf(sim.Market);
        bool yearEnd = q % Calendar.QuartersPerYear == Calendar.QuartersPerYear - 1;
        a.FoldedQuarters++;
        if (a.FoldedQuarters == 1) TrStatFirst(sk, seed, sim);
        if (!yearEnd) return;
        FlushTransport(sk, seed, sim);
    }

    /// <summary>年の終わり（と試合の終わりの残り）：蓄えを行にして書き、0 へ戻す。</summary>
    static void FlushTransport(Sink sk, ulong seed, MultiNationSim sim)
    {
        var a = TrOf(sim.Market);
        a.FlushPend();   // (1924)
        int year = sim.Nations[0].World.Year;
        sk.TrRoute ??= Open("trroute", seed); sk.TrNat ??= Open("trnation", seed); sk.TrStat ??= Open("trstat", seed);
        if (!sk.TrHeader) { sk.TrRoute.WriteLine(TrRouteHeader); sk.TrNat.WriteLine(TrNatHeader); sk.TrStat.WriteLine(TrStatHeader); sk.TrHeader = true; }
        foreach (var kv in a.Nats.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var n = kv.Value; World? w = null;
            foreach (var sn in sim.Nations) if (NameOf(sn.World) == kv.Key) { w = sn.World; break; }
            sk.TrNat.WriteLine(string.Join('\t', TrI(year), kv.Key, w is null ? "nan" : Discovery.RailTransport(w.Discovered) ? "1" : "0", F(n.Paid), F(n.PaidLand), F(n.PaidDomestic), F(n.PaidLandDomestic), F(n.Received), F(n.WKmReal),
                F(n.LandSellerSideIn), F(n.LandBuyerSideIn), F(n.LandInToOwnCarriers), RailNatCols(w), RailNatGoodCols(w, n),
                ShipNatCols(w), TargetNatCols(w), ShipLandCols(w), F(n.LandInMonthWeighted), ShipBuyCols(w), ShipWorkCols(w), ShipPriceCols(w), ShipCrewCols(w), F(n.ReceivedSea)));
        }
        RailNatClear(sim);   // (1477)
        if (year % TrSnapEveryYears == 0)
        {
            var top = a.Pairs.OrderByDescending(k => k.Value.Value).ThenBy(k => k.Key.S.Name, StringComparer.Ordinal).ThenBy(k => k.Key.B.Name, StringComparer.Ordinal).ThenBy(k => k.Key.SN, StringComparer.Ordinal).ThenBy(k => k.Key.BN, StringComparer.Ordinal).ToList();
            double restDeals = 0, restValue = 0, restWeight = 0, restFreight = 0, restFreightLand = 0, restVs = 0, restVb = 0, restVsea = 0, restVland = 0, restFls = 0, restFlb = 0, restVls = 0, restVlb = 0;
            for (int i = 0; i < top.Count; i++)
            {
                var (key, p) = (top[i].Key, top[i].Value);
                if (i >= 3000) { restDeals += p.Deals; restValue += p.Value; restWeight += p.Weight; restFreight += p.Freight; restFreightLand += p.FreightLand; restVs += p.ValueSea; restVb += p.ValueEqBook; restVsea += p.ValueEqSea; restVland += p.ValueEqLand; restFls += p.FreightLandSeller; restFlb += p.FreightLandBuyer; restVls += p.ValueEqLandSeller; restVlb += p.ValueEqLandBuyer; continue; }
                var rt = p.Route;
                sk.TrRoute.WriteLine(string.Join('\t', TrI(year), key.S.Name, key.B.Name, p.SellerNation, p.BuyerNation, TrI((int)key.S.Terrain), TrI((int)key.B.Terrain), rt.Sea ? "1" : "0",
                    F(rt.RealSeaKm), F(rt.RealLandKm), F(rt.EqSea), F(rt.EqLand), F(rt.EqBook), F(rt.TerrSeller), F(rt.TerrBuyer), F(rt.RatioSeller), F(rt.RatioBuyer),
                    p.Deals.ToString(System.Globalization.CultureInfo.InvariantCulture), F(p.Value), F(p.Weight), F(p.Freight), F(p.FreightLand), F(p.ValueSea), F(p.ValueEqBook), F(p.ValueEqSea), F(p.ValueEqLand),
                    F(rt.RealLandSellerKm), F(rt.RealLandBuyerKm), F(rt.EqLandSeller), F(rt.EqLandBuyer), F(p.FreightLandSeller), F(p.FreightLandBuyer), F(p.ValueEqLandSeller), F(p.ValueEqLandBuyer)));
            }
            if (top.Count > 3000)
                sk.TrRoute.WriteLine(string.Join('\t', TrI(year), "(上位3000組の外の合計)", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", F(restDeals), F(restValue), F(restWeight), F(restFreight), F(restFreightLand), F(restVs), F(restVb), F(restVsea), F(restVland), "", "", "", "", F(restFls), F(restFlb), F(restVls), F(restVlb)));
            TrAreaRows(sk, sim, year);   // TrAreaRows〔履歴 InstrumentsTransport.cs#14〕
            TrRegionRows(sk, sim, year);
        }
        void E(string name, double v) => sk.TrStat!.WriteLine(string.Join('\t', "E", TrI(year), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", name, F(v), ""));
        E("enemyPairDealsPerYear", a.EnemyPairDeals); E("enemyPairWeightPerYear", a.EnemyPairWeight); E("belligerentThirdDealsPerYear", a.ThirdDeals); E("belligerentThirdWeightPerYear", a.ThirdWeight);
        E("belligerentHomeDealsPerYear", a.HomeDeals); E("belligerentHomeWeightPerYear", a.HomeWeight); E("enemyPairClearingsPerYear", a.EnemyClearings);
        TrPriceRows(sk, sim, year);
        TrRailRows(sk, sim, year);   // TrRailRows〔履歴 InstrumentsTransport.cs#15〕
        a.Clear();
    }

    /// <summary>試合の終わり：年の途中で終わった残りを書く（四半期の数が 4 の倍数なら何も残らない）。</summary>
    static void TransportClose(Sink sk, MultiNationSim sim)
    {
        if (!TrAccs.TryGetValue(sim.Market, out var a)) return;
        if (a.Nats.Count > 0) FlushTransport(sk, sk.Seed, sim);
    }

    // ---------------------------------------------------------------- 静的な表（面積・係数） ----------------------------------------------------------------

    static void TrStatFirst(Sink sk, ulong seed, MultiNationSim sim)
    {
        sk.TrStat ??= Open("trstat", seed); sk.TrRoute ??= Open("trroute", seed); sk.TrNat ??= Open("trnation", seed);
        if (!sk.TrHeader) { sk.TrRoute.WriteLine(TrRouteHeader); sk.TrNat.WriteLine(TrNatHeader); sk.TrStat.WriteLine(TrStatHeader); sk.TrHeader = true; }
        int year = sim.Nations[0].World.Year;
        TrAreaRows(sk, sim, year);
        var c = sim.Nations[0].World.Coef;
        void Z(string name, double v) => sk.TrStat!.WriteLine(string.Join('\t', "Z", TrI(year), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", name, F(v), ""));
        Z("LandSeaCostRatio", c.LandSeaCostRatio); Z("RailCostFraction", c.RailCostFraction); Z("FreightRatePer10Mm", c.FreightRatePer10Mm);
        Z("TransportMargin", c.TransportMargin); Z("DistanceMarginScale", 1.0);   /* Z〔履歴 InstrumentsTransport.cs#16〕 */ Z("TransportWeightMarginScale", c.TransportWeightMarginScale);
        Z("MerchantMargin", c.MerchantMargin); Z("TerrainWaterMajorCost", c.TerrainWaterMajorCost); Z("TerrainWaterMinorCost", c.TerrainWaterMinorCost);
        Z("DistanceNormKm", Diplomacy.DistanceNormKm);
        for (int t = 0; t < c.TerrainHorseCost.Length; t++) Z("TerrainHorseCost[" + ((Terrain)t) + "]", c.TerrainHorseCost[t]);
        for (int t = 0; t < c.TerrainRailCost.Length; t++) Z("TerrainRailCost[" + ((Terrain)t) + "]", c.TerrainRailCost[t]);
    }

    /// <summary>
    /// 開幕の 1 回と、10 年ごとの年の終わりに書く。〔履歴 InstrumentsTransport.cs#17〕
    /// </summary>
    static void TrAreaRows(Sink sk, MultiNationSim sim, int year)
    {
        var regs = new List<(string Nation, Region R)>();
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) regs.Add((NameOf(n.World), r));
        var pts = new (double Lat, double Lon)[regs.Count];
        for (int i = 0; i < regs.Count; i++) pts[i] = Climate.CityCoord(regs[i].R.Name);
        var (area, areaNear) = TrAreas(pts);
        for (int i = 0; i < regs.Count; i++)
        {
            var r = regs[i].R;
            sk.TrStat!.WriteLine(string.Join('\t', "A", TrI(year), regs[i].Nation, r.Name, TrI((int)r.Terrain), F(pts[i].Lat), F(pts[i].Lon), F(area[i]), F(areaNear[i]), F(MeanHaul(area[i])), F(MeanHaul(areaNear[i])),
                r.IsPort ? "1" : "0", "", "", "", "", "", "", "", ""));
        }
    }

    static double MeanHaul(double areaKm2) => areaKm2 > 0 ? 2.0 / 3.0 * Math.Sqrt(areaKm2 / Math.PI) : double.NaN;

    static readonly Dictionary<long, (double[] All, double[] Near)> AreaCache = new();
    const double TrAreaStepDeg = 0.2, TrAreaNearKm = 1000.0, TrAreaLatMin = -60.0, TrAreaLatMax = 80.0, KmPerDeg = 111.195;

    /// <summary>陸路用の陸マスクの格子点（0.2° ごと）を一番近い州の座標へ割り当て、面積（km²）を数える。同じ座標の州は等分。座標が (0,0)（未登録）の州は NaN。</summary>
    internal static (double[] All, double[] Near) TrAreas((double Lat, double Lon)[] pts)
    {
        long sig = 1469598103934665603L;
        foreach (var p in pts) { sig = (sig ^ BitConverter.DoubleToInt64Bits(p.Lat)) * 1099511628211L; sig = (sig ^ BitConverter.DoubleToInt64Bits(p.Lon)) * 1099511628211L; }
        lock (AreaCache) if (AreaCache.TryGetValue(sig, out var hit)) return hit;
        var uniq = new List<(double Lat, double Lon)>(); var uid = new int[pts.Length]; var members = new List<int>();
        var seen = new Dictionary<(double, double), int>();
        for (int i = 0; i < pts.Length; i++)
        {
            if (pts[i].Lat == 0 && pts[i].Lon == 0) { uid[i] = -1; continue; }
            if (!seen.TryGetValue(pts[i], out int u)) { u = uniq.Count; seen[pts[i]] = u; uniq.Add(pts[i]); members.Add(0); }
            uid[i] = u; members[u]++;
        }
        var ua = new double[uniq.Count]; var un = new double[uniq.Count];
        int nx = (int)Math.Round(360.0 / TrAreaStepDeg), ny = (int)Math.Round(180.0 / TrAreaStepDeg);
        double cellDeg = TrAreaStepDeg;
        // d2 ≥ dy² なので、dy² が今の最小を超えた側はそこで打ち切る（並びの外へ行くほど |dy| は単調に増える）。〔履歴 InstrumentsTransport.cs#18〕
        int nu = uniq.Count;
        var ord = new int[nu]; for (int u = 0; u < nu; u++) ord[u] = u;
        Array.Sort(ord, (p, q) => uniq[p].Lat != uniq[q].Lat ? uniq[p].Lat.CompareTo(uniq[q].Lat) : p.CompareTo(q));
        var oLat = new double[nu]; var oLon = new double[nu];
        for (int k = 0; k < nu; k++) { oLat[k] = uniq[ord[k]].Lat; oLon[k] = uniq[ord[k]].Lon; }
        for (int yi = 0; yi < ny; yi++)
        {
            double lat = 90.0 - (yi + 0.5) * cellDeg;
            if (lat < TrAreaLatMin || lat > TrAreaLatMax) continue;
            double cosLat = DetMath.Cos(lat * Math.PI / 180.0);
            double cellKm2 = cellDeg * KmPerDeg * cellDeg * KmPerDeg * cosLat;
            int lo0 = 0, hi0 = nu;   // 緯度が lat 以上の最初の位置
            while (lo0 < hi0) { int mid = (lo0 + hi0) >> 1; if (oLat[mid] < lat) lo0 = mid + 1; else hi0 = mid; }
            for (int xi = 0; xi < nx; xi++)
            {
                double lon = -180.0 + (xi + 0.5) * cellDeg;
                if (!Landmask.IsLandForRoads(lat, lon)) continue;
                int best = -1; double bd = double.MaxValue;
                int up = lo0, dn = lo0 - 1;
                while (up < nu || dn >= 0)
                {
                    double dyU = up < nu ? lat - oLat[up] : 0.0, dyD = dn >= 0 ? lat - oLat[dn] : 0.0;
                    bool takeUp = dn < 0 || (up < nu && dyU * dyU <= dyD * dyD);
                    int k = takeUp ? up : dn; double dy = takeUp ? dyU : dyD;
                    if (dy * dy > bd) { if (takeUp) up = nu; else dn = -1; continue; }
                    if (takeUp) up++; else dn--;
                    double dl = Math.Abs(lon - oLon[k]); if (dl > 180.0) dl = 360.0 - dl;
                    double dx = dl * cosLat;
                    double d2 = dy * dy + dx * dx;
                    int u = ord[k];
                    if (d2 < bd || (d2 == bd && u < best)) { bd = d2; best = u; }
                }
                if (best < 0) continue;
                ua[best] += cellKm2;
                if (Math.Sqrt(bd) * KmPerDeg <= TrAreaNearKm) un[best] += cellKm2;
            }
        }
        var all = new double[pts.Length]; var near = new double[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            if (uid[i] < 0) { all[i] = near[i] = double.NaN; continue; }
            all[i] = ua[uid[i]] / members[uid[i]]; near[i] = un[uid[i]] / members[uid[i]];
        }
        lock (AreaCache) AreaCache[sig] = (all, near);
        return (all, near);
    }

    // ---------------------------------------------------------------- 州の断面と世界の値段 ----------------------------------------------------------------

    static void TrRegionRows(Sink sk, MultiNationSim sim, int year)
    {
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nation = NameOf(w);
            foreach (var r in w.Regions)
            {
                double pop = 0, urban = 0;
                foreach (var p in r.Pops) { pop += p.Size; if (p.IsUrban) urban += p.Size; }
                double fac = 0, gat = 0, wt = 0;
                foreach (var pr in r.Producers)
                {
                    var good = r.GoodOf(pr.GoodId);
                    if (good is null || good.Tier == GoodTier.Service) continue;
                    double o = pr.MadeOutput;   // (2102) c314lb 計器の写しの産出を作った量へ（エンジンの州の産出の読み手と同じ）
                    if (pr.IsRgo) gat += o * good.RefPrice; else fac += o * good.RefPrice;
                    wt += o * Catalog.TransportWeight(pr.GoodId);
                }
                var cc = Climate.CityCoord(r.Name);
                sk.TrStat!.WriteLine(string.Join('\t', "G", TrI(year), nation, r.Name, TrI((int)r.Terrain), F(cc.Lat), F(cc.Lon), "", "", "", "", r.IsPort ? "1" : "0", F(pop), F(urban), F(fac), F(gat), F(wt), "", "", ""));
            }
        }
    }

    /// <summary>運賃の見積もりの材料の財（名前で引く）。馬・飼料・石炭・線路・機関車・帆船・汽船・原油・内燃機関・自動車・鋼・製材。</summary>
    static readonly int[] TrPriceGoods = [Catalog.HorseId, Catalog.FodderId, Catalog.CoalId, Catalog.RailId, Catalog.LocomotiveId, Catalog.SailingShipId, Catalog.SteamshipId,
        Catalog.CrudeOilId, Catalog.CombustionEngineId, Catalog.AutomobileId, Catalog.SteelId, Catalog.LumberId];

    static void TrPriceRows(Sink sk, MultiNationSim sim, int year)
    {
        var px = sim.Market.Price;
        foreach (int g in TrPriceGoods)
            sk.TrStat!.WriteLine(string.Join('\t', "P", TrI(year), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", Catalog.Goods[g].Name, F(g < px.Count ? px[g] : double.NaN), F(Catalog.RefPrices[g])));
        foreach (int g in new[] { Catalog.LaborId, Catalog.AdvLaborId })
        {
            double num = 0, den = 0;
            foreach (var n in sim.Nations)
            {
                var w = n.World; double fx = w.FxRate;
                foreach (var r in w.Regions)
                {
                    if (g >= r.Markets.Length || r.Markets[g] is not { } mk) continue;
                    double sz = 0; foreach (var p in r.Pops) sz += p.Size;
                    if (!(sz > 0) || !(mk.Price > 0)) continue;
                    num += sz * mk.Price * fx; den += sz;
                }
            }
            sk.TrStat!.WriteLine(string.Join('\t', "P", TrI(year), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", Catalog.Goods[g].Name, F(den > 0 ? num / den : double.NaN), F(Catalog.RefPrices[g])));
        }
    }
    // RailAcc〔履歴 InstrumentsTransport.cs#19〕

    internal sealed class RailAcc
    {
        public double Bought, LaidTerr, DecayLoss, WarLoss, InsRail, PaidRail, PaidRailForeign;
        public long Months, G2Rows, G2Viol, G7Excess, G7Fell, G7Lock, G7Hold12, G1ZeroSides, G1ZeroViol, G1Jump, G1PosSides, G1FormulaViol, G3NoShare, G4Moves, G4Viol;
        public double PrevPost = double.NaN, RunStartE, PreDecay, TPre, NeedPre;   // 年をまたいで持つ（Clear で消さない）
        public double RailProducedYr;   // (1477) その州の線路の財の LastProduced の月の和（Clear で消さない＝trnation_s の年の書き出しと助走の後に 0）
        public double MoveBefore = double.NaN;   // (1125) 割譲・分離・返還の時点の州の線路＝受け手の次の月の輸送の頭で読み直す（G4）。年をまたいで持つ
        public int RunLen;
        // (1414) c151wr 項 8：国の中の買い（ProcureNationalFrom の呼び）を受け手の州の前の年の φ（年の終わりに計器が読んだ値・年をまたいで持つ）で 3 つに分けて数える。Clear で 0（PhiPrev だけ年をまたぐ）
        public double PhiPrev = double.NaN;
        public long[] NatCalls = new long[3]; public double[] NatWant = new double[3], NatGot = new double[3]; public int NatBucket = -1;
        public long NatNoSellerStock, NatSavZeroLow; public double NatSavSumLow;
        public double ProcWant, ProcGot; public long ProcStockZero, ProcSavBind;   // (1386) 敷きの調達の want・買えた量・在庫 0 で 0 の財×月・貯蓄で削った財×月（Clear で 0）
        public double NeedUsedShare = double.NaN;   // (1137) その年の最後の敷きの月にエンジンが使った need÷計器の目標（Clear で nan）
        public double GotRail, GotLoco, Paired, UnpRail, UnpLoco;   // (1473) c159pr 州が国の中で買えた線路の財と機関車・その小さい方（対）と残り（Clear で 0）
        public long GnOutViol, G1FormulaOutViol;    // (1137) 計器が自分で組んだ〈産出の比〉の need・φ の混ぜの式と、エンジンの need・倍率が合わない月・側の数
        public void Clear() { Bought = LaidTerr = DecayLoss = WarLoss = InsRail = PaidRail = PaidRailForeign = 0; Months = G2Rows = G2Viol = G7Excess = G7Fell = G7Lock = G7Hold12 = G1ZeroSides = G1ZeroViol = G1Jump = G1PosSides = G1FormulaViol = G3NoShare = G4Moves = G4Viol = 0; NeedUsedShare = double.NaN; GnOutViol = G1FormulaOutViol = 0; ProcWant = ProcGot = 0; ProcStockZero = ProcSavBind = 0; System.Array.Clear(NatCalls); System.Array.Clear(NatWant); System.Array.Clear(NatGot); NatNoSellerStock = NatSavZeroLow = 0; NatSavSumLow = 0; NatBucket = -1; GotRail = GotLoco = Paired = UnpRail = UnpLoco = 0; }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, RailAcc> RailAccs = new();
    internal static RailAcc RailOf(Region r) => RailAccs.GetValue(r, _ => new RailAcc());

    /// <summary>計器の鉄道の目標（門なし）＝州の陸の潜在量 LastLandPotential（正の物）の和（計器が自分で州を回して足す）。</summary>
    static double RailInsTarget(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) if (r.LastLandPotential > 0) s += r.LastLandPotential;
        return s;
    }
    /// <summary>trnation_s の右端の 2 列（国が見つからない行は nan）。</summary>
    internal static string ShipLandCols(World? w)
    {
        if (w is null) return "nan\tnan";
        double haul = 0; foreach (var r in w.Regions) if (r.LastLandHaul > 0) haul += r.LastLandHaul;
        return F(ShipInsTarget(w)) + "\t" + F(haul);
    }
    /// <summary>計器の側の、州の海の荷が取る帆船の時間（Transport の関数を呼ばない）＝海の運び÷速さ＋(潜在量−設備の通す分)×港の月÷2。</summary>
    static double ShipInsTimeOf(Region r, Coefficients c)
        => (r.LastSeaHaul > 0 ? r.LastSeaHaul : 0.0) / c.ShipSailKmPerMonth + ShipInsWaitOf(r) * c.ShipSailPortMonths / 2;
    static double ShipInsWaitOf(Region r) => r.LastTradePotential > 0 ? Math.Max(0, r.LastTradePotential - Math.Max(0, r.PortCapacity)) : 0.0;
    /// <summary>計器の側の、国の海の荷の仕事：帆船の時間の和・汽船の時間の和・海の運びの和・港で待つ重さの和・潜在量の和。</summary>
    static (double Sail, double Steam, double Haul, double Wait, double Pot) ShipInsWork(World w)
    {
        var c = w.Coef; double sail = 0, haul = 0, wait = 0, pot = 0;
        foreach (var r in w.Regions)
        {
            sail += ShipInsTimeOf(r, c); wait += ShipInsWaitOf(r);
            if (r.LastSeaHaul > 0) haul += r.LastSeaHaul;
            if (r.LastTradePotential > 0) pot += r.LastTradePotential;
        }
        return (sail, haul / c.ShipSteamKmPerMonth + wait * c.ShipSteamPortMonths / 2, haul, wait, pot);
    }
    static double ShipInsSteamMult(World w) { var x = ShipInsWork(w); return x.Steam > 0 ? x.Sail / x.Steam : w.Coef.ShipSailPortMonths / w.Coef.ShipSteamPortMonths; }
    /// <summary>計器の側の、船腹 1 あたりの働き（帆船＝1）。</summary>
    static double ShipInsSteam(World w) => w.ShipSteamShare.Value;
    static double ShipInsMix(World w) { double s = ShipInsSteam(w); return s > 0 ? 1 - s + s * ShipInsSteamMult(w) : 1.0; }
    /// <summary>計器の船の目標の船腹＝帆船の時間の和÷船腹 1 あたりの働き。</summary>
    static double ShipInsTarget(World w) => ShipInsWork(w).Sail / ShipInsMix(w);
    /// <summary>trnation_s の右端の 5 列（国が見つからない行は nan）。</summary>
    internal static string ShipWorkCols(World? w)
    {
        if (w is null) return "nan\tnan\tnan\tnan\tnan";
        var x = ShipInsWork(w);
        return string.Join('\t', F(w.ShipCapacity * ShipInsMix(w)), F(ShipInsSteamMult(w)), F(x.Pot), F(x.Haul), F(x.Pot > 0 ? x.Wait / x.Pot : double.NaN));
    }
    static double RailInsShare(World w, Region r)
    {
        double pot = 0; foreach (var x in w.Regions) pot += Math.Max(0, x.LastLandPotential);
        if (pot > 1e-9) return Math.Max(0, r.LastLandPotential) / pot;
        return w.Regions.Count > 0 ? 1.0 / w.Regions.Count : 1.0;
    }
    /// <summary>(1137) 計器の〈産出の比〉：州ごとに生産者の産出×参照価格（役務の財を外す）を計器が自分で足し、国の和で割る（和≦1e-9 なら均等）。エンジンの関数は呼ばない。</summary>
    static Dictionary<Region, double> RailInsOutShares(World w)
    {
        var v = new Dictionary<Region, double>(w.Regions.Count, ReferenceEqualityComparer.Instance);
        double tot = 0;
        foreach (var r in w.Regions)
        {
            double y = 0;
            foreach (var s in r.Producers) { var g = r.GoodOf(s.GoodId); if (g is null || g.Tier == GoodTier.Service) continue; y += s.MadeOutput * g.RefPrice; }   // (2102) c314lb 計器の写しの産出を作った量へ（エンジンの州の産出の読み手と同じ）
            v[r] = y; tot += y;
        }
        double even = w.Regions.Count > 0 ? 1.0 / w.Regions.Count : 1.0;
        foreach (var r in w.Regions) v[r] = tot > 1e-9 ? v[r] / tot : even;
        return v;
    }
    static double RailInsPhi(double t, double need) => !(need > 0) ? (t > 0 ? 1.0 : 0.0) : Math.Min(1.0, Math.Max(0.0, t / need));
    static bool RailInsWater(Region r, Coefficients c) => (r.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) || (r.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0);
    static (double Horse, double Rail) RailInsBases(Region r, Coefficients c)
    {
        int ti = (int)r.Terrain;
        double h = ti < c.TerrainHorseCost.Length ? c.TerrainHorseCost[ti] : 1.0;
        double rl = (ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0) * Math.Min(1.0, Math.Max(0.0, c.RailCostFraction));
        return (h, rl);
    }

    /// <summary>月の輸送の段の頭（Transport.Step・減耗の前）。</summary>
    internal static RailMonth? RailMonthBegin(World w, Coefficients c)
    {
        { int g = c.RailGoodId; foreach (var r in w.Regions) if (g >= 0 && g < r.Markets.Length) RailOf(r).RailProducedYr += r.Markets[g].LastProduced; }   // (1477) trnation_s の railGoodProducedQtyPerYear
        { double tg = ShipInsTarget(w); var t = TgtMonth.GetValue(w, _ => [double.PositiveInfinity, double.NegativeInfinity]); if (tg < t[0]) t[0] = tg; if (tg > t[1]) t[1] = tg; }   // (1881) c260tt targetMonthMinMaxShare
        var m = new RailMonth(w, c);
        foreach (var r in w.Regions)
        {
            var a = RailOf(r); a.PreDecay = r.RailTrack;
            if (!double.IsNaN(a.MoveBefore))
            {
                a.G4Moves++;   // G4：移した州の線路は受け手の次の月の頭までビットで変わらない（受け手の世界の州の並びに居る）
                if (BitConverter.DoubleToInt64Bits(r.RailTrack) != BitConverter.DoubleToInt64Bits(a.MoveBefore)) a.G4Viol++;
                a.MoveBefore = double.NaN;
            }
        }
        return m;
    }

    internal sealed class RailMonth
    {
        readonly World W; readonly Coefficients C; readonly double Target;
        readonly Dictionary<Region, double> OutShare;   // (1137) 月の頭（生産の後・敷きの前）に計器が自分で組んだ産出の比
        internal RailMonth(World w, Coefficients c)
        {
            W = w; C = c;
            bool gate = Transport.RailBuyGate(w);   // (1477) 門の bool だけはエンジンの関数を読む
            Target = gate ? RailInsTarget(w) : 0.0;
            OutShare = RailInsOutShares(w);
        }
        /// <summary>敷きの前（減耗の後・買う前）：州の線路と、エンジンが使った need を読む（G7 の〈実際の側〉＝エンジンの need・(1137)。旗 0 では旧の計器の need とビットで同じ）。
        /// gnOutViol：エンジンの need が〈計器の目標×計器の産出の比〉と相対 1e-9 で合わない月（計器は旗を見ない）。</summary>
        internal void Pre(Region r, double need)
        {
            var a = RailOf(r);
            a.TPre = r.RailTrack; a.NeedPre = need;
            a.NeedUsedShare = Target > 0 ? need / Target : double.NaN;
            double want = Target * (OutShare.TryGetValue(r, out double so) ? so : double.NaN);
            if (!(Math.Abs(need - want) <= 1e-9 * Math.Abs(want))) a.GnOutViol++;
            a.DecayLoss += a.PreDecay - a.TPre; a.Months++;
        }
        /// <summary>(1386) 敷きの調達 1 回（州×財）：want・買えた量・月の買いの頭の自州の在庫と値段を、BuyRail が持つ値のまま受け取る（計器は Procure を呼び直さない）。
        /// 在庫 0（または値段 0）で Procure が 0 を返す財×月・買えた量が min(在庫,want) に届かない（＝貯蓄か、対の相手の財の不足か、ほかの州の買いで削れた）財×月を、計器の定義で数える。</summary>
        internal void Procured(Region r, double want, double bought, double stockBefore, double priceBefore)
        {
            var a = RailOf(r);
            a.ProcWant += want; a.ProcGot += bought;
            if (stockBefore <= 1e-9 || priceBefore <= 1e-9) a.ProcStockZero++;
            else if (bought < Math.Min(stockBefore, want) * (1.0 - 1e-12)) a.ProcSavBind++;   // 在庫と値段が立つ側で、買えた量が min(在庫,want) に届かない月
        }
        /// <summary>(1414) 国の中の買いの前（州×財×回＝BuyRail は 1 か月に何回も呼ぶ）：受け手の前の年の φ で束を選び（nan は φ＜0.05 の束＝開幕の最初の年）、呼びの数と want を足す。
        /// 売り手の候補（同じ国の他の州で在庫と値段が立つ州）が 1 つも無い財×月、罠の州（φ＜0.05）の投資家の貯蓄を、回ごとに計器が自分で読む（エンジンの欄・関数は使わない）。</summary>
        internal void NatPre(World w, Region r, int gi, double want, Pop investor)
        {
            var a = RailOf(r);
            double phi = a.PhiPrev;
            int k = !(phi >= 0.05) ? 0 : phi < 0.2 ? 1 : 2;
            a.NatBucket = k; a.NatCalls[k]++; a.NatWant[k] += want;
            bool any = false;
            foreach (var b in w.Regions)
            {
                if (ReferenceEquals(b, r) || gi >= b.Markets.Length) continue;
                var mb = b.Markets[gi];
                if (mb.Stock > 1e-9 && mb.Price > 1e-9) { any = true; break; }
            }
            if (!any) a.NatNoSellerStock++;
            if (k == 0) { double sv = investor.Savings.Value; a.NatSavSumLow += sv; if (!(sv > 1e-9)) a.NatSavZeroLow++; }
        }
        /// <summary>(1414) 国の中の買いの後：買えた量を NatPre が選んだ束へ足す。</summary>
        internal void NatPost(Region r, double got)
        {
            var a = RailOf(r);
            if (a.NatBucket >= 0) a.NatGot[a.NatBucket] += got;
            a.NatBucket = -1;
        }
        /// <summary>敷きの後：G2（ΔT×地形＝買えた単位×CapPerUnit）・G7（need を超える州の月の積み）・買えた線路の財 gR と機関車 gL とその対と残り。
        /// 国の州は同じ回で同時に買う＝在庫の減りからは州ごとの量が読めないので、買えた量はエンジンから受け取る（国の在庫の減りとの一致は試験 RailBuyShareTests が見る）。</summary>
        internal void Post(Region r, double gR, double gL)
        {
            var a = RailOf(r);
            double pq = Math.Min(gR, gL);
            a.GotRail += gR; a.GotLoco += gL; a.Paired += pq; a.UnpRail += gR - pq; a.UnpLoco += gL - pq;
            double tPost = r.RailTrack, dT = tPost - a.TPre;
            double terr = 1.0;
            { int ti = (int)r.Terrain; terr = ti < C.TerrainRailCost.Length ? C.TerrainRailCost[ti] : 1.0; if (!(terr > 0)) terr = 1.0; }
            double capBought = (gR + gL) * C.TransportCapPerUnit;
            a.Bought += capBought; a.LaidTerr += dT * terr;
            double ulpT = 1e-15 * Math.Max(Math.Abs(a.TPre), Math.Abs(tPost));   // ΔT を大きな在庫の差で読む丸め（倍精度の分解能）
            if (capBought > 0) { a.G2Rows++; if (!(Math.Abs(dT * terr - capBought) <= 1e-9 * Math.Max(1.0, capBought) + 4 * ulpT * terr)) a.G2Viol++; }
            double e = a.TPre - a.NeedPre;
            if (e > 0 && !double.IsNaN(a.PrevPost))
            {
                a.G7Excess++;
                if (tPost < a.PrevPost) a.G7Fell++;
                if (dT > C.TransportDecay * a.NeedPre * (1.0 + 1e-9) + 1e-12 + 4 * ulpT) a.G7Lock++;
                if (a.RunLen == 0) a.RunStartE = e;
                a.RunLen++;
                if (a.RunLen >= 12) { if (e > 0.886 * a.RunStartE) a.G7Hold12++; a.RunLen = 0; }
            }
            else a.RunLen = 0;
            a.PrevPost = tPost;
        }
    }

    /// <summary>戦災（Transport.WearRail・旗 1）：州ごとの失い。</summary>
    internal static void RailWar(World w, double wear)
    {
        foreach (var r in w.Regions)
        {
            var a = RailOf(r); a.WarLoss += r.RailTrack * wear;
            if (!double.IsNaN(a.MoveBefore)) a.MoveBefore *= 1.0 - wear;   // 移した後の戦災はエンジンと同じ式で追う（r.RailTrack *= 1.0 - wear）
        }
    }

    /// <summary>割譲・分離・返還の頭（Transport.NoteRailMove）：移す時点の州の線路を控える。読み直しは受け手の次の月の輸送の頭（RailMonthBegin・減耗の前）＝TransferRegion の後の受け手の側（(1125)）。
    /// 旧は頭の直後に End を呼んでいた＝間に何も無く必ず通る門だった。</summary>
    internal static RailMove RailMoveBegin(World from, Region r) { RailOf(r).MoveBefore = r.RailTrack; return new RailMove(); }
    internal sealed class RailMove
    {
        internal void End(Region r) { }   // Transport.cs の呼び口は残す（そこには触れない）。判定は RailMonthBegin
    }

    /// <summary>清算の線路の運賃の払い（BilateralMarket.PayRailFreight・金建て）：受け手がその州の持ち主か、取り分を持つ外国かを計器が自分で確かめる（G3）。</summary>
    internal static void RailFreightPaid(Region r, World recipient, double gold)
    {
        var a = RailOf(r); a.PaidRail += gold;
        if (recipient.Regions.Contains(r)) return;
        a.PaidRailForeign += gold;   // (1147) 受け手が持ち主でない時の額（外国の取り分への払い）
        string key = recipient.SelfPower is { } sp ? (sp.BaseName.Length > 0 ? sp.BaseName : sp.Name) : "";
        for (int k = 0; k < r.ForeignRulers.Length && k < r.ForeignShares.Length; k++) if (r.ForeignRulers[k] == key && r.ForeignShares[k] > 0) return;
        a.G3NoShare++;
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, RailNeedCache> RailNeeds = new();
    sealed class RailNeedCache { public int Serial = int.MinValue; public InternationalMarket? M; public double Target; public Dictionary<Region, double>? Out; }

    /// <summary>成約の側ごと（TradeDeal）：G1（T＝0 の州の倍率＝12×馬・3×鉄道へ跳んだ行・T＞0 の州の倍率＝計器の φ の混ぜの式）と、G3 の計器の線路の分（φ と地形から）。</summary>
    static void RailDealSide(InternationalMarket m, World w, Region r, double mult, double landFreight)
    {
        var c = w.Coef;
        bool water = RailInsWater(r, c);   // 水運の州は G1 の母集合の外。G3 の計器の線路の分は水運の州も足す（(1125)・エンジンは水の費用を馬の費用・その RailCostFraction 倍を鉄道の費用として同じ φ の混ぜで払う）
        var a = RailOf(r);
        double h, rl;
        if (water) { h = r.Terrain == Terrain.WaterMajor ? c.TerrainWaterMajorCost : c.TerrainWaterMinorCost; rl = h * Math.Min(1.0, Math.Max(0.0, c.RailCostFraction)); }
        else (h, rl) = RailInsBases(r, c);
        double ratio = c.LandSeaCostRatio;
        double t = r.RailTrack;
        if (!(t > 0))
        {
            if (water) return;
            a.G1ZeroSides++;
            double want = ratio * h;
            if (!(Math.Abs(mult - want) <= 1e-12 * Math.Abs(want))) a.G1ZeroViol++;
            double jump = ratio * rl;
            if (Math.Abs(mult - jump) <= 1e-12 * Math.Abs(jump) && Math.Abs(want - jump) > 1e-12 * Math.Abs(want)) a.G1Jump++;
            return;
        }
        var nc = RailNeeds.GetValue(w, _ => new RailNeedCache());
        if (nc.Serial != m.ClearingSerial || !ReferenceEquals(nc.M, m)) { nc.Serial = m.ClearingSerial; nc.M = m; nc.Target = RailInsTarget(w); nc.Out = RailInsOutShares(w); }
        double phi = RailInsPhi(t, nc.Target * RailInsShare(w, r));
        double terr = (1.0 - phi) * h + phi * rl;
        double exp = ratio * terr;
        double phiOut = RailInsPhi(t, nc.Target * (nc.Out!.TryGetValue(r, out double so) ? so : double.NaN));   // (1137) 計器の産出の比で組んだ同じ混ぜの式
        double terrOut = (1.0 - phiOut) * h + phiOut * rl, expOut = ratio * terrOut;
        bool potOk = Math.Abs(mult - exp) <= 1e-9 * Math.Abs(exp), outOk = Math.Abs(mult - expOut) <= 1e-9 * Math.Abs(expOut);
        if (!water)
        {
            a.G1PosSides++;
            if (!potOk) a.G1FormulaViol++;
            if (!outOk) a.G1FormulaOutViol++;
        }
        // G3 の計器の線路の分：エンジンは産出の比だけを使う（旗 RailNeedByOutput は (1682) で焼いた）ので、産出の比が倍率に合えばその φ で組む。合わない側だけ潜在量の比の φ のまま（潜在量の比の φ は g1FormulaViol も読む）
        if (outOk) { phi = phiOut; terr = terrOut; }
        if (terr > 0 && phi > 0) a.InsRail += landFreight * (phi * rl / terr);
    }

    /// <summary>trnation_s の 2 列：railTargetIndex（計器の目標・門なし）・railFillShare（RailCapacity÷目標）。(1881) c260tt 脅威の項を消したので railTargetNoThreatIndex の列を消した。</summary>
    static string RailNatCols(World? w)
    {
        if (w is null) return "nan\tnan";
        double tg = RailInsTarget(w);
        return F(tg) + "\t" + F(tg > 0 ? w.RailCapacity / tg : double.NaN);
    }

    /// <summary>(1477) trnation_s の末尾 5 列：railGateWorldFlag（エンジンの買う門＝Transport.RailBuyGate）・railGoodProducedQtyPerYear（月の頭の LastProduced の和の年の和）・
    /// locoImportQtyPerYear（越境の機関車の成約の量）・railGoodStockEnd・locoStockEnd（年の終わりの国の全ての州の在庫の和）。国が見つからない行は nan。</summary>
    static string RailNatGoodCols(World? w, TrNat n)
    {
        if (w is null) return "nan\tnan\t" + F(n.LocoImport) + "\tnan\tnan";
        var c = w.Coef; double sr = 0, sl = 0;
        foreach (var r in w.Regions) { sr += RailStockOf(r, c.RailGoodId); sl += RailStockOf(r, c.LocoGoodId); }
        return (Transport.RailBuyGate(w) ? "1" : "0") + "\t" + F(RailGoodProducedAcc(w)) + "\t" + F(n.LocoImport) + "\t" + F(sr) + "\t" + F(sl);
    }
    static double RailStockOf(Region b, int g) => g >= 0 && g < b.Markets.Length ? b.Markets[g].Stock : 0.0;

    /// <summary>(1716) c212ts trnation_s の末尾 2 列：shipCapacityEnd（年の終わりの ShipCapacity）・shipFillShare（÷計器の船の目標 ShipInsTarget）。国が見つからない行は nan。</summary>
    static string ShipNatCols(World? w)
    {
        if (w is null) return "nan\tnan";
        double tg = ShipInsTarget(w);
        return F(w.ShipCapacity) + "\t" + F(tg > 0 ? w.ShipCapacity / tg : double.NaN);
    }

    /// <summary>商船の買い（Transport.BuyShips）の行き先の年の和（船の力の単位＝帆船 1 隻は積む重さ、汽船はその倍・漁船と軍艦は入らない）。エンジンが渡す量をそのまま足す。
    /// Want＝欲しい量・Order＝州の市場に立てた注文（払い手の貯蓄で縮めた後）・Got＝届いて買えた分。ShortMoney＝Want−Order（金が足りない）・ShortStock＝Order−Got（州に在庫が無い）。</summary>
    internal sealed class ShipBuy
    {
        internal double Want, Order, Got, ShortMoney, ShortStock, Sail, Steam;
        internal void Bought(bool steam, double cap) { if (steam) Steam += cap; else Sail += cap; }
        internal void Month(double want, double order, double got, double paid) { Want += want; Order += order; Got += got; ShortMoney += want - order; ShortStock += order - got; Paid += paid; }
        /// <summary>商船の払い（代金＋陸の運賃・自国の通貨）の年の和。</summary>
        internal double Paid;
        /// <summary>乗組：欲しい労働・届いて払えた労働・払った賃金（自国の通貨）の年の和。</summary>
        internal double CrewWant, CrewGot, Wages;
        internal void CrewPaid(double want, double got, double paid) { CrewWant += want; CrewGot += got; Wages += paid; }
        /// <summary>帆船の値段を割った州×月の数：内陸の 3 つ〔全部・0.1 未満・4 超〕、港の 3 つ〔同じ〕。</summary>
        internal readonly long[] Px = new long[6];
        /// <summary>帆船の値段が 0.1 を割った（前の月は 0.1 以上）州×月の数と、その前の月の〈注文÷売れる在庫〉の和（在庫 0 の月は足さない）。</summary>
        internal long Fell; internal double FellRatio;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, double[]> SailPrev = new();   // 州の前の月の帆船の〔値段・注文・売れる在庫〕（計器だけ）
    /// <summary>月の輸送の段の終わり（Transport.Step の末尾・読むだけ）：帆船の値段の底と天井の月を数える。</summary>
    internal static void ShipMonthEnd(World w)
    {
        if (ShipBuyOf(w) is not { } b) return;
        foreach (var r in w.Regions)
        {
            if (Catalog.SailingShipId >= r.Markets.Length) continue;   // 船の財の市場が無い州（食だけの玩具の世界）は数えない
            var m = r.Markets[Catalog.SailingShipId]; double p = m.Price; int o = r.IsPort ? 3 : 0;
            if (!SailPrev.TryGetValue(r, out var v)) SailPrev.Add(r, v = [double.NaN, 0, 0]);
            b.Px[o]++; if (p < 0.1) b.Px[o + 1]++; if (p > 4) b.Px[o + 2]++;
            if (p < 0.1 && v[0] >= 0.1) { b.Fell++; if (v[2] > 0) b.FellRatio += v[1] / v[2]; }
            v[0] = p; v[1] = m.LastDemand; v[2] = m.Stock + m.LastSold;
        }
    }
    /// <summary>trnation_s の右端の 9 列（国が見つからない行は nan・歩の無い国は 0）。</summary>
    internal static string ShipPriceCols(World? w)
    {
        if (w is null) return "nan\tnan\tnan\tnan\tnan\tnan\tnan\tnan\tnan";
        if (!ShipBuys.TryGetValue(w, out var b)) b = new ShipBuy();
        return string.Join('\t', F(b.Paid), L(b.Px[0]), L(b.Px[1]), L(b.Px[2]), L(b.Px[3]), L(b.Px[4]), L(b.Px[5]), L(b.Fell), F(b.FellRatio));
    }
    /// <summary>trnation_s の右端の 4 列：乗組の欲しい労働・届いた労働・賃金の年の和と、年の終わりの乗組のそろう割合（国が見つからない行は nan）。</summary>
    internal static string ShipCrewCols(World? w)
    {
        if (w is null) return "nan\tnan\tnan\tnan";
        if (!ShipBuys.TryGetValue(w, out var b)) b = new ShipBuy();
        return string.Join('\t', F(b.CrewWant), F(b.CrewGot), F(b.Wages), F(Transport.CrewFill(w, w.Coef)));
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, ShipBuy> ShipBuys = new();
    /// <summary>月の買いの蓄え。trnation_s を書かない走りでは null＝溜めない。</summary>
    internal static ShipBuy? ShipBuyOf(World w) => Tg.BuyShadow ? ShipBuys.GetValue(w, _ => new ShipBuy()) : null;
    /// <summary>trnation_s の右端の 7 列（国が見つからない行は nan・買いの無い国は 0）。</summary>
    internal static string ShipBuyCols(World? w)
    {
        if (w is null) return "nan\tnan\tnan\tnan\tnan\tnan\tnan";
        if (!ShipBuys.TryGetValue(w, out var b)) b = new ShipBuy();
        return string.Join('\t', F(b.Want), F(b.Order), F(b.Got), F(b.ShortMoney), F(b.ShortStock), F(b.Sail), F(b.Steam));
    }

    const string TrRailHeader = "year\tnation\tregion\tterrainCode\twaterFlag\trailTrackEnd\tneedEnd\tphiEnd\tmonthsCount\tboughtCapPerYear\tlaidCapTimesTerrainPerYear\tg2Rows\tg2Viol\tdecayLossPerYear\twarLossPerYear\t"
        + "g7ExcessRows\tg7FellRows\tg7LockRows\tg7Hold12Rows\tg1ZeroSides\tg1ZeroViol\tg1JumpRows\tg1PosSides\tg1FormulaViol\trailFreightInsGoldPerYear\trailFreightPaidGoldPerYear\tg3NoShareRows\tg4Moves\tg4Viol\tneedOutShareEnd\tneedUsedShareEnd\tgnOutViol\tg1FormulaOutViol\trailFreightForeignPaidGoldPerYear\tprocureWantUnitsPerYear\tprocureStockZeroGoodMonths\tprocureSavingsBindGoodMonths\tprocureGotUnitsPerYear\ttPreEnd\tnatCallsPhiLow\tnatCallsPhiMid\tnatCallsPhiHigh\tnatWantPhiLow\tnatWantPhiMid\tnatWantPhiHigh\tnatGotPhiLow\tnatGotPhiMid\tnatGotPhiHigh\tnatNoSellerStockGoodMonths\tnatInvestorSavingsSumPhiLow\tnatInvestorSavingsZeroCallsPhiLow\tprocureGotRailUnitsPerYear\tprocureGotLocoUnitsPerYear\tpairedUnitsPerYear\tunpairedRailUnitsPerYear\tunpairedLocoUnitsPerYear";

    /// <summary>年の終わり：全ての国の全ての州の行（州の線路・計器の need と φ・門の数）。旗 0 の世界でも書く（線路は 0・G1 の T＝0 の側の数）。</summary>
    static void TrRailRows(Sink sk, MultiNationSim sim, int year)
    {
        if (sk.TrRail is null) { sk.TrRail = Open("trrail", sk.Seed); sk.TrRail.WriteLine(TrRailHeader); }
        foreach (var n in sim.Nations)
        {
            var w = n.World; var c = w.Coef; string nation = NameOf(w);
            if (w.Regions.Count == 0) continue;
            bool gate = Transport.RailBuyGate(w);   // (1477)
            double tg = RailInsTarget(w);
            var outSh = RailInsOutShares(w);   // (1137) 年の終わりの計器の産出の比
            foreach (var r in w.Regions)
            {
                var a = RailOf(r);
                double share = RailInsShare(w, r);
                double needG = gate ? tg * share : 0.0;
                sk.TrRail.WriteLine(string.Join('\t', TrI(year), nation, r.Name, TrI((int)r.Terrain), RailInsWater(r, c) ? "1" : "0", F(r.RailTrack), F(needG), F(RailInsPhi(r.RailTrack, tg * share)),
                    L(a.Months), F(a.Bought), F(a.LaidTerr), L(a.G2Rows), L(a.G2Viol), F(a.DecayLoss), F(a.WarLoss),
                    L(a.G7Excess), L(a.G7Fell), L(a.G7Lock), L(a.G7Hold12), L(a.G1ZeroSides), L(a.G1ZeroViol), L(a.G1Jump), L(a.G1PosSides), L(a.G1FormulaViol), F(a.InsRail), F(a.PaidRail), L(a.G3NoShare), L(a.G4Moves), L(a.G4Viol),
                    F(outSh[r]), F(a.NeedUsedShare), L(a.GnOutViol), L(a.G1FormulaOutViol), F(a.PaidRailForeign), F(a.ProcWant), L(a.ProcStockZero), L(a.ProcSavBind), F(a.ProcGot), F(a.TPre),
                    L(a.NatCalls[0]), L(a.NatCalls[1]), L(a.NatCalls[2]), F(a.NatWant[0]), F(a.NatWant[1]), F(a.NatWant[2]), F(a.NatGot[0]), F(a.NatGot[1]), F(a.NatGot[2]), L(a.NatNoSellerStock), F(a.NatSavSumLow), L(a.NatSavZeroLow), F(a.GotRail), F(a.GotLoco), F(a.Paired), F(a.UnpRail), F(a.UnpLoco)));
                a.PhiPrev = RailInsPhi(r.RailTrack, tg * share);   // 年の終わりの φ＝次の年の国の中の買いの束を決める
                a.Clear();
            }
        }
    }
    /// <summary>(1386) region_s の末尾 7 列の見出し（RegionProdHeaderText の後）。</summary>
    internal const string RegionExtraHeaderText = "seaNeedSailTimeEnd\ttradeThrottleEnd\tregionShareEnd\tworkerSinkShareEnd\tstapleImportPerMonth\tstapleProducedPerMonth\tgdpOutputShareEnd";

    /// <summary>(1392) workerSinkShareEnd の閾＝投入の充足 LastInputFill がこれ未満の生産者を吸い込みと数える（0.05＝c147bb の定義のまま）。</summary>
    internal const double WorkerSinkFillThreshold = 0.05;

    /// <summary>(1392) 吸い込みの母集合から外す生産者＝労働の財（IsLaborGood）と、設備つきで倒産した生産者（倒産は操業停止で Output 0・投入の充足の値が残るだけ）。
    /// 設備つき＝BuysLabor かつ RGO でなく財の段が役務でない（FactoryEquipment.Eligible と同じ条件を計器が自分で書く）。</summary>
    internal static bool WorkerSinkExcluded(Producer s)
        => Catalog.IsLaborGood(s.GoodId)
           || (s.Bankrupt && s.BuysLabor && !s.IsRgo && s.GoodId >= 0 && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].Tier != GoodTier.Service);

    /// <summary>(1386・1392 で母集合を直した) 州の工場労働者（BuysLabor の生産者の LaborPopIndex の最多の POP・同数なら番号の小さい側）に乗る生産者の LaborWeight×Scale の和のうち、LastInputFill＜WorkerSinkFillThreshold の生産者の分の割合。
    /// 労働の財と設備つきの倒産の生産者は数えない。乗る重みが 0 以下なら nan。計器が自分で数える（エンジンの関数は呼ばない）。</summary>
    internal static double WorkerSinkShare(Region r)
    {
        var cnt = new Dictionary<int, int>();
        foreach (var s in r.Producers) if (s.BuysLabor && !WorkerSinkExcluded(s)) cnt[s.LaborPopIndex] = cnt.TryGetValue(s.LaborPopIndex, out int k) ? k + 1 : 1;
        if (cnt.Count == 0) return double.NaN;
        int best = -1, bestN = 0;
        foreach (var (key, num) in cnt) if (num > bestN || (num == bestN && key < best)) { best = key; bestN = num; }
        double tot = 0, sink = 0;
        foreach (var s in r.Producers)
        {
            if (s.LaborPopIndex != best || WorkerSinkExcluded(s)) continue;
            double wgt = s.LaborWeight * s.Scale;
            tot += wgt; if (s.LastInputFill < WorkerSinkFillThreshold) sink += wgt;
        }
        return tot > 0 ? sink / tot : double.NaN;
    }

    /// <summary>(1386) 主食（財の段が Staple）の州の輸入と産出の和（月あたり＝PrevImport・LastProduced）。</summary>
    internal static (double Import, double Produced) StapleFlows(Region r)
    {
        double imp = 0, prod = 0;
        for (int g = 0; g < Catalog.Goods.Length && g < r.Markets.Length; g++)
        {
            if (Catalog.Goods[g].Tier != GoodTier.Staple) continue;
            imp += r.Markets[g].PrevImport; prod += r.Markets[g].LastProduced;
        }
        return (imp, prod);
    }

    /// <summary>(1386) 州の産出（役務でない財の Output×RefPrice）の和。国の州の和で割る分子と分母に同じ関数を使う。</summary>
    internal static double RegionOutputRef(Region r)
    {
        double y = 0;
        foreach (var s in r.Producers) { var g = r.GoodOf(s.GoodId); if (g is null || g.Tier == GoodTier.Service) continue; y += s.MadeOutput * g.RefPrice; }   // (2102) c314lb 計器の写しの産出を作った量へ（エンジンの州の産出の読み手と同じ）
        return y;
    }

    /// <summary>(1386) region_s の末尾 7 列（州ごとの値を tab で連ねた文字列）。seaNeedSailTimeEnd は州の海の荷が取る帆船の時間（計器の式）・regionShareEnd はその国の和に占める割合（荷の無い国は均等。港の凍った州も分母と分子に入る＝前の荷のまま）。船の残りは国で 1 つなので、州の海の容量は無い。gdpOutputShareEnd は w.GdpPerMonth を呼ばない（台帳と控えを動かさない）。</summary>
    internal static Dictionary<Region, string> RegionExtraRows(World w)
    {
        var res = new Dictionary<Region, string>(w.Regions.Count, ReferenceEqualityComparer.Instance);
        double need = ShipInsWork(w).Sail;
        double tot = 0; var outs = new double[w.Regions.Count];
        for (int i = 0; i < outs.Length; i++) { outs[i] = RegionOutputRef(w.Regions[i]); tot += outs[i]; }
        for (int i = 0; i < outs.Length; i++)
        {
            var r = w.Regions[i]; var (imp, prod) = StapleFlows(r);
            double own = ShipInsTimeOf(r, w.Coef), sh = need > 1e-9 ? own / need : 1.0 / w.Regions.Count;
            res[r] = string.Join('\t', F(own), F(r.LastTradeThrottle), F(sh), F(WorkerSinkShare(r)), F(imp), F(prod), F(tot > 1e-9 ? outs[i] / tot : double.NaN));
        }
        return res;
    }
    static string L(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>港の州の待ちを 0 にするのに要る建設費（計器の側の式・本体は読まない）＝(海の潜在量−港の設備)×容量 1 単位の名目の建設費（本体と同じ値を呼び手が渡す）。</summary>
    internal static double PortCapitalNeed(Region r, double unitCost)
    {
        double units = r.LastTradePotential - r.PortCapacity;
        return units > 0 ? units * unitCost : 0;   // 否定形＝NaN は払わない
    }
}
