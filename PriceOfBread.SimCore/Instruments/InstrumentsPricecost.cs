using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// (1483) c161pc0 値段と費用の手術の段 S0 の計器 5 表：pcost_s・pstaple_s・ppower_s・pband_s・pclear_s（事前登録 measurements/m1483_20261201_prereg_pc0.txt）。
// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄も旗も係数も足さない（置き場は計器の ConditionalWeakTable）。
// 単位費用・支点・州の着値・腹・働きの重みは計器が盤面から独りで作る（エンジンの式の関数を呼ばない）。借りるエンジンの値は、清算の最良の着値（受け口）・頭数の控え HeadsLastMonth・
// PowerShare・今の国×財の着値（Discovery の InstantRealPrices→WorldPrices→Landed＝世界を書かない 3 本）と、盤面の読み口（Discovery.Gate・LaborSupply.FemaleParticipation・Climate.CityCoord）。
// 年の印は nationgood_s と同じ＝年末の四半期の計器の呼びの時点の World.Year（暦は StepQuarter の中で先に進むので、印 Y の行は Y−1 年の 12 か月の和と Y 年の頭の盤面）。
public static partial class Instruments
{
    internal const string PcostHeaderText = "year\tnation\tgood\tregionsWithProducer\tregionsNoProducer\tregionsNoLanded\tdemandQty\texportQty\tcapFillSum\tunitCostCapW\tunitCostCapWGold\tselfPartCapW\tlaborPartCapW\tinputPartCapW\tpriceDemW\trefTimesPlDemW\tlnPriceOverCostP10\tlnPriceOverCostP50\tlnPriceOverCostP90\tuP50\tuP90\tstockOverTargetP50\trestStockOverTargetP50\tpivotShiftedDemW\tsrcProdQty\tsrcPriceProdWGold\tlandedRegionP50\tlnPriceOverLandedRegionP10\tlnPriceOverLandedRegionP90\tlandedNationReal\tbestDelP50\tlnPriceOverBestDelP10\tlnPriceOverBestDelP90\tbestDelRows\tbestDelNoneRows\tbestDelNarrowRows	capFillHumanSum	uP50Head	uP90Head	capSeatSum	uSeatP50	uSeatP90	fillSideP50	valueAddedCostCapW	lnPriceCostGapP50	seatSum	seatNetYear	smoothedMarginP50	zeroFillSeatStates	zeroFillSeatDemandSum";   // (1771) 右端の 3 列＝人力の作り手だけの能力×投入充足の和と、それで数えた uP50・uP90（労働力の行だけ・他の財は nan）。能力は全てのレシピの和（人力 1＋畜力＋水車＋蒸気）で同じ頭数を何度も数えるので、頭数 1 回の読みは人力の作り手だけ
    internal const string PstapleHeaderText = "year\tnation\tregion\tisPort\tpopK\tbreadPrice\tbreadStockOverTarget\tricePrice\triceStockOverTarget\tvegetablePrice\tvegetableStockOverTarget\tpotatoPrice\tpotatoStockOverTarget\tmaizePrice\tmaizeStockOverTarget\tc0CheapestPerBelly\tc0CheapestGood\tc0R\tc0BellyNeedSum\tc0MarketNeedM\tc1CheapestPerBelly\tc1CheapestGood\tc1R\tc1BellyNeedSum\tc1MarketNeedM\tc3CheapestPerBelly\tc3CheapestGood\tc3R\tc3BellyNeedSum\tc3MarketNeedM\twheatPrice\twheatUnitCost\tflourPrice\tflourUnitCost";
    internal const string PbandHeaderText = "year\tnation\tgood\tregionMonths\tbandHitMonths\tsignFlipMonths\tlnPriceOverRefPlP10\tlnPriceOverRefPlP50\tlnPriceOverRefPlP90\tshortageQtyYear\tdemandQtyYear\tpricedMonths\tlnPriceOverRefPlP10Priced\tlnPriceOverRefPlP50Priced\tlnPriceOverRefPlP90Priced\tlnPriceOverRefPlDemW\tbankruptFrozenMonths\tbankruptMovingMonths\tbankruptDeadFrozenMonths\tbankruptDeadMovingMonths\thi1e3HomeMonths\thi1e3ColonyMonths\tlo1e3HomeMonths\tlo1e3ColonyMonths\tservantBoughtDomesticQtyYear\tdomesticServiceOutQtyYear";   // (1942) 右端の 6 列＝役務の財の値段比（価格÷(参照×州の物価)）が 1e3 以上・1e-3 以下の州×月の数（本国と植民地を分ける）と、使用人の層が買った家事奉仕・家事奉仕の産出の年の和。(1811) 右端の 2 列＝.cost の倒産と同じ集団の作り手×月を値の凍った月・動く月に分けた数。(1807) 右端の 7 列＝値の作られた州×月（需要か産出が 1e-9 以上＝MarketFlow の continue の否定）だけで数えた月数・分位・需要の重みの平均と、倒産の作り手×月を値の凍った月・動く月に分けた 2 列
    internal const string PclearHeaderText = "year\tnation\tgood\trows\tcapOutRows\tbudgetBoundRows\tshortageQtyInCapOutRows";
    /// <summary>労働の財のレシピ 5 本（RecipeName・人力は空）と列の頭。</summary>
    internal static readonly string[] PcRecipeNames = ["", "畜力", "蒸気機関", "電動", "水車"];
    static readonly string[] PcRecipeCols = ["human", "animal", "steam", "elec", "water"];
    /// <summary>需要の内訳を読む財（動力と効率化材の買い先）。</summary>
    internal static readonly int[] PcPowerGoods = [Catalog.ElectricityId, Catalog.CoalId, Catalog.FertilizerId, Catalog.FodderId, Catalog.SailingShipId, Catalog.IronId, Catalog.GunpowderId, Catalog.HorseId];
    static readonly string[] PcPowerGoodCols = ["electricity", "coal", "fertilizer", "fodder", "sailingShip", "iron", "gunpowder", "horse"];
    internal static readonly string PpowerHeaderText = PcPowerHeader();
    static string PcPowerHeader()
    {
        var h = new List<string> { "year", "nation" };
        foreach (var r in PcRecipeCols) { h.Add(r + "OutQty"); h.Add(r + "CapQty"); h.Add(r + "CapHeads"); h.Add(r + "UsedHeads"); h.Add(r + "ScaleSum"); }
        h.AddRange(["laborWeightSum", "headsSum", "capHeadsOverHeads", "usedHeadsOverHeads", "shadowShareSteam", "shadowShareElec", "shadowUsedSteam", "shadowUsedElec", "m1ShadowHeadsW", "powerShareHeadsW", "workNowSum", "workCase1Sum", "workCase2Sum"]);
        foreach (var g in PcPowerGoodCols) { h.Add(g + "DemandQty"); h.Add(g + "RecipeInputQty"); h.Add(g + "LaborRecipeInputQty"); h.Add(g + "BoostEstQty"); h.Add(g + "ResidualQty"); }
        return string.Join('\t', h);
    }

