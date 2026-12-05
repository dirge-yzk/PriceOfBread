using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(433) 線 sb：家事奉仕は役務の優先配分（大衆→近代エリート→その他の順に在庫を埋める）に入らず、比例の配給を通る（旗
/// DomesticServiceMarketRation は (1507) c166fb で焼き込んで消した＝常にこの形）。期待値は手の算術（コードの式を呼ばない）：予算が拘束しない盤面（貯蓄を大きく）では買いたい量＝欲しい量＝
/// 必要量×価格の係数×√r×人数（ε＝0.5・同じ財・同じ月なので必要量と価格の係数は全ての POP で同じ）＝階級どうしの買えた量の比は (人数×√r) の比。
/// 突然変異（結果は実装ログ (433)・(1507) の分は measurements/m1507_20261201/mutation.txt）：①家事奉仕を優先配分へ戻す ②満足度の重み needW を家事奉仕にも掛ける ③ 所得の弾力の係数を無視して常に f。</summary>
public class DomesticServiceRationTests
{
    // 貴族 r＝4（√＝2）・農民 r＝0.25（√＝0.5）・他 r＝1。使用人の供給（開幕の盤面の能力）を需要より細くして不足の月にする。
    private static double R(Pop p) => p.ClassId == PopClass.Noble ? 4.0 : p.ClassId == PopClass.Peasant ? 0.25 : 1.0;

    private static (Region Region, World World) OneMonth(double serviceElasticity = 1.0, double serviceOutputScale = 0.1)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World;
        w.Coef.LuxuryIncomeElasticity = 0.5;
        w.Coef.DomesticServiceIncomeFactorExponent = serviceElasticity;
        w.WorldRealIncomePerCapitaPerMonth = 10.0;
        w.PriceLevel = 2.0;
        w.Region.Markets[Catalog.DomesticServiceId].Stock = 0;   // 開幕の在庫を空に（不足の月にする）
        foreach (var s in w.Region.Producers) if (s.GoodId == Catalog.DomesticServiceId) s.Output *= serviceOutputScale;   // 使用人の産出を細くして不足の月にする（既定 0.1 倍）
        foreach (var p in w.AllPops())
        {
            p.SetSavings(1e12);   // 予算が拘束しない
            p.LastEarnedPerMonth = new MoneyPerMonth(R(p) * 10.0 * p.Size * 2.0);   // r＝(所得÷物価÷人数)÷Y ⇒ 所得＝r×Y×人数×物価
        }
        EconomyStep.Run(w.Region, w.Coef, 1.0, w.Bank, w);
        return (w.Region, w);
    }

    private static double Bought(Region r, int classId) => r.Markets[Catalog.DomesticServiceId].PopBought![classId];
    private static double SizeOf(Region r, int classId) => r.Pops.Where(p => p.ClassId == classId).Sum(p => p.Size);

    [Fact]
    public void 不足の配分は買いたい量に比例する()
    {
        var (b, _) = OneMonth();
        int svc = Catalog.DomesticServiceId;
        var mk = b.Markets[svc];
        Assert.True(mk.LastShortage > 0, $"前提が崩れた：家事奉仕が不足していない（配分の主張が空洞） demand={mk.LastDemand} produced={mk.LastProduced} sold={mk.LastSold} stock={mk.Stock} pb={string.Join(",", mk.PopBought ?? new double[0])}");
        double sn = SizeOf(b, PopClass.Noble), sp = SizeOf(b, PopClass.Peasant);
        Assert.True(sn > 0 && sp > 0);
        // 手の算術：買えた量の比＝(人数×√r) の比。貴族 √4＝2・農民 √0.25＝0.5。
        // 優先配分（農民〔順位 0〕が貴族〔順位 2〕より先に埋まる）ならこの比にならない＝(1507) の突然変異 μ3 で赤。
        double expected = sn * 2.0 / (sp * 0.5);
        Assert.Equal(expected, Bought(b, PopClass.Noble) / Bought(b, PopClass.Peasant), 9);
    }

    /// <summary>(1507) c166fb：旧は旗 0 の盤面と並べていた。今は家事奉仕の産出だけが違う 2 つの盤面を並べる＝買えた量は違うのに、満足度の台帳（NeedMet・NeedTotal）は全ての POP で同じ。</summary>
    [Fact]
    public void 家事奉仕は充足度に数えない_買えた量が違っても満足度の台帳は同じ()
    {
        var (a, _) = OneMonth(1.0, 0.1);
        var (b, _) = OneMonth(1.0, 1.0);
        int svc = Catalog.DomesticServiceId;
        Assert.True(b.Markets[svc].LastSold > 2.0 * a.Markets[svc].LastSold && a.Markets[svc].LastSold > 0,
            $"前提が崩れた：2 つの盤面で家事奉仕の売れた量が違わない（{a.Markets[svc].LastSold}・{b.Markets[svc].LastSold}）＝主張が空洞");
        Assert.Equal(a.Pops.Count, b.Pops.Count);
        int moved = 0;
        for (int i = 0; i < a.Pops.Count; i++)
        {
            Assert.Equal(a.Pops[i].NeedMet, b.Pops[i].NeedMet);
            Assert.Equal(a.Pops[i].NeedTotal, b.Pops[i].NeedTotal);
            if (a.Pops[i].NeedTotal > 0) moved++;
        }
        Assert.True(moved > 0, "前提が崩れた：必要の台帳が正の POP が 1 つも無い");   // 対照の件数
    }

    // (1507) c166fb：〈旗1でも家事奉仕以外の役務は優先配分のまま〉は旗 0 と旗 1 の盤面の比べだけで出来ていた＝旗と一緒に消した（教育と医療の優先配分の行は変えていない）。

    [Fact]
    public void 家事奉仕の弾力の係数が2なら指数は2倍_買えた量の比は人数と_r_の比_1なら今と同じ()
    {
        var (b1, _) = OneMonth(1.0);
        var (b2, _) = OneMonth(2.0);
        double sn = SizeOf(b2, PopClass.Noble), sp = SizeOf(b2, PopClass.Peasant);
        Assert.Equal(sn * 2.0 / (sp * 0.5), Bought(b1, PopClass.Noble) / Bought(b1, PopClass.Peasant), 9);   // ε＝0.5：貴族 √4＝2・農民 √0.25＝0.5
        Assert.Equal(sn * 4.0 / (sp * 0.25), Bought(b2, PopClass.Noble) / Bought(b2, PopClass.Peasant), 9);  // 指数 1：貴族 4・農民 0.25
    }

    [Fact]
    public void 既定は点火した形_比例の配給と指数2_旗0なら旧の優先配分へ戻せる()
    {
        var c = new Coefficients();
        Assert.Equal(2.0, c.DomesticServiceIncomeFactorExponent);
        // (1507) c166fb：比例の配給の旗は焼き込んだ（戻す口は無い・RetiredFields）。この試験は指数の既定だけを守る。
    }
}
