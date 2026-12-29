using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 stack_s（国×年）と stackart_s（国×年×財）：専門職の入り口・国の水の予算・役務の値段の線を重ねた木の段 0（設計 root1228_serviceprice §19・§20 の〈足す記録〉）。本番の枝には入れない。
// 盤面の値だけを数える（力学の値を書かない・乱数を引かない）。助走の月は数えない。このファイルは段 0 の 4 本の木で 1 字も違わない。
// 受け口は 3 つ：州の月の後（SvcMonth と同じ所）・州の経済の月の直後（WaterMonth と同じ所＝医者の人数がまだ動いていない）と、人口の段で扶養力が決まった直後。
public static partial class Instruments
{
    sealed class StackAcc
    {
        public int Months, EduRegionMonths, EduHiddenMonths, EduHiddenHighMonths, GermMonths;
        public double HealthMaxBefore, CareMade, CarePriceMax, DoctorUseMax;
        public double Pop, Food, Urban, Capacity, Baseline, Health, UrbanTerm, FoodTerm, SanitTerm, Hours, Doctor, Sanit, Onset, WaterDemand, WaterPriced, WaterCosted, SchoolBase, Equip, TaxIncome, TaxProgressive, TaxPoll, TaxLand, EduSpend, AdminSpend, EduOrder, EduHome, EduState;
        public readonly SortedDictionary<int, double[]> Art = new();   // 財 → 市場で売れた量・売れた額・物価で割った売れた額・職人の作った量・職人の作り手の売上
    }
    sealed class StackSink { public System.IO.StreamWriter? S, A; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, StackAcc> StackAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, StackSink> StackSinks = new();
    static StackAcc? StackOf(World w) => (Wants("stack_s") || Wants("stackart_s")) && !w.WarmupFrozen ? StackAccs.GetValue(w, _ => new StackAcc()) : null;

    /// <summary>州の作り手のうち一番安い 1 単位の費用（手間賃＋材料）。作り手が居なければ 0。</summary>
    static double StackCost(World w, Region r, int good)
    {
        double best = 0;
        foreach (var s in r.Producers)
        {
            if (s.GoodId != good || s.LaborPopIndex < 0) continue;
            double c = s.MarginalCost * w.CostPriceLevel; foreach (var x in s.Inputs) c += x.QtyPerOutput * r.Markets[x.GoodId].Price;
            if (c > 0 && (best == 0 || c < best)) best = c;
        }
        return best;
    }

    /// <summary>州の月の後：水の値段と費用（注文の重み）・教育の家と学びの足りない量と国の足りない量・職人の品の売れ行き。</summary>
    internal static void StackRegion(World w, Region r)
    {
        if (StackOf(w) is not { } a) return;
        var m = r.Markets[Catalog.InfrastructureId]; double cost = StackCost(w, r, Catalog.InfrastructureId);
        if (cost > 0 && m.LastDemand > 0) { a.WaterDemand += m.LastDemand; a.WaterPriced += m.LastDemand * m.Price; a.WaterCosted += m.LastDemand * cost; }
        // 教育：LastShortage は家と学ぶ人の足りない量だけ。国の買い足しの足りない量は、注文−売れた量 の残り（注文は国の分も含む）
        var e = r.Markets[Catalog.EducationId];
        if (e.LastDemand > 1e-9)
        {
            double home = System.Math.Max(0, e.LastShortage), state = System.Math.Max(0, e.LastDemand - e.LastSold - home);
            a.EduRegionMonths++; a.EduOrder += e.LastDemand; a.EduHome += home; a.EduState += state;
            if (state > 0.1 * e.LastDemand && home < 0.1 * state) { a.EduHiddenMonths++; double c = StackCost(w, r, Catalog.EducationId); if (c > 0 && e.Price > 2 * c) a.EduHiddenHighMonths++; }   // 席が開かないのに国の注文だけが余る州
        }
        if (r.ArtisanPopIndex < 0) return;
        List<int>? seen = null;
        foreach (var s in r.Producers)
        {
            if (s.LaborPopIndex != r.ArtisanPopIndex) continue;
            if (!a.Art.TryGetValue(s.GoodId, out var v)) a.Art[s.GoodId] = v = new double[5];
            v[3] += s.MadeOutput; v[4] += s.LastRevenue;
            if ((seen ??= []).Contains(s.GoodId)) continue;   // 同じ財の作り方が 2 つ在っても、市場は 1 度だけ数える
            seen.Add(s.GoodId); var g = r.Markets[s.GoodId]; double paid = g.LastSold * g.Price; v[0] += g.LastSold; v[1] += paid; if (r.PriceLevel > 0) v[2] += paid / r.PriceLevel;
        }
    }

