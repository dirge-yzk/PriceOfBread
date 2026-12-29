using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>家事奉仕の値段が、役務の狭い帯（参照の 0.3〜3 倍）でなく財の側の広い帯（0.01〜100 倍）を読むことの番人。(2242) c347lx 盤 16・設計 D:/PoB_work/spare_1205/root1223_servantdemand.md の線甲〈AI の推奨・確認待ち〉。
/// 期待値はコードの式を呼ばず、1 日の歩〈ln p → 帯(ln p＋ln(1＋0.48×需給の差÷30))〉を別に解いた手の数：供給 0 で参照の 21.806 倍・需要 0 で 0.0456 倍（狭い帯なら 2.355 倍・0.394 倍）。
/// 突然変異（狭い帯へ戻す）＝measurements/m2242_20261224_mutants.txt の M18。</summary>
public class ServantPriceBandTests
{
    /// <summary>役務 good の値段を参照の priceMult 倍から、需要と供給を固定したまま days 日の歩を times 回。戻り＝参照に対する倍率と、1 日ずつの道を通った回数。</summary>
    private static (double Mult, long DailyRuns) Step(int good, double priceMult, double demand, double supply, int days, int times)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region; var c = sim.World.Coef;
        foreach (var g in r.Goods) { var m0 = r.Markets[g.Id]; m0.LastDemand = 0; m0.LastProduced = 0; }   // 他の財は動かさない
        var m = r.Markets[good];
        double wrp = Catalog.RefPrices[good] * r.PriceLevel;
        m.LastDemand = demand; m.LastProduced = supply; m.LastImport = 0; m.LastExport = 0; m.Stock = 0;
        m.Price = priceMult * wrp;
        var cost = new long[CostLedger.Count];
        for (int i = 0; i < times; i++) MarketFlow.StepDay(r, c, days, cost);
        return (m.Price / wrp, cost[CostLedger.PriceDailyRunsSvc]);
    }

    [Fact]
    public void 使用人が居ない州の値段は参照の21_8倍で止まり_ほかの役務は狭い帯のまま()
    {
        Assert.InRange(Step(Catalog.DomesticServiceId, 1.0, 300, 0, 30, 60).Mult, 21.806 * 0.999, 21.806 * 1.001);
        foreach (int other in new[] { Catalog.EducationId, Catalog.HealthcareId, Catalog.AdminId })
            Assert.InRange(Step(other, 1.0, 300, 0, 30, 60).Mult, 2.355 * 0.999, 2.355 * 1.001);
    }

    [Fact]
    public void 使用人が少しだけ居る州と居ない州の値段は続いている()
    {
        double none = Step(Catalog.DomesticServiceId, 1.0, 300, 0, 30, 60).Mult;
        double few = Step(Catalog.DomesticServiceId, 1.0, 300, 0.3, 30, 60).Mult;   // 供給は需要の 0.1%
        Assert.True(few < none, $"供給がある方が高い（{few}・{none}）");
        Assert.True((none - few) / none < 0.01, $"供給 0 の所に段がある（{few}・{none}）");
        Assert.True(few > 20, $"前提が崩れた：広い帯の端へ寄っていない（{few}）");
    }

    [Fact]
    public void 買い手が居ない州の値段は有限で正の所に止まり_そこから戻れる()
    {
        double low = Step(Catalog.DomesticServiceId, 1.0, 0, 300, 30, 60).Mult;
        Assert.InRange(low, 0.0456 * 0.998, 0.0456 * 1.002);
        Assert.True(Step(Catalog.DomesticServiceId, low, 300, 100, 30, 24).Mult > 1.0, "買い手が戻っても値段が参照まで戻らない");
    }

    /// <summary>消費の月と値段の歩を交互に回す。貯蓄を大きく置くので予算は縛らない。供給は、参照の値段での需要の半分に置く。
    /// (2242) 家事奉仕の量＝λ×必要×p^−0.7・λ＝残り÷(A＋B×p^0.3)（A・B＝参照の値段でのほかの贅沢と家事奉仕の 1 人の費用。ほかの財の値段は参照に止める）
    /// ＝釣り合う p は p^−0.7×(A＋B)÷(A＋B×p^0.3)＝0.5 の解（この盤で約 2.63）。狭い帯では 1.97 倍で止まり、不足が残る。</summary>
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

    /// <summary>まとめて進める歩と 1 日ずつの歩。3 倍と 8 倍＝帯の内側の近い式、21.7 倍＝止まる所の近くの閉じた式、12 倍＝どちらも使わず 1 日ずつ。</summary>
    [Theory]
    [InlineData(3.0, 200, 100, false)]
    [InlineData(8.0, 200, 100, false)]
    [InlineData(21.7, 300, 0, false)]
    [InlineData(12.0, 300, 0, true)]
    public void まとめて進めた値段は1日ずつの値段と合う(double start, double demand, double supply, bool daily)
    {
        int svc = Catalog.DomesticServiceId;
        var one = Step(svc, start, demand, supply, 1, 10);
        var ten = Step(svc, start, demand, supply, 10, 1);
        Assert.Equal(daily ? 10 : 0, ten.DailyRuns);   // 狙った道を通った
        double moved = System.Math.Abs(one.Mult / start - 1), gap = System.Math.Abs(ten.Mult / one.Mult - 1);
        Assert.True(moved > 0.001, $"前提が崩れた：値段が動いていない（{one.Mult}）");
        Assert.True(gap < 0.005 && gap < 0.02 * moved, $"10 日の歩 {ten.Mult}・1 日ずつ {one.Mult}");   // 許し＝値段の 0.5% と、動いた分の 2% の両方
    }
}
