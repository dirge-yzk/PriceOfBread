using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1857) 参政権の範囲の 2 法（植民地参政権・移民原住民参政権）の好み＝〈1 段で算入される人の闘争の圧〉−〈声が薄まる損〉と、AI の目標。
/// 盤面は試験の中で置く（仏を 6 か月温めた世界の州の格・中核度・闘争度を書き換える）。期待値は向きと手の算術（声は普通選挙で 1＝FranchiseVoice を呼ばない）。
/// 事前登録 measurements/m1857_20261214_prereg_su.txt・突然変異 measurements/m1857_20261214_mutations/。</summary>
public class SuffrageScopePrefTests
{
    private static World Board(Suffrage s)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        sim.Run(6);
        var w = sim.World;
        w.Suffrage = s;
        w.ColonialSuffrage = ColonialSuffrageLaw.None;
        w.MigrantNativeSuffrage = MigrantNativeSuffrageLaw.None;
        foreach (var r in w.Regions) { r.Tier = RegionTier.Core; foreach (var p in r.Pops) { p.CoreEthnicShare = new Share(1.0); p.Militancy = 0; } }
        return w;
    }

    /// <summary>首都を除き、人口の多い順の州。</summary>
    private static List<Region> Others(World w) => w.Regions.Skip(1).Where(r => r.Pops.Any(p => p.Size > 1e-9)).OrderByDescending(r => r.SumPopulation()).ToList();

    private static double PrefOf(World w, PolicyAxis a, int bloc, bool increasing = true)
    {
        var e = PolicyPreferences.Build(w);
        return PolicyPreferences.Pref(a, bloc, e, w, increasing);
    }

    /// <summary>scope の州の大衆の闘争度を x、他の州の大衆の闘争度を大衆の平均が一定（0.3）になる値に置く。</summary>
    private static void ShiftMassMilitancy(World w, HashSet<Region> scope, double x, Func<Pop, bool> inScope)
    {
        double sIn = 0, sOut = 0;
        foreach (var (r, p) in w.AllPopsWithRegion()) if (Politics.IsMassPop(p)) { if (scope.Contains(r) && inScope(p)) sIn += p.Size; else sOut += p.Size; }
        Assert.True(sIn > 0 && sOut > 0, "前提：範囲の内と外に大衆がいる");
        double outMil = (0.3 * (sIn + sOut) - sIn * x) / sOut;
        Assert.True(outMil >= 0 && outMil <= 1, $"前提：外の闘争度 {outMil} が 0〜1");
        foreach (var (r, p) in w.AllPopsWithRegion())
            p.Militancy = !Politics.IsMassPop(p) ? 0 : scope.Contains(r) && inScope(p) ? x : outMil;
    }

    private static readonly double[] Xs = [0.05, 0.15, 0.25, 0.35];

    [Fact]
    public void G1_植民地の除かれた人の闘争度を上げると植民地参政権を上げる好みが増える_大衆の平均は一定()
    {
        var w = Board(Suffrage.Universal);
        var colony = Others(w)[0]; colony.Tier = RegionTier.Colonial;
        var scope = new HashSet<Region> { colony };
        double prev = double.NegativeInfinity, mass0 = double.NaN;
        foreach (double x in Xs)
        {
            ShiftMassMilitancy(w, scope, x, _ => true);
            double mm = Politics.AvgMassMilitancy(w);
            if (double.IsNaN(mass0)) mass0 = mm; else Assert.True(Math.Abs(mm - mass0) < 1e-12, $"前提：大衆の平均の闘争度が一定（{mm} と {mass0}）");
            double pref = PrefOf(w, PolicyAxis.ColonialSuffrage, 0);
            Assert.True(double.IsFinite(pref));
            Assert.True(pref > prev + 1e-6, $"x={x}：好み {pref} が前の {prev} より増えない");
            prev = pref;
        }
    }

    [Fact]
    public void G2_除かれた人口を増やすと植民地参政権のtradの好みが下がる_手の算術()
    {
        var w = Board(Suffrage.Universal);
        var others = Others(w);
        Assert.True(others.Count >= 3, "前提：首都の外に 3 州");
        double prev = double.PositiveInfinity;
        for (int k = 1; k <= 3; k++)
        {
            others[k - 1].Tier = RegionTier.Colonial;
            double pref = PrefOf(w, PolicyAxis.ColonialSuffrage, 0);
            // 手の算術：普通選挙では声＝1。なし→自国民の 1 段で加わる＝植民地の POP×中核度（1）。今の声＝本国の全 POP（植民地はなし＝0）。闘争度 0＝脅し 0。
            double added = 0, now = 0;
            foreach (var r in w.Regions) foreach (var p in r.Pops) { if (r.Tier == RegionTier.Colonial) added += p.Size; else now += p.Size; }
            Assert.True(added > 0 && now > 0);
            Assert.True(Math.Abs(pref - (-added / now)) < 1e-9, $"k={k}：好み {pref}・手の算術 {-added / now}");
            Assert.True(pref < prev - 1e-6, $"k={k}：好み {pref} が前の {prev} より下がらない");
            prev = pref;
        }
        Assert.True(PrefOf(w, PolicyAxis.ColonialSuffrage, 2) > 0, "大衆は加わる人の割合で上げる側");
    }

    [Fact]
    public void G3_移民原住民参政権も本国格の非中核の州で同じ型()
    {
        // (a) 闘争の圧：非中核の州の大衆へ闘争度を寄せると好みが増える
        var w = Board(Suffrage.Universal);
        var region = Others(w)[0];
        foreach (var p in region.Pops) p.CoreEthnicShare = new Share(0.5);
        var scope = new HashSet<Region> { region };
        double prev = double.NegativeInfinity;
        foreach (double x in Xs)
        {
            ShiftMassMilitancy(w, scope, x, _ => true);
            double pref = PrefOf(w, PolicyAxis.MigrantNativeSuffrage, 0);
            Assert.True(pref > prev + 1e-6, $"x={x}：移民の好み {pref} が前の {prev} より増えない");
            prev = pref;
        }
        // (b) (1861) 損は 0：議席の声（SeatVoice）は本国格の州で算入を掛けない＝移民原住民参政権を上げても声は薄まらない。
        // 非中核の州を 1・2・3 州と増やしても、闘争度 0 では trad と modern の好みは 0 のまま。大衆の好みは加わる人の割合（手の算術：Σ Size×(1−中核度)÷Σ Size）。
        // （1 回目の (b)〈非中核を増やすと trad が下がる・手の算術 −加わる÷今の声〉は、エンジンに無い損を固定していた＝事前登録 m1861 で書き換えを名乗った）
        var w2 = Board(Suffrage.Universal);
        var others = Others(w2);
        for (int k = 1; k <= 3; k++)
        {
            foreach (var p in others[k - 1].Pops) p.CoreEthnicShare = new Share(0.5);
            double added = 0, all = 0;
            // (1869) 加わる人は兵でない POP（効く側の州の算入の平均が兵を除く）・分母の総人口は全ての POP のまま。
            foreach (var r in w2.Regions) foreach (var p in r.Pops) { if (!p.IsSoldier) added += p.Size * (1 - p.CoreEthnicShare.Value); all += p.Size; }
            Assert.True(added > 0, "前提：加わる人がいる");
            Assert.Equal(0.0, PrefOf(w2, PolicyAxis.MigrantNativeSuffrage, 0));
            Assert.Equal(0.0, PrefOf(w2, PolicyAxis.MigrantNativeSuffrage, 1));
            double mass = PrefOf(w2, PolicyAxis.MigrantNativeSuffrage, 2);
            Assert.True(Math.Abs(mass - added / all) < 1e-9, $"k={k}：大衆の好み {mass}・手の算術 {added / all}");
        }
    }

    /// <summary>(1861) 国の議席の声の和 Σ Size×SeatVoice を、法の段を国に置いて公開の口で数える（ScopeCell を通さない）。</summary>
    private static double Voters(World w, ColonialSuffrageLaw col, MigrantNativeSuffrageLaw mig)
    {
        var (c0, m0) = (w.ColonialSuffrage, w.MigrantNativeSuffrage);
        w.ColonialSuffrage = col; w.MigrantNativeSuffrage = mig;
        double v = 0;
        foreach (var (r, p) in w.AllPopsWithRegion()) v += p.Size * InterestGroups.SeatVoice(w, r, p, w.Suffrage);
        w.ColonialSuffrage = c0; w.MigrantNativeSuffrage = m0;
        return v;
    }

    [Fact]
    public void G5_声が薄まる損はエンジンの議席の声の差を今の声で割った値_移民は0()
    {
        // 制限選挙（声は年齢と性の重み・近代エリートの門で 1 でない）。植民地格の州 1 つと本国格の非中核の州 1 つ。
        var w = Board(Suffrage.Census);
        var others = Others(w);
        others[0].Tier = RegionTier.Colonial;
        foreach (var p in others[0].Pops) p.CoreEthnicShare = new Share(0.6);
        foreach (var p in others[1].Pops) p.CoreEthnicShare = new Share(0.4);
        var t = PolicyPreferences.ScopeCell.Compute(w);
        var mig = w.MigrantNativeSuffrage; var col = w.ColonialSuffrage;
        double n0 = Voters(w, ColonialSuffrageLaw.None, mig), n1 = Voters(w, ColonialSuffrageLaw.OwnNationals, mig), n2 = Voters(w, ColonialSuffrageLaw.Full, mig);
        double h0 = Voters(w, col, MigrantNativeSuffrageLaw.None), h1 = Voters(w, col, MigrantNativeSuffrageLaw.Granted);
        Assert.True(n0 > 0 && n1 > n0 && n2 > n1, $"前提：植民地の 2 段で声が増える（{n0}・{n1}・{n2}）");
        Assert.True(Math.Abs(t[0].Loss - (n1 - n0) / n0) < 1e-12, $"なし→自国民：{t[0].Loss}・{(n1 - n0) / n0}");
        Assert.True(Math.Abs(t[1].Loss - (n2 - n1) / n1) < 1e-12, $"自国民→全面：{t[1].Loss}・{(n2 - n1) / n1}");
        Assert.Equal(h0, h1);   // 移民原住民参政権は議席の声を動かさない
        Assert.Equal(0.0, t[2].Loss);
        Assert.True(t[2].Gain > 0, "前提：移民の 1 段で加わる人がいる（算入は動く）");
    }

    [Fact]
    public void G6_今の議席の声は段を渡す口に国の今の段を渡した値とビットで一致()
    {
        var w = Board(Suffrage.Census);
        var others = Others(w);
        others[0].Tier = RegionTier.Colonial;
        foreach (var p in others[0].Pops) p.CoreEthnicShare = new Share(0.6);
        foreach (var p in others[1].Pops) p.CoreEthnicShare = new Share(0.4);
        int seen = 0, colSeen = 0;
        foreach (var col in new[] { ColonialSuffrageLaw.None, ColonialSuffrageLaw.OwnNationals, ColonialSuffrageLaw.Full })
            foreach (var mig in new[] { MigrantNativeSuffrageLaw.None, MigrantNativeSuffrageLaw.Granted })
            {
                w.ColonialSuffrage = col; w.MigrantNativeSuffrage = mig;
                foreach (var (r, p) in w.AllPopsWithRegion())
                {
                    double a = InterestGroups.SeatVoice(w, r, p, w.Suffrage);
                    double b = InterestGroups.SeatVoice(r, p, InterestGroups.FranchiseVoice(p, w.Suffrage, w.Coef), col, mig);
                    Assert.Equal(BitConverter.DoubleToInt64Bits(a), BitConverter.DoubleToInt64Bits(b));
                    seen++; if (r.Tier == RegionTier.Colonial && a > 0) colSeen++;
                }
            }
        Assert.True(seen > 100 && colSeen > 0, $"対照：比べた POP {seen}・声のある植民地の POP {colSeen}");
    }

    /// <summary>制限選挙（大衆は声なし）。範囲の州の大衆は中核＝1 段で算入・エリートは非中核＝算入されない（加わる声 0）にして闘争度を高く＝正味が正。
    /// 逆（大衆は中核でない・エリートが中核・闘争度 0）＝声だけが加わる＝正味が負。</summary>
    private static World AiBoard(bool colonial, bool positive)
    {
        var w = Board(Suffrage.Census);
        // (1861) 移民原住民参政権の損は 0（議席の声を動かさない）で、trad と modern は脅し（≥0）・大衆は加わる人の割合（≥0）＝負の盤面は無い。
        // 負の盤面を〈1 段で加わる人がいない（全員が中核）＝正味 0〉に書き換えた（事前登録 m1861 で名乗った）。
        if (!colonial && !positive) return w;
        var region = Others(w)[0];
        if (colonial) region.Tier = RegionTier.Colonial;
        foreach (var p in region.Pops)
        {
            bool mass = Politics.IsMassPop(p);
            // 植民地：なし→自国民 の Δ算入＝中核度。移民：なし→あり の Δ算入＝1−中核度。
            bool admit = positive ? mass : !mass;
            double core = colonial ? (admit ? 1.0 : 0.0) : (admit ? 0.0 : 1.0);
            p.CoreEthnicShare = new Share(core);
            p.Militancy = positive && mass ? 1.0 : 0.0;
        }
        return w;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void G4_AIは好みの正味が正なら目標を1段上げ_負なら上げない(bool colonial)
    {
        var axis = colonial ? PolicyAxis.ColonialSuffrage : PolicyAxis.MigrantNativeSuffrage;
        foreach (bool positive in new[] { true, false })
        {
            var w = AiBoard(colonial, positive);
            Assert.True(w.PoliticalLockEnabled, "前提：政治の錠");
            double net = PolicyPreferences.NetSupport(w, axis, true, PolicyPreferences.Build(w));
            if (positive) Assert.True(net > 0, $"前提：正の盤面の正味 {net}"); else Assert.True(net <= 0, $"前提：負の盤面の正味 {net}");
            var p = w.Policy;
            p.ColonialSuffrage = w.ColonialSuffrage; p.MigrantNativeSuffrage = w.MigrantNativeSuffrage;
            UtilityAgent.GateAllLawTargets(w, p);
            int got = colonial ? (int)p.ColonialSuffrage : (int)p.MigrantNativeSuffrage;
            Assert.Equal(positive ? 1 : 0, got);
        }
    }

    /// <summary>(1869) 植民地格の州（POP ごとに中核度と闘争度を違え、兵の POP を 1 つ置く）と本国格の非中核の州（同じ）の盤面。</summary>
    private static World MixedBoard(out Region colony, out Region home)
    {
        var w = Board(Suffrage.Census);
        var others = Others(w);
        colony = others[0]; home = others[1];
        colony.Tier = RegionTier.Colonial;
        foreach (var rg in new[] { colony, home })
        {
            int i = 0;
            foreach (var p in rg.Pops)
            {
                double core = (i % 3) switch { 0 => 0.15, 1 => 0.55, _ => 0.9 };
                p.CoreEthnicShare = new Share(core);
                p.Militancy = 0.1 + 0.8 * (1 - core) * ((i % 2) + 0.5) / 1.5;   // 中核度と闘争度が POP ごとに違う（州の平均の積と POP ごとの積が違う）
                i++;
            }
            var big = rg.Pops.Where(p => p.Size > 1e-9).OrderByDescending(p => p.Size).Skip(1).First();
            big.IsSoldier = true;
        }
        return w;
    }

    /// <summary>試験の中で自分で組む州の算入の平均（兵でない POP の人口加重・人がいなければ 1）と兵でない人口。POP ごとの算入は InterestGroups.SuffrageInclusion。</summary>
    private static (double Avg, double Size) MyRegionIncl(Region r, ColonialSuffrageLaw col, MigrantNativeSuffrageLaw mig)
    {
        double inc = 0, size = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier) { inc += InterestGroups.SuffrageInclusion(r, p, col, mig) * p.Size; size += p.Size; }
        return (size > 1e-9 ? inc / size : 1.0, size);
    }

    private static double MyRegionMil(Region r)
    {
        double mil = 0, size = 0;
        foreach (var p in r.Pops) if (!p.Closed && !p.IsSoldier) { mil += p.Militancy * p.Size; size += p.Size; }
        return size > 1e-9 ? mil / size : 0;
    }

    [Fact]
    public void G7_脅しと得は州の算入の平均の段の差から試験の中で組んだ値と一致()
    {
        var w = MixedBoard(out var colony, out var home);
        var col = w.ColonialSuffrage; var mig = w.MigrantNativeSuffrage;
        double popAll = 0; foreach (var (_, p) in w.AllPopsWithRegion()) popAll += p.Size;
        double[] th = new double[3], gn = new double[3];
        int colRegions = 0, soldiers = 0;
        foreach (var r in w.Regions)
        {
            double m = MyRegionMil(r);
            soldiers += r.Pops.Count(p => p.IsSoldier && p.Size > 1e-9);
            if (r.Tier == RegionTier.Colonial)
            {
                colRegions++;
                var a0 = MyRegionIncl(r, ColonialSuffrageLaw.None, mig); var a1 = MyRegionIncl(r, ColonialSuffrageLaw.OwnNationals, mig); var a2 = MyRegionIncl(r, ColonialSuffrageLaw.Full, mig);
                gn[0] += (a1.Avg - a0.Avg) * a0.Size; th[0] += m * (a1.Avg - a0.Avg) * a0.Size;
                gn[1] += (a2.Avg - a1.Avg) * a0.Size; th[1] += m * (a2.Avg - a1.Avg) * a0.Size;
            }
            else
            {
                var b0 = MyRegionIncl(r, col, MigrantNativeSuffrageLaw.None); var b1 = MyRegionIncl(r, col, MigrantNativeSuffrageLaw.Granted);
                gn[2] += (b1.Avg - b0.Avg) * b0.Size; th[2] += m * (b1.Avg - b0.Avg) * b0.Size;
            }
        }
        Assert.True(colRegions == 1 && soldiers >= 2, $"前提：植民地格の州 {colRegions}・兵の POP {soldiers}");
        var t = PolicyPreferences.ScopeCell.Compute(w);
        double conc = w.Coef.SuffrageConcession;
        Assert.True(conc > 0, "前提：譲歩の係数＞0");
        for (int k = 0; k < 3; k++)
        {
            double eTh = conc * th[k] / popAll, eGn = gn[k] / popAll;
            Assert.True(eTh > 0 && eGn > 0, $"前提：段 {k} の脅し {eTh}・得 {eGn} が正");
            Assert.True(Math.Abs(t[k].Threat - eTh) <= 1e-12 * eTh, $"段 {k} の脅し：{t[k].Threat}・組んだ値 {eTh}");
            Assert.True(Math.Abs(t[k].Gain - eGn) <= 1e-12 * eGn, $"段 {k} の得：{t[k].Gain}・組んだ値 {eGn}");
        }
        // 対照：POP ごとの積（旧の形）とは違う盤面であること（州の平均の積と POP ごとの積の差が許容の外）
        double perPop = 0; foreach (var p in colony.Pops) perPop += p.Size * p.Militancy * p.CoreEthnicShare.Value;
        Assert.True(Math.Abs(conc * perPop / popAll - t[0].Threat) > 1e-6 * t[0].Threat, "対照：POP ごとの旧の脅しと区別できる盤面");
    }

    [Fact]
    public void G8_植民地参政権を1段上げると脅しが見込む算入の増えと分離の圧の下がりが一致()
    {
        var w = MixedBoard(out var colony, out _);
        var c = w.Coef; var cap = w.Regions[0];
        Assert.True(c.SecessionPressureScale > 0 && c.SuffrageConcession > 0, "前提：分離の圧と譲歩の係数＞0");
        Assert.Equal(ColonialSuffrageLaw.None, w.ColonialSuffrage);
        var t = PolicyPreferences.ScopeCell.Compute(w);
        double p0 = Politics.SecessionParts(w, c, colony, cap, 1.0, 0.0).Pressure;
        w.ColonialSuffrage = ColonialSuffrageLaw.OwnNationals;
        double p1 = Politics.SecessionParts(w, c, colony, cap, 1.0, 0.0).Pressure;
        w.ColonialSuffrage = ColonialSuffrageLaw.None;
        Assert.True(p0 > 0, $"前提：植民地の州の分離の圧 {p0}＞0");
        double drop = (p0 - p1) / p0;   // なし の算入は 0＝圧は (1−算入) に比例＝下がりの割合は算入の増え
        double popAll = 0; foreach (var (_, p) in w.AllPopsWithRegion()) popAll += p.Size;
        double ns = 0; foreach (var p in colony.Pops) if (!p.IsSoldier) ns += p.Size;
        double m = MyRegionMil(colony);
        Assert.True(m > 0 && ns > 0, "前提：州の闘争度と兵でない人口が正");
        double seen = t[0].Threat * popAll / (c.SuffrageConcession * m * ns);   // 脅しが見込む州の算入の増え
        Assert.True(t[0].Threat > 0 && drop > 0, $"同じ符号：脅し {t[0].Threat}・分離の圧の下がり {drop}");
        Assert.True(Math.Abs(seen - drop) < 1e-9, $"脅しの見込む算入の増え {seen}・分離の圧の下がりの割合 {drop}");
    }

    [Fact]
    public void G9_今の段の口は旧の州の算入の平均とビットで一致()
    {
        var w = MixedBoard(out _, out _);
        int seen = 0, colSeen = 0;
        foreach (var col in new[] { ColonialSuffrageLaw.None, ColonialSuffrageLaw.OwnNationals, ColonialSuffrageLaw.Full })
            foreach (var mig in new[] { MigrantNativeSuffrageLaw.None, MigrantNativeSuffrageLaw.Granted })
            {
                w.ColonialSuffrage = col; w.MigrantNativeSuffrage = mig;
                foreach (var r in w.Regions)
                {
                    // 旧の RegionAvgSuffrageInclusion(w, r) の式（(1865)）を試験に写した物
                    double inc = 0, size = 0;
                    foreach (var p in r.Pops) if (!p.IsSoldier) { inc += InterestGroups.SuffrageInclusion(w, r, p) * p.Size; size += p.Size; }
                    double old = size > 1e-9 ? inc / size : 1.0;
                    Assert.Equal(BitConverter.DoubleToInt64Bits(old), BitConverter.DoubleToInt64Bits(Politics.RegionAvgSuffrageInclusion(w, r)));
                    Assert.Equal(BitConverter.DoubleToInt64Bits(old), BitConverter.DoubleToInt64Bits(Politics.RegionAvgSuffrageInclusion(r, col, mig).Avg));
                    seen++; if (r.Tier == RegionTier.Colonial && old > 0) colSeen++;
                }
            }
        Assert.True(seen > 30 && colSeen > 0, $"対照：比べた州 {seen}・算入の正の植民地の州 {colSeen}");
    }

    [Fact]
    public void 端_範囲に人がいなければ3陣営とも0_上端の段でも0()
    {
        var w = Board(Suffrage.Universal);
        for (int b = 0; b < PolicyPreferences.BlocCount; b++)
        {
            Assert.Equal(0.0, PrefOf(w, PolicyAxis.ColonialSuffrage, b));   // 植民地格の州なし
            Assert.Equal(0.0, PrefOf(w, PolicyAxis.MigrantNativeSuffrage, b));   // 全員が中核
        }
        var colony = Others(w)[0]; colony.Tier = RegionTier.Colonial;
        foreach (var p in colony.Pops) p.CoreEthnicShare = new Share(0.5);
        w.ColonialSuffrage = ColonialSuffrageLaw.Full;
        for (int b = 0; b < PolicyPreferences.BlocCount; b++) Assert.Equal(0.0, PrefOf(w, PolicyAxis.ColonialSuffrage, b));
        Assert.True(PrefOf(w, PolicyAxis.ColonialSuffrage, 0, increasing: false) < 0, "後退（全面→自国民）は 1 段下から読む＝自国民→全面の損で trad は負");
    }
}
