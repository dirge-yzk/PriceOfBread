using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1565) S2a の器：労働の量を財ごとの口 LaborPerOutputOf・FarmLaborPerOutputOf へ、主食 5 財に Nutrition 1.0（腹の口）。
/// (1569) S2a のデータ：粉ひき 0.05・パン焼き 0.25・挽きの歩留まり（小麦粉 1 に麦 1.3・(2161) c330r2 で 1.25）・米の農の労働 0.88（腹は 1.0 のまま）。(2247) c348al 作物 0.75・米 1.75・加工肉 2.25・干物 1.5・鉱物 13 財 0.4（measurements/m2247_20261224_prereg_al.txt）。
/// 期待値は手書き（measurements/m1569_20261203_prereg_s2.txt の表・紙の台本 scripts/instruments/c177s2/refprice_paper.py で goods.json から独立に組んだ値）＝Catalog の式を写さない。</summary>
public class LaborPerOutputOfTests
{
    [Fact]
    public void T1_口の値は手書きの表の値()
    {
        Assert.True(Catalog.Goods.Length > 100);
        int named = 0;
        foreach (var g in Catalog.Goods)
        {
            double labor = g.Name switch { "小麦粉" => 0.05, "パン" => 0.25, "加工肉" => 2.25, "干物" => 1.5, _ => 0.5 };   // 加工の労働（(2247) c348al 加工肉 2.0→2.25・干物 1.3→1.5）
            double farm = Mineral13.Contains(g.Name) ? 0.4 : g.Name switch { "米" => 1.75, "加工肉" => 2.25, "干物" => 1.5, _ => 0.75 };   // (2247) c348al 作物 0.75・米 1.75・鉱物 0.4（家内工業の行が読む農の口も同じ値）
            if (g.Name is "小麦粉" or "パン" or "米" or "加工肉" or "干物") named++;
            Assert.Equal(labor, Catalog.LaborPerOutputOf(g.Id));
            Assert.Equal(farm, Catalog.FarmLaborPerOutputOf(g.Id));
        }
        Assert.Equal(5, named);
    }

    /// <summary>(2247) c348al 鉱物の 13 財（手書き＝Catalog.IsMineral を写さない）。</summary>
    static readonly System.Collections.Generic.HashSet<string> Mineral13 = ["鉄鉱石", "石炭", "銅鉱", "鉛鉱", "金", "硫黄", "石灰石", "珪砂", "粘土", "原油", "錫鉱", "硝石", "銀"];

