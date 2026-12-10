using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1760) c226tg 発見の表の年代の性質の番人（(1759) dy で消えた試験を戻す）。生きた時計は d＝(Decade−DiscoveryBaseDecade)÷10 を読む＝
/// 全ての行の年代が 10 年刻みで DiscoveryBaseDecade 以上でなければ d が整数の負や端数になる。事前登録 measurements/m1760_20261210_prereg_tg.txt。</summary>
public class DiscoveryCatalogDecadeTests
{
    [Fact]
    public void 全ての発見の行の年代は10年刻みで基準の年代以上()
    {
        Assert.True(Catalog.Discoveries.Length >= 20, $"対照：発見の行が少ない {Catalog.Discoveries.Length}");
        foreach (var d in Catalog.Discoveries)
        {
            Assert.True(d.Decade % 10 == 0, $"{d.Name}：年代 {d.Decade} が 10 年刻みでない");
            Assert.True(d.Decade >= Catalog.DiscoveryBaseDecade, $"{d.Name}：年代 {d.Decade} が基準 {Catalog.DiscoveryBaseDecade} 未満");
        }
    }
}
