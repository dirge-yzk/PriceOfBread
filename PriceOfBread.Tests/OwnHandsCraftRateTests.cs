using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 工房（自分の素材を自分の手で品にする職人）の採算の率＝人の労働と同じ式〈手取り÷(自分の手間×1.5)・手の数まで〉の番人。事前登録 measurements/fx_handlabor_20261227_prereg.txt の G1〜G6。
/// 期待は手の数（手間 0.35・1.5・表の投入の量）から書く。旧い率は下に書き直した参照。
/// </summary>
public class OwnHandsCraftRateTests
{
    private const double Own = 0.35, Full = 1.5;   // 工房の手間（品 1 個）と、満額で働く手取り÷手間

    /// <summary>雇う行・産地・農家の手仕事・役務の率（値段が原価を割ると止まる）。</summary>
    private static double Floored(double price, double mc) => price <= mc ? 0.0 : Math.Min(1.0, (price - mc) / (mc * 0.5));

    private static readonly Lazy<MultiNationSim> World0 = new(() => new MultiNationSim(WorldData.Nations(), 1789UL) { DiplomacyFrozen = true });   // 読むだけ（値段は試験の中で渡す）
    private static IEnumerable<(World W, Region R, Producer P)> Rows()
        => from n in World0.Value.Nations from r in n.World.Regions from p in r.Producers select (n.World, r, p);

