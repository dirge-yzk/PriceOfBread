using System;
using System.Collections.Generic;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(770) 港の選び方のやり直し（線 c6pr）の機構の番人。内陸州が使う港を選ぶ純関数 <see cref="Simulation.PortChoice"/>（(785) で旗を焼き込み・引数は無い）：
/// 港ごとの eff＝〈陸路が有限 ? 陸路 : 大圏〉の最小（①島の港は大圏の eff で比べる〈(785) 以後は同じ陸塊の札で陸路が有限の港が無いときだけ＝有れば形 (d) が島の港を外す〉 ②陸路が全て∞なら大圏の最小 ③陸路が有限どうしなら陸路の最小 ④同率は先着）と、
/// 配線 <see cref="Simulation.WirePortDistances"/> が選んだ港と km を欄に書く（⑥）。座標は州と港の実在の座標、陸路は実の陸グラフ（山脈の迂回・海を渡れない）。</summary>
public class PortByLandTests
{
    static (double Lat, double Lon, string Name) P(string name) { var c = Climate.CityCoord(name); return (c.Lat, c.Lon, name); }

    [Fact]
    public void 島の港が陸の港より遠ければ陸の港を選ぶ()
    {
        var paris = Climate.CityCoord("パリ");
        var ports = new List<(double Lat, double Lon, string Name)> { P("ダブリン"), P("マルセイユ") };   // ダブリン＝大圏 781 km・陸路 ∞ ／ マルセイユ＝陸路 668 km
        var r = Simulation.PortChoice(paris.Lat, paris.Lon, ports);
        Assert.Equal("マルセイユ", r.Name);
        Assert.InRange(r.LandKm, 660, 680);
        ports.Reverse();
        Assert.Equal("マルセイユ", Simulation.PortChoice(paris.Lat, paris.Lon, ports).Name);
    }

    [Fact]
    public void 全ての港への陸路が無限なら大圏の最小を選び旧と同じ港と距離になる()
    {
        var paris = Climate.CityCoord("パリ");
        var ports = new List<(double Lat, double Lon, string Name)> { P("ダブリン"), P("ロンドン") };   // どちらも陸路 ∞（大圏 781 km と 344 km）
        var nw = Simulation.PortChoice(paris.Lat, paris.Lon, ports);
        Assert.Equal("ロンドン", nw.Name);
        Assert.Equal(nw.GcKm, nw.LandKm);
    }

    [Fact]
    public void 陸路が有限の港どうしなら陸路の最小を選びラサは天津になる()
    {
        var lhasa = Climate.CityCoord("ラサ");
        var ports = new List<(double Lat, double Lon, string Name)> { P("広州"), P("天津") };
        // 大圏では広州（約 2,317 km）が近いが、陸路では広州が遠回り（約 3,231 km）で天津が短い（約 2,754 km）
        var byLand = Simulation.PortChoice(lhasa.Lat, lhasa.Lon, ports);
        Assert.Equal("天津", byLand.Name);
        Assert.InRange(byLand.LandKm, 2700, 2800);
        Assert.InRange(byLand.GcKm, 2550, 2650);
        ports.Reverse();
        Assert.Equal("天津", Simulation.PortChoice(lhasa.Lat, lhasa.Lon, ports).Name);
    }

    [Fact]
    public void 同率は並びの先の港()
    {
        var paris = Climate.CityCoord("パリ");
        var m = P("マルセイユ");
        var ports = new List<(double Lat, double Lon, string Name)> { (m.Lat, m.Lon, "甲"), (m.Lat, m.Lon, "乙") };   // 同じ座標＝eff も大圏も同値
        Assert.Equal("甲", Simulation.PortChoice(paris.Lat, paris.Lon, ports).Name);
        ports.Reverse();
        Assert.Equal("乙", Simulation.PortChoice(paris.Lat, paris.Lon, ports).Name);
    }

    [Fact]
    public void 配線は旗の示す港と距離を欄に書く()
    {
        var regions = new List<Region>
        {
            new() { Id = 0, Name = "ラサ", IsPort = false },
            new() { Id = 1, Name = "広州", IsPort = true },
            new() { Id = 2, Name = "天津", IsPort = true },
        };
        Simulation.WirePortDistances(regions);
        var lhasa = Climate.CityCoord("ラサ");
        var ports = new List<(double Lat, double Lon, string Name)> { P("広州"), P("天津") };
        var want = Simulation.PortChoice(lhasa.Lat, lhasa.Lon, ports);
        var r = regions[0];
        Assert.Equal(want.Name, r.NearestPortName);
        Assert.Equal(want.LandKm, r.PortLandKm);
        Assert.Equal(want.LandKm, r.NearestPortDistanceKm);   // 鉄道の減衰の km は陸路（PortLandKm と同じ値）
        Assert.Equal("天津", r.NearestPortName);          // 期待は PortChoice の外で書く（陸路の最小の天津）
    }

    // ---------------------------------------------------------------- (779) 港の形 (d)（線 c8pd・旗 PortSameLandmassFirst） ----------------------------------------------------------------
    // 期待の港は手で書く（PortChoice の答えから作らない）。(785) で旗を焼き込み＝形 (d) が PortChoice の唯一の経路（(a) の反実仮想は計器 PortlmAD が持つ）。

