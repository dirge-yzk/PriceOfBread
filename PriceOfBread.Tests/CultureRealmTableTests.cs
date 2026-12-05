using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1463) c158fe：CultureRealms.Table に焼いた〈文化の州の名簿〉と〈始めの持ち数〉の番人。
/// 期待は world.json（WorldData.Nations()）から、焼く前の生成の式（文化ごとに州を並びの順に集める・国×文化で州を数える）で試験が自分で作る＝焼いた表と出どころが別。
/// world.json の州の並び・文化の札・国の名を変えた時に赤になる＝表を焼き直す合図。</summary>
public class CultureRealmTableTests
{
    private static Dictionary<string, List<string>> RosterFromWorld()
    {
        var map = new Dictionary<string, List<string>>();
        foreach (var n in WorldData.Nations())
            foreach (var p in n.Provinces)
            {
                if (string.IsNullOrEmpty(p.Culture)) continue;
                if (!map.TryGetValue(p.Culture, out var list)) map[p.Culture] = list = [];
                list.Add(p.City);
            }
        return map;
    }

    [Fact]
    public void T1_焼いた名簿はworld_jsonの文化の州の並びと順まで一致する()
    {
        var roster = RosterFromWorld();
        int total = 0;
        foreach (var realm in CultureRealms.Table)
        {
            Assert.True(roster.TryGetValue(realm.Culture, out var want), $"文化 {realm.Culture} が world.json に無い");
            Assert.Equal(want!, realm.Cities);
            total += realm.Cities.Length;
        }
        Assert.True(total >= 20, $"対照：調べた州が少ない（{total}）");
    }

    [Fact]
    public void T2_焼いた始めの持ち数はworld_jsonの国と文化の州の数と一致する()
    {
        int rows = 0;
        foreach (var realm in CultureRealms.Table)
        {
            var want = new Dictionary<string, int>();
            foreach (var n in WorldData.Nations())
                foreach (var p in n.Provinces)
                    if (p.Culture == realm.Culture) want[n.Name] = want.GetValueOrDefault(n.Name) + 1;
            var got = new Dictionary<string, int>();
            foreach (var (nation, held) in realm.InitialHeld)
            {
                Assert.False(got.ContainsKey(nation), $"{realm.Culture}：{nation} の行が 2 つ在る");
                got[nation] = held;
            }
            Assert.Equal(want.Count, got.Count);
            foreach (var kv in want)
            {
                Assert.True(got.TryGetValue(kv.Key, out int held), $"{realm.Culture}：{kv.Key} の行が無い");
                Assert.Equal(kv.Value, held);
                rows++;
            }
        }
        Assert.True(rows >= 10, $"対照：調べた行が少ない（{rows}）");
    }

    [Fact]
    public void T3_規則の州の列は名簿と順まで一致し過半はnの半分足す1()
    {
        var roster = RosterFromWorld();
        foreach (var realm in CultureRealms.Table)
        {
            var want = roster[realm.Culture];
            var great = CultureRealms.Rules.Single(r => r.CultureOrigin == realm.Culture && r.NewName == realm.GreatName);
            var small = CultureRealms.Rules.Single(r => r.CultureOrigin == realm.Culture && r.NewName == realm.Name);
            Assert.Equal(want, great.RequiredAll);
            Assert.Equal(want, small.AnyOfSet!);
            Assert.Equal(want.Count / 2 + 1, small.AnyOfMin);
            Assert.Empty(small.RequiredAll);
        }
    }

    [Fact]
    public void T4_HasGainedは今の数が始めの数を超えた時だけ真()
    {
        string[] names = ["サルデーニャ＝ピエモンテ", "トスカーナ", "ジェノヴァ"];
        var sim = new MultiNationSim([.. WorldData.Nations().Where(n => names.Contains(n.Name))], 7UL, _ => new NullAgent());
        var sard = sim.Diplomacy.Powers.First(p => p.BaseName == "サルデーニャ＝ピエモンテ");
        var tusc = sim.Diplomacy.Powers.First(p => p.BaseName == "トスカーナ");
        int start = WorldData.Nations().First(n => n.Name == "サルデーニャ＝ピエモンテ").Provinces.Count(p => p.Culture == "イタリア");
        Assert.True(start >= 1, "盤面の前提＝始めにイタリアの州を持つ");
        Assert.False(CultureRealms.HasGained(sim.Diplomacy, sard, "イタリア"));   // 始めの数のまま＝増えていない
        var moved = tusc.Nation!.Regions.First(r => r.Name == "リヴォルノ");
        Territory.TransferRegion(tusc.Nation!, sard.Nation!, moved, Territory.Rehoming.Ceded);
        Assert.True(CultureRealms.HasGained(sim.Diplomacy, sard, "イタリア"));    // 始めの数＋1
        Assert.False(CultureRealms.HasGained(sim.Diplomacy, tusc, "イタリア"));   // 減った国は偽
    }

    [Fact]
    public void T5_Formationsの規則の州の名は全てworld_jsonの州()
    {
        var provinces = new HashSet<string>();
        foreach (var n in WorldData.Nations()) foreach (var p in n.Provinces) provinces.Add(p.City);
        int names = 0;
        foreach (var rule in Formations.Rules)
        {
            foreach (var name in rule.RequiredAll) { Assert.True(provinces.Contains(name), $"{rule.NewName}：RequiredAll の {name} が州に無い"); names++; }
            if (rule.AnyOfSet is null) continue;
            foreach (var name in rule.AnyOfSet) { Assert.True(provinces.Contains(name), $"{rule.NewName}：AnyOfSet の {name} が州に無い"); names++; }
        }
        Assert.True(names >= 200, $"対照：調べた名が少ない（{names}）");
    }
}
