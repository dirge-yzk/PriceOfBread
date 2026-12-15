using System.Collections;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(seed-split 2026-12-15) 種を1つずつ別の機械で回して束ねる口（Runner の selfplay-seed／selfplay-combine）の試験。
/// ① 書き出し→読み戻しで <see cref="MatchResult"/> の全ての欄がビットで戻る（反射で全ての欄に別々の値を入れた試合と、本物の短い試合）。
/// ② 種ごとに回して書き出し・読み戻して束ねた報告＝まとめて回した報告（<see cref="BatchReport.Write"/> の文字が全て同じ）。
/// 期待は書き出しの実装から作らない：比べるのは元の値（ビット・件数・行）そのもの。短い四半期（<see cref="Quarters"/>）で重くしない。</summary>
public class SeedSplitTests
{
    private const int Quarters = 8;
    private static readonly Lazy<MatchResult[]> Separate = new(() => [SelfPlayMatch.Run(1, Quarters, null, lean: true), SelfPlayMatch.Run(2, Quarters, null, lean: true)]);

    private static MatchResultCodec.SeedFile RoundTrip(MatchResultCodec.SeedFile f)
    {
        using var ms = new MemoryStream();
        MatchResultCodec.Write(ms, f);
        ms.Position = 0;
        return MatchResultCodec.Read(ms);
    }

    // ── 比べ方：記録型は主コンストラクタの引数ごと・double はビット・列は件数と行（BoundedList は件数と持っている行が違う＝両方） ──
    private static void AssertSame(object? want, object? got, string path)
    {
        if (want is null) { Assert.True(got is null, $"{path}: null のはず"); return; }
        Assert.True(got is not null, $"{path}: null になった");
        switch (want)
        {
            case double d:
                Assert.True(BitConverter.DoubleToInt64Bits(d) == BitConverter.DoubleToInt64Bits((double)got!), $"{path}: {d:R} が {(double)got!:R}（ビットが違う）");
                return;
            case string or int or long or ulong or bool or Enum:
                Assert.True(want.Equals(got), $"{path}: {want} が {got}");
                return;
            case IReadOnlyList<string> sl when want is not string:
                var gl = Assert.IsAssignableFrom<IReadOnlyList<string>>(got);
                Assert.True(sl.Count == gl.Count, $"{path}: 件数 {sl.Count} が {gl.Count}");
                Assert.Equal(sl.ToList(), gl.ToList());
                Assert.Equal(want.GetType().Name == "BoundedList", got!.GetType().Name == "BoundedList");
                if (sl.Count > 0) Assert.Equal(sl[^1], gl[^1]);   // 報告が読む「最後の行」（BoundedList は持っている行の最後へ寄せる）
                return;
            case IEnumerable we:
                var wa = we.Cast<object?>().ToList();
                var ga = ((IEnumerable)got!).Cast<object?>().ToList();
                Assert.True(wa.Count == ga.Count, $"{path}: 件数 {wa.Count} が {ga.Count}");
                for (int i = 0; i < wa.Count; i++) AssertSame(wa[i], ga[i], $"{path}[{i}]");
                return;
        }
        var t = want.GetType();
        Assert.Equal(t, got!.GetType());
        foreach (var p in MatchResultCodec.RecordCtor(t).GetParameters())
            AssertSame(t.GetProperty(p.Name!)!.GetValue(want), t.GetProperty(p.Name!)!.GetValue(got), $"{path}.{p.Name}");
    }

    // ── 全ての欄に別々の（境目の）値を入れた試合を反射で作る＝欄を足しても試験が自動で覆う ──
    private static readonly double[] Doubles =
    [
        -0.0, double.Epsilon, double.MaxValue, double.NegativeInfinity, double.PositiveInfinity, 0.1 + 0.2, 1.0 / 3.0,
        BitConverter.Int64BitsToDouble(0x7FF8_0000_0000_1234),   // 中身のある NaN
        -1e-310, 2.0 / 3.0 * 1e300, Math.PI,
    ];

