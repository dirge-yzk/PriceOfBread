using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2073) c306bp 工事の採算の窓口は州の物価水準（Region.PriceLevel）に依らない。事前登録 measurements/m2073_20261219_prereg_bp.txt の T1〜T3。
/// 採算率 FactoryBuildAfford は束の現在費用÷参照費用の比だけで決まる（費用は州の市場の値段の束＝名目）。窓口＝EconomyStep.AccumulateFactoryBuild・World.ConstructionMaterialPerMonth・World.StepConstruction が
/// 採算率に PriceLevel を掛ける誤りを見張る。盤面は同じ世界を 2 つ作り、違いは PriceLevel（1.0 と 2.0）だけ・市場の値段と在庫は同じ。
/// (2203) c339sb 着工の床（採算率 0.15 未満は着工 0）を消し、採算率を World.ConstructionAfford(州, 係数) の 1 本にした（台帳 A141）。T4〜T6 を足した＝事前登録 measurements/m2203_20261223_prereg_sb.txt・突然変異 measurements/m2203_20261223_mutants.txt。
/// 突然変異（measurements/m2073_20261219_mut_bp.txt）：μ1 EconomyStep の buildAfford に PriceLevel を掛ける→T3 赤・μ2 World.ConstructionMaterialPerMonth の u に掛ける→T1 赤・μ3 StepConstruction の buildAfford に掛ける→T2 赤。</summary>
[Collection("Instruments")]
public class BuildAffordPriceLevelTests
{
    private const double PlLo = 1.0, PlHi = 2.0;

    /// <summary>手の式：採算率 a(x)＝1÷(1＋(x÷2.5)の 4 乗)。x＝束の費用÷参照の費用。</summary>
    private static double A(double x) => 1.0 / (1.0 + Math.Pow(x / 2.5, 4));

