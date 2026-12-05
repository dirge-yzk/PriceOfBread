using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1594) 高速化の残り（結果を変えない）の番人。
/// ・Log.Add($"…") は記録を切ると埋め込みの式を評価せず、入れると従来の $"…" と同じ文字列を積む。
/// ・FranchiseVoice の 1 回の走査は、旧の 2 回の AgeShare の式（期待値をここで組む）とビット一致。
/// </summary>
public class Sq1594FastPathTests
{
    private static int _evals;
    private static double Probe() { _evals++; return 1.5; }

    [Fact]
    public void 記録を切ると式を評価せず入れると従来の文字列と同じ()
    {
        var log = new EventLog { Enabled = false };
        _evals = 0;
        log.Add($"1800 {Probe():F1} {Probe()}");
        Assert.Equal(0, _evals);
        Assert.Equal(0, log.Count);
        log.Enabled = true;
        double x = 1.5;
        log.Add($"1800 {x:F1} {x} {"ab",4}|{x:0.00}");
        Assert.Equal(1, log.Count);
        Assert.Equal($"1800 {x:F1} {x} {"ab",4}|{x:0.00}", log[0]);
        log.Add($"{Probe()}");
        Assert.Equal(1, _evals);
        Assert.Equal(2, log.Count);
    }

    [Fact]
    public void 選挙の声は旧の2回の年齢の和の式とビット一致()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var c = w.Coef;
        int n = 0;
        foreach (var p in w.AllPops())
        {
            foreach (var s in Enum.GetValues<Suffrage>())
            {
                double gate = p.Closed ? 1.0 : InterestGroups.SuffrageGate(s, p.IsModernElite, c);
                double a21 = s >= Suffrage.Universal ? 0 : p.AgeShare(21, double.PositiveInfinity);
                double fem = s >= Suffrage.Universal ? 1.0 : a21 > 1e-300 ? 1.0 - p.AgeShare(21, double.PositiveInfinity, 1) / a21 : 0.5;
                Assert.Equal(BitConverter.DoubleToInt64Bits(gate * fem), BitConverter.DoubleToInt64Bits(InterestGroups.FranchiseVoice(p, s, c)));
                n++;
            }
        }
        Assert.True(n > 100, "対照の件数が足りない");
    }
}
