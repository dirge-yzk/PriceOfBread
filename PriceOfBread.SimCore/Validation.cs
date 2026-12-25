namespace PriceOfBread.SimCore;

public sealed record NationMetrics(
    string Name,
    double Industrialization,
    double MeanSatisfaction,
    double PriceFloorFrac,
    double PriceCeilFrac,
    double PriceMidFrac,
    double UrbanShare,
    double MeanLiteracy,
    double Population,
    double Treasury,
    int Colonies);   // (1746) 満足度・最小国の判定の材料（建国が途中・州の数・主食・人口・直近の窓）は判定ごと消した

public sealed record SimMetrics(
    int Year,
    IReadOnlyList<NationMetrics> Nations,
    int DeadEndGoods,
    double IndustrializationSpread,
    int Wars,
    int TotalColonies,
    double TradeVolume,
    int WorldPricesMoved,
    int IndependentColonies = 0,
    int AbsorbedColonies = 0,
    int InitialColonies = -1,
    IReadOnlyList<string>? DeadEndNames = null)
{
    public double MeanMidFrac => Nations.Count > 0 ? Nations.Average(n => n.PriceMidFrac) : 0;
    public double WorstMidFrac => Nations.Count > 0 ? Nations.Min(n => n.PriceMidFrac) : 0;
}

public static class Metrics
{
    private const double PriceFloorRefFrac = 0.051;
    private const double PriceCeilRefFrac = 19.9;
    private const double PriceMovedThreshold = 0.05;

    /// <summary>(2275) B144 その財の需要（直近の月）の最大＝全ての国の全ての州で取る（首都の 1 州だけを見ると、首都の外の工場だけが買う財を死蔵と数える）。</summary>
    public static double MaxRegionDemand(MultiNationSim sim, int goodId)
    {
        double maxD = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions) { var mk = r.Markets; if (goodId < mk.Length) maxD = Math.Max(maxD, mk[goodId].LastDemand); }
        return maxD;
    }

    /// <summary>(2275) B63 その財の産地を州ごとに 1 行にする：同じ州の作り手（製法が 2 つ以上）は規模の和と、作った量（MadeOutput＝規模を掛けた後の産出×充足）の和。作った量が 0 の州は出さない。遊びの箱の〈主要財の産地〉が読む。</summary>
    public static List<(string Region, double Scale, double Made)> GoodSites(World w, int goodId)
    {
        var sites = new List<(string, double, double)>();
        foreach (var r in w.Regions)
        {
            double sc = 0, made = 0;
            foreach (var pr in r.Producers) if (pr.GoodId == goodId) { sc += pr.Scale; made += pr.MadeOutput; }
            if (made > 1e-9) sites.Add((r.Name, sc, made));
        }
        return sites;
    }

    public static SimMetrics Compute(MultiNationSim sim)
    {
        var nations = new List<NationMetrics>();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var r = w.Region;
            double popS = 0, litS = 0;
            foreach (var p in w.AllPops()) { popS += p.Size; litS += p.Literacy * p.Size; }
            int floor = 0, ceil = 0, mid = 0, ng = 0;
            foreach (var g in r.Goods)
            {
                double price = r.Markets[g.Id].Price;
                if (price <= g.RefPrice * PriceFloorRefFrac) floor++;
                else if (price >= g.RefPrice * PriceCeilRefFrac) ceil++;
                else mid++;
                ng++;
            }
            nations.Add(new NationMetrics(
                w.Region.Name, r.TotalIndustrialization,
                NationalScore.MeanSatisfaction(w),
                ng > 0 ? (double)floor / ng : 0,
                ng > 0 ? (double)ceil / ng : 0,
                ng > 0 ? (double)mid / ng : 0,
                w.UrbanShare, popS > 0 ? litS / popS : 0,
                w.TotalPopulation, w.Treasury.Value, w.SelfPower?.Colonies ?? 0));
        }
        int deadEnd = 0;
        var deadEndNames = new List<string>();
        var unavailable = ProductionDiag.UnavailableGoods(sim, sim.Coef);
        foreach (var g in Catalog.Goods)
        {
            if (g.IsColonial) continue;
            if (g.Id < unavailable.Length && unavailable[g.Id]) continue;
            double maxD = MaxRegionDemand(sim, g.Id);
            if (maxD < 0.5) { deadEnd++; deadEndNames.Add($"{g.Id}:{g.Name}"); }
        }
        double indMax = 0, indMin = double.MaxValue;
        foreach (var x in nations) { indMax = Math.Max(indMax, x.Industrialization); indMin = Math.Min(indMin, x.Industrialization); }
        double indSpread = nations.Count > 0 ? indMax - indMin : 0;
        int wars = sim.Diplomacy.WarsStarted;
        int totalCol = 0; foreach (var p in sim.Diplomacy.Powers) totalCol += p.Colonies;
        double tradeVol = 0; foreach (var v in sim.Market.Volume) tradeVol += v;
        int moved = 0;
        for (int g = 0; g < sim.Market.Price.Count; g++)
        {
            double init = g < Catalog.RefPrices.Length ? Catalog.RefPrices[g] : 1.0;
            if (Math.Abs(sim.Market.Price[g] / init - 1.0) > PriceMovedThreshold) moved++;
        }
        return new SimMetrics(sim.Year, nations, deadEnd, indSpread, wars, totalCol, tradeVol, moved,
            sim.Diplomacy.SovereignColonialRegions, sim.Diplomacy.AbsorbedColonies, sim.Diplomacy.InitialColonyCount, deadEndNames);
    }
}

