using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2196) 結婚の入りの材料の表 marryin_s の番人。盤面は試験の中で置き、期待は計器の列でなく盤面と手の式から組む。
/// 突然変異：c の最安を最高に替える→T2 赤・月の足し込み += を = に替える→T3 赤・1 つの層を飛ばす（MarryinDemo で階級 1 つを飛ばす）→T1 赤。
/// </summary>
[Collection("Instruments")]
public class MarryinInstrumentTests
{
    private const ulong Seed = 2196UL;

    private static MultiNationSim One() => new([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    private static void Near(double expected, double actual, double rel = 1e-9, string what = "") => Assert.True(Math.Abs(expected - actual) <= rel * Math.Max(1.0, Math.Abs(expected)), $"{what} 期待 {expected:R}・実際 {actual:R}");

    [Fact]
    public void T1_層ごとの出生の和はpopclose_sの出生に一致する()
    {
        var sim = One(); var w = sim.Nations[0].World;
        Instruments.SelectTables("popclose_s,marryin_s"); Instruments.Configure(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_my_" + Guid.NewGuid().ToString("N")), "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            for (int d = 0; d < 2 * Calendar.DaysPerMonth; d++) sim.StepDay();
            double mine = 0, close = 0; int classesWithBirths = 0;
            var seen = new HashSet<int>();
            foreach (var r in w.Regions)
            {
                close += Instruments.PopCloseAccOf(r).Births;
                var cells = Instruments.MarryinCellsOf(r);
                for (int k = 0; k < cells.Length; k++) { mine += cells[k].Births; if (cells[k].Births > 0 && seen.Add(k)) classesWithBirths++; }
            }
            Assert.True(close > 0, "前提が崩れた：2 か月で出生が無い");
            Assert.True(classesWithBirths >= 3, "前提が崩れた：出生のある階級が 3 つ未満");
            Near(close, mine);
            double dead = 0, deadClose = 0;
            foreach (var r in w.Regions) { deadClose += Instruments.PopCloseAccOf(r).DeathsNormal; foreach (var c in Instruments.MarryinCellsOf(r)) dead += c.DeathsNormal; }
            Near(deadClose, dead);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    private static Region Board(params (double need, double nutrition, double price, double lastDemand, GoodTier tier)[] gs)
    {
        var r = new Region { Markets = new Market[gs.Length] };
        for (int i = 0; i < gs.Length; i++)
        {
            r.Goods.Add(new Good { Id = i, BaseNeed = gs[i].need, Nutrition = gs[i].nutrition, Tier = gs[i].tier });
            r.Markets[i] = new Market { Price = gs[i].price, LastDemand = gs[i].lastDemand };
        }
        return r;
    }

    [Fact]
    public void T2_主食2財の盤でcは手計算に一致する()
    {
        // 手の式：c＝(Σ BaseNeed×Nutrition)×min(値段÷Nutrition)。0.5×2＋0.4×1＝1.4・最安の 1 単位あたり＝min(3.0÷2, 1.2÷1)＝1.2・c＝1.68（最高なら 1.4×1.5＝2.1）。
        var r = Board((0.5, 2.0, 3.0, 1.0, GoodTier.Staple), (0.4, 1.0, 1.2, 1.0, GoodTier.Staple));
        Assert.Equal(1.68, Instruments.MarryinStapleCost(r), 12);
        // 除き方：主食でない財・Nutrition≦0・LastDemand＝0・値段≦0 は読まない。
        var r2 = Board((0.5, 2.0, 3.0, 1.0, GoodTier.Staple), (0.4, 1.0, 1.2, 1.0, GoodTier.Staple),
            (9.0, 1.0, 0.01, 1.0, GoodTier.Luxury), (9.0, 0.0, 0.01, 1.0, GoodTier.Staple), (9.0, 1.0, 0.01, 0.0, GoodTier.Staple), (9.0, 1.0, 0.0, 1.0, GoodTier.Staple));
        Assert.Equal(1.68, Instruments.MarryinStapleCost(r2), 12);
        Assert.Equal(0.0, Instruments.MarryinStapleCost(Board((9.0, 1.0, 1.0, 1.0, GoodTier.Luxury))));
        Assert.Equal(0.0, Instruments.MarryinStapleCost(Board()));
    }

    [Fact]
    public void T3_12か月の和は月ごとに手で置いた盤面の和に一致する()
    {
        // 盤面（層の人数・稼ぎ・自給・充足・主食の値段）を月ごとに手で置き、月の終わりの口（MarryinMonth）を 12 回呼ぶ。期待は手で置いた値から組む。
        var sim = One(); var w = sim.Nations[0].World;
        Instruments.SelectTables("marryin_s"); Instruments.Configure(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_my_" + Guid.NewGuid().ToString("N")), "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            var r0 = w.Regions[0]; var p0 = r0.Pops.First(p => !p.IsSoldier && p.Size > 0);
            int k0 = p0.ClassId;
            double eMonths = 0, ePop = 0, eMen = 0, eWomen = 0, eEarn = 0, eSub = 0, eFill = 0, eC = 0, eM = 0, eRural = 0, eArable = 0;
            var staple = r0.Goods.First(g => g.Tier == GoodTier.Staple && g.BaseNeed > 0 && g.Nutrition > 0);
            for (int m = 1; m <= 12; m++)
            {
                p0.Size = 100.0 + 7 * m; p0.LastEarnedPerMonth = new MoneyPerMonth(50.0 + 3 * m * m); p0.SubsistenceValuePerMonth = new MoneyPerMonth(20.0 + m);
                p0.FoodNeed = 10.0; p0.FoodMet = 10.0 * (0.5 + 0.04 * m);
                var mk = r0.Markets[staple.Id]; mk.Price = 1.0 + 0.1 * m; mk.LastDemand = 1.0;
                Instruments.MarryinMonth(w);
                // 期待（手の式）：この層だけ。他の層・州は同じ口で足されるので、全部の和を同じ手の式で組む。
                foreach (var r in w.Regions)
                {
                    double c = Instruments.MarryinStapleCost(r), rural = 0; foreach (var p in r.Pops) if (!p.IsUrban) rural += p.Size;
                    foreach (var p in r.Pops)
                    {
                        double men = p.Size * p.AgeShare(15, 50, 0), women = p.Size * p.AgeShare(15, 50, 1);
                        double inc = Math.Max(0, p.LastEarnedPerMonth.Value / p.Size) + Math.Max(0, p.SubsistenceValuePerMonth.Value / p.Size), den = inc + 3.0 * c;
                        eMonths++; ePop += p.Size; eMen += men; eWomen += women; eEarn += p.LastEarnedPerMonth.Value; eSub += p.SubsistenceValuePerMonth.Value;
                        eFill += p.FoodFill; eC += c; eM += den > 0 ? inc / den * (men + women) : 0; eRural += rural; eArable += r.ArableLand;
                    }
                }
            }
            double aMonths = 0, aPop = 0, aMen = 0, aWomen = 0, aEarn = 0, aSub = 0, aFill = 0, aC = 0, aM = 0, aRural = 0, aArable = 0;
            foreach (var r in w.Regions) foreach (var c in Instruments.MarryinCellsOf(r)) { aMonths += c.Months; aPop += c.PopSum; aMen += c.Men; aWomen += c.Women; aEarn += c.Earned; aSub += c.Subsistence; aFill += c.Fill; aC += c.C; aM += c.MFertile; aRural += c.Rural; aArable += c.Arable; }
            Assert.True(eC > 0 && eM > 0 && eMen > 0 && eWomen > 0 && eFill > 0, "前提が崩れた：手の和が 0");
            Assert.Equal(eMonths, aMonths);
            Near(ePop, aPop); Near(eMen, aMen); Near(eWomen, aWomen); Near(eEarn, aEarn); Near(eSub, aSub); Near(eFill, aFill); Near(eC, aC); Near(eM, aM); Near(eRural, aRural); Near(eArable, aArable);
            // 手置きの層の行は 12 か月で 12・和は手の和（足し込みが上書きなら 1 か月分になる）
            var cell = Instruments.MarryinCellsOf(r0)[k0];
            Assert.True(cell.Months >= 12);
            double sizes = 0; for (int m = 1; m <= 12; m++) sizes += 100.0 + 7 * m;
            Assert.True(cell.PopSum >= sizes - 1e-9, "12 か月の人数の和が手置きの和に届かない");
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    [Fact]
    public void T4_行は年が明けた時だけ書かれ12か月の和は4四半期で閉じる()
    {
        var sim = One(); var w = sim.Nations[0].World;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_my_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("marryin_s"); Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, Seed, "warm");
            for (int q = 0; q < 4; q++) { for (int d = 0; d < Calendar.DaysPerQuarter; d++) sim.StepDay(); Instruments.Quarter(sim, Seed, q); }
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "marryin_s" + Seed + ".tsv"));
            var h = lines[0].Split('\t'); Assert.True(lines.Length > 10);
            int im = Array.IndexOf(h, "months");
            foreach (var l in lines.Skip(1)) { var f = l.Split('\t'); Assert.Equal(h.Length, f.Length); Assert.InRange(int.Parse(f[im]), 0, 12 * 4); }
            Assert.All(lines.Skip(1), l => Assert.Equal(lines[1].Split('\t')[0], l.Split('\t')[0]));   // 年は 1 つだけ
            Assert.Contains(lines.Skip(1), l => int.Parse(l.Split('\t')[im]) == 12);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }
}
