using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Bd = PriceOfBread.Tests.SeaLandFreightTests.Bd;

namespace PriceOfBread.Tests;

/// <summary>(2448) c393sel 売り手の側の〈海で通らなかった量〉の和（0 の 528）。事前登録 measurements/m2448_20270102_prereg_sel.txt の [6]。盤は SeaLandFreightTests の物・期待は手の数。
/// U1＝1 行で立てる和は、買い手の欲しい量を超えない（海で通った量がほかに在っても）。U2＝船の無い安い売り手は、高い売り手が海で足りていても、通らなかった量が船を呼び、四半期ごとに荷が移る。
/// 〈行の終わりに、海で通った量を引いた残りまで縮める〉形を入れると、U2 の安い売り手は船 0 のまま抜け出せない（突然変異 u2 で赤）＝この縮めは入れていない。</summary>
[Collection("Instruments")]
public class SellerUnmetPotentialTests
{
    private static void Eq(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want}・実際 {got}");
    private static System.Collections.Generic.List<Region> Ports(Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();

    /// <summary>U1：売り手 3 人。甲（1.1・出せる 60）と乙（1.15・出せる 100）は船が無く、丙（1.25）は船が在る。欲しい量 100 → 立つのは甲 60＋乙 40＝100（160 でない）。丙の海の荷は 100。
    /// 欲しい量 100 に届かない盤（甲 30・乙 50）では、立つのは 30 と 50 のまま。⚠突然変異 u1：立てる量から〈もう立てた量〉を引かない → 赤。</summary>
    [Theory]
    [InlineData(60, 100, 60, 40)]
    [InlineData(30, 50, 30, 50)]
    public void U1_通らなかった量の和は欲しい量を超えない(double haveA, double haveB, double wantA, double wantB)
    {
        var b = SeaLandFreightTests.Make(); var uk = Ports(b, 0); var t = Ports(b, 1)[0]; b.Cap[uk[0]] = 0; b.Cap[uk[1]] = 0;
        b.Sell(uk[0], t, 1.1, haveA, false); b.Sell(uk[1], t, 1.15, haveB, false); b.Sell(uk[2], t, 1.25, 1000, false); b.Buy(t, 2.0, 100); b.Step();
        Eq(100, b.M(uk[2]).LastExport, "丙の海の成約"); Eq(wantA, b.SeaPot(uk[0]), "甲の通らなかった量"); Eq(wantB, b.SeaPot(uk[1]), "乙の通らなかった量");
        Eq(100, b.SeaPot(uk[2]), "丙（通った量）"); Eq(100, b.SeaPot(t), "買い手（通った量だけ）");
    }

    /// <summary>U2：国の船は 1 四半期に 100 単位。初めの四半期は船が全部、高い売り手（1.5）の港に在り、安い売り手（1.2）の港は 0。買い手は毎四半期 100 単位を欲しがる。
    /// 安い売り手の荷は 0 → 50 → 100×100/150 → 75 → 80 と増える（取り分＝潜在量の比 100：〔100−前の四半期の安い荷〕）。⚠突然変異 u2：行の終わりに、海で通った量を引いた残りまで縮める → 安い売り手は 0 のままで赤。</summary>
    [Fact]
    public void U2_船の無い安い売り手へ四半期ごとに船が移る()
    {
        var b = SeaLandFreightTests.Make(); var uk = Ports(b, 0); var (a, d) = (uk[0], uk[1]); var t = Ports(b, 1)[0]; var w = b.Sim.Nations[0].World;
        b.Manual.Add(w); foreach (var r in w.Regions) { r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; }
        w.ShipCapacity = 100 * b.W; w.ShipSteamShare = new Share(0.0); d.LastTradePotential = b.W;
        var want = new[] { 0.0, 50.0, 100.0 * 100 / 150, 75.0, 80.0 };
        for (int q = 0; q < want.Length; q++)
        {
            foreach (var r in b.Node) { var m = b.M(r); m.LastExport = 0; m.LastImport = 0; r.LastSeaHaul = 0; }
            b.Sell(a, t, 1.2, 1000, false); b.Sell(d, t, 1.5, 1000, false); b.Buy(t, 2.0, 100); b.Step();
            Eq(want[q], b.M(a).LastExport, $"{q + 1} 回目の四半期の安い売り手の荷"); Eq(100 - want[q], b.M(d).LastExport, $"{q + 1} 回目の四半期の高い売り手の荷");
        }
    }
}
