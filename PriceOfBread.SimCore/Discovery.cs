namespace PriceOfBread.SimCore;

public enum DiscoveryField { Institution, Idea, Process, Weapon, Product }

public enum WarDomain { None, Land, Sea, Air }

public readonly record struct DiscoveryRow(string Name, int Good, string Recipe, DiscoveryField Field, int Decade, WarDomain Domain = WarDomain.None, int Replaces = Catalog.ReplacesOwn, string After = "");

public static class Discovery
{
    public const double TermMax = 70.0, GateScore = 100.0;


    internal static double EngineerUse(Producer p)
    {
        double o = p.Output;
        if (!(o > 0)) return 0;
        foreach (var inp in p.Inputs)
            if (inp.GoodId == Catalog.AdvLaborId) return inp.QtyPerOutput > 0 ? o * inp.QtyPerOutput : 0;
        return 0;
    }

    internal static double ParentEngineers(int row, Producer rp, double[] eng)
    {
        var d = Catalog.Discoveries[row];
        int g0 = d.Replaces >= 0 ? d.Replaces : d.Good;
        double a = g0 >= 0 && g0 < eng.Length ? eng[g0] : 0;
        foreach (var inp in rp.Inputs)
        {
            int g = inp.GoodId;
            if (g < 0 || g >= eng.Length || g == g0 || Catalog.IsLaborGood(g)) continue;
            a += eng[g];
        }
        return a;
    }

    internal static double[] ParentEngineersByRow(World w, WorldView? view, Coefficients c)
        => ParentEngineersByRow(w, view, c, out _, out _);

    internal static double[] ParentEngineersByRow(World w, WorldView? view, Coefficients c, out Terms[] terms, out (double Replaced, double Cost)[] ratio)
        => ParentEngineersByRow(w, view, c, out terms, out ratio, out _, out _);

    /// <summary>(1776) 親の産業の技師 a（国×行）と、同じ親の財の集合で数えた世界の和 <paramref name="aWorld"/>・自国の全ての労働の使用 <paramref name="labor"/>（計器の列）。</summary>
    internal static double[] ParentEngineersByRow(World w, WorldView? view, Coefficients c, out Terms[] terms, out (double Replaced, double Cost)[] ratio, out double[] aWorld, out double labor)
    {
        var a = new double[Catalog.Discoveries.Length];
        aWorld = new double[Catalog.Discoveries.Length];
        ratio = new (double Replaced, double Cost)[Catalog.Discoveries.Length];
        terms = Score(w, view, c, includeKnown: true, null, ratio, a, aWorld, out _, out _, out labor);
        return a;
    }

    internal static double EngineerFactor(int row, double a, Coefficients c)
    {
        double d = (Catalog.Discoveries[row].Decade - Catalog.DiscoveryBaseDecade) / 10.0;
        if (!(d > 0)) return 1.0;
        if (!(a > 0)) return 0.0;
        double f = a / (a + c.DiscoveryEngineerHalfPerMonth * d);
        return PoliticalQuantities.Clamp01(f);
    }

    internal static double WorldAdvLabor(IEnumerable<World> worlds, out long visited)
    {
        double total = 0; long n = 0;
        foreach (var w in worlds)
            foreach (var r in w.Regions)
            {
                if (r.State != RegionState.Active) continue;
                foreach (var p in r.Producers)
                {
                    n++;
                    double u = EngineerUse(p);
                    if (!(u > 0) || p.GoodId < 0 || p.GoodId >= Catalog.Goods.Length || !(Gate(r, p) > 0)) continue;
                    total += u;
                }
            }
        visited = n;
        return total;
    }

