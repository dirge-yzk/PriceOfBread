using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 工場労働者から職人への入り（台帳 A155＝職人の条件は なし）の番人。設計 root1226_artisangate.md。
/// 入り＝0.03×F×N(x−1)÷(F＋xN)。F＝工場労働者・N＝職人＋1 人（人数の単位は千人）・x＝職人 1 人の先月の稼ぎ÷(工場労働者 1 人の先月の稼ぎ×1.5)。1 人もいない州の x は国の職人の平均の稼ぎで読む。
/// 期待は手の数。エンジンの関数を期待に使わない。
/// </summary>
public class ArtisanEntryTests
{
    private const double Rate = 0.03, One = 0.001;   // MiddleExitRatePerQuarter の既定と 1 人（千人の単位）を手で書く

    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(System.Math.Abs(want - got) <= tol, $"{what}：{got:R} ≠ 手の {want:R}");

    /// <summary>手計算の盤。突然変異：出し手の側の頭打ち（F÷(F＋xN)）を外す→1・4・5 行目／1 人を足さない→2 行目／x の守りを外す→6・7 行目。</summary>
    [Theory]
    [InlineData(100, 10, 2, 0.250020833)]        // 基本：養える 20 人へ
    [InlineData(100, 0, 2, 0.00002999940001)]    // 職人 0 人＝1 人目から
    [InlineData(100, 10, 1.2, 0.0535762117)]     // 点を少し超える
    [InlineData(100, 0.5, 5, 0.0586507975)]      // 職人が少ない＝率×N(x−1) に近い
    [InlineData(100, 10, 1e9, 2.999999967)]              // 工場労働者の稼ぎがほぼ 0 でも、入りは工場労働者の 3%
    [InlineData(100, 10, 1, 0)]
    [InlineData(100, 10, 0.5, 0)]                // 点の下は出（中流の出の道）
    [InlineData(100, 10, double.NaN, 0)]
    [InlineData(0, 10, 2, 0)]                    // 工場労働者 0 人
    public void 入りは手計算の盤と合う(double workers, double artisans, double x, double want)
        => Is(want, Meritocracy.ArtisanEntry(workers, artisans, x, Rate), "職人の入り", want < 1e-3 ? 1e-13 : 5e-9);

    /// <summary>
    /// 稼ぎが月ごとに揺れても、人数は釣り合いの所に留まる（入りと出が同じ率・同じ物差し）。職人の稼ぎの総額は一定で、その月の値だけ対数の標準偏差 0.48 で揺れる（基線の 1881〜1913 年の州の揺れ）。
    /// 門を外すだけの形（率×工場労働者の全員×min(x−1, 1)）は、同じ盤で釣り合いの 1.9 倍の人数に張り付く＝1 人の稼ぎが点の半分になる。
    /// </summary>
    [Theory]
    [InlineData(0.01)] [InlineData(5.0)]
    public void 稼ぎが揺れても人数は釣り合いの所に留まる(double start)
    {
        double Mean(System.Func<double, double, double, double> entry)
        {
            const double balance = 20, all = 520;   // 釣り合いは職人 20・工場労働者 500（千人）
            var rnd = new System.Random(7); double n = balance * start, sum = 0; const int Q = 4000, Tail = 3000;
            for (int q = 0; q < Q; q++)
            {
                double g = System.Math.Sqrt(-2 * System.Math.Log(1 - rnd.NextDouble())) * System.Math.Cos(2 * System.Math.PI * rnd.NextDouble());
                double x = balance / n * System.Math.Exp(0.48 * g - 0.48 * 0.48 / 2);
                n += entry(all - n, n, x) - (x < 1 ? Rate * (1 - x) * n : 0);
                if (q >= Q - Tail) sum += n;
            }
            return sum / Tail / balance;
        }
        double mine = Mean((f, n, x) => Meritocracy.ArtisanEntry(f, n, x, Rate)), open = Mean((f, _, x) => x > 1 ? 0.02 * f * System.Math.Min(x - 1, 1) : 0);
        Assert.InRange(mine, 0.92, 1.05);
        Assert.True(open > 1.5, $"対照：門を外すだけの形が釣り合いの {open:F2} 倍に寄らない＝盤が揺れの効きを見ていない");
    }

