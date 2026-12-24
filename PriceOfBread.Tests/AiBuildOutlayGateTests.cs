using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (579) 線 ukf：AI の国営工場の着工の門（<c>UtilityAgent.TryBuildFacility</c>）の番人。総費用の身の丈の門（総費用 ≤ 1.0×バッファ）は (579) で削除した。
/// 総費用がバッファを超える重工業でも、月の出費の上限（0.10×バッファ）・走っている工事の月の出費・国家の支払い率 r の門が許せば着工する。月の出費の上限は外さない。
/// 期待値は SelfPlay の式から作らない：見込みは <c>NewFacilityOutlayPerMonth</c>（着工の記帳と一致することが別の番人で確かめてある）、バッファは Last* の請求を外から置いて作る。
/// </summary>
public class AiBuildOutlayGateTests
{
    private static MultiNationSim FourNations()
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);

    /// <summary>軽工業でなく（総費用が 3 万を超える）、発見の門が開いていて、エンジンの動詞が掴む個体の生産者。</summary>
    private static Producer? PickHeavy(Region rg, int skip = 0)
        => rg.Producers.Where(p => Catalog.Goods[p.GoodId].Tier != GoodTier.Service && !p.Bankrupt && p.ConstructionLeft <= 0
                                   && ReferenceEquals(World.FindFactory(rg, p.GoodId), p)
                                   && Catalog.FactorySpec(p.GoodId).Category != "軽工業"
                                   && Discovery.Gate(rg, p) > 0).Skip(skip).FirstOrDefault();

    private static Producer PickLight(Region rg)
        => rg.Producers.Where(p => Catalog.Goods[p.GoodId].Tier != GoodTier.Service && !p.Bankrupt && p.ConstructionLeft <= 0
                                   && ReferenceEquals(World.FindFactory(rg, p.GoodId), p)
                                   && Catalog.FactorySpec(p.GoodId).Category == "軽工業"
                                   && Discovery.Gate(rg, p) > 0).First();

    private static void Plant(World w, Region rg, Producer pr)   // 不足の深い黒字財＝AI が建てたい候補
    {
        rg.Markets[pr.GoodId].Price = 2.0 * Catalog.RefPrices[pr.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        pr.SmoothedMargin = 0.5;
        StateBuildSignalTests.ProfitRateGood(w, rg, pr.GoodId, w.GovBondRatePerYear.Value / 12.0 * (2.0 - 1.0));   // (1966) 点数は儲けの信号＝値段の比 2 を州×財の信号の率 h×(2−1) へ写す（同じ財の全ての作り手の儲けを置く）
    }

    /// <summary>バッファを bufferMonthly×5 に置く（行政の請求だけを入れ、他の Last* は 0）。国庫は十分に大きく r は 1。月の出費の上限＝0.10×バッファ。</summary>
    private static (World w, Region rg, Producer pr, double est) Heavy(double bufferMonthly)
    {
        var sim = FourNations();
        var w = sim.Nations[2].World;   // イギリス
        w.LastAdminClaimPerMonth = new MoneyPerMonth(bufferMonthly);
        w.LastInterestPerMonth = new MoneyPerMonth(0);
        w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e9);
        w.FiscalFundingRatio = new Share(1.0);
        var rg = w.Regions.First(r => PickHeavy(r) is not null);
        var pr = PickHeavy(rg)!;
        Plant(w, rg, pr);
        double est = UtilityAgent.NewFacilityOutlayPerMonth(w, rg, pr);
        Assert.True(est > 0);
        Assert.True(Catalog.FactorySpec(pr.GoodId).Cost > UtilityAgent.FiscalBufferOf(w), "前提：この工場の総費用はバッファを超える＝旧の身の丈の門は落とす");
        return (w, rg, pr, est);
    }

    [Fact]
    public void 総費用がバッファを超える工場も月の出費の上限が足りれば着工する()
    {
        var (w, _, pr, est) = Heavy(10_000);
        Assert.True(est < 0.10 * UtilityAgent.FiscalBufferOf(w), "前提：見込みは月の出費の上限の内");
        new UtilityAgent().DecideQuarter(w);
        Assert.True(pr.ConstructionLeft > 0, "総費用の身の丈の門は無い");
    }

    [Fact]
    public void 月の出費の上限を越える工事は着工しない()
    {
        var (w, _, pr, est) = Heavy(1_000);   // バッファ 5 千＝月の出費の上限 500
        Assert.True(est > 0.10 * UtilityAgent.FiscalBufferOf(w), "前提：見込みは月の出費の上限を超える");
        new UtilityAgent().DecideQuarter(w);
        Assert.True(pr.ConstructionLeft <= 0, "月の出費の上限は外さない");
    }

    [Fact]
    public void 国家の支払い率が1に届かない月は着工しない()
    {
        var (w, _, pr, _) = Heavy(10_000);
        w.FiscalFundingRatio = new Share(0.99);
        new UtilityAgent().DecideQuarter(w);
        Assert.True(pr.ConstructionLeft <= 0, "借入と同じ規律の門は残す");
    }

    [Fact]
    public void 走っている工事の月の出費は上限に数える()
    {
        // 走っている巨大な工事（月の出費 約 300 万）がある国：月の出費の上限（50 万）を食い尽くして軽工業すら着工しない。
        Assert.False(Run(), "走っている工事は数える（数えなければ国庫を食う向きの守りが消える）");

        bool Run()
        {
            var sim = FourNations();
            var w = sim.Nations[2].World;
            w.LastAdminClaimPerMonth = new MoneyPerMonth(1_000_000);   // バッファ 500 万＝月の出費の上限 50 万
            w.SetTreasuryRaw(1.5 * UtilityAgent.FiscalBufferOf(w));
            w.FiscalFundingRatio = new Share(1.0);
            var rg = w.Regions[0];
            var light = PickLight(rg);
            Plant(w, rg, light);
            var other = rg.Producers.First(p => !ReferenceEquals(p, light) && Catalog.Goods[p.GoodId].Tier != GoodTier.Service);
            other.ConstructionLeft = 400; other.ConstructionPayPerDay = 1e5;
            new UtilityAgent().DecideQuarter(w);
            return light.ConstructionLeft > 0;
        }
    }

    [Fact]
    public void 着工のたびに余地を引き二つ目は余地が尽きれば飛ばす()
    {
        var (w, rg1, pr1, est1) = Heavy(10_000);
        int ri1 = w.Regions.IndexOf(rg1);
        var rg2 = w.Regions.Where((r, i) => i != ri1).First(r => r.Producers.Any(p => p.GoodId == pr1.GoodId && ReferenceEquals(World.FindFactory(r, p.GoodId), p) && Discovery.Gate(r, p) > 0));
        var pr2 = rg2.Producers.First(p => p.GoodId == pr1.GoodId && ReferenceEquals(World.FindFactory(rg2, p.GoodId), p));
        Plant(w, rg2, pr2);
        double est2 = UtilityAgent.NewFacilityOutlayPerMonth(w, rg2, pr2);
        w.LastAdminClaimPerMonth = new MoneyPerMonth((est1 + est2 * 0.3) / 0.5);   // 月の出費の上限＝0.10×5×これ＝1 件分と 2 件目の 3 割
        new UtilityAgent().DecideQuarter(w);
        int started = (pr1.ConstructionLeft > 0 ? 1 : 0) + (pr2.ConstructionLeft > 0 ? 1 : 0);
        Assert.Equal(1, started);
    }

    /// <summary>AI の +1 棟は、選んだ州の全部の目標を上げてから 1 つの並びで着工する：お金が 1 件分しか無い四半期は、州の番号の若い工場でなく点数の高い工場が始まる。
    /// 輪の中でその場で着工する形へ戻すと、番号の若い州が余りを取って赤。</summary>
    [Fact]
    public void お金が1件分の四半期は州の番号でなく点数の高い工場が始まる()
    {
        var (w, _, pr, _) = Heavy(10_000);
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1_000_000);   // 月の枠は広く＝止めるのは国庫だけ
        var ok = w.Regions.Select((r, i) => (r, i, p: World.FindFactory(r, pr.GoodId))).Where(x => x.p is not null && Discovery.Gate(x.r, x.p) > 0).ToList();
        foreach (var x in ok) Plant(w, x.r, x.p!);
        double Score((Region r, int i, Producer? p) x) => UtilityAgent.FacilityBuildScore(w, x.r, x.p!).Score;
        ok = ok.Where(x => Score(x) > 0).ToList();   // 点数の測れる州だけ（材料の根の無い州は数でない）
        Assert.True(ok.Count >= 2, "前提：同じ財を建てられる州が 2 つ");
        var lo = ok[0]; var hi = ok[^1];
        StateBuildSignalTests.ProfitRateGood(w, hi.r, pr.GoodId, 5.0 * w.GovBondRatePerYear.Value / 12.0);
        Assert.True(Score(hi) > Score(lo), $"前提：点数の順（{Score(hi)}・{Score(lo)}）");
        double wantLo = StateBuild.Want(w, lo.r, lo.p!), wantHi = StateBuild.Want(w, hi.r, hi.p!);
        w.SetTreasuryRaw(StateBuild.Committed(w) + Math.Max(wantLo, wantHi) * 1.001);
        new UtilityAgent().DecideQuarter(w);
        Assert.True(lo.p!.StateTarget > 0 && hi.p!.StateTarget > 0, $"前提：2 つの州の目標が上がる（{lo.p.StateTarget}・{hi.p!.StateTarget}）");
        Assert.True(hi.p.ConstructionLeft > 0, "点数の高い工場が始まらない"); Assert.True(lo.p.ConstructionLeft <= 0, "番号の若い州が先に余りを取った");
    }

    /// <summary>払いの総額が国庫に収まらない工事は目標だけ立って待ち、待ちは満額で月の枠を塞ぐ＝その間 AI はほかの工場の目標を上げない（お金の無い国に目標が先に積もらない）。
    /// 薄い工事を始める形（着工の割合だけ工賃を細らせる形）へ戻すと、枠が開いて 2 つ目の目標が上がり赤。</summary>
    [Fact]
    public void お金を待つ工事は満額で枠を塞ぎほかの工場の目標は上がらない()
    {
        var (w, rg1, pr1, est1) = Heavy(10_000);
        int ri1 = w.Regions.IndexOf(rg1);
        var rg2 = w.Regions.Where((r, i) => i != ri1).First(r => r.Producers.Any(p => p.GoodId == pr1.GoodId && ReferenceEquals(World.FindFactory(r, p.GoodId), p) && Discovery.Gate(r, p) > 0));
        var pr2 = rg2.Producers.First(p => p.GoodId == pr1.GoodId && ReferenceEquals(World.FindFactory(rg2, p.GoodId), p));
        double est2 = UtilityAgent.NewFacilityOutlayPerMonth(w, rg2, pr2);
        Assert.True(Run(1e9) > 0, "対照：お金が足りて枠が広ければ 2 つ目の目標は上がる");
        pr1.StateTarget = pr2.StateTarget = 0; pr1.ConstructionLeft = pr2.ConstructionLeft = 0;
        Assert.Equal(0, Run(0.3));

        int Run(double room)   // 月の枠＝1 件目の満額＋2 件目の room 倍。国庫は 1 件目の払いの 1 割（対照は十分）
        {
            w.LastAdminClaimPerMonth = new MoneyPerMonth((est1 + est2 * room) / 0.5);
            w.SetTreasuryRaw(room > 1 ? 1e15 : 0.1 * StateBuild.Want(w, rg1, pr1));
            Plant(w, rg1, pr1); rg2.Markets[pr2.GoodId].Price = 0.5 * Catalog.RefPrices[pr2.GoodId] * rg2.PriceLevel; pr2.SmoothedMargin = -0.5;
            new UtilityAgent().DecideQuarter(w);
            Assert.Equal(1, pr1.StateTarget); Assert.Equal(room > 1, pr1.ConstructionLeft > 0);
            Plant(w, rg2, pr2);
            new UtilityAgent().DecideQuarter(w);
            return pr2.StateTarget;
        }
    }
}