    private static object? Make(Type t, ref int salt, string name)
    {
        salt++;
        if (t == typeof(double)) return Doubles[salt % Doubles.Length];
        if (t == typeof(int)) return salt % 2 == 0 ? int.MinValue + salt : int.MaxValue - salt;
        if (t == typeof(long)) return long.MinValue + salt;
        if (t == typeof(ulong)) return ulong.MaxValue - (ulong)salt;
        if (t == typeof(bool)) return salt % 2 == 1;
        if (t == typeof(string)) return $"{name}「欄{salt}」\t\"引用\"\\\n改行・😀";
        if (t.IsEnum) { var vs = Enum.GetValues(t); return vs.GetValue(vs.Length - 1 - salt % vs.Length); }
        if (t == typeof(long[])) return new long[] { long.MinValue, salt, long.MaxValue, 0 };
        if (t == typeof(IReadOnlyList<string>))
            return name == nameof(MatchResult.Anomalies)
                ? SelfPlayMatch.BoundedList.Restore([$"異常{salt}", "最後の行"], 70)   // 件数 70・持っている行 2
                : new List<string> { $"行{salt}", "", "二行目\n" };
        if (t == typeof(IReadOnlyList<NationStanding>))
        {
            var l = new List<NationStanding>();
            for (int k = 0; k < 2; k++) l.Add((NationStanding)MakeRecord(typeof(NationStanding), ref salt));
            return l;
        }
        throw new NotSupportedException($"試験が値を作れない型：{t}（{name}）＝この試験に足す");
    }

    private static object MakeRecord(Type t, ref int salt)
    {
        var ps = MatchResultCodec.RecordCtor(t).GetParameters();
        var args = new object?[ps.Length];
        for (int i = 0; i < ps.Length; i++) args[i] = Make(ps[i].ParameterType, ref salt, ps[i].Name!);
        return MatchResultCodec.RecordCtor(t).Invoke(args);
    }

    [Fact]
    public void 全ての欄に別々の値を入れた試合が書き出しと読み戻しでビットまで戻る()
    {
        int salt = 0;
        var m = (MatchResult)MakeRecord(typeof(MatchResult), ref salt);
        foreach (double? ir in new double?[] { null, 0.035, -0.0 })
        {
            var f = new MatchResultCodec.SeedFile(m, ir, "Foo=1.5・Bar=2", 7);
            var g = RoundTrip(f);
            AssertSame(f.Match, g.Match, "match");
            AssertSame(f.InterestRate, g.InterestRate, "interestRate");
            Assert.Equal(f.CoefOverride, g.CoefOverride);
            Assert.Equal(f.AgeBands, g.AgeBands);
        }
        // 省ける欄（null の列）も戻る
        var n = m with { StandingsAt1914 = null, StandingsAt1820 = null, Jumps = null, Cost = null };
        AssertSame(n, RoundTrip(new MatchResultCodec.SeedFile(n, null, "", 11)).Match, "match(null)");
    }

    [Fact]
    public void 本物の短い試合が書き出しと読み戻しでビットまで戻る()
    {
        foreach (var m in Separate.Value)
            AssertSame(m, RoundTrip(new MatchResultCodec.SeedFile(m, null, Coefficients.OverrideSummary(), Pop.Layout.Bands)).Match, $"seed{m.Seed}");
    }

    [Fact]
    public void 種ごとに回して読み戻し束ねた報告はまとめて回した報告と同じ()
    {
        var batch = SelfPlayMatch.RunMatches(2, Quarters, null, 2, 1);
        var sep = Separate.Value.Select(m => RoundTrip(new MatchResultCodec.SeedFile(m, null, Coefficients.OverrideSummary(), Pop.Layout.Bands)).Match).ToArray();
        string Report(IReadOnlyList<MatchResult> ms)
        {
            var sw = new StringWriter();
            int rc = BatchReport.Write(ms, Quarters, null, 1, null, sw);
            return $"rc={rc}\n{sw}";
        }
        string a = Report(batch), b = Report(sep);
        Assert.Contains("=== バッチ自己対戦 seeds 1..2", a);
        Assert.Equal(a, b);
    }
}
