using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>自給で食べた分の値＝食べた量×州の安い食の単価（籠の食を買い値の安い順に、州の市場の必要の和まで詰めた費用÷詰めた量）。
/// 財ごとの市場の値段は読まない＝誰も買わない財の張り付いた値段が、農民の自給の値と兵の食の分に入らない（不具合 B111）。
/// 盤面は英国の開幕の単一の州。期待は手の算術（買い値＝値段×（1＋商人の取り分））＝エンジンの単価の関数を呼ばない。</summary>
public class SelfValueCheapFoodTests
{
    static readonly int[] St = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly double[] Need = [0.55, 0.20, 0.25, 0.06, 0.04];   // goods.json の主食 5 財の基礎の必要量
    static readonly double[] Price = [1.5, 1.6, 0.4, 0.7, 0.8];       // 野菜が最も安く、次がじゃがいも

    static double PriceOf(int good) => Price[Array.IndexOf(St, good)];
    static double NeedOf(int good) => Need[Array.IndexOf(St, good)];

    /// <summary>1 か月だけ消費を回す。setup は値段と在庫を置いた後に盤面を変える。</summary>
    static (World W, Region R, Pop Farmer) Month(Action<Region>? setup = null, bool[]? worldKnows = null)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var r = w.Region;
        r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0;
        foreach (var p in r.Pops) p.SetSavings(1e12);
        foreach (var g in r.Goods) if (g.Nutrition > 0) r.Markets[g.Id].Price = 5.0;   // 肉は籠の高い側へ
        for (int i = 0; i < St.Length; i++) { r.Markets[St[i]].Price = Price[i]; r.Markets[St[i]].Stock = 1e9; }
        setup?.Invoke(r); w.WorldDiscovered = worldKnows;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        return (w, r, r.Pops.First(p => p.SubsistenceShare > 0));
    }

    static double Bp(World w, Region r, double price) => price * (r.MerchantPopIndex >= 0 ? 1.0 + w.Coef.MerchantMargin : 1.0);

    static void Rel(double expect, double got, double tol, string what)
        => Assert.True(expect > 0 && Math.Abs(got - expect) <= tol * expect, $"{what}：期待 {expect:R}・実際 {got:R}");

    [Fact]
    public void パンだけ値段を50倍にしても_自給の値と兵の食の分は動かない()
    {
        var a = Month();
        var b = Month(r => { r.Markets[Catalog.BreadId].Price = 50 * PriceOf(Catalog.BreadId); r.Markets[Catalog.BreadId].Stock = 0; });
        var c = Month(r => { r.Markets[Catalog.BreadId].Price = 50 * PriceOf(Catalog.BreadId); });
        double Food((World W, Region R, Pop F) x) { Military.SoldierFood(x.R, x.W.Coef, x.W, 1.0, out double food, out _); return food; }
        double va = a.Farmer.SubsistenceValuePerMonth.Value;
        Assert.True(va > 0 && Food(a) > 0, "前提：自給のある農民と兵の食の分が立つ");
        Assert.Equal(a.R.LastSubsistenceOutput, b.R.LastSubsistenceOutput);   // 前提：食べた量は同じ
        foreach (var (x, name) in new[] { (b, "在庫 0"), (c, "在庫あり") })
        {
            Assert.True(x.R.Markets[Catalog.BreadId].Price == 50 * PriceOf(Catalog.BreadId), "前提：月の中で値段が動かない");
            Rel(va, x.Farmer.SubsistenceValuePerMonth.Value, 1e-12, $"自給の値（パン 50 倍・{name}）");
            Rel(Food(a), Food(x), 1e-9, $"兵の食の分（パン 50 倍・{name}）");
        }
    }

    [Fact]
    public void 在庫が足りる州の単価は最も安い食の買い値()
    {
        var (w, r, f) = Month();
        Rel(r.LastSubsistenceOutput * Bp(w, r, PriceOf(Catalog.VegetableId)), f.SubsistenceValuePerMonth.Value, 1e-12, "自給の値");
    }

    [Fact]
    public void 最も安い食が必要の半分しか無い州の単価は_次に安い食と半分ずつ()
    {
        double half = 0;
        var (w, r, f) = Month(r0 =>
        {
            // 平年の農民は市場の必要 0＝州の市場の必要は農民のほかの層の主食の必要の和
            double others = r0.Pops.Where(p => !IsFarmer(r0, p)).Sum(p => p.Size) * Need.Sum();
            half = 0.5 * others;
            r0.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId);
            r0.Markets[Catalog.VegetableId].Stock = half / (1.0 - 0.2);   // 野菜は月の頭に 2 割傷む（goods.json の wearRatePerMonth）＝買える量が half
        });
        Assert.True(half > 0, "前提：市場の必要がある");
        Assert.Equal(1.0, f.SubsistenceShare);
        Rel(r.LastSubsistenceOutput * 0.5 * (Bp(w, r, PriceOf(Catalog.VegetableId)) + Bp(w, r, PriceOf(Catalog.PotatoId))), f.SubsistenceValuePerMonth.Value, 1e-9, "自給の値");
    }

    static bool IsFarmer(Region r, Pop p)
    {
        foreach (var s in r.Producers) if (s.GoodId == Catalog.FarmLaborId && s.RecipeName.Length == 0 && s.Inputs.Count == 0 && !s.Bankrupt) return ReferenceEquals(r.Pops[s.LaborPopIndex], p);
        return false;
    }

    [Fact]
    public void 市場で食を買う人がいない州の単価は籠の最も安い買い値()
    {
        // 農民だけの州の平年＝全員が自分の畑で足りる＝詰める必要が 0（詰めた費用も 0）でも、自給の値は 0 にならない
        var (w, r, f) = Month(r0 => { foreach (var p in r0.Pops) if (!IsFarmer(r0, p)) p.Size = 0; });
        Assert.Equal(1.0, f.SubsistenceShare);
        Rel(r.LastSubsistenceOutput * Bp(w, r, PriceOf(Catalog.VegetableId)), f.SubsistenceValuePerMonth.Value, 1e-9, "自給の値");
    }

    /// <summary>同じ州・同じ月に、食の混ざりの頭（何を買うかを決める懐＝月の流れ＋自給の量×安い食の単価）と自給の値は同じ単価を読む。
    /// 頭の単価は、農民だけの不作の州で実際に売れた財の割合から逆に解く（式 s_j ∝ e_j×exp(−(p_j−p_min)÷P)・P＝(流れ＋自給×単価)÷必要）。</summary>
    [Fact]
    public void 食の混ざりの頭と自給の値は同じ単価を読む()
    {
        double need = 0, market = 0, flow = 0;
        var (w, r, f) = Month(r0 =>
        {
            r0.HarvestFactor = 0.5;   // 農民は必要の半分を自分で作り、残り半分を買う
            foreach (var p in r0.Pops) if (!IsFarmer(r0, p)) p.Size = 0;
            var farmer = r0.Pops.First(p => IsFarmer(r0, p));
            need = farmer.Size * Need.Sum(); market = 0.5 * need;
            farmer.SetSavings(3.0 * need); farmer.EarnedPerMonth = farmer.LastEarnedPerMonth = new MoneyPerMonth(0.5 * need);   // 籠の費用には足り、流れは単価の違いが見える大きさ
            // 最も安い野菜は市場の必要の 8 割だけ＝単価は野菜 8 割とじゃがいも 2 割の平均。買いたい量は 8 割より少ないので売り切れない
            r0.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId);
            r0.Markets[Catalog.VegetableId].Stock = 0.8 * market / (1.0 - 0.2);
            for (int i = 0; i < St.Length; i++) r0.Markets[St[i]].TargetStock = 0;   // 買い占めの倍は 1
        });
        double unit = 0.8 * Bp(w, r, PriceOf(Catalog.VegetableId)) + 0.2 * Bp(w, r, PriceOf(Catalog.PotatoId));
        flow = 0.5 * need + (3.0 * need - market * unit) * f.GenerationalMix(0.0, 1.0, 1);   // 〔線 fx/nextfood〕籠を選ぶ手元＝貯蓄−翌月の食の代金（市場の必要×単価）
        Assert.Equal(0.5, f.FoodNeed > 0 ? r.LastSubsistenceOutput / f.FoodNeed : 0, 6);   // 前提：半分を自給
        Rel(r.LastSubsistenceOutput * unit, f.SubsistenceValuePerMonth.Value, 1e-9, "自給の値");
        double veg = r.Markets[Catalog.VegetableId].LastSold, pot = r.Markets[Catalog.PotatoId].LastSold, bread = r.Markets[Catalog.BreadId].LastSold;
        Assert.True(veg > 0 && pot > 0 && bread > 0 && veg < 0.8 * market, $"前提：3 財とも売れ、野菜は売り切れない（{veg:R}・{pot:R}・{bread:R}・{0.8 * market:R}）");
        double P = (Bp(w, r, PriceOf(Catalog.BreadId)) - Bp(w, r, PriceOf(Catalog.VegetableId))) / Math.Log(veg / NeedOf(Catalog.VegetableId) / (bread / NeedOf(Catalog.BreadId)));
        double head = (P * need - flow) / (need - market);
        Rel(unit, head, 1e-9, "食の混ざりの頭の単価");
    }

    /// <summary>兵の食の分と翌月の食の代金（月の外で組む）は、月の経済が本当に使った単価（自給の値÷食べた量）と同じ＝棚を月の頭の量へ戻して読む。
    /// 農民だけの不作の州で、市場の必要の 3 割が缶詰（最も安い）・4 割が野菜・残りはじゃがいも。自国は缶詰を知らない。世界のどこかが知っていれば 3 割は缶詰、世界も知らなければ棚に在っても買えない。
    /// 突然変異：兵の側の発見の門を自国の発見で読む・傷む率を外す・農家の自給を引かない→赤。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 兵の食の分は月の経済が使った単価と同じで_自国が知らず世界が知る食も数える(bool worldKnows)
    {
        int can = Catalog.Goods.First(g => g.Name == "缶詰").Id; const double CanPrice = 0.2;
        int[] rows = Enumerable.Range(0, Catalog.Discoveries.Length).Where(i => Catalog.Discoveries[i].Good == can).ToArray(); Assert.NotEmpty(rows);
        var known = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray(); foreach (int i in rows) known[i] = worldKnows;
        double canStock = 0, vegStock = 0;
        var (w, r, f) = Month(r0 =>
        {
            r0.HarvestFactor = 0.5; foreach (var p in r0.Pops) if (!IsFarmer(r0, p)) p.Size = 0;
            r0.Discovered = Enumerable.Range(0, known.Length).Select(i => !rows.Contains(i)).ToArray();   // 自国は缶詰だけを知らない
            double market = 0.5 * r0.Pops.First(p => IsFarmer(r0, p)).Size * Need.Sum();
            r0.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId || s.GoodId == can);
            r0.Markets[can].Price = CanPrice; r0.Markets[can].Stock = canStock = 0.3 * market / (1.0 - Catalog.Goods[can].WearRatePerMonth);
            r0.Markets[Catalog.VegetableId].Stock = vegStock = 0.4 * market / (1.0 - Catalog.Goods[Catalog.VegetableId].WearRatePerMonth);
        }, known);
        double unit = worldKnows ? 0.3 * Bp(w, r, CanPrice) + 0.4 * Bp(w, r, PriceOf(Catalog.VegetableId)) + 0.3 * Bp(w, r, PriceOf(Catalog.PotatoId))
                                 : 0.4 * Bp(w, r, PriceOf(Catalog.VegetableId)) + 0.6 * Bp(w, r, PriceOf(Catalog.PotatoId));
        Rel(unit, f.SubsistenceValuePerMonth.Value / r.LastSubsistenceOutput, 1e-9, "月の経済が使った単価");
        r.Markets[can].Stock = canStock; r.Markets[Catalog.VegetableId].Stock = vegStock;
        Military.SoldierFood(r, w.Coef, w, 1.0, out double food, out _);
        Rel(Need.Sum() * unit, food, 1e-9, "兵の食の分"); Rel(Need.Sum() * unit, EconomyStep.NextFoodOf(r, w).PerHead, 1e-9, "翌月の食の代金");
    }
}
