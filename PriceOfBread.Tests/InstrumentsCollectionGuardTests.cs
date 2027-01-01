using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2383) c376sm 計器の全体の口（<c>Instruments.Configure</c>）を呼ぶ試験のクラスは、自分か外側のクラスに <c>[Collection("Instruments")]</c> を持つ＝同じ口を使う試験と並べて走らせない（台帳の起票 0 の 458 の②）。
/// ソースの走査：注釈と文字列を <see cref="ValueScan.Strip"/> で消し、波かっこでクラスの入れ子を追い、呼びの行を囲む型のどれかが札を持つかを見る。作り物（入れ子の Rig・Off など）は外側の試験のクラスの札で足りる。
/// 母集合は PriceOfBread.Tests と PriceOfBread.Tests.Ui。両方に「Instruments」の組の宣言（CollectionDefinition・DisableParallelization）が在る（(2387) Tests.Ui は InstrumentsCollectionUi＝名前空間が同じ Tests の InstrumentsCollection と型名がぶつからない形）＝宣言が消えると赤（宣言の番人）。札は属性の行だけで認める（注にした札は数えない）。外側のクラスにだけ札が在る入れ子の試験のクラス（中に Fact か Theory）は赤＝xunit は外側の札を継がない。
/// 突然変異：既存の試験のクラスの札を 1 つ外す→赤。期待は手の字（自己試験）。</summary>
public class InstrumentsCollectionGuardTests
{
    private static string RepoRoot([CallerFilePath] string self = "") => Path.GetDirectoryName(Path.GetDirectoryName(self))!;

    private static bool Declares(string line) => System.Text.RegularExpressions.Regex.IsMatch(line, @"\b(class|record|struct)\s+\w+");
    private static string TypeName(string line) => System.Text.RegularExpressions.Regex.Match(line, @"\b(?:class|record|struct)\s+(\w+)").Groups[1].Value;

    /// <summary>行の注（// 以降）を除いた字に札が在る。</summary>
    private static bool IsTagAttr(string line)
    {
        int c = line.IndexOf("//", StringComparison.Ordinal);
        return (c < 0 ? line : line[..c]).Contains("Collection(\"Instruments\")");
    }

    /// <summary>札の有無：型の宣言の行か、すぐ上の続く属性・注の行に <c>[Collection("Instruments")]</c> が在る（文字列の中身は元の字で読む）。</summary>
    private static bool HasTag(string[] orig, int declLine)
    {
        if (IsTagAttr(orig[declLine])) return true;
        for (int k = declLine - 1; k >= 0; k--)
        {
            string t = orig[k].TrimStart();
            if (t.StartsWith("//")) continue;   // (2387) 注の行は飛ばすだけ＝注にした札は札でない
            if (!t.StartsWith('[')) break;
            if (IsTagAttr(t)) return true;
        }
        return false;
    }

    private sealed class TypeInfo
    {
        public string Name = ""; public int Decl, End = int.MaxValue; public int? Parent; public bool OwnsTest, ExprBody; public string LastMember = "";
    }

    private static readonly System.Text.RegularExpressions.Regex MemberDecl = new(@"^\s*(?:\[[^\]]*\]\s*)*(?:(?:[\w<>\[\],.?]+|\([^()]*\)\??)\s+)+(\w+)\s*(?:<[^>]*>)?\s*\(");   // (2399) (f) 組（タプル）を返す関数も宣言と読む

    /// <summary>(2391) 角かっこの中身を括弧の外のコンマで割り、名で試験の印（Fact・Theory・名が Fact か Theory で終わる物）が在るか＝[Trait(…), Fact] も読む。</summary>
    private static bool IsTestAttrList(string inner)
    {
        int depth = 0, from = 0; var parts = new List<string>();
        for (int k = 0; k <= inner.Length; k++)
        {
            if (k < inner.Length && inner[k] is '(' or '[' or '<') depth++;
            else if (k < inner.Length && inner[k] is ')' or ']' or '>') depth--;
            else if (k == inner.Length || (inner[k] == ',' && depth == 0)) { parts.Add(inner[from..k]); from = k + 1; }
        }
        foreach (var part in parts)
        {
            var m = System.Text.RegularExpressions.Regex.Match(part, @"^\s*(?:[\w.]+\.)?(\w+?)(?:Attribute)?\s*(?:\(|$)");
            if (m.Success && (m.Groups[1].Value.EndsWith("Fact") || m.Groups[1].Value.EndsWith("Theory"))) return true;
        }
        return false;
    }

