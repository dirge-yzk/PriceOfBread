using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1647) c194pd：発見の段（値段の歩み・国ごとの判定）を国ごとに並列にしても、世界・出来事の記録・計器の全表が 1 ビットも変わらないことの番人。
/// P1＝同じ種・同じ四半期の数を〈番号順の逐次〉〈並列〉〈重い順を逆にした並列〉〈逆の国の順の逐次〉で回し、セーブの全バイト・国ごとの主な欄と解禁の表と発見の値段のビット・
/// 出来事の記録の全行・計器を全て開いた時の全表のバイトを突き合わせる。P2＝他国の書く物を読む国の組の印（試験の中で置いた盤面）。P3＝印の付いた国の配り方。
/// 配りの口（<see cref="MultiNationSim.DiscMode"/>）と計器の口は静的＝他のどの試験とも並べない collection に置き、試験の後に戻す。
/// </summary>
[Collection("Instruments")]
public class DiscoveryParallelTests
{
    private const int Quarters = 8;

    private sealed record Run(string SaveHash, List<long> Digest, List<string> Log, SortedDictionary<string, string> Tables, long TableRows,
                              long ParallelSteps, long ParallelPrices, int NewDiscoveries);

    private static int KnownCount(MultiNationSim sim)
    {
        int k = 0;
        foreach (var n in sim.Nations) foreach (bool b in n.World.Discovered) if (b) k++;
        return k;
    }

