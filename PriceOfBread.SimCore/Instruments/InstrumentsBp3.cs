namespace PriceOfBread.SimCore;

// 砂場の計器（枝 lx/1215-bandprobe3 だけ）：力学の値を 1 つも書かない・乱数を引かない。表は POB_INSTRUMENTS_TABLES で選ぶ。
//   bp3m_s  国×月：物価・お金・兌換・国債・国庫・歳入・SpendableRevenue の 2 項・請求と払える額・切り下げ（貯蓄から取った分と刷った分）・
//           貯蓄の和・交易・移民・外資・損失を信用で埋めた額・国の払いの区分ごとの月の和・教育の欲しい量が予算に縛られた州の数
//   bp3lf_s 国×月×（層 or 州）：負の貯蓄を信用で埋めた額（0 でない行だけ）
//   bp3hi_s 州×月×役務：値段÷(参照×州の物価) が 1e3 以上の月の売り上げを買い手（国の区分・それ以外）に分けたもの
//   bp3w_s  年末×水道局：投入の充足・投入 4 財の配給と在庫・採算・在庫の調整・再開の注文と充足・持ち主の予算・InfraFill・衛生の項
//   bp3e_s  年末×役務の作り手：能力・産出・投入の充足・採算（〈能力＞0・産出 0・充足 0〉〈能力＞0・産出 0・採算 0〉を数える元）
public static partial class Instruments
{
    sealed class Bp3State
    {
        // 月の和（Bp3MonthEnd で書いて 0 へ）
        public double Edu, AdminPure, Infra, Welfare, Soldier, Army, FactoryBuild, Subsidy, Monopoly, StateFactory;
        public double[] Cat = new double[(int)TreasuryCat.Count];
        public int EduRegions, EduBound; public double EduNeedCef, EduWant;
        public double Claims = double.NaN, Payable = double.NaN, PayRate = double.NaN, DevaluedRate = double.NaN;
        public double Room, Cap, Haircut, Issue, TotSavAtDev; public int DevN;
        public double LossFinancedPrev = double.NaN, BackstopSum; public int BackstopN;
        public readonly Dictionary<int, double> LfClass = new();
        public readonly Dictionary<string, (string Tier, double Need, int N)> LfRegion = new();
        // 行（四半期の末に q を付けて書く）
        public readonly List<string> MRows = new(), LfRows = new(), HiRows = new();
        // 水道局の再開の注文（最後の月）・役務の作り手の採算（最後の月）・州の衛生の項（最後の月）
        public readonly Dictionary<Producer, (double Order, double Fill, double OwnerRem, double OwnerSav)> Orders = new();
        public readonly Dictionary<Producer, double> Pf = new();
        public readonly Dictionary<Region, (double Sanitation, double Disease, double Boost)> Dis = new();
        public int MonthInQuarter;
        // lx/1216-sewer：州の上下水道の必要・欲しい量・買えた量（最後の月）と国の月の和・建設の始まりと終わり
        public readonly Dictionary<Region, (double Need, double Want, double Got)> Infra3 = new();
        public double InfraNeedM, InfraWantM, InfraGotM;
        public readonly HashSet<Producer> UnderCon = new();
        public readonly Dictionary<Producer, (double OutPrev, double Mc, double OutAfter)> T1 = new();   // 供給①の時の前の産出・mc・①の後の産出（最後の月）
        public bool UnderConInit;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, Bp3State> Bp3States = new();
    static Bp3State B3(World w) => Bp3States.GetValue(w, _ => new Bp3State());
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, Bp3Sink> Bp3Sinks = new();
    sealed class Bp3Sink { public System.IO.StreamWriter? M, Lf, Hi, W, E, G; }
    static bool Bp3MOn => Wants("bp3m_s");
    static bool Bp3HiOn => Wants("bp3hi_s");
    static bool Bp3WOn => Wants("bp3w_s") || Wants("bp3e_s") || Wants("bp3g_s");

    static string TierOf(Region r) => r.Tier == RegionTier.Colonial ? "C" : "H";

