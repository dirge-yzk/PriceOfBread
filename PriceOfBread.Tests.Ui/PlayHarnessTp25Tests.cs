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

    // ---- 試験 6：兵と器の行 ----
    [Fact]
    public void 軍事費の額の行は払える率を掛けた給与と兵千人あたりと装備を言う()
    {
        // 請求 300・払える率 0.5・兵 100（千人）・装備の請求 80 → 給与 150・兵 千人あたり 1.50・装備 40
        Assert.Equal("軍事費の額（月）： 枠 1,000　給与 150（兵 千人あたり 1.50）　装備 40", PlayFacts.MilitaryAmountLine(1000, 300, 0.5, 100, 80));
        Assert.Contains("兵 千人あたり —", PlayFacts.MilitaryAmountLine(1000, 300, 0.5, 0, 80));   // 兵 0 なら —
    }

    [Fact]
    public void 器の行は定員を千人で言い_人口の側と軍事費の側を添える()
    {
        // 人口の側 106・軍事費の側 2,105 → 定員は小さい方の 106（兵 104）
        Assert.Equal("兵士 104 千人　平時の定員 106 千人（人口の側 106・軍事費の側 2,105）", PlayFacts.WarSeatLine(104, 106, 106, 2105));
    }

    // ---- 試験 7：議会の行 ----
    [Fact]
    public void 議会の行は議席と得票と次の選挙までを言い_絶対君主制では無い()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.ParliamentEnabled = true; w.Polity = Polity.ConstitutionalMonarchy;
        w.PartySeats[0] = 0.5; w.PartySeats[1] = 0.3; w.PartySeats[2] = 0.2;
        w.VoteShares[0] = 0.4; w.VoteShares[1] = 0.4; w.VoteShares[2] = 0.2;
        w.Coef.ElectionIntervalQuarters = 16; w.QuartersSinceElection = 3;
        w.GoverningPartyName = "保守党"; w.ManifestoIdeology = -1;
        Assert.Equal("議会： 与党 保守党　議席 保守 50 % 自由 30 % 社会 20 %　得票 保守 40 % 自由 40 % 社会 20 %　前の総選挙から 3 四半期・次まで 13 四半期", PlayFacts.ParliamentLine(w));
        w.ManifestoIdeology = 1; w.ManifestoAxis = PolicyAxis.MonetaryStandard; w.ManifestoIncrease = true; w.ManifestoDone = false;
        Assert.EndsWith("　公約 通貨制度の引き締め 未達成", PlayFacts.ParliamentLine(w));
        w.ManifestoDone = true;
        Assert.EndsWith("　公約 通貨制度の引き締め 達成", PlayFacts.ParliamentLine(w));
        w.Polity = Polity.Absolutist;
        Assert.Equal("", PlayFacts.ParliamentLine(w));
    }

    [Fact]
    public void 報告は軍事費の額の行と器の行と階級の見出しの単位と議会の行を出す()
    {
        var (sim, w, _, _) = Board();
        sim.StepQuarter();
        w.ParliamentEnabled = true; w.Polity = Polity.ConstitutionalMonarchy;
        w.PartySeats[0] = 0.5; w.PartySeats[1] = 0.3; w.PartySeats[2] = 0.2;
        var sb = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new System.Collections.Generic.List<string>(), 0, null);
        string r = sb.ToString();
        Assert.Contains("軍事費の額（月）： 枠 ", r);
        Assert.Contains("（兵 千人あたり ", r);
        Assert.Contains("兵士 ", r);
        Assert.Contains(" 千人（人口の側 ", r);
        Assert.Contains("階級（人数〔千人〕／", r);
        Assert.Contains("議会： 与党 ", r);
        Assert.DoesNotContain("平時の定員の器", r);
    }
}
