using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2080) c308lm 線 輪（建設の輪の入口）の機構の番人＝盤 1（事前登録 measurements/m2080_20261219_prereg_lm.txt の 5.・(d)。元は (2076) c307lm の盤 1）。
/// 根：製材所は席の道の作り手で、席は建設の完成でだけ増え、建設の束は建造物（製材 1.0＋石灰石 0.15）を読む＝輪の外から製材が入る道が無かった。
/// 形：家内工業の行（農家の手仕事）に製材〈木 1.0＋農業労働力 0.4〉を足した（(2155) c328al 農の口 0.4→0.75）（Simulation.HouseholdGoods）。
/// 盤面は試験の中で置く：仏の世界（本土の 8 州）で席を置いた後、全ての州の席の道の製材所の席を 0・製材の在庫を 0 にし、4 四半期回す。
/// 作った量は〈計画 Output×その月の投入の充足 LastInputFill〉＝投入が届いて作った量で読む。計画 Output は盤で 0 に置いてから回す＝構築の値（30）の名残りでは通らない（(2089) c309hr）。
/// 期待は手で書いた値（投入の木 1.0・農業労働力 0.75＝(2155) c328al）と観測の符号で書く＝本体の表から作らない。
/// ⚠突然変異（measurements/m2080_20261219_mutation_lm.txt）：μ1 HouseholdGoods から製材を外す／μ2 製材の行の投入を空にする／μ3 製材の家内工業の行の投入の充足を 0／μ4 製材の行の生産性を 0／μ4b μ4＋能力の Assert を外す（(2089)：Output 0 の置きで赤）＝どれも赤。</summary>
public class HouseholdLumberRingTests
{
    private static bool SeatLumber(Producer p)
        => p.GoodId == Catalog.LumberId && p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p);

    private static bool HomeLumber(Producer p)
        => p.GoodId == Catalog.LumberId && p.RecipeName == Simulation.HouseholdRecipeName;

    [Fact]
    public void 製材所の席が0の州でも家内工業の製材が作られ建造物が作られる()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        var w = sim.World;
        sim.Run(1);   // 最初の月に席が置かれる（FactoryEquipment.PlaceSlots）
        int seatRows = 0, homeRows = 0;
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Producers)
            {
                if (SeatLumber(p)) { seatRows++; p.Scale = 0; p.BuiltScale = 0; p.StateTarget = 0; p.ConstructionLeft = 0; }
                if (HomeLumber(p)) homeRows++;
            }
            r.Markets[Catalog.LumberId].Stock = 0;
            // 構築の値の名残りを封じる：家内工業の製材の行の計画 Output（構築は 30・追従で数か月かけて下がるだけ）を 0 に置く＝生産性が正のときだけ追従で立つ
            foreach (var p in r.Producers.Where(HomeLumber)) p.Output = 0;
        }
        Assert.True(seatRows >= 5, $"前提が崩れた：席の道の製材所の州が少ない（{seatRows}）");
        Assert.True(homeRows >= 5, $"家内工業の製材の行を持つ州が少ない（{homeRows}）");

        sim.Run(4);   // 開幕の建造物の在庫（州 0 で約 78）が尽きて建造物の作り手が作り始めるまで（使い捨ての読みで 3 四半期目から）
        var r0 = w.Regions[0];
        // 前提：州 0 の席の道の製材所の席は 0 に近いまま（民の小さな建て増しで 1 席未満は戻りうる＝開幕の約 30 席に比べて無いに等しい）
        Assert.All(r0.Producers.Where(SeatLumber), p => Assert.True(p.Scale < 1.0, $"前提が崩れた：席が戻った（{p.Scale}）"));
        double seatCap = r0.Producers.Where(SeatLumber).Sum(p => p.Capacity);
        var home = r0.Producers.Single(HomeLumber);
        // 投入は手書き：財の表の製材所と同じ木 1.0＋農家の時間（農業労働力 0.75＝(2155) c328al 作物と家内工業の農の口）
        Assert.Equal(2, home.Inputs.Count);
        Assert.Equal((Catalog.TimberId, 1.0), (home.Inputs[0].GoodId, home.Inputs[0].QtyPerOutput));
        Assert.Equal((Catalog.FarmLaborId, 0.75), (home.Inputs[1].GoodId, home.Inputs[1].QtyPerOutput));
        // 能力が正（農民の頭数×生産性の式から来る）＝μ4 の読み（作った量の Assert も Output 0 の置きで μ4b で赤）
        Assert.True(home.Capacity > 0, $"家内工業の製材の行の能力が 0（{home.Capacity}）");
        // 家内工業の製材の行がその月に投入が届いて作った量が正（置いた 0 から追従で立った量＝μ4b・μ3：行と能力を残し投入の充足を 0 にすると赤）
        double homeMade = home.Output * home.LastInputFill;
        Assert.True(homeMade > 0, $"家内工業の製材の行が作らない（計画 {home.Output}・投入の充足 {home.LastInputFill}）");
        // 席の道の外（家内工業の行）から来た作った量だけで、席の道が作れる量（能力の和）を超える
        double outsideMade = r0.Producers.Where(HomeLumber).Sum(p => p.Output * p.LastInputFill);
        Assert.True(outsideMade > seatCap, $"席の道の外から製材が入らない（家内工業の作った量 {outsideMade}・席の能力 {seatCap}）");
        // 建造物も投入が届いて作った量（計画×投入の充足）で読む＝計画 Output は投入の充足を掛けずに市場へ入るので、LastProduced では製材が無くても正でありうる（事前登録の追記2 (3)）
        // これは前提の確かめで番人ではない：μ3c（μ3＋上の 2 つの Assert を外す）でも緑＝席の道の製材所の 1 席未満の残りで建造物は少し作られる。番人の役は上の 2 つ（μ3・μ3b で赤）（追記3 (2)）
        double buildMade = r0.Producers.Where(p => p.GoodId == Catalog.BuildingId).Sum(p => p.Output * p.LastInputFill);
        Assert.True(buildMade > 0, $"建造物が投入の届いた量で作られない（{buildMade}）");
    }
}
