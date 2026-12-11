using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1793) c236sq 在庫の差を〈1−√(在庫÷目標)〉へ（MarketFlow.cs の gap の 1 行）の単体の機構の試験。事前登録 measurements/m1793_20261212_prereg_sq.txt の門 G1〜G5。
/// 盤面は試験の中で置く（英の 1 州・役務でない財と役務の財・他の財は需要と産出 0＝死んだ財）。TargetStockBuffer＝1 なので目標＝需要。
/// 期待値はエンジンの関数を呼ばず、手の式（gap＝1−√(S÷T)・止まる所 0.13×gap＋0.48×flow＝0）と係数から作る。
/// 突然変異（measurements/m1793_20261212/mut_*.txt）：μ1 旧の形 (T−S)÷(T＋S)→G1(d)・G2・G3 赤／μ2 線形 1−S÷T→G1(c)(d) 赤／μ4 √ の中の max(S,0) を外す→G1(e) 赤。</summary>
public class StockGapSqrtTests
{
    private const double D = 100;

    private static (Simulation sim, Good[] goods) Make(int n, bool service = false)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region;
        foreach (var g in r.Goods) { var m0 = r.Markets[g.Id]; m0.LastDemand = 0; m0.LastProduced = 0; m0.LastImport = 0; m0.LastExport = 0; }
        var goods = r.Goods.Where(g => g.RefPrice > 0 && (service ? g.Tier == GoodTier.Service && !Catalog.IsLaborGood(g.Id) : g.Tier != GoodTier.Service)).Take(n).ToArray();
        Assert.True(goods.Length == n, $"前提が崩れた：財が {goods.Length} 個（要る数 {n}）");
        return (sim, goods);
    }

    private static double Rp(Region r, Good g) => g.RefPrice * r.PriceLevel;

    private static void Set(Region r, Good g, double demand, double produced, double stock, double priceOverRp)
    {
        var m = r.Markets[g.Id];
        m.LastDemand = demand; m.LastProduced = produced; m.LastImport = 0; m.LastExport = 0; m.Stock = stock;
        m.Price = priceOverRp * Rp(r, g);
    }

    /// <summary>値段＝支点・産出＝需要（flow＝0）で 1 日回し、値段の変化から gap を当てる（y＝速さ_在庫×gap÷30×PriceAmpCenter）。</summary>
    private static double GapOf(double stock, out double ratio)
    {
        var (sim, gs) = Make(1); var r = sim.World.Region; var g = gs[0]; var c = sim.World.Coef;
        Set(r, g, D, D, stock, 1.0);
        MarketFlow.StepDay(r, c, 1);
        ratio = r.Markets[g.Id].Price / Rp(r, g);
        return (ratio - 1) / (c.PriceAdjustSpeed / 30 * c.PriceAmpCenter);
    }

    private static double Hand(double r) => 1 - System.Math.Sqrt(r);

    [Fact]
    public void G1_形は在庫0で1_目標で0_目標の近くの傾きは旧と同じ_下は飽和しない()
    {
        GapOf(D, out double same);
        Assert.Equal(1.0, same);   // (a) S＝T：gap 0＝値段がビットで動かない
        double g0 = GapOf(0, out _);
        Assert.True(System.Math.Abs(g0 - 1) <= 1e-6, $"(b) 在庫 0 の gap {g0:R}（期待 1）");
        foreach (double d in new[] { 1e-3, -1e-3 })
        {
            double gd = GapOf(D * (1 + d), out _);
            Assert.True(System.Math.Abs(gd / (-d / 2) - 1) <= 1e-3, $"(c) 在庫＝目標×(1{d:+0.###;-0.###}) の gap {gd:R}（傾き −1/2 の期待 {-d / 2:R}）");
        }
        foreach (double rr in new[] { 4.0, 9.0 })
        {
            double gr = GapOf(D * rr, out _);
            Assert.True(System.Math.Abs(gr / Hand(rr) - 1) <= 1e-6, $"(d) r＝{rr} の gap {gr:R}（手の式 {Hand(rr):R}）");
        }
    }

    [Theory]
    [InlineData(0.0, 1.0, 5.0, 1)]       // (e) 需要 0（目標 0）・産出＞0・在庫＞0：1 日
    [InlineData(0.0, 1.0, 5.0, 30)]      // 同じ盤面を 30 日（閉じた形の道）
    [InlineData(D, D, -1e-12, 1)]        // 在庫が丸めの −ε
    [InlineData(D, D, -1e-12, 30)]
    public void G1e_目標0や負の丸めの在庫でも値段は有限で正(double demand, double produced, double stock, int days)
    {
        var (sim, gs) = Make(1); var r = sim.World.Region; var g = gs[0];
        Set(r, g, demand, produced, stock, 1.0);
        MarketFlow.StepDay(r, sim.World.Coef, days);
        double p = r.Markets[g.Id].Price;
        Assert.True(double.IsFinite(p) && p > 0, $"値段 {p:R}（需要 {demand}・在庫 {stock}・{days} 日）");
    }

    [Fact]
    public void G2_在庫の山が大きいほど止まる値段が段階的に下がる()
    {
        var (sim, gs) = Make(3); var r = sim.World.Region; var c = sim.World.Coef;
        double[] rs = { 4, 16, 64 };
        for (int i = 0; i < 3; i++) Set(r, gs[i], D, D, D * rs[i], 1.0);
        for (int mo = 0; mo < 60; mo++) MarketFlow.StepDay(r, c, 30);
        double[] dev = new double[3];
        for (int i = 0; i < 3; i++) dev[i] = r.Markets[gs[i].Id].Price / Rp(r, gs[i]);
        // 手の止まる所（供給＝需要）：flow＝(1−x^(2e))÷(1＋x^(2e))＝f・f＝−(速さ_在庫÷速さ_流れ)×gap
        double f = -(c.PriceAdjustSpeed / c.FlowAdjustSpeed) * Hand(4);
        double x4 = System.Math.Pow((1 - f) / (1 + f), 1.0 / (2 * c.PriceElasticity));
        Assert.True(System.Math.Abs(dev[0] / x4 - 1) <= 0.05, $"r＝4 の止まる値段÷支点 {dev[0]:R}（手の式 {x4:R}）");
        Assert.True(dev[1] < 0.5 * dev[0], $"r＝16 の止まる値段 {dev[1]:R} が r＝4 の半分 {0.5 * dev[0]:R} 以上（段階になっていない）");
        Assert.True(dev[2] < dev[1], $"r＝64 の値段 {dev[2]:R} が r＝16 の {dev[1]:R} 以上");
        foreach (double d in dev) Assert.True(double.IsFinite(d) && d > 0, $"値段 {d:R}");
    }

    [Fact]
    public void G3_能力が需要の2倍で費用の安い財の在庫の山が止まる()
    {
        var (sim, gs) = Make(1); var r = sim.World.Region; var g = gs[0]; var c = sim.World.Coef;
        const double cap = 2 * D, qMc = 0.27, toward = 0.15, wear = 0.005;
        double rp = Rp(r, g), mc = qMc * rp, prod = D, stock = D;
        Set(r, g, D, prod, stock, 1.0);
        var ratio = new double[240];
        for (int mo = 0; mo < 240; mo++)
        {
            var m = r.Markets[g.Id];
            m.LastDemand = D; m.LastProduced = prod; m.LastImport = 0; m.LastExport = 0; m.Stock = stock;
            MarketFlow.StepDay(r, c, 30);
            double p = m.Price;
            // 試験の中の作り手（手の式）：目標＝能力×採算・採算＝clamp01((P−mc)÷(傾き×mc))・Toward・売り＝需要まで・腐り
            double margin = System.Math.Min(1, System.Math.Max(0, (p - mc) / (c.SupplySlope * mc)));
            prod += toward * (cap * margin - prod);
            double sold = System.Math.Min(D, stock + prod);
            stock = stock + prod - sold;
            stock -= wear * stock;
            ratio[mo] = stock / D;
        }
        double k = c.FlowAdjustSpeed / c.PriceAdjustSpeed;
        double rStar = System.Math.Pow(1 + k * (1 - qMc) / (1 + qMc), 2);
        Assert.True(ratio[239] > 1 && ratio[239] <= 1.2 * rStar, $"240 か月目の在庫÷目標 {ratio[239]:R}（1 より上・r*×1.2＝{1.2 * rStar:R} 以下）");
        double grow = ratio[239] / ratio[179] - 1;
        Assert.True(System.Math.Abs(grow) < 0.05, $"180→240 か月の伸び {grow:R}（5% 未満＝止まった）・180 か月目 {ratio[179]:R}");
    }

    [Fact]
    public void G4_閉じた形と日ごとの輪が同じ差を読む()
    {
        double[] rs = { 0.25, 1, 4, 16 };
        var (a, ga) = Make(4); var (b, gb) = Make(4);
        for (int i = 0; i < 4; i++) { Set(a.World.Region, ga[i], D, D, D * rs[i], 1.0); Set(b.World.Region, gb[i], D, D, D * rs[i], 1.0); }
        MarketFlow.StepDay(a.World.Region, a.World.Coef, 30);
        for (int d = 0; d < 30; d++) MarketFlow.StepDay(b.World.Region, b.World.Coef, 1);
        for (int i = 0; i < 4; i++)
        {
            double pa = a.World.Region.Markets[ga[i].Id].Price, pb = b.World.Region.Markets[gb[i].Id].Price;
            Assert.True(System.Math.Abs(System.Math.Log(pa / pb)) < 0.02, $"r＝{rs[i]}：30 日×1 の {pa:R} と 1 日×30 の {pb:R} の対数の差が 0.02 以上");
        }
        // 対照：r＝16 は 30 日で値段が動いた（差を読んでいる）
        Assert.True(a.World.Region.Markets[ga[3].Id].Price < 0.9 * Rp(a.World.Region, ga[3]), "対照：r＝16 で値段が 1 割も下がらない");
    }

    [Fact]
    public void G5_役務の枝は在庫の差を読まない()
    {
        double[] stocks = { 0, D, 100 * D };
        var svc = new double[3]; var goods = new double[3];
        for (int i = 0; i < 3; i++)
        {
            var (s, gs) = Make(1, service: true); Set(s.World.Region, gs[0], D, D, stocks[i], 1.0);
            MarketFlow.StepDay(s.World.Region, s.World.Coef, 30);
            svc[i] = s.World.Region.Markets[gs[0].Id].Price;
            var (t, gt) = Make(1); Set(t.World.Region, gt[0], D, D, stocks[i], 1.0);
            MarketFlow.StepDay(t.World.Region, t.World.Coef, 30);
            goods[i] = t.World.Region.Markets[gt[0].Id].Price;
        }
        Assert.Equal(System.BitConverter.DoubleToInt64Bits(svc[0]), System.BitConverter.DoubleToInt64Bits(svc[1]));
        Assert.Equal(System.BitConverter.DoubleToInt64Bits(svc[0]), System.BitConverter.DoubleToInt64Bits(svc[2]));
        Assert.True(goods[0] > goods[1] && goods[1] > goods[2], $"対照：役務でない財は在庫で値段が変わる（{goods[0]:R}・{goods[1]:R}・{goods[2]:R}）");
    }

    [Theory]
    [InlineData(3.0)]    // g＝3.6923×1.5÷3.5＝1.582＞1（max なしなら (1−g)²＝0.339 の偽の止まる所）
    [InlineData(1.5)]    // g＝3.6923×0.75÷2.75＝1.007＞1
    public void G6_計器の止まる所の見込みはgが1以上で0(double u)
    {
        var c = new Coefficients();
        double su = c.SupplySlope * u, g = c.FlowAdjustSpeed / c.PriceAdjustSpeed * su / (2 + su);
        Assert.True(g >= 1, $"対照：この u で g≧1（g＝{g:R}）");
        Assert.Equal(0.0, Instruments.PcRestF(u, c));
        Assert.True(Instruments.PcRestF(1.0, c) > 0.05, "対照：g＜1 の u＝1 は正");
    }
}
