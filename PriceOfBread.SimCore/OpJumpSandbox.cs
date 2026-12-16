using System;
using System.Collections.Generic;

namespace PriceOfBread.SimCore;

/// <summary>(lx 2026-12-16 opjump・砂場・main に入れない) 開幕の跳ねの調査の旗。どれも未設定なら今の道のまま（1 命令も変わらない）。
/// POB_OPJ_FREEZE=1：助走中（WarmupFrozen の間）だけ、農村と都市の移り（PopDecision.Run）と社会移動（Meritocracy.Step）を飛ばし、
///   工場は助走中も席の道を通す（FactoryEquipment.On の warmFrozen を外す＝最初の EconomyStep で PlaceSlots が今の頭数＝world.json の頭数から席を置く）。
/// POB_OPJ_HANDCRAFT=1：構築の時に、綿布・小麦粉・パン・製材・帆布・帆船・紙を職人の行（自営・労働を買わない）でも作れるようにする。
///   投入は同じ財の今の工場の行の投入から労働（労働力・高度労働力・農家の時間）を除いた物を写す。生産性と自己費用は既存の職人の行と同じ。</summary>
public static class OpJump
{
    public static readonly bool Freeze = Environment.GetEnvironmentVariable("POB_OPJ_FREEZE") == "1";
    public static readonly bool Handcraft = Environment.GetEnvironmentVariable("POB_OPJ_HANDCRAFT") == "1";

    internal static readonly int[] HandcraftGoods =
    [
        Catalog.CottonClothId, Catalog.FlourId, Catalog.BreadId, Catalog.LumberId, Catalog.CanvasId, Catalog.SailingShipId, Catalog.PaperId,
    ];

    /// <summary>助走中に移りと社会移動を飛ばすか。</summary>
    internal static bool SkipWarmMoves(World w) => Freeze && w.WarmupFrozen;

    /// <summary>工場の席の道の判定に渡す warmFrozen（旗の時は助走中も席の道）。</summary>
    internal static bool EquipWarmFrozen(bool warmFrozen) => warmFrozen && !Freeze;

    /// <summary>職人の行を足す（職人の行が既にある構築だけ・その財の工場の行がある財だけ）。</summary>
    internal static void AddHandcraft(List<Producer> producers)
    {
        if (!Handcraft) return;
        int artisanIdx = -1; double scale = 0;   // scale＝既存の職人の行の生産性÷財の素の生産性（＝FullChainProductivityScale×HandcraftProductivityRatio をそのまま写す）
        foreach (var p in producers) if (p.RecipeName == Improvement.ArtisanRecipeName) { artisanIdx = p.LaborPopIndex; scale = p.Productivity / Catalog.Goods[p.GoodId].Productivity; break; }
        if (artisanIdx < 0 || !(scale > 0)) return;
        foreach (int gid in HandcraftGoods)
        {
            Producer? fac = null;
            foreach (var p in producers) if (p.GoodId == gid && p.BuysLabor) { fac = p; break; }
            if (fac is null) continue;
            if (producers.Exists(p => p.GoodId == gid && p.RecipeName == Improvement.ArtisanRecipeName)) continue;
            var inputs = new List<Input>();
            foreach (var inp in fac.Inputs)
                if (inp.GoodId != Catalog.LaborId && inp.GoodId != Catalog.AdvLaborId && inp.GoodId != Catalog.FarmLaborId) inputs.Add(inp);
            var d = Catalog.Goods[gid];
            producers.Add(new Producer
            {
                GoodId = gid, RecipeName = Improvement.ArtisanRecipeName,
                Productivity = d.Productivity * scale,
                Output = 30, Scale = 1.0, MarginalCost = Simulation.HandcraftSelfCost,
                LaborPopIndex = artisanIdx, OwnerPopIndex = artisanIdx, RentShare = default,
                Inputs = [.. inputs],
            });
        }
    }
}
