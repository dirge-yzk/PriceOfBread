using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2170) c332sz 段 Z の番人（事前登録 measurements/m2170_20261222_prereg_sz.txt [3]）。
/// 席 1 つの束の数を読む口 BundlesPerSlot は、今は全ての作り手で SlotBundleCount と同じ値（ビット）を返す。
/// 期待値は別の関数 SlotBundleCount から取る。口が作り手の l で B を出す形（突然変異 M1）なら小銃・火砲などで赤になる。</summary>
public class BundlesPerSlotTests
{
    [Fact]
    public void 口は全ての財の作り手で束の数と同じ値を返す()
    {
        var c = new Coefficients();
        double b = FactoryEquipment.SlotBundleCount(c);
        int n = 0;
        foreach (var g in Catalog.Goods)
        {
            var p = new Producer { GoodId = g.Id };
            Assert.Equal(BitConverter.DoubleToInt64Bits(b), BitConverter.DoubleToInt64Bits(FactoryEquipment.BundlesPerSlot(p, c)));
            double x = 3.7 * (g.Id + 1);
            Assert.Equal(x / b, FactoryEquipment.SeatsOfBundles(p, c, x));
            n++;
        }
        Assert.True(n >= 100, "調べた財の数 " + n);
        Assert.Contains(Catalog.Goods, g => g.Name == "小銃");
        Assert.Contains(Catalog.Goods, g => g.Name == "火砲");
    }

    [Fact]
    public void 口は走らせた世界の全ての作り手で束の数と同じ値を返す()
    {
        var sim = FactorySlotLinkTests.Make();
        var c = sim.World.Coef;
        long bb = BitConverter.DoubleToInt64Bits(FactoryEquipment.SlotBundleCount(c));
        int n = 0;
        foreach (var r in sim.World.Regions)
            foreach (var p in r.Producers)
            {
                Assert.Equal(bb, BitConverter.DoubleToInt64Bits(FactoryEquipment.BundlesPerSlot(p, c)));
                n++;
            }
        Assert.True(n >= 300, "調べた作り手の数 " + n);
    }
}
