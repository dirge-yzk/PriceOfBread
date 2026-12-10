using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1772) c229ra 侵略の糧食の門（台帳 A071・作者 12-10 夕「兵站に劣化率を適用し、缶詰がより適しているものになるべき」「缶詰にも栄養を加えよう」）の機構の番人。
/// 事前登録 measurements/m1772_20261210_prereg_ra.txt の T1〜T5。盤面＝英仏（英が侵攻する・資金の比 1・値段を低くして絞りを外す）を試験の中で置く。
/// 期待は試験の側で手で書く：要る量 40（基礎 20＋標的の軍事力 1×20）・パンの劣化 0.25・缶詰の劣化 0.005（goods.json の値を literal で）。
/// 遠征の月数 T は行軍の速さの係数を試験の中で置いて動かす（速さ 1 で読んだ月数＝距離 km・速さ＝距離÷T で T を置く）。
/// </summary>
[Collection("Instruments")]   // T6 が計器の静的な状態を使う
public class InvadeRationTests
{
    // 糧食の財（栄養 1.0・取引できる）＝手で書いた一覧（エンジンの判定から作らない）
    static readonly int[] Food = [Catalog.BreadId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    const double Req = 40.0;            // 20＋1×20
    const double BreadKeep = 0.75;      // 1−0.25
    const double CannedKeep = 0.995;    // 1−0.005

    static (MultiNationSim sim, World w, Power target) Board(bool quinine = false)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var me = w.SelfPower!;
        var target = sim.Diplomacy.Powers.Find(p => p.Nation is null && p.ColonyList.Count > 0 && sim.Diplomacy.RankOf(p) == PowerRank.Minor
                                                   && sim.Diplomacy.Suzerain(p) is null && (!quinine || p.RequiresQuinine));
        Assert.NotNull(target);
        w.ExpansionWill = 1e12; me.Military = 1e9; target!.Military = 1.0;
        w.FiscalFundingRatio = new Share(1.0);
        var m = w.Region.Markets;
        foreach (int g in new[] { Catalog.SailingShipId, Catalog.SteamshipId, Catalog.QuinineId }) { m[g].Stock = 1e6; m[g].Price = 1e-3; }
        foreach (int g in Food) { m[g].Stock = 0; m[g].Price = 1e-3; }
        m[Catalog.FlourId].Stock = 0; m[Catalog.WheatId].Stock = 0;
        return (sim, w, target);
    }

    /// <summary>遠征の月数を T に置く（陸と海の速さを同じ値に置く）。前提：距離が 100 km を超える。</summary>
    static void SetMonths(World w, Power target, double months)
    {
        w.Coef.InvadeMarchKmPerMonth = 1.0; w.Coef.InvadeSailKmPerMonth = 1.0;
        double km = w.InvadeRations(target).Months;
        Assert.True(km > 100, $"前提が崩れた：標的までの距離が {km} km");
        double v = months > 0 ? km / months : 1e15;
        w.Coef.InvadeMarchKmPerMonth = v; w.Coef.InvadeSailKmPerMonth = v;
    }

    [Fact]
    public void T1_パンだけの在庫でも遠征の月数の劣化を掛けた量が要る量に届けば門が開く()
    {
        var (_, w, target) = Board();
        var m = w.Region.Markets;
        // T≈0：パン 40.4 で開く
        SetMonths(w, target, 0);
        m[Catalog.BreadId].Stock = Req * 1.01;
        Assert.True(w.CanInvade(target, out string why), $"T≈0・パン 40.4 で開かない（{why}）");
        // T=3 月：同じ 40.4 は 0.75^3 で 17 に減る＝閉じる
        SetMonths(w, target, 3);
        Assert.False(w.CanInvade(target, out why));
        Assert.Equal("糧食が不足", why);
        double keep = BreadKeep * BreadKeep * BreadKeep;
        m[Catalog.BreadId].Stock = Req / keep * 1.01;
        Assert.True(w.CanInvade(target, out why), $"T=3・パン {Req / keep * 1.01:F1} で開かない（{why}）");
        m[Catalog.BreadId].Stock = Req / keep * 0.99;
        Assert.False(w.CanInvade(target, out why));
        Assert.Equal("糧食が不足", why);
    }

