using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2002) 線 c288cq：闘争度の目標の徴兵の項を、徴兵の法（選抜以上）と外国との戦争に絞る形の機構の番人。事前登録 measurements/m2002_20261217_prereg_cq.txt。
/// C1＝外国と戦時・志願兵の法の国で項が 0。C2・C2s＝外国と戦時・皆兵と選抜の国で、項が旧の式（4×州の兵÷(兵＋庶民)）とビットで同じ。
/// C3＝内戦だけの国で項が 0。C4＝内戦と外国の戦争が重なる国で項が立つ（C2 と同じ値）。
/// 期待値はテストの側で組む（係数のリテラル 4.0 と、州の兵と庶民の人数を自分で数える）。盤面：仏 1789＋英・中核 1・食は満ちる・州の外国の分 0・闘争度の速さ 1・州ごとに兵を庶民の 5% に置く。
/// (2432) terms は試験の側の口 MilTerms.Of（ConscriptWarNow を直に呼ぶ）なので、歩の後の p.Militancy も見て、政治の歩の戦時の読み（Politics.Step の atWarNow）を見張る。速さ 1・初め 0・飢え 0＝歩の後の闘争度は目標。
/// 突然変異（measurements/m2002_20261217/mut_*.txt）：法の門を外す→C1 赤・内戦を除かない→C3 赤・門を皆兵だけに→C2s 赤・内戦が 1 つでもあれば消す→C4 赤。
/// </summary>
[Collection("Instruments")]
public class ConscriptWarGateTests
{
    private enum WarKind { Foreign, Civil, Both }

    private static (MultiNationSim Sim, World W) Board(ConscriptionLaw law, WarKind kind)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        var w = sim.Nations[0].World; var c = w.Coef;
        c.ConsciousnessSpeed = 0; c.MilitancySpeed = FractionPerQuarter.FromQuarter(1.0);
        foreach (var r in w.Regions)
        {
            if (r.Rule.Length == 4) r.Rule[2] = 0;
            double com = 0;
            foreach (var p in r.Pops) { p.Militancy = 0; p.CoreEthnicShare = new Share(1.0); p.FoodNeed = 1.0; p.FoodMet = 1.0; p.FoodRef = 1.0; if (p.IsCommoner) com += p.Size; }
            foreach (var p in r.Pops) if (p.IsSoldier) p.Size = 0.05 * com;
        }
        w.ConscriptionLaw = law;
        sim.Diplomacy.Wars.Clear();
        var me = w.SelfPower!; var foe = sim.Nations[1].World.SelfPower!;
        if (kind != WarKind.Civil) sim.Diplomacy.Wars.Add(new War { A = me, B = foe, Score = 0.0 });
        if (kind != WarKind.Foreign) sim.Diplomacy.Wars.Add(new War { A = me, B = new Power { Name = "反乱" }, CivilWarParent = me });
        Assert.True(w.AtWarNow);
        Assert.Equal(kind != WarKind.Foreign, w.InCivilWar);
        return (sim, w);
    }

    private static bool Mass(Pop p) => p.IsCommoner && !p.IsModernElite;

    /// <summary>旧の式＝4.0×州の兵÷(兵＋庶民)（テストの側で数える）。大衆でない層は 0。</summary>
    private static List<double> OldTerms(World w)
    {
        var e = new List<double>();
        foreach (var r in w.Regions)
        {
            double s = 0, k = 0;
            foreach (var p in r.Pops) { if (p.IsSoldier) s += p.Size; else if (p.IsCommoner) k += p.Size; }
            double sh = s + k > 1e-9 ? s / (s + k) : 0;
            foreach (var p in r.Pops) e.Add(Mass(p) ? 4.0 * sh : 0.0);
        }
        return e;
    }

    private static int Stood(List<double> e) { int n = 0; foreach (var v in e) if (v > 0.1) n++; return n; }

    [Fact]
    public void C1_外国と戦時でも志願兵の国では徴兵の項が立たない()
    {
        var (_, w) = Board(ConscriptionLaw.Volunteer, WarKind.Foreign);
        var old = OldTerms(w);
        Assert.True(Stood(old) > 20, $"対照：旧の式で項が立つ大衆の POP {Stood(old)}");
        var terms = MilTerms.Of(w);
        Politics.Step(w, w.Coef);
        foreach (var p in w.AllPops()) { Assert.Equal(0.0, terms[p].Loss); Assert.Equal(0.0, p.Militancy); }   // (2432) 政治の歩そのものの戦時の読み（闘争度＝目標）
    }

    [Theory]
    [InlineData(ConscriptionLaw.Universal)]
    [InlineData(ConscriptionLaw.Selective)]
    public void C2_外国と戦時の徴兵の国では項が旧の式とビットで同じ(ConscriptionLaw law)
    {
        var (_, w) = Board(law, WarKind.Foreign);
        var old = OldTerms(w);
        Assert.True(Stood(old) > 20, $"対照：項が立つ大衆の POP {Stood(old)}");
        var terms = MilTerms.Of(w);
        Politics.Step(w, w.Coef);
        int i = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { Assert.Equal(Math.Min(1.0, old[i]), p.Militancy); Assert.Equal(old[i++], terms[p].Loss); }   // (2432) 闘争度＝目標（飢え 0）
    }

    [Fact]
    public void C3_内戦だけの国では徴兵の項が立たない()
    {
        var (_, w) = Board(ConscriptionLaw.Universal, WarKind.Civil);
        var old = OldTerms(w);
        Assert.True(Stood(old) > 20, $"対照：旧の式で項が立つ大衆の POP {Stood(old)}");
        var terms = MilTerms.Of(w);
        Politics.Step(w, w.Coef);
        foreach (var p in w.AllPops()) { Assert.Equal(0.0, terms[p].Loss); Assert.Equal(0.0, p.Militancy); }   // (2432) 政治の歩そのものの戦時の読み（闘争度＝目標）
    }

    [Fact]
    public void C4_内戦と外国の戦争が重なる国では項が立つ()
    {
        var (_, w) = Board(ConscriptionLaw.Universal, WarKind.Both);
        var old = OldTerms(w);
        Assert.True(Stood(old) > 20, $"対照：項が立つ大衆の POP {Stood(old)}");
        var terms = MilTerms.Of(w);
        Politics.Step(w, w.Coef);
        int i = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { Assert.Equal(Math.Min(1.0, old[i]), p.Militancy); Assert.Equal(old[i++], terms[p].Loss); }   // (2432) 闘争度＝目標（飢え 0）
    }
}
