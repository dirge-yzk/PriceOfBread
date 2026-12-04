using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1612) 線 c185dq：Diplomacy.cs の高速化の残り 3 項（S06-090・S06-091・S05-071）の番人。結果は 1 ビットも変えない形。
/// 旧の形（2 回の走査・都度の Bracket・都度の AtWar）はエンジンに残さない＝期待は試験が盤面から旧の式で組む。</summary>
public class Dq1612FastPathTests
{
    private static MultiNationSim TwoNations()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        sim.Coef.WarDeclareTension = 1e9;
        sim.Run(20);
        return sim;
    }

    /// <summary>S06-090：戦死の母数（兵士の頭数）は旧の走査と同じ順の和でビットが同じ・兵士の減りは戦死の数に一致・貴族（将校）の層も減る。</summary>
    [Fact]
    public void 戦死の走査を1回にしても兵士の和と戦死の数が旧の式と同じ()
    {
        var sim = TwoNations();
        var c = sim.Coef; var w = sim.Nations[0].World; var p = w.SelfPower!;
        // 旧の形（2 回の走査）の期待を試験の中で組む
        double soldierOld = 0, nobOld = 0;
        foreach (var pop in w.AllPops()) { if (pop.IsSoldier) soldierOld += pop.Size; else if (pop.Closed) nobOld += pop.Size; }
        var soldiersOld = w.AllPops().Where(x => x.IsSoldier).ToList();
        var officersOld = w.AllPops().Where(x => !x.IsSoldier && x.Closed).ToList();
        Assert.True(soldierOld > 0 && nobOld > 0 && soldiersOld.Count > 1 && officersOld.Count > 0, "前提が崩れた：兵士か貴族の層が無い");
        double probedSoldier = double.NaN, probedForce = double.NaN;
        sim.Diplomacy.CasualtyProbe = (force, sp) => { probedForce = force; probedSoldier = sp; };
        double nobBefore = officersOld.Sum(x => x.Size), sBefore = soldiersOld.Sum(x => x.Size);
        p.WarExhaustion = 0;
        double ret = sim.Diplomacy.WarCasualties(p, c, p.Military);
        Assert.Equal(BitConverter.DoubleToInt64Bits(soldierOld), BitConverter.DoubleToInt64Bits(probedSoldier));
        double cas = Math.Min(probedForce, soldierOld * c.WarCasualtyCapPerMonth.Value);
        double sDrop = sBefore - soldiersOld.Sum(x => x.Size);
        Assert.True(cas > 0 && Math.Abs(sDrop - cas) <= 1e-9 * cas, $"兵士の減り {sDrop:G17} が戦死 {cas:G17} と違う");
        double nobDrop = nobBefore - officersOld.Sum(x => x.Size);
        Assert.True(nobDrop > 0 && Math.Abs(ret - (cas + nobDrop)) <= 1e-9 * ret, $"戻り値 {ret:G17} が 兵士+将校 {cas + nobDrop:G17} でない");
        // 兵士と貴族の層は排他（走査を 1 本にした分け方が旧と同じ）
        Assert.DoesNotContain(officersOld, x => x.IsSoldier);
    }

    private static bool AtWarOld(Diplomacy d, Power a, Power b) { foreach (var w in d.Wars) if ((w.A == a && w.B == b) || (w.A == b && w.B == a)) return true; return false; }

    /// <summary>S06-091・S05-071：DiplomacyAI の前提＝①束（ランク）は輪の間で動かない ②交戦中の組の集合は全ての組で旧の AtWar と同じ真偽。</summary>
    [Fact]
    public void 外交のAIの束は輪の間で動かず交戦の組の集合は旧の探索と同じ()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain(), NationConfig.Japan(), NationConfig.America()], seed: 1789);
        sim.Run(8);
        var d = sim.Diplomacy; var c = sim.Coef;
        var ai = typeof(Diplomacy).GetMethod("DiplomacyAI", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var keySet = typeof(Diplomacy).GetMethod("WarKeySet", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var key = typeof(Diplomacy).GetMethod("Key", BindingFlags.NonPublic | BindingFlags.Static)!;
        int checkedPairs = 0, withWar = 0;
        for (int q = 0; q < 6; q++)
        {
            sim.StepQuarter();
            var real = d.Powers.Where(x => x.Nation is not null).ToList();
            if (q == 2 && real.Count >= 2 && !AtWarOld(d, real[0], real[1])) d.Wars.Add(new War { A = real[0], B = real[1], Score = 0 });
            var before = d._rank.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList();
            ai.Invoke(d, [c]);
            var after = d._rank.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList();
            Assert.Equal(before, after);   // 束の入力＝RankOf は DiplomacyAI の間で動かない
            var set = (HashSet<long>)keySet.Invoke(d, null)!;
            foreach (var a in d.Powers) foreach (var b in d.Powers)
            {
                if (a == b) continue;
                bool fast = set.Contains((long)key.Invoke(null, [a, b])!);
                Assert.Equal(AtWarOld(d, a, b), fast);
                checkedPairs++; if (fast) withWar++;
            }
        }
        Assert.True(checkedPairs > 100 && withWar > 0, $"対照の件数が足りない（組 {checkedPairs}・交戦 {withWar}）");
    }
}
