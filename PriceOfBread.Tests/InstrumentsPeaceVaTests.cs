using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1646) c194va 計器 <c>peaceva_s</c>（講和と屈服の 1 件 1 行の力の比）の番人。事前登録 measurements/m1646_20261205_prereg_va.txt [2]。
/// 盤面は試験の中で置く（軍の量・艦の割合・文化・宗教）。期待値は盤面に置いたリテラルと、試験が自分で数えた兵の数から作る（計器の式を呼ばない）。</summary>
[Collection("Instruments")]
public class InstrumentsPeaceVaTests
{
    static MultiNationSim Board()
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "プロイセン", "ザクセン" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations)
        {
            var p = n.World.SelfPower!;
            p._fleetDriven = false; p.Military = 1000; p.NavalShare = new Share(0.1); p.NavySkillMul = 1.0; p.ArmySkillMul = 1.0;
        }
        foreach (var p in sim.Diplomacy.Powers) if (p.Nation is null) p.Military = 0;
        P(sim, "フランス").Culture = "フランス"; P(sim, "スペイン").Culture = "トルコ";
        P(sim, "プロイセン").Culture = "ドイツ"; P(sim, "ザクセン").Culture = "ドイツ";
        foreach (var n in sim.Nations) n.World.SelfPower!.Religion = "カトリック";
        return sim;
    }

    static Power P(MultiNationSim sim, string name) => sim.Nations.First(n => n.World.SelfPower!.Name == name).World.SelfPower!;
    static double SoldK(World w) { double s = 0; foreach (var pop in w.AllPops()) if (pop.IsSoldier) s += pop.Size; return s; }

    static T WithTables<T>(string? tables, Func<T> body)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pv_" + Guid.NewGuid().ToString("N"));
        try { Instruments.SelectTables(tables); Instruments.Configure(dir, "*"); return body(); }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    static string[] Hdr => Instruments.PeaceVaHeaderText.Split('\t');
    static string Col(string row, string name) => row.Split('\t')[Array.IndexOf(Hdr, name)];
    static double D(string row, string name) => double.Parse(Col(row, name), System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(1.0, true)]
    [InlineData(1e6, false)]
    public void 講和1件で1行が出て列が盤面と一致する(double loserMilitary, bool expectVassal)
    {
        var (rows, sim, regionsBefore, soldK, polityBefore) = WithTables("peaceva_s", () =>
        {
            var s = Board();
            var sp = P(s, "スペイン"); sp.Military = loserMilitary;
            bool first = true;   // (1646) 兵の頭数も同じ強さに置く（屈服線が兵の頭数を読む旗 SubmitLineReadsSoldiers 1 でも Military の 0 でも同じ盤面）
            foreach (var pop in sp.Nation!.AllPops()) if (pop.IsSoldier) { pop.Size = first ? loserMilitary * s.Coef.SoldiersPerMilitary : 0; first = false; }
            int rb = sp.Nation!.Regions.Count; double sk = SoldK(sp.Nation!); var pb = sp.Nation!.Polity;
            s.Diplomacy.ResolvePeace(s.Coef, new War { A = P(s, "フランス"), B = sp, Score = 1.5 });
            return (Instruments.PvRowsPending(s.Diplomacy), s, rb, sk, pb);
        });
        Assert.Single(rows);
        var r = rows[0];
        var spain = P(sim, "スペイン");
        Assert.Equal(Hdr.Length, r.Split('\t').Length);
        Assert.Equal("peace", Col(r, "path"));
        Assert.Equal("フランス", Col(r, "winner"));
        Assert.Equal("スペイン", Col(r, "loser"));
        Assert.Equal(1000.0, D(r, "winMil"));
        Assert.Equal(loserMilitary, D(r, "loseMil"));
        Assert.Equal(900.0, D(r, "winLand"), 9);                       // 1000×(1−0.1)×1
        Assert.Equal(3.0 * Math.Max(0.05, loserMilitary), D(r, "line"), 9);   // 屈服線＝3×max(床 0.05, 敗者の軍)
        Assert.Equal(soldK, D(r, "loseSoldK"), 9);
        Assert.Equal(1.5, D(r, "absScore"));
        Assert.Equal("1", Col(r, "crushing"));
        Assert.Equal("1", Col(r, "vEntered"));
        Assert.Equal(expectVassal ? "1" : "0", Col(r, "vAcc"));
        Assert.Equal(expectVassal ? "1" : "0", Col(r, "vassalMade"));
        Assert.Equal(expectVassal, sim.Diplomacy.Suzerain(spain) == P(sim, "フランス"));
        Assert.Equal(regionsBefore - spain.Nation!.Regions.Count, (int)D(r, "regionsLost") + (regionsBefore - (int)D(r, "regionsAtAcc")));   // 植民地格の州の割譲（属国化の席の前）＋属国化の席の後の割譲＝盤面の州の減り   // 植民地格の州が無い盤面＝割譲の全てが本国の割譲
        Assert.Equal(spain.Nation!.Polity != polityBefore ? "1" : "0", Col(r, "regimeImposed"));
        Assert.True(D(r, "ratio") > 0 && double.IsFinite(D(r, "ratio")));
        Assert.Equal(D(r, "force") / D(r, "line"), D(r, "ratio"), 12);
    }

    [Fact]
    public void 境界の割譲の州の数が盤面の差と一致する()
    {
        var (rows, lost) = WithTables("peaceva_s", () =>
        {
            var s = Board();
            var sp = P(s, "スペイン"); sp.Military = 1e6;
            int rb = sp.Nation!.Regions.Count;
            s.Diplomacy.ResolvePeace(s.Coef, new War { A = P(s, "フランス"), B = sp, Score = 1.5 });
            return (Instruments.PvRowsPending(s.Diplomacy), rb - sp.Nation!.Regions.Count);
        });
        Assert.Single(rows);
        Assert.True(lost >= 1, "前提：割譲が起きる盤面");
        Assert.Equal(1, (int)D(rows[0], "regionsLost"));   // 属国化の席の後の境界の割譲は 1 州（CedeTerritoryOnce の 1 回）
        Assert.Equal(lost, (int)D(rows[0], "regionsLost") + (int)D(rows[0], "captured"));   // 残りは植民地格の州の割譲（ColonyList を持たない国＝奪取の数は州の数）
    }

    [Fact]
    public void 屈服の道も同じ列で1行()
    {
        var rows = WithTables("peaceva_s", () =>
        {
            var s = Board();
            P(s, "ザクセン").Military = 1.0;
            s.Diplomacy.Subjugate(P(s, "プロイセン"), P(s, "ザクセン"), s.Coef);
            return Instruments.PvRowsPending(s.Diplomacy);
        });
        Assert.Single(rows);
        Assert.Equal("subjugate", Col(rows[0], "path"));
        Assert.Equal("プロイセン", Col(rows[0], "winner"));
        Assert.Equal(1.0, D(rows[0], "loseMil"));
        Assert.Equal("1", Col(rows[0], "submit"));
        Assert.Equal("1", Col(rows[0], "vassalMade"));
    }

    [Fact]
    public void 表を選ばない走りは何も積まない()
    {
        var rows = WithTables("nation_s", () =>
        {
            var s = Board();
            P(s, "スペイン").Military = 1.0;
            s.Diplomacy.ResolvePeace(s.Coef, new War { A = P(s, "フランス"), B = P(s, "スペイン"), Score = 1.5 });
            s.Diplomacy.Subjugate(P(s, "プロイセン"), P(s, "ザクセン"), s.Coef);
            return Instruments.PvRowsPending(s.Diplomacy);
        });
        Assert.Empty(rows);
    }
}
