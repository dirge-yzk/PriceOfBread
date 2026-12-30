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
        double people = 0, perPop = 0, spm = 1;
        var (rows, sim, regionsBefore, soldK, polityBefore) = WithTables("peaceva_s", () =>
        {
            var s = Board();
            var sp = P(s, "スペイン"); sp.Military = loserMilitary;
            people = sp.Nation!.TotalPopulation; perPop = s.Coef.InternalGarrisonPerPop; spm = s.Coef.SoldiersPerMilitary;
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
        Assert.True(perPop * people / spm > 0.01, "前提：住民を抑える兵が効く盤面");
        double line = 3.0 * (loserMilitary + perPop * people / spm);          // (2193) 屈服線＝3×抵抗（敗者の軍＋住民を抑える兵）
        Assert.True(Math.Abs(D(r, "line") - line) <= 1e-9 * line, $"屈服線 {D(r, "line")}・期待 {line}");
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

    /// <summary>(1651) c195pe 月の列は他の表の選びに依らない：peaceva_s だけを選んだ走りと全表の走りで表のバイトが一致し、monthAbs が 0 でない行があり、
    /// 年と通しの月の組が nation_s の年（四半期ごとの年）と一致する。盤面は試験の中で置く（4 国・種 1791・助走の後に 6 四半期歩き、2 つの場面で講和と屈服を直に起こす）。
    /// 歩の中で AI が自分で屈服させた行も混じりうる＝年と通しの月の組は全ての行で見て、月の位置（四半期の 3 つ目）は直に起こした 4 行だけで見る。計器の選びで世界が変わらない事は、終わりのセーブのバイトで見る。</summary>
    [Fact]
    public void 月の列は単独で選んでも全表の走りと一致し通しの月で年と組になる()
    {
        var scene = new System.Collections.Generic.List<(int Row, int Q)>();   // 直に起こした場面が足した行の番号と、その歩
        string Run(string? tables, out string dir)
        {
            scene.Clear();
            dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pvm_" + Guid.NewGuid().ToString("N"));
            Instruments.SelectTables(tables); Instruments.Configure(dir, "*");
            var uk = NationConfig.Britain().ShallowClone(); uk.OpeningStateMonopolyTier = 0;
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), uk, NationConfig.Austria()], 1791UL, _ => new UtilityAgent());
            try
            {
                Instruments.Phase(sim, 1789UL, "open"); sim.StartWarmup(); Instruments.Phase(sim, 1789UL, "warm");
                for (int q = 0; q < 6; q++)
                {
                    sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q);
                    if (q == 1 || q == 4)
                    {
                        var d = sim.Diplomacy;
                        var fr = d.Powers.Find(p => p.BaseName == "フランス")!; var pr = d.Powers.Find(p => p.BaseName == "プロイセン")!;
                        int n0 = Instruments.PvRowsPending(d).Count;
                        d.ResolvePeace(sim.Coef, new War { A = fr, B = pr, Score = 1.5 });
                        d.Subjugate(fr, d.Powers.Find(p => p.BaseName == "オーストリア")!, sim.Coef);
                        for (int i = n0; i < Instruments.PvRowsPending(d).Count; i++) scene.Add((i, q));
                    }
                }
                Instruments.Close(sim);
                using var ms = new System.IO.MemoryStream(); SaveGame.Save(sim, ms); return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ms.ToArray()));
            }
            finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
        }
        string d1 = "", d2 = "";
        try
        {
            string w1 = Run("peaceva_s", out d1); var scene1 = scene.ToArray(); string w2 = Run(null, out d2);
            Assert.Equal(w1, w2); Assert.Equal(scene1, scene.ToArray());   // 表の選びで世界も場面の行も変わらない
            string a = System.IO.Path.Combine(d1, "peaceva_s1789.tsv"), b = System.IO.Path.Combine(d2, "peaceva_s1789.tsv");
            Assert.True(System.IO.File.Exists(a) && System.IO.File.Exists(b), "対照：単独の走りと全表の走りの両方で peaceva_s が出る");
            Assert.True(System.IO.File.ReadAllBytes(a).AsSpan().SequenceEqual(System.IO.File.ReadAllBytes(b)), "単独で選んだ peaceva_s のバイトが全表の走りと一致しない（月の出どころが他の表の選びに依っている）");
            var lines = System.IO.File.ReadAllLines(a);
            Assert.Equal(string.Join('	', Hdr), lines[0]);
            var rows = lines.Skip(1).ToList();
            var own = scene.Select(x => rows[x.Row]).ToList();   // 直に起こした講和 2 件と屈服 2 件
            Assert.Equal(new[] { "peace フランス プロイセン", "subjugate フランス オーストリア", "peace フランス プロイセン", "subjugate フランス オーストリア" }, own.Select(r => $"{Col(r, "path")} {Col(r, "winner")} {Col(r, "loser")}"));
            Assert.All(rows, r => Assert.True(int.Parse(Col(r, "monthAbs")) > 0, "monthAbs が 0＝通しの月が入っていない"));
            // 年と通しの月の組：通しの月 ÷12 は 1783 年からの年数ではなく走りの始まりからの月＝年は monthAbs の 12 か月ごとに 1 つ進む。nation_s の年の列から独立に作った 〈四半期 q の年〉と比べる。
            var nat = System.IO.File.ReadAllLines(System.IO.Path.Combine(d2, "nation_s1789.tsv"));
            var nh = nat[0].Split('	'); int iy = Array.IndexOf(nh, "year"), iq = Array.IndexOf(nh, "quarter");
            Assert.True(iy >= 0 && iq >= 0, "nation_s に year・quarter の列が無い");
            var yearOfQuarter = nat.Skip(1).Select(l => l.Split('	')).GroupBy(f => int.Parse(f[iq])).ToDictionary(g => g.Key, g => int.Parse(g.First()[iy]));
            foreach (var r in rows)
            {
                int ma = int.Parse(Col(r, "monthAbs")), yr = int.Parse(Col(r, "year"));
                int q = ma / Calendar.MonthsPerQuarter;   // 通しの月＝四半期×3＋m
                Assert.True(yearOfQuarter.TryGetValue(q, out int ny), $"nation_s に四半期 {q} が無い（monthAbs={ma}）");
                Assert.Equal(ny, yr);
            }
            // 通しの月の組を締める：直に起こした 2 つの場面は q＝1 と q＝4 の歩の後＝最後の歩の月（四半期の 3 つ目＝m＝2）。月の取り違え（÷3 など）は年が同じでも落ちる。
            // (2393) 試験のバグの直し：母集合を注のとおり〈直に起こした場面の行〉にする。AI が自分から起こした行は外交の歩のどの月にも出うる（出るかどうかは軌道しだい）。
            var labels = yearOfQuarter.Keys.OrderBy(k => k).ToList();
            Assert.All(own, r => Assert.Equal(2, int.Parse(Col(r, "monthAbs")) % Calendar.MonthsPerQuarter));
            Assert.Equal(new[] { labels[1], labels[1], labels[4], labels[4] }, own.Select(r => int.Parse(Col(r, "monthAbs")) / Calendar.MonthsPerQuarter)); Assert.Equal(scene.Select(x => labels[x.Q]), own.Select(r => int.Parse(Col(r, "monthAbs")) / Calendar.MonthsPerQuarter));
        }
        finally
        {
            foreach (var d in new[] { d1, d2 }) try { if (d.Length > 0) System.IO.Directory.Delete(d, true); } catch { }
        }
    }
}
