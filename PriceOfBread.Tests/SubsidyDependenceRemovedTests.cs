using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1820) c244sd 補助への依存の倍率を消した線の門（単体の機構の試験・盤面は試験の中で置く）。
/// 事前登録 measurements/m1820_20261212_prereg_sd.txt。台帳 A075（作者 12-12「投資と同じ形にしても、そこまで影響がないのであれば、そちらと合流させてもよい。」）・
/// 一掃の名簿 57・234・235。旧の規則＝補助か国営の赤字の肩代わりで支えられた月に依存を月 0.007 積み、能力を 1−0.4×依存 で削った。
/// 新しい規則＝支えられても能力は削られない。補助の払い（民間の赤字×補助の率×払える率）は変えない。
/// 突然変異（measurements/m1820_20261212_mut_sd.txt）：μ1 旧の倍率を局所の数えで戻す→G1・G2・μ2 補助の率×0.5→G3・μ3 国営の肩代わりの月だけ能力×0.9→G2。</summary>
public class SubsidyDependenceRemovedTests
{
    private const int MonthsRun = 24;

    private static bool LaborFactory(Producer s) => s.BuysLabor && !s.IsRgo && !Catalog.IsLaborGood(s.GoodId) && s.Inputs.Count > 0 && s.Productivity > 0
        && s.Scale > 0 && !s.Bankrupt && s.BuiltScale <= 0 && s.LandShares is null;

