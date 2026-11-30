using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1474) c159qc 番人：構築したエンジンの世界の都（World.Regions[0]＝経済中心地・Id 0）が史実参照表の都と一致する。
/// 期待の出所は参照表（手で書いた史実の都）と試験に書いた北京の座標・実際の出所は world.json の並びから構築した世界（Simulation.cs の SetCapital）＝同じ出所から作らない。
/// 清の 1783 年の都は北京（上海ではない）。</summary>
public class CapitalMatchesReferenceTests
{
    private static readonly Lazy<MultiNationSim> All = new(() => new MultiNationSim(WorldData.Nations(), 1789UL) { DiplomacyFrozen = true });

    [Fact]
    public void T1_全ての国で構築した世界の1番目の州が参照表の都でIdは0()
    {
        var cfgs = WorldData.Nations();
        var sim = All.Value;
        Assert.Equal(cfgs.Length, sim.Nations.Count);
        int seen = 0;
        for (int i = 0; i < cfgs.Length; i++)
        {
            var e = Array.Find(HistoricalReference.Table, t => t.Nation == cfgs[i].Name);
            Assert.True(e is not null, $"参照表に「{cfgs[i].Name}」がない");
            var w = sim.Nations[i].World;
            Assert.True(w.Regions.Count > 0, $"「{cfgs[i].Name}」に州が無い");
            Assert.True(w.Regions[0].Name == e!.Capital, $"「{cfgs[i].Name}」の都が不一致：参照表={e.Capital} 構築した世界={w.Regions[0].Name}");
            Assert.Equal(0, w.Regions[0].Id);
            seen++;
        }
        Assert.True(seen >= 61 && seen == HistoricalReference.Table.Length, $"見た国の数 {seen}");
    }

    [Fact]
    public void T2_清の都は北京で国の座標は北京の座標()
    {
        var cfgs = WorldData.Nations();
        int i = Array.FindIndex(cfgs, c => c.Name == "清");
        Assert.True(i >= 0, "試験の前提：world.json に清がある");
        var w = All.Value.Nations[i].World;
        Assert.Equal("北京", w.Regions[0].Name);
        Assert.InRange(w.Latitude, 39.9 - 0.05, 39.9 + 0.05);     // 北京 北緯 39.9 度（史実の値を試験に書いた＝places.json を読まない）
        Assert.InRange(w.Longitude, 116.4 - 0.05, 116.4 + 0.05);  // 東経 116.4 度
        var sh = w.Regions.Single(r => r.Name == "上海");
        Assert.NotEqual(0, sh.Id);
    }
}
