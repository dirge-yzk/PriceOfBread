using PriceOfBread.App.Controls;
using PriceOfBread.App.Views.Pages;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>★(501) 段3：生産・財の価格・貿易ページの表（SimCore/Display）の番人。機構と不変条件だけを見る（画面の見た目は --uishot が見る）。
/// 目録は盤面を読むだけ＝ここで固定するのは、行の鍵・群・集計の一致・旗で出し分ける欄・ページの欄の並べの宣言。</summary>
public class ProductionMarketTablesTests
{
    private static readonly Lazy<MultiNationSim> Shared = new(() =>
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        for (int i = 0; i < 8; i++) sim.StepQuarter();   // 市場・清算・させる
        return sim;
    });

    private static MultiNationSim Sim => Shared.Value;
    private static World W => Sim.Nations[0].World;

    [Fact]
    public void 新しい表は行の鍵が重ならず_列の名前は規則に合い_数の列は単位を持つ()
    {
        foreach (var t in new ITable[] { MarketTables.Prices, ProductionTables.Goods, ProductionTables.Labor })
        {
            var d = t.Read(Sim, W);
            Assert.Equal(d.Rows.Count, d.Rows.Select(r => r.Key).Distinct().Count());
            Assert.All(d.Columns, c => Assert.True(DisplayNames.IsValid(c.Name), $"{t.Key} の列の名前が規則に合わない: {c.Name}"));
            Assert.All(d.Columns, c => Assert.Equal(c.Kind == ColumnKind.Number, c.Unit is not null));
            Assert.All(d.Rows, r => Assert.Equal(d.Columns.Count, r.Cells.Count));
            Assert.Same(t, TableCatalog.ByKey(t.Key));   // 表の一覧に載っている
        }
    }

    [Fact]
    public void 財の表は休止でない財だけ_工場生産の群が先_採取の群が後_群の中は財の番号順()
    {
        var st = ProductionStats.Collect(W);
        var all = ProductionTables.AllLines(Sim, W, st, ProductionDiag.UnavailableGoods(Sim, W.Coef));
        Assert.Equal(Catalog.Goods.Count(g => g.Tier != GoodTier.Service), all.Count);   // 盤の財＝役務でない財の全部
        var d = ProductionTables.Goods.Read(Sim, W);
        var shown = all.Where(l => !l.Inactive).Select(l => l.Good.ToString()).ToHashSet();
        Assert.Equal(shown.Count, d.Rows.Count);
        Assert.All(d.Rows, r => Assert.Contains(r.Key, shown));
        var groups = d.Rows.Select(r => r.Group).ToList();
        Assert.Equal(groups.Where(g => g == "工場生産").Concat(groups.Where(g => g == "採取")).ToList(), groups);
        foreach (var g in groups.Distinct()) { var ids = d.Rows.Where(r => r.Group == g).Select(r => int.Parse(r.Key)).ToList(); Assert.Equal(ids.OrderBy(x => x).ToList(), ids); }
        Assert.NotEmpty(d.Rows);
    }

    [Fact]
    public void 財の集計は市場の値の全州和と一致し_工場生産と採取の和が生産量()
    {
        var st = ProductionStats.Collect(W);
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (Catalog.Goods[g].Tier == GoodTier.Service) continue;
            double prod = 0, exp = 0, imp = 0;
            foreach (var r in W.Regions) if (g < r.Markets.Length) { prod += r.Markets[g].LastProduced; exp += r.Markets[g].LastExport; imp += r.Markets[g].LastImport; }
            Assert.Equal(prod, st.Prod[g], 9); Assert.Equal(exp, st.Exp[g], 9); Assert.Equal(imp, st.Imp[g], 9);
            Assert.True(st.ProdRgo[g] >= 0 && st.ProdFac[g] >= 0);
        }
        // 技術不足の財は、休止でない財の表には出ない
        var all = ProductionTables.AllLines(Sim, W, st, ProductionDiag.UnavailableGoods(Sim, W.Coef));
        Assert.All(all.Where(l => l.Blocked), l => Assert.True(l.Inactive));
    }

    [Fact]
    public void 労働の表は3つの労働財を持ち_床は最低賃金法が無ければ空_法があれば立つ()
    {
        var w = W;
        var saved = w.MinimumWage;
        try
        {
            w.MinimumWage = MinimumWageLaw.None;
            var rows = ProductionTables.LaborLines(Sim, w);
            Assert.Equal(new[] { Catalog.LaborId, Catalog.FarmLaborId, Catalog.AdvLaborId }, rows.Select(r => r.Good).ToArray());
            Assert.All(rows, r => { Assert.True(r.Wage > 0); Assert.True(double.IsNaN(r.Floor)); Assert.True(double.IsNaN(r.BoundShare)); });
            w.MinimumWage = MinimumWageLaw.Living;
            var on = ProductionTables.LaborLines(Sim, w);
            Assert.True(double.IsNaN(on[2].Floor));   // 技師の労働には法の床が効かない
            Assert.Contains(on, r => r.Good != Catalog.AdvLaborId && r.Floor > 0);
            Assert.All(on.Where(r => !double.IsNaN(r.BoundShare)), r => Assert.InRange(r.BoundShare, 0, 1.0000001));
        }
        finally { w.MinimumWage = saved; }
    }

    [Fact]
    public void 労働の表の供給は上限と同じ集合で数える_人力の上限を超えない()
    {
        foreach (var r in ProductionTables.LaborLines(Sim, W).Where(r => r.Good != Catalog.AdvLaborId))
            Assert.True(r.Supply <= r.Capacity * 1.000001 + 1e-9, $"{Catalog.Goods[r.Good].Name}：供給 {r.Supply} が上限 {r.Capacity} を超えた");
    }

    [Fact]
    public void 財の値段の表は役務を持たず_需要か供給の立つ財だけ_層の順に並び_世界価格比は国内と世界の比()
    {
        var d = MarketTables.Prices.Read(Sim, W);
        Assert.NotEmpty(d.Rows);
        Assert.All(d.Rows, r => Assert.NotEqual(GoodTier.Service, Catalog.Goods[int.Parse(r.Key)].Tier));
        var order = new[] { "素材", "加工素材", "主食", "日用品", "奢侈品", "生産財" };   // 層は凡例の順（素材のうち材料を持つ財は「加工素材」の群・W15）
        var groupIdx = d.Rows.Select(r => Array.IndexOf(order, r.Group)).ToList();
        Assert.DoesNotContain(-1, groupIdx);
        Assert.Equal(groupIdx.OrderBy(x => x).ToList(), groupIdx);   // 層は凡例の順
        foreach (var r in d.Rows)
        {
            // 世界価格比＝国内価格 ÷ 世界価格（世界価格を 100%・2026-11-11）。高騰は赤・下落は青
            int g = int.Parse(r.Key);
            var ratioCell = (NumberCell)r.Cells[2]!;
            double dom = ((NumberCell)r.Cells[1]!).Value, world = Sim.Market.Price[g], ratio = ratioCell.Value;
            if (!double.IsNaN(ratio)) Assert.Equal(dom / world, ratio, 9);
            Assert.Equal(ShareInk.Ratio(ratio - 1.0), ratioCell.Ink);   // 色は割合の色の 1 つの定義（高騰は赤・下落は青・近いのは墨）
            if (ratio - 1.0 > ShareInk.RatioBand) Assert.StartsWith("#", ratioCell.Ink);   // 境は色の定義の幅（12-16 に 10% へ・旧の 0.5% は古い）
            double dem = ((NumberCell)r.Cells[3]!).Value, sup = ((NumberCell)r.Cells[4]!).Value;
            Assert.True(dem > 0 || sup > 0);
        }
    }

    [Fact]
    public void ページの欄の並べの表は宣言と置き場が食い違わず_どの幅でも全ての欄が置かれる()
    {
        // 生産ページ：狭い（1 つの PageGrid）／広い（盤の列と他の欄の列の 2 つ）× 設備の欄の有無。欄は全て 1 度ずつどこかの表に載る
        foreach (bool wide in new[] { false, true })
            foreach (bool full in wide ? new[] { false, true } : new[] { false })   // 全面（Q）は広いときだけ・盤の列は供給の網だけ
            {
                var plans = ProductionPage.BuildPlans(wide, full);
                if (full) Assert.Equal(["supply"], plans[0].Sections.Select(s => s.Key).ToArray());
                Assert.Equal(wide ? 2 : 1, plans.Length);
                var keys = plans.SelectMany(p => p.Sections).Select(s => s.Key).OrderBy(k => k).ToList();
                var expected = new List<string> { "supply", "goods", "detail", "regions" };
                Assert.Equal(expected.OrderBy(k => k).ToList(), keys);
                foreach (var t in plans)
                    foreach (int cols in Enumerable.Range(1, 3))   // 列の数（財の番号ではない）
                    {
                        var arranged = PagePlan.Arrange(t, cols);   // 表に無い鍵・重複は例外
                        Assert.Equal(t.Sections.Select(s => s.Key).OrderBy(k => k).ToList(), arranged.SelectMany(c => c).Select(s => s.Key).OrderBy(k => k).ToList());
                    }
            }
        // 財の価格・貿易ページ
        foreach (var plan2 in new[] { MarketPage.Plan, TradePage.Plan })
            foreach (int cols in Enumerable.Range(1, 3))
            {
                var arranged = PagePlan.Arrange(plan2, cols);
                Assert.Equal(plan2.Sections.Select(s => s.Key).OrderBy(k => k).ToList(), arranged.SelectMany(c => c).Select(s => s.Key).OrderBy(k => k).ToList());
            }
        // 欄は常に開いている：低い高さでも全ての欄が割り当てを持つ（生産＝供給の網・市場＝財の値段ほか）
        foreach (var t in new[] { ProductionPage.BuildPlans(false)[0], ProductionPage.BuildPlans(true)[0], MarketPage.Plan, TradePage.Plan })
        {
            var plan = PagePlan.Plan(t, 700, 400);
            Assert.Equal(t.Sections.Select(s => s.Key).OrderBy(k => k).ToList(), plan.SelectMany(c => c).Select(p => p.Key).OrderBy(k => k).ToList());
        }
    }

    [Fact]
    public void 割合の色は3段_世界価格比は高騰が赤_下落が青_近いのは墨()
    {
        Assert.Null(ShareInk.Ratio(0.0));
        Assert.Null(ShareInk.Ratio(double.NaN));
        Assert.Null(ShareInk.Ratio(0.07));                        // 107% は墨（10% 以内）
        Assert.Equal(ShareInk.Danger, ShareInk.Ratio(0.2));       // 120% は赤
        Assert.Equal(ShareInk.Below, ShareInk.Ratio(-0.2));       // 80% は青
        Assert.Null(ShareInk.Util(0.9));                          // 稼働率 90% は墨
        Assert.Equal(ShareInk.Caution, ShareInk.Util(0.6));       // 60% は琥珀
        Assert.Equal(ShareInk.Danger, ShareInk.Util(0.3));        // 30% は赤
        Assert.Null(ShareInk.HighIsBad(double.NaN, 0.25, 0.5));   // NaN は墨
    }

    [Fact]
    public void 労働の表の差は機械がまかなった分を引く_人数への換算は人力の産出のまま()
    {
        // 州ごとに 人力の産出 hs・機械などの産出 40・需要 hs+50 を置く（手の数）：差は 10（需要−作った量の全部）・旧の引き方（人力だけ）なら 50
        var sim = new MultiNationSim([NationConfig.Britain()], seed: 1789);
        for (int i = 0; i < 2; i++) sim.StepQuarter();
        var w = sim.Nations[0].World;
        int id = Catalog.LaborId;
        double wantGap = 0, wantPeople = 0;
        var active = new List<(Market M, double Hs)>();
        foreach (var r in w.Regions)
        {
            var m = r.Markets[id];
            MinimumWageFloor.LaborSupply(r, id, out int lp);
            double hs = 0;
            foreach (var sp in r.Producers)
                if (sp.GoodId == id && EconomyStep.IsHumanLaborSupply(sp) && !sp.Bankrupt && sp.LaborPopIndex == lp) hs += sp.Output;
            double size = 0;
            foreach (var p in r.Pops) if (p.ClassId == ProductionFlow.LaborClass(id)) size += p.Size;
            if (hs > w.Coef.TargetStockFloor) { m.LastProduced = hs + 40; m.LastDemand = hs + 50; wantGap += 10; wantPeople += 10 * size / hs; active.Add((m, hs)); }
            else { m.LastProduced = 0; m.LastDemand = 0; }
        }
        Assert.True(wantGap > 0);
        var line = ProductionTables.LaborLines(sim, w).Single(l => l.Good == id);
        Assert.Equal(wantGap, line.Gap, 6);
        Assert.Equal(wantPeople, line.GapPeople, 6);
        var col = ProductionTables.Labor.Read(sim, w).Rows.Single(r => r.Key == id.ToString()).Cells[1];
        Assert.Equal(wantGap, ((NumberCell)col!).Value, 6);   // 列「需要−供給」も同じ量
        // 機械の無い州（作った量＝人力の産出）では前と同じ値：需要を hs+7 に置き直すと差は 7
        foreach (var (m, hs) in active) { m.LastProduced = hs; m.LastDemand = hs + 7; }
        Assert.Equal(7.0 * active.Count, ProductionTables.LaborLines(sim, w).Single(l => l.Good == id).Gap, 6);
    }
}
