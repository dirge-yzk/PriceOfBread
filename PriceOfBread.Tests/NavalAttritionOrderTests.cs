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
        sim.Diplomacy.Step(c, 1);   // 開幕の同期＝艦の播種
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
        sim.Diplomacy.Step(c, 1);
        Scale(uk, 3.0); Scale(fr, 0.5);
        uk.DiscoveryLossQ = null; fr.DiscoveryLossQ = null;
        sim.Diplomacy.Wars.Add(new War { A = uk.SelfPower!, B = fr.SelfPower! });
        sim.Diplomacy.Step(c, 2);
        int sea = (int)WarDomain.Sea;
        Assert.Equal(1.0, uk.DiscoveryLossQ![sea] + fr.DiscoveryLossQ![sea], 12);
    }

    [Fact]
    public void 戦争が無ければ艦は1ビットも減らず海の損耗も積まない()
    {
        var a = Sunk(ukFirst: true, atWar: false);
        Assert.Equal((1.0, 1.0, 0.0, 0.0), a);
    }
}
