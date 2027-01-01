using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TrEntry = (int nation, PriceOfBread.SimCore.Region r, double lat, double lon, double landKm, double cap, bool linked, double ownLat, double ownLon, bool seaOk);
namespace PriceOfBread.SimCore;

// 調べの枝 probe/deadrice の計器（main へは入れない）。需要の欄が 0 で輸入が閉じた食の市場と、売れない売り手が付ける 2 番目の値段を読む。
// 世界の値・乱数・距離の表・件数を 1 つも書き換えない（距離は KmScratch.Read、陸の道と海の km は呼んだ後に表と件数を元へ戻す、危険の率は自分の覚えに置く）。
public sealed partial class InternationalMarket
{
    /// <summary>海の危険の率（覚えを持たない式）＝清算の PairRisk が呼ぶ本物の 1 本。</summary>
    private static double RiskRaw(double[] hostility, int seaSeller, int seaBuyer, bool suez, bool pan, double lambda)
    {
        var kmB = SeaGraph.RouteBasinKm(seaSeller, seaBuyer, suez, pan);
        double integral = 0;
        for (int b = 0; b < Basins.Count; b++) integral += hostility[b] * kmB[b];
        return 1.0 - DetMath.Exp(-lambda * integral / Diplomacy.DistanceNormKm);
    }

    /// <summary>計器の置き場。金額は〈買い手の国のお金÷物価〉、量は財の量（栄養は 8 財とも 1）。</summary>
    internal sealed class DrAcc
    {
        // 清算の間だけ指す物
        internal IReadOnlyList<Simulation> Nations = null!; internal TrEntry[] Tr = null!; internal int Tc, Gc; internal Coefficients C = null!;
        internal double[] Ex = null!, CapLeft = null!, Budget = null!, SeaWait = null!; internal Pop?[] PortOwner = null!; internal bool[] Hostile = null!, Suez = null!, Pan = null!; internal double[][] Hostility = null!; internal int[] SeaNode = null!;
        internal bool[]? Enemy; internal KmScratch Ks = null!; internal MarketFlow.GoodsK[] Gk = null!; internal double FreightRate; internal int[] St = null!; internal Producer[] Pr = null!; internal Good?[] Goods = null!;
        internal double[] RiskMemo = [], Spent = [], SeaUse = [], Fam = [], Fill = [], Unmet = []; internal int[] FlagRice = [], FlagAny = [];
        internal readonly MarketFlow.Ahead Look = new();   // 計器だけが歩かせる先読み（本物の件数と覚えに触れない）
        // 財の間だけ
        internal int G, Sn; internal Good Gd = null!; internal double Wg, WeightAdd; internal int[] SNode = []; internal double[] SPrice = [], SStock = [], Took = [], Left = null!; internal Market[] Mkt = null!; internal bool GoodDead;
        internal int[] CS = []; internal double[] CD = [], CK = [], CF = []; internal byte[] CR = [];

        // 年の和
        internal sealed class Dead { internal World W = null!; internal Region R = null!; internal int G, Months, NoSeller, NoOther, CheapLp, CheapAvg, CheapMin, Both, Budget0, TookMonths, Priced; internal double Short, Want, Took, PricedQ, Sell, Raw, Avg, Min, Stuck, Fill, Fam, FamAvg, FamBoth, Unmet; internal int CheapStaple, CheapPay; internal double StapleQ, Staple, Pay, FamStaple, FamTook, FamTookStaple, FamSecond, FamPayAvg; internal readonly SortedDictionary<string, double> By = new(System.StringComparer.Ordinal); }
        internal sealed class Draw { internal World W = null!; internal Region? R; internal int G, Months, TookMonths; internal double Surplus, RealOut, Took, Displaced, Sold, Short, Fill, Fam; }
        internal sealed class Sec { internal long Deals, ZeroLpDeals, Missing; internal double Ref, SecRef, ZeroUnitRef, ZeroLpRef, IdleRef, CutRef, Got, Alt; }
        internal sealed class Sum { internal World W = null!; internal long RegMonths, DeadMonths, EvalMonths; internal double Fam, FamDead, FamNoSeller, FamNoOther, FamAvg, FamMin, FamLp, FamBoth, FamAnyBoth, Unmet, UnmetDead, UnmetAvg, UnmetLp, UnmetBoth, UnmetAnyBoth, DeadShort, FamStaple, FamTook, FamTookAvg, FamTookStaple, FamTookPaid, FamSecond, FamPayAvg, FamPayStaple, FamNoStaple; internal long OctRegions, OctDead; }
        internal readonly Dictionary<(Region, int), Dead> Deads = []; internal readonly Dictionary<(World, Region?, int), Draw> Draws = []; internal readonly Dictionary<World, Sum> Sums = []; internal Sec?[] Secs = [];
        internal long AuditN, AuditBad; internal int Year; internal bool Any, October;   // October＝年の第 4 四半期の最初の清算（tsreg_s と同じ断面）
        internal void YearReset() { Deads.Clear(); Draws.Clear(); Sums.Clear(); System.Array.Clear(Secs); AuditN = AuditBad = 0; Any = false; }
        internal static double[] Zero(ref double[] a, int n) { if (a.Length < n) a = new double[n]; else System.Array.Clear(a, 0, n); return a; }
        internal static int[] Zero(ref int[] a, int n) { if (a.Length < n) a = new int[n]; else System.Array.Clear(a, 0, n); return a; }
        internal const int Eval = 1, NoSellerBit = 2, NoOtherBit = 4, AvgBit = 8, MinBit = 16, LpBit = 32, BothBit = 64, StapleBit = 128, TookBit = 256, PaidBit = 512, SecondBit = 1024, PayAvgBit = 2048, PayStapleBit = 4096, NoStapleBit = 8192;
    }

