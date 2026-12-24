using PriceOfBread.App;

namespace PriceOfBread.Tests;

/// <summary>計測の引数（--perf-quarters・--perf-ss）の数が読めない時は、落ちずに記録へ書いて今の値のまま進む。</summary>
public class PerfArgsTests
{
    [Fact]
    public void 読めない数では落ちず今の値のまま_読める数は通る()
    {
        var log = new List<string>();
        foreach (string bad in new[] { "", "四十", "4O", "40.5", "-3", "--perf-ss" }) Assert.Equal(40, PerfArgs.Quarters(bad, 40, log.Add));
        foreach (string bad in new[] { "", "abc", "0", "-1", "NaN", "Infinity" }) Assert.Equal(5.0, PerfArgs.LandScale(bad, 5.0, log.Add));
        Assert.Equal(12, log.Count);
        Assert.Equal(0, PerfArgs.Quarters("0", 40, log.Add));
        Assert.Equal(12, PerfArgs.Quarters("12", 40, log.Add));
        Assert.Equal(2.5, PerfArgs.LandScale("2.5", 5.0, log.Add));
        Assert.Equal(12, log.Count);
    }

    [Fact]
    public void 起動の引数の輪に落ちる読みが無い()
    {
        string s = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "Program.cs"));
        Assert.DoesNotMatch(@"\b(int|double|ulong|long|float)\.Parse\(", s);
    }
}