    [Fact]
    public void T5_鉱物の財は0_4でそれ以外は0_75()
    {
        // (2247) c348al 事前登録 measurements/m2247_20261224_prereg_al.txt 4. U1（枝 c328al の T5）：口の表（手書き）と、盤面（仏の州）の作り手が実際に買う農業労働の量
        int minerals = 0, house7 = 0, rest = 0;
        string[] home7 = ["衣料", "家具", "酒", "チーズ", "革製品", "製材", "紙"];
        foreach (var g in Catalog.Goods)
        {
            double expect = Mineral13.Contains(g.Name) ? 0.4 : g.Name switch { "米" => 1.75, "加工肉" => 2.25, "干物" => 1.5, _ => 0.75 };
            Assert.True(Catalog.FarmLaborPerOutputOf(g.Id) == expect, $"{g.Name}：農の口 {Catalog.FarmLaborPerOutputOf(g.Id)}（手書き {expect}）");
            if (Mineral13.Contains(g.Name)) minerals++;
            else if (System.Array.IndexOf(home7, g.Name) >= 0) house7++;
            else if (g.Inputs.Length == 0 && g.Tier != GoodTier.Service && g.Name != "米") rest++;
        }
        Assert.Equal(13, minerals);
        Assert.Equal(7, house7);
        Assert.True(rest >= 20, $"投入の無い鉱物でない財が少ない：{rest}");
        var w = new Simulation(NationConfig.France().ToScenario(41, sharedWorld: true), new NullAgent()).World;
        double Farm(Producer p) => p.Inputs.Where(i => i.GoodId == Catalog.FarmLaborId).Sum(i => i.QtyPerOutput);
        int wheat = 0, ore = 0, cloth = 0, fish = 0, meat = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                if (p.IsRgo && p.GoodId == Catalog.WheatId) { Assert.Equal(0.75, Farm(p)); wheat++; }
                if (p.IsRgo && p.GoodId == Catalog.IronOreId) { Assert.Equal(0.4, Farm(p)); ore++; }
                if (p.RecipeName == "家内工業" && p.GoodId == Catalog.ClothingId) { Assert.Equal(0.75, Farm(p)); cloth++; }
                if (p.RecipeName == "家内工業" && p.GoodId == Catalog.DriedFishId) { Assert.Equal(1.5, Farm(p)); fish++; }
                if (p.RecipeName == "家内工業" && p.GoodId == Catalog.PreservedMeatId) { Assert.Equal(2.25, Farm(p)); meat++; }
            }
        Assert.True(wheat > 0 && ore > 0 && cloth > 0 && fish > 0 && meat > 0, $"前提が崩れた：麦 {wheat}・鉄鉱石 {ore}・衣料 {cloth}・干物 {fish}・加工肉 {meat}");
    }

    [Fact]
    public void T6_自給の要る労働は作物の手間と変換の手間の手の式()
    {
        // (2247) c348al 事前登録 4. U2（枝 c328al の T6）：開幕の州を試験の中で置き（収穫 0.8＝ĥ＜1・土地の逓減なし）、EconomyStep.Run を 1 回回して作業の欄の L*（SsL）を読む。
        // 期待＝Σ N_j′×(q_j＋c_j×ĥ)・q は手書き（パン＝麦 1.25×0.75・米 1.75・野菜・ジャガイモ・トウモロコシ 0.75）・c はパン 0.25＋0.05×1.0＝0.30（他 0）＝Catalog の口を呼ばない。
        var q = new System.Collections.Generic.Dictionary<int, double> { [Catalog.BreadId] = 1.25 * 0.75, [Catalog.RiceId] = 1.75, [Catalog.VegetableId] = 0.75, [Catalog.PotatoId] = 0.75, [Catalog.MaizeId] = 0.75 };
        var cv = new System.Collections.Generic.Dictionary<int, double> { [Catalog.BreadId] = 0.25 + 0.05 * 1.0 };
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        int breadBoards = 0, riceBoards = 0;
        foreach (var cfg in new[] { NationConfig.Britain(), NationConfig.Japan() })
        {
            var w = new Simulation(cfg.ToScenario(41), new NullAgent()).World;
            var r = w.Region;
            r.HarvestFactor = 0.8; r.WeatherBandFactor = 1.0;
            r.ArableLand = 1e9;
            foreach (var p in r.Pops) p.SetSavings(1e12);
            foreach (var g in q.Keys) { r.Markets[g].Price = Catalog.RefPrices[g]; r.Markets[g].Stock = 1e9; }
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var sc = typeof(EconomyStep).GetField("_scratch", all)!.GetValue(null)!;
            double F(string n) => (double)sc.GetType().GetField(n, all)!.GetValue(sc)!;
            var np = (double[])sc.GetType().GetField("SsNp", all)!.GetValue(sc)!;
            double hh = F("SsHh"), lStar = F("SsL");
            Assert.True(hh > 0 && hh < 1.0, $"前提：ĥ が 1 未満でない（{hh}）");
            double expect = 0;
            foreach (var (g, qj) in q) expect += np[g] * (qj + (cv.TryGetValue(g, out var c) ? c : 0.0) * hh);
            Assert.True(lStar > 0, "前提：要る労働が 0");
            Assert.True(System.Math.Abs(lStar - expect) <= 1e-9 * lStar, $"{cfg.Name}：L* {lStar:R}（手の式 {expect:R}）");
            if (np[Catalog.BreadId] > 0) breadBoards++;
            if (np[Catalog.RiceId] > 0) riceBoards++;
        }
        Assert.True(breadBoards >= 1 && riceBoards >= 1, $"前提が崩れた：パンの盤 {breadBoards}・米の盤 {riceBoards}");
    }

    [Fact]
    public void T2_参照の値は紙で組んだ手書きの値()
    {
        (string Name, double Ref)[] hand =
        [
            ("小麦粉", 0.994750),   // 0.06＋0.05×0.5＋0.02×0.8＋1.25×0.715（(2247) c348al 麦 0.54→0.715・旧 0.776）
            ("パン", 1.195750),     // 0.06＋0.25×0.5＋0.02×0.8＋1.0×0.99475（旧 0.977）
            ("加工肉", 2.5064375),  // 0.06＋2.25×0.5＋0.02×0.8＋0.5×1.93475＋0.25×0.99475＋0.125×0.715（(2247) c348al・紙の台本 c348al/refprice_paper_al.py・旧 2.108）
            ("米", 1.215000),       // 0.34＋1.75×0.5（(2247) c348al・旧 0.78）
            ("麦", 0.715000),       // 0.34＋0.75×0.5（(2247) c348al・旧 0.54）
            ("鉄鉱石", 0.540000),   // 対照（動かない）：0.34＋0.4×0.5
            ("肉", 1.934750),       // 0.06＋0.5×0.5＋0.02×0.8＋2.25×0.715（(2247) c348al・旧 1.541）
        ];
        foreach (var (name, rp) in hand)
        {
            var g = System.Array.Find(Catalog.Goods, d => d.Name == name);
            Assert.Equal(name, g.Name);
            Assert.True(System.Math.Abs(Catalog.RefPrices[g.Id] - rp) <= 1e-6, $"{name}：参照の値 {Catalog.RefPrices[g.Id]:F6}（手書き {rp:F6}）");
        }
    }

    [Fact]
    public void T4_パンの単位費用は麦の値の歩留まり倍と食の鎖の労働の和()
    {
        // 盤面を試験の中で置く：仏の州の小麦粉とパンの既定のレシピの生産者（電化 0）に、市場の値を 1 財だけ 1・他 0 で置き、InputCostPerUnit を読む
        var sim = new Simulation(NationConfig.France().ToScenario(41), new NullAgent());
        var r = sim.World.Region; var c = sim.World.Coef;
        var flour = r.Producers.First(p => p.GoodId == Catalog.FlourId && p.RecipeName.Length == 0);
        var bread = r.Producers.First(p => p.GoodId == Catalog.BreadId && p.RecipeName.Length == 0);
        void Board(int one) { foreach (var m in r.Markets) m.Price = 0; r.Markets[one].Price = 1.0; }
        // ① 麦の値だけ 1：小麦粉の費用＝麦の歩留まり 1.25・パンの費用÷麦の値＝1.25（(2161) c330r2 作り方の量の 0.25 刻みで 1.3→1.25）
        Board(Catalog.WheatId);
        double flourCost = EconomyStep.InputCostPerUnit(flour, r, r, c);
        Assert.Equal(1.25, flourCost, 12);
        foreach (var m in r.Markets) m.Price = 0; r.Markets[Catalog.FlourId].Price = flourCost;
        Assert.Equal(1.25, EconomyStep.InputCostPerUnit(bread, r, r, c) / 1.0, 12);
        // ② 労働の値だけ 1：パン 1 の食の鎖の労働＝パン焼き 0.25＋小麦粉 1×粉ひき 0.05＝0.30
        Board(Catalog.LaborId);
        double laborPerBread = EconomyStep.InputCostPerUnit(bread, r, r, c) + 1.0 * EconomyStep.InputCostPerUnit(flour, r, r, c);
        Assert.Equal(0.30, laborPerBread, 12);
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
