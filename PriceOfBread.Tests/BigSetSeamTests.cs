using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>使用人の職探し・自給の値・兵の給与の線と、商人の 4 本・儲けから建てる 3 本の線を合わせた所の番人。</summary>
public class BigSetSeamTests
{
    private const double MidRate = 0.03, SearchRate = 0.025;

    private static void Is(double want, double got, string what, double tol = 1e-9)
        => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want:R}・実際 {got:R}");

    /// <summary>工場労働者 100 人（1 人の稼ぎ 2）・商人 10 人（6＝点の 2 倍）・職人 10 人（6）・使用人 10 人（1）・ほかの層は 0 か、稼ぎの無い 10 人。</summary>
    private static (World W, Region R) Board(double searchRate)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var c = w.Coef; var off = new RatePerQuarter(0);
        Assert.Equal(MidRate, c.MiddleExitRatePerQuarter.Value); Assert.Equal(1.5, c.PromotionPremium); Assert.Equal(SearchRate, c.JobSearchRatePerQuarter.Value);
        c.PromotionSpeedPerQuarter = off; c.JobSearchRatePerQuarter = new RatePerQuarter(searchRate); c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off; c.UpperFallRatePerQuarter = off;
        foreach (var x in w.Regions)
            for (int i = 0; i < x.Pops.Count; i++)
            {
                var p = x.Pops[i]; bool worker = i == x.MeritFromIndex, craft = i == x.ArtisanPopIndex, shop = i == x.MerchantPopIndex, servant = i == x.ServantPopIndex;
                p.Size = worker ? 100 : craft || shop || servant ? 10 : 0; p.SetSavings(0); p.Debt = default; p.UnemploymentRate = default; p.UnemploymentEma = default;
                p.SubsistenceValuePerMonth = default;
                p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(worker ? 200 : craft || shop ? 60 : servant ? 10 : 0);
            }
        return (w, w.Regions.First(x => x.MeritFromIndex >= 0 && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0 && x.ServantPopIndex >= 0));
    }

    /// <summary>使用人の職探しと、商人・職人への入りは同じ四半期に同じ人を 2 度動かさない：
    /// 工場労働者 100 人から商人へ 0.25 人、残り 99.75 人から職人へ 0.2499… 人。使用人は暮らし 1、工場労働者は 2 なので 0.025×10×(1−1÷2)＝0.125 人が出て工場労働者へ入り、その人は同じ四半期に商人や職人へは行かない。
    /// 使用人の割合は人を動かす前に数える：動かした後の工場労働者 1 人の稼ぎ（200÷99.5）で数えると 0.12562 人になる。突然変異：割合を職探しの直前で数える・使用人の職探しを商人の前へ動かす→赤。</summary>
    [Fact]
    public void 使用人の職探しと商人職人への入りは同じ人を二重に動かさない()
    {
        var (w, r) = Board(SearchRate); var (w0, r0) = Board(0);
        double people = r.Pops.Sum(p => p.Size);
        Meritocracy.Step(w, w.Coef); Meritocracy.Step(w0, w0.Coef);
        Is(0.25, r.Pops[r.MerchantPopIndex].Size - 10, "商人への入り"); Is(0.249916431458, r.Pops[r.ArtisanPopIndex].Size - 10, "職人への入り");
        Assert.Equal(r0.Pops[r0.MerchantPopIndex].Size, r.Pops[r.MerchantPopIndex].Size); Assert.Equal(r0.Pops[r0.ArtisanPopIndex].Size, r.Pops[r.ArtisanPopIndex].Size);
        Is(10 - 0.125, r.Pops[r.ServantPopIndex].Size, "使用人"); Is(10, r0.Pops[r0.ServantPopIndex].Size, "職探しを止めた盤の使用人");
        Is(100 - 0.25 - 0.249916431458 + 0.125, r.Pops[r.MeritFromIndex].Size, "工場労働者"); Is(people, r.Pops.Sum(p => p.Size), "人の和");
    }

    /// <summary>自給の値を持つのは農家の層だけ＝商人と職人の入りが比べる工場労働者の稼ぎは現金だけで足りる（自給の値の数え方を変えても、入りの点は動かない）。</summary>
    [Fact]
    public void 商人の入りが比べる工場労働者は自給の値を持たない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("ロシア")], seed: 1UL) { DiplomacyFrozen = true };
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        int farms = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                int farm = EconomyStep.SubsistencePop(r); if (farm >= 0) Assert.NotEqual(farm, r.MeritFromIndex);
                for (int i = 0; i < r.Pops.Count; i++)
                    if (i != farm) Assert.Equal(0.0, r.Pops[i].SubsistenceValuePerMonth.Value); else if (r.Pops[i].SubsistenceValuePerMonth.Value > 0) farms++;
            }
        Assert.True(farms > 10, $"前提：自給の値の在る農家の層が {farms}");
    }

    /// <summary>荷の借りを返す時に残す翌月の食の代金と、兵の給与の食の分は、同じ単価を読む。開幕の棚の缶詰は、まだ誰も知らない（門 0）＝どちらの側も数えない。突然変異：どちらかの単価の式だけを変える・兵の側の門を 1 にする→赤。</summary>
    [Fact]
    public void 翌月の食の代金と兵の食の分は同じ単価を読む()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("ロシア")], seed: 1UL) { DiplomacyFrozen = true };
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        int seen = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                double bill = EconomyStep.NextFoodOf(r, n.World).PerHead;
                Military.SoldierFood(r, n.World.Coef, 1.0, out double food, out _, n.World);
                if (!(bill > 0)) continue;   // 棚が空の州：代金は 0（買う物が無い）・兵の食の分は籠の最も安い買い値
                Is(1.0, food / bill, $"{r.Name} の 1 人の食の代金", 1e-12); seen++;
            }
        Assert.True(seen > 10, $"前提：食の在る州が {seen}");
    }
}
