using System;
using System.Collections.Generic;

namespace PriceOfBread.SimCore;

public static class ProductionDiag
{
    private const double Eps = 1e-9;


    public readonly record struct PriceParts(
        double RefPrice, double PriceLevel, double SupplyDemand, double MarketPrice,
        double StateMonopoly, double DistributionMargin, double MonopolyRent, double Insurance, double BuyerPrice,
        double StockRatio, double TariffWedge, double CornLawWedge)
    {
        public double RebuiltMarketPrice => RefPrice * PriceLevel * SupplyDemand;
        public double RebuiltBuyerPrice => MarketPrice * (1 + StateMonopoly + DistributionMargin + MonopolyRent) * (1 - Insurance);
    }

    public static PriceParts ExplainPrice(World w, Region region, int goodId)
    {
        var coef = w.Coef;
        var g = region.GoodOf(goodId);
        double rp = g?.RefPrice ?? 0.0;
        double pl = region.PriceLevel;
        double price = goodId >= 0 && goodId < region.Markets.Length ? region.Markets[goodId].Price : 0.0;
        double anchor = rp * pl;
        double sd = 1.0;
        if (anchor > Eps) sd = price / anchor;
        else { rp = price; pl = 1.0; }
        bool service = g?.Tier == GoodTier.Service;

        var (stateMonop, distM, monRent, insure) = EconomyStep.BuyerWedge(region, coef, goodId, service);
        double buyer = price * (1 + stateMonop + distM + monRent) * (1 - insure);

        var m = goodId >= 0 && goodId < region.Markets.Length ? region.Markets[goodId] : null;
        double stockRatio = m is not null && m.TargetStock > Eps ? m.Stock / m.TargetStock : double.NaN;
        double tariffWedge = InternationalMarket.TariffRate(w, coef);
        bool grain = g is not null && (g.Tier == GoodTier.Staple || g.GrainChain);
        double cornWedge = grain ? InternationalMarket.CornFactor(w.CornLaws) * coef.CornLawImportPenalty : 0.0;

        return new PriceParts(rp, pl, sd, price, stateMonop, distM, monRent, insure, buyer,
                              stockRatio, tariffWedge, cornWedge);
    }


    public readonly record struct CostItem(int GoodId, double Qty, double UnitPrice, double Amount, bool IsLabor, double Fill);

    public readonly record struct CostParts(
        CostItem[] Items, double MaterialCost, double LaborCost, double OwnCost, double Mc, bool HasProducer, string Recipe, bool Open = true)
    {
        public double Rebuilt => MaterialCost + LaborCost + OwnCost;
    }

    private static (Region Home, Producer P)? FindProducer(World w, Region region, int goodId)
    {
        foreach (var p in region.Producers) if (p.GoodId == goodId) return (region, p);
        foreach (var r in w.Regions)
        {
            if (ReferenceEquals(r, region)) continue;
            foreach (var p in r.Producers) if (p.GoodId == goodId) return (r, p);
        }
        return null;
    }

    public static CostParts ExplainCost(World w, Region region, int goodId) => CostOf(w, region, FindProducer(w, region, goodId), goodId);

    internal static CostParts ExplainCost(World w, Region region, Producer first) => CostOf(w, region, (region, first), first.GoodId);

    public static CostParts[] ExplainCostByRecipe(World w, Region region, int goodId)
    {
        var found = new List<(Region Home, Producer P)>(2);
        void Collect(Region r)
        {
            foreach (var p in r.Producers)
            {
                if (p.GoodId != goodId) continue;
                bool dup = false;
                foreach (var have in found) if (SameRecipe(have.P, p)) { dup = true; break; }
                if (!dup) found.Add((r, p));
            }
        }
        Collect(region);
        foreach (var r in w.Regions)
        {
            if (ReferenceEquals(r, region)) continue;
            Collect(r);
        }
        if (found.Count == 0) return [CostOf(w, region, null, goodId)];
        var order = new int[found.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (a, b) =>
        {
            int c = DecadeOf(found[a].P).CompareTo(DecadeOf(found[b].P));
            return c != 0 ? c : a.CompareTo(b);
        });
        var outp = new CostParts[found.Count];
        for (int i = 0; i < order.Length; i++) outp[i] = CostOf(w, region, found[order[i]], goodId);
        return outp;
        static int DecadeOf(Producer p) => p.DiscoveryRow is int row and >= 0 ? Catalog.Discoveries[row].Decade : 0;
    }

