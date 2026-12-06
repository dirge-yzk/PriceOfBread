using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1669) 線 c199dt：DriftTension の国の引き方（番号から国を引く表）の機構の番人。事前登録 measurements/m1669_20261206_prereg_dt.txt [3]。
/// 表は Powers.Find と同じ＝同じ番号なら先の国・無い番号は null。盤面は試験の中で置く（4 国・緊張と遺恨を手で置く）。
/// T1＝遺恨の風化は鍵の 2 国の置き換わり率の平均で薄れ、国の無い番号は標準のピラミッド。T2＝高い帯の凍結は従属の組だけ・無い番号の組は凍結に倒れない・
/// 同じ番号の国を末に足しても先の国で引く（Powers.Find と同じ答え）。
/// </summary>
[Collection("Instruments")]
public class DriftTensionTableTests
{
    const ulong Seed = 1789UL;
    const int Missing = 999_999;   // Powers に無い番号
    const System.Reflection.BindingFlags NP = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

    static long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

    static MultiNationSim NewSim()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], Seed, _ => new UtilityAgent(), null);
        sim.DiplomacyFrozen = true;
        return sim;
    }

    static System.Collections.Generic.Dictionary<long, double> Tension(Diplomacy d) =>
        (System.Collections.Generic.Dictionary<long, double>)typeof(Diplomacy).GetField("_tension", NP)!.GetValue(d)!;

    static void Drift(MultiNationSim sim) =>
        typeof(Diplomacy).GetMethod("DriftTension", NP)!.Invoke(sim.Diplomacy, [sim.Nations[0].World.Coef]);

    static double Rr(Power p) => p.Nation!.ReplacementRate(1);

    [Fact]
    public void T1_遺恨の風化は鍵の2国の置き換わり率の平均で薄れ_国の無い番号は標準で薄れる()
    {
        var sim = NewSim();
        var d = sim.Diplomacy;
        var ps = d.Powers.FindAll(p => p.Nation is not null);
        Assert.True(ps.Count >= 4, $"前提：国のある力 {ps.Count}");
        double r0 = Rr(ps[0]), r1 = Rr(ps[1]), r2 = Rr(ps[2]), std = Pop.StdReplacementRate(1);
        // 前提：引き違えが値に出る（3 国の率が互いに違い、標準とも違う）
        Assert.True(r0 != r1 && r0 != r2 && r1 != r2 && r0 != std && r1 != std && r2 != std, $"前提：率が分かれない {r0}・{r1}・{r2}・{std}");
        Tension(d).Clear(); d._grudge.Clear();
        long k01 = Key(ps[0].Id, ps[1].Id), k2m = Key(ps[2].Id, Missing);
        d._grudge[k01] = 0.8; d._grudge[k2m] = 0.6;
        Drift(sim);
        Assert.Equal(0.8 * (1.0 - 0.5 * (r0 + r1)), d._grudge[k01]);
        Assert.Equal(0.6 * (1.0 - 0.5 * (r2 + std)), d._grudge[k2m]);
    }

    [Fact]
    public void T2_凍結は従属の組だけ_無い番号は凍結に倒れない_同じ番号は先の国で引く()
    {
        var sim = NewSim();
        var d = sim.Diplomacy;
        var c = sim.Nations[0].World.Coef;
        var ps = d.Powers.FindAll(p => p.Nation is not null);
        Assert.True(ps.Count >= 4, $"前提：国のある力 {ps.Count}");
        Assert.False(d.IsDependentOf(ps[1], ps[3]) || d.IsDependentOf(ps[3], ps[1]) || d.IsDependentOf(ps[0], ps[2]) || d.IsDependentOf(ps[2], ps[0]), "前提：手で置く組に従属がある");
        d.SetDependency(ps[3], ps[1]);
        // 同じ番号の別の国（従属でない・国の無い力）を末に足す＝Find は先の ps[3] を返す
        d.Powers.Add(new Power { Id = ps[3].Id, Name = "dup", BaseName = "dup" });
        var t = Tension(d);
        t.Clear(); d._grudge.Clear();
        long fz = Key(ps[1].Id, ps[3].Id), free = Key(ps[0].Id, ps[2].Id), miss = Key(ps[0].Id, Missing);
        t[fz] = 120.0; t[free] = 120.0; t[miss] = 120.0;
        Assert.Same(ps[3], d.Powers.Find(p => p.Id == ps[3].Id));   // 前提：Find は先の国を返す（表はこれと同じ答えを返す形）
        Drift(sim);
        Assert.True(c.FrozenTensionDecayRate != c.TensionDecay, "前提：凍結と平時の減衰の速さが同じ");
        Assert.Equal(120.0 - c.FrozenTensionDecayRate, t[fz], 12);   // 従属の組（同じ番号の末の国は従属でない＝後勝ちなら平時の速さになって赤）
        Assert.Equal(120.0 - c.TensionDecay, t[free], 12);           // 従属でない組＝遺恨 0 の平時の速さ
        Assert.Equal(120.0 - c.TensionDecay, t[miss], 12);           // 無い番号を含む組は凍結に倒れない（例外も出さない）
    }
}
