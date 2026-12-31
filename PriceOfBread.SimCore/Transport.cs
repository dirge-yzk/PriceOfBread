namespace PriceOfBread.SimCore;

public static class Transport
{
    /// <summary>月の輸送の段（州の月が全部終わった後）。ships＝州の月の前に立てた商船の注文（PlanShips）。州の月で届いた分を、ここで買って船腹へ足す。null＝この月は商船の注文が無い。</summary>
    internal static void Step(World w, Coefficients c, ShipOrders? ships = null)
    {
        var rm = Instruments.On ? Instruments.RailMonthBegin(w, c) : null;
        foreach (var r in w.Regions) r.RailTrack = System.Math.Max(0, r.RailTrack * (1 - c.TransportDecay));
        w.ShipCapacity = ShipAfterDecay(w.ShipCapacity, c);   // (1725) 減耗の後の容量＝開幕の解きと同じ純関数
        double railGate = RailBuyGate(w) ? 1.0 : 0.0;   // (1457) 未発見の国も世界のどこかが作れれば輸入で買う（作るのは自国の発見の門）
        BuyRail(w, c, [c.RailGoodId, c.LocoGoodId], RailTarget(w) * railGate, rm);   // 鉄道の目標は陸の潜在量
        double shipBefore = w.ShipCapacity;
        var (shipAdd, steamAdd) = BuyShips(w, c, ships);
        if (shipAdd > 0)
        {
            double s = (w.ShipSteamShare.Value * shipBefore + steamAdd) / w.ShipCapacity;
            w.ShipSteamShare = new Share(s >= 0 ? System.Math.Min(1.0, s) : 0.0);
        }
        if (c.ShipSteamCoalPerMonth > 0) BuyShipFuel(w, c);
        if (rm is not null) Instruments.ShipMonthEnd(w);
    }

    /// <summary>商船の目標の船腹＝国の海の荷の全部を運ぶ帆船の時間の和÷船腹 1 あたりの働き（今の帆船と汽船の割合）。荷は、この四半期のここまでの清算の平均の、通った荷と、海が使えずに通らなかった荷（四半期の頭では、前の四半期の 3 回の平均）。国をまたぐ荷は自分の端の分だけ＝両端の国の目標の和で 1 度。荷は両端のどちらの国の船でも運べる。陸の荷は数えない。本国と植民地の間の荷も、ほかの海の荷と同じにここで 1 度だけ数える。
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

    /// <summary>重さ 1 の荷が片方の端の州から取る帆船の時間（月）＝(海の km÷速さ＋港の待ちの割合×港の月)÷2。両端で 1 回の片道になる。清算の成約がこれで海の残りを引く（両端の国に船が在れば端ごと・片方の国だけなら、その国が両端の分）。</summary>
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

    /// <summary>国の船の力＝船腹×船腹 1 あたりの働き（帆船の時間の単位）×乗組のそろう割合。清算の海の残り（国ごとに 1 つ・月の清算ごとに満ちる）と、陸の荷の運賃の配りが読む（海の荷の運賃は、運んだ国の船主が受け取る）。船の目標（Target）は乗組を読まない＝人の足りない国が船を買い増さない。</summary>
    internal static double ShipPower(World w, Coefficients c) => w.ShipCapacity * SeaWorkOf(w, c).Mix(w.ShipSteamShare, c) * CrewFill(w, c);

    /// <summary>乗組のそろう割合＝Σ州（乗組の割り×前の月にその州で労働の届いた比）×(払い手の貯蓄が 1 か月の乗組の代金に足りる割合)。船か乗組の無い盤は 1。前の月の配り率を読む＝新しい状態は持たない。</summary>
    internal static double CrewFill(World w, Coefficients c)
    {
        if (!(c.ShipCrewPerLoad > 0) || !(w.ShipCapacity > 0)) return 1.0;
        double missing = 0, wage = 0; var b = ShareBasis(w, c);
        foreach (var r in ById(w)) { double s = SeaShare(b, r, c); var m = r.Markets[Catalog.LaborId]; missing += s * m.LastRation.Rest; wage += s * m.Price; }
        double due = c.ShipCrewPerLoad * w.ShipCapacity * wage, held = Budget(ShipPayers(w));
        return (1.0 - missing) * (due > held ? held / due : 1.0);
    }

