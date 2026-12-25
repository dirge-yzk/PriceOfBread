using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を作らない（出力の口は ConditionalWeakTable だけ）。〔履歴 InstrumentsSubst.cs#1〕
public static partial class Instruments
{
    /// <summary>
    /// 〔履歴 InstrumentsSubst.cs#2〕
    /// </summary>
    internal const double SubstCalibration = 0.89;
    /// <summary>
    /// 国のデータから生産性を導く式の分母。〔履歴 InstrumentsSubst.cs#3〕
    /// </summary>
    internal const double SubstD1Ref = 0.866;

    internal const string SubstHeaderText = "quarter\tyear\tnation\tregion\ttier\tsubPopK\tsubRateWeighted\t"
        + "farmCapPerMonth\tfarmSoldPerMonth\tfarmProducedPerMonth\tsoldOverCap\tunsoldD1Share\tunsoldD2Share\tproducedZeroFlag\t"
        + "stapleNeedPerCapita\tengineSubOutputPerMonth\tnominalSubPerMonth\tproductivityFromDataPerCapita\t"
        + "derivedD1PerMonth\tderivedD2PerMonth\tderivedD1OverNominal\tderivedD2OverNominal\tderivedD1OverEngine\tderivedD2OverEngine\t"
        + "pollClaimPerMonth\tincomeTaxUpperPerMonth\trentToOthersPerMonth\trentToFarmersPerMonth\t"
        + "stapleNeedWeightedPrice\tstapleNeedValuePerMonth\tmarketShareOfNeed\tobligationOverMarketNeed\t"
        + SubstSsHeaderText + "\t" + SubstHlHeaderText;

    sealed class SubstSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, SubstSink> SubstSinks = new();

    /// <summary>D1（純関数）＝能力の基準の売れ残り＝clamp01(1−売れた÷能力)。能力が 0 以下なら nan。</summary>
    internal static double SubstD1(double sold, double cap) => cap > 0 ? System.Math.Clamp(1.0 - sold / cap, 0.0, 1.0) : double.NaN;

    /// <summary>D2（純関数）＝産出の基準の売れ残り＝clamp01(1−売れた÷産出)。産出が 1e-9 以下なら 0（今の失業の式の Eps の枝と同じ）。</summary>
    internal static double SubstD2(double sold, double produced) => produced > 1e-9 ? System.Math.Clamp(1.0 - sold / produced, 0.0, 1.0) : 0.0;

    /// <summary>導いた自給の量（純関数）＝売れ残りの割合×生産性（1 人あたり月）×担い手の人数。</summary>
    internal static double SubstDerived(double unsoldShare, double productivityPerCapita, double subPop) => unsoldShare * productivityPerCapita * subPop;

    /// <summary>割り算（純関数）：分母が 0 以下なら nan。</summary>
    static double SubstDiv(double a, double b) => b > 0 ? a / b : double.NaN;

