using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1019) 線 c95pc：貿易の段0″ の計器 <c>prodcap_s</c>（年×州×生産者の播種の能力と賦存の級・読むだけ）の番人。事前登録 measurements/m1019_20261110_prereg_pc.txt [3]。
/// P1＝(年,国,財) の Σ output が nationgood_s の producedQty と合う（量の保存・Capacity を書くと赤）。P2＝書いた productivity が 財の生産性×7.0×endowFromProductivity と合う（級 X/E/Z/N/S/F の全てを含む）。
/// P3＝Mu5 を拾う：構築の後に Productivity を 2 倍にしても RoRead の級・規則値・豊富側の費用が動かない（級を Productivity から決める変異で赤）。P4＝見出しと年の規則（NgYear の年でなくても開幕の最初の年は書く）。
/// 何もしない計器は 0 行で緑になる＝全ての門に〈正の行が 1 つ以上ある〉対照を置く。
/// </summary>
[Collection("Instruments")]
public class ProdcapInstrumentTests
{
    private const ulong Seed = 1789UL;
    private static NationConfig Sicily() => WorldData.Nations().First(n => n.Provinces.Any(p => p.City == "パレルモ"));
    private static NationConfig[] Configs() => [NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria(), Sicily()];
    private static MultiNationSim Make() => new(Configs(), Seed, _ => new UtilityAgent(), null);

    private sealed class Tab
    {
        public string[] H = []; public List<string[]> R = [];
        public int I(string n) { int i = Array.IndexOf(H, n); Assert.True(i >= 0, "列が無い " + n); return i; }
        public double D(string[] r, string n) { var s = r[I(n)]; return s == "nan" ? double.NaN : double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    }
    private static Tab Read(string dir, string kind)
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{kind}_s{Seed}.tsv"));
        return new Tab { H = lines[0].Split('\t'), R = lines.Skip(1).Select(l => l.Split('\t')).ToList() };
    }


