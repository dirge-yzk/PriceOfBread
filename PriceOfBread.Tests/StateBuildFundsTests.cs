using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国営の工場は、着工の月に払いの総額が在る工事だけを始める（設計 D:/PoB_work/spare_1205/root1224_treasurydrain.md §11）。使える余り＝国庫−工事中の全ての工事の残りの払い。1 回の工事は払いの総額が余りに収まる時だけ満額で始める・足りない月は点数の高い順。
/// 盤面は試験の中で置き、期待は試験が自分の式で数える：1 棟の払い＝(1−素材の割合)×費用＋素材の割合×費用×束の今の値段÷参照。</summary>
public class StateBuildFundsTests
{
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
    internal static (World w, int ra, Producer a, int rb, Producer b, int rc, Producer c) Board(int swap = 0)
    {
        var sim = FactorySlotLinkTests.Make(); sim.Run(1); var w = sim.World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(100); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        Assert.Equal(500.0, UtilityAgent.FiscalBufferOf(w));   // 前提：請求 5 か月分は 0 でない（余りから引けば赤くなる）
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

    /// <summary>州 r の財 g の先月の儲けを、席 1 つあたりの同じ額 v に揃える（点数の順を試験が決める）。</summary>
    private static void Profit(Region r, int g, double v)
    {
        foreach (var q in r.Producers) if (q.GoodId == g) { q.Bankrupt = false; q.Scale = Math.Max(q.Scale, 1.0); q.LastCost = 0; q.LastRevenue = v * q.Scale; }
    }
    private static double Score(World w, int ri, Producer p) => UtilityAgent.FacilityBuildScore(w, w.Regions[ri], p).Score;

    [Theory]
    [InlineData(0, true)]
    [InlineData(0, false)]
    [InlineData(1, true)]   // 州の並びを替えても同じ工場が選ばれる
    [InlineData(1, false)]
    public void 余りが足りない月は点数の高い工事だけが満額で始まり約束の和は余りを超えない(int swap, bool aFirst)
    {
        var (w, ra, a, rb, b, rc, c) = Board(swap);
        Profit(w.Regions[ra], a.GoodId, aFirst ? 1e6 : -1e6); Profit(w.Regions[rb], b.GoodId, aFirst ? -1e6 : 1e6);
        Assert.Equal(aFirst, Score(w, ra, a) > Score(w, rb, b));   // 前提：点数の順
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b), left = LeftOf(w, rc, c), sum = 0.999 * (wantA + wantB);
        Assert.True(sum > Math.Max(wantA, wantB), "前提：どちらか 1 件なら足りる");
        Near(left, StateBuild.Committed(w), "工事中の残りの払い");
        w.SetTreasuryRaw(left + sum);
        w.StepStateTargets();
        var (hi, lo) = aFirst ? (a, b) : (b, a);
        Near(aFirst ? 1.0 : 0.5, Ratio(w, hi), "点数の高い方は満額");
        Assert.True(lo.ConstructionLeft <= 0, "払い切れない工事が始まった");
        Near(left + (aFirst ? wantA : wantB), StateBuild.Committed(w), "着工の後の約束の和");
        Assert.True(StateBuild.Surplus(w) >= 0, "約束の和が国庫を超えた");
        Assert.Equal(1, a.StateTarget); Assert.Equal(1, b.StateTarget);   // 意志は残る
    }

