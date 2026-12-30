using TrEntry = (int nation, PriceOfBread.SimCore.Region r, double lat, double lon, double landKm, double cap, bool linked, double ownLat, double ownLon, bool seaOk);
namespace PriceOfBread.SimCore;

// 計器 capskip_s：海と陸の荷の突き合わせ（国×四半期の 1 行）。計器が成約の道と重さから自分で足し、海の容量も盤面から自分で組む。本体の残りと潜在量は、清算の終わりに比べる相手として読むだけ。
// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（置き場は計器の ConditionalWeakTable）。
// 重さの列（四半期の全ての清算の和・買い手の国）：seaWeight＝海の道の成約・landWeight＝陸の道の成約・seaToLandWeight＝陸のうち、海が使えずに陸の着値で入れ直した成約。
// 四半期の最初の清算だけの列：seaCapSailTime＝海の容量の和（帆船の時間＝重さ×月。重さの列とは割れない）・seaCutSellerWeight／seaCutBuyerWeight＝海で通らずに潜在量へ立てた重さ（売り手の国／買い手の国・休眠の倍を含む）。
// 突き合わせの列（その国の州の中の最大・四半期の全ての清算の最大。正しければ 0 か丸めの大きさ）：
//   seaCapOverMaxShare＝(海の成約の帆船の時間−海の容量)÷海の容量・seaLeftErrMaxShare＝|本体の残り−(容量−海の成約)|÷海の容量・
//   landPotErrMaxShare／landHaulErrMaxShare＝|本体の陸の潜在量／陸の運び−計器の和|÷計器の和・seaPotShortMaxShare＝(計器の海の成約−本体の海の潜在量)÷計器の海の成約・
//   seaHaulErrMaxShare（右端）＝|本体の海の運び−計器の和|÷計器の和（通った荷は計器が道の表から引いた km、通らなかった荷は本体が渡す km）。
// 数の列：seaDeals・landDeals＝成約の数（買い手の国）・seaDealsNoRoom＝両端のどちらかで、海の容量が 0 か、すでに容量の 1e-9 倍を超えて使い過ぎているのに海の道だった成約（正しければ 0・残りがほぼ 0 の時の成約は数えない＝容量の超えは seaCapOverMaxShare と seaLeftErrMaxShare が主）・landDealsSeaZero＝両端のどちらかの海の残りが無い（容量の 1e-9 倍まで）時の陸の成約。
public static partial class Instruments
{
    internal const string CapskipHeaderText = "quarter\tyear\tnation\tseaCapSailTime\tseaWeight\tlandWeight\tseaToLandWeight\tseaCutSellerWeight\tseaCutBuyerWeight\t"
        + "seaCapOverMaxShare\tseaLeftErrMaxShare\tlandPotErrMaxShare\tlandHaulErrMaxShare\tseaPotShortMaxShare\tseaDeals\tlandDeals\tseaDealsNoRoom\tlandDealsSeaZero\tseaHaulErrMaxShare";

    internal const int CkSeaCap = 0, CkSeaW = 1, CkLandW = 2, CkToLandW = 3, CkCutSeller = 4, CkCutBuyer = 5, CkCapOver = 6, CkLeftErr = 7, CkLandErr = 8, CkHaulErr = 9, CkSeaShort = 10,
        CkSeaDeals = 11, CkLandDeals = 12, CkNoRoom = 13, CkLandSeaZero = 14, CkSeaHaulErr = 15, CkLen = 16;

    sealed class CkWorld { public double[]? Q; }
    sealed class CkSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, CkWorld> CkWorlds = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, CkSink> CkSinks = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<InternationalMarket, SeaLandAcc> SeaLandAccs = new();

    /// <summary>試験の読み口：国の列の和（無ければ null）。</summary>
    internal static double[]? CapskipPeek(World w) => CkWorlds.TryGetValue(w, out var s) ? s.Q : null;

