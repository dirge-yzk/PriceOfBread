using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1423) 線 c152ms（段 1＝既定 1.3→1.0）・(1440) 線 c155ms2（段 2＝欄 MilitarismStrengthBonus・Quality の Militarism の要素・armsfill_s の militarismMul 列を削除）の単体の機構の試験。
/// 事前登録 measurements/m1423_20261127_prereg_ms.txt・measurements/m1440_20261128_prereg_ms2.txt。盤面は試験の中で置く（練度の入力＝識字・官僚制・機関車の行・徴兵の法）。
/// (1456) 線 c157m3（段 3＝Quality の Tech の要素〔常に 1.0〕と armsfill_s の techQualityMul 列を削除・Quality は結束だけの Cohesion へ）。事前登録 measurements/m1456_20261129_prereg_m3.txt。
/// 期待値はエンジンの係数の倍率を読まずに書く：T1＝軍の質は結束の因子 1 つ（double）で練度に依らない。T2＝練度が違っても戦力・戦力の見込み・内的秩序の必要量・理想の兵員数が等しい。T3＝練度 0 と 1 の両方の盤面で、戦力の式（練度を読まない）を試験の中で組み直す。
/// 突然変異（(1440)・木 babd50b0f の実測）：Diplomacy の積に ×(1+0.3×練度) を戻す（T2・T3 が赤）・積に ×練度 を掛ける（T2・T3 が赤）・ForcePotential の積に ×(1+0.3×練度) を戻す（T2 が赤）。
/// 突然変異（(1456)・木 8898b6472 の実測＝measurements/m1456_20261129_mut.txt）：μ1＝ArmyShape の q に ×(1+0.3×練度) を戻す（T2 の NeedInternal の行が赤）・μ2＝Diplomacy の積に ×練度（T2・T3 が赤）・
/// μ3＝NeedMen の分母だけに ×(1+0.3×練度)（T2 の NeedMen の行が赤）・μ5＝Cohesion に技術水準の因子を戻す（T3 と TechLevelRemovalTests の段 3 が赤）。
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
        // (1456) 段 3：軍の質は結束の因子 1 つだけ＝Quality（組）は無く、Cohesion が double を返す（Militarism・Tech の要素の復活を試験で読む）
        const System.Reflection.BindingFlags bf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        Assert.Null(typeof(ArmyShape).GetMethod("Quality", bf));
        Assert.Equal(typeof(double), typeof(ArmyShape).GetMethod("Cohesion", bf)!.ReturnType);
        var w = Sim().Nations[0].World; var c = w.Coef;
        SetAmateur(w); var q0 = ArmyShape.Cohesion(w, c);
        SetProfessional(w); var q1 = ArmyShape.Cohesion(w, c);
        Assert.True(PoliticalQuantities.ArmyProfessionalism(w) > 0.99, $"盤面の前提：練度 {PoliticalQuantities.ArmyProfessionalism(w)} が 1 でない");
        Assert.Equal(q0, q1);   // 練度 0 と 1 で軍の質が同じ
    }

    [Fact]
    public void T2_兵数が同じで練度だけ違うと戦力が等しい()
    {
        var sim = Sim(); var w = sim.Nations[0].World; var p = w.SelfPower!; var c = w.Coef;
        // (1456) 内的秩序の必要量が 0 にならない盤面（不穏度＝大衆の闘争度×(1−正統性)＝0.25）＝NeedInternal が軍の質を読む所を試験が見られる
        foreach (var pop in w.AllPops()) pop.Militancy = 0.5;
        w.Legitimacy = 0.5;
        SetAmateur(w); Sync(sim); ArmyShape.Compute(sim.Diplomacy, c);
        Assert.Equal(0.0, PoliticalQuantities.ArmyProfessionalism(w));
        double m0 = p.Military, land0 = p.LandPower, f0 = ArmyShape.ForcePotential(p), men0 = p.NeedMen, int0 = p.NeedInternal;
        Assert.True(m0 > 1e-6, $"盤面の前提：兵が居ない（戦力 {m0}）");
        Assert.True(int0 > 1e-9, $"盤面の前提：内的秩序の必要量が 0（{int0}）");
        Assert.True(men0 > 1e-9, $"盤面の前提：理想の兵員数が 0（{men0}）");

        SetProfessional(w); Sync(sim); ArmyShape.Compute(sim.Diplomacy, c);
        Assert.True(PoliticalQuantities.ArmyProfessionalism(w) > 0.99);
        double m1 = p.Military, land1 = p.LandPower, f1 = ArmyShape.ForcePotential(p), men1 = p.NeedMen, int1 = p.NeedInternal;
        Assert.True(f0 > 1e-6, $"盤面の前提：戦力の見込みが 0（{f0}）");

        SetAmateur(w); Sync(sim); ArmyShape.Compute(sim.Diplomacy, c);
        Assert.Equal(m0, p.Military);   // 対照：同期は同じ盤面で同じ値（練度の他に動いた入力が無い）
        Assert.Equal(men0, p.NeedMen);   // 対照：軍の形の計算も同じ盤面で同じ値
        Assert.Equal(int0, p.NeedInternal);

        Assert.Equal(m0, m1);
        Assert.Equal(land0, land1);
        Assert.Equal(f0, f1);   // (1440) 戦力の見込み（ArmyShape.ForcePotential）も練度で変わらない
        Assert.Equal(int0, int1);   // (1456) 内的秩序の必要量（守備の人数÷SoldiersPerMilitary×軍の質）は練度で変わらない
        Assert.Equal(men0, men1);   // (1456) 理想の兵員数（必要量÷軍の質）は練度で変わらない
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