    private static void DrSetup(DrAcc d, IReadOnlyList<Simulation> nations, TrEntry[] tr, int tc, int gc, Coefficients c, double[] ex, double[] capLeft, double[] budget, double[] seaWait, Pop?[] portOwner, bool[] hostile, double[][] hostility,
        int[] seaNode, bool[] suez, bool[] pan, bool[]? enemy, KmScratch ks, MarketFlow.GoodsK[] gk, double freightRate, int[] st, Producer[] pr, Good?[] goods, bool first)
    {
        d.Nations = nations; d.Tr = tr; d.Tc = tc; d.Gc = gc; d.C = c; d.Ex = ex; d.CapLeft = capLeft; d.Budget = budget; d.SeaWait = seaWait; d.PortOwner = portOwner; d.Hostile = hostile; d.Hostility = hostility;
        d.SeaNode = seaNode; d.Suez = suez; d.Pan = pan; d.Enemy = enemy; d.Ks = ks; d.Gk = gk; d.FreightRate = freightRate; d.St = st; d.Pr = pr; d.Goods = goods;
        d.Year = nations[0].World.Year; d.Any = true; d.October = first && nations[0].World.Quarter == Calendar.QuartersPerYear; if (d.Secs.Length != gc) d.Secs = new DrAcc.Sec?[gc];
        if (d.RiskMemo.Length < tc * tc) d.RiskMemo = new double[tc * tc]; System.Array.Fill(d.RiskMemo, -1.0, 0, tc * tc);
        DrAcc.Zero(ref d.Spent, tc); DrAcc.Zero(ref d.SeaUse, tc); DrAcc.Zero(ref d.Fam, tc); DrAcc.Zero(ref d.Fill, tc); DrAcc.Zero(ref d.Unmet, tc); DrAcc.Zero(ref d.FlagRice, tc); DrAcc.Zero(ref d.FlagAny, tc);
        for (int t = 0; t < tc; t++)
        {
            double met = 0, need = 0; foreach (var p in tr[t].r.Pops) { met += p.FoodMet; need += p.FoodNeed; }
            d.Fam[t] = Instruments.DrFamineTake(tr[t].r); d.Fill[t] = need > 1e-9 ? met / need : 1.0; d.Unmet[t] = Math.Max(0, need - met);
        }
    }

    private static void DrGoodBegin(DrAcc d, int g, Good gd, List<Seller> sellers, double[] left, double wg, double weightAdd, Market[] mkt)
    {
        int n = sellers.Count; d.G = g; d.Gd = gd; d.Sn = n; d.Left = left; d.Wg = wg; d.WeightAdd = weightAdd; d.Mkt = mkt; d.GoodDead = false;
        if (d.SNode.Length < n) { int k = Math.Max(64, n * 2); d.SNode = new int[k]; d.SPrice = new double[k]; d.SStock = new double[k]; d.Took = new double[k]; d.CS = new int[k]; d.CD = new double[k]; d.CK = new double[k]; d.CF = new double[k]; d.CR = new byte[k]; }
        for (int s = 0; s < n; s++) { d.SNode[s] = sellers[s].Node; d.SPrice[s] = sellers[s].Price; d.SStock[s] = sellers[s].Stock; d.Took[s] = 0; }
    }

    /// <summary>死んだ市場の行：食（栄養が正）で、足りない量が正なのに需要の欄が 1e-9 未満。</summary>
    private static bool DrIsDead(Good gd, Market m) => gd.Nutrition > 0 && m.LastDemand < Market.DeadEps && m.LastShortage > 0;

    private static bool DrLandFare(KmScratch ks, int s, int b, int ix, double margin, double weightAdd, double wedge, out double km, out double fac)
    {   // 本物の LandFare を呼び、距離の表と件数を呼ぶ前へ戻す
        byte st = ks.St[ix]; double sea = ks.Sea[ix], lh = ks.LandHalf[ix]; long raw = ks.NRaw, comp = ks.NComp;
        bool ok = LandFare(ks, s, b, ix, margin, weightAdd, wedge, out km, out fac);
        ks.St[ix] = st; ks.Sea[ix] = sea; ks.LandHalf[ix] = lh; ks.NRaw = raw; ks.NComp = comp; return ok;
    }
    private static double DrSeaKm(KmScratch ks, int s, int b, int ix)
    {
        byte st = ks.St[ix]; double sea = ks.Sea[ix], lh = ks.LandHalf[ix]; long raw = ks.NRaw, comp = ks.NComp;
        double km = ks.SeaKm(s, b, ix);
        ks.St[ix] = st; ks.Sea[ix] = sea; ks.LandHalf[ix] = lh; ks.NRaw = raw; ks.NComp = comp; return km;
    }

