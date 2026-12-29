using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>家事奉仕の値段が、家計の買う量と釣り合う所まで動く事の番人。(2242) c347lx 盤 16。使用人の居ない州で止まる所は <see cref="ServicePriceTests"/>。</summary>
public class ServantPriceTests
{
    /// <summary>消費の月と値段の歩を交互に回す。貯蓄を大きく置くので予算は縛らない。供給は、参照の値段での需要の半分に置く。
    /// (2242) 家事奉仕の量＝λ×必要×p^−0.7・λ＝残り÷(A＋B×p^0.3)（A・B＝参照の値段でのほかの贅沢と家事奉仕の 1 人の費用。ほかの財の値段は参照に止める）
    /// ＝釣り合う p は p^−0.7×(A＋B)÷(A＋B×p^0.3)＝0.5 の解（この盤で約 2.63）。参照の 3 倍の帯が在ると 1.97 倍で止まり、不足が残る。</summary>
    [Fact]
    public void 需要が供給の2倍の州は値段が2_6倍まで上がって釣り合う()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World; var r = w.Region; int svc = Catalog.DomesticServiceId;
        var m = r.Markets[svc];
        r.CapitalEnabled = false;   // 建設なし（資本の区画の無い州＝建てたい額も立たない）
        void Month(bool hold)
        {
            w.PriceLevel = 1.0;
            foreach (var g in r.Goods) if (hold || g.Id != svc) r.Markets[g.Id].Price = Catalog.RefPrices[g.Id];
            foreach (var p in w.AllPops())
            {
                p.SetSavings(1e12);
                p.EarnedPerMonth = new MoneyPerMonth(100.0 * p.Size);   // 1 人の先月の稼ぎは毎月同じ（必需の払いより厚い）
            }
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        }
        // 値段を参照に留めて回す＝開幕の産出が、人数×産出 0.30 の能力へ寄り切るのを待つ
        for (int i = 0; i < 60; i++) Month(true);
        double d0 = m.LastDemand, s0 = m.LastProduced;
        Assert.True(d0 > 0 && s0 > 0, $"前提が崩れた：需要 {d0}・供給 {s0}");
        w.Coef.DomesticServiceProductivity *= d0 / (2 * s0);   // 供給を、参照の値段での需要の半分に置く
        for (int i = 0; i < 60; i++) Month(true);
        double a = 0, b = Catalog.Goods[svc].BaseNeed * Catalog.RefPrices[svc];
        foreach (var g in r.Goods) if (g.Tier == GoodTier.Luxury && r.Markets[g.Id].PopBought is not null) a += g.BaseNeed * Catalog.RefPrices[g.Id] * (1 + (r.MerchantPopIndex >= 0 ? w.Coef.MerchantMargin : 0));   // 買い値＝値段×(1＋商人の取り分)
        double lo = 1, hi = 10; for (int i = 0; i < 100; i++) { double p = (lo + hi) / 2; if (System.Math.Pow(p, -0.7) * (a + b) / (a + b * System.Math.Pow(p, 0.3)) > 0.5) lo = p; else hi = p; }
        Assert.InRange(lo, 2.5, 2.692);   // 前提：ほかの贅沢が在るので、単独の弾力の解 2^(1÷0.7)＝2.692 より低い
        for (int i = 0; i < 60; i++) { Month(false); MarketFlow.StepDay(r, w.Coef, 30); }
        double mult = m.Price / (Catalog.RefPrices[svc] * r.PriceLevel);
        Assert.InRange(m.LastProduced / d0, 0.499, 0.501);     // 前提：供給は置いたまま
        Assert.InRange(mult, lo * 0.99, lo * 1.01);
        Assert.InRange(m.LastDemand / m.LastProduced, 0.99, 1.01);
    }
}
