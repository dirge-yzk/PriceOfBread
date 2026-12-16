using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1750) c223se 動力の効きは労働力の並存レシピ（蒸気機関・電動）だけ＝工場の蒸気と電化の能力の倍・電化の省人・送電網を消した線の門（単体の機構の試験）。
/// 事前登録 measurements/m1750_20261210_prereg_se.txt。作者 11-11「ElecBoost は修正対象な気がする。電力→生産量は既にあるので二重計上として削除してもよいだろうか」・
/// 11-30「電化も大枠では労働力の置き替えと言えるだろうか。私は言えると考える」。盤面は試験の中で置く。
/// 突然変異（measurements/m1750_20261210_mut_se.txt）：μ1 能力に値段で決まる (1＋0.3) を戻す→T1・μ2 労働の投入×0.6→T2・μ3 PowerShare＝0→T4・
/// μ4 SteamBoost を係数へ戻す→T5・μ5 Region.GridCapacity を戻す→T5・μ6 InputCostPerUnit で電力を数えない→T3・μ7 投入の決済で売り手の売上を落とす→T6。</summary>
public class PowerByRecipeTests
{
    private static Simulation Board(int seed)
    {
        var sim = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        for (int i = 0; i < w.Discovered.Length; i++) w.Discovered[i] = true;   // 蒸気機関・電動機・発電の全てを解禁
        return sim;
    }

    /// <summary>値段を月の頭に置いて 1 か月ずつ回す（値段は月の中で動くので毎月置き直す）。</summary>
    private static void Months(Simulation sim, int months, double coalPrice, double elecPrice, double laborPrice = double.NaN)
    {
        var w = sim.World; var r = w.Region;
        for (int m = 0; m < months; m++)
        {
            r.Markets[Catalog.CoalId].Price = coalPrice;
            r.Markets[Catalog.ElectricityId].Price = elecPrice;
            if (!double.IsNaN(laborPrice)) r.Markets[Catalog.LaborId].Price = laborPrice;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        }
    }

    private static bool LaborFactory(Producer s) => s.BuysLabor && !s.IsRgo && !Catalog.IsLaborGood(s.GoodId) && s.Inputs.Count > 0 && s.Productivity > 0 && s.HeadsLastMonth > 0;

    [Fact]
    public void T1_蒸気機関を発見した州の工場の能力の倍は石炭と電力の値段で変わらない()
    {
        // 能力＝頭数×生産性×倍（席の道を閉じ・規模の経済の項を 0 にした盤面・補助の依存の項は (1820) c244sd で消した）＝試験が能力÷(頭数×生産性) で倍を読み、2 つの盤面で比べる。
        // 旧の規則は前の月の蒸気率と電化率（石炭と電力の値段で決まる）で倍が 1＋0.3×率 に動いた＝3 か月で盤面の差が出る。
        double[] Boosts(double coal, double elec)
        {
            var sim = Board(50);
            var c = sim.World.Coef; c.ScaleEconomyGain = 0;
            Months(sim, 2, coal, elec);
            var sc0 = sim.World.Region.Producers.Select(s => s.Scale).ToArray(); bool placed = sim.World.Region.SlotsPlaced;   // (1951) 席の道では能力＝（傷んだ後の）席×素の能力×倍＝月の頭の席で割って倍を読む
            Months(sim, 1, coal, elec);
            var ps = sim.World.Region.Producers;
            return ps.Select((s, i) => LaborFactory(s) ? (FactoryEquipment.Eligible(s) && placed ? (sc0[i] > 0 ? s.Capacity / sc0[i] : double.NaN) : s.Capacity / (s.HeadsLastMonth * s.Productivity)) : double.NaN).ToArray();
        }
        var cheap = Boosts(1e-4, 1e-4);
        var dear = Boosts(1e4, 1e4);
        Assert.Equal(cheap.Length, dear.Length);
        int compared = 0;
        for (int i = 0; i < cheap.Length; i++)
        {
            if (double.IsNaN(cheap[i]) || double.IsNaN(dear[i])) continue;
            Assert.True(Math.Abs(cheap[i] - dear[i]) <= 1e-12 * Math.Max(1.0, Math.Abs(dear[i])), $"生産者 {i}：倍 安い {cheap[i]}・高い {dear[i]}");
            compared++;
        }
        Assert.True(compared >= 1, "対照：比べた工場が 0");
    }

    [Fact]
    public void T2_労働を買う工場の投入の量は名前どおり()
    {
        var sim = Board(51);
        Months(sim, 3, 1e-4, 1e-4);
        var w = sim.World; var r = w.Region; var c = w.Coef;
        int seen = 0;
        foreach (var s in r.Producers)
        {
            if (!s.BuysLabor || !s.Inputs.Exists(i => i.GoodId == Catalog.LaborId)) continue;
            double hand = 0;
            foreach (var inp in s.Inputs) hand += r.Markets[inp.GoodId].Price * inp.QtyPerOutput;
            double eng = EconomyStep.InputCostPerUnit(s, r, r, c);
            Assert.True(Math.Abs(eng - hand) <= 1e-12 * Math.Max(1.0, Math.Abs(hand)), $"{Catalog.Goods[s.GoodId].Name}：投入費 エンジン {eng}・手 {hand}");
            var parts = ProductionDiag.ExplainCost(w, r, s);
            var lab = parts.Items.First(x => x.GoodId == Catalog.LaborId);
            double q = s.Inputs.First(i => i.GoodId == Catalog.LaborId).QtyPerOutput;
            Assert.Equal(q, lab.Qty);
            seen++;
        }
        Assert.True(seen >= 1, "対照：労働の投入を持つ工場が 0");
    }

