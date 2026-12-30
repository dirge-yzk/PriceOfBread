using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2414) c384led 階級の窓の〈時間〉の棒・失業者の数・従業員の換算の門。期待は手の数（色は BarInk の既存の 5 色・満ちる長さ 112・休みは塗らない）。画面の見た目は未確認。</summary>
public class TimeUseDisplayTests
{
    private static World Board()
    {
        var sim = new MultiNationSim([NationConfig.France()], seed: 71);
        for (int q = 0; q < 3; q++) sim.StepQuarter();
        return sim.Nations[0].World;
    }

    [Fact]
    public void D1_従業員の換算は丸ごと働く1人_労働の投入だけを数える()
    {
        var p = new Producer { GoodId = Catalog.IronOreId, Inputs = [new Input(Catalog.LaborId, 0.5), new Input(Catalog.FarmLaborId, 0.5), new Input(Catalog.CoalId, 3.0)] };
        Assert.Equal(2.0, ProductionFlow.LaborHeads(p, 14.0), 12);   // 14×0.5÷7＝1 を 2 つ・労働でない投入は数えない
        Assert.Equal(0.0, ProductionFlow.LaborHeads(new Producer { GoodId = Catalog.IronOreId }, 14.0), 12);
    }

    [Fact]
    public void D2_階級の窓の時間の棒は5色で休みを塗らず_満ちる長さ112_売らない階級は空()
    {
        var w = Board();
        var lines = PopTables.ClassLines(w);
        var colors = new[] { BarInk.Good, BarInk.Bad, BarInk.Disorder, BarInk.Done, BarInk.Empty };
        int withBand = 0;
        foreach (var l in lines)
        {
            var bar = PopTables.TimeBar(l.Time?.Mean);
            if (l.ClassId is PopClass.Capitalist or PopClass.Noble or PopClass.Clergy) { Assert.Null(l.Time); Assert.Empty(bar.Parts); continue; }
            if (l.Time is null) continue;
            withBand++;
            Assert.Equal(112.0, bar.Full);
            Assert.Equal(colors, bar.Parts.Select(x => x.Color).ToArray());
            var m = l.Time.Mean;
            Assert.Equal(new[] { m.Employed, m.SelfEmployed, m.Unpaid, m.School, m.Idle }, bar.Parts.Select(x => x.Value).ToArray());
            Assert.True(bar.Parts.Sum(x => x.Value) < 112.0 - 1e-6, "休みが残る（塗り切らない）");
            Assert.Contains("男　雇われ", l.Tip); Assert.Contains("女　雇われ", l.Tip); Assert.Contains("子　雇われ", l.Tip);
        }
        Assert.True(withBand >= 3);
        Assert.Contains(PopTables.ClassesPlain.ColumnInfos, c => c.Key == "time" && c.Kind == ColumnKind.Bar && c.Name == "時間");
    }

    [Fact]
    public void D3_階級の失業者は働きに出る人掛ける率で_率の列は市場の売れ残りの率のまま()
    {
        var w = Board();
        int checkedLines = 0;
        foreach (var l in PopTables.ClassLines(w))
        {
            double seekers = 0, rateW = 0, size = 0;
            foreach (var r in w.Regions)
                foreach (var p in r.Pops)
                {
                    if (p.ClassId != l.ClassId) continue;
                    size += p.Size;
                    if (p.IsSoldier) continue;   // 兵士の〈失業〉＝給与の未払いの割合＝失業者に数えない
                    double u = p.UnemploymentRate.Value;
                    seekers += p.Size * LaborSupply.AdultWork(p.Ages, w.Coef, LaborSupply.FemaleParticipation(r, w.Coef, p.SupplyFill), 1.0) * u;
                    rateW += u * p.Size;
                }
            Assert.Equal(seekers, l.Unemployed, 9);
            Assert.Equal(rateW / size, l.UnempRate, 9);
            if (l.Unemployed > 0) { Assert.True(l.Unemployed < l.Size * l.UnempRate, "働きに出る人は層の全員より少ない＝旧の人数×率より小さい"); checkedLines++; }
        }
        Assert.True(checkedLines >= 1);
    }
}
