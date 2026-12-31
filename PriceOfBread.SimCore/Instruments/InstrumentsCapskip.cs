using TrEntry = (int nation, PriceOfBread.SimCore.Region r, double lat, double lon, double landKm, int pool, bool linked, double ownLat, double ownLon, bool seaOk);
namespace PriceOfBread.SimCore;

// 計器 capskip_s：海と陸の荷の突き合わせ（国×四半期の 1 行）。計器が成約の道と重さから自分で足し、国の海の容量も盤面から自分で組む。本体の残りと潜在量は、清算の終わりに比べる相手として読むだけ。
// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（置き場は計器の ConditionalWeakTable）。
// 重さの列（四半期の全ての清算の和・買い手の国）：seaWeight＝海の道の成約（海を自分で走る船は 0）・landWeight＝陸の道の成約・seaToLandWeight＝陸のうち、海が使えずに陸の着値で入れ直した成約。
// 四半期の最初の清算だけの列：seaCapSailTime＝国の海の容量＝船の力（帆船の時間＝重さ×月。重さの列とは割れない）・seaCutSellerWeight／seaCutBuyerWeight＝海で通らずに潜在量へ立てた重さ（売り手の国／買い手の国・休眠の倍を含む）。
// 突き合わせの列（四半期の全ての清算の最大。海の容量と残りは国で 1 つ＝国の値、陸と海の潜在量と運びはその国の州の中の最大。正しければ 0 か丸めの大きさ）：
//   seaCapOverMaxShare＝(海の成約の帆船の時間−海の容量)÷海の容量・seaLeftErrMaxShare＝|本体の残り−(容量−海の成約)|÷海の容量・
//   landPotErrMaxShare／landHaulErrMaxShare＝|本体の陸の潜在量／陸の運び−計器の和|÷計器の和・seaPotShortMaxShare＝(計器の海の成約−本体の海の潜在量)÷計器の海の成約・
//   seaHaulErrMaxShare（右端）＝|本体の海の運び−計器の和|÷計器の和（通った荷は計器が道の表から引いた km、通らなかった荷は本体が渡す km）。
// 数の列：seaDeals・landDeals＝成約の数（買い手の国）・seaDealsNoRoom＝両端のどちらかの国で、海の容量が 0（港の凍った州も 0）か、すでに容量の 1e-9 倍を超えて使い過ぎているのに海の道だった成約（正しければ 0・残りがほぼ 0 の時の成約は数えない＝容量の超えは seaCapOverMaxShare と seaLeftErrMaxShare が主）・landDealsSeaZero＝両端のどちらかの海の残りが無い（容量の 1e-9 倍まで）時の陸の成約。
// 右端の 16 列（線 fx/shipshare）：seaUsedSailTime＝四半期の最初の清算で使った船の時間（seaCapSailTime と同じ単位）・seaSpentClearings＝船の力が在るのに国の残りが尽きて終わった清算の数（四半期に 3 回まで）・
//   seaPassBuyerWeight／seaPassSellerWeight＝最初の清算の海の成約の重さ（買い手の国／売り手の国・休眠の倍を掛ける＝seaCut〜 と同じ数え方。seaWeight は 3 回の清算の和で倍を掛けないので、seaCut〜 とは割れない）・
//   財の組 3 つ（staple＝主食の全部〔主食の段か穀物の連なり〕・cheapStaple＝野菜・ジャガイモ・トウモロコシ・material＝石炭・木・鉄鉱石・製材・硝石・銅鉱・石灰石）の、通った重さ（Pass）と通らなかった重さ（Cut）を、買い手の国と売り手の国で。
//   通らない割合＝Cut÷(Pass＋Cut)。2 つの側は別々に読む（足すと国内の荷を 2 度数える）。
// 右端の 7 列（線 fx/shipmarket・四半期の全ての清算の和・買い手の国・隻）：外国から来た商船（帆船と汽船）を、海の道 merchantShipSeaQty・陸の道 merchantShipLandQty・海の道の内で買い手の州が内陸の物 merchantShipSeaInlandQty に分ける。
//   navalShipForeignQty＝外国から来た軍艦の類（軍艦・装甲艦・弩級戦艦）・shipSeaSpentSeaQty と shipSeaSpentLandQty＝買い手の国の海の残りが（容量の 1e-9 倍まで）無い時の成約で外国から届いた船（5 財）を、海の道と陸の道で。
//   shipSeaPotentialWeight＝海の潜在量の内、船（5 財）という荷の重さ（通った分は両端・通らなかった分は立てた端。最初の清算だけ・休眠の倍を含む）。船が海を自分で走る今の決まりでは 0（基準の木とだけ比べる）。
// 右端の 5 列（線 fx/freightcost・四半期の 3 回の清算の和・倍は掛けない＝実の荷）：seaCapAllSailTime＝国の海の容量・seaUsedAllSailTime＝使った船の時間・seaWantAllSailTime＝通った荷と通らなかった荷の、国の州の端の時間の和（÷seaCapAllSailTime＝船の詰まり）・
//   seaCutBuyerAllWeight／seaCutSellerAllWeight＝通らなかった重さ（買い手の国／売り手の国）。この 5 列の通らなかった分は、本体の潜在量と同じ物＝両端のどちらの国の船も尽きた荷。
//   今までの重さの列（seaCut〜・seaPass〜・財の組）は、前の木と同じ数え方のまま（休眠の倍を込める）＝腕の木どうしで比べる列で、本体の潜在量とは別の数え方。
// 右端の 8 列（線 fx/shipbuy3・3 回の清算の和・倍は掛けない・買い手の国）：seaCutOneFleetWeight＝両端のどちらかの国に船が残るのに海で通らなかった重さ（残りは計器が自分で数える＝容量の 1e-9 倍までは無いと読む。凍った港は除く・正しければ 0）・
//   needHomePassWeight／needHomeCutWeight／needImportPassWeight／needImportCutWeight＝主食と材料の組の、国内の海の荷と外国からの海の荷の、通った重さと通らなかった重さ（通らなかった分は、行の中で立てた時の量＝締める前）・
//   seaWantSteadySailTime／seaWantTurnSailTime／seaWantWokenSailTime＝望んだ海の荷の両端の時間の和を、買い手の行の訳で分けた物（通らなかった分の港の待ちは、両端とも買い手の港の値で代える。毎月続く行／4 四半期に 1 回の番で探した行／海で通らなかった州が番でなくても探した行）。
public static partial class Instruments
{
    internal const string CapskipHeaderText = "quarter\tyear\tnation\tseaCapSailTime\tseaWeight\tlandWeight\tseaToLandWeight\tseaCutSellerWeight\tseaCutBuyerWeight\t"
        + "seaCapOverMaxShare\tseaLeftErrMaxShare\tlandPotErrMaxShare\tlandHaulErrMaxShare\tseaPotShortMaxShare\tseaDeals\tlandDeals\tseaDealsNoRoom\tlandDealsSeaZero\tseaHaulErrMaxShare\t"
        + "seaUsedSailTime\tseaSpentClearings\tseaPassBuyerWeight\tseaPassSellerWeight\tstaplePassBuyerWeight\tstaplePassSellerWeight\tstapleCutBuyerWeight\tstapleCutSellerWeight\t"
        + "cheapStaplePassBuyerWeight\tcheapStaplePassSellerWeight\tcheapStapleCutBuyerWeight\tcheapStapleCutSellerWeight\tmaterialPassBuyerWeight\tmaterialPassSellerWeight\tmaterialCutBuyerWeight\tmaterialCutSellerWeight\t"
        + "merchantShipSeaQty\tmerchantShipLandQty\tmerchantShipSeaInlandQty\tnavalShipForeignQty\tshipSeaSpentSeaQty\tshipSeaSpentLandQty\tshipSeaPotentialWeight\t"
        + "seaCapAllSailTime\tseaUsedAllSailTime\tseaWantAllSailTime\tseaCutBuyerAllWeight\tseaCutSellerAllWeight\t"
        + "seaCutOneFleetWeight\tneedHomePassWeight\tneedHomeCutWeight\tneedImportPassWeight\tneedImportCutWeight\tseaWantSteadySailTime\tseaWantTurnSailTime\tseaWantWokenSailTime";