    internal static double[] EngineersByGood(World w)
    {
        var eng = new double[Catalog.Goods.Length];
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active) continue;
            foreach (var p in r.Producers)
            {
                if (p.GoodId < 0 || p.GoodId >= eng.Length || !(Gate(r, p) > 0)) continue;
                eng[p.GoodId] += EngineerUse(p);
            }
        }
        return eng;
    }

    internal static double ClockStage(int row, double w, Coefficients c)
    {
        double d = (Catalog.Discoveries[row].Decade - Catalog.DiscoveryBaseDecade) / 10.0;
        if (!(d > 0)) return 1.0;
        double w0 = c.DiscoveryClockWorldPerMonth, width = c.DiscoveryClockRampWidth;
        if (!(w > 0) || !(w0 > 0) || !(width > 0)) return 0.0;
        double s = (w / (w0 * d) - 1.0) / width + 0.5;
        return PoliticalQuantities.Clamp01(s);
    }

    /// <summary>(1762) 旗 DiscoveryClockStock 1 の時計が動くか（技師の項が点いていて・参照の比と幅が正）。</summary>
    internal static bool StockClockOn(Coefficients c)
        => c.DiscoveryClockStock > 0 && c.DiscoveryEngineerHalfPerMonth > 0 && c.DiscoveryClockRefShare > 0 && c.DiscoveryClockRampWidth > 0;

    /// <summary>(1762) 生産者が使う労働の 3 財（平・農・高度）の月あたりの量。</summary>
    internal static double LaborUse(Producer p)
    {
        double o = p.Output;
        if (!(o > 0)) return 0;
        double u = 0;
        foreach (var inp in p.Inputs)
            if (Catalog.IsLaborGood(inp.GoodId) && inp.QtyPerOutput > 0) u += o * inp.QtyPerOutput;
        return u;
    }

    /// <summary>(1762) 世界の高度労働の使用 W（<see cref="WorldAdvLabor"/> と同じ足し順）と、同じ巡回で全ての労働の使用 <paramref name="labor"/>。
    /// (1776) <paramref name="engWorld"/> が非 null なら、同じ巡回で財ごとの技師（<see cref="EngineerUse"/>）の世界の和を積む（Nations の順・州の順・作り手の順＝決定的・訪れる作り手は増やさない）。</summary>
    internal static double WorldAdvAndLabor(IEnumerable<World> worlds, out long visited, out double labor, double[]? engWorld = null)
    {
        double total = 0, lab = 0; long n = 0;
        foreach (var w in worlds)
            foreach (var r in w.Regions)
            {
                foreach (var p in r.Producers)   // 州の State は見ない（本番の州は常に稼働中・Score の自国の巡回と同じ）
                {
                    n++;
                    if (p.GoodId < 0 || p.GoodId >= Catalog.Goods.Length || !(Gate(r, p) > 0)) continue;
                    lab += LaborUse(p);
                    double u = EngineerUse(p);
                    if (engWorld is not null) engWorld[p.GoodId] += u;
                    if (u > 0) total += u;
                }
            }
        visited = n; labor = lab;
        return total;
    }

    /// <summary>(1762) 1 四半期に積む知識の在庫（月）＝世界の高度労働の使用÷全ての労働の使用×3 か月。どちらかが正でなければ 0。</summary>
    internal static double KnowledgeGainMonths(double worldAdv, double labor)
        => labor > 0 && worldAdv > 0 ? Calendar.PerMonthToPerQuarter(worldAdv / labor) : 0;

    /// <summary>(1762) 旗 1 の時計の段：D＝在庫（月）÷(12×10×w_ref)＝十年の単位の知識・S＝(D÷d−1)÷幅＋0.5 を 0〜1 に。d≦0 の行は 1・在庫が正でなければ 0。</summary>
    internal static double ClockStageStock(int row, double knowMonths, Coefficients c)
    {
        double d = (Catalog.Discoveries[row].Decade - Catalog.DiscoveryBaseDecade) / 10.0;
        if (!(d > 0)) return 1.0;
        double wref = c.DiscoveryClockRefShare, width = c.DiscoveryClockRampWidth;
        if (!(knowMonths > 0) || !(wref > 0) || !(width > 0)) return 0.0;
        double dk = knowMonths / (Calendar.YearsToMonths(10.0) * wref);
        double s = (dk / d - 1.0) / width + 0.5;
        return PoliticalQuantities.Clamp01(s);
    }

    /// <summary>(1776) 旗 1 の自国の項：s＝自国の親の産業の技師 a÷同じ親の財の集合で数えた世界の和 <paramref name="aWorld"/>・s÷(s＋半分点)
    /// （規模で動かない＝親の産業が全ての国で一律に増えても s は同じ・1 国だけ増えればその国の s が上がり他の国が下がる）。
    /// d≦0 の行は 1・a か世界の和が正でないか非有限なら 0。旧の x＝a÷自国の全ての労働の使用（(1762)）から置き換えた（事前登録 m1776）。
    /// (1783) 半分点 <paramref name="half"/>＝1÷その月の国の数（世界の技師が国の数で等しく分かれた時の割合の国が 0.5）。係数 DiscoveryOwnHalfShare 0.005 から置き換えた（事前登録 m1783）。</summary>
    internal static double OwnWorldShare(int row, double a, double aWorld, double half)
    {
        double d = (Catalog.Discoveries[row].Decade - Catalog.DiscoveryBaseDecade) / 10.0;
        if (!(d > 0)) return 1.0;
        if (!(a > 0) || !(aWorld > 0) || !double.IsFinite(a) || !double.IsFinite(aWorld)) return 0.0;
        double sh = a / aWorld;
        double am = half > 0 ? half : 0;
        return PoliticalQuantities.Clamp01(sh / (sh + am));
    }

    internal static double OwnCapacity(int row, double a, Coefficients c)
    {
        double d = (Catalog.Discoveries[row].Decade - Catalog.DiscoveryBaseDecade) / 10.0;
        if (!(d > 0)) return 1.0;
        if (!(a > 0)) return 0.0;
        double am = c.DiscoveryOwnHalfPerMonth > 0 ? c.DiscoveryOwnHalfPerMonth : 0;
        double f = a / (a + am);
        return PoliticalQuantities.Clamp01(f);
    }

    public static bool Known(bool[]? known, int row) => row >= 0 && known is not null && row < known.Length && known[row];

    public static readonly int SteamRow = Catalog.DiscoveryRowOf(Catalog.LaborId, "蒸気機関");
    public static readonly int LocomotiveRow = Catalog.DiscoveryRowOf(Catalog.LocomotiveId, "");
    public static readonly int ReeferRow = Catalog.DiscoveryRowOf(Catalog.RefrigeratorId, "");
    public static bool SteamPower(bool[]? known) => Known(known, SteamRow);
    public static bool RailTransport(bool[]? known) => Known(known, LocomotiveRow);
    public static bool Refrigeration(bool[]? known) => Known(known, ReeferRow);

    public static readonly int PatentRow = Catalog.DiscoveryRowNamed("特許");
    public static readonly int JointStockRow = Catalog.DiscoveryRowNamed("株式会社");
    public static readonly int SocialismRow = Catalog.DiscoveryRowNamed("社会主義");
    public static readonly int CommunismRow = Catalog.DiscoveryRowNamed("共産主義");
    public static readonly int ImperialismRow = Catalog.DiscoveryRowNamed("帝国主義");
    public static readonly int FascismRow = Catalog.DiscoveryRowNamed("ファシズム");
    internal static double SpreadLiteracyRatio(double lit, double full)
        => !(lit > 0) ? 0.0 : !(full > 0) ? 1.0 : lit >= full ? 1.0 : lit / full;
    public static int IdeaRow(Ideology k) => k switch
    {
        Ideology.Socialism => SocialismRow, Ideology.Communism => CommunismRow,
        Ideology.Imperialism => ImperialismRow, Ideology.Fascism => FascismRow, _ => -1,
    };
    public static readonly int[] SpreadRows = Enumerable.Range(0, Catalog.Discoveries.Length).Where(r => IsSpread(Catalog.Discoveries[r].Field)).ToArray();
    private static readonly int[] SpreadSlots = Enumerable.Range(0, Catalog.Discoveries.Length).Select(r => System.Array.IndexOf(SpreadRows, r)).ToArray();
    public static int SpreadSlot(int row) => row >= 0 && row < SpreadSlots.Length ? SpreadSlots[row] : -1;
    public static bool IsSpread(DiscoveryField f) => f is DiscoveryField.Institution or DiscoveryField.Idea;

    internal static double SpreadSource(World a, int slot, double[] nat)
    {
        int row = SpreadRows[slot];
        if (Catalog.Discoveries[row].Field == DiscoveryField.Institution) return Known(a.Discovered, row) ? 1.0 : 0.0;
        int k = row == SocialismRow ? (int)Ideology.Socialism : row == CommunismRow ? (int)Ideology.Communism
              : row == ImperialismRow ? (int)Ideology.Imperialism : row == FascismRow ? (int)Ideology.Fascism : -1;
        return k >= 0 && k < nat.Length && nat[k] > 0 ? nat[k] : 0.0;
    }

    private static double SpreadNeed(int row, World w, double seatShare, double workerMil, double colonialShare, double popMil, ref double crisis, double decline, Coefficients c)
    {
        double s;
        if (row == PatentRow) s = w.EliteCore;
        else if (row == JointStockRow) s = seatShare;   // (1814) c242js 席 1 つの値段÷資本家の 1 人あたりの持ち金（JointStockNeedRatio・旧＝国の工場の席の値打ち÷国の年の所得〔(1803)〕）
        else if (row == SocialismRow) s = workerMil;
        else if (row == CommunismRow) s = workerMil;
        else if (row == ImperialismRow) s = colonialShare;
        else if (row == FascismRow) { if (double.IsNaN(crisis)) crisis = Ideologies.FascismCrisis(w); s = FasStrength(crisis, popMil, decline); }
        else s = 0;
        return PoliticalQuantities.Pos(s);
    }

    internal static double FasStrength(double crisis, double popMil, double decline) => crisis * popMil * decline;

    /// <summary>(1814) c242js 株式会社の必要性＝席 1 つの値段 P÷資本家の 1 人あたりの持ち金 a（無次元・係数なし）。
    /// P＝席 1 つの束の数×(1＋工賃の率)×国の席（Eligible な作り手の Scale）で重みを付けた州の束の費用の平均＝seatBundles×seatCostSum÷seatSum。
    /// a＝資本家の層の持ち金の正の和÷資本家の層の人数の和。席も人数も千人の単位＝〈働き口 1 つの資本〉÷〈資本家 1 人の持ち金〉で粒度に依らない。
    /// 端：席の和 0（事業が無い）・人数の和 0（興す人が居ない）・P が 0 以下は 0。持ち金の和が 0 以下は 1 人あたり 0 の極限＝+∞（Saturate が TermMax にする）。</summary>
    internal static double JointStockNeedRatio(double seatCostSum, double seatSum, double seatBundles, double capitalistSavings, double capitalistSize)
    {
        if (!(seatSum > 0) || !(capitalistSize > 0)) return 0.0;
        double price = seatBundles * seatCostSum / seatSum;
        if (!(price > 0)) return 0.0;
        return capitalistSavings > 0 ? price / (capitalistSavings / capitalistSize) : double.PositiveInfinity;
    }

    internal static double ScoreDecline(double standing, double? now)
    {
        if (now is not { } n || !(standing > 0) || !(n >= 0)) return 0.0;
        double d = (standing - n) / standing;
        return PoliticalQuantities.Clamp01(d);
    }

    public static double Gate(Region r, Producer p) => Gate(r, p, r.Discovered);
    public static double Gate(Region r, Producer p, bool[]? known)
    {
        if (p.SiteRow >= 0 && !p.SiteFound) return 0.0;
        int row = p.DiscoveryRow;
        double g = row >= 0 ? (Known(known, row) ? 1.0 : 0.0) : 1.0;
        if (p.OpenedByRow >= 0 && !Known(known, p.OpenedByRow)) return 0.0;
        int ret = p.RetiredByRow;
        return ret >= 0 && Known(known, ret) ? 0.0 : g;
    }

    public static double GoodGate(Region r, int gid)
    {
        double best = -1;
        foreach (var pr in r.Producers)
            if (pr.GoodId == gid && !Unfound(pr)) { double g = Gate(r, pr); if (g > best) best = g; }
        if (best < 0) { int row = Catalog.DefaultDiscoveryRowOf(gid); best = row < 0 ? 1.0 : Known(r.Discovered, row) ? 1.0 : 0.0; }
        return PoliticalQuantities.Clamp01(best);
    }

    /// <summary><paramref name="gateOf"/>＝生産者の並びの順の <c>Gate(r, 生産者, known)</c> の値（呼び手が同じ <paramref name="known"/> で計算したもの）。null は中で計算する。</summary>
    public static void GoodGates(Region r, double[] into, int n, bool[]? known, double[]? gateOf = null)
    {
        for (int g = 0; g < n; g++) into[g] = -1;
        var prs = r.Producers;
        for (int pi = 0; pi < prs.Count; pi++)
        {
            var pr = prs[pi];
            int g = pr.GoodId;
            if (g < 0 || g >= n || Unfound(pr)) continue;
            double x = gateOf is null ? Gate(r, pr, known) : gateOf[pi];
            if (x > into[g]) into[g] = x;
        }
        for (int g = 0; g < n; g++)
        {
            double b = into[g];
            if (b < 0) { int row = Catalog.DefaultDiscoveryRowOf(g); b = row < 0 ? 1.0 : Known(known, row) ? 1.0 : 0.0; }
            into[g] = PoliticalQuantities.Clamp01(b);
        }
    }

    private static bool Unfound(Producer p) => p.SiteRow >= 0 && !p.SiteFound;

    public static void UnionInto(IEnumerable<World> worlds, bool[] into)
    {
        System.Array.Clear(into);
        foreach (var w in worlds)
        {
            var k = w.Discovered;
            for (int r = 0; r < into.Length && r < k.Length; r++) if (k[r]) into[r] = true;
        }
    }

    /// <param name="NationCount">(1783) その月の国の数（MultiNationSim.Nations.Count）＝発見の自国の項の半分点 h＝1÷国の数の分母。無い見え方（国 1 つ・試験の見え方）は h＝0。</param>
    public sealed record WorldView(double[]? Contact, double[]? Loss = null, WorldMarket? Market = null, double? WorldAdvLabor = null, double? ScoreNow = null, double? KnowledgeMonths = null, double[]? EngWorld = null, int? NationCount = null);

    public sealed class WorldMarket
    {
        private readonly World?[] _w;
        private readonly double[]?[] _s;
        private readonly double[][] _x;
        private readonly double[][] _wt;
        public double[] Average { get; }

        internal WorldMarket(World?[] worlds, double[]?[] smoothed, double[][] inst, double[][] weight)
        {
            _w = worlds; _s = smoothed; _x = inst; _wt = weight;
            int ng = Catalog.Goods.Length;
            var num = new double[ng]; var den = new double[ng];
            for (int i = 0; i < _s.Length; i++)
            {
                var s = _s[i]; var x = _x[i]; var wt = _wt[i];
                if (s is null) continue;
                for (int g = 0; g < ng && g < s.Length && g < x.Length && g < wt.Length; g++)
                {
                    if (!(x[g] >= 0) || !(s[g] >= 0) || !(wt[g] > 0)) continue;
                    num[g] += wt[g] * s[g]; den[g] += wt[g];
                }
            }
            var avg = new double[ng];
            for (int g = 0; g < ng; g++) avg[g] = den[g] > 1e-12 ? num[g] / den[g] : NoPrice;
            Average = avg;
        }

        internal static WorldMarket Flat(double[] px)
        {
            var x = new double[px.Length]; var wt = new double[px.Length];
            for (int g = 0; g < px.Length; g++) { x[g] = px[g] >= 0 ? px[g] : NoPrice; wt[g] = 1.0; }
            return new WorldMarket([null], [px], [x], [wt]);
        }

        internal double Landed(int g, World buyer, double duty, double[] km)
        {
            var c = buyer.Coef;
            double num = 0, den = 0;
            for (int i = 0; i < _s.Length; i++)
            {
                var s = _s[i];
                if (s is null || g >= s.Length || g >= _x[i].Length || g >= _wt[i].Length) continue;
                double wt = _wt[i][g];
                if (!(_x[i][g] >= 0) || !(s[g] >= 0) || !(wt > 0)) continue;
                double fac;
                if (_w[i] is { } seller)
                {
                    double d = i < km.Length ? km[i] : double.NaN;
                    if (double.IsNaN(d))
                    {
                        d = ReferenceEquals(seller, buyer) ? 0 : Geo.DistanceKm(buyer.Latitude, buyer.Longitude, seller.Latitude, seller.Longitude);
                        if (i < km.Length) km[i] = d;
                    }
                    fac = 1.0 + c.TransportMargin * (1.0 + d / Diplomacy.DistanceNormKm) + duty;
                }
                else fac = 1.0;
                num += wt * s[g] * fac; den += wt;
            }
            return den > 1e-12 ? num / den : NoPrice;
        }

        internal int Sellers => _s.Length;
    }

    public const int LossDomains = (int)WarDomain.Air + 1;

    public readonly record struct Terms(double Tech, double Need, double Transmit)
    {
        public double Score => Tech + Need + Transmit;
    }

    public static int[][] CarriersByRow(IEnumerable<World> worlds)
    {
        int nr = Catalog.Discoveries.Length;
        var rep = new Producer?[nr];
        var downOf = new HashSet<int>?[Catalog.Goods.Length];
        var freeUse = new bool[Catalog.Goods.Length];
        foreach (var w in worlds)
            foreach (var r in w.Regions)
                foreach (var p in r.Producers)
                {
                    int row = p.DiscoveryRow;
                    if (row >= 0 && rep[row] is null) rep[row] = p;
                    foreach (var inp in p.Inputs)
                    {
                        if (inp.GoodId < 0 || inp.GoodId >= downOf.Length || inp.GoodId == p.GoodId) continue;
                        if (row < 0) freeUse[inp.GoodId] = true;
                        else if (Carries(p.GoodId) && Catalog.Goods[p.GoodId].Tier == GoodTier.Producer) (downOf[inp.GoodId] ??= new HashSet<int>()).Add(p.GoodId);
                    }
                }
        var res = new int[nr][];
        var tmp = new List<int>();
        for (int row = 0; row < nr; row++)
        {
            tmp.Clear();
            int g0 = Catalog.Discoveries[row].Good;
            if (Carries(g0)) tmp.Add(g0);
            if (rep[row] is { } p)
                foreach (var inp in p.Inputs)
                    if (Carries(inp.GoodId) && Catalog.Goods[inp.GoodId].Tier == GoodTier.Producer && !tmp.Contains(inp.GoodId)) tmp.Add(inp.GoodId);
            {
                int n0 = tmp.Count;
                var add = new SortedSet<int>();
                for (int i = 0; i < n0; i++)
                    if (!freeUse[tmp[i]] && downOf[tmp[i]] is { } ds) foreach (int g in ds) if (!tmp.Contains(g)) add.Add(g);
                foreach (int g in add) tmp.Add(g);
            }
            res[row] = [.. tmp];
        }
        return res;
        static bool Carries(int g) => g >= 0 && g < Catalog.Goods.Length && Catalog.Goods[g].Tier != GoodTier.Service && !Catalog.Goods[g].NonTradeable;
    }

    public static int[][] RowsByCarrier(int[][] carriers)
    {
        int ng = Catalog.Goods.Length;
        var lists = new List<int>?[ng];
        for (int row = 0; row < carriers.Length; row++)
            foreach (int g in carriers[row]) (lists[g] ??= new List<int>()).Add(row);
        var res = new int[ng][];
        for (int g = 0; g < ng; g++) res[g] = lists[g] is { } l ? [.. l] : [];
        return res;
    }

    public static Terms[] Evaluate(World w, WorldView? view, Coefficients c, bool includeKnown = false, double[]? realPrice = null, (double Replaced, double Cost)[]? ratioOut = null)
        => Score(w, view, c, includeKnown, realPrice, ratioOut);

    public const double NoPrice = -1.0;

    public static double[] InstantRealPrices(World w)
    {
        int ng = Catalog.Goods.Length;
        var prod = new double[ng]; var imp = new double[ng]; var dem = new double[ng]; var pxd = new double[ng];
        Aggregate(w, ng, prod, imp, dem, pxd);
        return InstantReal(w, ng, prod, imp, dem, pxd);
    }

    public static double PriceSmoothingQ(Coefficients c)
    {
        double a = PoliticalQuantities.Clamp01(c.FactoryMarginSmoothing);
        return 1.0 - (1.0 - a) * (1.0 - a) * (1.0 - a);
    }

    private static Terms[] Score(World w, WorldView? view, Coefficients c, bool includeKnown, double[]? realPrice = null, (double Replaced, double Cost)[]? ratioOut = null)
        => Score(w, view, c, includeKnown, realPrice, ratioOut, null, out _, out _);

    private static Terms[] Score(World w, WorldView? view, Coefficients c, bool includeKnown, double[]? realPrice, (double Replaced, double Cost)[]? ratioOut,
                                 double[]? engineerOut, out PriceBook? bookOut, out double[]? demOut)
        => Score(w, view, c, includeKnown, realPrice, ratioOut, engineerOut, null, out bookOut, out demOut, out _);

    /// <summary>(1776) <paramref name="worldOut"/>＝行ごとの世界の和（自国と同じ親の財の集合・計器の列）・<paramref name="laborOut"/>＝自国の全ての労働の使用（計器の列・<paramref name="engineerOut"/> が非 null の時だけ数える）。</summary>
    private static Terms[] Score(World w, WorldView? view, Coefficients c, bool includeKnown, double[]? realPrice, (double Replaced, double Cost)[]? ratioOut,
                                 double[]? engineerOut, double[]? worldOut, out PriceBook? bookOut, out double[]? demOut, out double laborOut)
    {
        bookOut = null; demOut = null; laborOut = double.NaN;
        double[]? contact = view?.Contact;
        double[]? loss = view?.Loss;
        var market = view?.Market;
        var rows = Catalog.Discoveries;
        int nr = rows.Length, ng = Catalog.Goods.Length;
        var res = new Terms[nr];
        var refP = Catalog.RefPrices;
        var prod = new double[ng]; var imp = new double[ng]; var dem = new double[ng]; var pxd = new double[ng];
        var canMake = new bool[ng];
        var rep = new Producer?[nr];
        bool engOn = c.DiscoveryEngineerHalfPerMonth > 0;
        bool poolOn = engOn && c.DiscoveryClockWorldPerMonth > 0 && c.DiscoveryClockRampWidth > 0;
        bool stockOn = StockClockOn(c);   // (1762) 旗 1＝在庫の時計と自国の比の項（旧の poolOn の道より先に読む）
        double labN = 0;
        double[]? eng = engOn || engineerOut is not null ? new double[ng] : null;
        if (engineerOut is not null) System.Array.Fill(engineerOut, double.NaN);
        if (worldOut is not null) System.Array.Fill(worldOut, double.NaN);
        var recipes = new List<Producer>?[ng];
        int nAct = Aggregate(w, ng, prod, imp, dem, pxd);
        double seatCostSum = 0, seatSum = 0, capSavings = 0, capSize = 0;   // (1814) c242js 株式会社の必要性の材料：席で重みを付けた束の費用の和・席の和・資本家の層の持ち金の正の和と人数の和（国の全ての州）
        double seatBundles = FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac);   // 席 1 つの束の数×(1＋工賃の率)＝P÷束の費用
        foreach (var r in w.Regions)
        {
            double seats = 0;
            foreach (var fp in r.Producers) if (FactoryEquipment.Eligible(fp)) seats += fp.Scale;
            if (seats > 0) { seatCostSum += seats * EconomyStep.BundleCost(r, c); seatSum += seats; }
            if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count)
            {
                var cp = r.Pops[r.InvestorPopIndex];
                if (cp.Size > 0) capSize += cp.Size;
                if (cp.Savings.Value > 0) capSavings += cp.Savings.Value;   // 負の持ち金は足さない
            }
            foreach (var p in r.Producers)
            {
                int row = p.DiscoveryRow;
                if (row >= 0 && rep[row] is null) rep[row] = p;
                if (p.GoodId < 0 || p.GoodId >= ng || !(Gate(r, p) > 0)) continue;
                canMake[p.GoodId] = true;
                if (eng is not null) eng[p.GoodId] += EngineerUse(p);
                if (engineerOut is not null) labN += LaborUse(p);   // (1776) 計器の列だけ（旧の自国の比 x＝a÷L_n を同じ盤面で数え直す）＝自国の項は世界の割合へ置き換えた
                var lr = recipes[p.GoodId] ??= new List<Producer>(2);
                bool seen = false; foreach (var q in lr) if (q.RecipeName == p.RecipeName) { seen = true; break; }
                if (!seen) lr.Add(p);
            }
        }
        if (engineerOut is not null) laborOut = labN;
        if (nAct == 0) return res;
        double ownHalf = view?.NationCount is int nc && nc > 0 ? 1.0 / nc : 0.0;   // (1783) 自国の項の半分点＝1÷国の数（見え方に国の数が無い盤面＝比べる国が無い＝0）
        double[]? engW = view?.EngWorld ?? eng;   // (1776) 世界の財ごとの技師の和（見え方に無い盤面＝国 1 つ・試験の見え方は自国を世界とみなす）
        double wClock = double.NaN;
        if (poolOn)
        {
            if (view?.WorldAdvLabor is { } wv) wClock = wv;
            else { wClock = 0; foreach (double e in eng!) wClock += e; }
        }
        double kClock = stockOn && view?.KnowledgeMonths is { } kv ? kv : 0;   // (1762) 世界の在庫が無い盤面（国 1 つの Simulation）は 0＝d＞0 の行の技術の項は 0
        double[] real;
        if (realPrice is { } rpx && rpx.Length >= ng) real = rpx;
        else real = w.DiscoveryPrice is { } dpx && dpx.Length >= ng ? dpx : InstantReal(w, ng, prod, imp, dem, pxd);
        var alive = new bool[ng];
        for (int g = 0; g < ng; g++) alive[g] = Alive(dem[g], prod[g], imp[g]);
        double plv = w.NominalOf(1.0);
        double selfScale = plv > 0 ? w.CostPriceLevel / plv : 1.0;
        if (!(selfScale > 0)) selfScale = 1.0;
        double railCost = double.NaN;
        double duty = market is null ? 0 : System.Math.Max(0, InternationalMarket.TariffRate(w, w.Coef));
        var book = new PriceBook(real, alive, market, recipes, selfScale, w, duty);
        bookOut = book; demOut = dem;
        double landPress = 0, seaPress = 0;
        if (w.SelfPower is { } sp)
        {
            landPress = Share(sp.NeedLand, ArmyShape.LandPotential(sp));
            seaPress = Share(sp.NeedSea, sp.NavalPower);
        }
        double popSum = 0, workerMilSum = 0, colonialPop = 0, milSum = 0;
        foreach (var r in w.Regions)
        {
            bool colonial = r.Tier == RegionTier.Colonial;
            foreach (var p in r.Pops)
            {
                if (p.IsSoldier || !(p.Size > 0)) continue;
                popSum += p.Size;
                if (p.Militancy > 0) { milSum += p.Size * p.Militancy; if (p.ClassId == PopClass.Worker) workerMilSum += p.Size * p.Militancy; }
                if (colonial) colonialPop += p.Size;
            }
        }
        double workerMil = popSum > 1e-12 ? workerMilSum / popSum : 0, colonialShare = popSum > 1e-12 ? colonialPop / popSum : 0, popMil = popSum > 1e-12 ? milSum / popSum : 0;
        double crisis = double.NaN;
        double decline = ScoreDecline(w.ScoreStanding, view?.ScoreNow);   // (1578) 板の他の 7 欄は計器だけが読む＝Instruments.IdeaBoardOf へ移した
        double spreadLit = double.NaN;
        var reach = w.SpreadReach;
        for (int row = 0; row < nr; row++)
        {
            if (!includeKnown && Known(w.Discovered, row)) continue;
            {
                int after = Catalog.DiscoveryAfter[row];
                if (after >= 0 && !Known(w.Discovered, after)) continue;
            }
            var d = rows[row];
            bool spread = IsSpread(d.Field);
            var rp = rep[row];
            if (!spread && rp is null) continue;
            double ratio = 1.0;
            if (spread && c.SpreadLiteracyFull.Value > 0 && d.Decade > Catalog.DiscoveryBaseDecade)
            {
                if (double.IsNaN(spreadLit)) spreadLit = PoliticalQuantities.AvgLiteracy(w, coreOnly: true);
                ratio = SpreadLiteracyRatio(spreadLit, c.SpreadLiteracyFull.Value);
            }
            if (spread)
            {
                double sNeed = SpreadNeed(row, w, JointStockNeedRatio(seatCostSum, seatSum, seatBundles, capSavings, capSize), workerMil, colonialShare, popMil, ref crisis, decline, c);
                double hNeed = NeedHalf(d.Field, c);
                int slot = SpreadSlot(row);
                double xr = reach is not null && slot >= 0 && slot < reach.Length ? reach[slot] : 0;
                res[row] = new Terms(TermMax * ratio, Saturate(sNeed, hNeed), Saturate(xr, c.DiscoveryContactHalf));
                continue;
            }
            double wSum = 0, wDom = 0;
            foreach (var inp in rp!.Inputs)
            {
                int g = inp.GoodId;
                if (g < 0 || g >= ng) continue;
                double wt = inp.QtyPerOutput * refP[g];
                if (!(wt > 0)) continue;
                double sup = prod[g] + (imp[g] > 0 ? imp[g] : 0);
                double dom = sup > 1e-12 ? prod[g] / sup : canMake[g] ? 1.0 : 0.0;
                wSum += wt; wDom += wt * dom;
            }
            double push = wSum > 0 ? wDom / wSum : 1.0;
            double aRow = eng is not null ? ParentEngineers(row, rp!, eng) : double.NaN;
            if (engineerOut is not null && row < engineerOut.Length) engineerOut[row] = aRow;
            double aWorldRow = engW is not null && (stockOn || worldOut is not null) ? ParentEngineers(row, rp!, engW) : double.NaN;   // (1776) 自国と同じ親の財の集合で数えた世界の和
            if (worldOut is not null && row < worldOut.Length) worldOut[row] = aWorldRow;
            double tech = stockOn && d.Decade > Catalog.DiscoveryBaseDecade ? TermMax * ClockStageStock(row, kClock, c) * OwnWorldShare(row, aRow, aWorldRow, ownHalf)
                        : poolOn && d.Decade > Catalog.DiscoveryBaseDecade ? TermMax * ClockStage(row, wClock, c) * OwnCapacity(row, aRow, c)
                                                                            : TermMax * (engOn ? EngineerFactor(row, aRow, c) : ratio) * push;
            double s = 0, half = 1;
            switch (d.Field)
            {
                case DiscoveryField.Process:
                case DiscoveryField.Product:
                    if (d.Replaces == Catalog.LandFreight && double.IsNaN(railCost)) railCost = RailCostIndex(w, book, rp!);
                    s = ReplacedStrength(row, rp!, book, dem, railCost, out double vRep, out double vCost);
                    if (ratioOut is not null && row < ratioOut.Length) ratioOut[row] = (vRep, vCost);
                    half = NeedHalf(d.Field, c);
                    break;
                case DiscoveryField.Weapon:
                {
                    int dom = (int)d.Domain;
                    double lossI = loss is not null && dom < loss.Length && loss[dom] > 0 ? loss[dom] : 0;
                    s = (d.Domain == WarDomain.Sea ? seaPress : landPress) + lossI;
                    half = c.DiscoveryNeedHalfWeapon;
                    break;
                }
            }
            double need = Saturate(s, half);
            double x = contact is not null && row < contact.Length ? contact[row] : 0;
            double trans = Saturate(x, c.DiscoveryContactHalf);
            res[row] = new Terms(tech, need, trans);
        }
        return res;

        static double Share(double need, double own) => need > 1e-12 ? need / (need + (own > 0 ? own : 0)) : 0;
    }

    public static double NeedHalf(DiscoveryField f, Coefficients c) => f switch
    {
        DiscoveryField.Process => c.DiscoveryNeedHalfProcess, DiscoveryField.Weapon => c.DiscoveryNeedHalfWeapon,
        DiscoveryField.Institution => c.DiscoveryNeedHalfInstitution, DiscoveryField.Idea => c.DiscoveryNeedHalfIdea,
        _ => c.DiscoveryNeedHalfProduct,
    };
    private static int Aggregate(World w, int ng, double[] prod, double[] imp, double[] dem, double[] pxd)
    {
        int nAct = 0;
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active) continue;
            nAct++;
            int mn = System.Math.Min(r.Markets.Length, ng);
            for (int g = 0; g < mn; g++)
            {
                var m = r.Markets[g];
                prod[g] += m.LastProduced; imp[g] += m.LastImport - m.LastExport; dem[g] += m.LastDemand;
                pxd[g] += m.Price * m.LastDemand;
            }
        }
        return nAct;
    }

    private static double[] InstantReal(World w, int ng, double[] prod, double[] imp, double[] dem, double[] pxd)
    {
        double pl = w.NominalOf(1.0);
        var x = new double[ng + 1];
        for (int g = 0; g < ng; g++)
        {
            double v = pl > 0 && Alive(dem[g], prod[g], imp[g]) ? pxd[g] / dem[g] / pl : NoPrice;
            x[g] = v >= 0 ? v : NoPrice;
        }
        x[ng] = LandFreightPrice(w);
        return x;
    }

    private static bool Alive(double dem, double prod, double imp) => dem > 1e-9 && prod + (imp > 0 ? imp : 0) > 1e-9;

    internal static (double[] Inst, double[] Sold) AdvancePrice(World w, Coefficients c)
    {
        w.Cost[CostLedger.DiscoveryPriceNations]++;
        int ng = Catalog.Goods.Length;
        var prod = new double[ng]; var imp = new double[ng]; var dem = new double[ng]; var pxd = new double[ng];
        Aggregate(w, ng, prod, imp, dem, pxd);
        var x = InstantReal(w, ng, prod, imp, dem, pxd);
        var s = w.DiscoveryPrice;
        if (s is null || s.Length != x.Length)
        {
            var s0 = (double[])x.Clone();
            var nat = NaturalPrior(w, ng);
            double a0 = PriceSmoothingQ(c);
            for (int g = 0; g < x.Length; g++)
                if (x[g] >= 0 && nat[g] >= 0) s0[g] = nat[g] + a0 * (x[g] - nat[g]);
            w.DiscoveryPrice = s0;
            return (x, prod);
        }
        double a = PriceSmoothingQ(c);
        for (int g = 0; g < x.Length; g++)
        {
            if (!(x[g] >= 0)) continue;
            s[g] = s[g] >= 0 ? PoliticalQuantities.Toward(s[g], x[g], a) : x[g];
        }
        return (x, prod);
    }

    internal static double[] NaturalPrior(World w, int ng)
    {
        var recipes = new List<Producer>?[ng];
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active) continue;
            foreach (var p in r.Producers)
            {
                if (p.GoodId < 0 || p.GoodId >= ng || !(Gate(r, p) > 0)) continue;
                var lr = recipes[p.GoodId] ??= new List<Producer>(2);
                bool seen = false; foreach (var q in lr) if (q.RecipeName == p.RecipeName) { seen = true; break; }
                if (!seen) lr.Add(p);
            }
        }
        double plv = w.NominalOf(1.0);
        double selfScale = plv > 0 ? w.CostPriceLevel / plv : 1.0;
        if (!(selfScale > 0)) selfScale = 1.0;
        var none = new double[ng + 1]; System.Array.Fill(none, NoPrice);
        var book = new PriceBook(none, new bool[ng], null, recipes, selfScale, w, 0);
        var res = new double[ng + 1];
        for (int g = 0; g < ng; g++) { double v = book.Of(g); res[g] = v >= 0 ? v : NoPrice; }
        res[ng] = NoPrice;
        return res;
    }

    internal static WorldMarket WorldPrices(IReadOnlyList<World> worlds, IReadOnlyList<(double[] Inst, double[] Sold)> obs)
    {
        int n = System.Math.Min(worlds.Count, obs.Count);
        var ws = new World?[n]; var ss = new double[]?[n]; var xs = new double[n][]; var wts = new double[n][];
        for (int i = 0; i < n; i++) { ws[i] = worlds[i]; ss[i] = worlds[i].DiscoveryPrice; xs[i] = obs[i].Inst; wts[i] = obs[i].Sold; }
        return new WorldMarket(ws, ss, xs, wts);
    }

    private static double Saturate(double s, double half) => s > 0 && half > 0 ? (double.IsPositiveInfinity(s) ? TermMax : TermMax * s / (s + half)) : 0;   // (1814) c242js s＝+∞ は式の極限 TermMax（+∞÷+∞ の NaN を作らない）

    private static double ReplacedStrength(int row, Producer rep, PriceBook book, double[] dem, double railCost, out double v, out double cost)
    {
        var d = Catalog.Discoveries[row];
        int ng = Catalog.Goods.Length;
        v = NoPrice; cost = NoPrice;
        if (d.Replaces == Catalog.LandFreight)
        {
            v = book.LandFreight;
            cost = railCost;
        }
        else
        {
            int g = d.Replaces == Catalog.ReplacesOwn ? d.Good : d.Replaces;
            if (g < 0 || g >= ng || g >= dem.Length || !(dem[g] > 1e-9)) return 0;
            double pg = book.Of(g);
            v = pg < 0 ? NoPrice : pg * ReplacedUnits[row];
            cost = book.Cost(rep);
        }
        if (!(v > 0) || !(cost > 0)) return 0;
        double ratio = v / cost;
        return ratio > 1.0 ? DetMath.Log(ratio) : 0;
    }

    private sealed class PriceBook(double[] real, bool[] alive, WorldMarket? market, List<Producer>?[] recipes, double selfScale, World buyer, double duty)
    {
        private readonly double[] _memo = new double[alive.Length];
        private double[]? _km;
        private readonly byte[] _state = new byte[alive.Length];
        public double LandFreight => alive.Length < real.Length ? real[alive.Length] : NoPrice;

        public double Of(int g)
        {
            if (g < 0 || g >= alive.Length) return NoPrice;
            if (alive[g] && g < real.Length && real[g] >= 0) return real[g];
            if (_state[g] == 2) return _memo[g];
            if (_state[g] == 1) return NoPrice;
            _state[g] = 1;
            double best = NoPrice;
            bool trade = Catalog.Goods[g].Tier != GoodTier.Service && !Catalog.Goods[g].NonTradeable;
            if (trade && market is not null)
            {
                if (_km is null) { _km = new double[market.Sellers]; System.Array.Fill(_km, double.NaN); }
                double lp = market.Landed(g, buyer, duty, _km);
                if (lp >= 0) best = lp;
            }
            if (recipes[g] is { } lr)
                foreach (var p in lr)
                {
                    double c = Cost(p);
                    if (c >= 0 && (best < 0 || c < best)) best = c;
                }
            _memo[g] = best; _state[g] = 2;
            return best;
        }

        public double Cost(Producer p)
        {
            double cost = p.MarginalCost * selfScale;
            foreach (var inp in p.Inputs)
            {
                if (!(inp.QtyPerOutput > 0)) continue;
                double px = Of(inp.GoodId);
                if (!(px >= 0)) return NoPrice;
                cost += inp.QtyPerOutput * px;
            }
            return cost >= 0 ? cost : NoPrice;
        }
    }

    public static readonly double[] ReplacedUnits = Catalog.Discoveries.Select(d =>
        d.Field == DiscoveryField.Product && d.Replaces >= 0 && d.Good >= 0 && Catalog.RefPrices[d.Replaces] > 0
            ? Catalog.RefPrices[d.Good] / Catalog.RefPrices[d.Replaces] : 1.0).ToArray();

    private static double RailCostIndex(World w, PriceBook book, Producer loco)
    {
        var c = w.Coef;
        double f = PoliticalQuantities.Clamp01(c.RailCostFraction);
        double pRail = book.Of(c.RailGoodId), pLoco = book.Cost(loco);
        if (!(pRail >= 0) || !(pLoco >= 0) || !(c.TransportCapPerUnit > 0)) return NoPrice;
        double capital = c.TransportDecay * (pRail + pLoco) / (2.0 * c.TransportCapPerUnit);
        double horseUnit = c.TransportMargin * c.LandSeaCostRatio / Diplomacy.DistanceNormKm;
        double pot = 0, sum = 0;
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active || r.IsPort) continue;
            double p = r.LastTradePotential;
            if (!(p > 0)) continue;
            int ti = (int)r.Terrain;
            bool water = (r.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) || (r.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0);
            double horse = ti < c.TerrainHorseCost.Length ? c.TerrainHorseCost[ti] : 1.0;
            double rail = ti < c.TerrainRailCost.Length ? c.TerrainRailCost[ti] : 1.0;
            double m0 = water ? (r.Terrain == Terrain.WaterMajor ? c.TerrainWaterMajorCost : c.TerrainWaterMinorCost) : horse;
            double horseMoney = horseUnit * m0 * r.PortLandKm;
            if (!(horseMoney > 0)) continue;
            double k = (water || !(horse > 0) ? f : f * rail / horse) + capital / horseMoney;
            pot += p; sum += p * k;
        }
        return pot > 1e-12 ? sum / pot : NoPrice;
    }

    internal static double LandFreightPrice(World w)
    {
        var c = w.Coef;
        double cap = c.PriceCeilFactor > 1.0 ? c.PriceCeilFactor : 1.0;
        double e = c.PriceElasticity > 0 ? 1.0 / (2.0 * c.PriceElasticity) : 1.0;
        double served = LandFreightServed(w);
        if (!(served > 0)) return cap;
        double p = DetMath.Pow(1.0 / served, e);
        double lnCap = DetMath.Log(cap);
        return MarketFlow.SoftBandLn(p, 1.0, lnCap, lnCap, c.SoftBandSharpness);
    }

    internal static double LandFreightServed(World w)
    {
        double pot = 0, served = 0;
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active || r.IsPort) continue;
            double p = r.LastTradePotential;
            if (!(p > 0)) continue;
            double t = r.LastTradeThrottle;
            t = PoliticalQuantities.Clamp01(t);
            pot += p; served += p * t;
        }
        return pot > 1e-12 ? served / pot : 1.0;
    }

    internal static void Step(World w, WorldView? view, Coefficients c)
    {
        var known = w.Discovered;
        w.Cost[CostLedger.DiscoveryNations]++;
        if (w.DiscoveryLossQ is { } lq)
        {
            var avg = new double[lq.Length];
            for (int i = 0; i < lq.Length; i++) avg[i] = Calendar.PerQuarterToPerMonth(lq[i]);
            view = (view ?? new WorldView(null)) with { Loss = avg };
            w.DiscoveryLossQ = null;
        }
        bool insOn = Instruments.On;
        var ro = insOn ? new (double Replaced, double Cost)[Catalog.Discoveries.Length] : null;
        var eo = insOn ? new double[Catalog.Discoveries.Length] : null;
        var ew = insOn ? new double[Catalog.Discoveries.Length] : null;
        var terms = Score(w, view, c, includeKnown: false, null, ro, eo, ew, out var book, out var dem, out double labIns);
        if (insOn) Instruments.IdnObserve(w, view, c, terms);
        if (eo is not null && Calendar.QuarterIndexOfTick(w.Tick) % 8 == 0)
        {
            var all = ParentEngineersByRow(w, view, c, out var allTerms, out var allRatio, out var allWorld, out double allLab);
            for (int row = 0; row < all.Length && row < known.Length; row++)
                if (!double.IsNaN(all[row])) Instruments.EngineerRow("T", w, row, all[row], known[row] ? double.NaN : terms[row].Tech, known[row], allTerms[row].Need, allRatio[row], allWorld[row], allLab);
        }
        if (ro is not null)
        {
            if (!known[SteamRow]) Instruments.DiscoveryTrace(w, SteamRow, terms[SteamRow], ro[SteamRow]);
            if (!known[LocomotiveRow]) Instruments.DiscoveryTrace(w, LocomotiveRow, terms[LocomotiveRow], ro[LocomotiveRow]);
        }
        for (int row = 0; row < terms.Length && row < known.Length; row++)
        {
            if (known[row] || !(terms[row].Score >= GateScore)) continue;
            known[row] = true;
            if (ro is not null) Instruments.DiscoveryEvent(w, row, terms[row], ro[row]);
            if (eo is not null && !double.IsNaN(eo[row])) Instruments.EngineerRow("E", w, row, eo[row], terms[row].Tech, false, terms[row].Need, ro![row], ew![row], labIns);
            if (eo is not null && !double.IsNaN(eo[row])) Instruments.ClockOpened(w, row, eo[row], view?.WorldAdvLabor ?? double.NaN);
            w.LogAdd(EventForm.Discovered, w.Year, [EventRef.ActorOf(w)], Catalog.Discoveries[row].Name);
        }
        if (book is not null && dem is not null)
            foreach (var r in w.Regions)
            {
                if (r.State != RegionState.Active) continue;
                foreach (var p in r.Producers)
                {
                    if (!Unfound(p)) continue;
                    var tm = SiteTerms(w, r, p, c, book, dem, null);
                    if (!(tm.Score >= GateScore)) continue;
                    OpenSite(w, r, p, c);
                }
            }
        w.LastDiscoveryView = view;
    }

    public static Terms SiteTerms(World w, Region r, Producer p, Coefficients c, double[]? realPrice = null, WorldView? view = null, double[]? partsOut = null)
    {
        Score(w, view ?? w.LastDiscoveryView, c, includeKnown: false, realPrice, null, null, out var book, out var dem);
        if (book is null || dem is null) return default;
        return SiteTerms(w, r, p, c, book, dem, partsOut);
    }

    internal static void VisitSiteTerms(World w, Coefficients c, System.Action<Region, Producer, Terms, double[]> visit)
    {
        bool any = false;
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active) continue;
            foreach (var p in r.Producers) if (Unfound(p)) { any = true; break; }
            if (any) break;
        }
        if (!any) return;
        Score(w, w.LastDiscoveryView, c, includeKnown: false, null, null, null, out var book, out var dem);
        if (book is null || dem is null) return;
        var parts = new double[3];
        foreach (var r in w.Regions)
        {
            if (r.State != RegionState.Active) continue;
            foreach (var p in r.Producers)
            {
                if (!Unfound(p)) continue;
                var t = SiteTerms(w, r, p, c, book, dem, parts);
                visit(r, p, t, parts);
            }
        }
    }

    private static Terms SiteTerms(World w, Region r, Producer p, Coefficients c, PriceBook book, double[] dem, double[]? partsOut)
    {
        var site = Catalog.Sites[p.SiteRow];
        double ratio = 1.0;
        double people = 0;
        foreach (var q in r.Pops)
        {
            if (q.IsSoldier || !(q.Size > 0)) continue;
            people += site.Kind == Catalog.SiteKind.Deposit ? q.Size * PoliticalQuantities.Clamp01(q.CoreEthnicShare.Value) : q.Size;
        }
        double n0 = c.DiscoverySiteFindHalfPop > 0 ? c.DiscoverySiteFindHalfPop : 0;
        double thick = people > 0 ? people / (people + n0) : 0;
        int g = site.Good;
        double v = NoPrice, cost = NoPrice, s = 0;
        bool used = g >= 0 && g < dem.Length && dem[g] > 1e-9;
        if (used || partsOut is not null)
        {
            v = book.Of(g);
            cost = book.Cost(p);
        }
        if (used)
        {
            double x = v > 0 && cost > 0 ? v / cost : 0;
            s = x > 1.0 ? DetMath.Log(x) : 0;
        }
        if (partsOut is { Length: >= 3 }) { partsOut[0] = people; partsOut[1] = v; partsOut[2] = cost; }
        return new Terms(TermMax * ratio * thick, Saturate(s, c.DiscoveryNeedHalfSite), 0);
    }


    internal static void OpenSite(World w, Region r, Producer p, Coefficients c)
    {
        var site = Catalog.Sites[p.SiteRow];
        p.SiteFound = true;
        string gname = Catalog.Goods[site.Good].Name;
        double siteCostDiv = System.Array.IndexOf(r.Resources, p.GoodId) < 0 ? Simulation.ResourceEndowment(p.GoodId) * c.ResourceEndowmentScale : 1.0;
        if (site.Kind == Catalog.SiteKind.Deposit)
        {
            Simulation.ApplyEndowment(p, c.GoldRushEndowment, siteCostDiv, c);
            if (p.Scale < 1.0) p.Scale = 1.0;
            // 鉱脈には触れない（(1778) 鉱物ごと）：開く前の産地は門 0＝産出 0 なのでその鉱物の鉱脈はまだ捕らえておらず、開いた後の最初の産出の月に
            // 富鉱を掛けた目標の年率×その財の埋蔵の年数で捕らえる（Simulation.StepMineralDeposits）＝大鉱床の大きさはそこで入る（旧の足しの係数は消した）。
            w.LogAdd(EventForm.Bonanza, w.Year, [EventRef.Place(r), EventRef.ActorOf(w)], gname);
        }
        else { Simulation.DivideCostByEndowment(p, siteCostDiv, c); w.LogAdd(EventForm.Plantation, w.Year, [EventRef.Place(r), EventRef.ActorOf(w)], gname); }
    }
}
