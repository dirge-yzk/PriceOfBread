using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1592) c181im 計器 imcap_s の番人。(1902) c265pr で計器の旧と新を〈州の値段の往復の直し〉の前と後へ写し替えた（旧の (1592) の上限 D と D＋X の対は焼き込み済み）：
/// 供給の旧＝max(P＋I, min(P＋S＋X, D＋X))・新＝max(P, min(P＋S＋X, D＋X))・目標の旧＝Buffer×D・新＝Buffer×D×(値÷参照×物価)^弾力 を数える。
/// 盤面は試験の中で手で置き（英の 1 州・財 3 つと役務 1 つ・他の財は死んだ財）、期待の値は盤面の数から手で書く（計器の式を呼ばない）。
/// 計器を切る（表を選ばない・計器が Off）と積算が無い。月の初めでない回は数えない。
/// 突然変異（measurements/m1902_20261215_mut/）：M6 計器の旧と新を入れ替える→赤。</summary>
[Collection("Instruments")]
public class InstrumentsImcapTests
{
    private static (Simulation sim, Good[] g, Good svc) Board()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region;
        var gs = r.Goods.Where(x => x.Tier != GoodTier.Service && x.RefPrice > 0).Take(3).ToArray();
        var svc = r.Goods.First(x => x.Tier == GoodTier.Service && !Catalog.IsLaborGood(x.Id) && x.RefPrice > 0);
        foreach (var x in r.Goods) { var m0 = r.Markets[x.Id]; m0.LastDemand = 0; m0.LastProduced = 0; }
        void Put(Good g, double p, double i, double s, double d, double x, double mult)
        {
            var m = r.Markets[g.Id];
            m.LastProduced = p; m.LastImport = i; m.Stock = s; m.LastDemand = d; m.LastExport = x; m.Price = mult == 1.0 ? g.RefPrice * r.PriceLevel : mult * g.RefPrice * r.PriceLevel;
        }
        Put(gs[0], 0, 50, 50, 20, 0, 1);       // 備蓄の項 50：旧 max(50, 20)＝50・新 max(0, 20)＝20（旧≠新）・値＝参照＝目標は旧＝新＝Buffer×20
        Put(gs[1], 50, 0, 20, 100, 30, 4);     // 備蓄の項 100：旧＝新＝100（輸入なし）・値＝参照の 4 倍＝目標の旧 Buffer×100・新 Buffer×100×4^弾力（旧≠新）
        Put(gs[2], 120, 10, 0, 100, 0, 1);     // 流れの側：旧 max(130, 100)＝130・新 max(120, 100)＝120（旧≠新）・目標は旧＝新
        Put(svc, 50, 10, 100, 80, 40, 1);      // 役務は数えない
        return (sim, gs, svc);
    }

    [Fact]
    public void 旧と新の供給を手で置いた盤面で数え_切ると積まない()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_imcap_" + System.Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.SelectTables("imcap_s"); Instruments.Configure(dir, "*");
            var (sim, g, _) = Board();
            var r = sim.World.Region;
            double[] px = g.Select(x => r.Markets[x.Id].Price).ToArray();
            var c = sim.World.Coef;
            MarketFlow.StepDay(r, c, 30, null, true);
            var a = Instruments.ImcapPeek(r);
            Assert.NotNull(a);
            Assert.Equal(3L, a!.Rows);
            Assert.Equal(2L, a.RowsI);
            Assert.Equal(2L, a.RowsDiff);
            Assert.Equal(1L, a.RowsTgtDiff);
            Assert.Equal(50.0 + 100 + 130, a.SumOld);
            Assert.Equal(20.0 + 100 + 120, a.SumNew);
            Assert.Equal(220.0, a.SumD);
            Assert.Equal(60.0, a.SumI);
            Assert.Equal(50 * px[0] + 100 * px[1] + 130 * px[2], a.ValOld, 9);
            Assert.Equal(20 * px[0] + 100 * px[1] + 120 * px[2], a.ValNew, 9);
            Assert.Equal(c.TargetStockBuffer * (20 + 100 + 100), a.TgtOld, 9);
            Assert.Equal(c.TargetStockBuffer * (20 + 100 * System.Math.Pow(4, c.PriceElasticity) + 100), a.TgtNew, 9);
            MarketFlow.StepDay(r, sim.World.Coef, 30, null, false);
            Assert.Equal(3L, a.Rows);   // 月の初めでない回は数えない
            Instruments.Configure(null, null); Instruments.SelectTables(null);

            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            var (sim2, _, _) = Board();
            MarketFlow.StepDay(sim2.World.Region, sim2.World.Coef, 30, null, true);
            Assert.Null(Instruments.ImcapPeek(sim2.World.Region));   // 表を選ばない
            Instruments.Configure(null, null); Instruments.SelectTables(null);

            var (sim3, _, _) = Board();
            MarketFlow.StepDay(sim3.World.Region, sim3.World.Coef, 30, null, true);
            Assert.Null(Instruments.ImcapPeek(sim3.World.Region));   // 計器が Off
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
