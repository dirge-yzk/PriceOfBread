using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2450) c393rdt 計器 fiscal_s の教育の請求は本体の式の写し＝本体の式だけが変わると claimItemGapPerMonth に出る（事前登録 measurements/m2450_20270102_prereg_c393rdt.txt の追記）。
/// StateClaimAtPriceTests の G9 の自然の盤は教育の請求が丸めの残りの大きさ（1e-14 台）で、本体の式を 1% 変えても差の許し幅に届かない。ここは教育の産出を大きく置いて請求を立てる。
/// 突然変異：Fiscal.EducationClaim の式を 1.01 倍→赤（写しの前の計器は本体を呼ぶので緑）。</summary>
[Collection("Instruments")]
public class FiscalClaimCopyTests
{
    [Fact]
    public void 教育の請求が大きい盤で項の和と本体の和が合う()
    {
        const ulong seed = 4242;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c393rdt_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("fiscal_s");
        try
        {
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new NullAgent()) { DiplomacyFrozen = true };
            Instruments.Phase(sim, seed, "open");
            try
            {
                for (int q = 0; q < 2; q++)
                {
                    foreach (var n in sim.Nations)
                    {
                        var w = n.World;
                        w.EducationLaw = EducationLaw.Compulsory; w.EducationSpending = 1.0; w.Policy.EducationSpendingTarget = 1.0;
                        if (q == 1)   // 2 四半期目の最初の月の請求が読む盤：先月の産出が大きく、家計は買っていない
                            foreach (var r in w.Regions) { var m = r.Markets[Catalog.EducationId]; m.LastProduced = 1e6; m.PopBought = null; }
                    }
                    sim.StepQuarter(); Instruments.Quarter(sim, seed, q);
                }
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"fiscal_s{seed}.tsv"));
            var h = lines[0].Split('\t');
            int C(string n) { int i = Array.IndexOf(h, n); Assert.True(i >= 0, $"列 {n} が無い"); return i; }
            int edu = C("claimEducationPerMonth"), tot = C("claimTotalPerMonth"), gap = C("claimItemGapPerMonth");
            static double D(string x) => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            var rows = lines.Skip(1).Select(l => l.Split('\t')).ToList();
            foreach (var x in rows) Assert.True(Math.Abs(D(x[gap])) <= 1e-9 * Math.Max(1.0, D(x[tot])), $"項の和と本体の差 {x[gap]}（和 {x[tot]}）");
            Assert.True(rows.Any(x => D(x[edu]) > 1e-6 * Math.Max(1.0, D(x[tot]))), "前提が崩れた：教育の請求が差の許し幅より十分大きい行が無い");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(2453) 輸出の補助と港の請求も式の写し。関税を負にして輸出の補助の請求を、蒸気機関を開いて港の混雑の目標を上げて港の請求を立て、項の和と本体の和の差を見る。
    /// 突然変異：InternationalMarket.ExportSubsidyClaim を 1.01 倍→赤・World.PortStateRequest を 1.01 倍→赤（写しの前の計器は本体を呼ぶので緑）。</summary>
    [Fact]
    public void 輸出の補助と港の請求が大きい盤で項の和と本体の和が合う()
    {
        const ulong seed = 4242;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c394ins_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("fiscal_s");
        try
        {
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new NullAgent()) { DiplomacyFrozen = true };
            Instruments.Phase(sim, seed, "open");
            try
            {
                for (int q = 0; q < 4; q++)
                {
                    foreach (var n in sim.Nations)
                    {
                        var w = n.World;
                        w.Tariff = -0.2; w.Policy.TariffTarget = -0.2;
                        w.Discovered![Discovery.SteamRow] = true; w.Coef.PortCongestionTarget = 2.0;
                        foreach (var r in w.Regions) r.PortCapacity *= 0.01;
                    }
                    sim.StepQuarter(); Instruments.Quarter(sim, seed, q);
                }
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"fiscal_s{seed}.tsv"));
            var h = lines[0].Split('\t');
            int C(string n) { int i = Array.IndexOf(h, n); Assert.True(i >= 0, $"列 {n} が無い"); return i; }
            int exp = C("claimTradePolicyPerMonth"), port = C("claimPortAtQuarterEnd"), tot = C("claimTotalPerMonth"), gap = C("claimItemGapPerMonth");
            static double D(string x) => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            var rows = lines.Skip(1).Select(l => l.Split('\t')).ToList();
            foreach (var x in rows) Assert.True(Math.Abs(D(x[gap])) <= 1e-9 * Math.Max(1.0, D(x[tot])), $"項の和と本体の差 {x[gap]}（和 {x[tot]}）");
            Assert.True(rows.Any(x => D(x[exp]) > 1e-6 * Math.Max(1.0, D(x[tot]))), "前提が崩れた：輸出の補助の請求が差の許し幅より十分大きい行が無い");
            Assert.True(rows.Any(x => D(x[port]) > 1e-6 * Math.Max(1.0, D(x[tot]))), "前提が崩れた：港の請求が差の許し幅より十分大きい行が無い");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
