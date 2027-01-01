using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1826) c246rw 兵の給与の単価（<see cref="Military.RecruitWage"/>・<see cref="Military.RecruitPool"/>）＝募集の 2 階級（兵でない SoldierRecruitClassA・B）を
/// LaborPopIndex に持つ人力の労働の作り手の〈売れた量（産出×州の市場の LastSold÷LastProduced）×州の値段〉の和÷働き盛り（徴兵の手当は頭数）。
/// 事前登録 measurements/m1826_20261213_prereg_rw.txt [6] の G1〜G4。盤面＝仏の双子（1 四半期の後）の首都を試験の中で置く。
/// 旧の式（所得の欄 EarnedPerMonth を読む）は G1・G2・G4 で赤。突然変異の表は measurements/m1826_mut/。</summary>
public class RecruitWageLaborPriceTests
{
    static Simulation France() { var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1); return sim; }

    static bool Recruit(Pop p, Coefficients c) => !p.IsSoldier && (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB);

    /// <summary>試験の手の和（エンジンの関数を呼ばない）：州の人力の労働（労働力・農業労働力・レシピ名が空・投入なし・倒産でない）の作り手のうち
    /// LaborPopIndex が兵でない募集の 2 階級の POP の物の 売れた量×州の値段 の和。売れた量＝産出×州の市場の LastSold÷LastProduced（LastProduced が 0 なら 0）。</summary>
    internal static double HandBill(Region r, Coefficients c)
    {
        double bill = 0;
        foreach (var s in r.Producers)
        {
            bool labor = s.GoodId == Catalog.LaborId || s.GoodId == Catalog.FarmLaborId;
            if (!labor || s.Bankrupt || s.RecipeName != "" || s.Inputs.Count > 0) continue;
            if (s.LaborPopIndex < 0 || s.LaborPopIndex >= r.Pops.Count || !Recruit(r.Pops[s.LaborPopIndex], c)) continue;
            var m = r.Markets[s.GoodId];
            double q = m.LastProduced > 1e-12 ? s.Output * m.LastSold / m.LastProduced : 0;
            if (q > 0 && m.Price > 0) bill += q * m.Price;
        }
        return bill;
    }

    /// <summary>試験の手の和：州の兵でない募集の 2 階級の POP の働き盛り（16〜59 歳）の和と頭数の和。</summary>
    internal static (double Adults, double Heads) HandPool(Region r, Coefficients c)
    {
        double a = 0, h = 0;
        foreach (var p in r.Pops) if (Recruit(p, c)) { a += p.Size * p.AgeShare(16, 60); h += p.Size; }
        return (a, h);
    }

    internal const double Need = 1.10;   // 1 人の 1 か月の主食の必要＝goods.json の主食 5 財の和（0.55＋0.20＋0.25＋0.06＋0.04）

    /// <summary>試験の手の安い食の単価：食の財を買い値（値段×（1＋商人の取り分））の安い順に、必要×人口−先月の自給の量 まで、在庫（今月の傷みを引いた後）＋先月の産出から詰めた平均。先月がまだ無い州（誰の食の必要も数えられていない＝開幕と、取ったばかりの州）は 0。</summary>
    internal static double HandFoodUnit(Region r, Coefficients c)
    {
        if (r.Pops.All(p => !(p.FoodNeed > 0))) return 0;
        double bp(Good g) => System.Math.Max(r.Markets[g.Id].Price, 1e-9) * (r.MerchantPopIndex >= 0 ? 1.0 + c.MerchantMargin : 1.0);
        var foods = r.Goods.Where(g => g.Nutrition > 0 && g.BaseNeed > 0 && (Catalog.DefaultDiscoveryRowOf(g.Id) < 0 || r.Discovered[Catalog.DefaultDiscoveryRowOf(g.Id)])).OrderBy(bp).ToArray();
        int farm = r.Producers.FirstOrDefault(s => s.GoodId == Catalog.FarmLaborId && s.RecipeName.Length == 0 && s.Inputs.Count == 0 && !s.Bankrupt)?.LaborPopIndex ?? -1;
        double self = farm >= 0 && r.Pops[farm].FoodNeed > 1e-9 ? System.Math.Min(1.0, r.LastSubsistenceOutput / r.Pops[farm].FoodNeed) : 0;   // 農家が先月、自分の畑で食べた割合
        double want = Need * r.Pops.Select((p, i) => p.Size * (i == farm ? 1.0 - self : 1.0)).Sum(), rest = want, cost = 0;
        foreach (var g in foods)
        {
            double q = System.Math.Min(rest, System.Math.Max(0, r.Markets[g.Id].Stock * (1.0 - g.WearRatePerMonth) + r.Markets[g.Id].LastProduced));
            if (q > 0) { cost += q * bp(g); rest -= q; }
        }
        return want - rest > 0 ? cost / (want - rest) : bp(foods[0]);
    }

    /// <summary>兵 1 人の食の費用（1 人の必要×州の安い食の単価）。</summary>
    internal static double HandFood(Region r, Coefficients c) => Need * HandFoodUnit(r, c);

    /// <summary>試験の手の単価（規定の給与＝働き盛り 1 人あたり・keep＝頭数あたり）＝食の費用＋賃金が（自分の畑で足りない分の）食を買った後に残す分。</summary>
    internal static double HandUnit(Region r, Coefficients c, bool keep)
    {
        var (a, h) = HandPool(r, c);
        double d = keep ? h : a, wage = d > 1e-9 ? HandBill(r, c) / d : 0, food = HandFood(r, c), own = h > 1e-9 ? r.LastSubsistenceOutput / h * HandFoodUnit(r, c) : 0;
        return food + System.Math.Max(0, wage - (food - own));
    }

    /// <summary>食の盤面を置く：全ての食の財の在庫を余らせ、1 人の食の費用がちょうど perHead になる値段にし、募集の 2 階級の食の selfShare を自分の畑の分にする（1＝賃金で食を買わない＝給与は賃金＋食の費用）。</summary>
    internal static void PlaceFood(Region r, Coefficients c, double perHead, double selfShare = 1.0)
    {
        foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Price = perHead / Need / (r.MerchantPopIndex >= 0 ? 1.0 + c.MerchantMargin : 1.0); r.Markets[g.Id].Stock = 1e9; }
        r.LastSubsistenceOutput = selfShare * Need * HandPool(r, c).Heads;
    }

    static double RecruitEarned(Region r, Coefficients c)
    {
        double e = 0;
        foreach (var p in r.Pops) if (Recruit(p, c)) e += System.Math.Max(0, p.EarnedPerMonth.Value);
        return e;
    }

    [Fact]
    public void G1_港の払いの形の一度きりの移しは兵の給与の単価を動かさない()
    {
        var w = France().World; var c = w.Coef; var r = w.Region;
        double u0 = Military.RecruitWage(r, c, w), k0 = Military.RecruitWage(r, c, w, keep: true);
        double e0 = RecruitEarned(r, c);
        Assert.True(u0 > 0 && k0 > 0 && e0 > 0, $"前提が崩れた：単価 {u0}・手当 {k0}・母数の所得 {e0}");
        double paid = InternationalMarket.PaySales((null, null), r, Catalog.LaborId, 20.0 * e0, w);
        double e1 = RecruitEarned(r, c);
        Assert.True(paid > 0 && e1 >= 3.0 * e0, $"前提が崩れた：移しが募集の POP の所得に乗らない（払い {paid}・所得 {e0} → {e1}）＝旧の式なら単価が跳ねる盤面でない");
        Assert.Equal(u0, Military.RecruitWage(r, c, w));
        Assert.Equal(k0, Military.RecruitWage(r, c, w, keep: true));
    }

    [Fact]
    public void G2_州の労働の値段が2倍なら兵の給与の単価の代金の分が2倍()
    {
        var w = France().World; var c = w.Coef; var r = w.Region; PlaceFood(r, c, 0.3);
        double u0 = Military.RecruitWage(r, c, w), k0 = Military.RecruitWage(r, c, w, keep: true);
        Assert.True(u0 > 0 && k0 > 0, $"前提が崩れた：単価 {u0}・手当 {k0}");
        r.Markets[Catalog.LaborId].Price *= 2.0;
        r.Markets[Catalog.FarmLaborId].Price *= 2.0;
        double u1 = Military.RecruitWage(r, c, w), k1 = Military.RecruitWage(r, c, w, keep: true);
        double s = HandFood(r, c); u0 -= s; k0 -= s; u1 -= s; k1 -= s;   // (2199) 食の分は労働の値段で動かない＝引いた残りが代金の分
        Assert.True(System.Math.Abs(u1 / u0 - 2.0) <= 1e-12, $"値段を 2 倍にして単価の比 {u1 / u0:R}（2 でない）");
        Assert.True(System.Math.Abs(k1 / k0 - 2.0) <= 1e-12, $"値段を 2 倍にして手当の比 {k1 / k0:R}（2 でない）");
    }

    [Fact]
    public void G3_人力でない労働の作り手の産出は兵の給与の単価に入らない()
    {
        var w = France().World; var c = w.Coef; var r = w.Region;
        int worker = -1, owner = r.InvestorPopIndex >= 0 ? r.InvestorPopIndex : 0;
        for (int i = 0; i < r.Pops.Count; i++) if (!r.Pops[i].IsSoldier && r.Pops[i].ClassId == c.SoldierRecruitClassB && r.Pops[i].Size > 1) { worker = i; break; }
        Assert.True(worker >= 0, "前提が崩れた：首都に都市労働者が居ない");
        double human = 0;
        foreach (var s in r.Producers) if (s.GoodId == Catalog.LaborId && s.RecipeName == "" && s.Inputs.Count == 0) human += s.Output;
        Assert.True(human > 0, $"前提が崩れた：首都の人力の労働の産出 {human}");
        double u0 = Military.RecruitWage(r, c, w), k0 = Military.RecruitWage(r, c, w, keep: true);
        Assert.True(u0 > 0, $"前提が崩れた：単価 {u0}");
        var engine = new Producer { GoodId = Catalog.LaborId, RecipeName = "c246rw の試験の畜力", LaborPopIndex = worker, OwnerPopIndex = owner, Capacity = 10.0 * human };
        engine.Inputs.Add(new Input(Catalog.FarmLaborId, 1.0));
        engine.Output = 10.0 * human;
        r.Producers.Add(engine);
        Assert.True(engine.Output > 0, "前提が崩れた：足した作り手の産出が 0");
        Assert.Equal(u0, Military.RecruitWage(r, c, w));
        Assert.Equal(k0, Military.RecruitWage(r, c, w, keep: true));
    }

    [Fact]
    public void G4_請求の単価と兵が実際に受け取る給与が同じ単価で揃う()
    {
        var sim = France(); var w = sim.World; var c = w.Coef;
        w.ConscriptionLaw = ConscriptionLaw.Volunteer; w.Policy.ConscriptionLaw = ConscriptionLaw.Volunteer;
        c.MilitaryEnvelopeShare = new Share(1e9); c.MilitaryCadrePayRatio = 0.0;   // 給与の充足 1・幹部の給与 0（MilitaryTests の請求の番人の型）
        c.MaxSoldierFraction = new Share(1e-12);
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();   // 30日目の日次（役務と労働の値段の歩）まで＝月の決算の請求の直前（賃金は月末の日に動く・財の値段は前の月の終わりに歩いた物〔(2438)〕）
        var unit = new double[w.Regions.Count]; var size = new double[w.Regions.Count];
        for (int i = 0; i < w.Regions.Count; i++)
        {
            var r = w.Regions[i];
            if (r.SoldierPopIndex < 0) continue;
            size[i] = r.Pops[r.SoldierPopIndex].Size;
            unit[i] = HandUnit(r, c, keep: false);
        }
        sim.StepDayClose(); w.FlushLog();   // 30日目の締め＝月の決算（請求→決済）
        double pr = w.FiscalFundingRatio.Value;
        int n = 0; double lo = double.MaxValue, hi = 0;
        for (int i = 0; i < w.Regions.Count; i++)
        {
            var r = w.Regions[i];
            if (r.SoldierPopIndex < 0 || !(size[i] > 1) || !(unit[i] > 0)) continue;
            double got = r.Pops[r.SoldierPopIndex].EarnedPerMonth.Value / (size[i] * unit[i]);
            lo = System.Math.Min(lo, got); hi = System.Math.Max(hi, got); n++;
            Assert.True(System.Math.Abs(got - pr) <= 1e-9 * pr, $"州 {r.Name}：兵 1 人の受け取り÷手の単価 {got:R} ≠ 支払い率 {pr:R}");
        }
        Assert.True(n >= 2, $"前提が崩れた：兵の居る州が {n}");
        Assert.True(hi / lo - 1 <= 1e-9, $"州ごとの受け取り÷手の単価がそろわない（{lo:R}〜{hi:R}）");
    }
}
