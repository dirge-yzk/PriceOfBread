using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1708) c209ma 列強の調停を拒んだ側が、調停した列強と同盟中なら宣戦しない（旗 <see cref="Coefficients.MediationSparesAlly"/>）。
/// 事前登録 measurements/m1708_20261208_prereg_ma.txt [4] の T1〜T7。盤面は試験の中で置く（同盟は私有の同盟の表へ反射で置く・InvadeSparesAllyTests と同じ作法）。
/// 拒否は戦勝点で起こす（勝っている側は手放さない＝winning が敷居を超える）・応じる側は持ちこたえる力と厭戦を 0 と線に置く。
/// 期待は盤面に置いた同盟の有無と旗から手で書き、門の式を期待の側で写さない。旗は各試験が sim.Coef と全ての国の World.Coef の両方へ置く。</summary>
[Collection("Instruments")]
public class MediationSparesAllyTests
{
    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    private static void SetFlag(MultiNationSim sim, double f)
    {
        sim.Coef.MediationSparesAlly = f;
        foreach (var n in sim.Nations) n.World.Coef.MediationSparesAlly = f;
    }

    private static void Ally(Diplomacy d, Power a, Power b)
    {
        var set = (HashSet<long>)typeof(Diplomacy).GetField("_alliance", NP)!.GetValue(d)!;
        set.Add((long)typeof(Diplomacy).GetMethod("Key", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [a, b])!);
    }

    private static void Mediate(MultiNationSim sim, Power g, War war) =>
        typeof(Diplomacy).GetMethod("ExecuteMediation", NP)!.Invoke(sim.Diplomacy, [g, war, sim.Coef]);

    private static void BreakStrained(MultiNationSim sim) =>
        typeof(Diplomacy).GetMethod("BreakStrainedAlliances", NP)!.Invoke(sim.Diplomacy, [sim.Coef]);

