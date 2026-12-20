using System.Runtime.CompilerServices;

namespace PriceOfBread.SimCore;

// (2139) c323uh 組合の頭数の計器（sbu_s の末尾の列 5 つ）。力学の値を 1 つも書かない・乱数を引かない・シミュの状態を足さない（蓄えは ConditionalWeakTable＝セーブに載らない）。
// 読む作り手は計器が自分で選ぶ（置き済みの州・労働を買う・産地でない・役務でない・倒産でない＝エンジンの関数を呼ばない）。
// UhPre は月の締めの環の前（窓の頭数がまだ残る時）、UhPost は組合の Prepare の直前に呼ぶ。
public static partial class Instruments
{
    private sealed class UhAcc { public long N; public double Win, Act, AbsDiff, ScaleNow; }
    static readonly ConditionalWeakTable<World, UhAcc> UhAccs = new();
    static readonly ConditionalWeakTable<Region, double[][]> UhWin = new();

    static bool UhPick(Region r, Producer p)
        => r.SlotsPlaced && p.BuysLabor && !p.IsRgo && !p.Bankrupt && p.GoodId >= 0 && p.GoodId < Catalog.Goods.Length && Catalog.Goods[p.GoodId].Tier != GoodTier.Service;

    /// <summary>窓の頭数（締めの環の前の HeadsLastMonth）を作り手ごとに控える。</summary>
    internal static void UhPre(World w, Region r)
    {
        if (!Tg.Sb) return;
        var box = UhWin.GetValue(r, _ => new double[1][]);
        int n = r.Producers.Count;
        if (box[0] is null || box[0].Length < n) box[0] = new double[n];
        var a = box[0];
        for (int i = 0; i < n; i++) a[i] = r.Producers[i].HeadsLastMonth;
    }

    /// <summary>組合の Prepare の直前の頭数を、控えた窓の頭数と並べて積む。ScaleNow＝今の席×min(1, 作った量÷能力)（計器の式・その月に足した席まで数える形）。</summary>
    internal static void UhPost(World w, Region r)
    {
        if (!Tg.Sb) return;
        if (!UhWin.TryGetValue(r, out var box) || box[0] is null) return;
        var win = box[0];
        var acc = UhAccs.GetValue(w, _ => new UhAcc());
        int n = System.Math.Min(r.Producers.Count, win.Length);
        for (int i = 0; i < n; i++)
        {
            var p = r.Producers[i];
            if (!UhPick(r, p)) continue;
            double h0 = win[i], h1 = p.HeadsLastMonth;
            if (!(h0 > 0) && !(h1 > 0)) continue;
            double made = p.Output * p.LastInputFill;
            double u = p.Capacity > 0 ? made / p.Capacity : 0.0;
            double sn = p.Scale * (u < 1.0 ? u : 1.0);
            acc.N++; acc.Win += h0; acc.Act += h1; acc.AbsDiff += System.Math.Abs(h1 - h0); acc.ScaleNow += sn > 0 ? sn : 0.0;
        }
    }

    /// <summary>積みを読むだけ（試験 UnionHeadsActualTests.G3 が、組合の Prepare の直前の頭数の和を手の算術と比べる）。</summary>
    internal static (long N, double Win, double Act) UhOf(World w)
    {
        var acc = UhAccs.GetValue(w, _ => new UhAcc());
        return (acc.N, acc.Win, acc.Act);
    }

    /// <summary>sbu_s の末尾の列 5 つ（四半期の和）を返して積みを 0 へ戻す。</summary>
    static string UhCells(World w)
    {
        var acc = UhAccs.GetValue(w, _ => new UhAcc());
        string s = string.Join("\t", acc.N.ToString(System.Globalization.CultureInfo.InvariantCulture), R(acc.Win), R(acc.Act), R(acc.AbsDiff), R(acc.ScaleNow));
        acc.N = 0; acc.Win = acc.Act = acc.AbsDiff = acc.ScaleNow = 0;
        return s;
    }
}