    /// <summary>売り手 s（一覧の位置）から州 t への着値（清算と同じ金の目盛り）。式は清算の関数をそのまま呼ぶ・道の選びの順も清算と同じ（成約ごとに清算の着値と突き合わせて数える＝AuditBad）。届かなければ double.MaxValue。</summary>
    private static double DrLanded(DrAcc d, int t, int ni, int s, double duty, bool seaT, bool seaS, out double km, out double fac, out byte road)
    {
        int sn = d.SNode[s], ix = t * d.Tc + sn; double selP = d.SPrice[s], wedge = d.Tr[sn].nation == ni ? 0.0 : duty, margin = d.C.TransportMargin, risk = 0;
        km = d.Ks.Km[ix]; bool land = d.Ks.Land[ix]; if (!(km >= 0)) km = d.Ks.Read(sn, t, out land);
        road = land ? RoadLand : RoadSea;
        if (d.Hostile[ni] && road == RoadSea)
        {
            risk = d.RiskMemo[ix];
            if (!(risk >= 0)) d.RiskMemo[ix] = risk = RiskRaw(d.Hostility[ni], d.SeaNode[sn], d.SeaNode[t], d.Suez[ni], d.Pan[ni], d.C.RiskLambda);
        }
        double block = d.Gd.Tier == GoodTier.Staple ? d.C.BlockadeStapleBias * risk : 0.0;
        fac = FareFactor(Surcharge(margin, d.WeightAdd, km, risk), wedge, block);
        if (risk > 0 && DrLandFare(d.Ks, sn, t, ix, margin, d.WeightAdd, wedge, out double kmR, out double facR) && facR < fac) { road = RoadLand; km = kmR; fac = facR; }
        if (road == RoadSea && !(seaT && seaS))
        {
            if (!DrLandFare(d.Ks, sn, t, ix, margin, d.WeightAdd, wedge, out double kmL, out double facL)) return double.MaxValue;
            road = RoadLandFromSea; km = kmL; fac = facL;
        }
        double v = selP * fac; return double.IsInfinity(v) || double.IsNaN(v) ? double.MaxValue : v;
    }

    /// <summary>売り手が 1 単位に unitSell を受け取る時の、買い手の払い（買い手の国のお金）。払いの割合は清算と同じ＝関税・運賃・持ち主の居る港の料金（着値の倍に入る口銭と重さの割増は払わない）。</summary>
    private static double DrPay(DrAcc d, int t, int ni, int s, double duty, double km, byte road, double unitSell)
    {
        int sn = d.SNode[s]; bool sea = road == RoadSea; double fee = d.C.PortFeeRate;
        return PayOf(unitSell, d.Tr[sn].nation != ni ? duty : 0.0, d.FreightRate > 1e-12 ? d.FreightRate * km / Diplomacy.DistanceNormKm : 0.0, sea && d.PortOwner[t] is not null ? fee : 0.0, sea && d.PortOwner[sn] is not null ? fee : 0.0, d.Ex[ni]);
    }

    private static bool DrEnemy(DrAcc d, int ni, int s) => d.Enemy is not null && d.Enemy[ni * d.Nations.Count + d.Tr[d.SNode[s]].nation];

