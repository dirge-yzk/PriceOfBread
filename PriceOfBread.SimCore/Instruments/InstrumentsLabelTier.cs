namespace PriceOfBread.SimCore;

// (1290) c133mr 計器 labeltier_s：四半期の末に国ごとに、国の主流の札（Power.Culture・Power.Religion）と、同じ盤面の旧の規則
// （本国格の州だけ・人口）と新の規則（文化は中核の人〔人口×中核の割合〕、中核の人が居なければ人口。本国格に札の付いた人口が無い札だけ植民地格の州で数える）を
// 計器が自分で数えて並べる。札の選びと人口はエンジンの関数を呼ばず自分で読む（Diplomacy.MajorityCultureReligion を呼ばない）。中核の人の数だけは本体の Diplomacy.CoreHeads を呼ぶ＝その列（core）は本体の数え方と一緒に動き、本体の独立な確かめにならない（独立なのは札の選びと人口だけ。自分で数える形は計器の .Value を 1 か所増やし、ValueCountRatchetTests の Instruments の数〔宣言が要る〕を動かす＝(2304) は注を直し形は替えない・0 の 357）。
// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（置き場は計器の ConditionalWeakTable＝セーブに載らない）。
// 列：colonyData・tierOrder は旗の焼き込みで常に 1。tierC・tierR＝新の規則が札を選んだ格（H 本国格・C 植民地格・（A 全ての州は旗の焼き込みで出なくなった）・- 空）。changedC・changedR＝新≠旧。
// coreEthnicShare＝国の全ての州の、人口で重みの中核の割合（首都だけの反乱国の割合は secession_s に出ない＝ここで読む）。
public static partial class Instruments
{
    internal const string LabelTierHeaderText = "quarter\tyear\tnation\tcolonyData\ttierOrder\tregions\tcolonialRegions"
        + "\tpowerCulture\tpowerReligion\tpowerCultureEmptyFlag\tpowerReligionEmptyFlag"
        + "\thomeLabelledPopC\thomeLabelledPopR\tcolLabelledPopC\tcolLabelledPopR"
        + "\toldCulture\toldReligion\tnewCulture\tnewReligion\ttierC\ttierR\tcapCulture\tcapReligion\tchangedC\tchangedR\tcoreEthnicShare";

    sealed class LtSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, LtSink> LtSinks = new();

    // 計器の多数決（人口の和が最大の札・同じ値は先に現れた札＝州の並びの順）
    static string LtBest(List<(string Label, double Pop)> t)
    {
        var sum = new List<(string Label, double Pop)>();
        foreach (var (lab, pop) in t)
        {
            int k = sum.FindIndex(x => x.Label == lab);
            if (k < 0) sum.Add((lab, pop)); else sum[k] = (lab, sum[k].Pop + pop);
        }
        string b = ""; double bv = 0;
        foreach (var (lab, v) in sum) if (v > bv) { bv = v; b = lab; }
        return b;
    }

    /// <summary>1 国の行（quarter の前まで・試験の読み口）。その国に州が無いか Power が無ければ null。</summary>
    internal static string? LabelTierRow(World w)
    {
        if (w.SelfPower is not { } pw || w.Regions.Count == 0) return null;
        var hC = new List<(string, double)>(); var hR = new List<(string, double)>();
        var cC = new List<(string, double)>(); var cR = new List<(string, double)>(); var hK = new List<(string, double)>(); var cK = new List<(string, double)>();
        double hpC = 0, hpR = 0, cpC = 0, cpR = 0, allPop = 0, allCore = 0; int nCol = 0;
        foreach (var r in w.Regions)
        {
            bool col = r.Tier == RegionTier.Colonial;
            if (col) nCol++;
            double pop = 0, core = Diplomacy.CoreHeads(r); foreach (var p in r.Pops) pop += p.Size;
            if (!(pop > 0)) continue;
            allPop += pop; allCore += core;
            if (r.Culture.Length > 0) (col ? cK : hK).Add((r.Culture, core));
            if (r.Culture.Length > 0) { if (col) { cC.Add((r.Culture, pop)); cpC += pop; } else { hC.Add((r.Culture, pop)); hpC += pop; } }
            if (r.Religion.Length > 0) { if (col) { cR.Add((r.Religion, pop)); cpR += pop; } else { hR.Add((r.Religion, pop)); hpR += pop; } }
        }
        // 旧：本国格の州だけで数えた札（格の順の前）
        string oldC = LtBest(hC), oldR = LtBest(hR);
        string LtCore(List<(string, double)> k, List<(string, double)> p) => LtBest(k) is { Length: > 0 } b ? b : LtBest(p);
        string newC = LtCore(hK, hC), newR = oldR, tC = hC.Count > 0 ? "H" : "-", tR = hR.Count > 0 ? "H" : "-";
        if (hC.Count == 0) { newC = LtCore(cK, cC); tC = cC.Count > 0 ? "C" : "-"; }
        if (hR.Count == 0) { newR = LtBest(cR); tR = cR.Count > 0 ? "C" : "-"; }
        static string B(bool b) => b ? "1" : "0";
        var cap = w.Region;
        return string.Join('\t', F(w.Year), NameOf(w), B(true), B(true), w.Regions.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            nCol.ToString(System.Globalization.CultureInfo.InvariantCulture), pw.Culture, pw.Religion, B(pw.Culture.Length == 0), B(pw.Religion.Length == 0),
            F(hpC), F(hpR), F(cpC), F(cpR), oldC, oldR, newC, newR, tC, tR, cap.Culture, cap.Religion, B(newC != oldC), B(newR != oldR), F(allPop > 0 ? allCore / allPop : double.NaN));
    }

    /// <summary>四半期の末：全ての国の行を書く。</summary>
    static void LabelTierTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Wants("labeltier_s")) return;
        var sk = LtSinks.GetValue(sim, _ => new LtSink());
        string qs = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var n in sim.Nations)
        {
            if (LabelTierRow(n.World) is not { } row) continue;
            if (sk.W is null) { sk.W = Open("labeltier", seed); sk.W.WriteLine(LabelTierHeaderText); }
            sk.W.Write(qs); sk.W.Write('\t'); sk.W.WriteLine(row);
        }
    }

    static void LabelTierClose(MultiNationSim sim) { if (LtSinks.TryGetValue(sim, out var s)) { s.W?.Dispose(); s.W = null; } }
}
