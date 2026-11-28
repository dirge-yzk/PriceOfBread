using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1423) 線 c152ms（段 1＝既定 1.3→1.0）・(1440) 線 c155ms2（段 2＝欄 MilitarismStrengthBonus・Quality の Militarism の要素・armsfill_s の militarismMul 列を削除）の単体の機構の試験。
/// 事前登録 measurements/m1423_20261127_prereg_ms.txt・measurements/m1440_20261128_prereg_ms2.txt。盤面は試験の中で置く（練度の入力＝識字・官僚制・機関車の行・徴兵の法）。
/// 期待値はエンジンの係数の倍率を読まずに書く：T1＝軍の質の要素は Tech と Cohesion だけ。T2＝練度が違っても戦力が等しい。T3＝練度 0 と 1 の両方の盤面で、戦力の式（練度を読まない）を試験の中で組み直す。
/// 突然変異（(1440)）：μ1＝Diplomacy の積に ×(1+0.3×練度) を戻す（T2・T3 が赤）・μ2＝積に ×練度 を掛ける（T3 が赤）・μ4＝ForcePotential の積に ×(1+0.3×練度) を戻す（T2 が赤）。
/// </summary>
public class MilitarismBonusRemovalTests
{
    private const ulong Seed = 1789UL;

    private static MultiNationSim Sim()
        => new([NationConfig.France(), NationConfig.Prussia()], Seed, _ => new NullAgent());

    private static void Sync(MultiNationSim sim)
        => typeof(Diplomacy).GetMethod("SyncPowers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(sim.Diplomacy, [sim.Nations[0].World.Coef]);

    /// <summary>練度 1 の盤面＝識字 1・専門官僚制・機関車の行・志願兵（勤務の長さ 1）。</summary>
    private static void SetProfessional(World w)
    {
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.Literacy = 1.0;
        w.Bureaucracy = BureaucracyLaw.Professional;
        w.Discovered[Discovery.LocomotiveRow] = true;
        w.ConscriptionLaw = ConscriptionLaw.Volunteer;
    }

    /// <summary>練度 0 の盤面＝猟官制・機関車の行なし（組織 0＝識字が何であっても練度 0）。</summary>
    private static void SetAmateur(World w)
    {
        w.Bureaucracy = BureaucracyLaw.Spoils;
        w.Discovered[Discovery.LocomotiveRow] = false;
    }

    [Fact]
    public void T1_軍の質の要素に軍国の因子が無い()
    {
        // (1440) 段 2：Quality の返り値は Tech と Cohesion の 2 つだけ（Militarism の要素の復活を試験で読む）
        var m = typeof(ArmyShape).GetMethod("Quality", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        Assert.Equal(2, m.ReturnType.GetGenericArguments().Length);
        var names = ((System.Runtime.CompilerServices.TupleElementNamesAttribute)m.ReturnParameter.GetCustomAttributes(typeof(System.Runtime.CompilerServices.TupleElementNamesAttribute), false)[0]).TransformNames;
        Assert.Equal(["Tech", "Cohesion"], names);
        var w = Sim().Nations[0].World; var c = w.Coef;
        SetAmateur(w); var q0 = ArmyShape.Quality(w, c);
        SetProfessional(w); var q1 = ArmyShape.Quality(w, c);
        Assert.True(PoliticalQuantities.ArmyProfessionalism(w) > 0.99, $"盤面の前提：練度 {PoliticalQuantities.ArmyProfessionalism(w)} が 1 でない");
        Assert.Equal(q0, q1);   // 練度 0 と 1 で軍の質の組が同じ
    }

    [Fact]
    public void T2_兵数が同じで練度だけ違うと戦力が等しい()
    {
        var sim = Sim(); var w = sim.Nations[0].World; var p = w.SelfPower!;
        SetAmateur(w); Sync(sim);
        Assert.Equal(0.0, PoliticalQuantities.ArmyProfessionalism(w));
        double m0 = p.Military, land0 = p.LandPower, f0 = ArmyShape.ForcePotential(p);
        Assert.True(m0 > 1e-6, $"盤面の前提：兵が居ない（戦力 {m0}）");

        SetProfessional(w); Sync(sim);
        Assert.True(PoliticalQuantities.ArmyProfessionalism(w) > 0.99);
        double m1 = p.Military, land1 = p.LandPower, f1 = ArmyShape.ForcePotential(p);
        Assert.True(f0 > 1e-6, $"盤面の前提：戦力の見込みが 0（{f0}）");

        SetAmateur(w); Sync(sim);
        Assert.Equal(m0, p.Military);   // 対照：同期は同じ盤面で同じ値（練度の他に動いた入力が無い）

        Assert.Equal(m0, m1);
        Assert.Equal(land0, land1);
        Assert.Equal(f0, f1);   // (1440) 戦力の見込み（ArmyShape.ForcePotential）も練度で変わらない
    }

    [Fact]
    public void T3_戦力は練度を読まない式()
    {
        foreach (bool professional in new[] { false, true })
        {
            var sim = Sim(); var w = sim.Nations[0].World; var c = w.Coef; var p = w.SelfPower!;
            if (professional) SetProfessional(w); else SetAmateur(w);
            Sync(sim);
            Assert.Equal(professional, PoliticalQuantities.ArmyProfessionalism(w) > 0.99);   // 盤面の前提：練度が 0 の側と 1 の側
            double cohesion = w.EthnicEnabled ? 1 + c.UnityMilitaryQuality * (w.EthnicUnity - 0.5) : 1.0;
            double quality = 1 + c.MilitaryQualityBonus * w.Region.MilitaryQualityFill + c.MilitaryTier3Bonus * w.Region.MilitaryTier3Fill;
            double want = w.SoldierSizeK() / c.SoldiersPerMilitary * w.MilitaryReadiness * quality * cohesion;
            Assert.True(want > 1e-6, $"盤面の前提：兵が居ない（{want}）");
            Assert.Equal(want, p.Military, 12);
        }
    }
}
