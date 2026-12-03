using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1559) 線 c175sc：国営の投資の州の上限と余地を消す（旗 <c>StateInvestCapOff</c>・技術水準と工業化度の段 6・1 回目）の単体の機構の試験。
/// 事前登録 <c>measurements/m1559_20261203_prereg_sc.txt</c>。材料 design_abolish_techind_1202.md :66・:102。裁定の台帳 A016。
/// 盤面は試験の中で置く（英の 1 州の世界・建設の束の在庫を手で置く）。期待は手の値（建造物 50÷2.3969 ほか＝BuildingGoodBundleTests と同じ手の値）で書き、本体の式を写さない。
/// 旗 0（何もしない実装）では T1 が赤（工業化度 9 の州は適格から外れ、重みは 0）。突然変異の表は事前登録 §5。
/// </summary>
public class StateInvestCapOffTests
{
    private static Simulation Make(double flag, ulong seed = 41)
    {
        var sc = NationConfig.Britain().ToScenario(seed, sharedWorld: true);
        var co = new Coefficients { StateInvestCapOff = flag };
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, co);
        return new Simulation(sc, new NullAgent());
    }

    private static Region CapitalRegion(World w) => w.Regions.First(r => r.CapitalEnabled && r.InvestorPopIndex >= 0);

    /// <summary>建設の束の在庫を手で置く（鋼・機械・セメント・製材 100・建造物 b）。既定の束（建造物＋機械）の手当＝min(b÷2.3969, 100÷0.15)。</summary>
    private static void Stock(Region r, double b)
    {
        r.Markets[Catalog.SteelId].Stock = 100; r.Markets[Catalog.MachineryId].Stock = 100; r.Markets[Catalog.CementId].Stock = 100; r.Markets[Catalog.LumberId].Stock = 100;
        r.Markets[Catalog.BuildingId].Stock = b;
    }

    private static void SetInd(Region r, double v) { r.Industrialization = v; r.OldVintageCapital = 0; r.StrandedVintage = 0; }

    /// <summary>T1 旗 1：工業化度 0 と 9（州の上限 5 の上）の州で、適格と重みが同じ（重みは束の手当だけ＝50÷2.3969）。</summary>
    [Fact]
    public void T1_旗1では工業化度0と9の州で適格と重みが同じ()
    {
        var w = Make(1.0).World; var r = CapitalRegion(w);
        Stock(r, 50);
        SetInd(r, 0.0);
        bool e0 = w.StateInvestEligible(r); double w0 = w.StateInvestWeight(r);
        SetInd(r, 9.0);
        Assert.True(r.TotalIndustrialization > w.Coef.IndustryInvestRegionCap, "前提が崩れた：州の上限の上に置けていない");
        bool e9 = w.StateInvestEligible(r); double w9 = w.StateInvestWeight(r);
        Assert.True(e0 && e9, $"旗 1 で適格が工業化度で変わった（0:{e0}・9:{e9}）");
        Assert.Equal(50 / 2.3969, w0, 9);
        Assert.Equal(50 / 2.3969, w9, 9);
    }

    /// <summary>T0 旗 0（今の規則の番人・焼き込みで消す）：工業化度 9 の州は適格から外れ重み 0・工業化度 0 の州の重みは余地 5×手当。</summary>
    [Fact]
    public void T0_旗0では州の上限で外れ重みは余地を掛ける()
    {
        var w = Make(0.0).World; var r = CapitalRegion(w);
        Stock(r, 50);
        SetInd(r, 0.0);
        Assert.True(w.StateInvestEligible(r));
        Assert.Equal(5.0 * (50 / 2.3969), w.StateInvestWeight(r), 9);
        SetInd(r, 9.0);
        Assert.False(w.StateInvestEligible(r));
        Assert.Equal(0.0, w.StateInvestWeight(r));
    }

    /// <summary>T2 旗 1（陽性の対照）：束の在庫を動かすと重みが動く（建造物 50→25 で 50÷2.3969→25÷2.3969・0 で 0）。工業化度 9 の州で見る。</summary>
    [Fact]
    public void T2_旗1では束の在庫を動かすと重みが動く()
    {
        var w = Make(1.0).World; var r = CapitalRegion(w);
        SetInd(r, 9.0);
        Stock(r, 50);
        double a = w.StateInvestWeight(r);
        Stock(r, 25);
        double b = w.StateInvestWeight(r);
        Stock(r, 0);
        double z = w.StateInvestWeight(r);
        Assert.Equal(50 / 2.3969, a, 9);
        Assert.Equal(25 / 2.3969, b, 9);
        Assert.Equal(0.0, z);
    }

    /// <summary>T3 旗 1・端：束の財の番号が州の市場の外を指す（最小の世界だけの枝）とき、重みは等しい重み 1.0（工業化度 0 でも 9 でも）。旗 0 は余地（5−工業化度）。</summary>
    [Fact]
    public void T3_束の財の番号が範囲外なら旗1は等しい重み1()
    {
        var w1 = Make(1.0).World; var r1 = CapitalRegion(w1);
        w1.Coef.SteelGoodId = r1.Markets.Length;
        SetInd(r1, 0.0); double a = w1.StateInvestWeight(r1);
        SetInd(r1, 9.0); double b = w1.StateInvestWeight(r1);
        Assert.Equal(1.0, a);
        Assert.Equal(1.0, b);
        var w0 = Make(0.0).World; var r0 = CapitalRegion(w0);
        w0.Coef.SteelGoodId = r0.Markets.Length;
        SetInd(r0, 2.0);
        Assert.Equal(3.0, w0.StateInvestWeight(r0), 12);
    }
}
