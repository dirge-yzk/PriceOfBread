using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 jobentry_s：専門職（技師・教師・官僚・医者）の席と稼ぎの比、出し手の工場労働者の読み書きと男の割合、工場の労働の足りない割合、行政の足り具合を、州×年（第 4 四半期の末）の 1 行に並べる。
// 盤面を読むだけ（エンジンの Meritocracy を呼ばない・力学の値を書かない・乱数を引かない・貯める物が無い）。
public static partial class Instruments
{
    internal const string JobEntryHeaderText = "quarter\tyear\tnation\tregion\ttier\tpopK\tworkerK\tworkerLitShare\tworkerMenShare\tlaborLackShare\tadminFillShare"
        + "\tengK\tengOpenK\tengX\tteaK\tteaOpenK\tteaX\tburK\tburOpenK\tburX\tdocK\tdocOpenK\tdocX";

    sealed class JobEntrySink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, JobEntrySink> JobEntrySinks = new();

    /// <summary>1 州の 1 行（quarter・year・nation を除く）。workerMenShare＝16〜60 歳のうち男の割合・laborLackShare＝工場の労働力の市場の足りない量÷注文・OpenK＝役務の足りない量÷1 人の作る量・
    /// X＝1 人の先月の手取り÷(工場労働者の 1 人の先月の手取り×PromotionPremium)（人が居ないか点が 0 なら nan）。</summary>
    internal static string JobEntryRow(Region r, Coefficients c)
    {
        double pop = 0; foreach (var p in r.Pops) pop += p.Size;
        Pop? k = r.MeritFromIndex >= 0 ? r.Pops[r.MeritFromIndex] : null;
        double heads = k?.Size ?? 0, point = heads > 1e-9 ? System.Math.Max(0, k!.LastEarnedPerMonth.Value) / heads * c.PromotionPremium : 0, men = 0, adults = 0;
        if (heads > 1e-9)
        {
            var L = Pop.Layout;
            for (int b = 0; b < L.Bands; b++) { double at = L.Overlap(b, 16, 60); men += k!.Ages[2 * b] * at; adults += (k.Ages[2 * b] + k.Ages[2 * b + 1]) * at; }
        }
        var lm = r.Markets[Catalog.LaborId];
        var cells = new List<string> { r.Name, r.Tier.ToString(), F(pop), F(heads), F(heads > 1e-9 ? k!.Literacy : double.NaN), F(adults > 0 ? men / adults : double.NaN),
            F(lm.LastDemand > 0 ? System.Math.Max(0, lm.LastShortage) / lm.LastDemand : 0), F(r.BureaucratPopIndex >= 0 ? r.AdminFill : double.NaN) };
        for (int j = 0; j < 4; j++)
        {
            int idx = MidIndex(r, j);
            if (idx < 0) { cells.Add("nan"); cells.Add("nan"); cells.Add("nan"); continue; }
            var t = r.Pops[idx]; double open = 0;
            foreach (var s in r.Producers)
            {
                if (s.LaborPopIndex != idx || s.Bankrupt || Catalog.Goods[s.GoodId].Tier != GoodTier.Service) continue;
                double each = s.Productivity * Discovery.Gate(r, s) * (r.CivilWarActive ? 1.0 - c.CivilWarEconomyDisruption : 1.0), lack = r.Markets[s.GoodId].LastShortage;
                if (each > 0 && lack > 0) open = lack / each;
                break;
            }
            cells.Add(F(t.Size)); cells.Add(F(open)); cells.Add(F(t.Size > 1e-9 && point > 1e-9 ? System.Math.Max(0, t.LastEarnedPerMonth.Value) / t.Size / point : double.NaN));
        }
        return string.Join('\t', cells);
    }

    static void JobEntryTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Wants("jobentry_s") || q % 4 != 3 || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = JobEntrySinks.GetValue(sim, _ => new JobEntrySink());
        if (sk.W is null) { sk.W = Open("jobentry", seed); sk.W.WriteLine(JobEntryHeaderText); }
        string head = q.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t" + (1783 + q / 4).ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t";
        foreach (var n in sim.Nations)
        {
            string nation = NameOf(n.World);
            foreach (var r in n.World.Regions) sk.W.WriteLine(head + nation + "\t" + JobEntryRow(r, n.World.Coef));
        }
    }

    static void JobEntryClose(MultiNationSim sim) { if (JobEntrySinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
