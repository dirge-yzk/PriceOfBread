using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1442) 線 c155ri：旗 RailInfraViaTransport（EconomyStep の鉄道インフラ＝建設の ConsRail・ConsLoco と保守の線路と機関車を消し、
/// 線路と機関車の需要を Transport の敷きと TransportDecay の 1 本にする）の機構の番人。事前登録 measurements/m1442_20261128_prereg_ri.txt の T1〜T4。
/// 盤面は試験の中で置く（英の盤面 seed 41・本番の EconomyStep.Run と Transport.Step を通る）。期待は旗 0 の同じ盤面か、試験が置いた量から作る（エンジンの式を写さない）。
/// 線路と機関車は家計の財でも生産の投入でもない＝EconomyStep の後の州の LastDemand はその月の EconomyStep の需要だけ。
/// </summary>
public class RailInfraTransportTests
{
    static World Board(double flag, bool locoKnown, System.Action<Coefficients>? set = null)
    {
        var sc = NationConfig.Britain().ToScenario(41, sharedWorld: true);
        var co = new Coefficients { RailInfraViaTransport = flag };
        set?.Invoke(co);
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, co);
        var w = new Simulation(sc, new NullAgent()).World;
        w.Discovered[Discovery.LocomotiveRow] = locoKnown;
        foreach (var r in w.Regions) r.Discovered = w.Discovered;   // 月の頭（Simulation の州の設定）と同じ＝国の配列への参照
        return w;
    }

    static void RunAll(World w) { foreach (var r in w.Regions) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w); }

    static double RailLocoDemand(Region r) => r.Markets[Catalog.RailId].LastDemand + r.Markets[Catalog.LocomotiveId].LastDemand;

    /// <summary>旗 1 の盤面で全ての州の線路と機関車の需要が 0、旗 0 の同じ盤面で線路と機関車の需要のある州が min 以上。</summary>
    static void AssertZeroOnOne(System.Action<Coefficients>? set, int min, string what)
    {
        var off = Board(0.0, true, set); var on = Board(1.0, true, set);
        RunAll(off); RunAll(on);
        int offPos = 0;
        for (int i = 0; i < on.Regions.Count; i++)
        {
            var a = off.Regions[i]; var b = on.Regions[i];
            Assert.Equal(a.Name, b.Name);
            if (RailLocoDemand(a) > 0) offPos++;
            Assert.True(b.Markets[Catalog.RailId].LastDemand == 0.0, $"{what}：旗 1 で {b.Name} の線路の需要 {b.Markets[Catalog.RailId].LastDemand:R}");
            Assert.True(b.Markets[Catalog.LocomotiveId].LastDemand == 0.0, $"{what}：旗 1 で {b.Name} の機関車の需要 {b.Markets[Catalog.LocomotiveId].LastDemand:R}");
        }
        Assert.True(offPos >= min, $"{what}：前提＝旗 0 で線路と機関車の需要のある州 {offPos}（{min} 以上）");
    }

    [Fact]
    public void T1a_旗1は建設と保守のある州で線路と機関車の需要が0_旗0は正()
        => AssertZeroOnOne(null, 3, "既定の盤面");

    [Fact]
    public void T1b_保守0の盤面で建設の線路と機関車の需要が旗1で0_旗0は正()
        => AssertZeroOnOne(c => c.InfraMaintRate = 0, 1, "InfraMaintRate 0");

    [Fact]
    public void T1c_建設0の盤面で保守の線路と機関車の需要が旗1で0_旗0は正()
        => AssertZeroOnOne(c => c.IndInvestmentSpeed = 0, 1, "IndInvestmentSpeed 0");

    [Fact]
    public void T2_機関車の発見の前は旗1で線路と機関車の消費が0_旗0は正()
    {
        double sumOff = 0, sumOn = 0;
        foreach (double flag in new[] { 0.0, 1.0 })
        {
            var w = Board(flag, false);
            Assert.False(Discovery.RailTransport(w.Discovered), "前提：機関車が未発見");
            RunAll(w);
            Transport.Step(w, w.Coef);
            double s = 0;
            foreach (var r in w.Regions) s += RailLocoDemand(r);
            if (flag > 0) sumOn = s; else sumOff = s;
        }
        Assert.True(sumOff > 0, $"前提：旗 0 の発見の前の線路と機関車の需要の和 {sumOff:R}（ConsRail に発見の門が無い）");
        Assert.Equal(0.0, sumOn);
    }

    [Fact]
    public void T3_旗1でもneedが在庫を超える州でTransportが線路を買いRailTrackが増える()
    {
        var w = Board(1.0, true);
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
        Assert.True(track > 0, $"旗 1：Transport.Step の後の RailTrack の和 {track:R}");
        Assert.True(grown >= 3, $"旗 1：RailTrack が増えた州 {grown}");
        Assert.True(stock1 < stock0, $"旗 1：線路の在庫が減っていない（{stock0:R}→{stock1:R}）");
    }

    [Fact]
    public void T4_予算で縛られた盤面で旗1は線路と機関車の分の予算が他の財の需要へ回る()
    {
        System.Action<Coefficients> set = c => { c.InfraMaintRate = 0; c.IndInvestmentSpeed *= 1e6; };
        var off = Board(0.0, true, set); var on = Board(1.0, true, set);
        RunAll(off); RunAll(on);
        int more = 0, seen = 0;
        for (int i = 0; i < on.Regions.Count; i++)
        {
            var a = off.Regions[i]; var b = on.Regions[i];
            if (b.InvestorPopIndex < 0) continue;
            double s0 = 0, s1 = 0;
            for (int g = 0; g < a.Markets.Length; g++)
            {
                if (g == Catalog.RailId || g == Catalog.LocomotiveId) continue;
                s0 += a.Markets[g].LastDemand; s1 += b.Markets[g].LastDemand;
            }
            seen++;
            Assert.True(s1 >= s0 - 1e-9 * System.Math.Max(1.0, System.Math.Abs(s0)), $"{b.Name}：旗 1 の他の財の需要の和 {s1:R} ＜ 旗 0 の {s0:R}");
            if (s1 > s0 * (1 + 1e-12)) more++;
        }
        Assert.True(seen >= 3, $"前提：投資家のいる州 {seen}");
        Assert.True(more >= 3, $"旗 1 で他の財の需要が増えた州 {more}（3 以上）");
    }
}
