using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1758) c225pw 労働力の生産者（人力と並存レシピの畜力・蒸気機関・電動・水車）の頭数の二重計上を閉じた線の門（単体の機構の試験・盤面は試験の中で置く）。
/// 事前登録 measurements/m1758_20261210_prereg_pw.txt（追記 1・2）。旗 LaborRecipeHeadsShare：同じ POP の頭数を 1÷max(1, Σ 採算の乗数×前の月の投入の充足) で配る＝使う頭数は人数を超えない。
/// 並存レシピの自己費用は播種で頭数あたりに直してある（Simulation.ApplyRecipeCostFollowsProductivity）＝この線は自己費用を二度割らない（T4）。
/// 突然変異（measurements/m1758_20261210_mut_pw.txt）：μ0 旗の既定 0→T1・μ1 自己費用に比をもう一度掛ける→T4・μ2 max(1,·) を外す→T2・
/// μ3 採算の和に労働力でない生産者も足す→T1・μ4 頭数の配りを 1.0→T1・μ5 配りを工場の割り当てにも掛ける→T3・（追記 2）μ6 乗数の和でなく乗数が正の生産者の数で割る→T6・μ7 投入の充足を外す→T6。</summary>
public class LaborRecipeHeadsShareTests
{
    private static Simulation Board(int seed)
    {
        var sim = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        for (int i = 0; i < w.Discovered.Length; i++) w.Discovered[i] = true;   // 蒸気機関・電動機を解禁
        w.CostPriceLevel = 1.0;
        foreach (var rr in w.Regions) rr.HydroPotential = 1e300;   // (1789) 盤面の前提：水は余る＝η は浮動小数で丁度 1（H＋E＋D_w＝H）＝配りだけを見る（η の配りは ElecInfraRemovalHydroTests.G3c・G3d）
        return sim;
    }

    private static void Month(Simulation sim, double laborPrice, double inputPrice, double recipeFill = 1.0)
    {
        var w = sim.World; var r = w.Region;
        // 追記 2：配りは前の月の投入の充足を読む＝盤面で置く（人力は投入が無い＝1）。この環より前に充足を書く所は無い
        foreach (var p in r.Producers) if (p.GoodId == Catalog.LaborId) p.LastInputFill = p.RecipeName.Length == 0 ? 1.0 : recipeFill;
        foreach (var g in new[] { Catalog.CoalId, Catalog.ElectricityId, Catalog.SteamEngineId, Catalog.HorseId }) r.Markets[g].Price = inputPrice;
        r.Markets[Catalog.LaborId].Price = laborPrice;
        w.CostPriceLevel = 1.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
    }

    private static Producer Recipe(Region r, string name) => r.Producers.First(p => p.GoodId == Catalog.LaborId && p.RecipeName == name);

    private static (List<Producer> labor, Region r) LaborAfterMonth(Simulation sim, double laborPrice, double inputPrice, double recipeFill = 1.0)
    {
        Month(sim, laborPrice, inputPrice, recipeFill);
        var r = sim.World.Region;
        return (r.Producers.Where(p => p.GoodId == Catalog.LaborId && !p.Bankrupt && Discovery.Gate(r, p) > 0).ToList(), r);
    }

    [Fact]
    public void T1_陽性_全ての並存レシピが黒字の盤面で労働力の生産者の頭数の和は担い手の人数に等しい()
    {
        // 労働力 100・投入の財 1e-4＝人力も並存レシピも採算の乗数 1＝和は門の開いたレシピの数＝頭数は人数を等分する（旧の規則なら人数×レシピの数）
        var (labor, r) = LaborAfterMonth(Board(61), 100.0, 1e-4);
        Assert.True(labor.Count >= 3, $"対照：門の開いた労働力の生産者が少ない {labor.Count}");
        foreach (var g in labor.GroupBy(p => p.LaborPopIndex))
        {
            double heads = g.Sum(p => p.HeadsLastMonth);
            double size = r.Pops[g.Key].Size;
            Assert.True(size > 0, "盤面の前提：担い手の人数が正");
            Assert.True(Math.Abs(heads - size) <= 1e-6 * size, $"POP {g.Key}：頭数の和 {heads}・人数 {size}（{g.Count()} レシピ）");
            foreach (var p in g) Assert.True(Math.Abs(p.HeadsLastMonth - size / g.Count()) <= 1e-6 * size, $"[{p.RecipeName}]：頭数 {p.HeadsLastMonth}・等分 {size / g.Count()}");
        }
    }

