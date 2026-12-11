using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1790) popclose_s の右端の影の列（shBaseDeathK・shFamineDeathK・shCouplesK・shBirthsK・shL）の番人。9-2 の計器で、K を残したまま線 4 の死と線 2 の出生を盤面から計算して書くだけ。
/// 盤面は試験の中で置く。期待値は計器の関数を呼ばず、試験の中の閉じた式（h1=0.35・k=4.9・30‰）から作る。
/// 突然変異：指数 4.9→4＝S1 赤・1−exp を線形＝S1 赤・兵の男を数える＝S2 赤・L の的を 35‰＝S3 赤・出生の配りを均等割り＝S4 赤。
/// </summary>
[Collection("Instruments")]
public class PopCloseShadowTests
{
    private const ulong Seed = 1789UL;

    private static MultiNationSim Make() =>
        new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    private sealed record Out(string[] Header, List<string[]> Rows)
    {
        public string[] Row(string region) => Rows.Single(r => r[Array.IndexOf(Header, "region")] == region);
        public double Col(string[] row, string name) => double.Parse(row[Array.IndexOf(Header, name)], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static Out Scenario(MultiNationSim sim, Action act)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pcsh_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("popclose_s");
        Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            act();
            Instruments.Quarter(sim, Seed, 0);
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "popclose_s" + Seed + ".tsv"));
            return new Out(lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Theory]
    [InlineData(0.65)]
    [InlineData(0.30)]
    [InlineData(1.0)]
    public void S1_影の飢えの死は閉じた式に一致し充足1で0(double fill)
    {
        var sim = Make(); var uk = sim.Nations[0].World; var reg = uk.Regions[0];
        double sumSize = 0;
        var o = Scenario(sim, () => { foreach (var p in reg.Pops) { p.FoodNeed = 1.0; p.FoodMet = fill; sumSize += p.Size; } });
        Assert.True(sumSize > 1.0, "前提が崩れた：州に人がいない");
        double rate = 0.35 * Math.Pow(1.0 - fill, 4.9);   // 試験の中の電卓（設計 §2-5 の h1・k）
        double expected = sumSize * (1.0 - Math.Exp(-rate)) * 3.0;
        double got = o.Col(o.Row(reg.Name), "shFamineDeathK");
        if (fill >= 1.0) Assert.Equal(0.0, got);
        else { Assert.True(expected > 0, "対照：期待値が 0"); Assert.Equal(expected, got, 6); }
    }

    [Fact]
    public void S2_夫婦の鍵は兵士の層の男を除く()
    {
        var sim = Make(); var uk = sim.Nations[0].World; var reg = uk.Regions[0];
        var sold = reg.Pops.Find(x => x.IsSoldier)!; var com = reg.Pops.Find(x => !x.IsSoldier && !x.Closed)!;
        double expected = 0;
        var o = Scenario(sim, () =>
        {
            foreach (var p in reg.Pops) p.Size = 0;
            com.Size = 100; com.SetAdultFemaleShare(0.9);   // 女が多い＝夫婦の数は男の数で決まる
            sold.Size = 500; sold.Ages = Pop.SoldierAges();   // 兵士の男（16〜50 歳に入る）
            double men = com.Size * com.AgeShare(16, 50, 0), women = com.Size * com.AgeShare(16, 50, 1);
            Assert.True(men < women && men > 1.0, $"前提が崩れた：男 {men} 女 {women}");
            Assert.True(sold.Size * sold.AgeShare(16, 50, 0) > men, "前提が崩れた：兵士の男が少ない");
            expected = 2.0 * men;
        });
        Assert.Equal(expected, o.Col(o.Row(reg.Name), "shCouplesK"), 6);
    }

    [Fact]
    public void S3_Lを解き戻すと開幕の影の基礎の死が人口の30パーミルに合う()
    {
        var sim = Make();
        var o = Scenario(sim, () => { });
        double baseK = o.Rows.Sum(r => o.Col(r, "shBaseDeathK")), pop = o.Rows.Sum(r => o.Col(r, "populationK"));
        Assert.True(pop > 1000, "対照：人口が小さい");
        Assert.Equal(0.030, baseK * 4.0 / pop, 6);   // 四半期の和×4＝年
        var l0 = o.Col(o.Rows[0], "shL");
        Assert.True(l0 > 0 && o.Rows.All(r => o.Col(r, "shL") == l0), "shL は全行で同じ正の値");
    }

    [Fact]
    public void S4_影の出生は夫婦の鍵の比で配られ国の出生の和を保つ()
    {
        var sim = Make(); var uk = sim.Nations[0].World;
        var demo = typeof(Instruments).GetMethod("PopCloseDemo", BindingFlags.Static | BindingFlags.NonPublic)!;
        double births = 0;
        var o = Scenario(sim, () =>
        {
            foreach (var p in uk.Regions[0].Pops) p.Size *= 2.0;   // 州ごとに夫婦の鍵を違えておく
            foreach (var r in uk.Regions) { demo.Invoke(null, [r, 1.5, 0.0, 0.0]); births += 1.5; }
        });
        var rows = uk.Regions.Select(r => o.Row(r.Name)).ToList();
        Assert.Equal(births, rows.Sum(r => o.Col(r, "shBirthsK")), 6);
        var withCouples = rows.Where(r => o.Col(r, "shCouplesK") > 1e-9).ToList();
        Assert.True(withCouples.Count >= 2 && withCouples.Select(r => Math.Round(o.Col(r, "shCouplesK"), 6)).Distinct().Count() >= 2, "対照：夫婦の鍵が州で違わない");
        double ratio0 = o.Col(withCouples[0], "shBirthsK") / o.Col(withCouples[0], "shCouplesK");
        foreach (var r in withCouples) Assert.Equal(ratio0, o.Col(r, "shBirthsK") / o.Col(r, "shCouplesK"), 6);
    }
}
