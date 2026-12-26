using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>鉱脈の大きさを決める財の数（GoodDef.DepositLaborMonths＝州の鉱脈を掘り尽くすのに要る延べ人手・千人月）と、初めの量・品位の式の試験。挙動は MineralDepositTests。</summary>
public class DepositLaborMonthsTests
{
    private static readonly Dictionary<int, double> Want = new()
    {
        [Catalog.CoalId] = 1_000_000, [Catalog.IronOreId] = 1_000_000,
        [Catalog.CrudeOilId] = 50_000, [Catalog.CopperOreId] = 50_000,
        [Catalog.LeadOreId] = 5_000, [Catalog.SulfurId] = 5_000, [Catalog.SaltpeterId] = 5_000, [Catalog.GoldOreId] = 5_000, [Catalog.SilverId] = 5_000,
        [Catalog.LimestoneId] = 0, [Catalog.SilicaSandId] = 0, [Catalog.ClayId] = 0,   // 尽きない
    };

    [Fact]
    public void 財の数は表のとおりで_鉱物でない財は0()
    {
        foreach (var g in Catalog.Goods)
        {
            Assert.Equal(Want.ContainsKey(g.Id), Catalog.IsMineral(g.Id));
            Assert.True(g.DepositLaborMonths == Want.GetValueOrDefault(g.Id), $"{g.Name} の数 {g.DepositLaborMonths}");
        }
        Assert.Equal(12, Region.MineralSlotCount);
    }

    [Fact]
    public void 初めの量は財の数に生産性を掛けた量()
    {
        Assert.Equal(420_000.0, Region.DepositInitial(new Producer { GoodId = Catalog.CrudeOilId, Productivity = 8.4 }), 6);
        Assert.Equal(280_000.0, Region.DepositInitial(new Producer { GoodId = Catalog.GoldOreId, Productivity = 56 }), 6);
        Assert.Equal(0.0, Region.DepositInitial(new Producer { GoodId = Catalog.SulfurId, Productivity = 0 }));      // 産地でない州
        Assert.Equal(0.0, Region.DepositInitial(new Producer { GoodId = Catalog.ClayId, Productivity = 84 }));       // 尽きない財
        Assert.Equal(0.0, Region.DepositInitial(new Producer { GoodId = Catalog.WheatId, Productivity = 18.2 }));    // 鉱物でない財
    }

    [Fact]
    public void 品位は残りの割合の折れ線で_おかしな値は1へ倒す()
    {
        foreach (double k in new[] { 0.5, 0.2, 1.0 })
        {
            var c = new Coefficients { DepositGradeKnee = new Share(k) };
            foreach (double ini in new[] { 1000.0, 7.0 })
                foreach (double left in new[] { 0, 1e-12, 0.1, 0.4, 0.7, 0.9, 1.0 })
                {
                    double want = left >= k ? 1.0 : 0.15 + 0.85 * left / k;
                    Assert.Equal(want, Region.GradeOf((1 - left) * ini, ini, c), 9);
                }
        }
        var d = new Coefficients();
        Assert.Equal(0.15, Region.GradeOf(250.0, 100.0, d));          // 量を超えて掘った
        Assert.Equal(1.0, Region.GradeOf(50.0, 100.0, d));            // ちょうど膝
        foreach (double ini in new[] { 0.0, -5.0, 1e-9, double.NaN }) Assert.Equal(1.0, Region.GradeOf(10.0, ini, d));
        Assert.Equal(1.0, Region.GradeOf(double.NaN, 100.0, d));
    }

    [Fact]
    public void まだ掘っていない州の品位は1で_別の鉱物の累計は効かない()
    {
        var r = new Region(); var c = new Coefficients();
        var coal = new Producer { GoodId = Catalog.CoalId, Productivity = 1 }; var gold = new Producer { GoodId = Catalog.GoldOreId, Productivity = 1 };
        Assert.Equal(1.0, r.MineralGrade(coal, c));
        r.MineralMined = new double[Region.MineralSlotCount];
        r.MineralMined[Region.MineralSlot(Catalog.CoalId)] = 1_000_000;
        Assert.Equal(c.DepositGradeFloor, r.MineralGrade(coal, c));
        Assert.Equal(1.0, r.MineralGrade(gold, c));
    }
}
