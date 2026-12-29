using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 専門職の入りの 2 つの決まり（設計 root1229_learnentry4.md §3）：
/// ① 比べる相手＝自分の稼ぎと工場労働者の稼ぎの良い方×1.5＝出の点に届かない職へは、どの出し手も入らない。
/// ② 1 人は 1 票＝同じ人の手挙げを、受けてよい職の間で空き（学費の要る職は×先月の教育の届いた割合）の比に分ける。
/// 期待は手の数（1 か月の率 1−0.97^(1÷3) で割った後の人数）。盤は月の頭の数え（<see cref="Meritocracy.OpenEntryDesk"/>）だけを通す。
/// </summary>
public class ProfessionVoteTests
{
    private static readonly double Month = ProfessionEntryTests.Month;
    private static readonly (World W, Region R) At = ProfessionEntryTests.Board();   // 読む欄は Of が毎回全て置き直す

    /// <summary>1 つの職：1 人の稼ぎ・今の人数・席。</summary>
    private readonly record struct Job(double Pay, double Heads = 10, double Seats = 30);
    private static readonly Job Shut = new(0, 10, 10);
    private static Job[] One(double pay) => [new(pay), Shut, Shut, Shut];
    private static Job[] Same(double pay) => [new(pay), new(pay), new(pay), new(pay)];

    /// <summary>出し手（工場労働者・職人・商人）の読める人 <paramref name="readers"/> と 1 人の稼ぎ <paramref name="pay"/>（赤字は負）、4 職、先月の教育の届いた割合 <paramref name="ration"/> の盤で、入ろうとする人÷月の率（出し手×職）。
    /// 席の半分は先月の頭数、残りは足りなかった量。</summary>
    private static double[] Of(double[] readers, double[] pay, Job[] jobs, double ration = 1, double months = 48)
    {
        var (w, r) = At; w.Coef.LearnedJobStudyMonths = months; r.Markets[Catalog.EducationId].LastRation = new Share(ration);
        int[] src = [r.MeritFromIndex, r.ArtisanPopIndex, r.MerchantPopIndex], pro = SocialBoards.Pros(r);
        for (int s = 0; s < 3; s++) { var p = r.Pops[src[s]]; p.Size = readers[s] > 0 ? 2 * readers[s] : 10; p.Literacy = readers[s] > 0 ? 0.5 : 0; p.LastEarnedPerMonth = new MoneyPerMonth(pay[s] * p.Size); }
        for (int k = 0; k < 4; k++)
        {
            r.Pops[pro[k]].Size = jobs[k].Seats / 2; SocialBoards.Open(r, pro[k], jobs[k].Seats / 2);
            r.Pops[pro[k]].LastEarnedPerMonth = new MoneyPerMonth(jobs[k].Pay * jobs[k].Seats / 2);
        }
        SocialBoards.HeadsNow(r);
        for (int k = 0; k < 4; k++) r.Pops[pro[k]].Size = jobs[k].Heads;
        Meritocracy.OpenEntryDesk(r, w);
        return [.. r.EntryDesk!.Plan.Select(n => n / Month)];
    }

    private static void Are(string what, double[] got, params double[] want)
    {
        for (int i = 0; i < want.Length; i++) Assert.True(System.Math.Abs(want[i] - got[i]) <= 1e-6, $"{what}：{new[] { "工場労働者", "職人", "商人" }[i / 4]}→{new[] { "技師", "教師", "官僚", "医者" }[i % 4]} {got[i]:F6} ≠ 手の {want[i]:F6}（{string.Join(" ", got.Select(g => g.ToString("F6")))}）");
    }

