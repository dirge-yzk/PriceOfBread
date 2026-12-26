using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>翌月の食の代金の見積り（EconomyStep.NextFoodOf）と、商人の荷の借りの表 mbill_s。期待は手の数。
/// 盤＝商人 10 人・農家 90 人だけの州。主食 5 財の必要の和は 1 人 1.1。米（買い値 2×1.04）が 40、野菜（5×1.04）が余るほど在り、ほかの食は高い。農家の先月の自給の率 0.25
/// ＝州の必要 11＋99×0.75＝85.25・代金の和（米 40×2＋野菜 45.25×5）×1.04＝318.5・1 人 1.1×318.5÷85.25＝4.10968。</summary>
[Collection("Instruments")]
public class NextFoodBillTests
{
    private const double PerHead = 1.1 * 318.5 / 85.25;

    private static void Is(double want, double got, string what, double tol = 1e-9)
        => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want}・実際 {got}");

    private static (World W, Region R, int Farm) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        w.WorldDiscovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray();   // どの主食も世界に在る
        var r = w.Regions.First(x => x.MerchantPopIndex >= 0 && EconomyStep.SubsistencePop(x) >= 0);
        int farm = EconomyStep.SubsistencePop(r);
        r.StateMonopolyMargins = null; w.Coef.MerchantMargin = 0.04;
        for (int i = 0; i < r.Pops.Count; i++) r.Pops[i].Size = i == farm ? 90 : i == r.MerchantPopIndex ? 10 : 0;
        r.Pops[farm].FoodNeed = 99; r.LastSubsistenceOutput = 0.25 * 99;
        foreach (var g in r.Goods) if (g.Nutrition > 0) { var m = r.Markets[g.Id]; m.Price = 100; m.Stock = 1000; m.LastProduced = 0; }
        void Shelf(string name, double price, double stock, double made) { var m = r.Markets[r.Goods.First(g => g.Name == name).Id]; m.Price = price; m.Stock = stock; m.LastProduced = made; }
        Shelf("米", 2, 40, 2.4);      // 傷み 6%：40×0.94＋2.4＝40
        Shelf("野菜", 5, 1000, 0);
        return (w, r, farm);
    }

    /// <summary>突然変異：傷む率を外す・先月の産出を足さない・小売の取り分を外す・農家の自給を引かない・農家でない層からも引く→赤。</summary>
    [Fact]
    public void 代金は主食の必要を安い順に詰めた平均の買い値で_農家だけ自給の分を引く()
    {
        var (w, r, farm) = Board();
        var f = EconomyStep.NextFoodOf(r, w);
        Is(PerHead, f.PerHead, "1 人の食の代金"); Is(10 * PerHead, f.Of(r, r.MerchantPopIndex), "商人 10 人"); Is(90 * PerHead * 0.75, f.Of(r, farm), "農家 90 人（自給の分を引く）");
        Is(318.5, f.Of(r, r.MerchantPopIndex) + f.Of(r, farm), "代金の和＝棚から買う分の代金");
    }

    [Fact]
    public void 棚が空の州と人の居ない州の代金は0()
    {
        var (w, r, _) = Board();
        foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Stock = 0; r.Markets[g.Id].LastProduced = 0; }
        Assert.Equal(0.0, EconomyStep.NextFoodOf(r, w).Of(r, r.MerchantPopIndex));
        (w, r, _) = Board();
        foreach (var p in r.Pops) p.Size = 0;
        Assert.Equal(0.0, EconomyStep.NextFoodOf(r, w).PerHead);
    }

    /// <summary>計器は食の代金の何か月分かに直して人数で重みを付ける。1 月目：充足 0.4＝深さ ((0.8−0.4)÷0.8)^4×10 人＝0.625。返しは前の月に無い。
    /// 2 月目：前の月に 60 のうち 30 を返し、代金 40 に 30 しか無い＝返しが割った（見積り 41.1 も残っていない）。3 月目：20 を返して残り 42.1 は見積り 41.9 より多いが、代金が 45 へ上がった＝値段の分。突然変異：返しの訳の条件を外す・深さの式を変える→赤。</summary>
    [Fact]
    public void 計器の列は手の数と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbill_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s");
        try
        {
            var (w, r, _) = Board(); var m = r.Pops[r.MerchantPopIndex]; double f = 10 * PerHead;
            var worker = r.Pops[r.MeritFromIndex]; worker.Size = 0; worker.FoodNeed = 0;
            m.FoodNeed = 1; m.FoodMet = 0.4; m.PaidPerMonth = new MoneyPerMonth(50); m.Debt = new MoneyStock(90);
            void Month(double budget, double bill = 40, double back = 30) { Instruments.MbillFood(r, budget, bill); Instruments.MbillRepay(w, r, m, back == 30 ? 60 : f + 1 + back, back); Instruments.MbillCargo(r, 0.5 * f); Instruments.MbillCargo(r, 1.5 * f); Instruments.MbillHead(w, r); }
            Instruments.MbillHead(w, r); Month(1000);
            var v = Instruments.MbillGet(r)!; string[] head = Instruments.MbillHeaderText.Split('\t')[4..];
            Assert.Equal(head.Length, v.Length);
            void Col(string name, double want) => Is(want, v[Array.IndexOf(head, name)], name);
            Col("months", 1); Col("merchK", 10); Col("popK", 100); Col("foodMonthsK", 10); Col("savF", 600 / f); Col("backF", 300 / f); Col("leftF", 900 / f); Col("cargoF", 20); Col("otherF", 100 / f);
            Col("leftMonths", 1); Col("leftK", 10); Col("over6K", 0); Col("noCargoK", 0); Col("ableK", 0); Col("billCutK", 0); Col("starve", 0.625); Col("billStarve", 0); Col("priceGold", PerHead * w.FxRate);
            m.Debt = new MoneyStock(7 * f); worker.Size = 4; worker.FoodNeed = 1; worker.FoodMet = 0; Month(30, back: 20);
            v = Instruments.MbillGet(r)!;
            Col("months", 2); Col("over6K", 10); Col("ableK", 10); Col("billCutK", 10); Col("starve", 1.25); Col("billStarve", 0.625); Col("workerK", 4); Col("workerStarve", 4); Col("priceK", 0); Col("priceStarve", 0);
            Month(f + 1, bill: 45); v = Instruments.MbillGet(r)!;
            Col("ableK", 20); Col("billCutK", 20); Col("priceK", 10); Col("billStarve", 1.25); Col("priceStarve", 0.625);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void 計器の表は州と年の行で最後の年も出る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbill_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s");
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
            Instruments.Phase(sim, 7UL, "open"); Instruments.Phase(sim, 7UL, "warm"); int q = 0;
            try { for (; q < 6; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 7UL, q); } } finally { Instruments.Close(sim); }
            var rows = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "mbill_s7.tsv")).Select(l => l.Split('\t')).ToArray();
            int regions = sim.Nations.Sum(n => n.World.Regions.Count(r => r.MerchantPopIndex >= 0));
            Assert.Equal(Instruments.MbillHeaderText.Split('\t'), rows[0]); Assert.All(rows, x => Assert.Equal(rows[0].Length, x.Length));
            var months = rows.Skip(1).GroupBy(x => x[0]).OrderBy(g => g.Key).Select(g => (Rows: g.Count(), Months: g.Sum(x => double.Parse(x[4])))).ToArray();
            Assert.Equal(18.0 * regions, months.Sum(x => x.Months)); Assert.All(months, x => Assert.Equal(regions, x.Rows));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
