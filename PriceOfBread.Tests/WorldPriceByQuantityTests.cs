using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2355) c370pw 世界の値段の平均（InternationalMarket.Price）＝道のつながる州の金建ての値段を、その州の需要＋産出で重くした平均。
/// 参照の値段の 0.1〜10 倍の切りは消した（台帳 A133）。盤面は試験の中で置き、期待は手の数。事前登録 measurements/m2355_20261228_prereg_pw.txt の門 G1〜G8（G5b は印の側）。</summary>
public class WorldPriceByQuantityTests
{
    /// <summary>1 つの財 G だけに値段と量を置く盤。名指した港の州（A1〜A3＝イギリス・B＝フランス）のほかは、値段も量も在庫も 0。</summary>
    private sealed class Bd
    {
        public required MultiNationSim Sim; public required int G; public required double Ref; public required Region[] A; public required Region B;

        /// <summary>州の値段（参照の倍数・国の通貨）と、清算の時点の需要・産出。</summary>
        public void Put(Region r, double priceOverRef, double demand, double produced)
        { var m = r.Markets[G]; m.Price = priceOverRef * Ref; m.LastDemand = demand; m.LastProduced = produced; }

        /// <summary>清算を 1 回回して、世界の値段÷参照の値段を返す。</summary>
        public double Clear() { Sim.Market.Step(Sim.Nations, Sim.Coef); return Sim.Market.Price[G] / Ref; }
    }

    /// <summary>(2438) 清算の終わりの財の値段の歩を止める（置いた値段のまま平均を見る盤）。歩いた後の値段で平均を取る事は G9 が見る。</summary>
    private static void Still(Coefficients c) { c.PriceAdjustSpeed = 0; c.FlowAdjustSpeed = 0; c.PriceFloorFactor = 1e-300; c.PriceCeilFactor = 1e300; }