    private static Run RunOnce(ulong seed, int mode)
    {
        int mode0 = MultiNationSim.DiscMode; bool on0 = Instruments.On;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c194pd_" + Guid.NewGuid().ToString("N"));
        try
        {
            MultiNationSim.DiscMode = mode;
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            Instruments.Phase(sim, seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, seed, "warm");
            long s0 = MultiNationSim.ParallelDiscCount, p0 = MultiNationSim.ParallelDiscPriceCount;
            int k0 = KnownCount(sim);
            for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, seed, q); }
            long steps = MultiNationSim.ParallelDiscCount - s0, prices = MultiNationSim.ParallelDiscPriceCount - p0;
            int found = KnownCount(sim) - k0;
            Instruments.Close(sim);
            using var ms = new System.IO.MemoryStream();
            SaveGame.Save(sim, ms);
            string saveHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ms.ToArray()));
            var digest = new List<long>();
            void A(double v) => digest.Add(BitConverter.DoubleToInt64Bits(v));
            foreach (var n in sim.Nations)
            {
                var w = n.World;
                A(w.Treasury.Value); A(w.TotalMoney.Value); A(w.GovDebt.Value); A(w.GdpPerMonth.Value); A(w.PriceLevel); A(w.TotalPopulation);
                foreach (bool b in w.Discovered) digest.Add(b ? 1 : 0);
                if (w.DiscoveryPrice is { } dp) foreach (var v in dp) A(v); else digest.Add(-1);
                foreach (var r in w.Regions)
                {
                    A(r.SumPopulation()); A(r.MineralDeposit);
                    foreach (var p in r.Producers) { digest.Add(p.SiteFound ? 1 : 0); A(p.MarginalCost); A(p.Productivity); }
                }
            }
            var tables = new SortedDictionary<string, string>(StringComparer.Ordinal);
            long rows = 0;
            foreach (var f in System.IO.Directory.GetFiles(dir, "*.tsv"))
            {
                var name = System.IO.Path.GetFileName(f);
                if (name.StartsWith("burscan_s", StringComparison.Ordinal) || name.StartsWith("clock_s", StringComparison.Ordinal)) continue;   // 壁の秒を書く表（既知の揺れ＝ident.cfg の KNOWN）
                var bytes = System.IO.File.ReadAllBytes(f);
                tables[name] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                foreach (byte b in bytes) if (b == (byte)'\n') rows++;
            }
            return new Run(saveHash, digest, [.. sim.Diplomacy.Log], tables, rows, steps, prices, found);
        }
        finally
        {
            MultiNationSim.DiscMode = mode0;
            Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0;
            try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static void Same(Run a, Run b, string label)
    {
        Assert.True(a.Digest.Count == b.Digest.Count && a.Digest.SequenceEqual(b.Digest), $"{label}：国ごとの主な欄・解禁の表・発見の値段のビットが違う（{a.Digest.Count} と {b.Digest.Count} 個）");
        Assert.True(a.SaveHash == b.SaveHash, $"{label}：セーブの全バイトが違う");
        Assert.True(a.Log.SequenceEqual(b.Log), $"{label}：出来事の記録が違う（{a.Log.Count} と {b.Log.Count} 行・最初の違い {a.Log.Zip(b.Log).TakeWhile(p => p.First == p.Second).Count()} 行目）");
        var diff = a.Tables.Keys.Union(b.Tables.Keys).Where(k => !a.Tables.TryGetValue(k, out var x) || !b.Tables.TryGetValue(k, out var y) || x != y).ToList();
        Assert.True(diff.Count == 0, $"{label}：計器の表が違う {diff.Count} 本：{string.Join(",", diff.Take(12))}");
    }

    [Theory]
    [InlineData(1UL)]
    public void P1_発見の段の並列と逆順は逐次と世界も記録も計器の全表も同じ(ulong seed)
    {
        var seq = RunOnce(seed, 0);
        var par = RunOnce(seed, 1);
        var rpar = RunOnce(seed, 2);
        var rseq = RunOnce(seed, 3);
        // 対照：並列の道を通った・解禁が起きた・比べた物が空でない（何もしない番人にしない）
        Assert.True(seq.ParallelSteps == 0 && seq.ParallelPrices == 0, $"前提が崩れた：逐次の口で並列の道を {seq.ParallelSteps}・{seq.ParallelPrices} 回通った");
        Assert.True(par.ParallelSteps >= Quarters && rpar.ParallelSteps >= Quarters && par.ParallelPrices >= Quarters && rpar.ParallelPrices >= Quarters,
            $"前提が崩れた：並列の道を通った四半期が 判定 {par.ParallelSteps}・{rpar.ParallelSteps}／値段 {par.ParallelPrices}・{rpar.ParallelPrices}（{Quarters} 未満）");
        Assert.True(seq.NewDiscoveries >= 1, $"前提が崩れた：{Quarters} 四半期の解禁の延べが {seq.NewDiscoveries}（1 未満）");
        Assert.True(seq.Tables.Count >= 100 && seq.TableRows >= 10000, $"前提が崩れた：比べた計器の表が {seq.Tables.Count} 本・{seq.TableRows} 行（100 本・1 万行に届かない）");
        Assert.True(seq.Log.Count >= 10, $"前提が崩れた：出来事の記録が {seq.Log.Count} 行（10 未満）");
        Same(seq, par, "並列");
        Same(seq, rpar, "逆順の並列");
        Same(seq, rseq, "逆の国の順の逐次");
    }

    private static MultiNationSim Board() => new(WorldData.Nations(), 1UL, _ => new UtilityAgent());

    private static int[] Flags(bool[]? f) => f is null ? [] : Enumerable.Range(0, f.Length).Where(i => f[i]).ToArray();

    /// <summary>州の解禁の表が自国の配列でない盤面を試験の中で置く：割譲の直後（前の持ち主の配列）・消えた国の配列・null・二つの国が同じ配列。</summary>
    [Fact]
    public void P2_他国の解禁の表を指す州を持つ国と指される国にだけ印が付く()
    {
        var sim = Board();
        int n = sim.Nations.Count;
        Assert.True(n >= 6, $"前提が崩れた：国が {n}（6 未満）");
        Assert.Null(sim.DiscStaleReaders());   // 開幕＝州の表はまだ null
        foreach (var nn in sim.Nations) foreach (var r in nn.World.Regions) r.Discovered = nn.World.Discovered;   // 月の決算の後と同じ＝全ての州が自国の配列
        Assert.Null(sim.DiscStaleReaders());

        int a = 1, b = 4;
        var rb = sim.Nations[b].World.Regions[0];
        var keep = rb.Discovered;
        rb.Discovered = sim.Nations[a].World.Discovered;   // 割譲の直後と同じ（州 rb は国 b の物・表は前の持ち主 a の物）
        Assert.Equal(new[] { a, b }, Flags(sim.DiscStaleReaders()));
        rb.Discovered = new bool[sim.Nations[a].World.Discovered.Length];   // 消えた国の配列（どの生きた国も持たない＝このループで誰も書かない）
        Assert.Null(sim.DiscStaleReaders());
        rb.Discovered = null;
        Assert.Null(sim.DiscStaleReaders());
        rb.Discovered = keep;
        Assert.Null(sim.DiscStaleReaders());

        int c = 2, d = 5;
        sim.Nations[d].World.Discovered = sim.Nations[c].World.Discovered;   // 二つの国が同じ配列（州も向け直す＝州は自国の配列を指す）
        foreach (var r in sim.Nations[d].World.Regions) r.Discovered = sim.Nations[d].World.Discovered;
        Assert.Equal(new[] { c, d }, Flags(sim.DiscStaleReaders()));
    }

    /// <summary>印の付いた国は、印の無い国の後に番号の順で 1 回ずつ回る（並列・逆順の口でも）。印の無い盤面では全ての国がちょうど 1 回。</summary>
    [Fact]
    public void P3_印の付いた国は後に番号の順で逐次に回り全ての国がちょうど1回()
    {
        int mode0 = MultiNationSim.DiscMode;
        try
        {
            var sim = Board();
            int n = sim.Nations.Count;
            int a = 3, b = 1;
            sim.Nations[b].World.Regions[0].Discovered = sim.Nations[a].World.Discovered;
            int[] staleSet = [b, a];
            System.Array.Sort(staleSet);
            foreach (int mode in Enumerable.Range(0, 4))   // 口 0〜3
            {
                MultiNationSim.DiscMode = mode;
                var order = new System.Collections.Concurrent.ConcurrentQueue<int>();
                sim.ForEachDiscoveryStep(i => order.Enqueue(i));
                var seen = order.ToArray();
                Assert.True(seen.Length == n && seen.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, n)), $"口 {mode}：各国ちょうど 1 回でない（{seen.Length} 回・国 {n}）");
                if (mode == 0) Assert.True(seen.SequenceEqual(Enumerable.Range(0, n)), "口 0：番号の順でない");
                else Assert.True(seen[^staleSet.Length..].SequenceEqual(staleSet), $"口 {mode}：印の付いた国が最後に番号の順で並ばない（末尾 {string.Join(",", seen[^staleSet.Length..])}）");
                var plain = new System.Collections.Concurrent.ConcurrentQueue<int>();
                sim.ForEachDiscoveryPrice(i => plain.Enqueue(i));
                Assert.True(plain.Count == n && plain.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, n)), $"口 {mode}：値段の歩みが各国ちょうど 1 回でない");
            }
            sim.Nations[b].World.Regions[0].Discovered = sim.Nations[b].World.Discovered;
            MultiNationSim.DiscMode = 1;
            var all = new System.Collections.Concurrent.ConcurrentQueue<int>();
            sim.ForEachDiscoveryStep(i => all.Enqueue(i));
            Assert.True(all.Count == n && all.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, n)), "印の無い盤面：各国ちょうど 1 回でない");
        }
        finally { MultiNationSim.DiscMode = mode0; }
    }
}
