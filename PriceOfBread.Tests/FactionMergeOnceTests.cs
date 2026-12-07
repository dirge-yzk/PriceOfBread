using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1704) c208mr 大衆運動の合流は、関係が続く間は年表に 1 行だけ書く（旗 <see cref="Coefficients.FactionMergeOnce"/>・tp15-N2）。
/// 盤面は試験の中で置く（仏 1789 を 8 か月進めた世界の POP を書き換える：全ての POP が自由主義・闘争度 0.5・意識 0・不満度 0、合流の距離の内の 2 州だけ大衆の不満度を置く）。
/// 期待値は試験が盤面から自分で数える（年表の文の〈に合流した〉を数える・結束の足しは g＝成長率×0.5 から手で足す）。旗 0 の対照（旧の規則＝毎四半期 1 行）を各試験の中に持つ。
/// 事前登録 measurements/m1704_20261208_prereg_mr.txt の [4]・突然変異の表は同じ所。</summary>
[Collection("Instruments")]
public class FactionMergeOnceTests
{
    private const int Lib = (int)Ideology.Liberalism;
    private const int Trad = (int)Ideology.Traditionalism;

    /// <summary>flag が null なら旗は既定のまま、値があればその値に置く（旗 0 の対照）。</summary>
    private static World Board(double? flag)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(8);
        var w = sim.World; var c = w.Coef;
        if (flag is { } f) c.FactionMergeOnce = f;
        c.ConsciousnessSpeed = 0;
        Assert.True(w.ParliamentEnabled, "前提：Factions.Step が走る世界");
        Assert.True(c.FactionMergeRangeKm > 0, "前提：合流が休眠していない");
        w.Suffrage = Suffrage.None;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                p.Militancy = 0.5; p.Consciousness = 0; p.Literacy = 0.9; p.Satisfaction = 0.5; p.LivingRef = 0.5; p.CoreEthnicShare = new Share(1);
                Array.Clear(p.IdeologyShares); p.IdeologyShares[Lib] = 1.0;
            }
        w.Factions.Clear(); w.PendingLog.Clear();
        return w;
    }

    private static List<Pop> Mass(Region r) => r.Pops.Where(p => p.Size > 1e-9 && !p.Closed && PolicyPreferences.BlocOf(p) == 2).ToList();

    private static double RegionPop(Region r) { double s = 0; foreach (var p in r.Pops) s += p.Size; return s; }

    private static bool HasCoord(Region r) { var x = Climate.CityCoord(r.Name); return !(x.Lat == 0 && x.Lon == 0); }

    private static double Km(Region a, Region b)
    {
        var x = Climate.CityCoord(a.Name); var y = Climate.CityCoord(b.Name);
        return Geo.DistanceKm(x.Lat, x.Lon, y.Lat, y.Lon);
    }

    /// <summary>州 r の大衆の組の参加の頭数を s に置く（D＝0.8×落差）。s＝0 なら不満度 0＝組は見えない。</summary>
    private static void SetCell(Region r, double s)
    {
        var ps = Mass(r);
        double n = ps.Sum(p => p.Size);
        double drop = s / (0.8 * n);
        Assert.InRange(drop, 0.0, 1.25);
        foreach (var p in ps) p.LivingRef = p.Satisfaction + drop;
    }

    /// <summary>大衆の頭数が最大の州 a と、その次に大きく a から 0.9×合流の距離の内にある州 b。</summary>
    private static (Region A, Region B, double Km) Pair(World w)
    {
        double range = w.Coef.FactionMergeRangeKm;
        var ordered = w.Regions.Where(HasCoord).OrderByDescending(r => Mass(r).Sum(p => p.Size)).ThenBy(r => r.Id).ToList();
        var a = ordered[0];
        foreach (var b in ordered.Skip(1))
        {
            double km = Km(a, b);
            if (km > 1.0 && km <= 0.9 * range) return (a, b, km);
        }
        Assert.Fail("前提：合流の距離の内に 2 州が無い");
        throw new InvalidOperationException();
    }

    /// <summary>a の組が b の組より大きい（a＝0.03×a の人口・b＝0.02×b の人口）。</summary>
    private static (double Sa, double Sb) Cells(Region a, Region b)
    {
        double sa = 0.03 * RegionPop(a), sb = 0.02 * RegionPop(b);
        Assert.True(sa > 1.2 * sb, "前提：a の組が b の組より大きい");
        SetCell(a, sa); SetCell(b, sb);
        return (sa, sb);
    }

    private static FactionState? Find(World w, Region r) => w.Factions.FirstOrDefault(f => ReferenceEquals(f.Region, r) && f.Bloc == 2 && f.Ideo == Lib);

    private static int MergeLines(World w) => w.PendingLog.Count(l => l.Contains("に合流した"));

    private static int MergeLines(World w, FactionState small, FactionState big)
        => w.PendingLog.Count(l => l.Contains($"{Factions.DisplayName(small)}が{Factions.DisplayName(big)}に合流した"));

    [Fact]
    public void T1_同じ組の合流は関係が続く間に年表へ1行だけ_旗0は毎四半期()
    {
        foreach (double? flag in new double?[] { null, 0.0 })
        {
            var w = Board(flag);
            var (a, b, _) = Pair(w);
            Cells(a, b);
            for (int k = 0; k < 6; k++) Factions.Step(w, w.Coef);
            var fa = Find(w, a); var fb = Find(w, b);
            Assert.NotNull(fa); Assert.NotNull(fb);
            Assert.Equal(0.0, fb!.Cohesion);   // b は毎四半期吸われている（両方の旗）
            Assert.Equal(MergeLines(w), MergeLines(w, fb, fa!));   // 合流の行は b→a だけ
            Assert.Equal(flag is null ? 1 : 6, MergeLines(w));
        }
    }

    [Fact]
    public void T2_足しは小さい側がその四半期に育った分かけるgainで_小さい側は毎四半期0()
    {
        foreach (double? flag in new double?[] { null, 0.0 })
        {
            var w = Board(flag); var c = w.Coef;
            var (a, b, _) = Pair(w);
            Cells(a, b);
            Factions.Step(w, c);
            var fa = Find(w, a)!; var fb = Find(w, b)!;
            double g = c.FactionCohesionGrowth * (0.5 + 0.0);   // 意識 0
            double gain = c.FactionMergeCohesionGain.Value;
            for (int k = 0; k < 3; k++)
            {
                double before = fa.Cohesion;
                Factions.Step(w, c);
                Assert.Same(fa, Find(w, a)); Assert.Same(fb, Find(w, b));
                double grown = before + g * (1.0 - before);
                Assert.True(grown + gain * g < 1.0, "前提：1 の上限に当たらない");
                double add = fa.Cohesion - grown;
                Assert.InRange(add, gain * g - 1e-12, gain * g + 1e-12);   // 移したのは b がこの四半期に育った g の gain 倍だけ（湧かない）
                Assert.Equal(0.0, fb.Cohesion);
            }
        }
    }

    [Fact]
    public void T3_距離の外_思想が違う_組が違う運動は合流しない()
    {
        foreach (var kind in new[] { "対照", "思想", "組", "距離" })
        {
            var w = Board(null);
            var (a, b, km) = Pair(w);
            if (kind == "距離") w.Coef.FactionMergeRangeKm = 0.5 * km;
            var big = new FactionState { Region = a, Bloc = 2, Ideo = Lib, Size = 1000, FightHeads = 1000, AvgMilitancy = 0.5, Cohesion = 0.6 };
            var small = new FactionState { Region = b, Bloc = kind == "組" ? 1 : 2, Ideo = kind == "思想" ? Trad : Lib, Size = 10, FightHeads = 10, AvgMilitancy = 0.5, Cohesion = 0.5 };
            w.Factions.Add(big); w.Factions.Add(small);
            Factions.Step(w, w.Coef);
            if (kind == "対照")
            {
                Assert.Equal(1, MergeLines(w, small, big));
                Assert.Equal(0.0, small.Cohesion);
            }
            else
            {
                Assert.Equal(0, MergeLines(w));
                Assert.True(small.Cohesion > 0, $"{kind}：吸われた");
            }
        }
    }

    [Fact]
    public void T4_小さい側が消えてまた現れると1行だけ増える()
    {
        foreach (double? flag in new double?[] { null, 0.0 })
        {
            var w = Board(flag);
            var (a, b, _) = Pair(w);
            var (_, sb) = Cells(a, b);
            for (int k = 0; k < 3; k++) Factions.Step(w, w.Coef);
            var fb = Find(w, b);
            Assert.NotNull(fb);
            SetCell(b, 0.0);
            Factions.Step(w, w.Coef);
            Assert.Null(Find(w, b));   // 見えず結束 0 のまま忘れられた（関係が切れた）
            SetCell(b, sb);
            Factions.Step(w, w.Coef);
            var fb2 = Find(w, b);
            Assert.NotNull(fb2);
            Assert.NotSame(fb, fb2);
            Assert.Equal(0.0, fb2!.Cohesion);
            Assert.Equal(MergeLines(w), MergeLines(w, fb2, Find(w, a)!));   // 合流の行は b→a だけ（作り直された b は旧の b と同じ名）
            Assert.Equal(flag is null ? 2 : 4, MergeLines(w));
        }
    }

    [Fact]
    public void T5_大きさの順が入れ替わると逆向きの1行が増える()
    {
        foreach (double? flag in new double?[] { null, 0.0 })
        {
            var w = Board(flag);
            var (a, b, _) = Pair(w);
            Cells(a, b);
            for (int k = 0; k < 2; k++) Factions.Step(w, w.Coef);
            var fa = Find(w, a)!; var fb = Find(w, b)!;
            double popA = RegionPop(a);
            SetCell(a, 0.012 * popA); SetCell(b, 0.024 * popA);   // b の組が a の 2 倍（どちらも州の人口の 1% 以上）
            for (int k = 0; k < 2; k++) Factions.Step(w, w.Coef);
            Assert.Same(fa, Find(w, a)); Assert.Same(fb, Find(w, b));
            Assert.Equal(0.0, fa.Cohesion);
            Assert.True(fb.Cohesion > 0);
            Assert.Equal(flag is null ? 1 : 2, MergeLines(w, fa, fb));   // a→b（入れ替わった関係）
            Assert.Equal(flag is null ? 2 : 4, MergeLines(w));
        }
    }

    [Fact]
    public void T6_計器は旧の規則の行と新しい規則の行と書いた行を数える()
    {
        foreach (double? flag in new double?[] { null, 0.0 })
        {
            var w = Board(flag);
            var (a, b, _) = Pair(w);
            Cells(a, b);
            Factions.Step(w, w.Coef);
            var z1 = new HashSet<FactionState>();
            var m1 = Instruments.Facfloor2MergeCount(w, null, z1);
            Assert.Equal((1, 1, 1), m1);
            Assert.Same(Find(w, b), z1.Single());
            w.PendingLog.Clear();   // 日の末に流される（計器はその四半期の行だけを読む）
            Factions.Step(w, w.Coef);
            var z2 = new HashSet<FactionState>();
            var m2 = Instruments.Facfloor2MergeCount(w, z1, z2);
            Assert.Equal((1, 0, flag is null ? 0 : 1), m2);
        }
    }

    /// <summary>T7（腕の前の反証役の低④）：合流済みの印は〈結束が浮動小数でちょうど 0〉に背負わせている。
    /// 結束を書く所は Factions.cs の 4 か所（育ち・減衰の掛け算〔0.05 未満で消える＝0 ちょうどにならない〕・大きい側の足し・小さい側の 0）と Politics.cs の 1 か所（蜂起の使い切りの 0）だけ。
    /// 書き手が増えたら（蜂起の余り・結束の床など）年表の判定の前提を読み直す合図＝この番人が赤になる。</summary>
    [Fact]
    public void T7_結束を書く所は育ちと減衰と合流と蜂起の使い切りの5か所だけ()
    {
        string dir = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        char sep = System.IO.Path.DirectorySeparatorChar;
        var writers = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int files = 0;
        foreach (var p in System.IO.Directory.EnumerateFiles(dir, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (p.Contains($"{sep}obj{sep}") || p.Contains($"{sep}bin{sep}")) continue;
            files++;
            string src = GoodIdGuardTests.StripCode(System.IO.File.ReadAllText(p));
            int k = System.Text.RegularExpressions.Regex.Matches(src, @"\.Cohesion\s*(?:[+\-*/]?=)(?!=)|[{,]\s*Cohesion\s*=(?!=)").Count;
            if (k > 0) writers[System.IO.Path.GetFileName(p)] = k;
        }
        Assert.True(files >= 100, $"走査したファイル {files}");   // 対照：SimCore を読めている
        Assert.Equal("Factions.cs:4 Politics.cs:1", string.Join(" ", writers.Select(kv => $"{kv.Key}:{kv.Value}")));
    }
}
