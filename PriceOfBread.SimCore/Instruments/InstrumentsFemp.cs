namespace PriceOfBread.SimCore;

// (1351) 女性参加の構造値（FemalePartBase）と賃金保持・困窮の重みを国ごとに数える表 femp_s。力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない。
// newStruct＝FemalePartBase（賃金保持に依らない構造値）。(1578) 旧の式の列 oldStruct と係数 FemalePartProperty は消した。(2364) 同じ値の列 actualStruct（州の欄が無くなり newStruct と必ず同じ）も消した。
// 賃金保持と困窮は州の人口（POP の大きさの和）で国へ加重する。エンジンの関数は呼ばず、州の欄と係数を計器が自分で読む。
public static partial class Instruments
{
    internal const string FempHeaderText = "quarter\tyear\tnation\twomenRightsCode\tretention\tnewStruct\tdistressMax";

    static void FempFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Tg.Femp) return;   // 書く表が選ばれていなければ飛ぶ
        double sz = 0, ret = 0, dis = 0;
        var c = w.Coef;
        foreach (var r in w.Regions)
        {
            double s = 0; foreach (var p in r.Pops) s += p.Size;
            if (!(s > 0)) continue;
            sz += s;
            ret += s * r.WomenWageRetention;
            dis += s * (c.FemaleNeedWeight * r.WomenWageRetention);
        }
        if (!(sz > 0)) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sk.Femp ??= Open("femp", seed);
        if (!sk.FempHeader) { sk.Femp.WriteLine(FempHeaderText); sk.FempHeader = true; }
        sk.Femp.WriteLine(string.Join('\t', I(q), I(w.Year), NameOf(w), I((int)w.WomenRights), F(ret / sz), F(c.FemalePartBase), F(dis / sz)));
    }
}