    /// <summary>（甲）閉じた行 1 本：買い手の値段なら売る者のうち一番安い着値と言い値での払い、その州で家計が市場で買って食べたほかの食の値段。続けて（乙）影の買い。</summary>
    private static void DrDeadRow(DrAcc d, int t, int ni, double lp, double duty)
    {
        var m = d.Mkt[t]; var r = d.Tr[t].r; var w = d.Nations[ni].World; double ex = d.Ex[ni], pl = r.PriceLevel; d.GoodDead = true;
        if (!d.Deads.TryGetValue((r, d.G), out var x)) d.Deads[(r, d.G)] = x = new DrAcc.Dead { R = r, G = d.G };
        x.W = w; x.Months++; x.Short += m.LastShortage; x.Fill += d.Fill[t]; x.Fam += d.Fam[t]; x.Unmet += d.Unmet[t];
        double q = 0, v = 0, qs = 0, vs = 0, min = double.PositiveInfinity;   // qs・vs＝主食の格の財だけ
        for (int f = 0; f < d.Gc; f++)
        {
            if (f == d.G || d.Goods[f] is not { Nutrition: > 0 } gf || r.Markets[f].PopBought is not { } pb) continue;
            double e = 0; foreach (double b in pb) e += b; if (!(e > 0)) continue;
            double unit = r.Markets[f].Price / gf.Nutrition; q += e * gf.Nutrition; v += e * gf.Nutrition * unit; if (unit < min) min = unit; if (gf.Tier == GoodTier.Staple) { qs += e * gf.Nutrition; vs += e * gf.Nutrition * unit; }
        }
        bool seaT = SeaOpen(d.CapLeft[t], d.Wg); double raw = double.MaxValue, sell = double.MaxValue, pay = double.MaxValue; int at = -1;
        for (int s = 0; s < d.Sn; s++)
        {
            int sn = d.SNode[s]; if (sn == t || !(d.Left[s] > 1e-12) || DrEnemy(d, ni, s)) continue;
            double land = DrLanded(d, t, ni, s, duty, seaT, SeaOpen(d.CapLeft[sn], d.Wg), out double km, out _, out byte road); if (!(land < double.MaxValue)) continue;
            if (land < raw) raw = land;
            double ask = DrPay(d, t, ni, s, duty, km, road, d.SPrice[s]); if (!(land < sell || ask < pay) || !(SellSide(d.Mkt[sn], Math.Max(lp, land), RefGold(d.Gd, d.Tr[sn].r, d.Ex[d.Tr[sn].nation]), d.Left[s]) > 1e-12)) continue;
            if (land < sell) { sell = land; at = s; }
            if (ask < pay) pay = ask;
        }
        int flag = DrAcc.Eval; double loc = at >= 0 ? sell / ex / d.Gd.Nutrition : double.NaN, avg = q > 0 ? v / q : double.NaN, stp = qs > 0 ? vs / qs : double.NaN, payN = at >= 0 ? pay / d.Gd.Nutrition : double.NaN;
        if (at < 0) { x.NoSeller++; flag |= DrAcc.NoSellerBit; }
        if (!(q > 0)) { x.NoOther++; flag |= DrAcc.NoOtherBit; }
        if (loc < avg) { x.CheapAvg++; x.FamAvg += d.Fam[t]; flag |= DrAcc.AvgBit; }
        if (!(qs > 0)) flag |= DrAcc.NoStapleBit;
        if (loc < stp) { x.CheapStaple++; x.FamStaple += d.Fam[t]; flag |= DrAcc.StapleBit; }
        if (payN < avg) { x.CheapPay++; x.FamPayAvg += d.Fam[t]; flag |= DrAcc.PayAvgBit; }
        if (payN < stp) flag |= DrAcc.PayStapleBit;
        if (q > 0 && loc < min) { x.CheapMin++; flag |= DrAcc.MinBit; }
        if (at >= 0 && sell < lp) { x.CheapLp++; flag |= DrAcc.LpBit; if (loc < avg) { x.Both++; x.FamBoth += d.Fam[t]; flag |= DrAcc.BothBit; } }
        if (at >= 0)
        {
            string from = Instruments.DrName(d.Nations[d.Tr[d.SNode[at]].nation].World); x.By[from] = x.By.GetValueOrDefault(from) + m.LastShortage;
            if (q > 0) { double k = m.LastShortage; x.Priced++; x.PricedQ += k; x.Sell += k * loc / pl; x.Raw += k * raw / ex / d.Gd.Nutrition / pl; x.Avg += k * avg / pl; x.Min += k * min / pl; x.Stuck += k * m.Price / d.Gd.Nutrition / pl; x.Pay += k * payN / pl; if (qs > 0) { x.StapleQ += k; x.Staple += k * stp / pl; } }
        }
        double want = Math.Max(m.LastDemand, m.LastShortage + m.LastSold); x.Want += want; if (!(d.Budget[t] > 0)) x.Budget0++;
        double took = DrShadow(d, t, ni, lp, duty, want, out double paid, out bool second); x.Took += took;
        if (took > 0)
        {
            x.TookMonths++; x.FamTook += d.Fam[t]; flag |= DrAcc.TookBit; if (loc < stp) x.FamTookStaple += d.Fam[t];
            if (paid / took / d.Gd.Nutrition < stp) flag |= DrAcc.PaidBit;
        }
        else if (second && loc < stp) { x.FamSecond += d.Fam[t]; flag |= DrAcc.SecondBit; }
        if (d.G == Catalog.RiceId) d.FlagRice[t] = flag;
        d.FlagAny[t] |= flag;
    }