    /// <summary>書く年の間隔（年の数字がこの数の倍数と 1913）。既定 10＝nationgood_s と同じ。番人だけが 1 にする。ppower_s は毎年。</summary>
    internal static int PcEveryYears = 10;
    internal static bool PcYear(int year) => year % PcEveryYears == 0 || year == 1913;

    const int PcMonthsMax = 12;
    /// <summary>州ごとの月の溜め（前の月の値と変化の符号は年をまたいで残す）。</summary>
    sealed class PcMonthAcc
    {
        public double[] Prev = [], Short = [], Dem = [];
        public sbyte[] Sign = [];
        public int[] Hit = [], Flip = [];
        public float[] Ln = [];
        // (1807) 値の作られた月だけの溜め（判定は前の月の呼びで控えた需要・産出＝その月の MarketFlow が読んだ値）
        public double[] PrevDem = [], PrevProd = [], WSum = [], LnWSum = [];
        public int[] Priced = [], BkFrozen = [], BkMoving = [], BkDeadFrozen = [], BkDeadMoving = [], BkScratch = [], BkDeadScratch = [];   // (1811) 後ろの 2 つは PcMonth の州ごとの使い回し
        public float[] LnPriced = [];
        public int[] Hi3 = [], Lo3 = [];   // (1942) 値段比が 1e3 以上・1e-3 以下の月の数（役務の財だけ）
        public double ServBought, ServOut;   // (1942) 使用人の層が買った家事奉仕・家事奉仕の産出の年の和
        public int Months;
        public void Size(int gc)
        {
            if (Prev.Length == gc) return;
            Prev = new double[gc]; System.Array.Fill(Prev, double.NaN); Short = new double[gc]; Dem = new double[gc]; Sign = new sbyte[gc]; Hit = new int[gc]; Flip = new int[gc]; Ln = new float[gc * PcMonthsMax]; Months = 0;
            PrevDem = new double[gc]; System.Array.Fill(PrevDem, double.NaN); PrevProd = new double[gc]; WSum = new double[gc]; LnWSum = new double[gc]; Priced = new int[gc]; BkFrozen = new int[gc]; BkMoving = new int[gc]; BkDeadFrozen = new int[gc]; BkDeadMoving = new int[gc]; BkScratch = new int[gc]; BkDeadScratch = new int[gc]; LnPriced = new float[gc * PcMonthsMax]; Hi3 = new int[gc]; Lo3 = new int[gc];
        }
        public void ResetYear() { System.Array.Clear(Short); System.Array.Clear(Dem); System.Array.Clear(Hit); System.Array.Clear(Flip); Months = 0; System.Array.Clear(WSum); System.Array.Clear(LnWSum); System.Array.Clear(Priced); System.Array.Clear(BkFrozen); System.Array.Clear(BkMoving); System.Array.Clear(BkDeadFrozen); System.Array.Clear(BkDeadMoving); System.Array.Clear(Hi3); System.Array.Clear(Lo3); ServBought = 0; ServOut = 0; }
    }
    const int PlRows = 0, PlCapOut = 1, PlBudget = 2, PlShortCapOut = 3, PlBest = 4, PlNone = 5, PlNarrow = 6, PlLen = 7;
    /// <summary>国ごとの清算の溜め（財×数え）と、値のある行の（最良の着値・ln(買い手の値÷最良の着値)）の並び。</summary>
    sealed class PcClearAcc { public double[,] Q = new double[Catalog.Goods.Length, PlLen]; public List<float>?[] Vals = new List<float>?[Catalog.Goods.Length]; }
    sealed class PrcSink { public System.IO.StreamWriter? Cost, Staple, Power, Band, Clear; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, PcMonthAcc> PcMonthAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, PcClearAcc> PcClearAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, PrcSink> PrcSinks = new();
    [System.ThreadStatic] static int _pcEntries;   // 受け口に入った回数（On が切れている時に 0 のままであることを試験が見る）
    internal static int PcEntries => _pcEntries;
    internal static void PcReset() { _pcEntries = 0; }
    // 型の外への取り出しはこの 1 か所だけ（ValueCountRatchetTests の "Instruments" の数）。
    static double PcChildRate(Pop p) => p.ChildLaborRate.Value;
    static string PcI(double v) => ((long)v).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>試験の読み口：州×財の月の溜め（無ければ null）。</summary>
    internal static (int Months, int Hit, int Flip, double Short, double Dem)? PcMonthPeek(Region r, int g)
        => PcMonthAccs.TryGetValue(r, out var a) && g < a.Prev.Length ? (a.Months, a.Hit[g], a.Flip[g], a.Short[g], a.Dem[g]) : null;
    /// <summary>試験の読み口：国×財の清算の数え（rows・capOut・budget・shortCapOut・best・none・narrow）と値の並び。</summary>
    internal static (double[] Q, float[] Vals)? PcClearPeek(World w, int g)
    {
        if (!PcClearAccs.TryGetValue(w, out var a)) return null;
        var q = new double[PlLen]; for (int k = 0; k < PlLen; k++) q[k] = a.Q[g, k];
        return (q, a.Vals[g]?.ToArray() ?? []);
    }

    // ───────── 受け口 ─────────