    [Fact]
    public void T2_下端_並存レシピが赤字で採算の和が1以下なら頭数は旧のまま人数()
    {
        // 労働力 0.2・投入の財 1e4＝並存レシピは全て赤字（水車の自己費用 0.40÷1.1＞0.2）・人力の乗数は 0.2÷(0.35×1.5)＜1
        var (labor, r) = LaborAfterMonth(Board(62), 0.2, 1e4);
        Assert.True(labor.Count >= 3, $"対照：門の開いた労働力の生産者が少ない {labor.Count}");
        int seen = 0;
        foreach (var p in labor)
        {
            double size = r.Pops[p.LaborPopIndex].Size;
            Assert.True(Math.Abs(p.HeadsLastMonth - size) <= 1e-9 * size, $"[{p.RecipeName}]：頭数 {p.HeadsLastMonth}・人数 {size}");
            seen++;
        }
        Assert.True(seen >= 3, "対照：数えた生産者が少ない");
    }

    [Fact]
    public void T3_範囲_労働力でない生産者の能力は旗で変わらない()
    {
        // 同じ盤面（同じ種で 1 か月）から旗だけを替えて 1 か月＝労働力の生産者の外の能力は同じ値（工場の割り当ては前の月の重み）
        var s0 = Board(63); var s1 = Board(63);
        s0.World.Coef.LaborRecipeHeadsShare = 0; s1.World.Coef.LaborRecipeHeadsShare = 1;
        s0.World.Coef.FactorySlots = 0; s1.World.Coef.FactorySlots = 0;   // 工場も頭数の割り当て（prodW÷laborTotalW）の道を通す＝担い手の POP を労働力と分け合う生産者が比べに入る（μ5）
        Month(s0, 100.0, 1e-4); Month(s1, 100.0, 1e-4);
        var p0 = s0.World.Region.Producers; var p1 = s1.World.Region.Producers;
        Assert.Equal(p0.Count, p1.Count);
        var workerPops = p0.Where(p => p.GoodId == Catalog.LaborId).Select(p => p.LaborPopIndex).ToHashSet();
        int same = 0, laborDiffer = 0, sharedPop = 0;
        for (int i = 0; i < p0.Count; i++)
        {
            if (p0[i].GoodId == Catalog.LaborId) { if (p0[i].HeadsLastMonth != p1[i].HeadsLastMonth) laborDiffer++; continue; }
            Assert.True(p0[i].Capacity == p1[i].Capacity, $"{Catalog.Goods[p0[i].GoodId].Name}/{p0[i].RecipeName}：能力 旗0 {p0[i].Capacity}・旗1 {p1[i].Capacity}");
            if (p0[i].Capacity > 0) { same++; if (workerPops.Contains(p0[i].LaborPopIndex)) sharedPop++; }
        }
        Assert.True(same >= 20, $"対照：能力が正の労働力でない生産者が少ない {same}");
        Assert.True(sharedPop >= 1, "対照：労働力の担い手の POP を割り当てに持つ労働力でない生産者が無い");
        Assert.True(laborDiffer >= 2, $"対照：旗で頭数が変わる労働力の生産者が少ない {laborDiffer}");
        // (1760) 0 の 71：控えの欄でなく実際の能力を読む＝労働力の作り手の Capacity の旗 1÷旗 0＝手の算術の配り 1÷max(1, 門の開いた同じ POP の作り手の数)（この盤面は乗数 1・充足 1）
        int ratioNot1 = 0, laborSeen = 0;
        for (int i = 0; i < p0.Count; i++)
        {
            if (p0[i].GoodId != Catalog.LaborId || !(p0[i].Capacity > 0) || !(p1[i].Capacity > 0)) continue;
            int open = 0;
            for (int j = 0; j < p1.Count; j++) if (p1[j].GoodId == Catalog.LaborId && p1[j].LaborPopIndex == p1[i].LaborPopIndex && p1[j].Capacity > 0) open++;
            double expect = 1.0 / Math.Max(1, open), ratio = p1[i].Capacity / p0[i].Capacity;
            Assert.True(Math.Abs(ratio - expect) <= 1e-9, $"[{p0[i].RecipeName}]：能力の比 {ratio}・手の算術 {expect}（{open} レシピ）");
            laborSeen++; if (open >= 2) ratioNot1++;
        }
        Assert.True(laborSeen >= 3 && ratioNot1 >= 1, $"対照：能力を比べた労働力の作り手 {laborSeen}・比が 1 でない {ratioNot1}");
    }

    [Fact]
    public void T4_自己費用は播種の1回だけ生産性の比で割られる_手の算術()
    {
        var sim = Board(58);
        var w = sim.World; var r = w.Region; var c = w.Coef;
        // 手の算術（Simulation.AddServiceProducers の数：自己費用 0.35〔水車 0.40〕・生産性 ×1.3・×2.0・×2.5・×1.1）
        Assert.Equal(0.35 / 1.3, EconomyStep.MineralSelfCost(Recipe(r, "畜力"), r, c, w), 12);
        Assert.Equal(0.35 / 2.0, EconomyStep.MineralSelfCost(Recipe(r, "蒸気機関"), r, c, w), 12);
        Assert.Equal(0.35 / 2.5, EconomyStep.MineralSelfCost(Recipe(r, "電動"), r, c, w), 12);
        Assert.Equal(0.40 / 1.1, EconomyStep.MineralSelfCost(Recipe(r, "水車"), r, c, w), 12);
        var human = r.Producers.First(p => p.GoodId == Catalog.LaborId && p.RecipeName.Length == 0);
        Assert.Equal(0.35, EconomyStep.MineralSelfCost(human, r, c, w), 12);
    }

