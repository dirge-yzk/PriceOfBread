using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1865) c256si 効く側を揃える線の番人。Politics.RegionAvgSuffrageInclusion（分離の圧と少数派の闘争が読む州の算入）は、
/// 州の兵でない POP の人口で重みを付けた InterestGroups.SuffrageInclusion の平均。植民地格の州は植民地参政権の段を読み（なし 0・自国民のみ 中核・全面 1）、
/// 移民原住民参政権を読まない。本国格と編入格の州は旧の式（Granted なら 1・そうでなければ兵でない POP の人口の重みの中核）とビットで同じ。
/// 盤面は試験の中で置き、期待は試験が POP から自分で組む（エンジンの関数を期待に使わない）。
/// 突然変異（measurements/m1865_20261214_mut_si.txt）：μ1 旧の定義へ戻す→G1・G3a・G3b 赤／μ2 兵を除かない→G1・G2 赤／μ3 植民地格も移民の法を読む→G1・G3a・G3b 赤。
/// </summary>
public class SuffrageInclusionAlignTests
{
    private static readonly MigrantNativeSuffrageLaw[] Migs = [MigrantNativeSuffrageLaw.None, MigrantNativeSuffrageLaw.Granted];
    private static readonly ColonialSuffrageLaw[] Cols = [ColonialSuffrageLaw.None, ColonialSuffrageLaw.OwnNationals, ColonialSuffrageLaw.Full];