    /// <summary>（乙）影の買い：需要の欄の代わりに want を必要の側へ入れた時に、この行が買う量。清算と同じ順（一番安い着値から・単価は 2 番目の着値・先読みが割れば言い値）で、同じ関数を呼ぶ。
    /// 売り手の残りと海とお金は、本物の残りから前の影の買いを引いた物。買った量は Took に置く＝世界は動かさない。paid＝払いの和・second＝買い手の値段なら売る者を、2 番目の着値まで下がった単価で売る量が 0 になったために外したか。</summary>
    private static double DrShadow(DrAcc d, int t, int ni, double lp, double duty, double want, out double paid, out bool second)
    {
        paid = 0; second = false; double bud = d.Budget[t] - d.Spent[t]; if (!(bud > 0)) return 0;
        var m = d.Mkt[t]; var r = d.Tr[t].r; var c = d.C; var cn = d.Nations[ni].World.Coef; double ex = d.Ex[ni], rpT = RefGold(d.Gd, r, ex), got = 0; long cnt = 0; int n = 0; if (!(rpT > 1e-9)) return 0;
        bool SeaFree(int k) => SeaOpen(d.CapLeft[k] - d.SeaUse[k], d.Wg);
        void Fill()
        {
            n = 0; bool seaT = SeaFree(t);
            for (int s = 0; s < d.Sn; s++)
            {
                if (!(d.Left[s] - d.Took[s] > 1e-12) || DrEnemy(d, ni, s) || d.CR.Length == 0) continue;
                double land = DrLanded(d, t, ni, s, duty, seaT, SeaFree(d.SNode[s]), out double km, out double fac, out byte road); if (!(land < lp)) continue;
                d.CS[n] = s; d.CD[n] = land; d.CK[n] = km; d.CF[n] = fac; d.CR[n] = road; n++;
            }
        }
        void Drop(int k) { n--; d.CS[k] = d.CS[n]; d.CD[k] = d.CD[n]; d.CK[k] = d.CK[n]; d.CF[k] = d.CF[n]; d.CR[k] = d.CR[n]; }
        Fill(); if (n == 0) return 0;
        d.Look.Begin(d.Gk[ni], m, d.Gd.RefPrice * r.PriceLevel); var gone = new HashSet<int>();
        for (int guard = 0; guard < RolloverGuardMax && n > 0; guard++)
        {
            int a = -1; double best = double.MaxValue, next = double.MaxValue;
            for (int k = 0; k < n; k++) { double v = d.CD[k]; if (v < best || (v == best && d.CS[k] < d.CS[a])) { next = best; best = v; a = k; } else if (v < next) next = v; }
            int s = d.CS[a], sn = d.SNode[s], ix = t * d.Tc + sn; var ms = d.Mkt[sn]; bool sea = d.CR[a] == RoadSea;
            double top = Math.Max(Math.Min(lp, next), d.SPrice[s]), rpS = RefGold(d.Gd, d.Tr[sn].r, d.Ex[d.Tr[sn].nation]);
            double useT = 0, useS = 0, room = double.PositiveInfinity;
            if (sea) { double km = DrSeaKm(d.Ks, sn, t, ix); useT = Transport.SailTimeOf(d.Wg, km, d.SeaWait[t], c); useS = Transport.SailTimeOf(d.Wg, km, d.SeaWait[sn], c); room = Math.Min(SeaRoom(d.CapLeft[t] - d.SeaUse[t], useT), SeaRoom(d.CapLeft[sn] - d.SeaUse[sn], useS)); }
            double have = m.Stock + got, q = 0, pay = 0; bool needOut = false, cut = false;
            for (int pass = 0; pass < 2; pass++)
            {
                double u = pass == 0 ? top : best; if (pass == 1 && !(u < top)) break;
                A1Read(m, rpT, Math.Min(u, lp), c.PriceElasticity, d.Pr, d.St, t * d.Gc + d.G, ex, cn, ref cnt, out double root, out double made);
                double need = m.TargetStock + want * root - made, x = Math.Max(0, need - have), y = Math.Max(0, SellSide(ms, u, rpS, d.Left[s]) - d.Took[s]);
                pay = DrPay(d, t, ni, s, duty, d.CK[a], d.CR[a], u / d.CF[a]); double qY = Math.Min(Math.Min(y, bud / Math.Max(1e-12, pay)), room); cut = false;
                if (x > 1e-12 && qY > 1e-12) { double stop = d.Look.StockAt(have, need, pay); if (stop < need) { cut = true; x = Math.Max(0, stop - have); } }
                q = Math.Min(x, qY); needOut = !(x > 1e-12); if (q > 1e-12 || !cut) break;
            }
            if (!(q > 1e-12)) { if (needOut || !(bud > 1e-12)) break; if (!(SellSide(ms, top, rpS, d.Left[s]) - d.Took[s] > 1e-12) && SellSide(ms, lp, rpS, d.Left[s]) - d.Took[s] > 1e-12) second = true; gone.Add(s); Drop(a); continue; }
            got += q; paid += q * pay; bud -= q * pay; d.Spent[t] += q * pay; d.Took[s] += q; if (sea) { d.SeaUse[t] += useT * q; d.SeaUse[sn] += useS * q; }
            if (sea && (!SeaFree(t) || !SeaFree(sn) || q >= room)) { if (cut) gone.Add(s); if (q >= room) { if (SeaRoom(d.CapLeft[t] - d.SeaUse[t], useT) <= 1e-12) d.SeaUse[t] = d.CapLeft[t]; if (SeaRoom(d.CapLeft[sn] - d.SeaUse[sn], useS) <= 1e-12) d.SeaUse[sn] = d.CapLeft[sn]; } Fill(); for (int k = n - 1; k >= 0; k--) if (gone.Contains(d.CS[k])) Drop(k); continue; }
            if (cut || !(d.Left[s] - d.Took[s] > 1e-12)) { gone.Add(s); Drop(a); }
        }
        return got;
    }