    /// <summary>船腹 1 の乗組の月の代金＝乗組の労働×州の労働の値段（乗組の割りの平均）。</summary>
    private static double CrewCost(World w, Coefficients c)
    {
        if (!(c.ShipCrewPerLoad > 0)) return 0;
        double wage = 0; var b = ShareBasis(w, c);
        foreach (var r in ById(w)) wage += SeaShare(b, r, c) * r.Markets[Catalog.LaborId].Price;
        return c.ShipCrewPerLoad * wage;
    }

    /// <summary>今の船が 1 か月に運べる重さ（両端で数えた重さ＝潜在量と同じ数え方）＝船の力÷荷の重さ 1 あたりの平均の時間。国の荷が遠いほど船も力も増えるので、遠さは消える。荷の無い国は港の月だけで割る。AI の土地の損得の見込みだけが読む。〔例外 ⑨ 台帳番号待ち〕の見込みの内：自国の船だけを数え、相手の国の船で運べる分は見ない（船の少ない国の見込みは低く出る）。</summary>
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
            var buyer = r.Pops[ShipPayerIndex(r)];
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
    /// (1885) c261sr Step の順＝減耗 cap'＝(1−d)×cap → 船の買い〈沈んだ分 cap−cap'＋建てる速さ r×(T−cap)〉（ShipWant・買い切れる時）→ cap＋r×(T−cap)。これが cap に等しい値＝目標 T（r と d の値に依らない）。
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

    /// <summary>国の商船の欲しい量（帆船の隻数・純関数）＝〈この月に沈む分（減耗の前の容量 capBefore−減耗の後の容量）＋(目標−capBefore)×建てる速さ〉×船腹 1 あたりの働き÷帆船 1 隻の積む重さ。
    /// 働き（帆船と汽船の割合の混ぜ）を掛けるのは、足りない分を帆船の仕事で数えるため＝汽船で買えば隻数は汽船の倍だけ少なくて済む。
    /// 買い切れる時の月の後の容量＝capBefore＋r×(目標−capBefore)＝不動点が目標ちょうど。容量が目標の r÷(r−d) 倍以上なら 0（船を売らない）。投資家の居る州が 1 つも無い国は 0。</summary>
    internal static double ShipWant(World w, Coefficients c, double target, double capBefore)
    {
        double sunk = capBefore - ShipAfterDecay(capBefore, c);
        double units = (sunk + (target - capBefore) * c.TransportBuildRate) * SeaWorkOf(w, c).Mix(w.ShipSteamShare, c) / c.ShipLoadPerUnit;
        if (units <= 0) return 0;
        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) return units;
        return 0;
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

    /// <summary>船の財の、国で 1 つの読み：SteamMult＝汽船 1 隻が帆船の何隻分か（門が閉じれば 0）・Fuel＝汽船 1 隻の一生の燃料の費用・Crew＝1 隻の一生の乗組の費用（帆船も汽船も同じ）。</summary>
    internal readonly record struct ShipView(double SteamMult, double Fuel, double Crew)
    {
        /// <summary>1 隻の船の力（帆船の時間の単位）＝積む重さ×汽船の倍。</summary>
        internal double Power(Coefficients c, int g) => c.ShipLoadPerUnit * (g == c.ShipTier2GoodId ? SteamMult : 1.0);
        /// <summary>船の力 1 あたりの費用＝(代金＋乗組＋燃料〔汽船だけ〕)÷1 隻の船の力。</summary>
        internal double Cost(Coefficients c, int g, double unit) => (unit + Crew + (g == c.ShipTier2GoodId ? Fuel : 0.0)) / Power(c, g);
    }

    internal static ShipView ViewShips(World w, Coefficients c)
    {
        double steamMult = SeaWorkOf(w, c).SteamMult(c) * Discovery.GoodGate(w.Region, c.ShipTier2GoodId);
        return new ShipView(steamMult, steamMult > 0 ? ShipFuelCost(w, c) : 0.0, CrewCost(w, c) * c.ShipLoadPerUnit / c.TransportDecay);
    }

