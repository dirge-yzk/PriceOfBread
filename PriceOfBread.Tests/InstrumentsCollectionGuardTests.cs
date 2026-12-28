using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2383) c376sm 計器の全体の口（<c>Instruments.Configure</c>）を呼ぶ試験のクラスは、自分か外側のクラスに <c>[Collection("Instruments")]</c> を持つ＝同じ口を使う試験と並べて走らせない（台帳の起票 0 の 458 の②）。
/// ソースの走査：注釈と文字列を <see cref="ValueScan.Strip"/> で消し、波かっこでクラスの入れ子を追い、呼びの行を囲む型のどれかが札を持つかを見る。作り物（入れ子の Rig・Off など）は外側の試験のクラスの札で足りる。
/// 母集合は PriceOfBread.Tests と PriceOfBread.Tests.Ui。Tests.Ui には「Instruments」の組の宣言（CollectionDefinition）が無く、札は同じ名のクラスを並べない働きだけ＝それでも札の有無は同じ意味なので見る。
/// 突然変異：既存の試験のクラスの札を 1 つ外す→赤。期待は手の字（自己試験）。</summary>
public class InstrumentsCollectionGuardTests
{
    private static string RepoRoot([CallerFilePath] string self = "") => Path.GetDirectoryName(Path.GetDirectoryName(self))!;

    private static bool Declares(string line) => System.Text.RegularExpressions.Regex.IsMatch(line, @"\b(class|record|struct)\s+\w+");
    private static string TypeName(string line) => System.Text.RegularExpressions.Regex.Match(line, @"\b(?:class|record|struct)\s+(\w+)").Groups[1].Value;

    /// <summary>札の有無：型の宣言の行か、すぐ上の続く属性・注の行に <c>[Collection("Instruments")]</c> が在る（文字列の中身は元の字で読む）。</summary>
    private static bool HasTag(string[] orig, int declLine)
    {
        if (orig[declLine].Contains("Collection(\"Instruments\")")) return true;
        for (int k = declLine - 1; k >= 0; k--)
        {
            string t = orig[k].TrimStart();
            if (!(t.StartsWith('[') || t.StartsWith("//"))) break;
            if (t.Contains("Collection(\"Instruments\")")) return true;
        }
        return false;
    }

    /// <summary>Configure を呼ぶ型（入れ子は内側）の数と、囲む型のどれにも札が無い呼びの（行・型の名）。</summary>
    internal static (int Types, List<(int Line, string Type)> Bad) Scan(string text)
    {
        string[] orig = text.Split('\n'), s = ValueScan.Strip(text).Split('\n');
        var stack = new List<(string Name, int Line)?>(); (string Name, int Line)? pend = null;
        var seen = new HashSet<int>(); var bad = new List<(int, string)>();
        for (int i = 0; i < s.Length; i++)
        {
            if (pend is null && Declares(s[i]) && !s[i].Contains("=>")) pend = (TypeName(s[i]), i);
            if (s[i].Contains("Instruments.Configure("))
            {
                var inner = stack.LastOrDefault(x => x is not null);
                if (inner is null) bad.Add((i + 1, "（型の外）"));
                else
                {
                    seen.Add(inner.Value.Line);
                    if (!stack.Where(x => x is not null).Any(x => HasTag(orig, x!.Value.Line))) bad.Add((i + 1, inner.Value.Name));
                }
            }
            foreach (char ch in s[i])
            {
                if (ch == '{') { stack.Add(pend); pend = null; }
                else if (ch == '}') stack.RemoveAt(stack.Count - 1);
                else if (ch == ';') pend = null;
            }
        }
        return (seen.Count, bad);
    }

    private static IEnumerable<string> TestFiles(string project)
        => Directory.EnumerateFiles(Path.Combine(RepoRoot(), project), "*.cs", SearchOption.AllDirectories)
            .Where(f => { string rel = Path.GetRelativePath(Path.Combine(RepoRoot(), project), f).Replace('\\', '/'); return !rel.StartsWith("obj/") && !rel.StartsWith("bin/"); })
            .OrderBy(f => f, StringComparer.Ordinal);

    [Theory]
    [InlineData("PriceOfBread.Tests", 100)]
    [InlineData("PriceOfBread.Tests.Ui", 1)]
    public void 計器の口を開く試験のクラスは計器の組の札を持つ(string project, int minTypes)
    {
        int types = 0; var bad = new List<string>();
        foreach (var f in TestFiles(project))
        {
            var (n, b) = Scan(File.ReadAllText(f));
            types += n;
            foreach (var (line, type) in b) bad.Add($"{Path.GetFileName(f)}:{line} {type}");
        }
        Assert.True(types >= minTypes, $"{project}：Configure を呼ぶ型が {types} 組（{minTypes} 以上のはず）＝走査が空");
        Assert.True(bad.Count == 0, $"{project}：[Collection(\"Instruments\")] の無い型が Instruments.Configure を呼ぶ（並べて走らせると静的な口を取り合う）：{string.Join("・", bad)}");
    }

    /// <summary>自己試験（手の字）：札なし→赤・札あり→緑・外側に札ある入れ子の作り物→緑・札の無い入れ子の試験のクラス→赤・注と文字列の中の呼びは数えない。</summary>
    [Fact]
    public void M1_札の無い作り物の字は赤で_札のある字と入れ子の作り物と注は緑()
    {
        var none = Scan("public class A\n{\n    void F() { Instruments.Configure(d, null); }\n}\n");
        Assert.Equal(1, none.Types); var one = Assert.Single(none.Bad); Assert.Equal(3, one.Line); Assert.Equal("A", one.Type);

        var tagged = Scan("[Collection(\"Instruments\")]   // 札\npublic class A\n{\n    void F() { Instruments.Configure(d, null); }\n}\n");
        Assert.Equal(1, tagged.Types); Assert.Empty(tagged.Bad);

        var docTagged = Scan("/// <summary>注</summary>\n[Collection(\"Instruments\")]\npublic class A\n{\n    void F() { Instruments.Configure(d, null); }\n}\n");
        Assert.Empty(docTagged.Bad);

        var nestedHelper = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    sealed class Rig\n    {\n        public Rig() { Instruments.Configure(d, null); }\n    }\n    record Run(int X);\n    void F() { }\n}\n");
        Assert.Equal(1, nestedHelper.Types); Assert.Empty(nestedHelper.Bad);

        var nestedUntagged = Scan("public class A\n{\n    sealed class Rig\n    {\n        public Rig() { Instruments.Configure(d, null); }\n    }\n}\n");
        var two = Assert.Single(nestedUntagged.Bad); Assert.Equal(5, two.Line); Assert.Equal("Rig", two.Type);

        var nestedOwnTag = Scan("public class A\n{\n    [Collection(\"Instruments\")]\n    public class B\n    {\n        void F() { Instruments.Configure(d, null); }\n    }\n}\n");
        Assert.Empty(nestedOwnTag.Bad);

        var mention = Scan("public class A\n{\n    // Instruments.Configure(d, null);\n    string s = \"Instruments.Configure(d, null)\";\n}\n");
        Assert.Equal(0, mention.Types); Assert.Empty(mention.Bad);
    }
}
