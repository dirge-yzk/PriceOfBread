using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1925) 線 c270sv：nation_s の右端の shipSteamShare（World.ShipSteamShare を読むだけ）の番人。事前登録 measurements/m1925_20261215_prereg_sv.txt。
/// T1＝盤面で ShipSteamShare を 0.37（手で置いた数）にすると列の値が 0.37 になる（船腹の量を読む突然変異で赤）。
/// T2＝nation_s の見出しの右端が shipSteamShare・各行の列の数が見出しと同じ・行の値が 0〜1 の割合。
/// </summary>
[Collection("Instruments")]
public class NationShipSteamShareColumnTests
{
    private const ulong Seed = 1789UL;

    [Fact]
    public void T1_盤面で置いた蒸気の割合がそのまま列の値になる()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], Seed, _ => new UtilityAgent(), null);
        var w = sim.Nations[0].World;
        w.ShipCapacity = 5.5;
        w.ShipSteamShare = new Share(0.37);
        Assert.Equal("0.37", Instruments.NationSvCol(w));
        w.ShipSteamShare = new Share(0.0);
        Assert.Equal("0", Instruments.NationSvCol(w));
    }

    [Fact]
    public void T2_nation_sの右端がshipSteamShareで各行の列の数が見出しと同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sv_" + Guid.NewGuid().ToString("N"));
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
            Assert.Equal("shipSteamShare", h[^(1 + Instruments.NationShHeaderText.Split('\t').Length)]);   // (1932) c272sh：右に軍艦の帆船と船の財の 3 列
            Assert.Equal(Instruments.NationSvHeaderText.Split('\t'), h.SkipLast(Instruments.NationShHeaderText.Split('\t').Length).TakeLast(1).ToArray());
            Assert.True(lines.Length > 4, "対照：行が無い");
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t'); Assert.Equal(h.Length, c.Length);
                double v = double.Parse(c[^(1 + Instruments.NationShHeaderText.Split('\t').Length)], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(v, 0.0, 1.0);
            }
            try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }
}