    /// <summary>州 1 つの商船の注文（月の中だけの値）。Q＝船の財ごとの隻数（Coefficients.ShipGoodIds の並び）・Haul＝港までの陸の運賃（Unit は使わない。港の州は率 0）・Seen＝注文を立てた時に数えた、財ごとの〈在庫＋造船所が今の計画で作れる量〉（贅沢の割り当ての見込みだけが読む）。</summary>
    internal readonly record struct ShipOrder(Region R, double[] Q, NationalSrc Haul, double[] Seen);

    /// <summary>国の商船の、この月の注文。Rows＝注文の立つ州（州の番号の順）・Power＝財ごとの 1 隻の船の力・Want と Asked＝欲しい量と、払える分に縮めた後の注文（船の力）・Crew＝今の船の乗組の労働の注文（州ごと）。</summary>
    internal sealed class ShipOrders(List<ShipOrder> rows, double[] power, double want, double asked, List<(Region R, double Q)>? crew = null)
    {
        internal readonly List<(Region R, double Q)> Crew = crew ?? [];
        internal readonly List<ShipOrder> Rows = rows; internal readonly double[] Power = power; internal readonly double Want = want, Asked = asked;
        /// <summary>州 r の注文（無ければ null）。州の月（EconomyStep.Run）へ渡す。乗組の在る州は、船の財の後ろに乗組の労働を 1 つ足す。</summary>
        internal double[]? Of(Region r)
        {
            double[]? ships = null; foreach (var o in Rows) if (ReferenceEquals(o.R, r)) { ships = o.Q; break; }
            foreach (var (cr, q) in Crew) if (ReferenceEquals(cr, r)) { var all = new double[Power.Length + 1]; ships?.CopyTo(all, 0); all[^1] = q; return all; }
            return ships;
        }
    }

    /// <summary>商船の払い手＝国の全ての州の商人（商人の居ない州は投資家）。州の番号の順。払いは貯蓄の比（World.Transfer）。</summary>
    private static List<Pop> ShipPayers(World w)
    {
        var l = new List<Pop>();
        foreach (var r in ById(w)) { int i = ShipPayerIndex(r); if (i >= 0) l.Add(r.Pops[i]); }
        return l;
    }

    /// <summary>州の商船の払い手の層（Region.Pops の並び）＝商人。商人の居ない州は投資家。どちらも居なければ −1。</summary>
    internal static int ShipPayerIndex(Region r) => r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex;

    /// <summary>この月の船の代金と乗組の賃金の見込みを、州の払い手ごとに分けた額（w.Regions の並び・書かない）。贅沢の割り当て（EconomyStep.ResidualLambda）が引く。州の月の前に 1 度だけ、全ての州の分を決める＝州を回る順に依らない。
    /// 国の和＝Σ船の注文（注文×先月の届いた割合。在庫と造船所の見込み ShipOrder.Seen を超えては届かない）×値段×(1＋港までの陸の運賃)＋Σ乗組の注文×先月の届いた割合×労働の値段。
    /// 割り方＝払い手の貯蓄の比（実の払い World.Transfer と同じ）。実の払いは買い物の後の貯蓄の比なので、貯める州は見込みより多く払う（和は合う）。汽船の燃料は入らない（買う時に残っている石炭が、州の月の前には分からない）。</summary>
    internal static double[] ShipDues(World w, Coefficients c, ShipOrders? ships)
    {
        var dues = new double[w.Regions.Count];
        if (ships is null) return dues;
        double due = 0, held = Budget(ShipPayers(w));
        foreach (var o in ships.Rows)
            for (int k = 0; k < o.Q.Length; k++) { var m = o.R.Markets[c.ShipGoodIds[k]]; due += Math.Min(m.LastRation.Of(o.Q[k]), o.Seen[k]) * (m.Price * (1.0 + o.Haul.Fr)); }
        foreach (var (r, q) in ships.Crew) { var m = r.Markets[Catalog.LaborId]; due += m.LastRation.Of(q) * m.Price; }
        if (held == 0) return dues;
        for (int i = 0; i < dues.Length; i++) { int p = ShipPayerIndex(w.Regions[i]); if (p >= 0) dues[i] = due * (Budget(w.Regions[i].Pops[p]) / held); }
        return dues;
    }

