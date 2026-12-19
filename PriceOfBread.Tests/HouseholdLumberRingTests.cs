using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2076) c307lm 線 輪（建設の輪の入口）の機構の番人＝盤 1（事前登録 measurements/m2076_20261219_prereg_lm.txt の 5.）。
/// 根：製材所は席の道の作り手で、席は建設の完成でだけ増え、建設の束は建造物（製材 1.0＋石灰石 0.15）を読む＝輪の外から製材が入る道が無かった。
/// 形：家内工業の行（農家の手仕事）に製材〈木 1.0＋農業労働力 0.4〉を足した（Simulation.HouseholdGoods）。
/// 盤面は試験の中で置く：仏の世界（本土の 8 州）で席を置いた後、全ての州の席の道の製材所の席を 0・製材の在庫を 0 にし、4 四半期回す。
/// 期待は手で書いた値（投入の木 1.0・農業労働力 0.4）と観測の符号（作った量が正）で書く＝本体の表から作らない。
/// ⚠突然変異（measurements/m2076_20261219_mutation_lm.txt）：μ1 HouseholdGoods から製材を外す→赤／μ2 製材の行の投入を空にする→赤／μ3 製材の行の生産性を 0→赤。</summary>
public class HouseholdLumberRingTests
{
    private static bool SeatLumber(Producer p)
        => p.GoodId == Catalog.LumberId && p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p);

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
                if (p.GoodId == Catalog.LumberId && p.RecipeName == Simulation.HouseholdRecipeName) homeRows++;
            }
            r.Markets[Catalog.LumberId].Stock = 0;
        }
        Assert.True(seatRows >= 5, $"前提が崩れた：席の道の製材所の州が少ない（{seatRows}）");
        Assert.True(homeRows >= 5, $"家内工業の製材の行を持つ州が少ない（{homeRows}）");

        sim.Run(4);   // 開幕の建造物の在庫（州 0 で約 78）が尽きて建造物の作り手が作り始めるまで（使い捨ての読みで 3 四半期目から）
        var r0 = w.Regions[0];
        // 前提：州 0 の席の道の製材所の席は 0 に近いまま（民の小さな建て増しで 1 席未満は戻りうる＝開幕の約 30 席に比べて無いに等しい）
        Assert.All(r0.Producers.Where(SeatLumber), p => Assert.True(p.Scale < 1.0, $"前提が崩れた：席が戻った（{p.Scale}）"));
        double seatCap = r0.Producers.Where(SeatLumber).Sum(p => p.Capacity);
        var home = r0.Producers.Single(p => p.GoodId == Catalog.LumberId && p.RecipeName == Simulation.HouseholdRecipeName);
        // 投入は手書き：財の表の製材所と同じ木 1.0＋農家の時間（農業労働力 0.4）
        Assert.Equal(2, home.Inputs.Count);
        Assert.Equal((Catalog.TimberId, 1.0), (home.Inputs[0].GoodId, home.Inputs[0].QtyPerOutput));
        Assert.Equal((Catalog.FarmLaborId, 0.4), (home.Inputs[1].GoodId, home.Inputs[1].QtyPerOutput));
        Assert.True(home.Output > 0, $"家内工業の製材の行が作らない（計画 {home.Output}）");
        // 能力が正（農民の頭数×生産性の式から来る）＝計画の追従の名残り（能力 0 でも計画は数か月かけて下がる）で通らない形（μ3 の読み）
        Assert.True(home.Capacity > 0, $"家内工業の製材の行の能力が 0（{home.Capacity}）");
        // 席の道が作れる量（能力の和）を超えて製材が作られる＝超えた分は席の道の外（家内工業の行）から入った
        Assert.True(r0.Markets[Catalog.LumberId].LastProduced > seatCap, $"席の道の外から製材が入らない（作った {r0.Markets[Catalog.LumberId].LastProduced}・席の能力 {seatCap}）");
        Assert.True(r0.Markets[Catalog.BuildingId].LastProduced > 0, $"建造物が作られない（{r0.Markets[Catalog.BuildingId].LastProduced}）");
    }
}
