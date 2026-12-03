using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1587) c180fv 旗 <c>FactorySlots</c>（工場の器・既定 0）の機構の番人。盤面は試験の中で置く。期待は手計算のリテラル（l＝0.5・λ0＝7・FactoryVa＝0.06・労働の参照価格＝0.5）で作る。
/// 事前登録 measurements/m1587_20261204_prereg_fv.txt の T0〜T7。突然変異 μ1〜μ5 は measurements/m1587_20261204/mutation.txt。</summary>
public class FactorySlotTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious, ExternalPressure = 0.1,
    };

    private static Simulation Make(ulong seed, double slots, double years = 1.5)
    {
        var sim = new Simulation(Fr(seed), new NullAgent());
        sim.World.Coef.FactorySlots = slots;
        sim.World.Coef.SlotCapitalYears = years;
        return sim;
    }

    private static (Region r, List<Producer> ps) Four(World w)
    {
        foreach (var r in w.Regions)
        {
            var cand = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).Take(4).ToList();
            if (cand.Count == 4)
            {
                foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.SmoothedMargin = 0; p.LastInputFill = 1.0; p.HeadsLastMonth = 0; }
                return (r, cand);
            }
        }
        throw new Xunit.Sdk.XunitException("門が開いた適格な個体が 4 つ揃う州が無い");
    }

    /// <summary>手計算の B＝κ×(月 7 ÷ 0.5 ×(0.06＋0.5×0.5)×12)÷(束の参照の費用×1.67)＝κ×52.08÷(束×1.67)。束の参照の費用は表（RefPrices）から別の道で数える。</summary>
    private static double ExpectedB(Coefficients c, double years)
    {
        double bundle = c.BuildingGoodBundle > 0
            ? c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId]
            : c.ConsSteel * Catalog.RefPrices[c.SteelGoodId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId] + c.ConsCement * Catalog.RefPrices[c.CementGoodId] + c.ConsLumber * Catalog.RefPrices[c.LumberGoodId];
        return years * (7.0 / 0.5 * 0.31 * 12.0) / (bundle * 1.67);
    }

    [Fact]
    public void 旗は既定0_席の置きは済んでいない()
    {
        var c = new Coefficients();
        Assert.Equal(0.0, c.FactorySlots);
        Assert.Equal(1.5, c.SlotCapitalYears);
        var sim = Make(31, 0);
        sim.Run(1);
        Assert.All(sim.World.Regions, r => Assert.False(r.SlotsPlaced));
    }

    [Fact]
    public void T1_置きは直に代入_素のlで割る_Scale0の工場も置く_能力は頭数の式と一致()
    {
        var w = Make(32, 1).World;
        var (r, ps) = Four(w);
        ps[0].HeadsLastMonth = 10; ps[0].Scale = 0.3; ps[0].BuiltScale = 0.1; ps[0].ElecFill = 0.5;   // 電化した工場（実効の l は 0.5 より小さい）
        ps[1].HeadsLastMonth = 4; ps[1].Scale = 0;                                                    // Scale 0＝新÷旧の比が作れない
        ps[2].HeadsLastMonth = 0; ps[2].Scale = 0.7;                                                  // 頭数 0＝置かない
        Assert.False(r.SlotsPlaced);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        Assert.Equal(10 * ps[0].Productivity * 0.5 / 7.0, ps[0].Scale, 12);
        Assert.Equal(ps[0].Scale / 3.0, ps[0].BuiltScale, 12);                                        // 国営の比 0.1÷0.3 を保つ
        Assert.Equal(4 * ps[1].Productivity * 0.5 / 7.0, ps[1].Scale, 12);
        Assert.Equal(0.7, ps[2].Scale, 12);
        // 置いた次の月の能力＝頭数×Productivity×倍率（旗 0 の式）
        Assert.Equal(10 * ps[0].Productivity * 2.0, FactoryEquipment.SlotCapacity(ps[0], 2.0), 10);
        Assert.Equal(4 * ps[1].Productivity * 1.3, FactoryEquipment.SlotCapacity(ps[1], 1.3), 10);
        // 2 回目は置かない（Scale を変えても動かない）
        ps[0].Scale = 9; FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.Equal(9.0, ps[0].Scale, 12);
    }

    [Fact]
    public void T2_席は建った束をBで割った分だけ増える_和は保たれない_利幅に比例()
    {
        var w = Make(33, 1, 2.0).World;
        var (r, ps) = Four(w);
        ps[0].Scale = 0; ps[0].SmoothedMargin = 1.0;
        ps[1].Scale = 2.0; ps[1].SmoothedMargin = 3.0;
        ps[2].Scale = 1.0; ps[2].SmoothedMargin = -2.0;   // 赤字＝重み 0
        double sumBefore = ps.Sum(p => p.Scale);
        double b = ExpectedB(w.Coef, 2.0);
        double built = 0.26, add = built / b;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, built, null);
        Assert.Equal(add, given, 12);
        Assert.Equal(add * 0.25, ps[0].Scale, 12);
        Assert.Equal(2.0 + add * 0.75, ps[1].Scale, 12);
        Assert.Equal(1.0, ps[2].Scale, 12);
        Assert.Equal(sumBefore + add, ps.Sum(p => p.Scale), 12);   // Renormalize しない＝和が増える
    }

    [Fact]
    public void T3_頭数や人口を変えても席の能力は変わらない()
    {
        var w = Make(34, 1).World;
        var (r, ps) = Four(w);
        ps[0].Scale = 2.0;
        double c0 = FactoryEquipment.SlotCapacity(ps[0], 1.7);
        ps[0].HeadsLastMonth = 123;
        foreach (var p in r.Pops) p.Size *= 2;
        Assert.Equal(c0, FactoryEquipment.SlotCapacity(ps[0], 1.7), 12);
        Assert.Equal(2.0 * 7.0 / 0.5 * 1.7, c0, 10);
    }

    [Fact]
    public void T4_民間の席だけが減価する_国営の分は減らない()
    {
        var w = Make(35, 1).World;
        var (r, ps) = Four(w);
        ps[0].Scale = 3.0; ps[0].BuiltScale = 1.0;
        ps[1].Scale = 2.0; ps[1].BuiltScale = 0;
        ps[2].Scale = 1.0; ps[2].BuiltScale = 1.0;
        FactoryEquipment.DepreciateSlots(r, 0.1);
        Assert.Equal(1.0 + 2.0 * 0.9, ps[0].Scale, 12); Assert.Equal(1.0, ps[0].BuiltScale, 12);
        Assert.Equal(1.8, ps[1].Scale, 12);
        Assert.Equal(1.0, ps[2].Scale, 12); Assert.Equal(1.0, ps[2].BuiltScale, 12);
    }

    [Fact]
    public void T5_Scale0の工場にも利幅が正なら配られる()
    {
        var w = Make(36, 1).World;
        var (r, ps) = Four(w);
        ps[3].Scale = 0; ps[3].SmoothedMargin = 2.0;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.1, null);
        Assert.True(given > 0);
        Assert.Equal(given, ps[3].Scale, 12);
        Assert.Equal(0.0, ps[0].Scale, 12);
    }

    [Fact]
    public void T6_投入の届かない工場には配られない_重みが全て0なら等分()
    {
        var w = Make(37, 1).World;
        var (r, ps) = Four(w);
        ps[0].SmoothedMargin = 1.0; ps[0].LastInputFill = 0.0;
        ps[1].SmoothedMargin = 1.0; ps[1].LastInputFill = 1.0;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.1, null);
        Assert.Equal(0.0, ps[0].Scale, 12);
        Assert.Equal(given, ps[1].Scale, 12);
        // 投入の充足が部分的なら重みは 利幅×充足（0.25 : 1 → 0.2 : 0.8）
        var w4 = Make(37, 1).World;
        var (r4, hs) = Four(w4);
        hs[0].SmoothedMargin = 1.0; hs[0].LastInputFill = 0.25;
        hs[1].SmoothedMargin = 1.0; hs[1].LastInputFill = 1.0;
        double g4 = FactoryEquipment.DistributeSlots(r4, w4.Coef, 0.1, null);
        Assert.Equal(0.2 * g4, hs[0].Scale, 12);
        Assert.Equal(0.8 * g4, hs[1].Scale, 12);
        // 重みの和が 0（全員が利幅 0）なら候補に等分
        var w2 = Make(37, 1).World;
        var (r2, qs) = Four(w2);
        int cand = r2.Producers.Count(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r2, p) > 0 && !p.Bankrupt);
        double g2 = FactoryEquipment.DistributeSlots(r2, w2.Coef, 0.1, null);
        Assert.True(g2 > 0 && cand >= 4);
        Assert.Equal(g2 / cand, qs[0].Scale, 12);
        Assert.Equal(g2 / cand, qs[3].Scale, 12);
        // NaN の利幅は 0 側へ倒す
        var w3 = Make(37, 1).World;
        var (r3, zs) = Four(w3);
        zs[0].SmoothedMargin = double.NaN; zs[1].SmoothedMargin = 1.0;
        FactoryEquipment.DistributeSlots(r3, w3.Coef, 0.1, null);
        Assert.False(double.IsNaN(zs[0].Scale)); Assert.False(double.IsNaN(zs[1].Scale));
        Assert.Equal(0.0, zs[0].Scale, 12);
    }

    [Fact]
    public void T7_旗1で1四半期回すと置きが済み_能力は席の式_保存則と型のセーブの往復()
    {
        var sim = Make(38, 1);
        sim.Run(2);
        var w = sim.World;
        int placed = 0, checkedN = 0;
        foreach (var r in w.Regions)
        {
            if (r.SlotsPlaced) placed++;
            if (!r.SlotsPlaced) continue;
            foreach (var p in r.Producers)
            {
                Assert.False(double.IsNaN(p.Scale) || double.IsNaN(p.Capacity) || p.Scale < 0 || p.Capacity < 0);
                if (!FactoryEquipment.Eligible(p) || p.Bankrupt || !(p.HeadsLastMonth > 0)) continue;
                Assert.True(Math.Abs(p.Scale - p.HeadsLastMonth) <= 0.2 * p.HeadsLastMonth, $"席の頭数（月の頭の Scale）と今の Scale が離れすぎ {p.Scale} {p.HeadsLastMonth}");   // 席の頭数＝月の頭の Scale（その月の建設と減価の分だけ後でずれる）
                checkedN++;
            }
        }
        Assert.True(placed > 0 && checkedN > 5, $"置いた州 {placed}・調べた工場 {checkedN}");
    }

    [Fact]
    public void T8_助走の終わりに置きが済み_型のセーブの往復が同じ版で一致()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.World.Coef.FactorySlots = 1;
        sim.WarmupEconomy(2);
        int placed = sim.Nations.Sum(n => n.World.Regions.Count(r => r.SlotsPlaced));
        Assert.True(placed > 0, "助走の終わりの置きが 1 州も済んでいない");
        sim.Run(1);
        using var ms1 = new MemoryStream();
        SaveGame.Save(sim, ms1);
        ms1.Position = 0;
        var sim2 = SaveGame.Load(ms1);
        Assert.Equal(sim.Nations.SelectMany(n => n.World.Regions.Select(r => r.SlotsPlaced)), sim2.Nations.SelectMany(n => n.World.Regions.Select(r => r.SlotsPlaced)));
        using var ms2 = new MemoryStream();
        SaveGame.Save(sim2, ms2);
        Assert.Equal(ms1.ToArray(), ms2.ToArray());
    }
}
