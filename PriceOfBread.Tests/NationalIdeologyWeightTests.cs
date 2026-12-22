using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国の思想の集計の重みは〈人数×意識〉だけで、投票の資格は掛けない（得票と議席は Parliament が別に数える）。
/// 盤面は貴族（人数 1・意識 0.8・伝統だけ）と農民（人数 4・意識 0.2・自由だけ）の 2 つの層だけ。期待は手計算の数。</summary>
public class NationalIdeologyWeightTests
{
    private const int Trad = (int)Ideology.Traditionalism, Lib = (int)Ideology.Liberalism;

    private static (World W, Pop Noble, Pop Peasant) Board()
    {
        var w = new Simulation(NationConfig.France().ToScenario(5), new NullAgent()).World;
        var core = w.Regions.First(r => r.Tier != RegionTier.Colonial && r.Pops.Any(p => p.Closed) && r.Pops.Any(p => p.IsCommoner && !p.IsModernElite));
        Pop noble = core.Pops.First(p => p.Closed), peasant = core.Pops.First(p => p.IsCommoner && !p.IsModernElite);
        foreach (var p in w.AllPops()) p.Size = 0;
        void Put(Pop p, double size, double consciousness, int k)
        {
            p.Size = size; p.Consciousness = consciousness;
            Array.Clear(p.IdeologyShares); p.IdeologyShares[k] = 1.0;
        }
        Put(noble, 1, 0.8, Trad);
        Put(peasant, 4, 0.2, Lib);
        return (w, noble, peasant);
    }

    [Fact]
    public void 集計の重みは人数と意識だけ()
    {
        var (w, _, _) = Board();
        w.Suffrage = Suffrage.None;
        var agg = Ideologies.National(w);
        Assert.Equal(0.5, agg[Trad], 12);   // 1×0.8 と 4×0.2 が同じ重み（票の声を掛けていた旧の式では 0.548）
        Assert.Equal(0.5, agg[Lib], 12);
    }

    [Fact]
    public void 参政権を替えても集計は動かない()
    {
        var (w, _, _) = Board();
        w.Suffrage = Suffrage.None;
        long[] Bits() => Ideologies.National(w).Select(BitConverter.DoubleToInt64Bits).ToArray();
        var none = Bits();
        foreach (var s in new[] { Suffrage.Census, Suffrage.AdultMale, Suffrage.Universal })
        {
            w.Suffrage = s;
            Assert.Equal(none, Bits());
        }
    }

    [Fact]
    public void 権力の割合の重みは人数だけ()
    {
        var (w, noble, peasant) = Board();
        Assert.Equal(1.0, PowerAffinity.PopWeight(noble));
        Assert.Equal(4.0, PowerAffinity.PopWeight(peasant));
        foreach (var s in new[] { Suffrage.None, Suffrage.Census, Suffrage.AdultMale, Suffrage.Universal })
        {
            w.Suffrage = s;
            Assert.Equal(5.0, PowerAffinity.Detail(w).TotalWeight);   // 1＋4
        }
    }

    [Fact]
    public void 参政権を替えると得票は動く()
    {
        var (w, noble, peasant) = Board();
        Array.Copy(noble.Ages, peasant.Ages, noble.Ages.Length);   // 男女と年齢の構成を揃える＝票の比は人数の比
        w.Coef.ElectoralDistortion = 0;
        w.PoliticsEnabled = true; w.ParliamentEnabled = true;
        w.Suffrage = Suffrage.None; Parliament.Step(w, w.Coef);
        Assert.Equal(0.0, w.VoteShares[1], 12);   // 農民に票が無い
        w.Suffrage = Suffrage.AdultMale; Parliament.Step(w, w.Coef);
        Assert.Equal(0.8, w.VoteShares[1], 12);   // 4÷(1＋4)
    }
}