    /// <summary>清算 1 回の計器の側の台帳（州の番号＝清算の州の並び）。</summary>
    internal sealed class SeaLandAcc
    {
        IReadOnlyList<Simulation> nations = []; TrEntry[] tr = []; int tc; bool first;
        double[] cap = [], sea = [], seaMul = [], land = [], haul = [], seaHaul = [], portHalf = [];   // sea＝海の成約の帆船の時間・seaMul＝海の成約の重さ・seaHaul＝海の運び・portHalf＝重さ 1 の港の待ち（片端・月）
        internal void Begin(IReadOnlyList<Simulation> ns, TrEntry[] t, int n, bool f)
        {
            nations = ns; tr = t; tc = n; first = f;
            if (cap.Length < n) { cap = new double[n]; sea = new double[n]; seaMul = new double[n]; land = new double[n]; haul = new double[n]; seaHaul = new double[n]; portHalf = new double[n]; }
            Array.Clear(sea); Array.Clear(seaMul); Array.Clear(land); Array.Clear(haul); Array.Clear(seaHaul);
            for (int i = 0, k = 0; i < ns.Count; i++)
            {
                var w = ns[i].World; var c = w.Coef; double time = 0; int nr = 0;   // 港の凍った州は船を使わない
                foreach (var r in w.Regions) if (!r.LastPortFrozen) { nr++; time += ShipInsTimeOf(r, c); }
                double power = w.ShipCapacity * ShipInsMix(w);
                foreach (var r in w.Regions)
                {
                    double share = time > 1e-9 ? ShipInsTimeOf(r, c) / time : 1.0 / nr;
                    cap[k] = r.LastPortFrozen ? 0.0 : power * share;
                    double p = r.LastTradePotential, left = p > 0 ? (p > r.PortCapacity ? p - Math.Max(0, r.PortCapacity) : 0.0) / p : r.PortCapacity > 0 ? 0.0 : 1.0;
                    portHalf[k] = left * c.ShipSailPortMonths / 2;
                    if (f) Of(k)[CkSeaCap] += cap[k];
                    k++;
                }
            }
        }
        double[] Of(int t) { var s = CkWorlds.GetValue(nations[tr[t].nation].World, _ => new CkWorld()); return s.Q ??= new double[CkLen]; }
        /// <summary>成約 1 件：<paramref name="rt"/>＝経路の分解（実の km は計器が道の表から引いた物）・<paramref name="wt"/>＝重さ・<paramref name="mult"/>＝休眠の探しの倍・<paramref name="replaced"/>＝海が使えずに陸の着値で入れ直した候補か。</summary>
        internal void Deal(int buyer, int seller, in TrRoute rt, double wt, double mult, bool replaced)
        {
            var q = Of(buyer);
            if (rt.Sea)
            {
                q[CkSeaW] += wt; q[CkSeaDeals]++; if (Over(buyer) || Over(seller)) q[CkNoRoom]++;
                double legHalf = rt.RealSeaKm / nations[tr[buyer].nation].World.Coef.ShipSailKmPerMonth / 2;
                sea[buyer] += wt * (legHalf + portHalf[buyer]); sea[seller] += wt * (legHalf + portHalf[seller]);
                seaHaul[buyer] += wt * mult * rt.RealSeaKm / 2; seaHaul[seller] += wt * mult * rt.RealSeaKm / 2; seaMul[buyer] += wt * mult; seaMul[seller] += wt * mult;
                if (!tr[buyer].r.IsPort) { land[buyer] += wt * mult; haul[buyer] += wt * mult * rt.RealLandBuyerKm; }
                if (!tr[seller].r.IsPort) { land[seller] += wt * mult; haul[seller] += wt * mult * rt.RealLandSellerKm; }
            }
            else
            {
                q[CkLandW] += wt; q[CkLandDeals]++; if (Empty(buyer) || Empty(seller)) q[CkLandSeaZero]++; if (replaced) q[CkToLandW] += wt;
                land[buyer] += wt * mult; land[seller] += wt * mult; haul[buyer] += wt * mult * rt.RealLandBuyerKm; haul[seller] += wt * mult * rt.RealLandSellerKm;
            }
        }
        bool Empty(int t) => cap[t] - sea[t] <= 1e-9 * cap[t];
        bool Over(int t) => !(cap[t] > 0) || cap[t] - sea[t] < -1e-9 * cap[t];
        internal void SellerCut(int t, double wt, double km) { Of(t)[CkCutSeller] += wt; seaHaul[t] += wt * km / 2; }
        internal void BuyerCut(int t, double wt, double km) { Of(t)[CkCutBuyer] += wt; seaHaul[t] += wt * km / 2; }
        /// <summary>清算の終わり：本体の海の残り・海と陸の潜在量・陸の運びと突き合わせる（潜在量は四半期の最初の清算だけ）。</summary>
        internal void End(double[] seaLeft, double[] seaPot, double[] seaRun, double[] landPot, double[] landHaul)
        {
            static void Max(double[] q, int k, double v) { if (!(v <= q[k])) q[k] = v; }   // 否定形＝NaN も残す
            static double Rel(double a, double b) => Math.Abs(a - b) / Math.Max(Math.Abs(b), 1e-9);
            for (int t = 0; t < tc; t++)
            {
                var q = Of(t); double c0 = Math.Max(cap[t], 1e-9);
                Max(q, CkCapOver, (sea[t] - cap[t]) / c0);
                Max(q, CkLeftErr, Math.Abs(seaLeft[t] - (cap[t] - sea[t])) / c0);
                if (!first) continue;
                Max(q, CkLandErr, Rel(landPot[t], land[t])); Max(q, CkHaulErr, Rel(landHaul[t], haul[t])); Max(q, CkSeaHaulErr, Rel(seaRun[t], seaHaul[t]));
                Max(q, CkSeaShort, (seaMul[t] - seaPot[t]) / Math.Max(seaMul[t], 1e-9));
            }
            nations = []; tr = [];
        }
    }

    /// <summary>清算の頭：capskip_s を書く走りなら台帳を返す（それ以外・助走の間は null）。</summary>
    internal static SeaLandAcc? SeaLandBegin(InternationalMarket m, IReadOnlyList<Simulation> nations, TrEntry[] tr, int tc, bool first)
    {
        if (!On || !Tg.Capskip || nations.Count == 0 || nations[0].World.WarmupFrozen) return null;
        var a = SeaLandAccs.GetValue(m, _ => new SeaLandAcc()); a.Begin(nations, tr, tc, first); return a;
    }

    /// <summary>四半期の末：清算に居た国の 1 行。書いたら 0 へ戻す。</summary>
    static void CapskipTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Capskip) return;   // 書く表が選ばれていなければ置き場（CkSinks）を作らない
        var ck = CkSinks.GetValue(sim, _ => new CkSink());
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!CkWorlds.TryGetValue(w, out var s) || s.Q is not { } a) continue;
            if (Wants("capskip_s"))
            {
                if (ck.W is null) { ck.W = Open("capskip", seed); ck.W.WriteLine(CapskipHeaderText); }
                var cols = new List<string>(3 + CkLen) { I(q), I(w.Year), NameOf(w) };
                for (int k = 0; k < CkLen; k++) cols.Add(F(a[k]));
                ck.W.WriteLine(string.Join('\t', cols));
            }
            System.Array.Clear(a);
        }
    }

    static void CapskipClose(MultiNationSim sim) { if (CkSinks.TryGetValue(sim, out var s)) { s.W?.Dispose(); s.W = null; } }
}