    /// <summary>月の受け口（MonthClose の頭・逐次）：帯の位置・値の変化の符号・品切れ・需要を、計器が盤面から読んで州ごとに溜める。助走の月は数えない。</summary>
    internal static void PcMonth(World w)
    {
        _pcEntries++;
        if (!Tg.Pc) return;
        if (w.WarmupFrozen) return;
        var c = w.Coef;
        double lnCeil = DetMath.Log(c.PriceCeilFactor), lnFloor = -DetMath.Log(c.PriceFloorFactor);
        foreach (var r in w.Regions)
        {
            var a = PcMonthAccs.GetValue(r, _ => new PcMonthAcc());
            int gc = r.Markets.Length; a.Size(gc);
            int mi = a.Months < PcMonthsMax ? a.Months : PcMonthsMax - 1;
            var bk = a.BkScratch; var bd = a.BkDeadScratch; System.Array.Clear(bk); System.Array.Clear(bd);   // (1807) この州のこの月の倒産の作り手の数（財ごと）・(1811) 使い回し
            foreach (var pr in r.Producers)
            {
                if (!pr.Bankrupt || (uint)pr.GoodId >= (uint)gc) continue;
                bk[pr.GoodId]++;
                // (1811) .cost の倒産（EconomyStep.cs:976〜:989 の deadB）と同じ集団：能力 0・産出 0・建設済み・担い手の人数が 0.0 でない（眠りの印は計器から読めない＝含む）
                if (pr.Capacity != 0.0 || pr.Output != 0.0 || !(pr.ConstructionLeft <= 0.0)) continue;
                if (pr.LaborPopIndex >= 0 && pr.LaborPopIndex < r.Pops.Count && r.Pops[pr.LaborPopIndex].Size == 0.0) continue;
                bd[pr.GoodId]++;
            }
            for (int g = 0; g < gc; g++)
            {
                var m = r.Markets[g];
                if (m is null) { a.Ln[g * PcMonthsMax + mi] = float.NaN; a.LnPriced[g * PcMonthsMax + mi] = float.NaN; continue; }
                double rp = System.Math.Max((g < Catalog.RefPrices.Length ? Catalog.RefPrices[g] : 0) * r.PriceLevel, 1e-9), p = m.Price;
                double u = DetMath.Log(System.Math.Max(p, 1e-9) / rp);
                double band = u >= 0 ? lnCeil : lnFloor;
                if (System.Math.Abs(u / band) > 0.5) a.Hit[g]++;
                a.Ln[g * PcMonthsMax + mi] = (float)u;
                // (1807) 値の作られた月か（MarketFlow.cs:64 と同じ式・同じ 1e-9）。その月の MarketFlow が読んだのは前の月の呼びの値＝控えがあれば控え・無ければ今の値
                double jd = double.IsNaN(a.PrevDem[g]) ? m.LastDemand : a.PrevDem[g], jp = double.IsNaN(a.PrevDem[g]) ? m.LastProduced : a.PrevProd[g];
                bool priced = !(jd < 1e-9 && jp < 1e-9);
                a.PrevDem[g] = m.LastDemand; a.PrevProd[g] = m.LastProduced;
                if (priced) { a.Priced[g]++; a.WSum[g] += jd; a.LnWSum[g] += u * jd; a.LnPriced[g * PcMonthsMax + mi] = (float)u; }
                else a.LnPriced[g * PcMonthsMax + mi] = float.NaN;
                if (priced) { a.BkMoving[g] += bk[g]; a.BkDeadMoving[g] += bd[g]; } else { a.BkFrozen[g] += bk[g]; a.BkDeadFrozen[g] += bd[g]; }
                double prev = a.Prev[g];
                if (!double.IsNaN(prev))
                {
                    int s = p > prev ? 1 : p < prev ? -1 : 0;
                    if (s != 0) { if (a.Sign[g] != 0 && a.Sign[g] != s) a.Flip[g]++; a.Sign[g] = (sbyte)s; }
                }
                a.Prev[g] = p;
                a.Short[g] += m.LastShortage; a.Dem[g] += m.LastDemand;
                if (Catalog.Goods[g].Tier == GoodTier.Service)
                {
                    double ratio = System.Math.Max(p, 1e-9) / rp;   // (1942) 値段比＝exp(u)
                    if (ratio >= 1e3) a.Hi3[g]++; else if (ratio <= 1e-3) a.Lo3[g]++;
                }
                if (g == Catalog.DomesticServiceId)
                {
                    a.ServOut += m.LastProduced;
                    if (r.ServantPopIndex >= 0 && r.ServantPopIndex < r.Pops.Count && m.PopBought is { } spb && r.Pops[r.ServantPopIndex].ClassId is var scid && (uint)scid < (uint)spb.Length) a.ServBought += spb[scid];
                }
            }
            a.Months++;
        }
    }

    /// <summary>清算の受け口（BilateralMarket の走査の終わり・成約の門の前・insOnC の中）：1 つの行（買い手の州×財）につき、入り直しにならない最初の 1 回だけを数える。
    /// <paramref name="guard"/> は行の環の回数（1 から）・<paramref name="scopeFell"/> は狭い走査から入り直した後か・<paramref name="reenter"/> はこの回が入り直しになるか（エンジンの門と同じ条件を呼び手が読んだ真偽）。
    /// 数えるのは〈1 回目で入り直さない〉か〈1 回目が入り直しだった後の 2 回目〉だけ。<paramref name="lp"/> は買い手の州の値（金建て）。</summary>
    internal static void PcLanded(World buyer, int g, int guard, bool scopeFell, int bestA, double bestDelA, double lp, bool restrict, bool reenter)
    {
        _pcEntries++;
        if (!Tg.Pc) return;
        if (reenter || !(guard == 1 || (guard == 2 && scopeFell))) return;
        if (buyer.WarmupFrozen || (uint)g >= (uint)Catalog.Goods.Length) return;
        var a = PcClearAccs.GetValue(buyer, _ => new PcClearAcc());
        a.Q[g, PlRows] += 1;
        if (bestA < 0) { a.Q[g, PlNone] += 1; return; }
        a.Q[g, restrict ? PlNarrow : PlBest] += 1;
        var v = a.Vals[g] ??= [];
        v.Add((float)bestDelA); v.Add((float)DetMath.Log(lp / bestDelA));
    }

    /// <summary>清算の行の出口（insOnC の中）：枠切れ（CapMid）と予算（Budget）で終わった行を数える。<paramref name="shortage"/> は買い手の市場の LastShortage。</summary>
    internal static void PcRowExit(World buyer, int g, TsExit why, double shortage)
    {
        _pcEntries++;
        if (!Tg.Pc) return;
        if (buyer.WarmupFrozen || (uint)g >= (uint)Catalog.Goods.Length) return;
        if (why != TsExit.CapMid && why != TsExit.Budget) return;
        var a = PcClearAccs.GetValue(buyer, _ => new PcClearAcc());
        if (why == TsExit.CapMid) { a.Q[g, PlCapOut] += 1; a.Q[g, PlShortCapOut] += shortage; }
        else a.Q[g, PlBudget] += 1;
    }

    // ───────── 計器が盤面から独りで作る式 ─────────
    // (1750) c223se 投入の有効な量（電化の省人）は消した＝計器も名前どおりの量 QtyPerOutput を読む。

    /// <summary>単位費用（州の名目）＝自己費用（MarginalCost×費用の物価×州の倍・鉱物の RGO は品位で割る）＋Σ 投入の州の値×有効な量。3 つの分＝自己・労働の財の投入・他の投入。</summary>
    internal static double PcUnitCost(Producer s, Region r, World? w, Coefficients c, out double self, out double labor, out double input)
    {
        self = s.MarginalCost * (w?.CostPriceLevel ?? 1.0);
        if (c.MineralCostFollowsGrade > 0 && s.IsRgo && Catalog.IsMineral(s.GoodId) && r.MineralGrade(s, c) > 1e-9) self /= r.MineralGrade(s, c);
        labor = 0; input = 0;
        foreach (var inp in s.Inputs)
        {
            double v = r.Markets[inp.GoodId].Price * inp.QtyPerOutput;
            if (Catalog.IsLaborGood(inp.GoodId)) labor += v; else input += v;
        }
        return self + labor + input;
    }

    /// <summary>止まる所の 在庫÷目標 の見込み f(u)＝(1−g)²（(1793) 在庫の差＝1−√(在庫÷目標) を g と置いて解いた形）・g＝(FlowAdjustSpeed÷PriceAdjustSpeed)×SupplySlope×u÷(2＋SupplySlope×u)。g≧1 は止まる所なし＝√(在庫÷目標)＝1−g が負で解が無い＝在庫が 0 へ＝0 を返す（√ の定義域・経済の下限ではない）。全ての作り手が〈原価を割ると止まる率〉で動くと置いた近似＝人の労働と工房の行が多い州と財では外れる（下の支点も同じ）。</summary>
    internal static double PcRestF(double u, Coefficients c)
    {
        double su = c.SupplySlope * u, g = c.FlowAdjustSpeed / c.PriceAdjustSpeed * su / (2 + su);
        double h = System.Math.Max(0, 1 - g);
        return h * h;
    }