    private static double Budget(List<Pop> pops) { double s = 0; foreach (var p in pops) s += Budget(p); return s; }

    /// <summary>国の港につながる州（州の番号の順）と、港までの陸の運賃。海へ出る港の無い州は入らない。</summary>
    private static List<(Region R, NationalSrc Haul)> ShipPorts(World w, Coefficients c)
    {
        var ports = new List<(Region R, NationalSrc Haul)>();
        (double Even, double TotalPot)? basis = null; double railTarget = 0;
        foreach (var r in ById(w))
        {
            double km = SeaPortKm(r);
            if (!double.IsFinite(km)) continue;
            NationalSrc haul = new(r, 0, 0, 0, 0, 0, 0);
            if (km > 0)
            {
                if (r.RailTrack > 0 && basis is null) { basis = RailNeedBasis(w, c); railTarget = RailTarget(w); }   // 線路の無い州は取り分を読まない
                var (k, railK) = LandMul(w, c, r, railTarget, basis ?? (0.0, 0.0));
                haul = new(r, 0, c.FreightRatePer10Mm * (km * k) / Diplomacy.DistanceNormKm, k, railK, 0, 0);
            }
            ports.Add((r, haul));
        }
        return ports;
    }

    /// <summary>船の財 g の、国で見込める量（在庫＋先月に作った量）の和と、それで重みをつけた平均の代金（港までの陸の運賃を足す）。見込みが 0 の財の代金は、州の値段の単純な平均。商船の財の選びと、港の得（PortGain）が同じ値段を読む。</summary>
    private static (double Seen, double Unit) ShipPrice(List<(Region R, NationalSrc Haul)> ports, int g)
    {
        double seen = 0, pay = 0, plain = 0;
        foreach (var (r, haul) in ports) { var m = r.Markets[g]; double s = m.Stock + m.LastProduced, unit = m.Price * (1.0 + haul.Fr); seen += s; pay += s * unit; plain += unit; }
        return (seen, seen > 0 ? pay / seen : ports.Count > 0 ? plain / ports.Count : 0);
    }

    /// <summary>設備 1（月に重さ 1 の荷を待ちなしで扱う）の月の得＝空く船の月×船腹 1 を 1 か月持つ費用（船の値段×(月の減り＋国債の利回りの月の率)÷1 隻の積む重さ＋乗組）。国で 1 つ。
    /// 荷 1 は両端で港の月を半分ずつ取る。混ざった船隊は、荷のうち帆船が運ぶ分 (1−汽船の割合)÷混ぜ と残りの汽船の分で、港の月と費用を足す。石炭は港で焚かないので入らない。</summary>
    internal static double PortGain(World w, Coefficients c)
    {
        double bySail = w.ShipSteamShare.Rest / SeaWorkOf(w, c).Mix(w.ShipSteamShare, c);
        double keep = c.TransportDecay + Calendar.MonthlyOf(w.GovBondRatePerYear); var ports = ShipPorts(w, c);
        double gain = 0, crew = CrewCost(w, c);
        foreach (int g in c.ShipGoodIds)
        {
            bool st = g == c.ShipTier2GoodId; double part = st ? 1.0 - bySail : bySail;
            if (part != 0) gain += part * (st ? c.ShipSteamPortMonths : c.ShipSailPortMonths) * (ShipPrice(ports, g).Unit * keep / c.ShipLoadPerUnit + crew);
        }
        return gain * 0.5;
    }

    /// <summary>開幕の港の設備（助走の終わりに 1 回）：近代の港を知る国の港の州で、得が持つ費用を超え、払う投資家が居れば潜在量、でなければ 0＝門を長く続けた時に行き着く所。知らない国の設備は触らない。</summary>
    internal static void OpenPorts(World w, Coefficients c)
    {
        var view = ViewPorts(w, c, false);
        if (view.Gain == 0) return;
        foreach (var r in w.Regions)
            if (r.IsPort) r.PortCapacity = r.InvestorPopIndex >= 0 && view.Gain > PortKeepCost(w, c, PortUnitCost(r, c)) ? System.Math.Max(0, r.LastTradePotential) : 0;
    }

