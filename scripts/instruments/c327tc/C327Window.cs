// (2151) c327tc 記録（門にしない）：助走を 20〜120（10 刻み・11 窓）にずらした世界の盤の充足の差を、行政費が既定の盤と 0 の盤で並べる（揺れと還流を分ける数・rs の回し直しの物差しの材料）。
//   使い方：2 つの木（基線 origin/main の上と、rs を合わせた木）へこの 1 本を写して回す（C136_OUT で出力の置き場・C327_TAG で木の名前）。1 度に 1 本の短い走り。
//   〔線 fx/nextfood〕試験の本体 TaxChainCheck は、助走をずらす形から種を替えた 33 本の盤へ変わった（助走をずらした標本は互いに似る）。この窓は (2151) の記録の道具で、標準誤差を出す材料には使わない。
//   盤は (2151) の時の PolicyPoliticsTests.TaxChainCheck の Run と同じ（仏 1789・NullAgent・国債 0・緊縮の床 99・重税 0.6／軽税 0・税を入れた後の 20 四半期の平均）。行政費 0＝w.AdminSpending と w.Policy.AdminSpendingTarget を 0 に置く（歳入に比例する行政の請求 Fiscal の adminClaim の道を止める）。
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;

public class C327Window
{
    static (double Sat, double SatMass, double Sav, double Price) Run(double poll, int warm, bool admin0)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()); var w = sim.World;
        w.Coef.AusterityStartDebt = new RatioToGdpYear(99);
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0); foreach (var rg in w.Regions) foreach (var pp in rg.Pops) pp.BondHoldings = new MoneyStock(0);
        if (admin0) { w.AdminSpending = 0; w.Policy.AdminSpendingTarget = 0; }
        sim.Run(warm);
        w.PollTax = poll; w.Policy.PollTaxTarget = poll;
        if (admin0) { w.AdminSpending = 0; w.Policy.AdminSpendingTarget = 0; }
        double sat = 0, satM = 0, sav = 0, price = 0; int k = 0;
        for (int q = 0; q < 20; q++)
        {
            sim.Run(1);
            double s = 0, sm = 0, size = 0, sizeM = 0, sv = 0;
            foreach (var p in w.AllPops()) { if (p.Closed || p.IsSoldier) continue; s += p.Satisfaction * p.Size; size += p.Size; if (Politics.IsMassPop(p)) { sm += p.Satisfaction * p.Size; sizeM += p.Size; sv += p.Savings.Value; } }
            sat += s / Math.Max(1e-9, size); satM += sm / Math.Max(1e-9, sizeM); sav += sv; price += w.PriceLevel; k++;
        }
        return (sat / k, satM / k, sav / k, price / k);
    }
    [Fact]
    public void Go()
    {
        var Out = Environment.GetEnvironmentVariable("C136_OUT") ?? "D:/PoB_work/c327tc_work/out"; var tag = Environment.GetEnvironmentVariable("C327_TAG") ?? "tree";
        Directory.CreateDirectory(Out);
        var lines = new List<string> { "tree\tadmin0\twarm\tdSat_all\tdSat_mass\tdSavRel_mass\tdPriceLevel" };
        foreach (bool admin0 in new[] { false, true })
            for (int warm = 20; warm <= 120; warm += 10)
            {
                var l = Run(0.0, warm, admin0); var h = Run(0.6, warm, admin0);
                lines.Add($"{tag}\t{(admin0 ? 1 : 0)}\t{warm}\t{h.Sat - l.Sat:F5}\t{h.SatMass - l.SatMass:F5}\t{(h.Sav - l.Sav) / Math.Max(1e-9, l.Sav):F5}\t{h.Price - l.Price:F5}");
            }
        File.WriteAllLines($"{Out}/window_{tag}.tsv", lines);
    }
}