    /// <summary>財の終わり：死んだ行の在った財だけ、売り手の余り・本物の荷・影の買いを国ごと（州の名 *）と州ごとに足す（州の行を書くのは、その年に引かれた州だけ・和は売り手だった月の全部）。Displaced＝影の買いのうち、本物の買い手が買った後の残りを超えた分（＝本物の荷を押しのける量）。</summary>
    private static void DrGoodEnd(DrAcc d)
    {
        if (!d.GoodDead) return;
        for (int s = 0; s < d.Sn; s++)
        {
            int sn = d.SNode[s]; var r = d.Tr[sn].r; var w = d.Nations[d.Tr[sn].nation].World;
            for (int k = 0; k < 2; k++)
            {
                var key = (w, k == 0 ? null : r, d.G); if (!d.Draws.TryGetValue(key, out var x)) d.Draws[key] = x = new DrAcc.Draw { W = w, R = key.Item2, G = d.G };
                x.Months++; if (d.Took[s] > 0) x.TookMonths++; x.Surplus += d.SStock[s]; x.RealOut += d.SStock[s] - d.Left[s]; x.Took += d.Took[s]; x.Displaced += Math.Max(0, d.Took[s] - d.Left[s]);
                x.Sold += d.Mkt[sn].LastSold; x.Short += d.Mkt[sn].LastShortage; x.Fill += d.Fill[sn]; x.Fam += d.Fam[sn];
            }
        }
    }

    /// <summary>（丙）成約 1 本：単価を決めた 2 番目の売り手の売る量が 0 だったか。〈今の単価で 0〉と〈買い手の値段まで上げても 0＝どの単価でも売れない〉の 2 つ。
    /// 後の方は、どの単価でも売れない売り手を全て外した時の 2 番目の着値で読み直した単価と比べる（量は同じと置く・先読みが切った成約は単価が別の式で決まるので比べない）。</summary>
    private static void DrDeal(DrAcc d, int t, int ni, double lp, double duty, bool seaT, int bestPos, int candN, int[] candS, double[] candD, double[] candF, int pendN, int[] pendS, double[] pendLB, double second, double unit, double qty, double recv, bool cut)
    {
        var x = d.Secs[d.G] ??= new DrAcc.Sec(); double rf = qty * Catalog.RefPrices[d.G]; x.Deals++; x.Ref += rf;
        int b = candS[bestPos]; double chk = DrLanded(d, t, ni, b, duty, seaT, SeaOpen(d.CapLeft[d.SNode[b]], d.Wg), out _, out _, out _); d.AuditN++; if (chk != candD[bestPos]) d.AuditBad++;
        if (!(second < lp)) return;
        x.SecRef += rf; int two = -1;
        for (int k = 0; k < candN; k++) if (k != bestPos && candD[k] == second && (two < 0 || candS[k] < two)) two = candS[k];
        if (two < 0) { x.Missing++; return; }
        double Can(int s, double u) { int sn = d.SNode[s]; return SellSide(d.Mkt[sn], u, RefGold(d.Gd, d.Tr[sn].r, d.Ex[d.Tr[sn].nation]), d.Left[s]); }
        if (!(Can(two, unit) > 1e-12)) x.ZeroUnitRef += rf;
        if (Can(two, lp) > 1e-12) return;
        x.ZeroLpDeals++; x.ZeroLpRef += rf; var m2 = d.Mkt[d.SNode[two]]; if (!(m2.LastProduced + m2.LastImport > 0)) x.IdleRef += rf;
        if (cut) { x.CutRef += rf; return; }
        double alt = lp;
        for (int k = 0; k < candN; k++) if (k != bestPos && candD[k] < alt && Can(candS[k], lp) > 1e-12) alt = candD[k];
        for (int k = 0; k < pendN; k++)
        {
            int s = pendS[k]; if (!(pendLB[k] < alt) || !(d.Left[s] > 1e-12) || !(Can(s, lp) > 1e-12)) continue;
            double land = DrLanded(d, t, ni, s, duty, seaT, SeaOpen(d.CapLeft[d.SNode[s]], d.Wg), out _, out _, out _); if (land < alt) alt = land;
        }
        x.Got += qty * recv; x.Alt += qty * Math.Max(alt, d.SPrice[b]) / candF[bestPos];
    }

