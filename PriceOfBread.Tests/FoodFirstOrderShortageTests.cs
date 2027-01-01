using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2430) c388sho 食の〈足りない量〉（Market.LastShortage）を、1 回目の注文から数える番人（事前登録 measurements/m2430_20270101_prereg_sho.txt）。
/// 旧の式＝需要の欄 LastDemand−在る量。需要の欄は 1 回目に家計へ届かなかった分を引いて記すので、パンが足りず芋で済んだ月のパンの足りない量が 0 と出た。
/// 期待は全て手の数（scripts/instruments/c388sho/paper_sho.py）。突然変異は同じフォルダの mut_sho.py。</summary>
public class FoodFirstOrderShortageTests
{
    readonly ITestOutputHelper _out;
    public FoodFirstOrderShortageTests(ITestOutputHelper o) => _out = o;

    const double Tol = 1e-9;
    static void Is(double want, double got, string what) => Assert.True(Math.Abs(want - got) <= Tol * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want:R}／実際 {got:R}");

    /// <summary>人 200 人（お金は余る）・食 2 財（パン 0 番と芋 1 番・1 人の必要 0.5 ずつ・同じ値段）＝1 回目の注文は 100 ずつ。baker＝倒産したパン屋を 1 つ置く（費用は値段の 100 倍＝採算の再開は立たない）。</summary>
    static Region Board(double bread, double potato, bool baker = false)
    {
        Good Food(int id, string name) => new() { Id = id, Name = name, Tier = GoodTier.Staple, BaseNeed = 0.5, RefPrice = 1.0, Elasticity = 0.3, Nutrition = 1.0 };
        var worker = new Pop { ClassId = 0, ClassName = "労働者", IsUrban = false, Size = 200, Savings = new MoneyStock(1e9) };
        var owner = new Pop { ClassId = 1, ClassName = "資本家", IsUrban = true, Size = 0, Savings = new MoneyStock(1e9) };
        var dead = new Producer { GoodId = 0, Productivity = 0.85, Output = 0, MarginalCost = 100.0, OwnerPopIndex = 1, LaborPopIndex = 0, Bankrupt = true, Scale = 0, BuiltScale = 0, DesiredOutput = 1.0, SmoothedMargin = -0.99 };
        return new Region
        {
            Id = 0, Goods = [Food(0, "パン"), Food(1, "芋")], Pops = [worker, owner], Producers = baker ? [dead] : [],
            Markets = [new Market { Price = 1.0, Stock = bread, TargetStock = 100 }, new Market { Price = 1.0, Stock = potato, TargetStock = 100 }],
        };
    }

    static Region Month(double bread, double potato, bool baker = false)
    {
        var r = Board(bread, potato, baker);
        EconomyStep.Run(r, new Coefficients());
        return r;
    }

    /// <summary>S1・S2・S4・S6・S7：1 回目の注文 100 ずつ。需要の欄と売れた量は着手前と同じ手の数＝足りない量だけが変わる。</summary>
    [Theory]
    [InlineData("S1 芋が厚い", 20, 1000, 80, 0, 20, 180, 20, 180)]
    [InlineData("S2 芋が 50 だけ余る", 20, 150, 80, 0, 50, 150, 20, 150)]
    [InlineData("S4 パンの棚が空", 0, 1000, 100, 0, 0, 200, 0, 200)]
    [InlineData("S6 どちらも余る", 150, 150, 0, 0, 100, 100, 100, 100)]
    [InlineData("S7 どちらも足りない", 20, 30, 80, 70, 100, 100, 20, 30)]
    public void S_食の足りない量は1回目の注文から数え_2度の注文を足さない(string name, double bread, double potato, double shBread, double shPotato, double demBread, double demPotato, double soldBread, double soldPotato)
    {
        var m = Month(bread, potato).Markets;
        Is(demBread, m[0].LastDemand, name + "：パンの需要の欄"); Is(demPotato, m[1].LastDemand, name + "：芋の需要の欄");
        Is(soldBread, m[0].LastSold, name + "：パンの売れた量"); Is(soldPotato, m[1].LastSold, name + "：芋の売れた量");
        Is(shBread, m[0].LastShortage, name + "：パンの足りない量"); Is(shPotato, m[1].LastShortage, name + "：芋の足りない量");
    }

