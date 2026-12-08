namespace PriceOfBread.SimCore;

// (1714) c211f2 食の 2 段の段 1 の計器 f2_s（国×四半期の 1 行）。事前登録 measurements/m1714_20261208_prereg_f2.txt。
//   力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（累計は計器の ConditionalWeakTable）。Instruments.On の時だけ呼ばれる。助走の月は数えない。
//   旧と新を同じ盤面で両方数える：λ の分布と市場の必要は、主食の塊の頭で計器が自分の式（値は m.Price・籠は BaseNeed×人数×(1−自給率×収穫×天候)・
//   在庫は Stock＋前の月の産出）で解く＝エンジンの関数（StapleTwoTierHead・BuyerWedge）を呼ばない＝旗 0 でも同じ値が出る（旗 0 の〈もし 2 段なら〉の λ）。
//   popBoughtQty は主食 5 財の PopBought（階級の買った量の純記帳）の和を計器が自分で読む。got2 は 2 回目に移した直後の量（エンジンの作業欄）＝旗 0 は 0。
public static partial class Instruments
{
    internal const string F2HeaderText = "year\tq\tnation\tallPopK\tmarketNeedQty\tlam0PopK\tlamMidPopK\tlam1PopK\tbelowMinPopK\tpopBoughtQty\tgot1Qty\tgot2Qty"
        + "\tgot2Good0Qty\tgot2Good1Qty\tgot2Good2Qty\tgot2Good3Qty\tgot2Good4Qty";

    static readonly int[] F2Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];

    internal sealed class F2Acc { public double AllPopK, MarketNeed, Lam0, LamMid, Lam1, BelowMin, PopBought, Got2; public readonly double[] Got2Good = new double[5]; }
    sealed class F2Sink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, F2Acc> F2Accs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, F2Sink> F2Sinks = new();

    /// <summary>試験用：貯めた値の写し（無ければ null）。</summary>
    internal static F2Acc? F2Of(World w) => F2Accs.TryGetValue(w, out var a) ? a : null;

    /// <summary>主食の塊の頭（EconomyStep.Run・主食を 1 つも買う前）：計器が自分の式で POP ごとの λ を解き、分布を人口で貯める。</summary>
    internal static void F2Head(World w, Region r)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var a = F2Accs.GetValue(w, _ => new F2Acc());
        double pMin = double.PositiveInfinity;
        foreach (var g in r.Goods)
        {
            if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
            var m = r.Markets[g.Id];
            if (m.Stock + m.LastProduced > 0 && m.Price < pMin) pMin = m.Price;
        }
        double harvest = r.HarvestFactor * r.WeatherBandFactor;
        foreach (var p in r.Pops)
        {
            double need = 0, pref = 0;
            foreach (var g in r.Goods)
            {
                if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
                double mn = g.BaseNeed * p.Size * System.Math.Max(0.0, 1.0 - p.SubsistenceShare * harvest);
                need += mn; pref += mn * r.Markets[g.Id].Price;
            }
            double b = p.RemainingBudget, cMin = need * pMin;
            double lam = !(need > 0) || double.IsPositiveInfinity(pMin) || !(pref > cMin) ? 1.0 : System.Math.Clamp((b - cMin) / (pref - cMin), 0.0, 1.0);
            a.AllPopK += p.Size; a.MarketNeed += need;
            if (lam <= 0) a.Lam0 += p.Size; else if (lam >= 1) a.Lam1 += p.Size; else a.LamMid += p.Size;
            if (need > 0 && b < cMin) a.BelowMin += p.Size;
        }
    }

    /// <summary>消費の財のループの後：主食 5 財の階級の買った量の和（計器が自分で読む）と 2 回目に移した量（旗 0 は null＝0）を貯める。</summary>
    internal static void F2Tail(World w, Region r, double[]? sold2)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var a = F2Accs.GetValue(w, _ => new F2Acc());
        for (int k = 0; k < F2Staples.Length; k++)
        {
            int g = F2Staples[k];
            if (g >= r.Markets.Length) continue;
            if (r.Markets[g].PopBought is { } pb) foreach (var v in pb) a.PopBought += v;
            if (sold2 is not null && g < sold2.Length) { a.Got2 += sold2[g]; a.Got2Good[k] += sold2[g]; }
        }
    }

    static void F2Table(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.F2 || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = F2Sinks.GetValue(sim, _ => new F2Sink());
        if (sk.W is null) { sk.W = Open("f2", seed); sk.W.WriteLine(F2HeaderText); }
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int yearLabel = sim.Nations[0].World.Year;
        var sb = new System.Text.StringBuilder();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var a = F2Accs.GetValue(w, _ => new F2Acc());
            sb.Clear();
            sb.Append(I(yearLabel)).Append('\t').Append(I(q)).Append('\t').Append(NameOf(w))
              .Append('\t').Append(FR(a.AllPopK)).Append('\t').Append(FR(a.MarketNeed)).Append('\t').Append(FR(a.Lam0)).Append('\t').Append(FR(a.LamMid)).Append('\t').Append(FR(a.Lam1))
              .Append('\t').Append(FR(a.BelowMin)).Append('\t').Append(FR(a.PopBought)).Append('\t').Append(FR(a.PopBought - a.Got2)).Append('\t').Append(FR(a.Got2));
            for (int k = 0; k < 5; k++) sb.Append('\t').Append(FR(a.Got2Good[k]));
            sk.W.WriteLine(sb.ToString());
            a.AllPopK = a.MarketNeed = a.Lam0 = a.LamMid = a.Lam1 = a.BelowMin = a.PopBought = a.Got2 = 0; System.Array.Clear(a.Got2Good);
        }
    }

    static void F2Close(MultiNationSim sim) { if (F2Sinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
