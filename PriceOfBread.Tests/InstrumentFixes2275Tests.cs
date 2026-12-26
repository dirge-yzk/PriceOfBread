using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2275) c353gg 計器と道具の誤りの直し（世界の結果は変えない）：件ごとに手の数で見る試験。
/// 期待は本体の関数を呼ばず、盤面に置いた値から手で作る。どれも直しの前の木で赤（事前登録 measurements/m2275_*_prereg_gg.txt [3]）。
/// 戦時の充足の内訳（B5）は InstrumentsArmsTests の A3。
/// </summary>
[Collection("Instruments")]
public class InstrumentFixes2275Tests
{
    private const ulong Seed = 2275UL;
    private static NationConfig[] Three() => [NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()];

    private sealed class Tab
    {
        public string[] H = []; public List<string[]> R = [];
        public int I(string n) { int i = Array.IndexOf(H, n); Assert.True(i >= 0, "列が無い " + n); return i; }
        public string S(string[] r, string n) => r[I(n)];
        public double D(string[] r, string n) { var s = r[I(n)]; return s == "nan" ? double.NaN : double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    }
    private static Tab Read(string dir, string kind)
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{kind}_s{Seed}.tsv"));
        return new Tab { H = lines[0].Split('\t'), R = lines.Skip(1).Select(l => l.Split('\t')).ToList() };
    }