    internal const int CkSeaCap = 0, CkSeaW = 1, CkLandW = 2, CkToLandW = 3, CkCutSeller = 4, CkCutBuyer = 5, CkCapOver = 6, CkLeftErr = 7, CkLandErr = 8, CkHaulErr = 9, CkSeaShort = 10,
        CkSeaDeals = 11, CkLandDeals = 12, CkNoRoom = 13, CkLandSeaZero = 14, CkSeaHaulErr = 15,
        CkUsed = 16, CkSpent = 17, CkPassB = 18, CkPassS = 19, CkSet = 20, CkSets = 3, CkShipSea = CkSet + 4 * CkSets, CkShipLand = CkShipSea + 1, CkShipInland = CkShipSea + 2, CkNaval = CkShipSea + 3, CkSpentSea = CkShipSea + 4, CkSpentLand = CkShipSea + 5, CkShipPot = CkShipSea + 6, CkCapAll = CkShipSea + 7, CkUsedAll = CkCapAll + 1, CkWantAll = CkCapAll + 2, CkCutBAll = CkCapAll + 3, CkCutSAll = CkCapAll + 4, CkOneFleet = CkCapAll + 5, CkNeed = CkCapAll + 6, CkKind = CkCapAll + 10, CkLen = CkCapAll + 13;   // CkSet＋4×組＋（0 通った・買い手の側／1 通った・売り手の側／2 通らない・買い手の側／3 通らない・売り手の側）

