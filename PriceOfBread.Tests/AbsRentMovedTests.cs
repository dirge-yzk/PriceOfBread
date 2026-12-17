using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2010) c289ar 計器 absrent_s の sentNet と filledByCapital は、RemitAbsenteeRent の World.Transfer が実際に移した額（移す前の額ではない）。持ち主が無い州は数えない。
/// 盤面は試験の中で置く：英とスペイン（種 83）のスペインのペルー州（植民地格）に、層 0 の埋める分 -100（首都の投資家の貯蓄は 30 しか無い）と層 1 の送る分 +50（在地の貯蓄は厚い）を渡す。
/// 期待は手で決める：層 0 で首都の投資家は 30 しか払えない（0 になる）→層 1 で 50 を受ける→最後は 50。計器は 埋め=30・送り=50（移す前の額 100 ではない）。
/// 持ち主が無い州＝首都の州そのもの（ReferenceEquals）は月数も額も 0。⚠突然変異：数えを World.Transfer の前（net の額）へ戻すと埋め=100 で赤。</summary>
[Collection("Instruments")]
public class AbsRentMovedTests
{
    [Fact]
    public void 計器の送る額と埋める額は実際に移った額で_持ち主が無い州は数えない()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_absmoved_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
            var w = sim.Nations[1].World;
            var col = w.Regions.First(r => r.Name == "ペルー");
            Assert.Equal(RegionTier.Colonial, col.Tier);
            Assert.True(col.Pops.Count >= 2);
            var inv = w.Region.Pops[w.Region.InvestorPopIndex];
            inv.SetSavings(30);
            col.Pops[0].SetSavings(0); col.Pops[1].SetSavings(500);
            var net = new double[col.Pops.Count];
            net[0] = -100; net[1] = 50;
            Colonial.RemitAbsenteeRent(w, col, net);
            double D(string[] c, int i) => double.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
            var c = Instruments.AbsRentCells(w, col);   // months billAbs billLocal sentNet filledByCapital nAbs
            Assert.Equal(1.0, D(c, 0));
            Assert.Equal(30.0, D(c, 4), 6);   // 移す前の額は 100
            Assert.Equal(50.0, D(c, 3), 6);
            Assert.Equal(50.0, inv.Savings.Value, 6);
            Assert.Equal(30.0, col.Pops[0].Savings.Value, 6);
            // 持ち主が無い州（首都の州そのもの）は数えない
            var n2 = new double[w.Region.Pops.Count]; n2[0] = -100; n2[1] = 50;
            Colonial.RemitAbsenteeRent(w, w.Region, n2);
            var c2 = Instruments.AbsRentCells(w, w.Region);
            Assert.Equal(0.0, D(c2, 0)); Assert.Equal(0.0, D(c2, 3)); Assert.Equal(0.0, D(c2, 4));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
