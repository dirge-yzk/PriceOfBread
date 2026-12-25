using PriceOfBread.App;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>国を選ぶ画面の 3 つの表の保存（★(1941)）の機構の番人。保存先は一時のフォルダ（作者の機械の SaveDir を読み書きしない）。
/// 期待値は保存の道を通さずに作る（組む側が返した表そのもの・別に書いたファイル）＝同語反復にしない。</summary>
public class NationBriefCacheTests
{
    private static readonly Coefficients Coef = new();
    private static NationConfig[] All => WorldData.Nations();
    private static readonly Action<string> NoLog = _ => { };

    private static (Dictionary<string, string> R, Dictionary<string, double> S, Dictionary<string, double> K) Fake(int skip = 0)
    {
        var r = new Dictionary<string, string>(); var s = new Dictionary<string, double>(); var k = new Dictionary<string, double>();
        int i = 0;
        foreach (var n in All.Skip(skip).Reverse())   // 逆順で入れる＝保存は名の序数の並びで書く
        {
            r[n.Name] = i % 2 == 0 ? "列強" : "弱小";
            s[n.Name] = Math.PI * (i + 1) / 7.0 + double.Epsilon;
            k[n.Name] = i == 3 ? -0.0 : 1.0 / (i + 3);
            i++;
        }
        return (r, s, k);
    }

