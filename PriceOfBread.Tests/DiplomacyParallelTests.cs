using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1655) c196dp：外交の国の組を読むだけの計算（脅威の届き方・軍の形の敵意と投射）を組ごとに並列にしても、世界・出来事の記録・計器の全表・歩の投射の表の並びが
/// 1 ビットも変わらないことの番人。P1＝口 0・1・2・3 で全てを突き合わせる。P2＝同じ種を口 1 で 3 回。P3＝ProjectionRuleMin≦1 で逐次へ落ちる。
/// P4＝試験の中で置いた盤面で、表へ書く順と緊張へ足す順が組の順のまま（口ごとの辞書の並び）・ProjectionPeek は表へ書かない。
/// 配りの口（<see cref="Diplomacy.PairMode"/>）と計器の口は静的＝他のどの試験とも並べない collection に置き、試験の後に戻す。
/// </summary>
[Collection("Instruments")]
public class DiplomacyParallelTests
{
    private const int Quarters = 8;
    private const System.Reflection.BindingFlags NP = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

    private sealed record Run(string SaveHash, List<long> Digest, List<string> Log, SortedDictionary<string, string> Tables, long TableRows, long ParallelPairs, int TensionPairs);

    /// <summary>緊張の表と内訳の台帳を、辞書の並び（足した順）のまま鍵と値のビットで並べる。</summary>
    private static int TensionDigest(Diplomacy dip, List<long> digest)
    {
        var ten = (Dictionary<long, double>)typeof(Diplomacy).GetField("_tension", NP)!.GetValue(dip)!;
        var why = (Dictionary<long, double[]>)typeof(Diplomacy).GetField("_tensionWhy", NP)!.GetValue(dip)!;
        foreach (var (k, v) in ten) { digest.Add(k); digest.Add(BitConverter.DoubleToInt64Bits(v)); }
        foreach (var (k, w) in why) { digest.Add(k); foreach (var v in w) digest.Add(BitConverter.DoubleToInt64Bits(v)); }
        return ten.Count;
    }

    private static void PowerDigest(Diplomacy dip, List<long> digest)
    {
        foreach (var p in dip.Powers)
        {
            digest.Add(BitConverter.DoubleToInt64Bits(p.NeedLand)); digest.Add(BitConverter.DoubleToInt64Bits(p.NeedSea));
            digest.Add(BitConverter.DoubleToInt64Bits(p.NeedMen)); digest.Add(BitConverter.DoubleToInt64Bits(p.NeedInternal));
        }
    }

