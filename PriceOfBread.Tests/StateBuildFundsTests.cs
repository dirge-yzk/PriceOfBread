using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>枝 arms10/nobuf：国営の工場は借りてまで建てない（設計 root1224_treasurydrain.md 版 2 §4）。着工に使える余り＝国庫−工事中の全ての工事の残りの払い（緩衝は引かない）・足りない月は全部の着工を同じ割合 f で減らす。
/// 盤面は試験の中で置き、期待は試験が自分の式で数える：緩衝は 500 に置くが余りは読まない・1 棟の払い＝(1−素材の割合)×費用＋素材の割合×費用×束の今の値段÷参照。</summary>
public class StateBuildFundsTests
{
    private const double Buffer = 0.0;   // 余りから引く緩衝（この枝は引かない）

    /// <summary>1 棟（満額）の払いの総額（試験の式）。</summary>
    private static double Full(World w, Region r, Producer p)
    {
        double cost = Catalog.FactorySpec(p.GoodId).Cost, m = w.Coef.FactoryMaterialFrac.Value;
        return (1.0 - m) * cost + m * cost * EconomyStep.BundleCost(r, w.Coef) / EconomyStep.BundleRef(w.Coef);
    }

    private static double Days(Producer p) => Math.Max(1, Catalog.FactorySpec(p.GoodId).Quarters) * 90.0;
    private static double FullWage(World w, Producer p) => (1.0 - w.Coef.FactoryMaterialFrac.Value) * Catalog.FactorySpec(p.GoodId).Cost / Days(p);
    private static double Ratio(World w, Producer p) => p.ConstructionPayPerDay / FullWage(w, p);
    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：{got} は {want} のはず");

