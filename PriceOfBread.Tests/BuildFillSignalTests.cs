using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1985) c285fo 国営の建設の点数に埋まり（FillOf）を掛けない＝信号の率 s が埋まりを既に読む（二重計上を外した）機構の番人。
/// 事前登録 measurements/m1985_20261217_prereg_fo.txt §5 の F1〜F3。盤面は試験の中で置く。期待の埋まりは試験が自分の式（min(産出÷能力, 1)）で数える。
/// 突然変異（使い捨ての木）：μ1 本線の掛けを戻す→F1 赤／μ2 上流の口の掛けを戻す→F3 赤（measurements/m1985_20261217/mutation.txt）。</summary>
[Collection("Instruments")]
public class BuildFillSignalTests
{
    private static bool Buildable(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    private static double SeatPrice(World w, Region rg)
        => FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);

    private static double HMonth(World w) => w.GovBondRatePerYear.Value / 12.0;

    /// <summary>席・能力・産出を手で置く（試験の埋まり＝産出÷能力）。</summary>
    private static void Seat(Producer p, double seats, double fill) { p.Scale = seats; p.Capacity = seats; p.Output = seats * fill; }

    /// <summary>儲け π を手で置く（s＝π÷(席×P)−h）。</summary>
    private static void Profit(Producer p, double pi) { p.LastCost = 10.0; p.LastRevenue = 10.0 + pi; }

    private static double OwnFill(Producer p) => p.Capacity > 0 ? Math.Min(p.Output / p.Capacity, 1.0) : double.NaN;

    /// <summary>イギリスの開幕・着工の律速を開き・世界の値段を外し・全ての州の値段を参照の半分（0.05 の門の下）・配給 1・置き済み・国営の意志を今の棟に揃える。</summary>
    private static World Nation()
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

