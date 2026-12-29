using System.Threading;
namespace PriceOfBread.SimCore;

// 計器 overbuy_s の先読みの側（先読みの在る腕の木だけ）。列の意味は InstrumentsOverbuy.cs の頭。力学の値を書かない。
public static partial class Instruments
{
    /// <summary>次の値段を待つ行：清算の行の終わりの在庫・輸出・需要・産出と、最後の成約の払い÷物価。</summary>
    sealed class ObPend { public bool On, Proc; public double Stock, Export, Demand, Made, PayReal; public ObAcc To = null!; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Market, ObPend> ObPends = new();
    [System.ThreadStatic] static MarketFlow.Ahead? _obAhead;

    /// <summary>行の門を通った買い手の行の頭。返す値＝何も買わなくても、先の値段が一覧で一番安い売り値（買い手の通貨）を割る。</summary>
    internal static bool ObHead(World w, in MarketFlow.GoodsK k, Market m, double rp, double cheapest)
    {
        if (!ObOn || w.WarmupFrozen) return false;
        var a = ObOf(w); a.Passed++;
        var h = _obAhead ??= new MarketFlow.Ahead(); h.Begin(k, m, rp);
        if (!(h.PriceAt(m.Stock) < cheapest)) return false;
        a.HeadRows++; return true;
    }

    /// <summary>買い手の行の終わり：先読みを求めた行の件数と、先読みで量が決まった最後の成約の払い（payLast・先読みで決まらなかった行は NaN）。</summary>
    internal static void ObRowEnd(World w, Region r, Market m, double rp, bool dealt, bool byAhead, double payLast, long calls, long steps, long solves, long fills, bool headClose)
    {
        if (!ObOn || w.WarmupFrozen) return;
        var a = ObOf(w); a.Fills += fills; if (headClose) a.HeadFills += fills;
        if (solves > 0) { int i = m.Price > 10 * rp ? 1 : 0; a.Rows[i]++; a.Calls[i] += calls; a.Steps[i] += steps; a.Solves[i] += solves; }
        if (!dealt && byAhead) a.NoBuy++;
        if (double.IsNaN(payLast)) return;
        var p = ObPends.GetValue(m, _ => new ObPend()); p.On = true; p.Proc = false; p.Stock = m.Stock; p.Export = m.LastExport; p.Demand = m.LastDemand; p.Made = m.LastProduced; p.PayReal = payLast / r.PriceLevel; p.To = a; a.Open++;
    }

    /// <summary>船・線路などの買いが市場に入った（値段を待つ行だけに印を付ける）。</summary>
    internal static void ObProcure(Market m) { if (ObOn && ObPends.TryGetValue(m, out var p) && p.On) p.Proc = true; }

    /// <summary>先読みで量が 0 になり閉じた行：残っていた売り手のうち、払いが 3% 以上安く、売り手の側の量も在る者が居たか・必要の側まで足りない量×基準の値段。</summary>
    internal static void ObRowClose(World w, bool cheaperLeft, double lackRef) { if (!ObOn || w.WarmupFrozen) return; var a = ObOf(w); a.CloseRows++; if (cheaperLeft) { a.CloseLeft++; a.CloseRef += lackRef; } }
    internal static bool ObCloseOn(World w) => ObOn && !w.WarmupFrozen;

    /// <summary>国内の値段の歩みが 1 つの市場の値段を書いた直後（歩みは在庫と輸出を動かさない）。国ごとの糸から呼ばれる＝州の持ち主が替わっていても数が欠けないように、足しは割り込みの無い 1 命令。</summary>
    internal static void ObPrice(Region r, Market m)
    {
        if (!ObPends.TryGetValue(m, out var p) || !p.On) return;
        p.On = false; var a = p.To; Interlocked.Increment(ref a.HitRows); if (p.Proc) Interlocked.Increment(ref a.Proc);
        if (m.Stock != p.Stock || m.LastExport != p.Export) { Interlocked.Increment(ref a.Moved); if (p.Proc) Interlocked.Increment(ref a.ProcMoved); return; }
        if (m.LastDemand != p.Demand || m.LastProduced != p.Made) Interlocked.Increment(ref a.Demand);
        double l = System.Math.Log(m.Price / r.PriceLevel / p.PayReal);
        Interlocked.Increment(ref a.Hist[ObBin + (int)System.Math.Clamp(System.Math.Floor(l * 100), -ObBin, ObBin)]);
    }
}
