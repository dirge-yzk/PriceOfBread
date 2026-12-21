namespace PriceOfBread.SimCore;

// (2109) c316mo 計器 salesplit_s：売上の分け（EconomyStep の share・UnionBargaining の同じ式）の 2 つの道を、州×月×財の行で数える（世界は変えない・値を書かない・乱数を引かない）。
//   頭数の道＝作った量の和 ActSum が 1e-9 以下で売上が正の財：売上は作っていない作り手を含めて頭数で等分される（作った量が 0 の作り手へ行く額が列 revToNonMakers）。
//   塵の道＝ActSum が 1e-9 を超え 1e-3 以下の財：1 人が作った量の比で売上の全てか大半を受ける（列 maxShare・maxShareOut）。
//   行は ActSum が 1e-3 以下で売上が 1e-9 を超える州×月×財だけ（それより大きい財は普通の分けで行を書かない）。桁の区分は閾値で数えを切らず band の列に並べる（le1e-9・le1e-6・le1e-3）。
//   組合の側（UnionBargaining.Prepare）は同じ ActSum・同じ式を読む＝ unionOn の列（その月の州で組合の交渉が走ったか）を添えるだけで二重に数えない。
// エンジンから受け取るのは作った量の配列と売上の配列（その月の分けが読む物）。分けの比・区分・最大の分けは計器が自分で数える。積み置きは World を鍵にした ConditionalWeakTable（セーブに書かない）。助走の月は数えない。
public static partial class Instruments
{
    internal const string SalesplitHeaderText = "year\tquarter\ttick\tnation\tregion\tgood\tproducers\tmakers\tactSum\trevenue\tband\theadsPath\tunionOn\trevToNonMakers\tmaxShare\tmaxShareOut";

    sealed class SalesplitAcc { public readonly List<string> Rows = []; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, SalesplitAcc> SalesplitAccs = new();

    /// <summary>売上の分けの直前から（INS のときだけ）：州 <paramref name="r"/> のその月の作った量 <paramref name="actOut"/>（作り手ごと）・財ごとの和 <paramref name="actSum"/>・売上 <paramref name="revenue"/>。</summary>
    internal static void Salesplit(World w, Region r, int np, byte[] dormant, double[] actOut, double[] actSum, int[] producerCount, double[] revenue, bool unionOn)
    {
        if (!Wants("salesplit_s") || w.WarmupFrozen) return;
        int ng = Math.Min(Math.Min(actSum.Length, revenue.Length), producerCount.Length);
        bool[]? pick = null;
        for (int g = 0; g < ng; g++)
            if (producerCount[g] > 0 && revenue[g] > 1e-9 && actSum[g] <= 1e-3) (pick ??= new bool[ng])[g] = true;
        if (pick is null) return;
        var rows = SalesplitAccs.GetValue(w, _ => new SalesplitAcc()).Rows;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var makers = new int[ng]; var toNon = new double[ng]; var maxShare = new double[ng]; var maxOut = new double[ng];
        for (int pi = 0; pi < np; pi++)
        {
            if (dormant[pi] == 1) continue;
            int g = r.Producers[pi].GoodId;
            if (g >= ng || !pick[g]) continue;
            double share = actSum[g] > 1e-9 ? actOut[pi] / actSum[g] : 1.0 / producerCount[g];
            if (actOut[pi] > 0) makers[g]++; else toNon[g] += revenue[g] * share;
            if (share > maxShare[g]) { maxShare[g] = share; maxOut[g] = actOut[pi]; }
        }
        string nation = NameOf(w);
        for (int g = 0; g < ng; g++)
        {
            if (!pick[g]) continue;
            double a = actSum[g];
            string band = a <= 1e-9 ? "le1e-9" : a <= 1e-6 ? "le1e-6" : "le1e-3";
            rows.Add(w.Year.ToString(inv) + "\t{Q}\t" + w.Tick.ToString(inv) + "\t" + nation + "\t" + r.Name + "\t" + Catalog.Goods[g].Name + "\t" + producerCount[g].ToString(inv) + "\t" + makers[g].ToString(inv)
                + "\t" + a.ToString("G17", inv) + "\t" + revenue[g].ToString("G17", inv) + "\t" + band + "\t" + (a <= 1e-9 ? "1" : "0") + "\t" + (unionOn ? "1" : "0")
                + "\t" + toNon[g].ToString("G17", inv) + "\t" + maxShare[g].ToString("G17", inv) + "\t" + maxOut[g].ToString("G17", inv));
        }
    }

    internal static void SalesplitClear(World w) => SalesplitAccs.Remove(w);

    static void SalesplitFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("salesplit_s")) return;
        if (!SalesplitAccs.TryGetValue(w, out var a) || a.Rows.Count == 0) return;
        sk.Salesplit ??= Open("salesplit", seed);
        if (!sk.SalesplitHeader) { sk.Salesplit.WriteLine(SalesplitHeaderText); sk.SalesplitHeader = true; }
        string qs = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var row in a.Rows) sk.Salesplit.WriteLine(row.Replace("{Q}", qs));
        a.Rows.Clear();
    }

    /// <summary>試験の読み口：積み置きの行（四半期の列は {Q} のまま）。</summary>
    internal static string[] SalesplitRows(World w) => SalesplitAccs.TryGetValue(w, out var a) ? a.Rows.ToArray() : [];
}
