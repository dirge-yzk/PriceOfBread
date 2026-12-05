using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1643) c193pp：清算の前準備（BilateralMarket.StepBilateral の財のループの前＝州の一覧・距離の表の捨て・返済と予算・前の清算の印の消し・A1Index）を
/// 国ごと・州ごとに並列にしても、世界・出来事の記録・計器の全表が 1 ビットも変わらないことの番人（(1631) の CloseParallelTests の型）。
/// 同じ種・同じ四半期の数を〈番号順の逐次〉〈並列〉〈重い順を逆にした並列〉〈逆の順の逐次〉で回し、
/// 世界（セーブの全バイトの SHA-256 と、国ごとの主な欄の DoubleToInt64Bits）・出来事の記録の全行・計器を全て開いた時の全表のバイトを突き合わせる。
/// 配りの口（<see cref="InternationalMarket.PrepMode"/>）と計器の口は静的＝他のどの試験とも並べない collection に置き、試験の後に戻す。
/// 何もしない番人にならないよう、並列の道を通った前準備の配りの回数と、比べた表の数・行の数・記録の行の数を対照として数える。
/// </summary>
[Collection("Instruments")]
public class SettlePrepParallelTests
{
    private const int Quarters = 8;

    private sealed record Run(string SaveHash, List<long> Digest, List<string> Log, SortedDictionary<string, string> Tables, long TableRows, long ParallelPreps);