    /// <summary>F1：同じ州・同じ財の 2 つの席の工場（棟が載る個体 T は埋まり 0.05・もう一方 N は埋まり 1・同じ席 4）＝州×財の集めが同じ＝s が同じ。
    /// 州の住民層の失業を 0 に置く（失業の重みを外す）＝点数は s そのもの。点数は埋まりに依らず同じで正。μ1〈本線の掛けを戻す〉で T＝N×0.05＝赤。</summary>
    [Fact]
    public void F1_信号が同じなら埋まりが違っても点数は同じ()
    {
        var w = Nation();
        int boards = 0;
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(r, p)).ToList();
            foreach (var grp in ok.GroupBy(p => p.GoodId))
            {
                var t = World.FindFactory(r, grp.Key);
                if (t is null || !grp.Contains(t) || grp.Count() < 2) continue;
                var n = grp.First(p => !ReferenceEquals(p, t));
                Price(r, t.GoodId, 4.0);
                foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
                foreach (var pop in r.Pops) pop.UnemploymentRate = new Share(0.0);
                Seat(t, 4.0, 0.05); Seat(n, 4.0, 1.0);
                double P = SeatPrice(w, r), h = HMonth(w);
                Profit(t, 3.0 * h * 4.0 * P); Profit(n, 3.0 * h * 4.0 * P);   // 集めの s＝(Σπ−h×8P)÷8P＝2h
                Assert.True(OwnFill(t) < 0.1 && OwnFill(n) > 0.99, $"前提：埋まり T {OwnFill(t)} N {OwnFill(n)}");
                var vt = UtilityAgent.FacilityBuildScore(w, r, t); var vn = UtilityAgent.FacilityBuildScore(w, r, n);
                Assert.Equal(2.0 * h, vt.Signal, 12);
                Assert.Equal(vt.Signal, vn.Signal, 15);
                Assert.True(vt.Score > 0, "点数が正でない " + vt.Score);
                Assert.Equal(vn.Score, vt.Score, 15);
                Assert.Equal(vt.Signal, vt.Score, 15);   // 失業 0＝点数は s そのもの（埋まりを掛けない）
                boards++;
                break;
            }
            if (boards > 0) break;
        }
        Assert.Equal(1, boards);
    }

    /// <summary>F2（月の駆動・二重でない証拠）：同じ種の 2 つの世界で同じ州の投入のある席の工場 T に、両方の州を EconomyStep.Run で 1 か月回した後、儲けのある工場のうち埋まりの最も高い物を選び（埋まりを掛けていたのは正の点数だけ＝儲けの側。損の工場は産出が減ると損も減る）、片方だけ月の初めの投入の充足を 0.2 倍に置いてもう 1 か月。
    /// 埋まり（試験の式）の低い側は s（エンジンの帳の π から）も低い＝s が埋まりを既に読む。前提の試験（s の式はこの線で変えない）。</summary>
    [Fact]
    public void F2_埋まりの低い工場は月の駆動で信号の率も低い()
    {
        World Make()   // 値段は開幕のまま（参照の半分へ下げない＝採算のある工場が月に産出する）
        {
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
            var w = sim.Nations[2].World;
            foreach (var r in w.Regions) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);   // 1 か月目（能力と産出をエンジンで作る）
            return w;
        }
        var wa = Make(); var wb = Make();
        int ri = -1, pi = -1; double best = 0;   // 儲け（π＞0）のある工場のうち埋まり（試験の式）の最も高い物（同じ埋まりなら先の州・先の個体）＝点数が正の側（埋まりを掛けていたのは正の点数だけ）
        for (int i = 0; i < wa.Regions.Count; i++)
        {
            var r = wa.Regions[i];
            for (int j = 0; j < r.Producers.Count; j++)
            {
                var p = r.Producers[j];
                if (!Buildable(r, p) || p.Inputs.Count == 0 || !ReferenceEquals(World.FindFactory(r, p.GoodId), p) || !(p.Scale > 0) || !(p.Capacity > 0) || !(p.LastRevenue - p.LastCost > 0)) continue;
                double f = OwnFill(p);
                if (f > best) { best = f; ri = i; pi = j; }
            }
        }
        Assert.True(ri >= 0, "投入のある席の工場で儲けと産出のある物が無い");
        var ra = wa.Regions[ri]; var rb = wb.Regions[ri];
        var ta = ra.Producers[pi]; var tb = rb.Producers[pi];
        Assert.Equal(ta.GoodId, tb.GoodId);
        tb.LastInputFill = 0.2 * tb.LastInputFill;
        EconomyStep.Run(ra, wa.Coef, 1.0, wa.Bank, wa);
        EconomyStep.Run(rb, wb.Coef, 1.0, wb.Bank, wb);
        double fa = OwnFill(ta), fb = OwnFill(tb);
        Assert.True(double.IsFinite(fa) && double.IsFinite(fb) && fb < fa, $"前提：埋まり 高 {fa} 低 {fb}（{Catalog.Goods[ta.GoodId].Name} 能力 {ta.Capacity}/{tb.Capacity} 産出 {ta.Output}/{tb.Output} 充足 {ta.LastInputFill}/{tb.LastInputFill}）");
        ra.SlotsPlaced = true; rb.SlotsPlaced = true;   // 席の道で s を読む（π はこの月のエンジンの帳）
        double sa = UtilityAgent.FacilityBuildScore(wa, ra, ta).Signal, sb = UtilityAgent.FacilityBuildScore(wb, rb, tb).Signal;
        Assert.True(double.IsFinite(sa) && double.IsFinite(sb), $"s が測れない {sa} {sb}");
        Assert.True(sb < sa, $"埋まりの低い工場の s が低くない（高 {fa}:{sa}・低 {fb}:{sb}）");
    }

    /// <summary>F3：上流の口（DecideQuarter を通る）。下流 T（値段は参照の 2 倍・埋まり 1・s＝h）・投入 U の配給 0。上流 U（値段は参照の 0.9 倍＝本線の 0.05 の門の下・s＝2h）。
    /// U の埋まりを 1 と 0.05 の 2 つの盤面で回し、どちらも U に +1・T に 0（上流の口の点数 2h×(1＋(1−不足の充足))＞h＝埋まりに依らない）。
    /// μ2〈上流の口の掛けを戻す〉で埋まり 0.05 の盤面は 0.2h 以下＜h＝T に +1＝赤。</summary>
    [Fact]
    public void F3_上流の口の点数も埋まりを掛けない()
    {
        var got = new List<(int T, int U)>();
        foreach (double fillU in new[] { 1.0, 0.05 })
        {
            var w = Nation();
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
            foreach (var pop in rg.Pops) pop.UnemploymentRate = new Share(0.0);
            Seat(T!, 4.0, 1.0); Seat(U!, 4.0, fillU);
            T!.SmoothedMargin = 0.5; U!.SmoothedMargin = 0.5;
            Price(rg, T.GoodId, 2.0); Price(rg, U.GoodId, 0.9);
            rg.Markets[U.GoodId].LastRation = new Share(0.0);
            double P = SeatPrice(w, rg), h = HMonth(w);
            Profit(T, 2.0 * h * 4.0 * P); Profit(U, 3.0 * h * 4.0 * P);
            var vt = UtilityAgent.FacilityBuildScore(w, rg, T); var vu = UtilityAgent.FacilityBuildScore(w, rg, U);
            Assert.Equal(h, vt.Score, 9);                       // 本線の T＝s＝h（失業 0）
            Assert.True(vu.Excess <= 0.05, "前提：上流は本線の門の下 " + vu.Excess);
            Assert.Equal(2.0 * h, vu.Signal, 9);
            Assert.True(Math.Abs(OwnFill(U) - fillU) < 1e-12, "前提：上流の埋まり " + OwnFill(U));
            int t0 = T.StateTarget, u0 = U.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            got.Add((T.StateTarget - t0, U.StateTarget - u0));
        }
        Assert.Equal(2, got.Count);
        Assert.Equal((0, 1), got[0]);
        Assert.Equal((0, 1), got[1]);   // 上流の埋まり 0.05 でも同じ選び
    }
}
