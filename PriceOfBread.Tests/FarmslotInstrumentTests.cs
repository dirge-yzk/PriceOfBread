using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2224) 農場の土地の表 farmslot_s の番人。盤面は試験の中で置き、期待は盤面と手の式から組む（計器の列やエンジンの面積の関数を使わない）。
/// 突然変異：月の足し込み += を = に替える→T1 赤・12 を掛け忘れる→T2 赤・作物でない財を足す→T1 赤・農村でなく都市の人を足す→T1 赤。
/// </summary>
[Collection("Instruments")]
public class FarmslotInstrumentTests
{
    private const ulong Seed = 2224UL;

    private static MultiNationSim One() => new([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    private static void Near(double expected, double actual) => Assert.True(Math.Abs(expected - actual) <= 1e-8 * Math.Max(1.0, Math.Abs(expected)), $"期待 {expected:R}・実際 {actual:R}");

    private static string NewDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fs_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void T1_月ごとの産出と農村の人の和は手で置いた盤面の和に一致する()
    {
        var sim = One(); var w = sim.Nations[0].World;
        Instruments.SelectTables("farmslot_s"); Instruments.Configure(NewDir(), "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            var r0 = w.Regions[0];
            int k = Array.IndexOf(Instruments.FarmslotCrops, Catalog.WheatId);
            Assert.True(k >= 0);
            var wheat = new Producer { GoodId = Catalog.WheatId, LastInputFill = 1.0 };
            var iron = new Producer { GoodId = Catalog.IronOreId, LastInputFill = 1.0 };   // 作物でない財は足されない
            r0.Producers.Add(wheat); r0.Producers.Add(iron);
            double eOut = 0, eAll = 0, eRural = 0, eUrban = 0;
            for (int m = 1; m <= 12; m++)
            {
                wheat.Output = 100.0 + m; iron.Output = 1000.0 * m;
                foreach (var p in r0.Producers)
                {
                    if (p.GoodId == Catalog.WheatId) eOut += p.Output * p.LastInputFill;
                    if (Catalog.IsCrop(p.GoodId)) eAll += p.Output * p.LastInputFill;
                }
                foreach (var p in r0.Pops) { if (p.IsUrban) eUrban += p.Size; else eRural += p.Size; }
                Instruments.FarmslotMonth(w);
            }
            var cell = Instruments.FarmslotCellOf(r0);
            Assert.Equal(12, cell.Months);
            Assert.True(eOut > 1200 && eRural > 0 && eUrban > 0, "前提が崩れた");
            Assert.Equal(eOut, cell.Out[k], 9);
            Assert.Equal(eAll, cell.Out.Sum(), 9);   // 鉄鉱石（1000×m）は作物でない＝蓄えに入らない
            Assert.Equal(eRural, cell.Rural, 6);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Fact]
    public void T2_年が明けた時に行が書かれ面積は産出を取れ高で割った手の値に一致する()
    {
        var sim = One();
        string dir = NewDir();
        Instruments.SelectTables("farmslot_s"); Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            for (int q = 0; q < 4; q++) { for (int d = 0; d < Calendar.DaysPerQuarter; d++) sim.StepDay(); Instruments.Quarter(sim, Seed, q); }
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "farmslot_s" + Seed + ".tsv"));
            var h = lines[0].Split('\t'); Assert.True(lines.Length > 10, "行が出ない");
            int I(string c) => Array.IndexOf(h, c);
            double D(string[] f, string c) => double.Parse(f[I(c)], System.Globalization.CultureInfo.InvariantCulture);
            var cropNames = Catalog.Goods.Where(g => Catalog.IsCrop(g.Id)).Select(g => g.Name).ToHashSet();
            int wheatRows = 0;
            foreach (var l in lines.Skip(1))
            {
                var f = l.Split('\t'); Assert.Equal(h.Length, f.Length);
                Assert.Contains(f[I("crop")], cropNames);
                double outM = D(f, "outputKPerMonth");
                Assert.True(outM > 0);
                Near(outM * 12.0 / D(f, "yield1"), D(f, "area1Kha"));   // 表は有効数字 10 桁（F）
                if (f[I("crop")] == "麦")
                {
                    wheatRows++;
                    Assert.Equal(40.0, D(f, "yield1")); Assert.Equal(80.0, D(f, "yield2"));
                    Near(outM * 12.0 / 80.0, D(f, "area2Kha"));
                }
                else if (f[I("crop")] == "茶") Assert.Equal("", f[I("row2")]);
            }
            Assert.True(wheatRows > 0, "前提が崩れた：麦の行が無い");
            Assert.All(lines.Skip(1), l => Assert.Equal(lines[1].Split('\t')[0], l.Split('\t')[0]));   // 年は 1 つだけ
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }
}
