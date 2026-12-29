using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 svcprice_s（州×年×役務）と losswho_s（州×四半期×〈層か財〉）。段 0 だけ・本番の枝には入れない。設計 root1228_serviceprice.md 版 5 §8・§17。
// 〈またいだ月〉は、この線の式（採算が満ちる手前だけ先月の材料の届きを掛ける）で数える＝この線の無い木では意味を持たない。
// 盤面の値だけを数える（力学の値を書かない・乱数を引かない・本体の値段の歩の関数を呼ばない）。助走の月は数えない。
// このファイルは段 0 の 4 本の木で 1 字も違わない。違うのは呼ぶ所だけ：学校の予算の無い木は SvcEdu を呼ばないので、予算と縛られた月の列が 0 になる。
public static partial class Instruments
{
    static readonly int[] SvcGoods = [Catalog.EducationId, Catalog.HealthcareId, Catalog.AdminId, Catalog.InfrastructureId, Catalog.DomesticServiceId];

    sealed class SvcAcc
    {
        public readonly int[] Months = new int[SvcGoods.Length], Live = new int[SvcGoods.Length], High = new int[SvcGoods.Length], Bad = new int[SvcGoods.Length], Cross = new int[SvcGoods.Length], Over = new int[SvcGoods.Length], Tiny = new int[SvcGoods.Length], Half = new int[SvcGoods.Length], Twice = new int[SvcGoods.Length];
        // 先月の締めの値（年をまたいで持つ）：値段・欲しい量・先月の供給・作り手ごとの能力と材料の届き（並びは州の作り手の順）
        public readonly double[] LastPrice = new double[SvcGoods.Length], LastDemand = new double[SvcGoods.Length], LastRead = new double[SvcGoods.Length]; public readonly List<double>[] LastCap = System.Array.ConvertAll(SvcGoods, _ => new List<double>()), LastFill = System.Array.ConvertAll(SvcGoods, _ => new List<double>());
        public readonly double[] Demand = new double[SvcGoods.Length], Made = new double[SvcGoods.Length], Low = new double[SvcGoods.Length], Lo = new double[SvcGoods.Length], Hi = new double[SvcGoods.Length],
            Price = new double[SvcGoods.Length], Cost = new double[SvcGoods.Length], Able = new double[SvcGoods.Length], Stock = new double[SvcGoods.Length], OverDemand = new double[SvcGoods.Length], FillDemand = new double[SvcGoods.Length], Sold = new double[SvcGoods.Length];
        public World? Owner;   // 先月の締めの持ち主。替わった月は値段の数字が相場で書き直される＝〈またいだ月〉に数えない
        public double EduBudget, EduClaim, EduPaid, WaterLoss, WaterNeed, EngineerWater, EngineerAll; public int EduMonths, EduBound, EduFunded, EduBoundFunded, EduOver;
        public SvcAcc() => Reset();
        public void Reset()
        {
            foreach (var a in new[] { Months, Live, High, Bad, Cross, Over, Tiny, Half, Twice }) System.Array.Clear(a);
            foreach (var a in new[] { Demand, Made, Low, Price, Cost, Able, Stock, OverDemand, FillDemand, Sold }) System.Array.Clear(a);
            System.Array.Fill(Lo, double.MaxValue); System.Array.Clear(Hi);
            EduBudget = EduClaim = EduPaid = WaterLoss = WaterNeed = EngineerWater = EngineerAll = 0; EduMonths = EduBound = EduFunded = EduBoundFunded = EduOver = 0;
        }
    }
    sealed class LossAcc { public double Need; public readonly SortedDictionary<string, double> ByPop = new(System.StringComparer.Ordinal); public readonly double[] ByGood = new double[Catalog.Goods.Length]; }
    sealed class SvcSink { public System.IO.StreamWriter? Price, Loss; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, SvcAcc> SvcAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, LossAcc> LossAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, SvcSink> SvcSinks = new();