    /// <summary>設備 1 を持つ月の費用＝建設費×(四半期の減り÷3＋国債の利回りの月の率)。</summary>
    internal static double PortKeepCost(World w, Coefficients c, double unitCost)
        => unitCost * (Calendar.MonthlyOf(c.PortDecay) + Calendar.MonthlyOf(w.GovBondRatePerYear));

    /// <summary>港の建設を決める、国で 1 つの読み：Gain＝設備 1 の月の得（助走の間と、蒸気の動力〔近代の港〕を知らない国は 0＝建てない）・Throughput＝港の州の取扱高の和（国庫の分の割り）。</summary>
    public readonly record struct PortView(double Gain, double Throughput);
    internal static PortView ViewPorts(World w, Coefficients c, bool frozen)
        => frozen || !Discovery.SteamPower(w.Discovered) ? default : new PortView(PortGain(w, c), w.PortThroughputTotal());

    /// <summary>設備 1 の建設費＝労働と製材の、州の市場の代金。</summary>
    internal static double PortUnitCost(Region r, Coefficients c)
        => c.PortLaborPerUnit * r.Markets[Catalog.LaborId].Price + c.PortLumberPerUnit * r.Markets[Catalog.LumberId].Price;

    /// <summary>州の港の、この四半期の建設の額。Units＝足したい設備・UnitCost＝設備 1 の建設費・Investor と State＝投資家と国庫が払う額。
    /// 投資家は貯蓄の決まった割合まで、国庫は予算の行（World.PortStateBudget）×fund まで出せる。和が要る額を超えたら、2 つの財布を同じ比で縮める。足りなければ出せるだけ。
    /// 投資家の払い・国庫の請求・贅沢の取り置き・計器が同じこの 1 本を読む。読む時点が違うので（請求は四半期の締め月の始め・払いは清算の後）、額は一致しない。</summary>
    internal readonly record struct PortBill(double Units, double UnitCost, double Investor, double State);
    internal static PortBill PortBillOf(World w, Region r, Coefficients c, in PortView view, Share fund)
    {
        if (view.Gain == 0 || !r.IsPort || r.InvestorPopIndex < 0 || r.InvestorPopIndex >= r.Pops.Count) return default;
        double unit = PortUnitCost(r, c), units = PortWant(r.PortCapacity, r.LastTradePotential, view.Gain, PortKeepCost(w, c, unit), unit, c);
        if (units == 0) return new(0, unit, 0, 0);
        double investor = c.PortInvestFrac.Of(r.Pops[r.InvestorPopIndex].Savings), state = fund.Of(w.PortStateBudget(r, view.Throughput));
        double due = units * unit, held = investor + state, f = due >= held ? 1.0 : due / held;   // held 0 なら要る額が必ず上＝1
        return new(units, unit, investor * f, state * f);
    }

    /// <summary>この四半期に港へ足したい設備（built＝減る前の設備）。得が費用を超えなければ 0。超えれば、減った分を埋め、足りない分（潜在量−減った後の設備）を、3 か月の得の超えが建設費に占める割合ずつ詰める。足りない分より多くは建てない。
    /// 得か費用が数でなければ数でない値を返す＝隠さない。</summary>
    internal static double PortWant(double built, double potential, double gain, double keep, double unitCost, Coefficients c)
    {
        if (gain <= keep) return 0;
        double left = c.PortDecay.Remaining(built), gap = potential - left;
        if (gap <= 0) return 0;
        return System.Math.Min(gap, built - left + gap * System.Math.Min(1.0, Calendar.PerMonthToPerQuarter(gain - keep) / unitCost));
    }

