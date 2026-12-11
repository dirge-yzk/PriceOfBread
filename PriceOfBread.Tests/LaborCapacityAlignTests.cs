using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1766) c227mw 労働の能力の読み手（最低賃金の床 PerUnit・AI の BindShare・職の空き JobRoom）の分子と分母を、頭数の配り（(1758) LaborRecipeHeadsShare）と同じ数え方にそろえた線の門
/// （単体の機構の試験・盤面は試験の中で置く）。事前登録 measurements/m1766_20261210_prereg_mw.txt。
/// 盤面：France を 1 か月走らせ全ての発見を開き、労働力 100・投入の財 1e-4 で 1 か月＝全てのレシピの採算の乗数 1＝頭数は門の開いた作り手の数 N で等分。
/// 突然変異（measurements/m1766_20261210_mut_mw.txt）：μ1 JobRoom の産出を人力だけ→T2・μ1b 床の分子を人数→T1・μ2 JobRoom の頭数を作り手ごと→T2・
/// μ3 LaborSupply の lp の一致を外す→T1・μ4 倒産も足す→T1・μ5 BindShare の分子を人数→T4・μ6 JobRoom の旗の分岐を外す→T3。</summary>
public class LaborCapacityAlignTests
{
    private const MinimumWageLaw Law = MinimumWageLaw.Living;

    private static Simulation Board(int seed, double flag)
    {
        var sim = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        for (int i = 0; i < w.Discovered.Length; i++) w.Discovered[i] = true;   // 蒸気機関・電動機を解禁
        w.CostPriceLevel = 1.0;
        foreach (var rr in w.Regions) rr.HydroPotential = 1e300;   // (1789) 盤面の前提：水は余る＝η は浮動小数で丁度 1＝配りだけを見る（η の配りは ElecInfraRemovalHydroTests.G3c・G3d）
        w.Coef.LaborRecipeHeadsShare = flag;
        // 1 か月：労働力 100・投入の財 1e-4＝人力も並存レシピも採算の乗数 1（(1758) の T1 と同じ盤面）
        var r = w.Region;
        foreach (var p in r.Producers) if (p.GoodId == Catalog.LaborId) p.LastInputFill = 1.0;
        foreach (var g in new[] { Catalog.CoalId, Catalog.ElectricityId, Catalog.SteamEngineId, Catalog.HorseId }) r.Markets[g].Price = 1e-4;
        r.Markets[Catalog.LaborId].Price = 100.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        return sim;
    }

    private static Producer Human(Region r) => r.Producers.First(p => p.GoodId == Catalog.LaborId && EconomyStep.IsHumanLaborSupply(p) && !p.Bankrupt);

    private static List<Producer> OpenLabor(Region r, int lp) => r.Producers.Where(p => p.GoodId == Catalog.LaborId && !p.Bankrupt && p.LaborPopIndex == lp && Discovery.Gate(r, p) > 0).ToList();

    private static bool Near(double a, double b, double rel) => Math.Abs(a - b) <= rel * Math.Max(Math.Abs(a), Math.Abs(b));

