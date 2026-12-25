using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2239) c346ni 成績表の国ごとの控え（SelfPlayMatch.MatchTally）は World の個体が鍵＝国が消えても後ろの国を隣の国の前の値と比べない。
/// 盤は本物の World 12 国（人口は 1.5 倍ずつ・総生産は 0.6 倍ずつ・政体は交互・損失の累計は増える＝番号の鍵なら必ず数える盤）。期待は手の数。
/// 順位の点は呼び手が渡す（Run の異常の検査と共有）ので、試験は手の点を渡す。</summary>
public class MatchTallyTests
{
    static (MultiNationSim Sim, List<World> Worlds) Board(int n = 12)
    {
        var cfgs = WorldData.Nations().Take(n).Select(c => c.ShallowClone()).ToArray();
        var sim = new MultiNationSim(cfgs, seed: 83) { DiplomacyFrozen = true };
        var worlds = sim.Nations.Select(x => x.World).ToList();
        for (int i = 0; i < worlds.Count; i++)
        {
            SetPop(worlds[i], 1000.0 * Math.Pow(1.5, i));
            SetGdp(worlds[i], 1e5 * Math.Pow(0.6, i));
            worlds[i].Polity = i % 2 == 0 ? Polity.Absolutist : Polity.Republic;
            worlds[i].LossFinanced = 1000.0 * (i + 1);
        }
        return (sim, worlds);
    }

    static void SetPop(World w, double total) { double k = total / w.TotalPopulation; foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size *= k; }
    static void ScalePop(World w, double k) { foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size *= k; }
    static void ScaleGdp(World w, double k) { _ = w.GdpPerMonth; foreach (var r in w.Regions) foreach (var p in r.Producers) p.Output *= k; }
    static void SetGdp(World w, double target)
    {
        ScaleGdp(w, target / w.GdpPerMonth.Value);
        Assert.Equal(target, w.GdpPerMonth.Value, target * 1e-9);   // 前提：総生産は出力の定数倍
    }
    static double[] Desc(int n) => Enumerable.Range(0, n).Select(i => 100.0 - i).ToArray();

    /// <summary>q を from..to-1 で回す。at は q の四半期の頭で盤を動かす。</summary>
    static void Feed(SelfPlayMatch.MatchTally t, List<World> w, int from, int to, Action<int>? at = null, Func<int, double[]>? scores = null)
    {
        for (int q = from; q < to; q++) { at?.Invoke(q); t.Quarter(w, q, scores?.Invoke(q) ?? Desc(w.Count)); }
    }

    static SelfPlayMatch.MatchTally Opened(List<World> w) { var t = new SelfPlayMatch.MatchTally(); t.Open(w); return t; }

    static void AssertQuiet(SelfPlayMatch.MatchTally t)
    {
        Assert.Equal(0, t.JumpsRank.Count); Assert.Equal(0, t.JumpsPolity.Count); Assert.Equal(0, t.JumpsPop.Count);
        Assert.Equal(0, t.DepressionEpisodes); Assert.Equal(0, t.MajorDepressionEpisodes);
        Assert.Equal(0.0, t.WorstLossRate); Assert.Equal(0.0, t.WorstDrawdown); Assert.Equal(0, t.LossRateSkipped);
    }