    /// <summary>u＝(需要＋輸出)÷Σ能力×投入充足。</summary>
    internal static double PcU(double demand, double export, double capFill) => (demand + export) / capFill;

    /// <summary>寄せた形の支点＝c×(1＋SupplySlope×(需要＋輸出＋腐り)÷Σ能力×投入充足)。</summary>
    internal static double PcPivotShifted(double cost, double demand, double export, double spoil, double capFill, Coefficients c)
        => cost * (1 + c.SupplySlope * (demand + export + spoil) / capFill);

    /// <summary>腹の候補（0・1・3）の Nutrition：0＝全て 1・1＝ジャガイモ 0.21・野菜 0.08・3＝1 と同じで野菜を外す（0）。</summary>
    internal static double PcNut(int cand, int g)
        => cand == 0 ? 1.0 : g == Catalog.PotatoId ? 0.21 : g == Catalog.VegetableId ? (cand == 3 ? 0.0 : 0.08) : 1.0;
    static readonly int[] PcStaples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];

    /// <summary>腹あたりの最安の値（州の名目÷Nutrition）と、その財・R（腹あたりの パン÷米）・腹の必要の和（Σ BaseNeed×Nutrition）・市場の必要 M（Σ 前の月の需要×Nutrition）。値が正の財だけを比べる。</summary>
    internal static double PcBelly(Region r, int cand, out int good, out double ratioR, out double needSum, out double marketM)
    {
        double best = double.NaN; good = -1; needSum = 0; marketM = 0;
        double bread = double.NaN, rice = double.NaN;
        foreach (int g in PcStaples)
        {
            double nut = PcNut(cand, g);
            needSum += Catalog.Goods[g].BaseNeed * nut;
            if (g >= r.Markets.Length || r.Markets[g] is not { } m) continue;
            marketM += m.LastDemand * nut;
            if (!(nut > 0) || !(m.Price > 0)) continue;
            double per = m.Price / nut;
            if (g == Catalog.BreadId) bread = per; else if (g == Catalog.RiceId) rice = per;
            if (double.IsNaN(best) || per < best) { best = per; good = g; }
        }
        ratioR = bread / rice;
        return best;
    }

    /// <summary>働きの重みの写し（女と子に〈手の重み＋(1−手の重み)×m〉を掛ける）。</summary>
    internal static double PcWork(Pop p, Region r, Coefficients c, double part, double m)
    {
        double wF = c.FemaleHandLaborWeight + (1.0 - c.FemaleHandLaborWeight) * m;
        double wC = c.ChildHandLaborWeight + (1.0 - c.ChildHandLaborWeight) * m;
        double adults = p.AgeShareSpan(AgeSpan.Work15To65, 0) + p.AgeShareSpan(AgeSpan.Work15To65, 1) * part * wF
                      + c.OldLaborFactor * (p.AgeShareSpan(AgeSpan.Old65Up, 0) + p.AgeShareSpan(AgeSpan.Old65Up, 1) * part * wF);
        return adults + p.AgeShareSpan(AgeSpan.Child10To15) * wC * PcChildRate(p);
    }

    /// <summary>重み付きの分位（重みの和が正でなければ非数）。</summary>
    static double PcWQ(List<(double V, double W)> xs, double q)
    {
        double tot = 0; foreach (var x in xs) if (x.W > 0 && !double.IsNaN(x.V)) tot += x.W;
        if (!(tot > 0)) return double.NaN;
        xs.Sort((a, b) => a.V.CompareTo(b.V));
        double acc = 0, last = double.NaN;
        foreach (var x in xs) { if (!(x.W > 0) || double.IsNaN(x.V)) continue; acc += x.W; last = x.V; if (acc >= q * tot) return x.V; }
        return last;
    }
    static double PcQ(List<float> xs, double q)
    {
        if (xs.Count == 0) return double.NaN;
        xs.Sort(); int k = (int)System.Math.Floor(q * (xs.Count - 1) + 0.5);
        return xs[System.Math.Clamp(k, 0, xs.Count - 1)];
    }

    /// <summary>州の座標（Places に無い州は国の座標）。</summary>
    static (double Lat, double Lon) PcCoord(Region r, World w)
    {
        var cc = Climate.CityCoord(r.Name);
        return cc.Lat == 0 && cc.Lon == 0 ? (w.Latitude, w.Longitude) : cc;
    }

    /// <summary>売り手の重み W（国×財の LastProduced の州の和）と売り手の値 G（産地の州の値を LastProduced で重み付けした平均×為替・金建て）。添字は [財][国]。セーブに載る欄だけを読む。</summary>
    internal static void PcSrc(IReadOnlyList<World> worlds, out double[][] wOut, out double[][] gOut)
    {
        int gc = Catalog.Goods.Length, nn = worlds.Count;
        wOut = new double[gc][]; gOut = new double[gc][];
        for (int g = 0; g < gc; g++) { wOut[g] = new double[nn]; gOut[g] = new double[nn]; }
        for (int i = 0; i < nn; i++)
        {
            var w = worlds[i]; double fx = w.FxRate;
            foreach (var r in w.Regions)
                for (int g = 0; g < gc && g < r.Markets.Length; g++)
                    if (r.Markets[g] is { } m && m.LastProduced > 0) { wOut[g][i] += m.LastProduced; gOut[g][i] += m.Price * m.LastProduced; }
            for (int g = 0; g < gc; g++) gOut[g][i] = wOut[g][i] > 0 ? gOut[g][i] / wOut[g][i] * fx : double.NaN;
        }
    }

    /// <summary>州の着値（金建て）＝Σ_i(W_i×G_i×k_ri)÷Σ_i W_i・k_ri＝1＋運びの率×(1＋距離(州, 国 i)÷基準)＋関税×〔i≠買い手の国〕。売り手が 1 国も居なければ非数。
    /// <paramref name="km"/> は州から各国までの距離の控え（非数＝まだ）。</summary>
    internal static double PcLandedRegion(Region r, int bi, IReadOnlyList<World> worlds, double[] wg, double[] gg, double[] km)
    {
        var wb = worlds[bi]; var c = wb.Coef;
        double duty = System.Math.Max(0, InternationalMarket.TariffRate(wb, c));
        double num = 0, den = 0;
        for (int i = 0; i < worlds.Count; i++)
        {
            if (!(wg[i] > 0)) continue;
            if (double.IsNaN(km[i])) { var cc = PcCoord(r, wb); km[i] = Geo.DistanceKm(cc.Lat, cc.Lon, worlds[i].Latitude, worlds[i].Longitude); }
            double k = 1 + c.TransportMargin * (1 + km[i] / Diplomacy.DistanceNormKm) + (i != bi ? duty : 0);
            num += wg[i] * gg[i] * k; den += wg[i];
        }
        return den > 0 ? num / den : double.NaN;
    }

