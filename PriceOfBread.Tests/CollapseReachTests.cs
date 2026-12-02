using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1524) 線 c170rc：旗 <see cref="Coefficients.CollapseReachPushShare"/>（崩壊の講和の届き＝勝ち手の累計の押しの割合）の単体の機構の試験。
/// 盤面＝フランス（A）とイギリス（B）の 2 国・英が厭戦の崩壊の線（1.0）・仏は 0＝仏が勝ち手（勝ち手の押し＝PushA）。累計の押しは 1e18 の桁で手で置く
/// （1 か月の押しの足しは相対 1e-6 未満＝前提の Assert で確かめる）。係数は既定のまま読む＝旗 0 の木では L1・L2・L4・L5 が赤。
/// 期待値は試験の中のリテラル（0.75・1.35・1.5）と、試験の中で書いた式 1.5×勝ち手の押し÷(和＋1e-12)（本体の式も計器の式も呼ばない）。
/// ⚠突然変異〈旗 1 の枝に 2 倍を戻す〉〈勝ち手と負け手の押しを入れ替える〉〈旗を読まず旧の式〉〈計器 wexit・cpmed の写しを旧の式に固定〉で赤
/// （予言の表は measurements/m1524_20261202_prereg_rc.txt R6・結果は measurements/m1524_20261202/mutation.txt）。</summary>
[Collection("Instruments")]
public class CollapseReachTests
{
    private const double Big = 1e18;
    private const ulong Seed = 1789UL;

