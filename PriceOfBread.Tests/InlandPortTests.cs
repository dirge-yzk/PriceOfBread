using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>内陸の州が海へ出る港（B8）と、港の無い国の機関車の必要性（B120）。期待の港は地図から手で書く。
/// 壊し方：港の在る国の州を候補から外す（旧の形）→ 1 本目が赤。借りる港を自国の港より後に読む → 1・2 本目が赤。交戦中も借りる → 2 本目が赤。
/// 近さを比べない → 3 本目が赤。機関車の費用が自国の港までの距離だけを読む（旧の形）→ 5 本目が赤。</summary>
public class InlandPortTests
{
    /// <summary>トスカーナ（港はリヴォルノだけ）が、ポルトガルのクイアバ（ブラジルの奥地）を持つ盤面。</summary>
    private static (MultiNationSim Sim, World Owner, World Portugal, Region Cuiaba) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("トスカーナ"), WorldData.ByName("ポルトガル")], seed: 17) { DiplomacyFrozen = true };
        sim.Coef.ClearingIdleSearchQuarters = 1;
        sim.Run(1);
        var tw = sim.Nations[0].World; var pw = sim.Nations[1].World;
        var cuiaba = pw.Regions.First(r => r.Name == "クイアバ");
        Assert.Equal("ブラジル", cuiaba.NearestPortName);   // 対照：ポルトガルの物の間はリオ（州ブラジル）の港
        Territory.TransferRegion(pw, tw, cuiaba, Territory.Rehoming.Ceded);
        sim.Run(1);   // 四半期の末に港を張り直す
        Assert.Contains(cuiaba, tw.Regions);
        return (sim, tw, pw, cuiaba);
    }

    [Fact]
    public void 自国の港へ陸で届かない州は近い外国の港を借りる()
    {
        var (sim, tw, _, cuiaba) = Board();
        Assert.Equal("ブラジル", cuiaba.TransitPortName);
        Assert.InRange(cuiaba.TransitLandKm, 1400, 2200);   // クイアバ→リオの大圏は約 1,580 km
        foreach (var r in tw.Regions) r.RailTrack = 1e6;
        tw.ShipCapacity = 1e12;
        sim.Market.Step(sim.Nations, sim.Coef);
        Assert.Equal("ブラジル", cuiaba.LastTransitPortName);
        // 鉄道の容量の減衰も、使う港までの距離で測る（大洋の向こうのリヴォルノまでなら 1÷(1＋約 0.97)）
        Assert.InRange(cuiaba.LastTransportCap * (1.0 + cuiaba.TransitLandKm / 10_000.0) / 1e6, 0.99, 1.01);
        // 同じ国の、自国の港へ陸で届く州は自国の港のまま
        var florence = tw.Regions.First(r => r.Name == "フィレンツェ");
        Assert.Equal("", florence.TransitPortName);
        Assert.Equal("", florence.LastTransitPortName);
        Assert.Equal("リヴォルノ", florence.NearestPortName);
    }

    [Fact]
    public void 港の持ち主と交戦中は借りずに自国の港へ退く()
    {
        var (sim, tw, pw, cuiaba) = Board();
        sim.Market.Step(sim.Nations, sim.Coef);
        Assert.Equal("ブラジル", cuiaba.LastTransitPortName);
        sim.Diplomacy.Wars.Add(new War { A = tw.SelfPower!, B = pw.SelfPower! });
        sim.Market.Step(sim.Nations, sim.Coef);
        Assert.Equal("", cuiaba.LastTransitPortName);
        Assert.Equal("リヴォルノ", cuiaba.NearestPortName);   // 退く先＝今までの扱い
        Assert.False(cuiaba.LastPortFrozen);
    }

    [Fact]
    public void 外国の港が海の向こうの自国の港より遠ければ借りない()
    {
        // トリノ：自国の港はサルデーニャ島のカリャリ（大圏 約 660 km）、陸で届く外国の港はポルトガルの物だけ（1,500 km より遠い）
        var sim = new MultiNationSim([WorldData.ByName("サルデーニャ＝ピエモンテ"), WorldData.ByName("ポルトガル")], seed: 17) { DiplomacyFrozen = true };
        sim.Run(1);
        var turin = sim.Nations[0].World.Regions.First(r => r.Name == "トリノ");
        var t = Climate.CityCoord("トリノ"); var l = Climate.CityCoord("リスボン");
        Assert.True(double.IsFinite(PathGraph.LandDistanceKm(t.Lat, t.Lon, l.Lat, l.Lon)), "前提が崩れた（トリノからリスボンへ陸で届かない）");
        Assert.Equal("カリャリ", turin.NearestPortName);
        Assert.Equal("", turin.TransitPortName);
        Assert.Equal("", turin.LastTransitPortName);
    }

    /// <summary>1783 年の世界で外国の港を借りる〈港の在る国の州〉は、サルデーニャの本土の 2 州だけ。レオン（ニカラグア）と蝦夷地は陸で届く港が世界に 1 つも無く、いちばん近い自国の港まで大圏の距離のまま。</summary>
    [Fact]
    public void 開幕の世界で外国の港を借りる州は名指しの2州だけ()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new UtilityAgent());
        sim.StepQuarter();
        var borrow = sim.Nations.Where(n => n.World.Regions.Any(r => r.IsPort)).SelectMany(n => n.World.Regions)
            .Where(r => r.TransitPortName.Length > 0).Select(r => r.Name + "→" + r.TransitPortName).ToArray();
        Assert.Equal(new[] { "トリノ→ジェノヴァ", "ノヴァーラ→ジェノヴァ" }, borrow);
        foreach (var r in sim.Nations.SelectMany(n => n.World.Regions).Where(r => r.TransitPortName.Length > 0 && r.NearestPortName.Length > 0))
            Assert.True(r.TransitLandKm < r.PortLandKm, $"{r.Name}：借りる港 {r.TransitLandKm:F0} km が自国の港 {r.PortLandKm:F0} km より遠い");
        Region Of(string name) => sim.Nations.SelectMany(n => n.World.Regions).First(r => r.Name == name);
        Assert.Equal("仙台", Of("蝦夷地").NearestPortName);
        Assert.Equal("中央メキシコ", Of("レオン").NearestPortName);
        var (leon, vera) = (Climate.CityCoord("レオン"), Climate.CityCoord("中央メキシコ"));
        Assert.True(double.IsPositiveInfinity(PathGraph.LandDistanceKm(leon.Lat, leon.Lon, vera.Lat, vera.Lon)), "レオンが陸の網につながった＝借りる港の名指しと文書を見直す");
        Assert.Equal(Geo.DistanceKm(leon.Lat, leon.Lon, vera.Lat, vera.Lon), Of("レオン").PortLandKm, 6);
        Assert.Equal("ヌエバ・グラナダ", Of("ボゴタ").NearestPortName);
    }

    [Fact]
    public void 港の無い国の機関車の必要性は外国の港までの距離を読む()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 7UL, _ => new UtilityAgent());
        sim.StepQuarter();
        foreach (var r in sim.Nations.SelectMany(n => n.World.Regions)) r.LastTradePotential = 1.0;   // 運びたい量は全ての州に置く＝国の差は港までの距離だけ
        int loco = Array.FindIndex(Catalog.Discoveries, d => d.Replaces == Catalog.LandFreight);
        double Need(string nation)
        {
            var w = sim.Nations.First(n => n.World.SelfPower!.BaseName == nation).World;
            var px = new double[Catalog.Goods.Length + 1];
            for (int g = 0; g < Catalog.Goods.Length; g++) px[g] = Catalog.RefPrices[g];
            px[^1] = 4.0;   // 陸の輸送の値段＝普通の 4 倍
            return Discovery.Evaluate(w, new Discovery.WorldView(null, null, Discovery.WorldMarket.Flat(px)), w.Coef, includeKnown: true, realPrice: px)[loco].Need;
        }
        var bavaria = sim.Nations.First(n => n.World.SelfPower!.BaseName == "バイエルン").World;
        Assert.DoesNotContain(bavaria.Regions, r => r.IsPort);
        Assert.Contains(bavaria.Regions, r => r.TransitLandKm > 0);
        double near = Need("バイエルン");
        Assert.True(near > 0, "内陸国の機関車の必要性が 0");
        foreach (var r in bavaria.Regions) r.TransitLandKm *= 3;
        Assert.True(Need("バイエルン") > near, "外国の港が遠いほど、線路の資本の費用は運賃に比べて軽い");
        Assert.True(Need("フランス") > 0);         // 対照：自国の港へ運ぶ内陸の州を持つ国
        Assert.Equal(0.0, Need("ジェノヴァ"));     // 港だけの国は陸の運びが無い
    }
}