    private static Bd Board(bool walk = false)
    {
        var (sim, g, _, _) = ClearingScopeTests.Board(2);
        foreach (var n in sim.Nations)
        {
            n.World.ExchangeRate = 1.0;
            if (!walk) Still(n.World.Coef);
            foreach (var r in n.World.Regions)
            { var m = r.Markets[g]; m.Price = 0; m.LastDemand = 0; m.LastProduced = 0; m.Stock = 0; m.TargetStock = 0; }
        }
        Region[] Ports(int i) => [.. sim.Nations[i].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial)];
        var a = Ports(0); var b = Ports(1);
        Assert.True(a.Length >= 3 && b.Length >= 1, "前提：港の州が足りない");
        double rp = Catalog.RefPrices[g];
        Assert.True(rp > 0 && sim.Market.Price[g] == rp, "前提：始めの世界の値段は参照の値段");
        return new Bd { Sim = sim, G = g, Ref = rp, A = a[..3], B = b[0] };
    }

    /// <summary>需要だけの州 10・産出だけの州 30・両方の州 40＋20。値段は 1・2・4。</summary>
    private static Bd ThreeStates()
    {
        var b = Board();
        b.Put(b.A[0], 1, 10, 0); b.Put(b.A[1], 2, 0, 30); b.Put(b.A[2], 4, 40, 20);
        return b;
    }

    [Fact]
    public void G1_世界の値段は州の需要と産出で重くした平均()
        => Assert.Equal(3.1, ThreeStates().Clear(), 12);   // (1×10＋2×30＋4×60)÷100。同じ重みなら 7÷3

    [Fact]
    public void G2_量の無い州の値段が1万倍でも世界の値段は1パーセントも動かない()
    {
        double Run(double tinyPrice, double tinyQty)
        {
            var b = Board();
            b.Put(b.A[0], 1, 1000, 0); b.Put(b.A[1], 2, 0, 3000); b.Put(b.A[2], 4, 4000, 2000);
            b.Put(b.B, tinyPrice, tinyQty, 0);
            return b.Clear();
        }
        double p1 = Run(1, 0.001), p2 = Run(1e4, 0.001);
        Assert.True(Math.Abs(p2 / p1 - 1) < 0.01, $"量 0.001 の州の値段で世界の値段が動いた {p1}→{p2}");
        Assert.Equal(3.100999690, p2, 9);          // 31,010÷10,000.001
        Assert.Equal(911.909091, Run(1e4, 1000), 6);   // 対照：同じ州の量が 1,000 なら 10,031,000÷11,000
    }

    [Theory]
    [InlineData(20.0)]
    [InlineData(0.05)]
    public void G3_全ての州の値段が参照から離れれば世界の値段も同じだけ離れる(double k)
    {
        var b = Board();
        b.Put(b.A[0], k, 10, 0); b.Put(b.A[1], k, 0, 30); b.Put(b.A[2], k, 40, 20); b.Put(b.B, k, 5, 5);
        Assert.Equal(1.0, b.Clear() / k, 12);
    }

    [Fact]
    public void G4_どの州も量が0の財は前の値のまま()
    {
        var b = ThreeStates();
        Assert.Equal(3.1, b.Clear(), 12);
        double before = b.Sim.Market.Price[b.G];
        foreach (var r in b.A) b.Put(r, 7, 0, 0);
        b.Clear();
        Assert.Equal(before, b.Sim.Market.Price[b.G]);
        var c = Board();   // 1 度も量の無い財は参照の値段のまま
        foreach (var r in c.A) c.Put(r, 7, 0, 0);
        Assert.Equal(1.0, c.Clear());
        Assert.All(c.Sim.Market.Price, p => Assert.True(double.IsFinite(p)));
    }

    /// <summary>売り手 2 州（A1・B1）と買い手 2 州（A2・A3）の間で取引が立つ盤。清算の前の世界の値段の中身を汚し、取引に加わらない州 B2（在庫も需要も無い）の値段と産出で清算の中で書く世界の値段を動かしても、
    /// 州の値段・在庫・成約・不足は 1 ビットも変わらない（清算は世界の値段を書く前の値も書いた後の値も読まない）。</summary>
    [Fact]
    public void G5_清算は世界の値段を読まない()
    {
        (List<long> bits, double traded, double price) Run(double dirt, double idlePrice, double idleProduced)
        {
            var b = Board();
            var idle = b.Sim.Nations[1].World.Regions.First(r => r.IsPort && r.Tier != RegionTier.Colonial && !ReferenceEquals(r, b.B));
            b.Put(b.A[0], 0.5, 10, 1e5); b.A[0].Markets[b.G].Stock = 1e6; b.A[0].Markets[b.G].TargetStock = 10;
            b.Put(b.B, 0.7, 10, 1e5); b.B.Markets[b.G].Stock = 1e6; b.B.Markets[b.G].TargetStock = 10;
            foreach (var r in b.A[1..]) { b.Put(r, 8, 500, 0); r.Markets[b.G].TargetStock = 50; }
            b.Put(idle, idlePrice, 0, idleProduced);
            var arr = (double[])typeof(InternationalMarket).GetField("_price", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(b.Sim.Market)!;
            for (int i = 0; i < arr.Length; i++) arr[i] *= dirt;
            double p = b.Clear();
            var o = new List<long>();
            foreach (var n in b.Sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets)
                foreach (double v in new[] { ReferenceEquals(r, idle) ? 0 : m.Price, m.Stock, m.LastImport, m.LastExport, m.LastShortage }) o.Add(BitConverter.DoubleToInt64Bits(v));
            return (o, b.A[1..].Sum(r => r.Markets[b.G].LastImport), p);
        }
        var x = Run(1, 1, 0); var lo = Run(1e-3, 1e-3, 1e9); var hi = Run(1e3, 1e3, 1e9);
        Assert.True(x.traded > 1e-6, $"取引が立っていない {x.traded}");
        Assert.True(lo.price < 0.01 * x.price && hi.price > 100 * x.price, $"前提：世界の値段が動いていない {lo.price} {x.price} {hi.price}");
        Assert.Equal(x.bits, lo.bits);
        Assert.Equal(x.bits, hi.bits);
    }

    /// <summary>全ての州の需要と産出が 0（重みの和が 0）でも、正の値段の州が在る財の清算は回る。需要の無い州は買わないので取引は立たないが、番でない買い手の行に付く印（ClearFailLp＝同じ四半期の後の清算が読む）が、量の在る盤と同じ州に付く。</summary>
    [Fact]
    public void G5b_重みの和が0でも清算は回る()
    {
        List<string> Marked(double qty)
        {
            var b = Board();
            b.Sim.Coef.ClearingIdleSearchQuarters = 4;   // 番でない行を飛ばす（既定の値）
            b.Put(b.A[0], 0.5, 0, qty); b.A[0].Markets[b.G].Stock = 1e6;
            foreach (var n in b.Sim.Nations) foreach (var r in n.World.Regions)
                if (!ReferenceEquals(r, b.A[0])) { b.Put(r, 8, 0, 0); r.Markets[b.G].TargetStock = 50; }
            b.Clear();
            return [.. b.Sim.Nations.SelectMany(n => n.World.Regions).Where(r => r.Markets[b.G].ClearFailLp > 0).Select(r => r.Name)];
        }
        var with = Marked(100);
        Assert.True(with.Count >= 3, $"前提：番でない買い手の行に印が付いていない {with.Count}");
        Assert.Equal(with, Marked(0));
    }

    [Fact]
    public void G6_配った世界の値段は清算の書いた値と同じで参照の10倍を超えられる()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        int g = Catalog.CoalId;
        foreach (var n in sim.Nations)
        {
            n.World.Coef.PriceAdjustSpeed = 0; n.World.Coef.FlowAdjustSpeed = 0;   // 四半期の中で値段が戻らない盤（州の値段の帯だけが残る）
            foreach (var r in n.World.Regions) r.Markets[g].Price = 40.0 * Catalog.RefPrices[g];
        }
        sim.StepQuarter();
        foreach (var n in sim.Nations)
        {
            var d = n.World.WorldGoodsPrices!;
            Assert.Equal(sim.Market.Price.Count, d.Length);
            for (int i = 0; i < d.Length; i++) Assert.Equal(sim.Market.Price[i], d[i]);
            Assert.True(d[g] > 10.5 * Catalog.RefPrices[g], $"配った値が参照の 10 倍で止まった {d[g] / Catalog.RefPrices[g]}");
        }
    }

    [Fact]
    public void G7_国の値段は為替で金建てへ直して足す()
    {
        var b = Board();
        b.Sim.Nations[1].World.ExchangeRate = 0.5;
        b.Put(b.A[0], 2, 10, 0); b.Put(b.B, 2, 0, 30);
        Assert.Equal(1.25, b.Clear(), 12);   // (2×10＋2×0.5×30)÷40
    }

    /// <summary>(2438) 世界の値段は、清算の終わりに歩いた後の州の値段の平均＝州の値段と同じ時点。荷の動く 2 国の盤（フランスの為替 0.5）で、歩く前の値段の平均とは 1% 以上違う。
    /// ⚠突然変異：歩の前に平均を取る → 赤。</summary>
    [Fact]
    public void G9_世界の値段は歩いた後の州の値段の平均()
    {
        var b = Board(walk: true); b.Sim.Nations[1].World.ExchangeRate = 0.5;
        b.Put(b.A[0], 0.5, 1000, 900); b.A[0].Markets[b.G].Stock = 2600; b.Put(b.A[1], 2, 1000, 100); b.Put(b.B, 6, 1000, 200);
        double Avg() { double s = 0, q = 0; foreach (var n in b.Sim.Nations) foreach (var r in n.World.Regions) { var m = r.Markets[b.G]; double w = m.LastDemand + m.LastProduced; s += m.Price * n.World.FxRate * w; q += w; } return s / q / b.Ref; }
        double before = Avg(), got = b.Clear(), after = Avg();
        Assert.True(Math.Abs(after / before - 1) > 0.01, $"盤の前提：歩く前と後の平均が分かれない（{before}・{after}）");
        Assert.Equal(1.0, got / after, 12);
    }

    [Fact]
    public void G8_世界の値段の切りの定数は無い()
        => Assert.DoesNotContain(typeof(InternationalMarket).GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance), f => f.Name.StartsWith("PriceBand", StringComparison.Ordinal));
}
