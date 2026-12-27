using System;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2341) 計器 ideology_s の右端の 9 列（意識の平均・族ごとの意識・新聞の読める分と届き・得票率）。期待は盤面に置いた数の手計算。</summary>
[Collection("Instruments")]
public class PressReachInstrumentTests
{
    private const ulong Seed = 7UL;

    /// <summary>貴族 1（識字 0.5・新聞 0.8・意識 0.8・保守だけ）と農民 4（識字 0.25・新聞 0.4・意識 0.2・自由だけ）の 2 つの層だけの国。中央の支配 0.6・充足 0.5＝州の届き 0.3・与党は自由。</summary>
    private static string[] Row(CensorshipLaw law, out string[] header)
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_prc_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("ideology_s");
        var sim = new MultiNationSim([NationConfig.France()], Seed, _ => new NullAgent());
        try
        {
            var w = sim.Nations[0].World;
            foreach (var p in w.AllPops()) p.Size = 0;
            var core = w.Regions.First(r => r.Pops.Any(p => p.Closed) && r.Pops.Any(p => p.IsCommoner && !p.IsModernElite));
            core.Rule = [0.6, 0.4, 0.0, 0.0]; core.AdminFill = 0.5;
            Pop noble = core.Pops.First(p => p.Closed), peasant = core.Pops.First(p => p.IsCommoner && !p.IsModernElite);
            NationalIdeologyWeightTests.Put(noble, 1, 0.8, (int)Ideology.Traditionalism); noble.Literacy = 0.5; noble.NewsFill = 0.8;
            NationalIdeologyWeightTests.Put(peasant, 4, 0.2, (int)Ideology.Liberalism); peasant.Literacy = 0.25; peasant.NewsFill = 0.4;
            w.Censorship = law; w.GoverningParty = 1;
            w.VoteShares[0] = 0.5; w.VoteShares[1] = 0.3; w.VoteShares[2] = 0.2;
            Instruments.Quarter(sim, Seed, 0);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var lines = File.ReadAllLines(Path.Combine(dir, $"ideology_s{Seed}.tsv")).Select(l => l.Split('\t')).ToArray();
        header = lines[0];
        return Assert.Single(lines.Skip(1));
    }

    [Theory]
    [InlineData(CensorshipLaw.StatePressOnly, 0.373333333333)]   // (0.5×0.8＋1×0.4)×(1−0.3)÷1.5
    [InlineData(CensorshipLaw.Censorship, 0.453333333333)]       // 貴族は保守＝禁じられる：(0.5×0.8×0.7＋1×0.4)÷1.5
    [InlineData(CensorshipLaw.FreePress, 0.533333333333)]        // (0.4＋0.4)÷1.5
    public void 右端の9列は手計算の値(CensorshipLaw law, double readable)
    {
        var r = Row(law, out var h);
        double Cell(string c) => double.Parse(r[Array.IndexOf(h, c)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(readable, Cell("newsReadableShare"), 9);
        Assert.Equal(0.533333333333, Cell("newsFillLiterateMeanShare"), 9);
        Assert.Equal(0.32, Cell("consciousnessMeanShare"), 9);          // (1×0.8＋4×0.2)÷5
        Assert.Equal(0.8, Cell("consciousnessConsFamilyShare"), 9);
        Assert.Equal(0.2, Cell("consciousnessLibFamilyShare"), 9);
        Assert.Equal("nan", r[Array.IndexOf(h, "consciousnessSocFamilyShare")]);   // 社会の族の人が居ない
        Assert.Equal(new[] { 0.5, 0.3, 0.2 }, new[] { Cell("voteConsShare"), Cell("voteLibShare"), Cell("voteSocShare") });
    }
}