    private static void Near(double want, double got, string what, double tol = 1e-12)
        => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1.0, Math.Abs(want)), $"{what}：{got:R} ≠ 手の {want:R}");

    /// <summary>衣料の工房（綿布 0.5＋染料 0.25）。素材代は試験が置く。</summary>
    private static Producer Tailor() => new() { GoodId = Catalog.ClothingId, MarginalCost = Own, LaborPopIndex = 3, OwnerPopIndex = 3, Inputs = [new Input(Catalog.CottonClothId, 0.5), new Input(Catalog.DyeId, 0.25)] };
    private static Producer Hand(double own = Own) => new() { GoodId = Catalog.LaborId, MarginalCost = own };

    /// <summary>G1：手取りが手間ちょうど（0.35×物価）なら、賃金が手間ちょうどの工員と同じ 3 分の 2 で働く。半分なら 3 分の 1、1.5 倍で持っている手の全部、それより上でも手の数は増えない。
    /// 突然変異：工房を旧い率へ戻す → 赤／手間でなく原価の全部で割る → 赤。</summary>
    [Theory]
    [InlineData(1.0, 2.0 / 3)] [InlineData(0.5, 1.0 / 3)] [InlineData(0.01, 0.01 / 1.5)] [InlineData(1.5, 1.0)] [InlineData(4.0, 1.0)]
    public void 工房は手取りが同じ工員と同じ割合で働く(double takeOverOwn, double want)
    {
        var c = new Coefficients();
        foreach (double level in new[] { 1.0, 2.3 })
            foreach (double materials in new[] { 0.2, 0.6, 5.0 })
            {
                double own = Own * level, take = own * takeOverOwn;
                Near(want, EconomyStep.ProfitFactor(Tailor(), materials + take, materials + own, materials, c), $"工房 物価 {level} 素材 {materials}");
                Near(want, EconomyStep.ProfitFactor(Hand(), take, own, 0, c), $"工員 物価 {level}");
            }
    }

    /// <summary>G2：素材代を割るか、ちょうど素材代なら作らない。値段が数でない時も作らない。突然変異：素材代を引かない → 赤。</summary>
    [Fact]
    public void 素材代を割る品は作らない()
    {
        var c = new Coefficients();
        foreach (double price in new[] { 0.6, 0.5999, 0.3, 0.0, -1.0, double.NaN }) Assert.Equal(0.0, EconomyStep.ProfitFactor(Tailor(), price, 0.6 + Own, 0.6, c));
        Assert.Equal(0.0, EconomyStep.ProfitFactor(Tailor(), 1.0, double.NaN, double.NaN, c));
        Assert.True(EconomyStep.ProfitFactor(Tailor(), 0.6001, 0.6 + Own, 0.6, c) > 0, "素材代をほんの少し超えたら少し働く");
    }

    /// <summary>G3：本物の工房の行で、素材の値だけを 2 倍にして手取りを同じに保つと、供給の計画の率は変わらない。旧い率では落ちる（対照）。農家の手仕事は今も落ちる。
    /// 突然変異：工房を旧い率へ戻す → 赤。</summary>
    [Fact]
    public void 素材の値だけが上がっても手取りが同じなら働く割合は変わらない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var c = w.Coef; w.CostPriceLevel = 1.6;
        int crafts = 0, homes = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers.Where(p => p.RecipeName is "工房" or "家内工業").ToList())
            {
                double Rate(double scale)
                {
                    foreach (var i in p.Inputs) r.Markets[i.GoodId].Price = 0.4 * scale;
                    double materials = p.Inputs.Sum(i => 0.4 * scale * i.QtyPerOutput);
                    double want = p.RecipeName == "工房" ? 0.8 / Full : Floored(materials + 0.8 * Own * 1.6, materials + Own * 1.6);
                    r.Markets[p.GoodId].Price = materials + (p.RecipeName == "工房" ? 0.8 : 1.2) * Own * 1.6;   // 手取りは手間の 0.8 倍（農家は 1.2 倍）
                    EconomyStep.SupplyTargetAt(p, r, c, w, 1.0, out double pf);
                    if (p.RecipeName == "工房") Near(want, pf, $"{Catalog.Goods[p.GoodId].Name} 素材 {scale} 倍", 1e-9);
                    return pf;
                }
                double one = Rate(1), two = Rate(2);
                if (p.RecipeName == "工房") { Near(one, two, "素材 2 倍", 1e-9); crafts++; }
                else { Assert.True(one > 0 && two < one * 0.99, $"農家の手仕事 {one} → {two}"); homes++; }
            }
        Assert.True(crafts >= 4 && homes >= 9, $"盤：工房 {crafts}・農家 {homes}");
    }

    /// <summary>G4：全ての国の全ての州で、工房と人の労働でない行（農家の手仕事・産地・工場・動力の労働・技師・医療・学校・行政・使用人）の率は、旧い式とビットまで同じ。
    /// 突然変異：判定から〈投入に労働の財が無い〉を外す → 農家の手仕事で赤／〈役務でない〉を外す → 医療などで赤。</summary>
    [Fact]
    public void 工房でない行の率はビットまで変わらない()
    {
        int n = 0, partial = 0, crafts = 0;
        foreach (var (w, r, p) in Rows())
        {
            if (p.LaborPopIndex == r.ArtisanPopIndex) { crafts++; continue; }
            double materials = EconomyStep.InputCostPerUnit(p, r, r, w.Coef), mc = EconomyStep.MineralSelfCost(p, r, w.Coef, w) + materials;
            bool human = p.GoodId is Catalog.LaborId or Catalog.FarmLaborId && p.RecipeName == "" && p.Inputs.Count == 0;
            foreach (double k in new[] { 0.3, 0.97, 1.0, 1.03, 1.2, 1.49, 1.7, 40.0 })
            {
                double price = mc * k, want = human ? Math.Min(1.0, price / (mc * 1.5)) : Floored(price, mc), got = EconomyStep.ProfitFactor(p, price, mc, materials, w.Coef);
                Assert.True(want == got, $"{r.Name}・{Catalog.Goods[p.GoodId].Name}・{p.RecipeName}：{got:R} ≠ {want:R}");
                n++; if (got > 0 && got < 1) partial++;
            }
        }
        Assert.True(n > 10000 && partial > 3000 && crafts > 50, $"盤：{n}・{partial}・{crafts}");
    }

    /// <summary>G5：工房の判定に当たる行の一覧＝職人の層の衣料・家具・革製品・陶磁器の 4 つだけ。形が近い行（動力の労働・医療・学校・行政・農家の手仕事・産地・工場）は盤に居て、1 つも入らない。
    /// 突然変異：判定の条件を 1 つ外す → 対応する行が入って赤。</summary>
    [Fact]
    public void 工房の判定に当たる行は職人の四つの品だけ()
    {
        int[] goods = [Catalog.ClothingId, Catalog.FurnitureId, Catalog.LeatherGoodsId, Catalog.PorcelainId];
        var outside = new Dictionary<string, int>(); int hit = 0, artisanRegions = 0;
        foreach (var n in World0.Value.Nations)
            foreach (var r in n.World.Regions)
            {
                var hits = r.Producers.Where(EconomyStep.IsOwnHandsCraft).ToList();
                if (r.ArtisanPopIndex >= 0) { artisanRegions++; Assert.Equal(goods, hits.Select(p => p.GoodId)); } else Assert.Empty(hits);
                Assert.All(hits, p => Assert.True(p.LaborPopIndex == r.ArtisanPopIndex && p.RecipeName == "工房", $"{r.Name}・{Catalog.Goods[p.GoodId].Name}・{p.RecipeName}"));
                hit += hits.Count;
                foreach (var p in r.Producers.Except(hits))
                {
                    string kind = p.IsRgo ? "産地" : p.BuysLabor ? "工場" : p.RecipeName == "家内工業" ? "農家の手仕事" : Catalog.Goods[p.GoodId].Tier == GoodTier.Service ? (p.Inputs.Count > 0 ? "素材を買う役務" : "素材の無い役務") : "ほか";
                    outside[kind] = outside.GetValueOrDefault(kind) + 1;
                }
            }
        Assert.True(hit == 4 * artisanRegions && artisanRegions > 10, $"{hit}・{artisanRegions}");
        Assert.Equal(["工場", "産地", "素材の無い役務", "素材を買う役務", "農家の手仕事"], outside.Keys.Order(StringComparer.Ordinal));
        // 形の条件を 1 つずつ崩した行は、どれも工房ではない（財の番号と名は読まない＝別の品でも同じ形なら工房）
        Assert.True(EconomyStep.IsOwnHandsCraft(Tailor()));
        var other = Tailor(); other.GoodId = Catalog.SoapId; Assert.True(EconomyStep.IsOwnHandsCraft(other));
        void Not(string what, Action<Producer> f) { var p = Tailor(); f(p); Assert.False(EconomyStep.IsOwnHandsCraft(p), what); }
        Not("雇い人が居る", p => p.BuysLabor = true); Not("産地", p => p.IsRgo = true); Not("持ち主が別の層", p => p.OwnerPopIndex = 4); Not("素材が無い", p => p.Inputs = []);
        Not("自分の手間が無い", p => p.MarginalCost = 0); Not("役務", p => p.GoodId = Catalog.HealthcareId);
        foreach (int labor in new[] { Catalog.LaborId, Catalog.AdvLaborId, Catalog.FarmLaborId }) Not("手間を市場で買う", p => p.Inputs = [.. p.Inputs, new Input(labor, 0.4)]);
    }

    /// <summary>G6：貿易の来月の見込みは、写しの素材代で同じ率を読む。値段 0.775・素材 0.6・手間 0.35 → 手取り 0.175 → 3 分の 1 → 目標 10÷3、来月＝5＋追従×(10÷3−5)。計器の書き直しも同じ値。
    /// 突然変異：写しの素材代を渡さない（0）→ 赤／計器だけ旧い率 → 赤。</summary>
    [Fact]
    public void 貿易の見込みも工房を同じ率で読む()
    {
        var c = new Coefficients(); long cnt = 0;
        var p = Tailor(); p.Output = 8; p.T1OutPrev = 5; p.T1Base = 10; p.T1Mc = 0.6 + Own; p.T1Materials = 0.6; p.LastInputFill = 1;
        double want = 5 + c.SupplyAdjustSpeed * (10.0 / 3 - 5);
        Near(want, InternationalMarket.A1PHat([p], [0, 1], 0, 0.775, c, ref cnt), "貿易の見込み");
        var r = new Region { Id = 0, Name = "盤", Goods = [], Pops = [], Producers = [p], Markets = [.. Catalog.Goods.Select(_ => new Market { Price = 1 })] };
        Near(want, Instruments.T1PHat(r, Catalog.ClothingId, c, 0.775), "計器の見込み");
    }

    /// <summary>誰もいない工房を開く見込みも同じ率：手取りが手間の半分の州でも 1 人の稼ぎの見込みは正＝1 人の能力×3 分の 1×手取り（4 つの品の最良）。前の率では 0。突然変異：工房を旧い率へ戻す → 赤。</summary>
    [Fact]
    public void 手取りが手間の半分でも工房を開く見込みは正()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; w.CostPriceLevel = 1.0; var r = w.Regions.First(x => x.ArtisanPopIndex >= 0);
        var crafts = r.Producers.Where(p => p.LaborPopIndex == r.ArtisanPopIndex).ToList(); double best = 0;
        foreach (var m in r.Markets) m.Price = 0.4;
        double Materials(Producer p) => p.Inputs.Sum(i => 0.4 * i.QtyPerOutput);
        foreach (var p in crafts) { Assert.DoesNotContain(crafts, q => q.Inputs.Any(i => i.GoodId == p.GoodId)); r.Markets[p.GoodId].Price = Materials(p) + Own / 2; p.LastInputFill = 1; }
        foreach (var p in crafts) best = Math.Max(best, p.Productivity * EconomyStep.FactoryBoost(p, r, w.Coef, w.TechProductivity(r), Discovery.Gate(r, p)) / 3 * (Own / 2));
        Assert.True(best > 0 && crafts.Count == 4, $"盤 {best}");
        Near(best, EconomyStep.VacantArtisanEarned(r, w), "見込み", 1e-9);
    }
}

