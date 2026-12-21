using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

// (2159) c329rs 使い捨ての診断（コミットしない）：盤面 S（英 1 国・助走なし・Run(1) の後の 4 か月目・首都から最も遠い官僚の居る州）で
// 紙の配給・行政の配給・行政の充足・高度労働力の配給・水道局の計画の産出を 4 歩並べる。FiscalTests の距離の割増の盤（割増 0・紙の在庫を足さない形）と同じ組み方。
public class BoardSDiagTests
{
    [Fact]
    public void 盤面Sの開幕の配給を書き出す()
    {
        string tag = System.Environment.GetEnvironmentVariable("POB_DIAG_TAG") ?? "x";
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.Coef.DistanceWarDecay = 0.0;
        Region? far = null; double km = 0;
        foreach (var rg in w.Regions)
        {
            if (rg.BureaucratPopIndex < 0) continue;
            var rc = Places.Coord(rg.Name);
            if (rc.Lat == 0 && rc.Lon == 0) continue;
            double d = Geo.DistanceKm(w.Latitude, w.Longitude, rc.Lat, rc.Lon);
            if (d > km) { km = d; far = rg; }
        }
        var r = far!;
        var sb = new System.Text.StringBuilder();
        sb.Append($"{tag}\t州 {r.Name}\t距離 {km:F0}\t紙の参照の値段 {Catalog.RefPrices[Catalog.PaperId]:F4}\n");
        sb.Append("木\t歩\t紙の配給\t行政の配給\t行政の充足\t高度労働力の配給\t水道局の計画の産出\t工場の投入の比の中央\n");
        double est = w.Coef.AdminNeedPerPop * r.SumPopulation() * System.Math.Max(r.Markets[Catalog.AdminId].Price, 1e-12);
        for (int step = 1; step <= 4; step++)
        {
            r.AdminBudget = 0.1 * est; r.InfraBudget = 0;
            r.StateSpent[(int)TreasuryCat.Admin] = 0;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            double water = 0; var fills = new System.Collections.Generic.List<double>();
            foreach (var p in r.Producers)
            {
                if (p.GoodId == Catalog.InfrastructureId && p.RecipeName == "水道局") water += p.Output;
                if (p.BuysLabor && p.Output > 0) fills.Add(p.LastInputFill);
            }
            fills.Sort();
            double med = fills.Count > 0 ? fills[fills.Count / 2] : double.NaN;
            sb.Append($"{tag}\t{step}\t{r.Markets[Catalog.PaperId].LastRation.Value:F4}\t{r.Markets[Catalog.AdminId].LastRation.Value:F4}\t{r.AdminFill:F5}\t{r.Markets[Catalog.AdvLaborId].LastRation.Value:F4}\t{water:F2}\t{med:F4}\n");
        }
        System.IO.File.WriteAllText($"D:/PoB_work/c329rs_work/boardS_{tag}.txt", sb.ToString());
    }
}
