using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1992) c286fu：農家の隠れた失業の読み（subst_s の今の列だけ・計器の列は足さない）の番人。事前登録 measurements/m1992_20261217_prereg_fu.txt の U1・U2。
/// U1：削る前の自給の割合（s3SrawInst の式）が 1 を超える盤面で、値が 1 で削られず 1 を超えたまま出る（手の式 ρ×U×T÷(必要量×人数)＝1.5 と比べる）。
/// 読み手 scripts/instruments/c286fu/farm_unemp.py が読む列が見出しにある。U2：計器の On と Off で盤の状態が 1 ビットも違わない（計器はエンジンを動かさない）。</summary>
[Collection("Instruments")]
public class FarmUnempInstrumentTests
{
    // (2104) c315ss U1（段 3-0 の列 s3SrawInst と段 2 の列 s2*）は列ごと消えた＝試験を消した（読み手 scripts/instruments/c286fu/farm_unemp.py は記録の台本）。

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