/// <summary>工房の率を読むだけの 4 か所（画面の稼働率の内訳・国営の建設が比べる 1 人の値打ち・計器の 2 表）が、素材代を分けて同じ率を読む番人。計器の表の選びは静的なので「Instruments」の組に入れる。</summary>
[Collection("Instruments")]
public class OwnHandsCraftReaderTests
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;

    /// <summary>衣料の工房 1 行：素材 0.4×0.75＝0.3・手間 0.35・値段 0.72 → 手取り 0.42＝手間の 1.2 倍 → 率 0.8（原価の全部で割ると 0.74・旧い率なら 0.22）。能力 10・頭数 5・届き 0.5。
    /// 1 人の値打ち＝10÷5×0.5×0.8×(0.72−0.65)。値打ちと計器は自分の手間も引く（農家や産地の行と同じ尺・工員へ移る人の稼ぎの見込みとは別の量）。
    /// 突然変異：4 か所のどれか 1 つで素材代に 0 を渡す → その行の Assert で赤。</summary>
    [Fact]
    public void 診断と値打ちと計器の二表も素材代を分けて読む()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; w.CostPriceLevel = 1.0; var r = w.Regions.First(x => x.ArtisanPopIndex >= 0);
        foreach (var q in w.Regions.SelectMany(x => x.Producers)) { q.Capacity = 0; q.HeadsLastMonth = 0; }   // ほかの行は数えない盤
        foreach (var m in r.Markets) m.Price = 0.4;
        var p = r.Producers.Single(q => q.GoodId == Catalog.ClothingId && q.LaborPopIndex == r.ArtisanPopIndex);
        p.Capacity = 10; p.HeadsLastMonth = 5; p.LastInputFill = 0.5; r.Markets[p.GoodId].Price = 0.72;
        Assert.Equal(0.75, p.Inputs.Sum(i => i.QtyPerOutput), 12);

        const double rate = 0.8, value = 10.0 / 5 * 0.5 * rate * 0.07;
        Assert.Equal(rate, ProductionDiag.ExplainUtilization(w, p.GoodId).ProfitFactor, 9);
        Assert.Equal(value, (double)typeof(UtilityAgent).GetMethod("NonSeatValue", Hidden)!.Invoke(null, [w, r, p])!, 9);
        Assert.Equal(value, Instruments.NsrateV1(w, r, w.Coef, p), 9);

        // 計器 nsfill_s の 1 行：頭数×値打ち（届きを掛けない・掛ける）
        using var buffer = new MemoryStream(); using var writer = new StreamWriter(buffer);
        var sinkType = typeof(Instruments).GetNestedType("Sink", BindingFlags.NonPublic)!; var sink = Activator.CreateInstance(sinkType, true)!;
        sinkType.GetField("Nsfill")!.SetValue(sink, writer); sinkType.GetField("NsfillHeader")!.SetValue(sink, true);
        typeof(Instruments).GetMethod("NsfillFold", Hidden)!.Invoke(null, [sink, 1UL, w, 0]);
        writer.Flush();
        var row = System.Text.Encoding.UTF8.GetString(buffer.ToArray()).Trim().Split('\t'); var head = Instruments.NsfillHeaderText.Split('\t');
        double Cell(string name) => double.Parse(row[Array.IndexOf(head, name)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(1.0, Cell("n"));
        Assert.Equal(5 * value / 0.5, Cell("valueOld"), 4); Assert.Equal(5 * value, Cell("valueNew"), 4);
    }
}
