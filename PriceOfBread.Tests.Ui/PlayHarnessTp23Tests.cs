using System;
using System.Linq;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1883) c260ph テストプレイ N3・N4 と軍事費の段の注の機構の試験（盤面は試験の中で置く）。期待は手計算・別の式から作る。</summary>
public class PlayHarnessTp23Tests
{
    private static (MultiNationSim sim, World w) Board()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        return (sim, sim.Nations[0].World);
    }

    private static string Report(MultiNationSim sim)
    {
        var sb = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new System.Collections.Generic.List<string>(), 0, null);
        return sb.ToString();
    }

    [Fact]
    public void T1_追い風0の法の行も報告の政治の表に出る()
    {
        var (sim, w) = Board();
        var zero = Enum.GetValues<PolicyAxis>().Where(a => Math.Abs(PolicyPreferences.NetSupport(w, a, true)) < 1e-9).ToList();
        Assert.True(zero.Count > 0, "前提が崩れた：この盤面に追い風 0 の軸が無い");
        string r = Report(sim);
        string table = r[r.IndexOf("---- 政治：", StringComparison.Ordinal)..r.IndexOf("---- 主食", StringComparison.Ordinal)];
        foreach (var ax in zero)
            Assert.Contains(table.Split('\n'), l => l.TrimStart().StartsWith(ax.ToString() + " ") && l.Contains("追い風 0"));
        int axes = Enum.GetValues<PolicyAxis>().Length;
        Assert.Equal(axes, table.Split('\n').Count(l => l.StartsWith("  ") && l.Contains("次の一歩")));   // 全ての軸に 1 行（0 の軸も落ちない）
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    public void T2_軍事費の目標が有限でなければ置かない(string raw)
    {
        var (_, w) = Board();
        w.Policy.MilitarySpendingTarget = 0.5;
        string r = PlayHarness.ApplyKeyValue(w, $"MilitarySpendingTarget={raw}");
        Assert.StartsWith("⚠", r); Assert.Contains("有限の数でない＝置かない", r);
        Assert.Equal(0.5, w.Policy.MilitarySpendingTarget, 9);
    }

    [Fact]
    public void T3_軍事費の行に段に丸まる注が出る()
    {
        var (sim, w) = Board();
        w.Policy.MilitarySpendingTarget = 0.1;   // 0.1×4＝0.4 → 四捨五入 0、下限 1 段 → 手計算で 25%
        string line = Report(sim).Split('\n').First(l => l.StartsWith("軍事費（合計"));
        Assert.Contains("25% 刻みの段に丸まる", line);
        Assert.Matches(@"置いた目標 10\s?% は 25\s?% の段", line);   // P0 の書式は文化で % の前の空白が違う
    }
}