    [Fact]
    public void T3_陽性の対照_電力が安いと電動のレシピが作りたい量を立て_高いと立てない()
    {
        double Elec(double elecPrice)
        {
            var sim = Board(52);
            Months(sim, 3, 1.0, elecPrice, laborPrice: 1.0);   // 労働力の値段 1.0 は全てのレシピが黒字になる盤面＝電動の作りたい量は電力の値段で 0 か正かに分かれる（人力より安くなる値は無い＝単位あたりの比べに生産性が入らない・事前登録の追記 2）
            return sim.World.Region.Producers.Where(p => p.GoodId == Catalog.LaborId && p.RecipeName == "電動").Sum(p => p.DesiredOutput);   // 採算の選び＝作りたい量（この盤面の州は電力の作り手が無く産出は配給 0 で 0）
        }
        double cheap = Elec(1e-4), dear = Elec(1e4);
        Assert.True(cheap > 0, $"電力が安いのに電動のレシピが作りたい量を立てない（{cheap}）");
        Assert.Equal(0.0, dear);
    }

    [Fact]
    public void T4_動力の割合は並存レシピの産出の割合で_労働の重みの機械の端に入る()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(53), new NullAgent());
        var r = sim.World.Region; var c = sim.World.Coef;
        double other = 0;
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.LaborId) continue;
            s.Output = s.RecipeName switch { "蒸気機関" => 3.0, "電動" => 1.0, "" => 6.0, "畜力" => 2.0, "水車" => 1.0, _ => 0.0 };
            if (s.RecipeName is not ("蒸気機関" or "電動")) other += s.Output;
        }
        Assert.Equal(9.0, other);   // 既定 6＋畜力 2＋水車 1（動力に数えない）
        Assert.Equal(4.0 / 13.0, EconomyStep.PowerShare(r), 12);   // (蒸気機関 3＋電動 1)÷全部 13＝手の算術・既定でないレシピを全て数える間違いなら 7÷13
        int wi = -1;
        foreach (var s in r.Producers) if (s.GoodId == Catalog.LaborId && s.RecipeName.Length == 0) { wi = s.LaborPopIndex; break; }
        Assert.True(wi >= 0, "盤面の前提：工員の POP");
        var pop = r.Pops[wi];
        double part = 0.5;
        Assert.True(EconomyStep.WeightedWork(pop, r, c, part, EconomyStep.PowerShare(r)) > EconomyStep.WeightedWork(pop, r, c, part, 0.0), "動力の割合が労働の重みに入らない");
    }

    [Fact]
    public void T5_消した名は係数と欄に無い()
    {
        string[] coefs = ["SteamBoost", "ElecBoost", "ElecLaborSave", "ElecPerOutput", "EnergyPerOutput", "GridBuildRate", "GridReplaceRate", "ElecInfraGridBoost"];
        var cf = typeof(Coefficients).GetFields().Select(f => f.Name).ToHashSet();
        foreach (var n in coefs) Assert.DoesNotContain(n, cf);
        var pf = typeof(Producer).GetFields().Select(f => f.Name).ToHashSet();
        Assert.DoesNotContain("ElecFill", pf); Assert.DoesNotContain("SteamFill", pf);
        var rf = typeof(Region).GetFields().Select(f => f.Name).ToHashSet();
        Assert.DoesNotContain("GridCapacity", rf); Assert.DoesNotContain("LastElecWant", rf);
        Assert.Contains("EffBoost", cf);   // 対照：残す係数は見える（反射が空回りしていない）
        Assert.Contains("EffFill", pf);
    }

    [Fact]
    public void T6_2国で4四半期_保存量Dが動かず人口と値段が有限()
    {
        static double D(World w) => w.BaseMoney.Value - w.CumulativeTradeFlow.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1750, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) for (int i = 0; i < n.World.Discovered.Length; i++) n.World.Discovered[i] = true;
        int n0 = sim.Nations.Count;
        var d0 = sim.Nations.Select(n => D(n.World)).ToArray();
        int moved = 0;
        for (int q = 0; q < 4; q++)
        {
            sim.StepQuarter();
            for (int i = 0; i < n0; i++)
            {
                var w = sim.Nations[i].World;
                double d = D(w);
                Assert.True(Math.Abs(d - d0[i]) <= 1e-4, $"{w.SelfPower?.Name}：保存量Dが動いた（{d0[i]:F6}→{d:F6}）");
                d0[i] = d;
                if (Math.Abs(w.BaseMoney.Value) > 0) moved++;
                double pop = 0;
                foreach (var r in w.Regions)
                {
                    foreach (var p in r.Pops) { Assert.True(double.IsFinite(p.Size) && p.Size >= 0, $"{r.Name}：人口 {p.Size}"); pop += p.Size; }
                    foreach (var m in r.Markets) Assert.True(double.IsFinite(m.Price), $"{r.Name}：値段 {m.Price}");
                }
                Assert.True(pop > 0, "人口が 0");
            }
        }
        Assert.True(moved >= n0, "対照：基礎貨幣が見えない");
    }
}
