using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない。〔履歴 InstrumentsRecipeout.cs#1〕
public static partial class Instruments
{
    internal const string RecipeoutHeaderText = "year\tnation\tgood\trecipe\tclass\tproducers\toutputSum\tcapacitySum\tscaleSum\tunitCostOutW\tselfCostOutW\tunitCostIfAbundance\tendowFromProductivity\tsiteFound\tunitCostIfBprime\tseatZeroOrder\tseatFracN";

    private const double RoFullChainScale = 7.0;   // Simulation.FullChainProductivityScale の写し（試験 T3 が実物と突き合わせる）
    private const double RoScarcity = 0.4;         // Simulation.ResourceScarcity の写し（同上）

    /// <summary>生産者 1 個体の級・規則値・単位費用（番人用）。Class は X/E/Z/N/S/F/U・Rule は倍率の規則値（F は 1.0・U は NaN）。</summary>
    internal readonly record struct RoProd(string Class, double Rule, double Endow, double Mc, double Self, double IfAbundance, double IfBprime);

    static int RoSiteRow(string place, int good, Coefficients c, bool shared)
    {
        if (!shared) return -1;
        int row = Catalog.SiteRowOf(place, good);
        return row >= 0 && good == Catalog.SilverId && !(c.SilverRushEnabled > 0) ? -1 : row;
    }

    /// <summary>生産者 1 個体を読む（級・費用）。<paramref name="r"/>＝その生産者を持つ州（価格も同じ州）。</summary>
    internal static RoProd RoRead(World w, Region r, Producer p)
    {
        var c = w.Coef;
        int g = p.GoodId;
        string cls; double rule;
        // 播種の賦存を受けうる生産者＝カタログの既定の生産者（RGO と、レシピ名が空の非役務の財）。職人・代替レシピ・役務は播種の後に足される＝受けない。
        bool eligible = p.IsRgo || (p.RecipeName.Length == 0 && g >= 0 && g < Catalog.Goods.Length && Catalog.Goods[g].Tier != GoodTier.Service);
        bool inRes0 = false;
        if (!eligible) { cls = "F"; rule = 1.0; }
        else
        {
            bool shared = !w.StepsDiplomacy;
            bool inRes = System.Array.IndexOf(r.Resources, g) >= 0; inRes0 = inRes;
            int site = p.IsRgo ? RoSiteRow(r.Name, g, c, shared) : -1;
            if (site >= 0)
            {
                cls = "X";
                rule = (inRes ? Simulation.ScarceEndowment(g, c, shared) : Simulation.ResourceEndowment(g)) * c.ResourceEndowmentScale;
                if (p.SiteFound && Catalog.Sites[site].Kind == Catalog.SiteKind.Deposit) rule *= c.GoldRushEndowment;
            }
            else if (inRes) { cls = "E"; rule = Simulation.ScarceEndowment(g, c, shared) * c.ResourceEndowmentScale; }
            else if (shared && Catalog.IsScarceMineral(g, c)) { cls = "Z"; rule = 0.0; }
            else if (!p.IsRgo) { cls = "F"; rule = 1.0; }
            else
            {
                var (lat, lon) = Climate.CityCoord(r.Name);
                if (lat == 0 && lon == 0 && w.Regions.Count > 0) (lat, lon) = Climate.CityCoord(w.Regions[0].Name);
                if (lat == 0 && lon == 0) { cls = "U"; rule = double.NaN; }
                else if (!Climate.StapleSelfSufficient(g, lat, lon) && !Catalog.IsUbiquitousMineral(g)) { cls = "N"; rule = RoScarcity * c.ResourceScarcityScale; }
                else { cls = "S"; rule = 1.0; }
            }
        }
        double endow = eligible && cls != "F" && g >= 0 && g < Catalog.Goods.Length ? p.Productivity / (Catalog.Goods[g].Productivity * RoFullChainScale) : double.NaN;
        // 自己費用（参照価格の単位→州の名目）。鉱物の RGO は品位の枝つき。
        double self = p.MarginalCost * w.CostPriceLevel;
        if (c.MineralCostFollowsGrade > 0 && p.IsRgo && Catalog.IsMineral(g))
        {
            double gm = r.MineralGrade(g, c);
            if (gm > 1e-9) self /= gm;
        }
        // 投入費（自州の値段）。(1750) c223se 電化の省人を消した＝名前どおりの量。
        double inputs = 0;
        foreach (var inp in p.Inputs)
        {
            double qty = inp.QtyPerOutput;
            double price = inp.GoodId >= 0 && inp.GoodId < r.Markets.Length ? r.Markets[inp.GoodId].Price : 0.0;
            inputs += price * qty;
        }
        double mc = self + inputs;
        double selfAb = self;
        if (rule > 1.0)
        {
            double expo = System.Math.Max(0.0, 1.0 - c.EndowmentCostFollowsAbundance);   // 旗 1 の盤面は播種で割ってある＝二重に割らない
            selfAb = self / DetMath.Pow(rule, expo);
        }
        double costDiv = 1.0;   // costDiv〔履歴 InstrumentsRecipeout.cs#2〕
        if (eligible && (cls == "E" || cls == "X") && Simulation.ResourceEndowment(g) * c.ResourceEndowmentScale > 1.0 && !(cls == "X" && !inRes0 && !p.SiteFound)) costDiv = Simulation.ResourceEndowment(g) * c.ResourceEndowmentScale;
        double selfBp = self;
        if (costDiv > 1.0)
        {
            double dividedNow = cls == "X" && !inRes0 && !p.SiteFound ? 0.0 : c.EndowmentCostFollowsAbundance;   // 旗の盤面で既に割ってある分は二重に割らない
            selfBp = self / DetMath.Pow(costDiv, System.Math.Max(0.0, 1.0 - dividedNow));
        }
        return new RoProd(cls, rule, endow, mc, self, selfAb + inputs, selfBp + inputs);
    }