    /// <summary>四半期の末（<see cref="Quarter"/>）：全ての国の全ての州の行を書く。</summary>
    static void SubstTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Subst) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!Wants("subst_s")) return;   // subst_s〔履歴 InstrumentsSubst.cs#4〕
        var sk = SubstSinks.GetValue(sim, _ => new SubstSink());
        sk.W ??= Open("subst", seed);
        if (!sk.Header) { sk.W.WriteLine(SubstHeaderText); sk.Header = true; }
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        // 主食の名目の必要量（Catalog の BaseNeed の和）は試合の中で変わらない＝1 回だけ数える
        double stapleNeed = 0;
        foreach (var gd in Catalog.Goods) if (gd.Tier == GoodTier.Staple) stapleNeed += gd.BaseNeed;
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nation = NameOf(w);
            var c = w.Coef;
            double pollLevel = w.PollTax, taxRate = w.TaxRate.Value;
            foreach (var r in w.Regions)
            {
                // 農業労働の売り手（人力）：財＝農業労働力・レシピ名が空・投入が空・倒産でない。能力は Capacity＞0 の和（labor_s の LwGood と同じ読み方・エンジンの関数は呼ばない）
                int lp = -1; double cap = 0;
                foreach (var s in r.Producers)
                {
                    if (s.GoodId != Catalog.FarmLaborId || s.RecipeName.Length != 0 || s.Inputs.Count != 0 || s.Bankrupt) continue;
                    if (lp < 0) lp = s.LaborPopIndex;
                    if (s.Capacity > 0) cap += s.Capacity;
                }
                double sold = 0, produced = 0;
                if (lp >= 0 && Catalog.FarmLaborId < r.Markets.Length) { var fm = r.Markets[Catalog.FarmLaborId]; sold = fm.LastSold; produced = fm.LastProduced; }
                // 自給の担い手（Subsistence＞0）とそれ以外の POP
                double subPop = 0, subWeighted = 0, poll = 0, incTax = 0, rentOthers = 0, rentFarmers = 0;
                foreach (var p in r.Pops)
                {
                    double rent = System.Math.Max(0, p.LandRentPerMonth.Value);
                    if (p.SubsistenceShare > 0)   // SubsistenceBasis〔履歴 InstrumentsSubst.cs#5〕(2104) c315ss 自給の担い手＝その月の割合 α＞0 の層（農家の層）
                    {
                        subPop += p.Size; subWeighted += p.Size * p.SubsistenceShare; rentFarmers += rent;
                        if (pollLevel > 1e-9 && !p.Closed && !p.IsSoldier && p.ClassId != PopClass.Criminal) poll += (c.PollTaxRate * w.CostPriceLevel) * pollLevel * p.Size;
                        incTax += taxRate * System.Math.Max(0, p.LastEarnedPerMonth.Value);
                    }
                    else rentOthers += rent;
                }
                if (!(subPop > 0) && lp < 0) continue;
                double subRate = subPop > 0 ? subWeighted / subPop : 0.0;
                double d1 = SubstD1(sold, cap), d2 = SubstD2(sold, produced);
                double nominal = subWeighted * stapleNeed;   // Σ Size×Subsistence×主食の名目の必要量（収穫係数 1・補正なし）
                double prodFromData = subRate * stapleNeed / SubstD1Ref;
                double dd1 = SubstDerived(d1, SubstCalibration, subPop), dd2 = SubstDerived(d2, SubstCalibration, subPop);
                // 主食の必要量で重み付けた州の値段
                double pw = 0, pn = 0; int ng = System.Math.Min(r.Markets.Length, Catalog.Goods.Length);
                for (int g = 0; g < ng; g++)
                    if (Catalog.Goods[g].Tier == GoodTier.Staple) { pw += Catalog.Goods[g].BaseNeed * r.Markets[g].Price; pn += Catalog.Goods[g].BaseNeed; }
                double stapleP = pn > 0 ? pw / pn : double.NaN;
                double needValue = subPop * stapleNeed * stapleP;
                double marketShare = 1.0 - subRate;
                double engineSub = r.LastSubsistenceOutput;
                var cols = new List<string>(40)
                {
                    I(q), I(w.Year), nation, r.Name, r.Tier.ToString(), F(subPop), F(subRate),
                    F(cap), F(sold), F(produced), F(cap > 0 ? sold / cap : double.NaN), F(d1), F(d2), I(produced <= 1e-9 ? 1 : 0),
                    F(stapleNeed), F(engineSub), F(nominal), F(prodFromData),
                    F(dd1), F(dd2), F(SubstDiv(dd1, nominal)), F(SubstDiv(dd2, nominal)), F(SubstDiv(dd1, engineSub)), F(SubstDiv(dd2, engineSub)),
                    F(poll), F(incTax), F(rentOthers), F(rentFarmers),
                    F(stapleP), F(needValue), F(marketShare), F(SubstDiv(poll + incTax + rentOthers, marketShare * needValue)),
                };
                SubstSsColumns(w, r, cols);   // SubstS2Columns〔履歴 InstrumentsSubst.cs#6〕・(2104) c315ss 段 2 と段 3-0 の列を自給を先にの列 ss* へ（読むだけ）
                SubstHlColumns(r, lp, cols);   // (1838) c249hl λ の流れの列（右端・読むだけ）
                sk.W.WriteLine(string.Join('\t', cols));
            }
        }
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void SubstClose(MultiNationSim sim)
    {
        if (!Tg.Subst) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (SubstSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }

    // 〔履歴 InstrumentsSubst.cs#7〕〔履歴 InstrumentsSubst.cs#8〕（自給の段 2 の焼きの列 s2*・月の頭の撮り SubstMonthHead・段 3-0 の列 s3* は (2104) c315ss で消した＝割合の基準 ρ が消えた）

    /// <summary>(2104) c315ss 自給を先に（台帳 A114）の列 ss*（subst_s の λ の列の前・読むだけ）。計器は自分で農家の層（人の農業労働を売る最初の倒産でない行の層）・
    /// 作物の行と眠りの述語（零の状態かつ発見の門 0）・製法の投入 1 つの鎖・需要の門・土地の逓減を組む＝エンジンの自給の関数を呼ばない。
    /// エンジンから読むのは結果の欄（層の SubsistenceShare・州の LastSubsistenceOutput・行の Output と Capacity）だけ。値は四半期の末＝その四半期の最後の月。
    /// ssNeedInst＝N＝E×S（四半期の末の人数）・ssLstarInst＝Σ N_j′×(q_j＋c_j×ĥ)・ssEatenInst＝α×ĥ×ssFoodNeedEngine（E_k＝0 なら 0・人数は月の後に動くので必要はその月の層の主食の必要 FoodNeed を読む）・ssSurplusInst＝Σ α×N_j′×(h−ĥ)×y_j・
    /// ssOverlap＝農家の層の人の農業労働の行で産出が能力（取った後）を超えた量の和・ssFarmCapAfter＝同じ行の能力の和・
    /// ssLandInst＝計器が四半期の末の村の人数で組んだ土地の逓減（(2104) 追記 2：1 の行だけが G1b と G1c の母集合＝エンジンと同じ ĥ）。</summary>
    internal const string SubstSsHeaderText = "ssFarmerSize\tssNeedInst\tssLstarInst\tssHhat\tssH\tssAlpha\tssEatenEngine\tssEatenInst\tssSurplusInst\tssOverlap\tssFarmCapAfter\tssFoodNeedEngine\tssLandInst";

    static void SubstSsColumns(World w, Region r, List<string> cols)
    {
        int nm = r.Markets.Length;
        int fi = -1;
        foreach (var s in r.Producers)
            if (fi < 0 && s.GoodId == Catalog.FarmLaborId && s.RecipeName.Length == 0 && s.Inputs.Count == 0 && !s.Bankrupt) fi = s.LaborPopIndex;
        Pop? fp = fi >= 0 && fi < r.Pops.Count ? r.Pops[fi] : null;
        var live = new bool[nm];
        foreach (var s in r.Producers)
        {
            if (s.GoodId < 0 || s.GoodId >= nm) continue;
            bool zero = s.Scale == 0 && s.Output == 0 && !s.Bankrupt && s.BuiltScale <= 1e-9 && s.ConstructionLeft <= 0 && s.SiteRow < 0
                && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].Tier != GoodTier.Service;
            if (!(zero && Discovery.Gate(r, s) == 0)) live[s.GoodId] = true;
        }
        var gate = new double[nm];
        Discovery.GoodGates(r, gate, nm, w.WorldDiscovered ?? r.Discovered);
        double rural = 0;
        foreach (var p in r.Pops) if (!p.IsUrban) rural += p.Size;
        double land = Territory.LandFactor(r, rural, w.Coef);   // 四半期の末の村の人数で組む土地の逓減（エンジンは Run の時の人数＝1 未満の行は人数の動きで ĥ がずれる）
        double h = r.HarvestFactor * r.WeatherBandFactor * land;
        double hs = double.IsFinite(h) ? System.Math.Max(0.0, h) : 1.0, hh = System.Math.Min(hs, 1.0);
        double size = fp?.Size ?? 0.0, alpha = fp?.SubsistenceShare ?? 0.0;
        double eAll = 0, eK = 0;
        var crop = new int[nm]; var yy = new double[nm]; var qq = new double[nm]; var cc = new double[nm];
        foreach (var gd in Catalog.Goods)
        {
            if (gd.Tier != GoodTier.Staple || gd.Id >= nm) continue;
            int g = gd.Id; double y = 1.0, conv = 0.0;
            for (int i = 0; i < Catalog.Goods.Length && Catalog.Goods[g].Inputs.Length == 1; i++)
            {
                conv += Catalog.LaborPerOutputOf(g) * y;
                y *= Catalog.Goods[g].Inputs[0].QtyPerOutput; g = Catalog.Goods[g].Inputs[0].GoodId;
            }
            crop[gd.Id] = g; yy[gd.Id] = y; qq[gd.Id] = Catalog.FarmLaborPerOutputOf(g) * y; cc[gd.Id] = conv;
            double e = gd.BaseNeed * gate[gd.Id];
            eAll += e; if (g < nm && live[g]) eK += e;
        }
        double lStar = 0, surplus = 0;
        if (eK > 0)
            foreach (var gd in Catalog.Goods)
            {
                if (gd.Tier != GoodTier.Staple || gd.Id >= nm || !(crop[gd.Id] < nm && live[crop[gd.Id]])) continue;
                double nj = gd.BaseNeed * gate[gd.Id] * (eAll / eK) * size;
                lStar += nj * (qq[gd.Id] + cc[gd.Id] * hh);
                surplus += alpha * nj * (hs - hh) * yy[gd.Id];
            }
        double need = eAll * size;
        double foodNeed = fp?.FoodNeed ?? 0.0;   // その月の層の主食の必要（Run の時の人数×需要の門つきの必要の和・結果の欄）
        double eaten = eK > 0 ? alpha * hh * foodNeed : 0.0;
        double overlap = 0, capAfter = 0;
        if (fp is not null)
            foreach (var s in r.Producers)
            {
                if (s.GoodId != Catalog.FarmLaborId || s.RecipeName.Length != 0 || s.Inputs.Count != 0 || s.Bankrupt || s.LaborPopIndex != fi) continue;
                capAfter += s.Capacity; overlap += System.Math.Max(0.0, s.Output - s.Capacity);
            }
        cols.Add(F(size)); cols.Add(F(need)); cols.Add(F(lStar)); cols.Add(F(hh)); cols.Add(F(hs)); cols.Add(F(alpha));
        cols.Add(F(r.LastSubsistenceOutput)); cols.Add(F(eaten)); cols.Add(F(surplus)); cols.Add(F(overlap)); cols.Add(F(capAfter)); cols.Add(F(foodNeed)); cols.Add(F(land));
    }

    /// <summary>(1838) c249hl λ の流れの列（subst_s の右端）：層 2 つ（hlFarm＝農の労働の売り手の POP・hlAll＝州の全ての POP の人数の重み付きの平均）×3 列。
    /// FlowOverStock＝b_λ÷b・LamOld＝旧の式の λ（b で）・LamNew＝新の式の λ（b_λ で）。b＝四半期末の蓄え（次の月の頭の b）・稼ぎ＝その月の EarnedPerMonth（次の月の頭で写る）。</summary>
    internal const string SubstHlHeaderText = "hlFarmFlowOverStock\thlFarmLamOld\thlFarmLamNew\thlAllFlowOverStock\thlAllLamOld\thlAllLamNew";

    /// <summary>1 POP の旧と新の λ と b_λ÷b（計器が盤面から書き下す・エンジンの StapleLamBudget・GenerationalMix を呼ばない）。
    /// C_pref＝Σ主食 BaseNeed×人数×max(0,1−SubsistenceShare)×値・C_min＝その必要の量×在庫のある主食の最も安い値（習慣・買い手の楔・需要の門・在庫で詰める単価は読まない近似）。
    /// r＝EnteringAdultsMonthly÷(AgeShare(大人)＋EnteringAdultsMonthly)。b≦0 は比が nan。</summary>
    internal static (double Ratio, double LamOld, double LamNew) SubstHlPop(Region r, Pop p)
    {
        double need = 0, cPref = 0, pMin = double.PositiveInfinity; int ng = System.Math.Min(r.Markets.Length, Catalog.Goods.Length);
        for (int g = 0; g < ng; g++)
        {
            var gd = Catalog.Goods[g];
            if (gd.Tier != GoodTier.Staple) continue;
            double q = gd.BaseNeed * p.Size * System.Math.Max(0.0, 1.0 - p.SubsistenceShare);
            double px = r.Markets[g].Price;
            need += q; cPref += q * px;
            if (r.Markets[g].Stock > 0 && px < pMin) pMin = px;
        }
        double cMin = need * pMin, b = System.Math.Max(0.0, p.Savings.Value), e = System.Math.Max(0.0, p.EarnedPerMonth.Value);
        double ein = p.EnteringAdultsMonthly(), ad = p.AgeShare(Pop.Layout.AdultAge, double.PositiveInfinity);
        double rr = ad + ein > 0 ? ein / (ad + ein) : 0.0;
        double flow = e + b * rr; if (!(flow > 0)) flow = 0; if (flow > b) flow = b;
        bool open = need > 0 && pMin < double.PositiveInfinity && cPref > cMin;
        double lo = open ? System.Math.Clamp((b - cMin) / (cPref - cMin), 0.0, 1.0) : 1.0;
        double ln = open ? System.Math.Clamp((flow - cMin) / (cPref - cMin), 0.0, 1.0) : 1.0;
        return (b > 0 ? flow / b : double.NaN, lo, ln);
    }

    static void SubstHlColumns(Region r, int lp, List<string> cols)
    {
        if (lp >= 0 && lp < r.Pops.Count && r.Pops[lp].Size > 0)
        {
            var (fr, fo, fn) = SubstHlPop(r, r.Pops[lp]);
            cols.Add(F(fr)); cols.Add(F(fo)); cols.Add(F(fn));
        }
        else { cols.Add(F(double.NaN)); cols.Add(F(double.NaN)); cols.Add(F(double.NaN)); }
        double s = 0, sr = 0, sRatio = 0, so = 0, sn = 0;
        foreach (var p in r.Pops)
        {
            if (!(p.Size > 0)) continue;
            var (ar, ao, an) = SubstHlPop(r, p);
            s += p.Size; so += p.Size * ao; sn += p.Size * an;
            if (!double.IsNaN(ar)) { sr += p.Size; sRatio += p.Size * ar; }
        }
        cols.Add(F(sr > 0 ? sRatio / sr : double.NaN)); cols.Add(F(s > 0 ? so / s : double.NaN)); cols.Add(F(s > 0 ? sn / s : double.NaN));
    }
}
