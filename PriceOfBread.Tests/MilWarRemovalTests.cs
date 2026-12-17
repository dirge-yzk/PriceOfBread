using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1859) c254rn 0 の 63 ①：書き手の無かった Pop の厭戦の欄と、計器の 2 列（dcont_s の内訳の厭戦の列・scalars_s の厭戦の平均の列）を消した。
/// 機構の試験ではなく〈消した物が戻らない〉番人：欄が Pop に無い（反射）・見出しの列の数と 1 行の値の数が一致する（見出しだけ戻す・値だけ戻すのどちらも赤）。
/// 突然変異 M-c：見出しに列を戻す（値は足さない）→ 列の数の試験が赤（事前登録 m1859 [3]）。</summary>
[Collection("Instruments")]
public class MilWarRemovalTests
{
    private static string[] Fields => typeof(Pop).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Select(f => f.Name).ToArray();

    [Fact]
    public void Popに厭戦の欄は無く_闘争度の目標の2本は残る()
    {
        Assert.DoesNotContain(Fields, n => n.Contains("War", System.StringComparison.Ordinal));
        Assert.Contains("MilLoss", Fields); Assert.Contains("MilFamine", Fields);   // (1984) MilVoice・MilNation は MilLoss へ   // 対照＝他の 3 本は残る（反射が空振りでない）
    }

    [Fact]
    public void 計器の見出しの列の数と1行の値の数が一致し_消した2列は見出しに無い()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mwr_" + System.Guid.NewGuid().ToString("N"));
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 1791UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        Instruments.Configure(dir, "*");
        try
        {
            Instruments.Quarter(sim, 1791UL, 3);   // q＝3＝年末＝全ての国の行
            Instruments.Close(sim);
            foreach (var (file, gone) in new[] { ("dcont_s1791.tsv", "milWarMeanShare"), ("scalars_s1791.tsv", "milWarMean") })
            {
                var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, file));
                Assert.True(lines.Length >= 2, file + " に行が無い");
                var h = lines[0].Split('\t');
                Assert.DoesNotContain(gone, h);
                foreach (var l in lines.Skip(1)) Assert.Equal(h.Length, l.Split('\t').Length);   // 見出しの数＝値の数（全ての行）
            }
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
