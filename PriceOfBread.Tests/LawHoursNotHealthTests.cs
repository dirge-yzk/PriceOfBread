using System;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>労働時間の法は、国の全員の扶養力を動かさない（台帳 A184・A145）の番人。事前登録 measurements/m2417_20261230_prereg_pdh.txt [3] の ②③。期待は手の数。
/// 法が工場の働き手の能力を減らす側は <see cref="LawHoursFactoryOnlyTests"/>。
/// 突然変異（scripts/instruments/c385pdh/mut_pdh.py）で赤：法を読む倍を人口の段だけへ戻す（②）・開幕の割り戻しだけへ戻す（③）・工場労働者の割合に付け替えて残す（② の 9 割の国）・計器の列へ時間を書く（列）。</summary>
[Collection("Instruments")]
public class LawHoursNotHealthTests
{
    private static readonly WorkHours[] Laws = [WorkHours.Unlimited, WorkHours.Twelve, WorkHours.Ten, WorkHours.Eight];

    /// <summary>1 つの州に農民と町の人（千人・和は 1000）だけが居る国。水道も石鹸も医者も無く、食は足り、耕地は無い。町の人＝工場労働者か、工場労働者の居ない国では職人。</summary>
    private static Simulation Board(WorkHours law, double workers)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()); var w = sim.World;
        foreach (var r in w.Regions)
        {
            r.InfraFill = 0; r.SoapFill = 0; r.ArableLand = 0; r.AnchorPopulation = 0; r.LastSubsistenceOutput = 0;
            foreach (var p in r.Pops) { p.Size = 0; p.HealthFill = 0; p.FoodMet = 0; p.FoodNeed = 0; }
            foreach (var g in r.Goods.Where(g => g.Tier == GoodTier.Staple)) { var m = r.Markets[g.Id]; m.LastProduced = 0; m.PrevImport = 0; m.PrevExport = 0; }
        }
        var a = w.Regions[0]; double town = workers > 0 ? workers : 500;
        Pop Of(int cls) => a.Pops.Single(p => p.ClassId == cls);
        foreach (var (p, size) in new[] { (Of(PopClass.Peasant), 1000 - town), (Of(workers > 0 ? PopClass.Worker : PopClass.Artisan), town) }) { p.Size = size; p.FoodNeed = p.FoodMet = size / 5; }
        a.AnchorPopulation = 1000; a.Markets[a.Goods.First(g => g.Tier == GoodTier.Staple).Id].LastProduced = 200;
        w.FoodFill = 1; w.FoodRatioProductionSmoothed = -1; w.WorkHours = w.Policy.WorkHours = law;
        typeof(World).GetProperty("WorkHoursValue")?.SetValue(w, law.Hours());   // 着手前の木（実の時間の欄が在る木）に置いた時も、法が人口の段へ届いた盤にする
        Assert.Equal(1000.0, w.TotalPopulation); Assert.Equal(town / 1000, w.UrbanShare, 12);
        return sim;
    }

    /// <summary>② 法だけが違う 4 つの写しで人口の段を 1 回。扶養力＝1000×(1−.52×町の割合)＝740（町 5 割・工場労働者 0）と 532（工場労働者 9 割）。</summary>
    [Theory]
    [InlineData(0.0, 740.0)]
    [InlineData(900.0, 532.0)]
    public void 労働時間の法が違っても扶養力と人口は同じ(double workers, double want)
    {
        long[] Bits(WorkHours law)
        {
            var sim = Board(law, workers); sim.DemographicStep(); var w = sim.World;
            Assert.Equal(want, w.DiagCapacity, 1e-9); Assert.True(w.TotalPopulation < 999, "前提：人口の段が動いた");
            return [BitConverter.DoubleToInt64Bits(w.DiagCapacity), .. w.AllPops().Select(p => BitConverter.DoubleToInt64Bits(p.Size))];
        }
        long[] none = Bits(Laws[0]);
        foreach (var law in Laws.Skip(1)) Assert.Equal(none, Bits(law));
    }

    /// <summary>③ 開幕の元の人口＝1000÷(1−.52×町の割合)＝1351.35（町 5 割）と 1879.70（工場労働者 9 割）。法の段で 1 ビットも違わない。</summary>
    [Theory]
    [InlineData(0.0, 0.74)]
    [InlineData(900.0, 0.532)]
    public void 労働時間の法が違っても開幕に置く元の人口は同じ(double workers, double living)
    {
        double Placed(WorkHours law) { var sim = Board(law, workers); sim.PlaceOpeningAnchor(); return sim.World.Regions[0].AnchorPopulation; }
        double none = Placed(Laws[0]); Assert.Equal(1000 / living, none, 1e-6);
        foreach (var law in Laws.Skip(1)) Assert.Equal(none, Placed(law));
    }

    /// <summary>計器 scalars_s の法の列は、法の段の番号（8 時間 0・10 時間 1・12 時間 2・無制限 3）。監視の読み手 mon/an_mon.py が 3−番号 を段として読む。</summary>
    [Theory]
    [InlineData(WorkHours.Eight, "0")]
    [InlineData(WorkHours.Ten, "1")]
    [InlineData(WorkHours.Twelve, "2")]
    [InlineData(WorkHours.Unlimited, "3")]
    public void 計器の列は法の段の番号を書く(WorkHours law, string want)
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_lawhours_" + Guid.NewGuid().ToString("N")); const ulong Seed = 1789UL;
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("scalars_s");
            var sim = new MultiNationSim([NationConfig.France()], Seed, _ => new NullAgent()) { DiplomacyFrozen = true };
            sim.Nations[0].World.WorkHours = law;
            Instruments.Quarter(sim, Seed, 3); Instruments.Close(sim);
            var ls = File.ReadAllLines(Path.Combine(dir, $"scalars_s{Seed}.tsv")).Select(l => l.Split('\t')).ToArray();
            Assert.Equal(want, ls[1][Array.IndexOf(ls[0], "workHoursLawCode")]);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch (IOException) { } }
    }
}