    /// <summary>比べる相手は、自分と工場労働者の良い方。赤字の月の商人は、工場労働者と同じだけ手を挙げる（自分の稼ぎだけで割ると席の全部へ 20）。貧しい職人は、工場労働者の 1.5 倍に届かない技師へ入らない（自分だけで割ると 7.39）。工場労働者より稼ぐ職人は自分の稼ぎで比べる。
    /// 突然変異：max を外す→1・2 行目・和にする→3 行目・工場労働者だけで比べる→3 行目。</summary>
    [Fact]
    public void 比べる相手は自分と工場労働者の良い方()
    {
        Are("商人の手取り −5", Of([20, 0, 20], [2, 2, -5], One(6)), 7.142857, 0, 0, 0, 0, 0, 0, 0, 7.142857, 0, 0, 0);
        Are("職人の稼ぎ 1・技師 2.7", Of([0, 20, 0], [2, 1, 2], One(2.7)), 0, 0, 0, 0, 0, 0, 0, 0);
        Are("職人の稼ぎ 3・技師 6", Of([20, 20, 0], [2, 3, 2], One(6)), 7.692308, 0, 0, 0, 3.333333, 0, 0, 0);
        Are("出し手 1 つ・職 1 つ", Of([20, 0, 0], [2, 2, 2], One(6)), 8.333333, 0, 0, 0);
    }

    /// <summary>工場労働者が 1 人も居ない州では、自分の稼ぎだけで比べる。突然変異：居ない層の稼ぎを大きな値に読む→0 で赤。</summary>
    [Fact]
    public void 工場労働者が居ない州は自分の稼ぎで比べる()
    {
        Of([20, 20, 0], [2, 3, 2], One(6)); var (w, r) = At; var k = r.Pops[r.MeritFromIndex]; k.Size = 0;
        Meritocracy.OpenEntryDesk(r, w); Are("職人だけ", [.. r.EntryDesk!.Plan.Select(n => n / Month)], 0, 0, 0, 0, 4.285714, 0, 0, 0);
    }

    /// <summary>1 人は 1 票。稼ぎが同じなら空きの比、違えば、少しの差で動く人だけを分け合う。同じ職を 2 つに割っても和は同じ。席の埋まった職と、注文の無い職は票を取らない。
    /// 突然変異：分けずに読める人をそのまま使う→1 行目・手挙げの比で分ける→2 行目（6.25・1.097257）と 4 行目・〈手挙げ×空き〉の比→5 行目・並べ替えを逆→2 行目・埋まった職へも配る→6 行目・並べ替えで 1 つしか動かさない→〈番号の順に稼ぎが上がる 4 職〉（0.559796・0・1.836438・5.743370）・重みの空きを工場労働者から見た x で数える→〈工場労働者より稼ぐ職人〉（1.807229・6.953642）。</summary>
    [Fact]
    public void 一人は一票を空きの比で分ける()
    {
        double[] f = [20, 0, 0], y = [2, 2, 2];
        Are("4 職が同じ", Of(f, y, Same(6)), 2.380952, 2.380952, 2.380952, 2.380952);
        Are("稼ぎの違う 2 職", Of(f, y, [new(6), new(3.75), Shut, Shut]), 7.323789, 1.349693, 0, 0);
        Are("同じ職 2 つ", Of(f, y, [new(6, 5, 15), new(6, 5, 15), Shut, Shut]), 4.166667, 4.166667, 0, 0);   // 1 職の 8.333333 を割った物
        Are("割った職と稼ぎの違う職", Of(f, y, [new(6, 5, 15), new(6, 5, 15), new(3.75), Shut]), 3.661894, 3.661894, 1.349693, 0);
        Are("稼ぎの低い職に大きな席", Of(f, y, [new(6), new(3.15, 0, 5000), Shut, Shut]), 7.667732, 0.943227, 0, 0);
        Are("埋まり過ぎた職を足す", Of(f, y, [new(6), new(3.75), new(9, 100, 30), new(9, 0, 0)]), 7.323789, 1.349693, 0, 0);
        Are("数える順を替える", Of(f, y, [new(9, 100, 30), Shut, new(3.75), new(6)]), 0, 0, 1.349693, 7.323789);
        Are("番号の順に稼ぎが上がる 4 職", Of(f, y, [new(3.75), new(4.5), new(6), new(9)]), 0.559796, 1.246869, 2.944802, 7.552541);
        Are("工場労働者より稼ぐ職人・稼ぎの違う 2 職", Of([0, 20, 0], [2, 3, 2], [new(6), new(9), Shut, Shut]), 0, 0, 0, 0, 1.764706, 6.989247, 0, 0);
    }