    /// <summary>レシピ 1 本の費用と販売価格（画面の選択財の欄・作者 2026-12-15）。採算（<see cref="ExplainUtilization"/>）と同じ側で読む＝
    /// 作り手の居る州の能力で重みを付けた mc（MineralSelfCost＋InputCostPerUnit）と市場価格（その州の局所の通貨）。能力が 0 の時は作り手の素の平均。</summary>
    public readonly record struct RecipeCost(string RecipeName, Input[] Inputs, double Mc, double Price, double Capacity, bool Open, string Key);

    /// <summary>自国でこの財を作るレシピごとの <see cref="RecipeCost"/>（倒産を除く・並びは <see cref="ExplainCostByRecipe"/> と同じ発見の年代順）。作り手が居なければ空。
    /// Key＝レシピの名前と投入の財の番号（記録の鍵・並びが入れ替わっても同じレシピは同じ鍵）。</summary>
    public static RecipeCost[] ExplainRecipeCosts(World w, int goodId)
    {
        var coef = w.Coef;
        var reps = new List<Producer>(2);
        var sums = new List<double[]>(2);   // [能力, 能力×mc, 能力×価格, 数, mc の和, 価格の和]
        var open = new List<bool>(2);
        foreach (var region in w.Regions)
        {
            if (goodId < 0 || goodId >= region.Markets.Length) continue;
            foreach (var s in region.Producers)
            {
                if (s.GoodId != goodId || s.Bankrupt) continue;
                int k = -1;
                for (int i = 0; i < reps.Count; i++) if (SameRecipe(reps[i], s)) { k = i; break; }
                if (k < 0) { reps.Add(s); sums.Add(new double[6]); open.Add(false); k = reps.Count - 1; }
                double mc = RecipeCostAt(w, region, s);
                double price = region.Markets[goodId].Price;
                var a = sums[k];
                a[0] += s.Capacity; a[1] += s.Capacity * mc; a[2] += s.Capacity * price; a[3] += 1; a[4] += mc; a[5] += price;
                if (Discovery.Gate(region, s) > TechGateClosed) open[k] = true;
            }
        }
        var order = new int[reps.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (x, y) =>
        {
            int c = DecadeOf(reps[x]).CompareTo(DecadeOf(reps[y]));
            return c != 0 ? c : x.CompareTo(y);
        });
        var outp = new RecipeCost[reps.Count];
        for (int i = 0; i < order.Length; i++)
        {
            int k = order[i];
            var a = sums[k];
            bool byCap = a[0] > Eps;
            double mc = byCap ? a[1] / a[0] : a[4] / a[3];
            double price = byCap ? a[2] / a[0] : a[5] / a[3];
            var r = reps[k];
            var key = new System.Text.StringBuilder(r.RecipeName);
            foreach (var inp in r.Inputs) key.Append('.').Append(inp.GoodId);
            outp[i] = new RecipeCost(r.RecipeName, r.Inputs.ToArray(), mc, price, a[0], open[k], key.ToString());
        }
        return outp;
        static int DecadeOf(Producer p) => p.DiscoveryRow is int row and >= 0 ? Catalog.Discoveries[row].Decade : 0;
    }

    /// <summary>1 つの州の 1 人の作り手の生産コスト（産出 1 単位・その州の局所の通貨）＝<see cref="ExplainRecipeCosts"/> と同じ 2 項（MineralSelfCost＋InputCostPerUnit・労働も入る）。
    /// 読み手＝生産のページの州別の工場の「生産コスト」の列（作者 2026-12-17「材料価格には現在採用レシピのコストを表示…原材料でも労働力コストが表示される」）。診断だけ＝本体の結果は変わらない。</summary>
    public static double RecipeCostAt(World w, Region region, Producer p)
        => EconomyStep.MineralSelfCost(p, region, w.Coef, w) + EconomyStep.InputCostPerUnit(p, region, region, w.Coef);

