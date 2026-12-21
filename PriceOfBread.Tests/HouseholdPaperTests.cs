using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2087) c309wp 家内工業の紙（手漉き〈木 2.0＋農業労働力〉）の main の盤（事前登録 measurements/m2087_20261219_prereg_wp.txt の 5.）。
/// 日本の 1789 年の開幕で、紙の作り手の在る州に家内工業の紙の行が入り、財の表の木材パルプ製紙（硫酸・ソーダ灰）でもぼろ布製紙（麻）でもない投入で、実際に紙を作ることを見る。
/// 期待は手書きのリテラル（木 2.0・農業労働力 0.75＝(2155) c328al）で書く（Simulation.HouseholdRows から作らない＝同語反復にしない）。
/// ⚠突然変異（measurements/m2087_20261219_mutation_wp.txt）：μ1 紙の行の投入を財の表のまま／μ2 HouseholdRows から紙を外す／μ3 紙の行の農業労働力を落とす／μ5 紙の行の生産性を 0（(2093)：Output 0 の置きで赤）。</summary>
public class HouseholdPaperTests
{
    private static bool HomePaper(Producer p) => p.GoodId == Catalog.PaperId && p.RecipeName == "家内工業";

    /// <summary>構築の値の名残りを封じる（(2093) c310pq）：家内工業の行の計画 Output は構築で 30・追従で数か月かけて 0.85 倍ずつ下がるだけ（6 か月で約 11）＝生産性 0 でも作った量が正で通る。
    /// 計画 Output を 0 に置いてから回す＝生産性が正のときだけ追従で立つ。</summary>
    private static void SealResidue(World w)
    {
        foreach (var r in w.Regions)
            foreach (var p in r.Producers.Where(HomePaper)) p.Output = 0;
    }

    [Fact]
    public void 日本の開幕で家内工業の紙の行は木と農業労働力だけで紙を作る()
    {
        var sim = new Simulation(NationConfig.Japan().ToScenario(1789), new NullAgent());
        var w = sim.World;
        Assert.True(w.Regions.Count >= 5, $"前提が崩れた：日本の州が {w.Regions.Count}");
        SealResidue(w);
        sim.Run(2);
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
            Assert.Equal(0.75, row.Inputs[1].QtyPerOutput);   // (2155) c328al 0.4→0.75
            Assert.DoesNotContain(row.Inputs, i => i.GoodId == Catalog.SulfuricAcidId || i.GoodId == Catalog.SodaAshId || i.GoodId == Catalog.HempId);
            Assert.True(double.IsFinite(row.Output) && double.IsFinite(row.LastInputFill));
            made += row.Output * row.LastInputFill;
        }
        Assert.True(rowsSeen >= 5, $"家内工業の紙の行が在る州が {rowsSeen}（5 以上を期待）");
        Assert.True(made > 0, $"家内工業の紙の実際に作った量（Output×LastInputFill の和）が {made:G6}");
    }

    /// <summary>(2087) 腕の前の反証（中）への答え：硫酸とソーダ灰の無い盤（日本の 1789 年・全ての州でその作り手の産出と在庫を毎日 0 に置く）。
    /// 化学の投入を要る作り手（木材パルプ製紙ほか・月の歩を通った物）は止まり（対照）、家内工業の紙だけが木と農業労働力で紙を作り続けることを見る。
    /// μ1〈紙の行の投入を財の表のまま〉では家内工業の紙の充足も 0 になり赤。μ5〈紙の行の生産性を 0〉は計画 Output を 0 に置くので追従で立たず赤（(2093)）。</summary>
    [Fact]
    public void 硫酸とソーダ灰の無い盤でも家内工業の紙は作り化学の投入を要る作り手は止まる()
    {
        var sim = new Simulation(NationConfig.Japan().ToScenario(1789), new NullAgent());
        var w = sim.World;
        int[] starved = [Catalog.SulfuricAcidId, Catalog.SodaAshId];
        SealResidue(w);   // 名残りの封じ（(2093)）
        for (int d = 0; d < 2 * Calendar.DaysPerQuarter; d++)
        {
            foreach (var r in w.Regions)
            {
                foreach (var p in r.Producers)
                    if (System.Array.IndexOf(starved, p.GoodId) >= 0) { p.Output = 0; p.Productivity = 0; p.Scale = 0; }
                foreach (int g in starved) r.Markets[g].Stock = 0;
            }
            sim.StepDay();
        }
        int chemRows = 0, chemLive = 0, hhRows = 0; double hhMade = 0; var diag = new System.Collections.Generic.List<string>();
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                // 対照は月の歩を通った作り手だけ（Scale か Output が 0 でない＝眠りの行は LastInputFill を更新しないので数えない）
                if ((p.Scale != 0 || p.Output != 0) && p.Inputs.Any(i => System.Array.IndexOf(starved, i.GoodId) >= 0))
                {
                    chemRows++;
                    if (p.LastInputFill > 0) { chemLive++; if (chemLive <= 6) diag.Add($"{r.Name}:{Catalog.Goods[p.GoodId].Name}/{p.RecipeName} fill={p.LastInputFill:G4} out={p.Output:G4} sc={p.Scale:G4} in=[{string.Join(",", p.Inputs.Select(i => Catalog.Goods[i.GoodId].Name))}] SA st={r.Markets[Catalog.SulfuricAcidId].Stock:G4} pr={r.Markets[Catalog.SulfuricAcidId].LastProduced:G4} SODA st={r.Markets[Catalog.SodaAshId].Stock:G4} pr={r.Markets[Catalog.SodaAshId].LastProduced:G4}"); }
                }
                if (p.GoodId == Catalog.PaperId && p.RecipeName == "家内工業")
                {
                    hhRows++;
                    Assert.True(double.IsFinite(p.Output) && double.IsFinite(p.LastInputFill));
                    hhMade += p.Output * p.LastInputFill;
                }
            }
        Assert.True(chemRows >= 5, $"対照：化学の投入を要る作り手が {chemRows}（5 以上を期待＝盤が空回りしていない）");
        Assert.True(chemLive == 0, $"対照：硫酸とソーダ灰を 0 にしても充足が正の作り手が {chemLive}／{chemRows}（盤が化学の投入を断てていない）\n{string.Join("\n", diag)}");
        Assert.True(hhRows >= 5, $"家内工業の紙の行が在る州が {hhRows}（5 以上を期待）");
        Assert.True(hhMade > 0, $"硫酸とソーダ灰の無い盤で家内工業の紙の実際に作った量（Output×LastInputFill の和）が {hhMade:G6}");
    }
}