    /// <summary>学費の要る職の票の重みは 空き×先月の教育の届いた割合：教える人の居ない州で、入れない 3 職が職人の票を取って、開いている職人→技師の道を塞がない。工場労働者と商人は 4 職とも学費が要るので割れ方は同じ。
    /// 突然変異：重みを空きだけにする→r 0 と 0.25 が赤（空き 5,000 の盤は 0.033）・技師にも掛ける／工場労働者にだけ掛ける→r 0.25・小さい r を 0 と扱う→r 0.01・重みの和が 0 の時の道を外す→席の無い技師の行が NaN で赤・その道を空きの比でなく頭割りにする→〈空きの違う 3 職〉（3.125・3.125・3.235294）・その道を 4 職の重みの和が 0 の時だけにする→〈教師の稼ぎが上〉（教師が 0）。</summary>
    [Fact]
    public void 学べない職は職人の票を取らない()
    {
        double[] both = [20, 20, 0], art = [0, 20, 0], y = [2, 2, 2]; Job big = new(6, 10, 2505);
        Are("届いた割合 1", Of(both, y, Same(6), 1), [.. Enumerable.Repeat(2.272727, 8)]);
        Are("届いた割合 0.25", Of(both, y, Same(6), 0.25), 2.147239, 2.317881, 2.317881, 2.317881, 4.907975, 1.324503, 1.324503, 1.324503);
        Are("届いた割合 0", Of(both, y, Same(6), 0), 2, 2.380952, 2.380952, 2.380952, 8, 0, 0, 0);
        Are("空き 5,000 の 3 職・届いた割合 0", Of(art, y, [new(6), big, big, big], 0), 0, 0, 0, 0, 8.333333, 0, 0, 0);
        Are("技師の席が無い・届いた割合 0", Of(art, y, [new(6, 10, 0), new(6), new(6), new(6)], 0), 0, 0, 0, 0, 0, 3.125, 3.125, 3.125);
        Are("技師の席が無く空きの違う 3 職・届いた割合 0", Of(art, y, [new(6, 10, 0), new(6), new(6), new(6, 10, 60)], 0), 0, 0, 0, 0, 0, 2.272727, 2.272727, 5);
        Are("教師の稼ぎが上・届いた割合 0", Of(art, y, [new(6), new(9), Shut, Shut], 0), 0, 0, 0, 0, 8.333333, 3.2, 0, 0);   // 教師だけを受ける人は技師へ回らない
        Job t = new(6, 0, 20), o = new(6, 0, 50);
        Are("届いた割合 0.01", Of(art, y, [t, o, o, o], 0.01), 0, 0, 0, 0, 7.547170, 0.232019, 0.232019, 0.232019);
        Are("届いた割合 0.1", Of(art, y, [t, o, o, o], 0.1), 0, 0, 0, 0, 5, 1.408451, 1.408451, 1.408451);
        Are("届いた割合 1（同じ盤）", Of(art, y, [t, o, o, o], 1), 0, 0, 0, 0, 1.142857, 2.857143, 2.857143, 2.857143);
    }

    /// <summary>学ぶ月数 0＝学費の無い世界では、教育の届いた割合を読まない。突然変異：割合をいつも読む→赤。</summary>
    [Fact]
    public void 学ぶ月数が0なら届いた割合を読まない()
        => Assert.Equal(Of([20, 20, 20], [2, 2, 2], Same(6), 1, 0), Of([20, 20, 20], [2, 2, 2], Same(6), 0, 0));

