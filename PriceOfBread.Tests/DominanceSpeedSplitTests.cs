using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1408) 項 3（B13）：旧 DominanceSpeed を 3 本に分けた（DominanceIntegralSpeed・RuleRelaxSpeed・TreatyPortFadeSpeed）。
/// (1740) c220tp：条約港の専用の速さ TreatyPortFadeSpeed を消し、外国の持分の風化は RuleRelaxSpeed を読む（㉜・旧の規則の番人の書き換え）。
/// 2 本を別の値にしても、外国の持分の風化は RuleRelaxSpeed だけを読む（DominanceIntegralSpeed と取り違えると赤）。
/// 型の試験：2 本とも四半期あたりの割合の型で、既定は 2 本とも 0.025・TreatyPortFadeSpeed の欄は無い。
/// </summary>
public class DominanceSpeedSplitTests
{
    [Fact]
    public void 二本は四半期あたりの割合の型で既定は旧の値()
    {
        var c = new Coefficients();
        Assert.Equal(0.025, c.DominanceIntegralSpeed.Value);
        Assert.Equal(0.025, c.RuleRelaxSpeed.Value);
        foreach (var n in new[] { "DominanceIntegralSpeed", "RuleRelaxSpeed" })
            Assert.Equal(typeof(FractionPerQuarter), typeof(Coefficients).GetField(n)!.FieldType);
        Assert.Null(typeof(Coefficients).GetField("DominanceSpeed"));
        Assert.Null(typeof(Coefficients).GetField("TreatyPortFadeSpeed"));   // (1740) 専用の速さは消した
    }

    [Fact]
    public void 外国の持分の風化は支配の寄りの速さだけを読む()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        sim.StartWarmup();
        var d = sim.Diplomacy;
        sim.Coef.DominanceIntegralSpeed = FractionPerQuarter.FromQuarter(0.4);
        sim.Coef.RuleRelaxSpeed = FractionPerQuarter.FromQuarter(0.033);
        var sc = NationalScore.ScoresByPower(d);
        var owner = d.Powers.Where(p => p.Nation != null).OrderByDescending(p => sc[p.Id]).First();
        var pick = d.Powers.Where(p => p.Nation != null && p != owner).OrderBy(p => sc[p.Id]).Last();
        var region = pick.Nation!.Regions[0];
        region.ForeignRulers = [owner.BaseName.Length > 0 ? owner.BaseName : owner.Name]; region.ForeignShares = [0.8];
        double ratio = sc[pick.Id] / (sc[pick.Id] + sc[owner.Id]);
        Assert.InRange(ratio, 0.05, 0.95);   // 前提：比が端に張り付かない（取り違えの差が見える）
        double expected = 0.8 * (1.0 - 0.033 * ratio);
        d.ForeignShareFade(sim.Coef, 3);
        Assert.Equal(expected, region.ForeignShares[0], 12);
    }

    // (1414) c151wr 項 5（B13）：Politics の 2 本（支配度の積分＝DominanceIntegralSpeed・4 区分の目標への寄り＝RuleRelaxSpeed）を別の値で読む。
    // 3 本が同じ 0.025 のままだと取り違えても緑＝2 本を別の値にして、同じ 1 四半期の踏みで支配度の増分と区分の増分を別々に確かめる。

    private static (double dRegion, double ungov) OneStep(double integral, double relax)
    {
        var sim = new Simulation(OpeningFixture.Named("フランス").ToScenario(1789), new NullAgent());
        var w = sim.World; var c = w.Coef;
        c.DominanceIntegralSpeed = FractionPerQuarter.FromQuarter(integral);
        c.RuleRelaxSpeed = FractionPerQuarter.FromQuarter(relax);
        w.Coercion = 0.5 * System.Math.Max(1.0, c.PoliticalReferencePop) * c.CrimeOrderPerPop;   // (1903) 州の秩序＝R（切る前の被覆 0.5）：闘争度がどの州も同じなら無統治の目標は 0.5×(1−到達)
        foreach (var rg in w.Regions) foreach (var p in rg.Pops) p.Militancy = 0.1;
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.RuleInit = [1.0, 0.0, 0.0, 0.0]; r.Dominance = 0.5; }
        Politics.CheckSecession(w, c, 0.0); Politics.StepRuleShares(w, c);
        var m = w.Regions.Single(r => r.Name == "マルセイユ");
        return (m.Dominance - 0.5, m.Rule[3]);
    }

    [Fact]
    public void 支配度の積分と区分の寄りは別の速さを読む()
    {
        var (d1, u1) = OneStep(0.1, 0.1);
        var (d4, u4) = OneStep(0.4, 0.1);   // 積分だけ 4 倍
        var (_, u9) = OneStep(0.1, 0.3);    // 区分の寄りだけ 3 倍
        Assert.True(System.Math.Abs(d1) > 1e-6, $"前提が崩れた：支配度が動かない（{d1}）");
        Assert.Equal(4.0, d4 / d1, 6);                                  // 支配度の増分は積分の速さに比例し、区分の速さに依らない
        Assert.Equal(u1, u4, 12);                                       // 区分は積分の速さに依らない
        Assert.Equal(3.0, u9 / u1, 6);                                  // 区分の増分は寄りの速さに比例
        Assert.InRange(u1, 0.0030, 0.0032);                             // 無統治の目標 0.5×(1−0.93813)×0.1（RuleSharesFormTests の D2 と同じ盤面・速さだけ別）
    }
}