    /// <summary>職人の出入りだけが動く英国：全ての州で、工場労働者 100・1 人の稼ぎ 2・純資産 0、貴族と資本家は 1 人 1000（元手の門が在れば閉じる）。職人は 10・1 人の稼ぎ 6（x＝2）。商人は 10・1 人の稼ぎ 3（ちょうど点＝動かない）。ほかの層の稼ぎは 0。</summary>
    private static (World W, Region R) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef; var off = new RatePerQuarter(0);
        Assert.Equal(Rate, c.MiddleExitRatePerQuarter.Value); Assert.Equal(1.5, c.PromotionPremium);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.PromotionSpeedPerQuarter = off; c.JobSearchRatePerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off;
        c.CapitalRiseRatePerQuarter = off; c.UpperFallRatePerQuarter = off;
        foreach (var x in w.Regions)
            for (int i = 0; i < x.Pops.Count; i++)
            {
                var p = x.Pops[i]; bool worker = i == x.MeritFromIndex, craft = i == x.ArtisanPopIndex, shop = i == x.MerchantPopIndex, rich = i == x.InvestorPopIndex || p.Closed;
                bool middle = i == x.MeritToIndex || i == x.TeacherPopIndex || i == x.BureaucratPopIndex || i == x.DoctorPopIndex;
                p.Size = worker ? 100 : middle ? 0 : 10; p.SetSavings(rich ? 10000 : 0); p.Debt = default; p.UnemploymentRate = default;
                p.EarnedPerMonth = new MoneyPerMonth(7777); p.LastEarnedPerMonth = new MoneyPerMonth(worker ? 200 : craft ? 60 : shop ? 30 : 0);   // 読むのは先月の欄だけ
            }
        return (w, w.Regions.First(x => x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0 && x.InvestorPopIndex >= 0));
    }

    /// <summary>元手の無い工場労働者も職人になれる。同じ稼ぎ（x＝2）で荷の借りを負う商人へは、立て替えられないので入れない。人とお金は移るだけ。</summary>
    [Fact]
    public void 元手が無くても職人になれ借りの在る商人にはなれない()
    {
        var (w, r) = Board(); var art = r.Pops[r.ArtisanPopIndex]; var mer = r.Pops[r.MerchantPopIndex]; var worker = r.Pops[r.MeritFromIndex];
        mer.LastEarnedPerMonth = new MoneyPerMonth(60); mer.SetSavings(100); mer.Debt = new MoneyStock(100);
        double people = r.Pops.Sum(p => p.Size), money = r.Pops.Sum(p => p.Savings.Value);
        Meritocracy.Step(w, w.Coef);
        Is(10 + 0.250020833, art.Size, "職人", 5e-9); Is(10, mer.Size, "商人"); Is(100 - 0.250020833, worker.Size, "工場労働者", 5e-9);
        Is(people, r.Pops.Sum(p => p.Size), "人の和"); Is(money, r.Pops.Sum(p => p.Savings.Value), "お金の和", 1e-6);
    }

    /// <summary>商人と職人の両方が点の 2 倍を稼ぐ州：同じ工場労働者を二重に数えない＝先に商人へ 0.03×100×10÷(100＋2×10)＝0.25 人が移り、職人への入りは残りの 99.75 人から数える。突然変異：職人の入りを移る前の 100 人で数える → 赤。</summary>
    [Fact]
    public void 商人と職人が同じ四半期に入っても同じ人を二重に数えない()
    {
        var (w, r) = Board(); var art = r.Pops[r.ArtisanPopIndex]; var mer = r.Pops[r.MerchantPopIndex]; var worker = r.Pops[r.MeritFromIndex];
        mer.LastEarnedPerMonth = new MoneyPerMonth(60);
        double people = r.Pops.Sum(p => p.Size);
        Meritocracy.Step(w, w.Coef);
        Is(0.25, mer.Size - 10, "商人への入り", 1e-9); Is(0.249916431458, art.Size - 10, "職人への入り", 1e-9);
        Is(100 - 0.25 - 0.249916431458, worker.Size, "工場労働者", 2e-9); Is(people, r.Pops.Sum(p => p.Size), "人の和");
    }

    /// <summary>1 人もいない州：国の職人の平均の稼ぎ（ほかの州の 6＝x 2）で比べて 1 人目から開く。平均が点に届かなければ開かない。残りかす（1 人に満たない職人）の月の稼ぎでは決めない。</summary>
    [Theory]
    [InlineData(0.0, 60, true)] [InlineData(0.0, 20, false)] [InlineData(1e-7, 60, true)]
    public void 職人が1人もいない州は国の平均の稼ぎで開く(double left, double earnedElsewhere, bool opens)
    {
        var (w, r) = Board();
        foreach (var x in w.Regions) if (x.ArtisanPopIndex >= 0) x.Pops[x.ArtisanPopIndex].LastEarnedPerMonth = new MoneyPerMonth(earnedElsewhere);
        var art = r.Pops[r.ArtisanPopIndex]; art.Size = left; art.LastEarnedPerMonth = default;
        Assert.True(w.Regions.Count(x => x.ArtisanPopIndex >= 0 && x.Pops[x.ArtisanPopIndex].Size > 1) >= 1, "盤：ほかの州に職人が居る");
        Meritocracy.Step(w, w.Coef);
        if (opens) Is(left + Rate * 100 * (left + One) / (100 + 2 * (left + One)), art.Size, "1 人目の入り", 1e-12);
        else Is(left, art.Size, "開かない州の職人", 1e-12);
    }

    /// <summary>国に職人が 1 人もいなくても、工房を開けば稼げる州では 1 人目から開く。比べる稼ぎ＝4 つの品のうち最良の 1 つの、1 人の能力×(値段−投入の費用)（値段が原価を大きく超える＝採算 1・投入は届いている盤）。値段が投入の費用より安い州では開かない。
    /// 突然変異：国の職人の平均を 0 と読む → 開く盤が赤。</summary>
    [Theory]
    [InlineData(50, true)] [InlineData(0.5, false)]
    public void 国に職人が1人もいなくても稼げる州では開く(double priceOverInputs, bool opens)
    {
        var (w, r) = Board(); var c = w.Coef; var art = r.Pops[r.ArtisanPopIndex]; var worker = r.Pops[r.MeritFromIndex];
        foreach (var x in w.Regions) if (x.ArtisanPopIndex >= 0) { x.Pops[x.ArtisanPopIndex].Size = 0; x.Pops[x.ArtisanPopIndex].LastEarnedPerMonth = default; }
        double best = 0;
        foreach (var s in r.Producers.Where(s => s.LaborPopIndex == r.ArtisanPopIndex))
        {
            double inputs = s.Inputs.Sum(i => r.Markets[i.GoodId].Price * i.QtyPerOutput);
            r.Markets[s.GoodId].Price = priceOverInputs * inputs; s.LastInputFill = 1;
        }
        foreach (var s in r.Producers.Where(s => s.LaborPopIndex == r.ArtisanPopIndex))   // 値段を全部置いてから数える（品どうしが投入になっても同じ）
        {
            double inputs = s.Inputs.Sum(i => r.Markets[i.GoodId].Price * i.QtyPerOutput);
            best = Math.Max(best, s.Productivity * EconomyStep.FactoryBoost(s, r, c, Discovery.Gate(r, s)) * (r.Markets[s.GoodId].Price - inputs));
        }
        Assert.True(r.Producers.Count(s => s.LaborPopIndex == r.ArtisanPopIndex) == 4 && (best > 0) == opens, $"盤：最良の見込み {best}");
        worker.LastEarnedPerMonth = new MoneyPerMonth(opens ? best * 100 / 3 : 200);   // 工場労働者 1 人の稼ぎ＝見込みの 3 分の 1 → x＝1÷(1/3×1.5)＝2
        r.Pops[r.MerchantPopIndex].LastEarnedPerMonth = default; r.Pops[r.MerchantPopIndex].Size = 0; foreach (var g in r.Goods) r.Markets[g.Id].PopBought = null;   // 商人への移りは無い
        double people = r.Pops.Sum(p => p.Size);
        Meritocracy.Step(w, c);
        Is(opens ? 0.00002999940001 : 0, art.Size, "1 人目の入り", 1e-12); Is(people, r.Pops.Sum(p => p.Size), "人の和");
    }

    /// <summary>本体を回す盤：職人を国ごと 0 人にした英国でも、12 四半期で職人が戻り始める（前は永久に 0 人のまま）。</summary>
    [Fact]
    public void 国の職人が0人になっても戻る()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        double All() => w.Regions.Where(x => x.ArtisanPopIndex >= 0).Sum(x => x.Pops[x.ArtisanPopIndex].Size);
        foreach (var x in w.Regions.Where(x => x.ArtisanPopIndex >= 0 && x.MeritFromIndex >= 0)) { var a = x.Pops[x.ArtisanPopIndex]; Pop.Blend(a, x.Pops[x.MeritFromIndex], a.Size); a.Size = 0; a.LastEarnedPerMonth = default; }
        Assert.Equal(0.0, All());
        var seen = new List<double>();
        for (int q = 0; q < 12; q++) { sim.StepQuarter(); seen.Add(All()); }
        Assert.True(seen[^1] > 0 && seen[^1] > seen[2], "職人が戻らない：" + string.Join(" ", seen.Select(v => v.ToString("G3"))));
    }

    /// <summary>1 人もいない州でも、工場労働者の稼ぎが 0 なら x が限りなく大きく、初めから工場労働者の 3% が入る（1 人目からではない）。稼ぎのある州の 1 人目からの入りと 5 桁違う。
    /// 工場労働者は自給の値を持たない（自給の畑は農家の層だけ）＝暮らしの所得で比べても同じ。</summary>
    [Fact]
    public void 工場労働者の稼ぎが無い州は初めから3分が入る()
    {
        var (w, r) = Board(); var art = r.Pops[r.ArtisanPopIndex]; var worker = r.Pops[r.MeritFromIndex];
        art.Size = 0; art.LastEarnedPerMonth = default; worker.LastEarnedPerMonth = default; r.Pops[r.MerchantPopIndex].LastEarnedPerMonth = default;   // 商人も稼いでいない＝商人への移りは無い（稼いでいれば商人へも 3% が先に入る）
        Assert.Equal(0.0, worker.SubsistenceValuePerMonth.Value);
        Meritocracy.Step(w, w.Coef);
        Is(3, art.Size, "入り（工場労働者 100 の 3%）", 1e-4); Is(97, worker.Size, "工場労働者", 1e-4);
    }

    /// <summary>転職の口：食えない技師（稼ぎ 0・元手 0）は、稼ぎの良い職人へ同じ段で移れる。職人の失業が 0 なので、出る人の全部が職人へ行く。</summary>
    [Fact]
    public void 元手の無い技師も職人へ移れる()
    {
        var (w, r) = Board(); var eng = r.Pops[r.MeritToIndex]; var art = r.Pops[r.ArtisanPopIndex];
        eng.Size = 10; eng.LastEarnedPerMonth = default;
        Meritocracy.Step(w, w.Coef);
        Is(10 - Rate * 10, eng.Size, "技師（中流の出 3%）", 1e-9);
        Is(10 + 0.250020833 + Rate * 10, art.Size, "職人（工場労働者から＋技師から）", 5e-9);
    }
}

