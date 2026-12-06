using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1647) c194pd：発見の段（値段の歩み・国ごとの判定）を国ごとに並列にしても、世界・出来事の記録・計器の全表が 1 ビットも変わらないことの番人。
/// P1＝同じ種・同じ四半期の数を〈番号順の逐次〉〈並列〉〈重い順を逆にした並列〉〈逆の国の順の逐次〉で回し、セーブの全バイト・国ごとの主な欄と解禁の表と発見の値段のビット・
/// 出来事の記録の全行・計器を全て開いた時の全表のバイトを突き合わせる。(1659) 印の述語と印の国の逐次は消した＝P2＝旗 0 の国があれば逐次・P3＝旗 1 なら持ち主が変わった後も並列。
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

    /// <summary>口ごとに 1 回配り、呼ばれた国の番号と糸の番号を呼ばれた順に返す・並列の数えの増え。</summary>
    private static ((int Nation, int Thread)[] Seen, long Parallel) Dispatch(MultiNationSim sim, int mode)
    {
        MultiNationSim.DiscMode = mode;
        long c0 = MultiNationSim.ParallelDiscCount;
        var q = new System.Collections.Concurrent.ConcurrentQueue<(int, int)>();
        sim.ForEachDiscoveryStep(i => q.Enqueue((i, Environment.CurrentManagedThreadId)));
        return (q.ToArray(), MultiNationSim.ParallelDiscCount - c0);
    }

    /// <summary>(1659) c197ds：旗 DiscoveredFollowsOwner が 0 の国が 1 つでもあれば、口（0〜3）に関わらず全ての国を番号の順に呼び手の糸で 1 回ずつ回し、並列の数えは増えない。
    /// 盤面は試験の中で置く（全ての州を自国の配列へ向けた後に 1 国だけ旗 0）。対照：同じ盤面で旗を 1 へ戻すと口 1 は並列の道を通る。</summary>
    [Fact]
    public void P2_旗0の国が1つでもあれば口に関わらず番号の順の逐次で並列の道を通らない()
    {
        int mode0 = MultiNationSim.DiscMode;
        try
        {
            var sim = Board();
            int n = sim.Nations.Count;
            Assert.True(n >= 6, $"前提が崩れた：国が {n}（6 未満）");
            foreach (var nn in sim.Nations) foreach (var r in nn.World.Regions) r.Discovered = nn.World.Discovered;   // 月の決算の後と同じ＝全ての州が自国の配列
            int z = 3;
            sim.Nations[z].World.Coef.DiscoveredFollowsOwner = 0;
            int ones = sim.Nations.Count(nn => nn.World.Coef.DiscoveredFollowsOwner > 0);
            Assert.True(ones >= n - 1 && ones >= 1, $"前提が崩れた：旗 1 の国が {ones}（係数が国ごとでない＝1 国だけ旗 0 の盤面にならない）");
            int tid = Environment.CurrentManagedThreadId;
            foreach (int mode in Enumerable.Range(0, 4))   // 口 0〜3
            {
                var (seen, par) = Dispatch(sim, mode);
                Assert.True(par == 0, $"口 {mode}：旗 0 の国があるのに並列の道を {par} 回通った");
                Assert.True(seen.Select(s => s.Nation).SequenceEqual(Enumerable.Range(0, n)), $"口 {mode}：番号の順の 1 回ずつでない（{string.Join(",", seen.Select(s => s.Nation).Take(12))}…・{seen.Length} 回・国 {n}）");
                Assert.True(seen.All(s => s.Thread == tid), $"口 {mode}：呼び手の糸の外で回った");
            }
            sim.Nations[z].World.Coef.DiscoveredFollowsOwner = 1;
            var (all, par1) = Dispatch(sim, 1);
            Assert.True(par1 == 1, $"対照：旗を 1 へ戻した盤面で口 1 の並列の数えが {par1}（1 でない）");
            Assert.True(all.Length == n && all.Select(s => s.Nation).OrderBy(i => i).SequenceEqual(Enumerable.Range(0, n)), "対照：各国ちょうど 1 回でない");
        }
        finally { MultiNationSim.DiscMode = mode0; }
    }

    /// <summary>(1659) c197ds：旗 1（既定）なら割譲・返還・植民（持ち主が変わる口）の後も、全ての州は自国の配列か null を指し（試験の側の印の述語が null）、
    /// 口 1・2 は並列の道を 1 回通って各国ちょうど 1 回・口 0 は番号の順・口 3 は逆の番号の順。盤面は試験の中で起こす。</summary>
    [Fact]
    public void P3_旗1なら割譲と返還と植民の後も自国の配列だけを指し並列の道を通る()
    {
        int mode0 = MultiNationSim.DiscMode;
        try
        {
            var sim = Board();
            int n = sim.Nations.Count;
            Assert.True(n >= 6, $"前提が崩れた：国が {n}（6 未満）");
            Assert.True(sim.Nations.All(nn => nn.World.Coef.DiscoveredFollowsOwner > 0), "前提が崩れた：既定の旗が 1 でない");
            foreach (var nn in sim.Nations) foreach (var r in nn.World.Regions) r.Discovered = nn.World.Discovered;
            World wa = sim.Nations[1].World, wb = sim.Nations[4].World, wc = sim.Nations[2].World;
            static Region Pick(World w, Region? not) => w.Regions.Where(x => x.Id != 0 && x.Tier == RegionTier.Core && x != not).First();
            var ceded = Pick(wa, null);
            Territory.TransferRegion(wa, wb, ceded, Territory.Rehoming.Ceded);
            var returned = Pick(wb, ceded);
            Territory.TransferRegion(wb, wa, returned, Territory.Rehoming.Returned);
            var colony = Simulation.PromoteColonyToRegion(wc, wc.Coef, new Colony { Name = "試験の植民地", Resources = [], PopSize = 10, Population = 1.0 }, RegionTier.Colonial);
            Assert.True(wb.Regions.Contains(ceded) && wa.Regions.Contains(returned) && wc.Regions.Contains(colony), "前提が崩れた：持ち主が変わっていない");
            Assert.Same(wb.Discovered, ceded.Discovered);
            Assert.Same(wa.Discovered, returned.Discovered);
            Assert.Same(wc.Discovered, colony.Discovered);
            Assert.Null(DiscoveredFollowsOwnerTests.StaleReaders(sim));
            foreach (int mode in Enumerable.Range(1, 2))   // 口 1・2
            {
                var (seen, par) = Dispatch(sim, mode);
                Assert.True(par == 1, $"口 {mode}：並列の数えが {par}（1 でない）");
                Assert.True(seen.Length == n && seen.Select(s => s.Nation).OrderBy(i => i).SequenceEqual(Enumerable.Range(0, n)), $"口 {mode}：各国ちょうど 1 回でない（{seen.Length} 回・国 {n}）");
            }
            var (s0, p0) = Dispatch(sim, 0);
            Assert.True(p0 == 0 && s0.Select(s => s.Nation).SequenceEqual(Enumerable.Range(0, n)), "口 0：番号の順の逐次でない");
            var (s3, p3) = Dispatch(sim, 3);
            Assert.True(p3 == 0 && s3.Select(s => s.Nation).SequenceEqual(Enumerable.Range(0, n).Reverse()), "口 3：逆の番号の順の逐次でない");
        }
        finally { MultiNationSim.DiscMode = mode0; }
    }
}
