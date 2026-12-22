using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1740) 線 c220tp：条約港と不平等条約を州の外国の持分へ寄せた機構の番人（事前登録 measurements/m1740_20261209_prereg_tp.txt §4）。
/// T1 講和で港に立つ持分は距離で連続（6000 km の門が無い）・T2 賠償は距離で倍にならない・T3 風化は持ち主ごとの国力の比×RuleRelaxSpeed・
/// T4 AI の移民の法は持分で開かない・T5 屈辱の項は港の外国の持分に比例・T6 講和と風化でお金と人口が保存され持分は有限。
/// 期待値は手書きの式とリテラル（届き＝1÷(1＋km÷10000)・賠償＝0.2×GDP×戦勝点 1×支払い率・風化＝1−速さ×比）。盤面は試験の中で置く。</summary>
[Collection("Instruments")]
public class ForeignShareTreatyTests
{
    private const double KmPerDegree = 6371.0 * System.Math.PI / 180.0;   // 経線に沿った 1 度の km（Geo の半径 6371 km）

    /// <summary>フランスがイギリスに崩壊の講和で圧勝する盤面（戦争 1 本・イギリスの厭戦 1.0・議会の批准の拒否なし）。
    /// フランスの首都の座標はロンドンから経線に沿って南へ dKm の点に置く。</summary>
    private static (MultiNationSim sim, Power fr, Power uk) Board(double dKm)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var c = sim.Coef;
        c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0;
        c.TreatyRatificationControlThreshold = 0;   // 議会の批准の拒否を外す（圧勝の講和の入口に入る）
        c.ConcertReparationRestraint = 0;          // 会議の削りを外す
        c.ColonyCaptureBudget = 0;                 // 植民地の奪取を外す
        var fr = sim.Nations[0].World.SelfPower!; var uk = sim.Nations[1].World.SelfPower!;
        fr.WarExhaustion = 0; uk.WarExhaustion = 1.0;
        uk.Nation!.FiscalFundingRatio = new Share(0.8);
        var cap = Places.Coord(uk.Nation.Region.Name);
        fr.Nation!.Latitude = cap.Lat - dKm / KmPerDegree; fr.Nation.Longitude = cap.Lon;
        sim.Diplomacy.Wars.Add(new War { A = fr, B = uk, PushA = 3e12, PushB = 1 });
        return (sim, fr, uk);
    }

    private static string Key(Power p) => p.BaseName.Length > 0 ? p.BaseName : p.Name;

    /// <summary>講和の後、イギリスに残る州で立ったフランスの持分（州・持分・フランスの首都からその州への km）。</summary>
    private static (Region port, double share, double km) Granted(Power fr, Power uk)
    {
        string key = Key(fr);
        var hits = uk.Nation!.Regions.Select(r => (r, s: Enumerable.Range(0, System.Math.Min(r.ForeignShares.Length, r.ForeignRulers.Length))
            .Where(k => r.ForeignRulers[k] == key).Sum(k => r.ForeignShares[k]))).Where(x => x.s > 0).ToList();
        Assert.Single(hits);   // 港 1 つに 1 回
        var pc = Places.Coord(hits[0].r.Name);
        Assert.False(pc.Lat == 0 && pc.Lon == 0, "前提が崩れた：港の座標が無い");
        return (hits[0].r, hits[0].s, Geo.DistanceKm(fr.Nation!.Latitude, fr.Nation.Longitude, pc.Lat, pc.Lon));
    }

    private static double PeaceShare(double dKm)
    {
        var (sim, fr, uk) = Board(dKm);
        sim.Diplomacy.Step(sim.Coef, month: 61);   // 四半期の AI・調停・風化が走らない月
        Assert.Empty(sim.Diplomacy.Wars);          // 前提：崩壊の講和で終わった
        var (_, share, km) = Granted(fr, uk);
        double want = 0.5 * 1.0 / (1.0 + km / 10000.0);   // 付与の大きさ 0.5×戦勝点の取り分 1×届き
        Assert.True(System.Math.Abs(share - want) <= 1e-9 * want, $"d={dKm} km：持分 {share:G17}・期待 {want:G17}（港まで {km:F0} km）");
        return share;
    }

    [Fact]
    public void T1_講和で港に立つ外国の持分は距離で連続に薄まり6000kmで跳ばない()
    {
        double s5000 = PeaceShare(5000), s5900 = PeaceShare(5900), s6100 = PeaceShare(6100), s7000 = PeaceShare(7000);
        Assert.True(s5000 > 0 && s5900 > 0, "近い勝者にも持分が立つ（距離の門が無い）");
        Assert.True(System.Math.Abs(s5900 - s6100) < 0.01, $"6000 km を挟んで跳ぶ（{s5900:G6}→{s6100:G6}）");
        Assert.True(s5000 > s5900 && s5900 > s6100 && s6100 > s7000, "遠いほど薄い（届き）");
    }

    private static double Reparation(double dKm, out double gdp, out double r)
    {
        var (sim, _, uk) = Board(dKm);
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fstreaty_" + System.Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            sim.Diplomacy.Step(sim.Coef, month: 61);
            gdp = uk.GdpPerMonth.Value; r = uk.Nation!.FiscalFundingRatio.Value;
            Assert.Empty(sim.Diplomacy.Wars);
            var rows = Instruments.CpRowsPending(sim.Diplomacy);
            Assert.Single(rows);
            var hdr = Instruments.CpeaceHeaderText.Split('\t');
            var row = rows[0].Split('\t');
            Assert.True(gdp > 0, "前提が崩れた：敗者の GdpPerMonth が 0");
            return double.Parse(row[System.Array.IndexOf(hdr, "repMovedIndex")], System.Globalization.CultureInfo.InvariantCulture);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T2_賠償は距離で倍にならない()
    {
        foreach (double d in new[] { 3000.0, 9000.0 })
        {
            double moved = Reparation(d, out double gdp, out double r);
            double want = 0.2 * gdp * 1.0 * r;   // ReparationGdpFraction 0.2×敗者の GDP×戦勝点 1×支払い率
            Assert.True(System.Math.Abs(moved - want) <= 1e-9 * want, $"d={d} km：実際に移った賠償 {moved:G17}・期待 {want:G17}（倍 {moved / want:G6}）");
        }
    }

    [Fact]
    public void T3_外国の持分の風化は持ち主ごとの国力の比に連続に比例し速さはRuleRelaxSpeed()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        var d = sim.Diplomacy;
        var c = new Coefficients { RuleRelaxSpeed = FractionPerQuarter.FromQuarter(0.04), DominanceIntegralSpeed = FractionPerQuarter.FromQuarter(0.4) };
        var sc = NationalScore.ScoresByPower(d);
        var nations = d.Powers.Where(p => p.Nation is { } && sc[p.Id] > 0).OrderBy(p => sc[p.Id]).ToList();
        var host = nations.Where(p => p.Nation!.Regions.Any(r => r.IsPort)).ElementAt(nations.Count / 2);
        double Ratio(Power o) => sc[host.Id] / (sc[host.Id] + sc[o.Id]);
        var others = nations.Where(p => p != host).ToList();
        var o04 = others.OrderBy(o => System.Math.Abs(Ratio(o) - 0.4)).First();
        var o06 = others.OrderBy(o => System.Math.Abs(Ratio(o) - 0.6)).First();
        var oTop = others[^1]; var oLow = others[0];
        Assert.InRange(Ratio(o04), 0.3, 0.5);   // 前提：比 0.5 を挟む持ち主が居る
        Assert.InRange(Ratio(o06), 0.5, 0.7);
        var owners = new[] { o04, o06, oTop, oLow };
        Assert.Equal(4, owners.Select(Key).Distinct().Count());
        var port = host.Nation!.Regions.First(r => r.IsPort);
        port.ForeignRulers = [.. owners.Select(Key), "居ない国"];
        port.ForeignShares = [0.4, 0.4, 0.4, 0.4, 0.4];
        d.ForeignShareFade(c, 4);   // 四半期でない月＝不変
        Assert.All(port.ForeignShares, v => Assert.Equal(0.4, v));
        d.ForeignShareFade(c, 3);
        for (int k = 0; k < owners.Length; k++)
            Assert.Equal(0.4 * (1.0 - 0.04 * Ratio(owners[k])), port.ForeignShares[k], 12);
        Assert.Equal(0.4 * (1.0 - 0.04), port.ForeignShares[4], 12);   // 持ち主が居ない＝比 1
    }

    private static ImmigrationLaw AiImmigration(bool foreignShare)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(7), new NullAgent());
        var w = sim.World;
        w.PoliticsEnabled = true;
        w.Legitimacy = 1.0;
        w.Coef.MandateWeight = 50.0;        // 在庫ハンマー（AiFirstWaveTests と同じ）
        w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w); w.MandateSpent = 0;
        w.ImmigrationRestriction = ImmigrationLaw.Closed; w.Policy.ImmigrationRestriction = ImmigrationLaw.Closed;
        w.LastImmigration = w.LastImmigrationDemand = 0;
        if (foreignShare)
        {
            foreach (var r in w.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial)) Politics.AddForeignShare(r, "テスト国", 0.5);
            Assert.True(Politics.ForeignPortShare(w) > 0.4, "前提が崩れた：港の外国の持分");
        }
        Assert.True(Government.GateInfo(w, PolicyAxis.ImmigrationRestriction, false, (int)ImmigrationLaw.Closed - 1).Ok, "前提が崩れた：開く1段が門で止まる");
        new UtilityAgent().DecideQuarter(w);
        return w.Policy.ImmigrationRestriction;
    }

    [Fact]
    public void T4_AIの移民の法は港の外国の持分で開かない()
    {
        var without = AiImmigration(false);
        var with = AiImmigration(true);
        Assert.Equal(ImmigrationLaw.Closed, without);   // 陽性の対照：圧力も資本の要求も無い＝現状維持
        Assert.Equal(without, with);                    // 持分があっても同じ決め方
    }

    [Fact]
    public void T5_港の外国の持分は持分に比例する()   // (2193) 戦争熱（公共圏の屈辱の項）は消した＝持分の読み口そのものを確かめる
    {
        var sim = new Simulation(NationConfig.France().ToScenario(7), new NullAgent());
        var w = sim.World;
        w.Censorship = CensorshipLaw.FreePress;
        w.DefeatShock = 0; w.LostRegionsCumulative = 0;
        var ports = w.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.SumPopulation() > 0).ToList();
        Assert.NotEmpty(ports);
        double Fever(double s)
        {
            foreach (var r in ports) { r.ForeignRulers = ["テスト国"]; r.ForeignShares = [s]; }
            return Politics.ForeignPortShare(w);
        }
        double f0 = Fever(0.0), f1 = Fever(0.1), f2 = Fever(0.2);
        Assert.Equal(0.0, f0);                        // 陽性の対照：持分 0 なら 0
        Assert.True(f1 > 0, "持分 0.1 で屈辱の項が立たない（真偽の閾値が残っている）");
        Assert.True(System.Math.Abs(f2 - 2 * f1) <= 1e-9 * f2, $"比例しない：0.1→{f1:G17}・0.2→{f2:G17}");
    }

    [Fact]
    public void T6_講和と風化でお金と人口は保存され持分は有限()
    {
        var (sim, fr, uk) = Board(7000);
        sim.Diplomacy.Wars.Clear();   // 戦の歩（損耗）を通さず講和だけを踏む
        var ws = new[] { fr.Nation!, uk.Nation! };
        double Money() => ws.Sum(w => w.Treasury.Value + w.AllPops().Sum(p => p.Savings.Value));
        double Pop() => ws.Sum(w => w.TotalPopulation);
        double m0 = Money(), p0 = Pop();
        sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = fr, B = uk, Score = 1.5 });   // 圧勝（属国化の線 1.4 以上）
        Assert.True(System.Math.Abs(Money() - m0) <= 1e-9 * System.Math.Abs(m0), $"お金 {m0:G17}→{Money():G17}");
        Assert.True(System.Math.Abs(Pop() - p0) <= 1e-9 * p0, $"人口 {p0:G17}→{Pop():G17}");
        Assert.True(Granted(fr, uk).share > 0, "前提：持分が立った");
        for (int m = 63; m <= 72; m += 3) sim.Diplomacy.ForeignShareFade(sim.Coef, m);   // 四半期の頭の月 4 回（数の配列で書かない＝GoodIdGuardTests）
        foreach (var w in ws)
        {
            foreach (var r in w.Regions)
                foreach (var v in r.ForeignShares) Assert.True(double.IsFinite(v) && v >= 0 && v <= 1, $"{r.Name} の持分 {v}");
            Assert.True(double.IsFinite(Politics.ForeignPortShare(w)));
        }
        Assert.True(System.Math.Abs(Money() - m0) <= 1e-9 * System.Math.Abs(m0), "風化でお金が動いた");
    }
}
