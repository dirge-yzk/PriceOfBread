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
}
