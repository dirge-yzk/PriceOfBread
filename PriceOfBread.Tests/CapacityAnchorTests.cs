using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(369) 扶養力の錨を州と一緒に動かす番人。事前登録 measurements/an_20261016_prereg.txt・measurements/ae_20261017_prereg.txt。
/// 形＝州の定数 <see cref="Region.AnchorPopulation"/>（構築の 1 回だけ写す）。人口の段の錨は今持つ州のその和（(383) で旗 CapacityAnchorFromRegions を既定 1 にして旧の錨 pop − PopulationDelta ごと物理削除した）。
/// 期待値は本体の式から作らず、探りの数（measurements/an_20261016/probe0_open.txt）をリテラルで書く。旧の錨との比べ（開幕の一致）は相対 1e-9 の許容差
/// （州の和は pop − PopulationDelta とビット一致しえない＝pop は毎月州の和を取り直し・台帳は累積の演算）。
/// 突然変異で赤になる箇所：人口の段の `baseline += ar.AnchorPopulation`（錨が 0＝anchorUsed が 0）・capacity の門（耕地の無い世界が NaN になる）。</summary>
[Collection("Instruments")]
public class CapacityAnchorTests
{
    private static string Name(MultiNationSim sim, int i) => sim.Nations[i].World.SelfPower!.Name;
    private static World Of(MultiNationSim sim, string name) => sim.Nations.First(n => n.World.SelfPower!.Name == name).World;
    private static double AnchorSum(World w) { double s = 0; foreach (var r in w.Regions) s += r.AnchorPopulation; return s; }
    private static double OldAnchor(World w) => w.TotalPopulation - w.PopulationDelta;

    private static MultiNationSim Two(string a, string b, ulong seed = 83)
        => new MultiNationSim([WorldData.ByName(a), WorldData.ByName(b)], seed: seed) { DiplomacyFrozen = true };

    [Fact]
    public void 錨の欄の既定は0()
    {
        Assert.Equal(0.0, new Region().AnchorPopulation);
    }

