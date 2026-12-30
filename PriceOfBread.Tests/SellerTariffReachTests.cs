using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2233) c345lt：自国の関税は自国の売りを減らさない（台帳 A150・旧の max(0, 1−関税²) は売り手の届きに成約ごとに掛かっていた）。
/// 盤面は試験の中で置く。期待は手の数＝売り手の余り（在庫 500−目標 100＝400）。買い手の需要・予算・船腹・線路は縛らない。
/// 事前登録と突然変異の表は measurements/m2233_20261224_prereg_lt.txt。関税 1.0 の盤を外さない（0.5 では因子が掛かっていても売り切る）。</summary>
public class SellerTariffReachTests
{
    const double Surplus = 400.0;   // 在庫 500−目標 100

    static bool OrdinaryGood(Good g) => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain
        && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, g.Id) < 0;

    /// <summary>2 国の盤：<paramref name="sells"/> が真の州だけが安く在庫が厚い・<paramref name="buys"/> が真の州だけが在庫 0 で需要が深い・ほかの州は需要も在庫も 0。清算を 1 回だけ回す。<paramref name="capGenoaQty"/> が正なら、ジェノヴァの国の船をその個数の分に絞り、ほかの財の在庫を 0 にして潜在量をこの財だけにする。</summary>
    static (MultiNationSim Sim, int Good) Clear(double tariffGenoa, double tariffTuscany, double buyerPrice, Func<Region, bool> sells, Func<Region, bool> buys, double capGenoaQty = 0)
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        sim.Coef.ClearingIdleSearchQuarters = 1;
        int g = sim.Nations[0].World.Region.Goods.First(OrdinaryGood).Id;
        double wp = sim.Market.Price[g];
        double[] tariff = [tariffGenoa, tariffTuscany];
        for (int i = 0; i < 2; i++)
        {
            var w = sim.Nations[i].World;
            w.Tariff = tariff[i]; w.ShipCapacity = 1e9;
            Assert.Equal(tariff[i], InternationalMarket.TariffRate(w, sim.Coef));   // 前提：盤の関税がそのまま実効の率になる（外国の持分・下限で削られていない）
            foreach (var r in w.Regions)
            {
                r.RailTrack = 1e9; r.LastTradePotential = 0;
                foreach (var p in r.Pops) if (p.Size > 0) p.SetSavings(1e9);   // 買い手の予算は縛らない
                var m = r.Markets[g];
                m.LastExport = m.LastImport = m.PrevExport = m.PrevImport = m.LastShortage = 0;
                if (sells(r)) { m.Price = 0.5 * wp; m.Stock = 500; m.TargetStock = 100; m.LastDemand = 100; m.LastProduced = 1e5; }
                else if (buys(r)) { m.Price = buyerPrice * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 5000; m.LastProduced = 0; }
                else { m.Price = 0.5 * wp; m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; }
            }
        }
        if (capGenoaQty > 0)
        {
            var w = sim.Nations[0].World; w.ShipCapacity = 2 * capGenoaQty * Catalog.TransportWeight(g); sim.Nations[1].World.ShipCapacity = 0;   // ジェノヴァの船が両端の分を運ぶ
            sim.Coef.LandSeaCostRatio = 1e6;   // 陸の着値が買い手の値段を超える＝容量の縛る海の道だけの盤（陸の荷は量で切られない）
            SeaBoard.Weight(sim); foreach (var r in w.Regions) r.PortCapacity = 0;   // 重さの盤（港の待ちが全部残る）
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var o in r.Markets)
                if (!ReferenceEquals(o, r.Markets[g])) { o.Stock = o.TargetStock = o.LastDemand = o.LastProduced = o.LastExport = o.LastImport = o.PrevExport = o.PrevImport = o.LastShortage = 0; }
        }
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        return (sim, g);
    }

    static double Sum(MultiNationSim sim, int nation, Func<Market, double> f, int g) => sim.Nations[nation].World.Regions.Sum(r => f(r.Markets[g]));

    /// <summary>G1：売り手の国（ジェノヴァ＝1 州）の関税だけを替えても、外国へ売る量は余りの全部（400）。</summary>
    [Theory]
    [InlineData(-0.25)]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(0.95)]
    [InlineData(1.0)]
    public void G1_自国の関税を上げても外国へ売る量は余りの全部(double own)
    {
        var (sim, g) = Clear(own, 0, 2.0, r => r.Name == "ジェノヴァ", r => r.Name != "ジェノヴァ");
        Assert.Single(sim.Nations[0].World.Regions);   // 前提：売り手の国に他の買い手の州が無い（自国の輸入の関税が混じらない）
        Assert.Equal(Surplus, Sum(sim, 0, m => m.LastExport, g), 6);
        Assert.Equal(Surplus, Sum(sim, 1, m => m.LastImport, g), 6);
    }

    /// <summary>G2：売り手の国に売り手の州が 2 つ在る（トスカーナ）。旧の因子は関税 0.95 で 1 軒を売り切るのに約 330 回かかり、1 行 400 回の上限で 2 軒目が売れ残った。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(0.95)]
    [InlineData(1.0)]
    public void G2_売り手の州が二つでも自国の関税に依らず両方が売り切る(double own)
    {
        var (sim, g) = Clear(0, own, 2.0, r => r.Name != "ジェノヴァ", r => r.Name == "ジェノヴァ");
        Assert.Equal(2, sim.Nations[1].World.Regions.Count);
        Assert.Equal(2 * Surplus, Sum(sim, 0, m => m.LastImport, g), 6);
        foreach (var r in sim.Nations[1].World.Regions) Assert.Equal(Surplus, r.Markets[g].LastExport, 6);
    }

    /// <summary>G3：国内の州どうしの売り（リヴォルノ→フィレンツェ）も自国の関税に依らない（旧は 100% で国内の売りまで止まった）。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void G3_国内の州どうしの売りは自国の関税に依らない(double own)
    {
        var (sim, g) = Clear(0, own, 2.0, r => r.Name == "リヴォルノ", r => r.Name == "フィレンツェ");
        Assert.Equal(Surplus, sim.Nations[1].World.Regions.First(r => r.Name == "フィレンツェ").Markets[g].LastImport, 6);
        Assert.Equal(0.0, Sum(sim, 0, m => m.LastImport, g));
    }

    /// <summary>G4（逆側）：買い手の国の関税は輸入を減らす。買い手の値段は売り手の 1.8 倍＝関税 0 なら着値が下回って買い、関税 1.0 なら着値が 2 倍を超えて買わない。</summary>
    [Fact]
    public void G4_買い手の国の関税は輸入を止める()
    {
        double Import(double buyerTariff)
        {
            var (sim, g) = Clear(0, buyerTariff, 0.9, r => r.Name == "ジェノヴァ", r => r.Name != "ジェノヴァ");
            return Sum(sim, 1, m => m.LastImport, g);
        }
        Assert.Equal(Surplus, Import(0.0), 6);
        Assert.Equal(0.0, Import(1.0));
    }

    /// <summary>G8：運べる量が 50 個しか無い売り手の州でも、運びたい量（潜在量）は余りの全部 400 個。旧の因子は関税 0.5 で 300 個・0.8 で 144 個に小さく書き、港の拡張と商船の目標が混雑を見落としていた。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(0.8)]
    public void G8_運べない量も自国の関税に依らず余りの全部を数える(double own)
    {
        var (sim, g) = Clear(own, 0, 2.0, r => r.Name == "ジェノヴァ", r => r.Name == "リヴォルノ", capGenoaQty: 50);
        var s = sim.Nations[0].World.Regions[0];
        Assert.Equal(50.0, s.Markets[g].LastExport, 6);   // 前提：容量が縛っている（量は関税に依らず 50）
        Assert.Equal(Surplus, s.LastTradePotential / Catalog.TransportWeight(g), 6);
        Assert.Equal((Surplus - 350.0) / Surplus, s.LastTradeThrottle, 9);   // 通った 50÷望んだ 400（通らなかった 350）
    }
}