    /// <summary>Configure を呼ぶ型（入れ子は内側）の数と、札の要る型に札が無い呼びの（行・型の名）。
    /// (2391) 札の要る型＝囲む型を内側から見て最初の「自分の中に試験を持つ型」（無ければ囲む型のどれか）。札つきの外側が Configure を呼ぶ助けを持ち、札なしの入れ子の試験のクラスがその名で呼ぶ時も赤（名での追いは 1 段）。</summary>
    internal static (int Types, List<(int Line, string Type)> Bad) Scan(string text)
    {
        string[] orig = text.Split('\n'), s = ValueScan.Strip(text).Split('\n');
        var types = new List<TypeInfo>(); var stack = new List<int?>(); (string Name, int Line)? pend = null;
        var calls = new List<(int Line, List<int> Chain, string Member)>();
        var decls = new List<(int Line, string Name, int Owner)>();   // (2395) ② 型の直下の関数の宣言（行・名）＝呼びの行の return 関数(); は入れない
        for (int i = 0; i < s.Length; i++)
        {
            if (pend is null && Declares(s[i]) && !s[i].Contains("=>")) pend = (TypeName(s[i]), i);
            if (pend is { } pl && pl.Line == i && s[i].IndexOf('{') is var ob and >= 0 && MemberDecl.Match(s[i][(ob + 1)..]) is { Success: true } om) decls.Add((i, om.Groups[1].Value, types.Count));   // (2404) (b) 1 行で書いた内側の型の中の関数も宣言に数える（型はこの行の { で積まれる）
            if (stack.Count > 0 && stack[^1] is { } top)
            {
                var md = MemberDecl.Match(s[i]);
                if (md.Success && !Declares(s[i]) && !types[top].ExprBody) { types[top].LastMember = md.Groups[1].Value; decls.Add((i, md.Groups[1].Value, top)); }   // (2399) (g) 式の本体の続きの行（new Rig( など）は新しい宣言でない
            }
            if (s[i].Contains("Instruments.Configure("))
            {
                var chain = new List<int>();
                for (int k = stack.Count - 1; k >= 0; k--) if (stack[k] is { } t) chain.Add(t);
                calls.Add((i + 1, chain, chain.Count > 0 ? types[chain[0]].LastMember : ""));
            }
            for (int c = 0; c < s[i].Length; c++)
            {
                char ch = s[i][c];
                if (ch == '=' && c + 1 < s[i].Length && s[i][c + 1] == '>' && stack.Count > 0 && stack[^1] is { } eb) types[eb].ExprBody = true;   // (2399) (g) 型の直下の式の本体＝次の ; まで続く（途中の波かっこ＝入れ子の式の本体は関数の終わりでない）
                if (ch == '{')
                {
                    if (pend is { } p) { types.Add(new TypeInfo { Name = p.Name, Decl = p.Line, Parent = stack.LastOrDefault(x => x is not null) }); stack.Add(types.Count - 1); }
                    else stack.Add(null);
                    pend = null;
                }
                else if (ch == '}')
                {
                    if (stack[^1] is { } e) types[e].End = i;
                    stack.RemoveAt(stack.Count - 1);
                    if (stack.Count > 0 && stack[^1] is { } outer && !types[outer].ExprBody) types[outer].LastMember = "";   // (2395) ③ 関数（かプロパティ）の波かっこを閉じたら直前の関数の名を残さない
                }
                else if (ch == ';')
                {
                    pend = null;
                    if (stack.Count > 0 && stack[^1] is { } own) { types[own].LastMember = ""; types[own].ExprBody = false; }      // (2395) ③ 型の直下の文（初期値・式の本体・宣言だけの関数）の終わりでも残さない
                }
                else if (ch == '[' && (s[i][..c].Trim().Length == 0 || ";{}]".Contains(s[i][..c].TrimEnd().LastOrDefault())))
                {
                    int depth = 0, close = -1;
                    for (int k = c; k < s[i].Length; k++) { if (s[i][k] == '[') depth++; else if (s[i][k] == ']' && --depth == 0) { close = k; break; } }
                    var own = stack.LastOrDefault(x => x is not null);
                    if (close > c && own is { } o && IsTestAttrList(s[i].Substring(c + 1, close - c - 1))) types[o].OwnsTest = true;
                }
            }
        }
        // (2411) 波かっこの対（開く行・閉じる行・深さ）と、行の頭の深さ。局所関数の宣言の範囲＝それを直に囲む波かっこの中だけ
        var blk = new List<(int Open, int OpenCol, int Close, int CloseCol, int Depth)>(); var lineDepth = new int[s.Length]; var blkStack = new Stack<int>();
        for (int i = 0; i < s.Length; i++)
        {
            lineDepth[i] = blkStack.Count;
            for (int c = 0; c < s[i].Length; c++)
            {
                if (s[i][c] == '{') { blk.Add((i, c, int.MaxValue, 0, blkStack.Count)); blkStack.Push(blk.Count - 1); }
                else if (s[i][c] == '}' && blkStack.Count > 0) { int t = blkStack.Pop(); blk[t] = (blk[t].Open, blk[t].OpenCol, i, c, blk[t].Depth); }
            }
        }
        var seen = new HashSet<int>(); var bad = new List<(int, string)>();
        foreach (var (line, chain, member) in calls)
        {
            if (chain.Count == 0) { bad.Add((line, "（型の外）")); continue; }
            seen.Add(types[chain[0]].Decl);
            int owner = chain.FirstOrDefault(k => types[k].OwnsTest, -1);
            bool covered = owner >= 0 ? HasTag(orig, types[owner].Decl) : chain.Any(k => HasTag(orig, types[k].Decl));
            if (!covered && !bad.Contains((line, types[owner >= 0 ? owner : chain[0]].Name))) bad.Add((line, types[owner >= 0 ? owner : chain[0]].Name));
            // 助けの関数：札のある型 anc の中の型 h（anc 自身か作り物）の関数 M が Configure を呼ぶ時、anc の中の札なしの入れ子の試験のクラス N が M を使えば赤（名での追いは 1 段）。
            //   h が anc 自身なら M( の呼び。h が入れ子の作り物 T なら new T( （M が T の作り手の時）・T.M( ・T の値.M( ・new T(…).M( 。(2395) ① 入れ子の作り物の形
            int anc = chain.FirstOrDefault(k => HasTag(orig, types[k].Decl), -1), h = chain[0];
            if (member.Length > 0 && anc >= 0)
            {
                string tn = types[h].Name, mq = System.Text.RegularExpressions.Regex.Escape(member), tq = System.Text.RegularExpressions.Regex.Escape(tn);
                var rxSelf = new System.Text.RegularExpressions.Regex(@"(?<![\w.])" + mq + @"\s*\(");   // (2399) 名だけの呼び（. の後ろの同名は別の型の物）
                // (2399) (e) new A.Rig( のように型の前に外側の名を付けた形。(2404) (b) 付けてよい名は h を囲む型の名だけ＝new Other.Rig( は別の型
                var encl = new List<string>(); if (h != anc) for (int? q = types[h].Parent; q is { } qq; q = types[qq].Parent) { encl.Add(System.Text.RegularExpressions.Regex.Escape(types[qq].Name)); if (qq == anc) break; }
                string qn = string.Join("|", encl), Qual = encl.Count == 0 ? "" : @"(?:(?:" + qn + @")\s*\.\s*)*", QualReq = encl.Count == 0 ? "(?!)" : @"(?:(?:" + qn + @")\s*\.\s*)+";
                var rxNew = new System.Text.RegularExpressions.Regex(@"\bnew\s+" + Qual + tq + @"\s*[({]");   // (2399) (c) new Rig { } も
                string Ns = @"(?:\w+\s*\.\s*)*?";   // (2411) ② 名前空間の前置き（O.A.Rig の O.）。外側の名 A を必ず含む形にだけ付ける＝new Other.Rig( は別の型のまま
                string QualNew = h == anc ? @"(?:\w+\s*\.\s*)*" : "(?:" + Qual + "|" + Ns + QualReq + ")";   // (2415) 作りと型の前置き：自分が札の型 A なら名前空間だけ（X.A x = new X.A();）・作り物ならその外側の名（名前空間つきも）
                var rxTyped = new System.Text.RegularExpressions.Regex(@"(?<![\w.])(?:" + Qual + "|" + Ns + QualReq + ")" + tq + @"\s+\w+\s*=\s*new\s*[({]");   // (2411) ③ Other.Rig r = new(); は別の型＝前に . を許さない   // (2399) (d) Rig r = new(); の型を略した作り
                var rxQual = new System.Text.RegularExpressions.Regex(@"\b" + System.Text.RegularExpressions.Regex.Escape(types[anc].Name) + @"\s*\.\s*" + mq + @"\s*\(");   // (2399) (a) 外側の名を付けた呼び＝自分の同名の関数があっても外側の物
                var rxStatic = new System.Text.RegularExpressions.Regex(@"(?<![\w.])" + Qual + tq + @"\s*\.\s*" + mq + @"\s*\(");   // (2404) (b) Other.Rig.Help( は別の型
                var rxNewQ = new System.Text.RegularExpressions.Regex(@"\bnew\s+" + Ns + QualReq + tq + @"\s*[({]");   // (2404) (c) 自分の Rig を持つ型が外側の名を付けて作る new A.Rig(
                var rxStaticQ = new System.Text.RegularExpressions.Regex(@"(?<![\w.])" + Ns + QualReq + tq + @"\s*\.\s*" + mq + @"\s*\(");
                var rxNewDot = new System.Text.RegularExpressions.Regex(@"\bnew\s+" + QualNew + tq + @"\s*(?:\([^)]*\)|\{[^}]*\})\s*\.\s*" + mq + @"\s*\(");
                var rxVar = new System.Text.RegularExpressions.Regex(@"(?:(?<![\w.])" + QualNew + tq + @"\s+|\bvar\s+)(\w+)\s*(?:=\s*(?:new\s+" + QualNew + tq + @"\b)?|[;,)])");
                bool Within(int node, int outer) { for (int? q = node; q is { } qq; q = types[qq].Parent) if (qq == outer) return true; return false; }
                for (int n = 0; n < types.Count; n++)
                {
                    var nt = types[n];
                    if (n == h || !nt.OwnsTest || HasTag(orig, nt.Decl) || !Within(n, anc) || n == anc || Within(h, n) || (h != anc && Within(n, h))) continue;
                    // (2399) 助けの名の持ち主を決める 1 か所：行 k の名だけの呼びは、その行を囲む型（n から anc の手前まで）のどれかが同じ名の関数を直下に持てば自分の物（内側の型だけが持つ名は、外側の型の呼びの持ち主でない）
                    bool Owned(int k) { int inner = n; for (int j = 0; j < types.Count; j++) if (j != anc && Within(j, n) && types[j].Decl <= k && k <= types[j].End && types[j].Decl >= types[inner].Decl) inner = j; for (int? q = inner; q is { } qq && qq != anc; q = types[qq].Parent) if (decls.Any(d => d.Name == member && d.Owner == qq)) return true; return LocalOwns(n, k); }
                    // (2411) ① 局所関数：型 n の関数の中の 〈型の語 名( 引数 ) {〉か〈=>〉は宣言。範囲は、それを直に囲む波かっこの行の内だけ（名前だけの呼び・return Help(); ・if (ok) Help(); は宣言でない）
                    bool LocalOwns(int tn0, int k)
                    {
                        var rxLoc = new System.Text.RegularExpressions.Regex(@"(?<![\w.])(?!(?:return|new|else|await|throw|yield|case|using|if|while|for|foreach|switch|lock|when|and|or|is|in)\b)(?<tw>[A-Za-z_][\w<>\[\],?()]*|(?<=[)\[])[\w<>\[\],?]+|(?<![\w)\]>])\((?:[^(),;{}=&|!+*/""']|\([^()]*\))+(?:,(?:[^(),;{}=&|!+*/""']|\([^()]*\))+)+\))(?:\s*\.\s*\w+)*\s+" + mq + @"\s*(?:<[^<>()]*>)?\s*\([^()]*\)\s*(?:\{|=>)");
                        for (int j = types[tn0].Decl; j <= Math.Min(types[tn0].End, s.Length - 1); j++)
                        {
                            string two = s[j] + "\n" + (j + 1 < s.Length ? s[j + 1] : "");
                            var lm = rxLoc.Match(two);
                            while (lm.Success && !TypeWordPaired(lm.Groups["tw"].Value, two.Substring(0, lm.Index))) lm = rxLoc.Match(two, lm.Index + 1);   // (2423) 山かっこの対が合わない語（when n> Help() の n>）は型の語から外す
                            if (!lm.Success || lm.Index >= s[j].Length) continue;   // 波かっこを次の行へ置く書き方も
                            int best = -1;   // 宣言の字の位置を含む、一番内側の波かっこ（型の本体より深い物＝関数の中）
                            for (int bi = 0; bi < blk.Count; bi++)
                            {
                                var q = blk[bi];
                                bool after = q.Open < j || (q.Open == j && q.OpenCol < lm.Index), before = q.Close > j || (q.Close == j && q.CloseCol > lm.Index);
                                if (after && before && q.Depth >= lineDepth[types[tn0].Decl] + 1 && (best < 0 || q.Depth >= blk[best].Depth)) best = bi;
                            }
                            if (best >= 0 && blk[best].Open <= k && k <= blk[best].Close) return true;
                        }
                        return false;
                    }
                    bool ownName = h != anc && types.Where((x, j) => j != n && Within(j, n) && x.Name == tn).Any();                  // (2395) ① 同じ名の型を自分（か内側）で持つなら、その名は自分の物。(2404) (c) ただし外側の名を付けた作りは A の物
                    var vars = new List<string>();
                    if (!ownName)
                        for (int k = nt.Decl; k <= Math.Min(nt.End, s.Length - 1); k++)
                            foreach (System.Text.RegularExpressions.Match vm in rxVar.Matches(s[k]))
                                if (vm.Value.StartsWith("var") ? vm.Value.Contains("new") && System.Text.RegularExpressions.Regex.IsMatch(vm.Value, @"new\s+" + QualNew + tq + @"\b") : true) vars.Add(vm.Groups[1].Value);
                    for (int k = nt.Decl; k <= Math.Min(nt.End, s.Length - 1); k++)
                    {
                        bool hit = ownName ? (member == tn && rxNewQ.IsMatch(s[k])) || rxStaticQ.IsMatch(s[k])
                            : h == anc ? (rxSelf.IsMatch(s[k]) && !Owned(k)) || rxQual.IsMatch(s[k]) || rxNewDot.IsMatch(s[k]) || vars.Any(v => System.Text.RegularExpressions.Regex.IsMatch(s[k], @"\b" + System.Text.RegularExpressions.Regex.Escape(v) + @"\s*\.\s*" + mq + @"\s*\("))   // (2404) (a) A の静的でない助けを A の値（new A().Help( ・A a の a.Help( ）で呼ぶ
                            : (member == tn && (rxNew.IsMatch(s[k]) || rxNewQ.IsMatch(s[k]) || rxTyped.IsMatch(s[k]))) || rxStatic.IsMatch(s[k]) || rxStaticQ.IsMatch(s[k]) || rxNewDot.IsMatch(s[k])
                              || vars.Any(v => System.Text.RegularExpressions.Regex.IsMatch(s[k], @"\b" + System.Text.RegularExpressions.Regex.Escape(v) + @"\s*\.\s*" + mq + @"\s*\("));
                        if (hit && !bad.Contains((k + 1, nt.Name))) bad.Add((k + 1, nt.Name));
                    }
                }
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

    [Fact]
    public void 計器の組の宣言が両方の試験の組立に在る()
    {
        foreach (var project in new[] { "PriceOfBread.Tests", "PriceOfBread.Tests.Ui" })
        {
            int n = TestFiles(project).Sum(f => File.ReadAllLines(f).Count(l => !l.TrimStart().StartsWith("//") && l.Contains("[CollectionDefinition(\"Instruments\"") && l.Contains("DisableParallelization = true")));
            Assert.True(n == 1, $"{project}：[CollectionDefinition(\"Instruments\", DisableParallelization = true)] が {n} 個（1 個のはず）＝札だけでは並べて走るのを止められない");
        }
    }

    /// <summary>自己試験（手の字）：(2391) 抜け 3 つ（札なしの試験のクラスの中の作り物・外側の助けの関数・[Trait, Fact] の並び）も同じ形で。札なし→赤・札あり→緑・外側に札ある入れ子の作り物→緑・札の無い入れ子の試験のクラス→赤・注と文字列の中の呼びは数えない。</summary>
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

        // (2387) 注にした札は札でない（// でも /// でも）→赤。属性の行の後ろの注は札のまま
        var commented = Scan("// [Collection(\"Instruments\")]\npublic class A\n{\n    void F() { Instruments.Configure(d, null); }\n}\n");
        var c1 = Assert.Single(commented.Bad); Assert.Equal(4, c1.Line); Assert.Equal("A", c1.Type);
        Assert.Single(Scan("/// <summary>[Collection(\"Instruments\")]</summary>\npublic class A\n{\n    void F() { Instruments.Configure(d, null); }\n}\n").Bad);

        // (2387) 外側にだけ札が在る入れ子の試験のクラス（Fact を持つ）→赤。作り物（Fact なし）は緑・入れ子が自分の札を持てば緑
        var nestedTest = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    public class B\n    {\n        [Fact]\n        public void T() { Instruments.Configure(d, null); }\n    }\n}\n");
        var n1 = Assert.Single(nestedTest.Bad); Assert.Equal(7, n1.Line); Assert.Equal("B", n1.Type);
        var nestedTheory = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    public class B\n    {\n        [Theory]\n        public void T(int x) { Instruments.Configure(d, null); }\n    }\n}\n");
        Assert.Single(nestedTheory.Bad);
        var nestedTestOwn = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    [Collection(\"Instruments\")]\n    public class B\n    {\n        [Fact]\n        public void T() { Instruments.Configure(d, null); }\n    }\n}\n");
        Assert.Empty(nestedTestOwn.Bad);

        // (2391) 抜け (a)：札つきの A の中の、札なしの試験のクラス B の中の作り物 Rig が呼ぶ→赤（B に札が要る）。B が自分の札を持てば緑
        var rigInUntaggedTest = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    public class B\n    {\n        sealed class Rig\n        {\n            public Rig() { Instruments.Configure(d, null); }\n        }\n        [Fact]\n        public void T() { }\n    }\n}\n");
        var r1 = Assert.Single(rigInUntaggedTest.Bad); Assert.Equal(8, r1.Line); Assert.Equal("B", r1.Type);
        Assert.Empty(Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    [Collection(\"Instruments\")]\n    public class B\n    {\n        sealed class Rig\n        {\n            public Rig() { Instruments.Configure(d, null); }\n        }\n        [Fact]\n        public void T() { }\n    }\n}\n").Bad);

        // (2391) 抜け (b)：札つきの外側 A の助け Help が Configure を呼び、札なしの入れ子の試験のクラス B が Help( で呼ぶ→赤。呼ばない B・自分の札を持つ B は緑
        string helperA = "[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() { Instruments.Configure(d, null); }\n    [Fact]\n    public void X() { Help(); }\n";
        var viaHelper = Scan(helperA + "    public class B\n    {\n        [Fact]\n        public void T() { Help(); }\n    }\n}\n");
        var h1 = Assert.Single(viaHelper.Bad); Assert.Equal(10, h1.Line); Assert.Equal("B", h1.Type);
        Assert.Empty(Scan(helperA + "    public class B\n    {\n        [Fact]\n        public void T() { }\n    }\n}\n").Bad);
        Assert.Empty(Scan(helperA + "    [Collection(\"Instruments\")]\n    public class B\n    {\n        [Fact]\n        public void T() { Help(); }\n    }\n}\n").Bad);

        // (2391) 抜け (c)：角かっこの中に [Trait(…), Fact] と並べた試験→試験として読む（赤）。Fact でない印の並びだけなら試験でない（緑）
        var traitFact = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    public class B\n    {\n        [Trait(\"a\", \"b\"), Fact]\n        public void T() { Instruments.Configure(d, null); }\n    }\n}\n");
        var t1 = Assert.Single(traitFact.Bad); Assert.Equal(7, t1.Line); Assert.Equal("B", t1.Type);
        Assert.Empty(Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    public class B\n    {\n        [Trait(\"a\", \"b\"), Obsolete]\n        public void T() { Instruments.Configure(d, null); }\n    }\n}\n").Bad);

        var mention = Scan("public class A\n{\n    // Instruments.Configure(d, null);\n    string s = \"Instruments.Configure(d, null)\";\n}\n");
        Assert.Equal(0, mention.Types); Assert.Empty(mention.Bad);
    }

    /// <summary>(2395) c379cg ①：札つきの A の中の作り物 Rig の作り手が Configure を呼び、札なしの入れ子の試験のクラス B が <c>new Rig(</c> で使う→赤。B が自分の札を持つ・Rig を使わない・B の中に同じ名の Rig を持つ→緑。</summary>
    [Fact]
    public void M2_入れ子の作り物の作り手を札なしの試験のクラスが作れば赤()
    {
        string head = "[Collection(\"Instruments\")]\npublic class A\n{\n    sealed class Rig\n    {\n        public Rig() { Instruments.Configure(d, null); }\n    }\n";
        var bad = Scan(head + "    public class B\n    {\n        [Fact]\n        public void T() { var r = new Rig(); }\n    }\n}\n");
        var b1 = Assert.Single(bad.Bad); Assert.Equal(11, b1.Line); Assert.Equal("B", b1.Type);
        Assert.Empty(Scan(head + "    [Collection(\"Instruments\")]\n    public class B\n    {\n        [Fact]\n        public void T() { var r = new Rig(); }\n    }\n}\n").Bad);
        Assert.Empty(Scan(head + "    public class B\n    {\n        [Fact]\n        public void T() { }\n    }\n}\n").Bad);
        Assert.Empty(Scan(head + "    public class B\n    {\n        sealed class Rig { }\n        [Fact]\n        public void T() { var r = new Rig(); }\n    }\n}\n").Bad);
    }

    /// <summary>(2395) c379cg ①：作り物の型 H の関数 Help が Configure を呼び、札なしの入れ子の試験のクラスが <c>H.Help(</c> か、H の値を通した <c>r.Run(</c> で使う→赤。呼ばない・自分の札を持つ→緑。</summary>
    [Fact]
    public void M3_入れ子の作り物の関数を札なしの試験のクラスが呼べば赤()
    {
        string head = "[Collection(\"Instruments\")]\npublic class A\n{\n    static class H\n    {\n        public static void Help() { Instruments.Configure(d, null); }\n    }\n";
        var viaType = Scan(head + "    public class B\n    {\n        [Fact]\n        public void T() { H.Help(); }\n    }\n}\n");
        var h1 = Assert.Single(viaType.Bad); Assert.Equal(11, h1.Line); Assert.Equal("B", h1.Type);
        Assert.Empty(Scan(head + "    [Collection(\"Instruments\")]\n    public class B\n    {\n        [Fact]\n        public void T() { H.Help(); }\n    }\n}\n").Bad);
        Assert.Empty(Scan(head + "    public class B\n    {\n        [Fact]\n        public void T() { }\n    }\n}\n").Bad);

        string head2 = "[Collection(\"Instruments\")]\npublic class A\n{\n    sealed class Rig\n    {\n        public void Run() { Instruments.Configure(d, null); }\n    }\n";
        var viaValue = Scan(head2 + "    public class B\n    {\n        [Fact]\n        public void T() { Rig r = new Rig(); r.Run(); }\n    }\n}\n");
        var v1 = Assert.Single(viaValue.Bad); Assert.Equal(11, v1.Line); Assert.Equal("B", v1.Type);
        var viaVar = Scan(head2 + "    public class B\n    {\n        [Fact]\n        public void T() { var r = new Rig(); r.Run(); }\n    }\n}\n");
        Assert.Single(viaVar.Bad);
        Assert.Empty(Scan(head2 + "    public class B\n    {\n        [Fact]\n        public void T() { var r = new Rig(); }\n    }\n}\n").Bad);
    }

    /// <summary>(2395) c379cg ②：札つきの A の助け Help が Configure を呼ぶ。札なしの入れ子の試験のクラス B が同じ名の関数 Help を自分で持ち（か B の内側の型が持ち）その名を呼ぶだけなら緑。持たずに呼べば赤のまま。</summary>
    [Fact]
    public void M4_同じ名の関数を自分で持つ試験のクラスの呼びは赤にしない()
    {
        string head = "[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() { Instruments.Configure(d, null); }\n";
        Assert.Empty(Scan(head + "    public class B\n    {\n        static void Help() { }\n        [Fact]\n        public void T() { Help(); }\n    }\n}\n").Bad);
        Assert.Empty(Scan(head + "    public class B\n    {\n        sealed class Inner\n        {\n            public void Help() { }\n        }\n        [Fact]\n        public void T() { new Inner().Help(); }\n    }\n}\n").Bad);
        var none = Scan(head + "    public class B\n    {\n        [Fact]\n        public void T() { Help(); }\n    }\n}\n");
        var n1 = Assert.Single(none.Bad); Assert.Equal(8, n1.Line); Assert.Equal("B", n1.Type);
        // 持つのは宣言であって、呼びの行の return Help(); ではない
        var viaReturn = Scan(head + "    public class B\n    {\n        static int Q() { return Help(); }\n        [Fact]\n        public void T() { }\n    }\n}\n");
        Assert.Single(viaReturn.Bad);
    }

    /// <summary>(2395) c379cg ③：関数 Help の後のプロパティの中の Configure は、直前の関数の名（Help）で助けとして追わない＝B が Help() を呼んでも緑。波かっこを閉じた後・初期値の行の後も名を残さない。助けの関数そのものは赤のまま。</summary>
    [Fact]
    public void M5_プロパティや初期値の後に前の関数の名を残さない()
    {
        string tail = "    public class B\n    {\n        [Fact]\n        public void T() { Help(); }\n    }\n}\n";
        var afterProp = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() { }\n    static int P { get { Instruments.Configure(d, null); return 1; } }\n" + tail);
        Assert.Equal(1, afterProp.Types); Assert.Empty(afterProp.Bad);
        var afterInit = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() { }\n    static readonly object O = new Func<int>(() => { Instruments.Configure(d, null); return 1; });\n" + tail);
        Assert.Empty(afterInit.Bad);
        var afterExpr = Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() => Q();\n    static int P => Instruments.Configure(d, null);\n" + tail);
        Assert.Empty(afterExpr.Bad);
        Assert.Single(Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() { Instruments.Configure(d, null); }\n" + tail).Bad);
        Assert.Single(Scan("[Collection(\"Instruments\")]\npublic class A\n{\n    static void Help() =>\n        Instruments.Configure(d, null);\n" + tail).Bad);
    }

    // (2399) c380sm 見のがしていた形 (a)〜(g)。どれも「札つきの A の中の助け／作り物が Configure を呼ぶ」「札なしの入れ子の試験のクラス B が使う」で、形ごとに赤 1 と似た緑 1。
    private static string Case(string aBody, string bBody, bool bTag = false)
        => "[Collection(\"Instruments\")]\npublic class A\n{\n" + aBody + "    " + (bTag ? "[Collection(\"Instruments\")]\n    " : "") + "public class B\n    {\n" + bBody + "        [Fact]\n        public void T() { MARK }\n    }\n}\n";
    private static void Red(string text, string call)
    {
        text = text.Replace("MARK", call);
        var r = Scan(text); var one = Assert.Single(r.Bad); Assert.Equal("B", one.Type);
        Assert.Equal(Array.FindIndex(text.Split('\n'), l => l.Contains("public void T()")) + 1, one.Line);
    }
    private static void Green(string text, string call) => Assert.Empty(Scan(text.Replace("MARK", call)).Bad);
    private const string HelpA = "    static void Help() { Instruments.Configure(d, null); }\n";
    private const string RigA = "    sealed class Rig\n    {\n        public Rig() { Instruments.Configure(d, null); }\n        public void Run() { }\n    }\n";

    /// <summary>(a) 同じ名の助けを B が自分で持つ時、外側の物を A.Help() と名指して呼べば赤。名だけの Help()（自分の物）は緑。</summary>
    [Fact]
    public void M6_自分と同じ名の助けを持つクラスが外側の物を名指して呼べば赤()
    {
        string t = Case(HelpA, "        static void Help() { }\n");
        Red(t, "A.Help();"); Green(t, "Help();"); Green(t, "");
    }

    /// <summary>(b) 内側の型だけが同じ名を宣言し、B は外側の Help() を呼ぶなら赤（内側の型の物ではない）。内側の型の値を通した呼びは緑。</summary>
    [Fact]
    public void M7_内側の型だけが同じ名を持つ時に外側の助けを呼べば赤()
    {
        string t = Case(HelpA, "        sealed class Inner\n        {\n            public void Help() { }\n        }\n");
        Red(t, "Help();"); Green(t, "new Inner().Help();"); Green(t, "");
    }

    /// <summary>(c) 作り物を new Rig { }（丸かっこなし）で作れば赤。作り物でない型・作らないのは緑。</summary>
    [Fact]
    public void M8_丸かっこなしの初期化子で作り物を作れば赤()
    {
        string t = Case(RigA, "");
        Red(t, "var r = new Rig { };"); Green(t, "var r = new object { };"); Green(t, "");
        Green(Case(RigA, "", true), "var r = new Rig { };");
    }

    /// <summary>(d) 型を略した new() で作り物を作れば赤（Rig r = new();）。別の型を略して作るのは緑。</summary>
    [Fact]
    public void M9_型を略した作りで作り物を作れば赤()
    {
        string t = Case(RigA, "");
        Red(t, "Rig r = new();"); Green(t, "string r = new();"); Green(t, "");
    }

    /// <summary>(e) new A.Rig()（外側の名を付けた作り）でも赤。同じ名の別の型を自分で持つ B が new Rig() と書くのは緑。</summary>
    [Fact]
    public void M10_外側の名を付けた作りでも赤()
    {
        string t = Case(RigA, "");
        Red(t, "var r = new A.Rig();"); Green(t, "var r = new A.Other();");
        Green(Case(RigA, "        sealed class Rig { }\n"), "var r = new Rig();");
    }

    /// <summary>(f) 組（タプル）を返す助けの関数でも、B が呼べば赤。呼ばない・自分の札を持つ B は緑。</summary>
    [Fact]
    public void M11_組を返す助けの関数も追う()
    {
        string a = "    static (int, int) Help() { Instruments.Configure(d, null); return (1, 2); }\n";
        Red(Case(a, ""), "var (x, y) = Help();"); Green(Case(a, ""), ""); Green(Case(a, "", true), "var (x, y) = Help();");
    }

    /// <summary>(g) 複数行にわたる式の本体：途中の行が new Rig( のように別の宣言に見えても、途中の波かっこ（入れ子の式の本体）があっても、助けは Help のまま追う。呼ばない B は緑。</summary>
    [Fact]
    public void M12_複数行の式の本体の助けも追う()
    {
        string a = "    static void Help() =>\n        Wrap(\n            new Rig(),\n            () => { Touch(); },\n            () => Instruments.Configure(d, null));\n";
        Red(Case(a, ""), "Help();"); Green(Case(a, ""), ""); Green(Case(a, "", true), "Help();");
    }

    // (2404) c381sm (a)(b)(c)

    /// <summary>(a) A の静的でない助けを、A の値（new A().Help( ・A a の a.Help( ・var a = new A() の a.Help( ）で呼べば赤。別の型の値・自分の札を持つ B は緑。</summary>
    [Fact]
    public void M13_外側の静的でない助けを外側の値で呼べば赤()
    {
        string a = "    void Help() { Instruments.Configure(d, null); }\n";
        Red(Case(a, ""), "new A().Help();"); Red(Case(a, ""), "A x = new A(); x.Help();"); Red(Case(a, ""), "var x = new A(); x.Help();");
        Green(Case(a, ""), "new Other().Help();"); Green(Case(a, ""), "var x = new Other(); x.Help();"); Green(Case(a, ""), "");
        Green(Case(a, "", true), "new A().Help();");
    }

    /// <summary>(b) 偽の赤を緑に：別の型の new Other.Rig()・Other.Rig の呼びは緑（外側の名 A だけを前に付けてよい）。1 行で書いた内側の型の同名の関数は B の宣言の行でも赤にしない。局所関数の同じ名は M16 で緑にした。</summary>
    [Fact]
    public void M14_別の型の作りと1行の内側の型は赤にしない()
    {
        Green(Case(RigA, ""), "var r = new Other.Rig();"); Red(Case(RigA, ""), "var r = new X.A.Rig();");   // (2411) 名前空間つきの A.Rig は赤（M17）
        Red(Case(RigA, ""), "var r = new A.Rig();");
        string t = Case(HelpA, "        sealed class Inner { public void Help() { } }\n");
        Green(t, "new Inner().Help();"); Green(t, ""); Red(t, "Help();");
        // (2405) 局所関数は宣言に数えない（(2404) が足した 1 行は if (ok) Help(); のような普通の呼びまで宣言と読んで見のがしたので、合流が消した）＝普通の呼びは赤のまま
        Red(t, "if (ok) Help();"); Red(t, "foreach (var x in xs) Help();"); Red(t, "for (int i = 0; i < 3; i++) Help();");
        Assert.Equal(2, Scan(Case(HelpA, "").Replace("MARK", "if (ok) Help(); }\n        void U() { Help();")).Bad.Count);
    }

    /// <summary>(c) 自分の Rig を持つ B が new A.Rig() と書けば、それは A の作り物＝赤。自分の Rig を new Rig() で作るのは緑のまま。</summary>
    [Fact]
    public void M15_自分の作り物を持つ型の外側の名を付けた作りは赤()
    {
        string t = Case(RigA, "        sealed class Rig { }\n");
        Red(t, "var r = new A.Rig();"); Green(t, "var r = new Rig();"); Green(t, "var r = new Other.Rig();"); Green(t, "");
    }

    /// <summary>(2411) ① 局所関数：型の関数の中に 〈型の語 名( 引数 ) { か =>〉と宣言した名は、その波かっこの中の呼びだけ自分の物＝緑。波かっこの外の呼び・return Help(); ・var x = Help(); ・if (ok) Help(); などの普通の呼びは赤のまま。</summary>
    [Fact]
    public void M16_局所関数の宣言は囲む波かっこの中だけ自分の物()
    {
        string t = Case(HelpA, "");
        Green(t, "void Help() { } Help();"); Green(t, "int Help() => 1; var x = Help();"); Green(t, "Help(); void Help() { }");   // 局所関数は宣言の前から呼べる
        Green(t, "void Help() { if (ok) Help(); }");
        Red(t, "Help();"); Red(t, "return Help();"); Red(t, "var x = Help();"); Red(t, "if (ok) Help();"); Red(t, "foreach (var x in xs) Help();"); Red(t, "for (int i = 0; i < 3; i++) Help();");
        // 別の関数の局所関数は T の呼びを隠さない（T だけが赤・U は緑）
        Red(Case(HelpA, "        void U() { void Help() { } Help(); }\n"), "Help();");
        // 複数行：宣言の波かっこを閉じた後の同じ関数の呼びも自分の物＝緑
        Green(Case(HelpA, "        void U()\n        {\n            void Help()\n            {\n            }\n            Help();\n        }\n"), "");
        // 内側の波かっこの中で宣言した名は、その外の呼びに効かない（U の呼びが赤）
        var u = Scan(Case(HelpA, "        void U()\n        {\n            {\n                void Help() { }\n            }\n            Help();\n        }\n").Replace("MARK", ""));
        var one = Assert.Single(u.Bad); Assert.Equal("B", one.Type);
    }

    /// <summary>(2411) ② 名前空間つき：new X.A.Rig( ・X.A.H.Help( は外側の A の物＝赤。外側の名 A を含まない new Other.Rig( ・X.Other.Rig( ・Other.H.Help( は別の型＝緑。</summary>
    [Fact]
    public void M17_名前空間を付けた外側の名の作りと呼びは赤()
    {
        string t = Case(RigA, "");
        Red(t, "var r = new X.A.Rig();"); Red(t, "var r = new O.X.A.Rig();"); Red(t, "var r = new A.Rig();"); Red(t, "var r = new X.A.Rig { };");
        Green(t, "var r = new Other.Rig();"); Green(t, "var r = new X.Other.Rig();"); Green(t, "var r = new X.Other();"); Green(t, "");
        string h = Case("    static class H\n    {\n        public static void Help() { Instruments.Configure(d, null); }\n    }\n", "");
        Red(h, "X.A.H.Help();"); Red(h, "A.H.Help();"); Red(h, "H.Help();"); Green(h, "Other.H.Help();"); Green(h, "X.Other.H.Help();");
        string own = Case("    static class H\n    {\n        public static void Help() { Instruments.Configure(d, null); }\n    }\n", "        static class H { }\n");   // 自分の H を持つ B：名前空間つきの A.H だけ外側の物
        Red(own, "X.A.H.Help();"); Red(own, "A.H.Help();"); Green(own, "H.Help();");
        Green(Case(RigA, "        sealed class Rig { }\n"), "var r = new Rig();"); Red(Case(RigA, "        sealed class Rig { }\n"), "var r = new X.A.Rig();");
    }

    /// <summary>(2411) ③ Other.Rig r = new(); は別の型の略した作り＝緑（Rig の前に . が在る）。A.Rig r = new(); ・X.A.Rig r = new(); ・Rig r = new(); は赤。別の型の値の呼び（Other.Rig r = new Other.Rig(); r.Run();）も緑。</summary>
    [Fact]
    public void M18_別の型の略した作りと値の呼びは赤にしない()
    {
        string t = Case(RigA, "");
        Green(t, "Other.Rig r = new();"); Green(t, "X.Rig r = new();"); Green(t, "X.Other.Rig r = new();"); Green(t, "string r = new();"); Green(t, "");
        Red(t, "Rig r = new();"); Red(t, "A.Rig r = new();"); Red(t, "X.A.Rig r = new();");
        string v = Case("    sealed class Rig\n    {\n        public void Run() { Instruments.Configure(d, null); }\n    }\n", "");
        Green(v, "Other.Rig r = new Other.Rig(); r.Run();"); Green(v, "X.Other.Rig r = new X.Other.Rig(); r.Run();");
        Red(v, "Rig r = new Rig(); r.Run();"); Red(v, "A.Rig r = new A.Rig(); r.Run();"); Red(v, "var r = new A.Rig(); r.Run();");
        Red(v, "X.A.Rig r = new X.A.Rig(); r.Run();"); Red(v, "var r = new X.A.Rig(); r.Run();");   // (2415) 名前空間つきの作りの値の呼び
        // (2415) A 自身の値：名前空間つきの型と作り（X.A x = new X.A(); x.Help();）も赤・別の型の値は緑
        string a = "    void Help() { Instruments.Configure(d, null); }\n";
        Red(Case(a, ""), "X.A x = new X.A(); x.Help();"); Red(Case(a, ""), "var x = new X.A(); x.Help();"); Red(Case(a, ""), "new X.A().Help();");
        Green(Case(a, ""), "X.Other x = new X.Other(); x.Help();"); Green(Case(a, ""), "var x = new X.Other(); x.Help();");
    }

    /// <summary>(2423) 型の語の山かっこと丸かっこの対：同じ行の語の前で開いている山かっこを d0 と数え、語がそれを下回らず、語の中で開けた分を残さない（List&lt;(int,int)&gt; も Dictionary&lt;string, string&gt; の string&gt; も対が合う）。
    /// 丸かっこは語の中で合うこと。閉じが余ってよいのは山かっこの中（d0 &gt; 0）だけ（Dictionary&lt;(int a, int b), int&gt; の b)）。
    /// (2428) d0 は &amp; | = ; { } で 0 に戻す（when a &lt; b &amp;&amp; n&gt; Help() の n&gt; を型の語と読まない）。組の戻り値（(int, int) Help()）は局所関数の正規表現の型の語に組の形を持つ。</summary>
    internal static bool TypeWordPaired(string word, string before)
    {
        int d0 = 0; foreach (char ch in before) { if (ch == '<') d0++; else if (ch == '>') d0 = Math.Max(0, d0 - 1); else if ("&|=;{}".Contains(ch)) d0 = 0; }   // (2428) 型の引数の並びに出ない字の前の < は比較の演算子
        int d = d0; foreach (char ch in word) { if (ch == '<') d++; else if (ch == '>' && --d < 0) return false; }
        if (d > d0) return false;
        int pr = 0; foreach (char ch in word) { if (ch == '(') pr++; else if (ch == ')' && --pr < 0 && d0 == 0) return false; }
        return pr <= 0;
    }

    /// <summary>(2415) 局所関数の宣言と読まない語：when・and・or・is・in の後ろの 〈Help() =>〉は式の一部で宣言でない＝赤のまま（型の語に数えると、呼びを自分の物と読んで見のがす）。</summary>
    [Fact]
    public void M19_型の語でない語の後ろの式は局所関数の宣言と読まない()
    {
        string t = Case(HelpA, "");
        foreach (var w in new[] { "when", "and", "or", "is", "in" }) Red(t, "var q = k switch { 1 " + w + " Help() => 1, _ => 2 };");
        Green(t, "int Help() => 1; var q = k switch { 1 when Help() => 1, _ => 2 };");   // 本当に宣言してあれば緑
        // (2423) 型の語でない記号の後ろ：when n > Help() => ・when n> Help() => ・when n < Help() => は式の一部＝赤。型の語が記号を含む正しい宣言（山かっこの中の組・組の配列・名前空間つきの配列）は緑
        Red(t, "var q = k switch { 1 when n > Help() => 1, _ => 2 };"); Red(t, "var q = k switch { 1 when n> Help() => 1, _ => 2 };"); Red(t, "var q = k switch { 1 when n < Help() => 1, _ => 2 };");
        Red(t, "var q = k switch { 1 when n <> Help() => 1, _ => 2 };");   // 記号だけの語でも対は合う＝頭の縛り（字か下線）で外す
        Green(t, "System.Collections.Generic.List<(int, int)> Help() => new(); var q = Help();");
        Green(t, "List<(int,int)> Help() => new(); var q = Help();"); Green(t, "(int,int)[] Help() => new (int,int)[0]; var q = Help();");
        Green(t, "Discovery.Terms[] Help() => new Discovery.Terms[0]; var q = Help();"); Green(t, "Dictionary<string, string> Help() => new(); var q = Help();");
        Green(t, "List<int> Help() { return new(); } var q = Help();"); Green(t, "string? Help() => null; var q = Help();");
        // (2428) 組の戻り値の局所関数は宣言（緑）。比較の < が前にある 〈n> Help() =>〉は式の一部（赤）
        Green(t, "(int, int) Help() { return (1, 2); } var q = Help();"); Green(t, "(int,int) Help() => (1, 2); var q = Help();"); Green(t, "((int, int), int) Help() { return default; } var q = Help();");
        Red(t, "var q = k switch { 1 when a < b && n> Help() => 1, _ => 2 };"); Red(t, "var q = k switch { 1 when a < b || n> Help() => 1, _ => 2 };");
        Red(t, "var q = k switch { 1 when a <= n> Help() => 1, _ => 2 };"); Red(t, "if (a < b) { _ = k switch { 1 when n> Help() => 1, _ => 2 }; }");
    }
}
