using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1800) c238fc 転落の連続化（設計 skeleton_1209 乙・上書き 17 (b) ④）の単体の機構の試験。
/// 落ちる人数＝通常の率×深さ×人数・深さ＝(線−1 人あたりの持ち金)÷線（0〜1）。床 0.7 と破産の閾値（0.1×物差し）での率の跳び（0.02→0.15・職人 0.03→0.15）は無い。
/// 盤面は試験の中で置く：英国の種 41 を 8 四半期回し、落ちる層の所得を 0 にして物差し＝(1−f)×平民の平均にし、1 人あたりの持ち金を物差しの x 倍に置く。
/// 期待は試験の側で手で書く（エンジンの関数を呼ばない）。事前登録 measurements/m1800_20261212_prereg_fc.txt。
/// </summary>
public class FallContinuousTests
{
    private static Simulation Board()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        // 転落だけを残す（昇格・職探し・小商い・職人の衰え・聖職の出入り・昇進は 0）
        c.CapitalRiseRatePerQuarter = new RatePerQuarter(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
        c.PettyEntryRatePerQuarter = new RatePerQuarter(0); c.ArtisanDeclineRatePerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
        c.PromotionSpeedPerQuarter = new RatePerQuarter(0);
        var r = sim.World.Region;
        Assert.True(r.InvestorPopIndex >= 0 && r.ArtisanPopIndex >= 0, "盤面に資本家か職人の席が無い");
        foreach (int i in new[] { r.InvestorPopIndex, r.ArtisanPopIndex })
        {
            Assert.True(r.Pops[i].Size > 1e-3, $"盤面の {r.Pops[i].ClassName} が空");
            r.Pops[i].EarnedPerMonth = new MoneyPerMonth(0);
            r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(0);
        }
        Assert.Equal(1.0, c.FallAnchorCommonerMean);
        return sim;
    }

    // 試験の側の物差し：閉じた上流（貴族・聖職者）を除く POP の 1 人あたりの持ち金（負は 0）×(1−f)（所得 0 の層）
    private static double Anchor(Region r, Coefficients c)
    {
        double n = 0, s = 0;
        foreach (var p in r.Pops) if (!p.Closed) { n += p.Size; s += System.Math.Max(0, p.Savings.Value); }
        return (1 - c.FallAnchorReform) * s / n;
    }

    /// <summary>1 人あたりの持ち金を物差しの x 倍に置く（置くと平均が動く＝不動点へ反復）。</summary>
    private static void Place(Region r, int idx, double x, Coefficients c)
    {
        var p = r.Pops[idx];
        for (int it = 0; it < 60; it++) p.SetSavings(x * Anchor(r, c) * p.Size);
        Assert.True(System.Math.Abs(p.Savings.Value / p.Size - x * Anchor(r, c)) <= 1e-9 * x * Anchor(r, c), "置いた持ち金が物差しの x 倍に収まらない");
    }

    /// <summary>idx の層を x に置いて 1 回の社会移動で落ちた人数÷人数。</summary>
    private static double DropShare(int which, double x)
    {
        var sim = Board();
        var c = sim.World.Coef; var r = sim.World.Region;
        int idx = which == 0 ? r.InvestorPopIndex : r.ArtisanPopIndex;
        Place(r, idx, x, c);
        double size0 = r.Pops[idx].Size;
        Meritocracy.Step(sim.World, c);
        return (size0 - r.Pops[idx].Size) / size0;
    }

    private static double UpRate => new Coefficients().UpperFallRatePerQuarter.Value;
    private static double MidRate => new Coefficients().MiddleFallRatePerQuarter.Value;
    private static double UpLine => new Coefficients().UpperFallThreshold;
    private static double MidLine => new Coefficients().MiddleFallThreshold;

    [Fact]
    public void G1_資本家は旧の破産の線の上と下で落ちる割合が跳ばない()
    {
        double above = DropShare(0, 0.101), below = DropShare(0, 0.099);
        Assert.True(above > 0.5 * UpRate, $"前提：線の下の資本家が落ちない（{above:E3}）");
        Assert.True(System.Math.Abs(below - above) <= 0.1 * UpRate, $"旧の破産の線（0.1×物差し）で落ちる割合が跳んだ（上 {above:E4}・下 {below:E4}・率 {UpRate}）");
    }