    /// <summary>点数の高い工事が払い切れなくても、残りの余りに収まる低い工事は始まる＝高い 1 件が国じゅうの着工を止める錠にならない。</summary>
    [Fact]
    public void 点数の高い工事が払い切れない月は残りに収まる次の工事が始まる()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b);
        bool aFirst = wantA > wantB;   // 払いの大きい方を点数の高い方に置く
        Assert.True(Math.Abs(wantA - wantB) > 0.01 * (wantA + wantB), "前提：2 件の払いが違う");
        Profit(w.Regions[ra], a.GoodId, aFirst ? 1e6 : -1e6); Profit(w.Regions[rb], b.GoodId, aFirst ? -1e6 : 1e6);
        w.SetTreasuryRaw(LeftOf(w, rc, c) + 0.5 * (wantA + wantB));
        w.StepStateTargets();
        var (hi, lo) = aFirst ? (a, b) : (b, a);
        Assert.True(hi.ConstructionLeft <= 0, "払い切れない工事が始まった"); Near(aFirst ? 0.5 : 1.0, Ratio(w, lo), "収まる工事は満額");
    }

    [Fact]
    public void 余りが足りる月は全部が満額で始まる()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        w.SetTreasuryRaw(LeftOf(w, rc, c) + 1.001 * (Full(w, w.Regions[ra], a) + 0.5 * Full(w, w.Regions[rb], b)));
        w.StepStateTargets();
        Near(1.0, Ratio(w, a), "1 棟の不足"); Near(0.5, Ratio(w, b), "半棟の不足");
        Near(0.4, Ratio(w, c), "工事中の工事は変わらない"); Assert.Equal(100.0, c.ConstructionLeft);
    }

    [Fact]
    public void 払いの総額に少し足りない月は始まらず意志は残り戻った月に満額で始まる()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        b.StateTarget = 0; b.BuiltScale = 0;
        double line = LeftOf(w, rc, c) + Full(w, w.Regions[ra], a);
        w.SetTreasuryRaw(line * (1 - 1e-6));
        Assert.True(w.Treasury.Value > 100 * FullWage(w, a), "前提：国庫は初日の工賃よりずっと多い（旧の門なら通る）");
        w.StepStateTargets();
        Assert.True(a.ConstructionLeft <= 0, "払い切れないのに着工した");
        var (ok, why) = w.CanBuildFactory(ra, a.GoodId);
        Assert.False(ok); Assert.StartsWith("国庫不足", why);
        Assert.False(w.BuildFactory(ra, a.GoodId));
        Assert.False(w.SetStateTarget(ra, a.GoodId, 1)); Assert.Equal(1, a.StateTarget);   // ボタンも AI も通る口
        w.SetTreasuryRaw(line * (1 + 1e-6));
        Assert.True(w.CanBuildFactory(ra, a.GoodId).Ok, "払い切れるのに可否が不可");
        w.StepStateTargets();
        Near(1.0, Ratio(w, a), "戻った月の 1 棟");
    }

    [Fact]
    public void 続けて押した2件目は1件目の残りの払いを引いた余りで決まる()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b);
        w.SetTreasuryRaw(LeftOf(w, rc, c) + wantA + 0.99 * wantB);
        Assert.True(w.SetStateTarget(ra, a.GoodId, 1));
        Assert.False(w.SetStateTarget(rb, b.GoodId, 1));
        Near(1.0, Ratio(w, a), "1 件目は満額"); Assert.True(b.ConstructionLeft <= 0, "2 件目は払い切れない");
    }

    /// <summary>着工の口は 1 つの並び：点数の低い工場のボタンを押しても、待っている点数の高い工事が先に余りを取る（1 件分しか無い時）。押した工場は動かない＝false・意志は残る。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 点数の低い工場のボタンは待っている点数の高い工事を追い越さない(bool pressLow)
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        Profit(w.Regions[ra], a.GoodId, pressLow ? -1e6 : 1e6); Profit(w.Regions[rb], b.GoodId, pressLow ? 1e6 : -1e6);   // 押すのは a・待っているのは b
        a.StateTarget = 0;
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b);
        w.SetTreasuryRaw(LeftOf(w, rc, c) + 0.999 * (wantA + wantB));
        Assert.Equal(!pressLow, w.SetStateTarget(ra, a.GoodId, 1));
        Assert.Equal(pressLow, b.ConstructionLeft > 0); Assert.Equal(!pressLow, a.ConstructionLeft > 0);
        Assert.Equal(1, a.StateTarget); Assert.Equal(1, b.StateTarget);
    }

    /// <summary>全国の目標（▲）が月の決算で州へ置いた 1 棟も、待っている工事と同じ並びに入る＝点数の高い方が先に余りを取る。</summary>
    [Fact]
    public void 全国の目標が置いた1棟も待っている点数の高い工事を追い越さない()
    {
        var (w, ra, a, rb, b, rc, c) = Board();
        a.StateTarget = 0; Profit(w.Regions[rb], b.GoodId, 1e6);
        foreach (var r in w.Regions) Profit(r, a.GoodId, -1e6);
        Profit(w.Regions[ra], a.GoodId, -1e3);   // 全国の目標が選ぶ州を a の州に決める（どの州でも待っている b より点数は低い）
        if (a.GoodId == b.GoodId) throw new InvalidOperationException("前提：財が違う");
        w.SetFactoryTarget(a.GoodId, w.NationFactoryUnits(a.GoodId) is var (st, pv) ? st + pv + 1 : 1);
        double wantA = Full(w, w.Regions[ra], a), wantB = 0.5 * Full(w, w.Regions[rb], b); Assert.True(Score(w, rb, b) > Score(w, ra, a), "前提：点数の順");
        w.SetTreasuryRaw(LeftOf(w, rc, c) + 0.999 * (wantA + wantB));   // どちらか 1 件なら足りる
        w.StepStateTargets();
        Assert.Equal(1, a.StateTarget);   // 前提：全国の目標は a の州へ置かれた
        Near(0.5, Ratio(w, b), "待っていた点数の高い工事"); Assert.DoesNotContain(w.Regions.SelectMany(r => r.Producers), p => p.GoodId == a.GoodId && p.ConstructionLeft > 0);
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

    /// <summary>同じ州に同じ財の、投資済みで門の開いた作り手が 2 つ在っても、着工の口は先の 1 つしか掴まない＝着工の並びに 2 度入れない。</summary>
    [Fact]
    public void 同じ個体の着工を二重に数えない()
    {
        var (w, ra, a, _, b, rc, c) = Board();
        b.StateTarget = 0; b.BuiltScale = 0;
        List<(int Region, Producer P)>? q = null;
        StateBuild.Queue(ref q, w, ra, a.GoodId); StateBuild.Queue(ref q, w, ra, a.GoodId);
        Assert.Single(q!);
        w.SetTreasuryRaw(LeftOf(w, rc, c) + 1.5 * Full(w, w.Regions[ra], a));
        StateBuild.StartAll(w, q);
        Near(1.0, Ratio(w, a), "余りは 1 件に足りる");
    }
}