    static SvcAcc? Svc(World w, Region r) => Wants("svcprice_s") && !w.WarmupFrozen ? SvcAccs.GetValue(r, _ => new SvcAcc()) : null;
    static LossAcc? Loss(World w, Region r) => Wants("losswho_s") && !w.WarmupFrozen ? LossAccs.GetValue(r, _ => new LossAcc()) : null;

    /// <summary>学校の国費：請求（買いたい量×値段）と予算と、実際に払った額。</summary>
    internal static void SvcEdu(World w, Region r, double claim, double budget, double paid)
    {
        if (Svc(w, r) is not { } a) return;
        a.EduMonths++; a.EduClaim += claim; a.EduBudget += budget; a.EduPaid += paid;
        if (claim > budget) a.EduBound++;
        if (budget > 0) { a.EduFunded++; if (claim > budget) a.EduBoundFunded++; }   // 予算が正の月
        if (paid > budget * (1 + 1e-9)) a.EduOver++;   // 1 件でも在れば式の誤り
    }

    /// <summary>月の締めの、作り手の計画と売り買いの後：値段と費用と能力の並び、資本家の作り手の損。</summary>
    internal static void SvcMonth(World w, Region r)
    {
        if (Svc(w, r) is { } a)
        {
            bool sameOwner = ReferenceEquals(a.Owner, w); a.Owner = w;
            for (int i = 0; i < SvcGoods.Length; i++)
            {
                var m = r.Markets[SvcGoods[i]]; double able = 0, cost = double.MaxValue, plan = 0, above = 0, below = 0, filled = 0; int nth = 0; List<double> caps = a.LastCap[i], fills = a.LastFill[i];
                foreach (var s in r.Producers)
                {
                    if (s.GoodId != SvcGoods[i] || s.LaborPopIndex < 0) continue;
                    double cap = System.Math.Max(s.Capacity, 0.001 * s.Productivity * Discovery.Gate(r, s) * (s.GoodId == Catalog.DomesticServiceId ? w.Coef.DomesticServiceProductivity : 1));   // 1 人も居なければ 1 人分
                    if (!(cap > 0)) continue;
                    double c = s.MarginalCost * w.CostPriceLevel; foreach (var x in s.Inputs) c += x.QtyPerOutput * r.Markets[x.GoodId].Price;
                    // 先月の能力が、今月の値段のすぐ上とすぐ下（10 億分の 1）で出す量（採算＝費用で 0・費用の 1.5 倍で 1。満ちる手前は先月の材料の届きを掛ける＝1.5 倍の所に段が 1 つ在り、段の上で止まった月を丸めで数えないように、上と下を分ける）
                    if (nth < caps.Count) { above += Offer(caps[nth], fills[nth], m.Price * (1 + 1e-9), c); below += Offer(caps[nth], fills[nth], m.Price * (1 - 1e-9), c); caps[nth] = cap; fills[nth] = s.LastInputFill; } else { caps.Add(cap); fills.Add(s.LastInputFill); }
                    nth++; able += cap; filled += cap * s.LastInputFill; plan += s.Output; cost = System.Math.Min(cost, c);
                    if (SvcGoods[i] != Catalog.InfrastructureId) continue;
                    a.WaterLoss += System.Math.Max(0, s.LastCost - s.LastRevenue);
                    foreach (var x in s.Inputs) if (x.GoodId == Catalog.AdvLaborId) a.EngineerWater += x.QtyPerOutput * s.Output;
                }
                if (!double.IsFinite(m.Price) || !(m.Price > 0)) a.Bad[i]++;
                // 釣り合う値段をまたいだ月：上がったのに、その値段のすぐ下でも売り手の出す量が欲しい量を超える・下がったのに、その値段のすぐ上でも届かない（丸めの分 0.1% を許す）
                double d0 = a.LastDemand[i], p0 = a.LastPrice[i], over = System.Math.Max(above, a.LastRead[i]), under = System.Math.Max(below, a.LastRead[i]);
                if (sameOwner && d0 > 1e-6 && p0 > 0 && ((m.Price > p0 && under > d0 * 1.001) || (m.Price < p0 && over < d0 * 0.999))) a.Cross[i]++;
                // 注文の動き：先月の半分未満へ落ちた月（0 へ消えた月も）と、2 倍を超えた月（0 から戻った月も）
                if (sameOwner && d0 > 1e-9 && m.LastDemand < 0.5 * d0) a.Half[i]++;
                if (sameOwner && m.LastDemand > 1e-9 && m.LastDemand > 2 * d0) a.Twice[i]++;
                if (SvcGoods[i] == Catalog.InfrastructureId) foreach (var p in r.Pops) if (p.IsUrban) a.WaterNeed += w.Coef.InfraNeedPerUrban * p.Size;   // 都市の必要（国の注文は予算で縮む）
                a.LastPrice[i] = m.Price; a.LastDemand[i] = m.LastDemand; a.LastRead[i] = System.Math.Max(m.LastProduced, System.Math.Min(m.LastProduced + m.Stock, m.LastDemand));
                if (!(m.LastDemand > 1e-9)) continue;
                if (plan > 5 * m.LastDemand) { a.Over[i]++; a.OverDemand[i] += m.LastDemand; }
                if (m.Price < 1e-6) a.Tiny[i]++;
                if (able > 0) a.FillDemand[i] += m.LastDemand * filled / able;   // 材料の届き（能力の重み）×欲しい量
                a.Months[i]++; a.Demand[i] += m.LastDemand; a.Made[i] += m.LastProduced; a.Sold[i] += m.LastSold; a.Price[i] = m.Price; a.Able[i] = able / m.LastDemand; a.Stock[i] = m.Stock / m.LastDemand;
                if (m.Price < 0.3 * Catalog.RefPrices[SvcGoods[i]] * r.PriceLevel) a.Low[i] += m.LastDemand;
                if (!(cost < double.MaxValue) || !(cost > 0)) continue;
                a.Cost[i] = cost; double ratio = m.Price / cost;
                if (ratio > 2 && able >= m.LastDemand) a.High[i]++;
                if (m.Stock >= m.LastDemand) continue;   // 在庫が欲しい量以上の月の値段は動かない＝往復に数えない
                a.Live[i]++; a.Lo[i] = System.Math.Min(a.Lo[i], ratio); a.Hi[i] = System.Math.Max(a.Hi[i], ratio);
            }
            a.EngineerAll += r.Markets[Catalog.AdvLaborId].LastDemand;
        }
        if (Loss(w, r) is { } b)
            foreach (var s in r.Producers)
                if (s.OwnerPopIndex >= 0 && s.OwnerPopIndex == r.InvestorPopIndex && s.LastCost > s.LastRevenue) b.ByGood[s.GoodId] += s.LastCost - s.LastRevenue;
    }

