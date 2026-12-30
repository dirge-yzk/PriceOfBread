using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/portprice：港を建てる門（設計 root1230_portgate.md 版 3 の §3-2 と §7）。期待は盤の数から手で書く：労働 0.5・製材 0.7・帆船 1.65・国債の利回り 0・潜在量 1,000・設備 0・帆船だけ。</summary>
[Collection("Instruments")]
public class PortGateTests
{
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1e-9, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

        /// <summary>フランス 1 国の盤。どの州も同じ値段・荷は海の道の長さ 0。</summary>
    private static (MultiNationSim Sim, World W, Coefficients C, Region Port) Board(double sail = 1.65, double yield = 0)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }; var w = sim.Nations[0].World; var c = w.Coef;
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        foreach (var r in w.Regions)
        {
            r.LastTradePotential = 0; r.LastSeaHaul = 0; r.PortCapacity = 0; r.LastPortFrozen = false; r.LastPortThroughput = 0; r.LastTradeThrottle = 1.0;
            r.Markets[Catalog.LaborId].Price = 0.5; r.Markets[Catalog.LumberId].Price = 0.7; r.Markets[Catalog.SailingShipId].Price = sail; r.Markets[Catalog.SailingShipId].Stock = 1; r.Markets[Catalog.SailingShipId].LastProduced = 0;
        }
        foreach (var x in new[] { c, sim.Coef }) x.FreightRatePer10Mm = 0;   // 内陸の州の船も同じ代金
        w.ShipCapacity = 100; w.ShipSteamShare = new Share(0); w.GovBondRatePerYear = new RatePerYear(yield); w.WarmupFrozen = false; w.CostPriceLevel = 3;   // 建設費は州の値段だけを読む＝物価の水準は掛けない
        w.FiscalFundingRatio = new Share(1.0);
        w.Discovered[Discovery.SteamRow] = true;
        var port = w.Regions.First(r => r.IsPort && r.InvestorPopIndex >= 0); port.LastTradePotential = 1000;
        return (sim, w, c, port);
    }

    /// <summary>P1：今の船（1 隻＝重さ 55・乗組なし）の得は 1.1÷2×1.65×0.02÷55＝0.00033。建設費 0.55 を持つ費用 0.55×0.008÷3＝0.00146667 に届かない＝建てない。</summary>
    [Fact]
    public void P1_今の船では港は建たない()
    {
        var (_, w, c, _) = Board(); c.ShipLoadPerUnit = 55; c.ShipCrewPerLoad = 0;
        double b = Transport.PortGain(w, c), k = Transport.PortKeepCost(w, c, 0.55);
        Near(0.00033, b, "得"); Near(0.55 * 0.008 / 3, k, "持つ費用"); Assert.Equal(0.0, Transport.PortWant(0, 1000, b, k, 0.55, c));
    }

    /// <summary>得の式の外の形：足りない分ちょうどで止まる（P5・P7）・減った分をちょうど埋める（P8b）・長く続けると潜在量に着く（P8）・数でない得は隠さない。</summary>
    [Fact]
    public void P5_P7_P8_足したい設備の形()
    {
        var c = new Coefficients(); const double k = 0.55 * 0.008 / 3;
        double Want(double built, double b) => Transport.PortWant(built, 1000, b, k, 0.55, c);
        Near(28.0, Want(0, 0.0066), "P2 の形：1000×3×(0.0066−0.00146667)÷0.55", 1e-6); Near(1000, Want(0, 0.3062), "P7：率が 1 を超える"); Assert.Equal(1000.0, Want(0, 0.3062));
        Assert.Equal(0.0, Want(1100, 0.3062)); Assert.Equal(0.0, Want(0, k)); Near(8.0, Want(1000, 0.0066), "P8b：減った 8 を埋める", 1e-12);
        double built = 0; for (int q = 0; q < 3000; q++) built = c.PortDecay.Remaining(built) + Want(built, 0.0066);
        Near(1000, built, "P8：長く続ける", 1e-9);
        Assert.True(double.IsNaN(Want(0, double.NaN)));
    }

    /// <summary>P10：利回りだけ上げると得より費用が速く増え、足したい設備が減る。値段を全部 2 倍にしても同じ。</summary>
    [Fact]
    public void P10_利回りと物価()
    {
        double Want(double yield, double scale)
        {
            var (_, w, c, _) = Board(1.65 * scale, yield); double cost = 0.55 * scale;
            foreach (var r in w.Regions) r.Markets[Catalog.LaborId].Price *= scale;
            return Transport.PortWant(0, 1000, Transport.PortGain(w, c), Transport.PortKeepCost(w, c, cost), cost, c);
        }
        double a = Want(0, 1); Assert.True(a > 0); Assert.True(Want(0.05, 1) < a); Near(a, Want(0, 2), "値段 2 倍", 1e-12);
    }

    /// <summary>混ざった船隊の得：荷 1 を帆船が (1−s)÷混ぜ、汽船が残り運ぶ。帆船の分は港 1.1 か月、汽船の分は 0.35 か月と汽船の値段。乗組 0.013×0.5 は両方に入る。</summary>
    [Fact]
    public void 混ざった船隊の得は荷の分け方で混ぜる()
    {
        var (_, w, c, _) = Board(); w.ShipSteamShare = new Share(0.25); foreach (var r in w.Regions) { r.Markets[Catalog.SteamshipId].Price = 5; r.Markets[Catalog.SteamshipId].Stock = 1; }
        double m = 1.1 / 0.35, x = 0.75 / (0.75 + 0.25 * m);   // 海の道 0＝倍は港の月の比
        Near(0.5 * (x * 1.1 * (1.65 * 0.02 / 6 + 0.0065) + (1 - x) * 0.35 * (5 * 0.02 / 6 + 0.0065)), Transport.PortGain(w, c), "得");
    }

    // ───────── 払い（港の段を 1 回） ─────────

    private readonly record struct Got(double Built, double Investor, double State, double Lumber, double LumberDemand, double Money, double Asked);
    /// <summary>投資家が inv・国庫が state まで出せる盤で、港の段を 1 回。返り値＝建った設備・2 つの財布から出たお金・買った製材・製材の需要・国のお金の和の差・同じ時点の国庫の請求。</summary>
    private static Got Pay(double inv, double state, double built = 0, double lumber = 1e6, Action<World>? also = null)
    {
        var (sim, w, c, port) = Board(); port.PortCapacity = built; var ip = port.Pops[port.InvestorPopIndex]; ip.SetSavings(inv / 0.04);
        port.LastPortThroughput = 1000; w.FiscalCapacityPerMonth = new MoneyPerMonth(state / (w.AdminSpending * 0.15 * 3)); w.SetTreasuryRaw(1e5);
        var m = port.Markets[Catalog.LumberId]; m.Stock = lumber; m.LastDemand = 0; also?.Invoke(w);
        port.Producers.RemoveAll(p => p.GoodId == Catalog.LumberId);   // 製材の代金は商人へ（地代が払い手へ戻らない）
        var v = Transport.ViewPorts(w, c, false); var bill = Transport.PortBillOf(w, port, c, v, new Share(1.0)); double asked = w.PortStateRequest(port, v);
        Assert.Equal(bill.State, asked);   // P13：同じ時点なら請求と払いは同じ 1 本
        double money = Money(w), t0 = w.Treasury.Value, left = c.PortDecay.Remaining(built);
        double i0 = ip.Savings.Value;
        typeof(MultiNationSim).GetMethod("StepPorts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim, null);
        return new(port.PortCapacity - left, i0 - ip.Savings.Value, t0 - w.Treasury.Value, lumber - m.Stock, m.LastDemand, Money(w) - money, asked);
    }
    private static double Money(World w) { double t = w.Treasury.Value; foreach (var r in w.Regions) foreach (var p in r.Pops) t += p.Savings.Value; return t; }

    /// <summary>P2：得 0.0066＝1.1÷2×(1.65×0.02÷6＋0.013×0.5)。</summary>
    [Fact]
    public void P2_得は船の減りと乗組の和() { var (_, w, c, _) = Board(); Near(0.0066, Transport.PortGain(w, c), "得"); }

    /// <summary>P2・P3・P11：設備 28＝1000×3×(0.0066−0.00146667)÷0.55・払い 15.4（製材 7・労働 21）。投資家 60 と国庫 40 が出せる時は、同じ比で 9.24 と 6.16。お金の和は動かない。</summary>
    [Fact]
    public void P2_P3_P11_要る額だけを二つの財布が同じ比で払う()
    {
        var a = Pay(60, 40);
        Near(28, a.Built, "設備", 1e-6); Near(9.24, a.Investor, "投資家", 1e-6); Near(6.16, a.State, "国庫", 1e-6); Near(7, a.Lumber, "製材", 1e-6); Near(7, a.LumberDemand, "製材の需要", 1e-6); Near(6.16, a.Asked, "国庫の請求", 1e-6);
        Assert.True(Math.Abs(a.Money) <= 1e-9 * 1e6, $"お金の和が {a.Money} 動いた");
        var b = Pay(1000, 0); Near(28, b.Built, "投資家だけ", 1e-6); Near(15.4, b.Investor, "投資家だけの払い", 1e-6); Assert.Equal(0.0, b.State);
    }

    /// <summary>P4：出せるお金が 10 なら 10 を払い、設備は 10÷0.55＝18.182。P6：製材の在庫が 1 なら設備 4・払い 2.2（製材 0.7・労働 1.5）で、製材の需要は 7 のまま残る。</summary>
    [Fact]
    public void P4_P6_お金と製材で止まる()
    {
        var a = Pay(6, 4); Near(10 / 0.55, a.Built, "設備"); Near(6, a.Investor, "投資家", 1e-6); Near(4, a.State, "国庫", 1e-6);
        var b = Pay(60, 40, lumber: 1); Near(4, b.Built, "設備", 1e-6); Near(2.2, b.Investor + b.State, "払い", 1e-6); Near(1, b.Lumber, "買えた製材"); Near(7, b.LumberDemand, "製材の需要", 1e-6); Near(0.6, b.Investor / (b.Investor + b.State), "投資家の比", 1e-6);
        Assert.True(Math.Abs(b.Money) <= 1e-9 * 1e6);
    }

    /// <summary>P11b：製材の作り手が居る州では、製材の代金 4.9 が作り手の売上に全部入り、賃金と持ち主の取り分に割れる（商人へは行かない）。投資家 2.94 と国庫 1.96 の両方の分が届き、人の貯蓄と国庫の和は動かない。</summary>
    [Fact]
    public void P11b_製材の代金は作り手の売上と賃金と取り分になる()
    {
        double Run(bool makers, out double revenue, out double wages, out double merchant, out double money, out double state)
        {
            var (sim, w, c, port) = Board(); var ip = port.Pops[port.InvestorPopIndex]; ip.SetSavings(60 / 0.04); port.LastPortThroughput = 1000; w.FiscalCapacityPerMonth = new MoneyPerMonth(40 / (w.AdminSpending * 0.15 * 3)); w.SetTreasuryRaw(1e5);
            var m = port.Markets[Catalog.LumberId]; m.Stock = 1e6; var ps = port.Producers.Where(p => p.GoodId == Catalog.LumberId && p.LaborPopIndex >= 0 && p.OwnerPopIndex >= 0).ToList(); Assert.NotEmpty(ps);
            for (int i = 0; i < ps.Count; i++) { ps[i].Output = i == 0 ? 10 : 0; ps[i].LastInputFill = 1; ps[i].RentShare = new Share(0.25); ps[i].LastRevenue = ps[i].LastCost = 0; }
            if (!makers) port.Producers.RemoveAll(p => p.GoodId == Catalog.LumberId);
            port.Producers.RemoveAll(p => p.GoodId == Catalog.LaborId);   // 工賃は商人へ＝製材の代金と分けて読む
            var mp = port.Pops[port.MerchantPopIndex]; var lp = port.Pops[ps[0].LaborPopIndex]; if (!(lp.Size > 1)) lp.Size = 1; double money0 = Money(w), m0 = mp.Savings.Value, t0 = w.Treasury.Value, l0 = lp.Savings.Value;
            typeof(MultiNationSim).GetMethod("StepPorts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim, null);
            revenue = ps.Sum(p => p.LastRevenue); wages = ps.Sum(p => p.LastCost); merchant = mp.Savings.Value - m0; money = Money(w) - money0; state = t0 - w.Treasury.Value; Assert.NotSame(lp, mp); Assert.True(!makers || lp.Savings.Value > l0, "製材の働き手に賃金が届かない"); return port.PortCapacity;
        }
        double a = Run(true, out double rev, out double wage, out double mer, out double sum, out double st), b = Run(false, out double rev0, out _, out double mer0, out double sum0, out double st0);
        Near(28, a, "設備", 1e-6); Near(a, b, "作り手の有無で設備は同じ", 1e-9); Near(4.9, rev, "作り手の売上＝製材 7×0.7", 1e-6); Assert.Equal(0.0, rev0); Near(0.75 * 4.9, wage, "賃金＝持ち主の取り分 0.25 の残り", 1e-6);
        Near(10.5, mer, "商人へは労働 21×0.5 だけ", 1e-6); Near(15.4, mer0, "作り手が居なければ全部が商人へ", 1e-6); Near(6.16, st0, "国庫", 1e-6); Assert.True(st > 0 && st <= st0 + 1e-9, $"国庫の払い {st}（国の取り分が戻る分だけ小さくてよい）");
        Assert.True(Math.Abs(sum) <= 1e-9 * 1e6 && Math.Abs(sum0) <= 1e-9 * 1e6, $"お金の和が {sum}・{sum0} 動いた");
    }

    /// <summary>P5・P7・P8b：減った後の設備が潜在量を超える港は 0。船の値段が 100 倍なら足りない分ちょうど 1,000・払い 550。設備 1,000・潜在量 1,000 なら減った 8 を埋めて 4.4。</summary>
    [Fact]
    public void P5_P7_P8b_足りない分で止まる()
    {
        var a = Pay(1000, 0, built: 1100); Assert.Equal((0.0, 0.0, 0.0), (a.Built, a.Investor, a.LumberDemand)); Assert.Equal(0.0, Pay(0, 1000, built: 1100).Asked);
        var b = Pay(1000, 0, also: w => { foreach (var r in w.Regions) r.Markets[Catalog.SailingShipId].Price *= 100; }); Near(1000, b.Built, "率 1"); Near(550, b.Investor, "払い", 1e-6);
        var d = Pay(1000, 0, built: 1000); Near(8, d.Built, "減った分", 1e-6); Near(4.4, d.Investor, "減った分の払い", 1e-6);
    }

    /// <summary>P9：国の船が 1 隻も尽きていなくても、尽きていても同じだけ建つ（旧の門は尽きた国だけ）。P12：蒸気の動力を知らない国・助走の間・投資家の居ない州は 0。</summary>
    [Fact]
    public void P9_P12_船の余りは門でなく_蒸気と助走は門()
    {
        Assert.Equal(Pay(60, 40).Built, Pay(60, 40, also: w => { foreach (var r in w.Regions) r.LastTradeThrottle = 0.1; }).Built);
        var no = Pay(60, 40, also: w => w.Discovered[Discovery.SteamRow] = false); Assert.Equal((0.0, 0.0, 0.0), (no.Built, no.Investor, no.Asked));
        var (_, w, c, port) = Board(); port.Pops[port.InvestorPopIndex].SetSavings(1e4); Assert.Equal(default, Transport.ViewPorts(w, c, true)); var v = Transport.ViewPorts(w, c, false); Assert.True(Transport.PortBillOf(w, port, c, v, new Share(1.0)).Investor > 0);
        port.InvestorPopIndex = -1; Assert.Equal(default, Transport.PortBillOf(w, port, c, v, new Share(1.0)));
    }

    /// <summary>計器 port_s の右端の 9 列が、手の数のとおり：減る前の設備 0・得 0.0066・持つ費用 0.00146667・建設費 0.55・足したい設備 28・お金のずれ 0・足りない分 1,000・減った分 0・詰める率 0.028。</summary>
    [Fact]
    public void 計器は減る前の設備と得と費用を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_port_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "*");
        try
        {
            Pay(60, 40, built: 0, also: w => board = w);
            var a = Instruments.PortPeek(board!.Regions.First(r => r.LastTradePotential > 0))!;
            Near(0.0066, a[1], "得", 1e-6); Near(0.55 * 0.008 / 3, a[2], "持つ費用"); Near(0.55, a[3], "建設費"); Near(28, a[4], "足したい設備", 1e-6); Assert.Equal(0.0, a[0]); Assert.True(Math.Abs(a[5]) < 1e-12); Near(1000, a[6], "足りない分"); Assert.Equal(0.0, a[7]); Near(0.028, a[8], "詰める率", 1e-6);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
    private static World? board;
}
