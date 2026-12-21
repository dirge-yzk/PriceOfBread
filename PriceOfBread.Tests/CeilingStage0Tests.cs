using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2166) c331c0 天井の段 0。事前登録 measurements/m2166_20261221/prereg_c0.txt [3]。
/// T1・T2：開幕の緊張のデータの検査（Diplomacy.SeedTension が 0〜100 の外を断る・world.json の rivalries が 0〜100）。
/// T3：議会の統制力を王権が押し戻す（CrownParliament.Step の ②）が 統制力×(1−率×差×正統性) の形であること。
/// 突然変異：M1 SeedTension の検査を外す → T1 赤・M3 ② の符号を反す（統制力×(1+…)）→ T3 赤。</summary>
public class CeilingStage0Tests
{
    [Fact]
    public void 開幕の緊張は0から100の外と非有限を断り内は初期の理由1本に置く()
    {
        var sim = new MultiNationSim([OpeningFixture.Named("フランス"), OpeningFixture.Named("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var a = sim.Nations[0].World.SelfPower!; var b = sim.Nations[1].World.SelfPower!;
        foreach (double ok in new[] { 0.0, 5.0, 60.0, 100.0 })
        {
            sim.Diplomacy.SeedTension(a, b, ok);
            Assert.Equal(ok, sim.Diplomacy.Tension(a, b));
        }
        foreach (double bad in new[] { -0.001, 100.001, 150.0, double.NaN, double.PositiveInfinity })
        {
            double before = sim.Diplomacy.Tension(a, b);
            Assert.Throws<ArgumentOutOfRangeException>(() => sim.Diplomacy.SeedTension(a, b, bad));
            Assert.Equal(before, sim.Diplomacy.Tension(a, b));
        }
    }

    [Fact]
    public void world_jsonの開幕の緊張は全組が0から100の内()
    {
        var rivals = WorldData.Setup().Rivalries;
        Assert.True(rivals.Count >= 11, $"対照の件数：{rivals.Count}");
        foreach (var r in rivals) Assert.True(r.Tension >= 0 && r.Tension <= 100, $"{r.A}-{r.B}={r.Tension}");
    }

    [Fact]
    public void 王権が議会の統制力を押し戻す量は統制力に比例する掛け算の形()
    {
        double Run(double pc0, out double crown, out double rep)
        {
            var w = new Simulation(NationConfig.France().ToScenario(5), new NullAgent()).World; var c = w.Coef;
            c.SummonParliamentRate = 0; c.ArmyPcPressure = 0;
            foreach (var p in w.AllPops()) { p.Consciousness = 1.0; Array.Clear(p.IdeologyShares); p.IdeologyShares[(int)Ideology.Traditionalism] = 1.0; }
            w.ParliamentControl = pc0; w.Legitimacy = 0.5; w.Seizure = SeizureForm.None;
            var agg = Ideologies.National(w);
            double S(Polity q) => Ideologies.SupportAt(agg, Ideologies.BasePolityCoord(q), c.IdeologyAffinitySlope);
            rep = Math.Max(S(Polity.ConstitutionalMonarchy), S(Polity.Republic));
            crown = Math.Max(S(Polity.Absolutist), Math.Max(S(Polity.Despotic), S(Polity.Shogunate)));
            Assert.True(w.Crown != CrownForm.None && crown > rep, $"前提：王権の支持が代議制を上回る crown={crown} rep={rep}");
            CrownParliament.Step(w, c);
            return w.ParliamentControl;
        }
        double after = Run(0.6, out double cr, out double rp);
        double expect = 0.6 * (1.0 - 0.04 * (cr - rp) * 0.5);
        Assert.True(Math.Abs(after - expect) <= 1e-12, $"after={after} expect={expect}");
        Assert.True(after < 0.6);
        double after2 = Run(0.3, out _, out _);   // 統制力が半分なら下げ幅も半分（引き算の固定幅ではない）
        Assert.True(Math.Abs((0.6 - after) - 2 * (0.3 - after2)) <= 1e-12, $"下げ幅 {0.6 - after} と {0.3 - after2}");
        double zero = Run(0.0, out _, out _);
        Assert.Equal(0.0, zero);
    }
}
