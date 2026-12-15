using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>生産のページの選択財の欄の部品（SimCore/Display/ProductionFlow の工場の定員の棒・一番足りない投入と、ProductionDiag のレシピごとの費用）の番人。
/// 機構と不変条件だけを見る（見た目は --uishot が見る）。</summary>
public class ProductionFlowTests
{
    private static (MultiNationSim Sim, World W, IReadOnlyList<GoodLine> All) Board(int quarters)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        for (int q = 0; q < quarters; q++) sim.StepQuarter();
        var w = sim.Nations[0].World;
        var all = ProductionTables.AllLines(sim, w, ProductionStats.Collect(w), ProductionDiag.UnavailableGoods(sim, w.Coef));
        return (sim, w, all);
    }

    private static int Id(string name) => Array.FindIndex(Catalog.Goods, g => g.Name == name);

    [Fact]
    public void 一番足りない投入は労働を含む投入の1つで_その配給率は他のどの投入の配給率も上回らない()
    {
        var (_, w, _) = Board(4);
        foreach (string name in new[] { "鋼", "パン", "衣料" })
        {
            int g = Id(name);
            var (bn, fill) = ProductionFlow.Bottleneck(w, g);
            var inputs = w.Regions.SelectMany(rg => rg.Producers.Where(p => p.GoodId == g && !p.Bankrupt).SelectMany(p => p.Inputs.Select(i => i.GoodId))).Distinct().ToList();
            if (inputs.Count == 0) { Assert.Equal(-1, bn); continue; }
            Assert.Contains(bn, inputs);
            foreach (int m in inputs)
            {
                double wsum = 0, wf = 0;
                foreach (var rg in w.Regions)
                    foreach (var p in rg.Producers)
                        if (p.GoodId == g && !p.Bankrupt)
                            foreach (var inp in p.Inputs)
                                if (inp.GoodId == m && p.Capacity * inp.QtyPerOutput > 0) { double wt = p.Capacity * inp.QtyPerOutput; wsum += wt; wf += wt * rg.Markets[m].LastRation.Value; }
                if (wsum > 0) Assert.True(fill <= wf / wsum + 1e-12, $"{name}: {Catalog.Goods[m].Name} の配給率 {wf / wsum} が一番足りない投入 {Catalog.Goods[bn].Name} {fill} より低い");
            }
        }
    }

    [Fact]
    public void 工場の席は財ごとの和が全体に一致し_労働者は席を超えず_棒の部分の和は席に一致する()
    {
        var (_, w, _) = Board(4);
        var all = ProductionFlow.Seats(w, -1);
        Assert.True(all.Valid, "助走の後の盤面に工場の席が無い");
        double seats = 0, workers = 0;
        foreach (int g in Enumerable.Range(0, Catalog.Goods.Length))
        {
            var l = ProductionFlow.Seats(w, g);
            Assert.True(l.Workers <= l.Seats + 1e-9, $"{Catalog.Goods[g].Name} の労働者が席を超える");
            Assert.Equal(0, l.Machines);   // 機械は本体の 2 段目まで無い＝棒の青は 0
            seats += l.Seats; workers += l.Workers;
            if (!l.Valid) continue;
            var bar = ProductionFlow.SeatBar(l);
            Assert.Equal(l.Seats, bar.Parts.Sum(p => p.Value), 6);
        }
        Assert.Equal(all.Seats, seats, 6);
        Assert.Equal(all.Workers, workers, 6);
        Assert.False(ProductionFlow.Seats(w, Id("麦")).Valid);   // 土地の財（RGO）に席は無い
    }

    [Fact]
    public void 選択財の棒は_工場の財は工場の席そのもので_採取の財は能力いっぱいの人数を定員に持つ()
    {
        var (_, w, _) = Board(4);
        int steel = Id("鋼");
        Assert.Equal(ProductionFlow.Seats(w, steel), ProductionFlow.SeatsOfSelected(w, steel));
        foreach (string name in new[] { "麦", "石炭" })
        {
            var l = ProductionFlow.SeatsOfSelected(w, Id(name));
            Assert.True(l.Valid, $"{name} の棒が無い（作者の指示 2026-12-15「農場や鉱石にも出す」）");
            Assert.True(l.Workers >= 0 && l.Machines == 0);
        }
    }

    [Fact]
    public void レシピごとの費用と価格を能力で均すと_稼働率の採算が読む全国の費用と価格に一致する()
    {
        var (_, w, _) = Board(4);
        foreach (string name in new[] { "鋼", "衣料", "パン", "石炭" })
        {
            int g = Id(name);
            var rc = ProductionDiag.ExplainRecipeCosts(w, g);
            var u = ProductionDiag.ExplainUtilization(w, g);
            double cap = rc.Sum(r => r.Capacity);
            if (!(cap > 1e-9) || rc.Any(r => !(r.Capacity > 1e-9))) continue;
            Assert.Equal(u.Cost, rc.Sum(r => r.Capacity * r.Mc) / cap, 9);
            Assert.Equal(u.Price, rc.Sum(r => r.Capacity * r.Price) / cap, 9);
            Assert.Equal(rc.Length, rc.Select(r => r.Key).Distinct().Count());
        }
    }

    [Fact]
    public void 階級の表のホバーは闘争度の向かう先と不満度の元を持つ()
    {
        var (_, w, _) = Board(4);
        foreach (var l in PopTables.ClassLines(w))
        {
            Assert.False(string.IsNullOrEmpty(l.MilitancyTip));
            Assert.StartsWith("闘争度 ", l.MilitancyTip);
            Assert.Contains("向かう先", l.MilitancyTip);
            Assert.False(string.IsNullOrEmpty(l.DiscontentTip));
            Assert.Contains("慣れた暮らし", l.DiscontentTip);
            Assert.InRange(l.Discontent, 0, 1);
        }
    }
}