    /// <summary>国の商船の欲しい量を、州の市場の注文に割る（州の月の前に 1 回・買わない・書かない）。capBefore＝減耗の前の船腹。注文も乗組も無ければ null。
    /// 乗組：船腹×船腹 1 の労働を、海の荷が取る船の時間の比で州へ割る（荷の無い国は均等）。乗組の代金を先に取り置き、残りの貯蓄で船を注文する。
    /// 財：国の港につながる州の〈在庫＋先月に作った量〉＝見込み。船の力 1 あたりの費用（見込みで重みをつけた平均の代金＋港までの陸の運賃＋燃料）の安い財から見込みまで、使い切った残りは船の力で数えた見込みの比で上乗せする。どの財の見込みも 0 なら帆船。
    /// 州：在庫＋Σ造船所の〈能力×前の月の材料の届き〉（＝造船所が今の計画で作れる量）の比。海へ出る港の無い州は入らない。国のどこも 0 なら、投資家が居て海へ出る港の在る州へ均等＝外国から買う合図。
    /// 払い手の貯蓄の和が、代金と港までの陸の運賃に足りなければ、全ての注文を同じ比で縮める＝払えない注文は市場に来ない。足す順は州の番号の順。</summary>
    internal static ShipOrders? PlanShips(World w, Coefficients c, double capBefore)
    {
        double want = ShipWant(w, c, Target(w, c), capBefore), held = Budget(ShipPayers(w)); int n = c.ShipGoodIds.Length;
        var crew = new List<(Region R, double Q)>();
        if (c.ShipCrewPerLoad > 0 && capBefore > 0)
        {
            var b = ShareBasis(w, c); double labor = c.ShipCrewPerLoad * capBefore, wages = capBefore * CrewCost(w, c), paid = wages > held ? held / wages : 1.0;
            foreach (var r in ById(w)) { double hands = labor * SeaShare(b, r, c) * paid; if (hands > 0) crew.Add((r, hands)); }
            held = System.Math.Max(0, held - wages);   // 〔例外 比率 台帳番号待ち〕乗組の代金を船の注文より先に取り置く（今ある船を動かす費用が先。全部を同じ比で縮めるには、清算まで縮みの比を覚える欄が要る）
        }
        if (!(want > 0) && !double.IsNaN(want)) return crew.Count > 0 ? new ShipOrders([], new double[n], 0, 0, crew) : null;   // NaN は先へ通す（州の需要の記帳に出る＝毒を隠さない）
        var view = ViewShips(w, c);
        var ports = ShipPorts(w, c); double seats = 0;
        foreach (var (r, _) in ports) if (r.InvestorPopIndex >= 0) seats++;
        w.Cost[CostLedger.TransportBuyScans] += ports.Count * n;   // 計算量の台帳（診断）：割りで見た州×財
        double[] power = new double[n], seen = new double[n], cost = new double[n], units = new double[n];
        int sail = -1; double seenPower = 0;
        for (int k = 0; k < n; k++)
        {
            int g = c.ShipGoodIds[k]; power[k] = view.Power(c, g);
            if (g != c.ShipTier2GoodId && sail < 0) sail = k;
            if (!(power[k] > 0)) continue;   // 未発見の汽船
            (seen[k], double unit) = ShipPrice(ports, g);
            if (seen[k] > 0) { cost[k] = view.Cost(c, g, unit); seenPower += seen[k] * power[k]; }
        }
        double rem = want * c.ShipLoadPerUnit;
        for (var done = new bool[n]; rem > 0;)
        {
            int p = -1;
            for (int k = 0; k < n; k++) if (!done[k] && seen[k] > 0 && (p < 0 || cost[k] < cost[p])) p = k;
            if (p < 0) break;
            double x = Math.Min(rem, seen[p] * power[p]);
            units[p] = x / power[p]; rem -= x; done[p] = true;
        }
        if (!(rem <= 0))
            for (int k = 0; k < n; k++)
                if (seenPower > 0) units[k] += rem * (seen[k] / seenPower); else if (k == sail) units[k] = rem / power[k];
        var rows = new List<ShipOrder>(); double[][] q = new double[ports.Count][], at = new double[ports.Count][]; double due = 0, asked = 0;
        for (int i = 0; i < q.Length; i++) { q[i] = new double[n]; at[i] = new double[n]; }
        for (int k = 0; k < n; k++)
        {
            if (units[k] == 0) continue;
            int g = c.ShipGoodIds[k]; double tot = 0;
            for (int i = 0; i < q.Length; i++)
            {
                var r = ports[i].R; double x = r.Markets[g].Stock;
                foreach (var pr in InternationalMarket.SellerCandidates(r, g, w)) if (pr.GoodId == g && Discovery.Gate(r, pr) > 0) x += pr.Capacity * pr.LastInputFill;   // 未発見の製法は作れない＝数えない
                q[i][k] = at[i][k] = x; tot += x;
            }
            for (int i = 0; i < q.Length; i++)
            {
                q[i][k] = tot > 0 ? units[k] * (q[i][k] / tot) : ports[i].R.InvestorPopIndex >= 0 ? units[k] / seats : 0.0;
                due += q[i][k] * (ports[i].R.Markets[g].Price * (1.0 + ports[i].Haul.Fr)); asked += q[i][k] * power[k];
            }
        }
        double f = due > held ? held / due : 1.0;
        for (int i = 0; i < q.Length; i++)
        {
            bool any = false;
            for (int k = 0; k < n; k++) { q[i][k] *= f; if (q[i][k] != 0) any = true; }
            if (any) rows.Add(new ShipOrder(ports[i].R, q[i], ports[i].Haul, at[i]));
        }
        return new ShipOrders(rows, power, want * c.ShipLoadPerUnit, asked * f, crew);
    }

