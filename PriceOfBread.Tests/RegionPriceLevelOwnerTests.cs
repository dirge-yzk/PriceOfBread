using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1672) c200pl 州の物価の写しの遅れ（2 の㉖）：州の物価 Region.PriceLevel は、読まれる時にいつも持ち主の国の物価（World.PriceLevel）と同じ。
/// 写す口＝日次（今のまま）・締めの UpdatePriceLevel の直後・持ち主が替わる口（Territory.Adopt＝割譲・返還・植民／分離の建国）。
/// 盤面は試験の中で置く（英仏 2 国・外交は止める）。期待の出所は試験が置いた物価（2.0・0.5）と対照の州＝エンジンの式を期待にしない。
/// 事前登録 measurements/m1672_20261207_prereg_pl.txt（門 T1〜T6・突然変異の表）。
/// </summary>
public class RegionPriceLevelOwnerTests
{
    const double PriceOverRef = 3.0;   // 石炭の値段を参照価格の 3 倍に置く（物価 1 と 2 で採算の比が 3 と 1.5＝読み手の値が分かれる）

    static (MultiNationSim Sim, World Uk, World Fr) Setup(double pUk, double pFr)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1672, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.PriceLevel = pUk; fr.PriceLevel = pFr;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) r.PriceLevel = n.World.PriceLevel;   // 日次の写しの後と同じ盤面
        return (sim, uk, fr);
    }

    static Region Pick(World w) => w.Regions.Where(x => x.Id != 0 && x.Tier == RegionTier.Core).First();

    /// <summary>読み手の 1 本（国家の調達の採算 StatePriceAfford）を、試験が置いた値段で読む。</summary>
    static double Afford(Region r, Coefficients c)
    {
        r.Markets[Catalog.CoalId].Price = Catalog.RefPrices[Catalog.CoalId] * PriceOverRef;
        return EconomyStep.StatePriceAfford(r, c, Catalog.CoalId);
    }

    [Fact]
    public void T1_割譲の直後に州の物価は受け手の国の物価()
    {
        var (_, uk, fr) = Setup(1.0, 2.0);
        var r = Pick(uk); var ctl = fr.Regions[0];
        Assert.Equal(1.0, r.PriceLevel);
        double before = Afford(r, uk.Coef);
        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
        Assert.Contains(r, fr.Regions);
        Assert.Equal(2.0, r.PriceLevel);
        double after = Afford(r, fr.Coef);
        Assert.NotEqual(before, after);                 // 前提：読み手が州の物価で変わる
        Assert.Equal(Afford(ctl, fr.Coef), after);      // 受け手の元からの州と同じ読み
    }

    [Fact]
    public void T2_返還の直後に州の物価は受け手の国の物価()
    {
        var (_, uk, fr) = Setup(0.5, 1.0);
        var r = Pick(fr); var ctl = uk.Regions[0];
        Assert.Equal(1.0, r.PriceLevel);
        double before = Afford(r, fr.Coef);
        Territory.TransferRegion(fr, uk, r, Territory.Rehoming.Returned);
        Assert.Contains(r, uk.Regions);
        Assert.Equal(0.5, r.PriceLevel);
        double after = Afford(r, uk.Coef);
        Assert.NotEqual(before, after);
        Assert.Equal(Afford(ctl, uk.Coef), after);
    }

    [Fact]
    public void T3_植民の州は作った時から国の物価()
    {
        var (_, uk, _) = Setup(2.0, 1.0);
        var reg = Simulation.PromoteColonyToRegion(uk, uk.Coef, new Colony { Name = "試験の植民地", Resources = [], PopSize = 10, Population = 1.0 }, RegionTier.Colonial);
        Assert.Contains(reg, uk.Regions);
        Assert.Equal(2.0, reg.PriceLevel);
    }

    [Fact]
    public void T4_分離の建国で移った州の物価は新しい国の物価()
    {
        var (sim, uk, _) = Setup(2.0, 1.0);
        var parent = sim.Nations[0];
        var r = Pick(uk);
        r.PriceLevel = 5.0;                             // 古い写し＝建国の口が書き直さなければ残る
        int n0 = sim.Nations.Count;
        typeof(MultiNationSim).GetMethod("SpawnNation", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(sim, [parent, new List<Region> { r }, null]);
        Assert.Equal(n0 + 1, sim.Nations.Count);
        var nw = sim.Nations[^1].World;
        Assert.Contains(r, nw.Regions);
        Assert.Equal(2.0, nw.PriceLevel);               // (2322) 新しい国の物価は親の物価の続き
        Assert.Equal(nw.PriceLevel, r.PriceLevel);
    }

    [Fact]
    public void T5_締めの後に全ての州の物価は国の物価()
    {
        var (sim, _, _) = Setup(1.0, 1.0);
        int moved = 0, quarters = 0, checkedRegions = 0;
        while (moved < 2 && quarters < 8)
        {
            var before = sim.Nations.Select(n => n.World.PriceLevel).ToArray();
            sim.StepQuarter(); quarters++;
            for (int i = 0; i < sim.Nations.Count; i++)
            {
                var w = sim.Nations[i].World;
                if (i < before.Length && w.PriceLevel != before[i]) moved++;
                foreach (var r in w.Regions)
                {
                    checkedRegions++;
                    Assert.True(r.PriceLevel == w.PriceLevel, $"締めの後：{w.Region.Name} の {r.Name} の物価 {r.PriceLevel:R}・国 {w.PriceLevel:R}（四半期 {quarters}）");
                }
            }
        }
        Assert.True(moved >= 1, $"前提：国の物価が動いた四半期が無い（{quarters} 四半期）");
        Assert.True(checkedRegions >= 2, "前提：調べた州が無い");
    }

    [Fact]
    public void T6_日次の後に全ての州の物価は国の物価()
    {
        var (sim, _, _) = Setup(1.0, 1.0);
        for (int q = 0; q < 8 && sim.Nations.All(n => n.World.PriceLevel == 1.0); q++) sim.StepQuarter();
        Assert.Contains(sim.Nations, n => n.World.PriceLevel != 1.0);   // 前提：1.0 でない国がある
        sim.StepDay();
        int checkedRegions = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                checkedRegions++;
                Assert.True(r.PriceLevel == n.World.PriceLevel, $"日次の後：{n.World.Region.Name} の {r.Name} の物価 {r.PriceLevel:R}・国 {n.World.PriceLevel:R}");
            }
        Assert.True(checkedRegions >= 2, "前提：調べた州が無い");
    }
}