    /// <summary>(1842) c250rs 列 seatZeroOrder：席 0 の再開の注文の量（産出の単位・盤面から数え直す・エンジンの注文の関数は呼ばない）。
    /// 席の道がある州（旗 FactorySlots と RecipeEquipment が正・置き済み・助走の凍結でない）の席になる工場（労働を買う・RGO でない・役務でない）で、
    /// 席 0・倒産でない・門が開いた物＝割合×λ0÷素の l×倍率（技術×州の生産性×効率化材×門×内戦×規模の経済）×採算−産出（負は 0）。他は 0。
    /// 水車と水力発電の水の効き η は掛けない（年末の盤面に η の元の量が無い）＝その 2 つの製法では上に振れる。<paramref name="mc"/>＝RoRead の単位費用（自州の値段）。</summary>
    static double RoSeatZeroOrder(World w, Region r, Producer p, double mc)
    {
        var c = w.Coef;
        int g = p.GoodId;
        if (!(c.FactorySlots > 0) || !(c.RecipeEquipment > 0) || !r.SlotsPlaced || w.WarmupFrozen) return 0.0;
        if (!p.BuysLabor || p.IsRgo || g < 0 || g >= Catalog.Goods.Length || Catalog.Goods[g].Tier == GoodTier.Service) return 0.0;
        if (p.Scale != 0 || p.Bankrupt) return 0.0;
        double gate = Discovery.Gate(r, p);
        if (!(gate > 0)) return 0.0;
        double price = g < r.Markets.Length ? r.Markets[g].Price : 0.0;
        double pf = price <= mc || !(mc > 0) ? 0.0 : System.Math.Min(1.0, (price - mc) / (mc * c.SupplySlope));
        double l = 0;
        foreach (var inp in p.Inputs) if (inp.GoodId == Catalog.LaborId && inp.QtyPerOutput > 0) { l = inp.QtyPerOutput; break; }
        if (!(l > 0)) l = Catalog.LaborPerOutputOf(g);
        double boost = w.TechProductivity(r) * r.ProductivityBonus * (1.0 + c.EffBoost * p.EffFill) * gate;
        if (c.CivilWarEconomyDisruption > 0 && r.CivilWarActive) boost *= 1.0 - c.CivilWarEconomyDisruption;
        if (c.ScaleEconomyGain > 0)
        {
            double u = p.Output / System.Math.Max(r.Markets[g].LastDemand, 1e-9);
            boost *= 1.0 + c.ScaleEconomyGain * u / (u + c.ScaleEconomyHalf);
        }
        double q = c.ReignitionDemandFrac.Value * (Simulation.SlotLaborPerHead / l * boost * pf) - p.Output;
        return double.IsFinite(q) && q > 0 ? q : 0.0;
    }

    /// <summary>(1842) c250rs 列 seatFracN（腕の前の反証役の中の指摘）：席の道がある州の席になる工場で、倒産でなく門が開き、席が端数（0＜Scale＜1）の物を 1 と数える。
    /// 席 0 の注文の切り替えは Scale が厳密に 0 かどうかで決まる＝端数の席の工場は前の規則（DesiredOutput＝ε 席ぶん）の側にいる。その数を見分けるための列（盤面から数え直す・エンジンの関数は呼ばない）。</summary>
    static int RoSeatFrac(World w, Region r, Producer p)
    {
        var c = w.Coef;
        int g = p.GoodId;
        if (!(c.FactorySlots > 0) || !(c.RecipeEquipment > 0) || !r.SlotsPlaced || w.WarmupFrozen) return 0;
        if (!p.BuysLabor || p.IsRgo || g < 0 || g >= Catalog.Goods.Length || Catalog.Goods[g].Tier == GoodTier.Service) return 0;
        if (!(p.Scale > 0 && p.Scale < 1) || p.Bankrupt) return 0;
        return Discovery.Gate(r, p) > 0 ? 1 : 0;
    }

