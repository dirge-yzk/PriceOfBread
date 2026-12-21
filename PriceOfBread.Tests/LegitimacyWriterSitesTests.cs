using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2174) c333lg 正統性へ書く所の参照表の番人。
/// 一掃の名簿の束〈出来事の一回の加算（問1b）〉のうち正統性へ書く 7 行（屈服と受諾・通貨改革・不履行・敗戦の侵食・一揆の鎮圧・戦勝・挑発と宥和）を消した後、
/// 本体（SimCore・Runner・Display・App／計器の Instruments/ は除く・App の SeriesStore.cs の系列名の定数の 1 行だけは名指しで外す＝App は InternalsVisibleTo で World.Legitimacy へ直に書けるので見張る）で正統性へ書くのは次の 5 か所だけ：
///   四半期の更新・秩序の受け入れの床（Politics.cs）・選挙で逆風を押した代価（World.cs）・押し付けの政体（Diplomacy.cs）・保存の戻し（GovernanceSnapshot.cs）。
/// 期待は手で書いた表（走査の出力から作らない）。書き手を 1 つ戻す（例＝不履行の −係数）と赤、表の 1 か所を消しても赤（両向き）。</summary>
public class LegitimacyWriterSitesTests
{
    // 書き手の形：名の前が語の境（ImposedRegimeLegitimacy などは数えない）・代入と複合代入（== と => は数えない）
    internal static readonly Regex Writer = new(@"\bLegitimacy\s*(=(?![=>])|\+=|-=|\*=|/=)", RegexOptions.Compiled);

    // 手で書いた参照表（ファイル・その行の文の一部）
    internal static readonly (string File, string Fragment)[] Expected =
    [
        ("Politics.cs", "w.Legitimacy = legClamped;"),
        ("Politics.cs", "w.Legitimacy = legFloor;"),
        ("World.cs", "Legitimacy = System.Math.Max(0, Legitimacy - (-net) * effect);"),
        ("Diplomacy.cs", "dw.Legitimacy = Math.Min(dw.Legitimacy, c.ImposedRegimeLegitimacy);"),
        ("GovernanceSnapshot.cs", "w.Legitimacy = _legitimacy;"),
    ];

    // 名指しで外す行（書き手でない同名の定数）：App の系列名の定数
    internal static readonly (string File, string Fragment)[] NotWriters =
    [
        ("SeriesStore.cs", "Legitimacy = \"nation.legitimacy\""),
    ];

    internal static List<(string File, string Code)> Sites(IEnumerable<(string File, string Text)> files)
    {
        var found = new List<(string, string)>();
        foreach (var (file, text) in files)
            foreach (var raw in text.Split('\n'))
            {
                int c = raw.IndexOf("//", StringComparison.Ordinal);
                string code = (c >= 0 ? raw[..c] : raw).Trim();
                if (Writer.IsMatch(code) && !NotWriters.Any(x => x.File == file && code.Contains(x.Fragment, StringComparison.Ordinal))) found.Add((file, code));
            }
        return found;
    }

    internal static string[] Judge(List<(string File, string Code)> found)
    {
        var bad = new List<string>();
        foreach (var (f, code) in found)
            if (!Expected.Any(e => e.File == f && code.Contains(e.Fragment, StringComparison.Ordinal)))
                bad.Add($"表に無い書き手 {f}: {code}");
        foreach (var (f, frag) in Expected)
        {
            int n = found.Count(x => x.File == f && x.Code.Contains(frag, StringComparison.Ordinal));
            if (n != 1) bad.Add($"表の書き手 {f}: {frag} が {n} 件（1 件のはず）");
        }
        return bad.ToArray();
    }

    static IEnumerable<(string File, string Text)> EngineFiles()
    {
        string root = GoodIdGuardTests.RepoRoot();
        foreach (var project in new[] { "PriceOfBread.SimCore", "PriceOfBread.Runner", "PriceOfBread.Display", "PriceOfBread.App" })
            foreach (var f in Directory.GetFiles(Path.Combine(root, project), "*.cs", SearchOption.AllDirectories))
            {
                string rel = f.Replace('\\', '/');
                if (rel.Contains("/obj/") || rel.Contains("/bin/") || rel.Contains("/Instruments/")) continue;
                yield return (Path.GetFileName(f), File.ReadAllText(f));
            }
    }

    [Fact]
    public void 本体で正統性へ書くのは参照表の5か所だけ()
    {
        var files = EngineFiles().ToList();
        Assert.True(files.Count >= 50, $"走査した .cs が少ない（{files.Count}）＝走査が空");
        var found = Sites(files);
        var bad = Judge(found);
        Assert.True(bad.Length == 0, string.Join(" / ", bad));
        Assert.Equal(Expected.Length, found.Count);   // 対照：数えた書き手の数＝表の数（走査が空で緑にしない）
    }

    /// <summary>自己試験（人工の行・期待は手のリテラル）：形の見分けと両向きの判定。</summary>
    [Fact]
    public void 書き手の形と両向きの判定()
    {
        Assert.Matches(Writer, "w.Legitimacy = Math.Max(0, w.Legitimacy - c.X);");
        Assert.Matches(Writer, "wn.Legitimacy -= actualCost;");
        Assert.Matches(Writer, "Legitimacy += 0.1;");
        Assert.DoesNotMatch(Writer, "if (w.Legitimacy == 1) { }");
        Assert.DoesNotMatch(Writer, "double ImposedRegimeLegitimacy = 0.3;");
        Assert.DoesNotMatch(Writer, "w.Explain?.Add(\"Legitimacy\", \"x\", 1);");
        Assert.DoesNotMatch(Writer, "public double Legitimacy { get; internal set; } = 1.0;");
        var all = Expected.Select(e => (e.File, "    " + e.Fragment + "   // 注")).ToList();
        Assert.Empty(Judge(Sites(all)));
        var plus = all.Append(("Fiscal.cs", "w.Legitimacy = Math.Max(0, w.Legitimacy - c.DefaultLegitimacyHit);")).ToList();
        Assert.Single(Judge(Sites(plus)));   // 表に無い書き手が 1 つ増えた
        var minus = all.Skip(1).ToList();
        Assert.Single(Judge(Sites(minus)));  // 表の 1 か所が消えた
        var commented = all.Append(("Fiscal.cs", "// w.Legitimacy -= 1;")).ToList();
        Assert.Empty(Judge(Sites(commented)));   // 注の中は数えない
    }
}
