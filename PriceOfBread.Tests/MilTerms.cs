using System.Collections.Generic;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>(2427) 闘争度の目標の 2 項（喪失・飢え）を今の盤面で読む。<see cref="Politics.Step"/> の前に呼べば、その歩が目標に使う値と同じ。</summary>
internal static class MilTerms
{
    public static Dictionary<Pop, (double Loss, double Famine)> Of(World w)
    {
        bool war = Politics.ConscriptWarNow(w);
        var terms = new Dictionary<Pop, (double Loss, double Famine)>(ReferenceEqualityComparer.Instance);
        foreach (var r in w.Regions)
        {
            var (incl, foreign, conscript) = Politics.MilitancyRegionArgs(w, r, war);
            foreach (var p in r.Pops) terms[p] = Politics.MilitancyTargetTerms(w, w.Coef, p, incl, foreign, conscript);
        }
        return terms;
    }
}