    /// <summary>3 つの出し手の稼ぎがどれも 0 の月（植民地でまれに在る）は、席の縛りが効かない＝席 1 つに 4 職とも 5 人ずつ。1 人の率の上は効く（読める人 20 人から 4 職の和 20×月の率）。残る弱さを固定する。</summary>
    [Fact]
    public void 稼ぎが全部0の州では席の縛りが効かず一人の率だけが残る()
        => Are("3 つとも 0", Of([20, 20, 20], [0, 0, 0], [new(6, 0, 1), new(6, 0, 1), new(6, 0, 1), new(6, 0, 1)]), [.. Enumerable.Repeat(5.0, 12)]);

    /// <summary>乱数の盤 1,000 組と点のすぐ上（x＝1＋1e-6）の盤：どの出し手×職でも 入ろうとする人 ≤ 月の率×読める人×(1−1÷x)（＝境目で跳ばない・x が 1 以下なら 0）、4 職の和は月の率×読める人まで、工場労働者から見て点に届かない職へは 0。
    /// 突然変異：x が 1 を超えれば全員が手を挙げる（跳ぶ式）→1 つ目・分けずに数える→2 つ目・max を外す→3 つ目。</summary>
    [Fact]
    public void 境目で跳ばず一人は月の率まで()
    {
        var g = new System.Random(1229); double tight = 0, whole = 0; int below = 0, edge = 0;
        for (int i = 0; i < 1200; i++)
        {
            bool near = i >= 1000; double U(double lo, double hi) => lo + (hi - lo) * g.NextDouble();
            double Pay() => g.Next(6) switch { 0 => 0, 1 => -U(0, 5), 2 => U(0, 0.05), _ => U(0.3, 4) };
            double[] f = [U(1, 1000), U(1, 200), U(1, 100)], y = [g.Next(40) == 0 ? 0 : U(0.5, 2), Pay(), Pay()];
            if (near) y[0] = U(0.5, 2);
            double best = 1.5 * System.Math.Max(y[0], g.Next(2) == 0 ? y[1] : y[0]);
            var jobs = Enumerable.Range(0, 4).Select(_ => new Job(near ? best * (1 + 1e-6) : U(0.1, 8), g.Next(4) == 0 ? 0 : U(0, 60), g.Next(8) == 0 ? 0 : U(0.01, 80))).ToArray();
            double[] n = Of(f, y, jobs, g.Next(4) == 0 ? 0 : U(0, 1));
            for (int s = 0; s < 3; s++)
            {
                double sum = 0;
                for (int k = 0; k < 4; k++)
                {
                    double got = n[s * 4 + k], x = jobs[k].Pay / System.Math.Max(1e-9, 1.5 * System.Math.Max(y[0], System.Math.Max(0, y[s]))), cap = x > 1 ? 1 - 1 / x : 0; sum += got;
                    Assert.True(got >= 0 && got / f[s] <= cap + 1e-9, $"盤 {i} 出し手 {s} 職 {k}：x {x:R} で読める人の {got / f[s]:R}（上は {cap:R}）");
                    if (cap > 1e-3) tight = System.Math.Max(tight, got / f[s] / cap);
                    if (jobs[k].Pay <= 1.5 * y[0]) { Assert.Equal(0, got); below++; }
                    if (near && x > 1 && x < 1.00001) edge++;
                }
                whole = System.Math.Max(whole, sum / f[s]); Assert.True(sum / f[s] <= 1 + 1e-9, $"盤 {i} 出し手 {s}：1 人が月の率の {sum / f[s]:R} 倍動く");
            }
        }
        Assert.True(tight > 0.9 && whole > 0.9 && below > 1000 && edge > 500, $"前提：上に近い盤 {tight:F3}・{whole:F3}・点の下の組 {below}・点のすぐ上の組 {edge}");
    }
}
