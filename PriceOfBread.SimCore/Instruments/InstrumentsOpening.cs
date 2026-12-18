namespace PriceOfBread.SimCore;

// (2037) c296og 計器 opening_s（国×時点）・openmk_s（州×財×時点）：開幕の物差し。世界は変えない（値を書かない・乱数を引かない・欄を足さない）。
// 時点：built＝構築の直後（Phase "open"）・opened＝StartWarmup が戻った直後（Phase "warm"）・m1〜m3＝遊びの 1〜3 か月目の月末・q0〜q7＝遊びの四半期の締め。
// (2046) c299og d1（遊びの 1 日目の後）は消した＝国内の値段は月 1 回しか動かない（PriceOnlyStepDays 30）ので opened の写し（measurements/m2038_20261218/d1count.txt）。〈開いた日の値段の動き〉は m1 の logPriceDiffFromOpened で読む。
// (2046) 国の表の末尾に欠けた列（地租・工場の席・飢えの死・予算の変わり・海軍の燃料の需要）、市場の表に国×財の和の行（州の名の欄＝*SUM*）を足した。
// 構築の直後の人数は計器の側の配列（OpenW.Built）に控える（シミュの状態にしない・セーブに書かない）。量の残りは記帳の欄（LastProduced・LastImport・LastDemand・LastExport）から読む。
public static partial class Instruments
{
    static readonly int[] OpenGoods = [Catalog.LaborId, Catalog.AdvLaborId, Catalog.FarmLaborId, Catalog.WheatId, Catalog.FlourId, Catalog.BreadId, Catalog.RiceId];

    internal static string OpeningNationHeader()
    {
        var h = new System.Text.StringBuilder("time\tq\tnation\tyear");
        for (int c = 0; c < PopClass.Count; c++) h.Append("\tclassK").Append(c);
        h.Append("\tclassBitDiffCount\tsoldierK\tpopK\trevenuePerMonth\tnominalGdpPerYear\trevenueOverGdpYear\tdebtOverGdpYear\ttreasuryOverRevenueMonth\trebaseRevenuePos\trebaseGdpPos"
            + "\tbankLoansOverGdpYear\tsavingsOverIncomeYear\tsilverGoldRatio\tshipCapacity\tportStates\tlaborPriceMean\tlaborPriceOverGdpPerCapita\tsubsistProductivityPopShare"
            + "\tbankruptCount\tcapitalistLastEarnedPerMonth\tcapitalistEarnedPerMonth\ttaxRate\tnavalFuelFill"
            + "\tlandTaxBaseShare\tfactoryRegionN\tfactoryFillMedian\tfactoryFillMin\tfactoryFillMax\tfamineDeathsMonth"
            + "\tdArmyUpkeepFromOpened\tdNavyUpkeepFromOpened\tdEducationSpendingFromOpened\tdAdminSpendingFromOpened\tdTaxRateFromOpened\tnavalFuelWant");
        return h.ToString();
    }
    internal const string OpeningMarketHeader = "time\tq\tnation\tregion\tgood\tpriceOverRef\tlogPriceDiffFromOpened\tresidualOverDemand\tstockOverLastDemand\tdemandZeroStockZero\tofferedOverProduced\tlastSold\treservationWage";

    sealed class OpenW { public bool Armed; public int Months; public double[]? Built; public readonly List<string> NRows = new(); public readonly List<string> MRows = new();
        public double[]? OpenedBudget; public double FamineSeen = double.NaN; }   // (2046) 開いた時点の予算の割り振り・飢えの死の累積の前の読み（計器の側・世界に書かない）
    sealed class OpenR { public double[] Stock0 = new double[7]; public double[] PriceOpened = new double[7]; public bool HasStock0, HasOpened; }
    sealed class OpenSim { public bool Armed; public ulong Seed; public readonly System.Text.StringBuilder N = new(), M = new(); public bool NH, MH; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, OpenW> OpenWs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, OpenR> OpenRs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, OpenSim> OpenSims = new();

    static OpenW OpenWOf(World w) => OpenWs.GetValue(w, _ => new OpenW());

    /// <summary>溜めた行を追記して閉じる（手を開いたままにしない＝読み手の試験が同じファイルを読める）。最初の 1 回はファイルを作り直す。</summary>
    static void OpenFlush(OpenSim os, bool nation)
    {
        var sb = nation ? os.N : os.M;
        if (sb.Length == 0) return;
        System.IO.Directory.CreateDirectory(Dir);
        string path = System.IO.Path.Combine(Dir, (nation ? "opening" : "openmk") + $"_s{os.Seed}.tsv");
        bool first = nation ? !os.NH : !os.MH;
        if (first) { if (nation) os.NH = true; else os.MH = true; System.IO.File.WriteAllText(path, sb.ToString(), new System.Text.UTF8Encoding(false)); }
        else System.IO.File.AppendAllText(path, sb.ToString(), new System.Text.UTF8Encoding(false));
        sb.Clear();
    }
    static void OpenFlushAll(OpenSim os) { OpenFlush(os, true); OpenFlush(os, false); }

