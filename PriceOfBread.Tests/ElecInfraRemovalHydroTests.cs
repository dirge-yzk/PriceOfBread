using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1789) c235el 送電網と電化インフラを消す・火力 3 本の燃料を約 0.47 倍・州の水力の素の量（台帳 A070・上書き 17 の列 ②）の門 G1〜G5。
/// 事前登録 measurements/m1789_20261211_prereg_el.txt §4。期待値は試験に手で書く（Catalog や式から作らない＝同語反復にしない）。
/// 突然変異：μ1 η を 1 に戻す→G3・μ2 発見の行〈ガス灯〉を消す→G2・μ3 番号を詰めない→G1・μ4 衛生に電化の代わりの項を戻す→G5（measurements/m1789_20261211_mut_el.txt）。</summary>
public class ElecInfraRemovalHydroTests
{
    [Fact]
    public void G1_送電網と電化インフラは財の表に無く番号は0から欠けずソーダ灰は88で建造物は102()
    {
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "送電網");
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "電化インフラ");
        Assert.Equal(122, Catalog.Goods.Length);   // fx/tin 錫鉱を消して 122・(2001) c288sk ビールと蒸留酒を酒へ畳んで 123・(1873) c258dg クロムとダイナマイトを消して 124
        Assert.Equal(Enumerable.Range(0, 122), Catalog.Goods.Select(g => g.Id));
        Assert.Equal(88, Catalog.SodaAshId);
        Assert.Equal(102, Catalog.BuildingId);
        Assert.Equal(88, Array.FindIndex(Catalog.Goods, g => g.Name == "ソーダ灰"));
        Assert.Equal(102, Array.FindIndex(Catalog.Goods, g => g.Name == "建造物"));
        Assert.DoesNotContain(Catalog.Discoveries, d => d.Name == "送電網");
    }

    /// <summary>門のある作り手（手で書いた表）が、世界の全ての州で発見の行を引けている（−1＝門が最初から開きっぱなし、にならない）。</summary>
    [Fact]
    public void G2_門のある作り手は全ての州で発見の行を引ける()
    {
        (int Good, string Recipe)[] gated =
        [
            (Catalog.ElectricityId, ""), (Catalog.ElectricityId, "水力発電"), (Catalog.ElectricityId, "蒸気タービン"), (Catalog.ElectricityId, "石油火力"),
            (Catalog.LaborId, "電動"), (Catalog.LaborId, "蒸気機関"), (Catalog.GasId, ""),
        ];
        var w = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;
        int seen = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
                if (gated.Contains((p.GoodId, p.RecipeName)))
                {
                    seen++;
                    Assert.True(p.DiscoveryRow >= 0, $"{r.Name} の {Catalog.Goods[p.GoodId].Name}〈{p.RecipeName}〉の発見の行が −1（門が開きっぱなし）");
                }
        Assert.True(seen >= gated.Length, $"対照：門のある作り手を {seen} 本しか見ていない");
    }

    [Fact]
    public void G3_水の効きはHが0で0Hが大きいと1に寄り引く量が増えると下がり閉じた式と一致する()
    {
        // 閉じた式（手で書く）：η＝H÷(H＋E＋D_w)
        Assert.Equal(0.0, Region.HydroEtaOf(0.0, 3.0, 5.0));
        Assert.Equal(0.0, Region.HydroEtaOf(0.0, 0.0, 0.0));
        Assert.True(Region.HydroEtaOf(1e9, 1.0, 1.0) > 1.0 - 1e-8);
        Assert.Equal(10.0 / 18.0, Region.HydroEtaOf(10.0, 3.0, 5.0), 15);
        Assert.True(Region.HydroEtaOf(10.0, 3.0, 6.0) < Region.HydroEtaOf(10.0, 3.0, 5.0));
        Assert.True(Region.HydroEtaOf(10.0, 4.0, 5.0) < Region.HydroEtaOf(10.0, 3.0, 5.0));
        // 州の盤面：水車の産出 140（席 2）・水力発電の産出 35（÷0.25÷70＝席 2）・H＝7.5 MW（席 10）→ η＝10÷14
        var r = new Region { Name = "試験", HydroPotential = 7.5 };
        r.Producers = [
            new Producer { GoodId = Catalog.LaborId, RecipeName = "水車", Output = 140 },
            new Producer { GoodId = Catalog.ElectricityId, RecipeName = "水力発電", Output = 35 },
            new Producer { GoodId = Catalog.LaborId, RecipeName = "畜力", Output = 1000 },   // 水を引かない作り手は数えない
        ];
        Assert.Equal(10.0 / 14.0, r.HydroEta(), 12);
        r.HydroPotential = 0;
        Assert.Equal(0.0, r.HydroEta());
    }

    /// <summary>能力の式が η を掛けている：全ての州の H を 0 にすると、起きている水車と水力発電の能力が 0。対照＝H を大きくした同じ世界では水車の能力が正（起きていて能力を数えた）。</summary>
    [Fact]
    public void G3b_Hが0の州では水車と水力発電の能力が0()
    {
        static Simulation Run(double mw)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent());
            foreach (var r in sim.World.Regions) r.HydroPotential = mw;
            sim.StepQuarter();
            return sim;
        }
        var big = Run(1e12);
        double bigCap = big.World.Regions.SelectMany(r => r.Producers).Where(p => p.GoodId == Catalog.LaborId && p.RecipeName == "水車").Sum(p => p.Capacity);
        Assert.True(bigCap > 0, "対照：H を大きくした世界で水車の能力が 0（能力を数えていない）");
        var zero = Run(0);
        foreach (var r in zero.World.Regions)
            foreach (var p in r.Producers)
                if ((p.GoodId == Catalog.LaborId && p.RecipeName == "水車") || (p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電"))
                    Assert.True(p.Capacity == 0.0, $"{r.Name} の〈{p.RecipeName}〉の能力 {p.Capacity}（H＝0 なのに正）");
    }

    /// <summary>追記 §11（腕の前の反証役の中 1）：頭数の配りの和は水車の項に η を掛けて数える。η＝0 の配りは、水車を数えない配り（同じ州で水車を倒産にして η＝1 で数えた値）とビットで一致し、
    /// 水車の採算と充足が正で和が 1 を超える州では η＝1 の配りより大きい（他の作り手が水車の分の頭数を取る）。対照＝そういう州を 1 つ以上見た。</summary>
    [Fact]
    public void G3c_頭数の配りは水車の項にηを掛けて数える()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent());
        sim.StepQuarter();
        var w = sim.World;
        int strict = 0, seen = 0;
        foreach (var r in w.Regions)
        {
            var gate = Enumerable.Repeat(1.0, r.Producers.Count).ToArray();
            var dorm = new byte[r.Producers.Count];
            foreach (var ww in r.Producers.Where(p => p.GoodId == Catalog.LaborId && p.RecipeName == "水車" && !p.Bankrupt).ToList())
            {
                int lp = ww.LaborPopIndex;
                double s1 = EconomyStep.LaborHeadsShare(r, w.Coef, w, lp, gate, dorm, 1.0);
                double s0 = EconomyStep.LaborHeadsShare(r, w.Coef, w, lp, gate, dorm, 0.0);
                double sHalf = EconomyStep.LaborHeadsShare(r, w.Coef, w, lp, gate, dorm, 0.5);
                ww.Bankrupt = true;
                double sOut = EconomyStep.LaborHeadsShare(r, w.Coef, w, lp, gate, dorm, 1.0);
                ww.Bankrupt = false;
                seen++;
                Assert.Equal(sOut, s0);
                Assert.True(s0 >= sHalf && sHalf >= s1, $"{r.Name}：η を下げると配りが減った（{s0} {sHalf} {s1}）");
                if (s0 > s1) strict++;
            }
        }
        Assert.True(seen > 0, "対照：水車の作り手を見ていない");
        Assert.True(strict > 0, $"対照：水車の項が和を動かす州が無い（見た {seen}）");
    }

    /// <summary>追記 §11（腕の前の反証役の中 1）：H＝0 の州の 1 か月（全ての労働力の作り手が採算の乗数 1・充足 1 の盤面＝LaborRecipeHeadsShareTests.T1 と同じ）で、
    /// 水車は頭数も能力も 0、他の門の開いた作り手は人数を (N−1) で等分し、頭数の和は人数（湧かず消えない）。手の算術：η＝0（H＝0）。</summary>
    [Fact]
    public void G3d_Hが0の州で水車は頭数を取らず他の作り手が人数を分ける()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(61UL), new NullAgent());
        sim.Run(1);
        var w = sim.World; var r = w.Region;
        for (int i = 0; i < w.Discovered.Length; i++) w.Discovered[i] = true;
        w.CostPriceLevel = 1.0;
        r.HydroPotential = 0.0;
        foreach (var p in r.Producers) if (p.GoodId == Catalog.LaborId) p.LastInputFill = 1.0;
        foreach (var g in new[] { Catalog.CoalId, Catalog.ElectricityId, Catalog.SteamEngineId, Catalog.HorseId }) r.Markets[g].Price = 1e-4;
        r.Markets[Catalog.LaborId].Price = 100.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var water = r.Producers.First(p => p.GoodId == Catalog.LaborId && p.RecipeName == "水車");
        int lp = water.LaborPopIndex;
        var open = r.Producers.Where(p => p.GoodId == Catalog.LaborId && !p.Bankrupt && p.LaborPopIndex == lp && Discovery.Gate(r, p) > 0).ToList();
        int n = open.Count;
        double size = r.Pops[lp].Size;
        Assert.True(n >= 3 && open.Contains(water), $"対照：門の開いた労働力の作り手 {n}・水車を含む {open.Contains(water)}");
        Assert.Equal(0.0, water.HeadsLastMonth);
        Assert.Equal(0.0, water.Capacity);
        foreach (var p in open.Where(p => p != water))
            Assert.True(Math.Abs(p.HeadsLastMonth - size / (n - 1)) <= 1e-9 * size, $"[{p.RecipeName}]：頭数 {p.HeadsLastMonth}・手の算術 {size / (n - 1)}（{n} 作り手）");
        double sum = open.Sum(p => p.HeadsLastMonth);
        Assert.True(Math.Abs(sum - size) <= 1e-9 * size, $"頭数の和 {sum}・人数 {size}");
    }

    /// <summary>追記 §11（腕の前の反証役の高）：州の名になりうる places の全ての行（state・colony・target＝植民地を取ると州になる）に hydro が正で置いてある。
    /// 対照＝target の行を 13 以上見た（手で数えた行の数）。</summary>
    [Fact]
    public void G6_州になりうる全ての地名に水力の素の量がある()
    {
        var rows = Places.All.Where(p => p.Kind is "state" or "colony" or "target").ToList();
        Assert.True(rows.Count(p => p.Kind == "target") >= 13, "対照：target の行が 13 未満");
        Assert.True(rows.Count >= 344, $"対照：地名の行 {rows.Count}（344 未満）");
        foreach (var p in rows) Assert.True(p.Hydro > 0, $"{p.Name}（{p.Kind}）の hydro が 0");
    }

    [Fact]
    public void G4_火力3本の燃料は組Eの刻みで順は変えない()
    {
        double coal = Catalog.Goods[Catalog.ElectricityId].Inputs.Single(i => i.GoodId == Catalog.CoalId).QtyPerOutput;
        double turbine = new Coefficients().SteamTurbineCoalInput;
        var w = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;
        double oil = w.Regions.SelectMany(r => r.Producers).First(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "石油火力").Inputs.Single(i => i.GoodId == Catalog.CrudeOilId).QtyPerOutput;
        // (2144) c324rs 作り方の量の 0.25 刻み・組 E（設計 root1221_recipestep.md 問い 4 の推奨）：石炭火力 0.42→0.5・タービン 0.28→0.25・石油火力 0.28→0.25＝燃料の比 1.5→2.0
        //   （旧の〈同じ比 0.467 で縮めた〉3 行は費用中立の換算の形＝消した。石炭火力＞タービン＝石油の順は残す）
        Assert.Equal(0.5, coal);
        Assert.Equal(0.25, turbine);
        Assert.Equal(0.25, oil);
        Assert.Equal(2.0, coal / turbine, 9);
        Assert.True(coal > turbine && turbine == oil);
    }

    [Fact]
    public void G5_衛生は上下水道と石鹸だけを読む()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;
        var c = w.Coef; var r = w.Region;
        int n = 0;
        foreach (var (inf, soap) in new[] { (0.1, 0.2), (0.3, 0.0), (0.0, 0.5) })
            foreach (double other in new[] { 0.0, 0.5, 1.0 })
            {
                r.InfraFill = inf; r.SoapFill = soap;
                r.HousingFill = other; r.HydroPotential = 1000 * other;   // 他の州の欄を動かしても衛生は変わらない
                double want = inf + c.SoapSanitationWeight * soap;
                Assert.Equal(Math.Min(1.0, want), r.Sanitation(c));
                n++;
            }
        Assert.Equal(9, n);
    }
}
