using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1971) c282ns 2 の 73〈器の外（RGO・採掘・置く前の州）の国営の建設の点数を 1 棟の限界の率へ〉の機構の番人（事前登録 measurements/m1971_20261217_prereg_ns.txt の N1〜N4）。
/// 盤面は試験の中で置き、四半期の DecideQuarter（AI の +1 棟の選び＝TryBuildFacility）を通す。期待の率は試験が盤面の数から自分で数える：
/// 1 棟の値段 U＝u×P（u＝材料の割合×建設費÷束の参照÷席の束の数・P＝束の数×束の費用×(1＋工賃の率)）・h＝国債の利回÷12・
/// ΔQ＝人数×Δf×Productivity（値段は採算 1 の所に置く）・Δf＝取り分（重み×Scale÷重みの和）の 1 棟（ΔS＝FactoryBuildScale）の前後の差。
/// 突然変異（使い捨ての木・measurements/m1971_20261217/mutation.txt）：m1 旧の当量の平均の率→N1・N2 赤／m2 Scale 0 の Δf を 0→N2 赤／m3 h×U を外す→N4 赤／m5 席の候補も限界の率→N3 赤。</summary>
public class StateBuildMarginalTests
{
    private static double SeatPrice(World w, Region rg)
        => FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);

    private static double HMonth(World w) => w.GovBondRatePerYear.Value / 12.0;

    private static double UnitPrice(World w, Region rg, int g)
    {
        var c = w.Coef;
        return c.FactoryMaterialFrac.Value * Catalog.FactorySpec(g).Cost / EconomyStep.BundleRef(c) / FactoryEquipment.SlotBundleCount(c) * SeatPrice(w, rg);
    }

    /// <summary>盤面の世界：英国・全ての州は置き済み・全ての値段は参照の 0.5 倍（0.05 の門の下）・待ち無し・国庫は十分。</summary>
    private static World NewWorld()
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
        return w;
    }

    /// <summary>器の外の盤面：RGO の個体 B（棟は B に載る）と、同じ POP の器の外の相手 C（別の財）。同じ POP の他の作り手の重みは 0＝重みの和 W＝B と C の 2 つだけ。
    /// B・C の重みは 1・C の Scale は 1000・B の Scale は <paramref name="scaleB"/>。B の儲けは 0（旧の平均の率は −h）。B の産出＝能力（埋まり 1）。</summary>
    private static (World w, Region rg, Producer B) Board(double scaleB)
    {
        var w = NewWorld();
        var c = w.Coef;
        var rs = new RootSupply(w);
        foreach (var r in w.Regions)
        {
            foreach (var b in r.Producers)
            {
                int lp = b.LaborPopIndex;
                if (!b.IsRgo || b.Bankrupt || b.RecipeName == Simulation.HouseholdRecipeName || FactoryEquipment.SeatUnits(b, c, r.SlotsPlaced)) continue;
                if (b.GoodId < 0 || b.GoodId >= Catalog.RefPrices.Length || Catalog.Goods[b.GoodId].Tier == GoodTier.Service || Catalog.IsLaborGood(b.GoodId)) continue;
                if (lp < 0 || lp >= r.Pops.Count || !(r.Pops[lp].Size > 1.0) || !(Discovery.Gate(r, b) > 0) || !rs.Of(b)) continue;
                if (!ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
                var cp = r.Producers.FirstOrDefault(q => !ReferenceEquals(q, b) && q.LaborPopIndex == lp && q.GoodId != b.GoodId && !q.Bankrupt
                                                         && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced));
                if (cp is null) continue;
                foreach (var q in r.Producers) if (q.LaborPopIndex == lp) q.LaborWeight = 0.0;
                b.LaborWeight = 1.0; cp.LaborWeight = 1.0; cp.Scale = 1000.0;
                b.Scale = scaleB; b.Capacity = 1.0; b.Output = 1.0; b.Productivity = 1.0; b.SmoothedMargin = 0.5;
                b.LastCost = 10.0; b.LastRevenue = 10.0;
                return (w, r, b);
            }
        }
        Assert.Fail("同じ POP に器の外の相手を持つ RGO が無い");
        return default;
    }

    /// <summary>B の値段を、限界の率が <paramref name="rate"/>（h の倍）になる所に置く。値段は参照の 1.2 倍以上・mc×(1＋2×傾き) 以上（採算 1）にし、足りない分は Productivity で合わせる。戻り値＝期待の率。</summary>
    private static double PlaceRate(World w, Region rg, Producer b, double df, double rate)
    {
        var c = w.Coef;
        double h = HMonth(w), U = UnitPrice(w, rg, b.GoodId);
        double rp = Catalog.RefPrices[b.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        double mc = EconomyStep.MineralSelfCost(b, rg, c, w) + EconomyStep.InputCostPerUnit(b, rg, rg, c);
        double price = Math.Max(1.2 * rp, 2.0 * mc * (1.0 + c.SupplySlope) + 1e-9);
        rg.Markets[b.GoodId].Price = price;
        Assert.Equal(1.0, EconomyStep.ProfitFactor(b, price, mc, c));
        double n = rg.Pops[b.LaborPopIndex].Size;
        b.Productivity = (rate + 1.0) * h * U / (n * df * (price - mc));
        Assert.True(double.IsFinite(b.Productivity) && b.Productivity > 0, "前提：Productivity " + b.Productivity);
        return rate * h;
    }

    private static int Decide(World w, Producer b)
    {
        int b0 = b.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        return b.StateTarget - b0;
    }

    /// <summary>N1：大きい Scale（1000）の RGO B は儲け 0（旧の平均の率 −h）でも、1 棟で増える産出×(値段−mc) が 1 棟の値段の 3h なら限界の率 2h＝+1 棟。</summary>
    [Fact]
    public void N1_大きいRGOは平均でなく1棟の限界の儲けで選ぶ()
    {
        var (w, rg, b) = Board(1000.0);
        double ds = w.Coef.FactoryBuildScale;
        double df = (1000.0 + ds) / (2000.0 + ds) - 0.5;
        double want = PlaceRate(w, rg, b, df, 2.0);
        var v = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(1, Decide(w, b));
    }

    /// <summary>N2：Scale 0 の器の外の個体 B（同じ POP の相手の重み 1000）。Δf＝ΔS÷(1000＋ΔS) で 1 棟の産出が定まり、限界の率 2h＝+1 棟（旧の規則では s＝−h で建たない錠）。</summary>
    [Fact]
    public void N2_Scale0の器の外の個体も1棟の産出で選ぶ()
    {
        var (w, rg, b) = Board(0.0);
        double ds = w.Coef.FactoryBuildScale;
        double df = ds / (1000.0 + ds);
        double want = PlaceRate(w, rg, b, df, 2.0);
        var v = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(1, Decide(w, b));
    }

    /// <summary>N4：ハードル。1 棟で増える産出×(値段−mc) が 1 棟の値段の 0.5h（限界の率 −0.5h）なら建たない。</summary>
    [Fact]
    public void N4_限界の儲けがハードルの下なら建たない()
    {
        var (w, rg, b) = Board(1000.0);
        double ds = w.Coef.FactoryBuildScale;
        double df = (1000.0 + ds) / (2000.0 + ds) - 0.5;
        double want = PlaceRate(w, rg, b, df, -0.5);
        var v = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(0, Decide(w, b));
    }

    /// <summary>N3：席の道（置き済みの州の席の工場 A・同じ財の他の作り手は Scale 0）の率は今の式 (π−h×S×P)÷(S×P) とビット一致し、限界の率の式を通らない。</summary>
    [Fact]
    public void N3_席の道の率は今の式のまま()
    {
        var w = NewWorld();
        var c = w.Coef;
        foreach (var r in w.Regions)
        {
            var a = r.Producers.FirstOrDefault(p => FactoryEquipment.SeatUnits(p, c, r.SlotsPlaced) && !p.Bankrupt && p.RecipeName != Simulation.HouseholdRecipeName
                                                    && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && Catalog.Goods[p.GoodId].Tier != GoodTier.Service
                                                    && Discovery.Gate(r, p) > 0 && ReferenceEquals(World.FindFactory(r, p.GoodId), p));
            if (a is null) continue;
            foreach (var p in r.Producers) if (p.GoodId == a.GoodId) { p.Scale = 0; p.LastRevenue = 0; p.LastCost = 0; }
            a.Scale = 4.0; a.Capacity = 4.0; a.Output = 4.0; a.SmoothedMargin = 0.5;
            double P = SeatPrice(w, r), h = HMonth(w);
            double pi = 4.0 * P * h * 3.0;
            a.LastCost = 10.0; a.LastRevenue = 10.0 + pi;
            double piRead = a.LastRevenue - a.LastCost;
            r.Markets[a.GoodId].Price = 1.2 * Catalog.RefPrices[a.GoodId] * Math.Max(r.PriceLevel, 1e-9);
            var v = UtilityAgent.FacilityBuildScore(w, r, a);
            if (double.IsNaN(v.Score)) continue;
            double want = (piRead - h * (4.0 * P)) / (4.0 * P);
            Assert.Equal(BitConverter.DoubleToInt64Bits(want), BitConverter.DoubleToInt64Bits(v.Signal));
            return;
        }
        Assert.Fail("席の道の候補の州が無い");
    }
}
