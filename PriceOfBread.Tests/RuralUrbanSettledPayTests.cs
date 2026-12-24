using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 農村と町の毎月の移りは、清算まで済んだ先月の手取り（<see cref="Pop.LastEarnedPerMonth"/>）で比べる。
/// この段は月の清算より前に走る＝今月の欄（<see cref="Pop.EarnedPerMonth"/>）には州の外へ売った分がまだ入っていない。
/// ①主な流れ ②飢えの月に町から戻す枝 ③暮らしの所得の関数 ④計器の写し の 4 つの読み手が同じ月を読む事を、2 つの欄に違う値を置いた盤で両側から見る。期待は手の算術（エンジンの式を呼ばない）。
/// </summary>
[Collection("Instruments")]
public class RuralUrbanSettledPayTests
{
    /// <summary>対の 2 つの層を同じ人数に置く（町の割合 0.5）。締めた先月と今月の途中を 1 人・月で別々に置く。住居の費用は係数 0 で外す。</summary>
    static (Region R, Pop Rural, Pop Urban, Coefficients C) Board(double settledR, double openR, double settledU, double openU, double sub = 0, double urbanFill = 0.9)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var r = w.Region; var c = w.Coef;
        var (rural0, urban0) = PopDecision.MigrationPair(r);
        var rural = rural0!; var urban = urban0!;
        rural.Size = urban.Size = 1000;
        c.HousingNeedPerUrban = 0;
        rural.LastEarnedPerMonth = new MoneyPerMonth(settledR * 1000); rural.EarnedPerMonth = new MoneyPerMonth(openR * 1000);
        urban.LastEarnedPerMonth = new MoneyPerMonth(settledU * 1000); urban.EarnedPerMonth = new MoneyPerMonth(openU * 1000);
        rural.SubsistenceValuePerMonth = new MoneyPerMonth(sub * 1000);
        rural.FoodNeed = 800; rural.FoodMet = 0.95 * 800;
        urban.FoodNeed = 800; urban.FoodMet = urbanFill * 800;
        Assert.Equal(0.02, c.Mobility); Assert.Equal(0.15, c.MigrationTemperature); Assert.Equal(0.8, c.FamineMigrationFillGate);
        return (r, rural, urban, c);
    }

    /// <summary>本物の Run の前後の町の増え（農村→町が正）。計器の写しの流れも同じ値である事を確かめる。</summary>
    static double Moved((Region R, Pop Rural, Pop Urban, Coefficients C) b)
    {
        Assert.True(Instruments.UrxPdDrive(b.C, b.R, 1.0, out var d));
        double u0 = b.Urban.Size;
        PopDecision.Run(b.R, b.C, 1.0);
        double m = b.Urban.Size - u0;
        Assert.True(Math.Abs(m - d.Flow) <= 1e-9 * Math.Max(1, Math.Abs(m)), $"計器の写しの流れ {d.Flow:R} が本物 {m:R} と違う");
        return m;
    }

    static double Logistic(double z) => 1.0 / (1.0 + Math.Exp(-z));

    [Fact]
    public void 締めた手取りが同じなら_農民だけが州の外へ売る月でも人は動かない()
    {
        // 農民の 0.5 のうち 0.3 が州の外への売り＝今月の途中の欄には 0.2 しか無い。旧は町が 0.3 高く見えて動いた
        Assert.Equal(0.0, Moved(Board(settledR: 0.5, openR: 0.2, settledU: 0.5, openU: 0.5)), 9);
    }

    [Fact]
    public void 締めた手取りが同じなら_町だけが州の外へ売る月でも人は動かない()
        => Assert.Equal(0.0, Moved(Board(settledR: 0.5, openR: 0.5, settledU: 0.5, openU: 0.2)), 9);

    [Fact]
    public void 途中の稼ぎが同じでも_締めた手取りの高い側へ動く_手の算術()
    {
        double flow = 0.02 * (Logistic(0.3 / 0.15) - 0.5) * 2000;
        Assert.True(flow > 1);
        Assert.Equal(flow, Moved(Board(settledR: 0.2, openR: 0.4, settledU: 0.5, openU: 0.4)), 9);
        Assert.Equal(-flow, Moved(Board(settledR: 0.5, openR: 0.4, settledU: 0.2, openU: 0.4)), 9);
    }

    // 飢えの月（町の充足 0.5＜0.8・農村 0.95）。主な流れは締めた現金で農村→町（0.10 対 0.60）＝門が掛かり、戻す枝の g も締めた手取りで決まる
    [Theory]
    [InlineData(0.10, 0.60, 0.60, 0.10)]   // 途中の欄は逆さ＝今月を読むと門が掛からない
    [InlineData(0.10, 0.60, 0.10, 3.00)]   // 途中の欄だけなら町の方が良く見え、戻らない
    [InlineData(0.10, 0.60, 9.00, 0.60)]   // 農村の側だけを今月で読むと戻りが膨らむ
    public void 飢えの月に町から戻す人数も締めた手取りで決まる_手の算術(double settledR, double settledU, double openR, double openU)
    {
        double vr = settledR + 1.0, vu = settledU, g = 2.0 * (vu - vr) / (vu + vr);
        Assert.True(g < 0);
        Assert.Equal(0.02 * g * 1000, Moved(Board(settledR, openR, settledU, openU, sub: 1.0, urbanFill: 0.5)), 9);
    }

    [Fact]
    public void 飢えの月でも締めた手取りが町に良ければ戻さない_途中の稼ぎは農村に良い盤()
    {
        var b = Board(settledR: 0.10, openR: 0.10, settledU: 3.0, openU: 0.60, sub: 1.0, urbanFill: 0.5);
        Assert.Equal(0.0, Moved(b));
    }

    [Fact]
    public void 今月の途中の稼ぎは_どの枝の結果も1ビットも変えない()
    {
        foreach (double fill in new[] { 0.9, 0.5 })
        {
            double a = Moved(Board(0.10, 0.10, 0.60, 0.60, sub: 1.0, urbanFill: fill)), b = Moved(Board(0.10, 7.0, 0.60, -2.0, sub: 1.0, urbanFill: fill));
            Assert.True(Math.Abs(a) > 1, "前提：この盤で人が動いていない");
            Assert.Equal(BitConverter.DoubleToInt64Bits(a), BitConverter.DoubleToInt64Bits(b));
        }
    }

    [Fact]
    public void 移りの値打ちと暮らしの所得は_どちらの側も締めた手取りで読む()
    {
        var (r, rural, urban, c) = Board(settledR: 0.3, openR: 9.0, settledU: 0.7, openU: 9.0, sub: 0.2);
        var v = PopDecision.MigrationValues(r, c, rural, urban);
        Assert.Equal(0.5, v.VRural, 12); Assert.Equal(0.7, v.VUrban, 12);
        Assert.Equal(0.5, Meritocracy.LivingIncomePerHead(rural), 12); Assert.Equal(0.7, Meritocracy.LivingIncomePerHead(urban), 12);
    }
}
