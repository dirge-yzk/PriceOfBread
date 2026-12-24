using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1530) c171vd 鉱脈の初めの量の単体の機構の試験（旗 DepositInitFromCapacity・3 回の規則の 2 回目＝1 回目 (1525) の U1〜U3 を写して DesiredOutput の形へ直した）。
/// 盤面＝英を1四半期温め、多国の世界の代わりに空の国際社会を置き（StepMineralDeposits の門を開ける）、1 州の鉱物の生産者を手で置く：
/// 後から開く鉱山 A（能力 KA・採算 0.5 の目標 DA＝KA×0.5・最初の月の産出＝寄せの式で目標の SupplyAdjustSpeed 倍）・
/// 採算はあるがまだ産出の無い鉱物 B（能力 KB・目標 DB・産出 0）・鉱物でない生産者 N（目標と産出が大きい）。
/// (1778) c231dp で鉱脈を鉱物ごとにした（旧の規則〈州に 1 本・A と B の和〉を固定していた番人を新しい規則へ書き換えた＝㉜ の改め）：
/// 期待＝A の初めの量 12×DA×年数_A（その財の DesiredOutput の年率×その財の埋蔵の年数 GoodDef.DepositYears・N は数えない・能力 KA ではない・その月の産出ではない）。
/// B は産出が出た月に 12×DB×年数_B で捕らえる（産出の無い鉱物は捕らえない）。大鉱脈（Discovery.OpenSite）は A と B の鉱脈を動かさない（(1778) 鉱物ごと＝足しの係数は消した）。
/// 開幕の州（助走の後＝産出が目標に寄り切った月に捕捉）では旧と新の初めの量が同じ（U4）。
/// 期待は 12 と手で置いた値から直接書く（エンジンの Calendar も EconomyStep の式も通さない）。
/// 事前登録 measurements/m1530_20261202_prereg_vd2.txt（突然変異 μ1〜μ3）。</summary>
public class DepositInitFromCapacityTests
{
    private const double KA = 40.0, KB = 25.0, DA = 20.0, DB = 5.0;