    private static bool SameRecipe(Producer a, Producer b)
    {
        if (!string.Equals(a.RecipeName, b.RecipeName, StringComparison.Ordinal)) return false;
        if (a.Inputs.Count != b.Inputs.Count) return false;
        for (int i = 0; i < a.Inputs.Count; i++) if (a.Inputs[i].GoodId != b.Inputs[i].GoodId) return false;
        return true;
    }

    private static CostParts CostOf(World w, Region region, (Region Home, Producer P)? found, int goodId)
    {
        var coef = w.Coef;
        double Price(int gid) => gid >= 0 && gid < region.Markets.Length ? region.Markets[gid].Price : 0.0;
        double Fill(int gid) => gid >= 0 && gid < region.Markets.Length ? PoliticalQuantities.Clamp01(region.Markets[gid].LastRation.Value) : 1.0;
        if (found is not { } f)
        {
            var def = goodId >= 0 && goodId < Catalog.Goods.Length ? Catalog.Goods[goodId].Inputs : Array.Empty<Input>();
            var rows = new CostItem[def.Length];
            double mat = 0;
            for (int i = 0; i < def.Length; i++)
            {
                double q = def[i].QtyPerOutput, up = Price(def[i].GoodId), am = q * up;
                rows[i] = new CostItem(def[i].GoodId, q, up, am, Catalog.IsLaborGood(def[i].GoodId), Fill(def[i].GoodId));
                mat += am;
            }
            return new CostParts(rows, mat, 0.0, 0.0, mat, false, "");
        }
        var (home, s) = f;
        var items = new CostItem[s.Inputs.Count];
        double material = 0, labor = 0;
        bool inRange = true;
        for (int i = 0; i < s.Inputs.Count; i++)
        {
            var inp = s.Inputs[i];
            double qty = inp.QtyPerOutput;   // (1750) c223se 電化の省人を消した＝名前どおりの量
            double unit = Price(inp.GoodId);
            double amount = qty * unit;
            bool lab = Catalog.IsLaborGood(inp.GoodId);
            items[i] = new CostItem(inp.GoodId, qty, unit, amount, lab, Fill(inp.GoodId));
            if (lab) labor += amount; else material += amount;
            if (inp.GoodId < 0 || inp.GoodId >= region.Markets.Length) inRange = false;
        }
        double own = EconomyStep.MineralSelfCost(s, region, coef, w);
        double mc = own + (inRange ? EconomyStep.InputCostPerUnit(s, home, region, coef) : material + labor);
        return new CostParts(items, material, labor, own, mc, true, s.RecipeName,
            Discovery.Gate(home, s) > TechGateClosed);   // 解禁か＝作れるかの式はエンジンの発見の門 1 本（生産の表と同じ）
    }


    public readonly record struct PopUseParts(double Total, double[] ByClass);

    public static PopUseParts ExplainPopConsumption(World w, int goodId)
    {
        double[] by = [];
        double total = 0;
        foreach (var region in w.Regions)
        {
            if (goodId < 0 || goodId >= region.Markets.Length) continue;
            if (region.Markets[goodId].PopBought is not { } pb) continue;
            if (pb.Length > by.Length) Array.Resize(ref by, pb.Length);
            for (int c = 0; c < pb.Length; c++) { by[c] += pb[c]; total += pb[c]; }
        }
        return new PopUseParts(total, by);
    }


    public readonly record struct UtilParts(
        double Capacity, double Output, double Utilization,
        double ProfitFactor, double InputFill, double MaterialFill, double InventoryAdjust, double Inertia, double MadeFill,
        int Producers, bool Valid,
        double Price = 0, double Cost = 0, double Stock = 0, double DesiredStock = 0)
    {
        public double Rebuilt => ProfitFactor * InputFill * InventoryAdjust * Inertia * MadeFill;   // (2102) c314lb 段〈その月の届いた比〉＝作った量÷計画
    }

