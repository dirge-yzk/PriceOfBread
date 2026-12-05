using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1630) c190gd 国営の目標の棟を四捨五入で数え、建てる・売るは〈目標の席に近づく時だけ〉（旗 SlotWear の中・2 の⑯ の 2 回目）の機構の番人。
/// 盤面は試験の中で置き、期待は手計算のリテラル（月の傷みの率 0.003・0.997^230＝0.50106・0.997^231＝0.49955）で作る。1 棟の席 u は FactoryEquipment.UnitSeats（G4 of StateSlotWearTests と同じ読み方）。
/// 事前登録 measurements/m1630_20261205_prereg_gd.txt の G1〜G6。突然変異 μ0〜μ5 は measurements/m1630_20261205/mutation.txt。</summary>
public class StateSeatGapTests
{
    /// <summary>着工できる州の国営の工場を 1 つ選び、国庫を満たす（盤面の置き方は StateSlotWearTests.G4 と同じ）。</summary>
    private static (World w, Region r, int ri, Producer p, double u) Pick(double slotWear = 1.0)
    {
        var sim = FactorySlotLinkTests.Make(1); var w = sim.World;
        w.Coef.SlotWear = slotWear;
        sim.Run(1);
        int tried = 0;
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced))
        {
            int ri = w.Regions.IndexOf(r);
            if (World.ConstructionAfford(w, r) < w.Coef.FactoryStartAffordFloor) continue;
            foreach (var p in r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && p.ConstructionLeft <= 0 && Discovery.Gate(r, p) > 0).ToList())
            {
                if (!ReferenceEquals(World.FindFactory(r, p.GoodId), p)) continue;
                tried++;
                w.SetTreasuryRaw(1e9);
                double u = FactoryEquipment.UnitSeats(p, w.Coef, true);
                Assert.True(u > 1e-6, "1 棟の席 " + u);
                return (w, r, ri, p, u);
            }
        }
        throw new Xunit.Sdk.XunitException($"着工できる州と財が無い（試した {tried}）");
    }

    private static void Finish(World w, Producer p)
    {
        Assert.True(p.ConstructionLeft > 0, "着工していない");
        p.ConstructionLeft = 1e-12;   // 盤面：工事の残りを 1 日で終わる量に置く（進み方の式は読まない）
        w.StepConstruction(1);
        Assert.True(p.ConstructionLeft <= 0, "工事が完成していない");
    }

    /// <summary>G1：目標 1・国営の席 1 棟の工場を WearSlots で傷める。230 か月（0.50106 棟）では建て直さず、231 か月（0.49955 棟）で StepStateTargets が着工する。
    /// 旧の切り上げ（棟 1＝目標）では 0 になるまで着工しない＝赤（G5 と μ0・μ5）。</summary>
    [Fact]
    public void G1_目標1の工場は半棟を割った月に建て直しに入る()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = u; p.Scale = u + 1.0; p.StateTarget = 1;
        for (int m = 1; m <= 230; m++) FactoryEquipment.WearSlots(r, 0.003, null);
        Assert.True(Math.Abs(p.BuiltScale / u - 0.50106) < 1e-5, "230 か月の国営の席（棟）" + p.BuiltScale / u);
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "半棟を割る前に着工した");
        FactoryEquipment.WearSlots(r, 0.003, null);
        Assert.True(Math.Abs(p.BuiltScale / u - 0.49955) < 1e-5, "231 か月の国営の席（棟）" + p.BuiltScale / u);
        Assert.Equal(0, w.StateUnitsOf(p, r));
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft > 0, "目標 1 の工場が半棟を割っても建て直しに入らない");
    }

    /// <summary>G2：端数の持分。目標 2 で国営の席 1.6 棟（失った 0.4 棟＜半棟）は建て直さない。1.4 棟（失った 0.6 棟）は建て直し、完成の後は 2.4 棟＝目標の席との差は 0.4 棟（半棟以下）・目標は 2 のまま。
    /// 差が少しでもあれば建てる形（μ4）は 1.6 棟で着工して赤。</summary>
    [Fact]
    public void G2_端数の持分は失った分が半棟以下なら建てず_建てた後の差は半棟以下()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 1.6 * u; p.Scale = 1.6 * u + 1.0; p.StateTarget = 2;
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "失った 0.4 棟で 1 棟を建てた");
        p.BuiltScale = 1.4 * u; p.Scale = 1.4 * u + 1.0;
        w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(2.4, p.BuiltScale / u, 9);
        Assert.Equal(2, p.StateTarget);
        Assert.Equal(2, w.StateUnitsOf(p, r));
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標の席を 0.4 棟超えたのにまた建てた");
        Assert.Equal(2.4, p.BuiltScale / u, 9);   // 売りもしない（差 0.4 棟＜1 棟の半分）
    }

    /// <summary>G3：目標 1 で 0.45 棟まで傷んだ工場の建て直しが完成した後（1.45 棟）、目標は 1 のまま（完成の行の max が棟を切り上げで数えると 2 へ上がる＝μ1 で赤）。</summary>
    [Fact]
    public void G3_完成の後の目標は傷む前の目標を超えない()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 0.45 * u; p.Scale = 0.45 * u + 1.0; p.StateTarget = 1;
        w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(1.45, p.BuiltScale / u, 9);
        Assert.Equal(1, p.StateTarget);
        Assert.Equal(1, w.StateUnitsOf(p, r));
    }

    /// <summary>G4：1 棟に満たない国営の持分（0.3 棟）は棟 0 と数えるが、目標 0 なら月の駆動（StepStateTargets）が売り切る＝(1602) の切り上げの理由を保つ。
    /// 売りの側を棟の大小に戻す形（μ2）と、駆動の入口を〈目標≠棟〉に戻す形（μ3）で赤。盤面：黒字・資本家の資金は十分・不満 0。</summary>
    [Fact]
    public void G4_棟0と数える端数の持分も目標0なら月の駆動で売り切る()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 0.3 * u; p.Scale = 0.3 * u + 1.0; p.StateTarget = 0;
        p.LastRevenue = 100; p.LastCost = 10; p.SmoothedMargin = 0.1;
        var inv = r.Pops[r.InvestorPopIndex]; inv.SetSavings(1e12); inv.Militancy = 0;
        Assert.Equal(0, w.StateUnitsOf(p, r));
        w.StepStateTargets();
        Assert.Equal(0.0, p.BuiltScale);
        Assert.Equal(0, p.StateTarget);
    }

    /// <summary>G5：旗 SlotWear 0 の対照。G1 と同じ 0.49955 棟・目標 1 の盤面で、旧の切り上げの棟は 1＝目標＝着工しない（G1 の新しい規則は旗 0 で赤）。</summary>
    [Fact]
    public void G5_旗SlotWear0では切り上げのまま半棟を割っても建て直さない()
    {
        var (w, r, _, p, u) = Pick(0.0);
        Assert.Equal(0.0, w.Coef.SlotWear);
        p.BuiltScale = 0.49955 * u; p.Scale = 0.49955 * u + 1.0; p.StateTarget = 1;
        Assert.Equal(1, w.StateUnitsOf(p, r));
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "旗 0 で旧の規則が動いていない");
    }

    /// <summary>G6：建て直しの後の持分（1.3 棟）で AI と同じ〈棟＋1〉を押すと、棟は 1（四捨五入）＝目標 2 で 1 回だけ建て、2.3 棟で止まる（目標 2・棟 2）。
    /// 棟を切り上げで数える形（μ1）は 1.3 棟を 2 棟と数えて目標 3 を押し、2 回目も建てる＝赤。</summary>
    [Fact]
    public void G6_棟と目標の数えが同じなので棟足す1は1棟だけ建てる()
    {
        var (w, r, ri, p, u) = Pick();
        p.BuiltScale = 1.3 * u; p.Scale = 1.3 * u + 1.0; p.StateTarget = 1;
        Assert.Equal(1, w.StateUnitsOf(p, r));
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標どおりの持分で着工した");
        Assert.True(w.SetStateTarget(ri, p.GoodId, w.StateUnitsOf(p, r) + 1));
        Finish(w, p);
        Assert.Equal(2.3, p.BuiltScale / u, 9);
        Assert.Equal(2, p.StateTarget);
        Assert.Equal(2, w.StateUnitsOf(p, r));
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標 2 に届いたのにまた建てた");
    }

    /// <summary>G7（追記 2）：目標 1・0.49 棟を建て直して 1.49 棟。売れる盤面（G4 と同じ）でも、目標の席を 0.49 棟超えただけでは売らない＝建てると売るの間に幅がある（建てた翌月に売る振動をしない）。
    /// 対照：同じ盤面で目標 0 なら 1 棟を売る（1.49→0.49 棟）＝〈売らない〉が売れない盤面のせいでないことを同じ試験で確かめる。売りの閾値を 0.3 にする形（μ6）で赤。</summary>
    [Fact]
    public void G7_建て直した直後の持分は売れる盤面でも売らない_目標0なら売る()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 0.49 * u; p.Scale = 0.49 * u + 1.0; p.StateTarget = 1;
        w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(1.49, p.BuiltScale / u, 9);
        Assert.Equal(1, p.StateTarget);
        p.LastRevenue = 100; p.LastCost = 10; p.SmoothedMargin = 0.1;
        var inv = r.Pops[r.InvestorPopIndex]; inv.SetSavings(1e12); inv.Militancy = 0;
        w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標の席を超えたのに建てた");
        Assert.Equal(1.49, p.BuiltScale / u, 9);
        Assert.Equal(1, p.StateTarget);
        p.StateTarget = 0;
        w.StepStateTargets();
        Assert.Equal(0.49, p.BuiltScale / u, 9);
        Assert.Equal(0, p.StateTarget);
    }
}