    /// <summary>仏（調停する列強）・西（war.A）・英（war.B）。refuseA／refuseB で拒む側を置く（戦勝点の向き・両方なら敷居を 3 に上げる）。</summary>
    private static (MultiNationSim sim, Power g, Power a, Power b, War war) Board(double flag, bool refuseA, bool refuseB)
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        SetFlag(sim, flag);
        var c = sim.Coef;
        c.InterventionRivalTension = 22.0; c.WarExitFromCapacity = 0; c.WarPeaceExhaustion = 0.9;
        var g = sim.Nations[0].World.SelfPower!; var a = sim.Nations[1].World.SelfPower!; var b = sim.Nations[2].World.SelfPower!;
        g.Military = 0; a.Military = 1000; b.Military = 1000;   // 調停者の軍 0＝味方の比 lean は 0
        a.WarExhaustion = refuseA ? 0 : 1; b.WarExhaustion = refuseB ? 0 : 1;   // 応じる側は厭戦が線を超える（weary 1）
        double score = refuseA && !refuseB ? 1 : !refuseA && refuseB ? -1 : 0;   // 勝っている側は winning 1＝lean（0..1）＋weary 0 が 1＋敷居 0.5 に届かない
        c.InterventionSubmitBar = refuseA && refuseB ? 3.0 : 0.5;   // 両方が拒む盤面は敷居を lean＋weary の上限 2 より上へ
        var war = new War { A = a, B = b, Score = score, Months = 24 };
        sim.Diplomacy.Wars.Add(war);
        Assert.False(sim.Diplomacy.HasAlliance(g, a) || sim.Diplomacy.HasAlliance(g, b), "前提が崩れた：盤面に同盟が既にある");
        Assert.False(sim.Diplomacy.IsAtWar(g, a) || sim.Diplomacy.IsAtWar(g, b), "前提が崩れた：調停者が交戦中");
        return (sim, g, a, b, war);
    }

    private static int Refused(MultiNationSim sim, int from) =>
        Enumerable.Range(from, sim.Diplomacy.Log.Count - from).Count(i => sim.Diplomacy.Log.Records[i].Form == EventForm.MediationRefused);

    [Fact]
    public void T1_同盟中の拒否では宣戦しない_緊張は22上がり年表に残る_旗0では宣戦する()
    {
        var (sim, g, a, b, war) = Board(1, refuseA: true, refuseB: false);
        Ally(sim.Diplomacy, g, a);
        double t0 = sim.Diplomacy.Tension(g, a); int r0 = sim.Diplomacy.PeaceOffersRefused, l0 = sim.Diplomacy.Log.Count;
        Assert.True(t0 + 22 < 200, $"前提が崩れた：緊張 {t0} が上限に近い");
        Mediate(sim, g, war);
        Assert.False(sim.Diplomacy.IsAtWar(g, a), "旗 1：同盟中の拒否で宣戦した");
        Assert.Equal(t0 + 22.0, sim.Diplomacy.Tension(g, a), 9);
        Assert.Equal(r0 + 1, sim.Diplomacy.PeaceOffersRefused);
        Assert.Equal(1, Refused(sim, l0));
        Assert.True(sim.Diplomacy.HasAlliance(g, a), "同盟が消えた（緊張 50 を越えていない）");
        Assert.False(war.ForcedPeace);

        var (s0, g0, a0, _, w0) = Board(0, refuseA: true, refuseB: false);   // 旧の門：同じ盤面で宣戦する
        Ally(s0.Diplomacy, g0, a0);
        Mediate(s0, g0, w0);
        Assert.True(s0.Diplomacy.IsAtWar(g0, a0), "旗 0：同盟中の拒否で宣戦しない");
    }

    [Fact]
    public void T2_同盟の無い相手は旗0と1で同じく宣戦する()
    {
        foreach (double f in new[] { 1.0, 0.0 })
        {
            var (sim, g, a, b, war) = Board(f, refuseA: true, refuseB: false);
            double t0 = sim.Diplomacy.Tension(g, a);
            Mediate(sim, g, war);
            Assert.True(sim.Diplomacy.IsAtWar(g, a), $"旗 {f}：同盟の無い拒否で宣戦しない");
            Assert.False(sim.Diplomacy.IsAtWar(g, b), $"旗 {f}：応じた側へ宣戦した");
            Assert.True(sim.Diplomacy.Tension(g, a) >= t0 + 22.0 - 1e-9, $"旗 {f}：緊張が 22 上がらない");
        }
    }

    [Fact]
    public void T3_プレイヤーの調停も同じ本体を通り同盟中の拒否では宣戦しない()
    {
        foreach (double f in new[] { 1.0, 0.0 })
        {
            var (sim, g, a, _, war) = Board(f, refuseA: true, refuseB: false);
            g.IsPlayer = true;
            g.Nation!.ExpansionWill = 1e12;
            Ally(sim.Diplomacy, g, a);
            Assert.True(sim.Diplomacy.CanOfferPeace(g, war, sim.Coef, out string why), $"前提が崩れた：プレイヤーが調停できない（{why}）");
            int l0 = sim.Diplomacy.Log.Count;
            Assert.Null(sim.Diplomacy.PlayerOfferPeace(g, war, sim.Coef));
            Assert.Equal(1, Refused(sim, l0));
            if (f > 0) Assert.False(sim.Diplomacy.IsAtWar(g, a), "旗 1：プレイヤーの調停の拒否で同盟国へ宣戦した");
            else Assert.True(sim.Diplomacy.IsAtWar(g, a), "旗 0：プレイヤーの調停の拒否で宣戦しない");
        }
    }

    [Fact]
    public void T4_拒否が重なり緊張が50を越えて同盟が崩れた後の拒否では宣戦する()
    {
        var (sim, g, a, _, war) = Board(1, refuseA: true, refuseB: false);
        Ally(sim.Diplomacy, g, a);
        double brk = sim.Coef.AllianceBreakTension;
        Assert.Equal(50.0, brk);
        int n = 0;
        while (sim.Diplomacy.Tension(g, a) <= brk)
        {
            Mediate(sim, g, war); n++;
            Assert.False(sim.Diplomacy.IsAtWar(g, a), $"{n} 回目：同盟が続く間に宣戦した");
            Assert.True(n <= 10, "前提が崩れた：拒否を重ねても緊張が 50 を越えない");
        }
        Assert.True(n >= 1);
        BreakStrained(sim);   // 月の段の同盟の破棄（緊張＞50）
        Assert.False(sim.Diplomacy.HasAlliance(g, a), "緊張が 50 を越えたのに同盟が崩れない");
        Mediate(sim, g, war);
        Assert.True(sim.Diplomacy.IsAtWar(g, a), "同盟が崩れた後の拒否で宣戦しない");
    }

    [Fact]
    public void T5_両者が拒んだ時は同盟中の側だけが外れる()
    {
        foreach (bool allyA in new[] { true, false })
        {
            var (sim, g, a, b, war) = Board(1, refuseA: true, refuseB: true);
            Ally(sim.Diplomacy, g, allyA ? a : b);
            int l0 = sim.Diplomacy.Log.Count;
            double ta = sim.Diplomacy.Tension(g, a), tb = sim.Diplomacy.Tension(g, b);
            Mediate(sim, g, war);
            Assert.Equal(2, Refused(sim, l0));
            Assert.Equal(!allyA, sim.Diplomacy.IsAtWar(g, a));
            Assert.Equal(allyA, sim.Diplomacy.IsAtWar(g, b));
            Assert.True(sim.Diplomacy.Tension(g, allyA ? a : b) == (allyA ? ta : tb) + 22.0, "同盟中の拒んだ側の緊張が 22 上がらない");
        }
    }

    static Dictionary<string, double> DipcoolSums(double flag, Action<MultiNationSim, Power, Power, Power, War> act, bool refuseB = false)
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_ma_" + Guid.NewGuid().ToString("N"));
        const ulong seed = 1789;
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("dipcool_s");
        var (sim, g, a, b, war) = Board(flag, refuseA: true, refuseB: refuseB);
        try
        {
            Instruments.Phase(sim, seed, "open");
            act(sim, g, a, b, war);
            Instruments.Quarter(sim, seed, 0);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); Instruments.SelectTables(null); }   // 表の選びを戻す（戻さないと同じ集まりの後の試験が dipcool_s だけを書く＝InvadeSparesAllyTests.A7 が赤）
        var lines = File.ReadAllLines(Path.Combine(dir, $"dipcool_s{seed}.tsv"));
        var head = lines[0].Split('\t');
        Assert.True(lines.Length >= 2, $"前提：行の数 {lines.Length}");
        var sums = new Dictionary<string, double>();
        foreach (var name in new[] { "medRefuseSides", "medAllyOld", "medNoAlly", "medAllyFirst" })
        {
            int ix = Array.IndexOf(head, name);
            Assert.True(ix >= 0, $"列 {name} が無い");
            sums[name] = lines.Skip(1).Sum(l => double.Parse(l.Split('\t')[ix], System.Globalization.CultureInfo.InvariantCulture));
        }
        try { Directory.Delete(dir, true); } catch (IOException) { }
        return sums;
    }

    [Fact]
    public void T6_計器は同じ盤面で旧と新の規則を数え_旗に依らず同じ数()
    {
        foreach (double f in new[] { 1.0, 0.0 })
        {
            // 同盟中の拒否 1・同盟なしの拒否 1（相手を替えた 2 つ目の戦争）・交戦中の拒否 1（3 つ目）
            var s = DipcoolSums(f, (sim, g, a, b, war) =>
            {
                Ally(sim.Diplomacy, g, a);
                Mediate(sim, g, war);                                       // 同盟中＝medAllyOld
                a.WarExhaustion = 1;                                        // 2 つ目の戦争では西は応じる側
                var w2 = new War { A = b, B = a, Score = 1, Months = 24 };  // 英が勝っている＝英が拒む・英と仏は同盟なし＝medNoAlly
                sim.Diplomacy.Wars.Add(w2);
                Mediate(sim, g, w2);
                Mediate(sim, g, w2);                                        // 仏と英は交戦中（旗に依らず前の拒否で開戦）＝medRefuseSides だけ
            });
            Assert.Equal(3.0, s["medRefuseSides"]);
            Assert.Equal(1.0, s["medAllyOld"]);
            Assert.Equal(1.0, s["medNoAlly"]);
            Assert.Equal(1.0, s["medAllyFirst"]);
        }
    }

    [Fact]
    public void T8_計器の初回の列は同じ戦争と同じ組の拒否を1度だけ数え_延べと分ける()
    {
        // 事前登録 [14] (b)：旗 1 では同じ列強が同じ戦争を調停し直せる＝同盟中の拒否が繰り返される。延べ（medAllyOld）と初回（medAllyFirst）を分ける。
        // 同じ戦争を同盟中に 2 度拒む（延べ 2・初回 1）＋別の戦争（新しい War）を同盟中に 1 度拒む（延べ 3・初回 2）。月の段を回さない＝同盟は崩れない。
        var s = DipcoolSums(1.0, (sim, g, a, b, war) =>
        {
            Ally(sim.Diplomacy, g, a);
            Mediate(sim, g, war);
            Mediate(sim, g, war);
            Assert.True(sim.Diplomacy.HasAlliance(g, a), "前提が崩れた：同盟が拒否の間に崩れた");
            Assert.False(sim.Diplomacy.IsAtWar(g, a), "前提が崩れた：同盟中なのに宣戦した");
            var w2 = new War { A = a, B = b, Score = 1, Months = 24 };
            sim.Diplomacy.Wars.Add(w2);
            Mediate(sim, g, w2);
        });
        Assert.Equal(3.0, s["medRefuseSides"]);
        Assert.Equal(3.0, s["medAllyOld"]);
        Assert.Equal(2.0, s["medAllyFirst"]);
        Assert.Equal(0.0, s["medNoAlly"]);
    }

    [Fact]
    public void T7_旗の既定は1() => Assert.Equal(1.0, new Coefficients().MediationSparesAlly);
}
