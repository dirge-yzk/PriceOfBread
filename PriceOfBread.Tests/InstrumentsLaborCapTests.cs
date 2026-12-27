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

    private static double WorkerCap(double work, double laborBase)
    {
        var r = Reg(Lab("", 10));
        var c = new Coefficients();
        var pop = r.Pops[0];
        Instruments.LwkRegion(r, c);
        Instruments.LwkWork(r, 0, 0.4, work, laborBase, 1.0, null);
        return Instruments.LwkWorkerCap(pop, 7.0, Catalog.LaborId);
    }

    [Fact]
    public void T2_働き手の割合を半分にすると働き手の能力が半分になり割る基準には依らない()
    {
        double full = WorkerCap(0.40, 0.35), half = WorkerCap(0.20, 0.35);
        Assert.Equal(100 * 7.0 * 0.40, full, 9);
        Assert.Equal(full / 2.0, half, 9);
        Assert.Equal(half, WorkerCap(0.20, 0.99), 9);   // 能力の計器は割る基準を読まない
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

    private static Region Reg2(double size, double plainCap, double plainDemand, double farmCap, double farmDemand, double work, double militia, double lawMul = 1.0)
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = 1.0 };
        m[Catalog.LaborId].LastDemand = plainDemand; m[Catalog.FarmLaborId].LastDemand = farmDemand;
        var farm = Lab("", farmCap); farm.GoodId = Catalog.FarmLaborId; farm.Productivity = 5;
        var r = new Region { Name = "a", Markets = m, Pops = [new Pop { Size = size, MilitiaShare = new Share(militia) }], Producers = [Lab("", plainCap), farm] };
        Instruments.LwkRegion(r, new Coefficients());
        Instruments.LwkWork(r, 0, 0.4, work, 0.35, lawMul, null);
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
            return Instruments.LwkWorkerCap(r.Pops[0], 7.0, Catalog.LaborId);
        }
        Assert.Equal(100 * 7.0 * 0.40, Cap(0.0), 9);
        Assert.Equal(100 * 7.0 * 0.40 * 0.5, Cap(0.5), 9);
        Assert.Equal(0.0, Cap(1.0), 9);
        Assert.Equal(Cap(0.0) * 0.75, Cap(0.25), 9);
    }

    [Fact]
    public void T7_労働時間の法の倍は工場の労働力の能力だけに掛かり農業労働には掛からない()
    {
        var r = Reg2(100, 10, 5, 20, 9, 0.40, 0.5, lawMul: 0.9);
        Assert.Equal(100 * 7.0 * 0.40 * 0.5 * 0.9, Instruments.LwkWorkerCap(r.Pops[0], 7.0, Catalog.LaborId), 9);
        Assert.Equal(100 * 7.0 * 0.40 * 0.5, Instruments.LwkWorkerCap(r.Pops[0], 7.0, Catalog.FarmLaborId), 9);
        Assert.Equal(126.0, Num(LwRowOf(r)["plainWorkerCapPerMonth"]), 9);
    }

    /// <summary>lwk_s の右端の 3 列（州の届き・掛けた倍・国の法の段）：1 国を 8 時間に固定した 2 国の世界の 1 年目の行で、工場労働者の倍＝1−届き×(1−0.8568484)・農民と技師は 1。届きは州の治める割合×行政の足り具合。</summary>
    [Fact]
    public void T8_lwk_sは州の届きとエンジンが掛けた倍を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_lwklaw_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("lwk_s");
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 97) { DiplomacyFrozen = true };
            var w = sim.Nations[0].World;
            for (int d = 0; d < 4 * Calendar.DaysPerQuarter; d++)
            {
                if (d % Calendar.DaysPerMonth == 0) { w.WorkHours = w.Policy.WorkHours = WorkHours.Eight; int k = 0; foreach (var r in w.Regions) { r.Rule = [1.0 - 0.1 * (k++ % 5), 0.0, 0.0, 0.0]; r.AdminFill = 0.5; } }
                sim.StepDay();
                if ((d + 1) % Calendar.DaysPerQuarter == 0) Instruments.Quarter(sim, 97, d / Calendar.DaysPerQuarter);
            }
            string eight = Instruments.NameOf(w);
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "lwk_s97.tsv"));
            var h = lines[0].Split('\t'); int I(string c) => Array.IndexOf(h, c);
            Assert.Equal(h.Length - 1, I("lawHoursCode")); Assert.Equal(h.Length - 2, I("lawHoursMulIndex")); Assert.Equal(h.Length - 3, I("lawReachShare"));
            int cut = 0, one = 0; var seen = new HashSet<double>();
            foreach (var x in lines.Skip(1).Select(l => l.Split('\t')))
            {
                double reach = Num(x[I("lawReachShare")]), mul = Num(x[I("lawHoursMulIndex")]);
                Assert.Equal(x[I("nation")] == eight ? "0" : "3", x[I("lawHoursCode")]);   // 国の法の段（8 時間＝0・無制限＝3）
                if (x[I("nation")] == eight && x[I("role")] == "1")
                {
                    Assert.True(Math.Abs(mul - (1 - reach * (1 - 0.8568484))) < 1e-6, $"{x[I("region")]}：倍 {mul}・届き {reach}");
                    Assert.Contains(new[] { 0.5, 0.45, 0.4, 0.35, 0.3 }, v => Math.Abs(v - reach) < 1e-9); seen.Add(reach); cut++;
                }
                else { Assert.Equal(1.0, mul); one++; }
            }
            Assert.True(cut >= 3 && one >= 10 && seen.Count >= 2, $"前提：行が揃う（{cut}・{one}・届きの種類 {seen.Count}）");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T4_見出しの右端に新しい列がある()
    {
        Assert.Contains("\tcapFillHumanSum\tuP50Head\tuP90Head\t", Instruments.PcostHeaderText);   // (1786) 右端に 9 列が増えたので EndsWith から追従
        Assert.EndsWith("\tplainWorkerCapPerMonth\tplainDemandOverWorkerCap", Instruments.LwHeaderText);
        Assert.Contains("\tcapFillSum\t", Instruments.PcostHeaderText);
    }
}
