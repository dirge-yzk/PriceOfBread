namespace PriceOfBread.SimCore;

public static class Transport
{
    public static void Step(World w, Coefficients c)
    {
        var rm = Instruments.On ? Instruments.RailMonthBegin(w, c) : null;
        foreach (var r in w.Regions) r.RailTrack = System.Math.Max(0, r.RailTrack * (1 - c.TransportDecay));
        double shipPreDecay = w.ShipCapacity;   // (1885) c261sr 船の買いは月の初めの容量から沈んだ分を埋める＝減耗の前の容量を船の枝へ渡す
        w.ShipCapacity = ShipAfterDecay(w.ShipCapacity, c);   // (1725) 減耗の後の容量＝開幕の解きと同じ純関数
        double target = Target(w, c);
        double railGate = RailBuyGate(w) ? 1.0 : 0.0;   // (1457) 未発見の国も世界のどこかが作れれば輸入で買う（作るのは自国の発見の門）
        BuyToward(w, c, [c.RailGoodId, c.LocoGoodId], RailTarget(w) * railGate, rail: true, rm);   // (1881) 鉄道は (1＋船の負担) を掛けない目標（負担は清算の海運だけを割る）
        double shipBefore = w.ShipCapacity;
        var (shipAdd, steamAdd) = BuyToward(w, c, c.ShipGoodIds, target, rail: false, shipPreDecay: shipPreDecay);
        if (shipAdd > 0)
        {
            double s = (w.ShipSteamShare.Value * shipBefore + steamAdd) / w.ShipCapacity;
            w.ShipSteamShare = new Share(s >= 0 ? System.Math.Min(1.0, s) : 0.0);
        }
        if (c.ShipFuelRate > 0) BuyShipFuel(w, c);
    }

    /// <summary>(1881) c260tt 商船と鉄道の目標＝州の取引の潜在量の和（前の清算の LastTradePotential・容量で切る前の量）×(1＋植民地の船の負担)。
    /// 清算は交易の海運を ShipCapacity÷(1＋負担) と読む（BilateralMarket の shipCapNat）＝その割り算を戻した量が、運びたい量を運べる船腹。
    /// 潜在量が 0 の国は 0（買わず減耗だけ）。係数なし（潜在量と容量は同じ単位＝律速率は容量÷潜在量）。船だけが読む（鉄道は RailTarget）。</summary>
    internal static double Target(World w, Coefficients c)
        => RailTarget(w) * (1.0 + w.ColonialShipBurden);

    /// <summary>(1881) c260tt 鉄道の目標＝州の取引の潜在量の和（正の物）。清算の陸の容量は植民地の船の負担で割られない＝(1＋負担) を掛けない。
    /// 月の歩の線路の買い（Step）と清算の φ の need（BilateralMarket の railTgtN）が読む。</summary>
    internal static double RailTarget(World w) => ShareBasis(w).TotalPot;