    /// <summary>今の国×財の着値（実質）＝Discovery の瞬時の値と、計器が盤面から作った重み（LastProduced の和）を束ねて Landed を呼ぶ。世界を書かない。添字は [国][財]。</summary>
    internal static double[][] PcLandedNationReal(IReadOnlyList<World> worlds)
    {
        int gc = Catalog.Goods.Length, nn = worlds.Count;
        var obs = new (double[] Inst, double[] Sold)[nn];
        for (int i = 0; i < nn; i++)
        {
            var sold = new double[gc];
            foreach (var r in worlds[i].Regions) for (int g = 0; g < gc && g < r.Markets.Length; g++) if (r.Markets[g] is { } m) sold[g] += m.LastProduced;
            obs[i] = (Discovery.InstantRealPrices(worlds[i]), sold);
        }
        var wm = Discovery.WorldPrices(worlds, obs);
        var res = new double[nn][];
        for (int i = 0; i < nn; i++)
        {
            var w = worlds[i]; var km = new double[nn]; System.Array.Fill(km, double.NaN);
            double duty = System.Math.Max(0, InternationalMarket.TariffRate(w, w.Coef));
            res[i] = new double[gc];
            for (int g = 0; g < gc; g++) res[i][g] = wm.Landed(g, w, duty, km);
        }
        return res;
    }

    // ───────── 年末の行 ─────────

    /// <summary>pcost_s の行（見出しなし）。国×財。〈需要 0 かつ 生産者 0 かつ 清算の行 0〉の国×財は書かない。</summary>
    internal static List<string> PcostRows(IReadOnlyList<World> worlds, int year)
    {
        var rows = new List<string>();
        int gc = Catalog.Goods.Length, nn = worlds.Count;
        PcSrc(worlds, out var srcW, out var srcG);
        var landedNat = PcLandedNationReal(worlds);
        string ys = PcI(year);
        for (int bi = 0; bi < nn; bi++)
        {
            var w = worlds[bi]; var c = w.Coef; double fx = w.FxRate; string nm = NameOf(w);
            int rn = w.Regions.Count;
            var capFill = new double[rn][]; var cost = new double[rn][]; var selfS = new double[rn][]; var labS = new double[rn][]; var inpS = new double[rn][];
            var kms = new double[rn][];
            var capSeat = new double[rn][]; var marg = new List<(double, double)>[gc];   // (1786) 席の側の能力の和と、財ごとの（平滑の利幅・能力）
            var humCf = new double[rn];   // (1771) 労働力の行：人力の作り手だけの能力×投入充足
            for (int ri = 0; ri < rn; ri++)
            {
                var r = w.Regions[ri];
                capSeat[ri] = new double[gc]; capFill[ri] = new double[gc]; cost[ri] = new double[gc]; selfS[ri] = new double[gc]; labS[ri] = new double[gc]; inpS[ri] = new double[gc];
                foreach (var p in r.Producers)
                {
                    int g = p.GoodId;
                    if (p.Bankrupt || (uint)g >= (uint)gc || g >= r.Markets.Length) continue;
                    capSeat[ri][g] += p.Capacity;   // (1794) 席の側の能力は充足 0 の作り手も数える（倒産でない全て）
                    double wt = p.Capacity * p.LastInputFill;
                    if (!(wt > 0)) continue;
                    double uc = PcUnitCost(p, r, w, c, out double sf, out double lb, out double ip);
                    if (g == Catalog.LaborId && EconomyStep.IsHumanLaborSupply(p)) humCf[ri] += wt;
                    (marg[g] ??= []).Add((p.SmoothedMargin, p.Capacity));
                    capFill[ri][g] += wt; cost[ri][g] += wt * uc; selfS[ri][g] += wt * sf; labS[ri][g] += wt * lb; inpS[ri][g] += wt * ip;
                }
            }
            PcClearAccs.TryGetValue(w, out var ca);
            var lnCost = new List<(double, double)>(); var us = new List<(double, double)>(); var sot = new List<(double, double)>(); var rest = new List<(double, double)>();
            var landed = new List<(double, double)>(); var lnLanded = new List<(double, double)>(); var usH = new List<(double, double)>();
            var uSeat = new List<(double, double)>(); var fillSide = new List<(double, double)>(); var gap = new List<(double, double)>();   // (1786)
            var seatNow = PcSeatSums(w); PcSeatAccs.TryGetValue(w, out var sa);
            for (int g = 0; g < gc; g++)
            {
                int withP = 0, noP = 0, noLanded = 0, zeroFillN = 0; double zeroFillDem = 0;
                double seatCap = 0, humSum = 0, dem = 0, exp = 0, cf = 0, cs = 0, ss = 0, ls = 0, isum = 0, pd = 0, rpd = 0, pivot = 0, pivotW = 0;
                uSeat.Clear(); fillSide.Clear(); gap.Clear();
                lnCost.Clear(); us.Clear(); sot.Clear(); rest.Clear(); landed.Clear(); lnLanded.Clear(); usH.Clear();
                bool anySrc = false; for (int i = 0; i < nn; i++) if (srcW[g][i] > 0) { anySrc = true; break; }
                for (int ri = 0; ri < rn; ri++)
                {
                    var r = w.Regions[ri];
                    if (g >= r.Markets.Length || r.Markets[g] is not { } m) continue;
                    double d = m.LastDemand; dem += d; exp += m.LastExport;
                    pd += m.Price * d; rpd += Catalog.RefPrices[g] * r.PriceLevel * d;
                    if (m.TargetStock > 0) sot.Add((m.Stock / m.TargetStock, d));
                    double cfr = capFill[ri][g];
                    if (cfr > 0)
                    {
                        withP++;
                        double cr = cost[ri][g] / cfr;
                        cf += cfr; cs += cost[ri][g]; ss += selfS[ri][g]; ls += labS[ri][g]; isum += inpS[ri][g];
                        if (m.Price > 0 && cr > 0) lnCost.Add((DetMath.Log(m.Price / cr), d));
                        double u = PcU(d, m.LastExport, cfr);
                        double csr = capSeat[ri][g]; seatCap += csr;   // (1786) u＝席の側÷充足の側
                        uSeat.Add(((d + m.LastExport) / csr, d)); fillSide.Add((cfr / csr, d));
                        if (m.Price > 0 && cr > 0) gap.Add((DetMath.Log(m.Price / cr) - DetMath.Log(1 + c.SupplySlope * u), d));
                        us.Add((u, d)); rest.Add((PcRestF(u, c), d));
                        if (g == Catalog.LaborId && humCf[ri] > 0) { humSum += humCf[ri]; usH.Add((PcU(d, m.LastExport, humCf[ri]), d)); }
                        pivot += d * PcPivotShifted(cr, d, m.LastExport, m.SpoiledLastYear / 12.0, cfr, c); pivotW += d;
                    }
                    else
                    {
                        noP++;
                        if (capSeat[ri][g] > 0) { zeroFillN++; zeroFillDem += d; }   // (1794) 席は有るが充足の側が 0 の州（u が無限）
                        if (!anySrc) { noLanded++; continue; }
                        var km = kms[ri]; if (km is null) { km = kms[ri] = new double[nn]; System.Array.Fill(km, double.NaN); }
                        double lr = PcLandedRegion(r, bi, worlds, srcW[g], srcG[g], km);
                        landed.Add((lr, d));
                        if (m.Price > 0 && lr > 0) lnLanded.Add((DetMath.Log(m.Price * fx / lr), d));
                    }
                }
                double clearRows = ca is not null ? ca.Q[g, PlRows] : 0;
                if (!(dem > 0) && withP == 0 && !(clearRows > 0)) continue;
                double ucw = cf > 0 ? cs / cf : double.NaN;
                List<float>? vals = ca?.Vals[g];
                var bd = new List<float>(); var lbd = new List<float>();
                if (vals is not null) for (int k = 0; k + 1 < vals.Count; k += 2) { bd.Add(vals[k]); lbd.Add(vals[k + 1]); }
                rows.Add(string.Join('\t', ys, nm, Catalog.Goods[g].Name, PcI(withP), PcI(noP), PcI(noLanded), F(dem), F(exp), F(cf),
                    F(ucw), F(ucw * fx), F(cf > 0 ? ss / cf : double.NaN), F(cf > 0 ? ls / cf : double.NaN), F(cf > 0 ? isum / cf : double.NaN),
                    F(dem > 0 ? pd / dem : double.NaN), F(dem > 0 ? rpd / dem : double.NaN),
                    F(PcWQ(lnCost, 0.1)), F(PcWQ(lnCost, 0.5)), F(PcWQ(lnCost, 0.9)), F(PcWQ(us, 0.5)), F(PcWQ(us, 0.9)), F(PcWQ(sot, 0.5)), F(PcWQ(rest, 0.5)),
                    F(pivotW > 0 ? pivot / pivotW : double.NaN), F(srcW[g][bi]), F(srcG[g][bi]),
                    F(PcWQ(landed, 0.5)), F(PcWQ(lnLanded, 0.1)), F(PcWQ(lnLanded, 0.9)), F(landedNat[bi][g]),
                    F(PcQ(bd, 0.5)), F(PcQ(lbd, 0.1)), F(PcQ(lbd, 0.9)),
                    PcI(ca is not null ? ca.Q[g, PlBest] : 0), PcI(ca is not null ? ca.Q[g, PlNone] : 0), PcI(ca is not null ? ca.Q[g, PlNarrow] : 0),
                    g == Catalog.LaborId ? F(humSum) : "nan", g == Catalog.LaborId ? F(PcWQ(usH, 0.5)) : "nan", g == Catalog.LaborId ? F(PcWQ(usH, 0.9)) : "nan",
                    F(seatCap), F(PcWQ(uSeat, 0.5)), F(PcWQ(uSeat, 0.9)), F(PcWQ(fillSide, 0.5)), F(cf > 0 ? (ss + ls) / cf : double.NaN), F(PcWQ(gap, 0.5)),
                    F(seatNow[g]), F(sa is not null ? sa.Delta[g] : double.NaN), F(marg[g] is { } ml ? PcWQ(ml, 0.5) : double.NaN), PcI(zeroFillN), F(zeroFillDem)));
            }
        }
        return rows;
    }