    static double Offer(double capacity, double fill, double price, double cost)
    {
        double profit = System.Math.Clamp((price - cost) / (0.5 * cost), 0, 1);
        return capacity * profit * (profit < 1 ? fill : 1);
    }

    /// <summary>負になった貯蓄を信用で埋めた 1 件。</summary>
    internal static void LossWho(World w, Region r, Pop p, double need)
    {
        if (Loss(w, r) is not { } b) return;
        b.Need += need; b.ByPop[p.ClassName] = b.ByPop.GetValueOrDefault(p.ClassName) + need;
    }

    internal const string SvcHeaderText = "year\tnation\tregion\ttier\tgood\tmonths\tdemand\tmade\tlowPriceDemand\tpriceEnd\tcostEnd\tableOverDemandEnd\tstockOverDemandEnd\tliveMonths\tpriceOverCostMin\tpriceOverCostMax\thighMonths\tbadMonths\tcrossMonths\toverPlanMonths\teduMonths\teduBoundMonths\teduClaim\teduBudget\teduPaid\twaterLoss\tengineerWater\tengineerDemand\toverPlanDemand\tfillDemand\ttinyPriceMonths\teduFundedMonths\teduBoundFundedMonths\teduOverMonths\tsold\thalfMonths\ttwiceMonths\twaterNeed";
    internal const string LossHeaderText = "quarter\tyear\tnation\tregion\ttier\tkind\tkey\tamount";