    [Fact]
    public void 中ほどの国を3回抜いても残りの国の跳躍と損失と恐慌は0のまま()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Feed(t, w, 0, 20, at: q => { if (q is 13 or 14 or 15) w.RemoveAt(5); });
        Assert.Equal(9, w.Count);
        AssertQuiet(t);
        Assert.Equal(0, t.Born);
        Assert.Equal(3, t.RemovedAt(w.Count));
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 同じ国の政体を3回替えるとちょうど1件()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        var seq = new[] { Polity.Despotic, Polity.Republic, Polity.Absolutist };
        Feed(t, w, 0, 20, at: q => { if (q is >= 13 and <= 15) w[3].Polity = seq[q - 13]; });
        Assert.Equal(1, t.JumpsPolity.Count);
        Assert.Contains("10年内に政変3回", t.JumpsPolity[0]);
        Assert.Equal(0, t.JumpsRank.Count); Assert.Equal(0, t.JumpsPop.Count); Assert.Equal(0, t.DepressionEpisodes);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 政体を1回だけ替えた国は政変に数えない_前の値は書き戻す()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Feed(t, w, 0, 20, at: q => { if (q == 13) w[3].Polity = Polity.Despotic; });
        AssertQuiet(t);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 人口が1年で1_2倍の国はちょうど1件_次の年末に二重に数えない()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Feed(t, w, 0, 20, at: q => { if (q == 13) ScalePop(w[4], 1.2); });
        Assert.Equal(1, t.JumpsPop.Count);
        Assert.StartsWith("Q16 ", t.JumpsPop[0]);
        Assert.Equal(0, t.JumpsRank.Count); Assert.Equal(0, t.JumpsPolity.Count);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 総生産が半分になった国は恐慌と大国の落ち込みがちょうど1件()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Assert.Equal("イギリス", w[2].SelfPower!.BaseName);   // 前提：大国
        Feed(t, w, 0, 20, at: q => { if (q == 13) ScaleGdp(w[2], 0.5); });
        Assert.Equal(1, t.DepressionEpisodes);
        Assert.Equal(1, t.MajorDepressionEpisodes);
        Assert.Contains("イギリス", t.MajorDdNote);
        Assert.True(t.WorstDrawdown > SelfPlayMatch.DepressionEnterDrawdown);
        Assert.Equal(0, t.JumpsPop.Count);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 順位が1年で11上がった国はちょうど1件()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Feed(t, w, 0, 8, scores: q => { var s = Desc(12); if (q == 7) s[11] = 200; return s; });
        Assert.Equal(1, t.JumpsRank.Count);
        Assert.Contains("順位12位→1位（1年で11ランク）", t.JumpsRank[0]);
        Assert.Equal(0, t.JumpsPolity.Count); Assert.Equal(0, t.JumpsPop.Count);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 大国の前の国を抜いても大国の印が動かない()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Assert.Equal("オスマン", w[6].SelfPower!.BaseName);     // 前提：大国の前の国は大国でない（オスマンは大国 8 に入らない）
        Assert.Equal("オーストリア", w[7].SelfPower!.BaseName);
        var au = w[7];
        Feed(t, w, 0, 20, at: q => { if (q == 13) { w.RemoveAt(6); ScaleGdp(au, 0.5); } });
        Assert.Equal("オーストリア", w[6].SelfPower!.BaseName);
        Assert.Equal(1, t.MajorDepressionEpisodes);
        Assert.Equal(1, t.DepressionEpisodes);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 国を抜いて別の国を足すと足した国は古い値を継がず跳躍にも数えない()
    {
        var (sim, w) = Board();
        var other = new MultiNationSim([OpeningFixture.Named("ポルトガル")], seed: 7) { DiplomacyFrozen = true };
        var nw = other.Nations[0].World;
        SetPop(nw, 1000.0 * Math.Pow(1.5, 5) * 3);              // 抜く国の 3 倍の人口（番号の鍵なら人口の跳びに数える）
        SetGdp(nw, 1e5 * Math.Pow(0.6, 5) * 0.3);               // 抜く国の 0.3 倍の総生産（番号の鍵なら落ち込みに数える）
        var seq = new[] { Polity.Despotic, Polity.Republic, Polity.Absolutist };
        var t = Opened(w);
        Feed(t, w, 0, 20, at: q =>
        {
            if (q == 13) { w[5] = nw; nw.Polity = Polity.Republic; }
            if (q is >= 14 and <= 16) nw.Polity = seq[q - 14];   // 足した国が政体を 3 回替える（開幕の国なら 1 件）
        });
        Assert.Equal(1, t.Born);
        Assert.Equal(12, w.Count);
        Assert.Equal(1, t.RemovedAt(w.Count));
        Assert.Equal(0, t.JumpsPolity.Count);
        Assert.Equal(0, t.JumpsPop.Count);
        Assert.Equal(0, t.DepressionEpisodes);
        Assert.Equal(0, t.JumpsRank.Count);
        GC.KeepAlive(sim); GC.KeepAlive(other);
    }

    [Fact]
    public void 生まれた数は途中で見えた国だけ_消えた数は開幕と生まれた数と終わりの数から出る()
    {
        var (sim, w) = Board(4);
        var other = new MultiNationSim([OpeningFixture.Named("ポルトガル")], seed: 7) { DiplomacyFrozen = true };
        var extra = other.Nations[0].World;
        var t = Opened(w);
        Feed(t, w, 0, 5);
        w.Add(extra);                       // q5 に生まれ
        Feed(t, w, 5, 6);
        w.Remove(extra);                    // q6 に消える
        Feed(t, w, 6, 8);
        Assert.Equal(1, t.Born);
        Assert.Equal(1, t.RemovedAt(w.Count));   // 生まれた国 1・消えた国 1（開幕 4＋1−終わり 4）
        // 四半期の内に生まれて消えた国（どの Quarter にも渡らない）はどちらにも数えない
        var (sim2, w2) = Board(4);
        var t2 = Opened(w2);
        Feed(t2, w2, 0, 8);
        Assert.Equal(0, t2.Born); Assert.Equal(0, t2.RemovedAt(w2.Count));
        GC.KeepAlive(sim); GC.KeepAlive(sim2); GC.KeepAlive(other);
    }