    private static (Simulation Sim, World W, Region R, Producer A, Producer B) Board()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.WarmupFrozen = false;
        w.Diplomacy = new Diplomacy();
        Region? r = null; Producer? a = null, b = null; Producer? n = null;
        foreach (var rr in w.Regions)
        {
            Producer? m1 = null, m2 = null, nm = null;
            foreach (var p in rr.Producers)
            {
                if (Catalog.IsMineral(p.GoodId)) { if (!(Catalog.Goods[p.GoodId].DepositYears > 0)) continue;   /* 尽きない財（年数 0）は初めの量を持たない */ if (m1 is null) m1 = p; else if (m2 is null && p.GoodId != m1.GoodId) m2 = p; }
                else if (nm is null) nm = p;
            }
            if (m1 is not null && m2 is not null && nm is not null) { r = rr; a = m1; b = m2; n = nm; break; }
        }
        Assert.True(r is not null, "前提が崩れた：年数を持つ別の財の鉱物の生産者 2 つと鉱物でない生産者を持つ州が無い");
        foreach (var p in r!.Producers)
            if (Catalog.IsMineral(p.GoodId)) { p.Output = 0; p.Capacity = 0; p.DesiredOutput = 0; }
        a!.Capacity = KA; a.DesiredOutput = DA;                                      // 能力 40・採算 0.5 の目標 20
        a.Output = PoliticalQuantities.Toward(0.0, DA, w.Coef.SupplyAdjustSpeed);   // 後から開く鉱山の最初の月＝目標の 0.15 倍
        b!.Capacity = KB; b.DesiredOutput = DB; b.Output = 0;                        // 採算はあるがまだ産出の無い鉱物
        n!.Capacity = 1e6; n.DesiredOutput = 1e6; n.Output = 1e6;                    // 鉱物でない生産者は数えない
        r.MineralDepositInitial = null; r.MineralDeposit = null;
        return (sim, w, r, a, b!);
    }

    private static double Ini(Region r, Producer p) => r.MineralDepositInitial![Region.MineralSlot(p.GoodId)];
    private static double Dep(Region r, Producer p) => r.MineralDeposit![Region.MineralSlot(p.GoodId)];

    private static void Step(Simulation sim) =>
        typeof(Simulation).GetMethod("StepMineralDeposits", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    [Fact]
    public void 旗1の鉱脈の初めの量は寄せの途中でも目標の年率に年数を掛けた量で大鉱脈もそれに比例する()
    {
        var (sim, w, r, a, b) = Board();
        var c = w.Coef;
        double firstOut = a.Output;
        double firstMade = a.MadeOutput;   // (2102) c314lb 鉱脈の減りは作った量（Simulation の鉱脈の読み手と同じ・事前登録 8.）
        Assert.True(firstOut > 0 && firstOut < DA, $"前提：最初の月の産出 {firstOut} は目標 {DA} より小さい正（寄せの途中）");
        Step(sim);
        double ya = Catalog.Goods[a.GoodId].DepositYears, yb = Catalog.Goods[b.GoodId].DepositYears;
        double want = 12.0 * DA * ya;
        Assert.True(Math.Abs(Ini(r, a) - want) <= 1e-9 * want,
            $"初めの量 {Ini(r, a)}・期待 12×DA×年数＝{want}（その月の産出なら {12.0 * firstOut * ya}・能力なら {12.0 * KA * ya}）");
        Assert.True(Math.Abs(Dep(r, a) - (want - firstMade)) <= 1e-9 * want, $"残り {Dep(r, a)}・期待 初めの量−その月の産出＝{want - firstMade}");
        Assert.Equal(1.0, r.MineralGrade(a.GoodId, c));
        Assert.Equal(0.0, Ini(r, b));   // 産出の無い鉱物 B はまだ捕らえない
        // 2 か月目：A の初めの量は捕捉済みで動かない（目標を倍にしても足されない）・B は産出が出た月に捕らえる
        a.DesiredOutput = 2 * DA; b.Output = DB;
        Step(sim);
        Assert.True(Math.Abs(Ini(r, a) - want) <= 1e-9 * want, "捕捉の後は初めの量が動かない");
        double wantB = 12.0 * DB * yb;
        Assert.True(Math.Abs(Ini(r, b) - wantB) <= 1e-9 * wantB, $"B の初めの量 {Ini(r, b)}・期待 {wantB}");
        double bBefore = Dep(r, b);
        // 大鉱脈：Discovery.OpenSite は A と B の鉱脈を動かさない（(1778) 鉱物ごと＝開く前の産地は産出 0 で席を捕らえておらず、開いた後の最初の産出の月に捕らえる）
        int row = Array.FindIndex(Catalog.Sites, s => s.Kind == Catalog.SiteKind.Deposit);
        Assert.True(row >= 0, "前提：鉱床の産地の行が表に無い");
        a.SiteRow = row; a.SiteFound = false;
        double before = Dep(r, a), iniA = Ini(r, a);
        Discovery.OpenSite(w, r, a, c);
        Assert.Equal(before, Dep(r, a));
        Assert.Equal(iniA, Ini(r, a));
        Assert.Equal(bBefore, Dep(r, b));
    }

    [Fact]
    public void 旗1で目標が0なら初めの量は0のまま次の月に捕捉し品位は1のまま()
    {
        var (sim, w, r, a, b) = Board();
        a.DesiredOutput = 0; b.DesiredOutput = 0;   // 産出は正（寄せの尾）・目標は 0（採算が無い月）
        Step(sim);
        Assert.Equal(0.0, Ini(r, a));
        Assert.Equal(1.0, r.MineralGrade(a.GoodId, w.Coef));
        a.DesiredOutput = DA;
        Step(sim);
        double want = 12.0 * DA * Catalog.Goods[a.GoodId].DepositYears;
        Assert.True(Math.Abs(Ini(r, a) - want) <= 1e-9 * want, $"目標が正になった月に捕捉 {Ini(r, a)}・期待 {want}");
    }

    [Fact]
    public void 産出が目標に寄り切った月の捕捉でも初めの量は目標の年率に年数を掛けた量()
    {
        // 開幕の州の型：助走の間に産出が目標に寄り切っている（産出＝DesiredOutput）。期待は鉱物ごとに 12×目標×その財の年数。
        var (sim, w, r, a, b) = Board();
        a.Output = DA; b.Output = DB;
        Step(sim);
        double wa = 12.0 * DA * Catalog.Goods[a.GoodId].DepositYears, wb = 12.0 * DB * Catalog.Goods[b.GoodId].DepositYears;
        Assert.True(Math.Abs(Ini(r, a) - wa) <= 1e-9 * wa, $"A の初めの量 {Ini(r, a)}・期待 {wa}");
        Assert.True(Math.Abs(Ini(r, b) - wb) <= 1e-9 * wb, $"B の初めの量 {Ini(r, b)}・期待 {wb}");
    }
}