    static void SvcPriceTable(MultiNationSim sim, ulong seed, int q)
    {
        if (sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        bool price = Wants("svcprice_s") && q % 4 == 3, loss = Wants("losswho_s");
        if (!price && !loss) return;
        var sk = SvcSinks.GetValue(sim, _ => new SvcSink()); string year = (1783 + q / 4).ToString(System.Globalization.CultureInfo.InvariantCulture), quarter = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (price && sk.Price is null) { sk.Price = Open("svcprice", seed); sk.Price.WriteLine(SvcHeaderText); }
        if (loss && sk.Loss is null) { sk.Loss = Open("losswho", seed); sk.Loss.WriteLine(LossHeaderText); }
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                string who = NameOf(n.World) + "\t" + r.Name + "\t" + r.Tier + "\t";
                if (price && SvcAccs.TryGetValue(r, out var a))
                {
                    for (int i = 0; i < SvcGoods.Length; i++)
                    {
                        if (a.Months[i] == 0 && a.Bad[i] == 0) continue;
                        bool edu = SvcGoods[i] == Catalog.EducationId, water = SvcGoods[i] == Catalog.InfrastructureId;
                        double[] v = [a.Months[i], a.Demand[i], a.Made[i], a.Low[i], a.Price[i], a.Cost[i], a.Able[i], a.Stock[i], a.Live[i], a.Live[i] > 0 ? a.Lo[i] : 0, a.Hi[i], a.High[i], a.Bad[i], a.Cross[i], a.Over[i],
                            edu ? a.EduMonths : 0, edu ? a.EduBound : 0, edu ? a.EduClaim : 0, edu ? a.EduBudget : 0, edu ? a.EduPaid : 0, water ? a.WaterLoss : 0, water ? a.EngineerWater : 0, water ? a.EngineerAll : 0, a.OverDemand[i], a.FillDemand[i], a.Tiny[i], edu ? a.EduFunded : 0, edu ? a.EduBoundFunded : 0, edu ? a.EduOver : 0, a.Sold[i], a.Half[i], a.Twice[i], water ? a.WaterNeed : 0];
                        sk.Price!.WriteLine(year + "\t" + who + Catalog.Goods[SvcGoods[i]].Name + "\t" + string.Join('\t', System.Array.ConvertAll(v, F)));
                    }
                    a.Reset();
                }
                if (loss && LossAccs.TryGetValue(r, out var b))
                {
                    if (b.Need > 0)
                    {   // 埋めた州だけ：層ごとの埋めた額と、資本家の作り手の財ごとの損
                        foreach (var (k, x) in b.ByPop) sk.Loss!.WriteLine(quarter + "\t" + year + "\t" + who + "pop\t" + k + "\t" + F(x));
                        for (int g = 0; g < b.ByGood.Length; g++) if (b.ByGood[g] > 0) sk.Loss!.WriteLine(quarter + "\t" + year + "\t" + who + "good\t" + Catalog.Goods[g].Name + "\t" + F(b.ByGood[g]));
                    }
                    b.Need = 0; b.ByPop.Clear(); System.Array.Clear(b.ByGood);
                }
            }
    }

    static void SvcPriceClose(MultiNationSim sim) { if (SvcSinks.TryGetValue(sim, out var sk)) { sk.Price?.Dispose(); sk.Loss?.Dispose(); sk.Price = sk.Loss = null; } }
}