    /// <summary>S3：棚が 1 回目の注文より多く、2 回目の注文がその残りを超えた時は、超えた分（関数の値。月を回す盤は S10）。</summary>
    [Fact]
    public void S3_足りない量の式の端()
    {
        double first = EconomyStep.ShortOf(0, 100, 120);
        Is(0, first, "1 回目 100・在る量 120"); Is(30, EconomyStep.ShortOf(first, 150, 120), "2 回目 50 を足した注文 150");
        Is(80, EconomyStep.ShortOf(80, 50, 20), "1 回目の 80 は 2 回目の 30 で小さくならない"); Is(0, EconomyStep.ShortOf(0, 0, 0), "注文 0");
        Assert.True(double.IsNaN(EconomyStep.ShortOf(0, 100, double.NaN)), "在る量が NaN なら NaN");
    }

    /// <summary>S10：2 回目の側が効く月。お金の有る 100 人と貯蓄 0 の 100 人・パンの棚 10・芋の棚 50＝1 回目の注文は有る人の 50 ずつ（芋はちょうど足りて棚が空）。
    /// 届かない残り 40 は〈1 回目に欲しくて届かなかった量〉の比（パン 40＋50・芋 0＋50）で記す＝芋の足りない量は 40×50÷140（1 回目の 0 より大きい）・パンは 1 回目の 40 のまま。</summary>
    [Fact]
    public void S10_2回目の注文が棚の残りを超えた分は足りない量に入る()
    {
        var r = Board(10, 50);
        r.Pops[0].Size = 100;
        r.Pops.Add(new Pop { ClassId = 0, ClassName = "労働者", IsUrban = false, Size = 100, Savings = new MoneyStock(0) });
        EconomyStep.Run(r, new Coefficients());
        var m = r.Markets;
        Is(10, m[0].LastSold, "パンの売れた量"); Is(50, m[1].LastSold, "芋の売れた量");
        Is(10 + 40.0 * 90 / 140, m[0].LastDemand, "パンの需要の欄"); Is(50 + 40.0 * 50 / 140, m[1].LastDemand, "芋の需要の欄");
        Is(40, m[0].LastShortage, "パンの足りない量"); Is(40.0 * 50 / 140, m[1].LastShortage, "芋の足りない量");
    }

    /// <summary>S5：食でない財は今までと同じ＝需要の欄がそのまま注文で、足りない量は注文−在庫。</summary>
    [Fact]
    public void S5_食でない財の足りない量は注文から在庫を引いた量()
    {
        static Market Cloth(double stock)
        {
            var r = Board(1000, 1000);
            r.Goods = [r.Goods[0], r.Goods[1], new Good { Id = 2, Name = "布", Tier = GoodTier.Daily, BaseNeed = 0.5, RefPrice = 1.0, Elasticity = 0.3 }];
            r.Markets = [r.Markets[0], r.Markets[1], new Market { Price = 1.0, Stock = stock, TargetStock = 100 }];
            EconomyStep.Run(r, new Coefficients());
            return r.Markets[2];
        }
        double d = Cloth(1e9).LastDemand;
        Assert.True(d > 1, $"前提：布の注文が立つ（{d}）");
        var m = Cloth(0.2 * d);
        Is(d, m.LastDemand, "布の需要の欄"); Is(0.8 * d, m.LastShortage, "布の足りない量"); Is(0.2 * d, m.LastSold, "布の売れた量");
    }

