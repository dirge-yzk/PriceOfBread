using System;
using System.Linq;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2234) c345tp テストプレイ 25 回目の報告と表示の誤りの直し（試合の結果を変えない線）の機構の試験。盤面は試験の中で置く。期待は手計算から作り、直す側の関数から写さない。</summary>
public class PlayHarnessTp25Tests
{
    private static (MultiNationSim sim, World w, Power me, Power foe) Board()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        var w = sim.Nations[0].World;
        return (sim, w, w.SelfPower!, sim.Nations[1].World.SelfPower!);
    }

    // ---- 試験 4：関税の注 ----
    [Theory]
    [InlineData(-0.004, "")]
    [InlineData(0.004, "")]
    [InlineData(0.0, "")]
    [InlineData(-0.01, "報復の偏り -1%")]
    [InlineData(0.1, "報復の偏り +10%")]
    public void 関税の注は丸めて0になる偏りで出さない(double bias, string expect)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.TariffRetaliationBias = bias;
        string note = PlayText.TariffNote(w);
        if (expect.Length == 0) Assert.Equal("", note); else Assert.Contains(expect, note);
        Assert.DoesNotContain("-+0%", note);
    }

    // ---- 試験 5：受諾の文 ----
    [Fact]
    public void 受諾の文は緊張の前後の値を言い_正統性を払うと言わず_正統性は動かない()
    {
        var (sim, w, me, foe) = Board();
        double cur = sim.Diplomacy.Tension(me, foe);
        sim.Diplomacy.AddTension(me, foe, 180 - cur, TensionReason.Initial);
        Assert.Equal(180, sim.Diplomacy.Tension(me, foe), 6);
        me.PendingWar = foe;
        double leg0 = w.Legitimacy;
        string r = PlayHarness.RunVerb(w, "!ultimatum 受諾");
        double after = sim.Diplomacy.Tension(me, foe);
        Assert.True(after < 180, "前提が崩れた：受諾で緊張が下がらない");
        Assert.Contains($"緊張 180→{after:F0}", r);
        Assert.DoesNotContain("正統性", r);
        Assert.Equal(leg0, w.Legitimacy);
        Assert.DoesNotContain("受諾で払う正統性", PlayFacts.UltimatumFacts(w, me, foe));
    }

    // ---- 通貨の要求の字：金から 1 段下げると銀で、兌換の停止ではない ----
    [Fact]
    public void 通貨制度の要求の字は引き締めと緩和()
    {
        Assert.Equal("通貨制度の引き締め", FactionSnapshot.DemandJa(PolicyAxis.MonetaryStandard, true));
        Assert.Equal("通貨制度の緩和", FactionSnapshot.DemandJa(PolicyAxis.MonetaryStandard, false));
    }
}
