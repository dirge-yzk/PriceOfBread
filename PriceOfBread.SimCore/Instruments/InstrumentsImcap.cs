namespace PriceOfBread.SimCore;

// (1592) c181im 計器 imcap_s（国×四半期）。(1902) c265pr で、同じ盤面の旧と新を〈州の値段の往復の直し（推奨 2）〉の前と後へ写し替えた：
// 供給の旧＝max(P＋I, min(備蓄の項, D＋X))（5fd584e87 の規則）・供給の新＝max(P, min(備蓄の項, D＋X))（届いた輸入を流れで読まない）（備蓄の項＝産出＋備蓄＋出た輸出）を計器が自分で数える
// （事前登録 measurements/m1902_20261215_prereg_pr.txt の文から書いた＝エンジンの supply は受け取らない・市場の欄 P・I・S・D・X を自分で読む）。
// 数えるのは財の枝の市場だけ（役務は需要の側が D＝上限も D のまま＝計器が自分で外す）・月に 1 回（欄は清算の後の値）。金の列は数えた時の値段（値の式が動かす前）で評価する。
// 世界は変えない（値を書かない・乱数を引かない・エンジンの関数を呼ばない）。積算の入れ物は州を鍵にした ConditionalWeakTable（セーブに書かない・表を選ばない時は積まない）。
public static partial class Instruments
{
    internal const string ImcapHeaderText = "quarter\tyear\tnation\tflag\trows\trowsI\trowsDiff\tsumOld\tsumNew\tsumD\tsumI\tvalOld\tvalNew";

    internal sealed class ImcapAcc { public long Rows, RowsI, RowsDiff; public double SumOld, SumNew, SumD, SumI, ValOld, ValNew; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ImcapAcc> ImcapAccs = new();
    [System.ThreadStatic] static Region? _imcapR;
    [System.ThreadStatic] static ImcapAcc? _imcapA;
    sealed class ImcapSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, ImcapSink> ImcapSinks = new();

    /// <summary>MarketFlow.StepGoods の在庫の目標の行の直後（月の清算の後・計器が On の時だけ）：1 市場を数える。</summary>
    internal static void ImcapCount(Region region, Good good)
    {
        if (!Tg.Imcap) return;
        if (good.Tier == GoodTier.Service) return;
        var mk = region.Markets[good.Id];
        double p = mk.LastProduced, imp = mk.LastImport, s = mk.Stock, d = mk.LastDemand, x = mk.LastExport;
        double side = p + s;
        side += x;
        double oldS = System.Math.Max(p + imp, System.Math.Min(side, d + x));
        double newS = System.Math.Max(p, System.Math.Min(side, d + x));
        if (!ReferenceEquals(_imcapR, region) || _imcapA is null) { _imcapA = ImcapAccs.GetValue(region, _ => new ImcapAcc()); _imcapR = region; }
        var a = _imcapA;
        a.Rows++;
        if (imp > 0) a.RowsI++;
        if (newS != oldS) a.RowsDiff++;
        a.SumOld += oldS; a.SumNew += newS; a.SumD += d; a.SumI += imp;
        a.ValOld += oldS * mk.Price; a.ValNew += newS * mk.Price;
    }

    /// <summary>試験から：州の今の積算（無ければ null）。</summary>
    internal static ImcapAcc? ImcapPeek(Region r) => ImcapAccs.TryGetValue(r, out var a) ? a : null;

    /// <summary>四半期の末（<see cref="Quarter"/>）：国ごとに州の積算を足して 1 行・積算を戻す。</summary>
    static void ImcapTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Imcap) return;
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        ImcapSink? sk = null;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var t = new ImcapAcc();
            foreach (var r in w.Regions)
            {
                if (!ImcapAccs.TryGetValue(r, out var a)) continue;
                t.Rows += a.Rows; t.RowsI += a.RowsI; t.RowsDiff += a.RowsDiff;
                t.SumOld += a.SumOld; t.SumNew += a.SumNew; t.SumD += a.SumD; t.SumI += a.SumI; t.ValOld += a.ValOld; t.ValNew += a.ValNew;
                a.Rows = a.RowsI = a.RowsDiff = 0; a.SumOld = a.SumNew = a.SumD = a.SumI = a.ValOld = a.ValNew = 0;
            }
            if (t.Rows == 0) continue;
            sk ??= ImcapSinks.GetValue(sim, _ => new ImcapSink());
            sk.W ??= Open("imcap", seed);
            if (!sk.Header) { sk.W.WriteLine(ImcapHeaderText); sk.Header = true; }
            sk.W.WriteLine(string.Join('\t', q.ToString(ci), w.Year.ToString(ci), NameOf(w), F(1.0),
                t.Rows.ToString(ci), t.RowsI.ToString(ci), t.RowsDiff.ToString(ci), F(t.SumOld), F(t.SumNew), F(t.SumD), F(t.SumI), F(t.ValOld), F(t.ValNew)));
        }
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void ImcapClose(MultiNationSim sim)
    {
        if (!Tg.Imcap) return;
        if (ImcapSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
