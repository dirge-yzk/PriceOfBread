using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1992) c286fu：農家の隠れた失業の読み（subst_s の今の列だけ・計器の列は足さない）の番人。事前登録 measurements/m1992_20261217_prereg_fu.txt の U1・U2。
/// U1：削る前の自給の割合（s3SrawInst の式）が 1 を超える盤面で、値が 1 で削られず 1 を超えたまま出る（手の式 ρ×U×T÷(必要量×人数)＝1.5 と比べる）。
/// 読み手 scripts/instruments/c286fu/farm_unemp.py が読む列が見出しにある。U2：計器の On と Off で盤の状態が 1 ビットも違わない（計器はエンジンを動かさない）。</summary>
[Collection("Instruments")]
public class FarmUnempInstrumentTests
{
    [Fact]
    public void U1_削る前の自給の割合は1で削られず読み手の列がそろう()
    {
        // 1 財（必要量 0.25・f=1）・人数 8＝必要量×人数 2・ρ=1・U=3・T=1.0 → σraw＝3÷2＝1.5（手の式）
        var st = new[] { new Instruments.S3Staple(0.25, 1.0, 0.4, 3.0, 1.0, false) };
        var r = Instruments.SubstS3Calc(rho: 1.0, u: 3.0, t: 1.0, cap: 10.0, size: 8.0, st);
        Assert.Equal(1.5, r.Sraw, 12);                 // 1 で削ると 1.0（突然変異で赤）
        Assert.Equal(0.25 * 8.0, r.D, 12);             // 食べる量は必要量で頭打ち
        Assert.True(r.E > 0 && r.UnempNew > 0);        // 10 割を超えた分だけ余りと失業が立つ
        var h = Instruments.SubstHeaderText.Split('\t');
        foreach (var k in new[] { "quarter", "year", "nation", "subPopK", "s2UnempEngine", "s3SrawInst", "s2LneedEnd", "s2CapEnd" })
            Assert.Contains(k, h);
        string py = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "scripts", "instruments", "c286fu", "farm_unemp.py"));
        foreach (var k in new[] { "s2UnempEngine", "s3SrawInst", "s2LneedEnd", "s2CapEnd", "subPopK" }) Assert.Contains(k, py);
    }

    [Fact]
    public void U2_計器のOnとOffで盤の状態の指紋が同じ()
    {
        (long, long, long)[] Run(bool on)
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fu_" + Guid.NewGuid().ToString("N"));
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1791UL) { DiplomacyFrozen = true };
            if (on) Instruments.Configure(dir, "*");
            try
            {
                for (int q = 0; q < 6; q++) { sim.StepQuarter(); if (on) Instruments.Quarter(sim, 1791UL, q); }
            }
            finally { if (on) { Instruments.Close(sim); Instruments.Configure(null, null); } }
            if (on) Assert.True(System.IO.File.Exists(System.IO.Path.Combine(dir, "subst_s1791.tsv")), "On で subst_s が書かれていない");
            return [.. sim.Nations.Select(n => (BitConverter.DoubleToInt64Bits(n.World.TotalPopulation), BitConverter.DoubleToInt64Bits(n.World.TotalMoney.Value),
                BitConverter.DoubleToInt64Bits(n.World.Regions.Sum(rg => rg.Pops.Sum(p => p.UnemploymentRate.Value)))))];
        }
        var off = Run(false);
        Assert.NotEmpty(off);
        Assert.Equal(off, Run(true));
    }
}