    /// <summary>清算の終わり：国ごとの飢えの死と届かなかった食を、米の市場の様子で分けて足す。</summary>
    private static void DrClose(DrAcc d)
    {
        for (int t = 0; t < d.Tc; t++)
        {
            var w = d.Nations[d.Tr[t].nation].World; if (!d.Sums.TryGetValue(w, out var x)) d.Sums[w] = x = new DrAcc.Sum { W = w };
            var m = d.Tr[t].r.Markets[Catalog.RiceId]; double fam = d.Fam[t], un = d.Unmet[t]; int f = d.FlagRice[t];
            bool dead = m.LastDemand < Market.DeadEps && m.LastShortage > 0; if (d.October) { x.OctRegions++; if (dead) x.OctDead++; }
            x.RegMonths++; x.Fam += fam; x.Unmet += un; if ((d.FlagAny[t] & DrAcc.BothBit) != 0) { x.FamAnyBoth += fam; x.UnmetAnyBoth += un; }
            if (!dead) continue;
            x.DeadMonths++; x.FamDead += fam; x.UnmetDead += un; x.DeadShort += m.LastShortage; if (f != 0) x.EvalMonths++;
            if ((f & DrAcc.NoSellerBit) != 0) x.FamNoSeller += fam; if ((f & DrAcc.NoOtherBit) != 0) x.FamNoOther += fam; if ((f & DrAcc.MinBit) != 0) x.FamMin += fam;
            if ((f & DrAcc.AvgBit) != 0) { x.FamAvg += fam; x.UnmetAvg += un; }
            if ((f & DrAcc.LpBit) != 0) { x.FamLp += fam; x.UnmetLp += un; }
            if ((f & DrAcc.BothBit) != 0) { x.FamBoth += fam; x.UnmetBoth += un; }
            if ((f & DrAcc.StapleBit) != 0) x.FamStaple += fam; if ((f & DrAcc.NoStapleBit) != 0) x.FamNoStaple += fam; if ((f & DrAcc.SecondBit) != 0) x.FamSecond += fam;
            if ((f & DrAcc.PayAvgBit) != 0) x.FamPayAvg += fam; if ((f & DrAcc.PayStapleBit) != 0) x.FamPayStaple += fam;
            if ((f & DrAcc.TookBit) != 0) { x.FamTook += fam; if ((f & DrAcc.AvgBit) != 0) x.FamTookAvg += fam; if ((f & DrAcc.StapleBit) != 0) x.FamTookStaple += fam; if ((f & DrAcc.PaidBit) != 0) x.FamTookPaid += fam; }
        }
        d.Nations = null!; d.Tr = null!; d.Mkt = null!;   // 清算の外へ世界を持ち出さない
    }
}

public static partial class Instruments
{
    internal const string DeadriceHeaderText = "year\tnation\tregion\tgood\tmonths\tnoSeller\tnoOther\tcheaperThanStuck\tcheaperThanAvg\tcheaperThanMin\tcheaperBoth\tbudget0\tshortQty\twantQty\ttookQty\ttookMonths\tpricedMonths\tlandedSell\tlandedRaw\totherAvg\totherMin\tstuck\tfoodFill\tfamineK\tfamineAvgK\tfamineBothK\tunmetFood\ttopSeller\ttopSellerShare\tcheaperThanStaple\tpayCheaperThanAvg\totherStaple\taskPay\tfamineStapleK\tfamineTookK\tfamineTookStapleK\tfamineSecondK\tfaminePayAvgK";
    internal const string DeaddrawHeaderText = "year\tnation\tregion\tgood\tsellerMonths\ttookMonths\tsurplus\trealOut\ttook\tdisplaced\tsold\tshortQty\tfoodFill\tfamineK";
    internal const string DeadsecondHeaderText = "year\tgood\tdeals\trefQty\tsecondRef\tzeroAtUnitRef\tzeroAtAnyRef\tidleRef\tcutRef\tgot\talt\tzeroDeals\tmissing";
    internal const string DeadsumHeaderText = "year\tnation\tregionMonths\tdeadMonths\tevalMonths\tfamineK\tfamDead\tfamNoSeller\tfamNoOther\tfamCheapAvg\tfamCheapMin\tfamCheapStuck\tfamBoth\tfamAnyBoth\tunmet\tunmetDead\tunmetCheapAvg\tunmetCheapStuck\tunmetBoth\tunmetAnyBoth\tdeadShort\tauditDeals\tauditBad\tfamCheapStaple\tfamTook\tfamTookCheapAvg\tfamTookCheapStaple\tfamTookPaidStaple\tfamSecondStaple\tfamPayAvg\tfamPayStaple\tfamNoStaple\toctRegions\toctDead";
    static bool DrWanted => Wants("deadrice_s") || Wants("deaddraw_s") || Wants("deadsecond_s") || Wants("deadsum_s");
    static readonly ConditionalWeakTable<InternationalMarket, InternationalMarket.DrAcc> DrAccs = new();
    static readonly ConditionalWeakTable<Region, StrongBox<double>> DrFamines = new();
    sealed class DrSink { public System.IO.StreamWriter? WDead, WDraw, WSec, WSum; }
    static readonly ConditionalWeakTable<MultiNationSim, DrSink> DrSinks = new();
    internal static string DrName(World w) => NameOf(w);

    /// <summary>清算の頭：4 表のどれも選ばれていなければ null。開幕の前の助走も null。</summary>
    internal static InternationalMarket.DrAcc? DrBegin(InternationalMarket m, IReadOnlyList<Simulation> nations)
        => On && nations.Count > 0 && !nations[0].World.WarmupFrozen && DrWanted ? DrAccs.GetValue(m, _ => new InternationalMarket.DrAcc()) : null;
    internal static InternationalMarket.DrAcc? DrSnapshot(InternationalMarket m) => DrAccs.TryGetValue(m, out var a) ? a : null;

    /// <summary>飢えの死（千人）：その月の人口の歩の中から州へ足し、その月の清算の頭で取り出す（食べた月と清算の月が同じ）。</summary>
    internal static void DrFamine(World w, Region r, double d) { if (!w.WarmupFrozen && DrWanted) DrFamines.GetValue(r, _ => new StrongBox<double>()).Value += d; }
    internal static double DrFamineTake(Region r) { if (!DrFamines.TryGetValue(r, out var b)) return 0; double v = b.Value; b.Value = 0; return v; }

