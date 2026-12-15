using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1932) 線 c272sh：nation_s の右端の 3 列（軍艦に回る帆船の量・船の財の売れた量・船の財の需要）の番人。事前登録 measurements/m1932_20261216_prereg_sh.txt。
/// T1＝盤面で軍艦の作り手と船の財の市場を手で置き、列が手計算（8・5・9）と一致する。
/// T2＝nation_s の見出しの右端 4 列が shipSteamShare と新しい 3 列で、各行の列の数が見出しと同じ・値が有限で 0 以上。
/// </summary>
[Collection("Instruments")]
public class NationShipMaterialColumnTests
{
    private const ulong Seed = 1789UL;

    [Fact]
    public void T1_盤面で置いた軍艦の産出と船の財の売れた量と需要が手計算どおりに列へ出る()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], Seed, _ => new UtilityAgent(), null);
        var w = sim.Nations[0].World;
        foreach (var r in w.Regions) { r.Producers.RemoveAll(p => p.GoodId == Catalog.WarshipId); foreach (int gi in w.Coef.ShipGoodIds) { r.Markets[gi].LastSold = 0; r.Markets[gi].LastDemand = 0; } }
        Assert.True(w.Regions.Count >= 2, "対照：州が 2 つ要る");
        var a = w.Regions[0]; var b = w.Regions[1];
        a.Producers.Add(new Producer { GoodId = Catalog.WarshipId, Output = 5 });
        b.Producers.Add(new Producer { GoodId = Catalog.WarshipId, Output = 3 });
        a.Producers.Add(new Producer { GoodId = Catalog.ArtilleryId, Output = 100 });   // 軍艦でない作り手は数えない
        a.Markets[Catalog.SailingShipId].LastSold = 3; a.Markets[Catalog.SailingShipId].LastDemand = 5;
        b.Markets[Catalog.SteamshipId].LastSold = 2; b.Markets[Catalog.SteamshipId].LastDemand = 4;
        a.Markets[Catalog.WarshipId].LastSold = 50; a.Markets[Catalog.WarshipId].LastDemand = 60;   // 船の財でない市場は数えない
        double coef = 0;
        foreach (var inp in Catalog.Goods[Catalog.WarshipId].Inputs) if (inp.GoodId == Catalog.SailingShipId) coef = inp.QtyPerOutput;
        Assert.Equal(1.0, coef, 12);   // 手で書いた期待値の前提（製法の帆船は 1.0）
        var c = Instruments.NationShCols(w);
        Assert.Equal(["8", "5", "9"], c);
    }

    [Fact]
    public void T2_nation_sの右端4列が見出しどおりで各行の列の数が同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sh_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("nation_s");
        try
        {
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()], Seed, _ => new UtilityAgent(), null);
            foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
            sim.DiplomacyFrozen = true;
            try
            {
                Instruments.Phase(sim, Seed, "open"); sim.StartWarmup(); Instruments.Phase(sim, Seed, "warm");
                for (int q = 0; q < 3; q++) { sim.StepQuarter(); Instruments.Quarter(sim, Seed, q); }
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"nation_s{Seed}.tsv"));
            var h = lines[0].Split('\t');
            Assert.Equal(["shipSteamShare", "warshipSailingInputQty", "shipGoodsSoldQty", "shipGoodsDemandQty"], h.TakeLast(4).ToArray());
            Assert.Equal(Instruments.NationShHeaderText.Split('\t'), h.TakeLast(3).ToArray());
            Assert.True(lines.Length > 4, "対照：行が無い");
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t'); Assert.Equal(h.Length, c.Length);
                foreach (var s in c.TakeLast(3)) { double v = double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); Assert.True(v >= 0 && double.IsFinite(v), s); }
            }
            try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }
}
