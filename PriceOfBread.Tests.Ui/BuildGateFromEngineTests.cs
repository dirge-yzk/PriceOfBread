using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>(2310) c360pu 名簿 362：生産の画面の州の行の着工の可否と理由は、本体の 1 本（World.CanBuildFactory＝BuildFactory と同じ条件）から読む。
/// 旧は画面が国庫と満額の初日の労務費を比べ、1 回の建設の比 ρ（不足÷1 棟）を掛けなかった＝不足が 1 棟に満たない州で、画面だけが〈国庫不足〉と出していた。
/// 期待の額は外で組んだ式（工賃＝(1−素材の割合)×建設費÷工期の日数・1 四半期＝90 日・ρ＝不足の棟数÷1 棟）から手で作る。</summary>
public class BuildGateFromEngineTests
{
    private static (World W, int Ri, Region Rg, Producer P, double Pay, double U) Board()
    {
        var w = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789).Nations[0].World;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var rg = w.Regions[ri];
            var p = rg.Producers.FirstOrDefault(q => Catalog.Goods[q.GoodId].Tier != GoodTier.Service && !q.Bankrupt && q.ConstructionLeft <= 0 && FactoryEquipment.Eligible(q)
                                                     && ReferenceEquals(World.FindFactory(rg, q.GoodId), q) && Discovery.Gate(rg, q) > 0);
            if (p is null) continue;
            var spec = Catalog.FactorySpec(p.GoodId);
            double pay = (1.0 - w.Coef.FactoryMaterialFrac.Value) * spec.Cost / (Math.Max(1, spec.Quarters) * 90.0);
            return (w, ri, rg, p, pay, FactoryEquipment.UnitSeats(p, w.Coef, rg.SlotsPlaced));
        }
        throw new Xunit.Sdk.XunitException("前提：着工できる生産者が無い");
    }

    [Fact]
    public void 不足が半棟なら半額で足りる州は画面も可で_半額に満たない州はどちらも不可()
    {
        var (w, ri, _, p, pay, u) = Board();
        Assert.True(pay > 0 && u > 0);
        p.StateTarget = 1; p.BuiltScale = 0.5 * u;   // 目標 1 棟に対し半棟を持つ＝不足 g＝0.5 棟・ρ＝k÷u＝0.5

        w.SetTreasuryRaw(0.75 * pay);   // 満額の初日の労務費より少なく、ρ を掛けた額 0.5×pay より多い
        var (can, why) = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.True(can, "旧の画面は満額の工賃と比べて〈国庫不足〉と出していた");
        Assert.Null(why);
        Assert.True(w.CanBuildFactory(ri, p.GoodId).Ok);

        w.SetTreasuryRaw(0.25 * pay);   // ρ を掛けた額にも足りない
        (can, why) = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.False(can);
        Assert.Contains("国庫不足", why);
        Assert.False(w.CanBuildFactory(ri, p.GoodId).Ok);

        w.SetTreasuryRaw(0.75 * pay);   // 画面の可が本当に着工できる＝工賃は ρ を掛けた額で記帳される
        Assert.True(w.BuildFactory(ri, p.GoodId));
        Assert.Equal(0.5 * pay, p.ConstructionPayPerDay, 9);
    }

    [Fact]
    public void 発見の門が閉じた州と建設中の州と産地の無い州と役務は画面の可否が本体と一致し理由の文は画面の表で選ぶ()
    {
        var (w, ri, rg, p, pay, _) = Board();
        w.SetTreasuryRaw(1e9 * pay);
        Assert.True(GameViewModel.BuildGateOf(w, ri, p.GoodId).Can);   // 前提：何も塞がなければ可

        // 産地の無い州（本体の述語が先に弾く）
        int none = Enumerable.Range(0, Catalog.Goods.Length).First(g => Catalog.Goods[g].Tier != GoodTier.Service && World.FindFactory(rg, g) is null);
        var noneGate = GameViewModel.BuildGateOf(w, ri, none);
        Assert.False(noneGate.Can); Assert.Equal("この州に産地なし", noneGate.Reason);
        Assert.Equal(w.CanBuildFactory(ri, none).Ok, noneGate.Can);

        // 役務は建てられない（本体の文のまま）
        int svc = Enumerable.Range(0, Catalog.Goods.Length).First(g => Catalog.Goods[g].Tier == GoodTier.Service && World.FindFactory(rg, g) is not null);
        var svcGate = GameViewModel.BuildGateOf(w, ri, svc);
        Assert.Equal(w.CanBuildFactory(ri, svc).Ok, svcGate.Can); Assert.False(svcGate.Can);
        Assert.Equal(w.CanBuildFactory(ri, svc).Reason, svcGate.Reason);

        // 発見の門が閉じた州
        foreach (var q in rg.Producers.Where(q => q.GoodId == p.GoodId)) { q.SiteRow = 0; q.SiteFound = false; }   // 同じ財の他の個体も閉じる（本体が掴む個体は FindFactory の 1 本）
        Assert.False(Discovery.Gate(rg, World.FindFactory(rg, p.GoodId)!) > 0);
        var closed = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.False(closed.Can); Assert.Equal("技術不足", closed.Reason);
        Assert.Equal(w.CanBuildFactory(ri, p.GoodId).Ok, closed.Can);
    }

    [Fact]
    public void 建設中の州は可否が不可で残りの年数を画面が足す()
    {
        var (w, ri, _, p, pay, _) = Board();
        w.SetTreasuryRaw(1e9 * pay);
        p.ConstructionLeft = 180;   // 半年（360 日＝1 年）
        var g = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.False(g.Can);
        Assert.Equal("建設中 あと0.5年", g.Reason);
        Assert.False(w.CanBuildFactory(ri, p.GoodId).Ok);
    }
}
