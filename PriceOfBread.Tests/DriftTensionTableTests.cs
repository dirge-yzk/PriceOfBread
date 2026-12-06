using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1669) 線 c199dt：DriftTension の国の引き方（番号から国を引く表）の機構の番人。事前登録 measurements/m1669_20261206_prereg_dt.txt [3]。
/// 表は Powers.Find と同じ＝同じ番号なら先の国・無い番号は null。盤面は試験の中で置く（4 国・緊張と遺恨を手で置く）。
/// T1＝遺恨の風化は鍵の 2 国の置き換わり率の平均で薄れ、国の無い番号は標準のピラミッド・同じ番号は先の国（年齢の表を試験の中で国ごとに崩して率を分ける）。
/// T2＝高い帯の凍結は従属の組だけ・無い番号の組は凍結に倒れない（従属は番号で引くので、同じ番号の国の後勝ちは凍結の判定に出ない＝T1 が見る）。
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

    /// <summary>国の全ての層の年齢の表で、大人に入る帯の重みを f 倍にする（開幕は全ての国が同じ標準の表＝率が末の桁しか違わないため）。</summary>
    static void SkewEntry(Power p, double f)
    {
        foreach (var pop in p.Nation!.AllPops())
        {
            var l = AgeLayout.OfLength(pop.Ages.Length);
            var n = (double[])pop.Ages.Clone();
            n[2 * l.EntryBand] *= f; n[2 * l.EntryBand + 1] *= f;
            pop.SetAgesFromCounts(n);
        }
    }

    [Fact]
    public void T1_遺恨の風化は鍵の2国の置き換わり率の平均で薄れ_国の無い番号は標準_同じ番号は先の国()
    {
        var sim = NewSim();
        var d = sim.Diplomacy;
        var ps = d.Powers.FindAll(p => p.Nation is not null);
        Assert.True(ps.Count >= 4, $"前提：国のある力 {ps.Count}");
        SkewEntry(ps[0], 2.0); SkewEntry(ps[1], 0.5); SkewEntry(ps[2], 3.0);
        double r0 = Rr(ps[0]), r1 = Rr(ps[1]), r2 = Rr(ps[2]), std = Pop.StdReplacementRate(1);
        // 前提：引き違えが値に出る（3 国の率が互いに 1e-5 以上違い、標準とも違う）
        double[] rs = [r0, r1, r2, std];
        for (int i = 0; i < rs.Length; i++) for (int j = i + 1; j < rs.Length; j++)
            Assert.True(Math.Abs(rs[i] - rs[j]) > 1e-5, $"前提：率が分かれない {r0}・{r1}・{r2}・{std}");
        // 同じ番号の別の国（国の無い力＝標準の率）を末に足す＝Find は先の国を返す（後勝ちなら標準の率で薄れて赤）
        d.Powers.Add(new Power { Id = ps[0].Id, Name = "dup", BaseName = "dup" });
        Assert.Same(ps[0], d.Powers.Find(p => p.Id == ps[0].Id));
        Tension(d).Clear(); d._grudge.Clear();
        long k01 = Key(ps[0].Id, ps[1].Id), k2m = Key(ps[2].Id, Missing);
        d._grudge[k01] = 0.8; d._grudge[k2m] = 0.6;
        Drift(sim);
        Assert.Equal(0.8 * (1.0 - 0.5 * (r0 + r1)), d._grudge[k01]);
        Assert.Equal(0.6 * (1.0 - 0.5 * (r2 + std)), d._grudge[k2m]);
    }

    [Fact]
    public void T2_凍結は従属の組だけ_無い番号は凍結に倒れない()
    {
        var sim = NewSim();
        var d = sim.Diplomacy;
        var c = sim.Nations[0].World.Coef;
        var ps = d.Powers.FindAll(p => p.Nation is not null);
        Assert.True(ps.Count >= 4, $"前提：国のある力 {ps.Count}");
        Assert.False(d.IsDependentOf(ps[1], ps[3]) || d.IsDependentOf(ps[3], ps[1]) || d.IsDependentOf(ps[0], ps[2]) || d.IsDependentOf(ps[2], ps[0]), "前提：手で置く組に従属がある");
        d.SetDependency(ps[3], ps[1]);
        var t = Tension(d);
        t.Clear(); d._grudge.Clear();
        long fz = Key(ps[1].Id, ps[3].Id), free = Key(ps[0].Id, ps[2].Id), miss = Key(ps[0].Id, Missing);
        t[fz] = 120.0; t[free] = 120.0; t[miss] = 120.0;
        Drift(sim);
        Assert.True(c.FrozenTensionDecayRate != c.TensionDecay, "前提：凍結と平時の減衰の速さが同じ");
        Assert.Equal(120.0 - c.FrozenTensionDecayRate, t[fz], 12);   // 従属の組＝凍結の速さ
        Assert.Equal(120.0 - c.TensionDecay, t[free], 12);           // 従属でない組＝遺恨 0 の平時の速さ
        Assert.Equal(120.0 - c.TensionDecay, t[miss], 12);           // 無い番号を含む組は凍結に倒れない（例外も出さない）
    }
}
