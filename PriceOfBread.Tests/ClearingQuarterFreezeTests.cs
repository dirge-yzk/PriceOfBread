using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>港の凍結は、その清算が属する四半期の季節で決まる。四半期の末の清算は暦が進んだ後に走るが、次の四半期の季節を読まない。
/// 盤面：ロシアとフランス（サンクトペテルブルクは第 1・第 4 四半期に凍る・リガは第 1 四半期に凍る・ルアーヴルは凍らない）。本編の日の歩で 1 年を回し、12 回の清算ごとの印を月の末に読む。</summary>
public class ClearingQuarterFreezeTests
{
    private static MultiNationSim Board() => new([OpeningFixture.Named("ロシア"), OpeningFixture.Named("フランス")], seed: 1789, coef: new Coefficients { WarDeclareTension = 1e9 });

    private static string Marks(MultiNationSim sim, string port, int months)
    {
        var s = new System.Text.StringBuilder();
        for (int m = 0; m < months; m++)
        {
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) if (r.Name == port) s.Append(r.LastPortFrozen ? '1' : '0');
        }
        return s.ToString();
    }

    [Theory]
    [InlineData("サンクトペテルブルク", "111000000111")]
    [InlineData("リガ", "111000000000")]
    [InlineData("ルアーヴル", "000000000000")]
    public void 凍結の印は清算の四半期の季節で並ぶ(string port, string want) => Assert.Equal(want, Marks(Board(), port, 12));

    [Fact]
    public void 年を越えても並びが同じ() => Assert.Equal("111000000111111000000111", Marks(Board(), "サンクトペテルブルク", 24));

    /// <summary>暦を進めない助走では、3 回目の清算も開幕の四半期（第 1）の季節を読む。</summary>
    [Fact]
    public void 助走の後の印は開幕の四半期の季節()
    {
        var sim = Board();
        sim.StartWarmup(null, 2);
        foreach (var r in sim.Nations[0].World.Regions)
            if (r.Name is "サンクトペテルブルク" or "リガ") Assert.True(r.LastPortFrozen, r.Name);
        Assert.Equal("111000000111", Marks(sim, "サンクトペテルブルク", 12));
    }
}