    /// <summary>乗組の賃金：州の月で届いた労働（注文×その州の配り率）の代金を、国の払い手の全員が貯蓄の比で、その州の労働力の作り手へ払う。売れた量は州の月で記帳済み。
    /// 州の月の間に貯蓄が減って足りなければ、払えない分の労働を同じ比で州の在庫へ戻す（売れなかった事にする）。</summary>
    private static void PayCrew(World w, ShipOrders ships, Instruments.ShipBuy? rec)
    {
        double due = 0; foreach (var (r, q) in ships.Crew) { var m = r.Markets[Catalog.LaborId]; due += m.LastRation.Of(q) * m.Price; }
        var payers = ShipPayers(w); double held = Budget(payers), f = due > held ? held / due : 1.0;
        foreach (var (r, q) in ships.Crew)
        {
            var m = r.Markets[Catalog.LaborId]; double got = m.LastRation.Of(q);
            double paid = InternationalMarket.PaySales((w, payers), r, Catalog.LaborId, got * m.Price * f, w);
            if (f < 1.0) { double back = got * (1.0 - f); m.Stock += back; m.LastSold -= back; }
            rec?.CrewPaid(q, got * f, paid);
        }
    }

    /// <summary>商船の買い：州の月で届いた分（注文×その州の届いた比 Market.LastRation）を国の払い手の全員で買い、国の船腹へ隻数×積む重さを足す。戻り値＝足した船腹と、その内の汽船。
    /// 需要と品切れは州の月で記帳済み＝ここでは記さない。代金の受け手は国の買い付けと同じ道（InternationalMarket.Take）、内陸の州の港までの運賃は PayLandFreight。
    /// 州の月の間に払い手の貯蓄が減って足りなければ、全ての買いを同じ比で縮める（買わない分は州の在庫に残る）。</summary>
    private static (double Total, double Steam) BuyShips(World w, Coefficients c, ShipOrders? ships)
    {
        var rec = Instruments.On ? Instruments.ShipBuyOf(w) : null;
        if (ships is null) return (0, 0);
        PayCrew(w, ships, rec);
        double addTotal = 0, addSteam = 0, due = 0, bought = 0, paid = 0;
        double Got(in ShipOrder o, int k) { var m = o.R.Markets[c.ShipGoodIds[k]]; return Math.Min(o.Q[k] * m.LastRation.Value, m.Stock); }
        foreach (var o in ships.Rows)
            for (int k = 0; k < o.Q.Length; k++) if (o.Q[k] > 0) due += Got(o, k) * (o.R.Markets[c.ShipGoodIds[k]].Price * (1.0 + o.Haul.Fr));
        var payers = ShipPayers(w); double held = Budget(payers), f = due > held ? held / due : 1.0;
        List<Pop>? carriers = null;
        foreach (var o in ships.Rows)
            for (int k = 0; k < o.Q.Length; k++)
            {
                if (!(o.Q[k] > 0)) continue;
                int g = c.ShipGoodIds[k]; double got = Got(o, k) * f, px = o.R.Markets[g].Price;
                if (!(got > 0) || !(px > 0)) continue;
                InternationalMarket.Take(w, o.R, g, got, got * px, (w, payers));
                double freight = got * px * o.Haul.Fr;
                if (freight > 0) PayLandFreight(w, payers, o.Haul, freight, carriers ??= Carriers(ById(w)));
                double add = got * c.ShipLoadPerUnit;
                w.ShipCapacity += add; addTotal += add; if (g == c.ShipTier2GoodId) addSteam += add;
                bought += got * ships.Power[k]; paid += got * px + freight;
                rec?.Bought(g == c.ShipTier2GoodId, got * ships.Power[k]);
            }
        rec?.Month(ships.Want, ships.Asked, bought, paid);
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
    /// 陸の道が無い州（座標が無い・道の距離が無限）からは買わない。船の買い（BuyShips）も同じ運賃の払い（PayLandFreight）を使う（陸の脚は売り手の州から港まで＝買い手の側の倍率は 0）。戻り値＝買えた単位。
    /// (1473) 買いの側：選んだ候補 ns から deficit 単位まで（貯蓄÷運賃つきの値段で縛る）買い、運賃を払う。戻り値＝買えた単位。</summary>
    internal static double ProcureNationalFrom(World w, int gi, double deficit, Pop investor, NationalSrc ns)   // internal：試験が NationalSources と並べて直に呼ぶ
    {
        if (ns.Src is not { } src) return 0;
        double bestUnit = ns.Unit, bestFr = ns.Fr;
        double take = System.Math.Min(deficit, Budget(investor) / bestUnit);
        if (!(take > 0)) return 0;   // 分け合いで小さくなった量も買う（塵で切ると対の片方だけが残る）
        double px = src.Markets[gi].Price;
        double got = InternationalMarket.Procure(w, src, gi, take, investor);
        if (!(got > 0)) return 0;
        double freight = got * px * bestFr;
        if (!(freight > 0)) return got;
        PayLandFreight(w, [investor], ns, freight, Carriers(w.Regions));
        return got;
    }

    /// <summary>国の中の陸の運賃を払う：売り手の州の鉄道の分は売り手の州の投資家（居なければ州の人）へ、買い手の州の鉄道の分は動かさず（払い手自身）、残りは国の商人へ。</summary>
    private static void PayLandFreight(World w, List<Pop> payers, in NationalSrc ns, double freight, List<Pop> carriers)
    {
        var src = ns.Src!;
        double kSum = ns.KA + ns.K;
        double toSrcRail = kSum > 0 ? freight * ns.RailK / kSum : 0.0;
        double toOwnRail = kSum > 0 ? freight * ns.RailKA / kSum : 0.0;   // 買い手の州の鉄道の分＝払い手（買い手の州の投資家）自身＝動かさない
        if (toSrcRail > 0)
        {
            var srcInv = src.InvestorPopIndex >= 0 && src.InvestorPopIndex < src.Pops.Count && src.Pops[src.InvestorPopIndex].Size > 1e-9 ? new List<Pop> { src.Pops[src.InvestorPopIndex] } : src.Pops;
            World.Transfer((w, payers), (w, srcInv, null), toSrcRail, income: true);
        }
        double rest = freight - toSrcRail - toOwnRail;
        if (rest > 0) World.Transfer((w, payers), (w, carriers, null), rest, income: true);
    }

    /// <summary>陸の荷の運び手＝国の全ての州の商人（1 人も居なければ州の人）。並びは渡した州の順。</summary>
    private static List<Pop> Carriers(List<Region> regions)
    {
        var l = new List<Pop>();
        foreach (var r in regions) if (r.MerchantPop is { } mp) l.Add(mp);
        if (l.Count == 0) foreach (var r in regions) l.AddRange(r.Pops);
        return l;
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