    /// <summary>(1786) 席の前の年末との差の置き場（国ごと）。Delta＝今の年末の Σ Scale−前の年末の（初年は非数）。計器の外には出ない。</summary>
    sealed class PcSeatAcc { public double[] Prev = [], Delta = []; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, PcSeatAcc> PcSeatAccs = new();
    /// <summary>(1786) 財ごとの、倒産でない作り手の Scale（席）の和。</summary>
    internal static double[] PcSeatSums(World w)
    {
        int gc = Catalog.Goods.Length; var s = new double[gc];
        foreach (var r in w.Regions) foreach (var p in r.Producers) if (!p.Bankrupt && (uint)p.GoodId < (uint)gc) s[p.GoodId] += p.Scale;
        return s;
    }
    /// <summary>(1786) 年末の受け口（毎年・pcost_s を書く年の前）：席の和の前の年末との差を数える。配りの関数に鉤は足さない。</summary>
    internal static void PcSeatStep(IReadOnlyList<World> worlds)
    {
        foreach (var w in worlds)
        {
            var a = PcSeatAccs.GetValue(w, _ => new PcSeatAcc());
            var now = PcSeatSums(w);
            if (a.Prev.Length != now.Length) { a.Prev = new double[now.Length]; System.Array.Fill(a.Prev, double.NaN); a.Delta = new double[now.Length]; System.Array.Fill(a.Delta, double.NaN); }
            for (int g = 0; g < now.Length; g++) { a.Delta[g] = now[g] - a.Prev[g]; a.Prev[g] = now[g]; }
        }
    }

    /// <summary>州の中の、財 g の単位費用（能力×投入充足の重み・倒産を外す・生産者が居なければ非数）。</summary>
    static double PcRegionCost(Region r, World w, int g)
    {
        double cf = 0, cs = 0;
        foreach (var p in r.Producers)
        {
            if (p.GoodId != g || p.Bankrupt) continue;
            double wt = p.Capacity * p.LastInputFill;
            if (wt > 0) { cf += wt; cs += wt * PcUnitCost(p, r, w, w.Coef, out _, out _, out _); }
        }
        return cf > 0 ? cs / cf : double.NaN;
    }

    /// <summary>pstaple_s の行（見出しなし）。州ごと。</summary>
    internal static List<string> PstapleRows(IReadOnlyList<World> worlds, int year)
    {
        var rows = new List<string>(); string ys = PcI(year);
        var cols = new List<string>();
        foreach (var w in worlds)
        {
            string nm = NameOf(w);
            foreach (var r in w.Regions)
            {
                cols.Clear();
                double pop = 0; foreach (var p in r.Pops) pop += p.Size;
                cols.Add(ys); cols.Add(nm); cols.Add(r.Name); cols.Add(r.IsPort ? "1" : "0"); cols.Add(F(pop));
                foreach (int g in PcStaples)
                {
                    var m = g < r.Markets.Length ? r.Markets[g] : null;
                    cols.Add(F(m is null ? double.NaN : m.Price)); cols.Add(F(m is null || !(m.TargetStock > 0) ? double.NaN : m.Stock / m.TargetStock));
                }
                foreach (int cand in (int[])[0, 1, 3])
                {
                    double per = PcBelly(r, cand, out int bg, out double rr, out double need, out double mm);
                    cols.Add(F(per)); cols.Add(bg >= 0 ? Catalog.Goods[bg].Name : "na"); cols.Add(F(rr)); cols.Add(F(need)); cols.Add(F(mm));
                }
                foreach (int g in (int[])[Catalog.WheatId, Catalog.FlourId])
                {
                    var m = g < r.Markets.Length ? r.Markets[g] : null;
                    cols.Add(F(m is null ? double.NaN : m.Price)); cols.Add(F(m is null ? double.NaN : PcRegionCost(r, w, g)));
                }
                rows.Add(string.Join('\t', cols));
            }
        }
        return rows;
    }

