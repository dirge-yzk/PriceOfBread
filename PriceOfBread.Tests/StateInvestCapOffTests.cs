using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1559) 線 c175sc：国営の投資の州の上限と余地を消す（旗 <c>StateInvestCapOff</c>・技術水準と工業化度の段 6・1 回目）の単体の機構の試験。
/// 事前登録 <c>measurements/m1559_20261203_prereg_sc.txt</c>。材料 design_abolish_techind_1202.md :66・:102。裁定の台帳 A016。
/// 建設の束の在庫で州を重みづける形（T2・T3）は、信号が工場の儲けの和になって重みごと消えた（線 fx/investsignal）。残す性質＝州は工業化度で外れない。
/// (1572) c177fb：旗は焼き込んだ。州の上限を戻す突然変異（適格に TotalIndustrialization＜5 を戻す）で T1 が赤。突然変異の表は事前登録 m1572 §3。
/// </summary>
public class StateInvestCapOffTests
{
    private static Simulation Make(ulong seed = 41)
    {
        var sc = NationConfig.Britain().ToScenario(seed, sharedWorld: true);
        var co = new Coefficients();
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, co);
        return new Simulation(sc, new NullAgent());
    }

    private static Region CapitalRegion(World w) => w.Regions.First(r => r.CapitalEnabled && r.InvestorPopIndex >= 0);

    private static void SetInd(Region r, double v) { r.Industrialization = v; r.OldVintageCapital = 0; r.StrandedVintage = 0; }

    /// <summary>T1：工業化度 0 と 9（州の上限 5 の上）の州で、適格が同じ・その州の工場の儲けが信号に入る。</summary>
    [Fact]
    public void T1_工業化度0と9の州で適格と信号が同じ()
    {
        var w = Make().World; var r = CapitalRegion(w);
        foreach (var x in r.Producers) if (FactoryEquipment.Eligible(x)) { x.Scale = 2; x.LastRevenue = x.LastCost + 5; }
        SetInd(r, 0.0);
        bool e0 = w.StateInvestEligible(r); double s0 = w.FactoryPull();
        SetInd(r, 9.0);
        Assert.True(r.TotalIndustrialization > 5.0, "前提が崩れた：州の上限の上に置けていない");
        bool e9 = w.StateInvestEligible(r); double s9 = w.FactoryPull();
        Assert.True(e0 && e9, $"適格が工業化度で変わった（0:{e0}・9:{e9}）");
        Assert.True(s0 > 0, "前提：信号が立つ盤"); Assert.Equal(s0, s9);
    }
}
