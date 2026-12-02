using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1039) 線 c98da：地主の政治 D-1a（国教の計器と旗 0 の器）と D-2 の受け口の番人。事前登録 measurements/m1039_20261111_prereg_da.txt。
/// 期待は手で書いた閉じた数／試験が POP から組んだ和／計器の別の列から作る（エンジンの Pref の値を期待に使わない）。</summary>
[Collection("Instruments")]
public class LordstatD1aTests
{
    // (1546) 表 lordstat_s は消した（c173ry）。表を読む D1a_4〜D1a_7 は消え、表を読まない機構の試験 D1a_1〜3 だけ残す。
    private const ulong Seed = 1792UL;

    /// <summary><paramref name="flags"/>＝旗 LordReligionStake・LordIntermediaryStake を全ての国の係数に置く値（null＝既定のまま）。(1048) 旗 0 の経路を見る試験は 0 を明示する。</summary>
    private static (string Dir, MultiNationSim Sim) Run(int quarters, Action<MultiNationSim>? beforeLast = null, double? flags = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_lordstat1a_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed) { DiplomacyFrozen = true };
        if (flags is { } fl) foreach (var n in sim.Nations) { n.World.Coef.LordReligionStake = fl; n.World.Coef.LordIntermediaryStake = fl; }
        try
        {
            for (int q = 0; q < quarters; q++) { sim.StepQuarter(); if (q == quarters - 1) beforeLast?.Invoke(sim); Instruments.Quarter(sim, Seed, q); }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        return (dir, sim);
    }


    /// <summary>D1a-1：段を受ける形は手で書いた閉じた数（Spoils/None→1・Professional/Limited→0.5・MeritExam/Full→0.5・Professional/Full→0）。</summary>
    [Fact]
    public void D1a_1_段を受ける形の閉じた数()
    {
        Assert.Equal(1.0, Privileges.IntermediaryDegreeFor(BureaucracyLaw.Spoils, ReformLevel.None), 12);
        Assert.Equal(0.5, Privileges.IntermediaryDegreeFor(BureaucracyLaw.Professional, ReformLevel.Limited), 12);
        Assert.Equal(0.5, Privileges.IntermediaryDegreeFor(BureaucracyLaw.MeritExam, ReformLevel.Full), 12);
        Assert.Equal(0.0, Privileges.IntermediaryDegreeFor(BureaucracyLaw.Professional, ReformLevel.Full), 12);
        Assert.Equal(1.0, Privileges.EstateDegreeFor(BureaucracyLaw.Spoils), 12);
        Assert.Equal(0.5, Privileges.LandReformDegreeFor(ReformLevel.Limited), 12);
        var c = new Coefficients();
        Assert.True(c.TitheRate.Value > 0);
        Assert.Equal(1.0, Privileges.TitheDegreeFor(StateReligionLaw.StateChurch, c), 12);
        Assert.Equal(c.InnerFreedomTithe, Privileges.TitheDegreeFor(StateReligionLaw.InnerFreedom, c), 12);
        Assert.Equal(c.ReligiousFreedomTithe, Privileges.TitheDegreeFor(StateReligionLaw.ReligiousFreedom, c), 12);
        Assert.Equal(0.0, Privileges.TitheDegreeFor(StateReligionLaw.StateAtheism, c), 12);
        // 今の関数は段を受ける形を世界の段で呼ぶだけ（全組で一致）
        var w = new MultiNationSim([WorldData.ByName("フランス")], seed: Seed).Nations[0].World;
        foreach (var b in new[] { BureaucracyLaw.Spoils, BureaucracyLaw.MeritExam, BureaucracyLaw.Professional })
            foreach (var l in new[] { ReformLevel.None, ReformLevel.Limited, ReformLevel.Full })
            { w.Bureaucracy = b; w.LandReform = l; Assert.Equal(Privileges.IntermediaryDegreeFor(b, l), Privileges.IntermediaryDegree(w)); }
        foreach (var s in new[] { StateReligionLaw.StateChurch, StateReligionLaw.InnerFreedom, StateReligionLaw.ReligiousFreedom, StateReligionLaw.StateAtheism })
        { w.StateReligion = s; Assert.Equal(Privileges.TitheDegreeFor(s, w.Coef), Privileges.TitheDegree(w, w.Coef)); }
    }

