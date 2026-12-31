using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2427) c387pu 闘争度の内訳の読み手（画面の階級の表・Runner の報告）が、今の盤面の喪失と飢えの項を出す。盤と手の数は <see cref="MilBreakdownBoard"/>。</summary>
public class MilBreakdownReaderTests
{
    [Fact]
    public void 階級の表の闘争度のホバーは手の数の喪失と飢えと向かう先を出す()
    {
        var (_, w) = MilBreakdownBoard.Make();
        var lines = PopTables.ClassLines(w);
        int seen = 0, conscripted = 0;
        foreach (var l in lines)
        {
            double loss = 0, target = 0, size = 0;
            foreach (var r in w.Regions)
                foreach (var p in r.Pops)
                {
                    if (p.ClassId != l.ClassId) continue;
                    double v = MilBreakdownBoard.Loss(r, p);
                    loss += v * p.Size; target += Math.Clamp(v + MilBreakdownBoard.Famine, 0.0, 1.0) * p.Size; size += p.Size;
                }
            if (!(size > 1e-9)) continue;
            Assert.Contains($"（向かう先 {DisplayFormat.Share(target / size)}）", l.MilitancyTip);
            Assert.Contains($"・{PlayText.MilitancyPartNames[0]}:+{DisplayFormat.Share(loss / size)}", l.MilitancyTip);
            Assert.Contains($"・{PlayText.MilitancyPartNames[1]}:+{DisplayFormat.Share(MilBreakdownBoard.Famine)}", l.MilitancyTip);
            seen++; if (loss / size > 0.2) conscripted++;
        }
        Assert.True(seen >= 3 && conscripted >= 1, $"対照：見た階級 {seen}・徴兵の項が立つ階級 {conscripted}");
    }

    [Fact]
    public void 報告は需要の満ちた比を充足の1語で呼ぶ()
    {
        var (sim, _) = MilBreakdownBoard.Make();
        var sb = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new List<string>(), 0, null);
        string r = sb.ToString();
        Assert.DoesNotContain("生活水準", r);
        Assert.Matches(@"識字 [^　]+　充足 [0-9]", r);
        Assert.Contains("／識字／充足／闘争度）----", r);
        Assert.Matches(@"  識字 *[0-9]+ *[%％]  充足 *[0-9]", r);
    }

    [Fact]
    public void 報告の闘争度の内訳は手の数の喪失と飢えを大きい順に出す()
    {
        var (sim, w) = MilBreakdownBoard.Make();
        double loss = MilBreakdownBoard.MassLoss(w);
        Assert.True(loss > MilBreakdownBoard.Famine, $"対照：喪失の項が飢えの項より大きい盤面（{loss}）");
        var sb = new System.Text.StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new List<string>(), 0, null);
        string line = sb.ToString().Split('\n').Single(x => x.StartsWith("闘争度の目標の内訳", StringComparison.Ordinal)).TrimEnd();
        Assert.EndsWith($"： {PlayText.MilitancyPartNames[0]} {loss:F3} {PlayText.MilitancyPartNames[1]} {MilBreakdownBoard.Famine:F3}", line);
    }
}
