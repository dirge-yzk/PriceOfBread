using System.Text.RegularExpressions;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2280) c354pm B85・B86 画面の公開の欄で、読み手が無い物（.axaml にも .cs にも読む行が無い。書く行・宣言・変更の通知・集まりの Clear/Add だけの物）を赤にする番人。
/// 走査の対象＝App/ViewModels の *.cs が宣言する公開の自動プロパティと [ObservableProperty] の欄。読み手の探し先＝App の全ての .cs と .axaml（試験は数えない）。
/// 読み手の無い物は <see cref="KnownDead"/> の許しの表に理由つきで置く（増えても減っても赤＝表が嘘にならない）。
/// 突然変異：M1＝ツールチップの欄を 1 本戻す（宣言と書く行だけ）→赤。M2＝判定の〈書く行は読まない〉の除外を外す→合成の試験が赤。</summary>
public class ScreenDeadFieldGuardTests
{
    /// <summary>許しの表（名→理由）。PowerShifts は指示が〈議会統制力の経路の行は残す〉で、王権の圧力の行の直しの対象。残りは別の線の持ち物（ProductionFlow・Law・War・Rows）で、この回の消す名簿の外。</summary>
    internal static readonly Dictionary<string, string> KnownDead = new()
    {
        ["PowerShifts"] = "議会統制力の経路の行（王権の圧力の行は本体の動きと同じ式へ直した・読み手は無い＝消すかは次の回の判断・〈AI の推奨・確認待ち〉）",
        ["BarWidth"] = "GameViewModel.Rows.cs の行の欄・この線の持ち物の外（消す名簿に無い）",
        ["PriceLabelFormat"] = "GameViewModel.ProductionFlow.cs・この線の持ち物の外",
        ["ProdLaborTable"] = "GameViewModel.Production.cs の労働の表・消す名簿に無い",
        ["RegimeRecords"] = "GameViewModel.Politics.cs の政体別実績の行・消す名簿に無い",
        ["StakeLawName"] = "GameViewModel.Law.cs・この線の持ち物の外",
        ["WarTabVisible"] = "GameViewModel.War.cs・この線の持ち物の外",
    };

    private static readonly Regex DeclProp = new(@"^\s*public\s+(?:static\s+)?[\w<>\[\]\?\.,\(\) ]+?\s+(\w+)\s*\{\s*get;", RegexOptions.Compiled);
    private static readonly Regex DeclObs = new(@"\[ObservableProperty\]\s*(?:\[[^\]]*\]\s*)*private\s+[\w<>\[\]\?\.,\(\) ]+?\s+_(\w+)\s*(?:=|;)", RegexOptions.Compiled);

    private static string Code(string path, string line)
    {
        if (path.EndsWith(".axaml", StringComparison.Ordinal)) return Regex.Replace(line, @"<!--.*?-->", "");
        int i = line.IndexOf("//", StringComparison.Ordinal);
        return i >= 0 ? line[..i] : line;
    }

