using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1966) c281ss 線 5-3〈国営の建設の点数を州×財の儲けの信号へ替える〉の機構の番人（事前登録 measurements/m1966_20261217_prereg_ss.txt の S1・S2・S3）。
/// 盤面は試験の中で置き、四半期の DecideQuarter（AI の +1 棟の選び）を通す。期待の信号の率は試験が自分の式で数える（席の値段 P＝束の数×束の費用×(1＋工賃の率)・h＝国債の利回÷12）。
/// 突然変異（使い捨ての木）：m1 点数を値段の比へ戻す→S1・S2・S3 赤／m2 h を 0→S1・S2 赤／m3 席 0 の NaN を 0 と扱う→S3 赤（measurements/m1966_20261217/mutation.txt）。</summary>
public class StateBuildSignalTests
{
    private static bool Buildable(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    private static double SeatPrice(World w, Region rg)
        => FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);

    private static double HMonth(World w) => w.GovBondRatePerYear.Value / 12.0;

    /// <summary>盤面：同じ州の 2 財 A・B（どちらも席の工場・待ち無し）。A・B と同じ財の他の作り手は席 0。全ての値段は参照の 0.5 倍（0.05 の門の下）から始める。</summary>
    private static (World w, Region rg, Producer A, Producer B) Board(double seatsA, double seatsB)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions)
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.StateTarget = World.StateUnits(p, w.Coef, true); }
        }
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).ToList();
            if (ok.Count < 2) continue;
            var a = ok[0]; var b = ok.First(p => p.GoodId != a.GoodId);
            foreach (var p in r.Producers)
                if (FactoryEquipment.Eligible(p) || p.GoodId == a.GoodId || p.GoodId == b.GoodId) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
            a.Scale = seatsA; a.Capacity = seatsA; a.Output = seatsA;
            b.Scale = seatsB; b.Capacity = seatsB; b.Output = seatsB;
            a.SmoothedMargin = 0.5; b.SmoothedMargin = 0.5;
            if (!ReferenceEquals(World.FindFactory(r, a.GoodId), a) || !ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
            return (w, r, a, b);
        }
        Assert.Fail("着工できる財を 2 つ持つ州が無い");
        return default;
    }

    private static void Profit(Producer p, double pi) { p.LastCost = 10.0; p.LastRevenue = 10.0 + pi; }

    /// <summary>(1966) 旧の規則（値段の比）で点数を置いた番人の盤面を新の規則へ写す口：席が正の作り手 p の儲けを π＝席×P×h×(値段÷参照)＝信号の率 s＝h×(値段÷参照−1)
    /// （州×財で p だけが席を持つ時）。値段の比の大小と符号を儲けの信号の率へそのまま写す（h 倍）。</summary>
    internal static void ProfitAsPrice(World w, Region rg, Producer p)
    {
        double k = rg.Markets[p.GoodId].Price / (Catalog.RefPrices[p.GoodId] * Math.Max(rg.PriceLevel, 1e-9));
        Profit(p, p.Scale * SeatPrice(w, rg) * HMonth(w) * k);
    }

    /// <summary>(1966) 州の財 g の席が正の作り手の儲けを π＝席×P×(h＋rate)＝州×財の信号の率 s＝rate に置く。</summary>
    internal static void ProfitRateGood(World w, Region rg, int g, double rate)
    {
        double P = SeatPrice(w, rg), h = HMonth(w);
        foreach (var p in rg.Producers) if (p.GoodId == g && p.Scale > 0) Profit(p, p.Scale * P * (h + rate));
    }

    /// <summary>(1966) 州の席が正の全ての作り手に <see cref="ProfitAsPrice"/> を掛ける（点数を読む直前に呼ぶ＝席を置き直した後の Scale で写す）。</summary>
    internal static void ProfitAsPriceAll(World w, Region rg)
    {
        foreach (var p in rg.Producers)
            if (p.Scale > 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length) ProfitAsPrice(w, rg, p);
    }

    private static (int A, int B) Decide(World w, Producer a, Producer b)
    {
        int a0 = a.StateTarget, b0 = b.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        return (a.StateTarget - a0, b.StateTarget - b0);
    }

    /// <summary>S1：A は値段が参照の 2 倍でも儲けがハードルの下（負）・B は値段が参照の 1.2 倍で儲けがハードルの 3 倍。点数の元は儲けの信号＝B を選ぶ（値段の比なら A）。</summary>
    [Fact]
    public void S1_値段が高くても儲けが負の財より値段は低いが儲けが正の財を選ぶ()
    {
        var (w, rg, a, b) = Board(4.0, 4.0);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Assert.True(P > 0 && h > 0, $"前提：P {P} h {h}");
        Price(rg, a.GoodId, 2.0); Price(rg, b.GoodId, 1.2);
        Profit(a, -0.5 * h * 4.0 * P); Profit(b, 3.0 * h * 4.0 * P);
        var va = UtilityAgent.FacilityBuildScore(w, rg, a); var vb = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(va.Excess > vb.Excess && vb.Excess > 0.05, $"前提：値段の比は A {va.Excess} > B {vb.Excess} > 0.05");
        Assert.Equal(-1.5 * h, va.Signal, 9);   // (−0.5h·4P − h·4P)÷(4P)
        Assert.Equal(2.0 * h, vb.Signal, 9);    // (3h·4P − h·4P)÷(4P)
        Assert.True(va.Score < 0 && vb.Score > 0, $"A {va.Score} B {vb.Score}");
        var d = Decide(w, a, b);
        Assert.Equal(0, d.A);
        Assert.Equal(1, d.B);
    }

    /// <summary>S2：B だけが候補（A は 0.05 の門の下）。B の儲けは正だがハードル h×Σ席×P の半分＝点数は負で選ばれない。</summary>
    [Fact]
    public void S2_儲けが正でもハードルを割る財は選ばない()
    {
        var (w, rg, a, b) = Board(4.0, 4.0);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Assert.True(P > 0 && h > 0, $"前提：P {P} h {h}");
        Price(rg, b.GoodId, 1.2);
        Profit(b, 0.5 * h * 4.0 * P);
        Assert.True(b.LastRevenue - b.LastCost > 0, "前提：儲けは正");
        var vb = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(vb.Excess > 0.05, "前提：値段の比は門を通る " + vb.Excess);
        Assert.Equal(-0.5 * h, vb.Signal, 9);
        Assert.True(vb.Score < 0, "点数 " + vb.Score);
        var d = Decide(w, a, b);
        Assert.Equal(0, d.B);
        Assert.Equal(0, d.A);
        // 対照：同じ盤面で儲けをハードルの 2 倍にすると選ぶ（盤面が選べる形であること）
        Profit(b, 2.0 * h * 4.0 * P);
        Assert.Equal(1, Decide(w, a, b).B);
    }

    /// <summary>S3：B の財は州で席 0。値段を参照の 3 倍に置き、1 席の見積もり ((値段−mc)×1 席の能力×採算−h×P)÷P が正なら選ぶ（NaN を 0 と扱うと選ばれない）。</summary>
    [Fact]
    public void S3_席0の財は1席の見積もりで点数を持つ()
    {
        var (w, rg, a, b) = Board(4.0, 0.0);
        var c = w.Coef;
        double P = SeatPrice(w, rg), h = HMonth(w);
        Price(rg, b.GoodId, 3.0);
        double price = rg.Markets[b.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(b, rg, c, w) + EconomyStep.InputCostPerUnit(b, rg, rg, c);
        double cap1 = Simulation.SlotLaborPerHead / FactoryEquipment.RawLabor(b) * EconomyStep.ProfitFactor(b, price, mc, c);
        double want = ((price - mc) * cap1 - h * P) / P;
        Assert.True(b.Scale == 0 && double.IsFinite(want) && want > 0, $"前提：席 0・見積もりが正 {want}");
        var vb = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.Equal(want, vb.Signal, 9);
        Assert.True(vb.Score > 0, "点数 " + vb.Score);
        var d = Decide(w, a, b);
        Assert.Equal(1, d.B);
        Assert.Equal(0, d.A);   // A は値段が 0.05 の門の下
    }
}
