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
        foreach (var n in sim.Nations) n.World.Coef.InvadeRationBase = 1e18;     // (2302) 属国の上限は国の無い土地を断らなくなったので、全侵略が要る糧食の基礎で閉じる。(2193) ㊴ 軌道に依る前提の直し：陸の余りの門で AI の普が最初の四半期から侵略の戦争に入る＝平時という前提を盤面で置く（侵略の門を閉じる）
        sim.StepQuarter(); sim.StepQuarter();
        Assert.False(sim.Diplomacy.AtWarAny(me), "前提が崩れた：2 四半期の間に開戦した");
        Assert.False(w.Mobilized, "平和なのにプレイヤーの総動員が戻らない");
        Assert.False(sim.Diplomacy.AtWarAny(ai.SelfPower!), "前提が崩れた：AI の国が交戦中");
        Assert.False(ai.Mobilized);                                       // AI の国は今までどおり平和なら false

        // 戦時：戻さない
        var (sim2, w2, me2, foe2) = Board();
        me2.Military = 2.0; foe2.Military = 1.0; me2.LandSurplus = 1e12;   // 挑めるが屈服線の下＝開戦
        Assert.Contains("次の四半期の歩で実行", PlayHarness.RunVerb(w2, $"!invade {foe2.Name}"));
        PlayHarnessTests.DiplomacyQuarter(sim2, me2);
        Assert.True(sim2.Diplomacy.IsAtWar(me2, foe2), "前提が崩れた：歩で開戦しない");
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
        double mod = w.EngineerInviteFrac, tax = w.Policy.IncomeTaxTarget;
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, $"EngineerInviteFrac={raw}"));
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, $"IncomeTaxTarget={raw}"));
        Assert.Equal(mod, w.EngineerInviteFrac); Assert.Equal(tax, w.Policy.IncomeTaxTarget);
    }

    [Theory]
    [InlineData("1e30", 1.0)]
    [InlineData("-1", 0.0)]
    [InlineData("0.4", 0.4)]
    public void T18_範囲の外は0から1に丸めて丸めたと返す(string raw, double expect)
    {
        var (_, w, _, _) = Board();
        foreach (string key in new[] { "AdminSpendingTarget" })   // (2225) 技師の招聘は段へ丸める＝EngineerInviteLeverTests。(2191) 税と関税は段・画面の幅へ寄せる＝門の無い 0〜1 の欄だけここで見る（税は PlaceBlockedLawTests・関税は幅の端の試験）
        {
            string r = PlayHarness.ApplyKeyValue(w, $"{key}={raw}");
            double got = w.Policy.AdminSpendingTarget;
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
    public void T15_植民地だけの標的は歩で併合し出来事に残る()
    {
        var (sim, w, me, _) = Board();
        var abs = sim.Diplomacy.Powers.FirstOrDefault(p => p.Nation is null && p.ColonyList.Count > 0 && sim.Diplomacy.RankOf(p) == PowerRank.Minor);
        Assert.NotNull(abs);
        me.Military = 1000; abs!.Military = 0; me.LandSurplus = 1e12;
        if (!w.CanInvade(abs, out string why)) { Assert.Fail($"前提が崩れた：挑めない盤面（{why}）"); }
        int before = w.Regions.Count + me.ColonyList.Count;
        string r = PlayHarness.RunVerb(w, $"!invade {abs.Name}");
        Assert.Contains("次の四半期の歩で実行", r);
        Assert.Equal(before, w.Regions.Count + me.ColonyList.Count);   // (2193) 押した時は動かない
        int l0 = sim.Diplomacy.Log.Count;
        PlayHarnessTests.DiplomacyQuarter(sim, me);
        Assert.Contains(sim.Diplomacy.Log.Records.Skip(l0), e => e.Form == EventForm.InvadedAnnexed);
        Assert.True(w.Regions.Count + me.ColonyList.Count > before);
    }

    // ---- T19 ----
    [Fact]
    public void T19_報告の器の行は平時の定員の返り値と一致し_兵の数と同じ単位で_戦時の徴募の目標と比べない()
    {
        var (sim, w, _, _) = Board();
        sim.StepQuarter();
        double est = Military.EstablishmentOf(w, w.Coef, out double nat, null, out double econ);      // 本体の out（5 引数）から別に読む
        Assert.Equal(econ, Military.EconLimitOf(w, w.Coef));
        string line = PlayFacts.WarSeatNote(w);
        Assert.StartsWith("兵士", line);                                 // (2234) 兵の数と定員を同じ単位（千人）で並べる
        Assert.Contains($"平時の定員 {est:N0} 千人", line);
        Assert.Contains($"軍事費の側 {econ:N0}", line);
        Assert.Contains($"人口の側 {w.Coef.MaxSoldierFraction.Value * nat:N0}", line);
        Assert.DoesNotContain("徴募", line); Assert.DoesNotContain("器で止まっている", line);   // (1679) 戦時の徴募の器と言わず・器と人口の上限を比べる印も付けない
        Assert.DoesNotContain(" 人", line);                              // 千人で書く＝〈人〉と書かない（1 億 3 千万人と読ませない）
    }

    // ---- (1679) T18 欄ごとの範囲 ----
    [Fact]
    public void T18_CoercionTargetは0からCoercionMaxで丸める_他の欄は0から1のまま()
    {
        var (_, w, _, _) = Board();
        double max = w.Coef.CoercionMax;
        Assert.Equal(2000.0, max);                                                  // 前提：尺度は 2000（試験の中で固定して見る）
        string r80 = PlayHarness.ApplyKeyValue(w, "CoercionTarget=80");
        Assert.Equal(80.0, w.Policy.CoercionTarget, 12);                            // 80 は 1 に丸めない
        Assert.DoesNotContain("丸めた", r80); Assert.DoesNotContain("⚠", r80);
        string r3000 = PlayHarness.ApplyKeyValue(w, "CoercionTarget=3000");
        Assert.Equal(2000.0, w.Policy.CoercionTarget, 12);
        Assert.Contains("要求 3000 は 0〜2000 に丸めた", r3000);
        string rneg = PlayHarness.ApplyKeyValue(w, "CoercionTarget=-5");
        Assert.Equal(0.0, w.Policy.CoercionTarget, 12); Assert.Contains("0〜2000 に丸めた", rneg);
        w.Policy.CoercionTarget = 123;
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, "CoercionTarget=NaN"));
        Assert.Equal(123.0, w.Policy.CoercionTarget, 12);                           // NaN は置かない
        string rtax = PlayHarness.ApplyKeyValue(w, "AdminSpendingTarget=80");      // 門の無い 0〜1 の欄は今のまま
        Assert.Equal(1.0, w.Policy.AdminSpendingTarget, 12); Assert.Contains("0〜1 に丸めた", rtax);
    }

    // ---- (1679) T15 同じ名の端 ----
    [Fact]
    public void T15_狙い先は標的の植民地の名で引く_自国に同じ名の植民地があっても標的の物を狙う()
    {
        var (sim, w, me, _) = Board();
        var abs = sim.Diplomacy.Powers.FirstOrDefault(p => p.Nation is null && p.ColonyList.Count > 0 && sim.Diplomacy.RankOf(p) == PowerRank.Minor);
        Assert.NotNull(abs);
        var theirs = abs!.ColonyList[0];
        string dup = theirs.Name;
        var mine = new Colony { Name = dup };                                       // 同じ名の植民地が自国と標的の両方にある盤面（開幕の英国は植民地を持たない＝試験の中で置く）
        me.ColonyList.Add(mine);
        Assert.Contains(me.ColonyList, c => c.Name == dup);
        me.Military = 1000; abs.Military = 0; me.LandSurplus = 1e12;
        if (!w.CanInvade(abs, out string why)) { Assert.Fail($"前提が崩れた：挑めない盤面（{why}）"); }
        bool mineFlag = mine.PlayerInterest;
        string r = PlayHarness.RunVerb(w, $"!invade {abs.Name} {dup}");
        Assert.Contains($"狙い先 {dup}", r);
        Assert.Same(theirs, me.PendingInvade!.Value.Interest);
        PlayHarnessTests.DiplomacyQuarter(sim, me);
        Assert.True(theirs.PlayerInterest);
        Assert.Equal(mineFlag, mine.PlayerInterest);                                // 自国の同じ名の物は狙いの印を受けない
        var (sim2, w2, _, _) = Board();
        string r2 = PlayHarness.RunVerb(w2, $"!invade {sim2.Diplomacy.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0).Name} 無い名");
        Assert.StartsWith("⚠", r2);
    }

    // ---- (1683) テストプレイ〈4 回目〉の報告の直し：報告の本文に出ることを盤面で置いて確かめる ----
    [Fact]
    public void T1683_報告の本文に交戦中の戦況の行_税の段の注_銀行の行_近代化の枠と実際が出る()
    {
        var (sim, w, me, foe) = Board();
        sim.Diplomacy.Wars.Add(new War { A = me, B = foe, Score = 0.3, Months = 5 });
        w.Policy.IncomeTaxTarget = 0.05;                                  // 0.05÷0.35×3＝0.43→0 段
        var sb = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new System.Collections.Generic.List<string>(), 0, null, null);   // 期間の記録なし＝旧は戦況の行が出なかった
        string r = sb.ToString();
        Assert.Contains("  交戦中： " + foe.Name + "　経過 5 か月　自国側の戦勝点 +0.30", r);
        Assert.Contains("置いた目標 " + (0.05).ToString("P0") + " は 3 段の 0 段に丸まる", r);
        Assert.Contains("銀行と信用： 貸しの残高 ", r);
        Assert.Contains("（枠 ", r);
        Assert.Contains("・実際の支出 累計 ", r);
        Assert.DoesNotContain("今四半期の予算", r);
    }

    // ---- (1698) テストプレイ〈6 回目〉：講和の後の厭戦の行・丸めの注が報告の本文に出る ----
    [Fact]
    public void T1698_講和の後も厭戦が残れば行が出て_厭戦0の平時は出ない_人頭税と政策金利の丸めの注が出る()
    {
        var (sim, w, me, foe) = Board();
        Assert.False(w.AtWarNow);
        w.Policy.PollTaxTarget = 0.10;           // 0.1÷0.5×3＝0.6→1 段＝16.7%
        w.Policy.InterestRateTarget = 0.08;      // 5% 刻み→10%
        w.OnGoldStandard = false;
        me.WarExhaustion = 0.30;
        var sb = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new System.Collections.Generic.List<string>(), 0, null, null);
        string r = sb.ToString();
        Assert.Contains("\n  厭戦 ", r);
        Assert.Contains("3 段の 1 段に丸まり " + (1.0 / 6).ToString("P0") + " が効く", r);
        Assert.Contains("5% 刻みに丸まり " + (0.10).ToString("P0") + " が効く", r);
        me.WarExhaustion = 0.0;
        var sb2 = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb2, sim, 0, new System.Collections.Generic.List<string>(), 0, null, null);
        string r2 = sb2.ToString();
        Assert.DoesNotContain("\n  厭戦 ", r2);
    }
}
