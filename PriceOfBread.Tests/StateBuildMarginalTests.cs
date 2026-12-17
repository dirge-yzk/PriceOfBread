using PriceOfBread.SimCore;
using System.Runtime.CompilerServices;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1975) c283ns 2 の 73 の 2 回目〈器の外（RGO・採掘・置く前の州）の国営の建設の点数を、効く増え ΔS の 1 棟の限界の率へ〉の機構の番人（事前登録 measurements/m1975_20261217_prereg_ns.txt の N1〜N7・H1）。
/// 盤面は試験の中で置き、四半期の DecideQuarter（AI の +1 棟の選び＝TryBuildFacility）か EconomyStep.Run（月の駆動）を通す。期待の率は試験が盤面の数から自分で数える：
/// 1 棟の値段 U＝u×P（u＝材料の割合×建設費÷束の参照÷席の束の数・P＝束の数×束の費用×(1＋工賃の率)）・h＝国債の利回÷12・
/// RGO の ΔS＝max(0, F1−T0)（F0＝max(床, BuiltScale)・F1＝min(max(床, BuiltScale＋u), ScaleMax)・T0＝clamp(1＋margin, F0, ScaleMax)＝棟の無い時の目標）・置く前の州の工場は ΔS＝u・
/// ΔV＝人数×Δf×v×k÷(k＋h)（Δf＝(a＋d)÷(W0＋d)−a÷W0・a＝T0・W0＝W＋T0−Scale・d＝ΔS・重みは全て 1・置く前の州の工場は T0 の代わりに今の Scale で k÷(k＋h) は 1）・
/// v＝1 人あたりの能力（頭数の控えが正なら Capacity÷頭数・0 なら Productivity×発見の門）×採算×(値段−mc)。
/// 盤面の RGO B は MarginalCost 0・投入の値段 0＝mc 0＝margin 0＝T0 は max(F0, 1)（値段に依らない＝月の駆動でも同じ）。
/// 同じ POP には重み 1・Scale 2 の器の外の相手 C と、W に入らない相手 X（労働の財か席の道・重み 1・Scale 2）を置く（W＝B と C）。
/// (1980) c284nv 新の規則は相手の減りの価値を引く（ΔV＝人数×Δf×(v_B−v̄)）＝率の値を読む N1・H1・N6 は相手 C の財の値段を 0（v_C＝0＝v̄＝0）に置き、上の式のまま読む（相手の v を引く形は StateBuildNetValueTests）。</summary>
public class StateBuildMarginalTests
{
    internal static double SeatPrice(World w, Region rg)
        => FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);

    internal static double HMonth(World w) => w.GovBondRatePerYear.Value / 12.0;

    internal static double UnitPrice(World w, Region rg, int g)
    {
        var c = w.Coef;
        return c.FactoryMaterialFrac.Value * Catalog.FactorySpec(g).Cost / EconomyStep.BundleRef(c) / FactoryEquipment.SlotBundleCount(c) * SeatPrice(w, rg);
    }

    /// <summary>RGO の寄る速さ k（鉱山・畑＝規模の調整の速さ×RGO の倍率・盤面は魚でない）。</summary>
    internal static double RgoK(World w) => w.Coef.ScaleAdjustSpeed * w.Coef.RgoScaleSpeedFactor;

    /// <summary>寄る速さの係数 k÷(k＋h)。</summary>
    internal static double Rk(World w) { double k = RgoK(w), h = HMonth(w); return k / (k + h); }

    /// <summary>盤面の世界：英国・全ての州は置き済み・全ての値段は参照の 0.5 倍（0.05 の門の下）・待ち無し・国庫は十分。</summary>
    internal static World NewWorld()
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

    internal sealed record Bd(World W, Region Rg, Producer B, Producer C);

    /// <summary>器の外の盤面：RGO の個体 B（魚でない・投入の値段 0・MarginalCost 0＝mc 0・棟は B に載る）・同じ POP の器の外の相手 C（別の財）・W に入らない相手 X。同じ POP の他の作り手の重みは 0。
    /// B の Scale は <paramref name="scaleB"/>・BuiltScale は <paramref name="builtB"/>・休止 0・補助 0・儲けの帳は 0。C は重み 1・Scale 2。世界の値段（参照の 1.2 倍＋運びの幅）で 0.05 の門を開ける。</summary>
    internal static Bd Board(double scaleB, double builtB)
    {
        var w = NewWorld();
        var c = w.Coef;
        var rs = new RootSupply(w);
        foreach (var r in w.Regions)
        {
            foreach (var b in r.Producers)
            {
                int lp = b.LaborPopIndex;
                if (!b.IsRgo || b.Bankrupt || b.GoodId == Catalog.FishId || b.RecipeName == Simulation.HouseholdRecipeName || FactoryEquipment.SeatUnits(b, c, r.SlotsPlaced)) continue;
                if (b.GoodId < 0 || b.GoodId >= Catalog.RefPrices.Length || Catalog.Goods[b.GoodId].Tier == GoodTier.Service || Catalog.IsLaborGood(b.GoodId)) continue;
                if (lp < 0 || lp >= r.Pops.Count || !(r.Pops[lp].Size > 1.0) || !(Discovery.Gate(r, b) > 0) || !rs.Of(b)) continue;
                if (!ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
                var cp = r.Producers.FirstOrDefault(q => !ReferenceEquals(q, b) && q.LaborPopIndex == lp && q.GoodId != b.GoodId && !q.Bankrupt && q.GoodId >= 0 && q.GoodId < r.Markets.Length
                                                         && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced));
                var xp = r.Producers.FirstOrDefault(q => q.LaborPopIndex == lp && (Catalog.IsLaborGood(q.GoodId) || FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced)));
                if (cp is null || xp is null) continue;
                foreach (var q in r.Producers) if (q.LaborPopIndex == lp) q.LaborWeight = 0.0;
                b.LaborWeight = 1.0; cp.LaborWeight = 1.0; xp.LaborWeight = 1.0; xp.Scale = 2.0;
                cp.Scale = 2.0;
                b.MarginalCost = 0.0; b.SubsidyRate = default;
                foreach (var inp in b.Inputs) if (inp.GoodId >= 0 && inp.GoodId < r.Markets.Length && inp.GoodId != b.GoodId) r.Markets[inp.GoodId].Price = 0.0;   // 投入の値段 0＝mc 0
                b.Scale = scaleB; b.BuiltScale = builtB; b.MothballFrac = default; b.StateTarget = World.StateUnits(b, c, r.SlotsPlaced); b.Output = 1.0; b.SmoothedMargin = 0.5;
                b.LastCost = 10.0; b.LastRevenue = 10.0;
                double rp = Catalog.RefPrices[b.GoodId] * Math.Max(r.PriceLevel, 1e-9);
                var wgp = new double[Catalog.RefPrices.Length];
                wgp[b.GoodId] = rp * (1.2 + c.TransportMargin);
                w.WorldGoodsPrices = wgp;
                Assert.False(b.BuysLabor, "前提：RGO の民間の目標に外挿の項は無い");
                Assert.Equal(0.0, EconomyStep.MineralSelfCost(b, r, c, w) + EconomyStep.InputCostPerUnit(b, r, r, c));
                return new Bd(w, r, b, cp);
            }
        }
        Assert.Fail("同じ POP に器の外の相手と W の外の相手を持つ RGO が無い");
        return default!;
    }

    /// <summary>B の 1 人あたりの能力を、限界の率が <paramref name="rate"/>（h の倍）になる所に置く（mc 0＝採算 1・値段は自国の市場の値段のまま）。
    /// <paramref name="s0"/>＝取り分を数える土台（RGO は T0）・<paramref name="ds"/>＝効く ΔS・<paramref name="rk"/>＝寄る速さの係数。
    /// <paramref name="heads"/> が正なら頭数の控えと Capacity（1 人あたりの能力＝Capacity÷頭数）で、0 なら Productivity×発見の門で置く。戻り値＝期待の率。</summary>
    private static double PlaceRate(Bd bd, double s0, double ds, double rk, double rate, double heads)
    {
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        double h = HMonth(w), U = UnitPrice(w, rg, b.GoodId);
        double price = rg.Markets[b.GoodId].Price;
        Assert.True(price > 0, "前提：B の値段が正");
        double n = rg.Pops[b.LaborPopIndex].Size;
        double W0 = b.Scale + 2.0 + (s0 - b.Scale);
        double df = (s0 + ds) / (W0 + ds) - s0 / W0;
        double dV = (rate + 1.0) * h * U;
        double perHead = dV / (rk * n * df * price);
        b.Productivity = 1.0;
        if (heads > 0) { b.HeadsLastMonth = heads; b.Capacity = perHead * heads; }
        else { b.HeadsLastMonth = 0.0; b.Capacity = 0.0; b.Productivity = perHead / Discovery.Gate(rg, b); }
        Assert.True(double.IsFinite(perHead) && perHead > 0, "前提：1 人あたりの能力 " + perHead);
        return rate * h;
    }

    internal static int Decide(World w, Producer b)
    {
        int b0 = b.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        return b.StateTarget - b0;
    }

    /// <summary>N1：Scale 2.7・BuiltScale 2.7 の RGO B（今の下限に張りつき・民間の目標 1＋margin＝1 は下）。1 棟で下限が ScaleMax 3 へ上がる＝ΔS＝0.3（u でない）。
    /// 儲けの帳は 0（旧の平均の率は −h）。限界の率 2h＝+1 棟。</summary>
    [Fact]
    public void N1_RGOは平均でなく効く増えの限界の儲けで選ぶ()
    {
        var bd = Board(2.7, 2.7);
        bd.Rg.Markets[bd.C.GoodId].Price = 0.0;   // (1980) 相手 C の v＝0（v̄＝0 の盤面）
        var c = bd.W.Coef;
        double ds = Math.Min(Math.Max(c.ScaleFloor, 2.7 + c.FactoryBuildScale), c.ScaleMax) - 2.7;
        Assert.True(ds > 0 && ds < c.FactoryBuildScale, "前提：効く ΔS は u より小さい " + ds);
        double want = PlaceRate(bd, 2.7, ds, Rk(bd.W), 2.0, 50.0);
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(1, Decide(bd.W, bd.B));
    }

    /// <summary>H1：ハードル。N1 の盤面で付加価値の増え×k÷(k＋h) が 1 棟の値段の 0.5h（限界の率 −0.5h）なら建たない。</summary>
    [Fact]
    public void H1_限界の儲けがハードルの下なら建たない()
    {
        var bd = Board(2.7, 2.7);
        bd.Rg.Markets[bd.C.GoodId].Price = 0.0;   // (1980) 相手 C の v＝0（v̄＝0 の盤面）
        var c = bd.W.Coef;
        double ds = Math.Min(Math.Max(c.ScaleFloor, 2.7 + c.FactoryBuildScale), c.ScaleMax) - 2.7;
        double want = PlaceRate(bd, 2.7, ds, Rk(bd.W), -0.5, 50.0);
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
        Assert.Equal(0, Decide(bd.W, bd.B));
    }

    /// <summary>N2：置く前の州の Scale 0 の工場 B（席になる工場＝完成で Scale に u が乗る＝ΔS＝u・頭数の控え 0＝1 人あたりの能力は Productivity×発見の門・投入の値段 0＝mc 0）。
    /// 値段が mc を十分に超え（採算 1）、限界の率 2h＝+1 棟（旧の規則では Scale 0 の器の外は s＝−h で建たない錠）。</summary>
    [Fact]
    public void N2_Scale0の置く前の州の工場も1棟の産出で選ぶ()
    {
        var w = NewWorld();
        var c = w.Coef;
        var rs = new RootSupply(w);
        foreach (var r in w.Regions) r.SlotsPlaced = false;
        foreach (var r in w.Regions)
        {
            foreach (var b in r.Producers)
            {
                int lp = b.LaborPopIndex;
                if (!FactoryEquipment.Eligible(b) || b.Bankrupt || b.RecipeName == Simulation.HouseholdRecipeName || FactoryEquipment.SeatUnits(b, c, r.SlotsPlaced)) continue;
                if (lp < 0 || lp >= r.Pops.Count || !(r.Pops[lp].Size > 1.0) || !(Discovery.Gate(r, b) > 0) || !rs.Of(b) || Catalog.IsLaborGood(b.GoodId)) continue;
                if (!ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
                var cp = r.Producers.FirstOrDefault(q => !ReferenceEquals(q, b) && q.LaborPopIndex == lp && q.GoodId != b.GoodId && !q.Bankrupt && q.GoodId >= 0 && q.GoodId < r.Markets.Length
                                                         && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced));
                if (cp is null) continue;
                foreach (var q in r.Producers) if (q.LaborPopIndex == lp) q.LaborWeight = 0.0;
                b.LaborWeight = 1.0; cp.LaborWeight = 1.0; cp.Scale = 2.0;
                b.Scale = 0.0; b.BuiltScale = 0.0; b.MothballFrac = default; b.SubsidyRate = default; b.StateTarget = World.StateUnits(b, c, r.SlotsPlaced); b.SmoothedMargin = 0.5;
                b.LastCost = 0.0; b.LastRevenue = 0.0; b.MarginalCost = 0.0;
                foreach (var g in Enumerable.Range(0, r.Markets.Length)) if (g != b.GoodId) r.Markets[g].Price = 0.0;
                double mc = EconomyStep.MineralSelfCost(b, r, c, w) + EconomyStep.InputCostPerUnit(b, r, r, c);
                Assert.Equal(0.0, mc);
                double rp = Catalog.RefPrices[b.GoodId] * Math.Max(r.PriceLevel, 1e-9);
                r.Markets[b.GoodId].Price = 1.2 * rp;
                double h = HMonth(w), U = UnitPrice(w, r, b.GoodId), u = FactoryEquipment.UnitSeats(b, c, r.SlotsPlaced);
                double n = r.Pops[lp].Size;
                double df = u / (2.0 + u);
                double dV = 3.0 * h * U;
                b.HeadsLastMonth = 0.0; b.Capacity = 0.0;
                b.Productivity = dV / (n * df * 1.2 * rp) / Discovery.Gate(r, b);
                var v = UtilityAgent.FacilityBuildScore(w, r, b);
                Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
                Assert.Equal(2.0 * h, v.Signal, 9);
                Assert.Equal(1, Decide(w, b));
                return;
            }
        }
        Assert.Fail("置く前の州の席になる工場が無い");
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

    /// <summary>月の駆動の盤面：同じ盤面を 2 つ作り、片方だけ完成（BuiltScale＋u＝World の完成の処理の RGO の分）させる。</summary>
    private static (Bd Without, Bd With) TwoBoards(double scaleB, double builtB)
    {
        var a = Board(scaleB, builtB);
        var b = Board(scaleB, builtB);
        Assert.Equal(a.B.GoodId, b.B.GoodId);
        b.B.BuiltScale += b.W.Coef.FactoryBuildScale;
        return (a, b);
    }

    private static void Month(Bd bd) => EconomyStep.Run(bd.Rg, bd.W.Coef, 1.0, bd.W.Bank, bd.W);

    /// <summary>N4：完成させて EconomyStep を回すと、Scale の増え＝k×ΔS（ΔS＝F1−T0・T0＝max(F0, 1)＝2.0・F1＝2.5）・2 か月目の Capacity が増える。</summary>
    [Fact]
    public void N4_完成させて月を回すとScaleの増えが式のΔSと合う()
    {
        var (a, b) = TwoBoards(2.0, 2.0);
        var c = a.W.Coef;
        double ds = Math.Min(Math.Max(c.ScaleFloor, 2.0 + c.FactoryBuildScale), c.ScaleMax) - 2.0;
        Assert.True(ds > 0, "前提：ΔS が正 " + ds);
        Month(a); Month(b);
        Assert.False(a.B.Bankrupt || b.B.Bankrupt, "前提：倒産しない");
        Assert.Equal(RgoK(a.W) * ds, b.B.Scale - a.B.Scale, 9);
        Month(a); Month(b);
        Assert.True(b.B.Capacity > a.B.Capacity, "2 か月目の Capacity が増える " + a.B.Capacity + " → " + b.B.Capacity);
    }

    /// <summary>N5（v2 の高）：民間の目標 1 が床の後 0.7 より上の RGO（Scale 1.0・BuiltScale 0.2）は、1 棟の完成が Scale を動かさない（ΔS＝0）＝付加価値がどれだけ高くても率は −h で建たない。
    /// 同じ盤面を EconomyStep で 1 か月回すと、完成ありと無しの Scale の差は 0。</summary>
    [Fact]
    public void N5_民間の目標が床の後より上のRGOは建たない()
    {
        var bd = Board(1.0, 0.2);
        var c = bd.W.Coef;
        Assert.True(Math.Max(c.ScaleFloor, 0.2 + c.FactoryBuildScale) < 1.0, "前提：床の後が民間の目標 1 の下");
        PlaceRate(bd, 1.0, c.FactoryBuildScale, Rk(bd.W), 50.0, 50.0);   // ΔS を床の後−今の下限（u）と読めば 50h の率になる付加価値
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(-HMonth(bd.W), v.Signal, 12);
        Assert.Equal(0, Decide(bd.W, bd.B));

        var (a, b) = TwoBoards(1.0, 0.2);
        Month(a); Month(b);
        Assert.False(a.B.Bankrupt || b.B.Bankrupt, "前提：倒産しない");
        Assert.True(Math.Abs(b.B.Scale - a.B.Scale) <= RgoK(a.W) * c.FactoryBuildScale * 0.01, "完成が Scale を動かさない " + a.B.Scale + " / " + b.B.Scale);
    }

    /// <summary>N6（v の中）：Scale 0.5＜BuiltScale 2.0（追いつきの途中）の RGO は、効く増えを今の下限 2.0 から数える＝ΔS＝0.5（今の Scale からの 2.0 でない）・取り分も T0＝2.0 の上で数える。</summary>
    [Fact]
    public void N6_追いつきの途中の分を二重に数えない()
    {
        var bd = Board(0.5, 2.0);
        bd.Rg.Markets[bd.C.GoodId].Price = 0.0;   // (1980) 相手 C の v＝0（v̄＝0 の盤面）
        var c = bd.W.Coef;
        double ds = Math.Min(Math.Max(c.ScaleFloor, 2.0 + c.FactoryBuildScale), c.ScaleMax) - 2.0;
        double want = PlaceRate(bd, 2.0, ds, Rk(bd.W), 1.0, 50.0);
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(want, v.Signal, 9);
    }

    /// <summary>N7：写しの見張り。(a) EconomyStep.cs の規模の更新の式の字（catSpeed・floor・margin・subEff・scaleTarget・Toward）が写しを書いた時の字のまま（変われば SelfPlay.NonSeatScaleTarget を直す合図）。
    /// (b) 写しの値：mc＞0・補助の率 0.2・国の資金の割合 0.5 の盤面で T0＝clamp(1＋margin, F0, ScaleMax)（margin＝(値段×(1＋補助×資金×民間の持分)−mc)÷mc）を試験が自分で数えて合わせる。</summary>
    [Fact]
    public void N7_エンジンの規模の更新の式の写しを見張る()
    {
        string src = File.ReadAllText(Path.Combine(SimCoreDir(), "EconomyStep.cs"));
        string[] lines =
        [
            "double catMax = coef.ScaleMax, catSpeed = coef.ScaleAdjustSpeed;",
            "if (s.IsRgo && s.GoodId != Catalog.FishId)",
            "catSpeed = coef.ScaleAdjustSpeed * coef.RgoScaleSpeedFactor;",
            "double floor = Math.Min(Math.Max(coef.ScaleFloor, s.BuiltScale * (1.0 - s.MothballFrac.Value)), catMax);",
            "double margin = mc > Eps ? (clearPrice[gi] * (1.0 + subEff) - mc) / mc : 0;",
            "double subEff = s.SubsidyRate.Value * payRate * privFrac;",
            "double payRate = world?.FiscalFundingRatio.Value ?? 1.0;",
            "double privFrac = 1.0 - stateFrac;",
            "double stateFrac = World.StateProfitShare(s);",
            "double scaleTarget = Math.Clamp(1.0 + margin + (s.BuysLabor ? coef.InvestExtrapolationWeight * (margin - s.SmoothedMargin) : 0.0), floor, catMax);",
            "if (!eqS) s.Scale = PoliticalQuantities.Toward(s.Scale, scaleTarget, catSpeed);",
        ];
        foreach (var l in lines) Assert.True(src.Contains(l), "EconomyStep.cs の規模の更新の式が変わった（SelfPlay.NonSeatScaleTarget の写しを直す）：" + l);

        var bd = Board(2.0, 1.4);
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        var c = w.Coef;
        b.MarginalCost = 1.0; b.SubsidyRate = new Share(0.2); w.FiscalFundingRatio = new Share(0.5);
        double mc = EconomyStep.MineralSelfCost(b, rg, c, w) + EconomyStep.InputCostPerUnit(b, rg, rg, c);
        Assert.True(mc > 1e-9, "前提：mc が正 " + mc);
        rg.Markets[b.GoodId].Price = 1.5 * mc;
        double sub = 0.2 * 0.5 * (1.0 - World.StateProfitShare(b));
        Assert.True(sub > 0, "前提：補助が値段に乗る " + sub);
        double margin = (1.5 * mc * (1.0 + sub) - mc) / mc;
        double f0 = Math.Max(c.ScaleFloor, 1.4), f1 = Math.Min(Math.Max(c.ScaleFloor, 1.4 + c.FactoryBuildScale), c.ScaleMax);
        double t0 = Math.Clamp(1.0 + margin, f0, c.ScaleMax);
        Assert.True(t0 > f0 && t0 < f1, "前提：民間の目標が今の下限と床の後の間 " + t0);
        var got = UtilityAgent.NonSeatScaleTarget(w, rg, b, c.FactoryBuildScale);
        Assert.Equal(f0, got.F0, 12);
        Assert.Equal(f1, got.F1, 12);
        Assert.Equal(t0, got.T0, 12);
        Assert.Equal(RgoK(w), got.K, 15);
    }

    private static string SimCoreDir([CallerFilePath] string self = "")
        => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(self))!, "PriceOfBread.SimCore");
}
