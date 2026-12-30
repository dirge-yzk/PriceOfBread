using System.Text.RegularExpressions;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(927) c81sm Instruments.On の二重読みの走査の番人。事前登録 measurements/m927_20261107_prereg_sm.txt [3]・表 measurements/m913_20261107/on_double_read_table.txt の型。
/// 計器の門 <c>Instruments.On</c> を 1 つの関数の中で 2 回以上読むと、確保と使用が別の読みになり得る（並列の試験で On が途中で変わると NRE か計器の値のずれ・(913)(921) の型）。
/// SimCore の各ファイルを字句で走査し（コメント・文字列を飛ばし、型の直下の丸括弧を持つ波括弧を関数と見なす）、関数ごとの <c>Instruments.On</c> の読みの数を数える。
/// 今の木で 2 回以上読む関数を下の表に名乗る（ファイル::関数名#同名の何番目か＝読みの数）。表に無い関数が 2 回以上読む・表と読みの数が違う（増えても減っても）＝赤。減らしたら同じ変更で表を下げ、2 回未満になった関数の行は消す（下げ忘れると、後で同じだけ増えても鳴らない）。
/// 限界（自己申告）：式本体のメンバー（=>）と局所関数・ラムダは外側の関数に数える。字句の走査であって構文木ではない。読みの 1 本が確保に使われるかは見ない（件数だけ）。ヘッダの中の文字列の // も剥ぐ（コメントを剥ぐ正規表現は文字列を区別しない＝関数の名が隣の括弧から取られうる）。</summary>
public class OnDoubleReadScanTests
{
    const char BS = (char)92, NL = (char)10, NUL = (char)0;

    // 今の木（11c35e54）で Instruments.On を 2 回以上読む関数。直した関数はここから消す。
    static readonly Dictionary<string, int> Allowed = new()
    {
        ["BilateralMarket.cs::StepBilateral#0"] = 9,   // 線 fx/merchset：商人の新しい荷の代金の受け口 1（MbillCargo・8→9）
        ["CapitalMarket.cs::StepCore#0"] = 9,   // 国内の資本の逃避の仕組みを消した：11→9（不信と請求の受け口 2 つ）。(1472) c159fin：invfin_s の受け口（Step の末）。(1575) Step を StepCore に分けた＝名だけ移す（読みの数は同じ）
        ["Credit.cs::Step#0"] = 2,   // (1472) c159fin：invfin_s の受け口 2（貸しの段の後・利息）＋既にある CreditCap の 1
        ["Diplomacy.cs::ResolvePeace#0"] = 5,
        ["EconomyStep.cs::Run#0"] = 10,   // (1472) c159fin：invfinr_s の予算の受け口 1・(2254) pebudget_s の PeClose の受け口 1（(2260) 当て直し 10→11）・線 fx/merchset：月の頭の受け口 1（MbillHead・11→12）・民間の建設の望みの線で計器の口 3 つを 1 つの門へまとめた：12→10
        ["Fiscal.cs::Step#0"] = 3,   // (2277) 年金の給付の環（兵士への年金の計器）を消した＝月初の給付へ移った：4→3
        ["Fiscal.cs::Borrow#0"] = 2,
        ["Government.cs::Step#0"] = 5,
        ["Government.cs::CountOpenFronts#0"] = 3,
        ["Government.cs::MandateGate#0"] = 5,
        ["Government.cs::Move#0"] = 7,
        ["Government.cs::StepLevel#0"] = 5,
        ["InternationalMarket.cs::PaySales#0"] = 4,
        ["Model.cs::Take#0"] = 2,
        ["Model.cs::Blend#0"] = 2,
        ["MultiNationSim.cs::StepDiscoveries#0"] = 4,
        ["MultiNationSim.cs::StepPorts#0"] = 3,
        ["Politics.cs::Transition#0"] = 7,
        ["SelfPlay.cs::GateAllLawTargets#0"] = 2,
        ["SelfPlay.cs::TryBuildFacility#0"] = 8,
        ["SelfPlay.cs::Apply#0"] = 7,
        ["SelfPlay.cs::Run#0"] = 4,
        ["Simulation.cs::QuarterStart#0"] = 3,
        ["Simulation.cs::MonthSettle#0"] = 12,   // (2413) 枝 fx/taxrep3：請求の和を純関数 Fiscal.MonthClaims へ括り出し、計器の写しを月初の 1 行（ClaimsMonth）にまとめた：15→12（AddStateClaim の 2 は 0＝行を消した）
        ["Simulation.cs::DemographicStep#0"] = 5,
        ["Territory.cs::TransferRegion#0"] = 4,   // (1706) 返りの型を double にして走査が関数名を読めた。(1973) 計器の呼び ClsXfer の On の読みを ClsXferIfOn（計器の中）へ移して 5→4
        ["World.cs::TriggerEpidemic#0"] = 3,
        ["World.cs::UpdatePriceLevel#0"] = 2,
    };

