using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1771) c229la 労働力の能力を頭数 1 回で数える列（pcost_s の右端 3 列・labor_s の右端 2 列）の番人。事前登録 measurements/m1771_20261210_prereg_la.txt。
/// 盤面は試験の中で置き、期待値は置いた数から手で作る。計器の静的な選び（SelectTables）を触るので Instruments の収集で直列に回す。</summary>
[Collection("Instruments")]
public class InstrumentsLaborCapTests
{
    private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    private static double Num(string s) => s is "nan" or "na" ? double.NaN : double.Parse(s, Inv);

    private static Region Reg(params Producer[] ps)
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = 1.0 };
        return new Region { Name = "a", Markets = m, Pops = [new Pop { Size = 100 }], Producers = [.. ps] };
    }
    private static Producer Lab(string recipe, double cap)
        => new Producer { GoodId = Catalog.LaborId, RecipeName = recipe, Capacity = cap, LastInputFill = 1, Output = 1, MarginalCost = 0.3, Productivity = 7, LaborPopIndex = 0 };
    private static Dictionary<string, string> Row(List<string> rows, string good)
    {
        var h = Instruments.PcostHeaderText.Split('\t');
        var cols = rows.Select(r => r.Split('\t')).Single(c => c[2] == good);
        Assert.Equal(h.Length, cols.Length);
        return h.Zip(cols).ToDictionary(x => x.First, x => x.Second);
    }

    [Fact]
    public void T1_人力畜力水車の作り手を置くと新しい列は頭数1回の能力で割り既存のuP50は変わらない()
    {
        var r = Reg(Lab("", 10), Lab("畜力", 13), Lab("水車", 11));
        r.Markets[Catalog.LaborId].LastDemand = 5.0;
        var w = new World([r], new Coefficients());
        var row = Row(Instruments.PcostRows([w], 1790), Catalog.Goods[Catalog.LaborId].Name);
        Assert.Equal(10.0, Num(row["capFillHumanSum"]), 9);
        Assert.Equal(5.0 / 10.0, Num(row["uP50Head"]), 9);
        Assert.Equal(5.0 / 10.0, Num(row["uP90Head"]), 9);
        Assert.Equal(5.0 / 34.0, Num(row["uP50"]), 9);        // 既存の列は全レシピの和のまま
        Assert.Equal(34.0, Num(row["capFillSum"]), 9);
        Assert.True(Num(row["uP50Head"]) > 3.0 * Num(row["uP50"]), "頭数 1 回の読みは全レシピの和の 3 倍超（3.4 倍）");
    }

    [Fact]
    public void T1b_労働力でない財の行は新しい列が非数()
    {
        var r = Reg(new Producer { GoodId = Catalog.FlourId, Capacity = 10, LastInputFill = 1, Output = 1, MarginalCost = 0.2, Inputs = [new Input(Catalog.WheatId, 1.0)] });
        r.Markets[Catalog.FlourId].LastDemand = 1.0;
        var row = Row(Instruments.PcostRows([new World([r], new Coefficients())], 1790), Catalog.Goods[Catalog.FlourId].Name);
        Assert.True(double.IsNaN(Num(row["uP50Head"])) && double.IsNaN(Num(row["capFillHumanSum"])));
    }

    private static double WorkerCap(double work, double initialWork)
    {
        var r = Reg(Lab("", 10));
        var c = new Coefficients();
        var pop = r.Pops[0]; pop.InitialWork = initialWork;
        Instruments.LwkRegion(r, c);
        Instruments.LwkWork(r, 0, 0.4, work);
        return Instruments.LwkWorkerCap(pop, 7.0);
    }

    [Fact]
    public void T2_働き手の割合を半分にすると働き手の能力が半分になり初回の働き手には依らない()
    {
        double full = WorkerCap(0.40, 0.35), half = WorkerCap(0.20, 0.35);
        Assert.Equal(100 * 7.0 * 0.40, full, 9);
        Assert.Equal(full / 2.0, half, 9);
        Assert.Equal(half, WorkerCap(0.20, 0.99), 9);   // InitialWork を読まない
    }

    [Fact]
    public void T3_labor_sだけを選んだ走りでも控えが埋まる()
    {
        try
        {
            Instruments.SelectTables("labor_s");
            Assert.True(!Tg.Lwk && Tg.Lw && Tg.LwkRec, "labor_s だけ＝lwk_s を書く門は閉じ・控えの門は開く");
            double v = WorkerCap(0.30, 0.35);
            Assert.True(!double.IsNaN(v) && v > 0, $"働き手の能力 {v}");
            Assert.Equal(100 * 7.0 * 0.30, v, 9);
        }
        finally { Instruments.SelectTables(null); }
    }

    private static Region Reg2(double size, double plainCap, double plainDemand, double farmCap, double farmDemand, double work, double militia)
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = 1.0 };
        m[Catalog.LaborId].LastDemand = plainDemand; m[Catalog.FarmLaborId].LastDemand = farmDemand;
        var farm = Lab("", farmCap); farm.GoodId = Catalog.FarmLaborId; farm.Productivity = 5;
        var r = new Region { Name = "a", Markets = m, Pops = [new Pop { Size = size, MilitiaShare = new Share(militia) }], Producers = [Lab("", plainCap), farm] };
        Instruments.LwkRegion(r, new Coefficients());
        Instruments.LwkWork(r, 0, 0.4, work);
        return r;
    }
    private static Dictionary<string, string> LwRowOf(params Region[] rs)
    {
        var cols = Instruments.LwRow(new World([.. rs], new Coefficients()), 1);
        var h = Instruments.LwHeaderText.Split('\t');
        Assert.Equal(h.Length, cols.Count);
        return h.Zip(cols).ToDictionary(x => x.First, x => x.Second);
    }

    [Fact]
    public void T5_labor_sは州ごとに人力の能力と需要を集め農業労働を混ぜず民兵を引く()
    {
        // 州 1：人数 100・働き手 0.40・民兵 0・人力の需要 5・農業労働の需要 9。州 2：人数 200・働き手 0.30・民兵 0.5・人力の需要 8・農業労働の需要 11。
        var row = LwRowOf(Reg2(100, 10, 5, 20, 9, 0.40, 0.0), Reg2(200, 12, 8, 30, 11, 0.30, 0.5));
        double cap = 100 * 7.0 * 0.40 + 200 * 7.0 * 0.30 * (1.0 - 0.5);   // 280 + 210（farm の生産性 5 は混ざらない）
        Assert.Equal(490.0, cap, 9);
        Assert.Equal(cap, Num(row["plainWorkerCapPerMonth"]), 9);
        Assert.Equal((5.0 + 8.0) / cap, Num(row["plainDemandOverWorkerCap"]), 9);
        Assert.Equal(22.0, Num(row["plainCapPerMonth"]), 9);   // 既存の列は人力の能力の和のまま
        Assert.Equal(50.0, Num(row["farmCapPerMonth"]), 9);
    }

    [Fact]
    public void T6_民兵の割合0_5の層は働き手の能力が半分で0の層は変わらない()
    {
        double Cap(double militia)
        {
            var r = Reg2(100, 10, 5, 20, 9, 0.40, militia);
            return Instruments.LwkWorkerCap(r.Pops[0], 7.0);
        }
        Assert.Equal(100 * 7.0 * 0.40, Cap(0.0), 9);
        Assert.Equal(100 * 7.0 * 0.40 * 0.5, Cap(0.5), 9);
        Assert.Equal(0.0, Cap(1.0), 9);
        Assert.Equal(Cap(0.0) * 0.75, Cap(0.25), 9);
    }

    [Fact]
    public void T4_見出しの右端に新しい列がある()
    {
        Assert.Contains("\tcapFillHumanSum\tuP50Head\tuP90Head\t", Instruments.PcostHeaderText);   // (1786) 右端に 9 列が増えたので EndsWith から追従
        Assert.EndsWith("\tplainWorkerCapPerMonth\tplainDemandOverWorkerCap", Instruments.LwHeaderText);
        Assert.Contains("\tcapFillSum\t", Instruments.PcostHeaderText);
    }
}
