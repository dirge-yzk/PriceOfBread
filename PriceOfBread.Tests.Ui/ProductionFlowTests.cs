using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>生産のページの財詳細の欄の部品（SimCore/Display/ProductionFlow の工場の定員の棒・一番足りない投入・出力先の表・レシピの画面の名と、ProductionDiag のレシピごとの費用）の番人。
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

    [Theory]
    [InlineData("鉄")]
    [InlineData("石炭")]
    public void 全国の予定は州の手の置き直しで減り_外すと未配置へ戻り_月の決算で一番よい州へ置かれる(string good)
    {
        var (sim, w, _) = Board(4);
        int g = Id(good);
        int Unplaced() { var c = w.FactoryCounter(g); return c.Planned - c.State - c.Private - c.Pending; }
        int Planned() => w.FactoryCounter(g).Planned;
        var ok = Enumerable.Range(0, w.Regions.Count).Where(ri => World.FindFactory(w.Regions[ri], g) is { } p && !p.Bankrupt && p.ConstructionLeft <= 0
            && Discovery.Gate(w.Regions[ri], p) > 0 && p.StateTarget <= w.StateUnitsOf(p)).ToList();
        Assert.True(ok.Count >= 2, $"{good} の州が足りない");
        int p0 = Planned();
        Assert.Equal(0, Unplaced());
        w.SetFactoryTarget(g, p0 + 1);                       // 札の ▲（GameViewModel.StepFactoryTargetAll と同じ）
        Assert.Equal(1, Unplaced());
        int b = ok[^1];
        var pb = World.FindFactory(w.Regions[b], g)!;
        int tb = pb.StateTarget;
        w.SetStateTarget(b, g, tb + 1);                      // 州の ＋＝未配置の 1 棟をこの州へ（GameViewModel.StepStateTargetAt と同じ）
        Assert.Equal(0, Unplaced());
        Assert.Equal(p0 + 1, Planned());                     // 合計の予定は増えない（2 棟にならない）
        if (pb.ConstructionLeft <= 0 && w.StateUnitsOf(pb) == tb)   // まだ着工していなければ、外すと未配置へ戻る
        {
            w.SetStateTarget(b, g, tb);
            Assert.Equal(1, Unplaced());
            Assert.Equal(p0 + 1, Planned());
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();   // 月の決算で本体が一番よい州へ置く
            Assert.Equal(0, Unplaced());
            Assert.Equal(p0 + 1, Planned());
        }
    }

    [Fact]
    public void 出力先の表は列の鍵と名前が規則に合い_数の列は単位を持ち_行の鍵は表の中で重ならない()
    {
        var (sim, w, all) = Board(4);
        foreach (int g in Enumerable.Range(0, Catalog.Goods.Length))
        {
            var uses = ProductionFlow.Uses(w, g, all);
            ITable t = ProductionFlow.UseTable with { Rows = (_, _) => uses };
            Assert.True(DisplayNames.IsValid(t.Name), $"表の名前が規則に合わない: {t.Key}");
            Assert.Equal(t.ColumnInfos.Count, t.ColumnInfos.Select(c => c.Key).Distinct().Count());
            foreach (var c in t.ColumnInfos)
            {
                Assert.True(DisplayNames.IsValid(c.Name), $"{t.Key} の列の名前が規則に合わない: {c.Name}");
                if (c.Kind == ColumnKind.Number) Assert.NotNull(c.Unit);
            }
            var data = t.Read(sim, w);
            Assert.Equal(data.Rows.Count, data.Rows.Select(r => r.Key).Distinct().Count());
        }
    }

    [Fact]
    public void 出力先は選んだ財を材料に持つ財で_使用量は作り手の産出と投入の係数の積の和に一致する()
    {
        var (_, w, all) = Board(4);
        int coal = Id("石炭");
        var uses = ProductionFlow.Uses(w, coal, all).Where(u => !u.IsPop).ToList();
        Assert.Contains(uses, u => u.Good == Id("鋼"));
        foreach (var u in uses)
        {
            Assert.True(w.Regions.Any(rg => rg.Producers.Any(p => p.GoodId == u.Good && p.Inputs.Any(i => i.GoodId == coal))), $"{u.Name} は石炭を使わない");
            Assert.True(u.Use >= w.Coef.TargetStockFloor, $"{u.Name} の使用量 {u.Use} は量として意味を持たない＝出さない（作者の指示 2026-12-15）");
            double expect = 0;
            foreach (var rg in w.Regions)
                foreach (var p in rg.Producers)
                    if (p.GoodId == u.Good && !p.Bankrupt)
                        foreach (var inp in p.Inputs) if (inp.GoodId == coal) expect += p.Output * inp.QtyPerOutput;
            Assert.Equal(expect, u.Use, 9);
        }
        var bread = ProductionFlow.Uses(w, Id("パン"), all);
        Assert.True(bread.Count > 0 && bread[0].IsPop, "国民が買う財は出力先の先頭に国民の行を持つ");
    }

    [Fact]
    public void レシピの画面の名は全ての作り手で規則に合い_同じ財の中で重ならず_名の表の財は目録に在る()
    {
        foreach (string g in RecipeNames.NamedGoods) Assert.True(Id(g) >= 0, $"名の表の財 {g} が目録に無い");
        var cfgs = WorldData.Nations();
        var sim = new MultiNationSim(cfgs, seed: 1789);
        var named = RecipeNames.NamedGoods.ToHashSet();
        var fallback = new SortedSet<string>();   // 本体の名が空で、名の表にも無い財（「財名＋工場」に落ちる）
        var byGood = new Dictionary<int, Dictionary<string, string>>();   // 財 → 画面の名 → 本体の鍵（名＋投入）
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Producers)
                {
                    if (Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
                    string name = RecipeNames.Of(p.GoodId, p.RecipeName);
                    if (p.RecipeName.Length == 0 && !named.Contains(Catalog.Goods[p.GoodId].Name)) fallback.Add(Catalog.Goods[p.GoodId].Name);
                    Assert.True(DisplayNames.IsValid(name), $"{Catalog.Goods[p.GoodId].Name} のレシピの名 {name} が規則に合わない");
                    string key = p.RecipeName + "." + string.Join(".", p.Inputs.Select(i => i.GoodId));
                    var m = byGood.TryGetValue(p.GoodId, out var d) ? d : byGood[p.GoodId] = new();
                    if (m.TryGetValue(name, out var k0)) Assert.True(k0 == key, $"{Catalog.Goods[p.GoodId].Name} の別のレシピが同じ名 {name}（{k0} と {key}）");
                    else m[name] = key;
                }
        Assert.True(fallback.Count == 0, $"本体の名が空のレシピが名の表に無い（「財名＋工場」に落ちる）: {string.Join("・", fallback)}");
    }

    [Fact]
    public void 州の生産コストを能力で均すと_レシピごとの費用に一致する()
    {
        var (_, w, _) = Board(4);
        foreach (string name in new[] { "鋼", "石炭", "麦" })
        {
            int g = Id(name);
            var rc = ProductionDiag.ExplainRecipeCosts(w, g);
            double cap = 0, cm = 0;
            foreach (var rg in w.Regions)
                foreach (var p in rg.Producers)
                    if (p.GoodId == g && !p.Bankrupt) { cap += p.Capacity; cm += p.Capacity * ProductionDiag.RecipeCostAt(w, rg, p); }
            if (!(cap > 1e-9)) continue;
            Assert.Equal(rc.Sum(r => r.Capacity * r.Mc) / rc.Sum(r => r.Capacity), cm / cap, 9);
            Assert.True(cm / cap > 0, $"{name} の生産コストが 0（素材でも労働の費用が入る＝作者 2026-12-17）");
        }
    }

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
