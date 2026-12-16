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

    private static (World w, Region rg, Producer A, Producer B) Board(double seatsA, double seatsB)
    {
        var w = NewWorld();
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
        SteerNonSeat(w, rg, p, HMonth(w) * (k - 1.0));   // (1971) c282ns 器の外の個体は儲けの帳を読まない＝1 棟の限界の率を同じ h×(k−1) へ写す（席の当量の写しは消した）
    }

    /// <summary>(1971) c282ns 器の外の個体の盤面の置き（<see cref="SteerNonSeat"/> の前に、写す全ての個体へ先に掛ける＝後の置きが前の個体の W を動かさない）：
    /// 同じ POP の器の外の作り手（労働の財でない・席の道でない・〈倒産かつ席になる工場〉でない）の重みが 0 以下なら 1 に置き（開幕の世界は重みが未だ 0）、
    /// 席になる工場でない個体は休止を 0 に、Scale を今の下限 max(床, BuiltScale) へ下げる（1 棟の完成で下限が BuiltScale＋u へ上がり Scale が動く＝ΔS が正・何度掛けても同じ）。</summary>
    internal static void PrepNonSeat(World w, Region rg, Producer p)
    {
        var c = w.Coef;
        int lp = p.LaborPopIndex;
        if (FactoryEquipment.SeatUnits(p, c, rg.SlotsPlaced) || lp < 0 || lp >= rg.Pops.Count) return;
        foreach (var q in rg.Producers)
            if (q.LaborPopIndex == lp && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q)) && !(q.LaborWeight > 0)) q.LaborWeight = 1.0;
        if (!FactoryEquipment.Eligible(p))
        {
            p.MothballFrac = default;
            var t = UtilityAgent.NonSeatScaleTarget(w, rg, p, FactoryEquipment.UnitSeats(p, c, rg.SlotsPlaced));
            if (!(t.F1 > t.T0))
            {
                // (1975) c283ns 1 棟が Scale を動かさない盤面（棟の無い時の目標 T0 が床の後以上）：自分の費用を値段÷1.5（margin 0.5＝T0 1.5）に、
                // Scale の下限 BuiltScale を 1.5 に置く（1 棟で下限が 1.5＋u へ上がり Scale が動く＝ΔS が正）・国の目標 StateTarget は動かさない（番人の数える意志の件数を変えない）。
                double own = rg.Markets[p.GoodId].Price / 1.5 - EconomyStep.InputCostPerUnit(p, rg, rg, c);
                if (own > 0) { p.MarginalCost = 1.0; double r1 = EconomyStep.MineralSelfCost(p, rg, c, w); if (r1 > 0) p.MarginalCost = own / r1; }
                p.BuiltScale = Math.Max(p.BuiltScale, 1.5);
            }
            double fl = Math.Max(c.ScaleFloor, p.BuiltScale);
            if (p.Scale > fl) p.Scale = fl;
        }
    }

    /// <summary>(1971) c282ns 器の外の個体（席の道でない）の 1 棟の限界の率を <paramref name="rate"/> に置く写しの口（盤面の置きだけ・Assert の期待には使わない・先に <see cref="PrepNonSeat"/>）。
    /// 限界の率 s＝人数×Δf×v÷U−h が rate になる 1 人あたりの付加価値 v を解き、頭数の控えを 0（1 人あたりの能力＝Productivity×発見の門）にして Productivity を置く（U＝1 棟の値段）。
    /// Δf＝(a＋d)÷(W0＋d)−a÷W0・d＝重み×ΔS（席になる工場は u・それ以外は (1975) max(0, F1−T0)＝SelfPlay の写し NonSeatScaleTarget・a と W0 は T0 の上・k÷(k＋h) を掛ける）。値段が mc 以下・Δf が 0 なら置けない（そのまま）。</summary>
    internal static void SteerNonSeat(World w, Region rg, Producer p, double rate)
    {
        var c = w.Coef;
        int lp = p.LaborPopIndex;
        if (FactoryEquipment.SeatUnits(p, c, rg.SlotsPlaced) || lp < 0 || lp >= rg.Pops.Count) return;
        PrepNonSeat(w, rg, p);
        double W = 0.0;
        foreach (var q in rg.Producers)
            if (q.LaborPopIndex == lp && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q))) W += q.LaborWeight * q.Scale;
        double u = FactoryEquipment.UnitSeats(p, c, rg.SlotsPlaced);
        double ds = u, s0 = p.Scale, rk = 1.0;
        if (!FactoryEquipment.Eligible(p))
        {
            var t = UtilityAgent.NonSeatScaleTarget(w, rg, p, u);   // (1975) c283ns 効く増え ΔS＝max(0, F1−T0)・取り分は T0 の上・寄る速さ k÷(k＋h)
            ds = Math.Max(0.0, t.F1 - t.T0); s0 = t.T0; rk = t.K / (t.K + HMonth(w));
        }
        double a = p.LaborWeight * s0, d = p.LaborWeight * ds, W0 = W + p.LaborWeight * (s0 - p.Scale);
        double df = (a + d) / (W0 + d) - (W0 > 0 ? a / W0 : 0.0);
        double U = c.FactoryMaterialFrac.Value * Catalog.FactorySpec(p.GoodId).Cost / EconomyStep.BundleRef(c) / FactoryEquipment.SlotBundleCount(c) * SeatPrice(w, rg);
        double vNeed = (rate + HMonth(w)) * U / (rg.Pops[lp].Size * df * rk);
        double price = rg.Markets[p.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
        double prod = vNeed / (Discovery.Gate(rg, p) * EconomyStep.ProfitFactor(p, price, mc, c) * (price - mc));
        if (double.IsFinite(prod) && prod > 0) { p.Productivity = prod; p.HeadsLastMonth = 0; }
    }

    /// <summary>(1966) 州の財 g の席が正の作り手の儲けを π＝席×P×(h＋rate)＝州×財の信号の率 s＝rate に置く。</summary>
    internal static void ProfitRateGood(World w, Region rg, int g, double rate)
    {
        double P = SeatPrice(w, rg), h = HMonth(w);
        foreach (var p in rg.Producers) if (p.GoodId == g && p.Scale > 0) PrepNonSeat(w, rg, p);   // (1971) 置きを先に全て（後の置きが前の個体の W を動かさない）
        foreach (var p in rg.Producers) if (p.GoodId == g && p.Scale > 0) { Profit(p, p.Scale * P * (h + rate)); SteerNonSeat(w, rg, p, rate); }
    }

    /// <summary>(1966) 州の席が正の全ての作り手に <see cref="ProfitAsPrice"/> を掛ける（点数を読む直前に呼ぶ＝席を置き直した後の Scale で写す）。</summary>
    internal static void ProfitAsPriceAll(World w, Region rg)
    {
        foreach (var p in rg.Producers)
            if (p.Scale > 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length) PrepNonSeat(w, rg, p);   // (1971) 置きを先に全て（後の置きが前の個体の W を動かさない）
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

    /// <summary>S4（(1971) c282ns で旧の当量の規則の番人を新の規則へ書き換えた・㉜ の改め）：席の道の外（置く前の州）の個体の率は、儲けの帳 π を読まず 1 棟の限界の率で読む。
    /// 同じ盤面で π を 2 通りに置いても率は同じ・値段を mc 以下に置くと 1 棟で増える産出の儲けが 0＝率は −h（1 棟の値段で割ったハードル）で選ばない。旧（席の当量の平均の率）なら π で率が動く。</summary>
    [Fact]
    public void S4_席の道の外の個体は儲けの帳でなく1棟の限界の率で読む()
    {
        var (w, rg, a, b) = Board(4.0, 4.0);
        var c = w.Coef;
        rg.SlotsPlaced = false;
        foreach (var p in rg.Producers) p.StateTarget = World.StateUnits(p, c, false);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Assert.True(P > 0 && h > 0, $"前提：P {P} h {h}");
        Assert.False(FactoryEquipment.SeatUnits(b, c, rg.SlotsPlaced), "前提：B は席の道の外");
        Price(rg, b.GoodId, 1.2);
        Profit(b, 4.0 * P * h * 5.0);
        var v1 = UtilityAgent.FacilityBuildScore(w, rg, b);
        Profit(b, -4.0 * P * h * 5.0);
        var v2 = UtilityAgent.FacilityBuildScore(w, rg, b);
        Assert.True(v1.Excess > 0.05, "前提：値段の比は門を通る " + v1.Excess);
        Assert.True(double.IsFinite(v1.Signal), "前提：率が測れる " + v1.Signal);
        Assert.Equal(v1.Signal, v2.Signal);
        double mc = EconomyStep.MineralSelfCost(b, rg, c, w) + EconomyStep.InputCostPerUnit(b, rg, rg, c);
        rg.Markets[b.GoodId].Price = mc;
        Profit(b, 4.0 * P * h * 5.0);
        Assert.Equal(-h, UtilityAgent.FacilityBuildScore(w, rg, b).Signal, 12);
        Assert.Equal(0, Decide(w, a, b).B);
    }

    /// <summary>S5（反証の中）：上流の口の元は上流の財の信号。下流 T は値段が参照の 1.5 倍（0.05 の門の上）で投入 U の配給 0・儲けはハードルの下（s＝−1.5h）。
    /// 上流 U は値段が参照の 0.9 倍（本線の 0.05 の門の下＝本線では選ばれない）で儲けがハードルの 3 倍（s＝2h）。上流の口で U に +1・T は 0（下流の信号で上流を数えると選ばれない）。</summary>
    [Fact]
    public void S5_上流の口は上流の財の信号で選ぶ()
    {
        var w = NewWorld();
        Region? rg = null; Producer? T = null, U = null;
        foreach (var r in w.Regions)
        {
            foreach (var t in r.Producers.Where(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)))
            {
                var chain = ProductionDiag.ExplainCost(w, r, r.Producers.First(p => p.GoodId == t.GoodId));
                foreach (var it in chain.Items)
                {
                    if (it.IsLabor || !(it.Qty > 1e-9) || it.GoodId == t.GoodId) continue;
                    var u = World.FindFactory(r, it.GoodId);
                    if (u is null || !Buildable(r, u) || !new RootSupply(w).Of(u)) continue;
                    rg = r; T = t; U = u; break;
                }
                if (rg is not null) break;
            }
            if (rg is not null) break;
        }
        Assert.True(rg is not null, "投入の上流を建てられる州が無い");
        foreach (var p in rg!.Producers)
            if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
        foreach (var p in new[] { T!, U! }) { p.Scale = 4.0; p.Capacity = 4.0; p.Output = 4.0; p.SmoothedMargin = 0.5; }
        Price(rg, T!.GoodId, 1.5); Price(rg, U!.GoodId, 0.9);
        rg.Markets[U.GoodId].LastRation = new Share(0.0);
        double P = SeatPrice(w, rg), h = HMonth(w);
        Profit(T, -0.5 * h * 4.0 * P); Profit(U, 3.0 * h * 4.0 * P);
        var vt = UtilityAgent.FacilityBuildScore(w, rg, T); var vu = UtilityAgent.FacilityBuildScore(w, rg, U);
        Assert.True(vt.Excess > 0.05 && vt.Score < 0, $"前提：下流は門の上で点数が負 {vt.Excess} {vt.Score}");
        Assert.True(vu.Excess <= 0.05, "前提：上流は本線の門の下 " + vu.Excess);
        Assert.Equal(2.0 * h, vu.Signal, 9);
        int t0 = T.StateTarget, u0 = U.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(0, T.StateTarget - t0);
        Assert.Equal(1, U.StateTarget - u0);
    }
}