/// <summary>本体を回す盤で、入り口（工場労働者から職人）が式どおりに働く事。計器 merch_s の道の人数を読むので、計器の組に置く。</summary>
[Collection("Instruments")]
public class ArtisanReturnTests
{
    /// <summary>職人の 99% を工場労働者へ移した世界で 40 四半期：入り口から入った人の和が、その時の人数と稼ぎの比から数えた手の和（0.03×F×N(x−1)÷(F＋xN)・N＝職人＋1 人）と合い、人数は増え、減らさない世界の最大を大きく越えない。
    /// 幅 ±6%：F（工場労働者）だけは移った後の人数で読む。1 四半期に出る人は、商人と職人への入りの 3% ずつまで。ほかに専門職への昇格と生まれ・死も F を動かす（役務の値段の線の木で実測のずれは .1%・種 202〜206・2026-12-29）。〈終わり＞減らした直後〉は入り口を閉じても通る＝入り口を見ているのは手の和との比だけ。
    /// 何倍まで戻るかは見ない（値は出力の［記録］）：職人は、店を閉じた商人や食えない専門職からも増え、釣り合いの人数は工場の品との値段の競り合いで決まる＝どちらも入り口の式の性質ではない。
    /// 前の線〈40 四半期で 20 倍〉は出どころの式が無く、入り口から入る人の数が同じでも、ほかの職から職人へ流れ込む人が減っただけで割れた（役務の値段の線の木で 19.7 倍・2026-12-29）。最後の稼ぎの比で見る形も、入り口を閉じても通るので使わない。
    /// 突然変異：入りを閉じる・入りの率を 10 分の 1 にする → 赤。</summary>
    [Fact]
    public void 職人が百分の一に減っても戻り行き過ぎない()
    {
        const double Rate = 0.03, One = 0.001;   // MiddleExitRatePerQuarter の既定と 1 人（千人の単位）を手で書く
        (double Low, double End, double Peak, double Entered, double Hand) Run(double keep)
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン")], seed: 1789UL) { DiplomacyFrozen = true };
            for (int q = 0; q < 2; q++) sim.StepQuarter();
            IEnumerable<Region> Rs() => sim.Nations.SelectMany(n => n.World.Regions).Where(r => r.ArtisanPopIndex >= 0 && r.MeritFromIndex >= 0 && r.Tier == RegionTier.Core);
            double All() => Rs().Sum(r => r.Pops[r.ArtisanPopIndex].Size);
            if (keep < 1) foreach (var r in Rs()) { var a = r.Pops[r.ArtisanPopIndex]; Pop.Blend(a, r.Pops[r.MeritFromIndex], a.Size * (1 - keep)); }
            double low = All(), peak = 0, end = 0, entered = 0, hand = 0;
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_artret_" + System.Guid.NewGuid().ToString("N"));
            Instruments.Configure(dir, "*"); Instruments.SelectTables("merch_s");
            try
            {
                for (int q = 0; q < 40; q++)
                {
                    sim.StepQuarter(); end = All(); peak = Math.Max(peak, end);
                    foreach (var r in Rs())
                    {
                        if (Instruments.MidGet(r) is not { } m) continue;
                        entered += Instruments.MerchStepGet(r).Route[1];   // 道 1＝工場労働者→職人（この四半期に実際に移った人数）
                        double n = m[4 * Instruments.MidCols + Instruments.MidK] + One, x = m[4 * Instruments.MidCols + Instruments.MidX], f = r.Pops[r.MeritFromIndex].Size;   // 人を動かす前の人数と比
                        if (x > 1) hand += Rate * f * n * (x - 1) / (f + x * n);
                    }
                }
                return (low, end, peak, entered, hand);
            }
            finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true); }
        }
        var cut = Run(0.01); var asIs = Run(1);
        System.Console.WriteLine($"[記録] 職人を百分の一にして 40 四半期：{cut.Low:F2}→{cut.End:F2} 千人（{cut.End / cut.Low:F2} 倍）・入り口から {cut.Entered:F1}・手の和 {cut.Hand:F1}・減らさない世界の最大 {asIs.Peak:F1}");
        Assert.True(cut.Hand > cut.Low, $"盤：手の和 {cut.Hand:F2} が減らした後の人数 {cut.Low:F2} より小さい＝入り口を見ていない");
        Assert.InRange(cut.Entered / cut.Hand, 0.94, 1.06);
        Assert.True(cut.End > cut.Low, $"職人が戻らない：{cut.Low:F2}→{cut.End:F2} 千人");
        Assert.True(cut.Peak < 1.25 * asIs.Peak, $"戻りが行き過ぎた：最大 {cut.Peak:F1}・減らさない世界の最大 {asIs.Peak:F1} 千人");
    }
}
