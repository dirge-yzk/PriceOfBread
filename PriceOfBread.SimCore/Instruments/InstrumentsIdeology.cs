namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない。〔履歴 InstrumentsIdeology.cs#1〕
public static partial class Instruments
{
    static readonly string[] IdeoNames = Enum.GetNames<Ideology>();
    internal static readonly string IdeologyHeaderLine = "quarter\tyear\tnationUid\tnation\tpopK\tnationalWeightSumIndex\t"
        + string.Join('\t', IdeoNames.Select(n => "ideoNational" + n + "Share")) + "\t"
        + string.Join('\t', IdeoNames.Select(n => "ideoPopMean" + n + "Share"))
        + "\tconsciousnessMeanShare\tconsciousnessConsFamilyShare\tconsciousnessLibFamilyShare\tconsciousnessSocFamilyShare\tnewsReadableShare\tnewsFillLiterateMeanShare\tvoteConsShare\tvoteLibShare\tvoteSocShare";

    /// <summary>国民の集計（重み＝人数×意識）と素の人口平均。戻り値＝（National の 11 本・素の平均の 11 本・重みの和）。</summary>
    internal static (double[] National, double[] PopMean, double WeightSum) IdeologyShares(World w)
    {
        var national = Ideologies.National(w);
        var mean = new double[Ideologies.Count];
        double tot = 0, wsum = 0;
        foreach (var p in w.AllPops())
        {
            var s = p.IdeologyShares;
            for (int k = 0; k < mean.Length; k++) mean[k] += s[k] * p.Size;
            tot += p.Size;
            double weight = p.Size * p.Consciousness;
            if (weight > 0) wsum += weight;
        }
        if (tot > 0) for (int k = 0; k < mean.Length; k++) mean[k] /= tot;
        return (national, mean, wsum);
    }

    /// <summary>(2341) 右端の 9 列：意識の人口平均・族ごとの意識（重み＝人口×族の割合）3・新聞の読める分と届き（重み＝人口×識字）・得票率 3。
    /// 読める分は設計の式をここに書く＝力学の関数を呼ばない（力学が崩れても列が一緒に動かない）。四半期の末の盤面で出す＝思想はその四半期に更新した後の値。重みの和 0 は nan。</summary>
    internal static double[] PressColumns(World w)
    {
        double pop = 0, consc = 0, readers = 0, readable = 0, fill = 0;
        double[] famPop = new double[3], famConsc = new double[3];
        foreach (var r in w.Regions)
        {
            double rule = r.Rule.Length == 4 ? r.Rule[0] : 1.0, admin = r.AdminFill;
            double reach = (rule > 1 ? 1 : rule > 0 ? rule : 0) * (admin > 1 ? 1 : admin > 0 ? admin : 0);
            foreach (var p in r.Pops)
            {
                if (!(p.Size > 0)) continue;
                pop += p.Size; consc += p.Size * p.Consciousness;
                double[] fam = new double[3]; double sum = 0;
                for (int k = 0; k < p.IdeologyShares.Length; k++) { fam[PoliticalQuantities.FamilyOf(k)] += p.IdeologyShares[k]; sum += p.IdeologyShares[k]; }
                if (!(sum > 1e-9)) { fam[0] = 1; fam[1] = fam[2] = 0; sum = 1; }
                for (int f = 0; f < 3; f++) { famPop[f] += p.Size * fam[f] / sum; famConsc[f] += p.Size * fam[f] / sum * p.Consciousness; }
                double banned = w.Censorship == CensorshipLaw.FreePress ? 0 : w.Censorship == CensorshipLaw.Censorship ? (sum - fam[w.GoverningParty]) / sum : 1;
                double rd = p.Size * p.Literacy;
                readers += rd; fill += rd * p.NewsFill; readable += rd * p.NewsFill * (1 - reach * banned);
            }
        }
        static double Div(double a, double b) => b > 0 ? a / b : double.NaN;
        return [Div(consc, pop), Div(famConsc[0], famPop[0]), Div(famConsc[1], famPop[1]), Div(famConsc[2], famPop[2]), Div(readable, readers), Div(fill, readers), w.VoteShares[0], w.VoteShares[1], w.VoteShares[2]];
    }

    static void IdeologyFold(Sink sk, ulong seed, World w, WState st, int q, bool picked, bool yearEnd)
    {
        if (!(picked || yearEnd)) return;
        double popK = w.TotalPopulation;
        if (!(popK > 0)) return;   // 死んだ国（人口 0）は行を出さない
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var (nat, mean, wsum) = IdeologyShares(w);
        sk.Ide ??= Open("ideology", seed);
        if (!sk.IdeHeader) { sk.Ide.WriteLine(IdeologyHeaderLine); sk.IdeHeader = true; }
        sk.Ide.WriteLine(I(q) + "\t" + I(w.Year) + "\t" + I(st.Uid) + "\t" + NameOf(w) + "\t" + F(popK) + "\t" + F(wsum) + "\t" + string.Join('\t', nat.Select(F)) + "\t" + string.Join('\t', mean.Select(F)) + "\t" + string.Join('\t', PressColumns(w).Select(F)));
    }
}
