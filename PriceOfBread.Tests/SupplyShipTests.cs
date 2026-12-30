using System;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/supplyship：荷を積まない〈植民地の補給の船〉を消した（設計 root1229_seahaul.md 版 2 の段 1・事前登録 measurements/fx_supplyship_20261229_prereg.txt の H12〜H14・H18・K1a〜K1c）。
/// 本国と植民地の荷は、清算がもう海の荷として船を使わせている。だから、船の目標・清算の海の容量・運賃の配り・汽船の燃料は、植民地の数と住民に依らない。
/// 盤：イギリス（植民地の州を持つ）とフランス。財も潜在量も空の盤（<see cref="SeaLandFreightTests.Make"/>）へ手の数を置く。期待は全て手の数。
/// 前提の行で、消した負担を今の見込みの式で組み直すと 1 を超える事を見る＝戻せば、どの盤も 2 倍より大きく外れる。</summary>
[Collection("Instruments")]
public class SupplyShipTests
{
    private static (SeaLandFreightTests.Bd B, World Uk, World Fr, Region[] Cols) Board(double seaAll = 1e12)
    {
        var b = SeaLandFreightTests.Make(seaAll); var uk = b.Sim.Nations[0].World; var fr = b.Sim.Nations[1].World;
        var cols = uk.Regions.Where(r => r.Tier == RegionTier.Colonial).ToArray();
        uk.ShipSteamShare = new Share(0.0);
        double burden = cols.Sum(r => Colonial.ShipBurdenOf(uk, uk.Coef, r.Name, r.SumPopulation()));
        Assert.True(cols.Length >= 3 && burden > 1, $"前提：植民地の州 {cols.Length}・消した式の負担 {burden}");
        return (b, uk, fr, cols);
    }
    private static Region[] Ports(World w) => w.Regions.Where(r => { var c = Climate.CityCoord(r.Name); return r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && (c.Lat != 0 || c.Lon != 0); }).ToArray();
    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");
    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    [Fact]
    public void H12_植民地を持つ国でも海の荷が0なら船の目標は0()
    {
        var (_, uk, _, _) = Board();
        foreach (var r in uk.Regions) { r.LastTradePotential = 0; r.LastLandPotential = 40; }
        Assert.Equal(0.0, Transport.Target(uk, uk.Coef));
    }

    [Fact]
    public void H13_船の目標は荷だけで決まり植民地の住民を10倍にしても動かない()
    {
        var (_, uk, _, cols) = Board();
        foreach (var r in uk.Regions) r.LastTradePotential = 0;
        uk.Region.LastTradePotential = 100; cols[0].LastTradePotential = 100;   // 本国と植民地の間の荷 100＝両端に 1 度ずつ
        double t0 = Transport.Target(uk, uk.Coef);
        foreach (var r in cols) foreach (var p in r.Pops) p.Size *= 10;
        double t1 = Transport.Target(uk, uk.Coef);
        Assert.Equal(200.0, t0); Assert.Equal(Bits(t0), Bits(t1));
        Assert.Equal(200.0, Transport.ShipFixedPoint(uk, uk.Coef));   // 開幕の船の解きも同じ目標を読む
    }

    /// <summary>国の無い土地の損得の、負担 1 あたりの船の費用＝船腹 30,000×月の減り 0.02×帆船 10÷30＝200。着手の前の盤（船腹 45,000・負担 0.5＝使える船腹 30,000・<see cref="EmptyLandGainTests"/>）と同じ手の数で、持っている植民地に依らない。</summary>
    [Fact]
    public void H14_使える船腹が同じなら土地の損得の船の費用は着手の前と同じ手の数()
    {
        var (_, uk, _, cols) = Board();
        uk.ShipCapacity = 30000; uk.CostPriceLevel = 10.0 / Catalog.RefPrices[Catalog.SailingShipId];
        double p0 = Diplomacy.LandRatesOf(uk, uk.Coef).ShipPerBurden;
        foreach (var r in cols) foreach (var p in r.Pops) p.Size *= 10;
        Near(200, p0, "負担 1 あたりの船の費用"); Assert.Equal(Bits(p0), Bits(Diplomacy.LandRatesOf(uk, uk.Coef).ShipPerBurden));
    }

    [Fact]
    public void H18_州の並びを逆にしても目標と土地の船の費用は全ビット同じ()
    {
        var (_, uk, _, _) = Board();
        int k = 0; foreach (var r in uk.Regions) r.LastTradePotential = 1000 + 37 * k++;
        uk.ShipCapacity = 30000; uk.CostPriceLevel = 1.7;
        double t = Transport.Target(uk, uk.Coef), s = Diplomacy.LandRatesOf(uk, uk.Coef).ShipPerBurden;
        uk.Regions.Reverse();
        Assert.Equal(Bits(t), Bits(Transport.Target(uk, uk.Coef))); Assert.Equal(Bits(s), Bits(Diplomacy.LandRatesOf(uk, uk.Coef).ShipPerBurden));
        Assert.True(t > 0 && s > 0);
    }