    private sealed class Rig : IDisposable
    {
        public string Dir; public MultiNationSim Sim; private int _q;
        public Rig(string tables, NationConfig[]? cfg = null, bool warm = true)
        {
            Dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fx2275_" + Guid.NewGuid().ToString("N"));
            Instruments.Configure(Dir, "*"); Instruments.SelectTables(string.Join(",", tables.Split(',').Select(t => t + "_s")));
            Sim = new MultiNationSim(cfg ?? Three(), Seed, _ => new UtilityAgent()) { DiplomacyFrozen = true };
            Instruments.Phase(Sim, Seed, "open");
            if (warm) { Sim.StartWarmup(); Instruments.Phase(Sim, Seed, "warm"); }
        }
        /// <summary>1 四半期進めて計器を書く（試合の四半期の番号 q は 0 から）。</summary>
        public int Step() { Sim.StepQuarter(); return Write(); }
        /// <summary>四半期を進めるだけ（盤面を置いてから Write で書く）。</summary>
        public void Advance() => Sim.StepQuarter();
        public int Write() { Instruments.Quarter(Sim, Seed, _q); return _q++; }
        public int Q => _q;
        public Tab Done(string kind) { Instruments.Close(Sim); return Read(Dir, kind); }
        public void Dispose() { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(Dir, true); } catch { } }
    }

    private static void Spawn(MultiNationSim sim, Simulation parent, Region r)
    {
        int n0 = sim.Nations.Count;
        typeof(MultiNationSim).GetMethod("SpawnNation", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, [parent, new List<Region> { r }, null]);
        Assert.Equal(n0 + 1, sim.Nations.Count);
    }

    // ---- B65 pxgoods_s：輸入と輸出の列が前の清算の量を読む ----
    [Fact]
    public void B65_貿易の在る国の輸入と輸出の列は0でない()
    {
        using var rig = new Rig("pxgoods", [NationConfig.France(), NationConfig.Britain()]);
        for (int i = 0; i < 8; i++) rig.Step();
        var t = rig.Done("pxgoods");
        double imp = 0, exp = 0; int rowsImp = 0, rowsExp = 0;
        foreach (var r in t.R) { double a = t.D(r, "lastImportQty"), b = t.D(r, "lastExportQty"); imp += a; exp += b; if (a > 0) rowsImp++; if (b > 0) rowsExp++; }
        Assert.True(t.R.Count > 100, $"調べた行が少ない {t.R.Count}");
        Assert.True(rowsImp >= 5 && rowsExp >= 5, $"輸入の行 {rowsImp}・輸出の行 {rowsExp}（全て 0 なら月の頭の 0 戻しの後を読んでいる）");
        Assert.True(imp > 0 && exp > 0);
    }

    // ---- B66 途中で生まれた国の四半期の番号 ----
    [Fact]
    public void B66_途中で建国した国の行の四半期と年が合う()
    {
        using var rig = new Rig("idn,facfloor2,fsx,pinit");
        for (int i = 0; i < 4; i++) rig.Step();
        var parent = rig.Sim.Nations[2];
        Spawn(rig.Sim, parent, parent.World.Regions[^1]);
        rig.Sim.Nations[^1].World.Tick += Calendar.DaysPerQuarter;   // 途中で生まれた国は World.Tick（国ごとの暦）が試合の四半期とずれうる＝1 四半期先へずらして番号の作りが国の暦に依らないことを見る
        typeof(World).GetField("_moTrend", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(rig.Sim.Nations[^1].World, 0.0);   // (2322) 趨勢を継げなかった建国（親か子の産出が 0 など）の盤＝最初の締めが基準を置き pinit の行を書く。継げた国はこの行を書かない
        for (int i = 0; i < 4; i++) rig.Step();   // 試合の四半期 4〜7（新しい国の World.Tick と呼びの回数は 0 から数える）
        Instruments.Close(rig.Sim);
        foreach (var (kind, qcol, plus1) in new[] { ("idn", "quarter", true), ("facfloor2", "quarter", true), ("fsx", "time", false), ("pinit", "time", false) })
        {
            var t = Read(rig.Dir, kind);
            int lastRows = 0; int maxQ = int.MinValue;
            foreach (var r in t.R)
            {
                string lab = t.S(r, qcol);
                if (lab.StartsWith('w')) continue;   // 助走の行は今のまま
                int n = int.Parse(lab.TrimStart('q')); maxQ = Math.Max(maxQ, n);
            }
            if (kind == "pinit") { Assert.True(t.R.Any(r => t.S(r, qcol) == "q4"), "pinit：建国した国の最初の行（試合の四半期 4）が無い"); Assert.True(t.R.All(r => t.S(r, qcol) is "w0" or "q4"), "pinit：" + string.Join(",", t.R.Select(r => t.S(r, qcol)).Distinct())); continue; }
            Assert.True(plus1 ? maxQ == 8 : maxQ == 7, $"{kind}：最後の四半期の番号 {maxQ}");
            if (plus1) foreach (var lab in new[] { "5", "6", "7", "8" }) Assert.True(t.R.Count(r => t.S(r, qcol) == lab) == 4, $"{kind}：{lab} の行が国の数（4）でない＝{t.R.Count(r => t.S(r, qcol) == lab)}");
            // 手の数：番号の最大の行（最後の四半期）には、親 2 国＋建国前からの 1 国＋新しい国＝4 国の行が在る
            foreach (var r in t.R) if (t.S(r, qcol) == (plus1 ? "8" : "q7")) lastRows++;
            if (kind != "pinit") Assert.True(lastRows >= 4, $"{kind}：最後の四半期の行が {lastRows}");
        }
    }

    [Fact]
    public void B66_助走の行は頭を替えず本番の行だけ替える()
    {
        Assert.Equal("w3\tx\t1783", Instruments.GameQ("w3\tx\t1783", 40));
        Assert.Equal("q40\tx\t1783", Instruments.GameQ("q2\tx\t1783", 40));
        Assert.Equal("41\tx", Instruments.HeadQ("3\tx", 41));
    }

    // ---- B67 nation_s の建設の配給率 ----
    [Fact]
    public void B67_建設の配給率の列は建造物と機械と労働の3つ()
    {
        using var rig = new Rig("nation");
        for (int i = 0; i < 3; i++) rig.Step();
        var t = rig.Done("nation");
        var cols = t.H.Where(h => h.StartsWith("constructionRation")).ToArray();
        Assert.Equal(["constructionRationBuildingMean", "constructionRationMachineMean", "constructionRationLaborMean"], cols);
    }

    // ---- B167 aib_s の国営の 3 列：直しの途中の国営も数え、産出 0 は作った量で見る ----
    [Fact]
    public void B167_直しの途中で産出0の国営を1件と数える()
    {
        using var rig = new Rig("aib");
        rig.Advance(); rig.Write();   // q0
        rig.Advance();                // 月の中で作り手の産出と工事は決まり直す＝盤面は進めた後・書く前に置く
        var nat = rig.Sim.Nations[2]; var w = nat.World; var reg = w.Regions[0];
        bool PlacedOf(Producer x) => !FactoryEquipment.SeatUnits(x, w.Coef, true) || reg.SlotsPlaced;   // 国営の棟の数えが読む〈置き済み〉と同じ読み（World.StateUnitsOf の手の写し）
        var p = reg.Producers.First(x => !x.Bankrupt && x.GoodId >= 0 && x.GoodId < Catalog.Goods.Length && FactoryEquipment.UnitSeats(x, w.Coef, PlacedOf(x)) > 1e-6);
        double seats = FactoryEquipment.UnitSeats(p, w.Coef, PlacedOf(p));
        p.BuiltScale = 3.0 * seats;   // 国営の持分 3 棟
        p.ConstructionLeft = 0; p.Output = 1.0; p.LastInputFill = 1.0;
        Assert.Equal(3, w.StateUnitsOf(p));
        string nm = Instruments.NameOf(w);
        rig.Write();   // q1：完成して動いている（行 A）
        rig.Advance();
        p.BuiltScale = 3.0 * seats; p.ConstructionLeft = 1.0; p.Output = 0.0; p.LastInputFill = 1.0; p.Bankrupt = false;   // 直しの途中・産出 0
        rig.Write();   // q2（行 B）
        rig.Advance();
        p.BuiltScale = 3.0 * seats; p.ConstructionLeft = 0; p.Output = 1.0; p.LastInputFill = 0.0; p.Bankrupt = false;   // (2284) 0 の 342 計画 1・材料 0＝作った量 0（工事は済み・産出の計画だけ 1）
        rig.Write();   // q3（行 C）
        var t = rig.Done("aib");
        string[] rowsOf(string q) => t.R.Where(r => t.S(r, "quarter") == q && t.S(r, "nation") == nm).Select(r => string.Join("|", t.D(r, "builtUnits"), t.D(r, "builtIdleUnits"))).ToArray();
        // 行 A と行 B の間に国営の棟の数は変わらない＝builtUnits は同じ。止まっている分は builtIdleUnits が 3 棟増える（手の数）
        var a = t.R.First(r => t.S(r, "quarter") == "1" && t.S(r, "nation") == nm); var b = t.R.First(r => t.S(r, "quarter") == "2" && t.S(r, "nation") == nm);
        Assert.Equal(t.D(a, "builtUnits"), t.D(b, "builtUnits"));
        Assert.Equal(t.D(a, "builtIdleUnits") + 3.0, t.D(b, "builtIdleUnits"));
        Assert.Contains(Catalog.Goods[p.GoodId].Name + ":", t.S(b, "builtIdleGoods"));
        var c = t.R.First(r => t.S(r, "quarter") == "3" && t.S(r, "nation") == nm);   // 行 C：計画（Output）は 1 でも材料が 0 で作った量が 0＝止まっている棟として数える（Output で見ると 0 のまま）
        Assert.Equal(t.D(a, "builtUnits"), t.D(c, "builtUnits"));
        Assert.Equal(t.D(a, "builtIdleUnits") + 3.0, t.D(c, "builtIdleUnits"));
        Assert.Contains(Catalog.Goods[p.GoodId].Name + ":", t.S(c, "builtIdleGoods"));
    }

    // ---- B186 reform_s の教育の買い：州を割譲した期に負にも跳ねにもならない ----
    [Fact]
    public void B186_州を割譲した期に教育の買いは負にならない()
    {
        using var rig = new Rig("reform");
        for (int i = 0; i < 3; i++) rig.Step();
        var parent = rig.Sim.Nations[2]; var r = parent.World.Regions[^1];
        r.CumEducationCost += 3.0e6;   // この州が開始からの累計で 300 万の教育費を持つ盤面
        rig.Step();                    // q3：累計の増えは買いとして数える
        Spawn(rig.Sim, parent, r);     // 割譲（旧の式＝今持つ州の累計の和の引き算は −100 万を超えて落ちる）
        rig.Step();                    // q4
        var t = rig.Done("reform");
        foreach (var row in t.R)
        {
            double buy = t.D(row, "educationBuyPerMonth");
            Assert.True(!double.IsNaN(buy) && buy >= 0, $"{t.S(row, "quarter")}/{t.S(row, "nation")}：教育の買い {buy}");
        }
        double q3 = t.R.Where(x => t.S(x, "quarter") == "3").Max(x => t.D(x, "educationBuyPerMonth"));
        Assert.True(q3 > 5.0e5, $"対照：増えた期の買い {q3} が 300 万の増えを拾っていない");   // 300 万÷(3 か月)＝100 万
        double q4 = t.R.Where(x => t.S(x, "quarter") == "4").Max(x => t.D(x, "educationBuyPerMonth"));
        Assert.True(q4 < 5.0e5, $"割譲の期の買い {q4} が跳ねた");
    }

    // ---- B202 pop_s の平常の死亡率 ----
    [Fact]
    public void B202_平常の死亡率は飢えの死を含まない()
    {
        using var rig = new Rig("pop");
        for (int i = 0; i < 2; i++) rig.Step();
        var w = rig.Sim.Nations[2].World;
        var pop = w.AllPops().First(x => !x.IsSoldier && x.Size > 0);
        var wts = new double[pop.Ages.Length]; Array.Fill(wts, 1.0);
        Instruments.DemoFamine(w, pop, 5.0, wts);   // 飢えの死を 5 を足す
        rig.Step();
        string nm = Instruments.NameOf(w);
        var t = rig.Done("pop");
        int checkedRows = 0, famineRows = 0;
        foreach (var r in t.R.Where(x => t.S(x, "scope") == "N"))
        {
            double dn = t.D(r, "deathsNormalK"), df = t.D(r, "deathsFamineK"), pm = t.D(r, "popMeanK"), mo = t.D(r, "monthsCount"), cdrN = t.D(r, "cdrNormalPerMille");
            if (!(pm > 0) || !(mo > 0)) continue;
            double hand = dn / (pm * mo) * 12 * 1000;   // 手の数：平常の死÷（月ごとの人口の和）×12×1000
            Assert.True(Math.Abs(cdrN - hand) <= 1e-6 * Math.Max(1.0, Math.Abs(hand)), $"{t.S(r, "quarter")}/{t.S(r, "nation")}：cdrNormal {cdrN}・手の数 {hand}");
            if (df > 0) famineRows++;
            checkedRows++;
        }
        Assert.True(checkedRows >= 6);
        Assert.True(famineRows >= 1, "対照：飢えの死の在る行が無い");
    }

    // ---- B144 下流の無い財：首都の外だけに需要の在る財は死蔵に数えない ----
    [Fact]
    public void B144_首都の外だけに需要の在る財は下流の無い財に数えない()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], Seed, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        var un = ProductionDiag.UnavailableGoods(sim, sim.Coef);
        var cands = Catalog.Goods.Where(g => !g.IsColonial && !(g.Id < un.Length && un[g.Id])).Select(g => g.Id).Take(2).ToArray();
        Assert.Equal(2, cands.Length);
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets) m.LastDemand = 5.0;   // 他の財は全て需要あり
        int a = cands[0], b = cands[1];
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) { r.Markets[a].LastDemand = 0; r.Markets[b].LastDemand = 0; }
        var uk = sim.Nations[1].World; Assert.True(uk.Regions.Count >= 2);
        uk.Regions[1].Markets[a].LastDemand = 7.0;   // 首都でない州だけが買う
        var names = Metrics.Compute(sim).DeadEndNames ?? [];
        Assert.DoesNotContain(names, n => n.StartsWith(a + ":"));   // 首都の外だけに需要＝数えない
        Assert.Contains(names, n => n.StartsWith(b + ":"));          // どこにも需要が無い＝数える
        Assert.Equal(7.0, Metrics.MaxRegionDemand(sim, a));
        Assert.Equal(0.0, Metrics.MaxRegionDemand(sim, b));
    }

    // ---- B63 遊びの箱の主要財の産地：製法が 2 つの州は和 ----
    [Fact]
    public void B63_製法が2つの州の産地は規模と作った量の和になる()
    {
        var sim = new MultiNationSim([NationConfig.Britain()], Seed, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        var reg = w.Regions.First(r => r.Producers.GroupBy(p => p.GoodId).Any(g => g.Count() >= 2));
        int gid = reg.Producers.GroupBy(p => p.GoodId).First(g => g.Count() >= 2).Key;
        foreach (var r in w.Regions) foreach (var p in r.Producers.Where(p => p.GoodId == gid)) { p.Scale = 0; p.Output = 0; }
        var two = reg.Producers.Where(p => p.GoodId == gid).Take(2).ToArray();
        two[0].Scale = 2.0; two[0].Output = 10.0; two[0].LastInputFill = 1.0;
        two[1].Scale = 3.0; two[1].Output = 4.0; two[1].LastInputFill = 0.5;
        var sites = Metrics.GoodSites(w, gid);
        Assert.Single(sites);
        Assert.Equal(reg.Name, sites[0].Region);
        Assert.Equal(5.0, sites[0].Scale, 9);
        Assert.Equal(10.0 * 1.0 + 4.0 * 0.5, sites[0].Made, 9);   // (2284) 手の数 10＋2＝12（Output は規模を掛けた後の量＝規模をもう一度掛けない・0 の 337）
    }
}