    /// <summary>着工できる工場 3 つ（a＝1 棟不足・b＝半棟不足・c＝残り 100 日の満額の工事中）だけに国営の意志がある世界。a と b は別の州で、費用も違う。</summary>
    private static (World w, int ra, Producer a, int rb, Producer b, int rc, Producer c) Board(int swap = 0)
    {
        var sim = FactorySlotLinkTests.Make(); sim.Run(1); var w = sim.World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(100); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        Assert.Equal(500.0, UtilityAgent.FiscalBufferOf(w));   // 前提：緩衝は 0 でない（引けば赤くなる）
        foreach (var r in w.Regions) foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.ConstructionPayPerDay = 0; p.BuiltScale = 0; p.StateTarget = 0; }
        for (int g = 0; g < w.GoodFactoryTarget.Length; g++) w.GoodFactoryTarget[g] = 0;
        var ok = w.Regions.SelectMany((r, i) => r.Producers.Where(p => r.SlotsPlaced && FactoryEquipment.Eligible(p) && !p.Bankrupt && Discovery.Gate(r, p) > 0 && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).Select(p => (i, r, p))).ToList();
        Assert.True(ok.Count >= 3, "前提：着工できる工場が 3 つ以上");
        var x = ok[0]; var y = ok.First(o => o.i != x.i && Catalog.FactorySpec(o.p.GoodId).Cost != Catalog.FactorySpec(x.p.GoodId).Cost); var z = ok.First(o => !ReferenceEquals(o.p, x.p) && !ReferenceEquals(o.p, y.p));
        x.p.StateTarget = 1;
        y.p.StateTarget = 1; y.p.BuiltScale = 0.5 * FactoryEquipment.UnitSeats(y.p, w.Coef, true); y.p.Scale = Math.Max(y.p.Scale, y.p.BuiltScale);
        z.p.ConstructionLeft = 100; z.p.ConstructionPayPerDay = 0.4 * FullWage(w, z.p);
        if (swap > 0) { (w.Regions[x.i], w.Regions[y.i]) = (w.Regions[y.i], w.Regions[x.i]); return (w, y.i, x.p, x.i, y.p, w.Regions.IndexOf(z.r), z.p); }
        return (w, x.i, x.p, y.i, y.p, z.i, z.p);
    }

    /// <summary>工事中の c の残りの払い（試験の式＝満額の 0.4 倍の工事の、工期のうち残り 100 日の分）。</summary>
    private static double LeftOf(World w, int rc, Producer c) => 0.4 * Full(w, w.Regions[rc], c) * 100.0 / Days(c);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]   // 州の並びを替えても同じ割合
    public void 余りが半分なら全ての着工が同じ半分の席になり約束の和は余りを超えない(int swap)
    {
        var (w, ra, a, rb, b, rc, c) = Board(swap);
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b), left = LeftOf(w, rc, c);
        Near(left, StateBuild.Committed(w), "工事中の残りの払い");
        w.SetTreasuryRaw(Buffer + left + 0.5 * (wantA + wantB));
        w.StepStateTargets();
        Near(0.5, Ratio(w, a), "1 棟の不足の工事の比");
        Near(0.25, Ratio(w, b), "半棟の不足の工事の比");
        Near(left + 0.5 * (wantA + wantB), StateBuild.Committed(w), "着工の後の約束の和");
        Near(1.0, 1.0 + StateBuild.Surplus(w) / (wantA + wantB), "余りは使い切って 0");
        Assert.Equal(1, a.StateTarget); Assert.Equal(1, b.StateTarget);   // 意志は残る
    }

    [Fact]
    public void 余りが足りる月は満額で始まり足りない分を超えて建てない()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        w.SetTreasuryRaw(Buffer + LeftOf(w, rc, c) + 1.001 * (Full(w, w.Regions[ra], a) + 0.5 * Full(w, w.Regions[rb], b)));
        w.StepStateTargets();
        Near(1.0, Ratio(w, a), "1 棟の不足"); Near(0.5, Ratio(w, b), "半棟の不足");
        Near(0.4, Ratio(w, c), "工事中の工事は変わらない"); Assert.Equal(100.0, c.ConstructionLeft);
    }

    [Fact]
    public void 余りが無い月は1件も始まらず意志は残り戻った月に満額で始まる()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        double line = Buffer + LeftOf(w, rc, c);
        w.SetTreasuryRaw(line - 1.0);
        Assert.True(w.Treasury.Value > FullWage(w, a) + FullWage(w, b), "前提：国庫は 2 件の初日の工賃より多い（旧の門なら通る）");
        w.StepStateTargets();
        Assert.True(a.ConstructionLeft <= 0 && b.ConstructionLeft <= 0, "余りが無いのに着工した");
        var (ok, why) = w.CanBuildFactory(ra, a.GoodId);
        Assert.False(ok); Assert.Equal("国庫不足", why);
        Assert.False(w.BuildFactory(ra, a.GoodId));
        Assert.False(w.SetStateTarget(ra, a.GoodId, 1)); Assert.Equal(1, a.StateTarget);   // ボタンも AI も通る口
        w.SetTreasuryRaw(line + 1.0);
        Assert.True(w.CanBuildFactory(ra, a.GoodId).Ok, "余りが在るのに可否が不可");
        w.SetTreasuryRaw(line + 10.0 * (Full(w, w.Regions[ra], a) + Full(w, w.Regions[rb], b)));
        w.StepStateTargets();
        Near(1.0, Ratio(w, a), "戻った月の 1 棟"); Near(0.5, Ratio(w, b), "戻った月の半棟");
    }

    [Fact]
    public void 続けて押しても2件目は1件目の残りの払いを引いた余りで始まる()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b);
        w.SetTreasuryRaw(Buffer + LeftOf(w, rc, c) + wantA + 0.25 * wantB);
        Assert.True(w.SetStateTarget(ra, a.GoodId, 1));
        Assert.True(w.SetStateTarget(rb, b.GoodId, 1));
        Near(1.0, Ratio(w, a), "1 件目は満額"); Near(0.125, Ratio(w, b), "2 件目は残りの 4 分の 1（半棟の不足×0.25）");
    }

    [Fact]
    public void 約束の額は工事が進んだ分だけ減り完成で0になる()
    {
        var (w, _, a, _, b, rc, c) = Board();
        a.StateTarget = 0; b.StateTarget = 0; b.BuiltScale = 0; w.SetTreasuryRaw(1e9); w.FiscalFundingRatio = new Share(1.0);
        double c0 = StateBuild.Committed(w), days0 = c.ConstructionLeft;
        w.StepConstruction(10);
        Assert.True(c.ConstructionLeft < days0 && c.ConstructionLeft > 0, "前提：工事が進んだ");
        Near(c0 * c.ConstructionLeft / days0, StateBuild.Committed(w), "残りの払いは残りの日数に比例する");
        c.ConstructionLeft = 1e-12; w.StepConstruction(1);
        Assert.Equal(0.0, StateBuild.Committed(w));
    }

    /// <summary>同じ州に同じ財の、投資済みで門の開いた作り手が 2 つ在っても、着工の口は先の 1 つしか掴まない＝欲しい額を二重に数えない（割合が半分に縮まない）。</summary>
    [Fact]
    public void 同じ個体の着工を二重に数えない()
    {
        var (w, ra, a, _, b, rc, c) = Board();
        b.StateTarget = 0; b.BuiltScale = 0;
        List<(int Region, Producer P)>? q = null;
        StateBuild.Queue(ref q, w, ra, a.GoodId); StateBuild.Queue(ref q, w, ra, a.GoodId);
        Assert.Single(q!);
        w.SetTreasuryRaw(Buffer + LeftOf(w, rc, c) + 1.5 * Full(w, w.Regions[ra], a));
        StateBuild.StartAll(w, q);
        Near(1.0, Ratio(w, a), "余りは 1 件に足りる");
    }
}
