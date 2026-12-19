using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2073) c306bp 工事の採算の窓口は州の物価水準（Region.PriceLevel）に依らない。事前登録 measurements/m2073_20261219_prereg_bp.txt の T1〜T3。
/// 採算率 FactoryBuildAfford は束の現在費用÷参照費用の比だけで決まる（費用は州の市場の値段の束＝名目）。窓口＝EconomyStep.AccumulateFactoryBuild・World.ConstructionMaterialPerMonth・World.StepConstruction が
/// 採算率に PriceLevel を掛ける誤りを見張る。盤面は同じ世界を 2 つ作り、違いは PriceLevel（1.0 と 2.0）だけ・市場の値段と在庫は同じ。
/// 突然変異（measurements/m2073_20261219_mut_bp.txt）：μ1 EconomyStep の buildAfford に PriceLevel を掛ける→T3 赤・μ2 World.ConstructionMaterialPerMonth の u に掛ける→T1 赤・μ3 StepConstruction の buildAfford に掛ける→T2 赤。</summary>
[Collection("Instruments")]
public class BuildAffordPriceLevelTests
{
    private const double PlLo = 1.0, PlHi = 2.0;

    /// <summary>同じ世界を作り、州ri の建設の束 4 財の値段を参照価格×半減点倍率（採算 0.5 付近）に置き、着工中の工場を置く。PriceLevel だけ引数で違える。</summary>
    private static (World w, Region r, Producer p) Board(double priceLevel, bool building)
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
        double k = c.FactoryBuildPriceCeil * EconomyStep.BundleRef(c) / EconomyStep.BundleCost(r, c);   // 束の費用÷参照＝半減点の倍率（採算 0.5）
        for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++) r.Markets[g].Price *= k;
        r.PriceLevel = priceLevel;
        w.SetTreasuryRaw(1e9); w.FiscalFundingRatio = new Share(1.0);
        double afford = c.FactoryBuildAfford(EconomyStep.BundleCost(r, c), EconomyStep.BundleRef(c));
        Assert.True(afford > 0.1 && afford < 0.9, "前提：採算が 0 と 1 に張り付いていない " + afford);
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
}