    /// <summary>EconomyStep の義務教育の買い：州の未充足×CEF（予算で縛る前）と、実際に出した欲しい量。</summary>
    internal static void Bp3Edu(World w, double unmet, double needCef, double want)
    {
        if (!Bp3MOn || !(unmet > 0)) return;
        var b = B3(w);
        b.EduRegions++; b.EduNeedCef += needCef; b.EduWant += want;
        if (want < needCef * (1 - 1e-12)) b.EduBound++;
    }

    /// <summary>EconomyStep の決済の後（同じ州の月の中）：行政と上下水道と兵の給与の払い・役務の売り上げの高値の行。</summary>
    internal static void Bp3AfterSettle(World w, Region r, double adminPay, double infraPay, double soldierPay, double[] revenue)
    {
        var b = B3(w);
        if (Bp3MOn) { b.AdminPure += adminPay; b.Infra += infraPay; b.Soldier += soldierPay; }
        if (!Bp3HiOn) return;
        int ng = Math.Min(revenue.Length, r.Markets.Length);
        double pl = r.PriceLevel > 0 ? r.PriceLevel : 1.0;
        for (int gi = 0; gi < ng; gi++)
        {
            var g = Catalog.Goods[gi];
            if (g.Tier != GoodTier.Service) continue;
            double rp = Catalog.ServiceRefPrice(gi);
            double price = r.Markets[gi].Price;
            double ratio = price / (rp * pl);
            if (!(ratio >= 1e3)) continue;
            double tot = revenue[gi];
            if (!(tot > 0)) continue;   // 売り上げの無い月は足さない（行を減らす）
            double st = gi == Catalog.EducationId ? r.StateSpent[(int)TreasuryCat.Education]
                      : gi == Catalog.AdminId ? adminPay
                      : gi == Catalog.InfrastructureId ? infraPay : 0.0;
            string buyer = gi == Catalog.EducationId ? "国の教育" : gi == Catalog.AdminId ? "国の行政" : gi == Catalog.InfrastructureId ? "国の上下水道" : "-";
            b.HiRows.Add(string.Join('\t', NameOf(w), F(w.Year), r.Name, TierOf(r), g.Name, F(price), F(rp), F(pl), F(ratio), F(tot), buyer, F(st), F(tot - st)));
        }
    }

    /// <summary>World.SettleStateSpent の頭：州の国家の仮勘定を区分ごとに足す。</summary>
    internal static void Bp3StateSpent(World w, Region r)
    {
        if (!Bp3MOn) return;
        var b = B3(w);
        for (int k = 0; k < r.StateSpent.Length && k < b.Cat.Length; k++) b.Cat[k] += r.StateSpent[k];
        b.Edu += r.StateSpent[(int)TreasuryCat.Education];
        b.Welfare += r.StateSpent[(int)TreasuryCat.Welfare];
        b.Army += r.StateSpent[(int)TreasuryCat.Army];
        b.FactoryBuild += r.StateSpent[(int)TreasuryCat.FactoryBuild];
        b.Subsidy += r.StateSpent[(int)TreasuryCat.Subsidy];
        b.Monopoly += r.StateSpent[(int)TreasuryCat.StateMonopoly];
        b.StateFactory += r.StateSpent[(int)TreasuryCat.StateFactory];
    }

    internal static void Bp3Rate(World w, double claims, double payable, double payRate, double devalued)
    {
        if (!Bp3MOn) return;
        var b = B3(w); b.Claims = claims; b.Payable = payable; b.PayRate = payRate; b.DevaluedRate = devalued;
    }
    internal static void Bp3DevRoom(World w, double room, double cap)
    {
        if (!Bp3MOn) return;
        var b = B3(w); b.Room = room; b.Cap = cap;
    }
    internal static void Bp3Dev(World w, double devalue, double totalSav, double issue)
    {
        if (!Bp3MOn) return;
        var b = B3(w); b.Haircut += devalue - issue; b.Issue += issue; b.TotSavAtDev = totalSav; b.DevN++;
    }

