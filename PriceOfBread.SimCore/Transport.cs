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
        BuyRail(w, c, [c.RailGoodId, c.LocoGoodId], RailTarget(w) * railGate, rm);   // 鉄道の目標は陸の潜在量
        double shipBefore = w.ShipCapacity;
        var (shipAdd, steamAdd) = BuyShips(w, c, target, shipPreDecay);
        if (shipAdd > 0)
        {
            double s = (w.ShipSteamShare.Value * shipBefore + steamAdd) / w.ShipCapacity;
            w.ShipSteamShare = new Share(s >= 0 ? System.Math.Min(1.0, s) : 0.0);
        }
        if (c.ShipSteamCoalPerMonth > 0) BuyShipFuel(w, c);
        if (rm is not null) Instruments.ShipMonthEnd(w);
    }

    /// <summary>商船の目標の船腹＝国の海の荷の全部を運ぶ帆船の時間の和÷船腹 1 あたりの働き（今の帆船と汽船の割合）。荷は前の四半期の最初の清算の、通った荷と、海が使えずに通らなかった荷。陸の荷は数えない。本国と植民地の間の荷も、ほかの海の荷と同じにここで 1 度だけ数える。
    /// 荷が 0 の国は 0（買わず減耗だけ）。船だけが読む（鉄道は RailTarget）。</summary>
    internal static double Target(World w, Coefficients c)
    {
        var work = SeaWorkOf(w, c);
        return work.Sail(c) / work.Mix(w.ShipSteamShare, c);
    }

    /// <summary>州の海の荷のうち、港で待つ重さ＝海の潜在量−港の設備が待ちなしで通す分（設備 1＝月に重さ 1）。帆船も汽船も同じ＝設備は荷の扱いを速くする物で、船の種類を選ばない。</summary>
    internal static double WaitWeight(Region r)
    {
        double p = System.Math.Max(0, r.LastTradePotential);
        return p - System.Math.Min(System.Math.Max(0, r.PortCapacity), p);
    }

    /// <summary>州の港の待ちの割合（0＝全部が待ちなし・1＝設備なし）。荷がまだ無い州は、設備が在れば 0・無ければ 1。清算の頭と計器が読む。</summary>
    internal static double WaitShare(Region r)
        => r.LastTradePotential > 0 ? WaitWeight(r) / r.LastTradePotential : r.PortCapacity > 0 ? 0.0 : 1.0;

    /// <summary>港の設備を足せば減る待ちが、まだ残っているか（設備＜潜在量）。残っていない港へは、船が足りなくても払わない（PortHelps）。</summary>
    internal static bool PortWaits(Region r) => r.PortCapacity < r.LastTradePotential;

    /// <summary>国の船が足りないか：船が在り、四半期の最初の清算で国の船が尽きて荷の通らなかった州が 1 つでも在る。船は国の全ての港が一緒に使うので、どの港の待ちを減らしても、空いた時間はその荷に使える。
    /// 尽きていない国では、港を足しても通る荷は増えない（減るのは要る船の数だけで、その費用は建設費の約 300 分の 1）。船の無い国では、減らす船の時間が無い。</summary>
    internal static bool ShipsShort(World w)
    {
        if (!(w.ShipCapacity > 0)) return false;
        foreach (var r in w.Regions) if (r.LastTradeThrottle < 1.0) return true;
        return false;
    }

    /// <summary>港の投資の門の盤面の側（投資家と国庫が同じ 1 本を読む）：この港の待ちがまだ残り、国の船が足りない。</summary>
    internal static bool PortHelps(World w, Region r) => PortWaits(r) && ShipsShort(w);

    /// <summary>重さ 1 の荷が片方の端の州から取る帆船の時間（月）＝(海の km÷速さ＋港の待ちの割合×港の月)÷2。両端で 1 回の片道になる。清算の成約がこれで海の残りを引く。</summary>
    internal static double SailTimeOf(double weight, double seaKm, double wait, Coefficients c) => weight * (seaKm / c.ShipSailKmPerMonth + wait * c.ShipSailPortMonths) * 0.5;

    /// <summary>州の海の荷が取る帆船の時間（月の荷×月）＝海の運び÷速さ＋港で待つ重さ×港の月÷2（海の運びは両端に半分ずつ・潜在量は両端に全部＝港の月を半分ずつ）。割譲の船の移しと計器が読む。</summary>
    internal static double SailTime(Region r, Coefficients c) => System.Math.Max(0, r.LastSeaHaul) / c.ShipSailKmPerMonth + WaitWeight(r) * c.ShipSailPortMonths * 0.5;

    /// <summary>国の海の荷の仕事の量：Haul＝海の運びの和・Wait＝港で待つ重さの和・Weight＝潜在量の和。時間はこの 3 つの和から出す（州ごとの時間を足さない＝足す数が少なく、州の並びに依りにくい）。</summary>
    internal readonly record struct SeaWork(double Haul, double Wait, double Weight)
    {
        /// <summary>帆船で全部を運ぶ時間の和。</summary>
        internal double Sail(Coefficients c) => Haul / c.ShipSailKmPerMonth + Wait * c.ShipSailPortMonths * 0.5;
        /// <summary>汽船で全部を運ぶ時間の和。</summary>
        internal double Steam(Coefficients c) => Haul / c.ShipSteamKmPerMonth + Wait * c.ShipSteamPortMonths * 0.5;
        /// <summary>汽船 1 隻が帆船の何隻分の仕事をするか＝時間の和の比。荷の無い国は、港の月の比。</summary>
        internal double SteamMult(Coefficients c) { double t = Steam(c); return t > 0 ? Sail(c) / t : c.ShipSailPortMonths / c.ShipSteamPortMonths; }
        /// <summary>船腹 1 あたりの働き（帆船＝1）。steam＝船腹の内の汽船の割合。</summary>
        internal double Mix(Share steam, Coefficients c) { double s = steam.Value; return 1.0 - s + s * SteamMult(c); }
        /// <summary>汽船の時間の内、海にいる割合（石炭を焚く割合）。荷の無い国は 0。</summary>
        internal double AtSeaShare(Coefficients c) { double t = Steam(c); return t > 0 ? Haul / c.ShipSteamKmPerMonth / t : 0.0; }
    }

    internal static SeaWork SeaWorkOf(World w, Coefficients c)
    {
        double haul = 0, wait = 0, weight = 0;
        foreach (var r in w.Regions) { haul += System.Math.Max(0, r.LastSeaHaul); wait += WaitWeight(r); weight += System.Math.Max(0, r.LastTradePotential); }
        return new SeaWork(haul, wait, weight);
    }

    /// <summary>国の船の力＝船腹×船腹 1 あたりの働き（帆船の時間の単位）。清算の海の残り（国ごとに 1 つ・月の清算ごとに満ちる）と、運賃の配りが読む。</summary>
    internal static double ShipPower(World w, Coefficients c) => w.ShipCapacity * SeaWorkOf(w, c).Mix(w.ShipSteamShare, c);

    /// <summary>今の船が 1 か月に運べる重さ（両端で数えた重さ＝潜在量と同じ数え方）＝船の力÷荷の重さ 1 あたりの平均の時間。国の荷が遠いほど船も力も増えるので、遠さは消える。荷の無い国は港の月だけで割る。AI の土地の損得の見込みだけが読む。</summary>
    internal static double CarryWeight(World w, Coefficients c, in SeaWork work)
    {
        double t = work.Sail(c), per = t > 0 && work.Weight > 0 ? t / work.Weight : c.ShipSailPortMonths * 0.5;
        return w.ShipCapacity * work.Mix(w.ShipSteamShare, c) / per;
    }

    /// <summary>鉄道の目標＝州の陸の潜在量の和（正の物・LastLandPotential＝陸の道で通った荷と、海の道で通った荷のうち内陸の端の州の分）。
    /// 月の歩の線路の買い（Step）と清算の φ の need（BilateralMarket の railTgtN）が読む。</summary>
    internal static double RailTarget(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) s += System.Math.Max(0, r.LastLandPotential);
        return s;
    }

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

    /// <summary>割譲の船の移しの取り分の基底＝州の帆船の時間（SailTime）の和。清算は船を州へ割らない（国の全ての港が 1 つの残りを使う）。</summary>
    internal static (double Even, double TotalTime) ShareBasis(World w, Coefficients c)
    {
        int n = w.Regions.Count; var work = SeaWorkOf(w, c);
        return (n > 0 ? 1.0 / n : 1.0, work.Sail(c));
    }

    internal static double SeaShare((double Even, double TotalTime) b, Region r, Coefficients c)
        => b.TotalTime > 1e-9 ? SailTime(r, c) / b.TotalTime : b.Even;

    /// <summary>(1137) 鉄道の need の取り分の基底（敷きと清算の φ だけが読む）。州の産出の比（分母＝GdpPerMonth・分子はその取り直しの控え）。
    /// 取り分の規則は 2 本：割譲の船の移し（ShareBasis）は帆船の時間の比（SeaShare）、鉄道の need だけがこの基底（別の量を 1 回ずつ数える）。</summary>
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

    /// <summary>汽船の燃料を買う州か（商人か投資家の居る州）。燃料の買いと、船の選びの燃料の費用が同じ物を読む。</summary>
    private static bool BuysShipFuel(Region r) => (r.MerchantPopIndex >= 0 || r.InvestorPopIndex >= 0) && Catalog.CoalId < r.Markets.Length;

    /// <summary>汽船の燃料の、州ごとの月の量（石炭の単位）＝汽船の隻数×1 隻の海の上の石炭×海にいる割合。船隊に汽船が無いか、荷が無いか、買う州が無ければ 0。</summary>
    private static double ShipFuelPerRegion(World w, Coefficients c)
    {
        double totalWant = c.ShipSteamCoalPerMonth * SeaWorkOf(w, c).AtSeaShare(c) * (w.ShipCapacity * w.ShipSteamShare.Value / c.ShipLoadPerUnit);
        if (!(totalWant > 1e-9)) return 0;
        int regCount = 0;
        foreach (var r in w.Regions) if ((r.MerchantPopIndex >= 0 || r.InvestorPopIndex >= 0)) regCount++;
        return regCount == 0 ? 0 : totalWant / regCount;
    }

    private static void BuyShipFuel(World w, Coefficients c)
    {
        double per = ShipFuelPerRegion(w, c);
        if (!(per > 0)) return;
        foreach (var r in w.Regions)
        {
            if (!BuysShipFuel(r)) continue;
            var buyer = r.Pops[r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex];
            var (fuelG, want) = Colonial.ChooseFuelGood(r, c, per);
            InternationalMarket.Procure(w, r, fuelG, want, buyer);
        }
    }

    /// <summary>汽船 1 隻の一生の燃料の費用（国で 1 つ）＝燃料を買う州の、選んだ燃料の〈石炭 1 単位分の値段〉の平均×1 隻の月の燃料（海にいる割合を掛けた物）÷月の減り。
    /// 売り手の州の石炭の値段は読まない。燃料の選びに渡す量は次に買う州ごとの量（船隊に汽船が無い間は 1）。足す順は州の番号の順。</summary>
    internal static double ShipFuelCost(World w, Coefficients c)
    {
        double perShip = c.ShipSteamCoalPerMonth * SeaWorkOf(w, c).AtSeaShare(c);
        if (!(perShip > 0)) return 0;
        double per = ShipFuelPerRegion(w, c);
        if (!(per > 0)) per = 1.0;
        double sum = 0; int n = 0;
        foreach (var r in ById(w))
        {
            if (!BuysShipFuel(r)) continue;
            var (fuelG, qty) = Colonial.ChooseFuelGood(r, c, per);
            sum += r.Markets[fuelG].Price * (qty / per); n++;
        }
        return n == 0 ? 0 : perShip * (sum / n) / c.TransportDecay;
    }

    /// <summary>国の州を番号の順に並べた写し（足す順を州の並びに依らなくする）。</summary>
    private static List<Region> ById(World w)
    {
        var l = new List<Region>(w.Regions);
        l.Sort((x, y) => x.Id.CompareTo(y.Id));
        return l;
    }

    /// <summary>(1716) c212ts 海運の容量の不動点（純関数・状態を書かない）＝月の歩（Step）の規則で容量が変わらない値。開幕の解き（(1906) で旗を焼き込み＝Simulation.SolveOpeningTransport・0＝Simulation.SolveOpeningStockCredit）が読む。
    /// (1885) c261sr Step の順＝減耗 cap'＝(1−d)×cap → 船の買い〈沈んだ分 cap−cap'＋建てる速さ r×(T−cap)〉（ShipWantPerRegion・買い切れる時）→ cap＋r×(T−cap)。これが cap に等しい値＝目標 T（r と d の値に依らない）。
    /// 投資家の居る州が無い国は Step が船を買わない（買い手の州が 0）＝減耗だけ＝0。r＝0（投資家あり）か d＝0（投資家なし）は全ての値が不動点＝今の値を返す。</summary>
    internal static double ShipFixedPoint(World w, Coefficients c)
    {
        bool inv = false;
        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) { inv = true; break; }
        if (inv) return c.TransportBuildRate > 0 ? Target(w, c) : w.ShipCapacity;
        return c.TransportDecay > 0 ? 0.0 : w.ShipCapacity;
    }

    /// <summary>(1725) c215te 減耗の後の海運の容量（純関数）。月の歩（Step）と開幕の解き（Simulation.SolveOpeningTransport）が同じこの 1 本を読む。</summary>
    internal static double ShipAfterDecay(double cap, Coefficients c) => System.Math.Max(0, cap * (1 - c.TransportDecay));

    /// <summary>(1725) c215te 船の買いの州ごとの量（帆船の隻数・純関数）。(1885) c261sr ＝〈この月に沈んだ分（減耗の前の容量 capBefore−減耗の後の容量）＋(目標−capBefore)×建てる速さ〉×船腹 1 あたりの働き÷帆船 1 隻の積む重さ÷投資家の居る州の数。
    /// 働き（帆船と汽船の割合の混ぜ）を掛けるのは、足りない分を帆船の仕事で数えるため＝汽船で買えば隻数は汽船の倍だけ少なくて済む。
    /// 買い切れる時の月の後の容量＝capBefore＋r×(目標−capBefore)＝不動点が目標ちょうど（旧〈(目標−減耗の後の容量)×r〉は 0.898×目標に止まった）。容量が目標の r÷(r−d) 倍以上なら 0（船を売らない）。
    /// 1 単位の数が 0 以下か投資家の居る州が無ければ 0（(2100) c313ds 塵の桁の崖 1e-9 を消した）。月の歩（BuyShips）と開幕の解き（解いた容量の保ちの買い）が同じこの 1 本を読む。</summary>
    internal static double ShipWantPerRegion(World w, Coefficients c, double target, double capBefore)
    {
        double sunk = capBefore - ShipAfterDecay(capBefore, c);
        double gapUnits = (sunk + (target - capBefore) * c.TransportBuildRate) * SeaWorkOf(w, c).Mix(w.ShipSteamShare, c) / c.ShipLoadPerUnit;
        if (gapUnits <= 0) return 0;
        int regCount = 0;
        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) regCount++;
        return regCount == 0 ? 0 : gapUnits / regCount;
    }

    /// <summary>州から海へ出る港までの陸の距離（km）。港の州は 0。内陸の州は清算と同じ港（直前の清算が借りた外国の港、無ければ自国の港）。海へ出る港が無ければ無限。</summary>
    internal static double SeaPortKm(Region r)
    {
        if (r.IsPort) return 0;
        if (r.LastTransitPortName.Length > 0)
            for (int k = 0; k < 2; k++) { var (name, km) = r.PortLink(k); if (name == r.LastTransitPortName) return km; }
        var own = r.PortLink(2);
        return own.Name.Length > 0 ? own.LandKm : double.PositiveInfinity;
    }

    /// <summary>船の市場の、国で 1 つの読み：SteamMult＝汽船 1 隻が帆船の何隻分か（門が閉じれば 0）・Fuel＝汽船 1 隻の一生の燃料の費用・SailOn と SteamOn＝国のどこかの州に在庫か流れ（前の月の産出＋輸入）のある財。</summary>
    internal readonly record struct ShipView(double SteamMult, double Fuel, bool SailOn, bool SteamOn)
    {
        /// <summary>1 隻の船の力（帆船の時間の単位）＝積む重さ×汽船の倍。</summary>
        internal double Power(Coefficients c, int g) => c.ShipLoadPerUnit * (g == c.ShipTier2GoodId ? SteamMult : 1.0);
        /// <summary>船の力 1 あたりの費用＝(代金＋燃料〔汽船だけ〕)÷1 隻の船の力。売り手の並びと残りの需要の財の選びが同じこの 1 本を読む。</summary>
        internal double Cost(Coefficients c, int g, double unit) => (unit + (g == c.ShipTier2GoodId ? Fuel : 0.0)) / Power(c, g);
    }

    internal static ShipView ViewShips(World w, Coefficients c)
    {
        double steamMult = SeaWorkOf(w, c).SteamMult(c) * Discovery.GoodGate(w.Region, c.ShipTier2GoodId);
        bool sail = false, steam = false;
        foreach (var r in w.Regions)
            foreach (int g in c.ShipGoodIds)
            {
                if (g < 0 || g >= r.Markets.Length) continue;
                var m = r.Markets[g];
                if (!(m.Stock > 1e-9 || m.LastProduced + m.LastImport > 0)) continue;
                if (g == c.ShipTier2GoodId) steam = true; else sail = true;
            }
        steam &= steamMult > 0;
        return new ShipView(steamMult, steam ? ShipFuelCost(w, c) : 0.0, sail, steam);
    }

    /// <summary>州が欲しがる船の財＝国のどこかに在庫か流れのある財のうち、この州の値段で船の力 1 あたりが一番安い物（無ければ帆船）。買い切れなかった残りの需要の記帳と、開幕の解き（Simulation.SolveOpeningTransport）が読む。</summary>
    internal static int ShipGoodWanted(Region r, Coefficients c, in ShipView v)
    {
        int pick = -1, sail = -1; double best = 0;
        foreach (int g in c.ShipGoodIds)
        {
            if (g < 0 || g >= r.Markets.Length) continue;
            bool steam = g == c.ShipTier2GoodId;
            if (!steam && sail < 0) sail = g;
            if (!(steam ? v.SteamOn : v.SailOn)) continue;
            double cost = v.Cost(c, g, r.Markets[g].Price);
            if (pick < 0 || cost < best) { pick = g; best = cost; }
        }
        return pick >= 0 ? pick : sail;
    }

    /// <summary>船の売り手 1 つ＝州×財。Power＝1 隻の船の力・Cost＝船の力 1 あたりの費用（港までの陸の運賃と燃料を含む）・Src＝代金と運賃の率（買いの側 ProcureNationalFrom に渡す）。</summary>
    internal readonly record struct ShipSeller(int Good, double Power, double Cost, NationalSrc Src);

    /// <summary>国の中の船の売り手を船の力 1 あたりの費用の安い順に並べる（同じ費用は州の番号の順・買わない）。買い手の州の場所は費用に入らない＝船は港から自分で走る。
    /// 内陸の州は、港までの陸の運賃（線路の買いと同じ率・距離は清算と同じ港まで・倍率は清算の港までの脚と同じ売り手の州の陸の倍率）が代金に乗る。海へ出る港の無い州は入らない。</summary>
    internal static List<ShipSeller> ShipSellers(World w, Coefficients c, in ShipView v)
    {
        var l = new List<ShipSeller>();
        (double Even, double TotalPot)? basis = null; double railTarget = 0;
        foreach (var r in w.Regions)
        {
            double km = SeaPortKm(r);
            if (!double.IsFinite(km)) continue;
            foreach (int g in c.ShipGoodIds)
            {
                if (g < 0 || g >= r.Markets.Length || (g == c.ShipTier2GoodId && !(v.SteamMult > 0))) continue;
                var m = r.Markets[g];
                if (!(m.Stock > 0 && m.Price > 0)) continue;
                var src = new NationalSrc(r, m.Price, 0, 0, 0, 0, 0);
                if (km > 0)
                {
                    if (r.RailTrack > 0 && basis is null) { basis = RailNeedBasis(w, c); railTarget = RailTarget(w); }   // 線路の無い州は取り分を読まない
                    var (k, railK) = LandMul(w, c, r, railTarget, basis ?? (0.0, 0.0));
                    double fr = c.FreightRatePer10Mm * (km * k) / Diplomacy.DistanceNormKm;
                    src = new NationalSrc(r, m.Price * (1.0 + fr), fr, k, railK, 0, 0);
                }
                l.Add(new ShipSeller(g, v.Power(c, g), v.Cost(c, g, src.Unit), src));
            }
        }
        l.Sort((x, y) => { int d = x.Cost.CompareTo(y.Cost); if (d == 0) d = x.Src.Src!.Id.CompareTo(y.Src.Src!.Id); return d != 0 ? d : x.Good.CompareTo(y.Good); });
        return l;
    }

    /// <summary>船の買い手の州 1 つの、この月の控え（月の歩の中だけ）。Rem＝まだ欲しい量（船の力＝帆船の時間の単位）・Bud＝月の初めの貯蓄から使った分を引いた残り・X＝今の売り手への注文（船の力）・Short＝その注文が貯蓄で決まった。</summary>
    private sealed class ShipBuyer(Region r, Pop payer, double want)
    {
        internal readonly Region R = r; internal readonly Pop Payer = payer;
        internal double Rem = want, Bud = Budget(payer), X; internal bool Short;
    }

    /// <summary>船の買い（国の船腹へ、買った隻数×積む重さを足す）。買い手＝投資家の居る州（量は均等・払うのは商人、居なければ投資家）、売り手＝同じ国の船の在庫のある州を船の力 1 あたりの費用の安い順（ShipSellers）。欲しい量は船の力で数える。戻り値＝足した船腹と、その内の汽船。
    /// 売り手の並びは全ての買い手で同じ＝安い売り手から順に、買い手ごとの〈残りの量〉と〈残りの貯蓄で払える量〉の小さい方を足し、在庫が足りなければ全員を同じ比で縮める。足す順は州の番号の順＝結果は州の並びに依らない（線路のある内陸の売り手の運賃だけは、国の産出の和と線路の目標の和を州の並びのまま足すので、並びを変えると丸めの桁が動きうる）。貯蓄は月の初めの額で読む。
    /// 需要の記帳：買えた分は売り手の州（Procure が記す）。買い切れず、まだ払える残りは買い手の州の 1 つの財（ShipGoodWanted）に記す＝品切れの合図。払えない残りは記さない。</summary>
    private static (double Total, double Steam) BuyShips(World w, Coefficients c, double target, double shipPreDecay)
    {
        double perUnit = ShipWantPerRegion(w, c, target, shipPreDecay);   // 開幕の解き（保ちの買い）と同じ純関数
        if (!(perUnit > 0) && !double.IsNaN(perUnit)) return (0, 0);   // NaN は先へ通す（下の需要の記帳に出る＝毒を隠さない）
        double addTotal = 0, addSteam = 0;
        var buyers = new List<ShipBuyer>();
        foreach (var r in ById(w))
            if (r.InvestorPopIndex >= 0)
                buyers.Add(new ShipBuyer(r, r.Pops[r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex], perUnit * c.ShipLoadPerUnit));
        var view = ViewShips(w, c);   // 残りの需要の財の候補は、買う前の盤で読む
        var rec = Instruments.On ? Instruments.ShipBuyOf(w) : null;
        w.Cost[CostLedger.TransportBuyScans] += w.Regions.Count * c.ShipGoodIds.Length;   // 計算量の台帳（診断）：売り手の並びで見た州×財と、下の売り手×買い手（計算に触れない）
        foreach (var s in ShipSellers(w, c, view))
        {
            var from = s.Src.Src!;
            w.Cost[CostLedger.TransportBuyScans] += buyers.Count;
            double ask = 0;
            foreach (var b in buyers)
            {
                double can = b.Bud / s.Src.Unit * s.Power;
                b.Short = can < b.Rem;
                b.X = b.Short ? can : b.Rem;
                if (!(b.X > 0)) b.X = 0;
                ask += b.X;
            }
            if (!(ask > 0)) break;   // 全員が買い終えたか、貯蓄が尽きた
            double stock = from.Markets[s.Good].Stock * s.Power, f = stock < ask ? stock / ask : 1.0;
            foreach (var b in buyers)
            {
                if (!(b.X > 0)) continue;
                double x = b.X * f, q = x / s.Power;
                double got = ProcureNationalFrom(w, s.Good, q, b.Payer, s.Src), add = got * c.ShipLoadPerUnit;
                b.Rem = System.Math.Max(0, b.Rem - x);   // 割り当てで引く（買えた量の丸めを次の売り手へ回さない）
                b.Bud = b.Short && f >= 1.0 ? 0.0 : System.Math.Max(0, b.Bud - q * s.Src.Unit);
                if (!(add > 0)) continue;
                w.ShipCapacity += add; addTotal += add; if (rec is not null) rec.Paid += got * s.Src.Unit;
                rec?.Bought(b.R, from, s.Good == c.ShipTier2GoodId, got * s.Power);
                if (s.Good == c.ShipTier2GoodId) addSteam += add;
            }
        }
        foreach (var b in buyers)
        {
            int g = ShipGoodWanted(b.R, c, view);
            double power = view.Power(c, g), noted = 0;
            if (!(b.Rem <= 0) && g >= 0)
            {
                var m = b.R.Markets[g];
                double q = b.Rem / power;
                noted = m.Price > 0 ? System.Math.Min(q, b.Bud / m.Price) : q;
                m.LastDemand += noted;
            }
            rec?.Left(perUnit * c.ShipLoadPerUnit, b.Rem, noted * power);
        }
        return (addTotal, addSteam);
    }

    /// <summary>線路を敷く州 1 つの、この月の買いの控え（月の歩の中だけ）。Rem＝まだ欲しい対の量・Bud＝月の初めの貯蓄から使った分を引いた残り・Srcs＝財ごとの他州の候補（着値の安い順）・At＝今読んでいる候補・
    /// Pick＝この回の売り手・X＝この回の対の量・Got と NatGot＝財ごとに買えた量とその内の他州の分・Stock0 と Price0＝月の初めの自州の在庫と値段（計器だけが読む）。</summary>
    private sealed class RailBuyer(Region r, Pop investor, double want, double terrLay, int n)
    {
        internal readonly Region R = r; internal readonly Pop Investor = investor;
        internal readonly double Want = want, TerrLay = terrLay, Savings0 = Budget(investor);
        internal double Rem = want, Bud = Budget(investor), X;
        internal readonly List<NationalSrc>?[] Srcs = new List<NationalSrc>?[n]; internal readonly int[] At = new int[n]; internal readonly NationalSrc[] Pick = new NationalSrc[n];
        internal readonly double[] Got = new double[n], NatGot = new double[n], Stock0 = new double[n], Price0 = new double[n];
    }

    /// <summary>国の全ての州の線路の財と機関車（goods）を、対で（全ての財に同じ量）買う。結果は州の並びの順に依らない。
    /// ① 州ごとに、自州の在庫だけでそろう対を先に買う。
    /// ② 残りは回に分ける：州ごとに、財ごとの売り手（自州の残り・無ければ着値が一番安い他州）へ、欲しい残りと貯蓄で払える量の小さい方を注文する。売り手の在庫が注文の和に足りなければ同じ比で縮め、対の量は縮みの大きい方の財にそろえる。
    ///   売り手が尽きた州は次の回で次に安い州へ進む。縮みが一番大きい売り手は回ごとに必ず尽きる＝回の数は売り手の数で終わる。
    /// 貯蓄は月の初めの額で読む（この月の売り上げの受け取りは次の月に使う）。φ と運賃は敷く前の線路で読む＝線路は全ての州が買い終えてから足す。
    /// (2188) c336dm 需要の記帳：記す対の量 noted＝max(買えた対, min(want, 貯蓄÷Σ州の値段))。買った分は売り手の州の Procure が記し、買い手の州には残りだけを足す（同じ買いを 2 つの市場に記さない）。
    /// 品切れの需要は残す（在庫では縛らない＝品不足の合図）。金の無い需要は市場に来ていないので記さない。</summary>
    private static void BuyRail(World w, Coefficients c, int[] goods, double target, Instruments.RailMonth? rm)
    {
        if (!(target > 0)) return;
        int n = goods.Length;
        var basis = RailNeedBasis(w, c);
        var buyers = new List<RailBuyer>();
        foreach (var r in w.Regions)
        {
            if (r.InvestorPopIndex < 0) continue;
            double need = target * RailNeedShare(w, basis, r);
            double tPre = r.RailTrack;
            double wantCap = c.TransportBuildRate * System.Math.Max(0, need - tPre) + c.TransportDecay * System.Math.Min(tPre, need);
            int ti = (int)r.Terrain;
            double terrLay = ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0;
            if (!(terrLay > 0)) terrLay = 1.0;
            double want = wantCap / c.TransportCapPerUnit * terrLay / n;
            rm?.Pre(r, need);
            if (!(want > 1e-9)) { rm?.Post(r, 0.0, 0.0); continue; }
            w.Cost[CostLedger.TransportBuyScans] += n;   // (1485) 計算量の台帳（診断）：買いに進んだ州で見た財の数（計算に触れない）
            buyers.Add(new RailBuyer(r, r.Pops[r.InvestorPopIndex], want, terrLay, n));
        }
        if (buyers.Count == 0) return;
        // 売り手の残り（州×財）。買いの記帳の丸めに依らず、割り当てた量をここから引く。
        var left = new Dictionary<Region, double>[n];
        var asked = new Dictionary<Region, double>[n];
        for (int k = 0; k < n; k++)
        {
            left[k] = new Dictionary<Region, double>(w.Regions.Count); asked[k] = new Dictionary<Region, double>();
            foreach (var r in w.Regions)
            {
                var m = r.Markets[goods[k]];
                left[k][r] = m.Stock > 1e-9 && m.Price > 1e-9 ? m.Stock : 0.0;
            }
        }
        foreach (var b in buyers)   // ① 自州の在庫だけでそろう対（ほかの州の買いと重ならない）
        {
            double x = b.Rem, unit = 0;
            for (int k = 0; k < n; k++)
            {
                var m = b.R.Markets[goods[k]];
                b.Stock0[k] = m.Stock; b.Price0[k] = m.Price;
                b.Pick[k] = new NationalSrc(b.R, m.Price, 0, 0, 0, 0, 0);
                x = System.Math.Min(x, left[k][b.R]); unit += m.Price;
            }
            b.X = x > 0 ? System.Math.Min(x, b.Bud / unit) : 0.0;
            Take(b);
        }
        while (true)   // ② 残りを回に分けて買う
        {
            foreach (var a in asked) a.Clear();
            bool any = false;
            foreach (var b in buyers)
            {
                b.X = 0;
                if (!(b.Rem > 1e-9)) continue;
                double unit = 0;
                for (int k = 0; k < n; k++) { b.Pick[k] = Seller(b, k); unit += b.Pick[k].Unit; if (b.Pick[k].Src is null) { b.Rem = 0; break; } }
                double x = b.Rem > 0 ? System.Math.Min(b.Rem, b.Bud / unit) : 0.0;
                if (!(x > 1e-9)) { b.Rem = 0; continue; }   // 売り手か貯蓄が尽きた
                b.X = x; any = true;
                for (int k = 0; k < n; k++) { var s = b.Pick[k].Src!; asked[k][s] = asked[k].GetValueOrDefault(s) + x; }
            }
            if (!any) break;
            foreach (var b in buyers)
            {
                if (!(b.X > 0)) continue;
                double f = 1.0;
                for (int k = 0; k < n; k++) { var s = b.Pick[k].Src!; f = System.Math.Min(f, left[k][s] / asked[k][s]); }
                b.X *= f;
            }
            foreach (var b in buyers) if (b.X > 0) Take(b);
        }
        foreach (var b in buyers)
        {
            double sumP = 0, bought = double.PositiveInfinity;
            for (int k = 0; k < n; k++) { sumP += b.R.Markets[goods[k]].Price; bought = System.Math.Min(bought, b.Got[k]); }
            double noted = sumP <= 0 ? b.Want : System.Math.Max(bought, System.Math.Min(b.Want, b.Savings0 / sumP));   // (2188) 記す対の量（和が 0 以下は割れない＝want）
            for (int k = 0; k < n; k++)
            {
                b.R.Markets[goods[k]].LastDemand += System.Math.Max(0, noted - b.Got[k]);   // (2188) 買えなかった残りだけ（丸めの負だけを 0 で受ける）
                b.R.RailTrack += b.Got[k] * c.TransportCapPerUnit / b.TerrLay;
                rm?.Procured(b.R, b.Want, b.Got[k] - b.NatGot[k], b.Stock0[k], b.Price0[k]);
            }
            rm?.Post(b.R, b.Got[0], b.Got[1]);
        }

        // この回の売り手：自州に残りがあれば自州、無ければ着値の安い順に残りのある他州（残りは減るだけ＝読む場所は戻らない）。
        NationalSrc Seller(RailBuyer b, int k)
        {
            if (left[k][b.R] > 1e-9) return new NationalSrc(b.R, b.R.Markets[goods[k]].Price, 0, 0, 0, 0, 0);
            var l = b.Srcs[k] ??= NationalSources(w, c, b.R, goods[k], target, basis);
            while (b.At[k] < l.Count && !(left[k][l[b.At[k]].Src!] > 1e-9)) b.At[k]++;
            return b.At[k] < l.Count ? l[b.At[k]] : default;
        }
        // 対 b.X を Pick の売り手から買い、控えを進める（後の財は前の財の買えた量を超えて買わない＝丸めの分）。
        void Take(RailBuyer b)
        {
            if (!(b.X > 0)) return;
            double q = b.X, unit = 0;
            for (int k = 0; k < n; k++)
            {
                var ns = b.Pick[k]; var s = ns.Src!; int gi = goods[k];
                double got;
                if (ReferenceEquals(s, b.R)) got = InternationalMarket.Procure(w, s, gi, q, b.Investor);
                else
                {
                    rm?.NatPre(w, b.R, gi, q, b.Investor);
                    got = ProcureNationalFrom(w, gi, q, b.Investor, ns);
                    rm?.NatPost(b.R, got);
                    b.NatGot[k] += got;
                }
                b.Got[k] += got; q = System.Math.Min(q, got);
                left[k][s] = System.Math.Max(0, left[k][s] - b.X); unit += ns.Unit;   // 割り当ての和は残りを超えない（max は丸めの負だけを受ける）
            }
            b.Rem -= b.X; b.Bud -= b.X * unit;
        }
    }

    /// <summary>(1473) 国の中の買いの候補 1 つ：Src＝売り手の州（候補なしは null）・Unit＝着値＝値段×(1＋運賃の率)・Fr＝運賃の率・K と RailK は売り手の州の陸の倍率・KA と RailKA は買い手の州の陸の倍率。</summary>
    internal readonly record struct NationalSrc(Region? Src, double Unit, double Fr, double K, double RailK, double KA, double RailKA);

    /// <summary>(1473) 国の中の買いの候補の並び（買わない・読むだけ）：同じ国の他の州のうち、在庫と値段が立ち陸の道でつながる州を、着値の安い順に返す（同じ値は州の番号の順＝州の並びに依らない）。
    /// 候補なし（座標なし・在庫のある州なし）は空。</summary>
    internal static List<NationalSrc> NationalSources(World w, Coefficients c, Region r, int gi, double target, (double Even, double TotalPot) basis)
    {
        var l = new List<NationalSrc>();
        var ca = Climate.CityCoord(r.Name);
        if (ca.Lat == 0 && ca.Lon == 0) return l;
        var (kA, railKA) = LandMul(w, c, r, target, basis);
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
            l.Add(new NationalSrc(b, mb.Price * (1.0 + fr), fr, kB, railKB, kA, railKA));
        }
        l.Sort((x, y) => { int d = x.Unit.CompareTo(y.Unit); return d != 0 ? d : x.Src!.Id.CompareTo(y.Src!.Id); });
        return l;
    }

    /// <summary>(1473) 投資家の使える貯蓄（負は 0）。</summary>
    private static double Budget(Pop p) => System.Math.Max(0, p.Savings.Value);

    /// <summary>国の中の買い：州の在庫で足りない線路・機関車（deficit 単位）を、同じ国（w）の他の州 1 つの在庫から、買い手の州の投資家が買う（どの州からかは BuyRail が選ぶ）。
    /// 売り買いは Procure を売り手の州で呼ぶ（売り手の州の在庫・売り上げ・需要の記帳と、売り手の生産者への払いは州の調達と同じ道）。
    /// 運賃＝荷価×FreightRatePer10Mm×陸の等価距離÷DistanceNormKm。陸の等価距離は清算の陸の道（BilateralMarket.PairKmCore の viaLand）と同じ形＝道の距離×½×(両端の陸の倍率の和)・陸の倍率＝((1−φ)×馬の地形の費用＋φ×鉄道の地形の費用×RailCostFraction)×LandSeaCostRatio（清算の州ごとの線路の道と同じ）。
    /// 運賃の払い先は清算の陸の運びの記帳（railRecv と freightPool）の形を国の中に写す：両端の鉄道の分（φ×鉄道の費用×LandSeaCostRatio÷両端の倍率の和）は端の州の投資家へ（買い手の州の分は払い手自身＝動かさない）・残りは国の商人へ。
    /// 陸の道が無い州（座標が無い・道の距離が無限）からは買わない。船の買い（BuyShips）も同じ払いを使う（陸の脚は売り手の州から港まで＝買い手の側の倍率は 0）。戻り値＝買えた単位。
    /// (1473) 買いの側：選んだ候補 ns から deficit 単位まで（貯蓄÷運賃つきの値段で縛る）買い、運賃を払う。戻り値＝買えた単位。</summary>
    internal static double ProcureNationalFrom(World w, int gi, double deficit, Pop investor, NationalSrc ns)   // internal：試験が NationalSources と並べて直に呼ぶ
    {
        if (ns.Src is not { } src) return 0;
        double bestUnit = ns.Unit, bestFr = ns.Fr, bestK = ns.K, bestRailK = ns.RailK, kA = ns.KA, railKA = ns.RailKA;
        double take = System.Math.Min(deficit, Budget(investor) / bestUnit);
        if (!(take > 0)) return 0;   // 分け合いで小さくなった量も買う（塵で切ると対の片方だけが残る）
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
}