    public static UtilParts ExplainUtilization(World w, int goodId)
    {
        var coef = w.Coef;
        double sCap = 0, sCapP = 0, sCapPF = 0, sTarget = 0, sOut = 0, sOutMat = 0, sMade = 0;
        double sCapPrice = 0, sCapCost = 0, stock = 0, desired = 0;   // 採算と在庫調整の元（画面が因果を書く・能力で重みを付けた価格と費用／作り手の居る州の在庫と望ましい在庫）
        int nProd = 0;
        foreach (var region in w.Regions)
        {
            if (goodId < 0 || goodId >= region.Markets.Length) continue;
            bool here = false;
            foreach (var s in region.Producers)
            {
                if (s.GoodId != goodId || s.Bankrupt) continue;
                nProd++;
                here = true;
                double mc = RecipeCostAt(w, region, s);
                double price = region.Markets[s.GoodId].Price;
                double profit = EconomyStep.ProfitFactor(s, price, mc, EconomyStep.InputCostPerUnit(s, region, region, coef), coef);
                double fill = s.LastInputFill;   // (2102) 時刻 C（月の締めの後）に読む＝その月の届いた比（計画が使ったのは前の月の比・ずれは慣性の段に吸われる）
                double invAdj = EconomyStep.InventoryAdjust(region, s.GoodId, coef);
                sCap += s.Capacity;
                sCapP += s.Capacity * profit;
                sCapPF += s.Capacity * profit * fill;
                sTarget += s.Capacity * profit * fill * invAdj;
                sOut += s.Output;
                sOutMat += s.Output * s.LastMaterialFill;
                sCapPrice += s.Capacity * price;
                sCapCost += s.Capacity * mc;
                sMade += s.MadeOutput;   // (2102) c314lb 作った量（計画×その月の届いた比）
            }
            if (here)
            {
                var im = region.Markets[goodId];
                stock += im.Stock;
                desired += coef.DesiredInventoryCover * im.LastDemand;   // EconomyStep.InventoryAdjust の望ましい在庫と同じ形
            }
        }
        double util = sCap > Eps ? sMade / sCap : 0.0;   // (2102) c314lb 稼働率＝作った量÷能力
        bool valid = sCap > Eps && sCapP > Eps && sCapPF > Eps && sTarget > Eps;
        return new UtilParts(
            Capacity: sCap,
            Output: sOut,
            Utilization: util,
            ProfitFactor: sCap > Eps ? sCapP / sCap : 0.0,
            InputFill: sCapP > Eps ? sCapPF / sCapP : 0.0,
            MaterialFill: sOut > Eps ? sOutMat / sOut : 1.0,
            InventoryAdjust: sCapPF > Eps ? sTarget / sCapPF : 0.0,
            Inertia: sTarget > Eps ? sOut / sTarget : 0.0,
            MadeFill: sOut > Eps ? sMade / sOut : 1.0,
            Producers: nProd,
            Valid: valid,
            Price: sCap > Eps ? sCapPrice / sCap : 0.0,
            Cost: sCap > Eps ? sCapCost / sCap : 0.0,
            Stock: stock,
            DesiredStock: desired);
    }



    public const double TechGateClosed = 0.001;

    public static bool[] UnavailableGoods(MultiNationSim sim, Coefficients coef)
    {
        int n = Catalog.Goods.Length;
        var produced = new double[n];
        var techOpen = new bool[n];
        foreach (var nat in sim.Nations)
        {
            var w = nat.World;
            var has = new bool[n];
            foreach (var region in w.Regions)
            {
                int mn = Math.Min(region.Markets.Length, n);
                for (int gi = 0; gi < mn; gi++) produced[gi] += region.Markets[gi].LastProduced;
                foreach (var s in region.Producers)
                {
                    int gi = s.GoodId;
                    if (gi < 0 || gi >= n) continue;
                    has[gi] = true;
                    if (Discovery.Gate(region, s) > TechGateClosed) techOpen[gi] = true;
                }
            }
            for (int gi = 0; gi < n; gi++)
                if (!has[gi]) { int row = Catalog.DiscoveryRowOf(gi, ""); if (row < 0 || Discovery.Known(w.Discovered, row)) techOpen[gi] = true; }
        }
        var res = new bool[n];
        for (int gi = 0; gi < n; gi++) res[gi] = !techOpen[gi] && !(produced[gi] > coef.TargetStockFloor);
        return res;
    }
}
