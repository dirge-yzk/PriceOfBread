namespace PriceOfBread.SimCore;

// (1592) c181im 計器 imcap_s（国×四半期）：値の式（MarketFlow.StepDay）の供給の上限を需要 D から D＋X（X＝LastExport）へ移すと、同じ盤面でどの行の供給が変わるか。
// 旧＝max(P＋I, min(備蓄の項, D))・新＝max(P＋I, min(備蓄の項, D＋X))（備蓄の項＝旗 PriceSupplyImportOnce・PriceDemandExportOnce の今の形）を計器が自分で数える
// （事前登録 measurements/m1592_20261204_prereg_im.txt の文から書いた＝エンジンの supply・capD は受け取らない・市場の欄 P・I・S・D・X を自分で読む）。
// 数えるのは財の枝の市場だけ（役務は需要の側が D＝上限も D のまま＝計器が自分で外す）・月の初めの 1 回（欄は月末の決算の値）。金の列は数えた時の値段（値の式が動かす前）で評価する。
// 世界は変えない（値を書かない・乱数を引かない・エンジンの関数を呼ばない）。積算の入れ物は州を鍵にした ConditionalWeakTable（セーブに書かない・表を選ばない時は積まない）。
public static partial class Instruments
{
    internal const string ImcapHeaderText = "quarter\tyear\tnation\tflag\trows\trowsX\trowsDiff\tsumOld\tsumNew\tsumD\tsumX\tvalOld\tvalNew";

    internal sealed class ImcapAcc { public long Rows, RowsX, RowsDiff; public double SumOld, SumNew, SumD, SumX, ValOld, ValNew; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ImcapAcc> ImcapAccs = new();
    [System.ThreadStatic] static Region? _imcapR;
    [System.ThreadStatic] static ImcapAcc? _imcapA;
    sealed class ImcapSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, ImcapSink> ImcapSinks = new();

    /// <summary>MarketFlow.StepDay の供給の行の直後（月の初めの回・計器が On の時だけ）：1 市場を数える。</summary>
    internal static void ImcapCount(Region region, Good good, Coefficients coef)
    {
        if (!Tg.Imcap) return;
        if (good.Tier == GoodTier.Service) return;
        var mk = region.Markets[good.Id];
        double p = mk.LastProduced, imp = mk.LastImport, s = mk.Stock, d = mk.LastDemand, x = mk.LastExport;
        double fin = p + imp;
        double side = (coef.PriceSupplyImportOnce > 0 ? p : fin) + s;
        if (coef.PriceDemandExportOnce > 0) side += x;
        double oldS = System.Math.Max(fin, System.Math.Min(side, d));
        double newS = System.Math.Max(fin, System.Math.Min(side, d + x));
        if (!ReferenceEquals(_imcapR, region) || _imcapA is null) { _imcapA = ImcapAccs.GetValue(region, _ => new ImcapAcc()); _imcapR = region; }
        var a = _imcapA;
        a.Rows++;
        if (x > 0) a.RowsX++;
        if (newS != oldS) a.RowsDiff++;
        a.SumOld += oldS; a.SumNew += newS; a.SumD += d; a.SumX += x;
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
                t.Rows += a.Rows; t.RowsX += a.RowsX; t.RowsDiff += a.RowsDiff;
                t.SumOld += a.SumOld; t.SumNew += a.SumNew; t.SumD += a.SumD; t.SumX += a.SumX; t.ValOld += a.ValOld; t.ValNew += a.ValNew;
                a.Rows = a.RowsX = a.RowsDiff = 0; a.SumOld = a.SumNew = a.SumD = a.SumX = a.ValOld = a.ValNew = 0;
            }
            if (t.Rows == 0) continue;
            sk ??= ImcapSinks.GetValue(sim, _ => new ImcapSink());
            sk.W ??= Open("imcap", seed);
            if (!sk.Header) { sk.W.WriteLine(ImcapHeaderText); sk.Header = true; }
            sk.W.WriteLine(string.Join('\t', q.ToString(ci), w.Year.ToString(ci), NameOf(w), F(w.Coef.PriceSupplyCapWithExport),
                t.Rows.ToString(ci), t.RowsX.ToString(ci), t.RowsDiff.ToString(ci), F(t.SumOld), F(t.SumNew), F(t.SumD), F(t.SumX), F(t.ValOld), F(t.ValNew)));
        }
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void ImcapClose(MultiNationSim sim)
    {
        if (!Tg.Imcap) return;
        if (ImcapSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
