using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>船は海では荷でなく自分で走る（清算 BilateralMarket・Catalog.SeaWeight）。設計 root1230_shipmarket.md §5-5 の表 B1〜B12・事前登録 measurements/fx_shipmarket_20261230_prereg.txt。
/// 盤は SeaLandFreightTests の空の盤（イギリスとフランス・海の荷の時間は重さと同じ・関税も運賃も 0）で、口銭 0.18 と重さの割増だけを既定の値に戻す。着値の倍は清算の見張り LbAudit が渡す着値÷売り値で読む。期待の式は試験が書く。</summary>
[Collection("Instruments")]
public class ShipSelfHaulTests
{
    private const int Sail = Catalog.SailingShipId;
    private const double Margin = 0.18, Km = 10_000.0;
    private static readonly int[] Ships = [Catalog.SailingShipId, Catalog.SteamshipId, Catalog.WarshipId, Catalog.IroncladId, Catalog.DreadnoughtId];
    private static double Add(int g) => 0.3 * 6.0 / Catalog.RefPrices[g];   // 重さの割増（1 万 km）＝0.3×重さ 6÷参照の値段
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1.0, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

    private static SeaLandFreightTests.Bd Make(double seaAll = 1e12, string first = "イギリス")
    {
        var b = SeaLandFreightTests.Make(seaAll, first); var c = b.Sim.Coef; c.TransportMargin = Margin; c.TransportWeightMarginScale = 0.3; Goods(b, Sail); return b;
    }
    private static void Goods(SeaLandFreightTests.Bd b, int g) { b.G = g; b.W = 6; b.Unit = b.Sim.Market.Price[g]; }
    private static World N(SeaLandFreightTests.Bd b, int n) => b.Sim.Nations[n].World;
    private static List<Region> At(SeaLandFreightTests.Bd b, int n, bool port) => N(b, n).Regions.Where(r => r.IsPort == port && (port || r.PortLandKm > 0) && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();
    private static void Reset(SeaLandFreightTests.Bd b) { foreach (var r in b.Node) { foreach (var m in r.Markets) { m.Stock = m.TargetStock = m.LastDemand = m.LastProduced = m.LastExport = m.LastImport = m.PrevImport = m.LastShortage = 0; m.ClearFailLp = 0; } foreach (var p in r.Pops) p.Debt = default; } }
    /// <summary>売り手 s（値段 1・在庫 q）と買い手 t（値段 lp・欲しい量 x）。</summary>
    private static void Sell(SeaLandFreightTests.Bd b, Region s, int g, double q) { var m = s.Markets[g]; m.Price = b.Sim.Market.Price[g] / b.Fx(s); m.Stock = q; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 1e15; }
    private static void Buy(SeaLandFreightTests.Bd b, Region t, int g, double lp, double x) { var m = t.Markets[g]; m.Price = lp * b.Sim.Market.Price[g] / b.Fx(t); m.Stock = 0; m.TargetStock = x; m.LastDemand = 1e-13; m.LastProduced = 0; m.PrevImport = 1; }
    /// <summary>清算 1 回を見張りつきで回し、売り手 s→買い手 t の着値の倍（着値÷売り値）を返す。全ての組で 下界≦着値。</summary>
    private static double Factor(SeaLandFreightTests.Bd b, Region s, Region t, int g)
    {
        double f = double.NaN, px = s.Markets[g].Price * b.Fx(s); int si = b.Node.IndexOf(s), ti = b.Node.IndexOf(t), seen = 0;
        InternationalMarket.LbAudit = (lb, del, lp, buyer, seller) => { seen++; Assert.True(lb <= del * (1 + 1e-12), $"下界 {lb:R}＞着値 {del:R}"); if (seller == si && buyer == ti) f = del / px; };
        try { b.Step(); } finally { InternationalMarket.LbAudit = null; }
        Assert.True(seen > 0, "対照：着値を 1 つも見ていない"); return f;
    }
    private static (double Sea, double Legs, double Road, bool Land) Way(SeaLandFreightTests.Bd b, Region s, Region t)
    {
        var ks = InternationalMarket.DebugKmScratch!; int a = b.Node.IndexOf(s), z = b.Node.IndexOf(t), ix = z * ks.Tc + a;
        ks.Pair(a, z, ix, out bool land); bool sea = (ks.St[ix] & InternationalMarket.KmStSea) != 0, road = (ks.St[ix] & InternationalMarket.KmStLand) != 0;
        return (sea ? ks.Sea[ix] : double.PositiveInfinity, ks.E[a] + ks.E[z], road ? ks.LandHalf[ix] * (ks.K[a] + ks.K[z]) : double.PositiveInfinity, land);
    }

    /// <summary>B1：両国の船が 0 でも、船は海を渡って届く（旧は 0）。ほかの荷（石炭）は届かない。B6：船だけが動いた四半期の海の潜在量と海の運びは 0。</summary>
    [Fact]
    public void B1_B6_船腹が0の国へも船は届き_海の潜在量に立たない()
    {
        foreach (int g in Ships)
        {
            var b = Make(0); var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]);
            Sell(b, s, g, 100); Buy(b, t, g, 50, 10); Sell(b, s, Catalog.CoalId, 100); Buy(b, t, Catalog.CoalId, 50, 10); b.Step();
            Near(10, t.Markets[g].LastImport, $"財 {g} の輸入"); Assert.Equal(0.0, t.Markets[Catalog.CoalId].LastImport);
        }
        var d = Make(1e12); var (u, v) = (At(d, 0, true)[0], At(d, 1, true)[0]); Sell(d, u, Sail, 100); Buy(d, v, Sail, 50, 10); d.Step(); Near(10, v.Markets[Sail].LastImport, "船の輸入");
        foreach (var r in d.Node) Assert.Equal((0.0, 0.0), (r.LastTradePotential, r.LastSeaHaul));
    }

    /// <summary>B2：船の成約が在っても、①船の後ろの番の石炭の量は、海の残りに縛られる盤で全ビット同じ（旧は船が残りを使って減る）②船の前の番の麦の量は、予算が有限の盤で全ビット同じ（財の並びは重さ 6 のまま）。</summary>
    [Fact]
    public void B2_船の成約はほかの荷の海の残りと番を変えない()
    {
        double Coal(bool ships)
        {
            var b = Make(100); var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]);
            if (ships) { Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); }
            Sell(b, s, Catalog.CoalId, 1e4); Buy(b, t, Catalog.CoalId, 50, 1e3); b.Step(); if (ships) Near(10, t.Markets[Sail].LastImport, "船の輸入"); return t.Markets[Catalog.CoalId].LastImport;
        }
        double c0 = Coal(false), c1 = Coal(true); Near(100 / Catalog.TransportWeight(Catalog.CoalId), c0, "石炭の量＝海の残り 100÷重さ"); Assert.Equal(BitConverter.DoubleToInt64Bits(c0), BitConverter.DoubleToInt64Bits(c1));
        double Wheat(bool ships)
        {
            var b = Make(); b.Sim.Coef.CornLawImportPenalty = 0; var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]); int g = Catalog.WheatId;
            t.MerchantPopIndex = -1; foreach (var p in t.Pops) p.SetSavings(0); t.Pops[0].SetSavings(5 * b.Sim.Market.Price[g] / b.Fx(t));   // 商人の居ない州＝買いの予算は貯蓄の和
            Assert.True(t.Pops[0].Size > 1e-9, "前提：貯蓄を持つ層に人が居る");
            if (ships) { Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); }
            Sell(b, s, g, 1e4); Buy(b, t, g, 50, 1e3); b.Step(); return t.Markets[g].LastImport;
        }
        double w0 = Wheat(false), w1 = Wheat(true); Assert.True(w0 > 0 && w0 < 1e3, $"前提：麦の量 {w0} が予算で決まる"); Assert.Equal(BitConverter.DoubleToInt64Bits(w0), BitConverter.DoubleToInt64Bits(w1));
    }

    /// <summary>B3：凍った港からは船も出ない（助走の冬＝海の道は残り、残りの番号は −1）。同じ盤の春は届く。</summary>
    [Fact]
    public void B3_凍った港には船も閉じている()
    {
        foreach (bool winter in new[] { true, false })
        {
            var b = Make(1e12, "ロシア"); foreach (var n in b.Sim.Nations) n.World.WarmupFrozen = true; if (winter) ClearingScopeTests.SetCalendar(b.Sim, 1801, 1);
            var ice = At(b, 0, true).First(r => r.Name == "サンクトペテルブルク"); var t = At(b, 1, true)[0]; ice.NearestPortName = "";
            var w = Way(b, ice, t); double road = 1 + Margin * (1 + w.Road / Km) + Add(Sail) * w.Road / Km, sea = 1 + Margin * (1 + w.Sea / Km);
            Assert.True(sea * 1.1 < road, $"前提：海の着値 {sea}・陸の着値 {road}");
            Sell(b, ice, Sail, 100); Buy(b, t, Sail, (sea + road) / 2, 10); b.Step();
            Assert.Equal(winter, ice.LastPortFrozen); Near(winter ? 0 : 10, t.Markets[Sail].LastImport, winter ? "冬" : "春");
        }
    }

    /// <summary>B4：海の着値の倍。1,000 km は 1.198、18,000 km は 1.504（重さの割増が掛からない）。清算の着値も同じ式。B10：下界≦着値を、船の 5 財と全ての組で。</summary>
    [Fact]
    public void B4_B10_海の着値は口銭と距離だけで_下界は着値を超えない()
    {
        double F(double km, double kmW) => InternationalMarket.FareFactor(InternationalMarket.Surcharge(Margin, 1.11, km, kmW, 0), 0, 0);
        Near(1.198, F(1000, 0), "1,000 km"); Near(1.504, F(18000, 0), "18,000 km"); Near(1.237, F(1300, 300), "海 1,000 km＋陸の脚 300 km", 1e-3); Near(1.309, F(1000, 1000), "旧の 1,000 km");
        foreach (int g in Ships)
        {
            var b = Make(); Goods(b, g); var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]);
            foreach (var r in b.Node) if (r != t) { Sell(b, r, g, 1); r.Markets[g].Price *= 1 + b.Node.IndexOf(r) * 1e-3; } Sell(b, s, g, 100); s.Markets[g].Price *= 0.5;
            Buy(b, t, g, 50, 1e3); double f = Factor(b, s, t, g); var w = Way(b, s, t);
            Assert.True(w.Legs == 0 && double.IsFinite(w.Sea), "前提：両端が港"); Near(1 + Margin * (1 + w.Sea / Km), f, $"財 {g} の着値の倍");
        }
    }

    /// <summary>B5：線路の財と機関車は、海では今までどおり重さ 6 の荷＝船の残り 0 なら届かず、残り 60 なら 10。</summary>
    [Fact]
    public void B5_線路と機関車は荷のまま()
    {
        foreach (int g in new[] { Catalog.RailId, Catalog.LocomotiveId })
            foreach (double sea in new[] { 0.0, 60.0 })
            {
                var b = Make(sea); var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]); Sell(b, s, g, 100); Buy(b, t, g, 50, 40); b.Step();
                Near(sea / 6, t.Markets[g].LastImport, $"財 {g}・海の残り {sea}");
            }
        Assert.Equal((6.0, 6.0, 0.0), (Catalog.SeaWeight(Catalog.RailId), Catalog.TransportWeight(Sail), Catalog.SeaWeight(Sail)));
    }

    /// <summary>B7：四半期の 2 か月目、前の月の輸入が無い州でも、商船の注文の品切れ（LastShortage）が在れば外国の売り手を探して買う。品切れが無ければ探さない。</summary>
    [Fact]
    public void B7_商船の品切れが在れば月の清算も外国から買う()
    {
        foreach (bool shortage in new[] { true, false })
        {
            var b = Make(0); var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]); Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); var m = t.Markets[Sail]; m.PrevImport = 0; m.LastShortage = shortage ? 5 : 0;
            b.Step(first: false); Near(shortage ? 10 : 0, m.LastImport, $"品切れ {shortage}");
        }
    }

    /// <summary>B8：関税は船にも掛かり国庫へ入る。交戦中の国からは買わない。</summary>
    [Fact]
    public void B8_関税と敵国の決まりは船にも同じ()
    {
        var b = Make(0); var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]); N(b, 1).Tariff = 0.2; Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); b.Step();
        Near(10, t.Markets[Sail].LastImport, "関税つきの輸入"); double rate = InternationalMarket.TariffRate(N(b, 1), b.Sim.Coef); Assert.True(rate > 0.1);
        Near(rate * N(b, 1).LastImportValue / N(b, 1).FxRate, N(b, 1).LastTariffRevenuePerClearing, "国庫へ入った関税", 1e-6);
        var d = Make(0); var (u, v) = (At(d, 0, true)[0], At(d, 1, true)[0]); d.Sim.Diplomacy.Wars.Add(new War { A = N(d, 0).SelfPower!, B = N(d, 1).SelfPower! }); Sell(d, u, Sail, 100); Buy(d, v, Sail, 50, 10); d.Step();
        Assert.Equal(0.0, v.Markets[Sail].LastImport);
    }

    /// <summary>B9：陸だけでつながる 2 州（海へ出られない内陸）の船は、今までどおり重さ 6 の荷。着値の倍＝1＋口銭×(1＋km)＋重さの割増×km（全ビット同じ）・陸の潜在量＝6×量。</summary>
    [Fact]
    public void B9_陸の道の船は重さ6の荷のまま()
    {
        var b = Make(0); var inl = At(b, 1, false); var (s, t) = (inl[0], inl[1]); foreach (var r in new[] { s, t }) { r.NearestPortName = ""; r.TransitPortName = ""; r.TransitPort2Name = ""; } b.Step();
        Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); double f = Factor(b, s, t, Sail); var w = Way(b, s, t); Assert.True(double.IsInfinity(w.Sea) && w.Land);
        double px = s.Markets[Sail].Price * b.Fx(s), wa = b.Sim.Coef.TransportWeightMarginScale * 6.0 / Catalog.RefPrices[Sail], old = px * (1 + (Margin * (1.0 + w.Road / Km) + wa * (w.Road / Km) + 0.0) + 0.0 + 0.0);
        Assert.Equal(BitConverter.DoubleToInt64Bits(old / px), BitConverter.DoubleToInt64Bits(f));
        Near(10, t.Markets[Sail].LastImport, "量"); Near(60, t.LastLandPotential, "買い手の陸の潜在量"); Near(60, s.LastLandPotential, "売り手の陸の潜在量"); Assert.Equal(0.0, t.LastTradePotential);
    }

    /// <summary>B12：海の道で内陸の州へ来た船は、陸の脚の分だけ重さの割増が掛かり、陸の潜在量は重さ 6 で立つ。海の潜在量には立たない。</summary>
    [Fact]
    public void B12_内陸の脚だけ重さの割増が掛かる()
    {
        var b = Make(0); var s = At(b, 0, true)[0]; var t = At(b, 1, false).First(r => Way(b, s, r) is { Legs: > 100, Land: false } w && double.IsFinite(w.Sea));
        Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); double f = Factor(b, s, t, Sail); var w = Way(b, s, t);
        Near(1 + Margin * (1 + (w.Sea + w.Legs) / Km) + Add(Sail) * w.Legs / Km, f, "着値の倍"); Near(10, t.Markets[Sail].LastImport, "量");
        Near(60, t.LastLandPotential, "陸の潜在量"); Assert.Equal((0.0, 0.0), (t.LastTradePotential, s.LastTradePotential));
    }

    /// <summary>B11：海と陸の両方でつながる組は、着値の安い方を通る。km の短い陸の道が選ばれていた組でも、重さの割増の無い海が安ければ海。陸が着値でも安い組は陸のまま。</summary>
    [Fact]
    public void B11_海と陸は着値の安い方を選ぶ()
    {
        var b = Make(1e12, "スペイン"); b.Sim.Coef.LandSeaCostRatio = 1.0; b.Step();   // 陸の倍率を下げて、陸の換算 km の方が短い組を作る
        var ports = b.Sim.Nations.SelectMany((n, i) => At(b, i, true)).ToList(); int flipped = 0, stay = 0;
        foreach (var s in ports) foreach (var t in ports)
        {
            if (s == t) continue; var w = Way(b, s, t); if (!double.IsFinite(w.Sea) || !double.IsFinite(w.Road)) continue;
            double sea = 1 + Margin * (1 + (w.Sea + w.Legs) / Km) + Add(Sail) * w.Legs / Km, road = 1 + Margin * (1 + w.Road / Km) + Add(Sail) * w.Road / Km;
            if (!(w.Land && sea < road * 0.999) && !(road < sea * 0.999)) continue;
            if (w.Land && sea < road) { if (flipped++ > 5) continue; } else if (stay++ > 5) continue;
            Reset(b); Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); double f = Factor(b, s, t, Sail);
            Near(Math.Min(sea, road), f, $"{s.Name}→{t.Name} の着値の倍"); Near(10, t.Markets[Sail].LastImport, "量"); Near(sea < road ? 0 : 60, t.LastLandPotential, "陸の潜在量");
        }
        Assert.True(flipped > 0 && stay > 0, $"対照：km では陸・着値では海の組 {flipped}、着値でも陸の組 {stay}");
        // 手の数：海 2,000 km（1.216）と陸 500 km（1.244）なら海
        var ks = new InternationalMarket.KmScratch(); ks.Alloc(2, 0); ks.E = [0, 0]; ks.K = [1, 1]; int ix = 1 * 2 + 0;
        void Set(double sea, double road) { ks.St[ix] = InternationalMarket.KmStDone | InternationalMarket.KmStSea | InternationalMarket.KmStLand; ks.Sea[ix] = sea; ks.LandHalf[ix] = road / 2; }
        Set(2000, 500); double km = ks.ShipPair(0, 1, ix, Margin, 1.11, out bool land, out double kmW); Assert.Equal((2000.0, false, 0.0), (km, land, kmW));
        Set(2000, 100); km = ks.ShipPair(0, 1, ix, Margin, 1.11, out land, out kmW); Assert.Equal((100.0, true, 100.0), (km, land, kmW));
        Set(500, 500); ks.ShipPair(0, 1, ix, Margin, 0, out land, out _); Assert.False(land);   // 同じ値なら km の選び（同じなら海）
    }

    /// <summary>計器：国の海の残りが 0 の清算に、海で届いた外国の船の数（止める線 L7 の列）。</summary>
    [Fact]
    public void 計器_残り0の国へ海で届いた船を数える()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sself_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "capskip_s");
        try
        {
            var b = Make(0); foreach (var n in b.Sim.Nations) { n.World.WarmupFrozen = false; if (Instruments.CapskipPeek(n.World) is { } old) Array.Clear(old); }
            var (s, t) = (At(b, 0, true)[0], At(b, 1, true)[0]); Sell(b, s, Sail, 100); Buy(b, t, Sail, 50, 10); b.Step();
            var q = Instruments.CapskipPeek(N(b, 1))!; Near(10, q[Instruments.CkSpentSea], "海"); Assert.Equal((0.0, 0.0, 0.0, 0.0), (q[Instruments.CkSpentLand], q[Instruments.CkNoRoom], q[Instruments.CkSeaW], q[Instruments.CkShipPot])); Near(10, q[Instruments.CkShipSea], "海で来た商船");
            Assert.True(q[Instruments.CkLeftErr] <= 1e-9 && q[Instruments.CkSeaHaulErr] <= 1e-9, "本体の残り・海の運びと計器の和が合う");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
