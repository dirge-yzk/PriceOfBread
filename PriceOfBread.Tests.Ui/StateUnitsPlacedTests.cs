using System.Text.RegularExpressions;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>国営の棟数は、席を置いた州かどうかを見る口（World.StateUnitsOf）で数える。静的な口 World.StateUnits(p, c) は席を置き済みとみなす＝画面と遊ぶ道具は読まない。</summary>
public class StateUnitsPlacedTests
{
    [Fact]
    public void 席を置いていない州の国営の棟数は置き済みとみなさない()
    {
        var w = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia()], seed: 1789).Nations[0].World;
        int seen = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri]; r.SlotsPlaced = false;
            foreach (var p in r.Producers)
            {
                if (!ReferenceEquals(World.FindFactory(r, p.GoodId), p) || !(Discovery.Gate(r, p) > 0) || Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
                double u = FactoryEquipment.UnitSeats(p, w.Coef, false), built = p.BuiltScale; int target = p.StateTarget;
                p.BuiltScale = 3 * u; p.StateTarget = 3;
                if (World.StateUnits(p, w.Coef) != 3)   // 置き済みとみなす口では数が違う作り手だけを見る
                {
                    seen++;
                    Assert.Equal(3, w.StateUnitsOf(p));
                    Assert.Contains("国営 3棟", PlayHarness.RunVerb(w, $"!state {r.Name} {Catalog.Goods[p.GoodId].Name} 3"));   // 目標＝棟数＝動かす物が無い
                }
                p.BuiltScale = built; p.StateTarget = target;
            }
        }
        Assert.True(seen > 0, "前提：2 つの口で数の違う作り手が無い");
    }

    [Fact]
    public void 画面と遊ぶ道具は置き済みとみなす口を読まない()
    {
        string root = GoodIdGuardTests.RepoRoot(); var hits = new List<string>(); int files = 0;
        foreach (string dir in new[] { "PriceOfBread.App", "PriceOfBread.Display", "PriceOfBread.Runner" })
            foreach (string f in Directory.EnumerateFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories))
            {
                if (Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]")) continue;
                files++;
                if (Regex.IsMatch(File.ReadAllText(f), @"\bWorld\.(State|Private)Units\(")) hits.Add(f);
            }
        Assert.True(files > 50); Assert.Empty(hits);
    }
}