    /// <summary>読む行が 0 の欄の名の一覧。<paramref name="files"/>＝道→本文（道の ViewModels を含む .cs が宣言の走査の対象・全ての .cs と .axaml が読み手の探し先）。</summary>
    internal static List<string> FindDead(IReadOnlyDictionary<string, string> files)
    {
        var decl = new Dictionary<string, HashSet<(string, int)>>();
        foreach (var (path, text) in files)
        {
            if (!path.EndsWith(".cs", StringComparison.Ordinal) || !path.Replace('\\', '/').Contains("/ViewModels/")) continue;
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string c = Code(path, lines[i]);
                var m = DeclProp.Match(c);
                string? name = m.Success ? m.Groups[1].Value : null;
                var o = DeclObs.Match(c);
                if (o.Success) name = char.ToUpperInvariant(o.Groups[1].Value[0]) + o.Groups[1].Value[1..];
                if (name is null) continue;
                if (!decl.TryGetValue(name, out var set)) decl[name] = set = [];
                set.Add((path, i + 1));
            }
        }
        var dead = new List<string>();
        foreach (var (name, locs) in decl)
        {
            string field = "_" + char.ToLowerInvariant(name[0]) + name[1..];
            var word = new Regex(@"(?<![\w])(?:" + Regex.Escape(name) + "|" + Regex.Escape(field) + @")(?![\w])");
            var write = new Regex(@"(?<![\w.])(?:this\.)?(?:" + Regex.Escape(name) + "|" + Regex.Escape(field) + @")\s*[+\-]?=(?![=>])");
            var notify = new Regex(@"OnPropertyChanged\(nameof\(" + Regex.Escape(name) + @"\)\)");
            var coll = new Regex(@"(?<![\w.])" + Regex.Escape(name) + @"\.(?:Clear|Add|AddRange|Insert|Remove)\(");
            var sync = new Regex(@"SyncRows\(" + Regex.Escape(name) + ",");
            bool read = false;
            foreach (var (path, text) in files)
            {
                if (!path.EndsWith(".cs", StringComparison.Ordinal) && !path.EndsWith(".axaml", StringComparison.Ordinal)) continue;
                var lines = text.Split('\n');
                for (int i = 0; i < lines.Length && !read; i++)
                {
                    if (locs.Contains((path, i + 1))) continue;
                    string c = Code(path, lines[i]);
                    c = notify.Replace(c, ""); c = coll.Replace(c, ""); c = sync.Replace(c, "SyncRows(");
                    c = write.Replace(c, "");
                    if (word.IsMatch(c)) read = true;
                }
                if (read) break;
            }
            if (!read) dead.Add(name);
        }
        dead.Sort(StringComparer.Ordinal);
        return dead;
    }

    private static Dictionary<string, string> AppFiles()
    {
        string dir = Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App");
        var d = new Dictionary<string, string>();
        foreach (var f in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories))
        {
            string rel = f.Replace('\\', '/');
            if (rel.Contains("/obj/") || rel.Contains("/bin/")) continue;
            if (rel.EndsWith(".cs") || rel.EndsWith(".axaml")) d[rel] = File.ReadAllText(f);
        }
        return d;
    }

    [Fact]
    public void 画面の公開の欄で読み手の無い物は許しの表のとおり()
    {
        var dead = FindDead(AppFiles());
        var extra = dead.Where(n => !KnownDead.ContainsKey(n)).ToList();
        var gone = KnownDead.Keys.Where(n => !dead.Contains(n)).ToList();
        Assert.True(extra.Count == 0, "読み手の無い欄が増えた（消すか読ませる）：" + string.Join("・", extra));
        Assert.True(gone.Count == 0, "許しの表の欄が読まれるか消えた（表から消す）：" + string.Join("・", gone));
    }

    [Fact]
    public void 判定は書くだけ_通知だけ_集まりの更新だけの欄を読み手無しと数え_読む行がある欄は数えない()
    {
        var files = new Dictionary<string, string>
        {
            ["App/ViewModels/A.cs"] = string.Join('\n',
                "public partial class A {",
                "    public string OnlyWritten { get; private set; } = \"\";",
                "    [ObservableProperty] private string _onlyTip = \"\";",
                "    public ObservableCollection<int> OnlyRows { get; } = new();",
                "    public string ReadInXaml { get; private set; } = \"\";",
                "    public string ReadInCs { get; private set; } = \"\";",
                "    void F() { OnlyWritten = \"x\"; OnlyTip = \"y\"; OnPropertyChanged(nameof(OnlyWritten)); OnlyRows.Clear(); SyncRows(OnlyRows, r, k); ReadInXaml = \"a\"; ReadInCs = \"b\"; }",
                "    int G() => ReadInCs.Length; // OnlyWritten は注にだけ出る",
                "}"),
            ["App/Views/P.axaml"] = "<TextBlock Text=\"{Binding ReadInXaml}\"/> <!-- OnlyTip -->",
        };
        Assert.Equal(new[] { "OnlyRows", "OnlyTip", "OnlyWritten" }, FindDead(files));
    }

    [Fact]
    public void 消した欄の名が_消した場所に戻っていない()
    {
        string[] gone = ["FactoryTip", "LegitTip", "BudgetTip", "CommandTip", "PcDeltaText", "PcDeltaTip", "PcDeltaBrush", "ArmyLoyaltyTip", "ArmyPowerTip", "ArmyIdealTip", "ShareTip", "LegitimacySplitText", "BudgetPowerText", "CommandPowerText"];
        var files = AppFiles();
        foreach (var (path, text) in files)
            foreach (var line in text.Split('\n'))
            {
                string c = Code(path, line);
                foreach (var n in gone) Assert.False(Regex.IsMatch(c, @"(?<![\w])_?" + char.ToLowerInvariant(n[0]) + n[1..] + @"(?![\w])|(?<![\w])" + n + @"(?![\w])"), $"{path} に消した欄 {n}");
            }
    }
}