    /// <summary>仏の開幕の Regions[1] に、中核の違う兵でない POP と、中核が平均から離れた兵の POP を置く。</summary>
    private static (World W, Region R) Board(RegionTier tier)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        var w = sim.World;
        Assert.True(w.Regions.Count >= 2, "前提が崩れた：州が 2 つ未満");
        var r = w.Regions[1];
        r.Tier = tier;
        var live = r.Pops.Where(p => p.Size > 1e-9).ToList();
        Assert.True(live.Count >= 3, $"前提が崩れた：州の POP が {live.Count}（3 つ以上が要る）");
        live[0].IsSoldier = true;   // 盤面：兵の POP を 1 つ置く（中核は兵でない平均から離す）
        int i = 0;
        foreach (var p in r.Pops) p.CoreEthnicShare = new Share(p.IsSoldier ? 0.95 : 0.1 + 0.2 * (i++ % 4));
        return (w, r);
    }

    private static double CoreAvgNonSoldier(Region r)
    {
        double core = 0, size = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier) { core += p.CoreEthnicShare.Value * p.Size; size += p.Size; }
        return core / size;
    }

    private static void BoardCounts(Region r)
    {
        var non = r.Pops.Where(p => !p.IsSoldier && p.Size > 1e-9).ToList();
        Assert.True(non.Count >= 2, $"前提が崩れた：兵でない POP が {non.Count}");
        Assert.True(r.Pops.Count(p => p.IsSoldier && p.Size > 1e-9) >= 1, "前提が崩れた：兵の POP が無い");
        Assert.True(non.Select(p => p.CoreEthnicShare.Value).Distinct().Count() >= 2, "前提が崩れた：中核の値が 1 種だけ");
        double avg = CoreAvgNonSoldier(r);
        Assert.True(avg > 0.05 && avg < 0.9, $"前提が崩れた：兵でない平均の中核 {avg} が 0・1 に近い（段の取り違えが値で分からない）");
        double all = 0, sz = 0; foreach (var p in r.Pops) { all += p.CoreEthnicShare.Value * p.Size; sz += p.Size; }
        Assert.True(Math.Abs(all / sz - avg) > 1e-6, "前提が崩れた：兵を入れても平均が同じ（兵の除き方が値で分からない）");
    }

    [Fact]
    public void G1_植民地格の州は植民地参政権の段を読み移民の法を読まない()
    {
        var (w, r) = Board(RegionTier.Colonial);
        BoardCounts(r);
        double avg = CoreAvgNonSoldier(r);
        int n = 0;
        foreach (var mig in Migs)
            foreach (var col in Cols)
            {
                w.MigrantNativeSuffrage = mig; w.ColonialSuffrage = col;
                double expect = col switch { ColonialSuffrageLaw.Full => 1.0, ColonialSuffrageLaw.OwnNationals => avg, _ => 0.0 };
                Assert.Equal(expect, Politics.RegionAvgSuffrageInclusion(w, r), 12);
                n++;
            }
        Assert.Equal(6, n);
    }

    [Fact]
    public void G2_本国格と編入格の州は旧の式とビットで同じ()
    {
        int n = 0;
        foreach (var tier in new[] { RegionTier.Core, RegionTier.Integrated })
        {
            var (w, r) = Board(tier);
            BoardCounts(r);
            foreach (var mig in Migs)
                foreach (var col in Cols)
                {
                    w.MigrantNativeSuffrage = mig; w.ColonialSuffrage = col;
                    double old = mig == MigrantNativeSuffrageLaw.Granted ? 1.0 : CoreAvgNonSoldier(r);   // 旧の式（試験が組む）
                    Assert.Equal(BitConverter.DoubleToInt64Bits(old), BitConverter.DoubleToInt64Bits(Politics.RegionAvgSuffrageInclusion(w, r)));
                    n++;
                }
        }
        Assert.Equal(12, n);
    }

    /// <summary>分離の圧と少数派の闘争の盤面：植民地格・文化と宗教が首都と違う・全ての POP の中核 0.4・庶民の闘争度 0.3・民族の項が立つ係数。</summary>
    private static (World W, Coefficients C, Region R, Region Cap) SecBoard(MigrantNativeSuffrageLaw mig, ColonialSuffrageLaw col)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        var w = sim.World; var c = w.Coef;
        Assert.True(w.Regions.Count >= 2, "前提が崩れた：州が 2 つ未満");
        var cap = w.Regions[0]; var r = w.Regions[1];
        r.Tier = RegionTier.Colonial;
        cap.Culture = "甲"; r.Culture = "乙"; cap.Religion = "子"; r.Religion = "丑";
        c.SecessionCultureAdditive = 0.6; c.MinorityMilitancy = 0.5; c.CultureSecessionWeight = 0.7; c.SecessionPressureScale = 1.5; c.ColonyPromotionMinPop = 50;
        w.EthnicEnabled = true;
        w.MigrantNativeSuffrage = mig; w.ColonialSuffrage = col;
        foreach (var p in r.Pops) { p.CoreEthnicShare = new Share(0.4); if (p.IsCommoner) p.Militancy = 0.3; }
        w.Tariff = 0.8;
        Assert.True(r.Pops.Count(p => !p.IsSoldier && p.Size > 1e-9) >= 1, "前提が崩れた：州に兵でない人が居ない");
        return (w, c, r, cap);
    }

    [Fact]
    public void G3a_植民地参政権を上げると植民地格の州の分離の圧が下がる()
    {
        int n = 0;
        foreach (var mig in Migs)
        {
            double P(ColonialSuffrageLaw col)
            {
                var (w, c, r, cap) = SecBoard(mig, col);
                return Politics.SecessionParts(w, c, r, cap, w.Tariff * 2 - 1, 0.3).Pressure;
            }
            double none = P(ColonialSuffrageLaw.None), own = P(ColonialSuffrageLaw.OwnNationals), full = P(ColonialSuffrageLaw.Full);
            Assert.True(none > 1e-9, $"前提が崩れた：植民地参政権なしの圧が 0（移民 {mig}）");
            Assert.True(none > own && own > full, $"圧が段で下がらない（移民 {mig}）：{none} {own} {full}");
            Assert.Equal(0.0, full);
            Assert.Equal(1.0 - 0.4, own / none, 12);   // 自国民のみ＝算入は中核 0.4・なし＝0
            n++;
        }
        Assert.Equal(2, n);
    }

    [Fact]
    public void G3b_植民地参政権を上げると植民地格の州の少数派の闘争の項が下がる()
    {
        int n = 0;
        foreach (var mig in Migs)
        {
            double M(ColonialSuffrageLaw col)
            {
                var (w, c, r, _) = SecBoard(mig, col);
                var p = r.Pops.First(q => !q.IsSoldier && q.Size > 1e-9);
                foreach (var rr in w.Regions) if (rr.Rule.Length == 4) rr.Rule[2] = 0;   // (1984) 喪失の項のうち外国の支配を 0・平時＝喪失の項＝少数派の項だけ
                Assert.False(w.AtWarNow);
                var terms = MilTerms.Of(w);
                Politics.Step(w, c);
                return terms[p].Loss;
            }
            double none = M(ColonialSuffrageLaw.None), full = M(ColonialSuffrageLaw.Full);
            Assert.True(none > 1e-9, $"前提が崩れた：植民地参政権なしの少数派の項が 0（移民 {mig}）");
            Assert.Equal(0.0, full);
            n++;
        }
        Assert.Equal(2, n);
    }
}
