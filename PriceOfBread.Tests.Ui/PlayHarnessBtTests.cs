using System;
using System.Linq;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2215) c341bt 道具が消えた国の後ろの国を取り違える件（年代記・政治アブレーション・play）と、失敗の理由の欄・労働組合の訳。盤面は試験の中で置く。期待は手の数から作る。</summary>
public class PlayHarnessBtTests
{
    private static MultiNationSim Board3() => new([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);

    private static void SetPlayer(MultiNationSim sim, int nationIdx)
    {
        foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = false;
        sim.Nations[nationIdx].World.SelfPower!.IsPlayer = true;
    }

    [Fact]
    public void M9_自国より前の国が併合された盤で操作国は個体で引かれる()
    {
        var sim = Board3();
        SetPlayer(sim, 1);                                   // プロイセン（設定の中の位置 1）
        var prussia = sim.Nations[1].World;
        sim.Nations.RemoveAt(0);                             // 英が併合で消える＝プロイセンは位置 0 へ・位置 1 は仏
        int k = PlayHarness.ResolvePlayerIndex(sim, 1);
        Assert.Equal(0, k);
        Assert.Same(prussia, sim.Nations[k].World);
        Assert.NotSame(sim.Nations[1].World, sim.Nations[k].World);   // 古い位置のまま引くと隣の仏を操作国と取り違える
    }

    [Fact]
    public void M9_自国より後ろの国が消えても位置は変わらず_操作国が併合されて旗が移れば移った先を引く()
    {
        var sim = Board3();
        SetPlayer(sim, 0);
        Assert.Equal(0, PlayHarness.ResolvePlayerIndex(sim, 0));
        var france = sim.Nations[2].World;
        SetPlayer(sim, 2);                                   // 旗が仏へ移った（エンジンが IsPlayer を移した形）
        sim.Nations.RemoveAt(0);
        int k = PlayHarness.ResolvePlayerIndex(sim, 0);
        Assert.Same(france, sim.Nations[k].World);
    }

    [Fact]
    public void M9_進めている間に操作国が移ったら追い直す()
    {
        var sim = Board3(); sim.StartWarmup();
        SetPlayer(sim, 0);
        var france = sim.Nations[2].World;
        var g = new FactionState { Region = france.Regions[0], Bloc = 2, Size = 1.0, AvgMilitancy = 1.0, Cohesion = 1.0 };
        france.Factions.Add(g);
        var (stepped, _) = PlayHarness.StepUntilWait(sim, 0, 4, null, afterStep: n => { if (n == 1) { SetPlayer(sim, 2); france.PendingFactionCrisis = g; } });
        Assert.Equal(1, stepped);                            // 移った先（仏）に立った札で止まる（追い直さなければ英を見続けて 4 まで進む）
    }

    [Fact]
    public void 最後の四半期で操作国が移ったら前の国の台帳の写しを返さない()
    {
        var sim = Board3(); sim.StartWarmup();
        SetPlayer(sim, 0);
        var (same, led) = PlayHarness.StepUntilWait(sim, 0, 1);
        Assert.Equal(1, same); Assert.NotNull(led);          // 移らなければ直前の写しを返す
        var (stepped, moved) = PlayHarness.StepUntilWait(sim, 0, 2, null, afterStep: n => { if (n == 2) SetPlayer(sim, 2); });
        Assert.Equal(2, stepped); Assert.Null(moved);        // 英の写しを仏の台帳から引かない
    }

    [Fact]
    public void 途中で操作国が移り_移った先の待ちで止まった時も前の国の写しを返さない()
    {
        var sim = Board3(); sim.StartWarmup();
        SetPlayer(sim, 0);
        var fr = sim.Nations[2].World;
        var g = new FactionState { Region = fr.Regions[0], Bloc = 2, Size = 1.0, AvgMilitancy = 1.0, Cohesion = 1.0 };
        fr.Factions.Add(g);
        var (stepped, led) = PlayHarness.StepUntilWait(sim, 0, 4, null, afterStep: n => { if (n == 1) { SetPlayer(sim, 2); fr.PendingFactionCrisis = g; } });
        Assert.Equal(1, stepped); Assert.Null(led);
    }

    [Fact]
    public void 操作国が移ったら説明の台帳は移った先へ付け_前の国からは外す()
    {
        var sim = Board3(); sim.StartWarmup();
        SetPlayer(sim, 0);
        var uk = sim.Nations[0].World; var fr = sim.Nations[2].World;
        uk.Explain = new ExplainLedger();
        PlayHarness.StepUntilWait(sim, 0, 3, null, afterStep: n => { if (n == 1) SetPlayer(sim, 2); });
        Assert.NotNull(fr.Explain); Assert.Null(uk.Explain);
        Assert.NotEmpty(fr.Explain!.Get("Legitimacy"));      // 移った後の四半期の正統性の内訳が入っている
    }

    [Theory]
    [InlineData(2)]   // 最後の四半期で移る（輪の後の追い直し）
    [InlineData(1)]   // 途中で移り、移った先の待ちで止まる（輪の頭の追い直し）
    public void 操作国が移ったら期間の記録も移った先の国の物になる(int movedAt)
    {
        var sim = Board3(); sim.StartWarmup();
        SetPlayer(sim, 0);
        var uk = sim.Nations[0].World; var pr = sim.Nations[1].World; var fr = sim.Nations[2].World;
        var war = new War { A = uk.SelfPower!, B = fr.SelfPower! }; sim.Diplomacy.Wars.Add(war);       // 移る前の国と移った先が戦っている（反乱国と親の形）
        var other = new War { A = pr.SelfPower!, B = uk.SelfPower! }; sim.Diplomacy.Wars.Add(other);   // 移る前の国だけの相手
        typeof(World).GetProperty(nameof(World.GdpPcPeak))!.SetValue(uk, 2.0 * uk.GdpPcTrend);          // 移る前の国は大きな不況
        Assert.True(SelfPlayMatch.InDepression(false, uk.GdpPcDrawdown.Value) && !SelfPlayMatch.InDepression(false, fr.GdpPcDrawdown.Value), "前提が崩れた：英が不況・仏が平常でない");
        var g = new FactionState { Region = fr.Regions[0], Bloc = 2, Size = 1.0, AvgMilitancy = 1.0, Cohesion = 1.0 }; fr.Factions.Add(g);
        var period = new PlayHarness.PlayPeriod();
        PlayHarness.StepUntilWait(sim, 0, 2, period, afterStep: n => { if (n == movedAt) { SetPlayer(sim, 2); fr.PendingFactionCrisis = g; } });
        Assert.Equal(movedAt, period.Stepped);
        Assert.DoesNotContain(fr.SelfPower!.Name, period.WarsAtStart);     // 自国が自国の交戦相手に出ない
        Assert.DoesNotContain(pr.SelfPower!.Name, period.WarsAtStart);     // 前の国だけの相手も出ない
        Assert.Equal([uk.SelfPower!.Name], period.WarsAtStart);            // 仏が開始時に戦っていた相手は英
        Assert.Equal(SelfPlayMatch.InDepression(false, fr.GdpPcDrawdown.Value), period.InDepression);
        Assert.Equal(fr.GdpPcDrawdown.Value, period.WorstDrawdown);
        Assert.Empty(period.EconomyEvents);
    }

    [Fact]
    public void playとreplayの追い直しは台帳を付け替える1つの口だけを通る()
    {
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Runner", "PlayHarness.cs"));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(src, @"playerIndex = ResolvePlayerIndex\(").Count);   // 開始の 2 か所だけ（世界を初めて引く所）
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(src, @"playerIndex = FollowPlayer\(").Count);          // play・replay の輪・replay の終わり
    }

    [Fact]
    public void M7_M8_国が1つ消える盤で後ろの国の前回値を隣と取り違えない()
    {
        var sim = Board3();
        var pol = new[] { Polity.Absolutist, Polity.Republic, Polity.ConstitutionalMonarchy };
        for (int i = 0; i < 3; i++) sim.Nations[i].World.Polity = pol[i];
        var roster = new NationRoster(sim.Nations);
        var prev = sim.Nations.Select(n => n.World.Polity).ToArray();
        var third = sim.Nations[2];
        sim.Nations.RemoveAt(0);                             // 先頭が消える＝残りの添字が 1 つずつ前へずれる
        Assert.Equal(0, roster.CountPolityChanges(sim.Nations, prev));   // 添字で引くと位置 0（旧 2 番目）が旧 1 番目の政体と違うので偽の政変 2 件
        Assert.False(roster.Alive(0, sim.Nations)); Assert.True(roster.Alive(2, sim.Nations));
        Assert.Same(third, roster.At(2));
        third.World.Polity = Polity.Absolutist;               // 本当の政変は 1 件
        Assert.Equal(1, roster.CountPolityChanges(sim.Nations, prev));
        Assert.Equal(0, roster.CountPolityChanges(sim.Nations, prev));    // 前回値は更新済み
        Assert.Equal(3, roster.StartCount);
        var born = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        roster.AddBorn(born);
        Assert.Equal(3, roster.StartCount); Assert.Equal(4, roster.Count);   // 建国の国は比べの対象に入らない（今の規約）
    }

    [Fact]
    public void L20_失敗の理由の欄は65件目以降も最後の行を返す()
    {
        var l = new SelfPlayMatch.BoundedList(64);
        for (int i = 1; i <= 65; i++) l.Add("異常" + i);
        l.Add("中断：理由");
        Assert.Equal(66, l.Count);
        Assert.Equal("中断：理由", l[^1]);
        Assert.Equal("異常1", l[0]); Assert.Equal("異常64", l[63]);
        var shown = new System.Collections.Generic.List<string>(); foreach (var s in l) shown.Add(s);
        Assert.Equal(65, shown.Count); Assert.Equal("異常64", shown[63]); Assert.Equal("中断：理由", shown[^1]);   // 列挙も最後の行を返す（控えの 64 行＋最後の 1 行）
        var full = new SelfPlayMatch.BoundedList(64); for (int i = 1; i <= 64; i++) full.Add("異常" + i);
        int fullShown = 0; foreach (var _ in full) fullShown++;
        Assert.Equal(64, fullShown);   // ちょうど 64 件は 2 度返さない
        var one = new SelfPlayMatch.BoundedList(64); Assert.Equal(0, one.Count); one.Add("a"); Assert.Equal("a", one[^1]);
    }

    [Theory]
    [InlineData("ReparationGdpFraction")]        // 世界の段（外交）が読む・専用の値型
    [InlineData("WarTriggerMonths")]             // 世界の段（外交の開戦の門）が読む・整数
    public void 係数を0にする道具は世界の段の係数にも届き_元へ戻せる(string name)
    {
        var sim = Board3();
        var fi = typeof(Coefficients).GetField(name)!;
        double Now(Coefficients c) { Assert.True(UnitValues.TryToDouble(fi.GetValue(c), out double d)); return d; }
        double before = Now(sim.Coef);
        Assert.True(before > 0, "前提が崩れた：もともと 0 の係数");
        Assert.DoesNotContain(sim.Nations, n => ReferenceEquals(n.World.Coef, sim.Coef));   // 世界の段の係数は国とは別の個体
        var saved = CoefZero.Apply(sim, name);
        Assert.Equal(0.0, Now(sim.Coef));
        Assert.All(sim.Nations, n => Assert.Equal(0.0, Now(n.World.Coef)));
        CoefZero.Restore(name, saved);
        Assert.Equal(before, Now(sim.Coef));
        Assert.All(sim.Nations, n => Assert.True(Now(n.World.Coef) > 0));
    }

    [Fact]
    public void 検証の報告は国を固定の位置で引き続けない()
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Runner", "Program.cs"));
        int start = Array.FindIndex(lines, l => l.Contains("NationConfig[] configs = ["));
        Assert.True(start > 0, "前提が崩れた：検証の報告の頭が見つからない");
        Assert.Empty(lines.Skip(start).Where(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"\.Nations\[\d+\]")));   // 国は開始時の個体で引く＝併合で前の国が消えても隣の国を読まない
        int loop = Array.FindIndex(lines, start, l => l.Contains("q < quarters")), kept = Array.FindIndex(lines, start, l => l.Contains("new PriceOfBread.Runner.NationRoster(sim.Nations)"));
        Assert.True(kept > 0 && kept < loop, "国を控えるのは進める前");
    }

    [Fact]
    public void L14_年代記の労働組合の訳は3段全てに日本語を持つ()
    {
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Runner", "Program.cs"));
        string line = src.Split('\n').Single(l => l.Contains("string UnionJa("));
        foreach (var v in Enum.GetValues<LaborUnionLaw>())
            Assert.Contains($"LaborUnionLaw.{v} =>", line);
        Assert.Contains("官許", line);
    }
}