    [Fact]
    public void T1_床は人の単位で頭数の配りを動かしても変わらない()
    {
        var sim = Board(61, 1.0); var r = sim.World.Region;
        var human = Human(r); int lp = human.LaborPopIndex;
        var open = OpenLabor(r, lp);
        int n = open.Count;
        double size = r.Pops[lp].Size;
        Assert.True(n >= 3, $"対照：門の開いた労働力の作り手が少ない {n}");
        // ① エンジンが書いた頭数の控えの和＝人数（配りが働いた＝人力の能力は 1/N に縮んでいる）
        double headsSum = open.Sum(p => p.HeadsLastMonth);
        Assert.True(Near(headsSum, size, 1e-6), $"頭数の控えの和 {headsSum}・人数 {size}（{n} 作り手）");
        Assert.True(Near(human.HeadsLastMonth, size / n, 1e-6), $"人力の頭数 {human.HeadsLastMonth}・等分 {size / n}");
        // ② 床＝籠×人数÷(人力の能力×N)（手の算術）
        double basket = MinimumWageFloor.BasketPerPerson(r, Law);
        Assert.True(basket > 0 && human.Capacity > 0, "盤面の前提：籠と人力の能力が正");
        double f1 = MinimumWageFloor.PerUnit(r, Catalog.LaborId, Law);
        double hand = basket * size / (human.Capacity * n);
        Assert.True(Near(f1, hand, 1e-6), $"床 {f1}・手の算術 {hand}（旧の形 籠×人数÷人力の能力＝{basket * size / human.Capacity}）");
        // ③ 同じ盤面を旗 0（配りの因子 1）で回しても、籠 1 あたりの床は同じ
        var r0 = Board(61, 0.0).World.Region;
        double f0 = MinimumWageFloor.PerUnit(r0, Catalog.LaborId, Law);
        double b0 = MinimumWageFloor.BasketPerPerson(r0, Law);
        Assert.True(Human(r0).Capacity > human.Capacity * 2, "対照：旗 0 の人力の能力は配りが無い分だけ大きい");
        Assert.True(Near(f0 / b0, f1 / basket, 1e-9), $"籠 1 あたりの床：旗 0 {f0 / b0}・旗 1 {f1 / basket}");
        // ④ 別の POP の人力の行は数えない（lp の一致）
        int other = (lp + 1) % r.Pops.Count;
        Assert.True(other != lp, "盤面の前提：POP が 2 つ以上");
        var alien = new Producer { GoodId = Catalog.LaborId, RecipeName = "", LaborPopIndex = other, Capacity = human.Capacity * 7.0, HeadsLastMonth = human.HeadsLastMonth * 0.01 };
        Assert.True(EconomyStep.IsHumanLaborSupply(alien));
        r.Producers.Add(alien);
        Assert.Equal(f1, MinimumWageFloor.PerUnit(r, Catalog.LaborId, Law));
        r.Producers.Remove(alien);
        // ⑤ 倒産した人力の行は数えない
        var dead = new Producer { GoodId = Catalog.LaborId, RecipeName = "", LaborPopIndex = lp, Capacity = human.Capacity * 5.0, HeadsLastMonth = human.HeadsLastMonth * 0.01, Bankrupt = true };
        r.Producers.Add(dead);
        Assert.Equal(f1, MinimumWageFloor.PerUnit(r, Catalog.LaborId, Law));
        r.Producers.Remove(dead);
    }

    [Fact]
    public void T2_職の空きは頭数をPOPごとに1回_産出は全ての労働力の作り手で数える()
    {
        var sim = Board(62, 1.0); var r = sim.World.Region;
        var human = Human(r); int lp = human.LaborPopIndex;
        var machine = OpenLabor(r, lp).Where(p => p.RecipeName.Length > 0 && p.Output > 0).ToList();
        Assert.True(machine.Count >= 2, $"対照：産出のある並存レシピが少ない {machine.Count}");
        // 倒産にした並存レシピ（産出は残したまま）は数えない
        var gone = machine[0]; gone.Bankrupt = true;
        const double shortage = 5.0;
        r.Markets[Catalog.LaborId].LastShortage = shortage;
        // 試験の側の式：労働力の売り手の POP の人数（POP ごとに 1 回）と、倒産でない労働力の作り手の産出の和
        var sellers = r.Producers.Where(p => p.GoodId == Catalog.LaborId && !p.Bankrupt && p.LaborPopIndex >= 0 && p.LaborPopIndex < r.Pops.Count).ToList();
        double heads = sellers.Select(p => p.LaborPopIndex).Distinct().Sum(k => r.Pops[k].Size);
        double output = sellers.Sum(p => p.Output);
        double humanOut = sellers.Where(EconomyStep.IsHumanLaborSupply).Sum(p => p.Output);
        Assert.True(output > humanOut * 1.05, $"対照：並存レシピの産出が小さい（全 {output}・人力 {humanOut}）");
        double jr = Territory.JobRoom(r, sim.World.Coef);
        double expect = heads * shortage / (output + shortage);
        Assert.True(Near(jr, expect, 1e-12), $"職の空き {jr}・期待 {expect}（人力だけの旧の形 {heads * shortage / (humanOut + shortage)}）");
        Assert.True(jr <= heads, $"職の空き {jr} が頭数 {heads} を超えた");
    }

