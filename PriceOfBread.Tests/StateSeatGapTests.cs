using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1630) c190gd 国営の目標の棟を四捨五入で数え、建てる・売るは〈目標の席に近づく時だけ〉（旗 SlotWear の中・2 の⑯ の 2 回目）の機構の番人。(1953) c278fb で半棟の閾値を消し、G1〜G3・G6・G7 を比例の規則（不足だけ建てる）へ書き換えた。
/// 盤面は試験の中で置き、期待は手計算のリテラル（月の傷みの率 0.003・0.997^230＝0.50106・0.997^231＝0.49955）で作る。1 棟の席 u は FactoryEquipment.UnitSeats（G4 of StateSlotWearTests と同じ読み方）。
/// 事前登録 measurements/m1630_20261205_prereg_gd.txt の G1〜G6。突然変異 μ0〜μ5 は measurements/m1630_20261205/mutation.txt。</summary>
public class StateSeatGapTests
{
    /// <summary>着工できる州の国営の工場を 1 つ選び、国庫を満たす（盤面の置き方は StateSlotWearTests.G4 と同じ）。</summary>
    private static (World w, Region r, int ri, Producer p, double u) Pick()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        sim.Run(1);
        int tried = 0;
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced))
        {
            int ri = w.Regions.IndexOf(r);
            if (World.ConstructionAfford(r, w.Coef) < 0.15) continue;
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

    /// <summary>G1（(1953) c278fb で新しい規則へ書き換え・㉜ の改め）：目標 1・国営の席 1 棟の工場を WearSlots で傷める。1 か月（0.997 棟）で StepStateTargets が建て直しに入り、
    /// 工賃は満額×失った 0.003 棟（ρ＝不足÷u）。230 か月（0.50106 棟）でも同じく失った分だけ。旧の半棟の閾値（(1953) μ6）は 1 か月目に着工せず赤。手計算の傷みのリテラルは旧のまま。</summary>
    [Fact]
    public void G1_目標1の工場は傷んだ月に失った分だけ建て直しに入る()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = u; p.Scale = u + 1.0; p.StateTarget = 1;
        double full = World.FactoryPayPerDay(p.GoodId, w.Coef, out _);
        FactoryEquipment.WearSlots(r, 0.003, null);
        Assert.True(Math.Abs(p.BuiltScale / u - 0.997) < 1e-9, "1 か月の国営の席（棟）" + p.BuiltScale / u);
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft > 0, "目標 1 の工場が傷んだ月に建て直しに入らない");
        Assert.True(Math.Abs(p.ConstructionPayPerDay / (full * 0.003) - 1.0) < 1e-6, "工賃の比 " + p.ConstructionPayPerDay / full);
        p.ConstructionLeft = 0; p.ConstructionPayPerDay = 0;   // 盤面：工事を取り消して傷みを続ける
        for (int m = 2; m <= 230; m++) FactoryEquipment.WearSlots(r, 0.003, null);
        Assert.True(Math.Abs(p.BuiltScale / u - 0.50106) < 1e-5, "230 か月の国営の席（棟）" + p.BuiltScale / u);
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft > 0, "230 か月目に建て直しに入らない");
        Assert.True(Math.Abs(p.ConstructionPayPerDay / full - (1.0 - p.BuiltScale / u)) < 1e-9, "工賃の比 " + p.ConstructionPayPerDay / full);
    }

    /// <summary>G2（(1953) 書き換え）：端数の持分。目標 2 で国営の席 1.6 棟（失った 0.4 棟）は 0.4 棟だけ建て直し、完成の後は 2 棟ちょうど＝目標の席・目標は 2 のまま・翌月は建ても売りもしない。
    /// 旧の半棟の閾値（μ6）は 1.6 棟で着工せず赤。</summary>
    [Fact]
    public void G2_端数の持分は失った分だけ建て直し_完成の後は目標の席ちょうど()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 1.6 * u; p.Scale = 1.6 * u + 1.0; p.StateTarget = 2;
        w.StepStateSales(); w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(2.0, p.BuiltScale / u, 9);
        Assert.Equal(2, p.StateTarget);
        Assert.Equal(2, w.StateUnitsOf(p, r));
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標の席に届いたのにまた建てた");
        Assert.Equal(2.0, p.BuiltScale / u, 9);   // 売りもしない
    }

    /// <summary>G3（(1953) 書き換え）：目標 1 で 0.45 棟まで傷んだ工場の建て直しが完成した後（1 棟ちょうど）、目標は 1 のまま（完成の行の合わせ直しが目標を押し上げない）。</summary>
    [Fact]
    public void G3_完成の後の目標は傷む前の目標を超えない()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 0.45 * u; p.Scale = 0.45 * u + 1.0; p.StateTarget = 1;
        w.StepStateSales(); w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(1.0, p.BuiltScale / u, 9);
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
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(0.0, p.BuiltScale);
        Assert.Equal(0, p.StateTarget);
    }

    /// <summary>G6（(1953) 書き換え）：持分 1.3 棟・目標 1 の工場で AI と同じ〈棟＋1〉（棟は四捨五入で 1）を押すと目標 2＝目標の席 2 棟ちょうどまで建てて止まる（目標 2・棟 2・翌月は建てない）。
    /// 棟を切り上げで数える形は目標 3 を押して 2 回目も建てる＝赤。</summary>
    [Fact]
    public void G6_棟足す1は目標の席ちょうどまで建てて止まる()
    {
        var (w, r, ri, p, u) = Pick();
        p.BuiltScale = 1.3 * u; p.Scale = 1.3 * u + 1.0; p.StateTarget = 1;
        Assert.Equal(1, w.StateUnitsOf(p, r));
        Assert.True(w.SetStateTarget(ri, p.GoodId, w.StateUnitsOf(p, r) + 1));
        w.StepStateSales(); w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(2.0, p.BuiltScale / u, 9);
        Assert.Equal(2, p.StateTarget);
        Assert.Equal(2, w.StateUnitsOf(p, r));
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標 2 に届いたのにまた建てた");
    }

    /// <summary>G7（(1953) 書き換え）：目標 1・0.49 棟を建て直して 1 棟ちょうど。売れる盤面（G4 と同じ）でも、目標の席ちょうどなら建ても売りもしない（建てた翌月に売る振動をしない）。
    /// 対照：同じ盤面で目標 0 なら 1 棟を売る（1→0 棟）＝〈売らない〉が売れない盤面のせいでないことを同じ試験で確かめる。</summary>
    [Fact]
    public void G7_建て直した直後の持分は売れる盤面でも売らない_目標0なら売る()
    {
        var (w, r, _, p, u) = Pick();
        p.BuiltScale = 0.49 * u; p.Scale = 0.49 * u + 1.0; p.StateTarget = 1;
        w.StepStateSales(); w.StepStateTargets();
        Finish(w, p);
        Assert.Equal(1.0, p.BuiltScale / u, 9);
        Assert.Equal(1, p.StateTarget);
        p.LastRevenue = 100; p.LastCost = 10; p.SmoothedMargin = 0.1;
        var inv = r.Pops[r.InvestorPopIndex]; inv.SetSavings(1e12); inv.Militancy = 0;
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標の席ちょうどなのに建てた");
        Assert.Equal(1.0, p.BuiltScale / u, 9);
        Assert.Equal(1, p.StateTarget);
        p.StateTarget = 0;
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(0.0, p.BuiltScale / u, 9);
        Assert.Equal(0, p.StateTarget);
    }
}