    [Fact]
    public void T5_2国で4四半期_保存量Dが動かず人口と値段が有限()
    {
        static double D(World w) => w.BaseMoney.Value - w.CumulativeTradeFlow.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1758, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) for (int i = 0; i < n.World.Discovered.Length; i++) n.World.Discovered[i] = true;
        int n0 = sim.Nations.Count;
        var d0 = sim.Nations.Select(n => D(n.World)).ToArray();
        int seen = 0;
        for (int q = 0; q < 4; q++)
        {
            sim.StepQuarter();
            for (int i = 0; i < n0; i++)
            {
                var w = sim.Nations[i].World;
                double d = D(w);
                Assert.True(Math.Abs(d - d0[i]) <= 1e-4, $"{w.SelfPower?.Name}：保存量Dが動いた（{d0[i]:F6}→{d:F6}）");
                d0[i] = d;
                double pop = 0;
                foreach (var r in w.Regions)
                {
                    foreach (var p in r.Pops) { Assert.True(double.IsFinite(p.Size) && p.Size >= 0, $"{r.Name}：人口 {p.Size}"); pop += p.Size; }
                    foreach (var m in r.Markets) Assert.True(double.IsFinite(m.Price), $"{r.Name}：値段 {m.Price}");
                    foreach (var p in r.Producers) Assert.True(double.IsFinite(p.Output) && double.IsFinite(p.Capacity), $"{r.Name}：産出 {p.Output}・能力 {p.Capacity}");
                }
                Assert.True(pop > 0, "人口が 0");
                seen++;
            }
        }
        Assert.True(seen >= 2 * n0, "対照：数えた国×四半期が少ない");
    }

    [Fact]
    public void T6_内側_乗数がばらつく盤面で配りは乗数と充足の和の逆数_手の算術()
    {
        // 追記 2（腕の前の反証役の中 1・中 3）：1＜Σ＜レシピの数の内側。投入の財 1e4＝畜力・蒸気機関・電動は赤字（乗数 0）。
        // 手の算術（Simulation.AddServiceProducers の数と Coefficients.SupplySlope）：水車の自己費用 w＝0.40÷1.1・値段 P＝w×(1＋傾き÷2)＝水車の乗数 0.5・
        // 人力の乗数＝P÷(0.35×(1＋傾き))（崖を外した道）。水車の前の月の充足 0.6＝Σ＝人力＋0.5×0.6・配り＝1÷Σ。
        var sim = Board(64);
        double slope = sim.World.Coef.SupplySlope;
        double w = 0.40 / 1.1, price = w * (1.0 + 0.5 * slope);
        double pfWater = (price - w) / (w * slope), pfHuman = price / (0.35 * (1.0 + slope));
        Assert.True(Math.Abs(pfWater - 0.5) < 1e-12 && pfHuman > 0 && pfHuman < 1, $"盤面の前提：水車 {pfWater}・人力 {pfHuman}");
        double sum = pfHuman + pfWater * 0.6, share = 1.0 / sum;
        Assert.True(sum > 1.0 && sum < 2.0, $"盤面の前提：内側 Σ {sum}");
        var (labor, r) = LaborAfterMonth(sim, price, 1e4, recipeFill: 0.6);
        Assert.True(labor.Count >= 3, $"対照：門の開いた労働力の生産者が少ない {labor.Count}");
        int seen = 0;
        foreach (var g in labor.GroupBy(p => p.LaborPopIndex))
        {
            double size = r.Pops[g.Key].Size;
            Assert.True(size > 0, "盤面の前提：担い手の人数が正");
            foreach (var p in g)
            {
                Assert.True(Math.Abs(p.HeadsLastMonth - size * share) <= 1e-9 * size, $"[{p.RecipeName}]：頭数 {p.HeadsLastMonth}・手の算術 {size * share}（Σ {sum}）");
                seen++;
            }
            // 使った頭数（人力の乗数×頭数＋水車の乗数×充足×頭数）＝人数（湧かず消えない）
            double used = g.Where(p => p.RecipeName.Length == 0).Sum(p => p.HeadsLastMonth) * pfHuman + g.Where(p => p.RecipeName == "水車").Sum(p => p.HeadsLastMonth) * pfWater * 0.6;
            Assert.True(Math.Abs(used - size) <= 1e-9 * size, $"POP {g.Key}：使った頭数 {used}・人数 {size}");
        }
        Assert.True(seen >= 3, "対照：数えた生産者が少ない");
    }
}