    /// <summary>盤面：フランスの種を 1 か月回し、席の道と規模の経済を閉じる（能力÷(頭数×生産性)＝能力の倍を読むため）。選んだ工場の財の値段を毎月 1e-6 に置いて赤字にする（州の経済だけを回す盤面＝投入の在庫が細り、旧の木の実測で 13 か月目まで赤字・以後は産出 0＝対照は支えられた月 12 以上）。</summary>
    private static (Simulation Sim, int P) Board(int seed)
    {
        var sim = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent());
        sim.Run(1);
        var c = sim.World.Coef; c.FactorySlots = 0; c.ScaleEconomyGain = 0;
        var r = sim.World.Region;
        int p = -1;
        for (int i = 0; i < r.Producers.Count; i++) if (LaborFactory(r.Producers[i])) { p = i; break; }
        Assert.True(p >= 0, "対照：労働を買う民間の工場が盤面に無い");
        foreach (var s in r.Producers) s.SubsidyRate = new Share(0.0);
        return (sim, p);
    }

    private readonly record struct MonthRow(double Ratio, double SubsidySpent, double StateFactorySpent, double Revenue, double Cost, double Expected, double StateShare);

    /// <summary>1 か月ずつ回す。月ごとに選んだ工場の能力の倍（能力÷(頭数×生産性)）と、国庫の補助の払い・旧の式で写した払いを控える。</summary>
    private static MonthRow[] Run(Simulation sim, int p)
    {
        var w = sim.World; var r = w.Region; var pr = r.Producers[p];
        var rows = new MonthRow[MonthsRun];
        for (int m = 0; m < MonthsRun; m++)
        {
            r.Markets[pr.GoodId].Price = 1e-6;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            double ratio = pr.HeadsLastMonth > 0 && pr.Productivity > 0 ? pr.Capacity / (pr.HeadsLastMonth * pr.Productivity) : double.NaN;
            double stFrac = World.StateProfitShare(pr);
            // 旧の式の写し（EconomyStep の補助の払い）：民間の赤字 privLoss＝付加価値×(1−国の取り分)・補助の率 subRate＝補助の率×払える率・払い＝−privLoss×subRate。
            double va = pr.LastRevenue - pr.LastCost;   // 赤字の月は賃金 0＝LastCost は投入の費用だけ
            double subRate = pr.SubsidyRate.Value * w.FiscalFundingRatio.Value;
            double expected = va < 0 && subRate * (1.0 - stFrac) > 1e-12 ? -(va * (1.0 - stFrac)) * subRate : 0.0;
            rows[m] = new MonthRow(ratio, r.StateSpent[(int)TreasuryCat.Subsidy], r.StateSpent[(int)TreasuryCat.StateFactory], pr.LastRevenue, pr.LastCost, expected, stFrac);
        }
        return rows;
    }

    private static void SameCapacity(MonthRow[] a, MonthRow[] b, string who)
    {
        int compared = 0;
        for (int m = 0; m < MonthsRun; m++)
        {
            if (double.IsNaN(a[m].Ratio) || double.IsNaN(b[m].Ratio)) continue;
            Assert.True(System.Math.Abs(a[m].Ratio - b[m].Ratio) <= 1e-12 * System.Math.Max(1.0, System.Math.Abs(b[m].Ratio)),
                $"{who}：月 {m + 1} の能力の倍 支えあり {a[m].Ratio:R}・支えなし {b[m].Ratio:R}");
            compared++;
        }
        Assert.True(compared >= 20, $"{who}：対照 比べた月 {compared}（20 未満）");
    }

    [Fact]
    public void G1_補助で支えられた工場の能力は補助の無い同じ工場と同じ()
    {
        var (a, p) = Board(1820);
        var (b, pb) = Board(1820);
        Assert.Equal(p, pb);
        a.World.Region.Producers[p].SubsidyRate = new Share(1.0);
        var ra = Run(a, p); var rb = Run(b, p);
        int propped = 0;
        for (int m = 0; m < MonthsRun; m++) if (ra[m].Revenue < ra[m].Cost && ra[m].SubsidySpent > 0) propped++;
        Assert.True(propped >= 12, $"対照：補助で支えられた月 {propped}（12 未満＝盤面が赤字の補助を作っていない）");
        SameCapacity(ra, rb, "G1");
    }

    [Fact]
    public void G2_国営の赤字の肩代わりで支えられた工場の能力は落ちない()
    {
        var (a, p) = Board(1821);
        var (b, pb) = Board(1821);
        Assert.Equal(p, pb);
        var pa = a.World.Region.Producers[p]; var c = a.World.Coef;
        pa.BuiltScale = FactoryEquipment.SeatUnits(pa, c, a.World.Region.SlotsPlaced) ? pa.Scale : c.ScaleMax;
        pa.StateTarget = World.StateUnits(pa, c);
        var ra = Run(a, p); var rb = Run(b, p);
        int covered = 0;
        for (int m = 0; m < MonthsRun; m++) if (ra[m].Revenue < ra[m].Cost && ra[m].StateShare > 0 && ra[m].StateFactorySpent > 0) covered++;
        Assert.True(covered >= 12, $"対照：国営の肩代わりで支えられた月 {covered}（12 未満）");
        SameCapacity(ra, rb, "G2");
    }

    // G3 は今の払いの形を固定する番人。台帳 A075 の決め②（払いを売上に足す形へ付け替える）の線では、旧の規則の番人として書き換える物（後戻りではない）。
    [Fact]
    public void G3_補助の払いは民間の赤字に補助の率を掛けた額のまま()
    {
        var (a, p) = Board(1822);
        a.World.Region.Producers[p].SubsidyRate = new Share(1.0);
        var ra = Run(a, p);
        int paid = 0;
        for (int m = 0; m < MonthsRun; m++)
        {
            Assert.Equal(ra[m].Expected, ra[m].SubsidySpent);   // 州の補助の払いは選んだ工場だけ（他の工場の率は 0）＝ビットで同じ
            if (ra[m].SubsidySpent > 0) paid++;
        }
        Assert.True(paid >= 12, $"対照：補助を払った月 {paid}（12 未満）");
    }

    [Fact]
    public void G4_依存の記録と係数の名は無い()
    {
        Assert.Null(typeof(Producer).GetField("SubsidyDependence"));
        Assert.Null(typeof(Coefficients).GetField("SubsidySoftBudgetDecay"));
        Assert.Null(typeof(Coefficients).GetField("SubsidyDependenceRatePerMonth"));
    }
}
