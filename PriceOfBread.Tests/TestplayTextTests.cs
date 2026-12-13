using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1660) テストプレイ T1〜T5：年表の文と数の書式（世界の数は変えない）。</summary>
public class TestplayTextTests
{
    /// <summary>T1：製法の名が空の工場（発見の行が従来の製法の行）が従来の製法を上回った時、文の新製法の名が空にならない。</summary>
    [Fact]
    public void T1_空の名の工場が上回る文は新製法の名を持つ()
    {
        int row = -1;
        for (int i = 0; i < Catalog.Discoveries.Length; i++)
            if (Catalog.Discoveries[i].Recipe == "") { row = i; break; }
        Assert.True(row >= 0, "製法の名が空の発見の行が無い＝試験の前提");
        int g = Catalog.Discoveries[row].Good;
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        var r = w.Regions.Find(x => x.Producers.Count > 0)!;
        r.Producers.RemoveAll(p => p.GoodId == g);
        r.Producers.Add(new Producer { GoodId = g, RecipeName = "", Productivity = 1, Output = 10, Scale = 1 });
        r.Producers.Add(new Producer { GoodId = g, RecipeName = "旧式", Productivity = 1, Output = 1, Scale = 1 });
        r.RecipeTransitionFlags = new byte[Catalog.Goods.Length];
        w.PendingLog.Clear();
        typeof(Simulation).GetMethod("LogRecipeTransitions", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim.Nations[0], null);
        var rec = w.PendingLog.Records.Single(x => x.Form == EventForm.RecipeOvertook);
        Assert.False(string.IsNullOrEmpty((string)rec.Args[1]), "新製法の名が空");
        Assert.Equal(Catalog.Discoveries[row].Name, (string)rec.Args[1]);
        Assert.Contains("旧式を上回った", rec.Text);
    }

    /// <summary>T16：製法の名が財の名で始まる時は財の名を省く（「キニーネのキニーネの単離」を出さない）。始まらない時は財の名を残す。</summary>
    [Fact]
    public void T16_製法の名が財の名で始まる時は財の名を2度出さない()
    {
        var self = EventRecord.Make(EventForm.RecipeOvertook, 1813, [], ["キニーネ", "キニーネの単離", "樹皮の粉末"]);
        Assert.Equal("1813 ：キニーネの単離が樹皮の粉末を上回った（旧設備の座礁）", self.Text);
        Assert.Equal(EventKind.Economy, self.Kind);
        var other = EventRecord.Make(EventForm.RecipeOvertook, 1813, [], ["建造物", "鋳鉄の骨組み", "旧製法"]);
        Assert.Equal("1813 ：建造物の鋳鉄の骨組みが旧製法を上回った（旧設備の座礁）", other.Text);
    }

    /// <summary>T2：符号つきの 2 桁の書式（政治の行・戦争の行が同じ書式）。丸めて 0 になる値に符号を付けない。
    /// 白紙講和の文は画面の枝（ui-rebuild・2026-12-05 の言い換え）で戦勝点を出さなくなった＝文に「-+」が出ないことだけを見る。</summary>
    [Theory]
    [InlineData(-0.001, "0.00")]
    [InlineData(-0.0, "0.00")]
    [InlineData(0.004, "0.00")]
    [InlineData(-0.004, "0.00")]
    [InlineData(0.5, "+0.50")]
    [InlineData(-0.5, "-0.50")]
    public void T2_符号つきの書式は丸めて零の値に符号を付けない(double v, string expected)
    {
        var a = new Power { Id = 0, Name = "甲" }; var b = new Power { Id = 1, Name = "乙" };
        var rec = EventRecord.Make(EventForm.WhitePeace, 1800, [EventRef.Actor(a), EventRef.Target(b)], [v]);
        Assert.DoesNotContain("-+", rec.Text);
        Assert.Equal(expected, v.ToString("+0.00;-0.00;0.00"));
    }

    /// <summary>T2：Runner の 2 か所（政治の行・戦争の行）も同じ 3 節の書式（ソースの走査）。</summary>
    [Fact]
    public void T2_Runnerの2か所は3節の書式()
    {
        string ph = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Runner", "PlayHarness.cs"));
        Assert.DoesNotContain(":+0.00;-0.00}", ph);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(ph, @":\+0\.00;-0\.00;0\.00\}").Count);   // (1674) T13：追い風の行は PlayFacts の 3 桁の 3 節（下）へ移した＝PlayHarness に残る 2 桁の 3 節は戦争の行の 1 か所
        string pf = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Runner", "PlayFacts.cs"));
        Assert.DoesNotContain("+0.000;-0.000\"", pf);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(pf, @"""\+?0\.000;-0\.000;0\.000""").Count);   // 合計（Fixed3）と内訳（BreakdownText の上位 4 項・他の和）の 3 か所とも 3 節
    }

    /// <summary>T3：侵略の拒否の理由は条件（標的が弱小国でない）どおりの文。</summary>
    [Fact]
    public void T3_侵略の拒否の理由の文は条件と合う()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン")], 1789UL);
        sim.StartWarmup();
        var d = sim.Diplomacy; var gw = sim.Nations[0].World; int n = 0;
        foreach (var t in d.Powers)
        {
            if (gw.CanInvade(t, out var reason) || reason != "標的が弱小国でない") continue;
            Assert.NotEqual(PowerRank.Minor, d.RankOf(t));
            n++;
        }
        Assert.True(n > 0, "標的が弱小国でない拒否が 1 件も出ない＝試験の前提");
    }

    /// <summary>T4：革命の文は〈政体の交代〉。</summary>
    [Fact]
    public void T4_革命の文は政体の交代()
    {
        var a = new Power { Id = 0, Name = "甲" }; var b = new Power { Id = 1, Name = "乙" };
        var rec = EventRecord.Make(EventForm.RevolutionWon, 1800, [EventRef.Actor(a), EventRef.Target(b)], []);
        Assert.Contains("政体の交代", rec.Text);
        Assert.DoesNotContain("change", rec.Text);
    }
}
