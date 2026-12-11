using System.Globalization;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1794) c236ps：pcost_s の席の側に充足 0 の作り手も入れ、充足 0 だけの州を数える右端 2 列の番人。事前登録 measurements/m1794_20261212_prereg_ps.txt の [3]。盤面は試験の中で置く（エンジンの関数は呼ばない）。</summary>
public class InstrumentsPricecostZeroFillTests
{
    private static double Num(string s) => s is "nan" or "na" ? double.NaN : double.Parse(s, CultureInfo.InvariantCulture);
    private static Producer Flour(double cap, double fill, bool bankrupt = false)
        => new Producer { GoodId = Catalog.FlourId, Capacity = cap, LastInputFill = fill, Output = 1, MarginalCost = 0.2, Bankrupt = bankrupt, Inputs = [new Input(Catalog.WheatId, 1.0), new Input(Catalog.CoalId, 0.1)] };
    private static Region Reg(double demand, double export, params Producer[] ps)
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = 1.0 };
        m[Catalog.FlourId].LastDemand = demand; m[Catalog.FlourId].LastExport = export;
        return new Region { Name = "r", Markets = m, Pops = [new Pop { Size = 100 }], Producers = [.. ps] };
    }
    private static Dictionary<string, string> FlourRow(params Region[] rs)
    {
        var rows = Instruments.PcostRows([new World([.. rs], new Coefficients())], 1790);
        var h = Instruments.PcostHeaderText.Split('\t');
        var cols = rows.Select(r => r.Split('\t')).Single(c => c[2] == Catalog.Goods[Catalog.FlourId].Name);
        Assert.Equal(h.Length, cols.Length);
        return h.Zip(cols).ToDictionary(x => x.First, x => x.Second);
    }

    [Fact]
    public void Z1_充足0の作り手の能力が席の側の和に入り充足の側は薄まる()
    {
        // 同じ州に 能力 10・充足 0.5 と 能力 10・充足 0 の作り手。席 20・充足の側 5÷20。
        var row = FlourRow(Reg(3.0, 1.0, Flour(10, 0.5), Flour(10, 0)));
        Assert.Equal(20.0, Num(row["capSeatSum"]), 12);
        Assert.Equal(4.0 / 20.0, Num(row["uSeatP50"]), 12);
        Assert.Equal(0.25, Num(row["fillSideP50"]), 12);
        Assert.Equal(5.0, Num(row["capFillSum"]), 12);   // 費用の側（能力×充足）は前のまま
    }

    [Fact]
    public void Z2_充足0だけの州は右端の2列に数えられ需要の和が出る()
    {
        var row = FlourRow(Reg(3.0, 0, Flour(10, 0.5)), Reg(7.0, 0, Flour(10, 0)), Reg(2.0, 0));
        Assert.Equal(1.0, Num(row["zeroFillSeatStates"]), 12);          // 席は有るが充足 0 の州は 2 つ目だけ（3 つ目は席も無い）
        Assert.Equal(7.0, Num(row["zeroFillSeatDemandSum"]), 12);
        Assert.Equal(10.0, Num(row["capSeatSum"]), 12);                 // 充足 0 だけの州は席の和に入れない（u が無限）
    }

    [Fact]
    public void Z3_倒産の作り手は席にも右端の2列にも入らない()
    {
        var row = FlourRow(Reg(3.0, 0, Flour(10, 0.5), Flour(99, 0.5, bankrupt: true)), Reg(5.0, 0, Flour(40, 0, bankrupt: true)));
        Assert.Equal(10.0, Num(row["capSeatSum"]), 12);
        Assert.Equal(0.0, Num(row["zeroFillSeatStates"]), 12);
        Assert.Equal(0.0, Num(row["zeroFillSeatDemandSum"]), 12);
    }

    [Fact]
    public void Z4_充足が正の州だけなら前と同じ式で右端の2列は0()
    {
        var row = FlourRow(Reg(3.0, 1.0, Flour(10, 0.5)));
        Assert.Equal(10.0, Num(row["capSeatSum"]), 12);
        Assert.Equal(0.4, Num(row["uSeatP50"]), 12);
        Assert.Equal(0.5, Num(row["fillSideP50"]), 12);
        Assert.Equal(0.0, Num(row["zeroFillSeatStates"]), 12);
        Assert.Equal(0.0, Num(row["zeroFillSeatDemandSum"]), 12);
    }

    [Fact]
    public void Z5_見出しの右端2列は既存の列の後ろに並ぶ()
    {
        var h = Instruments.PcostHeaderText.Split('\t');
        Assert.Equal(["smoothedMarginP50", "zeroFillSeatStates", "zeroFillSeatDemandSum"], h[^3..]);
        Assert.Equal(h.Length, h.Distinct().Count());
    }
}