    static bool OpeningWanted => Wants("opening_s") || Wants("openmk_s");

    static void OpenWrite(OpenSim os, bool nation, string row)
    {
        if (nation)
        {
            if (!Wants("opening_s")) return;
            if (os.N.Length == 0 && !os.NH) os.N.Append(OpeningNationHeader()).Append('\n');
            os.N.Append(row).Append('\n');
        }
        else
        {
            if (!Wants("openmk_s")) return;
            if (os.M.Length == 0 && !os.MH) os.M.Append(OpeningMarketHeader).Append('\n');
            os.M.Append(row).Append('\n');
        }
    }

    static string OpenI(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    static string OpeningNationRow(string time, int q, World w, OpenW ow)
    {
        var cls = new double[PopClass.Count];
        double soldier = 0, popK = 0, sav = 0, earn = 0; int npop = 0, nprod = 0, ports = 0, bankrupt = 0; double labSum = 0; int labN = 0;
        int landPos = 0, facRegions = 0; var facFill = new List<double>();
        foreach (var r in w.Regions)
        {
            double fHeads = 0, fScale = 0;
            if (r.SlotsPlaced) foreach (var s in r.Producers) if (FactoryEquipment.Eligible(s) && !s.Bankrupt) { fHeads += s.HeadsLastMonth; fScale += s.Scale; }
            if (r.SlotsPlaced) { facRegions++; if (fScale > 0) facFill.Add(fHeads / fScale); }
            foreach (var p in r.Pops)
            {
                if (p.ClassId >= 0 && p.ClassId < cls.Length) cls[p.ClassId] += p.Size;
                if (p.IsSoldier) soldier += p.Size;
                if (Fiscal.LandTaxBase(p).Value > 0) landPos++;
                popK += p.Size; sav += p.Savings.Value; earn += p.LastEarnedPerMonth.Value; npop++;
                if (p.SubsistenceBasisKind == SubsistenceBasisKind.Productivity) nprod++;
            }
            if (r.IsPort) ports++;
            foreach (var s in r.Producers) if (s.Bankrupt) bankrupt++;
            if (Catalog.LaborId < r.Markets.Length) { labSum += r.Markets[Catalog.LaborId].Price; labN++; }
        }
        if (time == "built") ow.Built = (double[])cls.Clone();
        int bitDiff = 0;
        if (ow.Built is { } b0) for (int c = 0; c < cls.Length; c++) if (System.BitConverter.DoubleToInt64Bits(b0[c]) != System.BitConverter.DoubleToInt64Bits(cls[c])) bitDiff++;
        double gdpYear = time == "built" ? double.NaN : Calendar.PerMonthToPerYear(w.NominalGdpPerMonth.Value);   // 構築の直後は GDP を読まない（Phase の既定と同じ）
        double rev = w.LastRevenuePerMonth.Value;
        double loans = w.Bank?.Loans.Value ?? 0;
        double labMean = labN > 0 ? labSum / labN : double.NaN;
        double gdpPerCap = popK > 0 ? gdpYear / popK : double.NaN;
        double capEarnL = double.NaN, capEarn = double.NaN;
        if (w.Region is { } cr && cr.InvestorPopIndex >= 0 && cr.InvestorPopIndex < cr.Pops.Count) { capEarnL = cr.Pops[cr.InvestorPopIndex].LastEarnedPerMonth.Value; capEarn = cr.Pops[cr.InvestorPopIndex].EarnedPerMonth.Value; }
        facFill.Sort();
        double fMed = facFill.Count == 0 ? double.NaN : facFill.Count % 2 == 1 ? facFill[facFill.Count / 2] : (facFill[facFill.Count / 2 - 1] + facFill[facFill.Count / 2]) / 2.0;
        double fMin = facFill.Count == 0 ? double.NaN : facFill[0], fMax = facFill.Count == 0 ? double.NaN : facFill[^1];
        double[] bud = [w.ArmyUpkeep.Value, w.NavyUpkeep.Value, w.EducationSpending, w.AdminSpending, w.TaxRate.Value];
        if (time == "opened") ow.OpenedBudget = (double[])bud.Clone();
        double famCum = Instruments.S(w).PopA?.DeathsFamine ?? 0.0, famMonth = double.NaN;
        if (time == "opened") ow.FamineSeen = famCum;
        else if (time is "m1" or "m2" or "m3") { double d = famCum - ow.FamineSeen; famMonth = d >= 0 ? d : double.NaN; ow.FamineSeen = famCum; }
        double fuelWant = w.Region is { } cap ? w.Coef.NavalFuelPerGauge * (w.SelfPower?.FleetGauge ?? 0) * PoliticalQuantities.Clamp01(w.NavyUpkeep.Value) * Discovery.GoodGate(cap, w.Coef.ShipTier2GoodId) : 0.0;
        var sb = new System.Text.StringBuilder();
        sb.Append(time).Append('\t').Append(OpenI(q)).Append('\t').Append(NameOf(w)).Append('\t').Append(OpenI(w.Year));
        foreach (var v in cls) sb.Append('\t').Append(F(v));
        void C(double v) => sb.Append('\t').Append(F(v));
        C(bitDiff); C(soldier); C(popK); C(rev); C(gdpYear); C(Calendar.PerMonthToPerYear(rev) / gdpYear); C(w.GovDebt.Value / gdpYear); C(w.Treasury.Value / rev);
        C(rev > 0 ? 1 : 0); C(gdpYear > 0 ? 1 : 0);
        C(loans / gdpYear); C(sav / Calendar.PerMonthToPerYear(earn)); C(w.SilverGoldRatio); C(w.ShipCapacity); C(ports); C(labMean); C(labMean / gdpPerCap);
        C(npop > 0 ? (double)nprod / npop : double.NaN); C(bankrupt); C(capEarnL); C(capEarn); C(w.TaxRate.Value); C(w.NavalFuelFillEma);
        C(npop > 0 ? (double)landPos / npop : double.NaN); C(facRegions); C(fMed); C(fMin); C(fMax); C(famMonth);
        for (int k = 0; k < 5; k++) C(ow.OpenedBudget is { } ob ? bud[k] - ob[k] : double.NaN);
        C(fuelWant);
        return sb.ToString();
    }

    static void OpeningMarketRows(string time, int q, World w, List<string> into, bool record)
    {
        string nation = NameOf(w);
        int ng = OpenGoods.Length;   // (2046) 国×財の和の行の足し込み（州の名の欄＝*SUM*）
        var sPxD = new double[ng]; var sDem = new double[ng]; var sProd = new double[ng]; var sImp = new double[ng]; var sExp = new double[ng]; var sStock = new double[ng]; var sSold = new double[ng];
        var sDl = new double[ng]; var sDlW = new double[ng]; var sStock0 = new double[ng]; var sRw = new double[ng]; var sN = new int[ng]; var sZero = new int[ng]; bool anyOff = false;
        foreach (var r in w.Regions)
        {
            OpenRs.TryGetValue(r, out var orr);
            for (int k = 0; k < OpenGoods.Length; k++)
            {
                int g = OpenGoods[k];
                if (g >= r.Markets.Length) continue;
                var m = r.Markets[g];
                if (record) { orr ??= OpenRs.GetValue(r, _ => new OpenR()); orr.PriceOpened[k] = m.Price; orr.HasOpened = true; }
                double refP = g < Catalog.RefPrices.Length ? Catalog.RefPrices[g] : double.NaN;
                double dlog = orr is { HasOpened: true } ? DetMath.Log(m.Price / orr.PriceOpened[k]) : double.NaN;
                double dem = m.LastDemand;
                double resid = (m.LastProduced + m.LastImport - dem - m.LastExport) / dem;
                double offered = orr is { HasStock0: true } && time.StartsWith('m') ? orr.Stock0[k] / m.LastProduced : double.NaN;
                var sb = new System.Text.StringBuilder();
                sb.Append(time).Append('\t').Append(OpenI(q)).Append('\t').Append(nation).Append('\t').Append(r.Name).Append('\t').Append(Catalog.Goods[g].Name);
                void C(double v) => sb.Append('\t').Append(F(v));
                C(m.Price / refP); C(dlog); C(resid); C(m.Stock / dem); C(dem < 1e-9 && m.Stock < 1e-9 ? 1 : 0); C(offered); C(m.LastSold); C(m.ReservationWage);
                into.Add(sb.ToString());
                sPxD[k] += m.Price * dem; sDem[k] += dem; sProd[k] += m.LastProduced; sImp[k] += m.LastImport; sExp[k] += m.LastExport; sStock[k] += m.Stock; sSold[k] += m.LastSold; sRw[k] += m.ReservationWage; sN[k]++;
                if (dem < 1e-9 && m.Stock < 1e-9) sZero[k]++;
                if (!double.IsNaN(dlog) && !double.IsInfinity(dlog)) { sDl[k] += dlog * dem; sDlW[k] += dem; }
                if (!double.IsNaN(offered)) { sStock0[k] += orr!.Stock0[k]; anyOff = true; }
            }
        }
        for (int k = 0; k < ng; k++)
        {
            int g = OpenGoods[k];
            if (g >= Catalog.Goods.Length || sN[k] == 0) continue;
            double refP = g < Catalog.RefPrices.Length ? Catalog.RefPrices[g] : double.NaN;
            var sb = new System.Text.StringBuilder();
            sb.Append(time).Append('\t').Append(OpenI(q)).Append('\t').Append(nation).Append('\t').Append("*SUM*").Append('\t').Append(Catalog.Goods[g].Name);
            void C(double v) => sb.Append('\t').Append(F(v));
            C(sDem[k] > 0 ? sPxD[k] / sDem[k] / refP : double.NaN); C(sDlW[k] > 0 ? sDl[k] / sDlW[k] : double.NaN);
            C((sProd[k] + sImp[k] - sDem[k] - sExp[k]) / sDem[k]); C(sStock[k] / sDem[k]); C(sZero[k]);
            C(anyOff && time.StartsWith('m') ? sStock0[k] / sProd[k] : double.NaN); C(sSold[k]); C(sRw[k] / sN[k]);
            into.Add(sb.ToString());
        }
    }

    /// <summary>Phase の中から（構築の直後 "open"・助走の直後 "warm"）。</summary>
    internal static void OpeningPhase(MultiNationSim sim, ulong seed, string time)
    {
        if (!OpeningWanted) return;
        var os = OpenSims.GetValue(sim, _ => new OpenSim());
        os.Seed = seed;
        bool warm = time == "warm";
        foreach (var n in sim.Nations)
        {
            var ow = OpenWOf(n.World);
            OpenWrite(os, true, OpeningNationRow(warm ? "opened" : "built", 0, n.World, ow));
            if (warm)
            {
                ow.Armed = true; ow.Months = 0; ow.NRows.Clear(); ow.MRows.Clear();
                var rows = new List<string>(); OpeningMarketRows("opened", 0, n.World, rows, record: true);
                foreach (var s in rows) OpenWrite(os, false, s);
            }
        }
        if (warm) os.Armed = true;
        OpenFlushAll(os);
    }

    /// <summary>月の初め（経済の歩の直前）の在庫を控える。</summary>
    internal static void OpeningPre(World w, Region r)
    {
        if (!Wants("openmk_s") || !OpenWs.TryGetValue(w, out var ow) || !ow.Armed || ow.Months >= 3) return;
        var orr = OpenRs.GetValue(r, _ => new OpenR());
        for (int k = 0; k < OpenGoods.Length; k++) orr.Stock0[k] = OpenGoods[k] < r.Markets.Length ? r.Markets[OpenGoods[k]].Stock : double.NaN;
        orr.HasStock0 = true;
    }

    /// <summary>月の決算の後（WarMonth の口）。遊びの 1〜3 か月目だけ行を溜める（書き出しは四半期の締めで国の順に）。</summary>
    internal static void OpeningMonth(World w)
    {
        if (!OpeningWanted || !OpenWs.TryGetValue(w, out var ow) || !ow.Armed) return;
        ow.Months++;
        if (ow.Months > 3) return;
        string t = "m" + OpenI(ow.Months);
        if (Wants("opening_s")) ow.NRows.Add(OpeningNationRow(t, 0, w, ow));
        if (Wants("openmk_s")) OpeningMarketRows(t, 0, w, ow.MRows, record: false);
    }

    /// <summary>四半期の締め（Quarter の中）。</summary>
    internal static void OpeningTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!OpeningWanted || !OpenSims.TryGetValue(sim, out var os) || !os.Armed) return;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!OpenWs.TryGetValue(w, out var ow)) continue;
            foreach (var s in ow.NRows) OpenWrite(os, true, s);
            foreach (var s in ow.MRows) OpenWrite(os, false, s);
            ow.NRows.Clear(); ow.MRows.Clear();
            if (q == 3 && Wants("opening_s")) OpenWrite(os, true, OpeningNationRow("q3", q, w, ow));
            if (q < 8 && Wants("openmk_s"))
            {
                var rows = new List<string>(); OpeningMarketRows("q" + OpenI(q), q, w, rows, record: false);
                foreach (var s in rows) OpenWrite(os, false, s);
            }
        }
        OpenFlushAll(os);
    }
}