public enum Verdict { Pass, Warn, Fail }

public sealed record Check(string Name, Verdict Verdict, string Value, string Target);

public static class Validation
{
    public static List<Check> Evaluate(SimMetrics m)
    {
        var checks = new List<Check>();
        void Higher(string name, double v, double pass, double warn, string fmt = "F2")
            => checks.Add(new Check(name, v >= pass ? Verdict.Pass : v >= warn ? Verdict.Warn : Verdict.Fail,
                v.ToString(fmt), $"≥{pass.ToString(fmt)}合格 / ≥{warn.ToString(fmt)}注意"));
        void Fewer(string name, int v, int pass, int warn, string detail = "")
            => checks.Add(new Check(name, v <= pass ? Verdict.Pass : v <= warn ? Verdict.Warn : Verdict.Fail,
                v + detail, $"≤{pass}合格 / ≤{warn}注意"));
        void Truth(string name, bool ok, string val)
            => checks.Add(new Check(name, ok ? Verdict.Pass : Verdict.Fail, val, "成立＝合格"));

        Higher("価格中間帯・平均", m.MeanMidFrac, 0.40, 0.30);
        Higher("価格中間帯・最小国", m.WorstMidFrac, 0.25, 0.15);
        Fewer("下流の無い財", m.DeadEndGoods, 0, 2, m.DeadEndNames is { Count: > 0 } dn ? $"＝{string.Join("・", dn)}" : "");
        // (1746) 満足度・平均と満足度・最小国の合格線は消した（満足度の値を消した＝台帳 B018・旧の規則の番人）
        Higher("工業化の差別化", m.IndustrializationSpread, 0.50, 0.20);
        Truth("戦争が起きる", m.Wars >= 1, $"{m.Wars}件");
        Truth("交易が成立", m.TradeVolume > 0.01, m.TradeVolume.ToString("F2"));
        Higher("世界価格の発見", m.WorldPricesMoved, 11, 5, "F0");
        if (m.InitialColonies >= 0)
            Truth("植民地の保存", m.TotalColonies + m.IndependentColonies + m.AbsorbedColonies == m.InitialColonies, $"{m.TotalColonies}+独立{m.IndependentColonies}+吸収{m.AbsorbedColonies}＝初期{m.InitialColonies}");
        return checks;
    }

    public static int Count(IEnumerable<Check> checks, Verdict v)
    {
        int c = 0; foreach (var ch in checks) if (ch.Verdict == v) c++; return c;
    }

    public static string? LawOutOfRange(World w)
    {
        var p = w.Policy;
        if (!System.Enum.IsDefined(w.EducationLaw) || !System.Enum.IsDefined(p.EducationLaw)) return "教育法";
        if (!System.Enum.IsDefined(w.Suffrage) || !System.Enum.IsDefined(p.Suffrage)) return "参政権";
        if (!System.Enum.IsDefined(w.WomenRights) || !System.Enum.IsDefined(p.WomenRights)) return "女性の権利";
        if (!System.Enum.IsDefined(w.MonetaryLaw)) return "通貨制度";
        if (!System.Enum.IsDefined(w.Censorship) || !System.Enum.IsDefined(p.Censorship)) return "報道";
        if (!System.Enum.IsDefined(w.LaborUnion) || !System.Enum.IsDefined(p.LaborUnion)) return "労組";
        if (!System.Enum.IsDefined(w.WorkHours) || !System.Enum.IsDefined(p.WorkHours)) return "労働時間";
        if (!System.Enum.IsDefined(w.CornLaws) || !System.Enum.IsDefined(p.CornLaws)) return "穀物法";
        if (!System.Enum.IsDefined(w.LandReform) || !System.Enum.IsDefined(p.LandReform)) return "土地改革";
        if (!System.Enum.IsDefined(w.SerfEmancipation) || !System.Enum.IsDefined(p.SerfEmancipation)) return "農奴解放";
        if (!System.Enum.IsDefined(w.SocialSecurityLaw) || !System.Enum.IsDefined(p.SocialSecurityLaw)) return "社会保障法";
        if (!System.Enum.IsDefined(w.ConscriptionLaw) || !System.Enum.IsDefined(p.ConscriptionLaw)) return "徴兵法";
        if (!System.Enum.IsDefined(w.SecretBallot) || !System.Enum.IsDefined(p.SecretBallot)) return "秘密投票法";
        if (!System.Enum.IsDefined(w.Bureaucracy) || !System.Enum.IsDefined(p.Bureaucracy)) return "官僚制度";
        if (!System.Enum.IsDefined(w.ImmigrationRestriction) || !System.Enum.IsDefined(p.ImmigrationRestriction)) return "移民制限法";
        if (!System.Enum.IsDefined(w.StateReligion) || !System.Enum.IsDefined(p.StateReligion)) return "国教法";
        if (!System.Enum.IsDefined(w.Antitrust) || !System.Enum.IsDefined(p.Antitrust)) return "独占禁止法";
        if (!System.Enum.IsDefined(w.MinimumWage) || !System.Enum.IsDefined(p.MinimumWage)) return "最低賃金法";
        if (!System.Enum.IsDefined(w.Inheritance) || !System.Enum.IsDefined(p.Inheritance)) return "相続法";
        if (!System.Enum.IsDefined(w.ColonialSuffrage) || !System.Enum.IsDefined(p.ColonialSuffrage)) return "植民地参政権";
        if (!System.Enum.IsDefined(w.MigrantNativeSuffrage) || !System.Enum.IsDefined(p.MigrantNativeSuffrage)) return "移民原住民参政権";
        return null;
    }

}