    static bool W(char c) => char.IsLetterOrDigit(c) || c == '_';

    static string StripComments(string h) => Regex.Replace(h, @"//[^\n]*|/\*.*?\*/", " ", RegexOptions.Singleline);

    internal static List<(string Name, int Reads)> Scan(string src)
    {
        var res = new List<(string, int)>();
        var stack = new List<(char Kind, string Name, int[] Count)>();
        int hdr = 0, i = 0, n = src.Length;
        while (i < n)
        {
            char ch = src[i], nx = i + 1 < n ? src[i + 1] : NUL;
            if (ch == '/' && nx == '/') { int j = src.IndexOf(NL, i); i = j < 0 ? n : j; continue; }
            if (ch == '/' && nx == '*') { int j = src.IndexOf("*/", i + 2, StringComparison.Ordinal); i = j < 0 ? n : j + 2; continue; }
            if (ch == '"' || ((ch == '$' || ch == '@') && (nx == '"' || ((nx == '$' || nx == '@') && i + 2 < n && src[i + 2] == '"'))))
            {
                int k = i; bool verbatim = false;
                while (src[k] == '$' || src[k] == '@') { if (src[k] == '@') verbatim = true; k++; }
                k++;
                while (k < n)
                {
                    if (verbatim) { if (src[k] == '"') { if (k + 1 < n && src[k + 1] == '"') { k += 2; continue; } break; } }
                    else { if (src[k] == BS) { k += 2; continue; } if (src[k] == '"') break; }
                    k++;
                }
                i = k + 1; continue;
            }
            if (ch == (char)39)
            {
                int k = i + 1;
                while (k < n && src[k] != (char)39) { if (src[k] == BS) k++; k++; }
                i = k + 1; continue;
            }
            if (string.CompareOrdinal(src, i, "Instruments.On", 0, 14) == 0 && !(i + 14 < n && W(src[i + 14])) && !(i > 0 && (W(src[i - 1]) || src[i - 1] == '.')))
            {
                for (int s = stack.Count - 1; s >= 0; s--) if (stack[s].Kind == 'm') { stack[s].Count[0]++; break; }
                i += 14; continue;
            }
            if (ch == '{')
            {
                string h = StripComments(src[hdr..i]);   // 鍵の名は、コメントを剥いだ頭から取る（コメントの中の括弧や class の語を名にしない）
                if (Regex.IsMatch(h, "(?<![A-Za-z0-9_])(class|struct|namespace|record|enum|interface)(?![A-Za-z0-9_])")) stack.Add(('t', "", new int[1]));
                else if (stack.Count > 0 && stack[^1].Kind == 't' && h.Contains('('))
                {
                    var m = Regex.Match(h, @"([\p{L}\p{N}_]+)\s*(?:<[^>]*>)?\s*[(]");
                    stack.Add(('m', m.Success ? m.Groups[1].Value : "?", new int[1]));
                }
                else stack.Add(('o', "", new int[1]));
                hdr = i + 1;
            }
            else if (ch == '}')
            {
                if (stack.Count > 0) { var e = stack[^1]; stack.RemoveAt(stack.Count - 1); if (e.Kind == 'm') res.Add((e.Name, e.Count[0])); }
                hdr = i + 1;
            }
            else if (ch == ';') hdr = i + 1;
            i++;
        }
        return res;
    }

