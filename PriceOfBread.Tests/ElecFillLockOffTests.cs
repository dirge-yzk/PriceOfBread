using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1564) c176ef 電化の錠を外す（ElecFillIrreversibility 1→0・read_power_bugs_1202 ①-2）の単体の機構の試験。事前登録 measurements/m1564_20261203_prereg_ef.txt。
/// 盤面＝英（種 41）を 1 四半期回し、州 0 の生産者の電化率を手で置いて、EconomyStep.Run を 1 回だけ直に呼ぶ。
/// 期待は置いた電化率と FillInertia から直接書く（エンジンの局所を読まない）：目標 0 なら 1 か月で 起点×(1−FillInertia)。</summary>
public class ElecFillLockOffTests
{
    private const double Start = 0.8;   // 置いた電化率（T1・T2）

    private static (World W, Region R) Sim(double? lockOverride)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        if (lockOverride is double v) w.Coef.ElecFillIrreversibility = v;   // null＝既定のまま（既定が 1 に戻ると T1・T2 が赤）
        return (w, w.Regions[0]);
    }

    /// <summary>目標 0 の盤面：電力の値を極端に高くして電化の採算の外へ置く（電力の買い 0＝目標 0）。</summary>
    private static (World W, Region R) TargetZeroBoard(double? lockOverride)
    {
        var (w, r) = Sim(lockOverride);
        r.Markets[Catalog.ElectricityId].Price = 1e30;
        foreach (var p in r.Producers) p.ElecFill = Start;
        return (w, r);
    }

    private static double Expected(World w) => Start * (1 - w.Coef.FillInertia.Value);

    [Fact]
    public void T1_動く生産者で目標0なら既定で電化率が下がる()
    {
        var (w, r) = TargetZeroBoard(null);
        var wasAwake = new bool[r.Producers.Count];
        for (int i = 0; i < r.Producers.Count; i++)
            wasAwake[i] = EconomyStep.SleepState(r, r.Producers[i], w.Coef) == 0;   // 眠り（1）と目覚め（2＝0 へ戻す）を除く
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double expected = Expected(w);
        int n = 0;
        for (int i = 0; i < r.Producers.Count; i++)
        {
            var p = r.Producers[i];
            if (!wasAwake[i] || !(p.Output > 0 || p.DesiredOutput > 0)) continue;
            n++;
            Assert.True(System.Math.Abs(p.ElecFill - expected) <= 1e-12,
                $"動く生産者（財 {p.GoodId}）の電化率 {p.ElecFill} ≠ 期待 {expected}（{Start}×(1−FillInertia)）＝目標 0 で電化率が下がらない（錠が残っている）");
        }
        Assert.True(n >= 3, $"対照の件数：動く生産者 {n} < 3");
    }

    [Fact]
    public void T2_休んだ生産者で目標0なら既定で電化率が下がる()
    {
        var (w, r) = TargetZeroBoard(null);
        var idle = new System.Collections.Generic.List<Producer>();
        foreach (var p in r.Producers)
        {
            if (idle.Count >= 5) break;
            if (p.IsRgo || p.Bankrupt || !(p.Output > 0)) continue;
            p.Bankrupt = true;        // 倒産＝眠りでない（SleepState 0）・この月の産出 0・作りたい量は書かれない
            p.DesiredOutput = 0;
            idle.Add(p);
        }
        Assert.True(idle.Count >= 3, $"前提：休ませた工場 {idle.Count} < 3");
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double expected = Expected(w);
        foreach (var p in idle)
        {
            Assert.True(p.Output == 0 && p.DesiredOutput == 0, $"前提：工場（財 {p.GoodId}）が休んでいない（産出 {p.Output}・作りたい量 {p.DesiredOutput}）");
            Assert.True(System.Math.Abs(p.ElecFill - expected) <= 1e-12,
                $"休んだ工場（財 {p.GoodId}）の電化率 {p.ElecFill} ≠ 期待 {expected}＝休んだ月に電化率が下がらない（錠が残っている）");
        }
    }

    /// <summary>電化の採算の内の盤面（電力を安く・解禁・発電の産出を大きく）。電化率を startFill に置き、送電の容量を gridCap に置く。</summary>
    private static (World W, Region R) CheapElecBoard(double? lockV, double startFill, double gridCap)
    {
        var (w, r) = Sim(lockV);
        int e = Catalog.ElectricityId;
        void Know(int row)
        {
            if (row < 0) return;
            if (w.Discovered is not null && row < w.Discovered.Length) w.Discovered[row] = true;
            if (r.Discovered is not null && row < r.Discovered.Length) r.Discovered[row] = true;
        }
        foreach (var p in r.Producers)
        {
            p.ElecFill = startFill;
            if (p.GoodId == e) { Know(p.DiscoveryRow); Know(p.OpenedByRow); }
        }
        var gen = r.Producers.Find(p => p.GoodId == e && p.SiteRow < 0 && !p.Bankrupt);
        Assert.True(gen is not null, "前提：州 0 に電力の生産者が無い");
        gen!.Output = 1e7;
        Know(Catalog.DefaultDiscoveryRowOf(e));
        r.Markets[e].Price = 1e-6;    // 電化の採算の内
        r.ElecInfraFill = 0;          // 実効の容量＝GridCapacity
        r.LastElecWant = 0;
        r.GridCapacity = gridCap;
        return (w, r);
    }

    [Fact]
    public void T3_目標が上なら係数0と1で電化率がビットで同じ()
    {
        (World W, Region R) Ran(double lockV)
        {
            var (w, r) = CheapElecBoard(lockV, 0, double.MaxValue);   // 電化率 0＝目標（≧0）は今より上か同じ＝歩みは負にならない
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return (w, r);
        }
        var (_, r0) = Ran(0);
        var (_, r1) = Ran(1);
        Assert.Equal(r0.Producers.Count, r1.Producers.Count);
        int n = 0;
        for (int i = 0; i < r0.Producers.Count; i++)
        {
            double a = r0.Producers[i].ElecFill, b = r1.Producers[i].ElecFill;
            Assert.True(System.BitConverter.DoubleToInt64Bits(a) == System.BitConverter.DoubleToInt64Bits(b),
                $"生産者 {i}（財 {r0.Producers[i].GoodId}）：係数 0 の電化率 {a} ≠ 係数 1 の {b}（上がる歩みに錠が掛かった）");
            if (a > 0) n++;
        }
        Assert.True(n >= 3, $"対照の件数：電化率が上がった工場 {n} < 3");
    }
    /// <summary>(1564) 反証役の指摘（中）で足した：目標が 0 と今の値の間（送電の容量が望みの半分＝目標は配給率×1/2）。
    /// 既定では電化率 1 から 1−FillInertia×(1−1/2) へ下がる（0 にも 1 にも行かない）。係数 1 なら 1 のまま＝赤。〈目標 0 の時だけ錠を外す〉実装（μ4）も赤。</summary>
    [Fact]
    public void T4_送電の容量が望みの半分なら既定で電化率が間まで下がる()
    {
        var (w0, r0) = CheapElecBoard(null, 1.0, double.MaxValue);   // 同じ盤面で望みを測る（望みは容量で削る前の量）
        EconomyStep.Run(r0, w0.Coef, 1.0, w0.Bank, w0);
        double want = r0.LastElecWant;
        Assert.True(want > 0, $"前提：電力の望み {want} が 0");
        var (w, r) = CheapElecBoard(null, 1.0, 0.5 * want);
        var wasAwake = new bool[r.Producers.Count];
        for (int i = 0; i < r.Producers.Count; i++)
            wasAwake[i] = EconomyStep.SleepState(r, r.Producers[i], w.Coef) == 0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.True(System.Math.Abs(r.LastElecWant - want) <= 1e-9 * want, $"前提：望みが盤面ごとに違う（{r.LastElecWant}≠{want}）");
        double fi = w.Coef.FillInertia.Value;
        double expected = 1.0 - fi * (1.0 - 0.5);   // 目標＝配給率 1×送電の比 1/2
        int mid = 0, stuck = 0;
        for (int i = 0; i < r.Producers.Count; i++)
        {
            if (!wasAwake[i]) continue;
            double f = r.Producers[i].ElecFill;
            if (System.Math.Abs(f - expected) <= 1e-9) mid++;
            if (f == 1.0) stuck++;
        }
        Assert.True(stuck == 0, $"電化率が 1 のまま下がらない生産者 {stuck}（目標が 0 と 1 の間で錠が残っている）");
        Assert.True(mid >= 3, $"電化率が 1−FillInertia×1/2＝{expected} まで下がった生産者 {mid} < 3");
    }
}
