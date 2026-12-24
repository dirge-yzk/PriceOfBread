using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1474) c159qc 番人：構築したエンジンの世界の都（World.Regions[0]＝経済中心地・Id 0）が史実参照表の都と一致する。
/// 期待の出所は参照表（手で書いた史実の都）と都市の座標の表（Places.Coord を試験に書いた名〈北京〉で引く）・実際の出所は world.json の並びから構築した世界（Simulation.cs の SetCapital）＝同じ出所から作らない。
/// 清の 1783 年の都は北京（上海ではない）。(1478) c160lw：T1（全ての国）と T2（清）は同じ走査の上の主張＝1 本へまとめた（主張は全て残した）。座標は数の直書きをやめ Places.Coord で引く。</summary>
public class CapitalMatchesReferenceTests
{
    private static readonly Lazy<MultiNationSim> All = new(() => SharedRunGuard.Register("CapitalMatchesReferenceTests.All", new MultiNationSim(WorldData.Nations(), 1789UL) { DiplomacyFrozen = true }));

    [Fact]
    public void T1_全ての国で1番目の州が参照表の都でIdは0_清は北京で国の座標は北京の座標()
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

        // 清：都は北京（名を試験に書く）・国の座標は北京の座標・上海は 1 番目でない
        int q = Array.FindIndex(cfgs, c => c.Name == "清");
        Assert.True(q >= 0, "試験の前提：world.json に清がある");
        var qing = sim.Nations[q].World;
        Assert.Equal("北京", qing.Regions[0].Name);
        var bj = Places.Coord("北京"); var shc = Places.Coord("上海");
        Assert.True(Math.Abs(bj.Lat - shc.Lat) > 1.0 && Math.Abs(bj.Lon - shc.Lon) > 1.0, $"試験の前提：北京と上海の座標が見分けられない（{bj}・{shc}）");
        Assert.Equal(bj.Lat, qing.Latitude);
        Assert.Equal(bj.Lon, qing.Longitude);
        var sh = qing.Regions.Single(r => r.Name == "上海");
        Assert.NotEqual(0, sh.Id);
    }

    /// <summary>(1486) c161cp：露・ビルマ・西山朝の 1783 年の都は国の座標の都（露＝サンクトペテルブルク・ビルマ＝アマラプラ〔1783 年の遷都〕・西山朝＝フエ〈推〉）。
    /// 期待の出所＝試験に書いた名・places.json（Places.Coord）・world.json の国の座標（NationConfig.Latitude/Longitude）。実際＝world.json の並びから構築した世界の Regions[0]。</summary>
    [Theory]
    [InlineData("ロシア", "サンクトペテルブルク", "モスクワ")]
    [InlineData("ビルマ", "アマラプラ", "ラングーン")]
    [InlineData("西山朝", "フエ", "ハノイ")]
    public void T2_都は国の座標の都でIdは0_国の座標はその都の座標(string nation, string capital, string oldCapital)
    {
        var cfgs = WorldData.Nations();
        int i = Array.FindIndex(cfgs, c => c.Name == nation);
        Assert.True(i >= 0, $"試験の前提：world.json に「{nation}」がある");
        var w = All.Value.Nations[i].World;
        Assert.Equal(capital, w.Regions[0].Name);
        Assert.Equal(0, w.Regions[0].Id);
        var old = w.Regions.Single(r => r.Name == oldCapital);
        Assert.NotEqual(0, old.Id);
        var cc = Places.Coord(capital); var oc = Places.Coord(oldCapital);
        Assert.True(Geo.DistanceKm(cc.Lat, cc.Lon, oc.Lat, oc.Lon) > 300.0, $"試験の前提：{capital} と {oldCapital} の座標が見分けられない（{cc}・{oc}）");
        Assert.Equal(cc.Lat, w.Latitude);
        Assert.Equal(cc.Lon, w.Longitude);
        // 50km の照合はデータどうし（world.json の国の座標と都の州）の一致を見るだけで、史実は確かめない（西山朝は国の座標そのものがフエを選んだ根拠）。
        double dCfg = Geo.DistanceKm(cfgs[i].Latitude, cfgs[i].Longitude, cc.Lat, cc.Lon);
        Assert.True(dCfg < 50.0, $"「{nation}」の world.json の国の座標が都 {capital} から {dCfg:F0}km");
    }
}
