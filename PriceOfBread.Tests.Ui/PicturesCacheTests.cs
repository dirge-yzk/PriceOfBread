using System.Collections.Concurrent;
using System.Reflection;
using PriceOfBread.App.Controls;

namespace PriceOfBread.Tests;

/// <summary>(2395) c379cg 絵の控え（<see cref="Pictures"/> の Cache）は多くの糸から同時に Load しても壊れない。
/// 画面を起こさない試験の環境では絵は読めず Load は null を返す＝読めない絵が null のまま控えられる働きをここで見る（絵そのものの読みは画面で見る＝未確認）。
/// 普通の辞書は同時の書き込みで例外か欠けが出うるが、毎回は起きない＝ストレスの試験だけを門にせず、控えの型が並びに強い辞書である事も見る。</summary>
public class PicturesCacheTests
{
    private static string Key(string tag, int i) => "avares://PriceOfBread.App/Assets/PicturesCacheTests_" + tag + "/" + i + ".png";

    [Fact]
    public void 多くの糸から同時に読んでも例外が出ず同じ鍵は同じ物で読めない絵はnullのまま()
    {
        string tag = Guid.NewGuid().ToString("N");
        const int Threads = 32, Keys = 601;   // 601 は素数＝糸ごとの刻み 2t+1 で全ての鍵を 1 度ずつ回る
        var errors = new ConcurrentQueue<Exception>();
        var seen = new ConcurrentDictionary<string, ConcurrentBag<object?>>();
        using var gate = new Barrier(Threads);
        var tasks = Enumerable.Range(0, Threads).Select(t => Task.Factory.StartNew(() =>
        {
            gate.SignalAndWait();
            // 糸ごとに違う順で全ての鍵を読む（同じ鍵の取り合いと、違う鍵の同時の書き込みの両方）
            for (int n = 0; n < Keys; n++)
            {
                int i = (n * (2 * t + 1) + t) % Keys;
                string k = Key(tag, i);
                try { seen.GetOrAdd(k, _ => new ConcurrentBag<object?>()).Add(Pictures.Load(k)); }
                catch (Exception e) { errors.Enqueue(e); }
            }
        }, TaskCreationOptions.LongRunning)).ToArray();
        Task.WaitAll(tasks);
        Assert.True(errors.IsEmpty, "例外 " + errors.Count + " 件：" + (errors.TryPeek(out var first) ? first.GetType().Name + " " + first.Message : ""));
        Assert.Equal(Keys, seen.Count);
        foreach (var (k, bag) in seen)
        {
            Assert.Equal(Threads, bag.Count);
            Assert.Single(bag.Distinct(ReferenceEqualityComparer.Instance));
            Assert.Null(bag.First());                 // この環境では読めない絵＝null
            Assert.Null(Pictures.Load(k));            // 後から読んでも同じ（null のまま）
        }
    }

    [Fact]
    public void 控えは並びに強い辞書で鍵つき()
    {
        var f = typeof(Pictures).GetField("Cache", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(f);
        Assert.Equal(typeof(ConcurrentDictionary<string, Avalonia.Media.IImage?>), f!.FieldType);
    }

    /// <summary>(2400) c380sm 読めない絵の null も控えに残る＝鍵が控えに値 null で入る（毎回ディスクと埋め込みを引き直さない）。突然変異：Load が控えを使わない形（GetOrAdd を外す）→赤。</summary>
    [Fact]
    public void 読めない絵のnullは鍵つきで控えに残る()
    {
        var f = typeof(Pictures).GetField("Cache", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(f);
        var cache = (ConcurrentDictionary<string, Avalonia.Media.IImage?>)f!.GetValue(null)!;
        string k = Key(Guid.NewGuid().ToString("N"), 7);
        Assert.False(cache.ContainsKey(k));
        Assert.Null(Pictures.Load(k));
        Assert.True(cache.TryGetValue(k, out var held), "読んだ鍵が控えに無い");
        Assert.Null(held);
    }
}
