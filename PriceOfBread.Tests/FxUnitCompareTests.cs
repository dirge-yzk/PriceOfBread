using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>金建ての貿易額と自国の通貨の GDP を比べる 4 か所が、同じ通貨（金建て）で比べる事の番人。
/// 盤面＝1 国の通貨の刻みだけを替える：為替を k 倍・物価の水準を 1/k 倍（金で量った経済は同じ）。貿易額は金建ての値を試験が置く。</summary>
[Collection("Instruments")]
public class FxUnitCompareTests
{
    private static MultiNationSim Board(params string[] names)
        => new(names.Select(WorldData.ByName).ToArray(), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    /// <summary>通貨の刻みを替える：1 単位の金での値打ちが k 倍・値段の数字が 1/k 倍。</summary>
    private static void Redenominate(World w, double k)
    {
        Assert.True(w.MonetaryEnabled, "前提：名目の GDP が物価の水準を読む国");
        double gold = w.NominalGdpPerMonth.Value * w.FxRate;
        w.ExchangeRate = w.FxRate * k; w.PriceLevel /= k;
        Rel(gold, w.NominalGdpPerMonth.Value * w.FxRate, 1e-12, "前提：金建ての GDP は同じ");
    }

    private static void Rel(double want, double got, double tol, string what)
        => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1e-300, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

    [Theory]
    [InlineData(2.0)]
    [InlineData(0.5)]
    public void 海の敵意の交易の接触は通貨の刻みに依らない(double k)
    {
        double[] Need(double scale)
        {
            var sim = Board("イギリス", "フランス", "スペイン");
            sim.Run(2);
            foreach (var n in sim.Nations) n.World.TradeValueSmoothed = 0.05 * n.World.NominalGdpPerMonth.Value * n.World.FxRate;   // 金建て
            sim.Nations[1].World.TradeValueSmoothed *= 3;   // 接触に差を付ける
            foreach (var p in sim.Diplomacy.Powers) { p._fleetDriven = true; p.FleetGauge = 1.0; p.CrewFill = 1.0; Array.Fill(p.BasinPresence, 0.5); }   // 海の敵意が立つ盤（全ての海で居合わせる）
            if (scale != 1.0) Redenominate(sim.Nations[1].World, scale);
            ArmyShape.Compute(sim.Diplomacy, sim.Coef);
            return sim.Diplomacy.Powers.Where(p => p.Nation is not null).Select(p => p.NeedSea).ToArray();
        }
        var a = Need(1.0); var b = Need(k);
        Assert.True(a.Sum() > 0, "前提：海の要りが立つ");
        for (int i = 0; i < a.Length; i++) Rel(a[i], b[i], 1e-9, $"国 {i} の海の要り");
    }

    [Theory]
    [InlineData(2.0)]
    [InlineData(0.5)]
    public void 関税への輸出業の反対は金建ての貿易を金建てのGDPで割る(double k)
    {
        var w = Board("イギリス", "フランス").Nations[0].World;
        var c = w.Coef;
        Assert.True(c.TariffExportOppositionWeight > 0, "前提：輸出業の反対が効く");
        double Pref(double fx, double trade)
        {
            w.ExchangeRate = fx;
            w.ImportsByGood = null; w.LastExportValue = trade;
            return PolicyPreferences.Pref(PolicyAxis.Tariff, 1, PolicyPreferences.Build(w), w);
        }
        double g = w.NominalGdpPerMonth.Value;
        Assert.True(g > 0, "前提：名目の GDP が正");
        double none = Pref(k, 0);
        // 金建ての GDP（自国の通貨の額×為替）の 2 割に当たる輸出＝反対は 重み×0.2
        Rel(c.TariffExportOppositionWeight * 0.2, none - Pref(k, 0.2 * g * k), 1e-9, "反対の強さ");
    }

    [Fact]
    public void 本位の引力の開放度は金建ての貿易を金建てのGDPで割る()
    {
        var sim = Board("イギリス", "フランス", "日本", "アメリカ");
        sim.Run(3);
        sim.Nations[1].World.ExchangeRate = 4.0; sim.Nations[3].World.ExchangeRate = 0.25;
        sim.Run(1);
        int n = sim.Nations.Count, seen = 0;
        var open = new double[n];
        for (int i = 0; i < n; i++)
        {
            var w = sim.Nations[i].World;
            double t = 0;
            for (int g = 0; g < w.ExportsByGood!.Length; g++) t += Math.Max(0, w.ExportsByGood[g]) + Math.Max(0, w.ImportsByGood![g]);
            open[i] = t / (w.NominalGdpPerMonth.Value * w.ExchangeRate);
        }
        Assert.True(sim.Nations.Any(x => Math.Abs(x.World.ExchangeRate - 1) > 0.2), "前提：為替が 1 から離れた国が居る");
        double mean = open.Average();
        for (int i = 0; i < n; i++)
        {
            var w = sim.Nations[i].World;
            double want = w.TradePartnerStandardBalance * Math.Min(1.0, open[i] / mean);
            if (want != 0) seen++;
            Assert.True(Math.Abs(want - w.TradeGoldPull) <= 1e-9, $"{w.SelfPower?.Name}：期待 {want:R}・実際 {w.TradeGoldPull:R}");
        }
        Assert.True(seen >= 2, "前提：引力の立つ国が 2 つ以上");
    }

    [Theory]
    [InlineData(8.0, true)]
    [InlineData(0.125, true)]
    [InlineData(8.0, false)]
    [InlineData(0.125, false)]
    public void 残骸国と親の比べは通貨の刻みに依らない(double k, bool low)
    {
        int Quarters(double scale, bool parentSide)
        {
            var sim = Board("イギリス", "フランス");
            var rw = sim.Nations[0].World; var pw = sim.Nations[1].World;
            rw.RumpParentName = pw.SelfPower!.BaseName.Length > 0 ? pw.SelfPower.BaseName : pw.SelfPower.Name;
            double ratio = rw.NominalGdpPerMonth.Value * rw.FxRate / (pw.NominalGdpPerMonth.Value * pw.FxRate);
            sim.Coef.RumpGdpFractionOfParent = ratio * (low ? 2.0 : 0.5);   // 境を比の両側へ置く
            if (scale != 1.0) Redenominate(parentSide ? pw : rw, scale);
            sim.ReabsorbNations();
            return rw.RumpLowQuarters;
        }
        int want = low ? 1 : 0;
        Assert.Equal(want, Quarters(1.0, false));
        Assert.Equal(want, Quarters(k, false));
        Assert.Equal(want, Quarters(k, true));
    }

    [Fact]
    public void 計器の貿易の比は金建ての貿易を為替で割る()
    {
        var w = Board("イギリス", "フランス").Nations[0].World;
        w.ExportsByGood = new double[Catalog.Goods.Length]; w.ImportsByGood = new double[Catalog.Goods.Length];
        w.ExportsByGood[0] = 0.3 * w.NominalGdpPerMonth.Value;
        w.ExchangeRate = 1.0; double one = Instruments.TradeToGdp(w);
        Rel(0.3, one, 1e-9, "為替 1 の比");
        w.ExchangeRate = 0.5; Rel(0.6, Instruments.TradeToGdp(w), 1e-9, "為替 0.5 の比");
    }
}
