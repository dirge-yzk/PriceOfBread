using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1442) 線 c155ri・(1447) 線 c156rb：線路と機関車の需要は Transport の敷きと TransportDecay の 1 本（EconomyStep は線路と機関車を建設にも保守にも立てない）の機構の番人。
/// (1447) で旗 RailInfraViaTransport と旧の枝を消した＝旗 0 と 1 を比べる形をやめ、盤面と生きている係数（InfraMaintRate）の対照から期待を作る（事前登録 measurements/m1447_20261129_prereg_rb.txt [3]）。
/// 盤面は試験の中で置く（英の盤面 seed 41・本番の EconomyStep.Run と Transport.Step を通る）。
/// 線路と機関車は家計の財でも生産の投入でもない＝EconomyStep の後の州の LastDemand はその月の EconomyStep の需要だけ。
/// </summary>
public class RailInfraTransportTests
{
    static World Board(bool locoKnown, System.Action<Coefficients>? set = null)
    {
        var sc = NationConfig.Britain().ToScenario(41, sharedWorld: true);
        var co = new Coefficients();
        set?.Invoke(co);
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, co);
        var w = new Simulation(sc, new NullAgent()).World;
        w.Discovered[Discovery.LocomotiveRow] = locoKnown;
        foreach (var r in w.Regions) r.Discovered = w.Discovered;   // 月の頭（Simulation の州の設定）と同じ＝国の配列への参照
        return w;
    }

    static void RunAll(World w) { foreach (var r in w.Regions) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w); }

    static void AssertNoRailLocoDemand(World w, string what)
    {
        foreach (var r in w.Regions)
        {
            Assert.True(r.Markets[Catalog.RailId].LastDemand == 0.0, $"{what}：{r.Name} の線路の需要 {r.Markets[Catalog.RailId].LastDemand:R}");
            Assert.True(r.Markets[Catalog.LocomotiveId].LastDemand == 0.0, $"{what}：{r.Name} の機関車の需要 {r.Markets[Catalog.LocomotiveId].LastDemand:R}");
        }
    }

    /// <summary>EconomyStep を回し、資本家の建設が結実した州（CumPrivateIndustrialization が増えた州）の数を返す。</summary>
    static int RunAllCountBuilt(World w)
    {
        var before = new double[w.Regions.Count];
        for (int i = 0; i < before.Length; i++) before[i] = w.Regions[i].CumPrivateIndustrialization;
        RunAll(w);
        int built = 0;
        for (int i = 0; i < before.Length; i++) if (w.Regions[i].CumPrivateIndustrialization > before[i]) built++;
        return built;
    }

    /// <summary>保守が起きた州の数：同じ盤面で InfraMaintRate 0 の対照よりセメントの需要が大きい州（保守はセメントを maintenance 単位で立てる）。<paramref name="w"/> は回した後の盤面。</summary>
    static int MaintRegions(World w, bool locoKnown, System.Action<Coefficients>? set)
    {
        var ctl = Board(locoKnown, c => { set?.Invoke(c); c.InfraMaintRate = 0; });
        RunAll(ctl);
        int n = 0; int cem = w.Coef.CementGoodId;
        for (int i = 0; i < w.Regions.Count; i++)
        {
            Assert.Equal(w.Regions[i].Name, ctl.Regions[i].Name);
            if (w.Regions[i].Markets[cem].LastDemand > ctl.Regions[i].Markets[cem].LastDemand) n++;
        }
        return n;
    }

    [Fact]
    public void T1a_建設と保守のある盤面でEconomyStepは線路と機関車の需要を立てない()
    {
        var w = Board(true);
        int built = RunAllCountBuilt(w);
        Assert.True(built >= 1, $"前提：建設が結実した州 {built}");
        Assert.True(MaintRegions(w, true, null) >= 1, "前提：保守が起きた州が無い");
        AssertNoRailLocoDemand(w, "既定の盤面");
    }

    [Fact]
    public void T1b_保守0の盤面で建設は線路と機関車の需要を立てない()
    {
        var w = Board(true, c => c.InfraMaintRate = 0);
        int built = RunAllCountBuilt(w);
        Assert.True(built >= 1, $"前提：建設が結実した州 {built}");
        AssertNoRailLocoDemand(w, "InfraMaintRate 0");
    }

    [Fact]
    public void T1c_建設0の盤面で保守は線路と機関車の需要を立てない()
    {
        System.Action<Coefficients> set = c => c.IndInvestmentSpeed = 0;
        var w = Board(true, set);
        int built = RunAllCountBuilt(w);
        Assert.True(built == 0, $"前提：IndInvestmentSpeed 0 で建設が結実した州 {built}");
        int maint = MaintRegions(w, true, set);
        Assert.True(maint >= 1, $"前提：保守が起きた州 {maint}");
        AssertNoRailLocoDemand(w, "IndInvestmentSpeed 0");
    }

    [Fact]
    public void T2_機関車の発見の前は線路と機関車の消費が0()
    {
        var w = Board(false);
        var c = w.Coef;
        Assert.False(Discovery.RailTransport(w.Discovered), "前提：機関車が未発見");
        RunAll(w);
        int maint = MaintRegions(w, false, null);
        Assert.True(maint >= 1, $"前提：保守が起きた州 {maint}");
        AssertNoRailLocoDemand(w, "発見の前（EconomyStep の後）");
        double rail0 = 0, loco0 = 0, track0 = 0;
        foreach (var r in w.Regions) { rail0 += r.Markets[c.RailGoodId].Stock; loco0 += r.Markets[c.LocoGoodId].Stock; track0 += r.RailTrack; }
        Transport.Step(w, c);
        double rail1 = 0, loco1 = 0, track1 = 0;
        foreach (var r in w.Regions) { rail1 += r.Markets[c.RailGoodId].Stock; loco1 += r.Markets[c.LocoGoodId].Stock; track1 += r.RailTrack; }
        Assert.Equal(rail0, rail1);
        Assert.Equal(loco0, loco1);
        Assert.True(track1 <= track0, $"発見の前に RailTrack が増えた（{track0:R}→{track1:R}）");
        AssertNoRailLocoDemand(w, "発見の前（Transport.Step の後）");
    }

    [Fact]
    public void T3_needが在庫を超える州でTransportが線路を買いRailTrackが増える()
    {
        var w = Board(true);
        var c = w.Coef;
        Assert.True(c.RailByRegion > 0, "前提：州の線路（RailByRegion）");
        int inv = 0;
        foreach (var r in w.Regions)
        {
            r.RailTrack = 0;
            r.Markets[c.RailGoodId].Stock = 1e6; r.Markets[c.LocoGoodId].Stock = 1e6;
            if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count) { r.Pops[r.InvestorPopIndex].SetSavings(1e9); inv++; }
        }
        Assert.True(inv >= 3, $"前提：投資家のいる州 {inv}");
        Assert.True(Discovery.RailTransport(w.Discovered), "前提：機関車を発見済み");
        Assert.True(Transport.Target(w, c) > 0, "前提：鉄道の目標が 0");
        RunAll(w);
        double stock0 = 0;
        foreach (var r in w.Regions) stock0 += r.Markets[c.RailGoodId].Stock;
        Transport.Step(w, c);
        double track = 0, stock1 = 0; int grown = 0;
        foreach (var r in w.Regions) { track += r.RailTrack; stock1 += r.Markets[c.RailGoodId].Stock; if (r.RailTrack > 0) grown++; }
        Assert.True(track > 0, $"Transport.Step の後の RailTrack の和 {track:R}");
        Assert.True(grown >= 3, $"RailTrack が増えた州 {grown}");
        Assert.True(stock1 < stock0, $"線路の在庫が減っていない（{stock0:R}→{stock1:R}）");
    }
}
