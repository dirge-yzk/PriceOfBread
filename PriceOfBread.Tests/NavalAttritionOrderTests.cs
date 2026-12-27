using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>交戦の艦の摩耗は、全ての国の艦・熟練・居場所を写し終えてから全ての国の割合を出し、まとめて沈める＝国の並びを因果にしない。
/// 盤面：英仏の 2 国（内戦と自発的な宣戦は無い）。同期を 1 回かけた後に両国の艦を違う倍率で増やす＝〈前の歩の写し〉と〈今の艦〉がずれた形にしてから、外交の 1 か月を回す。</summary>
public class NavalAttritionOrderTests
{
    private static (double Uk, double Fr, double SeaUk, double SeaFr) Sunk(bool ukFirst, bool atWar)
    {
        NationConfig u = OpeningFixture.Named("イギリス"), f = OpeningFixture.Named("フランス");
        var sim = new MultiNationSim(ukFirst ? [u, f] : [f, u], seed: 1789, coef: new Coefficients());
        var c = sim.Coef; c.WarDeclareTension = 1e9;
        Rich(sim); sim.Diplomacy.Step(c, 1);   // 開幕の同期＝艦の播種
        World uk = sim.Nations[ukFirst ? 0 : 1].World, fr = sim.Nations[ukFirst ? 1 : 0].World;
        Scale(uk, 3.0); Scale(fr, 0.5);
        uk.DiscoveryLossQ = null; fr.DiscoveryLossQ = null;
        if (atWar) sim.Diplomacy.Wars.Add(new War { A = uk.SelfPower!, B = fr.SelfPower! });
        double[] u0 = Units(uk), f0 = Units(fr);
        Assert.True(u0[0] > 0 && f0[0] > 0, "前提：両国に艦が在る");
        sim.Diplomacy.Step(c, 2);
        int sea = (int)WarDomain.Sea;
        return (Units(uk)[0] / u0[0], Units(fr)[0] / f0[0], uk.DiscoveryLossQ?[sea] ?? 0, fr.DiscoveryLossQ?[sea] ?? 0);
    }

    /// <summary>開幕の盤は決算が 1 度も無い＝上の端の税（軍の枠の元）が 0 なので、艦の播種が枠で切られない額を置く。</summary>
    private static void Rich(MultiNationSim sim) { foreach (var n in sim.Nations) n.World.LastTaxTopPerMonth = new MoneyPerMonth(1e12); }

    private static void Scale(World w, double k)
    {
        foreach (var r in w.Regions) if (r.FleetUnits is { } fu) for (int i = 0; i < fu.Length; i++) fu[i] *= k;
    }

    private static double[] Units(World w) => w.Regions[0].FleetUnits!;

    [Fact]
    public void 沈む割合は国の並びを逆にしてもビットで同じ()
    {
        var a = Sunk(ukFirst: true, atWar: true); var b = Sunk(ukFirst: false, atWar: true);
        Assert.True(a.SeaUk > 0 && a.SeaFr > 0, "前提：両国の艦が沈む");
        Assert.True(a.SeaFr > a.SeaUk, "艦の少ない側が大きい割合で沈む");
        Assert.Equal(BitConverter.DoubleToInt64Bits(a.SeaUk), BitConverter.DoubleToInt64Bits(b.SeaUk));
        Assert.Equal(BitConverter.DoubleToInt64Bits(a.SeaFr), BitConverter.DoubleToInt64Bits(b.SeaFr));
    }

    /// <summary>割合の中身：同じ盤面の両国の敵支配度は、同じ海盆で 1 を分け合う（英の敵支配度＋仏の敵支配度＝1）。片方が前の歩の艦を読む形ではこの和が崩れる。</summary>
    [Fact]
    public void 両国が同じ盤面の艦を読む()
    {
        NationConfig u = OpeningFixture.Named("イギリス"), f = OpeningFixture.Named("フランス");
        var sim = new MultiNationSim([u, f], seed: 1789, coef: new Coefficients());
        var c = sim.Coef; c.WarDeclareTension = 1e9;
        World uk = sim.Nations[0].World, fr = sim.Nations[1].World;
        // 両国の港を同じ海盆に置く＝居場所は 1 つの海盆だけ
        foreach (var w in new[] { uk, fr }) { w.SelfPower!.ColonyList.Clear(); foreach (var r in w.Regions) r.SeaBasin = Basin.Atlantic; }
        Rich(sim); sim.Diplomacy.Step(c, 1);
        Scale(uk, 3.0); Scale(fr, 0.5);
        uk.DiscoveryLossQ = null; fr.DiscoveryLossQ = null;
        sim.Diplomacy.Wars.Add(new War { A = uk.SelfPower!, B = fr.SelfPower! });
        sim.Diplomacy.Step(c, 2);
        int sea = (int)WarDomain.Sea;
        Assert.Equal(1.0, uk.DiscoveryLossQ![sea] + fr.DiscoveryLossQ![sea], 12);
    }

    /// <summary>敵の居ない国は、よその 2 国が戦っていても艦が 1 ビットも減らず、海の損耗も積まない（対照＝戦う 2 国は減る）。</summary>
    [Fact]
    public void 敵の居ない国の艦はよその戦争で1ビットも減らない()
    {
        var sim = new MultiNationSim([OpeningFixture.Named("ロシア"), OpeningFixture.Named("イギリス"), OpeningFixture.Named("フランス")], seed: 1789, coef: new Coefficients());
        var c = sim.Coef; c.WarDeclareTension = 1e9;
        Rich(sim); sim.Diplomacy.Step(c, 1);
        World ru = sim.Nations[0].World, uk = sim.Nations[1].World, fr = sim.Nations[2].World;
        ru.Regions[0].FleetUnits = (double[])Units(fr).Clone();   // 艦を盤に直に置く（開幕のロシアの艦の有無に頼らない）
        foreach (var w in new[] { ru, uk, fr }) w.DiscoveryLossQ = null;
        sim.Diplomacy.Wars.Add(new War { A = uk.SelfPower!, B = fr.SelfPower! });
        double Hulls(World w) { double h = 0; foreach (var r in w.Regions) if (r.FleetUnits is { } fu) foreach (double u in fu) h += u; return h; }
        double r0 = Hulls(ru), u0 = Hulls(uk), f0 = Hulls(fr);
        Assert.True(r0 > 0 && u0 > 0 && f0 > 0, "前提：3 国に艦が在る");
        sim.Diplomacy.Step(c, 2);
        Assert.False(sim.Diplomacy.Wars.Exists(w => w.A == ru.SelfPower || w.B == ru.SelfPower), "前提：ロシアは誰とも戦っていない");
        Assert.True(Hulls(uk) < u0 && Hulls(fr) < f0, "対照：戦う 2 国の艦は沈む");
        Assert.Equal(BitConverter.DoubleToInt64Bits(r0), BitConverter.DoubleToInt64Bits(Hulls(ru)));
        Assert.Equal(0.0, ru.DiscoveryLossQ?[(int)WarDomain.Sea] ?? 0);
    }

    [Fact]
    public void 戦争が無ければ艦は1ビットも減らず海の損耗も積まない()
    {
        var a = Sunk(ukFirst: true, atWar: false);
        Assert.Equal((1.0, 1.0, 0.0, 0.0), a);
    }
}