    [Fact]
    public void T2_遠い遠征は缶詰を近い遠征はパンを実際に買う()
    {
        foreach (var (months, cannedBought) in new[] { (6.0, true), (0.0, false) })
        {
            var (_, w, target) = Board();
            var m = w.Region.Markets;
            m[Catalog.BreadId].Stock = 1000; m[Catalog.BreadId].Price = 1.0e-3;
            m[Catalog.CannedFoodId].Stock = 1000; m[Catalog.CannedFoodId].Price = 1.2e-3;   // パンの方が単価は安い
            SetMonths(w, target, months);
            double led0 = w.TreasuryLedger[(int)TreasuryCat.WarCost];
            Assert.True(w.CanInvade(target, out string why), $"前提が崩れた：T={months} で侵攻できない（{why}）");
            Assert.True(w.Invade(target));
            double dBread = 1000 - m[Catalog.BreadId].Stock, dCan = 1000 - m[Catalog.CannedFoodId].Stock;
            if (cannedBought)
            {
                // 6 月：パン 1e-3÷0.75^6≈5.6e-3・缶詰 1.2e-3÷0.995^6≈1.24e-3＝缶詰が安い＝缶詰だけを 40÷0.995^6 買う
                Assert.Equal(Req / System.Math.Pow(CannedKeep, 6), dCan, 6);
                Assert.Equal(0.0, dBread);
            }
            else
            {
                Assert.Equal(Req, dBread, 6);
                Assert.Equal(0.0, dCan);
            }
            Assert.True(led0 - w.TreasuryLedger[(int)TreasuryCat.WarCost] > 0, "国庫が糧食の代金を払っていない");
        }
    }

    [Fact]
    public void T3_門と影の門と買いとキニーネが同じ要る量と持てる量を読む()
    {
        var (sim, w, target) = Board(quinine: true);
        var m = w.Region.Markets;
        SetMonths(w, target, 3);
        double keep = BreadKeep * BreadKeep * BreadKeep;
        m[Catalog.BreadId].Stock = Req / keep * 0.99;
        Assert.False(w.CanInvade(target, out string why));
        Assert.Equal("糧食が不足", why);
        Assert.Equal(11, Instruments.WarShadowGate(w, sim.Diplomacy, w.Coef, w.SelfPower!, target));
        m[Catalog.BreadId].Stock = Req / keep * 1.5;
        Assert.True(w.CanInvade(target, out why), $"前提が崩れた：侵攻できない（{why}）");
        Assert.Equal(0, Instruments.WarShadowGate(w, sim.Diplomacy, w.Coef, w.SelfPower!, target));
        double b0 = m[Catalog.BreadId].Stock, q0 = m[Catalog.QuinineId].Stock;
        Assert.True(w.Invade(target));
        Assert.Equal(Req, (b0 - m[Catalog.BreadId].Stock) * keep, 6);   // 届いた量＝要る量
        Assert.Equal(Req, q0 - m[Catalog.QuinineId].Stock, 6);          // キニーネも同じ要る量
    }

    [Fact]
    public void T4_小麦粉と麦と取引できない財は糧食に数えない()
    {
        var (_, w, target) = Board();
        var m = w.Region.Markets;
        SetMonths(w, target, 0);
        m[Catalog.FlourId].Stock = 1e6; m[Catalog.WheatId].Stock = 1e6;
        Assert.False(w.CanInvade(target, out string why));
        Assert.Equal("糧食が不足", why);
        m[Catalog.FlourId].Stock = 0; m[Catalog.WheatId].Stock = 0;
        var bread = w.Region.Goods.Find(g => g.Id == Catalog.BreadId)!;
        bread.NonTradeable = true;
        m[Catalog.BreadId].Stock = 1e6;
        Assert.False(w.CanInvade(target, out why));
        Assert.Equal("糧食が不足", why);
        bread.NonTradeable = false;
        Assert.True(w.CanInvade(target, out why), $"対照：取引できるパン 1e6 で開かない（{why}）");
    }