    sealed class RoAcc { public int N; public double O, Cap, Sc, OMc, OSelf, OAb, OBp, SMc, SSelf, SAb, SBp, SEndow, SZ; public int NEndow, NSiteFound, NSeatFrac; }
    sealed class RoSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, RoSink> RoSinks = new();

    /// <summary>国 1 つの行（番人用）：財の id・レシピ名・級の順。</summary>
    internal static List<(int Good, string Recipe, string Class, int N, double O, double Cap, double Sc, double Mc, double Self, double Ab, double Bp, double Endow, double SiteF, double SeatZeroOrder, int SeatFracN)> RoRows(World w, int goodLimit)
    {
        var acc = new Dictionary<(int, string, string), RoAcc>();
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Producers)
            {
                int g = p.GoodId;
                if (g < 0 || g >= r.Markets.Length || g >= goodLimit) continue;
                var x = RoRead(w, r, p);
                var key = (g, p.RecipeName.Length == 0 ? "(既定)" : p.RecipeName, x.Class);
                if (!acc.TryGetValue(key, out var a)) { a = new RoAcc(); acc[key] = a; }
                double o = p.Output;
                a.N++; a.O += o; a.Cap += p.Capacity; a.Sc += p.Scale;
                a.OMc += o * x.Mc; a.OSelf += o * x.Self; a.OAb += o * x.IfAbundance; a.OBp += o * x.IfBprime;
                a.SMc += x.Mc; a.SSelf += x.Self; a.SAb += x.IfAbundance; a.SBp += x.IfBprime;
                if (!double.IsNaN(x.Endow)) { a.SEndow += x.Endow; a.NEndow++; }
                if (p.SiteFound) a.NSiteFound++;
                a.SZ += RoSeatZeroOrder(w, r, p, x.Mc);   // (1842) c250rs
                a.NSeatFrac += RoSeatFrac(w, r, p);       // (1842) c250rs
            }
        }
        var keys = new List<(int, string, string)>(acc.Keys);
        keys.Sort((a, b) => { int t = a.Item1.CompareTo(b.Item1); if (t != 0) return t; t = string.CompareOrdinal(a.Item2, b.Item2); return t != 0 ? t : string.CompareOrdinal(a.Item3, b.Item3); });
        var rows = new List<(int, string, string, int, double, double, double, double, double, double, double, double, double, double, int)>(keys.Count);
        foreach (var k in keys)
        {
            var a = acc[k]; bool wgt = a.O > 0;
            rows.Add((k.Item1, k.Item2, k.Item3, a.N, a.O, a.Cap, a.Sc,
                wgt ? a.OMc / a.O : a.SMc / a.N, wgt ? a.OSelf / a.O : a.SSelf / a.N, wgt ? a.OAb / a.O : a.SAb / a.N, wgt ? a.OBp / a.O : a.SBp / a.N,
                a.NEndow > 0 ? a.SEndow / a.NEndow : double.NaN, k.Item3 == "X" ? (double)a.NSiteFound / a.N : double.NaN, a.SZ, a.NSeatFrac));
        }
        return rows;
    }

    static void RecipeoutTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.BuyShadow) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        bool yearEnd = q % Calendar.QuartersPerYear == Calendar.QuartersPerYear - 1;
        if (!yearEnd || sim.Nations.Count == 0 || !NgYear(sim.Nations[0].World.Year)) return;
        var sk = RoSinks.GetValue(sim, _ => new RoSink());
        if (sk.W is null) { sk.W = Open("recipeout", seed); sk.W.WriteLine(RecipeoutHeaderText); }
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int yearLabel = sim.Nations[0].World.Year;
        // 国の行は nationgood_s と同じ：清算に居た国→清算の後に増えた国
        var worlds = new List<World>(); var seen = new HashSet<World>(); int goodLimit = Catalog.Goods.Length;
        if (NgAccs.TryGetValue(sim.Market, out var a0) && a0.Any) { foreach (var w0 in a0.Worlds) if (seen.Add(w0)) worlds.Add(w0); goodLimit = System.Math.Min(goodLimit, a0.Gc); }
        foreach (var n in sim.Nations) if (seen.Add(n.World)) worlds.Add(n.World);
        foreach (var w in worlds)
        {
            string nm = NameOf(w);
            foreach (var row in RoRows(w, goodLimit))
                sk.W.WriteLine(string.Join('\t', I(yearLabel), nm, Catalog.Goods[row.Good].Name, row.Recipe, row.Class, I(row.N), FR(row.O), FR(row.Cap), FR(row.Sc), FR(row.Mc), FR(row.Self), FR(row.Ab), FR(row.Endow), FR(row.SiteF), FR(row.Bp), FR(row.SeatZeroOrder), I(row.SeatFracN)));
        }
    }

    static void RecipeoutClose(MultiNationSim sim) { if (RoSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