    static void DeadriceTable(MultiNationSim sim, ulong seed, int q)
    {
        if (q % Calendar.QuartersPerYear != Calendar.QuartersPerYear - 1 || !DrAccs.TryGetValue(sim.Market, out var a) || !a.Any) return;
        var sk = DrSinks.GetValue(sim, _ => new DrSink()); string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string F(double v) => double.IsNaN(v) ? "nan" : v.ToString("G6", System.Globalization.CultureInfo.InvariantCulture); string y = I(a.Year);
        if (Wants("deadrice_s"))
        {
            if (sk.WDead is null) { sk.WDead = Open("deadrice", seed); sk.WDead.WriteLine(DeadriceHeaderText); }
            foreach (var x in a.Deads.Values)
            {
                string top = "-"; double tv = 0, all = 0; foreach (var (n, v) in x.By) { all += v; if (v > tv) { tv = v; top = n; } }
                double P(double v) => x.PricedQ > 0 ? v / x.PricedQ : double.NaN;
                sk.WDead.WriteLine(string.Join('\t', y, NameOf(x.W), x.R.Name, Catalog.Goods[x.G].Name, I(x.Months), I(x.NoSeller), I(x.NoOther), I(x.CheapLp), I(x.CheapAvg), I(x.CheapMin), I(x.Both), I(x.Budget0), F(x.Short), F(x.Want), F(x.Took), I(x.TookMonths), I(x.Priced),
                    F(P(x.Sell)), F(P(x.Raw)), F(P(x.Avg)), F(P(x.Min)), F(P(x.Stuck)), F(x.Fill / x.Months), F(x.Fam), F(x.FamAvg), F(x.FamBoth), F(x.Unmet), top, F(all > 0 ? tv / all : double.NaN), I(x.CheapStaple), I(x.CheapPay), F(x.StapleQ > 0 ? x.Staple / x.StapleQ : double.NaN), F(P(x.Pay)), F(x.FamStaple), F(x.FamTook), F(x.FamTookStaple), F(x.FamSecond), F(x.FamPayAvg)));
            }
        }
        if (Wants("deaddraw_s"))
        {
            if (sk.WDraw is null) { sk.WDraw = Open("deaddraw", seed); sk.WDraw.WriteLine(DeaddrawHeaderText); }
            foreach (var x in a.Draws.Values) if (x.R is null || x.TookMonths > 0) sk.WDraw.WriteLine(string.Join('\t', y, NameOf(x.W), x.R?.Name ?? "*", Catalog.Goods[x.G].Name, I(x.Months), I(x.TookMonths), F(x.Surplus), F(x.RealOut), F(x.Took), F(x.Displaced), F(x.Sold), F(x.Short), F(x.Fill / x.Months), F(x.Fam)));
        }
        if (Wants("deadsecond_s"))
        {
            if (sk.WSec is null) { sk.WSec = Open("deadsecond", seed); sk.WSec.WriteLine(DeadsecondHeaderText); }
            for (int g = 0; g < a.Secs.Length; g++) if (a.Secs[g] is { } x) sk.WSec.WriteLine(string.Join('\t', y, Catalog.Goods[g].Name, I(x.Deals), F(x.Ref), F(x.SecRef), F(x.ZeroUnitRef), F(x.ZeroLpRef), F(x.IdleRef), F(x.CutRef), F(x.Got), F(x.Alt), I(x.ZeroLpDeals), I(x.Missing)));
        }
        if (Wants("deadsum_s"))
        {
            if (sk.WSum is null) { sk.WSum = Open("deadsum", seed); sk.WSum.WriteLine(DeadsumHeaderText); }
            bool first = true;   // 突き合わせの数は世界で 1 つ＝年の最初の行だけに書く
            foreach (var x in a.Sums.Values)
            {
                sk.WSum.WriteLine(string.Join('\t', y, NameOf(x.W), I(x.RegMonths), I(x.DeadMonths), I(x.EvalMonths), F(x.Fam), F(x.FamDead), F(x.FamNoSeller), F(x.FamNoOther), F(x.FamAvg), F(x.FamMin), F(x.FamLp), F(x.FamBoth), F(x.FamAnyBoth),
                    F(x.Unmet), F(x.UnmetDead), F(x.UnmetAvg), F(x.UnmetLp), F(x.UnmetBoth), F(x.UnmetAnyBoth), F(x.DeadShort), I(first ? a.AuditN : 0), I(first ? a.AuditBad : 0), F(x.FamStaple), F(x.FamTook), F(x.FamTookAvg), F(x.FamTookStaple), F(x.FamTookPaid), F(x.FamSecond), F(x.FamPayAvg), F(x.FamPayStaple), F(x.FamNoStaple), I(x.OctRegions), I(x.OctDead))); first = false;
            }
        }
        a.YearReset();
    }
    static void DeadriceClose(MultiNationSim sim) { if (DrSinks.TryGetValue(sim, out var sk)) { sk.WDead?.Dispose(); sk.WDraw?.Dispose(); sk.WSec?.Dispose(); sk.WSum?.Dispose(); sk.WDead = sk.WDraw = sk.WSec = sk.WSum = null; } }
}
