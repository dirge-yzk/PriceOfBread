namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない。〔履歴 InstrumentsEpi.cs#1〕
public static partial class Instruments
{
    internal const string EpiHeaderText = "quarter	year	nation	region	tier	origin	regionUrbanShare	nationUrbanShare	maxUrbanShare	regionPopKBefore	deadK	infraFillShare	soapFillShare	nationOnsetMulShare";

    /// <summary>疫病が 1 つの州に当たった所（<see cref="World.TriggerEpidemic"/> の <c>ApplyEpidemicDeaths</c> の直後）：行を溜める。読むだけ。四半期の末の <see cref="EpiFold"/> が書いて消す。</summary>
    internal static void EpidemicHit(World w, Region r, int origin, double regionShare, double maxShare, double nationShare, double popBefore, double dead)
    {
        if (!Tg.Epi) return;   // (1603) epi_s を選ばなければ行の文字を組まず溜めない（EpiFold は EpiRows が null なら即 return）
        var st = S(w);
        st.EpiRows ??= new List<string>();
        st.EpiRows.Add(EpiRow(w, r, origin, regionShare, maxShare, nationShare, popBefore, dead));
    }

    /// <summary>epi_s の 1 行（quarter・year の前まで・列の順は見出しのとおり）。右端の 3 列＝当たった州の水と石鹸の充足、国の起こりの倍率 Σ都市の人×(1−起こりの重み×衛生)÷Σ都市の人（＝World.EpidemicOnsetRisk÷都市の割合。エンジンの式は呼ばず生の欄から書く・都市の人が 0 なら nan）。</summary>
    internal static string EpiRow(World w, Region r, int origin, double regionShare, double maxShare, double nationShare, double popBefore, double dead)
    {
        double urban = 0, open = 0;
        foreach (var q in w.Regions)
        {
            if (q.SumPopulation() < 1e-9) continue;
            double u = q.SumUrbanPopulation(); urban += u;
            open += u * (1.0 - w.Coef.EpidemicOnsetSanitationWeight * System.Math.Clamp(q.InfraFill + w.Coef.SoapSanitationWeight * q.SoapFill, 0.0, 1.0));
        }
        return string.Join('	', NameOf(w), r.Name, r.Tier.ToString(), origin.ToString(System.Globalization.CultureInfo.InvariantCulture), F(regionShare), F(nationShare), F(maxShare), F(popBefore), F(dead),
            F(r.InfraFill), F(r.SoapFill), F(urban > 0 ? open / urban : double.NaN));
    }

    internal static bool EpiRowsPending(World w) => S(w).EpiRows is not null;   // 試験の口（読むだけ）

    static void EpiFold(Sink sk, ulong seed, World w, WState st, int q)
    {
        var rows = st.EpiRows;
        st.EpiRows = null;
        if (rows is null) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sk.Epi ??= Open("epi", seed);
        if (!sk.EpiHeader) { sk.Epi.WriteLine(EpiHeaderText); sk.EpiHeader = true; }
        string qs = I(q), year = I(w.Year);
        foreach (var row in rows)
        {
            // 行は nation から始まる＝quarter・year を前に足す（列の順は見出しのとおり）
            sk.Epi.WriteLine(qs + "	" + year + "	" + row);
        }
    }
}
