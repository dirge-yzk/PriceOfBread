using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1557) c175gs 送電容量で削った分を電化率の目標へ入れる（旗 GridShareIntoElecFill）の単体の機構の試験。事前登録 measurements/m1557_20261203_prereg_gs.txt §4・§5。
/// 盤面＝英（種 41）を 1 四半期回し、州 0 の工場の電化率を全て 0・電力の財の発見の行を既知・電力の値を安く（電化の採算の内）・電力の生産者の前の月の産出を大きく（配給率 1）・
/// 電化インフラ 0・前の月の望み 0（敷設を起こさない）にして、EconomyStep.Run を 1 回だけ直に呼ぶ。望みは同じ盤面を容量∞で回した LastElecWant から取る。
/// 期待は手で書いた比（0.1）と FillInertia と電力の配給率から直接書く（エンジンの送電の比の局所を読まない）。</summary>
public class GridShareIntoElecFillTests
{
    private const double T1Flag = 1;   // 突然変異 μ0 はここを 0（旗 0＝何もしない実装）にする
    private const double CutRatio = 0.1;   // 容量÷望み（T1）
    private const double ElecSupply = 1e7; // 電力の生産者の前の月の産出（望みより十分大きい＝配給率 1）

    private static (World W, Region R) Board(double flag, double capacity)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.Coef.GridShareIntoElecFill = flag;
        var r = w.Regions[0];
        int e = Catalog.ElectricityId;
        void Know(int row)
        {
            if (row < 0) return;
            if (w.Discovered is not null && row < w.Discovered.Length) w.Discovered[row] = true;
            if (r.Discovered is not null && row < r.Discovered.Length) r.Discovered[row] = true;
        }
        foreach (var p in r.Producers)
        {
            p.ElecFill = 0;
            if (p.GoodId == e) { Know(p.DiscoveryRow); Know(p.OpenedByRow); }
        }
        var gen = r.Producers.Find(p => p.GoodId == e && p.SiteRow < 0 && !p.Bankrupt);
        Assert.True(gen is not null, "前提：州 0 に電力の生産者が無い");
        gen!.Output = ElecSupply;     // 電力の在庫は月の頭に全て消える（WearRatePerMonth 1）＝供給は前の月の産出の寄せ（採算 0 でも 0.85 倍が残る）
        Know(Catalog.DefaultDiscoveryRowOf(e));
        r.Markets[e].Price = 1e-6;    // 電化の採算の内（ElecBoost×財の値＞ElecPerOutput×電力の値）
        r.ElecInfraFill = 0;          // 実効の容量＝GridCapacity
        r.LastElecWant = 0;           // 前の月の望みから敷設を起こさない
        r.GridCapacity = capacity;
        return (w, r);
    }

    private static (World W, Region R) Ran(double flag, double capacity)
    {
        var (w, r) = Board(flag, capacity);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        return (w, r);
    }

    private static double Want()
    {
        var (_, r) = Ran(0, double.MaxValue);
        Assert.True(r.LastElecWant > 0, $"前提：電力の望みが正でない（{r.LastElecWant}）");
        return r.LastElecWant;
    }

    [Fact]
    public void T1_容量が望みの1割の州で電化率は配給率の1割へ寄る()
    {
        double want = Want();
        var (w, r) = Ran(T1Flag, want * CutRatio);
        Assert.Equal(want, r.LastElecWant);   // 盤面は決定的（同じ望み）
        double ration = r.Markets[Catalog.ElectricityId].LastRation.Value;
        // 前提：配給率は 1＝期待がエンジンの送電の比から独立している（腕の前の反証役の低の指摘 3）
        Assert.True(ration >= 1 - 1e-12, $"前提：電力の配給率 {ration} が 1 でない");
        double expected = w.Coef.FillInertia.Value * ration * CutRatio;
        int n = 0;
        foreach (var p in r.Producers)
        {
            if (!(p.ElecFill > 0)) continue;
            n++;
            Assert.True(System.Math.Abs(p.ElecFill - expected) <= 1e-9 * expected,
                $"電化率 {p.ElecFill}（財 {p.GoodId}）≠ 期待 {expected}（FillInertia×配給率×0.1）＝送電で削った分が電化率に入っていない");
        }
        Assert.True(n >= 3, $"対照の件数：電化率が正の工場 {n} < 3");
    }

    [Fact]
    public void T2_容量が望み以上の州は旗0と旗1で電化率がビットで同じ()
    {
        double want = Want();
        var (_, r0) = Ran(0, want * 2);
        var (_, r1) = Ran(1, want * 2);
        Assert.Equal(r0.Producers.Count, r1.Producers.Count);
        int n = 0;
        for (int i = 0; i < r0.Producers.Count; i++)
        {
            double a = r0.Producers[i].ElecFill, b = r1.Producers[i].ElecFill;
            Assert.True(System.BitConverter.DoubleToInt64Bits(a) == System.BitConverter.DoubleToInt64Bits(b),
                $"生産者 {i}（財 {r0.Producers[i].GoodId}）：旗 0 の電化率 {a} ≠ 旗 1 の {b}（削らない州で旗が効いた）");
            if (a > 0) n++;
        }
        Assert.True(n >= 3, $"対照の件数：電化率が正の工場 {n} < 3");
    }

    [Fact]
    public void T3_容量0の州は旗0と旗1とも電化率の目標が0()
    {
        foreach (double flag in new[] { 0.0, 1.0 })
        {
            var (_, r) = Ran(flag, 0);
            Assert.True(r.LastElecWant > 0, $"前提：旗 {flag} で電力の望みが正でない（{r.LastElecWant}）");
            foreach (var p in r.Producers)
                Assert.True(p.ElecFill == 0, $"旗 {flag}：容量 0 の州で電化率 {p.ElecFill}（財 {p.GoodId}）");
        }
    }
}