    private static (MultiNationSim sim, War war) Board(double pushFr, double pushUk)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var c = sim.Coef;
        c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0;
        c.TreatyPortWinnerDistanceKm = 0;          // 条約港の倍率（遠い勝者）を外す
        c.ConcertReparationRestraint = 0;          // 会議の削りを外す
        c.ColonyCaptureBudget = 0;                 // 植民地の奪取は見ない
        c.TerritoryCessionScore = 1e9;             // 本国の割譲は見ない
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!;
        fr.WarExhaustion = 0;
        uk.WarExhaustion = 1.0;                    // 英が崩壊の側（閾値以上）
        var war = new War { A = fr, B = uk, PushA = pushFr, PushB = pushUk, Score = 0 };
        sim.Diplomacy.Wars.Add(war);
        return (sim, war);
    }

    private static void Step(MultiNationSim sim) => sim.Diplomacy.Step(sim.Coef, month: 61);   // 四半期の AI・調停が走らない月

    private static void Near(double want, double got, double rel) =>
        Assert.True(System.Math.Abs(want - got) <= rel * System.Math.Max(1.0, System.Math.Abs(want)), $"期待 {want:G17}・実 {got:G17}");

    /// <summary>前提：置いた累計の押しが 1 か月の押しの足しでほとんど動いていない（盤面の比が保たれる）。</summary>
    private static void Settled(War war, double a0, double b0)
    {
        Assert.True(System.Math.Abs(war.PushA - a0) <= 1e-6 * a0, $"前提が崩れた：仏の累計の押しが動いた（{a0:G6}→{war.PushA:G17}）");
        Assert.True(System.Math.Abs(war.PushB - b0) <= 1e-6 * b0, $"前提が崩れた：英の累計の押しが動いた（{b0:G6}→{war.PushB:G17}）");
    }

    /// <summary>勝ち手の累計の押しの割合（試験の中で書いた式・本体を呼ばない）×1.5。</summary>
    private static double Expect(War war) => 1.5 * war.PushA / (war.PushA + war.PushB + 1e-12);

    [Fact]
    public void L1_押し1対1の崩壊は戦勝点0_75で決定的に届かず戦争は続く()
    {
        var (sim, war) = Board(Big, Big);
        Step(sim);
        Settled(war, Big, Big);
        Near(0.75, war.Score, 1e-6);                  // 旧の規則（2 倍と Clamp01）は 1.5
        Near(Expect(war), war.Score, 1e-12);
        Assert.Contains(war, sim.Diplomacy.Wars);     // 0.75＜1＝崩壊の講和に入らない
    }

    [Fact]
    public void L2_押し9対1の崩壊は戦勝点1_35で講和する()
    {
        var (sim, war) = Board(9 * Big, Big);
        Step(sim);
        Settled(war, 9 * Big, Big);
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);   // 1.35≧1＝決定的
        Near(1.35, war.Score, 1e-6);                  // 旧の規則は 1.5
        Near(Expect(war), war.Score, 1e-12);
    }

    [Fact]
    public void L3_負け手がほとんど押していない崩壊は満額1_5()
    {
        var (sim, war) = Board(Big, 0);
        Step(sim);
        Assert.True(System.Math.Abs(war.PushA - Big) <= 1e-6 * Big, $"前提が崩れた：仏の累計の押しが動いた（{war.PushA:G17}）");
        Assert.True(war.PushB <= 1e-6 * war.PushA, $"前提が崩れた：英の累計の押しが仏の 1e-6 を超えた（{war.PushB:G6}）");
        Assert.DoesNotContain(war, sim.Diplomacy.Wars);
        Near(1.5, war.Score, 1e-5);                   // 勝ち手だけが押した戦争は満額（旧の規則でも同じ＝旧の番人の性質を残す）
        Near(Expect(war), war.Score, 1e-12);
    }

    [Fact]
    public void L6_累計の押しがNaNでも崩壊の書き換えは戦勝点にNaNを入れない()
    {
        var (sim, war) = Board(double.NaN, Big);      // 腕の前の反証役の指摘 2：旗 1 の枝も 0〜1 に切る（旗 0 の Clamp01 と同じく NaN を 0 に吸う）
        Step(sim);
        Assert.True(double.IsNaN(war.PushA), "前提が崩れた：仏の累計の押しが NaN でなくなった");
        Assert.False(double.IsNaN(war.Score), $"崩壊の書き換えが NaN を戦勝点に入れた（{war.Score}）");
        Assert.Equal(0.0, war.Score);                 // 届き 0＝書き換えの後の戦勝点 0（旧の規則でも同じ）
        Assert.Contains(war, sim.Diplomacy.Wars);     // 0＜1＝決定的に届かない
    }

    [Fact]
    public void L4_計器wexitの旧の決定的はエンジンと同じ旗の届きで数える()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_rc_" + System.Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("wexit_s");
        Instruments.Configure(dir, "*");
        var (sim, war) = Board(Big, Big);
        try { Instruments.Phase(sim, Seed, "open"); Step(sim); }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); Instruments.SelectTables(null); }
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"wexit_s{Seed}.tsv"));
        try { System.IO.Directory.Delete(dir, true); } catch { }
        var h = lines[0].Split('\t');
        var rows = lines.Skip(1).Select(l => l.Split('\t')).Where(r => r[System.Array.IndexOf(h, "oldCollapseBFlag")] == "1").ToList();
        Assert.Single(rows);
        var row = rows[0];
        Assert.Equal(h.Length, row.Length);
        string Col(string name) { int i = System.Array.IndexOf(h, name); Assert.True(i >= 0, "列が無い " + name); return row[i]; }
        Assert.Equal("0", Col("oldCollapseAFlag"));
        double imp = double.Parse(Col("imposeScore"), System.Globalization.CultureInfo.InvariantCulture);   // エンジンが書き換えた後の戦勝点
        Near(0.75, imp, 1e-6);
        Assert.Equal("0", Col("oldDecisiveFlag"));    // 計器の写し＝0.75＜1
        Assert.Equal(System.Math.Abs(imp) >= 1.0 ? "1" : "0", Col("oldDecisiveFlag"));   // 計器の写しとエンジンの値の判定が一致
        Assert.Contains(war, sim.Diplomacy.Wars);
    }

    [Fact]
    public void L5_計器cpmedの書き換えの一致はエンジンと同じ旗の届きで見る()
    {
        var (sim, war) = Board(9 * Big, Big);
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_rc_" + System.Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            Step(sim);
            Assert.DoesNotContain(war, sim.Diplomacy.Wars);
            var rows = Instruments.CmRowsPending(sim.Diplomacy);
            Assert.Single(rows);
            var h = Instruments.CpmedHeaderText.Split('\t');
            var r = rows[0].Split('\t');
            Assert.Equal(h.Length, r.Length);
            string Col(string n) { int i = System.Array.IndexOf(h, n); Assert.True(i >= 0, "列が無い " + n); return r[i]; }
            Assert.Equal("1", Col("collapsedIterFlag"));
            Assert.Equal("0", Col("forcedFlag"));
            Near(1.35, double.Parse(Col("scoreIndex"), System.Globalization.CultureInfo.InvariantCulture), 1e-6);
            Assert.Equal("1", Col("overwriteMatchFlag"));   // 計器の写し（旗 1＝押しの割合）とエンジンの書き換えが一致
        }
        finally
        {
            Instruments.Configure(null, null);
            try { System.IO.Directory.Delete(dir, true); } catch { }
        }
    }
}