    internal static double RailTrackSum(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) s += r.RailTrack;
        return s;
    }

    internal static double RailPhi(double track, double need)
    {
        if (!(need > 0)) return track > 0 ? 1.0 : 0.0;
        double f = track / need;
        return f >= 1.0 ? 1.0 : (f > 0 ? f : 0.0);
    }

    internal static void WearRail(World w, double wear)
    {
        if (Instruments.On) Instruments.RailWar(w, wear);
        foreach (var r in w.Regions) r.RailTrack *= 1.0 - wear;
    }

    internal static void NoteRailMove(World from, Region r)
    {
        var mv = Instruments.On ? Instruments.RailMoveBegin(from, r) : null;
        mv?.End(r);   // 州の線路は Region.RailTrack に付いて移る＝国の容量を割らない（控えだけ）
    }

    internal static double PreRailCapacity(World w, Coefficients c) => w.TotalPopulation * c.TransportTargetPerPop;

    internal static (double Even, double TotalPot) ShareBasis(World w)
    {
        int activeCount = w.Regions.Count;
        double evenShare = activeCount > 0 ? 1.0 / activeCount : 1.0;
        double totalPot = 0;
        foreach (var r in w.Regions) totalPot += System.Math.Max(0, r.LastTradePotential);
        return (evenShare, totalPot);
    }

    internal static double RegionShare((double Even, double TotalPot) b, Region r)
        => b.TotalPot > 1e-9 ? System.Math.Max(0, r.LastTradePotential) / b.TotalPot : b.Even;

    /// <summary>(1137) 鉄道の need の取り分の基底（敷きと清算の φ だけが読む）。州の産出の比（分母＝GdpPerMonth・分子はその取り直しの控え）。
    /// 取り分の規則は 2 本：清算の陸の容量・船・割譲の移しは潜在量の比（ShareBasis・RegionShare）のまま、鉄道の need だけがこの基底（別の量を 1 回ずつ数える）。</summary>
    internal static (double Even, double TotalPot) RailNeedBasis(World w, Coefficients c)
        => (w.Regions.Count > 0 ? 1.0 / w.Regions.Count : 1.0, w.GdpPerMonth.Value);

    /// <summary>(1137) 鉄道の need の州の取り分。Region.GdpOutputMemo÷産出の和（和≦1e-9 なら均等）＝控えは RailNeedBasis か GdpPerMonth に触れた直後だけ正しい。</summary>
    internal static double RailNeedShare(World w, (double Even, double TotalPot) b, Region r)
        => b.TotalPot > 1e-9 ? r.GdpOutputMemo / b.TotalPot : b.Even;

    internal static void Receive(World to, double ship, double steamShare)
    {
        if (!(ship > 0)) return;
        double tot = to.ShipCapacity + ship;
        double s = (to.ShipSteamShare.Value * to.ShipCapacity + steamShare * ship) / tot;
        to.ShipSteamShare = new Share(s >= 0 ? System.Math.Min(1.0, s) : 0.0);
        to.ShipCapacity = tot;
    }

    private static void BuyShipFuel(World w, Coefficients c)
    {
        double totalWant = c.ShipFuelRate * (w.ShipCapacity - Colonial.OccupiedShipCapacity(w)) * w.ShipSteamShare.Value;
        if (!(totalWant > 1e-9)) return;
        int regCount = 0;
        foreach (var r in w.Regions) if ((r.MerchantPopIndex >= 0 || r.InvestorPopIndex >= 0)) regCount++;
        if (regCount == 0) return;
        double per = totalWant / regCount;
        foreach (var r in w.Regions)
        {
            int buyerIdx = r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex;
            if (buyerIdx < 0 || Catalog.CoalId >= r.Markets.Length) continue;
            var buyer = r.Pops[buyerIdx];
            var (fuelG, want) = Colonial.ChooseFuelGood(r, c, per);
            InternationalMarket.Procure(w, r, fuelG, want, buyer);
        }
    }

    /// <summary>(1716) c212ts 海運の容量の不動点（純関数・状態を書かない）＝月の歩（Step）の規則で容量が変わらない値。開幕の解き（(1906) で旗を焼き込み＝Simulation.SolveOpeningTransport・0＝Simulation.SolveOpeningStockCredit）が読む。
    /// (1885) c261sr Step の順＝減耗 cap'＝(1−d)×cap → 船の買い〈沈んだ分 cap−cap'＋建てる速さ r×(T−cap)〉（ShipWantPerRegion・買い切れる時）→ cap＋r×(T−cap)。これが cap に等しい値＝目標 T（r と d の値に依らない）。
    /// 投資家の居る州が無い国は Step が船を買わない（BuyToward の regCount 0）＝減耗だけ＝0。r＝0（投資家あり）か d＝0（投資家なし）は全ての値が不動点＝今の値を返す。</summary>
    internal static double ShipFixedPoint(World w, Coefficients c)
    {
        bool inv = false;
        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) { inv = true; break; }
        if (inv) return c.TransportBuildRate > 0 ? Target(w, c) : w.ShipCapacity;
        return c.TransportDecay > 0 ? 0.0 : w.ShipCapacity;
    }

    /// <summary>(1725) c215te 減耗の後の海運の容量（純関数）。月の歩（Step）と開幕の解き（Simulation.SolveOpeningTransport）が同じこの 1 本を読む。</summary>
    internal static double ShipAfterDecay(double cap, Coefficients c) => System.Math.Max(0, cap * (1 - c.TransportDecay));

    /// <summary>(1725) c215te 船の買いの州ごとの量（1 単位の数・純関数）。(1885) c261sr ＝〈この月に沈んだ分（減耗の前の容量 capBefore−減耗の後の容量）＋(目標−capBefore)×建てる速さ〉÷1 単位の容量÷投資家の居る州の数。
    /// 買い切れる時の月の後の容量＝capBefore＋r×(目標−capBefore)＝不動点が目標ちょうど（旧〈(目標−減耗の後の容量)×r〉は 0.898×目標に止まった）。容量が目標の r÷(r−d) 倍以上なら 0（船を売らない）。
    /// 1 単位の数が 0 以下か投資家の居る州が無ければ 0（(2100) c313ds 塵の桁の崖 1e-9 を消した）。月の歩（BuyToward）と開幕の解き（解いた容量の保ちの買い）が同じこの 1 本を読む。</summary>
    internal static double ShipWantPerRegion(World w, Coefficients c, double target, double capBefore)
    {
        double sunk = capBefore - ShipAfterDecay(capBefore, c);
        double gapUnits = (sunk + (target - capBefore) * c.TransportBuildRate) / c.TransportCapPerUnit;
        if (gapUnits <= 0) return 0;
        int regCount = 0;
        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) regCount++;
        return regCount == 0 ? 0 : gapUnits / regCount;
    }

    private static (double Total, double Steam) BuyToward(World w, Coefficients c, int[] goods, double target, bool rail, Instruments.RailMonth? rm = null, double shipPreDecay = double.NaN)
    {
        double addTotal = 0, addSteam = 0;
        bool byReg = rail;   // 線路は州ごと（Region.RailTrack）・船だけが国の容量
        double perGood = default;
        (double Even, double TotalPot) basis = default;
        if (byReg)
        {
            if (!(target > 0)) return (0, 0);
            basis = RailNeedBasis(w, c);
        }
        else
        {
            perGood = ShipWantPerRegion(w, c, target, shipPreDecay);   // (1725) 開幕の解き（保ちの買い）と同じ純関数・(1885) 減耗の前の容量を渡す（中で減耗の後を同じ ShipAfterDecay で導く）
            if (!(perGood > 0) && !double.IsNaN(perGood)) return (0, 0);   // (1725) 0 を返すのは旧の 2 つの return（差 0 以下・投資家の居る州 0）だけ＝NaN は旧と同じく先へ通す（毒を隠さない）
        }
        foreach (var r in w.Regions)
        {
            if (r.InvestorPopIndex < 0) continue;
            double terrLay = 1.0;
            if (byReg)
            {
                double need = target * RailNeedShare(w, basis, r);
                double tPre = r.RailTrack;
                double wantCap = c.TransportBuildRate * System.Math.Max(0, need - tPre) + c.TransportDecay * System.Math.Min(tPre, need);
                // (1915) 旗 RailLayTerrain は焼き込んだ（敷く量に地形を掛ける道だけが残る・行数を保つ）
                int ti = (int)r.Terrain;
                terrLay = ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0;
                if (!(terrLay > 0)) terrLay = 1.0;
                //
                //
                perGood = wantCap / c.TransportCapPerUnit * terrLay / goods.Length;
                rm?.Pre(r, need);
                if (!(perGood > 1e-9)) { rm?.Post(r, 0.0); continue; }
            }
            int buyerIdx = rail ? r.InvestorPopIndex : (r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex);
            var investor = r.Pops[buyerIdx]; w.Cost[CostLedger.TransportBuyScans] += goods.Length;   // (1485) 計算量の台帳（診断）：買いに進んだ州で見た財の数（計算に触れない）
            if (byReg)   // 州の線路は必ず対で買う（下の財ごとの道は船だけ）
            {
                var (pairedUnits, pairedAdd) = BuyPaired(w, c, r, goods, perGood, investor, target, basis, terrLay, rm);
                addTotal += pairedAdd;
                rm?.Post(r, pairedUnits);
                continue;
            }
            var (pick, steamMult) = ShipPick(r, c, goods);   // (1725) 開幕の解き（選ばれた市場の在庫の置き）と同じ純関数
            foreach (int gi in goods)
            {
                if (gi < 0 || gi >= r.Markets.Length) continue;
                if (gi != pick) continue;
                double mult = gi == c.ShipTier2GoodId ? steamMult : 1.0;
                double want = perGood / mult;
                double buy = InternationalMarket.Procure(w, r, gi, want, investor);
                if (buy <= 0) continue;
                double add = buy * c.TransportCapPerUnit * mult;
                w.ShipCapacity += add;   // (1489) ここへ届くのは船だけ（州の線路は上の BuyPaired）
                addTotal += add;
                if (gi == c.ShipTier2GoodId) addSteam += add;
            }
        }
        return (addTotal, addSteam);
    }

    /// <summary>州 r の線路の財と機関車（goods）を対で買う。先に財ごとの買える量（州の在庫・国の中の候補の在庫）と貯蓄で買える量を見て、
    /// 全ての財に同じ量 x＝min(want, 財ごとの買える量, 貯蓄で買える量) を買う（片方だけで線路を足さない・余りは市場の在庫に残す）。
    /// 貯蓄で買える量：費用 C(x)＝Σ[州の値段×min(x, 州の在庫)＋運賃つきの値段×max(0, x−州の在庫)]（折れ目は州の在庫）が貯蓄に等しくなる x を区分の中で解く。
    /// (2188) c336dm 需要の記帳：記す対の量 noted＝max(x, min(want, 貯蓄÷Σ州の値段))。州で買う分は州の Procure が、他州で買う分は売り手の州の Procure が記し、買い手の州には残り noted−州の分−他州の分 だけを足す（同じ買いを 2 つの市場に記さない）。
    /// 品切れの需要は残す（在庫では縛らない＝品不足の合図）。金の無い需要は市場に来ていないので記さない。他州の着値が州の値段より安いと x が min(…) を越える＝max(x, …) で買った量より少なく記さない。後の財は前の財の買えた量を超えて買わない（丸めの分）。線路は全ての財を買い終えてから財の順に足す。
    /// 戻り値＝(買えた単位の和, 足した容量の和)。</summary>
    private static (double Units, double Add) BuyPaired(World w, Coefficients c, Region r, int[] goods, double want, Pop investor, double target, (double Even, double TotalPot) basis, double terrLay, Instruments.RailMonth? rm)
    {
        int n = goods.Length;
        var loc = new double[n]; var nat = new NationalSrc[n]; var natQ = new double[n]; var got = new double[n];
        double x = want;
        for (int k = 0; k < n; k++)
        {
            int gi = goods[k];
            if (gi < 0 || gi >= r.Markets.Length) { x = 0; continue; }
            var m = r.Markets[gi];
            loc[k] = m.Stock > 1e-9 && m.Price > 1e-9 ? m.Stock : 0.0;
            if (want - loc[k] > 1e-9)
            {
                nat[k] = NationalSource(w, c, r, gi, target, basis);
                if (nat[k].Src is { } s) natQ[k] = s.Markets[gi].Stock;
            }
            x = System.Math.Min(x, loc[k] + natQ[k]);
        }
        double Cost(double q)
        {
            double t = 0;
            for (int k = 0; k < n; k++)
            {
                int gi = goods[k];
                if (gi < 0 || gi >= r.Markets.Length) continue;
                double ql = System.Math.Min(q, loc[k]);
                t += r.Markets[gi].Price * ql + nat[k].Unit * System.Math.Max(0, q - ql);
            }
            return t;
        }
        double sav = Budget(investor);
        if (x > 1e-9 && Cost(x) > sav)
        {
            var bps = new List<double>(n + 1);
            for (int k = 0; k < n; k++) if (loc[k] > 0 && loc[k] < x) bps.Add(loc[k]);
            bps.Sort(); bps.Add(x);
            double lo = 0, cLo = 0, xb = 0;
            foreach (double bp in bps)
            {
                double cb = Cost(bp);
                if (cb > sav) { xb = cb > cLo ? lo + (bp - lo) * ((sav - cLo) / (cb - cLo)) : lo; break; }
                lo = bp; cLo = cb;
            }
            x = xb;
        }
        double sumP = 0;   // 対の財の州の値段の和
        foreach (int gi in goods) if (gi >= 0 && gi < r.Markets.Length) sumP += r.Markets[gi].Price;
        double noted = sumP <= 0 ? want : System.Math.Max(x, System.Math.Min(want, sav / sumP));   // (2188) 記す対の量（和が 0 以下は割れない＝want）
        double cap = x;
        for (int k = 0; k < n; k++)
        {
            int gi = goods[k];
            if (gi < 0 || gi >= r.Markets.Length) continue;
            var m = r.Markets[gi];
            double q = cap;
            double req = System.Math.Min(q, loc[k]);
            double stk0 = 0, pr0 = 0;
            if (rm is not null) { stk0 = m.Stock; pr0 = m.Price; }
            double buy = 0, natGot = 0;
            if (req > 1e-9) buy = InternationalMarket.Procure(w, r, gi, req, investor);
            else req = 0;   // 州の市場に出なかった分＝下の残りに入る
            rm?.Procured(r, want, buy, stk0, pr0);
            if (q - buy > 1e-9) { rm?.NatPre(w, r, gi, q - buy, investor); natGot = ProcureNationalFrom(w, gi, q - buy, investor, nat[k]); buy += natGot; rm?.NatPost(r, natGot); }
            m.LastDemand += System.Math.Max(0, noted - req - natGot);   // (2188) 買えなかった残りだけ（noted≧x≧req＋natGot＝丸めの負だけを 0 で受ける）
            got[k] = buy;
            cap = System.Math.Min(cap, buy);
        }
        double units = 0, add = 0;
        for (int k = 0; k < n; k++)
        {
            if (!(got[k] > 0)) continue;
            double a = got[k] * c.TransportCapPerUnit;
            r.RailTrack += a / terrLay; units += got[k]; add += a;
        }
        return (units, add);
    }

    /// <summary>(1473) 国の中の買いの候補の選び（買わない・読むだけ）：同じ国の他の州のうち、在庫と値段が立ち陸の道でつながる州で、運賃つきの値段が一番安い 1 州。
    /// 候補なし（陸の道の旗 0・座標なし・在庫のある州なし）は Src＝null。Unit＝値段×(1＋運賃の率)・Fr＝運賃の率・K と RailK は売り手の州の陸の倍率・KA と RailKA は買い手の州の陸の倍率。</summary>
    internal readonly record struct NationalSrc(Region? Src, double Unit, double Fr, double K, double RailK, double KA, double RailKA);

    internal static NationalSrc NationalSource(World w, Coefficients c, Region r, int gi, double target, (double Even, double TotalPot) basis)
    {
        // (1915) 旗 LandRouteEnabled は焼き込んだ（陸路の直行の道だけが残る・行数を保つ）
        var ca = Climate.CityCoord(r.Name);
        if (ca.Lat == 0 && ca.Lon == 0) return default;
        var (kA, railKA) = LandMul(w, c, r, target, basis);
        Region? src = null; double bestUnit = 0, bestFr = 0, bestK = 0, bestRailK = 0;
        foreach (var b in w.Regions)
        {
            if (ReferenceEquals(b, r) || gi >= b.Markets.Length) continue;
            var mb = b.Markets[gi];
            if (mb.Stock <= 1e-9 || mb.Price <= 1e-9) continue;
            var cb = Climate.CityCoord(b.Name);
            if (cb.Lat == 0 && cb.Lon == 0) continue;
            double km = PathGraph.LandDistanceKm(ca.Lat, ca.Lon, cb.Lat, cb.Lon);
            if (!double.IsFinite(km)) continue;
            var (kB, railKB) = LandMul(w, c, b, target, basis);
            double fr = c.FreightRatePer10Mm * (km * 0.5 * (kA + kB)) / Diplomacy.DistanceNormKm;
            double unit = mb.Price * (1.0 + fr);
            if (src is null || unit < bestUnit) { src = b; bestUnit = unit; bestFr = fr; bestK = kB; bestRailK = railKB; }
        }
        return new NationalSrc(src, bestUnit, bestFr, bestK, bestRailK, kA, railKA);
    }

    /// <summary>(1473) 投資家の使える貯蓄（負は 0）。</summary>
    private static double Budget(Pop p) => System.Math.Max(0, p.Savings.Value);

    /// <summary>国の中の買い：州 r の在庫で足りない線路・機関車（deficit 単位）を、同じ国（w）の他の州のうち陸の運賃つきの値段が一番安い 1 州の在庫から、r の投資家が買う。
    /// 売り買いは Procure を売り手の州で呼ぶ（売り手の州の在庫・売り上げ・需要の記帳と、売り手の生産者への払いは州の調達と同じ道）。
    /// 運賃＝荷価×FreightRatePer10Mm×陸の等価距離÷DistanceNormKm。陸の等価距離は清算の陸の道（BilateralMarket.PairKmCore の viaLand）と同じ形＝道の距離×½×(両端の陸の倍率の和)・陸の倍率＝((1−φ)×馬の地形の費用＋φ×鉄道の地形の費用×RailCostFraction)×LandSeaCostRatio（清算の州ごとの線路の道と同じ）。
    /// 運賃の払い先は清算の陸の運びの記帳（railRecv と freightPool）の形を国の中に写す：両端の鉄道の分（φ×鉄道の費用×LandSeaCostRatio÷両端の倍率の和）は端の州の投資家へ（買い手の州の分は払い手自身＝動かさない）・残りは国の商人へ。
    /// 陸の道が無い州（座標が無い・道の距離が無限）からは買わない。戻り値＝買えた単位。
    /// (1473) 買いの側：選んだ候補 ns から deficit 単位まで（貯蓄÷運賃つきの値段で縛る）買い、運賃を払う。戻り値＝買えた単位。</summary>
    internal static double ProcureNationalFrom(World w, int gi, double deficit, Pop investor, NationalSrc ns)   // internal：試験が NationalSource と並べて直に呼ぶ
    {
        if (ns.Src is not { } src) return 0;
        double bestUnit = ns.Unit, bestFr = ns.Fr, bestK = ns.K, bestRailK = ns.RailK, kA = ns.KA, railKA = ns.RailKA;
        double take = System.Math.Min(deficit, Budget(investor) / bestUnit);
        if (!(take > 1e-9)) return 0;
        double px = src.Markets[gi].Price;
        double got = InternationalMarket.Procure(w, src, gi, take, investor);
        if (!(got > 0)) return 0;
        double freight = got * px * bestFr;
        if (!(freight > 0)) return got;
        double kSum = kA + bestK;
        double toSrcRail = kSum > 0 ? freight * bestRailK / kSum : 0.0;
        double toOwnRail = kSum > 0 ? freight * railKA / kSum : 0.0;   // 買い手の州の鉄道の分＝払い手（買い手の州の投資家）自身＝動かさない
        if (toSrcRail > 0)
        {
            var srcInv = src.InvestorPopIndex >= 0 && src.InvestorPopIndex < src.Pops.Count && src.Pops[src.InvestorPopIndex].Size > 1e-9 ? new List<Pop> { src.Pops[src.InvestorPopIndex] } : src.Pops;
            World.Transfer((w, [investor]), (w, srcInv, null), toSrcRail, income: true);
        }
        double rest = freight - toSrcRail - toOwnRail;
        if (rest > 0)
        {
            var carriers = new List<Pop>();
            foreach (var r2 in w.Regions) if (r2.MerchantPop is { } mp) carriers.Add(mp);
            if (carriers.Count == 0) foreach (var r2 in w.Regions) carriers.AddRange(r2.Pops);
            World.Transfer((w, [investor]), (w, carriers, null), rest, income: true);
        }
        return got;
    }

    /// <summary>(1407) 州の陸の倍率（清算の州ごとの線路の道の terrCost×landRatio）と、その鉄道の分（railFrac×倍率＝φ×鉄道の地形の費用×RailCostFraction×LandSeaCostRatio）。</summary>
    internal static (double K, double RailK) LandMul(World w, Coefficients c, Region x, double target, (double Even, double TotalPot) basis)   // (1485) internal：計器 portch_s が同じ関数を読む
    {
        int ti = (int)x.Terrain;
        double rcf01 = PoliticalQuantities.Clamp01(c.RailCostFraction);
        double bh = ti < c.TerrainHorseCost.Length ? c.TerrainHorseCost[ti] : 1.0;
        double br = (ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0) * rcf01;
        if (x.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) { bh = c.TerrainWaterMajorCost; br = bh * rcf01; }
        else if (x.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0) { bh = c.TerrainWaterMinorCost; br = bh * rcf01; }
        double phi = RailPhi(x.RailTrack, target * RailNeedShare(w, basis, x));
        double m1 = (1.0 - phi) * bh + phi * br;
        return (m1 * c.LandSeaCostRatio, phi * br * c.LandSeaCostRatio);
    }

    /// <summary>(1477) 線路と機関車を買う門（Step の railGate と計器 trrail_s・trnation_s が同じ式を読む）＝世界の発見の和（単独の世界は自国）。
    /// 清算の陸の運び賃の門（BilateralMarket の rg0＝自国の発見）とは別の門。</summary>
    internal static bool RailBuyGate(World w) => Discovery.RailTransport(w.WorldDiscovered ?? w.Discovered);

    /// <summary>(1725) c215te 州で買う船の財の選び（純関数）＝1 容量あたりの値段（汽船は燃料の費用を足す）が最も安い財。汽船は門が開き、在庫か流れがある時だけ。
    /// 戻り値＝(選んだ財〔無ければ −1〕, 汽船の倍率＝汽船の容量の倍率×門)。月の歩（BuyToward）と開幕の解き（Simulation.SolveOpeningTransport）が同じこの 1 本を読む。</summary>
    internal static (int Pick, double SteamMult) ShipPick(Region r, Coefficients c, int[] goods)
    {
        double steamGate = Discovery.GoodGate(r, c.ShipTier2GoodId);
        double steamMult = c.ShipTier2CapMult * steamGate;
        int pick = -1;
        double best = 0;
        foreach (int gi in goods)
        {
            if (gi < 0 || gi >= r.Markets.Length) continue;
            var mg = r.Markets[gi];
            bool steam = gi == c.ShipTier2GoodId;
            if (steam && !(steamGate > 0 && (mg.Stock > 1e-9 || mg.LastProduced + mg.LastImport > 0))) continue;
            double cost = mg.Price / (c.TransportCapPerUnit * (steam ? steamMult : 1.0));
            if (steam && c.ShipFuelRate > 0)
            {
                var (fuelG, fuelQty) = Colonial.ChooseFuelGood(r, c, 1.0);
                cost += c.ShipFuelRate * r.Markets[fuelG].Price * fuelQty / c.TransportDecay;
            }
            if (pick < 0 || cost < best) { pick = gi; best = cost; }
        }
        return (pick, steamMult);
    }
}