    private static Run RunOnce(ulong seed, int mode)
    {
        int mode0 = InternationalMarket.PrepMode; bool on0 = Instruments.On;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c193pp_" + Guid.NewGuid().ToString("N"));
        try
        {
            InternationalMarket.PrepMode = mode;
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            Instruments.Phase(sim, seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, seed, "warm");
            long par0 = InternationalMarket.ParallelPrepCount;
            for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, seed, q); }
            long parPreps = InternationalMarket.ParallelPrepCount - par0;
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
                foreach (var v in w.TreasuryLedger) A(v);
                foreach (var r in w.Regions) { A(r.SumPopulation()); A(r.SumSavings().Value); foreach (var m in r.Markets) { A(m.Price); A(m.Stock); } }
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
            return new Run(saveHash, digest, [.. sim.Diplomacy.Log], tables, rows, parPreps);
        }
        finally
        {
            InternationalMarket.PrepMode = mode0;
            Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0;
            try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static void Same(Run a, Run b, string label)
    {
        Assert.True(a.Digest.Count == b.Digest.Count && a.Digest.SequenceEqual(b.Digest), $"{label}：国ごとの主な欄のビットが違う（{a.Digest.Count} と {b.Digest.Count} 個）");
        Assert.True(a.SaveHash == b.SaveHash, $"{label}：セーブの全バイトが違う");
        Assert.True(a.Log.SequenceEqual(b.Log), $"{label}：出来事の記録が違う（{a.Log.Count} と {b.Log.Count} 行・最初の違い {a.Log.Zip(b.Log).TakeWhile(p => p.First == p.Second).Count()} 行目）");
        var diff = a.Tables.Keys.Union(b.Tables.Keys).Where(k => !a.Tables.TryGetValue(k, out var x) || !b.Tables.TryGetValue(k, out var y) || x != y).ToList();
        Assert.True(diff.Count == 0, $"{label}：計器の表が違う {diff.Count} 本：{string.Join(",", diff.Take(12))}");
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void P1_前準備の並列と逆順は逐次と世界も記録も計器の全表も同じ(ulong seed)
    {
        var seq = RunOnce(seed, 0);
        var par = RunOnce(seed, 1);
        var rpar = RunOnce(seed, 2);
        var rseq = RunOnce(seed, 3);
        // 対照：並列の道を清算ごとに通った（州の一覧と返済・予算の 2 か所×月 1 回の清算×3 か月×四半期の数以上）・比べた物が空でない（何もしない番人にしない）
        Assert.True(seq.ParallelPreps == 0 && rseq.ParallelPreps == 0, $"前提が崩れた：逐次の口で並列の道を {seq.ParallelPreps}・{rseq.ParallelPreps} 回通った");
        Assert.True(par.ParallelPreps >= Quarters * 3 * 2 && rpar.ParallelPreps >= Quarters * 3 * 2, $"前提が崩れた：並列の道を通った前準備の配りが {par.ParallelPreps}・{rpar.ParallelPreps}（{Quarters * 3 * 2} 未満）");
        Assert.True(seq.Tables.Count >= 100 && seq.TableRows >= 10000, $"前提が崩れた：比べた計器の表が {seq.Tables.Count} 本・{seq.TableRows} 行（100 本・1 万行に届かない）");
        Assert.True(seq.Log.Count >= 10, $"前提が崩れた：出来事の記録が {seq.Log.Count} 行（10 未満）");
        Same(seq, par, "並列");
        Same(seq, rpar, "逆順の並列");
        Same(seq, rseq, "逆の順の逐次");
    }

    /// <summary>(1643) b4 の機構の試験：距離・危険の表の捨て（DropRows＝行ごとに自分の行だけを書く）が、今までの〈変わった行と列を −1 で塗る・geo の変わった行と列の st を 0〉と
    /// 同じ表を作る。盤面（表の値・変わった行・geo の変わった行）は試験の中で置き、期待は試験が自分で塗る（エンジンの関数を呼ばない）。口 0・1・2・3 の全てで比べる。</summary>
    [Fact]
    public void P2_表の捨ては行と列を塗るのと同じ升を同じ値にする()
    {
        var m = typeof(InternationalMarket).GetMethod("DropRows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        int mode0 = InternationalMarket.PrepMode;
        try
        {
            var rnd = new Random(1643);
            int boards = 0, cellsChanged = 0;
            for (int n = 1; n < 200; n = n * 3 + 1)   // 1・4・13・40・121
                for (int rep = 0; rep < 6; rep++)
                {
                    var tab0 = new double[n * n]; var st0 = new byte[n * n];
                    for (int x = 0; x < n * n; x++) { tab0[x] = rnd.NextDouble() * 1000; st0[x] = (byte)(1 + rnd.Next(3)); }
                    var chg = new List<int>(); var geo = new List<int>();
                    for (int a = 0; a < n; a++) if (rnd.NextDouble() < (rep == 0 ? 0.0 : rep == 5 ? 1.0 : 0.15)) { chg.Add(a); if (rnd.NextDouble() < 0.5) geo.Add(a); }
                    // 期待：今までの塗り（変わった行 a ごとに行と列を −1・geo の変わった行と列の st を 0）
                    var tabE = (double[])tab0.Clone(); var stE = (byte[])st0.Clone();
                    foreach (int a in chg) for (int j = 0; j < n; j++) { tabE[a * n + j] = -1.0; tabE[j * n + a] = -1.0; }
                    foreach (int a in geo) for (int j = 0; j < n; j++) { stE[a * n + j] = 0; stE[j * n + a] = 0; }
                    for (int x = 0; x < n * n; x++) if (tabE[x] != tab0[x] || stE[x] != st0[x]) cellsChanged++;
                    for (int mode = 0; mode < 4; mode++)
                    {
                        InternationalMarket.PrepMode = mode;
                        var tab = (double[])tab0.Clone(); var st = (byte[])st0.Clone(); var tabR = (double[])tab0.Clone();
                        m.Invoke(null, [tab, st, chg.ToArray(), chg.Count, geo.ToArray(), geo.Count, n]);
                        m.Invoke(null, [tabR, null, chg.ToArray(), chg.Count, chg.ToArray(), 0, n]);   // 危険の表（st なし）の形
                        Assert.True(tab.SequenceEqual(tabE), $"口 {mode}・n={n}・変わった行 {chg.Count}：距離の表の升が塗りと違う");
                        Assert.True(st.SequenceEqual(stE), $"口 {mode}・n={n}・geo の変わった行 {geo.Count}：st の升が塗りと違う");
                        Assert.True(tabR.SequenceEqual(tabE), $"口 {mode}・n={n}：st なしの形で表の升が塗りと違う");
                        boards++;
                    }
                }
            // 対照：盤面を回した数と、塗りで値の変わる升の数（何もしない実装で通らないこと）
            Assert.True(boards == 5 * 6 * 4 && cellsChanged >= 1000, $"前提が崩れた：盤面 {boards}・塗りで変わる升 {cellsChanged}");
        }
        finally { InternationalMarket.PrepMode = mode0; }
    }
}
