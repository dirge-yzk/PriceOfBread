using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1885) c261sr 船の買いに減耗の埋めを足し、海運の容量の不動点を目標にそろえる機構の試験。事前登録 measurements/m1885_20261214_prereg_sr.txt。
/// 新の規則：船の買い〈容量の単位〉＝この月に沈んだ分（減耗の前−後）＋r×(目標−月の初めの容量)＝買い切れる時の月の後の容量は 月の初めの容量＋r×(目標−月の初めの容量)。
/// 期待値は試験が自分の式で書く（目標＝正の潜在量の和×(1＋植民地の船の負担)・Transport の関数から作らない）。盤面は試験の中で置く（フランス 1 国・助走なし）。
/// </summary>
public class ShipReplaceTests
{
    private const double R = 0.15, D = 0.02;   // 前提の確かめに使う（盤面の係数と同じかを Assert する）

    private static Simulation Nation()
    {
        var n = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0];
        var w = n.World;
        int k = 0;
        foreach (var r in w.Regions) r.LastTradePotential = 1000.0 * ++k;
        w.ColonialShipBurden = 0.5;
        foreach (var r in w.Regions)
        {
            var sail = r.Markets[Catalog.SailingShipId]; var steam = r.Markets[Catalog.SteamshipId];
            sail.Stock = 1_000_000; if (!(sail.Price > 1e-9)) sail.Price = 1.0;
            steam.Stock = 0; steam.LastProduced = 0; steam.LastImport = 0;
            if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(1e9);
            if (r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        }
        Assert.Equal(R, w.Coef.TransportBuildRate);
        Assert.Equal(D, w.Coef.TransportDecay);
        Assert.True(w.Regions.Count(HasBuyer) >= 2, "前提：買い手の居る州が 2 つ以上");
        return n;
    }

    /// <summary>試験が自分で足す目標：正の潜在量の和×(1＋負担)。</summary>
    private static double TargetOf(World w)
    {
        double t = 0;
        foreach (var r in w.Regions) if (r.LastTradePotential > 0) t += r.LastTradePotential;
        return t * (1.0 + w.ColonialShipBurden);
    }

    private static double SailStock(World w) => w.Regions.Sum(r => r.Markets[Catalog.SailingShipId].Stock);

    private static bool Near(double a, double b, double tol) => Math.Abs(a - b) <= tol * Math.Max(1e-300, Math.Abs(b));

    [Fact]
    public void A_買い切れる盤面で容量は目標へ寄る()
    {
        var w = Nation().World; var c = w.Coef;
        double t = TargetOf(w);
        Assert.True(t > 0, "前提：目標が 0");
        // 前提：消した旧の式（試験の中で組む：減耗の後〈目標−容量〉×r を買う）なら 0.898 倍に止まる＝この盤面と月の数は旧と新を見分ける
        double old = 0;
        for (int m = 0; m < 120; m++) { old *= 1.0 - D; old += (t - old) * R; }
        Assert.True(Math.Abs(old / t - R / (1.0 - (1.0 - R) * (1.0 - D))) <= 1e-4, $"前提：旧の式の容量÷目標 {old / t}");
        w.ShipCapacity = 0;
        for (int m = 0; m < 120; m++) Transport.Step(w, c);
        double ratio = w.ShipCapacity / t;
        Assert.True(Math.Abs(ratio - 1.0) <= 1e-6, $"120 か月の後の容量÷目標 {ratio}（旧の式なら {old / t}）");
    }

    [Fact]
    public void B_不動点の容量は月の歩で動かない()
    {
        var w = Nation().World; var c = w.Coef;
        double t = TargetOf(w);
        double fp = Transport.ShipFixedPoint(w, c);
        Assert.True(Near(fp, t, 1e-12), $"不動点 {fp}・試験の目標 {t}");
        w.ShipCapacity = fp;
        double s0 = SailStock(w);
        Transport.Step(w, c);
        Assert.True(Near(w.ShipCapacity, fp, 1e-9), $"1 か月で {fp}→{w.ShipCapacity}");
        Assert.True(s0 - SailStock(w) > 0, "対照：沈んだ分を埋める買いが無い");
    }

    [Fact]
    public void C1_目標を越えた容量は増えない()
    {
        var w = Nation().World; var c = w.Coef;
        double t = TargetOf(w);
        double cap0 = 1.05 * t;
        w.ShipCapacity = cap0;
        double s0 = SailStock(w);
        Transport.Step(w, c);
        double want = cap0 + R * (t - cap0);
        Assert.True(Near(w.ShipCapacity, want, 1e-9), $"1.05 倍の容量の 1 か月の後 {w.ShipCapacity}・試験の式 {want}");
        Assert.True(w.ShipCapacity < cap0, "容量が月の初めより増えた");
        Assert.True(s0 - SailStock(w) > 0, "対照：1.05 倍では沈んだ分の一部を埋める買いがある");
        var w2 = Nation().World;
        double cap2 = 1.2 * TargetOf(w2);   // r÷(r−d)＝1.1538 倍以上
        w2.ShipCapacity = cap2;
        double s2 = SailStock(w2);
        Transport.Step(w2, w2.Coef);
        Assert.Equal(s2, SailStock(w2));
        Assert.True(Near(w2.ShipCapacity, cap2 * (1.0 - D), 1e-12), $"1.2 倍の容量の 1 か月の後 {w2.ShipCapacity}");
    }

