using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2238) c346ag 計器 agenda_s：公示ごとに 1 行・旧の規則の列（族の 1 番目）と新の規則の列（掲げた議題）が同じ行に並ぶ。突然変異は measurements/m2238_20261224_mutants.txt。</summary>
[Collection("Instruments")]
public class AgendaInstrumentTests
{
    /// <summary>全ての層の思想を 自由 0.5・共和 0.3・伝統 0.2 に置いた英（ElectionEventTests の A6 と同じ盤）。</summary>
    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var p in sim.Nations[0].World.AllPops())
        {
            System.Array.Clear(p.IdeologyShares);
            p.IdeologyShares[(int)Ideology.Liberalism] = 0.5; p.IdeologyShares[(int)Ideology.Republicanism] = 0.3; p.IdeologyShares[(int)Ideology.Traditionalism] = 0.2;
        }
        return sim;
    }

    private static string TempDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_agenda_" + System.Guid.NewGuid().ToString("N"));

    [Fact]
    public void A7_公示ごとに1行で旧の列は重なり新の列は重ならない()
    {
        string dir = TempDir();
        Instruments.Configure(dir, null);
        var sim = Board();
        var uk = sim.Nations[0].World;
        ElectionEvent ev;
        try
        {
            ev = Parliament.BuildElectionEvent(uk, uk.Coef);
            Instruments.Quarter(sim, 1789UL, 3);
            Instruments.Quarter(sim, 1789UL, 4);   // 公示の無い四半期
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "agenda_s1789.tsv"));
        try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
        Assert.Equal(2, lines.Length);   // 見出しと英の 1 行（公示の無い仏と次の四半期は行が無い）
        var h = lines[0].Split('\t'); var x = lines[1].Split('\t');
        Assert.Equal(7 + 3 * 8, h.Length);
        Assert.Equal(h.Length, x.Length);
        string V(string col) => x[System.Array.IndexOf(h, col)];
        Assert.Equal("3", V("quarter")); Assert.Equal("イギリス", V("nation"));
        Assert.Equal("-1", V("prevManifestoIdeo")); Assert.Equal("0", V("prevManifestoDone")); Assert.Equal("-1", V("backedIdeo"));
        Assert.Equal(["2", "3", "0"], new[] { V("ideo0"), V("ideo1"), V("ideo2") });
        Assert.Equal(["1", "1", "0"], new[] { V("fam0"), V("fam1"), V("fam2") });
        string First(int k) => V("firstAxis" + k) + V("firstInc" + k);
        string Pick(int k) => V("pickAxis" + k) + V("pickInc" + k);
        Assert.Equal(First(0), First(1));                                                  // 旧の規則：自由と共和は同じ
        Assert.Equal(3, new[] { Pick(0), Pick(1), Pick(2) }.Distinct().Count());           // 新の規則：3 つとも違う
        for (int k = 0; k < 3; k++) Assert.Equal(ev.AgendaAxes[k] + (ev.AgendaIncrease[k] ? "1" : "0"), Pick(k));
        Assert.Equal("0", V("pickNo0")); Assert.Equal("1", V("pickNo1"));
    }

    /// <summary>加担と公約の 3 つの列。1 行目＝達成済みの社会主義の公約を持つ国が共和へ加担・2 行目＝次の公示で、前の公約は共和・未達・加担は無し。</summary>
    [Fact]
    public void A9_加担した四半期は加担の思想が載り次の公示で前の公約になる()
    {
        string dir = TempDir();
        Instruments.Configure(dir, null);
        var sim = Board();
        var uk = sim.Nations[0].World;
        try
        {
            uk.ManifestoIdeology = (int)Ideology.Socialism; uk.ManifestoDone = true;
            uk.Legitimacy = 1.0; uk.Coef.MandateWeight = 1000;                                        // 余白を開く（どの議題も門を通る）
            if (!(uk.FiscalCapacityPerMonth.Value > 0)) uk.FiscalCapacityPerMonth = new MoneyPerMonth(1.0);   // 注ぐ原資
            uk.PendingElection = Parliament.BuildElectionEvent(uk, uk.Coef);
            uk.ResolveElection((int)Ideology.Republicanism, 0.5);
            Assert.Equal(1, uk.ElectionsBacked);   // 前提：加担が成立した
            Instruments.Quarter(sim, 1789UL, 3);
            uk.ElectionPushIdeology = -1; uk.ElectionPushStrength = 0;   // 開票が消す分
            Parliament.BuildElectionEvent(uk, uk.Coef);
            Instruments.Quarter(sim, 1789UL, 19);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "agenda_s1789.tsv"));
        try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
        var h = lines[0].Split('\t');
        string[] Row(int i) => [.. new[] { "quarter", "prevManifestoIdeo", "prevManifestoDone", "backedIdeo" }.Select(c => lines[i].Split('\t')[System.Array.IndexOf(h, c)])];
        Assert.Equal(3, lines.Length);
        Assert.Equal(["3", ((int)Ideology.Socialism).ToString(), "1", ((int)Ideology.Republicanism).ToString()], Row(1));
        Assert.Equal(["19", ((int)Ideology.Republicanism).ToString(), "0", "-1"], Row(2));
    }

    [Fact]
    public void A8_表を選ばなければ行もファイルも組まない()
    {
        string dir = TempDir();
        Instruments.Configure(dir, null);
        Instruments.SelectTables("nation_s");
        var sim = Board();
        var uk = sim.Nations[0].World;
        try
        {
            Parliament.BuildElectionEvent(uk, uk.Coef);
            Assert.False(Instruments.AgendaRowPending(uk));
            Instruments.SelectTables("agenda_s");
            Parliament.BuildElectionEvent(uk, uk.Coef);
            Assert.True(Instruments.AgendaRowPending(uk));   // 対照：選べば組む
            Instruments.SelectTables("nation_s");
            Instruments.Quarter(sim, 1789UL, 3);
            Assert.False(System.IO.File.Exists(System.IO.Path.Combine(dir, "agenda_s1789.tsv")));
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
    }
}
