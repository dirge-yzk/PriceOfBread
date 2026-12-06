using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1654) c196dr 旗 DiscoveredFollowsOwner：持ち主が変わる口（<see cref="Territory.Adopt"/>）で州の解禁の表（Region.Discovered）を受け手の国の配列へ向け直す。
/// 盤面は試験の中で置く（英仏 2 国・全ての州を自国の配列へ向けた後＝月の決算の後と同じ）。事前登録 measurements/m1654_20261206_prereg_dr.txt [7]。
/// T1〜T3＝旗 1 の働き（割譲・返還・植民）・T0＝旗 0 で T1 の条件が破れる記録の番人・T4＝分離（to＝null）は触れない境界・W1＝持ち主を書く口の走査の番人。
/// </summary>
public class DiscoveredFollowsOwnerTests
{
    static (MultiNationSim Sim, World Uk, World Fr) Setup(double flag)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations)
        {
            n.World.Coef.DiscoveredFollowsOwner = flag;
            foreach (var r in n.World.Regions) r.Discovered = n.World.Discovered;   // 月の決算の後と同じ＝全ての州が自国の配列
        }
        Assert.Null(StaleReaders(sim));
        return (sim, sim.Nations[0].World, sim.Nations[1].World);
    }

    static Region Pick(World w) => w.Regions.Where(x => x.Id != 0 && x.Tier == RegionTier.Core).First();

    static Region Colony(World w) => Simulation.PromoteColonyToRegion(w, w.Coef, new Colony { Name = "試験の植民地", Resources = [], PopSize = 10, Population = 1.0 }, RegionTier.Colonial);

    static int[] Flags(bool[]? f) => f is null ? [] : Enumerable.Range(0, f.Length).Where(i => f[i]).ToArray();

    /// <summary>(1659) 印の述語の試験の側の写し（エンジンの MultiNationSim.DiscStaleReaders は (1659) c197ds で消した・式は消した物と同じ）：
    /// 州の解禁の表が他の生きた国の配列を指すなら、その州を持つ国と指される国の両方。二つの国が同じ配列を持つ時も両方。印が無ければ null。</summary>
    internal static bool[]? StaleReaders(MultiNationSim sim)
    {
        int n = sim.Nations.Count;
        var owner = new Dictionary<bool[], int>(n, ReferenceEqualityComparer.Instance);
        bool[]? flag = null;
        for (int i = 0; i < n; i++)
        {
            var k = sim.Nations[i].World.Discovered;
            if (owner.TryGetValue(k, out int i0)) { flag ??= new bool[n]; flag[i] = true; flag[i0] = true; }
            else owner.Add(k, i);
        }
        for (int j = 0; j < n; j++)
        {
            var w = sim.Nations[j].World;
            foreach (var r in w.Regions)
            {
                var k = r.Discovered;
                if (k is null || ReferenceEquals(k, w.Discovered) || !owner.TryGetValue(k, out int i0)) continue;   // 自国・null・消えた国の配列
                flag ??= new bool[n]; flag[j] = true; flag[i0] = true;
            }
        }
        return flag;
    }

    [Fact]
    public void T1_旗1の割譲の直後に州の表は受け手の配列を指し印が無い()
    {
        var (sim, uk, fr) = Setup(1);
        var r = Pick(uk);
        Assert.Same(uk.Discovered, r.Discovered);
        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
        Assert.Contains(r, fr.Regions);
        Assert.Same(fr.Discovered, r.Discovered);
        Assert.Null(StaleReaders(sim));
    }

    [Fact]
    public void T2_旗1の返還の直後に州の表は受け手の配列を指し印が無い()
    {
        var (sim, uk, fr) = Setup(1);
        var r = Pick(fr);
        Territory.TransferRegion(fr, uk, r, Territory.Rehoming.Returned);
        Assert.Contains(r, uk.Regions);
        Assert.Same(uk.Discovered, r.Discovered);
        Assert.Null(StaleReaders(sim));
    }

    [Fact]
    public void T3_旗1の植民の州は作った時から国の配列を指す()
    {
        var (sim, uk, _) = Setup(1);
        var reg = Colony(uk);
        Assert.Contains(reg, uk.Regions);
        Assert.Same(uk.Discovered, reg.Discovered);
        Assert.Null(StaleReaders(sim));
    }

    /// <summary>旗 0（今の道）：割譲の直後は前の持ち主の配列を指したまま＝両方の国に印・植民の州は null＝T1 と T3 の条件が旗 0 で破れる。</summary>
    [Fact]
    public void T0_旗0の割譲は前の持ち主の配列を指したまま印が付き植民の州はnull()
    {
        var (sim, uk, fr) = Setup(0);
        var r = Pick(uk);
        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
        Assert.Contains(r, fr.Regions);
        Assert.Same(uk.Discovered, r.Discovered);
        Assert.Equal(new[] { 0, 1 }, Flags(StaleReaders(sim)));
        var reg = Colony(uk);
        Assert.Null(reg.Discovered);
    }

    /// <summary>境界：旗 1 でも分離（to＝null）は Adopt を通らない＝州の表に触れない（建国の向けは MultiNationSim の分離の建国が持つ）。</summary>
    [Fact]
    public void T4_旗1でも分離は州の表に触れない()
    {
        var (_, uk, _) = Setup(1);
        var r = Pick(uk);
        Territory.TransferRegion(uk, null, r, Territory.Rehoming.Seceded);
        Assert.DoesNotContain(r, uk.Regions);
        Assert.Same(uk.Discovered, r.Discovered);
    }

    /// <summary>W1：SimCore（計器の外）で持ち主と州の表を書く口の件数を、事前登録 [3]・[11] の表と突き合わせる。口が足されたら赤＝向け直しが覆うかを読んで表を直す。</summary>
    [Fact]
    public void W1_持ち主と州の表を書く口の件数が事前登録の表と一致する()
    {
        string root = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        var files = System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories)
            .Where(f => !f.Contains(System.IO.Path.DirectorySeparatorChar + "Instruments" + System.IO.Path.DirectorySeparatorChar)
                     && !f.Contains(System.IO.Path.DirectorySeparatorChar + "obj" + System.IO.Path.DirectorySeparatorChar)
                     && !f.Contains(System.IO.Path.DirectorySeparatorChar + "bin" + System.IO.Path.DirectorySeparatorChar))
            .ToArray();
        Assert.True(files.Length > 50, $"前提が崩れた：SimCore の .cs が {files.Length}");
        (string Name, string Re)[] pats =
        [
            ("Regions.Add(", @"\bRegions\.Add\("),
            ("Regions.Insert(", @"\bRegions\.Insert\("),
            ("Regions.Remove(", @"\bRegions\.Remove\("),
            ("Regions の他の書き換え", @"\bRegions\.(RemoveAt|RemoveAll|RemoveRange|AddRange|InsertRange|Clear)\("),
            ("PrebuiltRegions =", @"\bPrebuiltRegions\s*=[^=>]"),
            ("Territory.TransferRegion(", @"\bTerritory\.TransferRegion\("),
            ("Adopt(", @"\bAdopt\("),
            (".Discovered =", @"\.Discovered\s*=[^=>]"),
        ];
        var got = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
        foreach (var f in files)
        {
            string text = System.IO.File.ReadAllText(f);
            string name = System.IO.Path.GetFileName(f);
            foreach (var (pn, re) in pats)
            {
                int c = Regex.Matches(text, re).Count;
                if (c > 0) got[pn + " " + name] = c;
            }
        }
        var want = new SortedDictionary<string, int>(System.StringComparer.Ordinal)
        {
            ["Regions.Add( Territory.cs"] = 1,
            ["Regions.Insert( World.cs"] = 1,
            ["Regions.Remove( Territory.cs"] = 1,
            ["Regions.Remove( World.cs"] = 1,
            ["PrebuiltRegions = MultiNationSim.cs"] = 1,
            ["Territory.TransferRegion( Diplomacy.cs"] = 1,
            ["Territory.TransferRegion( MultiNationSim.cs"] = 2,
            ["Adopt( Territory.cs"] = 2,
            ["Adopt( Simulation.cs"] = 1,
            [".Discovered = Simulation.cs"] = 1,
            [".Discovered = MultiNationSim.cs"] = 1,
            [".Discovered = Territory.cs"] = 1,
        };
        Assert.Equal(string.Join("\n", want.Select(kv => kv.Key + "=" + kv.Value)), string.Join("\n", got.Select(kv => kv.Key + "=" + kv.Value)));
    }
}
