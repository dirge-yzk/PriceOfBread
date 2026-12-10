namespace PriceOfBread.SimCore;

// (1714) c211f2 食の 2 段の段 1 の計器 f2_s（国×四半期の 1 行）。事前登録 measurements/m1714_20261208_prereg_f2.txt。
//   力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（累計は計器の ConditionalWeakTable）。Instruments.On の時だけ呼ばれる。助走の月は数えない。
//   旧と新を同じ盤面で両方数える：λ の分布と市場の必要は、主食の塊の頭で計器が自分の式（値は m.Price・籠は BaseNeed×人数×(1−自給率×収穫×天候)・
//   在庫は Stock＋前の月の産出）で解く＝エンジンの関数（StapleTwoTierHead・BuyerWedge）を呼ばない＝旗 0 でも同じ値が出る（旗 0 の〈もし 2 段なら〉の λ）。
//   popBoughtQty は主食 5 財の PopBought（階級の買った量の純記帳）の和を計器が自分で読む。got2 は 2 回目に移した直後の量（エンジンの作業欄）＝旗 0 は 0。
public static partial class Instruments
{
    internal const string F2HeaderText = "year\tq\tnation\tallPopK\tmarketNeedQty\tlam0PopK\tlamMidPopK\tlam1PopK\tbelowMinPopK\tpopBoughtQty\tgot1Qty\tgot2Qty"
        + "\tgot2Good0Qty\tgot2Good1Qty\tgot2Good2Qty\tgot2Good3Qty\tgot2Good4Qty"
        + "\tunmetFoodQty\tunmetAboveMinQty\tregionMonthN\tcheapSwitchN\tabsDlnPxBreadRice\tabsDlnPxVegPotMaize"   // (1714) 追記 3：反証の中 1・中 2 の記録の列
        + "\tcMinOldSum\tcMinStockSum\tunmetAboveMinStockQty\trest2Good0Qty\trest2Good1Qty\trest2Good2Qty\trest2Good3Qty\trest2Good4Qty"   // (1718) c213fb：安い食の費用の旧（M×最安の値）と在庫で詰めた形の和・後者で予算≧の POP の不足・2 回目の初めの残りの在庫（締めの在庫＋2 回目に売れた量）
        + "\tcapDemGood0Qty\tcapDemGood1Qty\tcapDemGood2Qty\tcapDemGood3Qty\tcapDemGood4Qty\tregLeftUnmetN\tregLeftQty\tregUnmetQty"   // (1734) c218so：首都州の主食 5 財の LastDemand（四半期の最後の月の値＝tp20 F1 の〈需要〉の列）・同じ州×月に予算≧在庫で詰めた費用の POP の締めの後の不足と籠の主食の締めの在庫が両方正の州×月の数・その在庫の和・その不足の和
        + "\tbpLeftBuyN\tbpLeftBuyUnmetQty\tbpLeftBuyLeftQty";   // (1769) c228fq (b′)：同じ州×月に、締めの後に残った籠の主食の在庫と、残りの予算でその最も値の安い在庫から不足を買い切れる POP の不足が両方正（売れ残りと買える不足の同居）の州×月の数・その不足・その売れ残り

