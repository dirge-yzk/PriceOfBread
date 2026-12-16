using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1971) c282ns 2 の 73〈器の外（RGO・採掘・置く前の州）の国営の建設の点数を 1 棟の限界の率へ〉の機構の番人（事前登録 measurements/m1971_20261217_prereg_ns.txt の N1〜N5）。
/// 盤面は試験の中で置き、四半期の DecideQuarter（AI の +1 棟の選び＝TryBuildFacility）を通す。期待の率は試験が盤面の数から自分で数える：
/// 1 棟の値段 U＝u×P（u＝材料の割合×建設費÷束の参照÷席の束の数・P＝束の数×束の費用×(1＋工賃の率)）・h＝国債の利回÷12・
/// ΔV＝人数×Δf×v_B・Δf＝(a＋d)÷(W＋d)−a÷W（取り分＝重み×Scale÷W の 1 棟の前後の差）・
/// v＝1 人あたりの能力（頭数の控えが正なら Capacity÷頭数・0 なら Productivity×発見の門）×採算×(値段−mc)・
/// d＝重み×ΔS（RGO の ΔS＝max(0, min(max(床, BuiltScale＋u), ScaleMax)−Scale)＝完成は Scale の下限を上げるだけ）。
/// 盤面の同じ POP には重み 1・Scale 2 の器の外の相手 C と、W に入らない相手 X（労働の財か席の道・重み 1・Scale 2）を置く（W＝B と C）。
/// 突然変異（使い捨ての木・measurements/m1971_20261217/mutation2.txt）は事前登録の追記の表のとおり。</summary>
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

    private static double Mc(World w, Region rg, Producer p)
        => EconomyStep.MineralSelfCost(p, rg, w.Coef, w) + EconomyStep.InputCostPerUnit(p, rg, rg, w.Coef);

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

    private sealed record Bd(World W, Region Rg, Producer B, Producer C);

    /// <summary>器の外の盤面：RGO の個体 B（棟は B に載る・<paramref name="needMc"/> なら mc が正）・同じ POP の器の外の相手 C（別の財）・W に入らない相手 X。同じ POP の他の作り手の重みは 0。
    /// B の Scale は <paramref name="scaleB"/>・BuiltScale は <paramref name="builtB"/>・休止 0・儲けの帳は 0。C は重み 1・Scale 2。</summary>
    private static Bd Board(double scaleB, double builtB, bool needMc = false)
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
                if (!ReferenceEquals(World.FindFactory(r, b.GoodId), b) || (needMc && !(Mc(w, r, b) > 0))) continue;
                var cp = r.Producers.FirstOrDefault(q => !ReferenceEquals(q, b) && q.LaborPopIndex == lp && q.GoodId != b.GoodId && !q.Bankrupt && q.GoodId >= 0 && q.GoodId < r.Markets.Length
                                                         && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced));
                var xp = r.Producers.FirstOrDefault(q => q.LaborPopIndex == lp && (Catalog.IsLaborGood(q.GoodId) || FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced)));
                if (cp is null || xp is null) continue;
                foreach (var q in r.Producers) if (q.LaborPopIndex == lp) q.LaborWeight = 0.0;
                b.LaborWeight = 1.0; cp.LaborWeight = 1.0; xp.LaborWeight = 1.0; xp.Scale = 2.0;
                cp.Scale = 2.0;
                b.Scale = scaleB; b.BuiltScale = builtB; b.MothballFrac = default; b.StateTarget = World.StateUnits(b, c, r.SlotsPlaced); b.Output = 1.0; b.SmoothedMargin = 0.5;
                b.LastCost = 10.0; b.LastRevenue = 10.0;
                return new Bd(w, r, b, cp);
            }
        }
        Assert.Fail("同じ POP に器の外の相手と W の外の相手を持つ RGO が無い");
        return default!;
    }

    /// <summary>B の値段を参照の 1.2 倍以上・mc×(1＋2×傾き) 以上（採算 1）に置き、限界の率が <paramref name="rate"/>（h の倍）になる 1 人あたりの付加価値を B に置く。
    /// <paramref name="pfHalf"/> なら自国の値段を mc×(1＋0.5×傾き)（採算 0.5）に置き、世界の値段（参照の 1.2 倍＋運びの幅）で 0.05 の門を開ける。
    /// <paramref name="heads"/> が正なら頭数の控えと Capacity（1 人あたりの能力＝Capacity÷頭数）で、0 なら Productivity×発見の門で置く。戻り値＝期待の率。</summary>
    private static double PlaceRate(Bd bd, double ds, double rate, double heads, bool pfHalf = false)
    {
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        var c = w.Coef;
        double h = HMonth(w), U = UnitPrice(w, rg, b.GoodId);
        double rp = Catalog.RefPrices[b.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        double mc = Mc(w, rg, b);
        double price = pfHalf ? mc * (1.0 + 0.5 * c.SupplySlope) : Math.Max(1.2 * rp, 2.0 * mc * (1.0 + c.SupplySlope) + 1e-9);
        rg.Markets[b.GoodId].Price = price;
        if (pfHalf)
        {
            var wgp = new double[Catalog.RefPrices.Length];
            wgp[b.GoodId] = rp * (1.2 + c.TransportMargin);
            w.WorldGoodsPrices = wgp;
        }
        double pf = EconomyStep.ProfitFactor(b, price, mc, c);
        Assert.True(Math.Abs(pf - (pfHalf ? 0.5 : 1.0)) < 1e-9, "前提：B の採算 " + pf);
        double n = rg.Pops[b.LaborPopIndex].Size;
        double a = b.Scale, d = ds, W = a + 2.0;
        double df = (a + d) / (W + d) - a / W;
        double dV = (rate + 1.0) * h * U;
        double vB = dV / (n * df);
        double perHead = vB / (pf * (price - mc));
        b.Productivity = 1.0;
        if (heads > 0) { b.HeadsLastMonth = heads; b.Capacity = perHead * heads; }
        else { b.HeadsLastMonth = 0.0; b.Capacity = 0.0; b.Productivity = perHead / Discovery.Gate(rg, b); }
        Assert.True(double.IsFinite(perHead) && perHead > 0, "前提：1 人あたりの能力 " + perHead);
        return rate * h;
    }

    private static int Decide(World w, Producer b)
    {
        int b0 = b.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        return b.StateTarget - b0;
    }

    /// <summary>N1：Scale 1.2・BuiltScale 1.0 の RGO B（儲けの帳は 0＝旧の平均の率は −h）。1 棟で Scale の下限が 1.5 へ上がる＝ΔS＝0.3（u でない）。
    /// B の付加価値の増えが 1 棟の値段の 3h なら限界の率 2h＝+1 棟。</summary>
    [Fact]
    public void N1_RGOは平均でなく1棟の限界の儲けで選ぶ()
    {
        var bd = Board(1.2, 1.0);
        double ds = Math.Min(Math.Max(bd.W.Coef.ScaleFloor, 1.0 + bd.W.Coef.FactoryBuildScale), bd.W.Coef.ScaleMax) - 1.2;
        Assert.True(ds > 0 && ds < bd.W.Coef.FactoryBuildScale, "前提：効く ΔS は u より小さい " + ds);
        double want = PlaceRate(bd, ds, 2.0, 50.0);
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(1, Decide(bd.W, bd.B));
    }

    /// <summary>N2：Scale 0・BuiltScale 0 の器の外の個体 B（頭数の控え 0＝1 人あたりの能力は Productivity×発見の門・自国の値段は採算 0.5・門は世界の値段）。1 棟で Scale の下限が u へ上がり、限界の率 2h＝+1 棟（旧の規則では s＝−h で建たない錠）。</summary>
    [Fact]
    public void N2_Scale0の器の外の個体も1棟の産出で選ぶ()
    {
        var bd = Board(0.0, 0.0, needMc: true);
        double ds = Math.Min(Math.Max(bd.W.Coef.ScaleFloor, bd.W.Coef.FactoryBuildScale), bd.W.Coef.ScaleMax);
        double want = PlaceRate(bd, ds, 2.0, 0.0, pfHalf: true);
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(1, Decide(bd.W, bd.B));
    }

    /// <summary>N4：ハードル。N1 の盤面で付加価値の増えが 1 棟の値段の 0.5h（限界の率 −0.5h）なら建たない。</summary>
    [Fact]
    public void N4_限界の儲けがハードルの下なら建たない()
    {
        var bd = Board(1.2, 1.0);
        double ds = Math.Min(Math.Max(bd.W.Coef.ScaleFloor, 1.0 + bd.W.Coef.FactoryBuildScale), bd.W.Coef.ScaleMax) - 1.2;
        double want = PlaceRate(bd, ds, -0.5, 50.0);
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(0, Decide(bd.W, bd.B));
    }

    /// <summary>N5（腕の前の反証役の高）：Scale 2.0 が BuiltScale 1.0＋u を越える RGO B は、1 棟の完成が Scale を動かさない（ΔS＝0）＝付加価値がどれだけ高くても率は −h で建たない。</summary>
    [Fact]
    public void N5_棟がScaleを動かさないRGOは建たない()
    {
        var bd = Board(2.0, 1.0);
        Assert.True(1.0 + bd.W.Coef.FactoryBuildScale < 2.0, "前提：BuiltScale＋u が今の Scale の下");
        double dsIfU = bd.W.Coef.FactoryBuildScale;
        PlaceRate(bd, dsIfU, 50.0, 50.0);   // ΔS を u と読めば 50h の率になる付加価値
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(-HMonth(bd.W), v.Signal, 12);
        Assert.Equal(0, Decide(bd.W, bd.B));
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
