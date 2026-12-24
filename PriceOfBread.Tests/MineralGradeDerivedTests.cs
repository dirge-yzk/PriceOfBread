using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1781) c232mg 鉱脈の品位は配列を持たず、残り÷初めの量と膝・床から導く（Region.GradeOf）。事前登録 measurements/m1781_20261211_prereg_mg.txt §3。
/// T1＝frac の格子で旧の式（StepMineralDeposits にあった 4 行をこの試験の中へ写した）とビット一致。
/// T2（州を何か月か掘って旧の値と全ての月で一致）は DepositYearsPerMineralTests の旧の式との月ごとの比べ（OldDeposit）が受け持つ。</summary>
public class MineralGradeDerivedTests
{
    private static double Old(double dep, double ini, Coefficients c)
    {
        double frac = ini > 1e-9 ? dep / ini : 1.0;
        double knee = System.Math.Clamp(c.DepositGradeKnee.Value, 1e-6, 1.0);
        double grade = frac >= knee ? 1.0 : c.DepositGradeFloor + (1.0 - c.DepositGradeFloor) * System.Math.Max(0, frac) / knee;
        if (!(grade >= c.DepositGradeFloor && grade <= 1.0)) grade = 1.0;
        return grade;
    }

    [Fact]
    public void T1_fracの格子で旧の式とビット一致する()
    {
        var c = new Coefficients();
        double knee = c.DepositGradeKnee.Value;
        double[] inis = [1000.0, 7.0, 1e-9, 0.0, -5.0, double.NaN];
        double[] fracs = [0, 1e-12, 0.1, knee * 0.999999, knee, knee * 1.000001, 0.9, 1.0, 1.5, -0.2, double.NaN, double.PositiveInfinity];
        int n = 0;
        foreach (var ini in inis)
            foreach (var f in fracs)
            {
                double dep = f * (double.IsNaN(ini) || ini <= 0 ? 1000.0 : ini);
                Assert.Equal(BitConverter.DoubleToInt64Bits(Old(dep, ini, c)), BitConverter.DoubleToInt64Bits(Region.GradeOf(dep, ini, c)));
                n++;
            }
        Assert.Equal(inis.Length * fracs.Length, n);
        // 要点：床（残り 0）・膝の上は 1・初めの量が無いと 1・NaN は 1（低下なし側）
        Assert.Equal(c.DepositGradeFloor, Region.GradeOf(0.0, 100.0, c));
        Assert.Equal(1.0, Region.GradeOf(60.0, 100.0, c));
        Assert.Equal(1.0, Region.GradeOf(0.0, 0.0, c));
        Assert.Equal(1.0, Region.GradeOf(double.NaN, 100.0, c));
        // 膝の外の係数（膝 0・床の上の膝 2）でも旧と一致
        foreach (var k in new[] { 0.0, 2.0, 0.2 })
        {
            var c2 = new Coefficients(); c2.DepositGradeKnee = new Share(System.Math.Clamp(k, 0.0, 1.0));
            foreach (var f in fracs) Assert.Equal(Old(f * 100, 100, c2), Region.GradeOf(f * 100, 100, c2));
        }
    }

    [Fact]
    public void T3_配列を持たない州はまだ掘っていないので品位は1()
    {
        var r = new Region();
        Assert.Equal(1.0, r.MineralGrade(Catalog.CoalId, new Coefficients()));
        r.EnsureMineralDeposits();
        Assert.Equal(1.0, r.MineralGrade(Catalog.CoalId, new Coefficients()));   // 初めの量 0＝捕らえていない（尽きない財は掘った後も 0 のまま＝品位 1）
        int k = Region.MineralSlot(Catalog.CoalId);
        r.MineralDepositInitial![k] = 100; r.MineralDeposit![k] = 0;
        var c = new Coefficients();
        Assert.Equal(c.DepositGradeFloor, r.MineralGrade(Catalog.CoalId, c));
        Assert.Equal(1.0, r.MineralGrade(Catalog.GoldOreId, c));   // 別の鉱物の席は動かない
    }
}