    [Fact]
    public void 開幕の61国_州の和が旧の錨に合い_植民地格の州は0()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1UL, _ => new UtilityAgent());
        Assert.Equal(61, sim.Nations.Count);
        int withColonies = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; double old = OldAnchor(w), sum = AnchorSum(w);
            Assert.True(Math.Abs(sum - old) <= 1e-9 * Math.Max(1.0, old), $"{w.SelfPower!.Name}：州の和 {sum} が旧の錨 {old} に合わない");
            bool colony = false;
            foreach (var r in w.Regions)
            {
                if (r.Tier == RegionTier.Colonial) { Assert.Equal(0.0, r.AnchorPopulation); colony = true; }
                else Assert.True(r.AnchorPopulation > 0, $"{w.SelfPower!.Name}・{r.Name}：本国の州の錨が 0");
            }
            if (colony) withColonies++;
        }
        Assert.Equal(8, withColonies);   // 探りの数（仏・英・露・蘭・西・オマーン・デンマーク・葡）
        var pt = Of(sim, "ポルトガル");
        Assert.Equal(3218.4, AnchorSum(pt), 6);                                  // 探りの数（本国の 2 州）
        Assert.Equal(5668.4, pt.TotalPopulation, 6);                              // 植民地格の 9 州 2450 が台帳に入った総人口
        Assert.Equal(2450.0, pt.PopulationDelta, 6);
        Assert.Equal(2, pt.Regions.Count(r => r.AnchorPopulation > 0)); Assert.Equal(9, pt.Regions.Count(r => r.Tier == RegionTier.Colonial));
        var uk = Of(sim, "イギリス");
        Assert.Equal(16363.8, AnchorSum(uk), 6); Assert.Equal(31454.5, uk.PopulationDelta, 6);   // ★(512) 31450.5→31454.5＝バハマ諸島 4 千の植民地格の州が台帳に入った
    }

    [Fact]
    public void 割譲で錨は州と一緒に移り_旧の錨は動かない()
    {
        var sim = Two("イギリス", "フランス");
        var uk = Of(sim, "イギリス"); var fr = Of(sim, "フランス");
        double ukSum = AnchorSum(uk), frSum = AnchorSum(fr), ukOld = OldAnchor(uk), frOld = OldAnchor(fr);
        var core = uk.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core);
        double a = core.SumPopulation();                    // 構築直後＝州の開幕の人口（別の出所）
        Assert.Equal(a, core.AnchorPopulation, 9);
        Territory.TransferRegion(uk, fr, core, Territory.Rehoming.Ceded);
        Assert.Equal(ukSum - a, AnchorSum(uk), 6); Assert.Equal(frSum + a, AnchorSum(fr), 6);   // 州と一緒に移る
        Assert.Equal(ukOld, OldAnchor(uk), 6); Assert.Equal(frOld, OldAnchor(fr), 6);           // 旧の錨は不変（pop も台帳も同じ量だけ動く）
        // 植民地格の州は錨 0＝移しても和は動かない
        var col = uk.Regions.First(r => r.Tier == RegionTier.Colonial);
        double ukSum1 = AnchorSum(uk), frSum1 = AnchorSum(fr);
        Territory.TransferRegion(uk, fr, col, Territory.Rehoming.Ceded);
        Assert.Equal(ukSum1, AnchorSum(uk), 9); Assert.Equal(frSum1, AnchorSum(fr), 9);
    }

    [Fact]
    public void 建国の子の州は親の定数を持ち越し_構築で上書きしない()
    {
        var cfg = WorldData.ByName("フランス");
        var regions = (System.Collections.Generic.List<Region>)typeof(Simulation).GetMethod("BuildNation", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [cfg, new Coefficients(), true])!;
        Assert.All(regions, r => Assert.True(r.AnchorPopulation == 0.0));   // 組んだだけでは書かない（Simulation の構築が写す）
        foreach (var r in regions) r.AnchorPopulation = 123.0;
        var sc = new Scenario { Seed = 1, Kind = ScenarioKind.Nation, NationConfig = cfg, PrebuiltRegions = regions, Coef = new Coefficients(), SharedWorld = true };
        var child = new Simulation(sc, new UtilityAgent());
        Assert.All(child.World.Regions, r => Assert.Equal(123.0, r.AnchorPopulation));
        // 対照：PrebuiltRegions でない構築は人口を写す
        var sc2 = new Scenario { Seed = 1, Kind = ScenarioKind.Nation, NationConfig = cfg, Coef = new Coefficients(), SharedWorld = true };
        var own = new Simulation(sc2, new UtilityAgent());
        Assert.All(own.World.Regions, r => Assert.Equal(r.SumPopulation(), r.AnchorPopulation, 9));
        Assert.True(own.World.Regions.All(r => r.AnchorPopulation > 0));
    }

    private static MultiNationSim PortugalRemainder()
    {
        var sim = Two("ポルトガル", "スペイン");
        var pt = Of(sim, "ポルトガル"); var es = Of(sim, "スペイン");
        // 本国の 2 州と、植民地格の 9 州のうち最小の 1 州以外を譲る＝残りの国は小さい植民地の州 1 つ（(367) のクイアバ型）
        var keep = pt.Regions.Where(x => x.AnchorPopulation <= 0).OrderBy(x => x.SumPopulation()).First();
        foreach (var r in pt.Regions.Where(x => x != keep).ToList()) Territory.TransferRegion(pt, es, r, Territory.Rehoming.Ceded);
        Assert.Single(pt.Regions);
        return sim;
    }

    [Fact]
    public void 本国を失った残りの国は人口の段が土地の扶養力で回る()
    {
        // 旧（錨 pop − PopulationDelta）は本国を失っても 1783 年の錨 3218.4 のまま＝下限 0.3×錨 の 965.52 以上の扶養力が残った。今は錨 0・扶養力は Σ耕地で決まる。
        // 新：錨 0・扶養力は Σ耕地で決まる（耕地の錨は常に効く＝(2190) で係数を焼き込んだ）。人口の段は飛ばない
        var on = PortugalRemainder(); var wn = Of(on, "ポルトガル");
        double arable = wn.Regions.Sum(r => r.ArableLand);
        Assert.True(arable > 1 && arable < 1e8, "前提：植民地の州の耕地は有限");
        double p0 = wn.TotalPopulation;
        on.Nations.First(n => n.World == wn).DemographicStep();
        Assert.Equal(arable, wn.DiagLandAnchor, 9);                                  // 耕地の和（別の出所）
        Assert.Equal(arable, wn.DiagCapacityBaseline, 9);                            // 錨 0 ＋ 1.0×(Σ耕地 − 0)
        Assert.True(wn.DiagCapacity > 0 && wn.DiagCapacity < 0.3 * 3218.4, $"扶養力 {wn.DiagCapacity} が土地で決まらない");
        Assert.NotEqual(p0, wn.TotalPopulation);                                    // 凍っていない（出生と死が動いた）
        Assert.True(double.IsFinite(wn.TotalPopulation));
    }

    /// <summary>(2190) c336pg：耕地の錨 capacityBaseline += max(0, Σ耕地 − capacityBaseline)（係数 LandAnchorCapacityWeight 1.0 の焼き込み）を、耕地の和が基準の上・下の盤で手の式とビットで比べる。
    /// 手の式の cb0 は Diag の値（錨の和・食料の比）と係数から組む＝cb0 ＋ max(0, 耕地の和 − cb0)。上の盤は州の耕地 ×100・下の盤は ×0.01。耕地の錨の行を消すと上の盤が赤。</summary>
    [Theory]
    [InlineData(100.0)]
    [InlineData(0.01)]
    public void 耕地の錨は基準の上では押し上げ下では動かさない_手の式とビットで同じ(double arableScale)
    {
        var sim = Two("イギリス", "フランス"); var w = Of(sim, "フランス");
        foreach (var r in w.Regions) if (r.ArableLand < 1e8) r.ArableLand *= arableScale;
        sim.Nations.First(n => n.World == w).DemographicStep();
        double baseline = w.DiagAnchorBaseline, arable = w.DiagLandAnchor;
        double foodAnchor = baseline * Math.Max(0.3, w.DiagFoodRatio);
        double cb0 = baseline + sim.Coef.CapacityFromFoodOutput * (foodAnchor - baseline);
        double want = cb0 + Math.Max(0, arable - cb0);
        Assert.True(baseline > 0 && arable > 0, "前提：錨と耕地が有る国");
        if (arableScale > 1) Assert.True(arable > cb0, $"前提：上の盤は耕地 {arable} が基準 {cb0} を上回る");
        else Assert.True(arable < cb0, $"前提：下の盤は耕地 {arable} が基準 {cb0} を下回る");
        Assert.Equal(BitConverter.DoubleToInt64Bits(want), BitConverter.DoubleToInt64Bits(w.DiagCapacityBaseline));
        if (arableScale > 1) Assert.NotEqual(BitConverter.DoubleToInt64Bits(cb0), BitConverter.DoubleToInt64Bits(w.DiagCapacityBaseline));   // 押し上げが働いた
    }

    /// <summary>(1192) c119kf：扶養力の床（0.3×錨）を消した番人。扶養力は UrbanCapacityPenalty の一次式（扶養力＝基準×(…−penalty×都市の割合)×労働時間）なので、
    /// 同じ種の仏を penalty 0 と 0.1 で 1 回ずつ測って傾きを出し、扶養力が 0.1×錨 になる penalty を逆算して 3 本目に置く。
    /// 期待値は州の錨の和×0.1（本体の式から作らない）。床が戻ると 0.3×錨 に持ち上がって赤になる。</summary>
    [Fact]
    public void 扶養力が錨の床を割る盤面では床で持ち上げず生の値に従う()
    {
        static (double Cap, double Anchor) Probe(double penalty)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
            sim.World.Coef.UrbanCapacityPenalty = penalty;
            sim.DemographicStep();
            return (sim.World.DiagCapacity, AnchorSum(sim.World));   // (1198) 錨はエンジンの Diag でなく州の錨の和から（反証役 v の低）
        }
        var a = Probe(0.0); var b = Probe(0.1);
        Assert.True(a.Anchor > 1e3, "前提：仏は錨を持つ");
        Assert.True(b.Cap > 0.3 * a.Anchor && a.Cap > b.Cap, $"前提：2 点とも床より上で penalty に単調（{a.Cap} {b.Cap} 床 {0.3 * a.Anchor}）");
        double slope = (b.Cap - a.Cap) / 0.1;
        double target = 0.1 * a.Anchor;
        double pen = (target - a.Cap) / slope;
        Assert.True(pen > 0.1 && pen < 100, $"前提：逆算した penalty {pen}");
        var c = Probe(pen);
        Assert.True(c.Cap < 0.3 * a.Anchor, $"床の検出：3 本目は 0.3×錨 の下のはず（{c.Cap}）＝床が戻るとここで赤");
        Assert.Equal(target, c.Cap, target * 1e-6);   // 生の値（床の 0.3×錨 ではない）
    }

    [Fact]
    public void 錨も耕地も無い世界は人口の段を飛ばし_NaNにならない()
    {
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine, Coef = new Coefficients() }, new NullAgent());
        foreach (var r in sim.World.Regions) { r.AnchorPopulation = 0.0; r.ArableLand = 1e9; }   // 較正の小世界と同じ（耕地の集計から外れる）
        double p0 = sim.World.TotalPopulation, d0 = sim.World.PopulationDelta;
        sim.DemographicStep();
        Assert.Equal(p0, sim.World.TotalPopulation); Assert.Equal(d0, sim.World.PopulationDelta);
        Assert.True(double.IsFinite(sim.World.TotalPopulation));
    }

    private static (long Pop, long Money)[] Digest(MultiNationSim sim)
        => [.. sim.Nations.Select(n => (BitConverter.DoubleToInt64Bits(n.World.TotalPopulation), BitConverter.DoubleToInt64Bits(n.World.TotalMoney.Value)))];

    [Fact]
    public void 錨の欄を2倍にすると軌道が動く()
    {
        const int quarters = 4;
        (long, long)[] Run(double scale)
        {
            var sim = Two("イギリス", "フランス");
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) r.AnchorPopulation *= scale;
            for (int q = 0; q < quarters; q++) sim.StepQuarter();
            return Digest(sim);
        }
        Assert.Equal(Run(1.0), Run(1.0));                 // 決定論の対照
        Assert.NotEqual(Run(1.0), Run(2.0));              // 錨が倍＝扶養力が動く（何もしない機構が緑にならない）
    }

    [Fact]
    public void 計器anchor_sの列が定義どおりに出る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_anchor_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two("イギリス", "フランス", 1789UL);
        try
        {
            for (int q = 0; q < 3; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "anchor_s1789.tsv"));
            Assert.Equal(Instruments.AnchorHeader, lines[0]);
            Assert.Equal(1 + 2 * 3, lines.Length);   // 挙げた国（*）は毎四半期・2 国×3 四半期
            var h = lines[0].Split('\t');
            int Ix(string n) => Array.IndexOf(h, n);
            foreach (var row in lines.Skip(1).Select(l => l.Split('\t')))
            {
                Assert.Equal(h.Length, row.Length);
                double D(string n) => double.Parse(row[Ix(n)], System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(Math.Abs(D("anchorUsed") - D("anchorOld")) <= 1e-9 * D("anchorOld"));   // 領土が動かない 3 四半期は州の和 ＝ 旧の錨（人口の段が使った実値・月初と四半期末で丸めが別＝相対 1e-9）
                Assert.True(Math.Abs(D("anchorRegions") - D("anchorOld")) <= 1e-9 * D("anchorOld"));
                Assert.True(D("capacity") > 0);
                if (row[Ix("nation")] == "イギリス") { Assert.Equal(32.0, D("regionsN")); Assert.Equal(5.0, D("anchorRegionsN")); Assert.Equal(16363.8, D("anchorRegions"), 4); }
                if (row[Ix("nation")] == "フランス") { Assert.Equal(14.0, D("regionsN")); Assert.Equal(8.0, D("anchorRegionsN")); }   // ★(512) 13→14・7→8＝コルシカの州アジャクシオ
            }
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 計器anchor_sのanchorUsedは人口の段が実際に使った値を読む()
    {
        // 州の欄を 2 倍にすると、人口の段の錨は anchorOld（旧の式）の約 2 倍になる。anchorUsed が欄から再計算した値なら、人口の段の足し算を消しても緑になる（何もしない機構）
        // ＝人口の段が書く純記帳 World.DiagAnchorBaseline を読む。突然変異：DemographicStep の `baseline += ar.AnchorPopulation` を外すと anchorUsed が 0 になり赤。
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_anchor_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two("イギリス", "フランス", 1790UL);
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) r.AnchorPopulation *= 2.0;
        try
        {
            for (int q = 0; q < 3; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1790UL, q); }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "anchor_s1790.tsv"));
            var h = lines[0].Split('	');
            int Ix(string n) => Array.IndexOf(h, n);
            foreach (var row in lines.Skip(1).Select(l => l.Split('	')))
            {
                double D(string n) => double.Parse(row[Ix(n)], System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(Math.Abs(D("anchorUsed") - D("anchorRegions")) <= 1e-9 * D("anchorRegions"));   // 人口の段が使った錨＝州の欄の和
                Assert.True(D("anchorUsed") > 1.9 * D("anchorOld"));                                          // 旧の錨の約 2 倍（欄を 2 倍にした）
            }
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
