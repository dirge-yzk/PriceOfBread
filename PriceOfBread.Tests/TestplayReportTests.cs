using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1665) テストプレイ T6・T9〜T11：play の報告と最後通牒の争点の文（世界の数は変えない）。報告の補助は Runner の PlayFacts.cs を試験の木へ写して呼ぶ。</summary>
public class TestplayReportTests
{
    private static MultiNationSim Sim()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.StepQuarter();
        return sim;
    }

    /// <summary>T6a：40 行の外へ押し流された自国の行が、世界の行より先に出る。</summary>
    [Fact]
    public void T6a_自国の行が世界の行より先に出る()
    {
        var log = new List<string> { "1800年 甲が乙に宣戦した" };
        for (int i = 0; i < 60; i++) log.Add($"1801年 丙が丁と交渉{i}");
        var lines = PlayFacts.RecentEvents(log, 0, "甲");
        int own = lines.FindIndex(x => x.Contains("甲が乙に宣戦"));
        int world = lines.FindIndex(x => x.Contains("交渉59"));
        Assert.True(own >= 0, "自国の行が出ない");
        Assert.True(world > own, "世界の行が自国の行より先に出ている");
        Assert.Equal(40, lines.Count(x => x.Contains("交渉")));
        Assert.DoesNotContain(lines, x => x.Contains("甲") && lines.IndexOf(x) > world);
    }

    /// <summary>T6a の対照：自国の名を含む行が無ければ従来どおり世界の行だけ。</summary>
    [Fact]
    public void T6a_自国の行が無ければ世界の行だけ()
    {
        var log = new List<string> { "1800年 丙が丁と交渉" };
        var lines = PlayFacts.RecentEvents(log, 0, "甲");
        Assert.Single(lines);
        Assert.Contains("交渉", lines[0]);
    }

    /// <summary>T6b：宗主と属国の名が 1 行で出る。</summary>
    [Fact]
    public void T6b_宗主と属国の名が1行で出る()
    {
        var sim = Sim();
        var d = sim.Diplomacy; var a = d.Powers[0]; var b = d.Powers[1];
        Assert.Equal("宗主 なし　属国 なし", PlayFacts.KinLine(d, a));
        d.SetDependency(a, b);
        Assert.Equal($"宗主 なし　属国 {b.Name}", PlayFacts.KinLine(d, a));
        Assert.Equal($"宗主 {a.Name}　属国 なし", PlayFacts.KinLine(d, b));
    }

    /// <summary>T6c：弱める向きの門。最下段は〈最下段〉・それ以外は門の文（空でない）。</summary>
    [Fact]
    public void T6c_弱める向きの門が出る()
    {
        var w = Sim().Nations[0].World;
        int bottom = 0, other = 0;
        foreach (PolicyAxis ax in Enum.GetValues<PolicyAxis>())
        {
            string t = PlayFacts.GateTextDown(w, ax);
            Assert.NotEqual("", t);
            if (Government.NextStage(w, ax, false) < 0) { Assert.Equal("最下段", t); bottom++; }
            else { Assert.NotEqual("最下段", t); other++; }
        }
        Assert.True(bottom > 0 && other > 0, $"最下段 {bottom}・それ以外 {other}＝試験の前提");
    }

    /// <summary>T9：置いた目標が 3 段の 0 段に丸まる時の文は、今の値でなく置いた目標で決まる。</summary>
    [Fact]
    public void T9_置いた目標が0段に丸まる文()
    {
        var w = Sim().Nations[0].World;
        w.EducationSpending = 0.0;
        w.Policy.EducationSpendingTarget = 0.1;
        Assert.Contains("0 段", PlayFacts.EducationNote(w, 1.0));
        w.Policy.EducationSpendingTarget = 0.5;
        Assert.DoesNotContain("0 段", PlayFacts.EducationNote(w, 1.0));
        w.Policy.EducationSpendingTarget = 0.0;
        Assert.Equal("", PlayFacts.EducationNote(w, 1.0));
        w.Policy.EducationSpendingTarget = 0.5; w.EducationSpending = 0.5;
        Assert.Contains("実効 0", PlayFacts.EducationNote(w, 0.0));
    }

    /// <summary>T10：争点の値は負のゼロを出さず、整形後に 0 になる項は並べない。</summary>
    [Fact]
    public void T10_争点の負のゼロと0の項は出ない()
    {
        Assert.Equal("0", PlayFacts.IssueValue(-0.3));
        Assert.Equal("0", PlayFacts.IssueValue(0.0));
        Assert.Equal("-1", PlayFacts.IssueValue(-0.6));
        var sim = Sim();
        var d = sim.Diplomacy; var a = d.Powers[0]; var b = d.Powers[1];
        d.AddTension(a, b, 30, TensionReason.Law);
        d.AddTension(a, b, 5, TensionReason.Ethnic);
        d.AddTension(a, b, -0.3, TensionReason.Ethnic);
        d.AddTension(a, b, 0.2, TensionReason.Ideology);
        var w = a.Nation!;
        string s = PlayFacts.UltimatumFacts(w, a, b);
        string issues = s[..s.IndexOf('／')];
        Assert.Contains(Diplomacy.TensionReasonJa(TensionReason.Law), issues);
        Assert.DoesNotContain("-0", issues);
        Assert.DoesNotContain($"{Diplomacy.TensionReasonJa(TensionReason.Ideology)} 0", issues);
        Assert.DoesNotContain("0.", issues);
    }

    /// <summary>T11：総動員が入り徴兵の法が志願の時だけ、徴募に効かない旨の 1 行。</summary>
    [Fact]
    public void T11_志願と総動員で文が出る()
    {
        var w = Sim().Nations[0].World;
        w.Mobilized = true; w.ConscriptionLaw = ConscriptionLaw.Volunteer;
        Assert.Contains("徴募に効かない", PlayFacts.MobilizeNote(w));
        w.ConscriptionLaw = ConscriptionLaw.Selective;
        Assert.Equal("", PlayFacts.MobilizeNote(w));
        w.Mobilized = false; w.ConscriptionLaw = ConscriptionLaw.Volunteer;
        Assert.Equal("", PlayFacts.MobilizeNote(w));
    }
}
