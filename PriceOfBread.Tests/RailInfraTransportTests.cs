using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1442) 線 c155ri・(1447) 線 c156rb：線路と機関車の需要は Transport の敷きと TransportDecay の 1 本（EconomyStep は線路と機関車を建設にも保守にも立てない）の機構の番人。
/// (1447) で旗 RailInfraViaTransport と旧の枝を消した＝旗 0 と 1 を比べる形をやめ、盤面から期待を作る（(1803) c239sw でインフラ保守の払いと係数を消した＝保守の対照は無い）（事前登録 measurements/m1447_20261129_prereg_rb.txt [3]）。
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
        foreach (var r in w.Regions) foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) p.LastRevenue = p.LastCost + 5;   // 先月の儲け＝民間の建てたい額の元（開幕の直後の盤には先月の売上が無い）
        double potPer = co.TransportTargetPerPop * w.TotalPopulation / System.Math.Max(1, w.Regions.Count);
        foreach (var r in w.Regions) r.LastTradePotential = potPer;   // (1881) c260tt 目標は州の潜在量の和＝清算の前の盤面に潜在量を置く（均等＝州の取り分は今までどおり均等・和は人口×係数の桁）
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

    /// <summary>EconomyStep を回し、資本家の建設が結実した州（Industrialization が月の減価の後の値より増えた州）の数を返す。</summary>
    static int RunAllCountBuilt(World w)
    {
        var before = new double[w.Regions.Count];
        for (int i = 0; i < before.Length; i++) before[i] = w.Regions[i].Industrialization * (1.0 - w.Coef.IndDepreciation);   // (2184) 累計の欄を消した＝減価の後の値との差が建設の足し分
        RunAll(w);
        int built = 0;
        for (int i = 0; i < before.Length; i++) if (w.Regions[i].Industrialization > before[i] + 1e-12) built++;
        return built;
    }

    [Fact]
    public void T1a_建設のある盤面でEconomyStepは線路と機関車の需要を立てない()
    {
        // (1803) c239sw インフラ保守の払いを消した＝旧の T1b〈保守 0 の盤面〉はこの盤面と同じになったので 1 本にした（保守の払いが 0 の番人は SeatWearOnlyTests.G1）。
        var w = Board(true);
        int built = RunAllCountBuilt(w);
        Assert.True(built >= 1, $"前提：建設が結実した州 {built}");
        AssertNoRailLocoDemand(w, "既定の盤面");
    }

    [Fact]
    public void T1c_建設0の盤面でEconomyStepは線路と機関車の需要を立てない()
    {
        System.Action<Coefficients> set = c => c.IndInvestmentFrac = new(0.0);   // 投資家が貯蓄から建設へ出せる割合 0＝予算 0
        var w = Board(true, set);
        int built = RunAllCountBuilt(w);
        Assert.True(built == 0, $"前提：建設の予算 0 で建設が結実した州 {built}");
        AssertNoRailLocoDemand(w, "建設の予算 0");
    }

    [Fact]
    public void T2_機関車の発見の前は線路と機関車の消費が0()
    {
        var w = Board(false);
        var c = w.Coef;
        Assert.False(Discovery.RailTransport(w.Discovered), "前提：機関車が未発見");
        RunAll(w);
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
        int inv = 0;
        foreach (var r in w.Regions)
        {
            r.RailTrack = 0;
            r.Markets[c.RailGoodId].Stock = 1e6; r.Markets[c.LocoGoodId].Stock = 1e6;
            if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count) { r.Pops[r.InvestorPopIndex].SetSavings(1e9); inv++; }
        }
        Assert.True(inv >= 3, $"前提：投資家のいる州 {inv}");
        Assert.True(Discovery.RailTransport(w.Discovered), "前提：機関車を発見済み");
        Assert.True(Transport.RailTarget(w) > 0, "前提：鉄道の目標が 0");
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