    private static Run RunOnce(ulong seed, int mode)
    {
        int mode0 = Diplomacy.PairMode; bool on0 = Instruments.On;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c196dp_" + Guid.NewGuid().ToString("N"));
        try
        {
            Diplomacy.PairMode = mode;
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            Instruments.Phase(sim, seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, seed, "warm");
            long c0 = sim.Diplomacy.ParallelPairCount;
            for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, seed, q); }
            long pairs = sim.Diplomacy.ParallelPairCount - c0;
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
            }
            PowerDigest(sim.Diplomacy, digest);
            int tp = TensionDigest(sim.Diplomacy, digest);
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
            return new Run(saveHash, digest, [.. sim.Diplomacy.Log], tables, rows, pairs, tp);
        }
        finally
        {
            Diplomacy.PairMode = mode0;
            Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0;
            try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static void Same(Run a, Run b, string label)
    {
        Assert.True(a.Digest.Count == b.Digest.Count && a.Digest.SequenceEqual(b.Digest), $"{label}：国の主な欄・Power の必要・緊張の表と内訳のビットか並びが違う（{a.Digest.Count} と {b.Digest.Count} 個）");
        Assert.True(a.SaveHash == b.SaveHash, $"{label}：セーブの全バイトが違う");
        Assert.True(a.Log.SequenceEqual(b.Log), $"{label}：出来事の記録が違う（{a.Log.Count} と {b.Log.Count} 行・最初の違い {a.Log.Zip(b.Log).TakeWhile(p => p.First == p.Second).Count()} 行目）");
        var diff = a.Tables.Keys.Union(b.Tables.Keys).Where(k => !a.Tables.TryGetValue(k, out var x) || !b.Tables.TryGetValue(k, out var y) || x != y).ToList();
        Assert.True(diff.Count == 0, $"{label}：計器の表が違う {diff.Count} 本：{string.Join(",", diff.Take(12))}");
    }

    [Theory]
    [InlineData(1UL)]
    public void P1_外交の組の並列と逆順は逐次と世界も記録も計器の全表も同じ(ulong seed)
    {
        var seq = RunOnce(seed, 0);
        var par = RunOnce(seed, 1);
        var rpar = RunOnce(seed, 2);
        var rseq = RunOnce(seed, 3);
        // 対照：並列の道を通った・比べた物が空でない（何もしない番人にしない）
        Assert.True(seq.ParallelPairs == 0 && rseq.ParallelPairs == 0, $"前提が崩れた：逐次の口で並列の道を {seq.ParallelPairs}・{rseq.ParallelPairs} 回通った");
        Assert.True(par.ParallelPairs >= 4 * Quarters && rpar.ParallelPairs >= 4 * Quarters, $"前提が崩れた：並列の道を通った回数が {par.ParallelPairs}・{rpar.ParallelPairs}（{4 * Quarters} 未満）");
        Assert.True(seq.Tables.Count >= 100 && seq.TableRows >= 10000, $"前提が崩れた：比べた計器の表が {seq.Tables.Count} 本・{seq.TableRows} 行（100 本・1 万行に届かない）");
        Assert.True(seq.Log.Count >= 10, $"前提が崩れた：出来事の記録が {seq.Log.Count} 行（10 未満）");
        Assert.True(seq.TensionPairs >= 100, $"前提が崩れた：緊張の組が {seq.TensionPairs}（100 未満）");
        Same(seq, par, "並列");
        Same(seq, rpar, "逆順の並列");
        Same(seq, rseq, "逆の組の順の逐次");
    }

    [Theory]
    [InlineData(1UL)]
    public void P2_同じ種を並列で3回回すと世界も記録も計器の全表も同じ(ulong seed)
    {
        var a = RunOnce(seed, 1);
        var b = RunOnce(seed, 1);
        var c = RunOnce(seed, 1);
        Assert.True(a.ParallelPairs >= 4 * Quarters && b.ParallelPairs == a.ParallelPairs && c.ParallelPairs == a.ParallelPairs,
            $"前提が崩れた：並列の道を通った回数が {a.ParallelPairs}・{b.ParallelPairs}・{c.ParallelPairs}");
        Assert.True(a.Tables.Count >= 100 && a.TensionPairs >= 100, $"前提が崩れた：表 {a.Tables.Count} 本・緊張の組 {a.TensionPairs}");
        Same(a, b, "2 回目");
        Same(a, c, "3 回目");
    }

    /// <summary>盤面：開幕の世界で外交を 1 歩（四半期の頭の月＝軍の形も回る）進めて Power を同期した後、試験の中で歩の投射の表を開き、
    /// 脅威の届き方（ThreatTension）と軍の形（ArmyShape.Compute）を口 <paramref name="mode"/> で回す。返す物＝表の鍵と値の並び・Power の必要・緊張の表と内訳・並列の数え。</summary>
    private static (List<long> Table, List<long> Digest, long Parallel, int TableCount, int Tensions, int TensionsChanged) Board(int mode, double ruleMin)
    {
        int mode0 = Diplomacy.PairMode;
        try
        {
            Diplomacy.PairMode = mode;
            var coef = new Coefficients { ProjectionRuleMin = ruleMin };
            var sim = new MultiNationSim(WorldData.Nations(), 1UL, _ => new UtilityAgent(), coef);
            var dip = sim.Diplomacy;
            dip.Step(coef, 0);
            var before = new List<long>(); TensionDigest(dip, before);
            long p0 = dip.ParallelPairCount;
            var table = new List<long>();
            var digest = new List<long>();
            int tableCount, tensions;
            using (new Diplomacy.ProjectionStep(dip))
            {
                typeof(Diplomacy).GetMethod("ThreatTension", NP)!.Invoke(dip, [coef]);
                ArmyShape.Compute(dip, coef);
                var pc = (Dictionary<long, double>)typeof(Diplomacy).GetField("_projStep", NP)!.GetValue(dip)!;
                foreach (var (k, v) in pc) { table.Add(k); table.Add(BitConverter.DoubleToInt64Bits(v)); }
                tableCount = pc.Count;
            }
            PowerDigest(dip, digest);
            tensions = TensionDigest(dip, digest);
            var after = new List<long>(); TensionDigest(dip, after);
            int changed = 0;
            for (int i = 0; i < Math.Min(before.Count, after.Count); i++) if (before[i] != after[i]) changed++;
            changed += Math.Abs(after.Count - before.Count);
            return (table, digest, dip.ParallelPairCount - p0, tableCount, tensions, changed);
        }
        finally { Diplomacy.PairMode = mode0; }
    }

    [Fact]
    public void P3_ProjectionRuleMinが1以下なら口に関わらず組の順の逐次()
    {
        var on = Board(1, 1.1);
        Assert.True(on.Parallel >= 2, $"前提が崩れた：既定の ProjectionRuleMin で並列の道が {on.Parallel} 回（2 未満）");
        var low1 = Board(1, 1.0);
        var low2 = Board(2, 1.0);
        var low0 = Board(0, 1.0);
        Assert.Equal(0, low1.Parallel);
        Assert.Equal(0, low2.Parallel);
        Assert.True(low0.TableCount >= 100, $"前提が崩れた：表の鍵が {low0.TableCount}（100 未満）");
        Assert.True(low0.Table.SequenceEqual(low1.Table) && low0.Table.SequenceEqual(low2.Table), "ProjectionRuleMin≦1 の口 1・2 の歩の表が口 0 と違う");
        Assert.True(low0.Digest.SequenceEqual(low1.Digest) && low0.Digest.SequenceEqual(low2.Digest), "ProjectionRuleMin≦1 の口 1・2 の必要か緊張が口 0 と違う");
    }

    [Fact]
    public void P4_表へ書く順と緊張へ足す順は口に依らず組の順()
    {
        var seq = Board(0, 1.1);
        Assert.True(seq.TableCount >= 100, $"前提が崩れた：表の鍵が {seq.TableCount}（100 未満）");
        Assert.True(seq.Tensions >= 10 && seq.TensionsChanged >= 10, $"前提が崩れた：緊張の組 {seq.Tensions}・脅威の段で動いた値 {seq.TensionsChanged}（10 未満）");
        Assert.Equal(0, seq.Parallel);
        foreach (int mode in Enumerable.Range(1, 3))
        {
            var b = Board(mode, 1.1);
            Assert.True(seq.Table.SequenceEqual(b.Table), $"口 {mode}：歩の投射の表の鍵と値の並びが口 0 と違う（{seq.Table.Count / 2} と {b.Table.Count / 2} 鍵）");
            Assert.True(seq.Digest.SequenceEqual(b.Digest), $"口 {mode}：Power の必要か緊張の表と内訳（並びを含む）が口 0 と違う");
        }

        // ProjectionPeek は表へ書かない・ProjectionStore の後の Projection は Store した値を返す
        var sim = new MultiNationSim(WorldData.Nations(), 1UL, _ => new UtilityAgent());
        var dip = sim.Diplomacy; var c = sim.Coef;
        dip.Step(c, 0);
        var ps = dip.Powers.Where(p => p.Nation is not null).Take(3).ToList();
        using (new Diplomacy.ProjectionStep(dip))
        {
            var pc = (Dictionary<long, double>)typeof(Diplomacy).GetField("_projStep", NP)!.GetValue(dip)!;
            double v = dip.ProjectionPeek(ps[0], ps[1], c, out bool stored);
            Assert.False(stored);
            Assert.Empty(pc);
            Assert.Equal(dip.Projection(ps[0], ps[1], c), v);
            Assert.Single(pc);
            double v2 = dip.ProjectionPeek(ps[0], ps[1], c, out bool stored2);
            Assert.True(stored2 && v2 == v, "表にある鍵を Peek が表から読まない");
            dip.ProjectionStore(ps[0], ps[2], 0.123);
            Assert.Equal(0.123, dip.Projection(ps[0], ps[2], c));
        }
    }

    /// <summary>(1659) c197ds ㊶：並列の組の段（ThreatReachAll・ArmyShape.Compute の ForEachPair の中）は、遅延の控えを書く getter（SyncGdp・RegionPopsThisStep）を呼ばない。
    /// 盤面：開幕の世界で外交を 1 歩進めた後、反射で州の人口の和の控え（_regPopStep）を空の辞書で開き、四半期の窓（BeginQuarterSyncWindow）を開けて、
    /// 口 1 で脅威の届き方（ThreatTension）と軍の形を回す。控えの件数 0 のまま・どの Power の _syncGdpWindow も窓の番号にならない。
    /// 対照：両方の段が並列の道を通った・同じ盤面で getter を 1 本の糸から呼ぶと控えが埋まる（見る欄が正しい）。(1655) の突然変異 μ3 を赤にする番人。</summary>
    [Fact]
    public void P5_並列の組の段は控えを書くgetterを呼ばない()
    {
        int mode0 = Diplomacy.PairMode;
        try
        {
            Diplomacy.PairMode = 1;
            var coef = new Coefficients();
            var sim = new MultiNationSim(WorldData.Nations(), 1UL, _ => new UtilityAgent(), coef);
            var dip = sim.Diplomacy;
            dip.Step(coef, 0);
            var fRp = typeof(Diplomacy).GetField("_regPopStep", NP)!;
            var fWin = typeof(Diplomacy).GetField("_syncWindow", NP)!;
            Assert.Null(fRp.GetValue(dip));   // 歩の外＝控えは閉じている
            var ps = dip.Powers.Where(p => p.Nation is not null).ToList();
            Assert.True(ps.Count >= 10, $"前提が崩れた：経済を持つ国が {ps.Count}（10 未満）");
            var rp = new Dictionary<World, (Region[] Regs, double[] Pop)>(ReferenceEqualityComparer.Instance);
            int win;
            long threatPar, armyPar;
            fRp.SetValue(dip, rp);
            dip.BeginQuarterSyncWindow();
            try
            {
                win = (int)fWin.GetValue(dip)!;
                Assert.True(win > 0 && ps.All(p => p._syncGdpWindow != win), $"前提が崩れた：窓 {win}・既に窓の番号の国がある");
                using (new Diplomacy.ProjectionStep(dip))
                {
                    long c0 = dip.ParallelPairCount;
                    typeof(Diplomacy).GetMethod("ThreatTension", NP)!.Invoke(dip, [coef]);
                    threatPar = dip.ParallelPairCount - c0;
                    long c1 = dip.ParallelPairCount;
                    ArmyShape.Compute(dip, coef);
                    armyPar = dip.ParallelPairCount - c1;
                }
            }
            finally { dip.EndQuarterSyncWindow(); fRp.SetValue(dip, null); }
            Assert.True(threatPar >= 1 && armyPar >= 1, $"前提が崩れた：並列の道を通った回数 脅威 {threatPar}・軍の形 {armyPar}（1 未満）");
            Assert.True(rp.Count == 0, $"並列の組の段が州の人口の和の控えを {rp.Count} 国ぶん書いた");
            int touched = ps.Count(p => p._syncGdpWindow == win);
            Assert.True(touched == 0, $"並列の組の段が GDP の控えの窓を {touched} 国ぶん書いた");

            // 対照：同じ盤面で getter を 1 本の糸から呼ぶと、同じ欄が埋まる
            var rp2 = new Dictionary<World, (Region[] Regs, double[] Pop)>(ReferenceEqualityComparer.Instance);
            fRp.SetValue(dip, rp2);
            dip.BeginQuarterSyncWindow();
            try
            {
                int win2 = (int)fWin.GetValue(dip)!;
                dip.RegionPopsThisStep(ps[0].Nation!);
                typeof(Diplomacy).GetMethod("SyncGdp", NP)!.Invoke(dip, [ps[0], ps[0].Nation!]);
                Assert.True(rp2.Count == 1 && ps[0]._syncGdpWindow == win2, $"対照：1 本の糸の getter で控えが埋まらない（{rp2.Count}・{ps[0]._syncGdpWindow}・窓 {win2}）");
            }
            finally { dip.EndQuarterSyncWindow(); fRp.SetValue(dip, null); }
        }
        finally { Diplomacy.PairMode = mode0; }
    }
}
