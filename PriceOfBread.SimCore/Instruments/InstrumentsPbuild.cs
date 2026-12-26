namespace PriceOfBread.SimCore;

/// <summary>計器 pbuild_s（読むだけ・四半期×国・全ての国）：民間の建設の望みと、その元の工場の損益を州×月で数えて国へ足す。
/// お金の列は 3 か月×州の和（自国の通貨。国の GDP は nation_s の nominalGdpPerYear＝年額と割る：払い÷GDP＝paid×4÷nominalGdpPerYear）。…Months の列は州×月の数、popK… の列は州の人口（千人）×月の和。助走の月は数えない。
/// gains・losses＝席を配る候補の工場（工場・発見の門が開いた・倒産していない）の、前の月の売上−費用に民間の取り分を掛けた物の、儲けの和と損の和（損は正の数）。望みの式を読まず、この計器が自分で数える＝望みの式を替える前と後の木で同じ物が並ぶ。
/// want＝建てたい額・estWant＝そのうち、まだ 1 スロット無い工場の見込みの分（見込みを読まない木では 0）・planned＝予算で切った後の額・paid＝実際の払い。
/// 望みが 0 の州の訳：noWantGain…＝儲かった工場が在る・noWantBudget…＝お金は在る・両方＝…BudgetGain。netLoss…＝損の和が儲けの和より大きい。</summary>
public static partial class Instruments
{
    internal const string PbuildHeaderText = "year\tquarter\tnation\tregionMonths\tgains\tlosses\twant\testWant\tbudget\tplanned\tplannedEst\tpaid\tbudgetBoundMonths\tnoWantMonths\tnoWantGainMonths\tnoWantBudgetMonths\tnoWantBudget\tnetLossMonths\tnetLossGainMonths\tgainsWhereNetLoss\tpopK\tpopKEst50\tpopKNoWant\tpopKNoWantBudget\tpopKNoWantBudgetGain\tnFactoryMonths\tnGainMonths\tnLossMonths";
    const int PbuildCols = 25;
    sealed class PbuildAcc { public readonly double[] V = new double[PbuildCols]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, PbuildAcc> PbuildAccs = new();

    /// <summary>望みと計画を決めた直後（州×月に 1 回）。<paramref name="gate"/>＝作り手ごとの発見の門。</summary>
    internal static void PbuildPlan(World w, Region r, double[] gate, double want, double est, double budget, double planned)
    {
        if (!Wants("pbuild_s") || w.WarmupFrozen) return;
        var v = PbuildAccs.GetValue(w, static _ => new PbuildAcc()).V;
        double gains = 0, losses = 0, pop = 0;
        for (int i = 0; i < r.Producers.Count; i++)
        {
            var s = r.Producers[i];
            if (!FactoryEquipment.Eligible(s) || s.Bankrupt || !(gate[i] > 0)) continue;
            double own = (1.0 - World.StateProfitShare(s)) * (s.LastRevenue - s.LastCost);
            v[22]++; if (own > 0) { gains += own; v[23]++; } else if (own < 0) { losses -= own; v[24]++; }
        }
        foreach (var p in r.Pops) pop += p.Size;
        double phi = want > 0 ? est / want : 0;
        v[0]++; v[1] += gains; v[2] += losses; v[3] += want; v[4] += est; v[5] += budget; v[6] += planned; v[7] += planned * phi;
        if (budget < want) v[9]++;
        if (!(want > 0))
        {
            v[10]++; v[19] += pop; if (gains > 0) v[11]++;
            if (budget > 0) { v[12]++; v[13] += budget; v[20] += pop; if (gains > 0) v[21] += pop; }
        }
        if (losses > gains) { v[14]++; v[16] += gains; if (gains > 0) v[15]++; }
        v[17] += pop; if (phi >= .5) v[18] += pop;
    }

    /// <summary>建設の払いの決済から（材料＋工賃）。</summary>
    internal static void PbuildPaid(World w, double cost)
    {
        if (!Wants("pbuild_s") || w.WarmupFrozen) return;
        PbuildAccs.GetValue(w, static _ => new PbuildAcc()).V[8] += cost;
    }

    /// <summary>試験の口：その国の積算（列は見出しの regionMonths から）。</summary>
    internal static double[]? PbuildRaw(World w) => PbuildAccs.TryGetValue(w, out var a) ? a.V : null;

    static void PbuildFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("pbuild_s") || !PbuildAccs.TryGetValue(w, out var a) || !(a.V[0] > 0)) return;
        string I(int x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sk.Pbuild ??= Open("pbuild", seed);
        if (!sk.PbuildHeader) { sk.Pbuild.WriteLine(PbuildHeaderText); sk.PbuildHeader = true; }
        sk.Pbuild.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + NameOf(w) + "\t" + string.Join('\t', a.V.Select(F)));
        System.Array.Clear(a.V);
    }
}
