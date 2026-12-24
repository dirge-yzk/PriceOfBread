using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2244) c347pg 成績表の人口の伸び＝総人口÷今持つ州の分母の和（開幕に自国だった州＝開幕の人口＋合流で増えた持ち込み・ほかの州＝今の持ち込み）。前の形(2235)＝総人口÷(開幕の人口−開幕の持ち込み＋今の持ち込み)は失った州と取り戻した州で外れた。
/// 期待は手の数か、構築直後の定義（伸び 1.0）から作る。開幕の控えと成績表の口は SelfPlayMatch の同じ関数（CaptureOpeningPopulation・PopGrowthOf）を本体と共有する。</summary>
public class PopGrowthStandingsTests
{
    static World Of(MultiNationSim sim, string name) => sim.Nations.First(n => n.World.SelfPower!.Name == name).World;
    static MultiNationSim Two(string a, string b) => new MultiNationSim([OpeningFixture.Named(a), OpeningFixture.Named(b)], seed: 83) { DiplomacyFrozen = true };
    static double Bag(World w) => w.Regions.Sum(r => r.AnnexBaggage);
    static void Scale(World w, double k) { foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size *= k; }

    // 純関数（手の数）
    [Fact]
    public void 分母が正なら総人口を分母で割る()
        => Assert.Equal(2.0, SelfPlayMatch.PopGrowthRatio(300, 150), 12);

    [Fact]
    public void 分母が尽きた国は0()
    {
        Assert.Equal(0.0, SelfPlayMatch.PopGrowthRatio(300, 0));
        Assert.Equal(0.0, SelfPlayMatch.PopGrowthRatio(300, 1e-12));
    }

    // 本物の世界のデータ（開幕の全ての国）
    [Fact]
    public void 開幕の直後は全ての国の伸びが1_英西葡仏は開幕の持ち込みが0でない()
    {
        var sim = new MultiNationSim(WorldData.Nations(), seed: 83) { DiplomacyFrozen = true };
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        foreach (var name in new[] { "イギリス", "スペイン", "ポルトガル", "フランス" })
        {
            Assert.Contains(Of(sim, name).Regions, r => open.Regions[r].Baggage > 1e-9);   // 開幕の持ち込みが 0 でない（前提）
            Assert.True(Bag(Of(sim, name)) > 1e-9);
        }
        foreach (var n in sim.Nations)
            Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(n.World, open), 12);
    }

    // 州の移し（Territory の本物の道）
    [Fact]
    public void 本土の州を1つ割譲された受け手は1のまま()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        var core = uk.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core);
        Territory.TransferRegion(uk, fr, core, Territory.Rehoming.Ceded);
        Assert.True(Bag(fr) > fr.Regions.Where(r => open.Regions.ContainsKey(r)).Sum(r => open.Regions[r].Baggage));                        // 持ち込みが増えた（前提）
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(fr, open), 12);
    }

    [Fact]
    public void 開幕の植民地を全て手放した国は残りの州だけで1()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        var cols = uk.Regions.Where(r => r.Tier == RegionTier.Colonial).ToList();
        Assert.NotEmpty(cols);
        foreach (var c in cols) Territory.TransferRegion(uk, fr, c, Territory.Rehoming.Seceded);   // 独立の道（持ち込みは 0 で移る）
        Assert.Equal(0.0, Bag(uk), 9);
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(uk, open), 9);
    }

    [Fact]
    public void 割譲を受けた後に全ての州の人口が2倍なら2()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        Territory.TransferRegion(uk, fr, uk.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core), Territory.Rehoming.Ceded);
        Scale(fr, 2.0);
        Assert.Equal(2.0, SelfPlayMatch.PopGrowthOf(fr, open), 9);              // 旧の式（分子から引く）では 2 にならない
    }

    [Fact]
    public void 割譲の無い国は人口が1_5倍なら1_5()
    {
        var sim = Two("イギリス", "フランス");
        var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        Scale(fr, 1.5);
        Assert.Equal(1.5, SelfPlayMatch.PopGrowthOf(fr, open), 9);
    }

    [Fact]
    public void 本土の州を1つ失った国は残りの州だけで1()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        Territory.TransferRegion(fr, uk, fr.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core), Territory.Rehoming.Ceded);
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(fr, open), 9);              // 旧の式は失った州の開幕の人口が分母に残り 1 未満
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(uk, open), 9);
    }

    [Fact]
    public void 開幕の植民地を手放して取り戻した国は1()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        var cols = uk.Regions.Where(r => r.Tier == RegionTier.Colonial).ToList();
        Assert.NotEmpty(cols);
        foreach (var c in cols) Territory.TransferRegion(uk, fr, c, Territory.Rehoming.Ceded);
        foreach (var c in cols) Territory.TransferRegion(fr, uk, c, Territory.Rehoming.Returned);   // 故地へ戻ると持ち込みは 0
        Assert.Equal(0.0, Bag(uk), 9);
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(uk, open), 9);              // 旧の式は持ち込みが 0 になって 1 より大きい
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(fr, open), 9);
    }

    [Fact]
    public void 本土の州を手放して取り戻した国は1()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        var core = fr.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core);
        Territory.TransferRegion(fr, uk, core, Territory.Rehoming.Ceded);
        Territory.TransferRegion(uk, fr, core, Territory.Rehoming.Returned);
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(fr, open), 9);
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(uk, open), 9);
    }

    [Fact]
    public void 本土の州を失った後に残りの州の人口が2倍なら2()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        Territory.TransferRegion(fr, uk, fr.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core), Territory.Rehoming.Ceded);
        Scale(fr, 2.0);
        Assert.Equal(2.0, SelfPlayMatch.PopGrowthOf(fr, open), 9);
    }

    [Fact]
    public void 自国の州への合流で増えた持ち込みは分母にも入る()
    {
        var sim = Two("イギリス", "フランス");
        var fr = Of(sim, "フランス");
        var open = SelfPlayMatch.CaptureOpeningPopulation(sim);
        var reg = fr.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core);
        reg.Pops[0].Size += 50; reg.AnnexBaggage += 50;                         // Simulation.cs の合流（same.AnnexBaggage += inP）と同じ記帳
        Assert.Equal(1.0, SelfPlayMatch.PopGrowthOf(fr, open), 9);
    }

    [Fact]
    public void 開幕の控えに無い国は0()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス");
        Assert.Equal(0.0, SelfPlayMatch.PopGrowthOf(uk, new SelfPlayMatch.OpeningPopulation()));
    }

    [Fact]
    public void 成績表の組み立ては旧の引き算の式を持たず共有の口を呼ぶ()
    {
        string src = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "SelfPlay.cs"));
        Assert.DoesNotContain("TotalPopulation - baggage", src);
        Assert.Contains("double growth = PopGrowthOf(w, opening);", src);
        int warm = src.IndexOf("sim.StartWarmup();", StringComparison.Ordinal), cap = src.IndexOf("CaptureOpeningPopulation(sim);", warm, StringComparison.Ordinal);
        Assert.True(warm > 0 && cap > warm);                                    // 控えは助走の後（開幕の人口の定義）
    }
}
