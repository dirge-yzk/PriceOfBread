using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 opencap_s（国ごとに 1 行・助走の終わりに 1 度だけ）：開幕の扶養力の線（fx/opencap）の段 0。元の人口を置く前と後の値と、その時の条件。本番の枝には入れない。
// 盤面の値だけを読む（力学の値を書かない・乱数を引かない・計算量の台帳へ足さない）。受け口は助走の終わりの 1 行（MultiNationSim.WarmupEconomy の PlaceOpeningAnchor の前と後）だけで、書くのは助走の直後の断面（Phase "warm"）。
// residualShare＝CapacityOf（置いた後の元の人口の和・食＝1）÷元の人口を持つ州の人口の和 − 1＝止める線 2 が読む。元の人口を持つ州の無い国は、和も 0 なら 0・そうでなければ無限大。
public static partial class Instruments
{
    internal const string OpencapHeaderText = "nation\tregionsCount\tanchorRegionsCount\tpopK\tanchorRegionPopK\tlivingShare\tanchorBeforeK\tanchorAfterK\tresidualShare\tsanitationShare\turbanShare\tcareTermShare\tfoodFillShare";
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, List<string>> OpencapRows = new();

    static double OpencapAnchorSum(World w) { double a = 0; foreach (var r in w.Regions) a += r.AnchorPopulation; return a; }

    /// <summary>置く前の、国ごとの元の人口の和（Nations の順）。表を選んでいなければ null。</summary>
    internal static double[]? OpencapBefore(MultiNationSim sim)
    {
        if (!Wants("opencap_s")) return null;
        var before = new double[sim.Nations.Count];
        for (int i = 0; i < before.Length; i++) before[i] = OpencapAnchorSum(sim.Nations[i].World);
        return before;
    }

    /// <summary>置いた後：条件・元の人口・止める線 2 のずれを国ごとに 1 行。</summary>
    internal static void OpencapAfter(MultiNationSim sim, double[] before)
    {
        var rows = new List<string>();
        for (int i = 0; i < before.Length; i++)
        {
            var w = sim.Nations[i].World; double home = 0; int anchored = 0;
            foreach (var r in w.Regions) if (r.AnchorPopulation > 0) { home += r.SumPopulation(); anchored++; }
            double sanitation = Simulation.SanitationMean(w), care = Simulation.CareTerm(w, out _), living = Simulation.CapacityOf(1.0, w, sanitation, 1.0, care), after = OpencapAnchorSum(w);
            double held = Simulation.CapacityOf(after, w, sanitation, 1.0, care), residual = home > 0 ? held / home - 1 : after == 0 ? 0 : double.PositiveInfinity;
            double[] v = [w.Regions.Count, anchored, w.TotalPopulation, home, living, before[i], after, residual, sanitation, w.UrbanShare, care, w.FoodFill];
            rows.Add(NameOf(w) + "\t" + string.Join('\t', System.Array.ConvertAll(v, F)));
        }
        OpencapRows.AddOrUpdate(sim, rows);
    }

    /// <summary>助走の直後の断面で書いて、控えを捨てる。</summary>
    static void OpencapFlush(MultiNationSim sim, ulong seed)
    {
        if (!OpencapRows.TryGetValue(sim, out var rows)) return;
        using (var o = Open("opencap", seed)) { o.WriteLine(OpencapHeaderText); foreach (var l in rows) o.WriteLine(l); }
        OpencapRows.Remove(sim);
    }
}
