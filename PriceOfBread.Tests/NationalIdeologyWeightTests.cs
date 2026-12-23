using System;
using System.Globalization;
using System.IO;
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
        Put(noble, 1, 0.8, Trad);
        Put(peasant, 4, 0.2, Lib);
        return (w, noble, peasant);
    }

    internal static void Put(Pop p, double size, double consciousness, int k)
    {
        p.Size = size; p.Consciousness = consciousness;
        Array.Clear(p.IdeologyShares); p.IdeologyShares[k] = 1.0;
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

    [Fact]
    public void 兵の集計の重みも人数と意識だけ()
    {
        var (w, _, _) = Board();
        Put(w.AllPops().First(p => p.IsSoldier), 5, 0.4, Lib);
        foreach (var s in new[] { Suffrage.None, Suffrage.Census, Suffrage.AdultMale, Suffrage.Universal })
        {
            w.Suffrage = s;
            var agg = Ideologies.Soldiers(w, out double weight);
            Assert.Equal(2.0, weight, 12);   // 5×0.4（票の無い兵は旧の式で 1.4）
            Assert.Equal(1.0, agg[Lib], 12);
        }
    }
}

/// <summary>国の思想の重みを写す計器 2 つ（ideology_s・formation2_s）も〈人数×意識〉で書く。期待は盤面に置いた数の手計算。</summary>
[Collection("Instruments")]
public class NationalIdeologyWeightInstrumentTests
{
    private static readonly string[] German = ["ライン諸邦", "ヴュルテンベルク", "バイエルン", "ザクセン", "ハノーファー", "プロイセン"];
    private const ulong Seed = 7UL;

    [Fact]
    public void 計器の重みの和も人数と意識だけ()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_natw_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("ideology_s,formation2_s");
        var sim = new MultiNationSim([.. WorldData.Nations().Where(n => German.Contains(n.Name))], Seed, _ => new NullAgent());
        try
        {
            var w = sim.Diplomacy.Powers.First(p => p.BaseName == "ライン諸邦").Nation!;
            foreach (var p in w.AllPops()) p.Consciousness = 0;   // 重みは下の 2 つの層だけ
            var pops = w.Regions.First(r => r.Pops.Any(p => p.Closed) && r.Pops.Any(p => p.IsCommoner && !p.IsModernElite)).Pops;
            NationalIdeologyWeightTests.Put(pops.First(p => p.Closed), 1, 0.8, (int)Ideology.Nationalism);
            NationalIdeologyWeightTests.Put(pops.First(p => p.IsCommoner && !p.IsModernElite), 4, 0.2, (int)Ideology.Liberalism);
            w.Suffrage = Suffrage.None;
            Instruments.Quarter(sim, Seed, 0);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }

        Assert.Equal(1.6, Cell("ideology", "nationalWeightSumIndex"), 9);   // 1×0.8＋4×0.2（旧の式なら 1.24）
        Assert.Equal(1.6, Cell("formation2", "weightAll"), 9);
        Assert.Equal(0.5, Cell("formation2", "natAll"), 9);                 // 0.8÷1.6

        double Cell(string table, string column)
        {
            var lines = File.ReadAllLines(Path.Combine(dir, $"{table}_s{Seed}.tsv")).Select(l => l.Split('\t')).ToArray();
            int iNation = Array.IndexOf(lines[0], "nation"), i = Array.IndexOf(lines[0], column);
            return double.Parse(lines.Skip(1).First(r => r[iNation] == "ライン諸邦")[i], CultureInfo.InvariantCulture);
        }
    }
}