    [Fact]
    public void K1a_植民地を持つ国の船腹は全部が荷を運ぶ()
    {
        var (b, uk, fr, _) = Board();
        var s = Ports(uk)[0]; var t = Ports(fr)[0];
        b.Manual.Add(uk); foreach (var r in uk.Regions) r.LastTradePotential = 0;
        s.LastTradePotential = 300; uk.ShipCapacity = 200; b.Ships(t, 0);   // イギリスの船だけが両端の分を運ぶ＝重さ 100 まで
        b.Sell(s, t, 1.2, 1e6, viaLand: false); b.Buy(t, 2.0, 5e5); b.Step();
        Near(100 / b.W, b.M(t).LastImport, "海の成約（船腹 200÷両端の 2÷重さ）");
        Near(100 / s.LastTradePotential, s.LastTradeThrottle, "律速率＝通った重さ÷海の潜在量");
    }

    /// <summary>計器の列 seaNeedSailTimeEnd（州の海の荷が取る帆船の時間）と regionShareEnd（国の和に占める割合）の値。設備 40 の港（潜在量 100＝待つ荷 60）と植民地の州（300）＝60 と 300・割合 1/6 と 5/6。船は国で 1 つの残りなので、船腹は列に入らない。</summary>
    [Fact]
    public void K1e_計器の州の海の荷の時間は港で待つ荷だけを数える()
    {
        var (_, uk, _, cols) = Board();
        foreach (var r in uk.Regions) { r.LastTradePotential = 0; r.PortCapacity = 0; r.LastPortFrozen = false; }
        var s = Ports(uk)[0]; s.LastTradePotential = 100; s.PortCapacity = 40; cols[0].LastTradePotential = 300;
        uk.ShipCapacity = 100;
        var head = Instruments.RegionExtraHeaderText.Split('\t'); int need = Array.IndexOf(head, "seaNeedSailTimeEnd"), share = Array.IndexOf(head, "regionShareEnd"); var rows = Instruments.RegionExtraRows(uk);
        double Col(Region r, int k) => double.Parse(rows[r].Split('\t')[k], System.Globalization.CultureInfo.InvariantCulture);
        Near(60, Col(s, need), "本国の港の荷の時間"); Near(300, Col(cols[0], need), "植民地の州の荷の時間"); Near(360, uk.Regions.Sum(r => Col(r, need)), "国の和（船腹 100 に依らない）");
        Near(60.0 / 360, Col(s, share), "本国の港の割合"); Near(300.0 / 360, Col(cols[0], share), "植民地の州の割合");
    }

    [Fact]
    public void K1b_運賃は船腹の比で受け取り植民地の多さで減らない()
    {
        var (b, uk, fr, _) = Board();
        b.Sim.Coef.FreightRatePer10Mm = 0.10; b.Manual.Add(uk); b.Manual.Add(fr); uk.ShipCapacity = 300; fr.ShipCapacity = 100;
        var pu = Ports(uk); var pf = Ports(fr); var (s, t) = (pu[0], pf[0]);
        var u = uk.Regions.First(r => r != s && r.MerchantPop is { Size: > 0 }).MerchantPop!; var v = fr.Regions.First(r => r != t && r.MerchantPop is { Size: > 0 }).MerchantPop!;   // 荷を売り買いしない州の商人＝運賃だけが入る
        u.SetSavings(0); v.SetSavings(0);
        b.Sell(s, t, 1.2, 1e4, viaLand: false); b.Buy(t, 2.0, 1e4); b.Step();
        double Pool(World w, Pop p) => p.Savings.Value / p.Size * w.Regions.Where(r => r.MerchantPop is not null).Sum(r => r.MerchantPop!.Size) * w.FxRate;   // 国の受け取り（金建て）
        double gu = Pool(uk, u), gv = Pool(fr, v);
        Assert.True(gv > 0, "前提：運賃が立っていない");
        Near(3.0, gu / gv, "イギリスの受け取り÷フランスの受け取り（船腹 300 と 100）");
    }

    [Fact]
    public void K1c_汽船の燃料は船腹の全部の分を商人が買い国庫は買わない()
    {
        var (_, uk, _, _) = Board(); var c = uk.Coef;
        SeaBoard.WeightCoal(c); SeaBoard.Pot(uk.Region, 1); uk.ShipCapacity = 10_000; uk.ShipSteamShare = new Share(1.0);
        foreach (var r in uk.Regions) { int i = r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex; if (i >= 0) r.Pops[i].SetSavings(1e9); }
        double Coal() => uk.Regions.Sum(r => r.Markets[Catalog.CoalId].LastDemand);
        double d0 = Coal(), t0 = uk.Treasury.Value;
        typeof(Transport).GetMethod("BuyShipFuel", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [uk, c]);
        Near(40.0, Coal() - d0, "石炭の需要（10,000÷30 隻×0.12・時間の全部が海の上の盤）"); Assert.Equal(Bits(t0), Bits(uk.Treasury.Value));
    }
}
