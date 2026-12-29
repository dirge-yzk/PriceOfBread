using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>
/// (1948) 線 c276sg：役務の製法も発見の門を同じに読む（能力の倍率・未発明の判定・引退の判定）。事前登録 measurements/m1948_20261216_prereg_sg.txt。
/// P0＝発見の行を持たない役務（労働を除く）の作り手の門は全て 1.0 ちょうど・発見の行を持つ役務（消毒の診療）は開幕の 8 四半期で全て 0。T1＝門 0 の役務の作り手は能力 0・産出 0・Scale 0。
/// T2＝門 1 の役務は旧と同じ（対照）。T3＝労働の 2 財は門 0 でも引退しない（除外を残す番人）。期待は手で書く（0 と正）。
/// </summary>
[Collection("Instruments")]
public class ServiceDiscoveryGateTests
{
    private readonly ITestOutputHelper _o;
    public ServiceDiscoveryGateTests(ITestOutputHelper o) { _o = o; }
    private const ulong Seed = 1789UL;

    private static MultiNationSim Make()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()], Seed, _ => new UtilityAgent());
        sim.DiplomacyFrozen = true;
        sim.StartWarmup();
        return sim;
    }

    private static bool IsLabor(int g) => g is Catalog.LaborId or Catalog.FarmLaborId;
    private static bool ServiceNonLabor(int g) => Catalog.Goods[g].Tier == GoodTier.Service && !IsLabor(g);

    private static IEnumerable<(World W, Region R, Producer P)> All(MultiNationSim sim)
    {
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Producers)
            if (p.GoodId >= 0 && p.GoodId < r.Markets.Length) yield return (n.World, r, p);
    }

    [Fact]
    public void P0_発見の行を持たない役務の門は全て1_消毒の診療は開幕に全て0()
    {
        var sim = Make();
        int rows = 0, bad = 0, laborGate0Scale = 0, laborGate0 = 0, regions = 0, gated = 0, gatedOpen = 0;
        for (int q = 0; q < 8; q++)
        {
            sim.StepQuarter();
            foreach (var n in sim.Nations) regions += n.World.Regions.Count;
            foreach (var (w, r, p) in All(sim))
            {
                double g = Discovery.Gate(r, p);
                if (ServiceNonLabor(p.GoodId) && p.DiscoveryRow >= 0) { gated++; Assert.Equal("消毒の診療", p.RecipeName); if (g != 0.0 || p.Capacity != 0 || p.Output != 0) gatedOpen++; continue; }
                if (ServiceNonLabor(p.GoodId)) { rows++; if (g != 1.0) bad++; }
                else if (IsLabor(p.GoodId) && !(g > 0)) { laborGate0++; if (p.Scale > 0) laborGate0Scale++; }
            }
        }
        _o.WriteLine($"P0 rows={rows} gateNot1={bad} laborGate0Rows={laborGate0} laborGate0ScalePositive={laborGate0Scale}");
        Assert.True(rows >= 500, "調べた行の数の下限 " + rows);
        Assert.Equal(0, bad);
        Assert.True(regions > 0); Assert.Equal(regions, gated); Assert.Equal(0, gatedOpen);   // 州ごとに 1 つ・どれも眠ったまま
    }

    private static Producer? Pick(MultiNationSim sim, Func<int, bool> good, out World w, out Region r, Func<Producer, bool>? extra = null)
    {
        foreach (var (w0, r0, p0) in All(sim))
            if (good(p0.GoodId) && (extra == null || extra(p0))) { w = w0; r = r0; return p0; }
        w = null!; r = null!; return null;
    }

    [Fact]
    public void T1_門0の役務は能力0_産出0_Scale0()
    {
        var sim = Make();
        sim.StepQuarter();
        // 未発見の行を門にする：発見の表の最後の行（1783 年は未発見）。
        int row = Catalog.Discoveries.Length - 1;
        var p = Pick(sim, g => g == Catalog.EducationId, out var w, out var r, x => x.Capacity > 0)!;
        Assert.NotNull(p);
        Assert.False(r.Discovered[row], "前提：その行は未発見");
        p.OpenedByRow = row;   // 門 0（Gate は OpenedByRow が未発見なら 0）
        Assert.Equal(0.0, Discovery.Gate(r, p));
        p.Scale = 1.0; p.LastInputFill = 1.0; p.Output = 5.0;
        r.Markets[p.GoodId].Price *= 50.0;
        double sup = EconomyStep.SupplyTargetAt(p, r, w.Coef, w, 0.0, out _);
        Assert.Equal(0.0, sup);   // b：未発明の判定
        // 対照：同じ作り手を門 1 で読むと正（何もしない実装では緑にならない）
        double open = EconomyStep.SupplyTargetAt(p, r, w.Coef, w, 1.0, out _);
        Assert.True(open > 0.0, "対照：門 1 の産出は正 " + open);
        p.Capacity = 123.0;
        sim.StepQuarter();
        Assert.Equal(0.0, p.Capacity);   // a：能力の倍率に門
        Assert.Equal(0.0, p.Scale);      // c：引退
        Assert.Equal(0.0, p.Output);
    }

    [Fact]
    public void T2_門1の役務は能力が正のまま()
    {
        var sim = Make();
        for (int q = 0; q < 2; q++) sim.StepQuarter();
        int n = 0;
        foreach (var (w, r, p) in All(sim))
            if (ServiceNonLabor(p.GoodId) && p.GoodId != Catalog.AdvLaborId && Discovery.Gate(r, p) == 1.0 && r.Pops[p.LaborPopIndex].Size > 0)
            { if (p.GoodId == Catalog.EducationId && p.Capacity > 0 && p.Scale > 0) n++; }
        Assert.True(n >= 3, "門 1 の教育の作り手で能力と Scale が正の数 " + n);
    }

    [Fact]
    public void T3_労働の2財は門0でも引退しない()
    {
        var sim = Make();
        sim.StepQuarter();
        int row = Catalog.Discoveries.Length - 1;
        var p = Pick(sim, IsLabor, out var w, out var r, x => x.Scale > 0)!;
        Assert.NotNull(p);
        p.OpenedByRow = row;
        Assert.Equal(0.0, Discovery.Gate(r, p));
        double before = p.Scale;
        sim.StepQuarter();
        Assert.True(p.Scale > 0.0, "労働の除外を残す（並存レシピの引退は別の題） Scale=" + p.Scale);
    }
}
