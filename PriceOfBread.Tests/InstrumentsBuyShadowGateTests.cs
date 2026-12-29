using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1972) 線 c282bs：計器の鏡 <c>Instruments.BsPHat</c> の未発明の門を、エンジン <c>EconomyStep.SupplyTargetAt</c> と同じ <c>!(gate &gt; 0)</c> にそろえた件の試験。
/// 事前登録 measurements/m1972_20261217_prereg_bs.txt [3]。P0＝今の盤面の前提（門 0 の役務の作り手は、発見の行を持つ〈消毒の診療〉だけ・州ごとに 1 つ・鏡もエンジンも 0）・T1＝役務の作り手に門 0 を渡すと鏡もエンジンも 0・T2＝労働財も同じ。
/// 期待値はエンジンの純関数 SupplyTargetAt から作る（鏡の式を写さない）。
/// </summary>
[Collection("Instruments")]
public class InstrumentsBuyShadowGateTests
{
    private const ulong Seed = 1789UL;
    private static MultiNationSim Make(int quarters)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()], Seed, _ => new UtilityAgent());
        sim.DiplomacyFrozen = true;
        sim.StartWarmup();
        for (int q = 0; q < quarters; q++) sim.StepQuarter();
        return sim;
    }
    private static IEnumerable<(World W, Region R, Producer P)> All(MultiNationSim sim)
    {
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Producers)
            if (p.GoodId >= 0 && p.GoodId < r.Markets.Length) yield return (n.World, r, p);
    }
    private static bool IsLabor(Producer p) => p.GoodId is Catalog.LaborId or Catalog.FarmLaborId;
    private static bool IsBaumol(Producer p) => Catalog.Goods[p.GoodId].Tier == GoodTier.Service && !IsLabor(p);

    [Fact]
    public void P0_今の盤面で門の閉じた役務は開幕前の発見を待つ消毒の診療だけで_鏡もエンジンも0()
    {
        var sim = Make(8);
        int rows = 0, shut = 0, waiting = 0;
        foreach (var (w, r, p) in All(sim))
        {
            if (!IsBaumol(p)) continue;
            rows++;
            if (Discovery.Gate(r, p) > 0) continue;
            if (p.RecipeName != "消毒の診療" || p.DiscoveryRow < 0) { shut++; continue; }
            waiting++;
            Assert.Equal(0.0, EconomyStep.SupplyTargetAt(p, r, w.Coef, w, Discovery.Gate(r, p), out _)); Assert.Equal(0.0, Instruments.BsPHat(p, r, w.Coef, w, Discovery.Gate(r, p), p.Output));
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_bs_gate_p0.txt"), $"serviceRows={rows} gateShut={shut} waiting={waiting}\n");
        Assert.True(rows >= 100, "調べた役務の行が少ない " + rows);
        Assert.Equal(0, shut);
        int regions = 0; foreach (var n in sim.Nations) regions += n.World.Regions.Count;
        Assert.True(regions > 0); Assert.Equal(regions, waiting);
    }

    private static void ShutRow(bool wantBaumol)
    {
        var sim = Make(4);
        int found = 0;
        foreach (var (w, r, p) in All(sim))
        {
            if (wantBaumol ? !IsBaumol(p) : !IsLabor(p)) continue;
            if (!(p.Capacity > 0) || !(Discovery.Gate(r, p) > 0)) continue;
            double floor = w.Coef.TargetStockFloor;
            p.LastInputFill = 1.0; r.Markets[p.GoodId].Price = 1e6; p.Output = System.Math.Max(p.Output, 10 * floor);
            var c = w.Coef;
            double open = EconomyStep.SupplyTargetAt(p, r, c, w, 1.0, out _);
            if (!(open > 0)) continue;
            double engShut = EconomyStep.SupplyTargetAt(p, r, c, w, 0.0, out _);
            double hatShut = Instruments.BsPHat(p, r, c, w, 0.0, p.Output);
            double hatOpen = Instruments.BsPHat(p, r, c, w, 1.0, p.Output);
            Assert.True(engShut == 0.0, $"エンジンが門 0 で 0 でない {engShut}");
            Assert.True(hatShut == 0.0, $"計器の鏡が門 0 で 0 でない {hatShut}（{Catalog.Goods[p.GoodId].Name}）");
            Assert.True(System.Math.Abs(open - hatOpen) <= 1e-12 * System.Math.Max(1.0, open), $"門を開けた行が合わない {open}/{hatOpen}");
            if (++found >= 20) break;
        }
        Assert.True(found >= 5, "手で置いた行が少ない " + found);
    }

    [Fact] public void T1_役務の作り手に門0を渡すと鏡もエンジンも0() => ShutRow(true);
    [Fact] public void T2_労働財も門0なら0() => ShutRow(false);
}
