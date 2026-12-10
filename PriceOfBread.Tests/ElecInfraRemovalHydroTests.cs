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
    public void G1_送電網と電化インフラは財の表に無く番号は0から欠けずソーダ灰は90で建造物は104()
    {
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "送電網");
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "電化インフラ");
        Assert.Equal(128, Catalog.Goods.Length);
        Assert.Equal(Enumerable.Range(0, 128), Catalog.Goods.Select(g => g.Id));
        Assert.Equal(90, Catalog.SodaAshId);
        Assert.Equal(104, Catalog.BuildingId);
        Assert.Equal(90, Array.FindIndex(Catalog.Goods, g => g.Name == "ソーダ灰"));
        Assert.Equal(104, Array.FindIndex(Catalog.Goods, g => g.Name == "建造物"));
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

    [Fact]
    public void G4_火力3本の燃料は同じ比0_467で縮め順は変えない()
    {
        double coal = Catalog.Goods[Catalog.ElectricityId].Inputs.Single(i => i.GoodId == Catalog.CoalId).QtyPerOutput;
        double turbine = new Coefficients().SteamTurbineCoalInput;
        var w = new Simulation(NationConfig.Britain().ToScenario(1), new NullAgent()).World;
        double oil = w.Regions.SelectMany(r => r.Producers).First(p => p.GoodId == Catalog.ElectricityId && p.RecipeName == "石油火力").Inputs.Single(i => i.GoodId == Catalog.CrudeOilId).QtyPerOutput;
        Assert.Equal(0.42, coal);
        Assert.Equal(0.28, turbine);
        Assert.Equal(0.28, oil);
        Assert.Equal(0.42 / 0.9, coal / 0.9, 9);
        Assert.Equal(0.42 / 0.9, turbine / 0.6, 9);
        Assert.Equal(0.42 / 0.9, oil / 0.6, 9);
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