    // (2104) c315ss 自給を先に：主食の作物の LastProduced は作り手の作った量の和＋豊作の余り F（作り手の行でない農家の層の作物）。
    //   nationgood_s を書く四半期（q%4==3・NationgoodOutputEventTests の歩きと同じ点）に、計器の読む口 SurplusOf で州の財ごとの F を (年,国,財) へ足して残す＝期待は〈計器の和＋F〉。
    static readonly Dictionary<(string, string, string), double> Surplus = new();
    static void SnapSurplus(MultiNationSim sim)
    {
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nm = Instruments.NameOf(w), y = w.Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (var r in w.Regions)
                for (int g = 0; g < r.Markets.Length && g < Catalog.Goods.Length; g++)
                {
                    double f = Instruments.SurplusOf(r, g);
                    if (f != 0) { var k = (y, nm, Catalog.Goods[g].Name); Surplus[k] = Surplus.GetValueOrDefault(k) + f; }
                }
        }
    }
    private static (string dir, Action restore) Run(int quarters, int everyYears)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pc_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = everyYears;
        var sim = Make();
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        Instruments.Phase(sim, Seed, "open");
        sim.StartWarmup();
        Instruments.Phase(sim, Seed, "warm");
        Surplus.Clear();
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); if (q % 4 == 3) SnapSurplus(sim); Instruments.Quarter(sim, Seed, q); } }
        finally { Instruments.Close(sim); }
        return (dir, () => { Instruments.NgEveryYears = every0; Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } });
    }

    /// <summary>P1：量の保存。nationgood_s にある年だけで (年,国,財) の Σ output が producedQty と合う（1e-9）。下側＝書かないと対照の件数で赤・上側＝Capacity を書くと赤。</summary>
    [Fact]
    public void P1_産出の和はnationgoodの産出と合う()
    {
        var (dir, restore) = Run(12, 1);
        try
        {
            var pc = Read(dir, "prodcap"); var ng = Read(dir, "nationgood");
            var sum = new Dictionary<(string, string, string), double>();
            int iy = pc.I("year"), inat = pc.I("ownerNation"), ig = pc.I("good");
            foreach (var r in pc.R) { var k = (r[iy], r[inat], r[ig]); sum[k] = sum.GetValueOrDefault(k) + pc.D(r, "output"); }
            int cmp = 0, pos = 0, fpos = 0;
            foreach (var r in ng.R)
            {
                double want = ng.D(r, "producedQty"); var k = (r[ng.I("year")], r[ng.I("nation")], r[ng.I("good")]);
                double got = sum.GetValueOrDefault(k) + Surplus.GetValueOrDefault(k);   // (2104) c315ss 計器の和＋豊作の余り F
                Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(Math.Abs(want), 1e-300) + 1e-12, $"{k}：計器 {got}・nationgood {want}");
                cmp++; if (want > 1e-6) pos++; if (Surplus.GetValueOrDefault(k) > 1e-6) fpos++;
            }
            Assert.True(cmp >= 1000, $"調べた組が少ない {cmp}");
            Assert.True(pos >= 200, $"産出が正の組が少ない {pos}");
            Assert.True(fpos >= 2, $"余り F が正の組が少ない {fpos}（対照の件数＝余りを足す道を通った組・下限 2 は結果を見た後に置いた＝実測 4・m2104 追記 3）");
            Assert.True(pc.R.Count >= 20000, $"行が少ない {pc.R.Count}");
        }
        finally { restore(); }
    }

    /// <summary>P2：書いた productivity÷(財の生産性×7.0) が endowFromProductivity と合う（nan の行は級 F・役務・代替レシピ）。級 X・E・Z・N・S・F が全て現れる。</summary>
    [Fact]
    public void P2_生産性と賦存の倍率の突き合わせ()
    {
        var (dir, restore) = Run(4, 1);
        try
        {
            var pc = Read(dir, "prodcap");
            var prod = new Dictionary<string, double>();
            foreach (var g in Catalog.Goods) prod.TryAdd(g.Name, g.Productivity);
            int ig = pc.I("good"), ic = pc.I("class"); int cmp = 0, bad = 0, badRule = 0; var cls = new HashSet<string>(); var ruleN = new Dictionary<string, int>();
            foreach (var r in pc.R)
            {
                cls.Add(r[ic]);
                double e = pc.D(r, "endowFromProductivity");
                if (double.IsNaN(e)) continue;
                double want = pc.D(r, "productivity") / (prod[r[ig]] * 7.0);
                cmp++; if (Math.Abs(want - e) > 1e-9 * Math.Max(1.0, Math.Abs(e))) bad++;
                // 級の札と倍率の突き合わせ（手で置いた規則値：S＝1.0・N＝0.4×既定の ResourceScarcityScale・Z＝0）。級の規則を落とした写しは札と倍率が食い違う
                double? rule = r[ic] == "S" ? 1.0 : r[ic] == "N" ? 0.4 * new Coefficients().ResourceScarcityScale : r[ic] == "Z" ? 0.0 : null;
                if (rule is { } rv) { ruleN[r[ic]] = ruleN.GetValueOrDefault(r[ic]) + 1; if (Math.Abs(e - rv) > 1e-9) badRule++; }
            }
            Assert.Equal(0, bad);
            Assert.Equal(0, badRule);
            foreach (var k in new[] { "S", "N", "Z" }) Assert.True(ruleN.GetValueOrDefault(k) >= 1, "規則値の対照が無い " + k);
            Assert.True(cmp >= 1000, $"比べた行が少ない {cmp}");
            foreach (var k in new[] { "X", "E", "Z", "N", "S", "F" }) Assert.Contains(k, cls);
        }
        finally { restore(); }
    }

    /// <summary>P3：Mu5 を拾う。構築の後に Productivity を 2 倍にしても、RoRead の級・規則値・豊富側の費用は動かない（動くのは endow だけ＝摂動が効いた対照）。級 X・E・N・S の各 1 個体。</summary>
    [Fact]
    public void P3_級はProductivityから決まらない()
    {
        var sim = Make();
        var found = new Dictionary<string, (World w, Region r, Producer p)>();
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Producers)
                {
                    if (!p.IsRgo) continue;
                    var x = Instruments.RoRead(n.World, r, p);
                    if ((x.Class is "X" or "E" or "N" or "S") && !found.ContainsKey(x.Class)) found[x.Class] = (n.World, r, p);
                }
        foreach (var k in new[] { "X", "E", "N", "S" }) Assert.True(found.ContainsKey(k), "級の対照が無い " + k);
        foreach (var (k, (w, r, p)) in found)
        {
            var before = Instruments.RoRead(w, r, p);
            double p0 = p.Productivity;
            p.Productivity = p0 * 2.0;
            try
            {
                var after = Instruments.RoRead(w, r, p);
                Assert.Equal(before.Class, after.Class);
                Assert.Equal(before.Rule, after.Rule);
                Assert.Equal(before.IfAbundance, after.IfAbundance);
                Assert.Equal(before.Endow * 2.0, after.Endow, 9);   // 摂動が実際に効いた（何も読まない読み手では緑にならない）
            }
            finally { p.Productivity = p0; }
        }
    }

    /// <summary>P4：見出しの宣言（15 列＋(1124) c109t0 が末尾に足した 4 列）と年の規則。NgYear の年が無い走りでも開幕の最初の q%4==3 の年を 1 回だけ書く。</summary>
    [Fact]
    public void P4_見出しと開幕の年()
    {
        var (dir, restore) = Run(12, 1000);   // 1000 年おき＝NgYear の年は 1913 だけ＝この走りでは開幕の年しか出ない
        try
        {
            var pc = Read(dir, "prodcap");
            Assert.Equal("year\tq\tregion\townerNation\tgood\trecipe\tisRgo\tclass\tproductivity\tendowFromProductivity\tcapacity\toutput\tmarginalCost\tsiteRow\tsiteFound" + "\tlaborPopIndex\tscale\tlastInputFill\tprofitFactor\tlastMaterialFill\tlaborRationMin", string.Join('\t', pc.H));
            Assert.True(pc.R.Count >= 10000, $"行が少ない {pc.R.Count}");
            var years = pc.R.Select(r => r[pc.I("year")]).Distinct().ToList();
            Assert.Single(years);
            Assert.All(pc.R, r => Assert.Equal("3", r[pc.I("q")]));
            Assert.Contains(pc.R, r => r[pc.I("isRgo")] == "1" && r[pc.I("siteFound")] == "0");
        }
        finally { restore(); }
    }

    /// <summary>P5：(2149) c326cm 労働が足りず材料は足りる作り手の盤面を試験の中で置き、末尾 2 列を読む。</summary>
    [Fact]
    public void P5_労働が足りず材料は足りる行()
    {
        var sim = Make();
        Producer? pick = null; Region? reg = null; int cand = 0;
        // (2159) c329rs ㊴〈母集合の取り違え〉の直し：盤の前提（労働の財がちょうど 1 つ・材料が 1 つ以上）で選ぶ（:192 で 2 つ目を足す盤）。
        //   旧の選び方〈労働の財が 1 つ以上〉は、労働の財を 2 つ持つ作り手を選ぶと 2 つ目が 0.6 のまま残り最小が変わる。
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Producers)
                    if (p.Inputs.Count(i => Catalog.IsLaborGood(i.GoodId)) == 1 && p.Inputs.Any(i => !Catalog.IsLaborGood(i.GoodId))) { cand++; if (pick is null) { pick = p; reg = r; } }
        Assert.NotNull(pick); Assert.NotNull(reg);
        Assert.True(cand >= 1, $"前提に合う作り手の数 {cand}");   // 対照の件数
        Assert.Equal(1, pick!.Inputs.Count(i => Catalog.IsLaborGood(i.GoodId)));   // 盤の前提
        foreach (var inp in pick!.Inputs) reg!.Markets[inp.GoodId].LastRation = new Share(Catalog.IsLaborGood(inp.GoodId) ? 0.6 : 1.0);
        pick.LastMaterialFill = 1.0; pick.LastInputFill = 0.6;
        var cells = Instruments.ProdcapTailCells(reg!, pick).Split('\t');
        Assert.Equal(2, cells.Length);
        Assert.Equal(1.0, double.Parse(cells[0], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(0.6, double.Parse(cells[1], System.Globalization.CultureInfo.InvariantCulture), 12);
        Assert.Equal(pick.LastInputFill, double.Parse(cells[1], System.Globalization.CultureInfo.InvariantCulture), 12);
        // 労働の財が 2 つの盤面（試験の中で 2 つ目を足す）では最小を読む（最大を読む変異で赤）
        int other = new[] { Catalog.LaborId, Catalog.AdvLaborId, Catalog.FarmLaborId }.First(g => !pick.Inputs.Any(i => i.GoodId == g));
        int first = pick.Inputs.First(i => Catalog.IsLaborGood(i.GoodId)).GoodId;
        pick.Inputs.Add(new Input(other, 0.1));
        reg!.Markets[first].LastRation = new Share(0.3); reg.Markets[other].LastRation = new Share(0.8);
        Assert.Equal(0.3, double.Parse(Instruments.ProdcapTailCells(reg, pick).Split('\t')[1], System.Globalization.CultureInfo.InvariantCulture), 12);
        reg.Markets[first].LastRation = new Share(0.9);
        Assert.Equal(0.8, double.Parse(Instruments.ProdcapTailCells(reg, pick).Split('\t')[1], System.Globalization.CultureInfo.InvariantCulture), 12);
    }

    /// <summary>P6：(2149) c326cm 労働の投入が無い作り手の laborRationMin は空（0 にしない）。実走の表でも空の行と空でない行が両方ある。</summary>
    [Fact]
    public void P6_労働の投入が無い作り手は空()
    {
        var sim = Make();
        Producer? none = null; Region? reg = null;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Producers)
                    if (none is null && p.Inputs.Count > 0 && !p.Inputs.Any(i => Catalog.IsLaborGood(i.GoodId))) { none = p; reg = r; }
        Assert.NotNull(none);
        none!.LastMaterialFill = 0.25;
        var cells = Instruments.ProdcapTailCells(reg!, none).Split('\t');
        Assert.Equal(2, cells.Length);
        Assert.Equal(0.25, double.Parse(cells[0], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("", cells[1]);
        var (dir, restore) = Run(12, 1000);
        try
        {
            var pc = Read(dir, "prodcap");
            int iL = pc.I("laborRationMin"), iM = pc.I("lastMaterialFill");
            Assert.All(pc.R, r => Assert.Equal(pc.H.Length, r.Length));
            Assert.True(pc.R.Count(r => r[iL] == "") > 0, "空の行が無い");
            var nonEmpty = pc.R.Where(r => r[iL] != "").ToList();
            Assert.True(nonEmpty.Count > 0, "空でない行が無い");
            Assert.All(nonEmpty, r => { double v = pc.D(r, "laborRationMin"); Assert.InRange(v, 0.0, 1.0); });
            Assert.All(pc.R, r => Assert.InRange(pc.D(r, "lastMaterialFill"), 0.0, 1.0));
        }
        finally { restore(); }
    }
}