    static readonly int GermRow = Catalog.DiscoveryRowNamed("細菌学");
    /// <summary>州の経済の月の直後（診療の作り方の線）：作った診療の量・医療の能力の和÷(医者の人数×4)の最大（1 を超えたら医者を 2 度数えた）・細菌学を知った国の医療の値段÷費用の最大（門の開いた作り方の費用・医者が 1 人以上居る州だけ）。</summary>
    internal static void StackCare(World w, Region r)
    {
        if (StackOf(w) is not { } a || r.DoctorPopIndex < 0) return;
        var m = r.Markets[Catalog.HealthcareId]; double doctors = r.Pops[r.DoctorPopIndex].Size, able = 0, cost = 0; a.CareMade += m.LastProduced;
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.HealthcareId) continue;
            able += s.Capacity; if (!(Discovery.Gate(r, s) > 0)) continue;
            double c = s.MarginalCost * w.CostPriceLevel; foreach (var x in s.Inputs) c += x.QtyPerOutput * r.Markets[x.GoodId].Price;
            if (c > 0 && (cost == 0 || c < cost)) cost = c;
        }
        if (able > 0) a.DoctorUseMax = System.Math.Max(a.DoctorUseMax, doctors > 0 ? able / (4.0 * doctors) : double.PositiveInfinity);
        if (w.Discovered[GermRow] && doctors >= 0.001 && cost > 0) a.CarePriceMax = System.Math.Max(a.CarePriceMax, m.Price / cost);
    }

    /// <summary>人口の段：扶養力と、その倍率の 4 つの項（医療・都市・食・衛生）と労働時間の倍。税・学校の元・装備の請求・法の段も同じ月の値で控える。</summary>
    internal static void StackPeople(World w, double capacity, double baseline, double healthcare, double doctorCare, double sanitation)
    {
        if (StackOf(w) is not { } a) return;
        var c = w.Coef; double health = healthcare, urban = -c.UrbanCapacityPenalty * w.UrbanShare, food = c.FoodCapacityWeight * (w.FoodFill - 1.0), sanit = c.SanitationCapacityWeight * w.UrbanShare * (sanitation - 1.0), raw = baseline * (1 + health + urban + food + sanit);
        a.Months++; a.Pop += w.TotalPopulation; a.Food += w.FoodFill; a.Urban += w.UrbanShare; a.Capacity += capacity; a.Baseline += baseline; a.Health += health; a.UrbanTerm += urban; a.FoodTerm += food; a.SanitTerm += sanit;
        if (w.Discovered[GermRow]) a.GermMonths++; else a.HealthMaxBefore = System.Math.Max(a.HealthMaxBefore, System.Math.Abs(health));
        a.Hours += raw > 1e-9 ? capacity / raw : 0; a.Doctor += doctorCare; a.Sanit += sanitation; a.Onset += w.EpidemicOnsetRisk(c);
        a.SchoolBase += w.FiscalCapacityPerMonth.Value; a.Equip += w.LastMilitaryClaimPerMonth.Value; a.TaxIncome += w.LastTaxIncomePerMonth.Value; a.TaxProgressive += w.LastTaxProgressivePerMonth.Value; a.TaxPoll += w.LastTaxPollPerMonth.Value; a.TaxLand += w.LastTaxLandPerMonth.Value;
        a.EduSpend += w.EducationSpending; a.AdminSpend += w.AdminSpending;
    }

    internal const string StackHeaderText = "year\tnation\tmonthsCount\tpopMeanK\tfoodFillMean\turbanShareMean\tcapacityMeanK\tcapacityBaselineMeanK\thealthTermMean\turbanTermMean\tfoodTermMean\tsanitationTermMean\tworkHoursFactorMean\tdoctorCareMean\tsanitationMean\tepidemicRiskMean"
        + "\twaterOrderQty\twaterPriceOrderSum\twaterCostOrderSum\tschoolBaseSum\tequipClaimSum\ttaxIncomeSum\ttaxProgressiveSum\ttaxPollSum\ttaxLandSum\teducationLawEndStage\tsocialSecurityLawEndStage\teducationSpendMean\tadminSpendMean"
        + "\teduRegionMonthsCount\teduOrderQty\teduHomeShortQty\teduStateShortQty\teduHiddenRegionMonthsCount\teduHiddenHighRegionMonthsCount"
        + "\tgermKnownMonthsCount\thealthTermAbsMaxBeforeGerm\tcareMadeQty\tcarePriceOverCostMaxAfterGerm\tdoctorUseShareMax";
    internal const string StackArtHeaderText = "year\tnation\tgood\tmarketSoldQty\tmarketSoldSum\tmarketSoldRealSum\tartisanMadeQty\tartisanRevenueSum";

    /// <summary>年の末：全ての国の行を書き、数えを始め直す。</summary>
    static void StackTable(MultiNationSim sim, ulong seed, int q)
    {
        bool main = Wants("stack_s"), art = Wants("stackart_s");
        if (!main && !art || q % Calendar.QuartersPerYear != Calendar.QuartersPerYear - 1) return;
        var sk = StackSinks.GetValue(sim, _ => new StackSink());
        if (main && sk.S is null) { sk.S = Open("stack", seed); sk.S.WriteLine(StackHeaderText); }
        if (art && sk.A is null) { sk.A = Open("stackart", seed); sk.A.WriteLine(StackArtHeaderText); }
        string year = (1783 + q / Calendar.QuartersPerYear).ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!StackAccs.TryGetValue(w, out var a) || a.Months == 0) continue;
            double k = a.Months; string who = year + "\t" + NameOf(w) + "\t";
            double[] v = [a.Months, a.Pop / k, a.Food / k, a.Urban / k, a.Capacity / k, a.Baseline / k, a.Health / k, a.UrbanTerm / k, a.FoodTerm / k, a.SanitTerm / k, a.Hours / k, a.Doctor / k, a.Sanit / k, a.Onset / k,
                a.WaterDemand, a.WaterPriced, a.WaterCosted, a.SchoolBase, a.Equip, a.TaxIncome, a.TaxProgressive, a.TaxPoll, a.TaxLand, (int)w.EducationLaw, (int)w.SocialSecurityLaw, a.EduSpend / k, a.AdminSpend / k,
                a.EduRegionMonths, a.EduOrder, a.EduHome, a.EduState, a.EduHiddenMonths, a.EduHiddenHighMonths,
                a.GermMonths, a.HealthMaxBefore, a.CareMade, a.CarePriceMax, a.DoctorUseMax];
            if (main) sk.S!.WriteLine(who + string.Join('\t', System.Array.ConvertAll(v, F)));
            if (art) foreach (var (g, x) in a.Art) sk.A!.WriteLine(who + Catalog.Goods[g].Name + "\t" + string.Join('\t', System.Array.ConvertAll(x, F)));
            StackAccs.Remove(w);
        }
    }

    static void StackClose(MultiNationSim sim) { if (StackSinks.TryGetValue(sim, out var s)) { s.S?.Dispose(); s.A?.Dispose(); s.S = s.A = null; } }
}