    [Fact]
    public void 跳躍が65件を超えても件数は総数で残る行は64と最後の1行_政変の行は別の控えで落ちない()
    {
        var (sim, w) = Board();
        var t = Opened(w);
        Feed(t, w, 0, 48, at: q =>
        {
            if (q is >= 4 and <= 6) w[3].Polity = q == 4 ? Polity.Despotic : q == 5 ? Polity.Republic : Polity.Absolutist;
            if ((q + 1) % 4 == 0) foreach (var x in w) ScalePop(x, 1.2);
        });
        Assert.Equal(11 * 12, t.JumpsPop.Count);   // 年末 7・11・…・47 の 11 回×12 国（最初の年末は前の値が無い）
        Assert.Equal(64 + 1, t.JumpsPop.Count()); Assert.Equal(t.JumpsPop[^1], t.JumpsPop.Last());   // 残る行は頭の 64 と、最後に入った 1 行だけ（増え続けない）
        Assert.Equal(1, t.JumpsPolity.Count);
        var r = new MatchResult(1, 48, "x", 0, 0, [Standing()], [], [], true, 0, 0, 0, 0, [], 0, 0, 0, 0,
            JumpsRank: t.JumpsRank, JumpsPolity: t.JumpsPolity, JumpsPop: t.JumpsPop);
        var b = SelfPlayMatch.Summarize([r], 48);
        Assert.Contains(b.JumpLines!, l => l.StartsWith("人口の物理上限超：132件"));
        Assert.Contains(b.JumpLines!, l => l.StartsWith("10年内に政変3回：1件"));
        Assert.Contains(b.JumpLines!, l => l.StartsWith("順位の跳躍：0件"));      // 0 件の型も出す
        Assert.Equal(3, b.JumpLines!.Count);
        Assert.StartsWith("人口の物理上限超：132件", b.JumpLines![0]);        // 件数の多い型が先
        GC.KeepAlive(sim);
    }


    /// <summary>通貨だけが違う国：物価を k 倍・為替を 1/k にする＝金建ての産出は同じ。</summary>
    static void Inflate(World w, double k) { w.MonetaryEnabled = true; w.PriceLevel = k; w.ExchangeRate = 1.0 / k; }

    [Fact]
    public void 損失の床は金建て_物価の高い国が居ても他の国を床の下に落とさない()
    {
        var (sim, w) = Board();
        foreach (var x in w) Inflate(x, 1.0);
        Inflate(w[0], 1000.0);
        var t = Opened(w);
        Feed(t, w, 0, 20, at: q => { if (q == 15) foreach (var x in w) x.LossFinanced += 1.0; });
        Assert.Equal(0, t.LossRateSkipped);
        Assert.True(t.WorstLossRate > 0);
        GC.KeepAlive(sim);
    }

    [Fact]
    public void 損失の床は金建て_通貨の値が落ちた残骸の国は名目の産出が大きくても床の下()
    {
        var (sim, w) = Board();
        foreach (var x in w) Inflate(x, 1.0);
        SetGdp(w[11], 1.0);          // 残骸の国
        Inflate(w[11], 1e6);         // 名目だけ大きい
        var t = Opened(w);
        Feed(t, w, 0, 20, at: q => { if (q == 15) w[11].LossFinanced += 1.0; });
        Assert.Equal(1, t.LossRateSkipped);
        Assert.Equal(0.0, t.WorstLossRate);
        GC.KeepAlive(sim);
    }

    static NationStanding Standing() => new("x", 0, 0, 0, 0, 0, 0, 0, Polity.Absolutist, 0, 0);

    [Fact]
    public void 世界の実質の産出は3つの年末にその時に居る国の和_途中で消えた国は入らず届かない年は出ない()
    {
        var (sim, w) = Board(3);
        double g0 = w[0].GdpPerMonth.Value, g1 = w[1].GdpPerMonth.Value, g2 = w[2].GdpPerMonth.Value;
        var t = Opened(w);
        Feed(t, w, 0, 100);
        Assert.Empty(t.WorldOutputs);                          // 短い走りで届かない年は出ない
        t = Opened(w);
        Feed(t, w, 0, 524, at: q => { if (q == 300) w.RemoveAt(2); });
        Assert.Equal([1850, 1880, 1913], t.WorldOutputs.Select(o => o.Year).ToArray());
        Assert.Equal((g0 * 12 + g1 * 12 + g2 * 12), t.WorldOutputs[0].Output, 1e-6);   // 272 番目＝3 国
        Assert.Equal((g0 * 12 + g1 * 12), t.WorldOutputs[1].Output, 1e-6);             // 392 番目＝抜けた後の 2 国
        Assert.Equal((g0 * 12 + g1 * 12), t.WorldOutputs[2].Output, 1e-6);             // 524 番目
        // 種の平均（届いた種だけ）
        var a = new MatchResult(1, 524, "x", 0, 0, [Standing()], [], [], true, 0, 0, 0, 0, [], 0, 0, 0, 0, WorldOutputs: [(1850, 10.0), (1880, 20.0), (1913, 30.0)]);
        var c = new MatchResult(2, 100, "x", 0, 0, [Standing()], [], [], true, 0, 0, 0, 0, [], 0, 0, 0, 0, WorldOutputs: [(1850, 30.0)], BornNations: 2, RemovedNations: 3);
        var b = SelfPlayMatch.Summarize([a, c], 524);
        Assert.Equal([(1850, 20.0, 2), (1880, 20.0, 1), (1913, 30.0, 1)], b.WorldOutputMeans!.ToArray());
        Assert.Equal(2, b.BornNations); Assert.Equal(3, b.RemovedNations);
        GC.KeepAlive(sim);
    }
}