    /// <summary>Simulation.BackstopNegativeSavings の中：信用で埋めた額を層と州へ。</summary>
    internal static void Bp3Backstop(World w, Region r, Pop p, double need)
    {
        if (!Bp3MOn) return;
        var b = B3(w);
        b.BackstopSum += need; b.BackstopN++;
        b.LfClass[p.ClassId] = b.LfClass.GetValueOrDefault(p.ClassId) + need;
        var cur = b.LfRegion.GetValueOrDefault(r.Name, (TierOf(r), 0.0, 0));
        b.LfRegion[r.Name] = (cur.Item1, cur.Item2 + need, cur.Item3 + 1);
    }

    /// <summary>EconomyStep の上下水道の決済の後：州の必要・欲しい量・買えた量。</summary>
    internal static void Bp3Infra(World w, Region r, double need, double want, double got)
    {
        if (!Bp3MOn && !Bp3WOn) return;
        var b = B3(w);
        b.Infra3[r] = (need, want, got);
        b.InfraNeedM += need; b.InfraWantM += want; b.InfraGotM += got;
    }

    internal static void Bp3Order(World w, Producer s, double order, double fill, double ownerRem, double ownerSav)
    {
        if (!Bp3WOn) return;
        B3(w).Orders[s] = (order, fill, ownerRem, ownerSav);
    }
    internal static void Bp3Pf(World w, Producer s, double profitFactor)
    {
        if (!Bp3WOn || s.GoodId >= Catalog.Goods.Length || Catalog.Goods[s.GoodId].Tier != GoodTier.Service) return;
        var b = B3(w); b.Pf[s] = profitFactor;
        if (s.GoodId == Catalog.InfrastructureId) b.T1[s] = (s.T1OutPrev, s.T1Mc, s.Output);
    }
    internal static void Bp3Disease(World w, Region r, double sanitation, double disease, double boost)
    {
        if (!Bp3WOn) return;
        B3(w).Dis[r] = (sanitation, disease, boost);
    }

