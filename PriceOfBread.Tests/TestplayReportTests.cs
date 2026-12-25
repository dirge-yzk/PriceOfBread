using System.Linq;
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

    /// <summary>(2285) 海軍費の軸は一歩で何も払わない＝報告の文に代価が出ない。陸と海を合わせた軍事費（Coercion）は払う＝今までどおり出る。</summary>
    [Fact]
    public void 海軍費の軸の弱める文は代価を出さず_軍事費の軸の文は出す()
    {
        var w = Sim().Nations[0].World;
        w.Coef.MandateOverStockLegitPower = 2;
        w.PoliticalCapitalMax = 0.25; w.MandateSpent = 0; w.MandateSpentNew = 0; w.Legitimacy = 0.95;
        // 前提：段の法の門の照会は海軍費にも代価を返す（これが報告の文へ出ていた嘘）
        var navy = Government.StepInfo(w, PolicyAxis.NavyUpkeep, false, Government.NextStage(w, PolicyAxis.NavyUpkeep, false));
        Assert.True(navy.Total > 0.001, $"テスト前提が崩れた：海軍費を弱める照会の代価が 0（{navy.Total}）");
        Assert.Equal("制定:可能（政治資本消費:0）", PlayFacts.GateTextDown(w, PolicyAxis.NavyUpkeep));
        // 資本が尽きていても、払わない軸は止まらない
        w.MandateSpent = w.PoliticalCapitalMax;
        Assert.Equal("制定:可能（政治資本消費:0）", PlayFacts.GateTextDown(w, PolicyAxis.NavyUpkeep));
        // 軍事費の軸：払う代価は今までどおり文に出る（行き先の段は 1 段下）
        w.MandateSpent = 0;
        bool found = false;
        for (double lv = 0.5; lv <= 1.0 && !found; lv += 0.25)
        {
            w.SetMilitarySpending(new Share(lv), new Share(0));
            var q = Government.StepInfo(w, PolicyAxis.Coercion, false, Government.NextStage(w, PolicyAxis.Coercion, false));
            if (!(q.Total > 0.001) || !q.Ok) continue;
            string t = PlayFacts.GateTextDown(w, PolicyAxis.Coercion);
            Assert.Contains("政治資本消費:四半期に ", t);
            Assert.DoesNotContain("政治資本消費:0）", t);
            found = true;
        }
        Assert.True(found, "テスト前提が崩れた：軍事費を弱める一歩に代価の出る段が無い");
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
    /// <summary>(1691) T12a：整形した字が 0 になる国庫（-0.3）は「-0」と出さない（play の報告の国庫の行・桁区切りは N0 のまま）。</summary>
    [Fact]
    public void T12a_国庫の負の小さい値は0と出す()
    {
        Assert.Equal("0", PlayFacts.MoneyN0(-0.3));
        Assert.Equal("0", PlayFacts.MoneyN0(-0.0));
        Assert.Equal("0", PlayFacts.MoneyN0(0.4));
        Assert.Equal((-0.6).ToString("N0"), PlayFacts.MoneyN0(-0.6));
        Assert.Equal(1234567.0.ToString("N0"), PlayFacts.MoneyN0(1234567.0));
    }

    /// <summary>(1691) T12b：陸の押しが両側 0 の組は「勝勢 接触なし」・押しのある組は百分率（最後通牒と参戦要請の両方）。</summary>
    [Fact]
    public void T12b_接触のない組は勝勢を接触なしと出す()
    {
        var sim = Sim();
        var d = sim.Diplomacy; var c = sim.Coef; var a = d.Powers[0]; var b = d.Powers[1];
        var w = a.Nation!;
        // 接触のある組を探す（盤面の前提）
        (Power x, Power y)? hit = null;
        foreach (var p in d.Powers) foreach (var q in d.Powers)
            if (hit is null && !ReferenceEquals(p, q) && p.Nation is not null && d.FrontPush(p, q, c) + d.FrontPush(q, p, c) > 1e-9) hit = (p, q);
        Assert.True(hit is not null, "盤面の前提：陸の押しのある組がない");
        var (hx, hy) = hit!.Value;
        var oh = d.WarOutlook(hx, hy, c);
        string pct = oh.WinShare.ToString("P0");
        Assert.Equal(pct, PlayFacts.WinShareText(d, hx, hy, c, oh.WinShare));
        string uh = PlayFacts.UltimatumFacts(hx.Nation!, hx, hy), kh = PlayFacts.CallToArmsFacts(hx.Nation!, hx, hy, hy);
        Assert.Contains($"勝勢 {pct}", uh); Assert.Contains($"勝勢 {pct}", kh);
        Assert.DoesNotContain("接触なし", uh); Assert.DoesNotContain("接触なし", kh);
        // 陸軍を 0 にした組は押しが両側 0＝WarOutlook は 0.5 を返す＝接触なし
        double ma = a.Military, mb = b.Military; a.Military = 0; b.Military = 0;
        Assert.Equal(0.5, d.WarOutlook(a, b, c).WinShare);
        Assert.Contains("勝勢 接触なし", PlayFacts.UltimatumFacts(w, a, b));
        Assert.Contains("勝勢 接触なし", PlayFacts.CallToArmsFacts(w, a, b, b));
        Assert.DoesNotContain("勝勢 50", PlayFacts.UltimatumFacts(w, a, b));
        a.Military = ma; b.Military = mb;
    }

    /// <summary>(1691) T12c：戦時で戦前の段が今の段より低い間は、徴兵法の行に〈講和の後に戻る〉。平時・同じ段・別の法では出さない。</summary>
    [Fact]
    public void T12c_徴兵法の戻しの理由が出る()
    {
        var w = Sim().Nations[0].World;
        var d = w.Diplomacy!; var a = w.SelfPower!; var b = d.Powers.First(p => !ReferenceEquals(p, a));
        string key = nameof(NationPolicy.ConscriptionLaw);
        w.ConscriptionLaw = ConscriptionLaw.Universal; w.ConscriptionPreWar = (int)ConscriptionLaw.Volunteer;
        Assert.Equal("", PlayFacts.ConscriptRevertNote(w, key));   // 平時（戦争なし）では出さない
        d.Wars.Add(new War { A = a, B = b });
        Assert.True(w.AtWarNow, "盤面の前提：交戦中");
        Assert.Contains("講和の後に", PlayFacts.ConscriptRevertNote(w, key));
        Assert.Contains(nameof(ConscriptionLaw.Volunteer), PlayFacts.ConscriptRevertNote(w, key));
        Assert.Equal("", PlayFacts.ConscriptRevertNote(w, "Suffrage"));   // 別の法の行には出さない
        w.ConscriptionPreWar = (int)ConscriptionLaw.Universal;
        Assert.Equal("", PlayFacts.ConscriptRevertNote(w, key));   // 戦前と同じ段なら戻らない
        w.ConscriptionPreWar = -1;
        Assert.Equal("", PlayFacts.ConscriptRevertNote(w, key));   // 記録なし
    }
}
