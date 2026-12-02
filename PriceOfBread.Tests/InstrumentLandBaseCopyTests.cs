using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1531) 線 c171gw：計器の写しが土地税の基数を〈地代＋差分〉で読むことの番人（InstrumentsLandsale.cs:281・InstrumentsPopPref.cs:23・:47・InstrumentsSubst.cs:302）。
/// 事前登録 measurements/m1531_20261202_prereg_gw.txt の [3]。(1526) の突然変異 mu9b・mu10・mu10b・mu11 が緑のままだった穴を埋める。
/// 盤面は試験が置く（差分 <see cref="Pop.LandTaxBasisAdjPerMonth"/> を正にする）。期待は試験が置いた数から手で数える（Fiscal.LandTaxBase を呼ばない）。</summary>
[Collection("Instruments")]
public class InstrumentLandBaseCopyTests
{
    private const ulong Seed = 1531UL;
    private static string TempDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_gw_" + Guid.NewGuid().ToString("N"));
    private static void Reset() { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    private static void Drop(string dir) { try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }

    /// <summary>G1：公売の計器の写し（landsale の 2 つ目の基数）。英の 1 州・売り手の地代 100・差分 50・τ 0.1・金利 0.05・免税 0。
    /// 買い手の貯蓄と未払いは値段より大きい＝移る額は値段そのもの。手の値段＝12×(100−0.1×150)÷0.05＝20400（地代だけなら 21600）。</summary>
    [Fact]
    public void G1_公売の写しは地代に差分を足した基数で値段を出す()
    {
        string dir = TempDir();
        Instruments.Configure(dir, "*");
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: Seed) { DiplomacyFrozen = true };
        (double Actual, double Copy, double MaxRel) got;
        try
        {
            var w = sim.Nations[0].World;
            w.Coef.PrivilegeTaxDiscount = new Share(0);
            w.LandTax = 0.1; w.GovBondRatePerYear = new RatePerYear(0.05); w.SerfEmancipation = ReformLevel.Full;
            var r = w.Regions.First(x => x.Tier != RegionTier.Colonial && x.Pops.Count >= 4 && x.Producers.Count(p => p.IsRgo) >= 2);
            r.ClergyPopIndex = 2; r.InvestorPopIndex = 3;
            foreach (var p in r.Producers.Where(p => p.IsRgo)) { p.OwnerPopIndex = 0; p.LaborPopIndex = 1; p.LandShares = [0.7, 0.1, 0.15, 0.05]; }
            foreach (var p in r.Pops) { p.LandRentPerMonth = new MoneyPerMonth(0); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0); }
            r.Pops[0].LandRentPerMonth = new MoneyPerMonth(100);
            r.Pops[0].LandTaxBasisAdjPerMonth = new MoneyPerMonth(50);
            r.Pops[0].SetSavings(0); r.Pops[1].SetSavings(1e6); r.Pops[2].SetSavings(2e6); r.Pops[3].SetSavings(1e6);
            var pops = Fiscal.TaxScan.Of(w, w.Coef).Pops;
            Instruments.LandsaleTestOwe(w, r.Pops[0], 1e9, 0.0);
            LandSale.Resolve(w, w.Coef, pops, [(pops.IndexOf(r.Pops[0]), 1e9)], 0.0);
            got = Instruments.LandsaleTestRead(w);
        }
        finally { Instruments.Close(sim); Reset(); Drop(dir); }
        const double want = 12.0 * (100.0 - 0.1 * 150.0) / 0.05, rentOnly = 12.0 * (100.0 - 0.1 * 100.0) / 0.05;
        Assert.Equal(20400.0, want, 6);
        Assert.True(Math.Abs(rentOnly - want) > 1000, "対照：地代だけの値段と離れている");
        Assert.True(Math.Abs(got.Actual - want) <= 1e-6 * want, $"エンジンの移り {got.Actual} 手の値段 {want}");
        Assert.True(Math.Abs(got.Copy - want) <= 1e-6 * want, $"計器の写し {got.Copy} 手の値段 {want}（地代だけなら {rentOnly}）");
    }

    /// <summary>G2：選好の計器の写し（poppref の国の和と POP の基数）。1 国を 1 四半期進めた後、1 つの POP にだけ大きい差分を置いて計器の四半期の入口を呼ぶ。
    /// LandTax の軸の meanPi が、試験が〈地代＋差分〉の割合から数えた値と一致し、地代だけの割合から数えた値とは違う。</summary>
    [Fact]
    public void G2_選好の写しは地代に差分を足した基数の割合で土地税の好みを出す()
    {
        string dir = TempDir();
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("center_s,poppref_s");
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: Seed) { DiplomacyFrozen = true };
        World w; Pop x;
        List<Dictionary<string, string>> rows;
        try
        {
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup(quartersOverride: 1);
            Instruments.Phase(sim, Seed, "warm");
            sim.StepQuarter();
            w = sim.Nations[0].World;
            double rentSum = 0;
            foreach (var r in w.Regions) foreach (var p in r.Pops) { p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0); rentSum += Math.Max(0, p.LandRentPerMonth.Value); }
            x = w.Regions.SelectMany(r => r.Pops).First(p => p.LandRentPerMonth.Value > 0 && p.Size > 0);
            x.LandTaxBasisAdjPerMonth = new MoneyPerMonth(5.0 * rentSum);
            Instruments.Quarter(sim, Seed, 0);
        }
        finally { Instruments.Close(sim); Reset(); }
        rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, $"poppref_s{Seed}.tsv"), null);
        Drop(dir);

        // 手の期待：ブロックごとに、人数で重みを付けた LandTax の好みの平均。基数＝max(0, 地代＋差分)（withAdj）か max(0, 地代)（対照）。
        double[] Expect(bool withAdj)
        {
            var all = w.Regions.SelectMany(r => r.Pops).ToList();
            double Base(Pop p) => Math.Max(0, p.LandRentPerMonth.Value + (withAdj ? p.LandTaxBasisAdjPerMonth.Value : 0.0));
            double tl = all.Sum(Base), tsz = all.Sum(p => p.Size);
            var num = new double[3]; var den = new double[3];
            foreach (var p in all)
            {
                var st = new PopPreference.Stance(0, 0, tl > 0 ? Base(p) / tl : 0.0, 0, p.Size / tsz, 0, 0, 0);
                int b = PolicyPreferences.BlocOf(p);
                num[b] += PopPreference.Pi(PolicyAxis.LandTax, st, 0, 0, 0) * p.Size; den[b] += p.Size;
            }
            return [num[0] / den[0], num[1] / den[1], num[2] / den[2]];
        }
        double[] want = Expect(true), rentOnly = Expect(false);
        int bx = PolicyPreferences.BlocOf(x);
        Assert.True(Math.Abs(want[bx] - rentOnly[bx]) > 1e-3, $"対照：差分を置いた POP のブロック {bx} で、地代だけの値 {rentOnly[bx]} と離れている（{want[bx]}）");
        int seen = 0, apart = 0;
        foreach (var row in rows.Where(r => r["rowKind"] == "A" && r["quarter"] == "0" && r["axis"] == "LandTax"))
        {
            int b = int.Parse(row["bloc"]); double got = SubstInstrumentTests.D(row, "meanPi");
            if (double.IsNaN(got)) continue;
            seen++;
            Assert.True(Math.Abs(got - want[b]) <= 1e-7 * Math.Max(1.0, Math.Abs(want[b])), $"ブロック {b}：計器 {got} 手の値 {want[b]}（地代だけなら {rentOnly[b]}）");
            if (Math.Abs(got - rentOnly[b]) > 1e-6 * Math.Max(1.0, Math.Abs(rentOnly[b]))) apart++;
        }
        Assert.True(seen >= 2, $"対照：調べたブロックの数 {seen}");
        Assert.True(apart >= 2, $"対照：地代だけの値と違うブロックの数 {apart}（国の和が変わるので他のブロックも動く）");
    }

    /// <summary>G3：自給の計器の写し（subst の s3 の土地税）。計器の四半期の入口の前に、自給の基数が正の POP へ地代と差分を置き、土地税の率を置く。
    /// s3LandTaxPeasantInst＝率×Σ(地代＋差分)（試験が手で足した値）。</summary>
    [Fact]
    public void G3_自給の写しは地代に差分を足した基数で土地税を出す()
    {
        const double rate = 0.2;
        var want = new Dictionary<string, double>(); var rentOnly = new Dictionary<string, double>();
        var (dir, _) = SubstInstrumentTests.Run(Seed, 1, before: (sim, _) =>
        {
            foreach (var n in sim.Nations)
            {
                n.World.LandTax = rate;
                foreach (var r in n.World.Regions)
                {
                    double sum = 0, sumRent = 0; int i = 0;
                    foreach (var p in r.Pops)
                    {
                        if (!(p.SubsistenceBasis > 0)) continue;
                        double rent = 3.0 + i, adj = 2.0 + 0.5 * i; i++;
                        p.LandRentPerMonth = new MoneyPerMonth(rent); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(adj);
                        sum += rent + adj; sumRent += rent;
                    }
                    if (i > 0) { want[r.Name] = rate * sum; rentOnly[r.Name] = rate * sumRent; }
                }
            }
        });
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, $"subst_s{Seed}.tsv"), null);
        Drop(dir);
        int seen = 0;
        foreach (var row in rows)
        {
            if (!want.TryGetValue(row["region"], out double wv)) continue;
            double got = SubstInstrumentTests.D(row, "s3LandTaxPeasantInst");
            seen++;
            Assert.True(Math.Abs(got - wv) <= 1e-8 * wv, $"{row["region"]}：計器 {got} 手の値 {wv}（地代だけなら {rentOnly[row["region"]]}）");
            Assert.True(Math.Abs(wv - rentOnly[row["region"]]) > 0.1, "対照：地代だけの和と離れている");
        }
        Assert.True(seen >= 5, $"対照：調べた州の数 {seen}");
    }
}