    static readonly int[] F2Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];

    internal sealed class F2Acc
    {
        public double AllPopK, MarketNeed, Lam0, LamMid, Lam1, BelowMin, PopBought, Got2, Unmet, UnmetAboveMin, RegionMonths, CheapSwitches, DlnPref2, DlnCheap3;
        public double CMinOld, CMinStock, UnmetAboveMinStock;   // (1718)
        public readonly double[] Got2Good = new double[F2Staples.Length];
        public readonly double[] Rest2Good = new double[F2Staples.Length];   // (1718)
        public readonly double[] CapDem = new double[F2Staples.Length];   // (1734)
        public double RegLeftUnmetN, RegLeftQty, RegUnmetQty;   // (1734)
        public double BpN, BpUnmet, BpLeft;   // (1769)
        public readonly double[] Dem1Good = new double[F2Staples.Length];   // (1734) 1 回目の中核の需要（エンジンの作業欄 F2CoreDem1 の写し・旗 0 は 0）＝表に書かない・試験が読む（2 回目の記帳の規則に依らない 1 回目の需要の口）
        public readonly System.Collections.Generic.List<bool> AboveMinStock = new();   // (1718)
        public Region? HeadRegion;
        public readonly System.Collections.Generic.List<bool> AboveMin = new();
    }
    /// <summary>州ごとの前の月の主食 5 財の値と最安の財（計器だけの写し・セーブに載らない）。</summary>
    sealed class F2Prev { public bool Has; public int Cheapest = -1; public readonly double[] Px = new double[F2Staples.Length]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, F2Prev> F2Prevs = new();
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
        // (1714) 追記 3（反証の中 2・記録）：州×月の主食の値の対数の差の絶対値（パン・米と、野菜・ジャガイモ・トウモロコシ）と、在庫か産出のある最安の財（m.Price）の入れ替わり。
        var pv = F2Prevs.GetValue(r, _ => new F2Prev());
        int cheap = -1; double cheapPx = double.PositiveInfinity;
        for (int k = 0; k < F2Staples.Length; k++)
        {
            int g = F2Staples[k];
            if (g >= r.Markets.Length) continue;
            var m = r.Markets[g];
            if (m.Stock + m.LastProduced > 0 && m.Price < cheapPx) { cheapPx = m.Price; cheap = k; }
            if (pv.Has && pv.Px[k] > 0 && m.Price > 0) { double d = System.Math.Abs(DetMath.Log(m.Price / pv.Px[k])); if (k < 2) a.DlnPref2 += d; else a.DlnCheap3 += d; }
            pv.Px[k] = m.Price;
        }
        if (pv.Has) { a.RegionMonths += 1; if (cheap != pv.Cheapest) a.CheapSwitches += 1; }
        pv.Cheapest = cheap; pv.Has = true;
        a.HeadRegion = r; a.AboveMin.Clear(); a.AboveMinStock.Clear();
        double harvest = r.HarvestFactor * r.WeatherBandFactor;
        // (1718) c213fb：在庫で詰めた安い食の費用の単価（計器の式＝値は m.Price・在庫は Stock＋前の月の産出・籠は BaseNeed＞0 の主食・必要の和を値の安い順に詰めた費用÷詰めた量＝届かない分は届いた量の平均の値）。
        // 籠の財を先に 1 周で拾い（必要の量の和 baseSum）、POP は 1 周だけ回す（計器の計算量）。
        var basket = new System.Collections.Generic.List<(double Px, double Avail)>();
        double baseSum = 0;
        foreach (var g in r.Goods)
        {
            if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
            var m = r.Markets[g.Id];
            basket.Add((m.Price, m.Stock + m.LastProduced)); baseSum += g.BaseNeed;
        }
        double needSum = 0;
        foreach (var p in r.Pops) needSum += baseSum * p.Size * System.Math.Max(0.0, 1.0 - p.SubsistenceShare * harvest);
        basket.Sort((x, y) => x.Px.CompareTo(y.Px));
        double restNeed = needSum, fillCost = 0;
        foreach (var (px, av) in basket) { if (!(restNeed > 0)) break; if (!(av > 0)) continue; double q = System.Math.Min(av, restNeed); fillCost += q * px; restNeed -= q; }
        double filled = needSum - restNeed, unit = filled > 0 ? fillCost / filled : 0;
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
            a.AboveMin.Add(need > 0 && !double.IsPositiveInfinity(pMin) && b >= cMin);
            bool open = need > 0 && !double.IsPositiveInfinity(pMin);
            if (open) { a.CMinOld += cMin; a.CMinStock += need * unit; }
            a.AboveMinStock.Add(open && b >= need * unit);
        }
    }

    /// <summary>消費の財のループの後：主食 5 財の階級の買った量の和（計器が自分で読む）と 2 回目に移した量（旗 0 は null＝0）を貯める。</summary>
    internal static void F2Tail(World w, Region r, double[]? sold2, double[]? dem1 = null)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var a = F2Accs.GetValue(w, _ => new F2Acc());
        bool capital = ReferenceEquals(r, w.Region);   // (1734)
        for (int k = 0; k < F2Staples.Length; k++)
        {
            int g = F2Staples[k];
            if (g >= r.Markets.Length) continue;
            if (capital) a.CapDem[k] = r.Markets[g].LastDemand;   // (1734) 首都州の月の値で上書き＝四半期の最後の月が残る
            if (dem1 is not null && g < dem1.Length) a.Dem1Good[k] += dem1[g];   // (1734)
            if (r.Markets[g].PopBought is { } pb) foreach (var v in pb) a.PopBought += v;
            if (sold2 is not null && g < sold2.Length) { a.Got2 += sold2[g]; a.Got2Good[k] += sold2[g]; }
            a.Rest2Good[k] += r.Markets[g].Stock + (sold2 is not null && g < sold2.Length ? sold2[g] : 0);   // (1718) 2 回目の初めの残りの在庫（旗 0 は締めの在庫）
        }
        // (1714) 追記 3（反証の中 1・記録）：締めの後に残った食の不足 FoodNeed−FoodMet（Nutrition＝1 の間は量）と、そのうち頭で予算≧安い食の費用（計器の式）だった POP の分。
        bool match = ReferenceEquals(a.HeadRegion, r) && a.AboveMin.Count == r.Pops.Count && a.AboveMinStock.Count == r.Pops.Count;
        double uReg = 0;   // (1734) この州×月の予算≧在庫で詰めた費用の POP の不足
        for (int i = 0; i < r.Pops.Count; i++)
        {
            double u = r.Pops[i].FoodNeed - r.Pops[i].FoodMet;
            if (!(u > 0)) continue;
            a.Unmet += u;
            if (match && a.AboveMin[i]) a.UnmetAboveMin += u;
            if (match && a.AboveMinStock[i]) { a.UnmetAboveMinStock += u; uReg += u; }   // (1718)・(1734)
        }
        // (1734) c218so：(b) の州×月の読み＝同じ州に予算≧在庫で詰めた費用の POP の不足と籠の主食（BaseNeed＞0）の締めの在庫が両方正（国×四半期の和では州をまたぐので読めない＝(1724) の教訓②）。
        double left = 0;
        foreach (var g in r.Goods) { if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue; double s = r.Markets[g.Id].Stock; if (s > 0) left += s; }
        if (uReg > 0 && left > 0) { a.RegLeftUnmetN += 1; a.RegLeftQty += left; a.RegUnmetQty += uReg; }
        // (1769) c228fq (b′)：計器が自分で選ぶ＝籠の主食（BaseNeed＞0）のうち締めの在庫が正で市場の値が最も安い財 g*。締めの後の不足 u（栄養の単位）を g* の量 u÷Nutrition に直し、
        // 残りの予算がその量×g* の市場の値以上の POP の不足を数える（エンジンの作業欄を読まない）。
        if (left > 0)
        {
            Good? gs = null;
            foreach (var g in r.Goods) { if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || !(g.Nutrition > 0) || g.Id >= r.Markets.Length || !(r.Markets[g.Id].Stock > 0)) continue; if (gs is null || r.Markets[g.Id].Price < r.Markets[gs.Id].Price) gs = g; }
            double ub = 0;
            if (gs is not null)
                for (int i = 0; i < r.Pops.Count; i++) { double u = r.Pops[i].FoodNeed - r.Pops[i].FoodMet; if (u > 0 && r.Pops[i].RemainingBudget >= u / gs.Nutrition * r.Markets[gs.Id].Price) ub += u; }
            if (ub > 0) { a.BpN += 1; a.BpUnmet += ub; a.BpLeft += left; }
        }
        a.HeadRegion = null;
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
            for (int k = 0; k < a.Got2Good.Length; k++) sb.Append('\t').Append(FR(a.Got2Good[k]));
            sb.Append('\t').Append(FR(a.Unmet)).Append('\t').Append(FR(a.UnmetAboveMin)).Append('\t').Append(FR(a.RegionMonths)).Append('\t').Append(FR(a.CheapSwitches))
              .Append('\t').Append(FR(a.DlnPref2)).Append('\t').Append(FR(a.DlnCheap3));
            sb.Append('\t').Append(FR(a.CMinOld)).Append('\t').Append(FR(a.CMinStock)).Append('\t').Append(FR(a.UnmetAboveMinStock));   // (1718)
            for (int k = 0; k < a.Rest2Good.Length; k++) sb.Append('\t').Append(FR(a.Rest2Good[k]));
            for (int k = 0; k < a.CapDem.Length; k++) sb.Append('\t').Append(FR(a.CapDem[k]));   // (1734)
            sb.Append('\t').Append(FR(a.RegLeftUnmetN)).Append('\t').Append(FR(a.RegLeftQty)).Append('\t').Append(FR(a.RegUnmetQty));   // (1734)
            sb.Append('\t').Append(FR(a.BpN)).Append('\t').Append(FR(a.BpUnmet)).Append('\t').Append(FR(a.BpLeft));   // (1769)
            sk.W.WriteLine(sb.ToString());
            a.AllPopK = a.MarketNeed = a.Lam0 = a.LamMid = a.Lam1 = a.BelowMin = a.PopBought = a.Got2 = 0; System.Array.Clear(a.Got2Good);
            a.Unmet = a.UnmetAboveMin = a.RegionMonths = a.CheapSwitches = a.DlnPref2 = a.DlnCheap3 = 0;
            a.CMinOld = a.CMinStock = a.UnmetAboveMinStock = 0; System.Array.Clear(a.Rest2Good);   // (1718)
            a.RegLeftUnmetN = a.RegLeftQty = a.RegUnmetQty = 0; System.Array.Clear(a.CapDem); System.Array.Clear(a.Dem1Good);   // (1734)
            a.BpN = a.BpUnmet = a.BpLeft = 0;   // (1769)
        }
    }

    static void F2Close(MultiNationSim sim) { if (F2Sinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
