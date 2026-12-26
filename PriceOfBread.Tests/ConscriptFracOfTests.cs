using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2165) c331pg：戦時の徴兵の割合は本体の 1 本（Military.ConscriptFracOf）を本体の兵の補充と画面が同じに読む。
/// 戦時でも深さ（戦線・敵の比・厭戦）と床は掛けない（(1676) c201cd）。期待値は係数の値から試験の中で手で書く。
/// 突然変異：M1＝関数へ厭戦の項を戻す→赤。M2＝画面の写しへ深さの 1 項を戻す（走査）→赤。M3＝総動員の max を落とす→赤。</summary>
public class ConscriptFracOfTests
{
    private static World 盤面(bool mobilized, double exhaustion, double fraction, double mobFrac)
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 1791UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        w.Coef.ConscriptionFraction = new Share(fraction);
        w.Coef.MobilizationConscriptFrac = new Share(mobFrac);
        w.Mobilized = mobilized;
        w.SelfPower!.WarExhaustion = exhaustion;
        return w;
    }

    [Fact]
    public void 平時は割合のまま_総動員の旗も読まない()
    {
        var w = 盤面(true, 0.9, 0.12, 0.22);
        Assert.Equal(0.12, Military.ConscriptFracOf(w, w.Coef, atWar: false));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.9)]
    public void 戦時で総動員でなければ割合のまま_厭戦に依らない(double exhaustion)
    {
        var w = 盤面(false, exhaustion, 0.12, 0.22);
        Assert.Equal(0.12, Military.ConscriptFracOf(w, w.Coef, atWar: true));
    }

    [Fact]
    public void 戦時で総動員なら大きい方_厭戦に依らない()
    {
        var w = 盤面(true, 0.9, 0.12, 0.22);
        Assert.Equal(0.22, Military.ConscriptFracOf(w, w.Coef, atWar: true));
        w = 盤面(true, 0.0, 0.30, 0.22);
        Assert.Equal(0.30, Military.ConscriptFracOf(w, w.Coef, atWar: true));
    }

    [Fact]
    public void 画面の兵の目標の写しは本体の口を呼び_深さの項も旧の召集の閾値も持たない()
    {
        string src = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "ViewModels", "GameViewModel.Politics.cs"));
        int a = src.IndexOf("SoldierTargetNow()\n", StringComparison.Ordinal);
        if (a < 0) a = src.IndexOf("SoldierTargetNow()\r\n", StringComparison.Ordinal);
        Assert.True(a > 0, "対照：関数の定義が見つかる");
        string body = src[a..Math.Min(src.Length, a + 4000)];
        Assert.Contains("Military.ConscriptFracOf(", body);
        Assert.Contains("Military.SeatsTotal(", body);   // (2280) 州ごとの目標の和は本体の口 1 本（画面に式の写しを置かない）
        Assert.DoesNotContain("WarExhaustion", body);
        Assert.DoesNotContain("LandPower", body);
        Assert.DoesNotContain("Math.Clamp(", body[..body.IndexOf("wartimeConscript", StringComparison.Ordinal)]);
        Assert.DoesNotContain("発火の下限", src);
        Assert.Contains("CrownParliament.SummonDelta(", src);   // 破産召集の行は本体の関数（比例の式・債権者の握り）を読む
        Assert.DoesNotContain("MaxInterestShareOfRevenue", src);   // 画面に比例の式の写しを置かない
    }
}