    /// <summary>D1a-2：旗 2 本は既定 1（(1048)）。旗 0 の経路の番人（盤面の係数に 0 を置く）＝国教と官僚制度の旧支配層の Pref は −1.0 そのもの（ビット単位）・DirectionAware は偽・近代と大衆は +1。</summary>
    [Fact]
    public void D1a_2_旗0の経路の番人()
    {
        var c = new Coefficients();
        Assert.Equal(1.0, c.LordReligionStake); Assert.Equal(1.0, c.LordIntermediaryStake);   // (1048) 既定 1・旗 0 の経路は下の盤面で 0 を明示して見る
        var (_, sim) = Run(2, flags: 0.0);
        foreach (var n in sim.Nations)
        {
            var w = n.World; var e = PolicyPreferences.Build(w);
            foreach (var a in new[] { PolicyAxis.StateReligion, PolicyAxis.Bureaucracy })
            {
                Assert.Equal(BitConverter.DoubleToInt64Bits(-1.0), BitConverter.DoubleToInt64Bits(PolicyPreferences.Pref(a, 0, e, w, true)));
                Assert.Equal(BitConverter.DoubleToInt64Bits(-1.0), BitConverter.DoubleToInt64Bits(PolicyPreferences.Pref(a, 0, e, w, false)));
                Assert.Equal(1.0, PolicyPreferences.Pref(a, 1, e, w, true)); Assert.Equal(1.0, PolicyPreferences.Pref(a, 2, e, w, true));
                Assert.False(PolicyPreferences.DirectionAware(w, a, 0));
            }
        }
    }

    /// <summary>D1a-3（M8）：窓の中で Build を取っても、窓の外で求め直しても、聖職者の所得の割合は 1 ビットも違わない（窓の写し Copy と番人 CheckSame にも同じ和）。割合は試験が POP から組んだ聖職者÷旧支配層の和とも合う。
    /// (1048)：Profile の欄を生の月額 ClergyIncome0 から比 ClergyToIncome0 へ替えた（反証役 v の次元の指摘）。</summary>
    [Fact]
    public void D1a_3_窓の中と外で聖職者の所得の和が一致()
    {
        var (_, sim) = Run(2);
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            double clergy = 0, lords = 0;
            foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.Closed) { double e0 = Math.Max(0, p.EarnedPerMonth.Value); lords += e0; if (p.ClassId == PopClass.Clergy) clergy += e0; }
            Assert.True(clergy > 0 && lords > clergy, $"{Instruments.NameOf(w)}：聖職者の所得が無いか旧支配層の内側に無い（前提が崩れた）");
            double expect = clergy / lords;
            var outside = PolicyPreferences.Build(w);
            Assert.True(Math.Abs(outside.ClergyToIncome0 - expect) <= 1e-9 * expect);
            Assert.Null(w.PopSums);
            w.PopSums = new PopWindow();
            try
            {
                var first = PolicyPreferences.Build(w);    // 窓の最初の呼び＝貯めた和の写し
                var second = PolicyPreferences.Build(w);   // 窓の 2 回目＝貯めた和の写し
                Assert.Equal(BitConverter.DoubleToInt64Bits(outside.ClergyToIncome0), BitConverter.DoubleToInt64Bits(first.ClergyToIncome0));
                Assert.Equal(BitConverter.DoubleToInt64Bits(outside.ClergyToIncome0), BitConverter.DoubleToInt64Bits(second.ClergyToIncome0));
            }
            finally { w.PopSums = null; }
        }
    }
}