    [Fact]
    public void T3_旗0では床と職の空きは今の式のまま()
    {
        var sim = Board(63, 0.0); var r = sim.World.Region;
        var human = Human(r); int lp = human.LaborPopIndex;
        double size = r.Pops[lp].Size;
        double machineOut = OpenLabor(r, lp).Where(p => p.RecipeName.Length > 0).Sum(p => p.Output);
        Assert.True(machineOut > 0, "対照：旗 0 の盤面で並存レシピの産出が 0");
        const double shortage = 5.0;
        r.Markets[Catalog.LaborId].LastShortage = shortage;
        var humans = r.Producers.Where(p => p.GoodId == Catalog.LaborId && !p.Bankrupt && EconomyStep.IsHumanLaborSupply(p)).ToList();
        double hHeads = humans.Sum(p => r.Pops[p.LaborPopIndex].Size), hOut = humans.Sum(p => p.Output);
        Assert.True(Near(Territory.JobRoom(r, sim.World.Coef), hHeads * shortage / (hOut + shortage), 1e-12), "旗 0 の職の空きが今の式（人力だけ）と違う");
        double basket = MinimumWageFloor.BasketPerPerson(r, Law);
        double cap = humans.Where(p => p.LaborPopIndex == lp).Sum(p => p.Capacity);
        Assert.True(Near(MinimumWageFloor.PerUnit(r, Catalog.LaborId, Law), basket * size / cap, 1e-12), "旗 0 の床が今の式（籠×人数÷人力の能力）と違う");
    }

    [Fact]
    public void T4_AIの縛りの広がりは床と同じ頭数と能力を読む()
    {
        var sim = Board(64, 1.0); var w = sim.World; var r = w.Region;
        var human = Human(r);
        double cap = MinimumWageFloor.LaborSupply(r, Catalog.LaborId, out int lp, out double heads);
        double f = MinimumWageFloor.PerUnit(r, Catalog.LaborId, Law);
        Assert.True(f > 0 && heads > 0 && cap > 0, "盤面の前提：床・頭数・能力が正");
        Assert.True(heads < r.Pops[lp].Size * 0.5, $"対照：配りで人力の頭数が人数の半分未満 {heads}・{r.Pops[lp].Size}");
        foreach (var o in w.Regions) if (o != r && Catalog.LaborId < o.Markets.Length) o.Markets[Catalog.LaborId].Price = 1e9;   // 他の州は縛らない値段
        r.Markets[Catalog.LaborId].Price = 1.01 * f;
        var h = MinimumWageFloor.ReadHomeLabor(w);
        int i = Array.IndexOf(h.Regions, r);
        Assert.True(i >= 0 && i < h.N, "盤面の前提：本国の州として読まれる");
        Assert.Equal(cap, h.Cap[i]); Assert.Equal(heads, h.Heads[i]);
        double total = 0; for (int k = 0; k < h.N; k++) total += h.Cap[k];
        Assert.True(h.Cap[i] > 0 && total > 0, "盤面の前提：能力が正");
        Assert.Equal(h.Cap[i] / total, MinimumWageFloor.BindShare(h, Law), 12);   // 値段＝床の 1.01 倍＝この州だけ縛る
        r.Markets[Catalog.LaborId].Price = 1.2 * f;
        var h2 = MinimumWageFloor.ReadHomeLabor(w);
        Assert.Equal(0.0, MinimumWageFloor.BindShare(h2, Law), 12);   // 1.2 倍＝縛らない（旧の形の床は N 倍＝縛る）
    }
}