    [Fact]
    public void 形d_札が同じで陸路が有限の港があれば陸路無限の港を外す()
    {
        var paris = Climate.CityCoord("パリ");
        var ports = new List<(double Lat, double Lon, string Name)> { P("ロンドン"), P("マルセイユ") };   // ロンドン＝大圏 344 km・陸路∞・札 britain ／ マルセイユ＝陸路 668 km・札 eurasia（パリと同じ）
        var d = Simulation.PortChoice(paris.Lat, paris.Lon, ports);
        Assert.Equal("マルセイユ", d.Name);
        Assert.InRange(d.LandKm, 660, 680);
        Assert.InRange(d.GcKm, 640, 680);
        ports.Reverse();
        Assert.Equal("マルセイユ", Simulation.PortChoice(paris.Lat, paris.Lon, ports).Name);   // 並びに依らない
    }

    [Fact]
    public void 形d_札が同じで陸路が有限の港が無ければ今の形と同じ()
    {
        var paris = Climate.CityCoord("パリ");
        var allInf = new List<(double Lat, double Lon, string Name)> { P("ダブリン"), P("ロンドン") };   // どちらも陸路∞（大圏 781 km と 344 km）
        var d = Simulation.PortChoice(paris.Lat, paris.Lon, allInf);
        Assert.Equal("ロンドン", d.Name);
        var tls = Climate.CityCoord("トゥールーズ"); var cairo = Climate.CityCoord("カイロ");
        var mixed = new List<(double Lat, double Lon, string Name)> { (cairo.Lat, cairo.Lon, "甲"), P("アジャクシオ") };   // 甲＝札 africa で陸路は有限（シナイ）・アジャクシオ＝札 corsica で陸路∞
        Assert.True(double.IsFinite(PathGraph.LandDistanceKm(tls.Lat, tls.Lon, cairo.Lat, cairo.Lon)), "シナイの陸路が無限＝この試験の前提が崩れた（データの前提の赤）");
        Assert.Equal("アジャクシオ", Simulation.PortChoice(tls.Lat, tls.Lon, mixed).Name);   // 有限の港が別の札（africa）だけ＝外さない
    }

    /// <summary>★(792) 戻りの枝（州と同じ陸塊の札で陸路が有限の港が無い）で eff の最小と大圏の最小が食い違う盤面：アテネ（札 eurasia）の港が カイロ（札 africa・陸路は有限だが約 3,300 km の遠回り・大圏は約 1,120 km）と
    /// カリャリ（札 sardinia・陸路∞・大圏は約 1,280 km＝eff も約 1,280 km）の 2 つだけ。札が eurasia の港が無いので形 (d) は何も外さず戻りの枝＝全ての港の eff の最小＝カリャリ。
    /// 戻りの枝で大圏の最小（カイロ）を選ぶ誤りはこの盤面だけが拾う（既存の試験の盤面は eff の最小と大圏の最小が同じ港）。期待の港は手で書く（PortChoice の答えから作らない）・前提は札の文字列と距離で先に確かめる。</summary>
    [Fact]
    public void 形d_戻りの枝はeffの最小を選び大圏の最小を選ばない()
    {
        var athens = Climate.CityCoord("アテネ"); var cairo = Climate.CityCoord("カイロ"); var cagliari = Climate.CityCoord("カリャリ");
        Assert.Equal("eurasia", Landmass.Of(athens.Lat, athens.Lon));
        Assert.Equal("africa", Landmass.Of(cairo.Lat, cairo.Lon));
        Assert.Equal("sardinia", Landmass.Of(cagliari.Lat, cagliari.Lon));      // どの港も州と同じ札でない＝戻りの枝
        double gcCairo = Geo.DistanceKm(athens.Lat, athens.Lon, cairo.Lat, cairo.Lon);
        double gcCagliari = Geo.DistanceKm(athens.Lat, athens.Lon, cagliari.Lat, cagliari.Lon);
        double landCairo = PathGraph.LandDistanceKm(athens.Lat, athens.Lon, cairo.Lat, cairo.Lon);
        Assert.InRange(gcCairo, 1100, 1140);
        Assert.InRange(gcCagliari, 1260, 1290);
        Assert.True(double.IsFinite(landCairo) && landCairo > 3000, "カイロへの陸路が有限で遠回りという前提が崩れた：" + landCairo);
        Assert.True(double.IsPositiveInfinity(PathGraph.LandDistanceKm(athens.Lat, athens.Lon, cagliari.Lat, cagliari.Lon)), "カリャリへの陸路が∞という前提が崩れた");
        var ports = new List<(double Lat, double Lon, string Name)> { P("カイロ"), P("カリャリ") };
        var r = Simulation.PortChoice(athens.Lat, athens.Lon, ports);
        Assert.Equal("カリャリ", r.Name);                // eff の最小（大圏の最小のカイロではない）
        Assert.Equal(r.GcKm, r.LandKm);                  // 陸路∞の港の eff は大圏で退避
        Assert.InRange(r.LandKm, 1260, 1290);
        ports.Reverse();
        Assert.Equal("カリャリ", Simulation.PortChoice(athens.Lat, athens.Lon, ports).Name);   // 並びに依らない
    }

    [Fact]
    public void 形d_配線は旗の示す港を欄に書く()
    {
        var regions = new List<Region>
        {
            new() { Id = 0, Name = "パリ", IsPort = false },
            new() { Id = 1, Name = "ロンドン", IsPort = true },
            new() { Id = 2, Name = "マルセイユ", IsPort = true },
        };
        Simulation.WirePortDistances(regions);
        Assert.Equal("マルセイユ", regions[0].NearestPortName);   // 形 (d)＝陸路∞のロンドンを外す（(a) の海を渡る跳びはロンドン）
    }
}
