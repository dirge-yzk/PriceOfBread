using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1749) 線 c223am：計器 armycmd_s（〈軍が予算と指揮を握る門〉の 2 つの条件 condA・condB と両方 both）の番人。事前登録 measurements/m1749_20261210_prereg_am.txt。
/// T1＝盤面を試験の中で置き、実績の符号 × 文民の取り分の 4 組で condA・condB・both が試験の手計算の期待と一致（both は ArmyHoldsCommand とも一致）。T2＝列の数＝見出しの数。T3＝表を選ばなければ行を書かない。
/// </summary>
[Collection("Instruments")]
public class ArmyCmdInstrumentTests
{
    private static World Board(double legitimacy, double record1, int soldiers)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(3);
        var w = sim.World;
        w.Polity = Polity.ConstitutionalMonarchy; w.ParliamentEnabled = true;
        w.Legitimacy = legitimacy;
        w.RegimeTrackRecord[1] = record1;
        foreach (var p in w.AllPops()) p.IsSoldier = soldiers > 0 && p.ClassId == PopClass.Peasant;
        return w;
    }

    private static int Col(string name) => Array.IndexOf(Instruments.ArmyCmdHeaderText.Split('\t'), name) - 3;

    [Fact]
    public void T1_条件AとBと両方が手計算の期待と一致する()
    {
        var seenB = new HashSet<bool>(); var seenBoth = new HashSet<bool>();
        foreach (double leg in new[] { 0.0, 1.0 })
            foreach (int sold in new[] { 0, 1 })
                foreach (double rec in new[] { -0.2, 0.2 })
                {
                    var w = Board(leg, rec, sold);
                    var c = Instruments.ArmyCmdCols(w);
                    double civ = double.Parse(c[Col("civ")], System.Globalization.CultureInfo.InvariantCulture);
                    double civilian = double.Parse(c[Col("civilian")], System.Globalization.CultureInfo.InvariantCulture);
                    Assert.Equal(PowerShares.CivilianInstitutions(w), civ, 12);
                    var s = PowerAffinity.Shares(w);
                    Assert.Equal(s[(int)PowerAffinity.Holder.Crown] + s[(int)PowerAffinity.Holder.Parliament], civilian, 12);
                    bool expA = rec < 0;                           // 手計算：置いた実績の符号
                    bool expB = civilian >= 0 && civilian < 1.0 - civ;   // 手計算：読んだ 2 つの値の比べ
                    Assert.Equal(expA ? "1" : "0", c[Col("condA")]);
                    Assert.Equal(expB ? "1" : "0", c[Col("condB")]);
                    Assert.Equal(expA && expB ? "1" : "0", c[Col("both")]);
                    Assert.Equal(PowerAffinity.ArmyHoldsCommand(w), c[Col("both")] == "1");
                    Assert.Equal(expA && expB ? "1" : "0", c[Col("budgetArmy")]);
                    seenB.Add(expB); seenBoth.Add(expA && expB);
                }
        Assert.True(seenB.Count == 2, "前提：条件 B の真偽が両方現れる盤面でない");
        Assert.True(seenBoth.Count == 2, "前提：両方が立つ盤面と立たない盤面の両方が要る");
    }

    [Fact]
    public void T2_列の数が見出しの数と合う()
    {
        var w = Board(0.5, -0.1, 1);
        Assert.Equal(Instruments.ArmyCmdHeaderText.Split('\t').Length - 3, Instruments.ArmyCmdCols(w).Length);
    }

    [Fact]
    public void T3_表を選ばなければ行を書かない()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_am_" + Guid.NewGuid().ToString("N"));
        var w = Board(0.5, -0.1, 1);
        try
        {
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.ArmyCmdFoldForTest(w, 1);
            Assert.False(System.IO.Directory.Exists(dir) && System.IO.Directory.GetFiles(dir, "armycmd_s*").Length > 0, "armycmd_s を選ばないのに表が出た");
            Instruments.SelectTables("armycmd_s"); Instruments.Configure(dir, "*");
            Instruments.ArmyCmdFoldForTest(w, 1);
            Assert.True(System.IO.Directory.GetFiles(dir, "armycmd_s*").Length > 0, "対照：選ぶと表が出る");
        }
        finally { Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
