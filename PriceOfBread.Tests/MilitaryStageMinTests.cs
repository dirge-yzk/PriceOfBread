using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2205) 名簿 376：軍事費の段の下限は Government.MilitaryStageMin の 1 か所。段 1 は置けて、段 0（「なし」）は拒む。期待は手の数（1 と 4）。
/// ⚠突然変異 M3「MilitaryStageMin を 0 にする」で赤。</summary>
public class MilitaryStageMinTests
{
    [Fact]
    public void 軍事費の段は1から4で_0は1へ寄る()
    {
        Assert.Equal(1, Government.MilitaryStage(0.0));
        Assert.Equal(1, Government.MilitaryStage(0.25));
        Assert.Equal(4, Government.MilitaryStage(1.0));
        Assert.Equal(1, Government.MilitaryStage(0.1));   // 0.1×4 を丸めると 0 段＝下限の 1 へ
    }

    [Fact]
    public void 段1は置けて段0は軍事費になしは無いで拒まれる()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan()], seed: 1789);
        var w = sim.Nations[0].World;
        Assert.False(w.AtWarNow);
        var ok = Government.LawPrereq(w, PolicyAxis.Coercion, 1, w.Coef);
        Assert.True(ok.Ok, ok.Reason);
        var no = Government.LawPrereq(w, PolicyAxis.Coercion, 0, w.Coef);
        Assert.False(no.Ok);
        Assert.Contains("なし", no.Reason);
    }
}
