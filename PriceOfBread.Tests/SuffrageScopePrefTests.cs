using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1857) 参政権の範囲の 2 法（植民地参政権・移民原住民参政権）の好み＝〈1 段で算入される人の闘争の圧〉−〈声が薄まる損〉と、AI の目標。
/// 盤面は試験の中で置く（仏を 6 か月温めた世界の州の格・中核度・闘争度を書き換える）。期待値は向きと手の算術（声は普通選挙で 1＝FranchiseVoice を呼ばない）。
/// 事前登録 measurements/m1857_20261214_prereg_su.txt・突然変異 measurements/m1857_20261214_mutations/。</summary>
public class SuffrageScopePrefTests
{
    private static World Board(Suffrage s)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        sim.Run(6);
        var w = sim.World;
        w.Suffrage = s;
        w.ColonialSuffrage = ColonialSuffrageLaw.None;
        w.MigrantNativeSuffrage = MigrantNativeSuffrageLaw.None;
        foreach (var r in w.Regions) { r.Tier = RegionTier.Core; foreach (var p in r.Pops) { p.CoreEthnicShare = new Share(1.0); p.Militancy = 0; } }
        return w;
    }

    /// <summary>首都を除き、人口の多い順の州。</summary>
    private static List<Region> Others(World w) => w.Regions.Skip(1).Where(r => r.Pops.Any(p => p.Size > 1e-9)).OrderByDescending(r => r.SumPopulation()).ToList();

    private static double PrefOf(World w, PolicyAxis a, int bloc, bool increasing = true)
    {
        var e = PolicyPreferences.Build(w);
        return PolicyPreferences.Pref(a, bloc, e, w, increasing);
    }

    /// <summary>scope の州の大衆の闘争度を x、他の州の大衆の闘争度を大衆の平均が一定（0.3）になる値に置く。</summary>
    private static void ShiftMassMilitancy(World w, HashSet<Region> scope, double x, Func<Pop, bool> inScope)
    {
        double sIn = 0, sOut = 0;
        foreach (var (r, p) in w.AllPopsWithRegion()) if (Politics.IsMassPop(p)) { if (scope.Contains(r) && inScope(p)) sIn += p.Size; else sOut += p.Size; }
        Assert.True(sIn > 0 && sOut > 0, "前提：範囲の内と外に大衆がいる");
        double outMil = (0.3 * (sIn + sOut) - sIn * x) / sOut;
        Assert.True(outMil >= 0 && outMil <= 1, $"前提：外の闘争度 {outMil} が 0〜1");
        foreach (var (r, p) in w.AllPopsWithRegion())
            p.Militancy = !Politics.IsMassPop(p) ? 0 : scope.Contains(r) && inScope(p) ? x : outMil;
    }

    private static readonly double[] Xs = [0.05, 0.15, 0.25, 0.35];

    [Fact]
    public void G1_植民地の除かれた人の闘争度を上げると植民地参政権を上げる好みが増える_大衆の平均は一定()
    {
        var w = Board(Suffrage.Universal);
        var colony = Others(w)[0]; colony.Tier = RegionTier.Colonial;
        var scope = new HashSet<Region> { colony };
        double prev = double.NegativeInfinity, mass0 = double.NaN;
        foreach (double x in Xs)
        {
            ShiftMassMilitancy(w, scope, x, _ => true);
            double mm = Politics.AvgMassMilitancy(w);
            if (double.IsNaN(mass0)) mass0 = mm; else Assert.True(Math.Abs(mm - mass0) < 1e-12, $"前提：大衆の平均の闘争度が一定（{mm} と {mass0}）");
            double pref = PrefOf(w, PolicyAxis.ColonialSuffrage, 0);
            Assert.True(double.IsFinite(pref));
            Assert.True(pref > prev + 1e-6, $"x={x}：好み {pref} が前の {prev} より増えない");
            prev = pref;
        }
    }

    [Fact]
    public void G2_除かれた人口を増やすと植民地参政権のtradの好みが下がる_手の算術()
    {
        var w = Board(Suffrage.Universal);
        var others = Others(w);
        Assert.True(others.Count >= 3, "前提：首都の外に 3 州");
        double prev = double.PositiveInfinity;
        for (int k = 1; k <= 3; k++)
        {
            others[k - 1].Tier = RegionTier.Colonial;
            double pref = PrefOf(w, PolicyAxis.ColonialSuffrage, 0);
            // 手の算術：普通選挙では声＝1。なし→自国民の 1 段で加わる＝植民地の POP×中核度（1）。今の声＝本国の全 POP（植民地はなし＝0）。闘争度 0＝脅し 0。
            double added = 0, now = 0;
            foreach (var r in w.Regions) foreach (var p in r.Pops) { if (r.Tier == RegionTier.Colonial) added += p.Size; else now += p.Size; }
            Assert.True(added > 0 && now > 0);
            Assert.True(Math.Abs(pref - (-added / now)) < 1e-9, $"k={k}：好み {pref}・手の算術 {-added / now}");
            Assert.True(pref < prev - 1e-6, $"k={k}：好み {pref} が前の {prev} より下がらない");
            prev = pref;
        }
        Assert.True(PrefOf(w, PolicyAxis.ColonialSuffrage, 2) > 0, "大衆は加わる人の割合で上げる側");
    }

    [Fact]
    public void G3_移民原住民参政権も本国格の非中核の州で同じ型()
    {
        // (a) 闘争の圧：非中核の州の大衆へ闘争度を寄せると好みが増える
        var w = Board(Suffrage.Universal);
        var region = Others(w)[0];
        foreach (var p in region.Pops) p.CoreEthnicShare = new Share(0.5);
        var scope = new HashSet<Region> { region };
        double prev = double.NegativeInfinity;
        foreach (double x in Xs)
        {
            ShiftMassMilitancy(w, scope, x, _ => true);
            double pref = PrefOf(w, PolicyAxis.MigrantNativeSuffrage, 0);
            Assert.True(pref > prev + 1e-6, $"x={x}：移民の好み {pref} が前の {prev} より増えない");
            prev = pref;
        }
        // (b) 損：非中核の州を 1・2・3 州と増やすと trad の好みが下がる（手の算術：加わる＝Σ非中核 Size×0.5・今の声＝Σ中核 Size＋Σ非中核 Size×0.5）
        var w2 = Board(Suffrage.Universal);
        var others = Others(w2);
        double prev2 = double.PositiveInfinity;
        for (int k = 1; k <= 3; k++)
        {
            foreach (var p in others[k - 1].Pops) p.CoreEthnicShare = new Share(0.5);
            double pref = PrefOf(w2, PolicyAxis.MigrantNativeSuffrage, 0);
            double added = 0, now = 0;
            foreach (var r in w2.Regions) foreach (var p in r.Pops) { double c = p.CoreEthnicShare.Value; now += p.Size * c; added += p.Size * (1 - c); }
            Assert.True(added > 0);
            Assert.True(Math.Abs(pref - (-added / now)) < 1e-9, $"k={k}：移民の好み {pref}・手の算術 {-added / now}");
            Assert.True(pref < prev2 - 1e-6, $"k={k}：移民の好み {pref} が前の {prev2} より下がらない");
            prev2 = pref;
        }
    }

    /// <summary>制限選挙（大衆は声なし）。範囲の州の大衆は中核＝1 段で算入・エリートは非中核＝算入されない（加わる声 0）にして闘争度を高く＝正味が正。
    /// 逆（大衆は中核でない・エリートが中核・闘争度 0）＝声だけが加わる＝正味が負。</summary>
    private static World AiBoard(bool colonial, bool positive)
    {
        var w = Board(Suffrage.Census);
        var region = Others(w)[0];
        if (colonial) region.Tier = RegionTier.Colonial;
        foreach (var p in region.Pops)
        {
            bool mass = Politics.IsMassPop(p);
            // 植民地：なし→自国民 の Δ算入＝中核度。移民：なし→あり の Δ算入＝1−中核度。
            bool admit = positive ? mass : !mass;
            double core = colonial ? (admit ? 1.0 : 0.0) : (admit ? 0.0 : 1.0);
            p.CoreEthnicShare = new Share(core);
            p.Militancy = positive && mass ? 1.0 : 0.0;
        }
        return w;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void G4_AIは好みの正味が正なら目標を1段上げ_負なら上げない(bool colonial)
    {
        var axis = colonial ? PolicyAxis.ColonialSuffrage : PolicyAxis.MigrantNativeSuffrage;
        foreach (bool positive in new[] { true, false })
        {
            var w = AiBoard(colonial, positive);
            Assert.True(w.PoliticalLockEnabled, "前提：政治の錠");
            double net = PolicyPreferences.NetSupport(w, axis, true, PolicyPreferences.Build(w));
            if (positive) Assert.True(net > 0, $"前提：正の盤面の正味 {net}"); else Assert.True(net <= 0, $"前提：負の盤面の正味 {net}");
            var p = w.Policy;
            p.ColonialSuffrage = w.ColonialSuffrage; p.MigrantNativeSuffrage = w.MigrantNativeSuffrage;
            UtilityAgent.GateAllLawTargets(w, p);
            int got = colonial ? (int)p.ColonialSuffrage : (int)p.MigrantNativeSuffrage;
            Assert.Equal(positive ? 1 : 0, got);
        }
    }

    [Fact]
    public void 端_範囲に人がいなければ3陣営とも0_上端の段でも0()
    {
        var w = Board(Suffrage.Universal);
        for (int b = 0; b < PolicyPreferences.BlocCount; b++)
        {
            Assert.Equal(0.0, PrefOf(w, PolicyAxis.ColonialSuffrage, b));   // 植民地格の州なし
            Assert.Equal(0.0, PrefOf(w, PolicyAxis.MigrantNativeSuffrage, b));   // 全員が中核
        }
        var colony = Others(w)[0]; colony.Tier = RegionTier.Colonial;
        foreach (var p in colony.Pops) p.CoreEthnicShare = new Share(0.5);
        w.ColonialSuffrage = ColonialSuffrageLaw.Full;
        for (int b = 0; b < PolicyPreferences.BlocCount; b++) Assert.Equal(0.0, PrefOf(w, PolicyAxis.ColonialSuffrage, b));
        Assert.True(PrefOf(w, PolicyAxis.ColonialSuffrage, 0, increasing: false) < 0, "後退（全面→自国民）は 1 段下から読む＝自国民→全面の損で trad は負");
    }
}
