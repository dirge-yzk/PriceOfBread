using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1565) S2a の器：労働の量を財ごとの口 LaborPerOutputOf・FarmLaborPerOutputOf へ、主食 5 財に Nutrition 1.0（腹の口）。
/// 世界は変わらない（全ての財で今の値・×1.0）＝口が財ごとに引かれることと、飢えの台帳が腹で足されることを単体で示す。</summary>
public class LaborPerOutputOfTests
{
    [Fact]
    public void T1_全ての財で口は今の値()
    {
        Assert.True(Catalog.Goods.Length > 100);
        foreach (var g in Catalog.Goods)
        {
            Assert.Equal(0.5, Catalog.LaborPerOutputOf(g.Id));
            Assert.Equal(0.4, Catalog.FarmLaborPerOutputOf(g.Id));
        }
    }

    [Fact]
    public void T2_参照の値の表はレシピから独立に組んだ値と一致する()
    {
        // 独立の写し：労働の量をリテラルで持ち、財の表（投入・段）だけから緩和を回す
        var rp = new double[Catalog.Goods.Length];
        foreach (var g in Catalog.Goods)
            rp[g.Id] = g.Tier == GoodTier.Service ? Catalog.ServiceRefPrice(g.Id)
                     : g.Inputs.Length == 0 ? Catalog.RgoVa + 0.4 * Catalog.ServiceRefPrice(Catalog.FarmLaborId)
                     : Catalog.FactoryVa;
        for (int iter = 0; iter < 24; iter++)
            foreach (var g in Catalog.Goods)
            {
                if (g.Tier == GoodTier.Service || g.Inputs.Length == 0) continue;
                double c = Catalog.FactoryVa + 0.5 * Catalog.ServiceRefPrice(Catalog.LaborId) + Catalog.AdvLaborPerOutput(g.Id) * Catalog.ServiceRefPrice(Catalog.AdvLaborId);
                foreach (var inp in g.Inputs) if (inp.GoodId >= 0 && inp.GoodId < rp.Length) c += inp.QtyPerOutput * rp[inp.GoodId];
                rp[g.Id] = c;
            }
        int checkedN = 0;
        foreach (var g in Catalog.Goods) { Assert.Equal(rp[g.Id], Catalog.RefPrices[g.Id], 12); checkedN++; }
        Assert.True(checkedN > 100);
    }

    [Fact]
    public void T2b_組み立てたレシピの労働の投入は財ごとの口の値()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(41), new NullAgent());
        int labor = 0, exact = 0;   // 兵器の段（ToWeaponStrength＝小銃・大砲）は投入を k で割る＝口の値以下・それ以外は口の値と完全に一致（(1569) 0 の⑲：口より小さいリテラルへの迂回も赤）
        static bool Weapon(int g) => g == Catalog.RifleId || g == Catalog.ArtilleryId;
        foreach (var p in sim.World.Region.Producers)
            foreach (var inp in p.Inputs)
            {
                if (inp.GoodId == Catalog.LaborId) { if (inp.QtyPerOutput == Catalog.LaborPerOutputOf(p.GoodId)) exact++; else Assert.True(Weapon(p.GoodId), $"口と違う労働の投入：{p.GoodId} {p.RecipeName} {inp.QtyPerOutput}"); Assert.True(inp.QtyPerOutput > 0 && inp.QtyPerOutput <= Catalog.LaborPerOutputOf(p.GoodId), $"{p.GoodId} {p.RecipeName} {inp.QtyPerOutput}"); labor++; }
                if (inp.GoodId == Catalog.FarmLaborId) { Assert.True(inp.QtyPerOutput == Catalog.FarmLaborPerOutputOf(p.GoodId) || Weapon(p.GoodId), $"口と違う農の労働の投入：{p.GoodId} {p.RecipeName} {inp.QtyPerOutput}"); Assert.True(inp.QtyPerOutput > 0 && inp.QtyPerOutput <= Catalog.FarmLaborPerOutputOf(p.GoodId), $"{p.GoodId} {p.RecipeName} {inp.QtyPerOutput}"); labor++; }
            }
        Assert.True(exact > 40, $"口の値と一致する労働の投入が少ない：{exact}");
        Assert.True(labor > 50, $"調べた労働の投入が少ない：{labor}");
    }

    [Fact]
    public void T3_飢えの台帳は財の腹で足される()
    {
        static (double need, double met) Probe(double nutrition)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(41), new NullAgent());
            sim.Run(20);
            var r = sim.World.Region;
            foreach (var g in r.Goods) if (g.Tier == GoodTier.Staple) g.Nutrition = nutrition;
            EconomyStep.Run(r, sim.World.Coef);
            double n = 0, m = 0;
            foreach (var p in r.Pops) { n += p.FoodNeed; m += p.FoodMet; }
            return (n, m);
        }
        var one = Probe(1.0); var two = Probe(2.0); var half = Probe(0.5);
        Assert.True(one.need > 0 && one.met > 0);
        Assert.Equal(one.need * 2.0, two.need);
        Assert.Equal(one.need * 0.5, half.need);
        Assert.True(half.met < one.met && one.met < two.met, "充足は腹の大きさの順（繰り越しは非線形＝厳密な倍率は需要の側だけ）");
    }

    [Fact]
    public void 番人_主食5財のNutritionは全て正()
    {
        int n = 0;
        foreach (var g in Catalog.Goods) if (g.Tier == GoodTier.Staple) { Assert.True(g.Nutrition > 0, g.Name); n++; }
        Assert.Equal(5, n);
    }

    [Fact]
    public void 番人_SimCoreで労働の量の生の定数を直に読む行は0()
    {
        var root = GoodIdGuardTests.RepoRoot();
        var rx = new Regex(@"(?<![A-Za-z])(?:Catalog\.)?(?:Farm)?LaborPerOutput\b(?!Of)"
            + @"|new\s+Input\(\s*(?:Catalog\.)?(?:Farm)?LaborId\s*,(?>\s*)(?!(?:Catalog\.)?(?:Farm)?LaborPerOutputOf\()"   // (1569) 0 の⑲：Input の労働の量が口を通らない
            + @"|(?<![A-Za-z])(?:Catalog\.)?(?:Farm)?LaborId\s*,\s*[-+]?\.?\d");                                        // (1569) 0 の⑲：労働の財の番号の直後の数字のリテラル（組やタプルの迂回）
        int files = 0; var hits = new System.Collections.Generic.List<string>();
        foreach (var f in Directory.EnumerateFiles(Path.Combine(root, "PriceOfBread.SimCore"), "*.cs", SearchOption.AllDirectories))
        {
            if (f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) || f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
            files++;
            var lines = File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++)
            {
                var code = lines[i]; int c = code.IndexOf("//"); if (c >= 0) code = code[..c];
                if (rx.IsMatch(code)) hits.Add($"{Path.GetFileName(f)}:{i + 1}");
            }
        }
        Assert.True(files > 20);
        Assert.Empty(hits);
    }
}
