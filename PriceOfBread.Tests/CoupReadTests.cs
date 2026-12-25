using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2280) c354pm 画面の政変圧力・望まれている政体が読む本体の読むだけの関数 Politics.ReadCoup（Transition の行き先の選びと離反の移しの括り出し・B127・B128）。
/// 期待は試験が自分で組む：行き先は試験の中の手の走査（今の政体の座標の寄せ・実績の倍を入れた支持の最大）、離反の移しは SoldierHoldSplitTests と同じ手計算の a（傾き 4.0・兵は全員ナショ＝0.57349）から。
/// 突然変異：M1＝離反の移しを外す→T1・T2 が赤。M2＝実績の倍を外す→T3 が赤。M3＝今の政体の座標の寄せを外す（現政体にも素の座標）→T3 が赤。M4＝Transition が移した後の値を使わない→T2 が赤。</summary>
public class CoupReadTests
{
    private const int Trad = 0, Nat = 4;

    private static World Board(int civilIdeology, int soldierIdeology, double slope = 4.0)
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        w.Coef.IdeologyAffinitySlope = slope;
        w.Coef.BourgeoisCoupWeight = 0;
        foreach (var p in w.AllPops())
        {
            p.Consciousness = 0.5; p.Militancy = 0.3;
            System.Array.Clear(p.IdeologyShares);
            p.IdeologyShares[p.IsSoldier ? soldierIdeology : civilIdeology] = 1.0;
        }
        return w;
    }

    [Fact]
    public void T1_離反のある盤で挑戦と保持は離反を移した後の値_離反0では移す前のまま()
    {
        var w = Board(Nat, Nat);   // a＝0.57349（SoldierHoldSplitTests と同じ手計算）・行き先＝軍事独裁
        var r = Politics.ReadCoup(w, w.Coef, 0.0, 200.0, 1000.0);
        Assert.True(r.Passes);
        Assert.Equal(Polity.MilitaryDictatorship, r.Attractor);
        Assert.Equal(200.0 + 1000.0 * (1 - 0.57349), r.Challenge, 2);
        Assert.Equal(1000.0 * 0.57349, r.Coerce, 2);
        Assert.True(200.0 / 1000.0 < 1 && r.Challenge / System.Math.Max(1.0, r.Coerce) > 1, "移す前の比は 0.2・移した後は 1 を超える＝画面が別の値を出していた盤");
        var z = Board(Nat, Trad);   // 兵が現政体を支える＝離反 0
        var rz = Politics.ReadCoup(z, z.Coef, 0.0, 100.0, 1000.0);
        Assert.True(rz.Passes);
        Assert.Equal(100.0, rz.Challenge);
        Assert.Equal(1000.0, rz.Coerce);
    }

    [Theory]
    [InlineData(100.0, false)]
    [InlineData(200.0, true)]
    public void T2_画面の比が1を超える盤だけ_Transitionが政体を変える(double radical, bool changes)
    {
        var w = Board(Nat, Nat);
        var r = Politics.ReadCoup(w, w.Coef, 0.0, radical, 1000.0);
        Assert.Equal(changes, r.Challenge / System.Math.Max(1.0, r.Coerce) > 1.0);
        Politics.Transition(w, w.Coef, 0.0, radical, 1000.0, eroding: false);
        Assert.Equal(changes ? r.Attractor : Polity.Absolutist, w.Polity);
    }

    /// <summary>試験が自分で組む行き先（今の政体の座標の寄せと実績の倍を入れた支持の最大）。</summary>
    private static (Polity Att, double Best) Hand(World w, bool drift, bool track)
    {
        var c = w.Coef; var agg = Ideologies.National(w);
        double[] cur = drift ? PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c) : Ideologies.BasePolityCoord(w.Polity);
        Polity att = w.Polity; double best = double.NegativeInfinity;
        foreach (var pol in Ideologies.Polities)
        {
            double s = Ideologies.SupportAt(agg, pol == w.Polity ? cur : Ideologies.BasePolityCoord(pol), c.IdeologyAffinitySlope);
            if (track) s *= System.Math.Max(0.05, 1.0 + c.RegimeTrackRecordWeight * w.RegimeTrackRecord[CrownParliament.RegimeFamily(pol)]);
            if (s > best) { best = s; att = pol; }
        }
        return (att, best);
    }

    [Fact]
    public void T3_行き先は今の政体の座標の寄せと実績の倍を入れた最大_素の座標の最大とは別の盤がある()
    {
        int differs = 0, differsTrack = 0, cases = 0;
        double[][] records = [[0, 0, 0, 0], [0.5, -0.4, 0.3, -0.6], [-0.7, 0.6, -0.5, 0.4], [1, -1, 1, -1], [-1, 1, -1, 1], [-1, -1, 1, 1], [1, 1, -1, -1]];
        for (int ideo = 0; ideo < 6; ideo++)
            foreach (var pol in new[] { Polity.Republic, Polity.ConstitutionalMonarchy, Polity.Absolutist })
                foreach (var suf in new[] { Suffrage.Census, Suffrage.AdultMale, Suffrage.Universal })
                    foreach (var rec in records)
                    {
                        var w = Board(ideo, ideo, slope: 2.0);
                        w.Polity = pol; w.Suffrage = suf; w.Coef.RegimeTrackRecordWeight = 1.0;
                        for (int k = 0; k < 4; k++) w.RegimeTrackRecord[k] = rec[k];
                        var r = Politics.ReadCoup(w, w.Coef, 0.0, 1.0, 1.0);
                        var h = Hand(w, drift: true, track: true);
                        Assert.Equal(h.Att, r.Attractor);
                        Assert.Equal(h.Best, r.Best, 12);
                        cases++;
                        if (Hand(w, drift: false, track: true).Att != h.Att) differs++;
                        if (Hand(w, drift: true, track: false).Att != h.Att) differsTrack++;
                    }
        Assert.True(cases > 100);
        Assert.True(differs > 0, "対照：今の政体の座標の寄せを外すと行き先が変わる盤がある（試験が区別できる）");
        Assert.True(differsTrack > 0, "対照：実績の倍を外すと行き先が変わる盤がある");
    }
}