    /// <summary>S8：英の首都の 1 か月。食と労働力の外の全ての財で、足りない量＝max(0, 需要の欄−売れた量−残った在庫)（どれも公の欄・エンジンの式を呼ばない）。</summary>
    [Fact]
    public void S8_食と労働力の外の全ての財は需要の欄から在る量を引いた量()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        for (int k = 0; k < 3; k++) EconomyStep.Run(w.Region, w.Coef, 1.0, w.Bank, w);
        int seen = 0, shortN = 0; var bad = new List<string>();
        foreach (var g in w.Region.Goods)
        {
            if (g.Nutrition > 0 || g.Id == Catalog.LaborId) continue;
            var m = w.Region.Markets[g.Id];
            double want = Math.Max(0, m.LastDemand - m.LastSold - m.Stock);
            seen++; if (want > 1e-6) shortN++;
            if (!(Math.Abs(want - m.LastShortage) <= 1e-9 * Math.Max(1, m.LastDemand))) bad.Add($"{g.Name} 手の式 {want:R}／欄 {m.LastShortage:R}");
        }
        Assert.True(seen > 50 && shortN > 5, $"前提：財 {seen}・足りない財 {shortN}");
        Assert.True(bad.Count == 0, string.Join("・", bad));
    }

    /// <summary>S9：効率化の注文（作り手が道具や火薬を買い足す注文・棚の残りだけ配る）も足りない量に入る。効率化の材の棚と作り手を 0・値段をごく安く置いた英の首都の 1 か月で、
    /// 棚が 0 なので足りない量＝需要の欄の全部。効率化の注文の手の数＝Σ 作った量×1 単位あたりの量（公の欄と係数）以上。</summary>
    [Fact]
    public void S9_効率化の注文も足りない量に入る()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World; var r = w.Region;
        var eff = r.Producers.SelectMany(p => p.EffGoods).Where(g => g >= 0).ToHashSet();
        r.Producers.RemoveAll(p => eff.Contains(p.GoodId));
        foreach (int g in eff) { r.Markets[g].Stock = 0; r.Markets[g].Price = 1e-3; }
        double order = r.Producers.Where(p => p.EffGoods.Length > 0).Sum(p => p.Output) * w.Coef.EffPerOutput;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double sh = 0;
        foreach (int g in eff) { var m = r.Markets[g]; Is(m.LastDemand, m.LastShortage, r.Goods.First(x => x.Id == g).Name + "：棚 0 の月の足りない量＝需要の欄"); sh += m.LastShortage; }
        _out.WriteLine($"効率化の材 {eff.Count}・足りない量の和 {sh:R}・月の頭の産出から出した効率化の注文 {order:R}");
        Assert.True(order > 1e-3 && sh > 0, $"前提：効率化の注文 {order}・足りない量 {sh}");
    }

    /// <summary>R1・R2：1 回目にパンが足りず芋で済んだ月に、倒産したパン屋が再開する。棚が足りた月は倒産のまま。</summary>
    [Fact]
    public void R_パンが足りず芋で済んだ月に倒産したパン屋が再開し_足りた月は倒産のまま()
    {
        Assert.False(Month(20, 1000, baker: true).Producers[0].Bankrupt, "パンが 80 足りない月に、倒産したパン屋が再開しない");
        Assert.True(Month(150, 150, baker: true).Producers[0].Bankrupt, "パンの足りた月に、倒産したパン屋が再開した");
    }

    /// <summary>C の盤：英と仏。売り手 3 つの港の州はパンの棚が厚い。買い手の州は 1 か月を回し（パンの棚 bread・ほかの主食は厚い・パン屋なし）、その月が書いた足りない量だけをそのまま残して、
    /// 取引の欄を〈前の月に輸入が無い・高い値段〉に、需要の欄を 500、目標の在庫を 50 に置き直し、四半期の最初の清算を 1 回。見るのは行が起きて売り手を探す事だけ＝買う量は見ない（その月の需要の欄が 0 の行は、起きても〈必要なし〉で終わる）。返す物＝パンを買った買い手の番号と、買い手の足りない量。</summary>
    static (HashSet<int> Bought, double[] Short) Clear(int idle, int quarter, double bread)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        sim.Coef.ClearingIdleSearchQuarters = idle;
        int g = Catalog.BreadId; double wp = sim.Market.Price[g];
        int[] staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
        var core = sim.Nations.SelectMany(n => n.World.Regions.Where(r => r.Tier != RegionTier.Colonial).Select(r => (n.World, R: r))).ToList();
        var sellers = core.Where(x => x.R.IsPort).Take(3).Select(x => x.R).ToList();
        var buyers = core.Where(x => !sellers.Contains(x.R)).ToList();
        foreach (var (w, r) in buyers)
        {
            foreach (int s in staples) { r.Markets[s].Price = 1.0; r.Markets[s].Stock = s == g ? bread : 1e9; }
            r.Producers.RemoveAll(p => p.GoodId == g);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        }
        foreach (var n in sim.Nations)
        {
            n.World.Tariff = 0; n.World.ShipCapacity = 1e9; n.World.Year = 1800; n.World.Quarter = quarter;
            foreach (var r in n.World.Regions)
            {
                r.RailTrack = 1e9; r.LastTradePotential = 0; r.LastTradeThrottle = 1.0;
                var m = r.Markets[g]; m.LastExport = m.LastImport = m.PrevExport = m.PrevImport = 0; m.ClearFailLp = 0; m.ClearPartners = null;
                int si = sellers.IndexOf(r);
                if (si >= 0) { m.Price = (0.5 + 0.1 * si) * wp; m.Stock = 1e6; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 1e5; }
                else if (r.Tier != RegionTier.Colonial) { m.Price = 8.0 * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; }
                else { m.Price = wp; m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; }
            }
        }
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        return (Enumerable.Range(0, buyers.Count).Where(i => buyers[i].R.Markets[g].LastImport > 1e-9).ToHashSet(), buyers.Select(x => x.R.Markets[g].LastShortage).ToArray());
    }

    /// <summary>C1・C2：1 回目にパンが足りなかった州の行は、番でない四半期にも起きて売り手を探す（需要の欄と目標の在庫は置き直した盤）。足りた州の行は番の四半期だけ（4 四半期に 1 回）。</summary>
    [Fact]
    public void C_パンが足りなかった州は番でない四半期にも買い_足りた州の行は番の四半期だけ()
    {
        var all = Clear(1, 1, 0).Bought;
        Assert.True(all.Count >= 8, $"前提：間隔 1 で買う州が少ない（{all.Count}）");
        var turns = new int[1000];
        for (int q = 1; q <= 4; q++)
        {
            var (hungry, sh) = Clear(4, q, 0);
            Assert.True(all.All(i => sh[i] > 0), "前提でなく門：ほかの主食で済んだ月でも、パンの足りない量が立つ");
            Assert.True(hungry.SetEquals(all), $"四半期 {q}：パンが足りなかった州のうち {all.Count - hungry.Count} 州が探しに行かない");
            var (full, sf) = Clear(4, q, 1e9);
            Assert.True(all.All(i => sf[i] == 0), "前提：棚の厚い月は足りない量が 0");
            foreach (int i in full) turns[i]++;
        }
        foreach (int i in all) Assert.True(turns[i] == 1, $"足りた州 {i} の行が 4 四半期に {turns[i]} 回探した（1 回のはず）");
    }

    /// <summary>D1〜D4：財の値段の表の〈需要〉は注文＝食の財は売れた量＋不足（需要の欄が 0 の月〔棚が空で別の食で済んだ月〕も行が出る）・ほかの財は需要の欄のまま（D4＝国庫の買いの届かない分や投入の戻しで、売れた量＋不足と食い違う月）。問題の一覧の不足率＝不足÷需要。</summary>
    [Theory]
    [InlineData("D1 芋で済んだ月のパン", true, 20, 20, 80, 100, 0.8)]
    [InlineData("D2 パンの棚が空", true, 0, 0, 100, 100, 1.0)]
    [InlineData("D3 食でない財", false, 100, 20, 80, 100, 0.8)]
    [InlineData("D4 食でない財で売れた量＋不足が需要の欄より小さい", false, 100, 20, 50, 100, 0.5)]
    public void D_表の需要は注文で_問題の一覧の不足率はそれで割る(string name, bool food, double demand, double sold, double shortage, double order, double want)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia()], seed: 1789);
        var w = sim.Nations[0].World;
        var unavailable = ProductionDiag.UnavailableGoods(sim, w.Coef);
        int g = food ? Catalog.BreadId : Catalog.Goods.First(d => d.Tier == GoodTier.Daily && !(d.Nutrition > 0) && !unavailable[d.Id]).Id;
        foreach (var r in w.Regions) { var x = r.Markets[g]; x.LastDemand = x.LastSold = x.LastShortage = x.LastProduced = 0; }
        var m = w.Region.Markets[g]; m.LastDemand = demand; m.LastSold = sold; m.LastShortage = shortage;
        var table = MarketTables.Prices.Read(sim, w);
        var row = Assert.Single(table.Rows, r => r.Key == g.ToString());
        Is(order, ((NumberCell)row.Cells[table.Columns.ToList().FindIndex(c => c.Key == "demand")]!).Value, name + "：表の需要");
        var hit = ProblemScan.Scan(sim, w).Single(p => p.Kind == ProblemKind.GoodShortage && p.Key == "short|" + g);
        Is(want, hit.Size, name + "：不足率");
    }
}
