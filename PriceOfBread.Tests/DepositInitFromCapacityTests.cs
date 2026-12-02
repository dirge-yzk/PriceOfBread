using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1525) c170vd 鉱脈の初めの量の単体の機構の試験（旗 DepositInitFromCapacity）。
/// 盤面＝英を1四半期温め、多国の世界の代わりに空の国際社会を置き（StepMineralDeposits の門を開ける）、1 州の鉱物の生産者を手で置く：
/// 後から開く鉱山 A（能力 KA・最初の月の産出＝寄せの式で目標の SupplyAdjustSpeed 倍）・まだ掘っていない鉱物 B（能力 KB・産出 0）・鉱物でない生産者 N（能力と産出が大きい）。
/// 旗 1 の期待＝初めの量 12×(KA+KB)×DepositYearsAtBirth（月の能力の和の年率×年数・N は数えない）。旗 0 の期待＝12×(A の産出)×年数（旧の式）。
/// 大鉱脈（Discovery.OpenSite）の足しは BonanzaDepositYears×12×(KA+KB)＝新しい初めの量に比例。
/// 期待は 12 と手で置いた能力から直接書く（エンジンの Calendar も Capacity の式も通さない）。
/// 事前登録 measurements/m1525_20261202_prereg_vd.txt（突然変異 μ0〜μ4）。</summary>
public class DepositInitFromCapacityTests
{
    private const double KA = 40.0, KB = 25.0, ProdA = 3.0, ProdB = 5.0;

    private static (Simulation Sim, World W, Region R, Producer A, Producer B) Board(double flag)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.WarmupFrozen = false;
        w.Diplomacy = new Diplomacy();
        w.Coef.DepositInitFromCapacity = flag;
        Region? r = null; Producer? a = null, b = null; Producer? n = null;
        foreach (var rr in w.Regions)
        {
            Producer? m1 = null, m2 = null, nm = null;
            foreach (var p in rr.Producers)
            {
                if (Catalog.IsMineral(p.GoodId)) { if (m1 is null) m1 = p; else if (m2 is null) m2 = p; }
                else if (nm is null) nm = p;
            }
            if (m1 is not null && m2 is not null && nm is not null) { r = rr; a = m1; b = m2; n = nm; break; }
        }
        Assert.True(r is not null, "前提が崩れた：鉱物の生産者 2 つと鉱物でない生産者を持つ州が無い");
        foreach (var p in r!.Producers)
            if (Catalog.IsMineral(p.GoodId)) { p.Output = 0; p.Capacity = 0; }
        a!.Capacity = KA; a.Productivity = ProdA;
        a.Output = PoliticalQuantities.Toward(0.0, KA, w.Coef.SupplyAdjustSpeed);   // 後から開く鉱山の最初の月＝目標（能力×充足 1×採算 1）の 0.15 倍
        b!.Capacity = KB; b.Productivity = ProdB; b.Output = 0;                      // まだ掘っていない鉱物（能力はある）
        n!.Capacity = 1e6; n.Output = 1e6;                                            // 鉱物でない生産者は数えない
        r.MineralDepositInitial = -1; r.MineralDeposit = -1; r.MineralGradeFactor = 1.0;
        return (sim, w, r, a, b!);
    }

    private static void Step(Simulation sim) =>
        typeof(Simulation).GetMethod("StepMineralDeposits", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    [Fact]
    public void 旗1の鉱脈の初めの量は能力の年率に年数を掛けた量で大鉱脈もそれに比例する()
    {
        var (sim, w, r, a, _) = Board(1);
        var c = w.Coef;
        double firstOut = a.Output;
        Assert.True(firstOut > 0 && firstOut < KA, $"前提：最初の月の産出 {firstOut} は能力 {KA} より小さい正");
        Step(sim);
        double want = 12.0 * (KA + KB) * c.DepositYearsAtBirth;
        Assert.True(Math.Abs(r.MineralDepositInitial - want) <= 1e-9 * want, $"初めの量 {r.MineralDepositInitial}・期待 12×(KA+KB)×年数＝{want}（旧の式なら {12.0 * firstOut * c.DepositYearsAtBirth}）");
        Assert.True(Math.Abs(r.MineralDeposit - (want - firstOut)) <= 1e-9 * want, $"残り {r.MineralDeposit}・期待 初めの量−その月の産出＝{want - firstOut}");
        Assert.Equal(1.0, r.MineralGradeFactor);
        // 2 か月目：初めの量は捕捉済みで動かない（能力を倍にしても足されない）
        a.Capacity = 2 * KA;
        Step(sim);
        Assert.True(Math.Abs(r.MineralDepositInitial - want) <= 1e-9 * want, "捕捉の後は初めの量が動かない");
        // 大鉱脈：Discovery.OpenSite の足し＝BonanzaDepositYears×（初めの量の年率）＝BonanzaDepositYears×12×(KA+KB)
        int row = Array.FindIndex(Catalog.Sites, s => s.Kind == Catalog.SiteKind.Deposit);
        Assert.True(row >= 0, "前提：鉱床の産地の行が表に無い");
        a.SiteRow = row; a.SiteFound = false;
        double before = r.MineralDeposit;
        Discovery.OpenSite(w, r, a, c);
        double bonanza = c.BonanzaDepositYears * 12.0 * (KA + KB);
        Assert.True(Math.Abs(r.MineralDeposit - before - bonanza) <= 1e-9 * bonanza, $"大鉱脈の足し {r.MineralDeposit - before}・期待 {bonanza}");
    }

    [Fact]
    public void 旗0の鉱脈の初めの量は最初の月の産出の年率に年数を掛けた量()
    {
        var (sim, w, r, a, _) = Board(0);
        double firstOut = a.Output;
        Step(sim);
        double want = 12.0 * firstOut * w.Coef.DepositYearsAtBirth;
        Assert.True(Math.Abs(r.MineralDepositInitial - want) <= 1e-9 * want, $"旗 0 の初めの量 {r.MineralDepositInitial}・期待（旧の式）{want}");
    }

    [Fact]
    public void 旗1で能力が0なら初めの量は0のまま次の月に捕捉し品位は1のまま()
    {
        var (sim, w, r, a, b) = Board(1);
        a.Capacity = 0; b.Capacity = 0;   // 産出は正（寄せの尾）・能力は 0
        Step(sim);
        Assert.Equal(0.0, r.MineralDepositInitial);
        Assert.Equal(1.0, r.MineralGradeFactor);
        a.Capacity = KA;
        Step(sim);
        double want = 12.0 * KA * w.Coef.DepositYearsAtBirth;
        Assert.True(Math.Abs(r.MineralDepositInitial - want) <= 1e-9 * want, $"能力が正になった月に捕捉 {r.MineralDepositInitial}・期待 {want}");
    }
}
