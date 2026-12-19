using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2087) c309wp 家内工業の紙（手漉き〈木 2.0＋農業労働力〉）の main の盤（事前登録 measurements/m2087_20261219_prereg_wp.txt の 5.）。
/// 日本の 1789 年の開幕で、紙の作り手の在る州に家内工業の紙の行が入り、財の表の木材パルプ製紙（硫酸・ソーダ灰）でもぼろ布製紙（麻）でもない投入で、実際に紙を作ることを見る。
/// 期待は手書きのリテラル（木 2.0・農業労働力 0.4）で書く（Simulation.HouseholdRows から作らない＝同語反復にしない）。
/// ⚠突然変異（measurements/m2087_20261219_mutation_wp.txt）：μ1 紙の行の投入を財の表のまま／μ2 HouseholdRows から紙を外す／μ3 紙の行の農業労働力を落とす。</summary>
public class HouseholdPaperTests
{
    [Fact]
    public void 日本の開幕で家内工業の紙の行は木と農業労働力だけで紙を作る()
    {
        var sim = new Simulation(NationConfig.Japan().ToScenario(1789), new NullAgent());
        var w = sim.World;
        Assert.True(w.Regions.Count >= 5, $"前提が崩れた：日本の州が {w.Regions.Count}");
        sim.Run(1);
        int rowsSeen = 0; double made = 0;
        foreach (var r in w.Regions)
        {
            var rows = r.Producers.Where(p => p.GoodId == Catalog.PaperId && p.RecipeName == "家内工業").ToList();
            if (rows.Count == 0) continue;
            Assert.Single(rows);
            var row = rows[0];
            rowsSeen++;
            Assert.Equal(2, row.Inputs.Count);
            Assert.Equal(Catalog.TimberId, row.Inputs[0].GoodId);
            Assert.Equal(2.0, row.Inputs[0].QtyPerOutput);
            Assert.Equal(Catalog.FarmLaborId, row.Inputs[1].GoodId);
            Assert.Equal(0.4, row.Inputs[1].QtyPerOutput);
            Assert.DoesNotContain(row.Inputs, i => i.GoodId == Catalog.SulfuricAcidId || i.GoodId == Catalog.SodaAshId || i.GoodId == Catalog.HempId);
            Assert.True(double.IsFinite(row.Output) && double.IsFinite(row.LastInputFill));
            made += row.Output * row.LastInputFill;
        }
        Assert.True(rowsSeen >= 5, $"家内工業の紙の行が在る州が {rowsSeen}（5 以上を期待）");
        Assert.True(made > 0, $"家内工業の紙の実際に作った量（Output×LastInputFill の和）が {made:G6}");
    }
}