    /// <summary>ppower_s の 1 国の値（見出しの year・nation の後の並び）。</summary>
    internal static double[] PpowerValues(World w)
    {
        var c = w.Coef; int nr = PcRecipeNames.Length, ng = PcPowerGoods.Length;
        var outQ = new double[nr]; var capQ = new double[nr]; var capH = new double[nr]; var usedH = new double[nr]; var scale = new double[nr];
        double lwSum = 0, heads = 0, fS = 0, fE = 0, aS = 0, aE = 0, mNowW = 0, workNow = 0, work1 = 0, work2 = 0;
        var dem = new double[ng]; var rin = new double[ng]; var lin = new double[ng]; var bst = new double[ng];
        foreach (var r in w.Regions)
        {
            int np = r.Pops.Count;
            var role = new byte[np]; var m1 = new double[np]; var seen = new bool[np];
            bool hasLabor = Catalog.LaborId < r.Markets.Length && r.Markets[Catalog.LaborId] is not null;
            double price = hasLabor ? r.Markets[Catalog.LaborId].Price : 0;
            double headsR = 0;
            foreach (var p in r.Producers)
            {
                int lp = p.LaborPopIndex;
                if ((uint)lp < (uint)np) { if (p.GoodId == Catalog.LaborId) role[lp] |= 1; else if (p.GoodId == Catalog.FarmLaborId) role[lp] |= 2; }
                // 需要の内訳：レシピの投入（労働の財のレシピは別の列）
                foreach (var inp in p.Inputs)
                {
                    int k = System.Array.IndexOf(PcPowerGoods, inp.GoodId);
                    if (k < 0) continue;
                    double q = p.Output * inp.QtyPerOutput;
                    if (Catalog.IsLaborGood(p.GoodId)) lin[k] += q; else rin[k] += q;
                }
                // 効率化材の買いの見込み（今の充足が正の生産者だけ）。(1750) c223se 工場の電化と蒸気の買いの見込み（(1578)・(1583)）は本体の判断と一緒に消した＝BoostEstQty の列は効率化材の分だけ。
                if (p.EffFill > 0)
                {
                    int chosen = -1; double bp = double.MaxValue;
                    foreach (int eg in p.EffGoods) { if (eg < 0 || eg >= r.Markets.Length || r.Markets[eg] is not { } em) continue; if (em.Price > 0 && em.Price < bp) { bp = em.Price; chosen = eg; } }
                    int k = System.Array.IndexOf(PcPowerGoods, chosen);
                    if (k >= 0) bst[k] += p.Output * c.EffPerOutput;
                }
                if (p.GoodId != Catalog.LaborId) continue;
                int ri = System.Array.IndexOf(PcRecipeNames, p.RecipeName);
                if (ri < 0) continue;
                outQ[ri] += p.Output; capQ[ri] += p.Capacity; capH[ri] += p.HeadsLastMonth; scale[ri] += p.Scale; lwSum += p.LaborWeight;
                usedH[ri] += p.Capacity > 0 ? p.HeadsLastMonth * p.Output / p.Capacity : 0;
                if ((uint)lp < (uint)np && !seen[lp]) { seen[lp] = true; headsR += r.Pops[lp].Size; }
            }
            for (int k = 0; k < ng; k++) { int g = PcPowerGoods[k]; if (g < r.Markets.Length && r.Markets[g] is { } m) dem[k] += m.LastDemand; }
            // 動力 1 の式の影：同じ POP の人力・蒸気・電動の間の取り分 f と使われた割合 a
            for (int lp = 0; lp < np; lp++)
            {
                if (!seen[lp] || !hasLabor) continue;
                double vH = 0, vS = 0, vE = 0, uS = 0, uE = 0;
                foreach (var p in r.Producers)
                {
                    if (p.GoodId != Catalog.LaborId || p.LaborPopIndex != lp || p.Bankrupt) continue;
                    if (p.RecipeName.Length == 0) { vH += p.Productivity * price; continue; }
                    bool steam = p.RecipeName == PcRecipeNames[2], elec = p.RecipeName == PcRecipeNames[3];
                    if (!steam && !elec) continue;
                    double mc = PcUnitCost(p, r, w, c, out double sf, out _, out _);
                    double v = p.Productivity * Discovery.Gate(r, p) * System.Math.Max(0, price - (mc - sf));
                    double profit = price <= mc ? 0.0 : System.Math.Min(1.0, (price - mc) / (mc * c.SupplySlope));
                    if (steam) { vS += v; uS = p.LastInputFill * profit; } else { vE += v; uE = p.LastInputFill * profit; }
                }
                double den = vH + vS + vE, size = r.Pops[lp].Size;
                if (!(den > 0)) continue;
                double fs = vS / den, fe = vE / den;
                fS += size * fs; fE += size * fe; aS += size * fs * uS; aE += size * fe * uE;
                m1[lp] = fs * uS + fe * uE;
            }
            double mNow = EconomyStep.PowerShare(r);
            mNowW += headsR * mNow; heads += headsR;
            for (int lp = 0; lp < np; lp++)
            {
                if ((role[lp] & 3) == 0) continue;
                var pop = r.Pops[lp];
                double part = LaborSupply.FemaleParticipation(r, c, pop.SupplyFill);
                bool mech = (role[lp] & 1) != 0;
                workNow += pop.Size * PcWork(pop, r, c, part, mech ? mNow : 0.0);
                work1 += pop.Size * PcWork(pop, r, c, part, mech ? m1[lp] : 0.0);
                work2 += pop.Size * PcWork(pop, r, c, part, 0.0);
            }
        }
        var v2 = new List<double>();
        double capHSum = 0, usedHSum = 0;
        for (int k = 0; k < nr; k++) { v2.Add(outQ[k]); v2.Add(capQ[k]); v2.Add(capH[k]); v2.Add(usedH[k]); v2.Add(scale[k]); capHSum += capH[k]; usedHSum += usedH[k]; }
        bool hh = heads > 0;
        v2.AddRange([lwSum, heads, hh ? capHSum / heads : double.NaN, hh ? usedHSum / heads : double.NaN, hh ? fS / heads : double.NaN, hh ? fE / heads : double.NaN,
            hh ? aS / heads : double.NaN, hh ? aE / heads : double.NaN, hh ? (aS + aE) / heads : double.NaN, hh ? mNowW / heads : double.NaN, workNow, work1, work2]);
        for (int k = 0; k < ng; k++) { v2.Add(dem[k]); v2.Add(rin[k]); v2.Add(lin[k]); v2.Add(bst[k]); v2.Add(dem[k] - rin[k] - lin[k] - bst[k]); }
        return v2.ToArray();
    }

    /// <summary>ppower_s の行（見出しなし）。国ごと・毎年。</summary>
    internal static List<string> PpowerRows(IReadOnlyList<World> worlds, int year)
    {
        var rows = new List<string>(); string ys = PcI(year);
        foreach (var w in worlds)
        {
            var cols = new List<string> { ys, NameOf(w) };
            foreach (double v in PpowerValues(w)) cols.Add(F(v));
            rows.Add(string.Join('\t', cols));
        }
        return rows;
    }

