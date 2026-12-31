using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1877) c259cs 参政権の範囲の 2 法の好みの脅し＝その 1 段が取り除く少数派の闘争の目標（Politics.MinorityMilitancyDrive の州の大衆の人口加重の平均×Δ州の算入）。
/// 今ある闘争度は読まない（法が上がると少数派の項が消えて闘争度が下がり、脅しが下がって下げに傾く輪＝読み r347 を断つ）。
/// 盤面は試験の中で置く（仏を 6 か月温めた世界の州の格・中核の割合・闘争度を書き換える）。期待値は試験の中で係数と中核の割合から組む。
/// 事前登録 measurements/m1877_20261214_prereg_cs.txt・突然変異 measurements/m1877_20261214/mutations/。</summary>
public class ColonialSuffrageThreatTests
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

    private static List<Region> Others(World w) => w.Regions.Skip(1).Where(r => r.Pops.Any(p => p.Size > 1e-9)).OrderByDescending(r => r.SumPopulation()).ToList();

    /// <summary>植民地格の州 1 つと本国格の非中核の州 1 つ（POP ごとに中核の割合を違え、兵の POP を 1 つずつ置く）。</summary>
    private static World Mixed(out Region colony, out Region home)
    {
        var w = Board(Suffrage.Census);
        var others = Others(w);
        colony = others[0]; home = others[1];
        colony.Tier = RegionTier.Colonial;
        foreach (var rg in new[] { colony, home })
        {
            int i = 0;
            foreach (var p in rg.Pops) { p.CoreEthnicShare = new Share((i % 3) switch { 0 => 0.15, 1 => 0.55, _ => 0.9 }); i++; }
            rg.Pops.Where(p => p.Size > 1e-9).OrderByDescending(p => p.Size).Skip(1).First().IsSoldier = true;
        }
        return w;
    }

    private static void SetMilitancy(World w, double x) { foreach (var (_, p) in w.AllPopsWithRegion()) p.Militancy = x; }

    /// <summary>試験の中で組む州の算入の平均（兵でない POP の人口加重・人がいなければ 1）と兵でない人口。</summary>
    private static (double Avg, double Size) Incl(Region r, ColonialSuffrageLaw col, MigrantNativeSuffrageLaw mig)
    {
        double inc = 0, size = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier) { inc += InterestGroups.SuffrageInclusion(r, p, col, mig) * p.Size; size += p.Size; }
        return (size > 1e-9 ? inc / size : 1.0, size);
    }

    /// <summary>試験の中で組む州の重み：fn を州の大衆（閉じていない・兵でない POP）の人口で平均。</summary>
    private static double RegionAvg(Region r, Func<Pop, double> fn)
    {
        double m = 0, size = 0;
        foreach (var p in r.Pops) if (!p.Closed && !p.IsSoldier) { m += fn(p) * p.Size; size += p.Size; }
        return size > 1e-9 ? m / size : 0;
    }

    /// <summary>試験の中で組む脅し（3 段）：SuffrageConcession×Σ州 重み×Δ算入×兵でない人口÷総人口。</summary>
    private static double[] BuiltThreat(World w, Func<Pop, double> fn)
    {
        var mig = w.MigrantNativeSuffrage; var col = w.ColonialSuffrage;
        double popAll = 0; foreach (var (_, p) in w.AllPopsWithRegion()) popAll += p.Size;
        var th = new double[3];
        foreach (var r in w.Regions)
        {
            double m = RegionAvg(r, fn);
            if (r.Tier == RegionTier.Colonial)
            {
                var a0 = Incl(r, ColonialSuffrageLaw.None, mig); var a1 = Incl(r, ColonialSuffrageLaw.OwnNationals, mig); var a2 = Incl(r, ColonialSuffrageLaw.Full, mig);
                th[0] += m * (a1.Avg - a0.Avg) * a0.Size; th[1] += m * (a2.Avg - a1.Avg) * a0.Size;
            }
            else
            {
                var b0 = Incl(r, col, MigrantNativeSuffrageLaw.None); var b1 = Incl(r, col, MigrantNativeSuffrageLaw.Granted);
                th[2] += m * (b1.Avg - b0.Avg) * b0.Size;
            }
        }
        for (int k = 0; k < 3; k++) th[k] = w.Coef.SuffrageConcession * th[k] / popAll;
        return th;
    }

    [Fact]
    public void G1_今の闘争度を大きく変えても脅しはビットで同じ()
    {
        var w = Mixed(out _, out _);
        SetMilitancy(w, 0.05);
        var t1 = PolicyPreferences.ScopeCell.Compute(w);
        var old1 = BuiltThreat(w, p => p.Militancy);
        SetMilitancy(w, 0.9);
        var t2 = PolicyPreferences.ScopeCell.Compute(w);
        var old2 = BuiltThreat(w, p => p.Militancy);
        for (int k = 0; k < 3; k++)
        {
            Assert.True(t1[k].Threat > 0, $"前提：段 {k} の脅し {t1[k].Threat} が正");
            Assert.True(Math.Abs(old2[k] - old1[k]) > 0.1 * old1[k], $"前提：旧の形（今の闘争度）なら段 {k} の脅しが違う（{old1[k]}・{old2[k]}）");
            Assert.Equal(BitConverter.DoubleToInt64Bits(t1[k].Threat), BitConverter.DoubleToInt64Bits(t2[k].Threat));
        }
    }

    [Fact]
    public void G2_脅しは試験の中で組んだ少数派の闘争の駆動の州の平均と一致()
    {
        var w = Mixed(out _, out _);
        SetMilitancy(w, 0.4);
        var c = w.Coef;
        Assert.True(c.MinorityMilitancy > 0 && c.SuffrageConcession > 0, "前提：係数が正");
        var t = PolicyPreferences.ScopeCell.Compute(w);
        var e = BuiltThreat(w, p => c.MinorityMilitancy * (1.0 - p.CoreEthnicShare.Value));
        for (int k = 0; k < 3; k++)
        {
            Assert.True(e[k] > 0, $"前提：段 {k} の組んだ脅し {e[k]} が正");
            Assert.True(Math.Abs(t[k].Threat - e[k]) <= 1e-12 * e[k], $"段 {k} の脅し：{t[k].Threat}・組んだ値 {e[k]}");
        }
        // 端：民族の効きの無い世界では駆動 0＝脅し 0（闘争度の目標の少数派の項が 0 の世界と揃う）
        w.EthnicEnabled = false;
        var z = PolicyPreferences.ScopeCell.Compute(w);
        for (int k = 0; k < 3; k++) Assert.Equal(0.0, z[k].Threat);
    }

    [Fact]
    public void G3_闘争度の目標の少数派の項は同じ口を通る()
    {
        var w = Mixed(out var colony, out var home);
        var c = w.Coef;
        w.ColonialSuffrage = ColonialSuffrageLaw.OwnNationals;
        var core0 = new Dictionary<Pop, double>();
        foreach (var (_, p) in w.AllPopsWithRegion()) core0[p] = p.CoreEthnicShare.Value;
        var incl0 = w.Regions.ToDictionary(r => r, r => Politics.RegionAvgSuffrageInclusion(w, r));
        foreach (var rr in w.Regions) if (rr.Rule.Length == 4) rr.Rule[2] = 0;   // (1984) 喪失の項のうち外国の支配を 0・平時＝喪失の項＝少数派の項だけ（0.0 を足してもビットは同じ）
        Assert.False(w.AtWarNow);
        var terms = MilTerms.Of(w);
        Politics.Step(w, c);
        int positive = 0, seen = 0;
        foreach (var r in new[] { colony, home })
        {
            double left = 1.0 - Math.Clamp(incl0[r], 0.0, 1.0);
            foreach (var p in r.Pops)
            {
                Assert.Equal(core0[p], p.CoreEthnicShare.Value);   // 前提：中核の割合は 1 四半期の政治で書かれない
                double drive = Politics.MinorityMilitancyDrive(w, c, p);
                Assert.Equal(c.MinorityMilitancy * (1.0 - core0[p]), drive, 15);   // 口の値は試験の中で組んだ値
                Assert.Equal(BitConverter.DoubleToInt64Bits(drive * left), BitConverter.DoubleToInt64Bits(terms[p].Loss));
                seen++; if (terms[p].Loss > 0) positive++;
            }
        }
        Assert.True(seen >= 4 && positive >= 2, $"対照：見た POP {seen}・少数派の項が正の POP {positive}");
    }

    [Fact]
    public void G4_段を自国民のみから全面へ動かしても上げの正味の符号は同じ()
    {
        var w = Board(Suffrage.Census);
        var c = w.Coef;
        var colony = Others(w)[0]; colony.Tier = RegionTier.Colonial;
        foreach (var p in colony.Pops) p.CoreEthnicShare = new Share(0.5);
        c.MinorityMilitancy = 1.0; c.SuffrageConcession = 10.0;   // 盤面：脅しが声の薄まる損より大きい国（自国民のみの段で上げの正味が正）
        // 闘争度は少数派の項だけ＝段 law の目標（駆動×州の算入の残り）に置く（法が闘争度を動かす道だけを盤面に写す）
        void Settle(ColonialSuffrageLaw law)
        {
            w.ColonialSuffrage = law;
            foreach (var r in w.Regions)
            {
                double left = 1.0 - Math.Clamp(Politics.RegionAvgSuffrageInclusion(w, r), 0.0, 1.0);
                foreach (var p in r.Pops) p.Militancy = Politics.MinorityMilitancyDrive(w, c, p) * left;
            }
        }
        Settle(ColonialSuffrageLaw.OwnNationals);
        Assert.True(colony.Pops.Any(p => p.Militancy > 0.01), "前提：自国民のみの段で植民地の少数派の闘争が正");
        double upAtOwn = PolicyPreferences.NetSupport(w, PolicyAxis.ColonialSuffrage, true, PolicyPreferences.Build(w));
        Settle(ColonialSuffrageLaw.Full);
        Assert.True(colony.Pops.All(p => p.Militancy == 0), "前提：全面の段で植民地の少数派の闘争が 0");
        double downAtFull = PolicyPreferences.NetSupport(w, PolicyAxis.ColonialSuffrage, false, PolicyPreferences.Build(w));
        Assert.True(upAtOwn > 0, $"前提：自国民のみ→全面 の上げの正味 {upAtOwn} が正");
        Assert.True(downAtFull < 0, $"全面の段の下げの正味 {downAtFull} が負（上げの符号が段で変わらない）・上げの正味 {upAtOwn}");
    }
}