    [Fact]
    public void T5_糧食の買いは市場の販売と国庫の代金に載る()
    {
        var (_, w, target) = Board();
        var m = w.Region.Markets;
        SetMonths(w, target, 2);
        foreach (int g in Food) { m[g].Stock = 15; m[g].Price = 1e-3 * (1 + g % 7); }   // どの財も 1 つでは足りない＝数財を買う
        var st0 = new double[m.Length]; var sd0 = new double[m.Length]; var px = new double[m.Length];
        for (int g = 0; g < m.Length; g++) { st0[g] = m[g].Stock; sd0[g] = m[g].LastSold; px[g] = System.Math.Max(m[g].Price, 1e-9); }
        double led0 = w.TreasuryLedger[(int)TreasuryCat.WarCost];
        Assert.True(w.CanInvade(target, out string why), $"前提が崩れた：侵攻できない（{why}）");
        Assert.True(w.Invade(target));
        double paid = 0; int foodGoods = 0;
        for (int g = 0; g < m.Length; g++)
        {
            double u = st0[g] - m[g].Stock;
            Assert.True(u >= -1e-9, $"財 {g} の在庫が増えた");
            Assert.Equal(u, m[g].LastSold - sd0[g], 6);
            paid += u * px[g];
            if (u > 1e-9 && System.Array.IndexOf(Food, g) >= 0) foodGoods++;
        }
        Assert.True(foodGoods >= 2, $"前提が崩れた：糧食を {foodGoods} 財しか買っていない");
        Assert.Equal(-paid, w.TreasuryLedger[(int)TreasuryCat.WarCost] - led0, 9);
    }
    /// <summary>T6（計器）：invade_s の右端の列が、首都の市場で実際に動いた量・劣化を掛けた届いた量・旧の缶詰の在庫・持てる量を書く（教訓 ①⑮）。期待は試験の側で手で数える。</summary>
    [Fact]
    public void T6_計器の列は実際に動いた量と届いた量と旧の規則の在庫を書く()
    {
        bool saved = Instruments.On;
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ra_t6_" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        Instruments.Configure(dir, null);
        const ulong seed = 1789UL;
        double b0, b1, keep = BreadKeep * BreadKeep;
        try
        {
            var (sim, w, target) = Board();
            Instruments.Phase(sim, seed, "open");
            var m = w.Region.Markets;
            SetMonths(w, target, 2);
            m[Catalog.BreadId].Stock = b0 = 500;
            Assert.True(w.CanInvade(target, out string why), $"前提が崩れた：侵攻できない（{why}）");
            Assert.True(w.Invade(target));
            b1 = m[Catalog.BreadId].Stock;
            Instruments.Close(sim);
        }
        finally { Instruments.On = saved; }
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv"));
        Assert.Equal(2, lines.Length);   // 遠征 1 件
        var h = lines[0].Split('	'); var f = lines[1].Split('	');
        Assert.Equal(h.Length, f.Length);
        double D(string n) { int i = System.Array.IndexOf(h, n); Assert.True(i >= 0, n + " の列が無い"); return double.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); }
        Assert.Equal(2.0, D("rationMonths"), 6);
        Assert.Equal(Req, D("rationReq"), 6);
        Assert.Equal(b0 * keep, D("rationHold"), 6);
        Assert.Equal(0.0, D("oldCannedStock"));
        Assert.Equal(b0 - b1, D("rationBuy_" + Catalog.BreadId), 6);
        Assert.Equal(Req, D("rationDelivered"), 6);
        Assert.Equal(0.0, D("rationBuy_" + Catalog.CannedFoodId));
        System.IO.Directory.Delete(dir, true);
    }

    // (1775) c230im 遠征の月数 InvadeMonths の陸の枝と海の枝の番人（事前登録 measurements/m1775_20261210_prereg_im.txt の T7・T8）。
    //   SetMonths は陸と海を同じ速さに置くので枝の入れ替えを見逃す＝ここは行軍 300・航行 3000 km/月と別に置き、期待の月数は Geo から試験の側で数える。
    const double March = 300.0, Sail = 3000.0;

    [Fact]
    public void T7_陸続きの標的の遠征の月数は大圏の距離を行軍の速さで割る()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("プロイセン")], seed: 1789UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var me = w.SelfPower!;
        var tw = sim.Nations[1].World;
        var target = sim.Diplomacy.Powers.Find(p => ReferenceEquals(p.Nation, tw))!;
        Assert.NotNull(target);
        Assert.False(sim.Diplomacy.IsSeaCrossing(me, target), "前提が崩れた：仏普が海越えになっている");
        Assert.Empty(target.ColonyList);
        Assert.DoesNotContain(tw.Regions, r => r.Tier == RegionTier.Colonial);
        w.Coef.InvadeMarchKmPerMonth = March; w.Coef.InvadeSailKmPerMonth = Sail;
        double km = Geo.DistanceKm(w.Latitude, w.Longitude, tw.Latitude, tw.Longitude);
        Assert.True(km > 100, $"前提が崩れた：距離 {km} km");
        Assert.Equal(km / March, w.InvadeMonths(target), 9);
        Assert.NotEqual(km / Sail, w.InvadeMonths(target), 6);
    }

    [Fact]
    public void T8_海越えの標的の遠征の月数は海路の距離を航行の速さで割る()
    {
        var (sim, w, target) = Board();
        var me = w.SelfPower!;
        Assert.True(sim.Diplomacy.IsSeaCrossing(me, target), "前提が崩れた：海越えでない");
        w.Coef.InvadeMarchKmPerMonth = March; w.Coef.InvadeSailKmPerMonth = Sail;
        bool suez = sim.Diplomacy.ChokeOpenFor(Diplomacy.SuezId, me), panama = sim.Diplomacy.ChokeOpenFor(Diplomacy.PanamaId, me);
        double sea = double.MaxValue, gc = double.MaxValue;
        foreach (var col in target.ColonyList)
        {
            sea = System.Math.Min(sea, Geo.SeaDistanceKm(w.Latitude, w.Longitude, col.Latitude, col.Longitude, suez, panama));
            gc = System.Math.Min(gc, Geo.DistanceKm(w.Latitude, w.Longitude, col.Latitude, col.Longitude));
        }
        Assert.True(sea > gc * 1.01, $"前提が崩れた：海路 {sea} と大圏 {gc} が近い");
        Assert.Equal(sea / Sail, w.InvadeMonths(target), 9);
        Assert.NotEqual(gc / March, w.InvadeMonths(target), 6);
    }
}