    /// <summary>船の買い手（線 2・試験の側の定義）：人の居る商人、居なければ人の居る投資家。どちらも居ない州は割り当ての数に入らない。</summary>
    private static bool HasBuyer(Region r) => new[] { r.MerchantPopIndex, r.InvestorPopIndex }.Any(i => i >= 0 && r.Pops[i].Size > 1e-12);

    [Fact]
    public void C2_買い手の居る州が無い国は買わない()
    {
        var w = Nation().World; var c = w.Coef;
        double t = TargetOf(w);
        foreach (var r in w.Regions) { r.Pops[r.MerchantPopIndex].Size = 0; r.Pops[r.InvestorPopIndex].Size = 0; }
        Assert.Equal(0.0, Transport.ShipFixedPoint(w, c));
        Assert.Equal(0.0, Transport.ShipWantPerRegion(w, c, t, 0.5 * t));
        w.ShipCapacity = 0.5 * t;
        double s0 = SailStock(w);
        Transport.Step(w, c);
        Assert.Equal(s0, SailStock(w));
        Assert.True(Near(w.ShipCapacity, 0.5 * t * (1.0 - D), 1e-12), $"容量 {w.ShipCapacity}");
    }

    /// <summary>線 2：商人が 0 人の州は投資家が自分の貯蓄で買い、投資家も居ない州の割り当てはほかの州へ回る＝国の買いの和は変わらない（前は空の商人が選ばれ、割り当てが消えた）。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void E_商人の居ない州は投資家が買い_どちらも居ない州の割り当ては消えない(bool noInvestor)
    {
        double Bought(bool empty)
        {
            var w = Nation().World; w.ShipCapacity = 0.5 * TargetOf(w); var r = w.Regions[0];
            if (empty) { r.Pops[r.MerchantPopIndex].Size = 0; r.Pops[r.MerchantPopIndex].SetSavings(0); if (noInvestor) r.Pops[r.InvestorPopIndex].Size = 0; }
            double s0 = SailStock(w), own = r.Markets[Catalog.SailingShipId].Stock;
            Transport.Step(w, w.Coef);
            if (empty) Assert.Equal(noInvestor, r.Markets[Catalog.SailingShipId].Stock == own);
            return s0 - SailStock(w);
        }
        double all = Bought(false); Assert.True(all > 0, "対照：買いが無い"); Assert.True(Near(Bought(true), all, 1e-9), "国の買いの和");
    }

    /// <summary>線 2：国庫の準備の金属は、商人が 0 人なら投資家が買う。どちらも居なければ売れない。</summary>
    [Fact]
    public void F_準備の金属は商人が居なければ投資家が買う()
    {
        var n = Nation(); var r = n.World.Regions.First(x => x.GoodOf(Catalog.SilverId) is not null); var m = r.Markets[Catalog.SilverId];
        double Sell() => (double)typeof(Simulation).GetMethod("SellReserve", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(n, [r, Catalog.SilverId, 5.0, 1.0])!;
        var inv = r.Pops[r.InvestorPopIndex]; r.Pops[r.MerchantPopIndex].Size = 0; r.Pops[r.MerchantPopIndex].SetSavings(0); inv.SetSavings(100); double q = m.Stock;
        Assert.Equal(5.0, Sell(), 9); Assert.Equal(95.0, inv.Savings.Value, 9); Assert.Equal(q + 5, m.Stock, 6);
        inv.Size = 0; Assert.Equal(0.0, Sell());
    }

    [Fact]
    public void D_開幕の解きの保ちの買いは次の月の買いと同じ()
    {
        var n1 = Nation(); var w1 = n1.World; var c1 = w1.Coef;
        n1.SolveOpeningTransport();
        double t = TargetOf(w1);
        Assert.True(Near(w1.ShipCapacity, t, 1e-12), $"開幕の解きの容量 {w1.ShipCapacity}・試験の目標 {t}");
        double keepSum = w1.Regions.Where(HasBuyer).Sum(r => r.Markets[Catalog.SailingShipId].Stock) / c1.TargetStockBuffer;

        var w2 = Nation().World; var c2 = w2.Coef;
        w2.ShipCapacity = Transport.ShipFixedPoint(w2, c2);
        double s0 = SailStock(w2);
        Transport.Step(w2, c2);
        double bought = s0 - SailStock(w2);
        Assert.True(bought > 0, "対照：次の月の買いが 0");
        Assert.True(Near(keepSum, bought, 1e-9), $"開幕の保ちの買いの和 {keepSum}・次の月の買い {bought}");
        double want = D * t / c2.TransportCapPerUnit;   // 不動点 T で沈む d×T を埋める（差の項 0）
        Assert.True(Near(bought, want, 1e-9), $"次の月の買い {bought}・試験の式 d×目標÷1 単位 {want}");
    }
}