    private static string Tmp() { string d = Path.Combine(Path.GetTempPath(), "pob_brief_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

    private static void SameBits((Dictionary<string, string> Ranks, Dictionary<string, double> Scores, Dictionary<string, double> Soldiers) a,
        (Dictionary<string, string> Ranks, Dictionary<string, double> Scores, Dictionary<string, double> Soldiers) b)
    {
        Assert.Equal(a.Ranks.Keys.OrderBy(x => x, StringComparer.Ordinal), b.Ranks.Keys.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(a.Scores.Count, b.Scores.Count); Assert.Equal(a.Soldiers.Count, b.Soldiers.Count);
        foreach (var n in a.Ranks.Keys)
        {
            Assert.Equal(a.Ranks[n], b.Ranks[n]);
            Assert.Equal(BitConverter.DoubleToInt64Bits(a.Scores[n]), BitConverter.DoubleToInt64Bits(b.Scores[n]));
            Assert.Equal(BitConverter.DoubleToInt64Bits(a.Soldiers[n]), BitConverter.DoubleToInt64Bits(b.Soldiers[n]));
        }
    }

    private static string BriefFile(string dir) => Path.Combine(dir, SimFactory.BriefCacheFileName(SimFactory.SimCoreMvid(), Coef.StartWarmupQuarters));

    /// <summary>T1 往復：生で求めた Opening の 3 つの表と、書いて読んだ 3 つの表が、小数のビットまで一致する。</summary>
    [Fact]
    public void 往復_生のOpeningと保存して読んだ表がビットまで一致()
    {
        string dir = Tmp();
        try
        {
            var raw = NationBrief.Opening(All, Coef);
            SimFactory.OpeningBrief(dir, All, Coef, () => raw, NoLog, allowed: true);
            Assert.True(File.Exists(BriefFile(dir)));
            var read = SimFactory.OpeningBrief(dir, All, Coef, () => throw new InvalidOperationException("組んだ"), NoLog, allowed: true);
            Assert.Equal(All.Length, read.Ranks.Count);
            SameBits(raw, read);
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>T2 当たり：ファイルがある時は組む関数が呼ばれない。名替えが無い（一時の名のまま）なら当たらず赤。</summary>
    [Fact]
    public void 当たり_ファイルがあれば組む関数を呼ばない()
    {
        string dir = Tmp();
        try
        {
            var fake = Fake(); int built = 0; var logs = new List<string>();
            SimFactory.OpeningBrief(dir, All, Coef, () => { built++; return fake; }, logs.Add, allowed: true);
            Assert.Equal(1, built);
            Assert.False(File.Exists(BriefFile(dir) + ".tmp"));
            var hit = SimFactory.OpeningBrief(dir, All, Coef, () => { built++; return Fake(1); }, logs.Add, allowed: true);
            Assert.Equal(1, built);
            SameBits(fake, hit);
            Assert.Contains(logs, l => l.Contains("から読み込み"));
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>T3 壊れたファイル・印の違い・短いファイル・国の数の違い・終わりの余り：落ちずに組み直して書き直す（次は当たる）。</summary>
    [Theory]
    [InlineData("garbage")]
    [InlineData("magic")]
    [InlineData("short")]
    [InlineData("count")]
    [InlineData("trailing")]
    public void 壊れた保存は落ちずに組み直して書き直す(string kind)
    {
        string dir = Tmp();
        try
        {
            string path = BriefFile(dir);
            SimFactory.OpeningBrief(dir, All, Coef, () => Fake(), NoLog, allowed: true);
            byte[] good = File.ReadAllBytes(path);
            switch (kind)
            {
                case "garbage": File.WriteAllBytes(path, new byte[] { 1, 2, 3, 4, 5 }); break;
                case "short": File.WriteAllBytes(path, good[..(good.Length / 2)]); break;
                case "trailing": File.WriteAllBytes(path, good.Concat(new byte[] { 7 }).ToArray()); break;
                case "magic":
                    {
                        var b = good.ToArray(); b[1] ^= 0x20;   // 長さの 1 バイトの次＝印の 1 文字目
                        File.WriteAllBytes(path, b); break;
                    }
                case "count": File.Delete(path); SimFactory.OpeningBrief(dir, All, Coef, () => Fake(1), NoLog, allowed: true); break;
            }
            int built = 0; var fresh = Fake();
            var got = SimFactory.OpeningBrief(dir, All, Coef, () => { built++; return fresh; }, NoLog, allowed: true);
            Assert.Equal(1, built);
            SameBits(fresh, got);
            var again = SimFactory.OpeningBrief(dir, All, Coef, () => throw new InvalidOperationException("書き直されていない"), NoLog, allowed: true);
            SameBits(fresh, again);
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>T4 印の分離：遊ぶ世界の印の読み手に選ぶ画面のファイルを渡すと外れ、逆も外れる。</summary>
    [Fact]
    public void 印の分離_互いのファイルは読まない()
    {
        string dir = Tmp();
        try
        {
            string path = BriefFile(dir);
            SimFactory.OpeningBrief(dir, All, Coef, () => Fake(), NoLog, allowed: true);
            int viaWorld = SimFactory.LoadOrBuild(path, "POBWARM2", true, () => -1, _ => 7, (_, _) => { }, NoLog, "世界");
            Assert.Equal(-1, viaWorld);   // 選ぶ画面のファイルを世界の読み手が読んでも読みが呼ばれず、組む側へ倒れた
            // 逆：世界の印で書いたファイルを選ぶ画面の読み手へ
            File.Delete(path);
            SimFactory.LoadOrBuild(path, "POBWARM2", true, () => 0, _ => 0, (fs, _) => fs.WriteByte(1), NoLog, "世界");
            int built = 0;
            SimFactory.OpeningBrief(dir, All, Coef, () => { built++; return Fake(); }, NoLog, allowed: true);
            Assert.Equal(1, built);
            Assert.NotEqual("POBWARM2", SimFactory.BriefMagic);
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>T5 読まず書かない：POB_COEF が空白でない・POB_AGE_BANDS が空でも 11 でもない時。</summary>
    [Theory]
    [InlineData(null, null, true)]
    [InlineData("", "", true)]
    [InlineData("  ", "11", true)]
    [InlineData("A=1", null, false)]
    [InlineData(null, "8", false)]
    [InlineData(null, "x", false)]
    [InlineData("A=1", "8", false)]
    public void 係数と年齢の層の書き換えがあれば許さない(string? coef, string? bands, bool expected)
        => Assert.Equal(expected, SimFactory.CacheAllowed(coef, bands));

    [Fact]
    public void 許さない時は読まず書かない()
    {
        string dir = Tmp();
        try
        {
            string path = BriefFile(dir);
            SimFactory.OpeningBrief(dir, All, Coef, () => Fake(), NoLog, allowed: true);
            byte[] before = File.ReadAllBytes(path);
            var fresh = Fake(2);
            var got = SimFactory.OpeningBrief(dir, All, Coef, () => fresh, NoLog, allowed: false);   // 読まない
            SameBits(fresh, got);
            Assert.Equal(before, File.ReadAllBytes(path));                                            // 書かない
            File.Delete(path);
            SimFactory.OpeningBrief(dir, All, Coef, () => fresh, NoLog, allowed: false);
            Assert.False(File.Exists(path));
            Assert.Empty(Directory.GetFiles(dir));
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>T6 名：国の番号 −1 の名が、0〜6 の名（観戦・種つきを含む）と重ならない。</summary>
    [Fact]
    public void 名は遊ぶ世界の名と重ならない()
    {
        string brief = SimFactory.BriefCacheFileName("abc", 20);
        Assert.Equal("warm_abc_-1_20.pob", brief);
        for (int i = 0; i <= 6; i++)
        {
            Assert.NotEqual(brief, SimFactory.WarmCacheFileName("abc", i, 20, false));
            Assert.NotEqual(brief, SimFactory.WarmCacheFileName("abc", i, 20, true));
            Assert.NotEqual(brief, SimFactory.WarmCacheFileName("abc", i, 20, false, 7UL));
        }
    }

    /// <summary>助走の写しを書き終えたら、違う版の warm_*.pob だけを消す。今の版の別の国・セーブ・ほかのファイルは残る。読めた時（書かない時）は消さない。</summary>
    [Fact]
    public void 書き終えた後に古い版の写しだけ消える()
    {
        string dir = Tmp();
        try
        {
            string At(string n) => Path.Combine(dir, n);
            string mine = SimFactory.WarmCacheFileName("newver", 2, 20, false);
            string[] old = [SimFactory.WarmCacheFileName("oldver", 2, 20, false), SimFactory.WarmCacheFileName("newver2", -1, 20, true, 7UL)];
            string[] keep = [SimFactory.WarmCacheFileName("newver", 3, 20, false), "quicksave.pob", "save_1.pob", "配置.json", "crash.log", "warm_note.txt"];
            foreach (string n in old.Concat(keep)) File.WriteAllText(At(n), n);
            var log = new List<string>();
            int Load(Func<int> build) => SimFactory.LoadOrBuild(At(mine), "M", true, build, _ => 7, (fs, _) => fs.WriteByte(1), log.Add, "写し");
            using (File.Open(At(old[1]), FileMode.Open, FileAccess.Read, FileShare.None))   // 掴まれている物は消せないが続ける
                Assert.Equal(1, Load(() => 1));
            Assert.True(File.Exists(At(mine)));
            Assert.False(File.Exists(At(old[0])));
            foreach (string n in keep) Assert.True(File.Exists(At(n)), n);
            File.WriteAllText(At(old[0]), "x");
            Assert.Equal(7, Load(() => throw new InvalidOperationException("組んだ")));   // 当たり＝書かない＝消さない
            Assert.True(File.Exists(At(old[0])));
            string save = At("quick.pob");   // 助走の写しでない名へ書いた時は何も消さない
            SimFactory.LoadOrBuild(save, "M", true, () => 1, _ => 7, (fs, _) => fs.WriteByte(1), log.Add, "別");
            Assert.True(File.Exists(At(old[0])));
        }
        finally { Directory.Delete(dir, true); }
    }
}