    [Fact]
    public void G2_資本家の持ち金が線に近づくと落ちる割合は0へ近づく()
    {
        double d = DropShare(0, UpLine * (1 - 1e-3));
        Assert.True(d >= -1e-12, $"落ちる割合が負（{d:E3}）");
        Assert.True(d > 0, $"前提：線のすぐ下に置いた資本家がエンジンの線の下に入っていない（{d:E3}）＝試験の物差しがエンジンより大きい");
        Assert.True(d <= 0.05 * UpRate, $"線のすぐ下で落ちる割合が 0 へ近づかない（{d:E4}・率 {UpRate}）＝深さの床か深さの裏返し");
    }

    [Fact]
    public void G3_資本家の持ち金が線の半分なら落ちる割合は率の半分()
    {
        double d = DropShare(0, 0.5 * UpLine);
        Assert.True(d >= 0.45 * UpRate && d <= 0.55 * UpRate, $"線の半分で落ちる割合 {d:E4} が 率×0.5＝{0.5 * UpRate:E4} から外れた（深さが (線−持ち金)÷線 でない）");
    }

    [Fact]
    public void G4_職人も旧の破産の線の上と下で落ちる割合が跳ばない()
    {
        double above = DropShare(1, 0.101), below = DropShare(1, 0.099);
        double depth = (MidLine - 0.1) / MidLine;
        Assert.True(above > 0.5 * MidRate * depth, $"前提：線の下の職人が落ちない（{above:E3}）");
        Assert.True(System.Math.Abs(below - above) <= 0.1 * MidRate, $"職人が旧の破産の線で跳んだ（上 {above:E4}・下 {below:E4}・率 {MidRate}）");
    }

    [Fact]
    public void G5_転落で動いた人数と持ち金の和が保たれる()
    {
        var sim = Board();
        var c = sim.World.Coef; var r = sim.World.Region;
        Place(r, r.InvestorPopIndex, 0.3 * UpLine, c);
        Place(r, r.ArtisanPopIndex, 0.3 * MidLine, c);
        double n0 = 0, s0 = 0;
        foreach (var reg in sim.World.Regions) foreach (var p in reg.Pops) { n0 += p.Size; s0 += p.Savings.Value; }
        double cap0 = r.Pops[r.InvestorPopIndex].Size;
        Meritocracy.Step(sim.World, c);
        double n1 = 0, s1 = 0;
        foreach (var reg in sim.World.Regions) foreach (var p in reg.Pops) { n1 += p.Size; s1 += p.Savings.Value; }
        Assert.True(r.Pops[r.InvestorPopIndex].Size < cap0, "前提：資本家が落ちていない");
        Assert.True(System.Math.Abs(n1 - n0) <= 1e-9 * n0, $"人数の和が変わった（{n0}→{n1}）");
        Assert.True(System.Math.Abs(s1 - s0) <= 1e-9 * System.Math.Abs(s0), $"持ち金の和が変わった（{s0}→{s1}）");
    }

    [Fact]
    public void G6_計器は同じ盤面に旧と新の規則を当てた人数を書く()
    {
        var sim = Board();
        var c = sim.World.Coef; var r = sim.World.Region;
        const double x = 0.05;   // 旧の破産の線（0.1×物差し）の下
        Place(r, r.InvestorPopIndex, x, c);
        var cap = r.Pops[r.InvestorPopIndex];
        string[] head = Instruments.RmAnchorHeader.TrimStart('\t').Split('\t');
        string[] cell = Instruments.RmAnchorTail(r, c).Split('\t');
        Assert.Equal(head.Length, cell.Length);
        double Col(string name) => double.Parse(cell[System.Array.IndexOf(head, name)], System.Globalization.CultureInfo.InvariantCulture);
        double depth = (UpLine - x) / UpLine, f = c.FallAnchorReform;
        double contK = UpRate * depth * cap.Size, stepK = 0.15 * ((1 - f) + f * depth) * cap.Size;
        Assert.True(System.Math.Abs(Col("capFallContK") - contK) <= 1e-6 * contK, $"capFallContK {Col("capFallContK")} ≠ 手の {contK}");
        Assert.True(System.Math.Abs(Col("capFallStepK") - stepK) <= 1e-6 * stepK, $"capFallStepK {Col("capFallStepK")} ≠ 手の {stepK}");
    }
}
