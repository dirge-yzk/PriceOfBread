using System;
using System.Linq;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1674) c200tp テストプレイの小物 T13・T15・T17・T18・T19 の機構の試験（盤面は試験の中で置く）。
/// 期待は手計算・別の式（項の数列を試験の中で足す）から作り、直す側の関数から写さない。</summary>
public class PlayHarnessTp1674Tests
{
    private static (MultiNationSim sim, World w, Power me, Power foe) Board()
    {
        var cfgs = new[] { NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France() };
        var sim = new MultiNationSim(cfgs, seed: 1789, cfg => ReferenceEquals(cfg, cfgs[0]) ? new NullAgent() : (INationAgent)new UtilityAgent());
        var w = sim.Nations[0].World;
        return (sim, w, w.SelfPower!, sim.Nations[1].World.SelfPower!);
    }

    // ---- T17 ----
    [Fact]
    public void T17_プレイヤーの国は平和になれば総動員が戻る_戦時は戻らない_AIの国も平和で戻る()
    {
        var (sim, w, me, foe) = Board();
        var ai = sim.Nations[1].World;
        Assert.False(sim.Diplomacy.AtWarAny(me), "前提が崩れた：開幕で交戦中");
        w.Mobilized = true;                                              // 総動員して講和した盤面（戦争は無い）
        sim.StepQuarter(); sim.StepQuarter();
        Assert.False(sim.Diplomacy.AtWarAny(me), "前提が崩れた：2 四半期の間に開戦した");
        Assert.False(w.Mobilized, "平和なのにプレイヤーの総動員が戻らない");
        Assert.False(ai.Mobilized);                                       // AI の国は今までどおり平和なら false

        // 戦時：戻さない
        var (sim2, w2, me2, foe2) = Board();
        me2.Military = 2.0; foe2.Military = 1.0; w2.ExpansionWill = w2.Coef.ExpansionWillCap;   // 挑めるが屈服線の下＝開戦
        Assert.Contains("開戦", PlayHarness.RunVerb(w2, $"!invade {foe2.Name}"));
        w2.Mobilized = true;
        sim2.StepQuarter();
        Assert.True(sim2.Diplomacy.AtWarAny(me2), "前提が崩れた：四半期のうちに戦争が終わった");
        Assert.True(w2.Mobilized, "戦時なのに総動員が戻された");
    }

    // ---- T18 ----
    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    public void T18_有限でない値は置かず警告する(string raw)
    {
        var (_, w, _, _) = Board();
        double mod = w.ModernizationFrac, tax = w.Policy.IncomeTaxTarget;
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, $"ModernizationFrac={raw}"));
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, $"IncomeTaxTarget={raw}"));
        Assert.Equal(mod, w.ModernizationFrac); Assert.Equal(tax, w.Policy.IncomeTaxTarget);
    }

    [Theory]
    [InlineData("1e30", 1.0)]
    [InlineData("-1", 0.0)]
    [InlineData("0.4", 0.4)]
    public void T18_範囲の外は0から1に丸めて丸めたと返す(string raw, double expect)
    {
        var (_, w, _, _) = Board();
        foreach (string key in new[] { "ModernizationFrac", "IncomeTaxTarget", "TariffTarget" })
        {
            string r = PlayHarness.ApplyKeyValue(w, $"{key}={raw}");
            double got = key == "ModernizationFrac" ? w.ModernizationFrac : key == "IncomeTaxTarget" ? w.Policy.IncomeTaxTarget : w.Policy.TariffTarget;
            Assert.Equal(expect, got, 12);
            Assert.DoesNotContain("⚠", r);
            Assert.Equal(expect != double.Parse(raw, System.Globalization.CultureInfo.InvariantCulture), r.Contains("丸めた"));
        }
    }

    // ---- T13 ----
    [Fact]
    public void T13_追い風の内訳は3桁で負のゼロを出さず_他の項の和が合計に合う()
    {
        Assert.Equal("0.000", PlayFacts.Fixed3(-0.0004));
        Assert.Equal("-0.003", PlayFacts.Fixed3(-0.003));
        var items = new (string, double)[] { ("a", 0.30), ("b", -0.20), ("c", 0.10), ("d", 0.05), ("e", 0.004), ("f", -0.0004), ("g", 0.0) };
        string s = PlayFacts.BreakdownText(items);
        Assert.DoesNotContain("-0.000", s);
        Assert.Contains("a+0.300", s); Assert.Contains("b-0.200", s); Assert.Contains("d+0.050", s);
        Assert.Contains("他 2 項 +0.004", s);                           // e と f の和 0.0036 → 0.004（0 の g は項に数えない）
        // 内訳の和（手で足す）＝上位 4 項＋他の和＝全項の和
        double top = 0.30 - 0.20 + 0.10 + 0.05, rest = 0.004 - 0.0004;
        Assert.Equal(items.Sum(x => x.Item2), top + rest, 12);
        Assert.DoesNotContain("他", PlayFacts.BreakdownText(items.Take(4)));
    }

    // ---- T15 ----
    [Fact]
    public void T15_植民地だけの標的は併合した_国を持つ標的は屈服させたのまま()
    {
        var (sim, w, me, _) = Board();
        var abs = sim.Diplomacy.Powers.FirstOrDefault(p => p.Nation is null && p.ColonyList.Count > 0 && sim.Diplomacy.RankOf(p) == PowerRank.Minor);
        Assert.NotNull(abs);
        me.Military = 1000; abs!.Military = 0; w.ExpansionWill = w.Coef.ExpansionWillCap;
        if (!w.CanInvade(abs, out string why)) { Assert.Fail($"前提が崩れた：挑めない盤面（{why}）"); }
        int before = w.Regions.Count + me.ColonyList.Count;
        string r = PlayHarness.RunVerb(w, $"!invade {abs.Name}");
        Assert.Contains("併合した", r);
        Assert.DoesNotContain("屈服させた", r);
        Assert.True(w.Regions.Count + me.ColonyList.Count > before);
    }

    // ---- T19 ----
    [Fact]
    public void T19_報告の器の行は戦時の徴募の器と一致する()
    {
        var (sim, w, _, _) = Board();
        sim.StepQuarter();
        Military.EstablishmentOf(w, w.Coef, out double nat, null, out double econ);      // 本体の out（5 引数）から別に読む
        Assert.Equal(econ, Military.EconLimitOf(w, w.Coef));
        string line = PlayFacts.WarSeatNote(w);
        Assert.Contains($"{econ:N0} 人", line);
        Assert.Equal(econ < w.Coef.MaxSoldierFraction.Value * nat, line.Contains("器で止まっている"));
    }
}