    /// <summary>Simulation の月の末（BackstopNegativeSavings の後）：国×月の行。</summary>
    internal static void Bp3MonthEnd(World w)
    {
        if (!Bp3MOn) return;
        var b = B3(w);
        b.MonthInQuarter++;
        double savPos = 0, savNeg = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { double v = p.Savings.Value; if (v > 0) savPos += v; else savNeg += v; }
        double lf = w.LossFinanced;
        double lfd = double.IsNaN(b.LossFinancedPrev) ? double.NaN : lf - b.LossFinancedPrev;
        b.LossFinancedPrev = lf;
        double line = w.Coef.OpulenceSpendRatePerYear.Value > 0 ? UtilityAgent.OpulenceLineOf(w) : double.NaN;
        double spend = w.SpendableRevenue();
        double rev = w.LastRevenuePerMonth.Value;
        double gdp = w.GdpPerMonth.Value;
        double broad = w.BroadMoney.Value;
        int cemN = 0, cemF = 0, cem2 = 0, cem10 = 0, cemNH = 0, cemFH = 0, cem2H = 0, cem10H = 0;   // セメントの値段÷(参照×州の物価)：床（0.01）の近く
        double cemRef = Catalog.RefPrices[Catalog.CementId];
        foreach (var r in w.Regions)
        {
            if (Catalog.CementId >= r.Markets.Length) continue;
            double pl = r.PriceLevel > 0 ? r.PriceLevel : 1.0;
            double cr = r.Markets[Catalog.CementId].Price / (cemRef * pl);
            bool home = r.Tier != RegionTier.Colonial;
            cemN++; if (home) cemNH++;
            if (cr < 0.0105) { cemF++; if (home) cemFH++; }
            if (cr < 0.02) { cem2++; if (home) cem2H++; }
            if (cr < 0.1) { cem10++; if (home) cem10H++; }
        }
        int built = 0, started = 0, sitesNow = 0; double bldProd = 0, bldDem = 0;   // 建設：この月に終わった現場・始まった現場・今の現場・建造物の産出と需要
        foreach (var r in w.Regions)
        {
            if (Catalog.BuildingId < r.Markets.Length) { bldProd += r.Markets[Catalog.BuildingId].LastProduced; bldDem += r.Markets[Catalog.BuildingId].LastDemand; }
            foreach (var s in r.Producers)
            {
                bool on = s.ConstructionLeft > 0;
                if (on) sitesNow++;
                if (on && b.UnderCon.Add(s)) { if (b.UnderConInit) started++; }
                else if (!on && b.UnderCon.Remove(s)) built++;
            }
        }
        b.UnderConInit = true;
        double stateOut = 0; for (int k = (int)TreasuryCat.Army; k < (int)TreasuryCat.Count; k++) stateOut += Math.Max(0, b.Cat[k]);
        b.MRows.Add(string.Join('\t',
            NameOf(w), F(w.Year), F(b.MonthInQuarter), w.WarmupFrozen ? "1" : "0",
            F(w.PriceLevel), F(w.CostPriceLevel), F(w.FiatInflationPressure), F(gdp), F(w.GdpTrend), F(broad), F(w.BaseMoney.Value),
            F(gdp > 1e-9 ? broad / gdp : double.NaN), F(w.MoTrendForInstruments), F(w.Convertibility), F(w.ExchangeRate),
            F(w.GovDebt.Value), F(w.Treasury.Value), F(rev), F(spend), F(spend - rev), F(line),
            F(b.Claims), F(b.Payable), F(b.PayRate), F(b.DevaluedRate), F(b.Room), F(b.Cap), F(b.Haircut), F(b.Issue), F(b.TotSavAtDev),
            F(savPos), F(savNeg), F(lf), F(lfd), F(b.BackstopSum), F(b.BackstopN),
            F(w.LastExportValue), F(w.LastImportValue), F(w.LastImmigration), F(w.LastEmigration), F(w.ForeignCapitalIn.Value), F(w.CapitalAbroad.Value),
            F(b.Edu), F(b.AdminPure), F(b.Infra), F(b.Welfare), F(b.Soldier), F(b.Army - b.Soldier), F(b.FactoryBuild), F(b.Subsidy), F(b.Monopoly), F(b.StateFactory), F(stateOut),
            F(b.EduRegions), F(b.EduBound), F(b.EduNeedCef), F(b.EduWant),
            F(cemN), F(cemF), F(cem2), F(cem10), F(cemNH), F(cemFH), F(cem2H), F(cem10H),
            F(b.InfraNeedM), F(b.InfraWantM), F(b.InfraGotM), F(built), F(started), F(sitesNow), F(bldProd), F(bldDem)));
        b.InfraNeedM = b.InfraWantM = b.InfraGotM = 0;
        foreach (var (c, v) in b.LfClass) if (v != 0) b.LfRows.Add(string.Join('\t', NameOf(w), F(w.Year), F(b.MonthInQuarter), "class", F(c), "-", F(v), "-"));
        foreach (var (rn, t) in b.LfRegion) if (t.Need != 0) b.LfRows.Add(string.Join('\t', NameOf(w), F(w.Year), F(b.MonthInQuarter), "region", rn, t.Tier, F(t.Need), F(t.N)));
        b.Edu = b.AdminPure = b.Infra = b.Welfare = b.Soldier = b.Army = b.FactoryBuild = b.Subsidy = b.Monopoly = b.StateFactory = 0;
        System.Array.Clear(b.Cat);
        b.EduRegions = b.EduBound = 0; b.EduNeedCef = b.EduWant = 0;
        b.Claims = b.Payable = b.PayRate = b.DevaluedRate = double.NaN;
        b.Room = b.Cap = b.Haircut = b.Issue = b.TotSavAtDev = 0; b.DevN = 0;
        b.BackstopSum = 0; b.BackstopN = 0; b.LfClass.Clear(); b.LfRegion.Clear();
    }

    /// <summary>助走の直後：助走の行を捨てる。</summary>
    internal static void Bp3Warm(MultiNationSim sim)
    {
        foreach (var n in sim.Nations) { var b = B3(n.World); b.MRows.Clear(); b.LfRows.Clear(); b.HiRows.Clear(); b.MonthInQuarter = 0; }
    }