    static Dictionary<string, int> Current()
    {
        var found = new Dictionary<string, int>();
        string dir = Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        foreach (var f in InstrumentsPlacementTests.TopAndInstruments(dir).OrderBy(x => x, StringComparer.Ordinal))
        {
            var seen = new Dictionary<string, int>();
            foreach (var (name, reads) in Scan(File.ReadAllText(f)))
            {
                seen.TryGetValue(name, out int k); seen[name] = k + 1;
                if (reads >= 2) found[$"{Path.GetFileName(f)}::{name}#{k}"] = reads;
            }
        }
        return found;
    }

    [Fact]
    public void InstrumentsOnを2回以上読む関数は表の物だけで_読みは増えない()
    {
        var bad = Mismatch(Current(), Allowed);
        Assert.True(bad.Count == 0, string.Join(NL.ToString(), bad));
    }

    /// <summary>表の検査の本体（下の対照も同じ入口を呼ぶ）。表と違う行を返す（空なら緑）。</summary>
    static List<string> Mismatch(Dictionary<string, int> cur, Dictionary<string, int> allowed)
    {
        var bad = new List<string>();
        foreach (var (k, v) in cur)
            if (!allowed.TryGetValue(k, out int a)) bad.Add($"新しい二重読み {k} 読み{v}");
            else if (v > a) bad.Add($"読みが増えた {k} {a}→{v}");
            else if (v < a) bad.Add($"読みが減った {k} {a}→{v}＝表を下げる");
        foreach (var (k, a) in allowed)
            if (!cur.ContainsKey(k)) bad.Add($"もう二重読みでない {k}（表 {a}）＝表から消す");
        return bad;
    }

    /// <summary>対照：今の実数より 1 大きい表・余分な行のある表・1 小さい表・行の欠けた表は、どれもその 1 行だけが赤。突然変異「Mismatch の v &lt; a の枝か、表の側の走査を消す」で赤。</summary>
    [Fact]
    public void 二重読みの表は実数と違えばどちらの向きでも赤になる()
    {
        var cur = Current();
        Assert.True(cur.Count > 0, "走査が空");
        Assert.Empty(Mismatch(cur, new(cur)));
        string k = cur.Keys.OrderBy(x => x, StringComparer.Ordinal).First();
        Assert.StartsWith("読みが減った", Assert.Single(Mismatch(cur, new(cur) { [k] = cur[k] + 1 })));
        Assert.StartsWith("読みが増えた", Assert.Single(Mismatch(cur, new(cur) { [k] = cur[k] - 1 })));
        Assert.StartsWith("もう二重読みでない", Assert.Single(Mismatch(cur, new(cur) { ["無い.cs::F#0"] = 2 })));
        var lacking = new Dictionary<string, int>(cur); lacking.Remove(k);
        Assert.StartsWith("新しい二重読み", Assert.Single(Mismatch(cur, lacking)));
    }

    [Fact]
    public void 走査は字句を正しく飛ばし関数ごとに数える()
    {
        string src = string.Join(NL.ToString(),
            "class A {",
            " void F() { var a = Instruments.On; // Instruments.On",
            " var s = \"Instruments.On\"; if (Instruments.On) { } }",
            " void G() { var b = Instruments.On; }",
            " bool H => Instruments.On;",
            "}");
        var r = Scan(src);
        Assert.Equal(new[] { ("F", 2), ("G", 1) }, r.ToArray());
    }

    [Fact]
    public void ヘッダのコメントの_class_の語と括弧は関数の名と種類に影響しない()
    {
        // コメントを剥がないと、// の class が型の頭と読まれて F が関数に数えられない
        string src = string.Join(NL.ToString(),
            "class A {",
            " // class helper ( x )",
            " void F(int a /* ( */) { var a = Instruments.On; var b = Instruments.On; }",
            "}");
        var r = Scan(src);
        Assert.Equal(new[] { ("F", 2) }, r.ToArray());
    }
}