    /// <summary>pband_s の行（見出しなし）。国×財・その年の月の溜めを今の持ち主の国で足す。〈需要 0 かつ 生産者 0 かつ 清算の行 0〉の国×財は書かない。</summary>
    internal static List<string> PbandRows(IReadOnlyList<World> worlds, int year)
    {
        var rows = new List<string>(); string ys = PcI(year); int gc = Catalog.Goods.Length;
        var ln = new List<float>(); var lnP = new List<float>();
        foreach (var w in worlds)
        {
            string nm = NameOf(w);
            PcClearAccs.TryGetValue(w, out var ca);
            var hasP = new bool[gc];
            foreach (var r in w.Regions) foreach (var p in r.Producers) if (!p.Bankrupt && (uint)p.GoodId < (uint)gc && p.Capacity * p.LastInputFill > 0) hasP[p.GoodId] = true;
            for (int g = 0; g < gc; g++)
            {
                int rm = 0, hit = 0, flip = 0, pm = 0, bkF = 0, bkM = 0, bdF = 0, bdM = 0, hiH = 0, hiC = 0, loH = 0, loC = 0; double sBought = 0, sOut = 0; double sh = 0, dem = 0, demNow = 0, wS = 0, lwS = 0; ln.Clear(); lnP.Clear();
                foreach (var r in w.Regions)
                {
                    if (g < r.Markets.Length && r.Markets[g] is { } m) demNow += m.LastDemand;
                    if (!PcMonthAccs.TryGetValue(r, out var a) || g >= a.Prev.Length) continue;
                    rm += a.Months; hit += a.Hit[g]; flip += a.Flip[g]; sh += a.Short[g]; dem += a.Dem[g];
                    int n = System.Math.Min(a.Months, PcMonthsMax);
                    for (int k = 0; k < n; k++) { float v = a.Ln[g * PcMonthsMax + k]; if (!float.IsNaN(v)) ln.Add(v); float vp = a.LnPriced[g * PcMonthsMax + k]; if (!float.IsNaN(vp)) lnP.Add(vp); }
                    pm += a.Priced[g]; bkF += a.BkFrozen[g]; bkM += a.BkMoving[g]; bdF += a.BkDeadFrozen[g]; bdM += a.BkDeadMoving[g]; wS += a.WSum[g]; lwS += a.LnWSum[g];
                    if (r.Tier == RegionTier.Colonial) { hiC += a.Hi3[g]; loC += a.Lo3[g]; } else { hiH += a.Hi3[g]; loH += a.Lo3[g]; }
                    if (g == Catalog.DomesticServiceId) { sBought += a.ServBought; sOut += a.ServOut; }
                }
                if (!(demNow > 0) && !(dem > 0) && !hasP[g] && !(ca is not null && ca.Q[g, PlRows] > 0)) continue;
                rows.Add(string.Join('\t', ys, nm, Catalog.Goods[g].Name, PcI(rm), PcI(hit), PcI(flip), F(PcQ(ln, 0.1)), F(PcQ(ln, 0.5)), F(PcQ(ln, 0.9)), F(sh), F(dem), PcI(pm), F(PcQ(lnP, 0.1)), F(PcQ(lnP, 0.5)), F(PcQ(lnP, 0.9)), F(wS > 0 ? lwS / wS : double.NaN), PcI(bkF), PcI(bkM), PcI(bdF), PcI(bdM), PcI(hiH), PcI(hiC), PcI(loH), PcI(loC), F(sBought), F(sOut)));
            }
        }
        return rows;
    }

    /// <summary>pclear_s の行（見出しなし）。国×財・その年の清算の数え。清算の行が 0 の国×財は書かない。</summary>
    internal static List<string> PclearRows(IReadOnlyList<World> worlds, int year)
    {
        var rows = new List<string>(); string ys = PcI(year);
        foreach (var w in worlds)
        {
            if (!PcClearAccs.TryGetValue(w, out var ca)) continue;
            string nm = NameOf(w);
            for (int g = 0; g < Catalog.Goods.Length; g++)
            {
                if (!(ca.Q[g, PlRows] > 0)) continue;
                rows.Add(string.Join('\t', ys, nm, Catalog.Goods[g].Name, PcI(ca.Q[g, PlRows]), PcI(ca.Q[g, PlCapOut]), PcI(ca.Q[g, PlBudget]), F(ca.Q[g, PlShortCapOut])));
            }
        }
        return rows;
    }

    /// <summary>年末の戻し：月と清算の溜めを 0 へ（前の月の値と変化の符号は残す）。書く年でも書かない年でも毎年呼ぶ。</summary>
    internal static void PcYearReset(IReadOnlyList<World> worlds)
    {
        foreach (var w in worlds)
        {
            foreach (var r in w.Regions) if (PcMonthAccs.TryGetValue(r, out var a)) a.ResetYear();
            if (PcClearAccs.TryGetValue(w, out var ca)) { System.Array.Clear(ca.Q); foreach (var v in ca.Vals) v?.Clear(); }
        }
    }

    /// <summary>年末の口（四半期の表の並び・清算の後・逐次）：年の最後の四半期だけ。ppower_s は毎年・他の 4 表は書く年だけ。溜めは毎年戻す。</summary>
    internal static void PricecostTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Pc) return;
        bool yearEnd = q % Calendar.QuartersPerYear == Calendar.QuartersPerYear - 1;
        if (!yearEnd || sim.Nations.Count == 0) return;
        var worlds = new List<World>(sim.Nations.Count);
        foreach (var n in sim.Nations) worlds.Add(n.World);
        int year = worlds[0].Year;
        var sk = PrcSinks.GetValue(sim, _ => new PrcSink());
        if (sk.Power is null) { sk.Power = Open("ppower", seed); sk.Power.WriteLine(PpowerHeaderText); }
        foreach (var line in PpowerRows(worlds, year)) sk.Power.WriteLine(line);
        PcSeatStep(worlds);   // (1786)
        if (PcYear(year))
        {
            if (sk.Cost is null) { sk.Cost = Open("pcost", seed); sk.Cost.WriteLine(PcostHeaderText); }
            if (sk.Staple is null) { sk.Staple = Open("pstaple", seed); sk.Staple.WriteLine(PstapleHeaderText); }
            if (sk.Band is null) { sk.Band = Open("pband", seed); sk.Band.WriteLine(PbandHeaderText); }
            if (sk.Clear is null) { sk.Clear = Open("pclear", seed); sk.Clear.WriteLine(PclearHeaderText); }
            foreach (var line in PcostRows(worlds, year)) sk.Cost.WriteLine(line);
            foreach (var line in PstapleRows(worlds, year)) sk.Staple.WriteLine(line);
            foreach (var line in PbandRows(worlds, year)) sk.Band.WriteLine(line);
            foreach (var line in PclearRows(worlds, year)) sk.Clear.WriteLine(line);
        }
        PcYearReset(worlds);
    }

    internal static void PricecostClose(MultiNationSim sim)
    {
        if (PrcSinks.TryGetValue(sim, out var sk))
        {
            sk.Cost?.Dispose(); sk.Cost = null; sk.Staple?.Dispose(); sk.Staple = null; sk.Power?.Dispose(); sk.Power = null; sk.Band?.Dispose(); sk.Band = null; sk.Clear?.Dispose(); sk.Clear = null;
        }
    }
}