    static System.IO.StreamWriter Bp3Open(ref System.IO.StreamWriter? sw, string kind, ulong seed, string header)
    {
        if (sw is null) { sw = Open(kind, seed); sw.WriteLine(header); }
        return sw;
    }

    /// <summary>四半期の末（Instruments.Quarter の国の輪の中）。</summary>
    internal static void Bp3Fold(MultiNationSim sim, ulong seed, World w, int q, bool picked, bool yearEnd)
    {
        var sk = Bp3Sinks.GetValue(sim, _ => new Bp3Sink());
        var b = B3(w);
        string qs = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (b.MRows.Count > 0)
        {
            var o = Bp3Open(ref sk.M, "bp3m", seed, "q\tnation\tyear\tmonthInQ\twarm\tpriceLevel\tcostPriceLevel\tfiatPressureAcc\tgdpReal\tgdpTrend\tbroadMoney\tbaseMoney\tmoRatio\tmoTrend\tconvertibility\texchangeRate\tgovDebt\ttreasury\tlastRevenue\tspendable\tspendableOverLine\topulenceLine\tclaims\tpayable\tpayRate\tdevaluedAtRate\tdevRoom\tdevCap\thaircut\tissue\ttotSavAtDev\tsavPos\tsavNeg\tlossFinancedCum\tlossFinancedDelta\tbackstopSum\tbackstopN\texportValue\timportValue\timmigration\temigration\tforeignCapitalIn\tcapitalAbroad\tpayEdu\tpayAdmin\tpayInfra\tpayWelfare\tpaySoldier\tpayMilGoods\tpayFactoryBuild\tpaySubsidy\tmonopolyNeg\tstateFactoryNeg\tstateOutTotal\teduRegions\teduBound\teduNeedCef\teduWant\tcemRegions\tcemFloor0105\tcemBelow002\tcemBelow01\tcemRegionsHome\tcemFloor0105Home\tcemBelow002Home\tcemBelow01Home\tinfraNeed\tinfraWant\tinfraGot\tbuilt\tstarted\tsitesNow\tbuildingProduced\tbuildingDemand");
            foreach (var row in b.MRows) o.WriteLine(qs + "\t" + row);
            b.MRows.Clear();
        }
        if (b.LfRows.Count > 0)
        {
            var o = Bp3Open(ref sk.Lf, "bp3lf", seed, "q\tnation\tyear\tmonthInQ\tkind\tkey\ttier\tneed\tpops");
            foreach (var row in b.LfRows) o.WriteLine(qs + "\t" + row);
            b.LfRows.Clear();
        }
        if (b.HiRows.Count > 0)
        {
            var o = Bp3Open(ref sk.Hi, "bp3hi", seed, "q\tnation\tyear\tregion\ttier\tgood\tprice\tref\tregionPL\tratio\trevenue\tstateBuyer\tstatePay\tother");
            foreach (var row in b.HiRows) o.WriteLine(qs + "\t" + row);
            b.HiRows.Clear();
        }
        b.MonthInQuarter = 0;
        if (yearEnd && picked && Wants("bp3g_s"))
        {
            var go = Bp3Open(ref sk.G, "bp3g", seed, "q\tnation\tyear\tregion\ttier\tpopK\tinfraFill\tsanitation\tdiseasePressure\thealthDemand\thealthPrice\tsites\tconstructionLeftSum\tconstructionPayPerDaySum\tinfraBudget"
                + "\tcementPrice\tcementRatio\tcementRation\tcementStock\tcementProduced\tcementDemand\tironPrice\tironRatio\tironRation\tironStock\tironProduced\tironDemand"
                + "\tclayPrice\tclayRatio\tclayRation\tclayStock\tclayProduced\tclayDemand\tcoalPrice\tcoalRatio\tcoalRation\tcoalStock\tcoalProduced\tcoalDemand"
                + "\tsteelPrice\tsteelRatio\tsteelRation\tsteelStock\tsteelProduced\tsteelDemand"
                + "\tinfraNeed\tinfraWant\tinfraGot\twwIronDemand\tfacilities\tbuildingPrice\tbuildingRation\tbuildingStock\tbuildingProduced\tbuildingDemand");
            foreach (var r in w.Regions)
            {
                double pop = 0; foreach (var p in r.Pops) pop += p.Size;
                int sites = 0; double cl = 0, cp = 0;
                foreach (var s in r.Producers) if (s.ConstructionLeft > 0) { sites++; cl += s.ConstructionLeft; cp += s.ConstructionPayPerDay; }
                var d = b.Dis.TryGetValue(r, out var dv) ? dv : (double.NaN, double.NaN, double.NaN);
                double pl = r.PriceLevel > 0 ? r.PriceLevel : 1.0;
                var sb = new System.Text.StringBuilder();
                sb.Append(string.Join('\t', qs, NameOf(w), F(w.Year), r.Name, TierOf(r), F(pop / 1000.0), F(r.InfraFill), F(d.Item1), F(d.Item2),
                    Catalog.HealthcareId < r.Markets.Length ? F(r.Markets[Catalog.HealthcareId].LastDemand) : "nan",
                    Catalog.HealthcareId < r.Markets.Length ? F(r.Markets[Catalog.HealthcareId].Price) : "nan",
                    F(sites), F(cl), F(cp), F(r.InfraBudget)));
                foreach (int g in (int[])[Catalog.CementId, Catalog.IronId, Catalog.ClayId, Catalog.CoalId, Catalog.SteelId])
                {
                    var m = r.Markets[g];
                    sb.Append('\t').Append(F(m.Price)).Append('\t').Append(F(m.Price / (Catalog.RefPrices[g] * pl))).Append('\t').Append(F(m.LastRation.Value))
                      .Append('\t').Append(F(m.Stock)).Append('\t').Append(F(m.LastProduced)).Append('\t').Append(F(m.LastDemand));
                }
                var inf = b.Infra3.TryGetValue(r, out var iv) ? iv : (double.NaN, double.NaN, double.NaN);
                double wwIron = 0; int fac = 0;
                foreach (var s in r.Producers)
                {
                    if (s.GoodId == Catalog.InfrastructureId) foreach (var inp in s.Inputs) if (inp.GoodId == Catalog.IronId) wwIron += s.Output * inp.QtyPerOutput;
                    if (!s.IsRgo && s.Scale > 0 && !(s.ConstructionLeft > 0)) fac++;
                }
                var bm = r.Markets[Catalog.BuildingId];
                sb.Append('\t').Append(string.Join('\t', F(inf.Item1), F(inf.Item2), F(inf.Item3), F(wwIron), F(fac),
                    F(bm.Price), F(bm.LastRation.Value), F(bm.Stock), F(bm.LastProduced), F(bm.LastDemand)));
                go.WriteLine(sb.ToString());
            }
        }
        if (!yearEnd || !picked || !Bp3WOn) return;
        var c = w.Coef;
        foreach (var r in w.Regions)
        {
            foreach (var s in r.Producers)
            {
                if (s.GoodId >= Catalog.Goods.Length || Catalog.Goods[s.GoodId].Tier != GoodTier.Service) continue;
                double pf = b.Pf.TryGetValue(s, out var pv) ? pv : double.NaN;
                var e = Bp3Open(ref sk.E, "bp3e", seed, "q\tnation\tyear\tregion\ttier\tgood\trecipe\tcapacity\toutput\tdesired\tlastInputFill\tprofitFactor\tbankrupt");
                e.WriteLine(string.Join('\t', qs, NameOf(w), F(w.Year), r.Name, TierOf(r), Catalog.Goods[s.GoodId].Name, s.RecipeName, F(s.Capacity), F(s.Output), F(s.DesiredOutput), F(s.LastInputFill), F(pf), s.Bankrupt ? "1" : "0"));
                if (s.GoodId != Catalog.InfrastructureId) continue;
                var o = b.Orders.TryGetValue(s, out var ov) ? ov : (double.NaN, double.NaN, double.NaN, double.NaN);
                var d = b.Dis.TryGetValue(r, out var dv) ? dv : (double.NaN, double.NaN, double.NaN);
                var sb = new System.Text.StringBuilder();
                sb.Append(string.Join('\t', qs, NameOf(w), F(w.Year), r.Name, TierOf(r), s.RecipeName, F(s.Capacity), F(s.Output), F(s.DesiredOutput), F(s.LastInputFill), F(s.LastMaterialFill), F(pf),
                    F(EconomyStep.InventoryAdjust(r, s.GoodId, c)), F(r.Markets[s.GoodId].Price), F(r.Markets[s.GoodId].Stock), F(r.Markets[s.GoodId].TargetStock),
                    F(o.Item1), F(o.Item2), F(o.Item3), F(o.Item4), s.OwnerPopIndex.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    (uint)s.OwnerPopIndex < (uint)r.Pops.Count ? F(r.Pops[s.OwnerPopIndex].Savings.Value) : "nan",
                    F(r.InfraFill), F(r.SoapFill), F(d.Item1), F(d.Item2), F(d.Item3), F(r.InfraBudget), s.Bankrupt ? "1" : "0"));
                var inf3 = b.Infra3.TryGetValue(r, out var iv3) ? iv3 : (double.NaN, double.NaN, double.NaN);
                var t1 = b.T1.TryGetValue(s, out var t1v) ? t1v : (double.NaN, double.NaN, double.NaN);
                double ironQ = 0; foreach (var inp in s.Inputs) if (inp.GoodId == Catalog.IronId) ironQ += inp.QtyPerOutput;
                sb.Append('\t').Append(string.Join('\t', F(t1.Item2), F(t1.Item1), F(t1.Item3), F(ironQ), F(inf3.Item1), F(inf3.Item2), F(inf3.Item3)));
                int[] ins = [Catalog.CementId, Catalog.SteelId, Catalog.IronId, Catalog.LaborId, Catalog.AdvLaborId, Catalog.ClayId, Catalog.CoalId];
                foreach (int g in ins)
                {
                    bool uses = false; foreach (var inp in s.Inputs) if (inp.GoodId == g) uses = true;
                    var m = r.Markets[g];
                    sb.Append('\t').Append(uses ? "1" : "0").Append('\t').Append(F(m.LastRation.Value)).Append('\t').Append(F(m.Stock)).Append('\t').Append(F(m.Price));
                }
                var wo = Bp3Open(ref sk.W, "bp3w", seed, "q\tnation\tyear\tregion\ttier\trecipe\tcapacity\toutput\tdesired\tlastInputFill\tlastMaterialFill\tprofitFactor\tinvAdj\toutPrice\toutStock\toutTargetStock\trestartOrderValue\trestartOrderFill\townerRemainingBudget\townerSavingsAtOrder\townerIdx\townerSavingsNow\tinfraFill\tsoapFill\tsanitation\tdiseasePressure\thealthDemandBoost\tinfraBudget\tbankrupt\tmc\toutPrev\toutAfterSupply\tironQty\tinfraNeed\tinfraWant\tinfraGot"
                    + "\tcementUses\tcementRation\tcementStock\tcementPrice\tsteelUses\tsteelRation\tsteelStock\tsteelPrice\tironUses\tironRation\tironStock\tironPrice\tlaborUses\tlaborRation\tlaborStock\tlaborPrice\tadvUses\tadvRation\tadvStock\tadvPrice\tclayUses\tclayRation\tclayStock\tclayPrice\tcoalUses\tcoalRation\tcoalStock\tcoalPrice");
                wo.WriteLine(sb.ToString());
            }
        }
    }

    /// <summary>試合の終わり：書き手を閉じる。</summary>
    internal static void Bp3Close(MultiNationSim sim)
    {
        if (!Bp3Sinks.TryGetValue(sim, out var sk)) return;
        sk.M?.Dispose(); sk.Lf?.Dispose(); sk.Hi?.Dispose(); sk.W?.Dispose(); sk.E?.Dispose(); sk.G?.Dispose();
        sk.M = sk.Lf = sk.Hi = sk.W = sk.E = sk.G = null;
    }
}