    sealed class CkWorld { public double[]? Q; }
    sealed class CkSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, CkWorld> CkWorlds = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, CkSink> CkSinks = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<InternationalMarket, SeaLandAcc> SeaLandAccs = new();

    /// <summary>試験の読み口：国の列の和（無ければ null）。</summary>
    internal static double[]? CapskipPeek(World w) => CkWorlds.TryGetValue(w, out var s) ? s.Q : null;

    /// <summary>清算 1 回の計器の側の台帳（州の番号＝清算の州の並び。cap と sea は国の番号・最後の 1 つは港の凍った州＝容量 0）。</summary>
    internal sealed class SeaLandAcc
    {
        IReadOnlyList<Simulation> nations = []; TrEntry[] tr = []; int tc; bool first; int kind; int[] sets = [];   // sets＝財の番号→組（1 主食の全部・2 安い主食・4 材料の和）
        double[] cap = [], sea = [], seaMul = [], land = [], haul = [], seaHaul = [], portHalf = [];   // sea＝海の成約の帆船の時間・seaMul＝海の成約の重さ・seaHaul＝海の運び・portHalf＝重さ 1 の港の待ち（片端・月）
        internal void Begin(IReadOnlyList<Simulation> ns, TrEntry[] t, int n, bool f)
        {
            nations = ns; tr = t; tc = n; first = f;
            var goods = ns[0].World.Region.Goods; int top = 0; foreach (var g in goods) top = Math.Max(top, g.Id + 1);
            if (sets.Length < top) { sets = new int[top]; foreach (var g in goods) sets[g.Id] = SetOf(g); }
            if (cap.Length < ns.Count + 1) { cap = new double[ns.Count + 1]; sea = new double[ns.Count + 1]; }
            if (land.Length < n) { seaMul = new double[n]; land = new double[n]; haul = new double[n]; seaHaul = new double[n]; portHalf = new double[n]; }
            Array.Clear(sea); cap[ns.Count] = 0; Array.Clear(seaMul); Array.Clear(land); Array.Clear(haul); Array.Clear(seaHaul);
            for (int i = 0, k = 0; i < ns.Count; i++)
            {
                var w = ns[i].World; var c = w.Coef; cap[i] = w.ShipCapacity * ShipInsMix(w) * Transport.CrewFill(w, c); if (w.Regions.Count > 0) { var q = Of(k); q[CkCapAll] += cap[i]; if (f) q[CkSeaCap] += cap[i]; }
                foreach (var r in w.Regions)
                {
                    double p = r.LastTradePotential, left = p > 0 ? (p > r.PortCapacity ? p - Math.Max(0, r.PortCapacity) : 0.0) / p : r.PortCapacity > 0 ? 0.0 : 1.0;
                    portHalf[k] = left * c.ShipSailPortMonths / 2;
                    k++;
                }
            }
        }
        internal static int SetOf(Good g) => (g.Tier == GoodTier.Staple || g.GrainChain ? 1 : 0) | (g.Id is Catalog.VegetableId or Catalog.PotatoId or Catalog.MaizeId ? 2 : 0)
            | (g.Id is Catalog.CoalId or Catalog.TimberId or Catalog.IronOreId or Catalog.LumberId or Catalog.SaltpeterId or Catalog.CopperOreId or Catalog.LimestoneId ? 4 : 0);
        void InSets(int t, int g, int side, double wt) { for (int s = sets[g], k = 0; s != 0; s >>= 1, k++) if ((s & 1) != 0) Of(t)[CkSet + 4 * k + side] += wt; }
        int Pool(int t) => tr[t].r.LastPortFrozen ? nations.Count : tr[t].nation;   // 港の凍った州は船を使わない
        double[] Of(int t) { var s = CkWorlds.GetValue(nations[tr[t].nation].World, _ => new CkWorld()); return s.Q ??= new double[CkLen]; }
        /// <summary>成約 1 件：<paramref name="rt"/>＝経路の分解（実の km は計器が道の表から引いた物）・<paramref name="wt"/>＝重さ・<paramref name="sw"/>＝海で運び手の船の力を使う重さ（自分で走る船は 0）・<paramref name="mult"/>＝休眠の探しの倍・<paramref name="replaced"/>＝海が使えずに陸の着値で入れ直した候補か。</summary>
        internal void Deal(int buyer, int seller, in TrRoute rt, double wt, double sw, double mult, bool replaced, int g)
        {
            var q = Of(buyer);
            if (IsShip(g)) Ship(q, buyer, seller, rt.Sea, wt, sw, mult, g);
            if (rt.Sea)
            {
                q[CkSeaW] += sw; q[CkSeaDeals]++; if (sw > 0 ? Frozen(buyer) || Frozen(seller) || Over(buyer) && Over(seller) : tr[buyer].r.LastPortFrozen || tr[seller].r.LastPortFrozen) q[CkNoRoom]++;   // 自分で走る船は残り 0 でも通る＝凍った港だけを数える
                if (first) { q[CkPassB] += sw * mult; Of(seller)[CkPassS] += sw * mult; InSets(buyer, g, 0, sw * mult); InSets(seller, g, 1, sw * mult); }
                double legHalf = rt.RealSeaKm / nations[tr[buyer].nation].World.Coef.ShipSailKmPerMonth / 2;
                double tB = sw * (legHalf + portHalf[buyer]), tS = sw * (legHalf + portHalf[seller]); q[CkKind + kind] += tB + tS; if ((sets[g] & 5) != 0) q[CkNeed + (tr[seller].nation == tr[buyer].nation ? 0 : 2)] += sw;
                if (Empty(seller)) { tB += tS; tS = 0; } else if (Empty(buyer)) { tS += tB; tB = 0; }   // 片方の国の船が尽きていれば、もう片方の国が両端の分を運ぶ（この成約の前の残りで読む）
                sea[Pool(buyer)] += tB; sea[Pool(seller)] += tS;
                seaHaul[buyer] += sw * rt.RealSeaKm / 2; seaHaul[seller] += sw * rt.RealSeaKm / 2; seaMul[buyer] += sw; seaMul[seller] += sw;   // 海の潜在量と海の運びに休眠の倍は掛からない
                if (!tr[buyer].r.IsPort) { land[buyer] += wt * mult; haul[buyer] += wt * mult * rt.RealLandBuyerKm; }
                if (!tr[seller].r.IsPort) { land[seller] += wt * mult; haul[seller] += wt * mult * rt.RealLandSellerKm; }
            }
            else
            {
                q[CkLandW] += wt; q[CkLandDeals]++; if (Empty(buyer) || Empty(seller)) q[CkLandSeaZero]++; if (replaced) q[CkToLandW] += wt;
                land[buyer] += wt * mult; land[seller] += wt * mult; haul[buyer] += wt * mult * rt.RealLandBuyerKm; haul[seller] += wt * mult * rt.RealLandSellerKm;
            }
        }
        static bool IsShip(int g) => IsNaval(g) || g is Catalog.SailingShipId or Catalog.SteamshipId;
        static bool IsNaval(int g) => g is Catalog.WarshipId or Catalog.IroncladId or Catalog.DreadnoughtId;
        void Ship(double[] q, int buyer, int seller, bool bySea, double wt, double sw, double mult, int g)
        {
            if (bySea && first) { q[CkShipPot] += sw * mult; Of(seller)[CkShipPot] += sw * mult; }
            int i = tr[buyer].nation; if (tr[seller].nation == i) return;
            double n = wt / Catalog.TransportWeight(g);
            if (IsNaval(g)) q[CkNaval] += n; else if (bySea) { q[CkShipSea] += n; if (!tr[buyer].r.IsPort) q[CkShipInland] += n; } else q[CkShipLand] += n;
            if (cap[i] - sea[i] <= 1e-9 * cap[i]) q[bySea ? CkSpentSea : CkSpentLand] += n;   // この成約の前の残り（港の凍った州も、国の残りで読む）
        }
        bool Frozen(int t) => tr[t].r.LastPortFrozen;
        /// <summary>買い手の行の訳（0 毎月続く・1 番・2 起こされた）。次の行まで有効。</summary>
        internal void Row(int k) => kind = k;
        /// <summary>通らなかった荷を 1 つ立てた時（締める前の重さ）。どちらかの国に船が残っていたかは、計器が自分で数えた残りで決める（本体の判定を読まない）。</summary>
        internal void Pick(int buyer, int seller, double wt, int g) { var q = Of(buyer); if (!Frozen(buyer) && !Frozen(seller) && !(Empty(buyer) && Empty(seller))) q[CkOneFleet] += wt; if ((sets[g] & 5) != 0) q[CkNeed + (tr[seller].nation == tr[buyer].nation ? 1 : 3)] += wt; }
        bool Empty(int t) { int p = Pool(t); return cap[p] - sea[p] <= 1e-9 * cap[p]; }
        bool Over(int t) { int p = Pool(t); return !(cap[p] > 0) || cap[p] - sea[p] < -1e-9 * cap[p]; }
        /// <summary>通らなかった荷：wt＝重さ・old＝今までの列へ足す重さ（休眠の倍を掛ける。四半期の最初の清算だけ）。</summary>
        internal void SellerCut(int t, double wt, double old, double km, int g) { Of(t)[CkCutSAll] += wt; seaHaul[t] += wt * km / 2; if (!first) return; Of(t)[CkCutSeller] += old; if (IsShip(g)) Of(t)[CkShipPot] += old; InSets(t, g, 3, old); }
        internal void BuyerCut(int t, double wt, double old, double km, int g) { var c = nations[tr[t].nation].World.Coef; Of(t)[CkCutBAll] += wt; Of(t)[CkKind + kind] += 2 * wt * (km / c.ShipSailKmPerMonth / 2 + portHalf[t]); seaHaul[t] += wt * km / 2; if (!first) return; Of(t)[CkCutBuyer] += old; if (IsShip(g)) Of(t)[CkShipPot] += old; InSets(t, g, 2, old); }
        /// <summary>清算の終わり：本体の海の残り・海と陸の潜在量・陸の運びと突き合わせる（陸は四半期の最初の清算だけ）。</summary>
        internal void End(double[] seaLeft, double[] seaPot, double[] seaRun, double[] landPot, double[] landHaul)
        {
            static void Max(double[] q, int k, double v) { if (!(v <= q[k])) q[k] = v; }   // 否定形＝NaN も残す
            static double Rel(double a, double b) => Math.Abs(a - b) / Math.Max(Math.Abs(b), 1e-9);
            for (int t = 0; t < tc; t++)
            {
                var q = Of(t); q[CkWantAll] += seaRun[t] / nations[tr[t].nation].World.Coef.ShipSailKmPerMonth + seaPot[t] * portHalf[t];
                if (first) { Max(q, CkLandErr, Rel(landPot[t], land[t])); Max(q, CkHaulErr, Rel(landHaul[t], haul[t])); }
                Max(q, CkSeaHaulErr, Rel(seaRun[t], seaHaul[t]));
                Max(q, CkSeaShort, (seaMul[t] - seaPot[t]) / Math.Max(seaMul[t], 1e-9));
            }
            for (int t = 0; t < tc; t++)
            {   // 国ごとに 1 度（州は国ごとに並ぶ）：容量と残りの突き合わせ・使った船の時間（最初の清算だけ）・残りが尽きて終わったか
                int i = tr[t].nation; if (t > 0 && tr[t - 1].nation == i) continue;
                var q = Of(t); double c0 = Math.Max(cap[i], 1e-9);
                Max(q, CkCapOver, (sea[i] - cap[i]) / c0); Max(q, CkLeftErr, Math.Abs(seaLeft[i] - (cap[i] - sea[i])) / c0);
                q[CkUsedAll] += sea[i]; if (first) q[CkUsed] += sea[i]; if (cap[i] > 0 && cap[i] - sea[i] <= 1e-9 * cap[i]) q[CkSpent]++;
            }
            if (tc > 0) Max(Of(0), CkCapOver, sea[nations.Count]);   // 港の凍った州が船を使った時間（正しければ 0）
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
