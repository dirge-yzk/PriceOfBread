using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1492) c163rb2：勢力の変異の欄（Mutated・MutantName・LoyalistHeresyBoost）を消した後に残る式の機構の試験。
/// F1＝合流は同じ Bloc・同じ思想の運動どうしだけ（変異の条件を外した後の条件）。F2＝郷勇の量は重み×頭数×（思想の距離−床）で、増しの項は無い。
/// 盤面は試験の中で置く（英 41 を 20 四半期進めた世界に運動を置く／開幕の英の POP の思想を書き換える）。期待値は試験が盤面から自分で数える（係数はリテラル）。
/// 突然変異の表は measurements/m1492_20261201/mutation.txt（μ1＝合流の条件から Bloc を外す → F1 が赤・μ2＝郷勇を ×2 → F2 が赤）。</summary>
public class FactionResidualTests
{
    /// <summary>英の盤面と、合流の距離の内にある 2 州、どの観測の組にも無い思想（＝置いた運動だけが合流の相手になる）。</summary>
    private static (World w, Region ra, Region rb, int ideo) MergeBoard()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(20);
        var w = sim.World; var c = w.Coef;
        Assert.True(w.ParliamentEnabled, "前提が崩れた：Factions.Step が走らない世界");
        Assert.Equal(800.0, c.FactionMergeRangeKm);
        Region? ra = null, rb = null;
        for (int i = 0; i < w.Regions.Count && ra is null; i++)
            for (int j = i + 1; j < w.Regions.Count; j++)
            {
                var a = Climate.CityCoord(w.Regions[i].Name); var b = Climate.CityCoord(w.Regions[j].Name);
                if ((a.Lat == 0 && a.Lon == 0) || (b.Lat == 0 && b.Lon == 0)) continue;
                if (Geo.DistanceKm(a.Lat, a.Lon, b.Lat, b.Lon) > 800.0) continue;
                ra = w.Regions[i]; rb = w.Regions[j]; break;
            }
        Assert.True(ra is not null && rb is not null, "前提が崩れた：合流の距離の内にある 2 州が無い");
        var seen = FactionSnapshot.ComputeClusters(w, false, null).Select(o => o.Ideo).ToHashSet();
        int ideo = -1;
        for (int k = Ideologies.Count - 1; k >= 0; k--) if (!seen.Contains(k)) { ideo = k; break; }
        Assert.True(ideo >= 0, "前提が崩れた：観測の組に無い思想が無い");
        w.Factions.Clear(); w.PendingLog.Clear();
        return (w, ra!, rb!, ideo);
    }

    private static (FactionState big, FactionState small) Place(World w, Region ra, Region rb, int ideo, int blocSmall)
    {
        var big = new FactionState { Region = ra, Bloc = 2, Ideo = ideo, Size = 1000, FightHeads = 1000, AvgMilitancy = 0.5, Cohesion = 0.4 };
        var small = new FactionState { Region = rb, Bloc = blocSmall, Ideo = ideo, Size = 10, FightHeads = 10, AvgMilitancy = 0.5, Cohesion = 0.4 };
        w.Factions.Add(big); w.Factions.Add(small);
        return (big, small);
    }

    [Fact]
    public void F1_合流は同じBlocの運動どうしだけ()
    {
        // 対照：同じ Bloc・同じ思想・距離の内＝合流する（小さい側の結束が 0・ログ 1 行）。
        {
            var (w, ra, rb, ideo) = MergeBoard();
            var (big, small) = Place(w, ra, rb, ideo, blocSmall: 2);
            Factions.Step(w, w.Coef);
            Assert.DoesNotContain(small, w.Factions);   // (1727) c216mg 既定の旗 FactionMergeAbsorb＝1：吸われた側は外す（旧の規則は結束 0 で残した）
            Assert.True(big.Cohesion > 0);
            Assert.Equal(1, w.PendingLog.Count(l => l.Contains($"{Factions.DisplayName(small)}が{Factions.DisplayName(big)}に合流した")));   // 置いた 2 つの合流だけを数える（観測から立った運動どうしの合流は別の行）
        }
        // Bloc が違う＝合流しない（どちらの結束も残り、合流のログは無い）。
        foreach (int blocSmall in new[] { 0, 1 })
        {
            var (w, ra, rb, ideo) = MergeBoard();
            var (big, small) = Place(w, ra, rb, ideo, blocSmall);
            Factions.Step(w, w.Coef);
            Assert.True(small.Cohesion > 0, $"Bloc {blocSmall} の運動が Bloc 2 の運動に吸われた");
            Assert.True(big.Cohesion > 0);
            Assert.DoesNotContain(w.PendingLog, l => l.Contains("に合流した") && (l.Contains(Factions.DisplayName(small)) || l.Contains(Factions.DisplayName(big))));
        }
    }

    [Fact]
    public void F2_郷勇の量は重みと頭数と思想の距離だけで決まる()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World; var c = w.Coef;
        const int Trad = (int)Ideology.Traditionalism, Comm = (int)Ideology.Communism;
        double heads = 0;
        foreach (var p in w.AllPops())
        {
            int pb = p.Closed ? 0 : p.IsModernElite ? 1 : 2;
            if (pb >= 2 || p.IsSoldier) continue;
            Array.Clear(p.IdeologyShares); p.IdeologyShares[Trad] = 1.0;
            heads += p.Size;
        }
        Assert.True(heads > 0, "前提が崩れた：大衆でない POP が無い");
        var a = new double[Ideologies.Count]; a[Trad] = 1.0;
        var b = new double[Ideologies.Count]; b[Comm] = 1.0;
        var pa = Ideologies.IdealPoint(a); var pb2 = Ideologies.IdealPoint(b);
        double d2 = 0; for (int i = 0; i < 4; i++) d2 += (pa[i] - pb2[i]) * (pa[i] - pb2[i]);
        double dist = Math.Sqrt(d2);
        Assert.True(dist > 0.5, $"前提が崩れた：伝統派と共産主義の距離が床の内（{dist}）");
        double expected = 0.5 * heads * (dist - 0.5);   // LoyalistMilitiaWeight 0.5・LoyalistDistanceFloor 0.5 のリテラル
        var f = new FactionState { Region = w.Regions[0], Bloc = 2, Ideo = Comm, Size = 1.0, FightHeads = 1.0, AvgMilitancy = 1.0, Cohesion = 1.0 };
        double got = Politics.LoyalistMilitia(w, c, f);
        Assert.True(Math.Abs(got - expected) <= 1e-9 * expected, $"郷勇 {got:R} が期待値 {expected:R} と違う");
    }
}