    /// <summary>同じ世界を作り、州ri の建設の束の値段を〈束の費用÷参照＝bundleMul〉に置き（既定 2.5＝採算率 0.5）、着工中の工場を置く。PriceLevel だけ引数で違える。</summary>
    private static (World w, Region r, Producer p) Board(double priceLevel, bool building, double bundleMul = 2.5)
    {
        var sim = FactorySlotLinkTests.Make(); sim.Run(1);
        var w = sim.World; var c = w.Coef;
        int ri = -1, pi = -1;
        for (int i = 0; i < w.Regions.Count && ri < 0; i++)
        {
            var r0 = w.Regions[i];
            if (!r0.SlotsPlaced) continue;
            for (int j = 0; j < r0.Producers.Count; j++)
            {
                var p0 = r0.Producers[j];
                if (FactoryEquipment.Eligible(p0) && p0.Scale > 0 && !p0.Bankrupt && p0.ConstructionLeft <= 0 && Discovery.Gate(r0, p0) > 0 && ReferenceEquals(World.FindFactory(r0, p0.GoodId), p0)) { ri = i; pi = j; break; }
            }
        }
        Assert.True(ri >= 0, "前提：着工できる州と財が無い");
        var r = w.Regions[ri]; var p = r.Producers[pi];
        for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++) r.Markets[g].Price = Catalog.RefPrices[g];   // 値段は PriceLevel に掛けない＝2 つの盤で同じ名目の値段
        double k = bundleMul * EconomyStep.BundleRef(c) / EconomyStep.BundleCost(r, c);
        for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++) r.Markets[g].Price *= k;
        r.PriceLevel = priceLevel;
        w.SetTreasuryRaw(1e9); w.FiscalFundingRatio = new Share(1.0);
        double mul = EconomyStep.BundleCost(r, c) / EconomyStep.BundleRef(c), afford = World.ConstructionAfford(r, c);
        Assert.True(Math.Abs(mul / bundleMul - 1.0) < 1e-9, $"前提：束の費用÷参照 {mul} は {bundleMul}");
        Assert.True(Math.Abs(afford - A(bundleMul)) < 1e-9, $"前提：採算率 {afford} は手の式の {A(bundleMul)}");
        var fs = Catalog.FactorySpec(p.GoodId);
        p.ConstructionLeft = building ? fs.Quarters * (double)Calendar.DaysPerQuarter : 0;
        p.ConstructionPayPerDay = building ? (1.0 - c.FactoryMaterialFrac.Value) * fs.Cost / (Math.Max(1, fs.Quarters) * (double)Calendar.DaysPerQuarter) : 0;
        return (w, r, p);
    }

    /// <summary>T1：建設の材料の月の費用（World.ConstructionMaterialPerMonth）は PriceLevel に依らない（μ2 で赤）。</summary>
    [Fact]
    public void T1_建設の材料の月の費用は物価水準に依らない()
    {
        var (wa, ra, pa) = Board(PlLo, true); var (wb, rb, pb) = Board(PlHi, true);
        double a = World.ConstructionMaterialPerMonth(ra, pa, wa.Coef), b = World.ConstructionMaterialPerMonth(rb, pb, wb.Coef);
        Assert.True(a > 1e-9, "前提：材料の月の費用が立つ " + a);
        Assert.True(Math.Abs(b / a - 1.0) < 1e-12, $"PriceLevel {PlHi} の盤 {b} は {PlLo} の盤 {a} と等しいはず");
    }

    /// <summary>T2：StepConstruction の後の工事の残りの減りは PriceLevel に依らない（μ3 で赤）。</summary>
    [Fact]
    public void T2_工事の進みは物価水準に依らない()
    {
        var (wa, ra, pa) = Board(PlLo, true); var (wb, rb, pb) = Board(PlHi, true);
        double a0 = pa.ConstructionLeft, b0 = pb.ConstructionLeft;
        wa.StepConstruction(1); wb.StepConstruction(1);
        double da = a0 - pa.ConstructionLeft, db = b0 - pb.ConstructionLeft;
        Assert.True(da > 1e-6 && da < 1.0 - 1e-6, "前提：進みが採算で細っている " + da);
        Assert.True(Math.Abs(db / da - 1.0) < 1e-12, $"PriceLevel {PlHi} の進み {db} は {PlLo} の進み {da} と等しいはず");
    }

    /// <summary>T3：EconomyStep.Run の建設の束の需要の増え（工事あり−工事なしの同じ物価水準の双子）は PriceLevel に依らない（μ1 で赤）。</summary>
    [Fact]
    public void T3_建設の材料の需要は物価水準に依らない()
    {
        double[] gain = new double[2]; double[] pl = [PlLo, PlHi];
        for (int i = 0; i < 2; i++)
        {
            var (wa, ra, _) = Board(pl[i], true); var (wc, rc, _) = Board(pl[i], false);
            EconomyStep.Run(ra, wa.Coef); EconomyStep.Run(rc, wc.Coef);
            int g0 = EconomyStep.BundleOf(ra, wa.Coef).G0;
            gain[i] = ra.Markets[g0].LastDemand - rc.Markets[g0].LastDemand;
        }
        Assert.True(gain[0] > 1e-9, "前提：工事の材料の需要が立つ " + gain[0]);
        Assert.True(Math.Abs(gain[1] / gain[0] - 1.0) < 1e-9, $"PriceLevel {PlHi} の需要の増え {gain[1]} は {PlLo} の {gain[0]} と等しいはず");
    }

    /// <summary>T4：建材が参照の 10 倍でも着工でき、工事が遅いだけ（1 日の残りの減り＝a(10)＝1÷257）。着工の床を戻すと赤（μ1）。</summary>
    [Fact]
    public void T4_建材が高くても着工でき工事が遅いだけ()
    {
        var (w, r, p) = Board(PlLo, false, 10.0);
        int ri = w.Regions.IndexOf(r);
        var (ok, why) = w.CanBuildFactory(ri, p.GoodId);
        Assert.True(ok, "建材が 10 倍で着工の可否が不可：" + why);
        Assert.True(w.BuildFactory(ri, p.GoodId), "建材が 10 倍で着工が拒まれた");
        double left = p.ConstructionLeft;
        Assert.True(left > 1.0, "前提：工事の残り " + left);
        w.StepConstruction(1);
        double d = left - p.ConstructionLeft;
        Assert.True(Math.Abs(d - 0.00389105) < 1e-8, $"1 日の残りの減り {d} は a(10)＝0.00389105 のはず");
    }

    /// <summary>T5：国の請求の工事の工賃＝満額の 1 か月分×採算率（束の費用が参照の 2.5 倍なら半分）。払い（StepConstruction の 30 日）とも同じ額。請求を満額へ戻すと赤（μ2）。</summary>
    [Fact]
    public void T5_請求の工賃は満額に採算率を掛けた額で払いと同じ()
    {
        var (w, r, p) = Board(PlLo, true);
        p.LastCost = 0; p.LastRevenue = 0;   // 先月の損益 0＝国営の赤字の請求は 0
        var fs = Catalog.FactorySpec(p.GoodId);
        double want = 0.4 * fs.Cost / (fs.Quarters * 90.0) * 30.0 * 0.5;   // 手の式：工賃の割合 0.4×費用÷工期の日数×30 日×採算率 0.5
        double claims = 0;
        Simulation.AddStateClaim(p, r, w, ref claims);
        Assert.True(want > 0 && Math.Abs(claims / want - 1.0) < 1e-9, $"請求の工賃 {claims} は {want} のはず");
        Assert.True(p.ConstructionLeft > 30.0, "前提：1 か月では完成しない " + p.ConstructionLeft);
        double t0 = w.Treasury.Value;
        w.StepConstruction(30);
        double paid = t0 - w.Treasury.Value;
        Assert.True(Math.Abs(paid / want - 1.0) < 1e-6, $"1 か月の払い {paid} は請求 {want} と同じはず");
    }

    /// <summary>T6：採算率 0（束の費用が参照の 1e80 倍）は 0 のまま返り、工事も材料の費用も 0（0 を 1 へ替えると満額で進む＝μ5 で赤）。</summary>
    [Fact]
    public void T6_採算率0なら工事は進まず材料の費用も0()
    {
        var (w, r, p) = Board(PlLo, true, 1e80);
        Assert.Equal(0.0, World.ConstructionAfford(r, w.Coef));
        Assert.Equal(0.0, World.ConstructionMaterialPerMonth(r, p, w.Coef));
        double left = p.ConstructionLeft, t0 = w.Treasury.Value;
        w.StepConstruction(1);
        Assert.Equal(left, p.ConstructionLeft); Assert.Equal(t0, w.Treasury.Value);
    }

    /// <summary>T7：材料の月の買い（EconomyStep.AccumulateFactoryBuild）は満額の月の束×採算率。需要の増え（工事あり−工事なしの双子）が手の式と一致する。買いが採算率を読まない形（満額）は赤（μ7）。</summary>
    [Fact]
    public void T7_材料の買いは満額に採算率を掛けた量()
    {
        var (wa, ra, pa) = Board(PlLo, true); var (wc, rc, _) = Board(PlLo, false);
        var c = wa.Coef; var fs = Catalog.FactorySpec(pa.GoodId); int b = Catalog.BuildingId;
        double refCost = c.ConsBuilding * Catalog.RefPrices[b] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId];
        double want = c.ConsBuilding * 0.6 * fs.Cost / (fs.Quarters * 3.0) / refCost * 0.5;   // 手の式：建造物の量×(材料の割合 0.6×費用÷工期の月数÷束の参照の費用)×採算率 0.5
        EconomyStep.Run(ra, wa.Coef); EconomyStep.Run(rc, wc.Coef);
        double gain = ra.Markets[b].LastDemand - rc.Markets[b].LastDemand;
        Assert.True(want > 0 && Math.Abs(gain / want - 1.0) < 1e-9, $"建造物の需要の増え {gain} は {want} のはず");
    }
}
