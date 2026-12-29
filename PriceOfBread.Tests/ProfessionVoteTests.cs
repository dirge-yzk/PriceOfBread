using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>段 0 の比べる腕〈点だけ〉（設計 root1229_learnentry4.md §8）：比べる相手だけ直し、1 人は 4 職で手を挙げる。手の数は §4 の表。</summary>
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

    [Fact]
    public void 点は工場労働者の稼ぎで票は分けない()
    {
        double[] f = [20, 0, 0], y = [2, 2, 2];
        Are("商人の手取り −5", Of([20, 0, 20], [2, 2, -5], One(6)), 7.142857, 0, 0, 0, 0, 0, 0, 0, 7.142857, 0, 0, 0);
        Are("職人の稼ぎ 1・技師 2.7", Of([0, 20, 0], [2, 1, 2], One(2.7)), 0, 0, 0, 0, 0, 0, 0, 0);
        Are("職人の稼ぎ 3・技師 6", Of([20, 20, 0], [2, 3, 2], One(6)), 7.692308, 0, 0, 0, 3.333333, 0, 0, 0);
        Are("4 職が同じ", Of(f, y, Same(6)), 8.333333, 8.333333, 8.333333, 8.333333);
        Are("稼ぎの違う 2 職", Of(f, y, [new(6), new(3.75), Shut, Shut]), 8.333333, 3.492063, 0, 0);
        Are("届いた割合 0 でも同じ", Of(f, y, Same(6), 0), 8.333333, 8.333333, 8.333333, 8.333333);
    }
}
